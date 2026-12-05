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
    /// · 1인칭 갱도: 눈앞의 큰 바위 = 메인 갱도(Stack)의 맨 위 블록. 곡괭이로 부수면 다음 블록이 올라옵니다.
    /// · 이벤트 「광맥 러시」: 양쪽 벽에 광석이 번지고(4강 확산), 클릭하면 이어진 광석을 BFS로 한 번에 캡니다(6강).
    /// 3D 화면은 DigRichGame.World.cs, UI는 DigRichGame.UI.cs, 이벤트는 DigRichGame.Event.cs 에 있습니다.
    /// </summary>
    public sealed partial class DigRichGame : MonoBehaviour
    {
        // ───────── 설정값 ─────────
        public const int ShaftDepth = 400;          // 메인 갱도 깊이
        public const int PouchSize = 8;
        public const int MaxWorkers = 8;
        public const long GoalMoney = 300000;
        public const int MaxStrikes = 3;
        public const int FeverCombo = 40;
        public const float FeverSeconds = 8f;
        public const int BlastSize = 3;             // 다이너마이트·TNT 한 번에 부수는 칸 수

        private static readonly string[] PickaxeNames = { "나무 곡괭이", "구리 곡괭이", "철 곡괭이", "강철 곡괭이", "은 곡괭이", "황금 곡괭이" };
        private static readonly int[] PickaxeMult = { 1, 2, 4, 8, 15, 30 };
        private static readonly Color[] PickaxeColors =
        {
            new Color32(170, 120, 70, 255), new Color32(214, 118, 62, 255), new Color32(206, 196, 186, 255),
            new Color32(120, 150, 180, 255), new Color32(220, 232, 244, 255), new Color32(255, 204, 40, 255)
        };

        private static readonly string[] LayerNames = { "표토층", "암석층", "광맥층", "심층 암반", "용암 지대", "지구 핵" };
        private static readonly int[] LayerRows = { 1, 8, 20, 35, 60, 100 };
        private static readonly Color[] LayerColors =
        {
            new Color32(120, 86, 60, 255), new Color32(74, 76, 92, 255), new Color32(58, 50, 84, 255),
            new Color32(32, 30, 54, 255), new Color32(110, 34, 22, 255), new Color32(54, 18, 80, 255)
        };

        private static readonly string[] RankNames = { "동네 삽질꾼", "광산 인턴", "광부", "광산 반장", "광산 사장", "광산 재벌", "땅부자" };
        private static readonly long[] RankMoney = { 0, 300, 2000, 10000, 40000, 120000, 300000 };

        // ───────── 알고리즘 객체들 (교수님 코드) ─────────
        private readonly OreCatalog catalog = new OreCatalog();                       // 3강
        private MineColumn shaft;                                                     // 2강 Stack (메인 갱도)
        private readonly OreCart cart = new OreCart();                               // 2강 Queue
        private readonly ChainExplosion shaftChain = new ChainExplosion();           // 4강 (메인 갱도)
        private readonly VeinNetwork vein = new VeinNetwork();                       // 4강 확산 + 6강 BFS (이벤트)
        private readonly GemBestSetAdvisor gemAdvisor = new GemBestSetAdvisor(new GemSetEvaluator()); // 7·9강
        private readonly CrewSynergyCalculator synergyCalculator = new CrewSynergyCalculator();     // 10강
        private readonly WorkerTargetSelector targetSelector = new WorkerTargetSelector();          // 10강
        private readonly SmeltingPlanner smeltingPlanner = new SmeltingPlanner();     // 11강
        private readonly BottleneckAnalyzer bottleneckAnalyzer = new BottleneckAnalyzer(); // 11강
        private readonly BillScheduler billScheduler = new BillScheduler();          // 11강
        private readonly List<RecipeDefinition> recipes = new List<RecipeDefinition>();

        // ───────── 성장 상태 ─────────
        private long money;
        private long totalEarned;
        private int pickaxeTier;
        private int sharpenLevel;
        private int critLevel;
        private int drillLevel;
        private int goldLevel;
        private int cartLevel = 1;
        private int rankIndex;
        private int layerIndex;
        private int maxDepth;

        // 아이템
        private int dynamiteCount = 2;
        private int magnetCount;
        private int coffeeCount = 1;
        private int dynamiteBought;
        private int magnetBought;
        private int coffeeBought;

        // 콤보 · 피버
        private int combo;
        private float comboTimer;
        private float feverTimer;
        public bool IsFever => feverTimer > 0f;

        private float gameTime;
        private bool started;
        private bool ended;

        private readonly Dictionary<int, int> warehouse = new Dictionary<int, int>();
        private readonly List<GemData> pouch = new List<GemData>();
        private readonly List<Worker> workers = new List<Worker>();
        private readonly Dictionary<CrewRace, int> hireCounts = new Dictionary<CrewRace, int>();
        private readonly List<Bill> bills = new List<Bill>();
        private readonly Queue<float> oreLoadTimes = new Queue<float>();
        private readonly Queue<float> incomeTimes = new Queue<float>();
        private readonly Queue<long> incomeAmounts = new Queue<long>();
        private long incomeWindowSum;
        private float nextBillTime = 60f;
        private int billCount;
        private int strikes;
        private int nextTntKey = 1;
        private bool shaftChainRunning;
        private float drillTimer;
        private float alarmTimer;

        public CrewSynergyResult Synergy { get; private set; } = new CrewSynergyResult();
        public bool IsRunning => started && !ended;

        private SoundBank sound;
        private Camera cam;

        // ════════════════════════════════════════ 시작 ════════════════════════════════════════

        private void Awake()
        {
            Application.targetFrameRate = 60;
            catalog.Initialize();
            shaftChain.InitializeShaft(BlastSize);
            InitializeEvent();
            SetupRecipes();
            LoadShader();
            SetupCamera();
            EnsureEventSystem();
            sound = gameObject.AddComponent<SoundBank>();
            GenerateShaft();
            BuildWorld();
            BuildUI();
            RecalculateSynergy();
            RefreshRock(false);
            AddLog("가운데 바위를 클릭해서 부숴 보세요!");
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
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BackgroundColor;
            cam.rect = new Rect(0f, 0f, 0.64f, 1f);
            cam.transform.position = CameraHome;
            cam.transform.rotation = Quaternion.Euler(3f, 0f, 0f);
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

        private BlockData MakeBlock(int row, System.Random random, bool forceDirt)
        {
            int oreId = forceDirt ? OreCatalog.Dirt : catalog.PickBlockForRow(row, random);
            OreInfo info = catalog.Get(oreId);
            int hp = Mathf.Max(1, Mathf.RoundToInt(info.Hp * (1f + row / 25f)));
            int price = Mathf.RoundToInt(info.Price * (1f + row / 30f));
            BlockData block = new BlockData(oreId, row, hp, price);

            if (info.Kind == BlockKind.Gem)
            {
                GemColor color = (GemColor)random.Next(4);
                int maxGrade = Mathf.Min(14, 6 + row / 5);
                block.Gem = new GemData(color, random.Next(2, maxGrade + 1));
            }
            return block;
        }

        /// <summary>메인 갱도: 위(얕은 곳)부터 아래까지 블록을 만들고 Stack에 쌓습니다.</summary>
        private void GenerateShaft()
        {
            System.Random random = new System.Random(System.Environment.TickCount);
            List<BlockData> list = new List<BlockData>();
            for (int row = 1; row <= ShaftDepth; row++)
            {
                list.Add(MakeBlock(row, random, row <= 2));
            }
            shaft = new MineColumn(0, list);
        }

        // ════════════════════════════════════════ 매 프레임 ════════════════════════════════════════

        private void Update()
        {
            float dt = Time.deltaTime;
            HandleInput();

            if (IsRunning)
            {
                gameTime += dt;
                UpdateCombo(dt);
                UpdateDrill(dt);
                UpdateCrew(dt);
                UpdateEvent(dt);
                UpdateCart(dt);
                UpdateBills(dt);
                UpdateIncome();
            }

            UpdateWorld(dt);
            UpdateCartView(dt);
            RefreshUI(dt);
        }

        private void HandleInput()
        {
            bool clicked, cheatPressed, key1, key2, key3;
            Vector2 pointer;
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            pointer = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            cheatPressed = keyboard != null && keyboard.f1Key.wasPressedThisFrame;
            key1 = keyboard != null && keyboard.digit1Key.wasPressedThisFrame;
            key2 = keyboard != null && keyboard.digit2Key.wasPressedThisFrame;
            key3 = keyboard != null && keyboard.digit3Key.wasPressedThisFrame;
            bool space = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
#else
            clicked = Input.GetMouseButtonDown(0);
            pointer = Input.mousePosition;
            cheatPressed = Input.GetKeyDown(KeyCode.F1);
            key1 = Input.GetKeyDown(KeyCode.Alpha1);
            key2 = Input.GetKeyDown(KeyCode.Alpha2);
            key3 = Input.GetKeyDown(KeyCode.Alpha3);
            bool space = Input.GetKeyDown(KeyCode.Space);
#endif

            if (!IsRunning) return;

            if (cheatPressed)
            {
                AddMoney(1000);
                AddLog("[시연용] F1 +1,000원");
                sound.Play(sound.Coin);
            }
            if (key1) UseDynamite();
            if (key2) UseMagnet();
            if (key3) UseCoffee();
            if (space)
            {
                SwingPickaxe();
                PlayerHit(RockCenter + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(-0.7f, 0.7f), -RockSize * 0.55f));
            }

            if (!clicked) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            Ray ray = cam.ScreenPointToRay(pointer);
            if (!Physics.Raycast(ray, out RaycastHit hit, 200f)) return;

            VeinTileTag tile = hit.collider.GetComponentInParent<VeinTileTag>();
            if (tile != null)
            {
                SwingPickaxe();
                ClickVein(tile.Cell);
                return;
            }

            if (hit.collider.GetComponentInParent<RockTag>() == null) return;
            SwingPickaxe();
            PlayerHit(hit.point);
        }

        // ════════════════════════════════════════ 클릭 · 콤보 · 피버 ════════════════════════════════════════

        public int ClickPower => (1 + sharpenLevel) * PickaxeMult[pickaxeTier];
        public float CritChance => Mathf.Min(0.5f, critLevel * 0.05f);
        public float ComboMultiplier => 1f + Mathf.Min(combo, FeverCombo) / (float)FeverCombo;
        public float GoldMultiplier => 1f + goldLevel * 0.25f;

        private void PlayerHit(Vector3 hitPoint)
        {
            if (shaft.IsEmpty) return;

            combo++;
            comboTimer = 1.2f;

            bool crit = Random.value < CritChance;
            int damage = ClickPower * (IsFever ? 3 : 1) * (crit ? 5 : 1);

            if (crit)
            {
                ShowWorldText(hitPoint, "치명타! " + damage, new Color32(255, 140, 40, 255), 46, 0.8f);
                sound.Play(sound.Crit, 0.8f);
                Shake(0.14f, 0.14f);
            }
            else
            {
                ShowWorldText(hitPoint, damage.ToString(), Color.white, 32, 0.55f);
                sound.Play(sound.Hit, 0.6f, 0.15f);
            }

            SpawnDebris(hitPoint, CurrentRockColor(), crit ? 7 : 3);
            HitShaft(damage, true, crit);

            if (combo > 0 && combo % FeverCombo == 0 && !IsFever) StartFever(FeverSeconds);
        }

        private void UpdateCombo(float dt)
        {
            if (comboTimer > 0f)
            {
                comboTimer -= dt;
                if (comboTimer <= 0f) combo = 0;
            }

            if (feverTimer > 0f)
            {
                feverTimer -= dt;
                if (feverTimer <= 0f) AddLog("피버 끝!");
            }
        }

        private void StartFever(float seconds)
        {
            bool already = IsFever;
            feverTimer = Mathf.Max(feverTimer, seconds);
            if (already) return;
            ShowBanner("FEVER!", "클릭 파워 ×3 · 수입 ×2", UIKit.Gold);
            sound.Play(sound.Fever, 0.9f, 0f);
            Shake(0.25f, 0.15f);
        }

        // ════════════════════════════════════════ 메인 갱도 (가운데 바위) ════════════════════════════════════════

        /// <summary>바위(스택 맨 위)를 power만큼 때립니다. 부서지면 true.</summary>
        private bool HitShaft(int power, bool byPlayer, bool strong = false)
        {
            BlockData top = shaft.Peek();       // 스택 맨 위 = 지금 보이는 바위
            if (top == null) return false;

            top.Hp -= power;
            PunchRock((float)top.Hp / top.MaxHp, strong);
            if (top.Hp > 0) return false;

            BreakShaft(byPlayer);
            return true;
        }

        /// <summary>바위를 꺼내고(Pop) 보상 → 다음 블록이 올라옵니다.</summary>
        private void BreakShaft(bool byPlayer)
        {
            BlockData block = shaft.Pop();
            if (block == null) return;

            OreInfo info = catalog.Get(block.OreId);
            Vector3 pos = RockCenter + new Vector3(0f, 0.3f, -1.6f);

            SpawnDebris(RockCenter, info.Color, 16);
            Shake(0.1f, 0.1f);
            sound.Play(sound.Break, 0.8f);
            GrantBlockReward(block, info, pos, byPlayer, true);

            if (block.Row > maxDepth)
            {
                maxDepth = block.Row;
                CheckLayer();
            }

            RefreshRock(true);
        }

        /// <summary>블록 종류별 보상 (메인 갱도·일꾼 광산 공통)</summary>
        private void GrantBlockReward(BlockData block, OreInfo info, Vector3 pos, bool comboApplies, bool showEffects)
        {
            switch (info.Kind)
            {
                case BlockKind.Dirt:
                case BlockKind.Stone:
                    Earn(block.Price, pos, showEffects, comboApplies);
                    break;

                case BlockKind.Ore:
                    cart.Load(block.OreId);                 // 광차 대기열(Queue)에 싣기
                    oreLoadTimes.Enqueue(gameTime);
                    if (showEffects)
                    {
                        ShowWorldText(pos, "+" + info.Name, Color.Lerp(info.Color, Color.white, 0.5f), 40, 1f);
                        sound.Play(sound.Ore, 0.7f);
                    }
                    break;

                case BlockKind.Gem:
                    if (pouch.Count < PouchSize)
                    {
                        pouch.Add(block.Gem);
                        if (showEffects) ShowBanner(block.Gem.DisplayName + "!", "보석함에 넣었어요 · 보석 탭에서 세트로 팔기", GemData.ToUnityColor(block.Gem.Color));
                    }
                    else
                    {
                        Earn(block.Gem.Grade * 30, pos, showEffects, false);
                    }
                    sound.Play(sound.Gem, showEffects ? 0.9f : 0.3f, 0f);
                    break;

                case BlockKind.Chest:
                    OpenChest(pos, block.Row, showEffects);
                    break;

                case BlockKind.Tnt:
                    if (showEffects)
                    {
                        ShowWorldText(pos, "쾅!", UIKit.Red, 60, 0.8f);
                        DetonateShaft(nextTntKey++);
                    }
                    break;
            }
        }

        /// <summary>보물상자: 무작위 보상</summary>
        private void OpenChest(Vector3 pos, int row, bool showEffects)
        {
            if (showEffects)
            {
                sound.Play(sound.Chest, 0.9f, 0f);
                Shake(0.15f, 0.1f);
            }

            int roll = Random.Range(0, 5);
            switch (roll)
            {
                case 0:
                case 1:
                    long bonus = 50 + row * row * 3L;
                    long got = Earn(bonus, pos, showEffects, false);
                    ShowBanner("보물상자!", "돈 꾸러미 +" + Format(got), UIKit.Gold);
                    break;
                case 2:
                    dynamiteCount += 2;
                    ShowBanner("보물상자!", "다이너마이트 +2", UIKit.Red);
                    break;
                case 3:
                    coffeeCount += 1;
                    ShowBanner("보물상자!", "황금 커피 +1", UIKit.Gold);
                    break;
                default:
                    magnetCount += 1;
                    ShowBanner("보물상자!", "광석 자석 +1", UIKit.Blue);
                    break;
            }
        }

        // ════════════════════════════════════════ 돈 ════════════════════════════════════════

        private long ApplyGold(long amount) => (long)Mathf.Round(amount * GoldMultiplier);

        /// <summary>번 돈: 황금 손 × 콤보 × 피버 배율 적용 + 동전 연출</summary>
        private long Earn(long baseAmount, Vector3 worldPos, bool showEffects, bool comboApplies)
        {
            float mult = GoldMultiplier;
            if (comboApplies) mult *= ComboMultiplier;
            if (IsFever) mult *= 2f;
            long amount = (long)Mathf.Max(1f, Mathf.Round(baseAmount * mult));
            AddMoney(amount);

            if (showEffects)
            {
                ShowWorldText(worldPos + new Vector3(0f, 0.5f, 0f), "+" + Format(amount), UIKit.Gold, 38, 1f);
                SpawnCoins(worldPos, amount);
            }
            return amount;
        }

        private void AddMoney(long amount)
        {
            money += amount;
            totalEarned += amount;
            incomeTimes.Enqueue(gameTime);
            incomeAmounts.Enqueue(amount);
            incomeWindowSum += amount;
            CheckRank();
        }

        private bool Spend(long cost)
        {
            if (money < cost)
            {
                sound.Play(sound.Error, 0.6f, 0f);
                return false;
            }
            money -= cost;
            sound.Play(sound.Buy, 0.7f);
            return true;
        }

        private void UpdateIncome()
        {
            while (incomeTimes.Count > 0 && gameTime - incomeTimes.Peek() > 5f)
            {
                incomeTimes.Dequeue();
                incomeWindowSum -= incomeAmounts.Dequeue();
            }
        }

        private float IncomePerSecond => incomeWindowSum / 5f;

        // ════════════════════════════════════════ 성장: 지층 · 등급 ════════════════════════════════════════

        private void CheckLayer()
        {
            int newLayer = layerIndex;
            for (int i = 0; i < LayerRows.Length; i++)
            {
                if (maxDepth >= LayerRows[i]) newLayer = i;
            }

            if (newLayer <= layerIndex) return;

            layerIndex = newLayer;
            long reward = ApplyGold(50L * (long)Mathf.Pow(5f, layerIndex));
            AddMoney(reward);
            ShowBanner("새 지층! " + LayerNames[layerIndex], "발견 보상 +" + Format(reward), UIKit.Green);
            sound.Play(sound.LevelUp, 0.9f, 0f);
        }

        private void CheckRank()
        {
            if (rankIndex + 1 >= RankNames.Length) return;
            if (totalEarned < RankMoney[rankIndex + 1]) return;

            rankIndex++;
            ShowBanner("등급 UP!", RankNames[rankIndex], UIKit.Gold);
            if (sound != null) sound.Play(sound.LevelUp, 0.9f, 0f);
        }

        // ════════════════════════════════════════ 연쇄 폭발 (4강) ════════════════════════════════════════

        /// <summary>메인 갱도 폭발: 아래 3칸을 큐에 넣고 차례로 부숨. 그 안에 TNT가 또 있으면 연쇄.</summary>
        private void DetonateShaft(int tntKey)
        {
            SpawnBlast(RockCenter);
            Shake(0.4f, 0.3f);
            sound.Play(sound.Explosion, 1f);
            if (shaftChain.Explode(0, tntKey) && !shaftChainRunning)
            {
                StartCoroutine(RunShaftChain());
            }
        }

        private IEnumerator RunShaftChain()
        {
            shaftChainRunning = true;
            int destroyed = 0;

            while (shaftChain.PendingCount > 0)
            {
                yield return new WaitForSeconds(0.12f);
                BlastStep step = shaftChain.ProcessNext();
                if (!step.Valid) break;
                if (shaft.IsEmpty) continue;

                BreakShaft(false);      // TNT면 BreakShaft → DetonateShaft → 큐에 3칸 추가
                destroyed++;
            }

            if (shaftChain.ExplosionCount > 1) ShowBanner("연쇄 폭발 ×" + shaftChain.ExplosionCount, destroyed + "칸 한 번에 돌파!", UIKit.Red);
            shaftChain.EndChain();
            shaftChainRunning = false;
        }

        // ════════════════════════════════════════ 아이템 ════════════════════════════════════════

        private void UseDynamite()
        {
            if (dynamiteCount <= 0 || shaft.IsEmpty)
            {
                sound.Play(sound.Error, 0.5f, 0f);
                return;
            }
            dynamiteCount--;
            ShowWorldText(RockCenter + new Vector3(0f, 0.5f, -1.6f), "다이너마이트!", UIKit.Red, 50, 0.9f);
            DetonateShaft(-(nextTntKey++));
        }

        /// <summary>광석 자석: 광차에 줄 선 광석을 한 번에 창고로</summary>
        private void UseMagnet()
        {
            if (magnetCount <= 0 || cart.WaitingCount == 0)
            {
                sound.Play(sound.Error, 0.5f, 0f);
                return;
            }

            magnetCount--;
            int moved = 0;
            while (cart.WaitingCount > 0)
            {
                if (cart.TryUnload(999f, out int oreId))
                {
                    warehouse[oreId] = (warehouse.TryGetValue(oreId, out int count) ? count : 0) + 1;
                    moved++;
                }
            }
            ShowBanner("광석 자석!", "광석 " + moved + "개 즉시 도착", UIKit.Blue);
            sound.Play(sound.Ore, 1f, 0f);
        }

        /// <summary>황금 커피: 바로 피버</summary>
        private void UseCoffee()
        {
            if (coffeeCount <= 0)
            {
                sound.Play(sound.Error, 0.5f, 0f);
                return;
            }
            coffeeCount--;
            StartFever(12f);
        }

        // ════════════════════════════════════════ 광차 · 창고 (2강 Queue, 3강 Dictionary) ════════════════════════════════════════

        private float CartSpeed => (0.6f + cartLevel * 0.5f) * Synergy.CartSpeedMultiplier;

        private void UpdateCart(float dt)
        {
            cart.ItemsPerSecond = CartSpeed;

            if (cart.TryUnload(dt, out int oreId))
            {
                warehouse[oreId] = (warehouse.TryGetValue(oreId, out int count) ? count : 0) + 1;
            }

            while (oreLoadTimes.Count > 0 && gameTime - oreLoadTimes.Peek() > 30f)
            {
                oreLoadTimes.Dequeue();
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
            return ApplyGold(total);
        }

        private int OreSellPrice(OreInfo info)
        {
            return Mathf.RoundToInt(info.Price * (1f + maxDepth / 40f));
        }

        private void SellWarehouse()
        {
            long value = WarehouseValue();
            if (value <= 0) return;
            warehouse.Clear();
            AddMoney(value);
            sound.Play(sound.Coin, 1f, 0f);
            SpawnUICoins(SellButtonPos(), Mathf.Min(12, 4 + (int)(value / 100)));
            AddLog("광석 판매 +" + Format(value));
        }

        // ════════════════════════════════════════ 보석 (7·9강 백트래킹) ════════════════════════════════════════

        private GemSetResult BestGemSet() => gemAdvisor.FindBest(pouch);

        private long GemSetMoney(GemSetResult result) => ApplyGold((long)result.Score * 8L);

        private void SellBestGemSet()
        {
            GemSetResult best = BestGemSet();
            if (best.Gems.Count == 0) return;

            HashSet<int> soldIds = new HashSet<int>();
            foreach (GemData gem in best.Gems) soldIds.Add(gem.Id);
            pouch.RemoveAll(gem => soldIds.Contains(gem.Id));

            long value = GemSetMoney(best);
            AddMoney(value);
            ShowBanner(GemSetResult.RankName(best.Rank) + "!", "+" + Format(value), UIKit.Gold);
            sound.Play(sound.Gem, 1f, 0f);
            AddLog("보석 [" + GemSetResult.RankName(best.Rank) + "] 판매 (" + gemAdvisor.SearchedCount + "가지 조합 중 최고)");
        }

        // ════════════════════════════════════════ 제작 (11강 DFS) ════════════════════════════════════════

        private bool HasNextPickaxe => pickaxeTier + 1 < PickaxeNames.Length;
        private string NextPickaxeName => HasNextPickaxe ? PickaxeNames[pickaxeTier + 1] : "";

        private int HaveOre(string name)
        {
            if (!catalog.TryFindByName(name, out OreInfo info)) return 0;
            return warehouse.TryGetValue(info.Id, out int count) ? count : 0;
        }

        private bool CanCraft(Dictionary<string, int> needs)
        {
            foreach (KeyValuePair<string, int> need in needs)
            {
                if (HaveOre(need.Key) < need.Value) return false;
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
                sound.Play(sound.Error, 0.6f, 0f);
                return;
            }

            foreach (KeyValuePair<string, int> need in needs)
            {
                catalog.TryFindByName(need.Key, out OreInfo info);
                warehouse[info.Id] -= need.Value;
                if (warehouse[info.Id] <= 0) warehouse.Remove(info.Id);
            }

            pickaxeTier++;
            ShowBanner(target + " 완성!", "클릭 파워 ×" + PickaxeMult[pickaxeTier], PickaxeColors[pickaxeTier]);
            sound.Play(sound.LevelUp, 1f, 0f);
            Shake(0.2f, 0.1f);
        }

        // ════════════════════════════════════════ 강화 · 상점 ════════════════════════════════════════

        private long SharpenCost => (long)(10 * Mathf.Pow(1.45f, sharpenLevel));
        private long CritCost => (long)(60 * Mathf.Pow(1.7f, critLevel));
        private long DrillCost => (long)(150 * Mathf.Pow(1.55f, drillLevel));
        private long CartUpgradeCost => (long)(120 * Mathf.Pow(1.6f, cartLevel - 1));
        private long GoldCost => (long)(300 * Mathf.Pow(1.9f, goldLevel));
        private long DynamiteCost => (long)(60 * Mathf.Pow(1.15f, dynamiteBought));
        private long MagnetCost => (long)(100 * Mathf.Pow(1.2f, magnetBought));
        private long CoffeeCost => (long)(150 * Mathf.Pow(1.25f, coffeeBought));
        private const int MaxCritLevel = 10;

        private void BuySharpen() { if (Spend(SharpenCost)) { sharpenLevel++; } }
        private void BuyCrit() { if (critLevel < MaxCritLevel && Spend(CritCost)) { critLevel++; } }
        private void BuyCart() { if (Spend(CartUpgradeCost)) { cartLevel++; } }
        private void BuyGold() { if (Spend(GoldCost)) { goldLevel++; } }
        private void BuyDynamite() { if (Spend(DynamiteCost)) { dynamiteCount++; dynamiteBought++; } }
        private void BuyMagnet() { if (Spend(MagnetCost)) { magnetCount++; magnetBought++; } }
        private void BuyCoffee() { if (Spend(CoffeeCost)) { coffeeCount++; coffeeBought++; } }

        private void BuyDrill()
        {
            if (!Spend(DrillCost)) return;
            drillLevel++;
            if (drillLevel == 1)
            {
                ShowBanner("자동 드릴 가동!", "가만히 있어도 바위를 파요", UIKit.Blue);
                CreateDrillView();
            }
        }

        private void PayOffLoan()
        {
            if (money < GoalMoney || ended) return;
            money -= GoalMoney;
            ended = true;
            sound.Play(sound.Fever, 1f, 0f);
            ShowEnding(true);
        }

        // ════════════════════════════════════════ 자동 드릴 ════════════════════════════════════════

        private float DrillInterval => Mathf.Max(0.25f, 1.3f - drillLevel * 0.1f);
        private int DrillPower => Mathf.Max(1, drillLevel * PickaxeMult[pickaxeTier]);

        private void UpdateDrill(float dt)
        {
            if (drillLevel <= 0 || shaft.IsEmpty) return;

            drillTimer -= dt;
            if (drillTimer > 0f) return;
            drillTimer = DrillInterval;

            DrillPoke();
            HitShaft(DrillPower, false);
        }

        // ════════════════════════════════════════ 일꾼 (10강 시너지) ════════════════════════════════════════

        private struct CrewType
        {
            public CrewRace Race;
            public CrewJob Job;
            public string Name;
            public string Desc;
            public long BaseCost;
            public int Wage;
            public float Power;
            public float Speed;
            public Color Color;
        }

        private static readonly CrewType[] CrewTypes =
        {
            new CrewType { Race = CrewRace.Human, Job = CrewJob.Digger, Name = "인간 광부", Desc = "평범하지만 성실해요", BaseCost = 120, Wage = 10, Power = 1f, Speed = 1f, Color = new Color32(80, 150, 230, 255) },
            new CrewType { Race = CrewRace.Dwarf, Job = CrewJob.Digger, Name = "드워프", Desc = "힘이 2배!", BaseCost = 450, Wage = 30, Power = 2f, Speed = 0.9f, Color = new Color32(240, 110, 80, 255) },
            new CrewType { Race = CrewRace.Mole, Job = CrewJob.Runner, Name = "두더지", Desc = "엄청 빨라요", BaseCost = 800, Wage = 40, Power = 1.2f, Speed = 2.2f, Color = new Color32(200, 160, 130, 255) },
            new CrewType { Race = CrewRace.Robot, Job = CrewJob.Runner, Name = "채굴 로봇", Desc = "힘 3배 · 광차 시너지", BaseCost = 2400, Wage = 100, Power = 3f, Speed = 1f, Color = new Color32(170, 220, 255, 255) },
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
            if (!Spend(HireCost(typeIndex))) return;

            CrewType type = CrewTypes[typeIndex];
            hireCounts[type.Race] = (hireCounts.TryGetValue(type.Race, out int n) ? n : 0) + 1;

            Worker worker = new Worker
            {
                CrewName = type.Name + " " + CrewFirstNames[workers.Count % CrewFirstNames.Length],
                Race = type.Race,
                Job = type.Job,
                Wage = type.Wage,
                BasePower = type.Power,
                Speed = type.Speed,
                Timer = Random.Range(0f, 1f)
            };
            workers.Add(worker);
            AddHelperView(type.Color);

            int before = Synergy.ActiveNames.Count;
            RecalculateSynergy();
            if (Synergy.ActiveNames.Count > before)
                ShowBanner("시너지 발동!", Synergy.ActiveNames[Synergy.ActiveNames.Count - 1], UIKit.Green);
            else
                AddLog(worker.CrewName + " 합류!");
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

        private int WorkerPower(Worker worker)
        {
            return Mathf.Max(1, Mathf.RoundToInt(worker.BasePower * PickaxeMult[pickaxeTier] * Synergy.MinePowerMultiplier));
        }

        /// <summary>일꾼들: 이벤트 중이면 벽 광석을, 아니면 바위를 때립니다.</summary>
        private void UpdateCrew(float dt)
        {
            if (workers.Count == 0) return;

            int rockDamage = 0;
            foreach (Worker worker in workers)
            {
                worker.Timer -= dt * worker.Speed * Synergy.MoveSpeedMultiplier;
                if (worker.Timer > 0f) continue;
                worker.Timer += 1.2f;

                if (EventActive && WorkerMineVein(worker)) continue;
                rockDamage += WorkerPower(worker);
            }

            if (rockDamage > 0 && !shaft.IsEmpty)
            {
                HelperPoke();
                ShowWorldText(RockCenter + new Vector3(Random.Range(-0.8f, 0.8f), -1f, -RockSize * 0.6f), "일꾼 " + rockDamage, UIKit.Blue, 24, 0.5f);
                HitShaft(rockDamage, false);
            }
        }

        // ════════════════════════════════════════ 고지서 (11강 OrderScheduler) ════════════════════════════════════════

        private const float BillInterval = 45f;
        private const float BillTimeLimit = 75f;

        private void UpdateBills(float dt)
        {
            if (gameTime >= nextBillTime)
            {
                IssueBill();
                nextBillTime = gameTime + BillInterval;
            }

            alarmTimer -= dt;
            foreach (Bill bill in bills)
            {
                if (bill.Deadline - gameTime < 15f && alarmTimer <= 0f)
                {
                    sound.Play(sound.Alarm, 0.4f, 0f);
                    alarmTimer = 3f;
                }
            }

            for (int i = bills.Count - 1; i >= 0; i--)
            {
                Bill bill = bills[i];
                if (gameTime <= bill.Deadline) continue;

                bills.RemoveAt(i);
                strikes++;
                long seized = System.Math.Min(money, bill.Amount);
                money -= seized;
                ShowBanner("연체!", bill.Title + " · " + Format(seized) + " 압류", UIKit.Red);
                sound.Play(sound.Explosion, 0.6f, 0f);
                Shake(0.3f, 0.15f);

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
            float deadline = gameTime + BillTimeLimit;

            int type = n % 3;
            if (type == 1 && workers.Count == 0) type = 2;

            Bill bill;
            if (type == 0)
                bill = new Bill(billCount, "땅 대출 이자", 3, deadline, (long)(30 * Mathf.Pow(1.25f, n)));
            else if (type == 1)
                bill = new Bill(billCount, "일꾼 월급", 2, deadline, TotalWages() * 3L);
            else
                bill = new Bill(billCount, "장비 할부금", 1, deadline, (long)(20 * Mathf.Pow(1.22f, n)) + pickaxeTier * 40L);

            bills.Add(bill);
            sound.Play(sound.Alarm, 0.5f, 0f);
            AddLog("고지서 도착: " + bill.Title + " " + Format(bill.Amount));
        }

        /// <summary>스케줄러가 고른 고지서를 냅니다.</summary>
        private void PayNextBill()
        {
            int id = billScheduler.SelectNextBill(bills);
            Bill bill = bills.Find(b => b.Id == id);
            if (bill == null) return;
            if (!Spend(bill.Amount)) return;

            bills.Remove(bill);
            AddLog(bill.Title + " 납부 완료");
        }

        // ════════════════════════════════════════ 병목 (11강) ════════════════════════════════════════

        private string FindBottleneck(out float digPerMin, out float cartPerMin)
        {
            digPerMin = oreLoadTimes.Count * 2f;
            cartPerMin = cart.ItemsPerSecond * 60f;

            List<MachineSnapshot> machines = new List<MachineSnapshot>
            {
                new MachineSnapshot("1_dig", "채굴", digPerMin > 0f ? 60f / digPerMin : 9999f, true),
                new MachineSnapshot("2_cart", "광차", 1f / cart.ItemsPerSecond, true),
            };
            return bottleneckAnalyzer.FindBottleneck(machines);
        }

        // ════════════════════════════════════════ 공용 ════════════════════════════════════════

        public static string Format(long value) => value.ToString("N0") + "원";

        public static string Short(long value)
        {
            if (value >= 100000000) return (value / 100000000f).ToString("0.#") + "억";
            if (value >= 10000) return (value / 10000f).ToString("0.#") + "만";
            return value.ToString("N0");
        }

        private void StartGame()
        {
            started = true;
            sound.Play(sound.LevelUp, 0.8f, 0f);
            if (titlePanel != null) titlePanel.SetActive(false);
        }
    }
}
