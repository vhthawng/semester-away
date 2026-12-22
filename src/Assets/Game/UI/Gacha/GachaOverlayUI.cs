using System.Collections;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HocKyDauTien.Game.UI.Gacha
{
    /// <summary>
    /// Celestial midnight-navy & antique-gold Wish Shop (SHOP ĐỒ) overlay featuring:
    /// - Animated golden decagon Wish Wheel with per-banner item medallions
    /// - 4-frame Capsule crack-open + rotating Starburst & Shockwave reveal VFX
    /// - Ornate rarity frames (Common/Rare/Epic/Legendary) around result cards
    /// - Giftcode redemption with itemized Reward Summary Popup
    /// </summary>
    public sealed class GachaOverlayUI : MonoBehaviour
    {
        const string UiArtRoot = "Assets/Game/Art/Gacha/UI/";

        sealed class TabVisual
        {
            public Image background;
            public TextMeshProUGUI label;
        }

        static GachaOverlayUI instance;
        public static bool IsOpen => instance != null && instance.panelRoot != null && instance.panelRoot.activeSelf;

        static readonly Color NavyBg = new Color(0.11f, 0.14f, 0.24f, 1f);
        static readonly Color NavyPanel = new Color(0.14f, 0.18f, 0.30f, 1f);
        static readonly Color AntiqueGold = new Color(0.88f, 0.72f, 0.38f, 1f);
        static readonly Color CreamText = new Color(0.98f, 0.95f, 0.88f, 1f);
        static readonly Color GoldBtn = new Color(0.90f, 0.68f, 0.24f, 1f);
        static readonly Color SlateBtn = new Color(0.24f, 0.32f, 0.48f, 1f);
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        static TMP_FontAsset displayFont;
        static TMP_FontAsset bodyFont;
        static TMP_FontAsset bodyBoldFont;

        GameObject panelRoot;
        GameObject giftPopupRoot;
        GameObject poolPopupRoot;
        TextMeshProUGUI poolPopupTitle;
        TextMeshProUGUI poolPopupFootText;
        RectTransform poolPopupGrid;
        TextMeshProUGUI giftPopupBody;
        TextMeshProUGUI coinsText;
        TextMeshProUGUI bannerTitleText;
        TextMeshProUGUI bannerDescText;
        TextMeshProUGUI pityRareText;
        TextMeshProUGUI pityLegendaryText;
        TextMeshProUGUI statusText;
        RectTransform resultsContainer;
        TMP_InputField giftCodeInput;
        Button roll1Button;
        Button roll10Button;
        readonly Dictionary<string, TabVisual> tabVisuals = new Dictionary<string, TabVisual>();

        // Animated Wish Wheel & Reveal VFX
        RectTransform wheelSpinRoot;
        RectTransform wheelMedallionsRoot;
        readonly List<GachaItemDef> wheelItems = new List<GachaItemDef>();
        GameObject revealOverlay;
        Image revealStarburst;
        Image revealShockwave;
        Image revealCapsule;
        Image revealItemIcon;
        Image revealItemFrame;
        Image revealRing;
        GameObject revealInfoRoot;
        TextMeshProUGUI revealCaption;
        TextMeshProUGUI revealNameText;
        TextMeshProUGUI revealRarityText;
        Image revealRarityChip;
        Image revealRarityDot;
        Image revealRarityStar;
        TextMeshProUGUI revealStatusText;
        Image revealStatusChip;
        Image revealStatusDot;
        TextMeshProUGUI revealCategoryText;
        Image revealCategoryChip;
        Image revealCategoryDot;
        TextMeshProUGUI revealDescText;
        TextMeshProUGUI revealFooterText;
        GameObject revealNewBadge;
        Image revealNewBadgeImg;
        TextMeshProUGUI revealNewBadgeText;
        Button revealCloseBtn;
        Coroutine spinRoutine;
        bool isSpinning;
        readonly List<GameObject> temporarilyHiddenHud = new List<GameObject>();

        string activeBannerId = GameIds.GACHA_BANNER_OUTFIT;

        public static GachaOverlayUI EnsureInstance()
        {
            if (instance != null) return instance;
            var existing = FindAnyObjectByType<GachaOverlayUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                instance = existing;
                return instance;
            }
            var go = new GameObject("GachaOverlayUI");
            instance = go.AddComponent<GachaOverlayUI>();
            DontDestroyOnLoad(go);
            instance.BuildUI();
            return instance;
        }

        public static void OpenModal(string bannerId = null)
        {
            var ui = EnsureInstance();
            if (BackpackOverlayUI.IsOpen) BackpackOverlayUI.Close();
            if (!string.IsNullOrEmpty(bannerId))
                ui.activeBannerId = bannerId;
            BackpackOverlayUI.SetHudHidden(ui.temporarilyHiddenHud, true);
            if (ui.wheelSpinRoot != null) ui.wheelSpinRoot.localRotation = Quaternion.identity;
            ui.panelRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Journal);
            ui.RefreshView();
        }

        public static void OpenBag() => BackpackOverlayUI.Open();

        public static void CloseModal()
        {
            if (instance == null || instance.panelRoot == null) return;
            if (instance.spinRoutine != null) { instance.StopCoroutine(instance.spinRoutine); instance.spinRoutine = null; }
            instance.isSpinning = false;
            if (instance.wheelSpinRoot != null) instance.wheelSpinRoot.localRotation = Quaternion.identity;
            if (instance.revealOverlay != null) instance.revealOverlay.SetActive(false);
            if (instance.giftPopupRoot != null) instance.giftPopupRoot.SetActive(false);
            if (instance.poolPopupRoot != null) instance.poolPopupRoot.SetActive(false);
            instance.panelRoot.SetActive(false);
            BackpackOverlayUI.SetHudHidden(instance.temporarilyHiddenHud, false);
            if (InputContextManager.Current == InputContext.Journal || InputContextManager.Current == InputContext.TextInput)
                InputContextManager.ResetToExploration();
        }

        void Update()
        {
            if (!IsOpen) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (poolPopupRoot != null && poolPopupRoot.activeSelf)
                    poolPopupRoot.SetActive(false);
                else if (giftPopupRoot != null && giftPopupRoot.activeSelf)
                    giftPopupRoot.SetActive(false);
                else if (revealOverlay != null && revealOverlay.activeSelf && !isSpinning)
                    revealOverlay.SetActive(false);
                else if (!isSpinning)
                    CloseModal();
            }
        }

        void BuildUI()
        {
            displayFont = LoadFont(UiTheme.DisplayFontPath);
            bodyFont = LoadFont(UiTheme.FontAssetPath);
            bodyBoldFont = LoadFont(UiTheme.FontBoldPath);

            var canvasGo = new GameObject("GachaCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasGo.AddComponent<GraphicRaycaster>();

            panelRoot = new GameObject("PanelRoot");
            panelRoot.transform.SetParent(canvasGo.transform, false);
            Stretch(panelRoot.AddComponent<RectTransform>());
            var backdrop = panelRoot.AddComponent<Image>();
            backdrop.sprite = LoadSprite(UiArtRoot + "ui-bg.png");
            backdrop.color = Color.white;
            backdrop.raycastTarget = true;

            // Main window frame
            var windowRt = CreateRect(panelRoot.transform, "MainWindow", 0f, 0f, 1040f, 644f);
            windowRt.anchorMin = windowRt.anchorMax = new Vector2(0.5f, 0.5f);
            windowRt.pivot = new Vector2(0.5f, 0.5f);
            windowRt.anchoredPosition = Vector2.zero;
            var windowImg = windowRt.gameObject.AddComponent<Image>();
            windowImg.sprite = LoadSprite(UiArtRoot + "ui-window-frame.png");
            windowImg.raycastTarget = false;

            AddCorner(windowRt, "CornerTL", -4f, -4f, 1f, 1f);
            AddCorner(windowRt, "CornerTR", 966f, -4f, -1f, 1f);
            AddCorner(windowRt, "CornerBL", -4f, 570f, 1f, -1f);
            AddCorner(windowRt, "CornerBR", 966f, 570f, -1f, -1f);

            var content = CreateRect(windowRt, "Content", 40f, 26f, 960f, 592f);

            // Header ----------------------------------------------------------
            var title = CreateLabel(content, "Title", "SHOP ĐỒ", 28f, 0f, 360f, 34f, 30f, displayFont, Color.white, TextAlignmentOptions.MidlineLeft);
            title.characterSpacing = 2f;
            ApplyGoldText(title);

            var subtitle = CreateLabel(content, "Subtitle", "VÒNG QUAY MAY MẮN", 30f, 31f, 360f, 14f, 10.5f, bodyFont, new Color(0.953f, 0.851f, 0.553f, 0.9f), TextAlignmentOptions.MidlineLeft);
            subtitle.characterSpacing = 20f;

            var coinPill = CreateUiImage(content, "CoinPill", "ui-coin-pill", 754f, 5f, 156f, 36f);
            CreateImageAt(coinPill.transform, "CoinIcon", "Assets/Game/Art/Survival/Icons/icon-coin.png", 8f, 4f, 26f, 26f);
            CreateLabel(coinPill.transform, "CoinLabel", "Xu", 38f, 8f, 28f, 20f, 12f, bodyBoldFont, new Color(0.804f, 0.843f, 0.949f), TextAlignmentOptions.MidlineLeft);
            coinsText = CreateLabel(coinPill.transform, "Coins", "0", 64f, 2f, 84f, 32f, 18f, displayFont, new Color(1f, 0.89f, 0.56f), TextAlignmentOptions.MidlineLeft);
            coinsText.textWrappingMode = TextWrappingModes.NoWrap;

            var closeBtn = CreateUiImage(content, "CloseBtn", "ui-close-btn", 922f, 4f, 38f, 38f, true);
            var closeAction = closeBtn.gameObject.AddComponent<Button>();
            closeAction.targetGraphic = closeBtn;
            closeAction.transition = Selectable.Transition.None;
            closeAction.onClick.AddListener(CloseModal);

            // Tabs ------------------------------------------------------------
            var tabRow = CreateRect(content, "Tabs", 0f, 53f, 960f, 38f);
            float tabW = (960f - 3f * 8f - 110f) / 3f;
            CreateTab(tabRow, GameIds.GACHA_BANNER_OUTFIT, "Trang Phục & Thẻ SV", 0f, tabW, false);
            CreateTab(tabRow, GameIds.GACHA_BANNER_AI, "Công Cụ AI", tabW + 8f, tabW, false);
            CreateTab(tabRow, GameIds.GACHA_BANNER_SUPPORT, "Hỗ Trợ & Chìa Khóa", (tabW + 8f) * 2f, tabW, false);
            CreateTab(tabRow, "bag", "Túi Đồ", 850f, 110f, true);

            // Body ------------------------------------------------------------
            var body = CreateRect(content, "Body", 0f, 101f, 960f, 441f);

            // LEFT: golden decagon Wish Wheel with per-banner item medallions
            var wheelCol = CreateRect(body, "WheelColumn", 0f, 0f, 364f, 441f);
            var wheelWrap = CreateRect(wheelCol, "WheelWrap", 4f, 30f, 356f, 356f);
            wheelSpinRoot = CreateRect(wheelWrap, "SpinRoot", 0f, 0f, 356f, 356f);
            wheelSpinRoot.anchorMin = wheelSpinRoot.anchorMax = new Vector2(0f, 1f);
            wheelSpinRoot.pivot = new Vector2(0.5f, 0.5f);
            wheelSpinRoot.anchoredPosition = new Vector2(178f, -178f);
            wheelSpinRoot.sizeDelta = new Vector2(356f, 356f);

            var wheelDisc = CreateStretchedImage(wheelSpinRoot, "WheelDisc", UiArtRoot + "ui-wheel-gold.png");
            wheelDisc.raycastTarget = false;
            wheelMedallionsRoot = CreateRect(wheelSpinRoot, "WheelItems", 0f, 0f, 356f, 356f);
            Stretch(wheelMedallionsRoot);

            var hub = CreateCenteredImage(wheelWrap, "Hub", "ui-hub-star", 128f, 128f);
            hub.raycastTarget = false;

            var pointer = CreateUiImage(wheelWrap, "Pointer", "ui-pointer-gold", 0f, 0f, 46f, 52f);
            var pRt = pointer.rectTransform;
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 1f);
            pRt.pivot = new Vector2(0.5f, 1f);
            pRt.anchoredPosition = new Vector2(0f, 24f);
            pRt.sizeDelta = new Vector2(46f, 52f);

            var caption = CreateLabel(wheelCol, "WheelCaption", "VÒNG QUAY MAY MẮN", 4f, 390f, 356f, 18f, 13.5f, displayFont, new Color(1f, 0.894f, 0.627f), TextAlignmentOptions.Center);
            caption.characterSpacing = 11f;
            CreateImageAt(caption.transform, "DotL", UiArtRoot + "ui-dot-gold.png", 62f, 5f, 7f, 7f);
            CreateImageAt(caption.transform, "DotR", UiArtRoot + "ui-dot-gold.png", 287f, 5f, 7f, 7f);

            // RIGHT: Banner Info + Results Grid + Pull Actions
            var right = CreateRect(body, "RightColumn", 378f, 0f, 582f, 441f);
            bannerTitleText = CreateLabel(right, "BannerTitle", "", 0f, 0f, 540f, 32f, 23f, displayFont, Color.white, TextAlignmentOptions.MidlineLeft);
            bannerTitleText.characterSpacing = 1f;
            ApplyGoldText(bannerTitleText);

            var infoBtn = CreateUiImage(right, "PoolInfoBtn", "ui-info-btn", 554f, 2f, 28f, 28f, true);
            var infoAction = infoBtn.gameObject.AddComponent<Button>();
            infoAction.targetGraphic = infoBtn;
            infoAction.transition = Selectable.Transition.None;
            infoAction.onClick.AddListener(OpenPoolPopup);

            bannerDescText = CreateLabel(right, "BannerDesc", "", 0f, 34f, 582f, 18f, 13f, bodyFont, new Color(0.86f, 0.894f, 0.984f), TextAlignmentOptions.MidlineLeft);
            bannerDescText.textWrappingMode = TextWrappingModes.NoWrap;
            bannerDescText.overflowMode = TextOverflowModes.Ellipsis;

            var chipRare = CreateUiImage(right, "PityRareChip", "ui-pity-chip", 0f, 55f, 190f, 22f);
            pityRareText = CreateLabel(chipRare.transform, "PityRare", "", 10f, 0f, 172f, 22f, 11.5f, bodyBoldFont, new Color(1f, 0.894f, 0.627f), TextAlignmentOptions.MidlineLeft);
            pityRareText.textWrappingMode = TextWrappingModes.NoWrap;

            var chipLegend = CreateUiImage(right, "PityLegendChip", "ui-pity-chip", 198f, 55f, 160f, 22f);
            pityLegendaryText = CreateLabel(chipLegend.transform, "PityLegend", "", 10f, 0f, 146f, 22f, 11.5f, bodyBoldFont, new Color(1f, 0.894f, 0.627f), TextAlignmentOptions.MidlineLeft);
            pityLegendaryText.textWrappingMode = TextWrappingModes.NoWrap;

            var gridRt = CreateRect(right, "ResultsGrid", 0f, 85f, 582f, 252f);
            resultsContainer = gridRt;
            var grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(110f, 122f);
            grid.spacing = new Vector2(8f, 8f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            // Cost chips above the two pull buttons
            var cost1 = CreateUiImage(right, "Cost1", "ui-cost-pill", 189f, 367f, 104f, 24f);
            CreateImageAt(cost1.transform, "Coin", "Assets/Game/Art/Survival/Icons/icon-coin.png", 6f, 3f, 18f, 18f);
            CreateLabel(cost1.transform, "Amount", "100", 27f, 0f, 40f, 24f, 14f, displayFont, new Color(1f, 0.89f, 0.56f), TextAlignmentOptions.MidlineLeft);
            CreateLabel(cost1.transform, "Unit", "Xu", 63f, 1f, 34f, 22f, 11f, bodyBoldFont, new Color(0.945f, 0.863f, 0.658f), TextAlignmentOptions.MidlineLeft);

            var cost10 = CreateUiImage(right, "Cost10", "ui-cost-pill", 418f, 367f, 104f, 24f);
            CreateImageAt(cost10.transform, "Coin", "Assets/Game/Art/Survival/Icons/icon-coin.png", 6f, 3f, 18f, 18f);
            CreateLabel(cost10.transform, "Amount", "900", 27f, 0f, 40f, 24f, 14f, displayFont, new Color(1f, 0.89f, 0.56f), TextAlignmentOptions.MidlineLeft);
            CreateLabel(cost10.transform, "Unit", "Xu", 63f, 1f, 34f, 22f, 11f, bodyBoldFont, new Color(0.945f, 0.863f, 0.658f), TextAlignmentOptions.MidlineLeft);

            roll1Button = CreateActionButton(right, "Roll1", "ui-btn-blue", 138f, 395f, 206f, 46f, "QUAY 1 LẦN", Color.white, 19f, () => OnRoll(1));
            roll10Button = CreateActionButton(right, "Roll10", "ui-btn-gold", 358f, 395f, 224f, 46f, "QUAY 10 LẦN", new Color(0.23f, 0.13f, 0.012f), 19f, () => OnRoll(10));

            // Footer: Giftcode -------------------------------------------------
            var footerLine = CreateRect(content, "FooterLine", 0f, 550f, 960f, 1f).gameObject.AddComponent<Image>();
            footerLine.color = new Color(1f, 0.863f, 0.549f, 0.18f);
            footerLine.raycastTarget = false;

            CreateLabel(content, "GiftLabel", "Giftcode:", 0f, 558f, 78f, 34f, 15f, displayFont, new Color(1f, 0.843f, 0.478f), TextAlignmentOptions.MidlineLeft);

            giftCodeInput = CreateInputField(content, "GiftInput", "Nhập mã (vd: KHTN-GACHA-FULL-2026)", 86f, 558f, 330f, 34f);
            giftCodeInput.onSelect.AddListener(_ => InputContextManager.SetContext(InputContext.TextInput));
            giftCodeInput.onDeselect.AddListener(_ => { if (IsOpen) InputContextManager.SetContext(InputContext.Journal); });

            CreateActionButton(content, "RedeemBtn", "ui-btn-redeem", 426f, 558f, 125f, 34f, "Nhận quà", new Color(0.23f, 0.13f, 0.012f), 15f, OnRedeemGiftCode);

            statusText = CreateLabel(content, "StatusText", "", 560f, 554f, 400f, 42f, 12.5f, bodyFont, new Color(0.624f, 0.91f, 0.659f), TextAlignmentOptions.MidlineRight);
            statusText.textWrappingMode = TextWrappingModes.NoWrap;

            BuildRevealOverlay(panelRoot.transform);
            BuildGiftcodePopup(panelRoot.transform);
            BuildPoolPopup(panelRoot.transform);
            UpdateTabVisuals();
            panelRoot.SetActive(false);
        }

        void CreateTab(Transform parent, string id, string label, float x, float width, bool isBag)
        {
            var bg = CreateUiImage(parent, "Tab_" + id, isBag ? "ui-tab-brown" : "ui-tab-blue", x, 0f, width, 38f, true);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            if (isBag)
                btn.onClick.AddListener(() => { CloseModal(); BackpackOverlayUI.Open(); });
            else
                btn.onClick.AddListener(() => SwitchBanner(id));

            var lbl = CreateLabel(bg.transform, "Label", label, 0f, 0f, width, 38f, 12.5f, bodyBoldFont,
                isBag ? new Color(1f, 0.914f, 0.816f) : new Color(0.91f, 0.933f, 1f), TextAlignmentOptions.Center);
            Stretch(lbl.rectTransform);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;

            if (!isBag)
                tabVisuals[id] = new TabVisual { background = bg, label = lbl };
        }

        void UpdateTabVisuals()
        {
            Sprite blue = LoadSprite(UiArtRoot + "ui-tab-blue.png");
            Sprite gold = LoadSprite(UiArtRoot + "ui-tab-gold.png");
            foreach (var kv in tabVisuals)
            {
                bool active = kv.Key == activeBannerId;
                if (kv.Value.background != null)
                    kv.Value.background.sprite = active ? gold : blue;
                if (kv.Value.label != null)
                    kv.Value.label.color = active ? new Color(0.227f, 0.137f, 0.016f) : new Color(0.91f, 0.933f, 1f);
            }
        }

        Button CreateActionButton(Transform parent, string name, string spriteName, float x, float y, float w, float h,
            string label, Color labelColor, float fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var bg = CreateUiImage(parent, name, spriteName, x, y, w, h, true);
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.98f, 1f, 1f);
            colors.pressedColor = new Color(0.82f, 0.85f, 0.92f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.57f, 0.64f, 0.85f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            var lbl = CreateLabel(bg.transform, "Label", label, 0f, 0f, w, h, fontSize, displayFont, labelColor, TextAlignmentOptions.Center);
            Stretch(lbl.rectTransform);
            lbl.characterSpacing = 1f;
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
            return btn;
        }

        void RefreshWheelMedallions()
        {
            if (wheelMedallionsRoot == null) return;
            ClearChildren(wheelMedallionsRoot);
            var banner = GachaCatalog.GetBanner(activeBannerId);
            if (banner == null) return;

            string[] order;
            switch (activeBannerId)
            {
                case GameIds.GACHA_BANNER_AI:
                    order = new[]
                    {
                        GameIds.ITEM_AI_MAX, GameIds.ITEM_AI_PRO, GameIds.ITEM_AI_FREE
                    };
                    break;
                case GameIds.GACHA_BANNER_SUPPORT:
                    order = new[]
                    {
                        GameIds.ITEM_EARPIECE_BT, GameIds.ITEM_KEY_ROOFTOP, GameIds.ITEM_KEY_BASEMENT,
                        GameIds.ITEM_FLASHLIGHT, GameIds.ITEM_CARTON_BOX, GameIds.ITEM_SMOKE_BOMB
                    };
                    break;
                default:
                    order = new[]
                    {
                        GameIds.ITEM_OUTFIT_CR7, GameIds.ITEM_CARD_GOLD, GameIds.ITEM_OUTFIT_T1,
                        GameIds.ITEM_OUTFIT_MU, GameIds.ITEM_OUTFIT_M10, GameIds.ITEM_CARD_SILVER
                    };
                    break;
            }

            var items = new List<GachaItemDef>();
            foreach (var itemId in order)
            {
                var def = banner.items.Find(i => i.itemId == itemId);
                if (def != null) items.Add(def);
            }
            if (items.Count == 0) items.AddRange(banner.items);

            wheelItems.Clear();
            wheelItems.AddRange(items);

            float radius = items.Count >= 6 ? 103f : 108f;
            for (int i = 0; i < items.Count; i++)
            {
                float angle = (-90f + i * 360f / items.Count) * Mathf.Deg2Rad;
                float dx = Mathf.Cos(angle) * radius;
                float dy = Mathf.Sin(angle) * radius;
                var medal = CreateUiImage(wheelMedallionsRoot, "Medal_" + items[i].itemId, "ui-medal", 0f, 0f, 72f, 72f);
                var mRt = medal.rectTransform;
                mRt.anchorMin = mRt.anchorMax = new Vector2(0.5f, 0.5f);
                mRt.pivot = new Vector2(0.5f, 0.5f);
                mRt.anchoredPosition = new Vector2(dx, -dy);
                mRt.sizeDelta = new Vector2(72f, 72f);
                medal.raycastTarget = false;

                var icon = CreateCenteredImage(medal.transform, "Icon", 52f, 52f);
                icon.sprite = LoadShowcaseSprite(items[i].artAssetPath);
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                var dot = CreateImageAt(medal.transform, "Dot", UiArtRoot + "ui-medal-dot.png", 0f, 0f, 13f, 13f);
                var dRt = dot.rectTransform;
                dRt.anchorMin = dRt.anchorMax = new Vector2(1f, 1f);
                dRt.pivot = new Vector2(1f, 1f);
                dRt.anchoredPosition = new Vector2(2f, 2f);
            }
        }

        void BuildPoolPopup(Transform parent)
        {
            poolPopupRoot = CreateBox(parent, "PoolPopupDim", Vector2.zero, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            Stretch((RectTransform)poolPopupRoot.transform);

            var win = CreateRect(poolPopupRoot.transform, "PoolPopupWindow", 0f, 0f, 940f, 624f);
            win.anchorMin = win.anchorMax = new Vector2(0.5f, 0.5f);
            win.pivot = new Vector2(0.5f, 0.5f);
            win.anchoredPosition = Vector2.zero;
            var winImg = win.gameObject.AddComponent<Image>();
            winImg.sprite = LoadSprite(UiArtRoot + "ui-window-frame.png");
            winImg.raycastTarget = true;

            AddCorner(win, "CornerTL", -4f, -4f, 1f, 1f);
            AddCorner(win, "CornerTR", 866f, -4f, -1f, 1f);
            AddCorner(win, "CornerBL", -4f, 550f, 1f, -1f);
            AddCorner(win, "CornerBR", 866f, 550f, -1f, -1f);

            var content = CreateRect(win, "PoolContent", 36f, 26f, 868f, 570f);

            // Header
            var emblem = CreateUiImage(content, "Emblem", "ui-medal", 0f, 0f, 42f, 42f);
            CreateCenteredImage(emblem.transform, "Star", "ui-hub-star", 26f, 26f);

            poolPopupTitle = CreateLabel(content, "Title", "VẬT PHẨM — TRANG PHỤC & THẺ SV", 54f, -4f, 760f, 36f, 24f, displayFont, Color.white, TextAlignmentOptions.MidlineLeft);
            poolPopupTitle.characterSpacing = 1f;
            poolPopupTitle.enableAutoSizing = true;
            poolPopupTitle.fontSizeMin = 16f;
            poolPopupTitle.fontSizeMax = 24f;
            poolPopupTitle.textWrappingMode = TextWrappingModes.NoWrap;
            ApplyGoldText(poolPopupTitle);

            var subtitle = CreateLabel(content, "Subtitle", "DANH SÁCH VẬT PHẨM TRONG BANNER", 54f, 29f, 500f, 14f, 9.5f, bodyFont,
                new Color(0.953f, 0.851f, 0.553f, 0.9f), TextAlignmentOptions.MidlineLeft);
            subtitle.characterSpacing = 18f;
            subtitle.textWrappingMode = TextWrappingModes.NoWrap;

            var closeBg = CreateUiImage(content, "ClosePool", "ui-close-btn", 830f, 2f, 38f, 38f, true);
            var closeAction = closeBg.gameObject.AddComponent<Button>();
            closeAction.targetGraphic = closeBg;
            closeAction.transition = Selectable.Transition.None;
            closeAction.onClick.AddListener(() => poolPopupRoot.SetActive(false));

            // Rate chips row
            var ratesLabel = CreateLabel(content, "RatesLabel", "TỶ LỆ RƠI", 0f, 54f, 72f, 24f, 9.5f, bodyBoldFont,
                new Color(0.843f, 0.753f, 0.541f), TextAlignmentOptions.MidlineLeft);
            ratesLabel.characterSpacing = 10f;

            CreateRateChip(content, "RateCommon", "ui-chip-common", 78f, 54f, 112f, "Common 60%", new Color(0.875f, 0.902f, 0.969f));
            CreateRateChip(content, "RateRare", "ui-chip-rare", 197f, 54f, 106f, "Rare 25%", new Color(0.557f, 0.824f, 1f));
            CreateRateChip(content, "RateEpic", "ui-chip-epic", 310f, 54f, 102f, "Epic 12%", new Color(0.816f, 0.651f, 1f));
            CreateRateChip(content, "RateLegendary", "ui-chip-legendary", 419f, 54f, 134f, "Legendary 3%", new Color(1f, 0.863f, 0.486f));

            // Scrollable grid (3 columns x 2 rows fit without scrolling for 6 items)
            var scrollGo = new GameObject("PoolScroll");
            var sRt = scrollGo.AddComponent<RectTransform>();
            sRt.SetParent(content, false);
            sRt.anchorMin = new Vector2(0f, 1f); sRt.anchorMax = new Vector2(0f, 1f);
            sRt.pivot = new Vector2(0f, 1f);
            sRt.anchoredPosition = new Vector2(0f, -88f);
            sRt.sizeDelta = new Vector2(868f, 440f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var vp = new GameObject("Viewport");
            var vpRt = vp.AddComponent<RectTransform>();
            vpRt.SetParent(sRt, false);
            Stretch(vpRt);
            vp.AddComponent<RectMask2D>();

            var gGo = new GameObject("PoolGrid");
            poolPopupGrid = gGo.AddComponent<RectTransform>();
            poolPopupGrid.SetParent(vpRt, false);
            poolPopupGrid.anchorMin = new Vector2(0f, 1f); poolPopupGrid.anchorMax = new Vector2(1f, 1f);
            poolPopupGrid.pivot = new Vector2(0.5f, 1f);
            poolPopupGrid.offsetMin = Vector2.zero; poolPopupGrid.offsetMax = Vector2.zero;
            var grid = gGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(276f, 214f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(0, 16, 0, 0);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            gGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = vpRt;
            scroll.content = poolPopupGrid;

            // Decorative slim scrollbar track on the right
            var track = CreateRect(content, "ScrollTrack", 862f, 88f, 4f, 440f);
            var trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = new Color(0.047f, 0.078f, 0.18f, 0.85f);
            trackImg.raycastTarget = false;
            var handle = CreateRect(track, "ScrollHandle", 0f, 0f, 4f, 246f);
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = new Color(0.89f, 0.71f, 0.34f, 0.9f);
            handleImg.raycastTarget = false;

            // Footer (padded inside bottom corner ornaments)
            poolPopupFootText = CreateLabel(content, "FooterLeft", "6 vật phẩm trong banner  ·  Tỉ lệ rơi áp dụng cho từng lượt quay",
                44f, 540f, 560f, 18f, 9.5f, bodyFont, new Color(0.725f, 0.78f, 0.91f), TextAlignmentOptions.MidlineLeft);
            poolPopupFootText.textWrappingMode = TextWrappingModes.NoWrap;

            CreateImageAt(content, "FooterDotR1", UiArtRoot + "ui-dot-gold.png", 684f, 546f, 6f, 6f);
            var footerHint = CreateLabel(content, "FooterHint", "TỈ LỆ THEO ĐỘ HIẾM", 694f, 540f, 128f, 18f, 9f, bodyBoldFont,
                new Color(0.843f, 0.753f, 0.541f), TextAlignmentOptions.MidlineLeft);
            footerHint.characterSpacing = 6f;
            footerHint.textWrappingMode = TextWrappingModes.NoWrap;

            poolPopupRoot.SetActive(false);
        }

        static void CreateRateChip(Transform parent, string name, string sprite, float x, float y, float width, string text, Color textColor)
        {
            var chip = CreateUiImage(parent, name, sprite, x, y, width, 24f);
            var dot = CreateImageAt(chip.transform, "Dot", UiArtRoot + "ui-dot-white.png", 8f, 7f, 10f, 10f);
            dot.color = textColor;
            var lbl = CreateLabel(chip.transform, "Label", text, 21f, 0f, width - 27f, 24f, 10.5f, bodyBoldFont, textColor, TextAlignmentOptions.MidlineLeft);
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void OpenPoolPopup()
        {
            var banner = GachaCatalog.GetBanner(activeBannerId);
            if (banner == null || poolPopupRoot == null) return;
            poolPopupTitle.text = $"VẬT PHẨM — {banner.displayName.ToUpper()}";
            poolPopupFootText.text = $"<color=#ffe29a><b>{banner.items.Count}</b></color> vật phẩm trong banner  ·  Tỉ lệ rơi áp dụng cho từng lượt quay";
            ClearChildren(poolPopupGrid);

            foreach (var item in banner.items)
            {
                Color rCol = GachaRarityHelper.RarityColor(item.rarity);
                string key = RarityKey(item.rarity);
                Color nameCol = RarityTextColor(item.rarity);

                var card = CreateRect(poolPopupGrid, "PoolItem_" + item.itemId, 0f, 0f, 276f, 214f);
                var cardBg = card.gameObject.AddComponent<Image>();
                cardBg.sprite = LoadSprite(UiArtRoot + "ui-pool-card-bg.png");
                cardBg.raycastTarget = false;

                var glow = CreateImageAt(card, "Glow", UiArtRoot + "ui-card-glow.png", 38f, 6f, 200f, 200f);
                glow.color = new Color(rCol.r, rCol.g, rCol.b, item.rarity == GachaRarity.Legendary ? 0.5f : 0.4f);

                CreateImageAt(card, "Frame", RarityFramePath(item.rarity), 85f, 25f, 106f, 106f);
                var sp = LoadShowcaseSprite(item.artAssetPath);
                if (sp != null)
                {
                    var ico = CreateImageAt(card, "Icon", item.artAssetPath, 107f, 47f, 62f, 62f);
                    ico.sprite = sp;
                    ico.preserveAspect = true;
                }

                // Rarity badge (top-left)
                float rWidth = item.rarity == GachaRarity.Legendary ? 74f
                    : item.rarity == GachaRarity.Common ? 58f : 46f;
                var rChip = CreateUiImage(card, "RarityChip", "ui-chip-" + key, 9f, 9f, rWidth, 18f);
                var rTxt = CreateLabel(rChip.transform, "Text", GachaRarityHelper.DisplayName(item.rarity).ToUpper(),
                    0f, 0f, rWidth, 18f, 8f, bodyBoldFont, nameCol, TextAlignmentOptions.Center);
                Stretch(rTxt.rectTransform);
                rTxt.characterSpacing = 8f;
                rTxt.textWrappingMode = TextWrappingModes.NoWrap;

                // Drop rate badge (top-right)
                var rateChip = CreateUiImage(card, "RateChip", "ui-cost-pill", 229f, 9f, 38f, 18f);
                var rateTxt = CreateLabel(rateChip.transform, "Text", RateText(item.rarity), 0f, 0f, 38f, 18f, 11f, displayFont,
                    new Color(1f, 0.953f, 0.788f), TextAlignmentOptions.Center);
                Stretch(rateTxt.rectTransform);
                rateTxt.textWrappingMode = TextWrappingModes.NoWrap;

                // Item name
                var nm = CreateLabel(card, "Name", item.displayName, 14f, 165f, 248f, 42f, 12.5f, bodyBoldFont, nameCol, TextAlignmentOptions.Center);
                nm.enableAutoSizing = true;
                nm.fontSizeMin = 9f;
                nm.fontSizeMax = 12.5f;
                nm.lineSpacing = -10f;
                var nmSh = nm.gameObject.AddComponent<Shadow>();
                nmSh.effectColor = new Color(0f, 0f, 0f, 0.85f);
                nmSh.effectDistance = new Vector2(0f, -1.5f);

                CreateStretchedImage(card, "Border", UiArtRoot + "ui-pool-card-border-" + key + ".png");
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(poolPopupGrid);
            poolPopupRoot.SetActive(true);
        }

        static string RarityKey(GachaRarity r) => r switch
        {
            GachaRarity.Legendary => "legendary",
            GachaRarity.Epic => "epic",
            GachaRarity.Rare => "rare",
            _ => "common"
        };

        static Color RarityTextColor(GachaRarity r) => r switch
        {
            GachaRarity.Legendary => new Color(1f, 0.891f, 0.561f),
            GachaRarity.Epic => new Color(0.894f, 0.784f, 1f),
            GachaRarity.Rare => new Color(0.714f, 0.878f, 1f),
            _ => new Color(0.91f, 0.933f, 1f)
        };

        static string RarityFramePath(GachaRarity r) => r switch
        {
            GachaRarity.Legendary => "Assets/Game/Art/Gacha/VFX/frame-legendary.png",
            GachaRarity.Epic => "Assets/Game/Art/Gacha/VFX/frame-epic.png",
            GachaRarity.Rare => "Assets/Game/Art/Gacha/VFX/frame-rare.png",
            _ => "Assets/Game/Art/Gacha/VFX/frame-common.png"
        };

        static string RateText(GachaRarity r) => r switch
        {
            GachaRarity.Legendary => "3%",
            GachaRarity.Epic => "12%",
            GachaRarity.Rare => "25%",
            _ => "60%"
        };

        static int RarityStars(GachaRarity r) => r switch
        {
            GachaRarity.Legendary => 5,
            GachaRarity.Epic => 4,
            GachaRarity.Rare => 3,
            _ => 2
        };

        static string CategoryLabel(GachaItemCategory c) => c switch
        {
            GachaItemCategory.Outfit => "Trang phục",
            GachaItemCategory.StudentCard => "Thẻ sinh viên",
            GachaItemCategory.AITool => "Công cụ AI",
            GachaItemCategory.Key => "Chìa khóa",
            GachaItemCategory.SupportGear => "Hỗ trợ",
            _ => "Tiêu hao"
        };

        void BuildRevealOverlay(Transform parent)
        {
            // Fully opaque modern midnight-navy showcase backdrop
            revealOverlay = CreateBox(parent, "RevealOverlay", Vector2.zero, new Color(0.03f, 0.05f, 0.12f, 1f));
            Stretch((RectTransform)revealOverlay.transform);
            CreateStretchedImage(revealOverlay.transform, "RevealBg", UiArtRoot + "ui-reveal-bg.png");

            // Fixed 1280x720 design stage centered on any aspect ratio so every foreground
            // element keeps its intended position relative to the showcase instead of the screen edge.
            var stage = CreateRect(revealOverlay.transform, "RevealStage", 0f, 0f, 1280f, 720f);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;
            stage.sizeDelta = new Vector2(1280f, 720f);

            // Kicker
            var kicker = CreateLabel(stage, "Kicker", "KẾT QUẢ VÒNG QUAY · SHOP ĐỒ", 390f, 42f, 500f, 18f, 10.5f, bodyBoldFont,
                new Color(0.953f, 0.851f, 0.553f), TextAlignmentOptions.Center);
            kicker.characterSpacing = 18f;
            kicker.textWrappingMode = TextWrappingModes.NoWrap;
            var lineL = CreateRect(stage, "KickerLineL", 436f, 51f, 44f, 1f).gameObject.AddComponent<Image>();
            lineL.color = new Color(1f, 0.878f, 0.588f, 0.5f);
            lineL.raycastTarget = false;
            var lineR = CreateRect(stage, "KickerLineR", 800f, 51f, 44f, 1f).gameObject.AddComponent<Image>();
            lineR.color = new Color(1f, 0.878f, 0.588f, 0.5f);
            lineR.raycastTarget = false;
            CreateImageAt(stage, "KickerDotL", UiArtRoot + "ui-dot-gold.png", 488f, 48f, 6f, 6f);
            CreateImageAt(stage, "KickerDotR", UiArtRoot + "ui-dot-gold.png", 786f, 48f, 6f, 6f);

            // Stage pieces centered on (640, 236) from top => anchoredPosition.y = +124 from stage center
            revealRing = CreateCenteredImage(stage, "RevealRing", 420f, 420f);
            revealRing.sprite = LoadSprite(UiArtRoot + "ui-reveal-ring.png");
            revealRing.rectTransform.anchoredPosition = new Vector2(0f, 124f);

            revealStarburst = CreateCenteredImage(stage, "Starburst", 470f, 470f);
            revealStarburst.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-starburst.png");
            revealStarburst.preserveAspect = true;
            revealStarburst.rectTransform.anchoredPosition = new Vector2(0f, 124f);

            revealShockwave = CreateCenteredImage(stage, "Shockwave", 240f, 240f);
            revealShockwave.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-shockwave.png");
            revealShockwave.preserveAspect = true;
            revealShockwave.rectTransform.anchoredPosition = new Vector2(0f, 124f);

            revealCapsule = CreateCenteredImage(stage, "Capsule", 220f, 220f);
            revealCapsule.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-capsule-0.png");
            revealCapsule.preserveAspect = true;
            revealCapsule.rectTransform.anchoredPosition = new Vector2(0f, 124f);

            revealItemFrame = CreateCenteredImage(stage, "RevealFrame", 286f, 286f);
            revealItemFrame.preserveAspect = true;
            revealItemFrame.rectTransform.anchoredPosition = new Vector2(0f, 124f);
            revealItemFrame.enabled = false;

            revealItemIcon = CreateCenteredImage(stage, "RevealItemIcon", 190f, 190f);
            revealItemIcon.preserveAspect = true;
            revealItemIcon.rectTransform.anchoredPosition = new Vector2(0f, 124f);
            revealItemIcon.enabled = false;

            revealCaption = CreateLabel(stage, "Caption", "Đang quay...", 340f, 404f, 600f, 46f, 30f, displayFont,
                new Color(1f, 0.894f, 0.627f), TextAlignmentOptions.Center);
            revealCaption.characterSpacing = 1.5f;
            revealCaption.textWrappingMode = TextWrappingModes.NoWrap;

            revealInfoRoot = new GameObject("RevealInfo");
            var infoRt = revealInfoRoot.AddComponent<RectTransform>();
            infoRt.SetParent(stage, false);
            Stretch(infoRt);

            revealNameText = CreateLabel(revealInfoRoot.transform, "Name", "", 140f, 382f, 1000f, 44f, 30f, displayFont, Color.white, TextAlignmentOptions.Center);
            revealNameText.enableAutoSizing = true;
            revealNameText.fontSizeMin = 20f;
            revealNameText.fontSizeMax = 30f;
            revealNameText.textWrappingMode = TextWrappingModes.NoWrap;
            revealNameText.overflowMode = TextOverflowModes.Ellipsis;
            ApplyGoldText(revealNameText);

            // Chips row
            var chipRow = CreateRect(revealInfoRoot.transform, "ChipRow", 240f, 432f, 800f, 24f);
            var hlg = chipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            revealRarityChip = CreateRevealChip(chipRow, "RarityChip", "ui-chip-legendary", 162f, true, out revealRarityText, out revealRarityDot, out revealRarityStar);
            revealStatusChip = CreateRevealChip(chipRow, "StatusChip", "ui-chip-green", 96f, false, out revealStatusText, out revealStatusDot, out _);
            revealCategoryChip = CreateRevealChip(chipRow, "CategoryChip", "ui-chip-muted", 124f, false, out revealCategoryText, out revealCategoryDot, out _);

            revealDescText = CreateLabel(revealInfoRoot.transform, "Desc", "", 360f, 466f, 560f, 34f, 11.5f, bodyFont,
                new Color(0.776f, 0.831f, 0.961f), TextAlignmentOptions.Top);
            revealDescText.textWrappingMode = TextWrappingModes.Normal;
            revealDescText.overflowMode = TextOverflowModes.Ellipsis;

            // Floating new/duplicate badge near top-right of showcase
            revealNewBadgeImg = CreateUiImage(revealInfoRoot.transform, "NewBadge", "ui-reveal-new-badge", 712f, 122f, 84f, 30f);
            revealNewBadge = revealNewBadgeImg.gameObject;
            revealNewBadgeImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -6f);
            revealNewBadgeText = CreateLabel(revealNewBadge.transform, "Text", "MỚI!", 0f, 0f, 84f, 30f, 14f, displayFont,
                new Color(0.059f, 0.196f, 0.094f), TextAlignmentOptions.Center);
            Stretch(revealNewBadgeText.rectTransform);
            revealNewBadgeText.textWrappingMode = TextWrappingModes.NoWrap;

            CreateImageAt(revealInfoRoot.transform, "HintDotL", UiArtRoot + "ui-dot-gold.png", 498f, 667f, 5f, 5f);
            var hint = CreateLabel(revealInfoRoot.transform, "Hint", "VẬT PHẨM ĐÃ ĐƯỢC THÊM VÀO TÚI ĐỒ", 506f, 662f, 268f, 16f, 9f, bodyBoldFont,
                new Color(0.725f, 0.78f, 0.91f, 0.85f), TextAlignmentOptions.Center);
            hint.characterSpacing = 10f;
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            CreateImageAt(revealInfoRoot.transform, "HintDotR", UiArtRoot + "ui-dot-gold.png", 777f, 667f, 5f, 5f);

            revealFooterText = CreateLabel(revealInfoRoot.transform, "Footer", "", 240f, 690f, 800f, 16f, 8.5f, bodyBoldFont,
                new Color(0.561f, 0.635f, 0.812f, 0.75f), TextAlignmentOptions.Center);
            revealFooterText.characterSpacing = 12f;
            revealFooterText.textWrappingMode = TextWrappingModes.NoWrap;

            revealCloseBtn = CreateActionButton(stage, "RevealOkBtn", "ui-btn-gold", 508f, 602f, 264f, 50f,
                "NHẬN / TIẾP TỤC", new Color(0.227f, 0.133f, 0.02f), 18f, () => revealOverlay.SetActive(false));

            revealInfoRoot.SetActive(false);
            revealCloseBtn.gameObject.SetActive(false);
            revealRing.enabled = false;
            revealOverlay.SetActive(false);
        }

        static Image CreateRevealChip(Transform parent, string name, string sprite, float width, bool withStar,
            out TextMeshProUGUI label, out Image dot, out Image star)
        {
            var rt = CreateRect(parent, name, 0f, 0f, width, 24f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = LoadSprite(UiArtRoot + sprite + ".png");
            img.raycastTarget = false;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.preferredHeight = 24f;

            var inner = new GameObject("Inner");
            var innerRt = inner.AddComponent<RectTransform>();
            innerRt.SetParent(rt, false);
            Stretch(innerRt);
            var hlg = inner.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4f;
            hlg.padding = new RectOffset(8, 8, 0, 0);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var dotGo = new GameObject("Dot");
            var dotRt = dotGo.AddComponent<RectTransform>();
            dotRt.SetParent(innerRt, false);
            dotRt.sizeDelta = new Vector2(10f, 10f);
            var dotLe = dotGo.AddComponent<LayoutElement>();
            dotLe.preferredWidth = 10f;
            dotLe.minWidth = 10f;
            dot = dotGo.AddComponent<Image>();
            dot.sprite = LoadSprite(UiArtRoot + "ui-dot-white.png");
            dot.raycastTarget = false;

            var txtGo = new GameObject("Label");
            var txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.SetParent(innerRt, false);
            txtRt.sizeDelta = new Vector2(width - (withStar ? 38f : 26f), 24f);
            label = txtGo.AddComponent<TextMeshProUGUI>();
            if (bodyBoldFont != null) label.font = bodyBoldFont;
            label.fontSize = 10f;
            label.color = Color.white;
            label.alignment = TextAlignmentOptions.Center;
            label.characterSpacing = 6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;

            if (withStar)
            {
                var starGo = new GameObject("Star");
                var starRt = starGo.AddComponent<RectTransform>();
                starRt.SetParent(innerRt, false);
                starRt.sizeDelta = new Vector2(11f, 11f);
                var starLe = starGo.AddComponent<LayoutElement>();
                starLe.preferredWidth = 11f;
                starLe.minWidth = 11f;
                star = starGo.AddComponent<Image>();
                star.sprite = LoadSprite(UiArtRoot + "ui-star-icon.png");
                star.raycastTarget = false;
            }
            else
            {
                star = null;
            }
            return img;
        }

        void BuildGiftcodePopup(Transform parent)
        {
            giftPopupRoot = CreateBox(parent, "GiftcodePopupDim", Vector2.zero, new Color(0f, 0f, 0f, 0.65f));
            Stretch((RectTransform)giftPopupRoot.transform);

            var box = CreateBox(giftPopupRoot.transform, "GiftPopupBox", new Vector2(540f, 440f), NavyBg);
            var ol = box.AddComponent<Outline>();
            ol.effectColor = AntiqueGold;
            ol.effectDistance = new Vector2(3f, -3f);

            var title = CreateTMP(box.transform, "PopupTitle", "QUÀ GIFTCODE ĐÃ NHẬN!", 21, FontStyles.Bold, AntiqueGold);
            title.alignment = TextAlignmentOptions.Center;
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -52f), new Vector2(-40f, 34f));

            giftPopupBody = CreateTMP(box.transform, "PopupBody", "", 14, FontStyles.Normal, CreamText);
            var gbRt = giftPopupBody.rectTransform;
            gbRt.anchorMin = new Vector2(0f, 0f); gbRt.anchorMax = new Vector2(1f, 1f);
            gbRt.offsetMin = new Vector2(28f, 68f); gbRt.offsetMax = new Vector2(-28f, -64f);

            var okBtn = CreateButton(box.transform, "OkBtn", "Đóng", GoldBtn, new Color(0.18f, 0.12f, 0.05f), () => giftPopupRoot.SetActive(false));
            Place((RectTransform)okBtn.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-75f, 16f), new Vector2(150f, 40f));

            giftPopupRoot.SetActive(false);
        }

        void SwitchBanner(string bannerId)
        {
            if (isSpinning) return;
            activeBannerId = bannerId;
            ClearChildren(resultsContainer);
            RefreshView();
        }

        void OnRoll(int count)
        {
            if (isSpinning) return;
            var result = count == 1 ? GachaService.RollOnce(activeBannerId) : GachaService.RollTen(activeBannerId);
            if (!result.success)
            {
                statusText.text = result.errorMessage;
                statusText.color = new Color(1f, 0.55f, 0.45f);
                return;
            }
            if (spinRoutine != null) StopCoroutine(spinRoutine);
            spinRoutine = StartCoroutine(PlaySpinAndReveal(result));
        }

        IEnumerator PlaySpinAndReveal(GachaRollResult result)
        {
            isSpinning = true;
            roll1Button.interactable = false;
            roll10Button.interactable = false;
            ClearChildren(resultsContainer);

            // Find highest rarity for dramatic tint and decide the hero item shown in reveal.
            var bestRarity = GachaRarity.Common;
            foreach (var e in result.entries)
                if (e.item.rarity > bestRarity) bestRarity = e.item.rarity;
            Color bestColor = GachaRarityHelper.RarityColor(bestRarity);

            var hero = result.entries[0];
            foreach (var e in result.entries)
                if (e.item.rarity > hero.item.rarity) hero = e;

            // Phase 1: Spin the Wish Wheel (~1.1s, smooth cubic ease-out).
            // The wheel must stop with the pointer exactly on the hero item's medallion.
            float startZ = wheelSpinRoot != null ? wheelSpinRoot.localEulerAngles.z : 0f;
            int heroIndex = wheelItems.FindIndex(d => d.itemId == hero.item.itemId);
            float spinDelta = ComputeWheelSpinDelta(startZ, heroIndex, wheelItems.Count);
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / 1.1f);
                float eased = 1f - Mathf.Pow(1f - p, 3f);
                if (wheelSpinRoot != null)
                    wheelSpinRoot.localRotation = Quaternion.Euler(0f, 0f, startZ - spinDelta * eased);
                yield return null;
            }
            if (wheelSpinRoot != null)
                wheelSpinRoot.localRotation = Quaternion.Euler(0f, 0f, startZ - spinDelta);

            // Hold briefly on the landed medallion with a small pulse so the player sees it match the reward.
            Transform landedMedal = wheelMedallionsRoot != null ? wheelMedallionsRoot.Find("Medal_" + hero.item.itemId) : null;
            float holdT = 0f;
            while (holdT < 0.35f)
            {
                holdT += Time.unscaledDeltaTime;
                float hp = Mathf.Clamp01(holdT / 0.35f);
                if (landedMedal != null)
                    landedMedal.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(hp * Mathf.PI));
                yield return null;
            }
            if (landedMedal != null) landedMedal.localScale = Vector3.one;

            // Trả bánh xe về tư thế mặc định sau khi quay xong (đang bị reveal overlay che kín)
            if (wheelSpinRoot != null)
                wheelSpinRoot.localRotation = Quaternion.identity;

            // Phase 2: Capsule crack-open + Starburst + Shockwave (~0.95s)
            revealOverlay.SetActive(true);
            revealCapsule.enabled = true;
            revealItemIcon.enabled = false;
            revealItemFrame.enabled = false;
            revealRing.enabled = false;
            revealInfoRoot.SetActive(false);
            revealCaption.gameObject.SetActive(true);
            revealCloseBtn.gameObject.SetActive(false);
            revealStarburst.rectTransform.localRotation = Quaternion.identity;
            revealStarburst.rectTransform.anchoredPosition = new Vector2(0f, 124f);
            revealStarburst.color = new Color(bestColor.r, bestColor.g, bestColor.b, 0.85f);
            revealShockwave.rectTransform.anchoredPosition = new Vector2(0f, 124f);
            revealShockwave.rectTransform.localScale = Vector3.one * 0.4f;
            revealShockwave.color = new Color(bestColor.r, bestColor.g, bestColor.b, 0.95f);
            revealCaption.text = $"{GachaRarityHelper.DisplayName(bestRarity).ToUpper()}!";
            revealCaption.color = bestColor;

            float vt = 0f;
            while (vt < 0.95f)
            {
                vt += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(vt / 0.95f);
                int frame = Mathf.Clamp(Mathf.FloorToInt(p * 4f), 0, 3);
                revealCapsule.sprite = LoadSprite($"Assets/Game/Art/Gacha/VFX/wish-capsule-{frame}.png");
                float shake = frame == 1 ? Mathf.Sin(vt * 48f) * 8f : 0f;
                revealCapsule.rectTransform.anchoredPosition = new Vector2(shake, 124f);
                revealStarburst.rectTransform.Rotate(0f, 0f, -90f * Time.unscaledDeltaTime);
                float swScale = Mathf.Lerp(0.4f, 2.5f, p);
                revealShockwave.rectTransform.localScale = Vector3.one * swScale;
                revealShockwave.color = new Color(bestColor.r, bestColor.g, bestColor.b, 1f - p);
                yield return null;
            }

            // Phase 3: HOLD reveal showcase showing the same hero the wheel landed on until player clicks NHẬN / TIẾP TỤC!
            PopulateRevealShowcase(hero);

            foreach (var entry in result.entries)
                AddResultCard(entry);
            LayoutRebuilder.ForceRebuildLayoutImmediate(resultsContainer);

            statusText.text = result.totalRefundCoins > 0
                ? $"Xong! Hoàn +{result.totalRefundCoins} Xu (trùng)."
                : $"Quay xong {result.entries.Count} vật phẩm!";
            statusText.color = new Color(0.65f, 0.98f, 0.68f);

            roll1Button.interactable = true;
            roll10Button.interactable = true;
            isSpinning = false;
            spinRoutine = null;
            RefreshView();
        }

        /// <summary>
        /// Returns the clockwise spin delta (degrees) that ends with medallion itemIndex under the
        /// top pointer. Medallion 0 sits under the pointer; rotating the wheel CCW by index*step
        /// brings medallion itemIndex to the top, so the clockwise spin distance is the remainder
        /// needed for Repeat(startZ - delta, 360) == index*step.
        /// </summary>
        public static float ComputeWheelSpinDelta(float startZ, int itemIndex, int itemCount)
        {
            float spinDelta = 720f;
            if (itemIndex < 0 || itemCount <= 0) return spinDelta;
            float step = 360f / itemCount;
            float targetZ = Mathf.Repeat(itemIndex * step, 360f);
            float currentZ = Mathf.Repeat(startZ, 360f);
            float clockwiseToTarget = Mathf.Repeat(currentZ - targetZ, 360f);
            if (clockwiseToTarget < 1f) clockwiseToTarget += 360f;
            return spinDelta + clockwiseToTarget;
        }

        void PopulateRevealShowcase(GachaRollEntry hero)
        {
            if (hero == null || hero.item == null) return;
            Color heroColor = GachaRarityHelper.RarityColor(hero.item.rarity);

            revealCapsule.enabled = false;
            revealRing.enabled = true;
            revealRing.color = hero.item.rarity == GachaRarity.Legendary
                ? Color.white
                : Color.Lerp(Color.white, heroColor, 0.45f);
            revealCaption.gameObject.SetActive(false);
            revealInfoRoot.SetActive(true);
            revealStarburst.rectTransform.anchoredPosition = new Vector2(0f, 124f);
            revealStarburst.color = new Color(heroColor.r, heroColor.g, heroColor.b, 0.55f);

            var hFrame = LoadSprite(RarityFramePath(hero.item.rarity));
            revealItemFrame.sprite = hFrame;
            revealItemFrame.enabled = hFrame != null;
            var hIcon = LoadShowcaseSprite(hero.item.artAssetPath);
            revealItemIcon.sprite = hIcon;
            revealItemIcon.enabled = hIcon != null;
            revealShockwave.color = new Color(heroColor.r, heroColor.g, heroColor.b, 0f);

            bool isDupHero = hero.duplicateRefundCoins > 0;
            string heroKey = RarityKey(hero.item.rarity);
            Color heroNameCol = RarityTextColor(hero.item.rarity);
            revealNameText.text = hero.item.displayName;
            revealRarityChip.sprite = LoadSprite(UiArtRoot + "ui-chip-" + heroKey + ".png");
            revealRarityText.text = $"{GachaRarityHelper.DisplayName(hero.item.rarity).ToUpper()} · {RarityStars(hero.item.rarity)}";
            revealRarityText.color = heroNameCol;
            if (revealRarityDot != null) revealRarityDot.color = heroNameCol;
            if (revealRarityStar != null) revealRarityStar.color = heroNameCol;

            Color statusCol = isDupHero ? new Color(1f, 0.863f, 0.486f) : new Color(0.616f, 0.976f, 0.678f);
            revealStatusChip.sprite = LoadSprite(UiArtRoot + (isDupHero ? "ui-chip-legendary.png" : "ui-chip-green.png"));
            revealStatusText.text = isDupHero ? $"TRÙNG +{hero.duplicateRefundCoins} XU" : (hero.isNew ? "MỚI!" : "+1");
            revealStatusText.color = statusCol;
            if (revealStatusDot != null) revealStatusDot.color = statusCol;
            var statusLe = revealStatusChip.GetComponent<LayoutElement>();
            if (statusLe != null) statusLe.preferredWidth = isDupHero ? 148f : 86f;

            Color catCol = new Color(0.79f, 0.84f, 0.96f);
            revealCategoryChip.sprite = LoadSprite(UiArtRoot + "ui-chip-muted.png");
            revealCategoryText.text = CategoryLabel(hero.item.category).ToUpper();
            revealCategoryText.color = catCol;
            if (revealCategoryDot != null) revealCategoryDot.color = catCol;
            revealDescText.text = hero.item.description;

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)revealRarityChip.transform.GetChild(0));
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)revealStatusChip.transform.GetChild(0));
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)revealCategoryChip.transform.GetChild(0));
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)revealRarityChip.transform.parent);

            if (isDupHero || hero.isNew)
            {
                revealNewBadge.SetActive(true);
                if (isDupHero)
                {
                    revealNewBadgeImg.sprite = LoadSprite(UiArtRoot + "ui-reveal-dup-badge.png");
                    revealNewBadgeImg.rectTransform.sizeDelta = new Vector2(104f, 30f);
                    revealNewBadgeImg.rectTransform.anchoredPosition = new Vector2(700f, -122f);
                    revealNewBadgeText.text = $"+{hero.duplicateRefundCoins} XU";
                    revealNewBadgeText.color = new Color(0.227f, 0.133f, 0.02f);
                }
                else
                {
                    revealNewBadgeImg.sprite = LoadSprite(UiArtRoot + "ui-reveal-new-badge.png");
                    revealNewBadgeImg.rectTransform.sizeDelta = new Vector2(84f, 30f);
                    revealNewBadgeImg.rectTransform.anchoredPosition = new Vector2(712f, -122f);
                    revealNewBadgeText.text = "MỚI!";
                    revealNewBadgeText.color = new Color(0.059f, 0.196f, 0.094f);
                }
                Stretch(revealNewBadgeText.rectTransform);
                revealNewBadgeText.textWrappingMode = TextWrappingModes.NoWrap;
            }
            else revealNewBadge.SetActive(false);

            var activeBanner = GachaCatalog.GetBanner(activeBannerId);
            revealFooterText.text = (activeBanner != null ? activeBanner.displayName.ToUpper() + "  ·  " : "") + "SHOP ĐỒ";
            revealCloseBtn.gameObject.SetActive(true);
        }

        void OnRedeemGiftCode()
        {
            var res = GiftCodeService.Redeem(giftCodeInput != null ? giftCodeInput.text : "");
            statusText.text = res.message;
            statusText.color = res.success ? new Color(0.65f, 0.98f, 0.68f) : new Color(1f, 0.55f, 0.45f);
            if (res.success)
            {
                if (giftCodeInput != null) giftCodeInput.text = "";
                giftPopupBody.text = $"Đã nhận {res.coinsAdded} Xu & {res.itemsGranted} vật phẩm:\n• " + string.Join("\n• ", res.grantedLabels);
                giftPopupRoot.SetActive(true);
            }
            RefreshView();
        }

        void RefreshView()
        {
            var slot = GameSession.Instance?.CurrentSlot;
            coinsText.text = slot != null ? FormatCoins(slot.coins) : "0";
            var banner = GachaCatalog.GetBanner(activeBannerId);
            if (banner == null) return;
            bannerTitleText.text = banner.displayName;
            bannerDescText.text = banner.description;
            var pity = slot?.GetOrCreatePity(banner.bannerId);
            int rLeft = pity != null ? Mathf.Max(0, banner.rarePityThreshold - pity.pullsSinceRare) : banner.rarePityThreshold;
            int lLeft = pity != null ? Mathf.Max(0, banner.legendaryPityThreshold - pity.pullsSinceLegendary) : banner.legendaryPityThreshold;
            pityRareText.text = $"Bảo hiểm Rare+: <color=#fff3c4>{rLeft} lượt</color>";
            pityLegendaryText.text = $"Legendary: <color=#fff3c4>{lLeft} lượt</color>";
            UpdateTabVisuals();
            RefreshWheelMedallions();
        }

        void AddResultCard(GachaRollEntry entry)
        {
            Color nameCol = entry.item.rarity switch
            {
                GachaRarity.Legendary => new Color(1f, 0.878f, 0.478f),
                GachaRarity.Epic => new Color(0.886f, 0.761f, 1f),
                GachaRarity.Rare => new Color(0.702f, 0.867f, 1f),
                _ => new Color(0.91f, 0.933f, 1f)
            };
            Color glowCol = entry.item.rarity switch
            {
                GachaRarity.Legendary => new Color(1f, 0.77f, 0.33f, 0.42f),
                GachaRarity.Epic => new Color(0.75f, 0.47f, 1f, 0.38f),
                GachaRarity.Rare => new Color(0.38f, 0.67f, 1f, 0.36f),
                _ => new Color(0.78f, 0.84f, 0.94f, 0.22f)
            };

            var cardRt = CreateRect(resultsContainer, "ResCard", 0f, 0f, 110f, 122f);
            var cardImg = cardRt.gameObject.AddComponent<Image>();
            cardImg.sprite = LoadSprite(UiArtRoot + "ui-card-bg.png");
            cardImg.raycastTarget = false;

            var glow = CreateStretchedImage(cardRt, "Glow", UiArtRoot + "ui-card-glow.png");
            glow.color = glowCol;
            glow.raycastTarget = false;

            var icon = CreateCenteredImage(cardRt, "Icon", 52f, 52f);
            icon.sprite = LoadShowcaseSprite(entry.item.artAssetPath);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            var iRt = icon.rectTransform;
            iRt.anchorMin = iRt.anchorMax = new Vector2(0f, 1f);
            iRt.pivot = new Vector2(0f, 1f);
            iRt.anchoredPosition = new Vector2(29f, -32f);
            iRt.sizeDelta = new Vector2(52f, 52f);

            string framePath = entry.item.rarity switch
            {
                GachaRarity.Legendary => "Assets/Game/Art/Gacha/VFX/frame-legendary.png",
                GachaRarity.Epic => "Assets/Game/Art/Gacha/VFX/frame-epic.png",
                GachaRarity.Rare => "Assets/Game/Art/Gacha/VFX/frame-rare.png",
                _ => "Assets/Game/Art/Gacha/VFX/frame-common.png"
            };
            var frame = CreateStretchedImage(cardRt, "RarityFrame", framePath, -3f);
            frame.raycastTarget = false;

            var title = CreateLabel(cardRt, "Name", entry.item.displayName, 11f, 84f, 88f, 28f, 8.2f, bodyBoldFont, nameCol, TextAlignmentOptions.Center);
            title.enableAutoSizing = true;
            title.fontSizeMin = 5.6f;
            title.fontSizeMax = 8.2f;
            title.textWrappingMode = TextWrappingModes.Normal;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.lineSpacing = -14f;
            title.outlineWidth = 0.2f;
            title.outlineColor = new Color(0.02f, 0.03f, 0.08f, 0.92f);

            bool isDup = entry.duplicateRefundCoins > 0;
            string badge = isDup ? $"+{entry.duplicateRefundCoins} Xu" : (entry.isNew ? "MỚI!" : "+1");
            Color badgeCol = isDup ? new Color(1f, 0.878f, 0.541f) : entry.isNew ? new Color(0.616f, 0.976f, 0.678f) : new Color(0.957f, 0.969f, 1f);
            string badgeSprite = isDup ? "ui-badge-dup" : entry.isNew ? "ui-badge-new" : "ui-badge";
            var badgeBg = CreateUiImage(cardRt, "BadgeBg", badgeSprite, 0f, 0f, 46f, 15f);
            var bRt = badgeBg.rectTransform;
            bRt.anchorMin = bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(1f, 1f);
            bRt.anchoredPosition = new Vector2(-9f, -26f);
            bRt.sizeDelta = new Vector2(46f, 15f);
            badgeBg.raycastTarget = false;
            var badgeText = CreateLabel(badgeBg.transform, "Text", badge, 0f, 0f, 46f, 15f, 8f, bodyBoldFont, badgeCol, TextAlignmentOptions.Center);
            Stretch(badgeText.rectTransform);
            badgeText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        static Sprite LoadShowcaseSprite(string iconPath)
        {
            if (string.IsNullOrEmpty(iconPath)) return null;
            string hdPath = iconPath.Replace("/Icons/", "/Showcase/");
            var hd = LoadSprite(hdPath);
            return hd != null ? hd : LoadSprite(iconPath);
        }

        static Sprite LoadSprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (spriteCache.TryGetValue(path, out var cached) && cached != null) return cached;
#if UNITY_EDITOR
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp != null) { spriteCache[path] = sp; return sp; }
#endif
            return null;
        }

        static TMP_FontAsset LoadFont(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
#if UNITY_EDITOR
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
#else
            return null;
#endif
        }

        static void ApplyGoldText(TMP_Text tmp)
        {
            tmp.enableVertexGradient = true;
            tmp.color = Color.white;
            Color top = new Color(1f, 0.984f, 0.886f, 1f);
            Color bottom = new Color(1f, 0.78f, 0.29f, 1f);
            tmp.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        static string FormatCoins(int value)
        {
            string digits = Mathf.Abs(value).ToString();
            var sb = new System.Text.StringBuilder();
            for (int i = digits.Length - 1, count = 0; i >= 0; i--, count++)
            {
                if (count > 0 && count % 3 == 0) sb.Insert(0, ' ');
                sb.Insert(0, digits[i]);
            }
            if (value < 0) sb.Insert(0, '-');
            return sb.ToString();
        }

        static RectTransform CreateRect(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        static Image CreateUiImage(Transform parent, string name, string spriteName, float x, float y, float w, float h, bool raycast = false)
        {
            var rt = CreateRect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = LoadSprite(UiArtRoot + spriteName + ".png");
            img.raycastTarget = raycast;
            return img;
        }

        static Image CreateImageAt(Transform parent, string name, string spritePath, float x, float y, float w, float h)
        {
            var rt = CreateRect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = LoadSprite(spritePath);
            img.raycastTarget = false;
            return img;
        }

        static Image CreateStretchedImage(Transform parent, string name, string spritePath, float pad = 0f)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = LoadSprite(spritePath);
            Stretch(rt, pad);
            img.raycastTarget = false;
            return img;
        }

        static Image CreateCenteredImage(Transform parent, string name, string spriteName, float w, float h)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = LoadSprite(UiArtRoot + spriteName + ".png");
            img.raycastTarget = false;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
            return img;
        }

        static Image CreateCenteredImage(Transform parent, string name, float w, float h)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(w, h);
            return img;
        }

        static TextMeshProUGUI CreateLabel(Transform parent, string name, string text, float x, float y, float w, float h,
            float size, TMP_FontAsset font, Color color, TextAlignmentOptions align)
        {
            var rt = CreateRect(parent, name, x, y, w, h);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Normal;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        void AddCorner(RectTransform parent, string name, float left, float top, float scaleX, float scaleY)
        {
            var rt = CreateRect(parent, name, 0f, 0f, 78f, 78f);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(left + 39f, -(top + 39f));
            rt.sizeDelta = new Vector2(78f, 78f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = LoadSprite(UiArtRoot + "ui-corner.png");
            img.raycastTarget = false;
            rt.localScale = new Vector3(scaleX, scaleY, 1f);
        }

        static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        static GameObject CreateBox(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = color;
            return go;
        }

        static Button CreateButton(Transform parent, string name, string label, Color bg, Color fg, UnityEngine.Events.UnityAction onClick)
        {
            var go = CreateBox(parent, name, new Vector2(120f, 36f), bg);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            var txt = CreateTMP(go.transform, "Label", label, 13, FontStyles.Bold, fg);
            txt.alignment = TextAlignmentOptions.Center;
            Stretch(txt.rectTransform);
            return btn;
        }

        static TextMeshProUGUI CreateTMP(Transform parent, string name, string text, int size, FontStyles style, Color color)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var fallback = (style & FontStyles.Bold) != 0 ? bodyBoldFont : bodyFont;
            if (fallback != null) tmp.font = fallback;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        TMP_InputField CreateInputField(Transform parent, string name, string placeholder, float x, float y, float w, float h)
        {
            var bg = CreateUiImage(parent, name, "ui-input", x, y, w, h, true);
            var input = bg.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = bg;
            input.transition = Selectable.Transition.None;
            var text = CreateLabel(bg.transform, "Text", "", 10f, 0f, w - 20f, h, 12.5f, bodyFont, new Color(0.98f, 0.95f, 0.88f), TextAlignmentOptions.Left);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            var ph = CreateLabel(bg.transform, "Placeholder", placeholder, 10f, 0f, w - 20f, h, 11.5f, bodyFont,
                new Color(0.557f, 0.635f, 0.812f, 0.85f), TextAlignmentOptions.Left);
            ph.fontStyle = FontStyles.Italic;
            ph.textWrappingMode = TextWrappingModes.NoWrap;
            input.textComponent = text;
            input.placeholder = ph;
            input.lineType = TMP_InputField.LineType.SingleLine;
            return input;
        }

        static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
        }

        static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}
