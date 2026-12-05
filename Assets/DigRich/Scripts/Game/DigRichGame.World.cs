using System.Collections.Generic;
using UnityEngine;

namespace DigRich
{
    /// <summary>클릭 판정: 가운데 바위</summary>
    public sealed class RockTag : MonoBehaviour
    {
    }

    /// <summary>클릭 판정: 벽의 광맥 칸 (이벤트)</summary>
    public sealed class VeinTileTag : MonoBehaviour
    {
        public int Cell;
    }

    /// <summary>
    /// 1인칭 갱도 화면: 눈앞의 바위(메인 갱도 스택의 맨 위), 양쪽 벽 광맥 칸(이벤트),
    /// 바닥 광차 레일(Queue), 손에 든 곡괭이, 자동 드릴, 일꾼 조수, 먼지, 흔들림
    /// </summary>
    public sealed partial class DigRichGame
    {
        private static readonly Vector3 CameraHome = new Vector3(0f, 0.15f, -3.4f);
        private static readonly Vector3 RockCenter = new Vector3(0f, 0.1f, 3.6f);
        private const float RockSize = 2.4f;
        private const float WallX = 2.05f;
        private const float RailX = 1.0f;
        private const float FloorY = -1.6f;

        private Shader blockShader;
        private readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();

        private Transform worldRoot;
        private Transform rockPivot;
        private Transform rockModel;
        private Transform crackRoot;
        private int crackStage;
        private float rockPunch;
        private float rockRise;
        private Color rockColor = Color.gray;

        private Transform pickaxePivot;
        private Renderer pickaxeHead;
        private int pickaxeShownTier = -1;
        private float swingTimer;

        private readonly List<Renderer> tunnelRenderers = new List<Renderer>();
        private int tunnelLayerShown = -1;
        private readonly List<Transform> veinTiles = new List<Transform>();
        private readonly List<float> veinPop = new List<float>();
        private readonly List<Transform> cartItemViews = new List<Transform>();
        private readonly List<Transform> dust = new List<Transform>();
        private readonly List<Transform> helpers = new List<Transform>();
        private Transform drillView;
        private float drillPoke;
        private float helperPoke;
        private float shakeTimer;
        private float shakePower;

        // ════════════════════════════════════════ 재질 · 도형 ════════════════════════════════════════

        private void LoadShader()
        {
            blockShader = Resources.Load<Shader>("DigRichBlock");
            if (blockShader == null) blockShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (blockShader == null) blockShader = Shader.Find("Unlit/Color");
        }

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

