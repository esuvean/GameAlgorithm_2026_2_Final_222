using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace DigRich
{
    /// <summary>
    /// 삽질부자 — 게임 전체를 관리하는 중심 스크립트.
    /// 땅(MineColumn 스택들), 광차(Queue), 창고(Dictionary), 보석함, 일꾼, 고지서를 모두 여기서 연결합니다.
    /// 화면(UI)은 DigRichGame.UI.cs 에 나눠 두었습니다.
    /// </summary>
    public sealed partial class DigRichGame : MonoBehaviour
    {
        // ───────── 설정값 ─────────
        public const int ColumnCount = 9;          // 땅 가로 칸 수
        public const int Depth = 160;              // 땅 깊이
        public const int PouchSize = 8;            // 보석함 칸 수
        public const int MaxWorkers = 8;
        public const long GoalMoney = 300000;      // 땅 대출 원금 = 엔딩 조건
        public const int MaxStrikes = 3;           // 연체 3번이면 파산

        private static readonly string[] PickaxeNames = { "나무 곡괭이", "구리 곡괭이", "철 곡괭이", "강철 곡괭이", "은 곡괭이", "황금 곡괭이" };
        private static readonly int[] PickaxePower = { 1, 3, 6, 12, 22, 40 };

        // ───────── 알고리즘 객체들 (교수님 코드) ─────────
        private readonly OreCatalog catalog = new OreCatalog();                       // 3강
        private readonly List<MineColumn> columns = new List<MineColumn>();          // 2강 Stack
        private readonly OreCart cart = new OreCart();                               // 2강 Queue
        private readonly ChainExplosion chain = new ChainExplosion();                // 4강
        private readonly IMinePathfinder pathfinder = new BfsMinePathfinder();       // 4·6강
        private readonly GemBestSetAdvisor gemAdvisor = new GemBestSetAdvisor(new GemSetEvaluator()); // 7·9강
        private readonly CrewSynergyCalculator synergyCalculator = new CrewSynergyCalculator();     // 10강
        private readonly WorkerTargetSelector targetSelector = new WorkerTargetSelector();          // 10강
        private readonly SmeltingPlanner smeltingPlanner = new SmeltingPlanner();     // 11강
        private readonly BottleneckAnalyzer bottleneckAnalyzer = new BottleneckAnalyzer(); // 11강
        private readonly BillScheduler billScheduler = new BillScheduler();          // 11강
        private readonly List<RecipeDefinition> recipes = new List<RecipeDefinition>();

        // ───────── 게임 상태 ─────────
        private long money;
        private int pickaxeTier;
        private int cartLevel = 1;
        private int dynamiteCount = 1;
        private int dynamiteBought;
        private bool dynamiteMode;
        private int maxDepth;
        private long totalEarned;
        private float gameTime;
        private bool started;
        private bool ended;

        private readonly Dictionary<int, int> warehouse = new Dictionary<int, int>();   // 광물 ID → 개수
        private readonly List<GemData> pouch = new List<GemData>();
        private readonly List<Worker> workers = new List<Worker>();
        private readonly Dictionary<CrewRace, int> hireCounts = new Dictionary<CrewRace, int>();
        private readonly List<Bill> bills = new List<Bill>();
        private readonly Queue<float> oreLoadTimes = new Queue<float>();   // 최근 30초 채굴 기록 (처리량 계산용 Queue)
        private float nextBillTime = 40f;
        private int billCount;
        private int strikes;
        private int nextTntKey = 1;
        private bool chainRunning;

        public CrewSynergyResult Synergy { get; private set; } = new CrewSynergyResult();
        public bool IsRunning => started && !ended;

        // ───────── 화면 ─────────
        private Camera cam;
        private Transform mineRoot;
        private Transform cartRoot;
        private float viewRow = 3f;
        private float targetViewRow = 3f;
        private float shakeTimer;
        private Shader blockShader;
        private readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();   // 색 → 재질 캐시 (Hash)
        private readonly Dictionary<int, BlockView> blockViews = new Dictionary<int, BlockView>(); // (열,깊이) → 블록 화면
        private readonly List<Transform> cartItemViews = new List<Transform>();

        // ════════════════════════════════════════ 시작 ════════════════════════════════════════

        private void Awake()
        {
            Application.targetFrameRate = 60;
            catalog.Initialize();
            chain.Initialize(ColumnCount);
            SetupRecipes();
            LoadShader();
            SetupCamera();
            EnsureEventSystem();
            GenerateMine();
            BuildWorld();
            BuildUI();
            RecalculateSynergy();
            AddLog("땅을 클릭해서 파 보세요!  흙·돌은 바로 돈, 광석은 광차를 타고 창고로 갑니다.");
        }

        /// <summary>[11강] 곡괭이 제작법 그래프</summary>
        private void SetupRecipes()
        {
            recipes.Clear();
            recipes.Add(new RecipeDefinition("구리괴", "구리", "석탄"));
            recipes.Add(new RecipeDefinition("철괴", "철", "석탄"));
            recipes.Add(new RecipeDefinition("강철", "철괴", "석탄", "석탄"));
            recipes.Add(new RecipeDefinition("은괴", "은", "석탄"));
            recipes.Add(new RecipeDefinition("금괴", "금", "석탄"));
            recipes.Add(new RecipeDefinition("구리 곡괭이", "구리괴", "구리괴", "석탄"));
            recipes.Add(new RecipeDefinition("철 곡괭이", "철괴", "철괴", "구리괴"));
            recipes.Add(new RecipeDefinition("강철 곡괭이", "강철", "강철", "철괴"));
            recipes.Add(new RecipeDefinition("은 곡괭이", "은괴", "은괴", "강철"));
            recipes.Add(new RecipeDefinition("황금 곡괭이", "금괴", "금괴", "금괴", "강철"));
        }

        private void LoadShader()
        {
            blockShader = Resources.Load<Shader>("DigRichBlock");
            if (blockShader == null) blockShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (blockShader == null) blockShader = Shader.Find("Sprites/Default");
        }

        private void SetupCamera()
        {
            cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            cam.orthographic = false;
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(140, 196, 236, 255);
            cam.rect = new Rect(0f, 0f, 0.64f, 1f);      // 오른쪽 36%는 UI 패널
            cam.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            UpdateCameraPosition(0f);
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
#if ENABLE_INPUT_SYSTEM
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }

        /// <summary>땅 만들기: 열마다 블록 목록을 만들고 Stack에 쌓습니다.</summary>
        private void GenerateMine()
        {
            columns.Clear();
            int seed = System.Environment.TickCount;

            for (int c = 0; c < ColumnCount; c++)
            {
                System.Random random = new System.Random(seed + c * 7919);
                List<BlockData> list = new List<BlockData>();

                for (int row = 1; row <= Depth; row++)
                {
                    int oreId = row == 1 ? OreCatalog.Dirt : catalog.PickBlockForRow(row, random);
                    OreInfo info = catalog.Get(oreId);
                    int hp = Mathf.Max(1, Mathf.CeilToInt(info.Hp * (1f + row / 30f)));
                    int price = Mathf.RoundToInt(info.Price * (1f + row / 40f));
                    BlockData block = new BlockData(oreId, row, hp, price);

                    if (info.Kind == BlockKind.Gem)
                    {
                        GemColor color = (GemColor)random.Next(4);
                        int maxGrade = Mathf.Min(14, 6 + row / 6);
                        block.Gem = new GemData(color, random.Next(2, maxGrade + 1));
                    }

                    list.Add(block);
                }

                columns.Add(new MineColumn(c, list));
            }
        }

        // ════════════════════════════════════════ 매 프레임 ════════════════════════════════════════

        private void Update()
        {
            float dt = Time.deltaTime;
            HandleInput();
            UpdateCameraPosition(dt);

            if (IsRunning)
            {
                gameTime += dt;
                UpdateCart(dt);
                UpdateBills();
            }

            UpdateCartView(dt);
            RefreshUI(dt);
        }

        private void HandleInput()
        {
            // 새 Input System / 예전 Input Manager 어느 쪽 프로젝트에서도 동작하도록 나눠서 읽습니다.
            float scroll;
            bool upHeld, downHeld, escPressed, clicked;
            Vector2 pointer;
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            scroll = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            pointer = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            upHeld = keyboard != null && (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed);
            downHeld = keyboard != null && (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
            escPressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            scroll = Input.mouseScrollDelta.y;
            clicked = Input.GetMouseButtonDown(0);
            pointer = Input.mousePosition;
            upHeld = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            downHeld = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            escPressed = Input.GetKeyDown(KeyCode.Escape);
#endif

            if (scroll > 0.01f) targetViewRow -= 1.5f;
            if (scroll < -0.01f) targetViewRow += 1.5f;
            if (upHeld) targetViewRow -= 12f * Time.deltaTime;
            if (downHeld) targetViewRow += 12f * Time.deltaTime;
            if (escPressed) dynamiteMode = false;

            if (!IsRunning || !clicked) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Ray ray = cam.ScreenPointToRay(pointer);
            if (!Physics.Raycast(ray, out RaycastHit hit, 200f)) return;

            BlockView view = hit.collider.GetComponentInParent<BlockView>();
            if (view == null) return;

            if (dynamiteMode)
            {
                UseDynamite(view.Column);
                return;
            }

            MineColumn column = columns[view.Column];
            if (view.Row != column.TopRow)
            {
                ShowFloatingText(view.transform.position, "맨 위부터!", UIKit.TextDim, 22);
                return;
            }

            HitColumn(view.Column, PickaxePower[pickaxeTier], true);
        }

        // ════════════════════════════════════════ 파기 ════════════════════════════════════════

        /// <summary>열의 맨 위 블록을 power만큼 때립니다. 부서지면 true.</summary>
        private bool HitColumn(int c, int power, bool byPlayer)
        {
            MineColumn column = columns[c];
            BlockData top = column.Peek();      // 스택 맨 위 확인
            if (top == null) return false;

            top.Hp -= power;
            if (blockViews.TryGetValue(CellKey(c, top.Row), out BlockView view) && view != null)
            {
                view.Punch((float)top.Hp / top.MaxHp);
            }

            if (top.Hp > 0) return false;

            BreakTop(c, byPlayer);
            return true;
        }

        /// <summary>맨 위 블록을 꺼내고(Pop) 보상을 줍니다.</summary>
        private void BreakTop(int c, bool byPlayer)
        {
            MineColumn column = columns[c];
            BlockData block = column.Pop();
            if (block == null) return;

            OreInfo info = catalog.Get(block.OreId);
            Vector3 pos = CellWorldPos(c, block.Row);

            int key = CellKey(c, block.Row);
            if (blockViews.TryGetValue(key, out BlockView view))
            {
                if (view != null) Destroy(view.gameObject);
                blockViews.Remove(key);
            }

            SpawnDebris(pos, info.Color);
            maxDepth = Mathf.Max(maxDepth, block.Row);

            switch (info.Kind)
            {
                case BlockKind.Dirt:
                case BlockKind.Stone:
                    AddMoney(block.Price);
                    ShowFloatingText(pos, "+" + block.Price + "원", UIKit.Gold, 24);
                    break;

                case BlockKind.Ore:
                    cart.Load(block.OreId);                 // 광차 대기열(Queue)에 싣기
                    oreLoadTimes.Enqueue(gameTime);
                    ShowFloatingText(pos, "+" + info.Name, info.Color, 26);
                    break;

                case BlockKind.Gem:
                    if (pouch.Count < PouchSize)
                    {
                        pouch.Add(block.Gem);
                        ShowFloatingText(pos, block.Gem.DisplayName + "!", GemData.ToUnityColor(block.Gem.Color), 26);
                    }
                    else
                    {
                        int quick = block.Gem.Grade * 20;
                        AddMoney(quick);
                        ShowFloatingText(pos, "보석함 꽉 참 +" + quick + "원", UIKit.Gold, 22);
                    }
                    break;

                case BlockKind.Tnt:
                    ShowFloatingText(pos, "쾅!", UIKit.Red, 34);
                    Detonate(c, nextTntKey++);
                    break;
            }

            if (byPlayer && block.Row + 1 > targetViewRow + 4f) targetViewRow = block.Row - 2f;

            EnsureColumnViews(c);
        }

        // ════════════════════════════════════════ 연쇄 폭발 (4강) ════════════════════════════════════════

        private void Detonate(int c, int tntKey)
        {
            SpawnBlast(CellWorldPos(c, columns[c].TopRow));
            shakeTimer = 0.25f;
            if (chain.Explode(c, tntKey) && !chainRunning)
            {
                StartCoroutine(RunChain());
            }
        }

        private IEnumerator RunChain()
        {
            chainRunning = true;
            int destroyed = 0;

            while (chain.PendingCount > 0)
            {
                yield return new WaitForSeconds(0.07f);
                BlastStep step = chain.ProcessNext();
                if (!step.Valid) break;

                MineColumn column = columns[step.ColumnId];
                if (column.IsEmpty) continue;

                BreakTop(step.ColumnId, false);   // 폭발은 단단함과 상관없이 한 칸을 부숨 (TNT면 또 Detonate → 큐에 이웃 추가)
                destroyed++;
            }

            if (chain.ExplosionCount > 1) AddLog("연쇄 폭발 " + chain.ExplosionCount + "번! 블록 " + destroyed + "개가 날아갔어요.");
            chain.EndChain();
            chainRunning = false;
        }

        private void UseDynamite(int c)
        {
            if (dynamiteCount <= 0)
            {
                dynamiteMode = false;
                return;
            }

            if (columns[c].IsEmpty) return;
            dynamiteCount--;
            if (dynamiteCount <= 0) dynamiteMode = false;
            AddLog((c + 1) + "번 열에 다이너마이트를 설치했어요!");
            Detonate(c, -(nextTntKey++));
        }

        // ════════════════════════════════════════ 광차 · 창고 (2강 Queue, 3강 Dictionary) ════════════════════════════════════════

        private void UpdateCart(float dt)
        {
            cart.ItemsPerSecond = (0.4f + cartLevel * 0.6f) * Synergy.CartSpeedMultiplier;

            if (cart.TryUnload(dt, out int oreId))
            {
                warehouse[oreId] = (warehouse.TryGetValue(oreId, out int count) ? count : 0) + 1;
            }

            while (oreLoadTimes.Count > 0 && gameTime - oreLoadTimes.Peek() > 30f)
            {
                oreLoadTimes.Dequeue();     // 30초 지난 기록은 버림
            }
        }

        private long WarehouseValue()
        {
            long total = 0;
            foreach (KeyValuePair<int, int> pair in warehouse)
            {
                OreInfo info = catalog.Get(pair.Key);
                if (info != null) total += (long)OreSellPrice(info) * pair.Value;
            }
            return total;
        }

        private int OreSellPrice(OreInfo info)
        {
            return Mathf.RoundToInt(info.Price * (1f + maxDepth / 80f));
        }

        private void SellWarehouse()
        {
            long value = WarehouseValue();
            if (value <= 0) return;
            warehouse.Clear();
            AddMoney(value);
            AddLog("창고 광석을 전부 팔았어요. +" + Format(value));
        }

        // ════════════════════════════════════════ 보석 (7·9강 백트래킹) ════════════════════════════════════════

        private GemSetResult BestGemSet()
        {
            return gemAdvisor.FindBest(pouch);
        }

        private long GemSetMoney(GemSetResult result)
        {
            return (long)result.Score * 8L;
        }

        private void SellBestGemSet()
        {
            GemSetResult best = BestGemSet();
            if (best.Gems.Count == 0) return;

            HashSet<int> soldIds = new HashSet<int>();
            foreach (GemData gem in best.Gems) soldIds.Add(gem.Id);
            pouch.RemoveAll(gem => soldIds.Contains(gem.Id));

            long value = GemSetMoney(best);
            AddMoney(value);
            AddLog("[" + GemSetResult.RankName(best.Rank) + "] 세트 판매! +" + Format(value) + "  (" + gemAdvisor.SearchedCount + "가지 조합 중 최고)");
        }

        // ════════════════════════════════════════ 제작 (11강 DFS) ════════════════════════════════════════

        private bool HasNextPickaxe => pickaxeTier + 1 < PickaxeNames.Length;
        private string NextPickaxeName => HasNextPickaxe ? PickaxeNames[pickaxeTier + 1] : "";

        private bool CanCraft(Dictionary<string, int> needs)
        {
            foreach (KeyValuePair<string, int> need in needs)
            {
                if (!catalog.TryFindByName(need.Key, out OreInfo info)) return false;
                int have = warehouse.TryGetValue(info.Id, out int count) ? count : 0;
                if (have < need.Value) return false;
            }
            return true;
        }

        private void CraftNextPickaxe()
        {
            if (!HasNextPickaxe) return;
            string target = NextPickaxeName;
            Dictionary<string, int> needs = smeltingPlanner.CountRawNeeds(target, recipes);
            if (!CanCraft(needs))
            {
                AddLog("광석이 부족해요. 창고를 확인하세요.");
                return;
            }

            foreach (KeyValuePair<string, int> need in needs)
            {
                catalog.TryFindByName(need.Key, out OreInfo info);
                warehouse[info.Id] -= need.Value;
                if (warehouse[info.Id] <= 0) warehouse.Remove(info.Id);
            }

            ProductionPlan plan = smeltingPlanner.BuildPlan(target, recipes);
            pickaxeTier++;
            AddLog(target + " 완성! 파워 " + PickaxePower[pickaxeTier] + "  (제작 " + plan.Steps.Count + "단계)");
        }

        // ════════════════════════════════════════ 상점 ════════════════════════════════════════

        private long CartUpgradeCost => (long)(150 * Mathf.Pow(1.7f, cartLevel - 1));
        private long DynamiteCost => (long)(80 * Mathf.Pow(1.25f, dynamiteBought));

        private void BuyCartUpgrade()
        {
            long cost = CartUpgradeCost;
            if (money < cost) return;
            money -= cost;
            cartLevel++;
            AddLog("광차 Lv" + cartLevel + "! 더 빨리 실어 나릅니다.");
        }

        private void BuyDynamite()
        {
            long cost = DynamiteCost;
            if (money < cost) return;
            money -= cost;
            dynamiteCount++;
            dynamiteBought++;
        }

        private void ToggleDynamiteMode()
        {
            if (dynamiteCount <= 0) return;
            dynamiteMode = !dynamiteMode;
        }

        private void PayOffLoan()
        {
            if (money < GoalMoney || ended) return;
            money -= GoalMoney;
            ended = true;
            ShowEnding(true);
        }

        // ════════════════════════════════════════ 일꾼 (4강 BFS, 10강 시너지·타겟) ════════════════════════════════════════

        private struct CrewType
        {
            public CrewRace Race;
            public CrewJob Job;
            public string Name;
            public long BaseCost;
            public int Wage;
            public float Power;
            public float Speed;
            public Color Color;
        }

        private static readonly CrewType[] CrewTypes =
        {
            new CrewType { Race = CrewRace.Human, Job = CrewJob.Digger, Name = "인간 광부", BaseCost = 120, Wage = 12, Power = 1f, Speed = 2.6f, Color = new Color32(80, 150, 230, 255) },
            new CrewType { Race = CrewRace.Dwarf, Job = CrewJob.Digger, Name = "드워프", BaseCost = 450, Wage = 35, Power = 2f, Speed = 2.2f, Color = new Color32(200, 90, 60, 255) },
            new CrewType { Race = CrewRace.Mole, Job = CrewJob.Runner, Name = "두더지", BaseCost = 800, Wage = 45, Power = 1.5f, Speed = 4.5f, Color = new Color32(120, 96, 84, 255) },
            new CrewType { Race = CrewRace.Robot, Job = CrewJob.Runner, Name = "채굴 로봇", BaseCost = 2400, Wage = 110, Power = 3f, Speed = 2f, Color = new Color32(170, 180, 196, 255) },
        };

        private static readonly string[] CrewFirstNames = { "철수", "영희", "민수", "지수", "도윤", "서아", "하준", "유나", "건우", "소율", "태오", "다온" };

        private long HireCost(int typeIndex)
        {
            int hired = hireCounts.TryGetValue(CrewTypes[typeIndex].Race, out int n) ? n : 0;
            return (long)(CrewTypes[typeIndex].BaseCost * Mathf.Pow(1.35f, hired));
        }

        private void Hire(int typeIndex)
        {
            if (workers.Count >= MaxWorkers) return;
            long cost = HireCost(typeIndex);
            if (money < cost) return;
            money -= cost;

            CrewType type = CrewTypes[typeIndex];
            hireCounts[type.Race] = (hireCounts.TryGetValue(type.Race, out int n) ? n : 0) + 1;

            GameObject root = new GameObject("Worker");
            root.transform.SetParent(mineRoot, false);
            Worker worker = root.AddComponent<Worker>();
            worker.CrewName = type.Name + " " + CrewFirstNames[workers.Count % CrewFirstNames.Length];
            worker.Race = type.Race;
            worker.Job = type.Job;
            worker.Wage = type.Wage;
            worker.BasePower = type.Power;
            worker.MoveSpeed = type.Speed;

            Transform body = BuildWorkerBody(root.transform, type);
            int startColumn = Random.Range(0, ColumnCount);
            worker.Init(this, new GridPosition(startColumn, 0), body);
            workers.Add(worker);

            RecalculateSynergy();
            AddLog(worker.CrewName + " 고용! (월급 " + worker.Wage + "원)");
        }

        private Transform BuildWorkerBody(Transform root, CrewType type)
        {
            Transform body = new GameObject("Body").transform;
            body.SetParent(root, false);

            GameObject capsule = MakePrimitive(PrimitiveType.Capsule, body, new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.36f, 0.42f), type.Color, false);
            capsule.name = "Capsule";
            MakePrimitive(PrimitiveType.Cube, body, new Vector3(0f, 0.36f, 0f), new Vector3(0.46f, 0.12f, 0.46f), new Color32(250, 210, 60, 255), false);     // 안전모
            MakePrimitive(PrimitiveType.Cube, body, new Vector3(0f, 0.36f, -0.24f), new Vector3(0.12f, 0.08f, 0.04f), Color.white, false);                  // 헤드램프
            MakePrimitive(PrimitiveType.Cube, body, new Vector3(0.26f, 0.02f, -0.1f), new Vector3(0.06f, 0.42f, 0.06f), new Color32(120, 80, 40, 255), false); // 곡괭이 자루
            return body;
        }

        private void RecalculateSynergy()
        {
            List<CrewSnapshot> snapshots = new List<CrewSnapshot>();
            foreach (Worker worker in workers)
            {
                snapshots.Add(new CrewSnapshot(worker.CrewName, worker.Race, worker.Job, true));
            }
            Synergy = synergyCalculator.Calculate(snapshots);
        }

        private int TotalWages()
        {
            int total = 0;
            foreach (Worker worker in workers) total += worker.Wage;
            return Mathf.RoundToInt(total * Synergy.WageMultiplier);
        }

        /// <summary>일꾼이 쉬고 있을 때 호출: 목표 열 고르기(10강) → BFS 길찾기(4강)</summary>
        public void AssignWorkerTarget(Worker worker)
        {
            List<ColumnCandidate> candidates = new List<ColumnCandidate>();

            for (int c = 0; c < ColumnCount; c++)
            {
                BlockData top = columns[c].Peek();
                if (top == null) continue;

                bool takenByOther = false;
                foreach (Worker other in workers)
                {
                    if (other != worker && other.TargetColumn == c) takenByOther = true;
                }

                int distance = worker.Cell.X == c
                    ? Mathf.Abs(worker.Cell.Y - columns[c].DugCount)
                    : worker.Cell.Y + Mathf.Abs(worker.Cell.X - c) + columns[c].DugCount;

                candidates.Add(new ColumnCandidate(c, BlockValue(top), distance, top.Hp, !takenByOther));
            }

            int target = targetSelector.SelectTarget(candidates);
            if (target < 0) return;

            GridPosition goal = new GridPosition(target, columns[target].DugCount);
            int height = MaxDugCount() + 1;
            List<GridPosition> blocked = new List<GridPosition>();
            for (int x = 0; x < ColumnCount; x++)
            {
                for (int y = columns[x].DugCount + 1; y < height; y++)
                {
                    blocked.Add(new GridPosition(x, y));
                }
            }

            PathSearchResult result = pathfinder.FindPath(ColumnCount, height, worker.Cell, goal, blocked);
            if (!result.Found) return;

            worker.StartPath(result.Path, target);
        }

        /// <summary>일꾼의 곡괭이질. 블록이 부서지면 true</summary>
        public bool WorkerHit(Worker worker, int c)
        {
            float power = worker.BasePower * (1f + pickaxeTier * 0.5f) * Synergy.MinePowerMultiplier;
            return HitColumn(c, Mathf.Max(1, Mathf.RoundToInt(power)), false);
        }

        /// <summary>목표 블록 가치 (일꾼이 비싼 블록을 먼저 노리도록). TNT는 마지막 순위</summary>
        private int BlockValue(BlockData block)
        {
            OreInfo info = catalog.Get(block.OreId);
            switch (info.Kind)
            {
                case BlockKind.Ore: return OreSellPrice(info);
                case BlockKind.Gem: return block.Gem != null ? block.Gem.Grade * 40 : 100;
                case BlockKind.Tnt: return -1;
                default: return block.Price;
            }
        }

        private int MaxDugCount()
        {
            int max = 0;
            foreach (MineColumn column in columns) max = Mathf.Max(max, column.DugCount);
            return max;
        }

        public bool IsOpenCell(GridPosition cell)
        {
            if (cell.X < 0 || cell.X >= ColumnCount || cell.Y < 0) return false;
            return cell.Y <= columns[cell.X].DugCount;
        }

        public bool IsStandingAboveTop(GridPosition cell, int c)
        {
            if (c < 0 || c >= ColumnCount) return false;
            MineColumn column = columns[c];
            return !column.IsEmpty && cell.X == c && cell.Y == column.DugCount;
        }

        // ════════════════════════════════════════ 고지서 (11강 OrderScheduler) ════════════════════════════════════════

        private void UpdateBills()
        {
            if (gameTime >= nextBillTime)
            {
                IssueBill();
                nextBillTime = gameTime + 45f;
            }

            // 마감이 지난 고지서 → 연체 (돈 압류)
            for (int i = bills.Count - 1; i >= 0; i--)
            {
                Bill bill = bills[i];
                if (gameTime <= bill.Deadline) continue;

                bills.RemoveAt(i);
                strikes++;
                long seized = System.Math.Min(money, bill.Amount);
                money -= seized;
                AddLog("<color=#ff7060>연체!</color> " + bill.Title + " — " + Format(seized) + " 압류 (연체 " + strikes + "/" + MaxStrikes + ")");
                shakeTimer = 0.3f;

                if (strikes >= MaxStrikes)
                {
                    ended = true;
                    ShowEnding(false);
                    return;
                }
            }
        }

        private void IssueBill()
        {
            int n = billCount;
            billCount++;
            float deadline = gameTime + 75f;

            int type = n % 3;
            if (type == 1 && workers.Count == 0) type = 2;

            Bill bill;
            if (type == 0)
                bill = new Bill(billCount, "땅 대출 이자", 3, deadline, (long)(40 * Mathf.Pow(1.3f, n)));
            else if (type == 1)
                bill = new Bill(billCount, "일꾼 월급", 2, deadline, TotalWages() * 3L);
            else
                bill = new Bill(billCount, "장비 할부금", 1, deadline, (long)(25 * Mathf.Pow(1.28f, n)) + pickaxeTier * 40L);

            bills.Add(bill);
            AddLog("고지서 도착: " + bill.Title + " " + Format(bill.Amount) + " (75초 안에)");
        }

        /// <summary>스케줄러가 고른 고지서를 냅니다.</summary>
        private void PayNextBill()
        {
            int id = billScheduler.SelectNextBill(bills);
            Bill bill = bills.Find(b => b.Id == id);
            if (bill == null) return;

            if (money < bill.Amount)
            {
                AddLog("돈이 부족해요! " + bill.Title + "는 " + Format(bill.Amount) + " 필요");
                return;
            }

            money -= bill.Amount;
            bills.Remove(bill);
            AddLog(bill.Title + " 납부 완료 -" + Format(bill.Amount));
        }

        // ════════════════════════════════════════ 병목 (11강) ════════════════════════════════════════

        private string FindBottleneck(out float digPerMin, out float cartPerMin)
        {
            digPerMin = oreLoadTimes.Count * 2f;          // 최근 30초 × 2 = 분당
            cartPerMin = cart.ItemsPerSecond * 60f;

            List<MachineSnapshot> machines = new List<MachineSnapshot>
            {
                new MachineSnapshot("1_dig", "채굴", digPerMin > 0f ? 60f / digPerMin : 9999f, true),
                new MachineSnapshot("2_cart", "광차", 1f / cart.ItemsPerSecond, true),
            };
            return bottleneckAnalyzer.FindBottleneck(machines);
        }

        // ════════════════════════════════════════ 공용 ════════════════════════════════════════

        private void AddMoney(long amount)
        {
            money += amount;
            totalEarned += amount;
        }

        public static string Format(long value) => value.ToString("N0") + "원";

        private static int CellKey(int column, int row) => column * 1000 + row;

        private void StartGame()
        {
            started = true;
            if (titlePanel != null) titlePanel.SetActive(false);
        }
    }
}
