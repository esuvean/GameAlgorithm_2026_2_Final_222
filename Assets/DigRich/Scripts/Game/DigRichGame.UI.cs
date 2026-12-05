using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DigRich
{
    /// <summary>
    /// 화면 UI: 왼쪽 HUD(돈·등급·깊이·콤보·고지서·아이템), 오른쪽 카드형 탭(강화·아이템·제작·보석·일꾼), 시작·엔딩 화면
    /// </summary>
    public sealed partial class DigRichGame
    {
        /// <summary>강화/고용 카드 한 장</summary>
        private sealed class CardUI
        {
            public Image Icon;
            public Text IconText;
            public Text Title;
            public Text Desc;
            public UIButton Button;
        }

        private RectTransform canvasRect;
        private RectTransform floatLayer;
        private RectTransform bannerLayer;
        private GameObject titlePanel;
        private GameObject endPanel;
        private Text endTitle;
        private Text endBody;
        private GameObject currentBanner;

        // 왼쪽 HUD
        private Text moneyText;
        private TextPunch moneyPunch;
        private RectTransform coinIcon;
        private Text incomeText;
        private Text rankText;
        private Text rankNextText;
        private RectTransform rankBar;
        private Text depthText;
        private GameObject comboRoot;
        private Text comboText;
        private RectTransform comboBar;
        private Image comboBarImage;
        private Text heartsText;
        private Text billTitleText;
        private Text billAmountText;
        private Text billMoreText;
        private RectTransform billBar;
        private Image billBarImage;
        private UIButton billPayButton;
        private readonly UIButton[] itemButtons = new UIButton[3];
        private Text logText;
        private double displayMoney;
        private long lastShownMoney;

        // 오른쪽 패널
        private Text powerText;
        private readonly UIButton[] tabButtons = new UIButton[5];
        private readonly GameObject[] tabPages = new GameObject[5];
        private readonly List<Action>[] tabRefreshers = new List<Action>[5];
        private int currentTab;
        private CardUI sellCard;

        // 제작
        private Image craftIcon;
        private Text craftTitle;
        private Text craftSub;
        private Text craftNeeds;
        private Text craftSteps;
        private UIButton craftButton;
        private readonly Image[] tierDots = new Image[6];

        // 보석
        private readonly Image[] gemSlots = new Image[PouchSize];
        private readonly Text[] gemSlotTexts = new Text[PouchSize];
        private Text gemRankText;
        private Text gemListText;
        private Text gemFormulaText;
        private UIButton gemSellButton;

        // 일꾼
        private Text synergyText;

        private readonly List<string> logLines = new List<string>();
        private float toastTimer;
        private GameObject eventRoot;
        private Text eventText;
        private RectTransform eventBar;
        private readonly Image[] nextSlots = new Image[5];
        private readonly Text[] nextSlotTexts = new Text[5];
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

            for (int i = 0; i < tabRefreshers.Length; i++) tabRefreshers[i] = new List<Action>();

            floatLayer = UIKit.Stretch("FloatLayer", canvasRect);
            BuildLeftHud();
            BuildRightPanel();
            bannerLayer = UIKit.Stretch("BannerLayer", canvasRect);
            BuildTitlePanel();
            BuildEndPanel();
            SelectTab(0);
        }

        private void BuildLeftHud()
        {
            RectTransform left = UIKit.Stretch("LeftHud", canvasRect);
            left.anchorMax = new Vector2(0.64f, 1f);
            Vector2 topLeft = new Vector2(0f, 1f);
            Vector2 topRight = new Vector2(1f, 1f);
            Vector2 topCenter = new Vector2(0.5f, 1f);

            // ── 돈 카드 ──
            RectTransform moneyCard = UIKit.Anchored("MoneyCard", left, topLeft, new Vector2(16f, -16f), new Vector2(380f, 100f));
            UIKit.AddImage(moneyCard.gameObject, UIKit.Hud, true);
            Image coin = UIKit.Dot("Coin", moneyCard, new Vector2(0f, 0.5f), new Vector2(16f, 0f), 60f, UIKit.Gold);
            coinIcon = coin.rectTransform;
            UIKit.AnchoredLabel("CoinMark", coin.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(60f, 60f), "원", 24, UIKit.TextDark, TextAnchor.MiddleCenter, true);
            moneyText = UIKit.AnchoredLabel("Money", moneyCard, topLeft, new Vector2(90f, -8f), new Vector2(280f, 56f), "0", 44, Color.white, TextAnchor.MiddleLeft, true);
            moneyPunch = moneyText.gameObject.AddComponent<TextPunch>();
            moneyText.rectTransform.pivot = new Vector2(0f, 0.5f);
            moneyText.rectTransform.anchoredPosition = new Vector2(90f, -36f);
            incomeText = UIKit.AnchoredLabel("Income", moneyCard, new Vector2(0f, 0f), new Vector2(92f, 8f), new Vector2(280f, 28f), "", 18, UIKit.Green, TextAnchor.LowerLeft, true);

            // ── 등급 카드 ──
            RectTransform rankCard = UIKit.Anchored("RankCard", left, topLeft, new Vector2(16f, -124f), new Vector2(380f, 66f));
            UIKit.AddImage(rankCard.gameObject, UIKit.Hud, true);
            rankText = UIKit.AnchoredLabel("Rank", rankCard, topLeft, new Vector2(14f, -8f), new Vector2(200f, 28f), "", 21, UIKit.Gold, TextAnchor.UpperLeft, true);
            rankNextText = UIKit.AnchoredLabel("RankNext", rankCard, topRight, new Vector2(-14f, -10f), new Vector2(200f, 26f), "", 15, UIKit.TextDim, TextAnchor.UpperRight, false);
            rankBar = UIKit.Bar("RankBar", rankCard, new Vector2(0f, 0f), new Vector2(14f, 12f), new Vector2(352f, 10f), new Color(1f, 1f, 1f, 0.12f), UIKit.Gold, out _);

            // ── 깊이 ──
            RectTransform depthPill = UIKit.Anchored("Depth", left, topCenter, new Vector2(0f, -16f), new Vector2(320f, 52f));
            UIKit.AddImage(depthPill.gameObject, UIKit.Hud, true);
            depthText = UIKit.AnchoredLabel("DepthText", depthPill, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320f, 52f), "", 24, Color.white, TextAnchor.MiddleCenter, true);

            // ── 콤보 / 피버 ──
            RectTransform comboRt = UIKit.Anchored("Combo", left, topCenter, new Vector2(0f, -76f), new Vector2(320f, 66f));
            comboRoot = comboRt.gameObject;
            comboText = UIKit.AnchoredLabel("ComboText", comboRt, topCenter, Vector2.zero, new Vector2(400f, 44f), "", 32, UIKit.Gold, TextAnchor.MiddleCenter, true);
            UIKit.AddOutline(comboText, 0.9f, 2f);
            comboBar = UIKit.Bar("ComboBar", comboRt, new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(240f, 10f), new Color(0f, 0f, 0f, 0.45f), UIKit.Gold, out comboBarImage);
            comboBar.parent.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            comboRoot.SetActive(false);

            // ── 광맥 러시 이벤트 표시 ──
            RectTransform eventRt = UIKit.Anchored("Event", left, topCenter, new Vector2(0f, -146f), new Vector2(520f, 64f));
            UIKit.AddImage(eventRt.gameObject, new Color(0f, 0f, 0f, 0.55f), true);
            eventRoot = eventRt.gameObject;
            eventText = UIKit.AnchoredLabel("EventText", eventRt, topCenter, new Vector2(0f, -6f), new Vector2(500f, 34f), "", 24, UIKit.Gold, TextAnchor.MiddleCenter, true);
            eventBar = UIKit.Bar("EventBar", eventRt, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(460f, 10f), new Color(1f, 1f, 1f, 0.15f), UIKit.Gold, out _);
            eventRoot.SetActive(false);

            // ── 다음 블록 (스택 미리보기) ──
            RectTransform nextCard = UIKit.Anchored("NextBlocks", left, new Vector2(1f, 0.5f), new Vector2(-16f, -20f), new Vector2(78f, 330f));
            UIKit.AddImage(nextCard.gameObject, UIKit.Hud, true);
            UIKit.AnchoredLabel("NextTitle", nextCard, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(78f, 24f), "다음 ▼", 16, UIKit.TextDim, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < nextSlots.Length; i++)
            {
                nextSlots[i] = UIKit.Box("Next" + i, nextCard, 0f, -40f - i * 56f, 50f, 50f, UIKit.Card);
                nextSlotTexts[i] = UIKit.Label("Letter", nextSlots[i].transform, 0f, 0f, 50f, 50f, "", 17, Color.white, TextAnchor.MiddleCenter, true);
                UIKit.AddOutline(nextSlotTexts[i], 0.8f, 1.5f);
            }

            // ── 고지서 카드 ──
            RectTransform billCard = UIKit.Anchored("BillCard", left, topRight, new Vector2(-16f, -16f), new Vector2(330f, 176f));
            UIKit.AddImage(billCard.gameObject, UIKit.Hud, true);
            UIKit.AnchoredLabel("BillHeader", billCard, topLeft, new Vector2(14f, -10f), new Vector2(150f, 24f), "고지서", 18, UIKit.TextDim, TextAnchor.UpperLeft, true);
            heartsText = UIKit.AnchoredLabel("Hearts", billCard, topRight, new Vector2(-14f, -6f), new Vector2(150f, 28f), "", 24, UIKit.Red, TextAnchor.UpperRight, true);
            billTitleText = UIKit.AnchoredLabel("BillTitle", billCard, topLeft, new Vector2(14f, -36f), new Vector2(300f, 30f), "", 22, Color.white, TextAnchor.UpperLeft, true);
            billAmountText = UIKit.AnchoredLabel("BillAmount", billCard, topLeft, new Vector2(14f, -64f), new Vector2(200f, 36f), "", 28, UIKit.Gold, TextAnchor.UpperLeft, true);
            billMoreText = UIKit.AnchoredLabel("BillMore", billCard, topRight, new Vector2(-14f, -72f), new Vector2(120f, 24f), "", 15, UIKit.TextDim, TextAnchor.UpperRight, false);
            billBar = UIKit.Bar("BillBar", billCard, topLeft, new Vector2(14f, -106f), new Vector2(302f, 10f), new Color(1f, 1f, 1f, 0.12f), UIKit.Green, out billBarImage);
            billPayButton = UIKit.AnchoredButton("Pay", billCard, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(302f, 42f), "납부", 19, PayNextBill);

            // ── 아이템 버튼 (오른쪽 아래) ──
            string[] itemNames = { "다이너마이트", "광석 자석", "황금 커피" };
            Color[] itemColors = { new Color32(255, 120, 100, 255), new Color32(120, 190, 255, 255), UIKit.Gold };
            UnityEngine.Events.UnityAction[] itemActions = { UseDynamite, UseMagnet, UseCoffee };
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 166f;
                itemButtons[i] = UIKit.AnchoredButton("Item" + i, left, new Vector2(0.5f, 0f), new Vector2(x, 16f), new Vector2(158f, 74f), itemNames[i], 17, itemActions[i]);
                itemButtons[i].OnColor = itemColors[i];
            }

            // ── 알림 한 줄 (잠깐 떴다 사라짐) ──
            logText = UIKit.AnchoredLabel("Toast", left, new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(760f, 34f), "", 21, Color.white, TextAnchor.MiddleCenter, true);
            UIKit.AddOutline(logText, 0.95f, 2f);
        }

        private void BuildRightPanel()
        {
            RectTransform panel = UIKit.Stretch("RightPanel", canvasRect);
            panel.anchorMin = new Vector2(0.64f, 0f);
            Image bg = panel.gameObject.AddComponent<Image>();
            bg.color = UIKit.PanelBg;
            bg.raycastTarget = true;

            UIKit.Label("Logo", panel, -140f, -16f, 260f, 44f, "삽질부자", 34, UIKit.Gold, TextAnchor.MiddleLeft, true);
            powerText = UIKit.Label("Power", panel, 120f, -18f, 300f, 44f, "", 17, UIKit.TextDim, TextAnchor.MiddleRight, false);

            string[] tabNames = { "강화", "아이템", "제작", "보석", "일꾼" };
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                tabButtons[i] = UIKit.Button("Tab" + i, panel, -216f + i * 108f, -74f, 102f, 46f, tabNames[i], 19, () => SelectTab(index));
            }

            RectTransform pageArea = UIKit.Rect("Pages", panel, 0f, -136f, 540f, 750f);
            for (int i = 0; i < 5; i++)
            {
                tabPages[i] = UIKit.Rect("Page" + i, pageArea, 0f, 0f, 540f, 750f).gameObject;
            }

            BuildUpgradePage(tabPages[0].transform, tabRefreshers[0]);
            BuildItemPage(tabPages[1].transform, tabRefreshers[1]);
            BuildCraftPage(tabPages[2].transform);
            BuildGemPage(tabPages[3].transform);
            BuildCrewPage(tabPages[4].transform, tabRefreshers[4]);
        }

        private CardUI MakeCard(Transform page, float y, float height, string iconLetter, Color iconColor, UnityEngine.Events.UnityAction onClick)
        {
            CardUI card = new CardUI();
            Image bg = UIKit.Box("Card", page, 0f, y, 540f, height, UIKit.Card);
            Transform t = bg.transform;

            card.Icon = UIKit.Dot("Icon", t, new Vector2(0f, 0.5f), new Vector2(14f, 0f), 58f, iconColor);
            card.IconText = UIKit.AnchoredLabel("IconText", card.Icon.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f), iconLetter, 24, UIKit.TextDark, TextAnchor.MiddleCenter, true);
            card.Title = UIKit.AnchoredLabel("Title", t, new Vector2(0f, 1f), new Vector2(86f, -12f), new Vector2(270f, 30f), "", 22, Color.white, TextAnchor.UpperLeft, true);
            card.Desc = UIKit.AnchoredLabel("Desc", t, new Vector2(0f, 1f), new Vector2(86f, -44f), new Vector2(270f, height - 48f), "", 17, UIKit.TextDim, TextAnchor.UpperLeft, false);
            card.Button = UIKit.AnchoredButton("Buy", t, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(166f, height - 26f), "", 19, onClick);
            return card;
        }

        private void BuildUpgradePage(Transform page, List<Action> refresh)
        {
            const float h = 90f;
            const float gap = 10f;
            int i = 0;

            sellCard = MakeCard(page, -(i++) * (h + gap), h, "창", new Color32(196, 140, 80, 255), SellWarehouse);
            CardUI sell = sellCard;
            refresh.Add(() =>
            {
                sell.Title.text = "창고";
                sell.Desc.text = WarehouseSummary();
                long value = WarehouseValue();
                sell.Button.OnColor = UIKit.ButtonGreen;
                sell.Button.Set(value > 0 ? "판매\n+" + Short(value) + "원" : "비었음", value > 0);
            });

            CardUI sharpen = MakeCard(page, -(i++) * (h + gap), h, "연", new Color32(200, 200, 210, 255), BuySharpen);
            refresh.Add(() =>
            {
                sharpen.Title.text = "곡괭이 연마  <color=#ffcc48>Lv " + sharpenLevel + "</color>";
                sharpen.Desc.text = "클릭 파워 " + ClickPower + " → <color=#6ee68c>" + ((sharpenLevel + 2) * PickaxeMult[pickaxeTier]) + "</color>";
                sharpen.Button.Set(Short(SharpenCost) + "원", money >= SharpenCost);
            });

            CardUI crit = MakeCard(page, -(i++) * (h + gap), h, "치", new Color32(255, 140, 60, 255), BuyCrit);
            refresh.Add(() =>
            {
                crit.Title.text = "치명타 장갑  <color=#ffcc48>Lv " + critLevel + "</color>";
                crit.Desc.text = "치명타 확률 " + Mathf.RoundToInt(CritChance * 100) + "%  (피해 ×5)";
                bool max = critLevel >= MaxCritLevel;
                crit.Button.Set(max ? "최대" : Short(CritCost) + "원", !max && money >= CritCost);
            });

            CardUI drill = MakeCard(page, -(i++) * (h + gap), h, "드", new Color32(255, 196, 40, 255), BuyDrill);
            refresh.Add(() =>
            {
                drill.Title.text = "자동 드릴  <color=#ffcc48>Lv " + drillLevel + "</color>";
                drill.Desc.text = drillLevel == 0 ? "가만히 있어도 비싼 블록부터 팜" : "파워 " + DrillPower + " · " + (1f / DrillInterval).ToString("0.0") + "회/초";
                drill.Button.Set(Short(DrillCost) + "원", money >= DrillCost);
            });

            CardUI cartCard = MakeCard(page, -(i++) * (h + gap), h, "광", new Color32(120, 190, 255, 255), BuyCart);
            refresh.Add(() =>
            {
                string bottleneck = FindBottleneck(out float digPerMin, out float cartPerMin);
                cartCard.Title.text = "광차 엔진  <color=#ffcc48>Lv " + cartLevel + "</color>";
                cartCard.Desc.text = "운반 " + CartSpeed.ToString("0.0") + "개/초 · 대기 " + cart.WaitingCount + "개\n병목: " + (bottleneck == "광차" ? "<color=#ff6a5a>광차</color>" : "채굴");
                cartCard.Button.Set(Short(CartUpgradeCost) + "원", money >= CartUpgradeCost);
            });

            CardUI gold = MakeCard(page, -(i++) * (h + gap), h, "金", UIKit.Gold, BuyGold);
            refresh.Add(() =>
            {
                gold.Title.text = "황금 손  <color=#ffcc48>Lv " + goldLevel + "</color>";
                gold.Desc.text = "모든 수입 ×" + GoldMultiplier.ToString("0.00") + " → <color=#6ee68c>×" + (GoldMultiplier + 0.25f).ToString("0.00") + "</color>";
                gold.Button.Set(Short(GoldCost) + "원", money >= GoldCost);
            });

            CardUI loan = MakeCard(page, -(i++) * (h + gap), h, "빚", UIKit.Red, PayOffLoan);
            refresh.Add(() =>
            {
                loan.Title.text = "땅 대출 갚기";
                loan.Desc.text = "다 갚으면 진짜 부자 엔딩!\n" + Mathf.RoundToInt(Mathf.Clamp01((float)money / GoalMoney) * 100) + "% 모임";
                loan.Button.OnColor = UIKit.ButtonRed;
                loan.Button.Set(Short(GoalMoney) + "원", money >= GoalMoney);
            });
        }

        private void BuildItemPage(Transform page, List<Action> refresh)
        {
            const float h = 100f;
            const float gap = 12f;

            CardUI dyn = MakeCard(page, 0f, h, "폭", new Color32(255, 110, 90, 255), BuyDynamite);
            refresh.Add(() =>
            {
                dyn.Title.text = "다이너마이트  <color=#ffcc48>×" + dynamiteCount + "</color>";
                dyn.Desc.text = "바위 3칸을 한 번에 폭파!\nTNT가 섞여 있으면 연쇄  [1]";
                dyn.Button.Set(Short(DynamiteCost) + "원", money >= DynamiteCost);
            });

            CardUI mag = MakeCard(page, -(h + gap), h, "자", new Color32(120, 190, 255, 255), BuyMagnet);
            refresh.Add(() =>
            {
                mag.Title.text = "광석 자석  <color=#ffcc48>×" + magnetCount + "</color>";
                mag.Desc.text = "광차에 줄 선 광석을\n한 번에 창고로  [2]";
                mag.Button.Set(Short(MagnetCost) + "원", money >= MagnetCost);
            });

            CardUI cof = MakeCard(page, -(h + gap) * 2f, h, "커", UIKit.Gold, BuyCoffee);
            refresh.Add(() =>
            {
                cof.Title.text = "황금 커피  <color=#ffcc48>×" + coffeeCount + "</color>";
                cof.Desc.text = "바로 12초 피버!\n클릭 ×3 · 수입 ×2  [3]";
                cof.Button.Set(Short(CoffeeCost) + "원", money >= CoffeeCost);
            });

            UIKit.Label("ItemHelp", page, 0f, -(h + gap) * 3f - 10f, 520f, 120f,
                "아이템은 왼쪽 아래 버튼이나 키보드 1 · 2 · 3 으로 써요.\n보물상자를 캐면 아이템이 나오기도 해요!", 18, UIKit.TextDim, TextAnchor.UpperCenter);
        }

        private void BuildCraftPage(Transform page)
        {
            Image card = UIKit.Box("CraftCard", page, 0f, 0f, 540f, 400f, UIKit.Card);
            Transform t = card.transform;

            craftIcon = UIKit.Dot("Icon", t, new Vector2(0.5f, 1f), new Vector2(0f, -20f), 90f, Color.white);
            UIKit.AnchoredLabel("IconText", craftIcon.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 90f), "곡", 40, UIKit.TextDark, TextAnchor.MiddleCenter, true);
            craftTitle = UIKit.Label("Title", t, 0f, -118f, 520f, 40f, "", 28, Color.white, TextAnchor.MiddleCenter, true);
            craftSub = UIKit.Label("Sub", t, 0f, -158f, 520f, 30f, "", 20, UIKit.Green, TextAnchor.MiddleCenter, true);
            craftNeeds = UIKit.Label("Needs", t, 0f, -198f, 520f, 64f, "", 21, Color.white, TextAnchor.UpperCenter, true);
            craftSteps = UIKit.Label("Steps", t, 0f, -264f, 500f, 60f, "", 15, UIKit.TextDim, TextAnchor.UpperCenter);
            craftButton = UIKit.Button("Craft", t, 0f, -330f, 500f, 56f, "", 22, CraftNextPickaxe);

            UIKit.Label("TierTitle", page, 0f, -420f, 520f, 30f, "곡괭이 단계", 18, UIKit.TextDim, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < PickaxeNames.Length; i++)
            {
                float x = -225f + i * 90f;
                RectTransform slot = UIKit.Rect("Tier" + i, page, x, -458f, 84f, 110f);
                tierDots[i] = UIKit.Dot("Dot", slot, new Vector2(0.5f, 1f), Vector2.zero, 56f, PickaxeColors[i]);
                UIKit.AnchoredLabel("Mult", tierDots[i].transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f), "×" + PickaxeMult[i], 18, UIKit.TextDark, TextAnchor.MiddleCenter, true);
                UIKit.AnchoredLabel("Name", slot, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(88f, 46f), PickaxeNames[i].Replace(" ", "\n"), 14, UIKit.TextDim, TextAnchor.LowerCenter, false);
            }

            UIKit.Label("CraftHelp", page, 0f, -590f, 520f, 80f, "재료 광석은 창고에서 빠져요.\n제작 순서는 제작법 그래프를 DFS로 탐색해서 정해요.", 16, UIKit.TextDim, TextAnchor.UpperCenter);
        }

        private void BuildGemPage(Transform page)
        {
            UIKit.Label("PouchTitle", page, 0f, 0f, 520f, 28f, "보석함", 19, UIKit.TextDim, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < PouchSize; i++)
            {
                gemSlots[i] = UIKit.Box("Slot" + i, page, -231f + i * 66f, -36f, 60f, 60f, UIKit.Card);
                gemSlotTexts[i] = UIKit.Label("Grade", gemSlots[i].transform, 0f, 0f, 60f, 60f, "", 24, Color.white, TextAnchor.MiddleCenter, true);
                UIKit.AddOutline(gemSlotTexts[i], 0.8f, 1.5f);
            }

            Image best = UIKit.Box("Best", page, 0f, -116f, 540f, 260f, UIKit.Card);
            UIKit.Label("BestTitle", best.transform, 0f, -14f, 520f, 24f, "추천 세트 (백트래킹)", 17, UIKit.TextDim, TextAnchor.MiddleCenter, true);
            gemRankText = UIKit.Label("Rank", best.transform, 0f, -42f, 520f, 54f, "", 40, UIKit.Gold, TextAnchor.MiddleCenter, true);
            gemListText = UIKit.Label("List", best.transform, 0f, -100f, 520f, 30f, "", 19, Color.white, TextAnchor.MiddleCenter, false);
            gemFormulaText = UIKit.Label("Formula", best.transform, 0f, -134f, 520f, 40f, "", 16, UIKit.TextDim, TextAnchor.UpperCenter, false);
            gemSellButton = UIKit.Button("Sell", best.transform, 0f, -190f, 500f, 54f, "", 22, SellBestGemSet);

            string rules =
                "<b>족보</b>   (기본 칩 × 배율)\n" +
                "왕관  같은 빛깔 + 계단 5개   100 × 8\n" +
                "네쌍둥이  같은 등급 4개   60 × 7\n" +
                "보석 가족  3개 + 2개   40 × 4\n" +
                "한 빛깔  같은 색 5개   35 × 4\n" +
                "계단  연속 등급 5개   30 × 4\n" +
                "세쌍둥이 30×3  ·  두 쌍 20×2  ·  쌍둥이 10×2";
            UIKit.Label("Rules", page, 0f, -392f, 500f, 220f, rules, 17, UIKit.TextDim, TextAnchor.UpperLeft);
        }

        private void BuildCrewPage(Transform page, List<Action> refresh)
        {
            const float h = 90f;
            const float gap = 10f;

            for (int i = 0; i < CrewTypes.Length; i++)
            {
                int index = i;
                CrewType type = CrewTypes[i];
                CardUI card = MakeCard(page, -i * (h + gap), h, type.Name.Substring(0, 1), type.Color, () => Hire(index));
                refresh.Add(() =>
                {
                    int hired = hireCounts.TryGetValue(type.Race, out int n) ? n : 0;
                    card.Title.text = type.Name + "  <color=#ffcc48>×" + hired + "</color>";
                    card.Desc.text = type.Desc + "\n월급 " + type.Wage + "원 · " + (type.Job == CrewJob.Digger ? "곡괭이꾼" : "운반꾼");
                    bool full = workers.Count >= MaxWorkers;
                    card.Button.Set(full ? "인원 꽉 참" : Short(HireCost(index)) + "원", !full && money >= HireCost(index));
                });
            }

            Image syn = UIKit.Box("Synergy", page, 0f, -4f * (h + gap), 540f, 330f, UIKit.CardDark);
            UIKit.Label("SynTitle", syn.transform, 0f, -12f, 510f, 28f, "시너지", 20, Color.white, TextAnchor.UpperLeft, true);
            synergyText = UIKit.Label("SynText", syn.transform, 0f, -46f, 510f, 280f, "", 17, UIKit.TextDim);
            refresh.Add(() =>
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("일꾼 " + workers.Count + "/" + MaxWorkers + "  ·  월급 합계 " + Format(TotalWages()));
                sb.AppendLine();
                if (Synergy.ActiveNames.Count == 0) sb.AppendLine("<color=#969eba>발동한 시너지 없음</color>");
                foreach (string name in Synergy.ActiveNames) sb.AppendLine("<color=#6ee68c>● " + name + "</color>");
                sb.AppendLine();
                sb.Append("일꾼은 바위를 같이 때리고, 광맥 러시 때는 작은 광맥부터 캐요.\n\n드워프 2·4  |  인간 3  |  두더지 2  |  로봇 2\n곡괭이꾼 4  |  운반꾼 3");
                synergyText.text = sb.ToString();
            });
        }

        private void BuildTitlePanel()
        {
            RectTransform panel = UIKit.Stretch("TitlePanel", canvasRect);
            UIKit.AddImage(panel.gameObject, new Color32(14, 12, 20, 240), false, true);
            titlePanel = panel.gameObject;

            RectTransform center = UIKit.Anchored("Center", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 760f));
            Text logo = UIKit.Label("Logo", center, 0f, -20f, 1000f, 140f, "삽질부자", 120, UIKit.Gold, TextAnchor.MiddleCenter, true);
            UIKit.AddOutline(logo, 1f, 4f);
            UIKit.Label("Sub", center, 0f, -160f, 1000f, 44f, "땅 파서 부자 되기", 32, Color.white, TextAnchor.MiddleCenter, true);

            string[] chips = { "1인칭 곡괭이질", "콤보 → 피버", "광맥 러시", "보물·보석·TNT" };
            for (int i = 0; i < chips.Length; i++)
            {
                Image chip = UIKit.Box("Chip" + i, center, -330f + i * 220f, -236f, 200f, 52f, UIKit.Card);
                UIKit.Label("ChipText", chip.transform, 0f, 0f, 200f, 52f, chips[i], 20, UIKit.Gold, TextAnchor.MiddleCenter, true);
            }

            UIKit.Label("HowTo", center, 0f, -320f, 900f, 120f,
                "바위 클릭 (또는 스페이스) = 파기   ·   빨리 연타하면 콤보!\n" +
                "<color=#ffcc48>광맥 러시</color>: 벽에 광석이 번지면 이어진 걸 클릭해서 한 번에!\n" +
                "1 · 2 · 3 = 아이템   ·   F1 = 시연용 +1,000원\n" +
                "<color=#ff6a5a>고지서는 75초 안에! 3번 밀리면 파산</color>   ·   대출 " + Short(GoalMoney) + "원 갚으면 엔딩",
                22, UIKit.TextMain, TextAnchor.UpperCenter);

            UIButton start = UIKit.Button("Start", center, 0f, -500f, 360f, 84f, "시작하기", 34, StartGame);
            start.Set("시작하기", true);
        }

        private void BuildEndPanel()
        {
            RectTransform panel = UIKit.Stretch("EndPanel", canvasRect);
            UIKit.AddImage(panel.gameObject, new Color32(10, 8, 14, 235), false, true);
            endPanel = panel.gameObject;

            RectTransform center = UIKit.Anchored("Center", panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 600f));
            endTitle = UIKit.Label("EndTitle", center, 0f, 0f, 1000f, 120f, "", 90, UIKit.Gold, TextAnchor.MiddleCenter, true);
            UIKit.AddOutline(endTitle, 1f, 4f);
            endBody = UIKit.Label("EndBody", center, 0f, -140f, 900f, 260f, "", 26, Color.white, TextAnchor.UpperCenter, false);
            UIButton again = UIKit.Button("Again", center, 0f, -460f, 360f, 80f, "다시 하기", 32, RestartGame);
            again.Set("다시 하기", true);

            endPanel.SetActive(false);
        }

        private void SelectTab(int index)
        {
            currentTab = index;
            for (int i = 0; i < tabPages.Length; i++)
            {
                tabPages[i].SetActive(i == index);
                tabButtons[i].Image.color = i == index ? UIKit.TabOn : UIKit.TabOff;
                tabButtons[i].Label.color = i == index ? UIKit.TextDark : UIKit.TextMain;
            }
            uiTimer = 0f;
        }

        private void ShowEnding(bool win)
        {
            int minutes = Mathf.FloorToInt(gameTime / 60f);
            int seconds = Mathf.FloorToInt(gameTime % 60f);
            string summary = "\n\n플레이 " + minutes + "분 " + seconds + "초   ·   최대 깊이 " + maxDepth + "m\n총 수입 " + Format(totalEarned) + "   ·   등급 " + RankNames[rankIndex];

            if (win)
            {
                endTitle.text = "진짜 부자 달성!";
                endTitle.color = UIKit.Gold;
                endBody.text = "땅 대출을 전부 갚았어요. 이제 이 땅은 온전히 당신 거예요." + summary;
            }
            else
            {
                endTitle.text = "파산...";
                endTitle.color = UIKit.Red;
                endBody.text = "고지서를 " + MaxStrikes + "번 연체해서 땅을 압류당했어요." + summary;
            }

            endPanel.SetActive(true);
        }

        private void RestartGame()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        // ════════════════════════════════════════ 연출 ════════════════════════════════════════

        private void AddLog(string message)
        {
            logLines.Add(message);
            while (logLines.Count > 3) logLines.RemoveAt(0);
            toastTimer = 2.8f;
            if (logText != null) logText.text = message;
        }

        private bool WorldToLocal(Vector3 worldPos, out Vector2 local)
        {
            local = Vector2.zero;
            if (cam == null || floatLayer == null) return false;
            Vector3 screen = cam.WorldToScreenPoint(worldPos);
            if (screen.z < 0f) return false;
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(floatLayer, screen, null, out local);
        }

        private Vector2 UIToLocal(RectTransform target)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(floatLayer, target.position, null, out Vector2 local);
            return local;
        }

        private void ShowWorldText(Vector3 worldPos, string message, Color color, int size, float life)
        {
            if (!WorldToLocal(worldPos + new Vector3(0f, 0.2f, -0.6f), out Vector2 local)) return;

            RectTransform rt = UIKit.Anchored("Float", floatLayer, new Vector2(0.5f, 0.5f), local, new Vector2(420f, 60f));
            Text t = UIKit.SetupText(rt.gameObject, message, size, color, TextAnchor.MiddleCenter, true);
            UIKit.AddOutline(t, 0.95f, 2.5f);
            FloatingText ft = rt.gameObject.AddComponent<FloatingText>();
            ft.Life = life;
        }

        private void ShowBanner(string title, string sub, Color color)
        {
            if (bannerLayer == null) return;
            if (currentBanner != null) Destroy(currentBanner);

            RectTransform root = UIKit.Anchored("Banner", bannerLayer, new Vector2(0.32f, 0.5f), new Vector2(0f, 110f), new Vector2(900f, 170f));
            root.pivot = new Vector2(0.5f, 0.5f);
            Image strip = UIKit.AddImage(root.gameObject, new Color(0f, 0f, 0f, 0.55f), true);
            Text big = UIKit.AnchoredLabel("Title", root, new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(900f, 96f), title, 66, color, TextAnchor.MiddleCenter, true);
            big.rectTransform.pivot = new Vector2(0.5f, 1f);
            UIKit.AddOutline(big, 1f, 3f);
            Text small = UIKit.AnchoredLabel("Sub", root, new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(900f, 44f), sub, 28, Color.white, TextAnchor.MiddleCenter, true);
            small.rectTransform.pivot = new Vector2(0.5f, 0f);
            root.gameObject.AddComponent<BannerPop>();
            currentBanner = root.gameObject;
        }

        private void SpawnCoins(Vector3 worldPos, long amount)
        {
            if (!WorldToLocal(worldPos, out Vector2 from) || coinIcon == null) return;
            int count = Mathf.Clamp(Mathf.CeilToInt(Mathf.Log10(amount + 1) * 2f), 1, 8);
            SpawnCoinBurst(from, count);
        }

        private void SpawnUICoins(Vector2 from, int count)
        {
            SpawnCoinBurst(from, count);
        }

        private void SpawnCoinBurst(Vector2 from, int count)
        {
            Vector2 to = UIToLocal(coinIcon);
            for (int i = 0; i < count; i++)
            {
                Image coin = UIKit.Dot("CoinFly", floatLayer, new Vector2(0.5f, 0.5f), from, 26f, UIKit.Gold);
                coin.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                UIKit.AddOutline(coin, 0.6f, 1.5f);
                CoinFly fly = coin.gameObject.AddComponent<CoinFly>();
                fly.From = from + UnityEngine.Random.insideUnitCircle * 30f;
                fly.To = to;
                fly.Duration = 0.45f + i * 0.05f;
                bool first = i == 0;
                fly.OnArrive = () =>
                {
                    if (moneyPunch != null) moneyPunch.Punch(0.18f);
                    if (first && sound != null) sound.Play(sound.Coin, 0.35f);
                };
            }
        }

        private Vector2 SellButtonPos()
        {
            if (sellCard == null) return Vector2.zero;
            return UIToLocal(sellCard.Button.Image.rectTransform);
        }

        // ════════════════════════════════════════ 새로고침 ════════════════════════════════════════

        private void RefreshUI(float dt)
        {
            if (moneyText == null) return;

            // 돈은 촤라락 올라가게
            displayMoney += (money - displayMoney) * Mathf.Min(1f, dt * 12f);
            if (Math.Abs(money - displayMoney) < 1.0) displayMoney = money;
            long shown = (long)Math.Round(displayMoney);
            if (shown != lastShownMoney)
            {
                lastShownMoney = shown;
                moneyText.text = shown.ToString("N0");
            }

            RefreshCombo();
            RefreshBillCard();
            RefreshEventBar();
            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                Color tc = logText.color;
                tc.a = Mathf.Clamp01(toastTimer / 0.6f);
                logText.color = tc;
            }

            uiTimer -= dt;
            if (uiTimer > 0f) return;
            uiTimer = 0.15f;

            incomeText.text = "+" + Short((long)IncomePerSecond) + "원/초";
            powerText.text = PickaxeNames[pickaxeTier] + " · 클릭 파워 <color=#ffcc48>" + ClickPower + "</color>";
            depthText.text = maxDepth == 0 ? "지상 · 파기 시작!" : "지하 " + maxDepth + "m · " + LayerNames[layerIndex];

            rankText.text = RankNames[rankIndex];
            if (rankIndex + 1 < RankNames.Length)
            {
                long from = RankMoney[rankIndex];
                long to = RankMoney[rankIndex + 1];
                rankNextText.text = "다음: " + RankNames[rankIndex + 1];
                UIKit.SetBar(rankBar, (float)(totalEarned - from) / (to - from));
            }
            else
            {
                rankNextText.text = "최고 등급!";
                UIKit.SetBar(rankBar, 1f);
            }

            itemButtons[0].Set("[1] 다이너마이트\n×" + dynamiteCount, dynamiteCount > 0);
            itemButtons[1].Set("[2] 광석 자석\n×" + magnetCount, magnetCount > 0);
            itemButtons[2].Set("[3] 황금 커피\n×" + coffeeCount, coffeeCount > 0);

            RefreshNextBlocks();
            foreach (Action action in tabRefreshers[currentTab]) action();
            if (currentTab == 2) RefreshCraft();
            if (currentTab == 3) RefreshGems();
        }

        private void RefreshCombo()
        {
            bool show = IsRunning && (combo >= 3 || IsFever);
            if (comboRoot.activeSelf != show) comboRoot.SetActive(show);
            if (!show) return;

            if (IsFever)
            {
                comboText.text = "FEVER  " + feverTimer.ToString("0.0") + "초";
                comboText.color = Color.Lerp(UIKit.Gold, new Color32(255, 120, 60, 255), Mathf.PingPong(Time.time * 4f, 1f));
                comboText.fontSize = 38;
                UIKit.SetBar(comboBar, feverTimer / FeverSeconds);
                comboBarImage.color = new Color32(255, 120, 60, 255);
            }
            else
            {
                comboText.text = "콤보 " + combo + "   ×" + ComboMultiplier.ToString("0.0");
                comboText.color = UIKit.Gold;
                comboText.fontSize = 30;
                UIKit.SetBar(comboBar, (combo % FeverCombo) / (float)FeverCombo);
                comboBarImage.color = UIKit.Gold;
            }
        }

        private void RefreshBillCard()
        {
            StringBuilder hearts = new StringBuilder();
            for (int i = 0; i < MaxStrikes; i++)
            {
                hearts.Append(i < MaxStrikes - strikes ? "<color=#ff6a5a>♥</color>" : "<color=#444a60>♥</color>");
            }
            string heartString = hearts.ToString();
            if (heartsText.text != heartString) heartsText.text = heartString;

            int selectedId = billScheduler.SelectNextBill(bills);
            Bill next = bills.Find(b => b.Id == selectedId);
            if (next == null)
            {
                float wait = Mathf.Max(0f, nextBillTime - gameTime);
                billTitleText.text = "고지서 없음";
                billAmountText.text = "";
                billMoreText.text = "다음 " + Mathf.CeilToInt(wait) + "초";
                UIKit.SetBar(billBar, wait / BillInterval);
                billBarImage.color = UIKit.Blue;
                billPayButton.Set("낼 고지서 없음", false);
                return;
            }

            float left = Mathf.Max(0f, next.Deadline - gameTime);
            billTitleText.text = new string('★', next.Priority) + " " + next.Title;
            billAmountText.text = Format(next.Amount);
            billMoreText.text = Mathf.CeilToInt(left) + "초" + (bills.Count > 1 ? "  (+" + (bills.Count - 1) + "장)" : "");
            UIKit.SetBar(billBar, left / BillTimeLimit);
            billBarImage.color = left < 15f ? Color.Lerp(UIKit.Red, Color.white, Mathf.PingPong(Time.time * 4f, 1f) * 0.4f) : (left < 35f ? UIKit.Gold : UIKit.Green);
            billPayButton.OnColor = UIKit.ButtonGreen;
            billPayButton.Set(money >= next.Amount ? "납부하기" : "돈 부족", money >= next.Amount);
        }

        private string WarehouseSummary()
        {
            StringBuilder sb = new StringBuilder();
            int shown = 0;
            foreach (OreInfo info in catalog.All)
            {
                if (info.Kind != BlockKind.Ore) continue;
                int count = warehouse.TryGetValue(info.Id, out int n) ? n : 0;
                if (count == 0) continue;
                if (shown > 0) sb.Append(shown % 3 == 0 ? "\n" : "  ");
                sb.Append(info.Name + " " + count);
                shown++;
            }
            if (shown == 0) sb.Append("광석을 캐면 여기 쌓여요");
            return sb.ToString();
        }

        private void RefreshCraft()
        {
            for (int i = 0; i < tierDots.Length; i++)
            {
                Color c = PickaxeColors[i];
                tierDots[i].color = i <= pickaxeTier ? c : new Color(c.r * 0.3f, c.g * 0.3f, c.b * 0.3f, 1f);
            }

            if (!HasNextPickaxe)
            {
                craftIcon.color = PickaxeColors[pickaxeTier];
                craftTitle.text = PickaxeNames[pickaxeTier];
                craftSub.text = "최고 곡괭이 완성!";
                craftNeeds.text = "";
                craftSteps.text = "";
                craftButton.Set("완료", false);
                return;
            }

            string target = NextPickaxeName;
            ProductionPlan plan = smeltingPlanner.BuildPlan(target, recipes);
            Dictionary<string, int> needs = smeltingPlanner.CountRawNeeds(target, recipes);

            craftIcon.color = PickaxeColors[pickaxeTier + 1];
            craftTitle.text = target;
            craftSub.text = "클릭 파워 ×" + PickaxeMult[pickaxeTier] + "  →  ×" + PickaxeMult[pickaxeTier + 1];

            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, int> need in needs)
            {
                int have = HaveOre(need.Key);
                string color = have >= need.Value ? "#6ee68c" : "#ff6a5a";
                if (sb.Length > 0) sb.Append("    ");
                sb.Append("<color=" + color + ">" + need.Key + " " + Mathf.Min(have, need.Value) + "/" + need.Value + "</color>");
            }
            craftNeeds.text = sb.ToString();
            craftSteps.text = "제작 순서: " + string.Join(" → ", plan.Steps);
            craftButton.Set(CanCraft(needs) ? "만들기!" : "광석이 부족해요", CanCraft(needs));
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
                    gemSlots[i].color = UIKit.Card;
                    gemSlotTexts[i].text = "";
                }
            }

            GemSetResult best = BestGemSet();
            if (best.Gems.Count == 0)
            {
                gemRankText.text = "-";
                gemListText.text = "보석이 없어요";
                gemFormulaText.text = "18m 아래에서 반짝이는 보석을 찾아보세요";
                gemSellButton.Set("팔 보석 없음", false);
                return;
            }

            List<string> names = new List<string>();
            foreach (GemData gem in best.Gems) names.Add(GemData.ColorName(gem.Color) + " " + gem.Grade);

            gemRankText.text = GemSetResult.RankName(best.Rank);
            gemListText.text = string.Join("  ·  ", names);
            gemFormulaText.text = "(" + best.BaseChips + " + " + best.GemChips + ") × " + best.Multiplier + " = " + best.Score + "점   ·   " + gemAdvisor.SearchedCount + "가지 조합 확인";
            gemSellButton.OnColor = UIKit.ButtonGreen;
            gemSellButton.Set("세트 판매  +" + Format(GemSetMoney(best)), true);
        }

        private void RefreshEventBar()
        {
            bool show = IsRunning && EventActive;
            if (eventRoot.activeSelf != show) eventRoot.SetActive(show);
            if (!show) return;
            eventText.text = "광맥 러시  " + EventTimeLeft.ToString("0.0") + "초  ·  이어진 광석을 클릭!";
            UIKit.SetBar(eventBar, EventTimeLeft / EventDuration);
        }

        /// <summary>스택에서 다음에 올라올 블록 5개 (GetItemsFromTop)</summary>
        private void RefreshNextBlocks()
        {
            BlockData[] items = shaft.GetItemsFromTop();
            for (int i = 0; i < nextSlots.Length; i++)
            {
                int index = i + 1;
                if (index < items.Length)
                {
                    OreInfo info = catalog.Get(items[index].OreId);
                    nextSlots[i].color = PreviewColor(items[index]);
                    bool special = info.Kind != BlockKind.Dirt && info.Kind != BlockKind.Stone;
                    nextSlotTexts[i].text = special ? info.Name.Substring(0, 1) : "";
                }
                else
                {
                    nextSlots[i].color = UIKit.CardDark;
                    nextSlotTexts[i].text = "";
                }
            }
        }
    }
}
