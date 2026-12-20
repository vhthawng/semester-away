using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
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

        static readonly Color HeaderWood = new Color(0.55f, 0.36f, 0.21f, 1f);
        static readonly Color BodyCream = new Color(0.96f, 0.91f, 0.80f, 1f);
        static readonly Color PanelWarm = new Color(0.91f, 0.84f, 0.70f, 1f);
        static readonly Color TabActive = new Color(0.98f, 0.94f, 0.85f, 1f);
        static readonly Color TabInactive = new Color(0.84f, 0.75f, 0.61f, 1f);
        static readonly Color BrownInk = new Color(0.28f, 0.17f, 0.09f, 1f);
        static readonly Color GoldAction = new Color(0.95f, 0.72f, 0.26f, 1f);
        static readonly Color GreenEquipped = new Color(0.45f, 0.68f, 0.42f, 1f);
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        GameObject panelRoot;
        TextMeshProUGUI coinsText;
        TextMeshProUGUI capacityText;
        RectTransform gridContainer;
        Image detailIcon;
        TextMeshProUGUI detailTitle;
        TextMeshProUGUI detailRarity;
        TextMeshProUGUI detailDesc;
        Button actionBtn;
        TextMeshProUGUI actionBtnLabel;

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
            var canvasGo = new GameObject("BackpackCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31010;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            panelRoot = new GameObject("PanelRoot");
            panelRoot.transform.SetParent(canvasGo.transform, false);
            Stretch(panelRoot.AddComponent<RectTransform>());
            panelRoot.AddComponent<Image>().color = new Color(0.08f, 0.05f, 0.03f, 0.60f);

            var frame = CreateBox(panelRoot.transform, "BagFrame", new Vector2(680f, 590f), BodyCream);
            var frameOl = frame.AddComponent<Outline>();
            frameOl.effectColor = HeaderWood;
            frameOl.effectDistance = new Vector2(4f, -4f);

            // Header bar
            var header = CreateBox(frame.transform, "Header", Vector2.zero, HeaderWood);
            var hRt = header.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.offsetMin = new Vector2(0f, -52f);
            hRt.offsetMax = Vector2.zero;

            var bagIco = LoadSpriteByPath("Assets/Game/Art/Gacha/Icons/icon-backpack-hud.png");
            if (bagIco != null)
            {
                var img = new GameObject("BagIcon").AddComponent<Image>();
                img.transform.SetParent(header.transform, false);
                img.sprite = bagIco;
                img.preserveAspect = true;
                Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -18f), new Vector2(36f, 36f));
            }

            var title = CreateTMP(header.transform, "Title", "TÚI ĐỒ", 22, FontStyles.Bold, new Color(0.99f, 0.95f, 0.85f));
            Place(title.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(58f, -16f), new Vector2(220f, 32f));

            coinsText = CreateTMP(header.transform, "Coins", "0 Xu", 18, FontStyles.Bold, new Color(1f, 0.86f, 0.34f));
            coinsText.alignment = TextAlignmentOptions.Right;
            Place(coinsText.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-200f, -16f), new Vector2(140f, 32f));

            var closeBtn = CreateButton(header.transform, "Close", "X", new Color(0.68f, 0.25f, 0.20f), Color.white, Close);
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-46f, -17f), new Vector2(34f, 34f));

            // Tabs row
            var tabBar = new GameObject("Tabs").AddComponent<RectTransform>();
            tabBar.SetParent(frame.transform, false);
            tabBar.anchorMin = new Vector2(0f, 1f);
            tabBar.anchorMax = new Vector2(1f, 1f);
            tabBar.offsetMin = new Vector2(16f, -94f);
            tabBar.offsetMax = new Vector2(-120f, -60f);
            var hlg = tabBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            CreateTabBtn(tabBar, "Trang bị", () => SwitchTab(BagTab.Equipment));
            CreateTabBtn(tabBar, "Vật phẩm", () => SwitchTab(BagTab.Items));
            CreateTabBtn(tabBar, "Nhiệm vụ", () => SwitchTab(BagTab.QuestKeys));
            CreateTabBtn(tabBar, "Tất cả", () => SwitchTab(BagTab.All));

            capacityText = CreateTMP(frame.transform, "Cap", "0 / 64", 15, FontStyles.Bold, BrownInk);
            capacityText.alignment = TextAlignmentOptions.Right;
            Place(capacityText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-112f, -90f), new Vector2(96f, 28f));

            // Grid scroll view — RectTransform added FIRST, then assigned to gridContainer!
            var scrollGo = new GameObject("Scroll");
            var sRt = scrollGo.AddComponent<RectTransform>();
            sRt.SetParent(frame.transform, false);
            sRt.anchorMin = new Vector2(0f, 0f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.offsetMin = new Vector2(16f, 134f);
            sRt.offsetMax = new Vector2(-16f, -104f);
            scrollGo.AddComponent<Image>().color = PanelWarm;
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;

            var viewport = new GameObject("Viewport");
            var vpRt = viewport.AddComponent<RectTransform>();
            vpRt.SetParent(sRt, false);
            Stretch(vpRt);
            viewport.AddComponent<RectMask2D>();

            var gridGo = new GameObject("Grid");
            gridContainer = gridGo.AddComponent<RectTransform>();
            gridContainer.SetParent(vpRt, false);
            gridContainer.anchorMin = new Vector2(0f, 1f);
            gridContainer.anchorMax = new Vector2(1f, 1f);
            gridContainer.pivot = new Vector2(0.5f, 1f);
            gridContainer.offsetMin = Vector2.zero;
            gridContainer.offsetMax = Vector2.zero;
            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(148f, 132f);
            grid.spacing = new Vector2(10f, 10f);
            grid.padding = new RectOffset(12, 12, 12, 12);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            gridGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = vpRt;
            scroll.content = gridContainer;

            // Bottom Detail Panel
            var detail = CreateBox(frame.transform, "DetailPanel", Vector2.zero, TabActive);
            var dRt = detail.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0f, 0f);
            dRt.anchorMax = new Vector2(1f, 0f);
            dRt.offsetMin = new Vector2(16f, 14f);
            dRt.offsetMax = new Vector2(-16f, 122f);
            var dOl = detail.AddComponent<Outline>();
            dOl.effectColor = new Color(0.68f, 0.54f, 0.36f, 1f);
            dOl.effectDistance = new Vector2(2f, -2f);

            var iconBox = CreateBox(detail.transform, "IconBox", new Vector2(78f, 78f), PanelWarm);
            Place(iconBox.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, -39f), new Vector2(78f, 78f));
            detailIcon = new GameObject("Icon").AddComponent<Image>();
            detailIcon.transform.SetParent(iconBox.transform, false);
            detailIcon.preserveAspect = true;
            Stretch(detailIcon.rectTransform, 6f);

            detailTitle = CreateTMP(detail.transform, "Title", "Chọn vật phẩm", 17, FontStyles.Bold, BrownInk);
            Place(detailTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(106f, -32f), new Vector2(-280f, 26f));

            detailRarity = CreateTMP(detail.transform, "Rarity", "", 13, FontStyles.Bold, new Color(0.62f, 0.40f, 0.10f));
            Place(detailRarity.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(106f, -54f), new Vector2(-280f, 22f));

            detailDesc = CreateTMP(detail.transform, "Desc", "", 12, FontStyles.Normal, new Color(0.32f, 0.22f, 0.14f));
            var ddRt = detailDesc.rectTransform;
            ddRt.anchorMin = new Vector2(0f, 0f); ddRt.anchorMax = new Vector2(1f, 1f);
            ddRt.offsetMin = new Vector2(106f, 10f); ddRt.offsetMax = new Vector2(-176f, -54f);

            actionBtn = CreateButton(detail.transform, "ActionBtn", "TRANG BỊ", GoldAction, BrownInk, OnActionClicked);
            Place(actionBtn.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-156f, -21f), new Vector2(140f, 42f));
            actionBtnLabel = actionBtn.GetComponentInChildren<TextMeshProUGUI>();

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
            coinsText.text = slot != null ? $"{slot.coins} Xu" : "0 Xu";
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

            UpdateDetailPanel(slot);
        }

        void CreateItemCell(SaveSlotData slot, GachaItemDef def, int qty)
        {
            bool selected = selectedItemId == def.itemId;
            bool equipped = slot.equippedOutfitId == def.itemId
                || slot.equippedCardId == def.itemId
                || slot.equippedAiToolId == def.itemId;

            Color rCol = GachaRarityHelper.RarityColor(def.rarity);
            Color cellBg = Color.Lerp(TabActive, rCol, 0.30f);

            var cell = CreateBox(gridContainer, "Cell_" + def.itemId, new Vector2(148f, 132f), cellBg);
            var ol = cell.AddComponent<Outline>();
            ol.effectColor = selected ? new Color(0.95f, 0.62f, 0.12f, 1f) : Color.Lerp(rCol, BrownInk, 0.35f);
            ol.effectDistance = selected ? new Vector2(3f, -3f) : new Vector2(2f, -2f);

            var btn = cell.AddComponent<Button>();
            string idCopy = def.itemId;
            btn.onClick.AddListener(() => { selectedItemId = idCopy; Refresh(); });

            var sp = LoadItemSprite(def);
            if (sp != null)
            {
                var ico = new GameObject("Icon").AddComponent<Image>();
                ico.transform.SetParent(cell.transform, false);
                ico.sprite = sp;
                ico.preserveAspect = true;
                Place(ico.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-34f, -80f), new Vector2(68f, 68f));
            }

            int stars = StarsForRarity(def.rarity);
            var starBadge = CreateTMP(cell.transform, "Stars", $"{stars} Sao", 10, FontStyles.Bold, new Color(0.32f, 0.18f, 0.04f));
            Place(starBadge.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -20f), new Vector2(54f, 16f));

            var qtyTxt = CreateTMP(cell.transform, "Qty", equipped ? "SỬ DỤNG" : $"x{qty}", 9, FontStyles.Bold,
                equipped ? new Color(0.18f, 0.45f, 0.18f) : BrownInk);
            qtyTxt.alignment = TextAlignmentOptions.Right;
            Place(qtyTxt.rectTransform, new Vector2(1f, 0.30f), new Vector2(1f, 0.30f), new Vector2(-58f, -2f), new Vector2(52f, 16f));

            var nameTxt = CreateTMP(cell.transform, "Name", def.displayName, 11, FontStyles.Bold, BrownInk);
            nameTxt.alignment = TextAlignmentOptions.Center;
            var nRt = nameTxt.rectTransform;
            nRt.anchorMin = new Vector2(0f, 0f); nRt.anchorMax = new Vector2(1f, 0f);
            nRt.offsetMin = new Vector2(4f, 4f); nRt.offsetMax = new Vector2(-4f, 44f);
        }

        void UpdateDetailPanel(SaveSlotData slot)
        {
            var def = GachaCatalog.GetItem(selectedItemId);
            if (def == null || slot == null)
            {
                detailIcon.enabled = false;
                detailTitle.text = "Túi đồ trống";
                detailRarity.text = "";
                detailDesc.text = "Hãy ghé SHOP ĐỒ để quay thêm trang phục, thẻ sinh viên hoặc công cụ AI!";
                actionBtn.gameObject.SetActive(false);
                return;
            }

            var sp = LoadItemSprite(def);
            detailIcon.sprite = sp;
            detailIcon.enabled = sp != null;
            detailTitle.text = def.displayName;
            detailRarity.text = $"[{StarsForRarity(def.rarity)} Sao · {GachaRarityHelper.DisplayName(def.rarity)}]";
            detailDesc.text = def.description;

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
                actionBtn.GetComponent<Image>().color = equipped ? GreenEquipped : GoldAction;
                actionBtnLabel.text = equipped ? "ĐANG DÙNG" : "TRANG BỊ";
            }
            else if (def.isConsumable && slot.GetItemQuantity(def.itemId) > 0)
            {
                actionBtn.gameObject.SetActive(true);
                actionBtn.interactable = true;
                actionBtn.GetComponent<Image>().color = GoldAction;
                actionBtnLabel.text = "SỬ DỤNG";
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

        static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                Destroy(t.GetChild(i).gameObject);
        }

        static void CreateTabBtn(Transform parent, string label, UnityEngine.Events.UnityAction onClick) =>
            CreateButton(parent, "Tab_" + label, label, TabInactive, BrownInk, onClick);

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
            var go = CreateBox(parent, name, new Vector2(100f, 36f), bg);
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
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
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
