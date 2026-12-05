using UnityEngine;

namespace DigRich
{
    /// <summary>3D 화면(땅 블록, 광차, 창고, 효과) 만들기</summary>
    public sealed partial class DigRichGame
    {
        private const float WarehouseX = ColumnCount / 2f + 2.4f;
        private const int ViewRowsBelow = 10;   // 화면 아래로 몇 줄까지 블록을 만들어 둘지

        // ───────── 좌표 ─────────

        public static float ColX(int c) => c - (ColumnCount - 1) / 2f;

        public static Vector3 CellWorldPos(int c, int row) => new Vector3(ColX(c), -row, 0f);

        public Vector3 WorkerWorldPos(GridPosition cell) => new Vector3(ColX(cell.X), -cell.Y - 0.1f, -0.15f);

        // ───────── 재질 ─────────

        private Material GetMaterial(Color color)
        {
            Color32 c32 = color;
            int key = (c32.r << 16) | (c32.g << 8) | c32.b;
            if (materials.TryGetValue(key, out Material mat)) return mat;

            mat = new Material(blockShader);
            mat.SetColor("_BaseColor", color);
            mat.SetColor("_Color", color);
            materials.Add(key, mat);
            return mat;
        }

        private GameObject MakePrimitive(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 localScale, Color color, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial(color);
            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            return go;
        }

        // ───────── 세계 만들기 ─────────

        private void BuildWorld()
        {
            mineRoot = new GameObject("Mine").transform;
            cartRoot = new GameObject("OreCart").transform;

            float width = ColumnCount;
            Color dirt = new Color32(110, 76, 48, 255);
            Color wall = new Color32(46, 32, 26, 255);
            Color grass = new Color32(96, 176, 72, 255);

            // 굴 뒤쪽 벽 (판 자리로 보이는 어두운 흙)
            MakePrimitive(PrimitiveType.Cube, mineRoot, new Vector3(0f, -0.5f - (Depth + 1) / 2f, 0.75f), new Vector3(width + 0.2f, Depth + 1, 0.5f), wall, false);
            // 바닥 기반암
            MakePrimitive(PrimitiveType.Cube, mineRoot, new Vector3(0f, -(Depth + 1), 0f), new Vector3(width + 0.2f, 1f, 1.2f), new Color32(30, 28, 34, 255), false);

            // 양옆 땅 + 잔디
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (width / 2f + 4f);
                MakePrimitive(PrimitiveType.Cube, mineRoot, new Vector3(x, -0.5f - (Depth + 1) / 2f, 0f), new Vector3(8f, Depth + 1, 1.2f), dirt, false);
                MakePrimitive(PrimitiveType.Cube, mineRoot, new Vector3(x, -0.45f, 0f), new Vector3(8f, 0.1f, 1.22f), grass, false);
            }

            // 창고 건물
            Transform house = new GameObject("Warehouse").transform;
            house.SetParent(mineRoot, false);
            house.localPosition = new Vector3(WarehouseX, 0f, 0f);
            MakePrimitive(PrimitiveType.Cube, house, new Vector3(0f, 0.3f, 0.2f), new Vector3(1.8f, 1.6f, 1.2f), new Color32(196, 138, 80, 255), false);
            MakePrimitive(PrimitiveType.Cube, house, new Vector3(0f, 1.25f, 0.2f), new Vector3(2.1f, 0.35f, 1.4f), new Color32(170, 60, 50, 255), false);
            MakePrimitive(PrimitiveType.Cube, house, new Vector3(0f, 0.0f, -0.42f), new Vector3(0.6f, 0.9f, 0.05f), new Color32(90, 56, 32, 255), false);

            // 광차 레일
            float railLeft = ColX(0) - 0.5f;
            float railRight = WarehouseX - 0.9f;
            MakePrimitive(PrimitiveType.Cube, cartRoot, new Vector3((railLeft + railRight) / 2f, 1.15f, -0.2f), new Vector3(railRight - railLeft, 0.06f, 0.3f), new Color32(80, 70, 66, 255), false);
            for (float x = railLeft + 0.3f; x < railRight; x += 2f)
            {
                MakePrimitive(PrimitiveType.Cube, cartRoot, new Vector3(x, 0.55f, -0.2f), new Vector3(0.08f, 1.15f, 0.08f), new Color32(80, 70, 66, 255), false);
            }

