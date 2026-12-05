using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DigRich
{
    /// <summary>오른쪽 패널, 탭(상점·제작·보석함·일꾼), 고지서, 기록, 시작·엔딩 화면</summary>
    public sealed partial class DigRichGame
    {
        private RectTransform canvasRect;
        private RectTransform floatLayer;
        private GameObject titlePanel;
        private GameObject endPanel;
        private Text endText;

        private Text moneyText;
        private Text statsText;
        private Text billHeaderText;
        private Text billsText;
        private UIButton payButton;
        private Text logText;
        private Text modeText;

        private readonly UIButton[] tabButtons = new UIButton[4];
        private readonly GameObject[] tabPages = new GameObject[4];
        private int currentTab;

        // 상점
        private Text warehouseText;
        private Text shopInfoText;
        private UIButton sellButton;
        private UIButton cartButton;
        private UIButton dynamiteBuyButton;
        private UIButton dynamiteUseButton;
        private UIButton loanButton;

        // 제작
        private Text craftTitleText;
        private Text craftPlanText;
        private Text craftNeedsText;
        private Text craftTiersText;
        private UIButton craftButton;

        // 보석함
        private readonly Image[] gemSlots = new Image[PouchSize];
        private readonly Text[] gemSlotTexts = new Text[PouchSize];
        private Text gemBestText;
        private UIButton gemSellButton;

        // 일꾼
        private readonly UIButton[] hireButtons = new UIButton[4];
        private Text crewText;
        private Text synergyText;

        private readonly List<string> logLines = new List<string>();
        private float uiTimer;

        // ════════════════════════════════════════ 만들기 ════════════════════════════════════════

        private void BuildUI()
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
            canvasRect = canvasGo.GetComponent<RectTransform>();

            BuildLeftOverlay();
            BuildRightPanel();
            BuildTitlePanel();
            BuildEndPanel();
            SelectTab(0);
        }

        private RectTransform Anchored(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private void BuildLeftOverlay()
        {
            // 화면 왼쪽(3D 땅 영역) 위에 얹는 글자들
            RectTransform left = UIKit.Stretch("LeftArea", canvasRect);
            left.anchorMax = new Vector2(0.64f, 1f);

            RectTransform hint = Anchored("Hint", left, new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(700f, 30f));
            UIKit.SetupText(hint.gameObject, "클릭: 맨 위 블록 파기   ·   마우스 휠 / W·S: 위아래 보기", 17, Color.white, TextAnchor.UpperLeft, true);
            hint.GetComponent<Text>().gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);

            RectTransform mode = Anchored("Mode", left, new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(760f, 40f));
            modeText = UIKit.SetupText(mode.gameObject, "", 24, new Color32(255, 120, 60, 255), TextAnchor.MiddleCenter, true);
            mode.gameObject.AddComponent<Outline>().effectColor = Color.black;

            RectTransform logBg = Anchored("LogBg", left, new Vector2(0f, 0f), new Vector2(12f, 12f), new Vector2(720f, 140f));
            Image logImage = logBg.gameObject.AddComponent<Image>();
            logImage.color = new Color(0f, 0f, 0f, 0.45f);
            logImage.raycastTarget = false;
            RectTransform logRt = UIKit.Stretch("Log", logBg);
            logRt.offsetMin = new Vector2(12f, 8f);
            logRt.offsetMax = new Vector2(-12f, -8f);
            logText = UIKit.SetupText(logRt.gameObject, "", 16, Color.white, TextAnchor.LowerLeft, false);

            floatLayer = UIKit.Stretch("FloatLayer", canvasRect);
        }

        private void BuildRightPanel()
        {
            RectTransform panel = UIKit.Stretch("RightPanel", canvasRect);
            panel.anchorMin = new Vector2(0.64f, 0f);
            Image bg = panel.gameObject.AddComponent<Image>();
            bg.color = UIKit.PanelBg;
            bg.raycastTarget = true;

            UIKit.Label("Title", panel, -150f, -14f, 240f, 44f, "삽질부자", 32, UIKit.Gold, TextAnchor.MiddleLeft, true);
            moneyText = UIKit.Label("Money", panel, 100f, -12f, 340f, 50f, "0원", 34, Color.white, TextAnchor.MiddleRight, true);
            statsText = UIKit.Label("Stats", panel, 0f, -64f, 540f, 58f, "", 16, UIKit.TextDim);

            // 고지서
            Image billBox = UIKit.Box("BillBox", panel, 0f, -126f, 540f, 184f, UIKit.BoxBg);
            billHeaderText = UIKit.Label("BillHeader", billBox.transform, 0f, -6f, 510f, 26f, "", 19, Color.white, TextAnchor.UpperLeft, true);
            billsText = UIKit.Label("Bills", billBox.transform, 0f, -36f, 510f, 96f, "", 16, UIKit.TextMain);
            payButton = UIKit.Button("PayButton", billBox.transform, 0f, -136f, 510f, 40f, "", 17, PayNextBill);

            // 탭
            string[] tabNames = { "상점", "제작", "보석함", "일꾼" };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                tabButtons[i] = UIKit.Button("Tab" + i, panel, -201f + i * 134f, -320f, 128f, 40f, tabNames[i], 18, () => SelectTab(index));
            }

            RectTransform pageArea = UIKit.Rect("Pages", panel, 0f, -370f, 540f, 520f);
            for (int i = 0; i < 4; i++)
            {
                tabPages[i] = UIKit.Rect("Page" + i, pageArea, 0f, 0f, 540f, 520f).gameObject;
            }

            BuildShopPage(tabPages[0].transform);
            BuildCraftPage(tabPages[1].transform);
            BuildGemPage(tabPages[2].transform);
            BuildCrewPage(tabPages[3].transform);
        }

        private void BuildShopPage(Transform page)
        {
            warehouseText = UIKit.Label("Warehouse", page, 0f, 0f, 540f, 150f, "", 16, UIKit.TextMain);
            sellButton = UIKit.Button("Sell", page, 0f, -156f, 540f, 44f, "", 17, SellWarehouse);
            cartButton = UIKit.Button("Cart", page, 0f, -206f, 540f, 44f, "", 17, BuyCartUpgrade);
            dynamiteBuyButton = UIKit.Button("DynBuy", page, 0f, -256f, 540f, 44f, "", 17, BuyDynamite);
            dynamiteUseButton = UIKit.Button("DynUse", page, 0f, -306f, 540f, 44f, "", 17, ToggleDynamiteMode);
            shopInfoText = UIKit.Label("Info", page, 0f, -358f, 540f, 80f, "", 15, UIKit.TextDim);
            loanButton = UIKit.Button("Loan", page, 0f, -446f, 540f, 54f, "", 19, PayOffLoan);
        }

        private void BuildCraftPage(Transform page)
        {
            craftTitleText = UIKit.Label("CraftTitle", page, 0f, 0f, 540f, 32f, "", 21, UIKit.Gold, TextAnchor.UpperLeft, true);
            craftPlanText = UIKit.Label("CraftPlan", page, 0f, -38f, 540f, 110f, "", 16, UIKit.TextMain);
            craftNeedsText = UIKit.Label("CraftNeeds", page, 0f, -150f, 540f, 90f, "", 17, UIKit.TextMain);
            craftButton = UIKit.Button("Craft", page, 0f, -246f, 540f, 48f, "", 18, CraftNextPickaxe);
            craftTiersText = UIKit.Label("CraftTiers", page, 0f, -308f, 540f, 210f, "", 15, UIKit.TextDim);
        }

        private void BuildGemPage(Transform page)
        {
            for (int i = 0; i < PouchSize; i++)
            {
                gemSlots[i] = UIKit.Box("Slot" + i, page, -231f + i * 66f, 0f, 60f, 60f, UIKit.BoxBg);
                gemSlotTexts[i] = UIKit.Label("Grade", gemSlots[i].transform, 0f, 0f, 60f, 60f, "", 22, Color.white, TextAnchor.MiddleCenter, true);
                gemSlotTexts[i].gameObject.AddComponent<Outline>().effectColor = Color.black;
            }

            gemBestText = UIKit.Label("GemBest", page, 0f, -72f, 540f, 120f, "", 17, UIKit.TextMain);
            gemSellButton = UIKit.Button("GemSell", page, 0f, -196f, 540f, 48f, "", 18, SellBestGemSet);

            string rules =
                "보석 세트 족보 (기본 칩 × 배율)\n" +
                "왕관(같은 빛깔 계단 5개) 100×8   ·   네쌍둥이 60×7\n" +
                "보석 가족(3+2) 40×4   ·   한 빛깔 5개 35×4   ·   계단 5개 30×4\n" +
                "세쌍둥이 30×3   ·   두 쌍 20×2   ·   쌍둥이 10×2   ·   낱개 5×1\n" +
                "점수 = (기본 칩 + 등급 합) × 배율,  판매가 = 점수 × 8원\n" +
                "같은 등급 = 같은 숫자,  빛깔 = 루비·사파이어·에메랄드·토파즈";
            UIKit.Label("GemRules", page, 0f, -258f, 540f, 250f, rules, 15, UIKit.TextDim);
        }

        private void BuildCrewPage(Transform page)
        {
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                hireButtons[i] = UIKit.Button("Hire" + i, page, 0f, -i * 50f, 540f, 44f, "", 16, () => Hire(index));
            }

            crewText = UIKit.Label("Crew", page, 0f, -206f, 540f, 150f, "", 15, UIKit.TextMain);
            synergyText = UIKit.Label("Synergy", page, 0f, -360f, 540f, 160f, "", 15, UIKit.TextDim);
        }

        private void BuildTitlePanel()
        {
            RectTransform panel = UIKit.Stretch("TitlePanel", canvasRect);
            Image bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color32(20, 14, 10, 235);
            bg.raycastTarget = true;
            titlePanel = panel.gameObject;

            RectTransform center = Anchored("Center", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 700f));
            UIKit.Label("Big", center, 0f, -20f, 900f, 110f, "삽질부자", 92, UIKit.Gold, TextAnchor.MiddleCenter, true);
            UIKit.Label("Sub", center, 0f, -130f, 900f, 40f, "땅 파서 부자 되기 — 클리커 · 인크리멘탈", 26, Color.white, TextAnchor.MiddleCenter);

            string howTo =
                "· 블록을 클릭해서 파요. 땅은 맨 위 블록부터만 팔 수 있어요.\n" +
                "· 흙·돌은 바로 돈! 광석은 광차를 타고 창고로 가요.\n" +
                "· 보석은 보석함에 모았다가 족보 세트로 비싸게 팔아요.\n" +
                "· 광석으로 곡괭이를 만들고, 돈으로 일꾼을 고용해요.\n" +
                "· 고지서는 75초 안에 내야 해요. 3번 연체하면 파산!\n" +
                "· 땅 대출 " + Format(GoalMoney) + "을 갚으면 진짜 부자 엔딩.";
            UIKit.Label("HowTo", center, 0f, -200f, 760f, 260f, howTo, 22, UIKit.TextMain, TextAnchor.UpperLeft);

            UIButton start = UIKit.Button("Start", center, 0f, -500f, 320f, 70f, "시작하기", 30, StartGame);
            start.Set("시작하기", true);
        }

        private void BuildEndPanel()
        {
            RectTransform panel = UIKit.Stretch("EndPanel", canvasRect);
            Image bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color32(10, 8, 6, 230);
            bg.raycastTarget = true;
            endPanel = panel.gameObject;

            RectTransform center = Anchored("Center", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 560f));
            endText = UIKit.Label("EndText", center, 0f, 0f, 900f, 400f, "", 30, Color.white, TextAnchor.MiddleCenter, true);
            UIButton again = UIKit.Button("Again", center, 0f, -440f, 320f, 70f, "다시 하기", 28, RestartGame);
            again.Set("다시 하기", true);

            endPanel.SetActive(false);
        }

        private void SelectTab(int index)
        {
            currentTab = index;
            for (int i = 0; i < 4; i++)
            {
                tabPages[i].SetActive(i == index);
                tabButtons[i].Image.color = i == index ? UIKit.TabOn : UIKit.TabOff;
                tabButtons[i].Label.color = i == index ? (Color)new Color32(40, 24, 12, 255) : UIKit.TextMain;
            }
            uiTimer = 0f;
        }

        private void ShowEnding(bool win)
        {
            int minutes = Mathf.FloorToInt(gameTime / 60f);
            int seconds = Mathf.FloorToInt(gameTime % 60f);
            string summary = "\n\n플레이 시간 " + minutes + "분 " + seconds + "초   ·   최대 깊이 " + maxDepth + "m   ·   총 수입 " + Format(totalEarned);

            if (win)
                endText.text = "<color=#ffd060><size=60>진짜 부자 달성!</size></color>\n\n땅 대출 " + Format(GoalMoney) + "을 전부 갚았어요.\n이제 이 땅은 온전히 당신 거예요." + summary;
            else
                endText.text = "<color=#ff7060><size=60>파산...</size></color>\n\n고지서를 " + MaxStrikes + "번 연체해서 땅을 압류당했어요." + summary;

            endPanel.SetActive(true);
        }

        private void RestartGame()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        // ════════════════════════════════════════ 기록 · 떠오르는 글자 ════════════════════════════════════════

        private void AddLog(string message)
        {
            logLines.Add(message);
            while (logLines.Count > 5) logLines.RemoveAt(0);
            if (logText != null) logText.text = string.Join("\n", logLines);
        }

        private void ShowFloatingText(Vector3 worldPos, string message, Color color, int size)
        {
            if (cam == null || floatLayer == null) return;

            Vector3 screen = cam.WorldToScreenPoint(worldPos + new Vector3(0f, 0.3f, -0.6f));
            if (screen.z < 0f) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(floatLayer, screen, null, out Vector2 local);

            GameObject go = new GameObject("Float", typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(floatLayer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(360f, 40f);
            rt.anchoredPosition = local;

            Text t = UIKit.SetupText(go, message, size, color, TextAnchor.MiddleCenter, true);
            go.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.9f);
            go.AddComponent<FloatingText>();
        }

        // ════════════════════════════════════════ 새로고침 ════════════════════════════════════════

        private void RefreshUI(float dt)
        {
            if (moneyText == null) return;

            string moneyString = Format(money);
            if (moneyText.text != moneyString) moneyText.text = moneyString;
            modeText.text = dynamiteMode ? "다이너마이트 모드: 터뜨릴 블록을 클릭! (Esc 취소)" : "";

            uiTimer -= dt;
            if (uiTimer > 0f) return;
            uiTimer = 0.1f;

            RefreshStats();
            RefreshBills();

            switch (currentTab)
            {
                case 0: RefreshShop(); break;
                case 1: RefreshCraft(); break;
                case 2: RefreshGems(); break;
                case 3: RefreshCrew(); break;
            }
        }

        private void RefreshStats()
        {
            string bottleneck = FindBottleneck(out float digPerMin, out float cartPerMin);
            string bottleneckColor = bottleneck == "광차" ? "#ff8a70" : "#ffd060";
            statsText.text =
                PickaxeNames[pickaxeTier] + " (파워 " + PickaxePower[pickaxeTier] + ")   ·   최대 깊이 " + maxDepth + "m   ·   일꾼 " + workers.Count + "/" + MaxWorkers + "\n" +
                "광차 대기 " + cart.WaitingCount + "개   ·   채굴 " + digPerMin.ToString("0") + "/분 vs 광차 " + cartPerMin.ToString("0") + "/분   ·   병목: <color=" + bottleneckColor + ">" + bottleneck + "</color>";
        }

        private void RefreshBills()
        {
            billHeaderText.text = "고지서   <color=" + (strikes > 0 ? "#ff7060" : "#a0a0a0") + ">연체 " + strikes + "/" + MaxStrikes + "</color>";

            int selectedId = billScheduler.SelectNextBill(bills);
            StringBuilder sb = new StringBuilder();
            int shown = 0;
            foreach (Bill bill in bills)
            {
                if (shown >= 4) { sb.Append("… 외 " + (bills.Count - 4) + "장"); break; }
                float left = Mathf.Max(0f, bill.Deadline - gameTime);
                string stars = new string('★', bill.Priority);
                string line = stars + " " + bill.Title + "   " + Format(bill.Amount) + "   · " + Mathf.CeilToInt(left) + "초";
                if (bill.Id == selectedId) line = "<color=#ffd060>→ " + line + "</color>";
                else if (left < 15f) line = "<color=#ff7060>   " + line + "</color>";
                else line = "   " + line;
                sb.AppendLine(line);
                shown++;
            }

            if (bills.Count == 0)
            {
                sb.Append("<color=#a0a0a0>쌓인 고지서 없음 · 다음 고지서 " + Mathf.CeilToInt(Mathf.Max(0f, nextBillTime - gameTime)) + "초 뒤</color>");
            }
            billsText.text = sb.ToString();

            Bill next = bills.Find(b => b.Id == selectedId);
            if (next == null)
                payButton.Set("낼 고지서 없음", false);
            else
                payButton.Set("스케줄러 추천 납부 → " + next.Title + " " + Format(next.Amount), money >= next.Amount);
        }

        private void RefreshShop()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<b>창고</b>  (광석 시세는 깊이 팔수록 올라요)");
            int lineCount = 0;
            foreach (OreInfo info in catalog.All)
            {
                if (info.Kind != BlockKind.Ore) continue;
                int count = warehouse.TryGetValue(info.Id, out int n) ? n : 0;
                sb.Append(info.Name + " " + count + "개 (" + OreSellPrice(info) + "원)");
                lineCount++;
                sb.Append(lineCount % 2 == 0 ? "\n" : "      ");
            }
            sb.Append("\n보석함 " + pouch.Count + "/" + PouchSize + "   ·   다이너마이트 " + dynamiteCount + "개");
            warehouseText.text = sb.ToString();

            long value = WarehouseValue();
            sellButton.Set("창고 광석 전부 팔기  +" + Format(value), value > 0);
            cartButton.Set("광차 강화 Lv" + cartLevel + " → Lv" + (cartLevel + 1) + "   " + Format(CartUpgradeCost), money >= CartUpgradeCost);
            dynamiteBuyButton.Set("다이너마이트 사기   " + Format(DynamiteCost), money >= DynamiteCost);
            dynamiteUseButton.Set(dynamiteMode ? "다이너마이트 모드 끄기" : "다이너마이트 쓰기 (" + dynamiteCount + "개 남음)", dynamiteCount > 0);
            shopInfoText.text = "광석은 광차(Queue)에 줄 서서 하나씩 창고로 가요.\n채굴이 광차보다 빠르면 광차가 병목! 광차를 강화하세요.\n제작 탭에서 곡괭이를 만들면 광석이 소모돼요.";
            loanButton.Set("땅 대출 원금 갚기 (엔딩)   " + Format(GoalMoney), money >= GoalMoney);
        }

        private void RefreshCraft()
        {
            if (!HasNextPickaxe)
            {
                craftTitleText.text = "최고 곡괭이 완성! (" + PickaxeNames[pickaxeTier] + ")";
                craftPlanText.text = "더 만들 곡괭이가 없어요. 이제 돈을 모아 대출을 갚으세요!";
                craftNeedsText.text = "";
                craftButton.Set("완료", false);
            }
            else
            {
                string target = NextPickaxeName;
                ProductionPlan plan = smeltingPlanner.BuildPlan(target, recipes);
                Dictionary<string, int> needs = smeltingPlanner.CountRawNeeds(target, recipes);

                craftTitleText.text = "다음 곡괭이: " + target + "  (파워 " + PickaxePower[pickaxeTier + 1] + ")";
                craftPlanText.text = "제작 순서 (DFS 후위 순회)\n" + string.Join(" → ", plan.Steps) + (plan.HasCycle ? "  (순환 발견!)" : "");

                StringBuilder sb = new StringBuilder("필요한 광석:  ");
                foreach (KeyValuePair<string, int> need in needs)
                {
                    int have = 0;
                    if (catalog.TryFindByName(need.Key, out OreInfo info)) have = warehouse.TryGetValue(info.Id, out int n) ? n : 0;
                    string color = have >= need.Value ? "#90e090" : "#ff8a70";
                    sb.Append("<color=" + color + ">" + need.Key + " " + have + "/" + need.Value + "</color>   ");
                }
                sb.Append("\n(창고에 있는 광석을 씁니다. 상점에서 다 팔지 않게 주의!)");
                craftNeedsText.text = sb.ToString();
                craftButton.Set(target + " 만들기", CanCraft(needs));
            }

            StringBuilder tiers = new StringBuilder("곡괭이 단계\n");
            for (int i = 0; i < PickaxeNames.Length; i++)
            {
                string mark = i == pickaxeTier ? "★ " : (i < pickaxeTier ? "· " : "   ");
                tiers.AppendLine(mark + PickaxeNames[i] + "  파워 " + PickaxePower[i]);
            }
            tiers.Append("일꾼도 곡괭이 단계마다 +50% 세게 캐요.");
            craftTiersText.text = tiers.ToString();
        }

        private void RefreshGems()
        {
            for (int i = 0; i < PouchSize; i++)
            {
                if (i < pouch.Count)
                {
                    gemSlots[i].color = GemData.ToUnityColor(pouch[i].Color);
                    gemSlotTexts[i].text = pouch[i].Grade.ToString();
                }
                else
                {
                    gemSlots[i].color = UIKit.BoxBg;
                    gemSlotTexts[i].text = "";
                }
            }

            GemSetResult best = BestGemSet();
            if (best.Gems.Count == 0)
            {
                gemBestText.text = "보석함이 비었어요.\n깊이 18m 아래에서 반짝이는 보석 원석을 찾아보세요.";
                gemSellButton.Set("팔 보석 없음", false);
                return;
            }

            List<string> names = new List<string>();
            foreach (GemData gem in best.Gems) names.Add(GemData.ColorName(gem.Color) + " " + gem.Grade);

            gemBestText.text =
                "백트래킹 추천 (" + gemAdvisor.SearchedCount + "가지 조합 확인)\n" +
                "<color=#ffd060><b>" + GemSetResult.RankName(best.Rank) + "</b></color>   " + string.Join(", ", names) + "\n" +
                "(" + best.BaseChips + " + " + best.GemChips + ") × " + best.Multiplier + " = " + best.Score + "점  →  " + Format(GemSetMoney(best));
            gemSellButton.Set("추천 세트 팔기  +" + Format(GemSetMoney(best)), true);
        }

        private void RefreshCrew()
        {
            for (int i = 0; i < 4; i++)
            {
                long cost = HireCost(i);
                CrewType type = CrewTypes[i];
                string job = type.Job == CrewJob.Digger ? "곡괭이꾼" : "운반꾼";
                hireButtons[i].Set(type.Name + " (" + job + ") 고용  " + Format(cost) + "  · 월급 " + type.Wage + "원",
                    money >= cost && workers.Count < MaxWorkers);
            }

            StringBuilder sb = new StringBuilder("일꾼 " + workers.Count + "/" + MaxWorkers + "   월급 합계 " + Format(TotalWages()) + " (고지서로 청구)\n");
            foreach (Worker worker in workers)
            {
                string target = worker.TargetColumn >= 0 ? (worker.TargetColumn + 1) + "번 열 작업 중" : "목표 찾는 중";
                sb.AppendLine("· " + worker.CrewName + "  —  " + target);
            }
            if (workers.Count == 0) sb.Append("일꾼은 BFS로 굴을 따라 걸어가서 가장 비싼 블록부터 캐요.");
            crewText.text = sb.ToString();

            StringBuilder syn = new StringBuilder("활성 시너지\n");
            if (Synergy.ActiveNames.Count == 0) syn.AppendLine("<color=#a0a0a0>(없음)</color>");
            foreach (string name in Synergy.ActiveNames) syn.AppendLine("<color=#90e090>" + name + "</color>");
            syn.Append("\n드워프 2/4 채굴력 · 인간 3 월급 할인 · 두더지 2 이동 · 로봇 2 광차 · 곡괭이꾼 4 · 운반꾼 3");
            synergyText.text = syn.ToString();
        }
    }
}
