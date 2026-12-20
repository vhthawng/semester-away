using System.Collections;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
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
    /// - Animated Wish Wheel spin (wish-wheel + static hub + pointer)
    /// - 4-frame Capsule crack-open + rotating Starburst & Shockwave reveal VFX
    /// - Ornate rarity frames (Common/Rare/Epic/Legendary) around result cards
    /// - Giftcode redemption with itemized Reward Summary Popup
    /// </summary>
    public sealed class GachaOverlayUI : MonoBehaviour
    {
        static GachaOverlayUI instance;
        public static bool IsOpen => instance != null && instance.panelRoot != null && instance.panelRoot.activeSelf;

        static readonly Color NavyBg = new Color(0.11f, 0.14f, 0.24f, 1f);
        static readonly Color NavyPanel = new Color(0.14f, 0.18f, 0.30f, 1f);
        static readonly Color AntiqueGold = new Color(0.88f, 0.72f, 0.38f, 1f);
        static readonly Color CreamText = new Color(0.98f, 0.95f, 0.88f, 1f);
        static readonly Color GoldBtn = new Color(0.90f, 0.68f, 0.24f, 1f);
        static readonly Color SlateBtn = new Color(0.24f, 0.32f, 0.48f, 1f);
        static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        GameObject panelRoot;
        GameObject giftPopupRoot;
        GameObject poolPopupRoot;
        TextMeshProUGUI poolPopupTitle;
        RectTransform poolPopupGrid;
        TextMeshProUGUI giftPopupBody;
        TextMeshProUGUI coinsText;
        TextMeshProUGUI bannerTitleText;
        TextMeshProUGUI bannerDescText;
        TextMeshProUGUI pityText;
        TextMeshProUGUI statusText;
        RectTransform resultsContainer;
        TMP_InputField giftCodeInput;
        Button roll1Button;
        Button roll10Button;

        // Animated Wish Wheel & Reveal VFX
        RectTransform wheelDiscRt;
        GameObject revealOverlay;
        Image revealStarburst;
        Image revealShockwave;
        Image revealCapsule;
        Image revealItemIcon;
        Image revealItemFrame;
        TextMeshProUGUI revealCaption;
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
            var canvasGo = new GameObject("GachaCanvas");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            panelRoot = new GameObject("PanelRoot");
            panelRoot.transform.SetParent(canvasGo.transform, false);
            Stretch(panelRoot.AddComponent<RectTransform>());
            panelRoot.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.09f, 0.72f);

            var card = CreateBox(panelRoot.transform, "MainCard", new Vector2(1020f, 600f), NavyBg);
            var ol = card.AddComponent<Outline>();
            ol.effectColor = AntiqueGold;
            ol.effectDistance = new Vector2(3f, -3f);

            // Header
            var header = CreateTMP(card.transform, "Title", "SHOP ĐỒ", 24, FontStyles.Bold, AntiqueGold);
            Place(header.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -46f), new Vector2(360f, 34f));

            coinsText = CreateTMP(card.transform, "Coins", "Xu: 0", 19, FontStyles.Bold, new Color(1f, 0.86f, 0.34f));
            coinsText.alignment = TextAlignmentOptions.Right;
            Place(coinsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-280f, -46f), new Vector2(200f, 34f));

            var closeBtn = CreateButton(card.transform, "CloseBtn", "X", new Color(0.65f, 0.24f, 0.22f), CreamText, CloseModal);
            Place((RectTransform)closeBtn.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-62f, -46f), new Vector2(40f, 34f));

            // Tabs
            var tabRow = new GameObject("TabRow").AddComponent<RectTransform>();
            tabRow.SetParent(card.transform, false);
            tabRow.anchorMin = new Vector2(0f, 1f);
            tabRow.anchorMax = new Vector2(1f, 1f);
            tabRow.offsetMin = new Vector2(24f, -98f);
            tabRow.offsetMax = new Vector2(-24f, -58f);
            var tabH = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabH.spacing = 8f;
            tabH.childControlWidth = true;
            tabH.childControlHeight = true;
            tabH.childForceExpandWidth = true;
            tabH.childForceExpandHeight = true;

            CreateButton(tabRow, "Tab1", "Trang Phục & Thẻ SV", SlateBtn, CreamText, () => SwitchBanner(GameIds.GACHA_BANNER_OUTFIT));
            CreateButton(tabRow, "Tab2", "Công Cụ AI", SlateBtn, CreamText, () => SwitchBanner(GameIds.GACHA_BANNER_AI));
            CreateButton(tabRow, "Tab3", "Hỗ Trợ & Chìa Khóa", SlateBtn, CreamText, () => SwitchBanner(GameIds.GACHA_BANNER_SUPPORT));
            CreateButton(tabRow, "TabBag", "Túi Đồ", new Color(0.55f, 0.36f, 0.21f), CreamText, () => { CloseModal(); BackpackOverlayUI.Open(); });

            // Body panel
            var body = CreateBox(card.transform, "Body", Vector2.zero, NavyPanel);
            var bRt = (RectTransform)body.transform;
            bRt.anchorMin = new Vector2(0f, 0f);
            bRt.anchorMax = new Vector2(1f, 1f);
            bRt.offsetMin = new Vector2(24f, 74f);
            bRt.offsetMax = new Vector2(-24f, -108f);

            // LEFT: Celestial Wish Wheel
            var wheelRoot = new GameObject("WheelRoot").AddComponent<RectTransform>();
            wheelRoot.SetParent(body.transform, false);
            Place(wheelRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, -152f), new Vector2(304f, 304f));

            var wheelImg = new GameObject("WheelDisc").AddComponent<Image>();
            wheelImg.transform.SetParent(wheelRoot, false);
            wheelImg.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-wheel.png");
            wheelImg.preserveAspect = true;
            wheelDiscRt = wheelImg.rectTransform;
            Stretch(wheelDiscRt);

            var hubImg = new GameObject("WheelHub").AddComponent<Image>();
            hubImg.transform.SetParent(wheelRoot, false);
            hubImg.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-hub.png");
            hubImg.preserveAspect = true;
            var hRt = hubImg.rectTransform;
            hRt.anchorMin = new Vector2(0.5f, 0.5f);
            hRt.anchorMax = new Vector2(0.5f, 0.5f);
            hRt.sizeDelta = new Vector2(118f, 118f);

            var ptrImg = new GameObject("Pointer").AddComponent<Image>();
            ptrImg.transform.SetParent(wheelRoot, false);
            ptrImg.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-pointer.png");
            ptrImg.preserveAspect = true;
            var pRt = ptrImg.rectTransform;
            pRt.anchorMin = new Vector2(0.5f, 1f);
            pRt.anchorMax = new Vector2(0.5f, 1f);
            pRt.anchoredPosition = new Vector2(0f, -8f);
            pRt.sizeDelta = new Vector2(46f, 52f);

            // RIGHT: Banner Info + Results Grid + Pull Buttons
            bannerTitleText = CreateTMP(body.transform, "BannerTitle", "", 21, FontStyles.Bold, AntiqueGold);
            var btRt = bannerTitleText.rectTransform;
            btRt.anchorMin = new Vector2(0f, 1f); btRt.anchorMax = new Vector2(1f, 1f);
            btRt.offsetMin = new Vector2(342f, -40f); btRt.offsetMax = new Vector2(-64f, -10f);

            var infoBtn = CreateButton(body.transform, "PoolInfoBtn", "!", new Color(0.28f, 0.42f, 0.68f), CreamText, OpenPoolPopup);
            var iOl = infoBtn.gameObject.AddComponent<Outline>();
            iOl.effectColor = AntiqueGold;
            iOl.effectDistance = new Vector2(1.5f, -1.5f);
            Place(infoBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-50f, -42f), new Vector2(32f, 32f));

            bannerDescText = CreateTMP(body.transform, "BannerDesc", "", 13, FontStyles.Normal, new Color(0.86f, 0.88f, 0.96f));
            var bdRt = bannerDescText.rectTransform;
            bdRt.anchorMin = new Vector2(0f, 1f); bdRt.anchorMax = new Vector2(1f, 1f);
            bdRt.offsetMin = new Vector2(342f, -80f); bdRt.offsetMax = new Vector2(-18f, -40f);

            pityText = CreateTMP(body.transform, "Pity", "", 13, FontStyles.Bold, new Color(1f, 0.84f, 0.42f));
            var ptRt = pityText.rectTransform;
            ptRt.anchorMin = new Vector2(0f, 1f); ptRt.anchorMax = new Vector2(1f, 1f);
            ptRt.offsetMin = new Vector2(342f, -104f); ptRt.offsetMax = new Vector2(-18f, -80f);

            var resGo = new GameObject("ResultsGrid");
            resultsContainer = resGo.AddComponent<RectTransform>();
            resultsContainer.SetParent(body.transform, false);
            resultsContainer.anchorMin = new Vector2(0f, 0f); resultsContainer.anchorMax = new Vector2(1f, 1f);
            resultsContainer.offsetMin = new Vector2(342f, 66f); resultsContainer.offsetMax = new Vector2(-18f, -110f);
            var grid = resGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(114f, 114f);
            grid.spacing = new Vector2(8f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            roll1Button = CreateButton(body.transform, "Roll1", "QUAY 1 LẦN · 100 Xu", SlateBtn, CreamText, () => OnRoll(1));
            Place((RectTransform)roll1Button.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-460f, 14f), new Vector2(210f, 42f));

            roll10Button = CreateButton(body.transform, "Roll10", "QUAY 10 LẦN · 900 Xu", GoldBtn, new Color(0.18f, 0.12f, 0.05f), () => OnRoll(10));
            Place((RectTransform)roll10Button.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-236f, 14f), new Vector2(218f, 42f));

            // Giftcode Footer
            var giftLabel = CreateTMP(card.transform, "GiftLabel", "Giftcode:", 15, FontStyles.Bold, AntiqueGold);
            Place(giftLabel.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 20f), new Vector2(82f, 36f));

            giftCodeInput = CreateInputField(card.transform, "GiftInput", "Nhập mã (vd: KHTN-GACHA-FULL-2026)");
            Place((RectTransform)giftCodeInput.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(110f, 20f), new Vector2(320f, 36f));
            giftCodeInput.onSelect.AddListener(_ => InputContextManager.SetContext(InputContext.TextInput));
            giftCodeInput.onDeselect.AddListener(_ => { if (IsOpen) InputContextManager.SetContext(InputContext.Journal); });

            var redeemBtn = CreateButton(card.transform, "RedeemBtn", "Nhận quà", GoldBtn, new Color(0.18f, 0.12f, 0.05f), OnRedeemGiftCode);
            Place((RectTransform)redeemBtn.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(442f, 20f), new Vector2(126f, 36f));

            statusText = CreateTMP(card.transform, "StatusText", "", 13, FontStyles.Normal, new Color(0.95f, 0.90f, 0.72f));
            var stRt = statusText.rectTransform;
            stRt.anchorMin = new Vector2(0f, 0f); stRt.anchorMax = new Vector2(1f, 0f);
            stRt.offsetMin = new Vector2(582f, 20f); stRt.offsetMax = new Vector2(-24f, 56f);

            BuildRevealOverlay(panelRoot.transform);
            BuildGiftcodePopup(panelRoot.transform);
            BuildPoolPopup(panelRoot.transform);
            panelRoot.SetActive(false);
        }

        void BuildPoolPopup(Transform parent)
        {
            poolPopupRoot = CreateBox(parent, "PoolPopupDim", Vector2.zero, new Color(0.03f, 0.04f, 0.09f, 0.90f));
            Stretch((RectTransform)poolPopupRoot.transform);

            var box = CreateBox(poolPopupRoot.transform, "PoolPopupBox", new Vector2(820f, 520f), NavyBg);
            var ol = box.AddComponent<Outline>();
            ol.effectColor = AntiqueGold;
            ol.effectDistance = new Vector2(3f, -3f);

            poolPopupTitle = CreateTMP(box.transform, "Title", "DANH SÁCH VẬT PHẨM", 21, FontStyles.Bold, AntiqueGold);
            Place(poolPopupTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -46f), new Vector2(-120f, 34f));

            var closeBtn = CreateButton(box.transform, "ClosePool", "X", new Color(0.65f, 0.24f, 0.22f), CreamText, () => poolPopupRoot.SetActive(false));
            Place(closeBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -46f), new Vector2(36f, 34f));

            var ratesNote = CreateTMP(box.transform, "RatesNote", "Tỷ lệ rơi: Common 60%  ·  Rare 25%  ·  Epic 12%  ·  Legendary 3%", 13, FontStyles.Bold, new Color(0.95f, 0.86f, 0.56f));
            Place(ratesNote.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -74f), new Vector2(-48f, 24f));

            var scrollGo = new GameObject("PoolScroll");
            var sRt = scrollGo.AddComponent<RectTransform>();
            sRt.SetParent(box.transform, false);
            sRt.anchorMin = new Vector2(0f, 0f); sRt.anchorMax = new Vector2(1f, 1f);
            sRt.offsetMin = new Vector2(20f, 20f); sRt.offsetMax = new Vector2(-20f, -84f);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;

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
            grid.cellSize = new Vector2(182f, 168f);
            grid.spacing = new Vector2(12f, 12f);
            grid.padding = new RectOffset(6, 6, 6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            gGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = vpRt;
            scroll.content = poolPopupGrid;
            poolPopupRoot.SetActive(false);
        }

        void OpenPoolPopup()
        {
            var banner = GachaCatalog.GetBanner(activeBannerId);
            if (banner == null || poolPopupRoot == null) return;
            poolPopupTitle.text = $"VẬT PHẨM — {banner.displayName.ToUpper()}";
            ClearChildren(poolPopupGrid);

            foreach (var item in banner.items)
            {
                Color col = GachaRarityHelper.RarityColor(item.rarity);
                var c = CreateBox(poolPopupGrid, "PoolItem_" + item.itemId, new Vector2(182f, 168f), NavyPanel);
                var ol = c.AddComponent<Outline>();
                ol.effectColor = col;
                ol.effectDistance = new Vector2(2f, -2f);

                var sp = LoadShowcaseSprite(item.artAssetPath);
                if (sp != null)
                {
                    var ico = new GameObject("Icon").AddComponent<Image>();
                    ico.transform.SetParent(c.transform, false);
                    ico.sprite = sp;
                    ico.preserveAspect = true;
                    Place(ico.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-38f, -86f), new Vector2(76f, 76f));
                }

                var nm = CreateTMP(c.transform, "Name", item.displayName, 12, FontStyles.Bold, col);
                nm.alignment = TextAlignmentOptions.Center;
                var nRt = nm.rectTransform;
                nRt.anchorMin = new Vector2(0f, 0f); nRt.anchorMax = new Vector2(1f, 0f);
                nRt.offsetMin = new Vector2(6f, 44f); nRt.offsetMax = new Vector2(-6f, 80f);

                string rate = item.rarity switch
                {
                    GachaRarity.Legendary => "3%",
                    GachaRarity.Epic => "12%",
                    GachaRarity.Rare => "25%",
                    _ => "60%"
                };
                var desc = CreateTMP(c.transform, "Rarity", $"{GachaRarityHelper.DisplayName(item.rarity)} · {rate}", 11, FontStyles.Bold, CreamText);
                desc.alignment = TextAlignmentOptions.Center;
                var dRt = desc.rectTransform;
                dRt.anchorMin = new Vector2(0f, 0f); dRt.anchorMax = new Vector2(1f, 0f);
                dRt.offsetMin = new Vector2(6f, 24f); dRt.offsetMax = new Vector2(-6f, 44f);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(poolPopupGrid);
            poolPopupRoot.SetActive(true);
        }

        void BuildRevealOverlay(Transform parent)
        {
            // Fully opaque midnight-navy backdrop so nothing bleeds through behind the revealed item
            revealOverlay = CreateBox(parent, "RevealOverlay", Vector2.zero, new Color(0.05f, 0.07f, 0.14f, 1f));
            Stretch((RectTransform)revealOverlay.transform);

            revealStarburst = new GameObject("Starburst").AddComponent<Image>();
            revealStarburst.transform.SetParent(revealOverlay.transform, false);
            revealStarburst.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-starburst.png");
            revealStarburst.preserveAspect = true;
            revealStarburst.rectTransform.sizeDelta = new Vector2(440f, 440f);

            revealShockwave = new GameObject("Shockwave").AddComponent<Image>();
            revealShockwave.transform.SetParent(revealOverlay.transform, false);
            revealShockwave.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-shockwave.png");
            revealShockwave.preserveAspect = true;
            revealShockwave.rectTransform.sizeDelta = new Vector2(240f, 240f);

            revealCapsule = new GameObject("Capsule").AddComponent<Image>();
            revealCapsule.transform.SetParent(revealOverlay.transform, false);
            revealCapsule.sprite = LoadSprite("Assets/Game/Art/Gacha/VFX/wish-capsule-0.png");
            revealCapsule.preserveAspect = true;
            revealCapsule.rectTransform.sizeDelta = new Vector2(220f, 220f);

            revealItemFrame = new GameObject("RevealFrame").AddComponent<Image>();
            revealItemFrame.transform.SetParent(revealOverlay.transform, false);
            revealItemFrame.preserveAspect = true;
            revealItemFrame.rectTransform.sizeDelta = new Vector2(276f, 276f);
            revealItemFrame.enabled = false;

            revealItemIcon = new GameObject("RevealItemIcon").AddComponent<Image>();
            revealItemIcon.transform.SetParent(revealOverlay.transform, false);
            revealItemIcon.preserveAspect = true;
            revealItemIcon.rectTransform.sizeDelta = new Vector2(196f, 196f);
            revealItemIcon.enabled = false;

            revealCaption = CreateTMP(revealOverlay.transform, "Caption", "Đang quay...", 24, FontStyles.Bold, AntiqueGold);
            revealCaption.alignment = TextAlignmentOptions.Center;
            var cRt = revealCaption.rectTransform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f); cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(0f, -176f);
            cRt.sizeDelta = new Vector2(640f, 64f);

            revealCloseBtn = CreateButton(revealOverlay.transform, "RevealOkBtn", "NHẬN / TIẾP TỤC", GoldBtn, new Color(0.18f, 0.12f, 0.05f), () => revealOverlay.SetActive(false));
            Place(revealCloseBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-115f, -258f), new Vector2(230f, 46f));
            revealCloseBtn.gameObject.SetActive(false);

            revealOverlay.SetActive(false);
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

            // Find highest rarity for dramatic tint
            var bestRarity = GachaRarity.Common;
            foreach (var e in result.entries)
                if (e.item.rarity > bestRarity) bestRarity = e.item.rarity;
            Color bestColor = GachaRarityHelper.RarityColor(bestRarity);

            // Phase 1: Spin the Wish Wheel (~1.1s, smooth cubic ease-out)
            float startZ = wheelDiscRt != null ? wheelDiscRt.localEulerAngles.z : 0f;
            float spinDelta = 720f + UnityEngine.Random.Range(0, 8) * 45f;
            float t = 0f;
            while (t < 1.1f)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / 1.1f);
                float eased = 1f - Mathf.Pow(1f - p, 3f);
                if (wheelDiscRt != null)
                    wheelDiscRt.localRotation = Quaternion.Euler(0f, 0f, startZ - spinDelta * eased);
                yield return null;
            }

            // Phase 2: Capsule crack-open + Starburst + Shockwave (~0.95s)
            revealOverlay.SetActive(true);
            revealCapsule.enabled = true;
            revealItemIcon.enabled = false;
            revealItemFrame.enabled = false;
            revealCloseBtn.gameObject.SetActive(false);
            revealStarburst.color = new Color(bestColor.r, bestColor.g, bestColor.b, 0.9f);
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
                revealCapsule.rectTransform.anchoredPosition = new Vector2(shake, 0f);
                revealStarburst.rectTransform.Rotate(0f, 0f, -90f * Time.unscaledDeltaTime);
                float swScale = Mathf.Lerp(0.4f, 2.5f, p);
                revealShockwave.rectTransform.localScale = Vector3.one * swScale;
                revealShockwave.color = new Color(bestColor.r, bestColor.g, bestColor.b, 1f - p);
                yield return null;
            }

            // Phase 3: HOLD reveal showcase showing the best pulled item image until player clicks NHẬN / TIẾP TỤC!
            var hero = result.entries[0];
            foreach (var e in result.entries)
                if (e.item.rarity > hero.item.rarity) hero = e;

            revealCapsule.enabled = false;
            string heroFramePath = hero.item.rarity switch
            {
                GachaRarity.Legendary => "Assets/Game/Art/Gacha/VFX/frame-legendary.png",
                GachaRarity.Epic => "Assets/Game/Art/Gacha/VFX/frame-epic.png",
                GachaRarity.Rare => "Assets/Game/Art/Gacha/VFX/frame-rare.png",
                _ => "Assets/Game/Art/Gacha/VFX/frame-common.png"
            };
            var hFrame = LoadSprite(heroFramePath);
            revealItemFrame.sprite = hFrame;
            revealItemFrame.enabled = hFrame != null;
            var hIcon = LoadShowcaseSprite(hero.item.artAssetPath);
            revealItemIcon.sprite = hIcon;
            revealItemIcon.enabled = hIcon != null;
            revealShockwave.color = new Color(bestColor.r, bestColor.g, bestColor.b, 0f);
            string tag = hero.duplicateRefundCoins > 0 ? $" (Trùng +{hero.duplicateRefundCoins} Xu)" : (hero.isNew ? " — MỚI!" : "");
            revealCaption.text = $"{hero.item.displayName}{tag}\n[{GachaRarityHelper.DisplayName(hero.item.rarity)}]";
            revealCaption.color = bestColor;
            revealCloseBtn.gameObject.SetActive(true);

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
            coinsText.text = slot != null ? $"Xu: {slot.coins}" : "Xu: 0";
            var banner = GachaCatalog.GetBanner(activeBannerId);
            if (banner == null) return;
            bannerTitleText.text = banner.displayName;
            bannerDescText.text = banner.description;
            var pity = slot?.GetOrCreatePity(banner.bannerId);
            int rLeft = pity != null ? Mathf.Max(0, banner.rarePityThreshold - pity.pullsSinceRare) : banner.rarePityThreshold;
            int lLeft = pity != null ? Mathf.Max(0, banner.legendaryPityThreshold - pity.pullsSinceLegendary) : banner.legendaryPityThreshold;
            pityText.text = $"Bảo hiểm — Rare+: {rLeft} lượt · Legendary: {lLeft} lượt";
        }

        void AddResultCard(GachaRollEntry entry)
        {
            var col = GachaRarityHelper.RarityColor(entry.item.rarity);
            var card = CreateBox(resultsContainer, "ResCard", new Vector2(114f, 114f), new Color(0.10f, 0.12f, 0.22f, 0.96f));

            string framePath = entry.item.rarity switch
            {
                GachaRarity.Legendary => "Assets/Game/Art/Gacha/VFX/frame-legendary.png",
                GachaRarity.Epic => "Assets/Game/Art/Gacha/VFX/frame-epic.png",
                GachaRarity.Rare => "Assets/Game/Art/Gacha/VFX/frame-rare.png",
                _ => "Assets/Game/Art/Gacha/VFX/frame-common.png"
            };
            var frameSp = LoadSprite(framePath);
            if (frameSp != null)
            {
                var fImg = new GameObject("RarityFrame").AddComponent<Image>();
                fImg.transform.SetParent(card.transform, false);
                fImg.sprite = frameSp;
                Stretch(fImg.rectTransform, -4f);
                fImg.raycastTarget = false;
            }

            var iconSp = LoadSprite(entry.item.artAssetPath);
            if (iconSp != null)
            {
                var ico = new GameObject("Icon").AddComponent<Image>();
                ico.transform.SetParent(card.transform, false);
                ico.sprite = iconSp;
                ico.preserveAspect = true;
                Place(ico.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-28f, -66f), new Vector2(56f, 56f));
            }

            var title = CreateTMP(card.transform, "Name", entry.item.displayName, 10, FontStyles.Bold, col);
            title.alignment = TextAlignmentOptions.Center;
            var tRt = title.rectTransform;
            tRt.anchorMin = new Vector2(0f, 0f); tRt.anchorMax = new Vector2(1f, 0f);
            tRt.offsetMin = new Vector2(6f, 18f); tRt.offsetMax = new Vector2(-6f, 46f);

            string badge = entry.duplicateRefundCoins > 0 ? $"+{entry.duplicateRefundCoins} Xu" : (entry.isNew ? "MỚI!" : "+1");
            var sub = CreateTMP(card.transform, "Badge", badge, 10, FontStyles.Bold, CreamText);
            sub.alignment = TextAlignmentOptions.Center;
            var sRt = sub.rectTransform;
            sRt.anchorMin = new Vector2(0f, 0f); sRt.anchorMax = new Vector2(1f, 0f);
            sRt.offsetMin = new Vector2(4f, 4f); sRt.offsetMax = new Vector2(-4f, 18f);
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

        static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
                Destroy(t.GetChild(i).gameObject);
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
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        static TMP_InputField CreateInputField(Transform parent, string name, string placeholder)
        {
            var go = CreateBox(parent, name, new Vector2(320f, 36f), new Color(0.08f, 0.10f, 0.18f, 1f));
            var input = go.AddComponent<TMP_InputField>();
            var text = CreateTMP(go.transform, "Text", "", 14, FontStyles.Normal, CreamText);
            Stretch(text.rectTransform, 8f);
            var ph = CreateTMP(go.transform, "Placeholder", placeholder, 12, FontStyles.Italic, new Color(0.72f, 0.76f, 0.88f, 0.65f));
            Stretch(ph.rectTransform, 8f);
            input.textComponent = text;
            input.placeholder = ph;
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