            // 해
            MakePrimitive(PrimitiveType.Sphere, mineRoot, new Vector3(-4.5f, 4.2f, 6f), Vector3.one * 1.4f, new Color32(255, 232, 140, 255), false);

            for (int c = 0; c < ColumnCount; c++) EnsureColumnViews(c);
        }

        /// <summary>
        /// 열의 블록을 화면에 보이는 깊이까지만 만들어 둡니다.
        /// 스택은 맨 위만 볼 수 있으므로 GetItemsFromTop()으로 복사본을 받아 그립니다.
        /// </summary>
        private void EnsureColumnViews(int c)
        {
            int maxRow = Mathf.CeilToInt(viewRow) + ViewRowsBelow;
            BlockData[] items = columns[c].GetItemsFromTop();

            for (int i = 0; i < items.Length; i++)
            {
                BlockData block = items[i];
                if (block.Row > maxRow) break;

                int key = CellKey(c, block.Row);
                if (blockViews.ContainsKey(key)) continue;
                blockViews.Add(key, CreateBlockView(c, block));
            }
        }

        private BlockView CreateBlockView(int c, BlockData block)
        {
            OreInfo info = catalog.Get(block.OreId);
            Color baseColor = BackgroundColor(block.Row);
            if (info.Kind == BlockKind.Dirt || info.Kind == BlockKind.Stone) baseColor = info.Color;
            if (info.Kind == BlockKind.Tnt) baseColor = info.Color;

            // 같은 종류도 칸마다 살짝 다른 색
            float tint = 0.92f + 0.08f * Mathf.PerlinNoise(c * 0.71f, block.Row * 0.53f);
            baseColor = new Color(baseColor.r * tint, baseColor.g * tint, baseColor.b * tint, 1f);

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Block_" + c + "_" + block.Row;
            go.transform.SetParent(mineRoot, false);
            go.transform.localPosition = CellWorldPos(c, block.Row);
            go.transform.localScale = Vector3.one * 0.97f;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial(baseColor);

            BlockView view = go.AddComponent<BlockView>();
            view.Column = c;
            view.Row = block.Row;
            view.BaseColor = baseColor;

            Transform t = go.transform;
            if (block.Row == 1)
            {
                MakePrimitive(PrimitiveType.Cube, t, new Vector3(0f, 0.47f, 0f), new Vector3(1.02f, 0.1f, 1.02f), new Color32(96, 176, 72, 255), false);
            }

            switch (info.Kind)
            {
                case BlockKind.Ore:
                    // 광석 알갱이 4개
                    for (int i = 0; i < 4; i++)
                    {
                        float px = (Mathf.PerlinNoise(c * 3.1f + i, block.Row * 1.7f) - 0.5f) * 0.6f;
                        float py = (Mathf.PerlinNoise(block.Row * 2.3f + i, c * 1.3f) - 0.5f) * 0.6f;
                        MakePrimitive(PrimitiveType.Cube, t, new Vector3(px, py, -0.48f), new Vector3(0.22f, 0.22f, 0.12f), info.Color, false);
                    }
                    break;

                case BlockKind.Gem:
                    Color gemColor = block.Gem != null ? GemData.ToUnityColor(block.Gem.Color) : info.Color;
                    GameObject gem = MakePrimitive(PrimitiveType.Cube, t, new Vector3(0f, 0f, -0.48f), new Vector3(0.36f, 0.36f, 0.16f), gemColor, false);
                    gem.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    MakePrimitive(PrimitiveType.Cube, t, new Vector3(0.08f, 0.1f, -0.56f), new Vector3(0.08f, 0.08f, 0.04f), Color.white, false);
                    break;

                case BlockKind.Tnt:
                    MakePrimitive(PrimitiveType.Cube, t, Vector3.zero, new Vector3(1.02f, 0.28f, 1.02f), new Color32(245, 240, 230, 255), false);
                    MakePrimitive(PrimitiveType.Cube, t, new Vector3(0f, 0.56f, 0f), new Vector3(0.06f, 0.16f, 0.06f), new Color32(60, 50, 40, 255), false);
                    break;
            }

            return view;
        }