        private static Color Shade(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        // ════════════════════════════════════════ 세계 만들기 ════════════════════════════════════════

        private void BuildWorld()
        {
            worldRoot = new GameObject("World").transform;
            Color wood = new Color32(130, 90, 54, 255);

            // 갱도 (바닥 · 천장 · 양쪽 벽 · 안쪽 벽)
            tunnelRenderers.Add(MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(0f, FloorY - 0.25f, 1.5f), new Vector3(5f, 0.5f, 11f), Color.gray, false).GetComponent<Renderer>());
            tunnelRenderers.Add(MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(0f, 2.45f, 1.5f), new Vector3(5f, 0.5f, 11f), Color.gray, false).GetComponent<Renderer>());
            tunnelRenderers.Add(MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(-2.75f, 0.3f, 1.5f), new Vector3(1f, 4.3f, 11f), Color.gray, false).GetComponent<Renderer>());
            tunnelRenderers.Add(MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(2.75f, 0.3f, 1.5f), new Vector3(1f, 4.3f, 11f), Color.gray, false).GetComponent<Renderer>());
            tunnelRenderers.Add(MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(0f, 0.3f, 5.6f), new Vector3(6f, 5f, 0.5f), Color.gray, false).GetComponent<Renderer>());

            // 나무 버팀목 두 개 (앞, 바위 옆)
            foreach (float z in new[] { -0.55f, 2.95f })
            {
                MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(-1.95f, 0.3f, z), new Vector3(0.24f, 3.8f, 0.24f), wood, false);
                MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(1.95f, 0.3f, z), new Vector3(0.24f, 3.8f, 0.24f), wood, false);
                MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(0f, 2.05f, z), new Vector3(4.2f, 0.26f, 0.3f), wood, false);
            }
            MakePrimitive(PrimitiveType.Sphere, worldRoot, new Vector3(-1.6f, 1.7f, 2.8f), Vector3.one * 0.22f, new Color32(255, 222, 120, 255), false);
            MakePrimitive(PrimitiveType.Sphere, worldRoot, new Vector3(1.6f, 1.7f, 2.8f), Vector3.one * 0.22f, new Color32(255, 222, 120, 255), false);

            // 벽 광맥 칸 (이벤트)
            for (int cell = 0; cell < VeinWidth * VeinHeight; cell++)
            {
                Vector3 center = VeinTileCenter(cell);
                GameObject tile = MakePrimitive(PrimitiveType.Cube, worldRoot, center, Vector3.one * 0.9f, Color.gray, true);
                tile.AddComponent<VeinTileTag>().Cell = cell;
                veinTiles.Add(tile.transform);
                veinPop.Add(0f);
            }

            // 바위 자리
            rockPivot = new GameObject("RockPivot").transform;
            rockPivot.SetParent(worldRoot, false);
            rockPivot.localPosition = RockCenter;

            // 바닥 광차 레일
            MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(RailX, FloorY + 0.02f, 1.6f), new Vector3(0.5f, 0.04f, 3.4f), new Color32(70, 64, 62, 255), false);
            for (float z = 0f; z < 3.2f; z += 0.35f)
            {
                MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(RailX, FloorY + 0.01f, z), new Vector3(0.7f, 0.04f, 0.08f), wood, false);
            }

            // 먼지
            for (int i = 0; i < 24; i++)
            {
                GameObject speck = MakePrimitive(PrimitiveType.Cube, worldRoot,
                    new Vector3(Random.Range(-1.8f, 1.8f), Random.Range(-1.5f, 2.2f), Random.Range(0.5f, 5f)),
                    Vector3.one * Random.Range(0.03f, 0.07f), new Color32(255, 236, 200, 255), false);
                dust.Add(speck.transform);
            }

            BuildPickaxe();
            RefreshAllVeinTiles();
        }

        /// <summary>손에 든 곡괭이 (카메라에 붙어 있음)</summary>
        private void BuildPickaxe()
        {
            pickaxePivot = new GameObject("Pickaxe").transform;
            pickaxePivot.SetParent(cam.transform, false);
            pickaxePivot.localPosition = new Vector3(0.62f, -0.62f, 1.15f);
            MakePrimitive(PrimitiveType.Cube, pickaxePivot, new Vector3(0f, 0.3f, 0f), new Vector3(0.07f, 0.8f, 0.07f), new Color32(120, 80, 46, 255), false);
            GameObject head = MakePrimitive(PrimitiveType.Cube, pickaxePivot, new Vector3(-0.08f, 0.7f, 0f), new Vector3(0.62f, 0.11f, 0.11f), Color.gray, false);
            head.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            pickaxeHead = head.GetComponent<Renderer>();
            UpdatePickaxe(0f);
        }

        private void UpdatePickaxe(float dt)
        {
            if (pickaxePivot == null) return;

            if (pickaxeShownTier != pickaxeTier)
            {
                pickaxeShownTier = pickaxeTier;
                pickaxeHead.sharedMaterial = GetMaterial(PickaxeColors[pickaxeTier]);
            }

            swingTimer = Mathf.Max(0f, swingTimer - dt);
            float t = swingTimer / 0.16f;                       // 1 → 0
            float swing = Mathf.Sin(t * Mathf.PI) * 75f;        // 내려쳤다가 돌아옴
            float idle = Mathf.Sin(Time.time * 2f) * 2f;
            pickaxePivot.localRotation = Quaternion.Euler(-10f + swing + idle, -12f, 28f);
        }

        private void SwingPickaxe()
        {
            swingTimer = 0.16f;
        }

        // ════════════════════════════════════════ 배경 · 갱도 색 ════════════════════════════════════════

        private Color BackgroundColor
        {
            get
            {
                Color baseColor = Shade(LayerColors[layerIndex], 0.35f);
                if (!IsFever) return baseColor;
                Color gold = Color.Lerp(new Color32(255, 196, 80, 255), new Color32(255, 130, 60, 255), Mathf.PingPong(Time.time * 2f, 1f));
                return Color.Lerp(baseColor, gold, 0.6f);
            }
        }

        private Color WallColor => Shade(LayerColors[layerIndex], 0.85f);

        private void RefreshTunnelColors()
        {
            if (tunnelLayerShown == layerIndex) return;
            tunnelLayerShown = layerIndex;
            Material wall = GetMaterial(WallColor);
            foreach (Renderer r in tunnelRenderers) r.sharedMaterial = wall;
            RefreshAllVeinTiles();
        }

        // ════════════════════════════════════════ 벽 광맥 칸 ════════════════════════════════════════

        private Vector3 VeinTileCenter(int cell)
        {
            int x = cell % VeinWidth;
            int y = cell / VeinWidth;
            bool left = x < VeinSplit;
            float z = left ? x : x - VeinSplit;
            return new Vector3(left ? -WallX : WallX, 1.1f - y * 1.0f, z * 1.0f);
        }

        /// <summary>효과·글자가 나올 위치 (칸의 안쪽 면)</summary>
        private Vector3 VeinTilePos(int cell)
        {
            Vector3 c = VeinTileCenter(cell);
            return new Vector3(c.x > 0f ? c.x - 0.5f : c.x + 0.5f, c.y, c.z);
        }

        private void RefreshVeinTile(int cell, bool pop)
        {
            if (cell < 0 || cell >= veinTiles.Count) return;
            int oreId = vein.OreAt(cell);
            Color color = oreId == 0 ? Shade(WallColor, 1.1f + ((cell * 7) % 3) * 0.06f) : Color.Lerp(catalog.Get(oreId).Color, Color.white, 0.15f);
            veinTiles[cell].GetComponent<Renderer>().sharedMaterial = GetMaterial(color);
            if (pop) veinPop[cell] = 1f;
        }

        private void RefreshAllVeinTiles()
        {
            for (int i = 0; i < veinTiles.Count; i++) RefreshVeinTile(i, vein.OreAt(i) != 0);
        }

        // ════════════════════════════════════════ 바위 ════════════════════════════════════════

        private Color CurrentRockColor() => rockColor;

        private void RefreshRock(bool animate)
        {
            if (rockModel != null) Destroy(rockModel.gameObject);
            crackStage = 0;

            BlockData top = shaft.Peek();
            if (top == null) return;

            OreInfo info = catalog.Get(top.OreId);
            rockColor = BaseRockColor(top, info);

            rockModel = new GameObject("Rock").transform;
            rockModel.SetParent(rockPivot, false);
            rockModel.localRotation = Quaternion.Euler(-8f, -14f, 0f);
            rockModel.gameObject.AddComponent<RockTag>();
            MakePrimitive(PrimitiveType.Cube, rockModel, Vector3.zero, Vector3.one * RockSize, rockColor, true);
            DecorateRock(rockModel, top, info);

            crackRoot = new GameObject("Cracks").transform;
            crackRoot.SetParent(rockModel, false);

            if (animate)
            {
                rockRise = 1f;
                rockPivot.localPosition = RockCenter + new Vector3(0f, -1.6f, 0f);
                rockPivot.localScale = Vector3.one * 0.6f;
            }
        }

        private Color BaseRockColor(BlockData block, OreInfo info)
        {
            if (info.Kind == BlockKind.Dirt || info.Kind == BlockKind.Stone || info.Kind == BlockKind.Tnt || info.Kind == BlockKind.Chest) return info.Color;
            int row = block.Row;
            if (row < 8) return catalog.Get(OreCatalog.Dirt).Color;
            if (row < 35) return catalog.Get(OreCatalog.Stone).Color;
            if (row < 60) return catalog.Get(OreCatalog.DeepStone).Color;
            if (row < 100) return catalog.Get(OreCatalog.MagmaRock).Color;
            return catalog.Get(OreCatalog.CoreRock).Color;
        }

        /// <summary>"다음 블록" 미리보기 색 (UI에서 사용)</summary>
        private Color PreviewColor(BlockData block)
        {
            OreInfo info = catalog.Get(block.OreId);
            if (info.Kind == BlockKind.Gem && block.Gem != null) return GemData.ToUnityColor(block.Gem.Color);
            return info.Color;
        }

        private void DecorateRock(Transform rock, BlockData block, OreInfo info)
        {
            float h = RockSize / 2f + 0.02f;
            System.Random r = new System.Random(block.Row * 31 + block.OreId);

            switch (info.Kind)
            {
                case BlockKind.Ore:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = (float)r.NextDouble() * 1.8f - 0.9f;
                        float b = (float)r.NextDouble() * 1.8f - 0.9f;
                        float s = 0.25f + (float)r.NextDouble() * 0.3f;
                        Vector3 pos = i % 3 == 0 ? new Vector3(a, h, b) : (i % 3 == 1 ? new Vector3(a, b, -h) : new Vector3(-h, a, b));
                        GameObject chunk = MakePrimitive(PrimitiveType.Cube, rock, pos, Vector3.one * s, info.Color, false);
                        chunk.transform.localRotation = Quaternion.Euler(r.Next(0, 90), r.Next(0, 90), r.Next(0, 90));
                    }
                    break;

                case BlockKind.Gem:
                    Color gemColor = block.Gem != null ? GemData.ToUnityColor(block.Gem.Color) : info.Color;
                    GameObject gem = MakePrimitive(PrimitiveType.Cube, rock, new Vector3(0f, 0f, -h), new Vector3(0.9f, 0.9f, 0.45f), gemColor, false);
                    gem.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    gem.AddComponent<Spinner>().Speed = new Vector3(0f, 0f, 40f);
                    MakePrimitive(PrimitiveType.Cube, rock, new Vector3(-0.2f, 0.25f, -h - 0.24f), new Vector3(0.15f, 0.15f, 0.05f), Color.white, false);
                    break;

                case BlockKind.Chest:
                    MakePrimitive(PrimitiveType.Cube, rock, new Vector3(0f, 0.45f, 0f), new Vector3(RockSize + 0.06f, 0.18f, RockSize + 0.06f), new Color32(255, 204, 60, 255), false);
                    MakePrimitive(PrimitiveType.Cube, rock, new Vector3(0f, -0.5f, 0f), new Vector3(RockSize + 0.06f, 0.18f, RockSize + 0.06f), new Color32(255, 204, 60, 255), false);
                    MakePrimitive(PrimitiveType.Cube, rock, new Vector3(0f, 0.15f, -h), new Vector3(0.42f, 0.55f, 0.12f), new Color32(255, 230, 120, 255), false);
                    break;

                case BlockKind.Tnt:
                    MakePrimitive(PrimitiveType.Cube, rock, Vector3.zero, new Vector3(RockSize + 0.06f, 0.65f, RockSize + 0.06f), new Color32(245, 240, 230, 255), false);
                    MakePrimitive(PrimitiveType.Cube, rock, new Vector3(0f, h + 0.25f, 0f), new Vector3(0.12f, 0.5f, 0.12f), new Color32(60, 50, 40, 255), false);
                    break;

                default:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (float)r.NextDouble() * 1.8f - 0.9f;
                        float b = (float)r.NextDouble() * 1.8f - 0.9f;
                        MakePrimitive(PrimitiveType.Cube, rock, i % 2 == 0 ? new Vector3(a, b, -h) : new Vector3(a, h, b), Vector3.one * (0.3f + (float)r.NextDouble() * 0.25f), Shade(rockColor, 0.85f + (float)r.NextDouble() * 0.3f), false);
                    }
                    break;
            }
        }

        private void PunchRock(float hpRatio, bool strong)
        {
            rockPunch = strong ? 1.6f : 1f;

            int stage = hpRatio < 0.25f ? 3 : (hpRatio < 0.5f ? 2 : (hpRatio < 0.75f ? 1 : 0));
            while (crackStage < stage && crackRoot != null)
            {
                crackStage++;
                for (int i = 0; i < 3; i++)
                {
                    float h = RockSize / 2f + 0.03f;
                    Vector3 pos = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.8f, 0.8f), -h);
                    GameObject crack = MakePrimitive(PrimitiveType.Cube, crackRoot, pos, new Vector3(Random.Range(0.5f, 1.2f), 0.06f, 0.04f), new Color32(20, 16, 14, 255), false);
                    crack.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 180f));
                }
            }
        }

        // ════════════════════════════════════════ 매 프레임 연출 ════════════════════════════════════════

        private void UpdateWorld(float dt)
        {
            RefreshTunnelColors();
            UpdatePickaxe(dt);

            if (rockPivot != null)
            {
                if (rockRise > 0f)
                {
                    rockRise = Mathf.Max(0f, rockRise - dt * 6f);
                    float t = 1f - rockRise;
                    float ease = 1f - (1f - t) * (1f - t);
                    rockPivot.localPosition = Vector3.Lerp(RockCenter + new Vector3(0f, -1.6f, 0f), RockCenter, ease);
                }
                else
                {
                    rockPivot.localPosition = RockCenter + new Vector3(0f, Mathf.Sin(Time.time * 2f) * 0.04f, 0f);
                }

                rockPunch = Mathf.Max(0f, rockPunch - dt * 9f);
                float baseScale = rockRise > 0f ? Mathf.Lerp(1f, 0.6f, rockRise) : 1f;
                float squash = 0.12f * rockPunch;
                rockPivot.localScale = new Vector3(baseScale * (1f + squash * 0.5f), baseScale * (1f - squash), baseScale * (1f + squash * 0.5f));
                rockPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 0.7f) * 4f, rockPunch * Random.Range(-3f, 3f));
            }

            // 광맥 칸: 생길 때 튀어나오고, 이벤트 중엔 반짝임
            for (int i = 0; i < veinTiles.Count; i++)
            {
                veinPop[i] = Mathf.Max(0f, veinPop[i] - dt * 4f);
                bool ore = vein.OreAt(i) != 0;
                float pulse = ore ? 0.04f * Mathf.Sin(Time.time * 8f + i) : 0f;
                veinTiles[i].localScale = Vector3.one * (0.9f + veinPop[i] * 0.25f + pulse);
                Vector3 center = VeinTileCenter(i);
                float outward = ore ? 0.12f : 0f;
                veinTiles[i].localPosition = center + new Vector3(center.x > 0f ? -outward : outward, 0f, 0f);
            }

            // 먼지
            foreach (Transform speck in dust)
            {
                Vector3 p = speck.localPosition;
                p.y += dt * (IsFever ? 1.8f : 0.35f);
                if (p.y > 2.2f) p = new Vector3(Random.Range(-1.8f, 1.8f), -1.5f, p.z);
                speck.localPosition = p;
            }

            // 드릴 · 일꾼 조수
            if (drillView != null)
            {
                drillPoke = Mathf.Max(0f, drillPoke - dt * 6f);
                drillView.localPosition = new Vector3(-1.7f + drillPoke * 0.25f, -1.0f, 2.2f);
            }

            helperPoke = Mathf.Max(0f, helperPoke - dt * 5f);
            for (int i = 0; i < helpers.Count; i++)
            {
                float hop = Mathf.Abs(Mathf.Sin(Time.time * 6f + i)) * 0.05f + helperPoke * 0.15f;
                helpers[i].localPosition = HelperBasePos(i) + new Vector3(0f, hop, 0f);
            }

            // 배경색 · 카메라 흔들림
            if (cam != null)
            {
                cam.backgroundColor = Color.Lerp(cam.backgroundColor, BackgroundColor, 1f - Mathf.Exp(-5f * Mathf.Max(dt, 0.016f)));
                Vector3 shake = Vector3.zero;
                if (shakeTimer > 0f)
                {
                    shakeTimer -= dt;
                    shake = Random.insideUnitSphere * shakePower * 0.5f;
                    if (shakeTimer <= 0f) shakePower = 0f;
                }
                cam.transform.position = CameraHome + shake;
            }
        }

        private void Shake(float time, float power)
        {
            shakeTimer = Mathf.Max(shakeTimer, time);
            shakePower = Mathf.Max(shakePower, power);
        }

        // ════════════════════════════════════════ 광차 (Queue 시각화) ════════════════════════════════════════

        private void UpdateCartView(float dt)
        {
            int[] waiting = cart.GetWaitingItems();
            int show = Mathf.Min(waiting.Length, 8);

            while (cartItemViews.Count < show)
            {
                GameObject item = MakePrimitive(PrimitiveType.Cube, worldRoot, new Vector3(RailX, FloorY + 0.2f, 3.4f), Vector3.one * 0.26f, Color.white, false);
                item.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                cartItemViews.Add(item.transform);
            }

            while (cartItemViews.Count > show)
            {
                Transform first = cartItemViews[0];    // 맨 앞(카메라 쪽)이 먼저 나감 = Dequeue
                cartItemViews.RemoveAt(0);
                Destroy(first.gameObject);
            }

            for (int i = 0; i < cartItemViews.Count; i++)
            {
                Transform item = cartItemViews[i];
                OreInfo info = catalog.Get(waiting[i]);
                if (info != null) item.GetComponent<Renderer>().sharedMaterial = GetMaterial(info.Color);
                Vector3 target = new Vector3(RailX, FloorY + 0.16f, 0.3f + i * 0.38f);
                item.localPosition = Vector3.Lerp(item.localPosition, target, 1f - Mathf.Exp(-10f * dt));
            }
        }

        // ════════════════════════════════════════ 드릴 · 일꾼 · 효과 ════════════════════════════════════════

        private void CreateDrillView()
        {
            if (drillView != null) return;
            drillView = new GameObject("AutoDrill").transform;
            drillView.SetParent(worldRoot, false);
            MakePrimitive(PrimitiveType.Cube, drillView, new Vector3(-0.3f, 0f, 0f), new Vector3(0.55f, 0.42f, 0.42f), new Color32(255, 196, 40, 255), false);
            MakePrimitive(PrimitiveType.Cube, drillView, new Vector3(-0.3f, 0f, -0.22f), new Vector3(0.3f, 0.1f, 0.02f), new Color32(40, 40, 40, 255), false);
            Transform bit = new GameObject("Bit").transform;
            bit.SetParent(drillView, false);
            bit.localPosition = new Vector3(0.15f, 0f, 0f);
            MakePrimitive(PrimitiveType.Cube, bit, Vector3.zero, new Vector3(0.35f, 0.22f, 0.22f), new Color32(200, 210, 220, 255), false);
            MakePrimitive(PrimitiveType.Cube, bit, new Vector3(0.24f, 0f, 0f), new Vector3(0.16f, 0.11f, 0.11f), new Color32(160, 170, 180, 255), false);
            bit.gameObject.AddComponent<Spinner>().Speed = new Vector3(900f, 0f, 0f);
            drillView.localRotation = Quaternion.Euler(0f, -25f, 0f);
        }

        private void DrillPoke()
        {
            drillPoke = 1f;
            SpawnDebris(RockCenter + new Vector3(-1.1f, -1.0f, -1.1f), new Color32(255, 220, 120, 255), 2);
        }

        private Vector3 HelperBasePos(int i)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            int slot = i / 2;
            return new Vector3(side * (0.5f + slot * 0.32f), FloorY + 0.28f, 1.7f + slot * 0.15f);
        }

        /// <summary>고용한 일꾼을 바위 앞에 작은 캐릭터로 세움</summary>
        private void AddHelperView(Color color)
        {
            Transform root = new GameObject("Helper").transform;
            root.SetParent(worldRoot, false);
            MakePrimitive(PrimitiveType.Capsule, root, Vector3.zero, new Vector3(0.26f, 0.22f, 0.26f), color, false);
            MakePrimitive(PrimitiveType.Cube, root, new Vector3(0f, 0.23f, 0f), new Vector3(0.28f, 0.08f, 0.28f), new Color32(250, 210, 60, 255), false);
            MakePrimitive(PrimitiveType.Cube, root, new Vector3(0f, 0.23f, -0.15f), new Vector3(0.08f, 0.05f, 0.03f), Color.white, false);
            helpers.Add(root);
            root.localPosition = HelperBasePos(helpers.Count - 1);
        }

        private void HelperPoke()
        {
            helperPoke = 1f;
        }

        private void SpawnDebris(Vector3 pos, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(0.06f, 0.16f);
                GameObject piece = MakePrimitive(PrimitiveType.Cube, null, pos + Random.insideUnitSphere * 0.25f, Vector3.one * size, color, false);
                Debris debris = piece.AddComponent<Debris>();
                debris.Velocity = new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(1.5f, 4.5f), Random.Range(-3f, -0.5f));
                debris.Life = Random.Range(0.45f, 0.8f);
            }
        }

        private void SpawnBlast(Vector3 pos)
        {
            GameObject flash = MakePrimitive(PrimitiveType.Sphere, null, pos + new Vector3(0f, 0f, -1.4f), Vector3.one * 0.4f, new Color32(255, 150, 40, 255), false);
            flash.AddComponent<BlastFlash>();
            SpawnDebris(pos, new Color32(255, 120, 40, 255), 14);
        }
    }
}
