using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HocKyDauTien.Game.UI.Gacha
{
    /// <summary>
    /// Dedicated warm-cream/cozy-wood Backpack (Túi Đồ) overlay:
    /// - Clean borderless Backpack icon button docked right beside Phone & Journal
    /// - Hides gameplay HUD while open (keeps only ClockCard visible)
    /// - Fixes RectTransform order so gridContainer is NEVER destroyed
    /// </summary>
    public sealed class BackpackOverlayUI : MonoBehaviour
    {
        enum BagTab { Equipment, Items, QuestKeys, All }

        static BackpackOverlayUI instance;
        public static bool IsOpen => instance != null && instance.panelRoot != null && instance.panelRoot.activeSelf;

        const string UiArtRoot = "Assets/Game/Art/Gacha/UI/";

        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();
        static TMP_FontAsset displayFont;
        static TMP_FontAsset bodyFont;
        static TMP_FontAsset bodyBoldFont;

        GameObject panelRoot;
        TextMeshProUGUI coinsText;
        TextMeshProUGUI capacityText;
        RectTransform gridContainer;
        Image detailIcon;
        Image detailFrame;
        Image detailGlow;
        Image detailRarityChip;
        TextMeshProUGUI detailTitle;
        TextMeshProUGUI detailRarity;
        TextMeshProUGUI detailCategory;
        Image detailCategoryStar;
        readonly Image[] detailStarIcons = new Image[5];
        TextMeshProUGUI detailDesc;
        GameObject detailBuffA;
        GameObject detailBuffB;
        TextMeshProUGUI detailBuffTextA;
        TextMeshProUGUI detailBuffTextB;
        Button actionBtn;
        Image actionBtnImg;
        TextMeshProUGUI actionBtnLabel;
        readonly Image[] tabBgs = new Image[4];
        readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[4];

        BagTab activeTab = BagTab.All;
        string selectedItemId = "";
        Button dockedHudButton;

        static readonly string[] HiddenHudNames =
        {
            "SurvivalStatsPanel", "StatsPanel", "PhaseBanner", "QuestBanner", "StoryBanner",
            "ObjectiveCard", "StudentCard", "MinimapRoot", "MinimapPanel", "CampusMinimap",
            "BtnPhoneHud", "BtnOpenJournal", "BtnPauseMenu", "BtnOpenBackpack",
            "BtnToggleDock", "StoryObjectiveBanner", "SurvivalDeltaAnchor"
        };
        readonly List<GameObject> temporarilyHiddenHud = new List<GameObject>();
        Button dockToggleBtn;
        bool dockExpanded = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (instance == null)
                EnsureInstance();
        }

        public static BackpackOverlayUI EnsureInstance()
        {
            if (instance != null) return instance;
            var existing = FindAnyObjectByType<BackpackOverlayUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                instance = existing;
                return instance;
            }
            var go = new GameObject("BackpackOverlayUI");
            instance = go.AddComponent<BackpackOverlayUI>();
            DontDestroyOnLoad(go);
            instance.BuildUI();
            SceneManager.sceneLoaded -= instance.OnSceneLoaded;
            SceneManager.sceneLoaded += instance.OnSceneLoaded;
            EquipmentEffectResolver.OnOutfitEquipped -= HandleOutfitEquipped;
            EquipmentEffectResolver.OnOutfitEquipped += HandleOutfitEquipped;
            instance.TryAttachHudButton();
            return instance;
        }

        static void HandleOutfitEquipped(string outfitId)
        {
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot == null || slot.profile == null) return;
            var player = FindAnyObjectByType<PlayerExplorer>();
            if (player != null && player.Visual != null && player.Visual.Catalog != null)
            {
                slot.profile.outfitId = outfitId;
                player.Visual.ApplyProfile(slot.profile, player.Visual.Catalog);
            }
            else
            {
                var visual = FindAnyObjectByType<LayeredCharacterVisual>();
                if (visual != null && visual.Catalog != null)
                    visual.ApplyProfile(slot.profile, visual.Catalog);
            }
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            dockedHudButton = null;
            TryAttachHudButton();
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot != null && !string.IsNullOrEmpty(slot.equippedOutfitId))
                HandleOutfitEquipped(slot.equippedOutfitId);
        }

        void Update()
        {
            if (dockedHudButton == null)
                TryAttachHudButton();

            if (!IsOpen)
            {
                if (InputContextManager.Current == InputContext.Exploration
                    && (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I))
                    && GameSession.Instance?.CurrentSlot != null)
                {
                    Open();
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I))
                Close();
        }

        /// <summary>
        /// Docks a clean borderless Backpack sprite button right beside Phone / Journal / Pause.
        /// </summary>
        void TryAttachHudButton()
        {
            if (dockedHudButton != null) return;
            if (SceneManager.GetActiveScene().name == GameIds.SCENE_BUS_TERMINAL) return;
            var phoneGo = GameObject.Find("BtnPhoneHud");
            if (phoneGo == null) return;
            var parent = phoneGo.transform.parent;
            var existing = parent.Find("BtnOpenBackpack");
            if (existing != null)
            {
                dockedHudButton = existing.GetComponent<Button>();
                return;
            }

            var phoneRt = phoneGo.GetComponent<RectTransform>();
            var btnGo = new GameObject("BtnOpenBackpack");
            btnGo.transform.SetParent(parent, false);
            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = phoneRt.anchorMin;
            rt.anchorMax = phoneRt.anchorMax;
            rt.pivot = phoneRt.pivot;
            rt.sizeDelta = new Vector2(54f, 54f);
            float phoneWidth = phoneRt.rect.width > 10f ? phoneRt.rect.width : phoneRt.sizeDelta.x;
            rt.anchoredPosition = phoneRt.anchoredPosition + new Vector2(-(Mathf.Max(46f, phoneWidth) + 12f), 0f);

            // Transparent hit target — NO box/frame border, just the crisp backpack sprite!
            var img = btnGo.AddComponent<Image>();
            var sp = LoadSpriteByPath("Assets/Game/Art/Gacha/Icons/icon-backpack-hud.png");
            if (sp != null)
            {
                img.sprite = sp;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(1f, 1f, 1f, 0.01f);
            }

            dockedHudButton = btnGo.AddComponent<Button>();
            dockedHudButton.targetGraphic = img;
            dockedHudButton.onClick.AddListener(Toggle);

            ReplacePauseButtonWithGear(parent);
            AttachDockToggleButton(parent, phoneRt);
        }

        void ReplacePauseButtonWithGear(Transform hudParent)
        {
            var pauseTr = hudParent.Find("BtnPauseMenu");
            if (pauseTr == null) return;
            var gearSp = LoadSpriteByPath("Assets/Game/Art/Gacha/Icons/icon-settings-gear.png");
            if (gearSp == null) return;

            var bgImg = pauseTr.GetComponent<Image>();
            if (bgImg != null)
            {
                bgImg.sprite = gearSp;
                bgImg.preserveAspect = true;
                bgImg.color = Color.white;
            }
            // Strip any legacy frame outline or drop shadow around the gear icon
            foreach (var ol in pauseTr.GetComponents<Outline>())
                Destroy(ol);
            foreach (var sh in pauseTr.GetComponents<Shadow>())
                Destroy(sh);
            // Hide legacy hamburger bars / label children
            for (int i = 0; i < pauseTr.childCount; i++)
                pauseTr.GetChild(i).gameObject.SetActive(false);
        }

        void AttachDockToggleButton(Transform hudParent, RectTransform phoneRt)
        {
            if (hudParent.Find("BtnToggleDock") != null) return;
            var pauseTr = hudParent.Find("BtnPauseMenu") as RectTransform;
            var anchorRef = pauseTr != null ? pauseTr : phoneRt;

            var tGo = new GameObject("BtnToggleDock");
            var rt = tGo.AddComponent<RectTransform>();
            rt.SetParent(hudParent, false);
            rt.anchorMin = anchorRef.anchorMin;
            rt.anchorMax = anchorRef.anchorMax;
            rt.pivot = anchorRef.pivot;
            rt.sizeDelta = new Vector2(26f, 44f);
            float refW = anchorRef.rect.width > 10f ? anchorRef.rect.width : anchorRef.sizeDelta.x;
            rt.anchoredPosition = anchorRef.anchoredPosition + new Vector2(refW * 0.5f + 16f, 0f);

            var bg = tGo.AddComponent<Image>();
            bg.color = new Color(0.28f, 0.19f, 0.12f, 0.88f);
            var ol = tGo.AddComponent<Outline>();
            ol.effectColor = new Color(0.86f, 0.68f, 0.36f, 0.9f);
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            var lbl = CreateTMP(tGo.transform, "Arrow", ">", 16, FontStyles.Bold, new Color(0.98f, 0.92f, 0.78f));
            lbl.alignment = TextAlignmentOptions.Center;
            Stretch(lbl.rectTransform);

            dockToggleBtn = tGo.AddComponent<Button>();
            dockToggleBtn.onClick.AddListener(() =>
            {
                dockExpanded = !dockExpanded;
                lbl.text = dockExpanded ? ">" : "<";
                foreach (var n in new[] { "BtnOpenBackpack", "BtnPhoneHud", "BtnOpenJournal", "BtnPauseMenu" })
                {
                    var tr = hudParent.Find(n);
                    if (tr != null) tr.gameObject.SetActive(dockExpanded);
                }
            });
        }

        public static void SetHudHidden(List<GameObject> store, bool hide)
        {
            if (hide)
            {
                store.Clear();
                foreach (var hudName in HiddenHudNames)
                {
                    var go = GameObject.Find(hudName);
                    if (go != null && go.activeSelf)
                    {
                        go.SetActive(false);
                        store.Add(go);
                    }
                }
            }
            else
            {
                foreach (var go in store)
                    if (go != null) go.SetActive(true);
                store.Clear();
            }
        }

        public static void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public static void Open()
        {
            var ui = EnsureInstance();
            if (GachaOverlayUI.IsOpen) GachaOverlayUI.CloseModal();
            SetHudHidden(ui.temporarilyHiddenHud, true);
            ui.panelRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Journal);
            ui.Refresh();
        }

        public static void Close()
        {
            if (instance == null || instance.panelRoot == null) return;
            instance.panelRoot.SetActive(false);
            SetHudHidden(instance.temporarilyHiddenHud, false);
            if (InputContextManager.Current == InputContext.Journal)
                InputContextManager.ResetToExploration();
        }

        void BuildUI()
        {
            displayFont = LoadFont(UiTheme.DisplayFontPath);
            bodyFont = LoadFont(UiTheme.FontAssetPath);
            bodyBoldFont = LoadFont(UiTheme.FontBoldPath);

            var canvasGo = new GameObject("BackpackCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31010;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            canvasGo.AddComponent<GraphicRaycaster>();

            panelRoot = new GameObject("PanelRoot");
            panelRoot.transform.SetParent(canvasGo.transform, false);
            Stretch(panelRoot.AddComponent<RectTransform>());
            var backdrop = panelRoot.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.03f, 0.07f, 0.80f);
            backdrop.raycastTarget = true;

            var win = CreateRect(panelRoot.transform, "BagWindow", 0f, 0f, 940f, 624f);
            win.anchorMin = win.anchorMax = new Vector2(0.5f, 0.5f);
            win.pivot = new Vector2(0.5f, 0.5f);
            win.anchoredPosition = Vector2.zero;
            var winImg = win.gameObject.AddComponent<Image>();
            winImg.sprite = LoadSpriteByPath(UiArtRoot + "ui-window-frame.png");
            winImg.raycastTarget = true;

            AddCorner(win, "CornerTL", -4f, -4f, 1f, 1f);
            AddCorner(win, "CornerTR", 866f, -4f, -1f, 1f);
            AddCorner(win, "CornerBL", -4f, 550f, 1f, -1f);
            AddCorner(win, "CornerBR", 866f, 550f, -1f, -1f);

            var content = CreateRect(win, "Content", 36f, 26f, 868f, 570f);

            // Header ----------------------------------------------------------
            var emblem = CreateImage(content, "Emblem", UiArtRoot + "ui-medal.png", 0f, 0f, 42f, 42f);
            var bagIco = LoadSpriteByPath("Assets/Game/Art/Gacha/Icons/icon-backpack-hud.png");
            if (bagIco != null)
            {
                var ico = CreateCenteredImage(emblem.transform, "BagIcon", 26f, 26f);
                ico.sprite = bagIco;
                ico.preserveAspect = true;
                ico.color = Color.white;
            }

            var title = CreateLabel(content, "Title", "TÚI ĐỒ", 54f, -3f, 400f, 32f, 27f, displayFont, Color.white, TextAlignmentOptions.MidlineLeft);
            title.characterSpacing = 1f;
            ApplyGoldText(title);

            var sub = CreateLabel(content, "Subtitle", "KHO VẬT PHẨM CỦA BẠN · TRANG BỊ & SỬ DỤNG", 54f, 26f, 520f, 14f, 9.5f, bodyFont,
                new Color(0.953f, 0.851f, 0.553f, 0.9f), TextAlignmentOptions.MidlineLeft);
            sub.characterSpacing = 16f;
            sub.textWrappingMode = TextWrappingModes.NoWrap;

            var coinPill = CreateImage(content, "CoinPill", UiArtRoot + "ui-coin-pill.png", 666f, 3f, 156f, 36f);
            CreateImage(coinPill.transform, "CoinIcon", "Assets/Game/Art/Survival/Icons/icon-coin.png", 8f, 5f, 26f, 26f);
            CreateLabel(coinPill.transform, "CoinLabel", "Xu", 40f, 8f, 28f, 20f, 12f, bodyBoldFont,
                new Color(0.804f, 0.843f, 0.949f), TextAlignmentOptions.MidlineLeft);
            coinsText = CreateLabel(coinPill.transform, "Coins", "0", 64f, 2f, 84f, 32f, 18f, displayFont,
                new Color(1f, 0.89f, 0.56f), TextAlignmentOptions.MidlineLeft);
            coinsText.textWrappingMode = TextWrappingModes.NoWrap;

            var closeBg = CreateImage(content, "Close", UiArtRoot + "ui-close-btn.png", 830f, 2f, 38f, 38f, true);
            var closeBtn = closeBg.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeBg;
            closeBtn.transition = Selectable.Transition.None;
            closeBtn.onClick.AddListener(Close);

            // Tabs row --------------------------------------------------------
            string[] tabNames = { "Trang bị", "Vật phẩm", "Nhiệm vụ", "Tất cả" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var tabBg = CreateImage(content, "Tab_" + tabNames[i], UiArtRoot + "ui-tab-sm-blue.png", i * 125f, 54f, 118f, 30f, true);
                var tabBtn = tabBg.gameObject.AddComponent<Button>();
                tabBtn.targetGraphic = tabBg;
                tabBtn.transition = Selectable.Transition.None;
                tabBtn.onClick.AddListener(() => SwitchTab((BagTab)idx));
                var lbl = CreateLabel(tabBg.transform, "Label", tabNames[i].ToUpper(), 0f, 0f, 118f, 30f, 11.5f, displayFont,
                    new Color(0.878f, 0.914f, 1f), TextAlignmentOptions.Center);
                Stretch(lbl.rectTransform);
                lbl.characterSpacing = 4f;
                lbl.textWrappingMode = TextWrappingModes.NoWrap;
                tabBgs[i] = tabBg;
                tabLabels[i] = lbl;
            }

            var capBg = CreateImage(content, "CapChip", UiArtRoot + "ui-cap-chip.png", 718f, 56f, 150f, 26f);
            var capLbl = CreateLabel(capBg.transform, "CapLabel", "SỨC CHỨA", 12f, 0f, 80f, 26f, 9f, bodyBoldFont,
                new Color(0.843f, 0.753f, 0.541f), TextAlignmentOptions.MidlineLeft);
            capLbl.characterSpacing = 10f;
            capLbl.textWrappingMode = TextWrappingModes.NoWrap;
            capacityText = CreateLabel(capBg.transform, "CapValue", "0 / 64", 84f, 0f, 54f, 26f, 12.5f, displayFont,
                new Color(1f, 0.914f, 0.635f), TextAlignmentOptions.MidlineRight);
            capacityText.textWrappingMode = TextWrappingModes.NoWrap;

            // Grid panel ------------------------------------------------------
            var gridPanel = CreateRect(content, "GridPanel", 0f, 94f, 612f, 474f);
            var panelImg = gridPanel.gameObject.AddComponent<Image>();
            panelImg.sprite = LoadSpriteByPath(UiArtRoot + "ui-bag-panel.png");
            panelImg.raycastTarget = true;

            var scrollGo = new GameObject("Scroll");
            var sRt = scrollGo.AddComponent<RectTransform>();
            sRt.SetParent(gridPanel, false);
            sRt.anchorMin = Vector2.zero; sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(10f, 10f); sRt.offsetMax = new Vector2(-14f, -10f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var viewport = new GameObject("Viewport");
            var vpRt = viewport.AddComponent<RectTransform>();
            vpRt.SetParent(sRt, false);
            Stretch(vpRt);
            viewport.AddComponent<RectMask2D>();

            var gridGo = new GameObject("Grid");
            gridContainer = gridGo.AddComponent<RectTransform>();
            gridContainer.SetParent(vpRt, false);
            gridContainer.anchorMin = new Vector2(0f, 1f); gridContainer.anchorMax = new Vector2(1f, 1f);
            gridContainer.pivot = new Vector2(0.5f, 1f);
            gridContainer.offsetMin = Vector2.zero; gridContainer.offsetMax = Vector2.zero;
            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(141f, 146f);
            grid.spacing = new Vector2(8f, 8f);
            grid.padding = new RectOffset(0, 0, 0, 0);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            gridGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = vpRt;
            scroll.content = gridContainer;

            var sbGo = new GameObject("Scrollbar");
            var sbRt = sbGo.AddComponent<RectTransform>();
            sbRt.SetParent(gridPanel, false);
            sbRt.anchorMin = new Vector2(1f, 0f); sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.offsetMin = new Vector2(-8f, 10f); sbRt.offsetMax = new Vector2(-4f, -10f);
            var sbImg = sbGo.AddComponent<Image>();
            sbImg.color = new Color(0.047f, 0.078f, 0.18f, 0.85f);
            sbImg.raycastTarget = true;
            var handleGo = new GameObject("Handle");
            var hRt = handleGo.AddComponent<RectTransform>();
            hRt.SetParent(sbRt, false);
            Stretch(hRt);
            var hImg = handleGo.AddComponent<Image>();
            hImg.color = new Color(0.89f, 0.71f, 0.34f, 0.92f);
            var sb = sbGo.AddComponent<Scrollbar>();
            sb.handleRect = hRt;
            sb.targetGraphic = hImg;
            sb.direction = Scrollbar.Direction.BottomToTop;
            scroll.verticalScrollbar = sb;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;

            // Detail panel ----------------------------------------------------
            var detail = CreateRect(content, "Detail", 624f, 94f, 244f, 474f);
            var detailBg = detail.gameObject.AddComponent<Image>();
            detailBg.sprite = LoadSpriteByPath(UiArtRoot + "ui-bag-detail.png");
            detailBg.raycastTarget = false;

            detailRarityChip = CreateImage(detail, "RarityChip", UiArtRoot + "ui-chip-legendary.png", 12f, 12f, 88f, 18f);
            detailRarity = CreateLabel(detailRarityChip.transform, "RarityText", "LEGENDARY", 0f, 0f, 88f, 18f, 8f, bodyBoldFont,
                new Color(1f, 0.891f, 0.561f), TextAlignmentOptions.Center);
            Stretch(detailRarity.rectTransform);
            detailRarity.characterSpacing = 8f;
            detailRarity.textWrappingMode = TextWrappingModes.NoWrap;

            detailCategory = CreateLabel(detail, "Category", "", 100f, 12f, 118f, 18f, 9f, bodyBoldFont,
                new Color(0.79f, 0.84f, 0.96f), TextAlignmentOptions.MidlineRight);
            detailCategory.characterSpacing = 6f;
            detailCategory.textWrappingMode = TextWrappingModes.NoWrap;
            detailCategoryStar = CreateImage(detail, "CategoryStar", UiArtRoot + "ui-star-icon.png", 221f, 16f, 10f, 10f);

            detailGlow = CreateImage(detail, "StageGlow", UiArtRoot + "ui-card-glow.png", 47f, 25f, 150f, 150f);
            detailFrame = CreateImage(detail, "StageFrame", "Assets/Game/Art/Gacha/VFX/frame-legendary.png", 64f, 42f, 116f, 116f);
            detailIcon = CreateCenteredImage(detail, "StageIcon", 76f, 76f);
            detailIcon.preserveAspect = true;
            detailIcon.rectTransform.anchorMin = detailIcon.rectTransform.anchorMax = new Vector2(0f, 1f);
            detailIcon.rectTransform.pivot = new Vector2(0f, 1f);
            detailIcon.rectTransform.anchoredPosition = new Vector2(84f, -62f);
            detailIcon.rectTransform.sizeDelta = new Vector2(76f, 76f);

            detailTitle = CreateLabel(detail, "Title", "Chọn vật phẩm", 12f, 166f, 220f, 34f, 14.5f, displayFont,
                new Color(1f, 0.891f, 0.561f), TextAlignmentOptions.Center);
            detailTitle.enableAutoSizing = true;
            detailTitle.fontSizeMin = 10f;
            detailTitle.fontSizeMax = 14.5f;
            detailTitle.lineSpacing = -10f;
            detailTitle.overflowMode = TextOverflowModes.Ellipsis;

            var starsRow = CreateRect(detail, "StarsRow", 12f, 202f, 220f, 15f);
            var starsHlg = starsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            starsHlg.spacing = 5f;
            starsHlg.childAlignment = TextAnchor.MiddleCenter;
            starsHlg.childControlWidth = false;
            starsHlg.childControlHeight = false;
            starsHlg.childForceExpandWidth = false;
            starsHlg.childForceExpandHeight = false;
            for (int i = 0; i < 5; i++)
            {
                var stGo = new GameObject("Star_" + i);
                var stRt = stGo.AddComponent<RectTransform>();
                stRt.SetParent(starsRow, false);
                stRt.sizeDelta = new Vector2(12f, 12f);
                var stImg = stGo.AddComponent<Image>();
                stImg.sprite = LoadSpriteByPath(UiArtRoot + "ui-star-icon.png");
                stImg.raycastTarget = false;
                detailStarIcons[i] = stImg;
            }

            var div = CreateRect(detail, "Divider", 18f, 221f, 208f, 1f).gameObject.AddComponent<Image>();
            div.color = new Color(1f, 0.86f, 0.55f, 0.32f);
            div.raycastTarget = false;

            detailDesc = CreateLabel(detail, "Desc", "Chọn một vật phẩm để xem chi tiết.", 14f, 230f, 216f, 56f, 10.5f, bodyFont,
                new Color(0.835f, 0.878f, 0.984f), TextAlignmentOptions.Top);
            detailDesc.enableAutoSizing = true;
            detailDesc.fontSizeMin = 8f;
            detailDesc.fontSizeMax = 10.5f;
            detailDesc.lineSpacing = -5f;
            detailDesc.overflowMode = TextOverflowModes.Ellipsis;

            var buffA = CreateImage(detail, "BuffA", UiArtRoot + "ui-buff-chip.png", 14f, 294f, 216f, 21f);
            detailBuffA = buffA.gameObject;
            detailBuffTextA = CreateLabel(buffA.transform, "Text", "", 20f, 0f, 190f, 21f, 9.5f, bodyBoldFont,
                new Color(0.812f, 0.886f, 1f), TextAlignmentOptions.MidlineLeft);
            detailBuffTextA.textWrappingMode = TextWrappingModes.NoWrap;

            var buffB = CreateImage(detail, "BuffB", UiArtRoot + "ui-buff-chip.png", 14f, 320f, 216f, 21f);
            detailBuffB = buffB.gameObject;
            detailBuffTextB = CreateLabel(buffB.transform, "Text", "", 20f, 0f, 190f, 21f, 9.5f, bodyBoldFont,
                new Color(0.812f, 0.886f, 1f), TextAlignmentOptions.MidlineLeft);
            detailBuffTextB.textWrappingMode = TextWrappingModes.NoWrap;

            actionBtnImg = CreateImage(detail, "ActionBtn", UiArtRoot + "ui-btn-gold.png", 12f, 418f, 220f, 44f, true);
            actionBtn = actionBtnImg.gameObject.AddComponent<Button>();
            actionBtn.targetGraphic = actionBtnImg;
            actionBtn.transition = Selectable.Transition.ColorTint;
            var colors = actionBtn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.96f, 0.98f, 1f, 1f);
            colors.pressedColor = new Color(0.82f, 0.85f, 0.92f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.55f, 0.57f, 0.64f, 0.85f);
            colors.fadeDuration = 0.08f;
            actionBtn.colors = colors;
            actionBtn.onClick.AddListener(OnActionClicked);

            actionBtnLabel = CreateLabel(actionBtnImg.transform, "Label", "TRANG BỊ", 0f, 0f, 220f, 44f, 15f, displayFont,
                new Color(0.227f, 0.133f, 0.02f), TextAlignmentOptions.Center);
            Stretch(actionBtnLabel.rectTransform);
            actionBtnLabel.characterSpacing = 1.5f;
            actionBtnLabel.textWrappingMode = TextWrappingModes.NoWrap;

            panelRoot.SetActive(false);
        }

        void SwitchTab(BagTab tab)
        {
            activeTab = tab;
            Refresh();
        }

        void Refresh()
        {
            var slot = GameSession.Instance?.CurrentSlot;
            coinsText.text = slot != null ? FormatCoins(slot.coins) : "0";
            ClearChildren(gridContainer);

            int totalOwned = slot?.ownedItems?.Count ?? 0;
            capacityText.text = $"{totalOwned} / 64";

            GachaItemDef firstShown = null;
            if (slot?.ownedItems != null)
            {
                foreach (var entry in slot.ownedItems)
                {
                    var def = GachaCatalog.GetItem(entry.itemId);
                    if (def == null || !MatchesTab(def, activeTab)) continue;
                    firstShown ??= def;
                    CreateItemCell(slot, def, entry.quantity);
                }
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(gridContainer);

            if (string.IsNullOrEmpty(selectedItemId) || slot == null || !slot.HasOwnedItem(selectedItemId))
                selectedItemId = firstShown != null ? firstShown.itemId : "";

            UpdateTabVisuals();
            UpdateDetailPanel(slot);

            var scroll = gridContainer.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        void UpdateTabVisuals()
        {
            for (int i = 0; i < 4; i++)
            {
                bool active = (int)activeTab == i;
                if (tabBgs[i] != null)
                    tabBgs[i].sprite = LoadSpriteByPath(UiArtRoot + (active ? "ui-tab-sm-gold.png" : "ui-tab-sm-blue.png"));
                if (tabLabels[i] != null)
                    tabLabels[i].color = active ? new Color(0.227f, 0.133f, 0.02f) : new Color(0.878f, 0.914f, 1f);
            }
        }

        void CreateItemCell(SaveSlotData slot, GachaItemDef def, int qty)
        {
            bool selected = selectedItemId == def.itemId;
            bool equipped = slot.equippedOutfitId == def.itemId
                || slot.equippedCardId == def.itemId
                || slot.equippedAiToolId == def.itemId;

            string key = RarityKey(def.rarity);
            Color rCol = GachaRarityHelper.RarityColor(def.rarity);
            Color nameCol = RarityNameColor(def.rarity);

            var cell = CreateRect(gridContainer, "Cell_" + def.itemId, 0f, 0f, 141f, 146f);
            var bg = cell.gameObject.AddComponent<Image>();
            bg.sprite = LoadSpriteByPath(UiArtRoot + "ui-bag-card-bg.png");
            bg.raycastTarget = true;

            var btn = cell.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            string idCopy = def.itemId;
            btn.onClick.AddListener(() => { selectedItemId = idCopy; Refresh(); });

            var glow = CreateImage(cell, "Glow", UiArtRoot + "ui-card-glow.png", 15f, -2f, 110f, 110f);
            glow.color = new Color(rCol.r, rCol.g, rCol.b, def.rarity == GachaRarity.Legendary ? 0.5f : 0.4f);

            CreateImage(cell, "Frame", RarityFramePath(def.rarity), 32f, 15f, 76f, 76f);
            var sp = LoadDetailSprite(def);
            if (sp != null)
            {
                var ico = CreateImage(cell, "Icon", null, 46f, 29f, 48f, 48f);
                ico.sprite = sp;
                ico.preserveAspect = true;
            }

            // Stars badge (top-left)
            var starBg = CreateImage(cell, "StarsBg", UiArtRoot + "ui-chip-" + key + ".png", 5f, 5f, 34f, 16f);
            var starTxt = CreateLabel(starBg.transform, "Text", $"{StarsForRarity(def.rarity)}", 3f, 0f, 14f, 16f, 9f, displayFont,
                nameCol, TextAlignmentOptions.MidlineRight);
            starTxt.textWrappingMode = TextWrappingModes.NoWrap;
            var starIco = CreateImage(starBg.transform, "StarIcon", UiArtRoot + "ui-star-icon.png", 18f, 3f, 10f, 10f);
            starIco.color = def.rarity == GachaRarity.Legendary ? new Color(1f, 0.86f, 0.42f) : nameCol;

            // Quantity / equipped badge (top-right)
            if (equipped)
            {
                var eqBg = CreateImage(cell, "EquippedBg", UiArtRoot + "ui-chip-green.png", 72f, 5f, 64f, 16f);
                var eqTxt = CreateLabel(eqBg.transform, "Text", "ĐANG DÙNG", 0f, 0f, 64f, 16f, 7.5f, bodyBoldFont,
                    new Color(0.839f, 1f, 0.867f), TextAlignmentOptions.Center);
                Stretch(eqTxt.rectTransform);
                eqTxt.characterSpacing = 1.5f;
                eqTxt.textWrappingMode = TextWrappingModes.NoWrap;
            }
            else
            {
                var qtyBg = CreateImage(cell, "QtyBg", UiArtRoot + "ui-chip-muted.png", 108f, 5f, 28f, 16f);
                var qtyTxt = CreateLabel(qtyBg.transform, "Text", $"x{qty}", 0f, 0f, 28f, 16f, 9f, displayFont,
                    new Color(1f, 0.953f, 0.788f), TextAlignmentOptions.Center);
                Stretch(qtyTxt.rectTransform);
                qtyTxt.textWrappingMode = TextWrappingModes.NoWrap;
            }

            var nameTxt = CreateLabel(cell, "Name", def.displayName, 5f, 110f, 131f, 32f, 9f, bodyBoldFont, nameCol, TextAlignmentOptions.Center);
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 6.5f;
            nameTxt.fontSizeMax = 9f;
            nameTxt.lineSpacing = -8f;
            nameTxt.overflowMode = TextOverflowModes.Ellipsis;
            var nameSh = nameTxt.gameObject.AddComponent<Shadow>();
            nameSh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            nameSh.effectDistance = new Vector2(0f, -1.2f);

            CreateStretchedImage(cell, "Border", UiArtRoot + "ui-bag-card-border-" + key + ".png");
            if (selected)
                CreateStretchedImage(cell, "Selected", UiArtRoot + "ui-bag-card-selected.png");
        }

        void UpdateDetailPanel(SaveSlotData slot)
        {
            var def = GachaCatalog.GetItem(selectedItemId);
            if (def == null || slot == null)
            {
                detailRarityChip.gameObject.SetActive(false);
                detailCategory.text = "";
                detailCategoryStar.enabled = false;
                for (int i = 0; i < detailStarIcons.Length; i++)
                    if (detailStarIcons[i] != null) detailStarIcons[i].gameObject.SetActive(false);
                detailFrame.enabled = false;
                detailGlow.enabled = false;
                detailIcon.enabled = false;
                detailTitle.text = "Túi đồ trống";
                detailTitle.color = new Color(0.98f, 0.93f, 0.8f);
                detailDesc.text = "Hãy ghé SHOP ĐỒ để quay thêm trang phục, thẻ sinh viên hoặc công cụ AI!";
                detailBuffA.SetActive(false);
                detailBuffB.SetActive(false);
                actionBtn.gameObject.SetActive(false);
                return;
            }

            string key = RarityKey(def.rarity);
            Color rCol = GachaRarityHelper.RarityColor(def.rarity);
            Color nameCol = RarityNameColor(def.rarity);
            int stars = StarsForRarity(def.rarity);
            Color starCol = def.rarity == GachaRarity.Legendary ? new Color(1f, 0.84f, 0.42f) : nameCol;

            detailRarityChip.gameObject.SetActive(true);
            detailRarityChip.sprite = LoadSpriteByPath(UiArtRoot + "ui-chip-" + key + ".png");
            detailRarity.text = GachaRarityHelper.DisplayName(def.rarity).ToUpper();
            detailRarity.color = nameCol;
            detailCategory.text = $"{CategoryName(def.category).ToUpper()} · {stars}";
            detailCategoryStar.enabled = true;
            detailCategoryStar.color = starCol;
            for (int i = 0; i < detailStarIcons.Length; i++)
            {
                if (detailStarIcons[i] == null) continue;
                detailStarIcons[i].gameObject.SetActive(i < stars);
                detailStarIcons[i].color = starCol;
            }

            detailFrame.sprite = LoadSpriteByPath(RarityFramePath(def.rarity));
            detailFrame.enabled = detailFrame.sprite != null;
            detailGlow.color = new Color(rCol.r, rCol.g, rCol.b, def.rarity == GachaRarity.Legendary ? 0.5f : 0.4f);
            detailGlow.enabled = true;

            var sp = LoadDetailSprite(def);
            detailIcon.sprite = sp;
            detailIcon.enabled = sp != null;
            detailTitle.text = def.displayName;
            detailTitle.color = nameCol;
            detailDesc.text = def.description;

            var buffs = new List<string>(2);
            AddBuffLines(def.buffs, buffs);
            int ownedQty = slot.GetItemQuantity(def.itemId);
            string lineA = buffs.Count > 0 ? buffs[0] : $"Số lượng sở hữu: x{ownedQty}";
            string lineB = buffs.Count > 1 ? buffs[1] : (buffs.Count == 1 ? $"Số lượng sở hữu: x{ownedQty}" : null);
            detailBuffA.SetActive(true);
            detailBuffTextA.text = lineA;
            detailBuffB.SetActive(lineB != null);
            if (lineB != null) detailBuffTextB.text = lineB;

            bool equipped = slot.equippedOutfitId == def.itemId
                || slot.equippedCardId == def.itemId
                || slot.equippedAiToolId == def.itemId;
            bool equippable = def.category == GachaItemCategory.Outfit
                || def.category == GachaItemCategory.StudentCard
                || def.category == GachaItemCategory.AITool;

            if (equippable)
            {
                actionBtn.gameObject.SetActive(true);
                actionBtn.interactable = !equipped;
                actionBtnImg.sprite = LoadSpriteByPath(UiArtRoot + (equipped ? "ui-btn-blue.png" : "ui-btn-gold.png"));
                actionBtnLabel.text = equipped ? "ĐANG DÙNG" : "TRANG BỊ";
                actionBtnLabel.color = equipped ? Color.white : new Color(0.227f, 0.133f, 0.02f);
            }
            else if (def.isConsumable && ownedQty > 0)
            {
                actionBtn.gameObject.SetActive(true);
                actionBtn.interactable = true;
                actionBtnImg.sprite = LoadSpriteByPath(UiArtRoot + "ui-btn-gold.png");
                actionBtnLabel.text = "SỬ DỤNG";
                actionBtnLabel.color = new Color(0.227f, 0.133f, 0.02f);
            }
            else
            {
                actionBtn.gameObject.SetActive(false);
            }
        }

        void OnActionClicked()
        {
            var def = GachaCatalog.GetItem(selectedItemId);
            if (def == null) return;
            if (def.isConsumable)
                EquipmentEffectResolver.TryUseConsumable(def.itemId, out _);
            else
                EquipmentEffectResolver.TryEquip(def.itemId, out _);
            Refresh();
        }

        static bool MatchesTab(GachaItemDef def, BagTab tab) => tab switch
        {
            BagTab.Equipment => def.category == GachaItemCategory.Outfit
                || def.category == GachaItemCategory.StudentCard
                || def.category == GachaItemCategory.AITool,
            BagTab.Items => def.category == GachaItemCategory.Consumable
                || def.category == GachaItemCategory.SupportGear,
            BagTab.QuestKeys => def.category == GachaItemCategory.Key,
            _ => true
        };

        static int StarsForRarity(GachaRarity r) => r switch
        {
            GachaRarity.Legendary => 5,
            GachaRarity.Epic => 4,
            GachaRarity.Rare => 3,
            _ => 2
        };

        static string RarityKey(GachaRarity r) => r switch
        {
            GachaRarity.Legendary => "legendary",
            GachaRarity.Epic => "epic",
            GachaRarity.Rare => "rare",
            _ => "common"
        };

        static Color RarityNameColor(GachaRarity r) => r switch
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

        static string CategoryName(GachaItemCategory c) => c switch
        {
            GachaItemCategory.Outfit => "Trang phục",
            GachaItemCategory.StudentCard => "Thẻ sinh viên",
            GachaItemCategory.AITool => "Công cụ AI",
            GachaItemCategory.Key => "Chìa khóa",
            GachaItemCategory.SupportGear => "Hỗ trợ",
            _ => "Tiêu hao"
        };

        static void AddBuffLines(EquipmentBuffs b, List<string> lines)
        {
            if (lines == null) return;
            if (b.walkSpeedBonus != 0f) lines.Add($"{(b.walkSpeedBonus > 0 ? "+" : "")}{Mathf.RoundToInt(b.walkSpeedBonus * 100f)}% Tốc độ đi bộ");
            if (b.maxStaminaBonus != 0f) lines.Add($"+{Mathf.RoundToInt(b.maxStaminaBonus)} Max Thể lực");
            if (b.questCooldownReduction != 0f) lines.Add($"-{Mathf.RoundToInt(b.questCooldownReduction * 100f)}% Hồi chiêu nhiệm vụ");
            if (b.sanityDrainReduction != 0f) lines.Add($"-{Mathf.RoundToInt(b.sanityDrainReduction * 100f)}% Hao Sanity");
            if (b.visionDetectReduction != 0f) lines.Add($"-{Mathf.RoundToInt(b.visionDetectReduction * 100f)}% Tầm chú ý bảo vệ");
            if (b.aiSpeedMultiplier != 0f) lines.Add($"+{Mathf.RoundToInt(b.aiSpeedMultiplier * 100f)}% Tốc độ AI");
            if (b.aiHallucinationChance != 0f) lines.Add($"{Mathf.RoundToInt(b.aiHallucinationChance * 100f)}% Tỉ lệ ảo giác AI");
            if (b.autoMinimizeCheat) lines.Add("Tự động thu gọn cheatsheet");
            if (b.bypassSecurityCards) lines.Add("Bỏ qua thẻ an ninh");
        }

        static Sprite LoadItemSprite(GachaItemDef def)
        {
            if (def == null) return null;
            if (!string.IsNullOrEmpty(def.artAssetPath))
            {
                var sp = LoadSpriteByPath(def.artAssetPath);
                if (sp != null) return sp;
            }
            return LoadSpriteByPath($"Assets/Game/Art/Character/Outfits/{def.itemId}/icon.png");
        }

        static Sprite LoadDetailSprite(GachaItemDef def)
        {
            if (def == null) return null;
            if (!string.IsNullOrEmpty(def.artAssetPath))
            {
                string hdPath = def.artAssetPath.Replace("/Icons/", "/Showcase/");
                var hd = LoadSpriteByPath(hdPath);
                if (hd != null) return hd;
                var sp = LoadSpriteByPath(def.artAssetPath);
                if (sp != null) return sp;
            }
            return LoadSpriteByPath($"Assets/Game/Art/Character/Outfits/{def.itemId}/icon.png");
        }

        static Sprite LoadSpriteByPath(string path)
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

        static void ApplyGoldText(TMP_Text tmp)
        {
            tmp.enableVertexGradient = true;
            tmp.color = Color.white;
            Color top = new Color(1f, 0.984f, 0.886f, 1f);
            Color bottom = new Color(1f, 0.78f, 0.29f, 1f);
            tmp.colorGradient = new VertexGradient(top, top, bottom, bottom);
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

        static Image CreateImage(Transform parent, string name, string path, float x, float y, float w, float h, bool raycast = false)
        {
            var rt = CreateRect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            if (!string.IsNullOrEmpty(path)) img.sprite = LoadSpriteByPath(path);
            img.raycastTarget = raycast;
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

        static Image CreateStretchedImage(Transform parent, string name, string path)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = LoadSpriteByPath(path);
            img.raycastTarget = false;
            Stretch(rt);
            return img;
        }

        static TextMeshProUGUI CreateTMP(Transform parent, string name, string text, int size, FontStyles style, Color color)
        {
            var go = new GameObject(name);
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = (style & FontStyles.Bold) != 0 ? bodyBoldFont : bodyFont;
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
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
            img.sprite = LoadSpriteByPath(UiArtRoot + "ui-corner.png");
            img.raycastTarget = false;
            rt.localScale = new Vector3(scaleX, scaleY, 1f);
        }

        static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
        }
    }
}