        private Color BackgroundColor(int row)
        {
            if (row < 8) return catalog.Get(OreCatalog.Dirt).Color;
            if (row < 35) return catalog.Get(OreCatalog.Stone).Color;
            return catalog.Get(OreCatalog.DeepStone).Color;
        }

        // ───────── 카메라 ─────────

        private void UpdateCameraPosition(float dt)
        {
            float maxView = Mathf.Max(3f, MaxDugCountSafe() + 6f);
            targetViewRow = Mathf.Clamp(targetViewRow, 2f, maxView);

            float before = viewRow;
            viewRow = dt <= 0f ? targetViewRow : Mathf.Lerp(viewRow, targetViewRow, 1f - Mathf.Exp(-8f * dt));

            Vector3 shake = Vector3.zero;
            if (shakeTimer > 0f)
            {
                shakeTimer -= dt;
                shake = Random.insideUnitSphere * 0.15f;
            }

            if (cam != null) cam.transform.position = new Vector3(1.0f, -viewRow + 1.6f, -13f) + shake;

            // 아래로 내려가 보면 그만큼 블록을 더 만들어 둠
            if (columns.Count == ColumnCount && Mathf.CeilToInt(before) != Mathf.CeilToInt(viewRow))
            {
                for (int c = 0; c < ColumnCount; c++) EnsureColumnViews(c);
            }
        }

        private int MaxDugCountSafe()
        {
            return columns.Count == 0 ? 0 : MaxDugCount();
        }

        // ───────── 광차 화면 (Queue 시각화) ─────────

        private void UpdateCartView(float dt)
        {
            int[] waiting = cart.GetWaitingItems();
            int show = Mathf.Min(waiting.Length, 22);

            while (cartItemViews.Count < show)
            {
                GameObject item = MakePrimitive(PrimitiveType.Cube, cartRoot, new Vector3(ColX(0) - 1f, 1.38f, -0.2f), Vector3.one * 0.34f, Color.white, false);
                cartItemViews.Add(item.transform);
            }

            while (cartItemViews.Count > show)
            {
                // 맨 앞(창고 쪽)이 먼저 나감 = Dequeue
                Transform first = cartItemViews[0];
                cartItemViews.RemoveAt(0);
                Destroy(first.gameObject);
            }

            for (int i = 0; i < cartItemViews.Count; i++)
            {
                Transform item = cartItemViews[i];
                OreInfo info = catalog.Get(waiting[i]);
                Renderer r = item.GetComponent<Renderer>();
                if (info != null) r.sharedMaterial = GetMaterial(info.Color);

                Vector3 target = new Vector3(WarehouseX - 1.3f - i * 0.42f, 1.38f, -0.2f);
                item.localPosition = Vector3.Lerp(item.localPosition, target, 1f - Mathf.Exp(-10f * dt));
            }
        }

        // ───────── 효과 ─────────

        private void SpawnDebris(Vector3 pos, Color color)
        {
            for (int i = 0; i < 6; i++)
            {
                GameObject piece = MakePrimitive(PrimitiveType.Cube, null, pos + Random.insideUnitSphere * 0.3f, Vector3.one * 0.16f, color, false);
                Debris debris = piece.AddComponent<Debris>();
                debris.Velocity = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(2f, 5f), Random.Range(-2.5f, -0.5f));
            }
        }

        private void SpawnBlast(Vector3 pos)
        {
            GameObject flash = MakePrimitive(PrimitiveType.Sphere, null, pos + new Vector3(0f, 0f, -0.6f), Vector3.one * 0.4f, new Color32(255, 150, 40, 255), false);
            flash.AddComponent<BlastFlash>();
        }
    }
}
