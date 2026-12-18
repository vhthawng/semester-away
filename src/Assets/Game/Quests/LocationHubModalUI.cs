using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Quests
{
    [Serializable]
    public sealed class LocationShopItemSpec
    {
        public string itemId;
        public string itemName;
        public string effectSummary;
        public int priceCoins;
        public float restoreStamina;
        public float restoreSanity;
        public Sprite icon;
    }

    [Serializable]
    public sealed class QuestThumbnailBinding
    {
        public string questId;
        public Sprite thumbnail;
    }

    /// <summary>
    /// Shared Cozy Wood 2-tab Location Hub modal opened by pressing E or Clicking on a location:
    /// Tab 1 ("Nhiệm vụ"): visual quest cards with 32-bit illustration, rewards &amp; Start/Cooldown button.
    /// Tab 2 ("Vật phẩm"): visual shop grid with product artwork, stat gains &amp; coin price button.
    /// </summary>
    public sealed class LocationHubModalUI : MonoBehaviour
    {
        const int MaxQuestCards = 4;
        const int MaxShopCards = 3;

        [Serializable]
        sealed class QuestCardRefs
        {
            public GameObject root;
            public Image thumbImg;
            public TextMeshProUGUI titleTxt;
            public TextMeshProUGUI descTxt;
            public TextMeshProUGUI rewardTxt;
            public Button actionBtn;
            public Image actionBtnImg;
            public TextMeshProUGUI actionBtnTxt;
            public string boundQuestId;
        }

        [Serializable]
        sealed class ShopCardRefs
        {
            public GameObject root;
            public Image iconImg;
            public TextMeshProUGUI nameTxt;
            public TextMeshProUGUI effectTxt;
            public Button buyBtn;
            public Image buyBtnImg;
            public TextMeshProUGUI buyBtnTxt;
            public LocationShopItemSpec boundSpec;
        }

        [SerializeField] GameObject modalRoot;
        [SerializeField] TextMeshProUGUI titleText;
        [SerializeField] TextMeshProUGUI subtitleText;
        [SerializeField] TextMeshProUGUI playerStatsLineText;
        [SerializeField] Button closeButton;

        [SerializeField] Button tabQuestsButton;
        [SerializeField] Image tabQuestsImage;
        [SerializeField] TextMeshProUGUI tabQuestsLabel;
        [SerializeField] Button tabShopButton;
        [SerializeField] Image tabShopImage;
        [SerializeField] TextMeshProUGUI tabShopLabel;

        [SerializeField] GameObject questsTabContent;
        [SerializeField] GameObject shopTabContent;
        [SerializeField] Sprite woodBtnNormalSp;
        [SerializeField] Sprite woodBtnSelectedSp;
        [SerializeField] Sprite greenBtnSp;
        [SerializeField] QuestThumbnailBinding[] questThumbnails;

        [SerializeField] List<QuestCardRefs> questCards = new List<QuestCardRefs>();
        [SerializeField] List<ShopCardRefs> shopCards = new List<ShopCardRefs>();
        LocationHubInteractable currentHub;
        int activeTabIndex;
        float refreshCooldownTimer;
        bool listenersBound;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;
        public int ActiveTabIndex => activeTabIndex;
        public int VisibleQuestCardCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < questCards.Count; i++) if (questCards[i].root.activeSelf) c++;
                return c;
            }
        }
        public int VisibleShopCardCount
        {
            get
            {
                int c = 0;
                for (int i = 0; i < shopCards.Count; i++) if (shopCards[i].root.activeSelf) c++;
                return c;
            }
        }

        public static LocationHubModalUI Create(
            Transform canvasRoot,
            TMP_FontAsset displayBold,
            TMP_FontAsset bodyFont,
            TMP_FontAsset bodyBold,
            Sprite modalFrameSp,
            Sprite sectionBoxSp,
            Sprite slotTileSp,
            Sprite woodBtnSp,
            Sprite woodSelSp,
            Sprite greenBtnSp,
            Sprite roundedSp,
            QuestThumbnailBinding[] thumbnails)
        {
            var dim = UiFactory.CreatePanel("LocationHubModalOverlay", canvasRoot, new Color(0.06f, 0.05f, 0.04f, 0.68f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var ui = dim.gameObject.AddComponent<LocationHubModalUI>();
            ui.modalRoot = dim.gameObject;
            ui.woodBtnNormalSp = woodBtnSp;
            ui.woodBtnSelectedSp = woodSelSp;
            ui.greenBtnSp = greenBtnSp;
            ui.questThumbnails = thumbnails;

            var frame = UiFactory.CreatePanel("HubFrame", dim.transform, Color.white, modalFrameSp, false, 1.25f);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = frame.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            frame.rectTransform.sizeDelta = new Vector2(840f, 560f);

            // Header Title centered cleanly inside top green ribbon + Close button on right
            ui.titleText = UiFactory.CreateText("HubTitle", frame.transform, "ĐỊA ĐIỂM", displayBold, 21f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            ui.titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            ui.titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            ui.titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            ui.titleText.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            ui.titleText.rectTransform.sizeDelta = new Vector2(-340f, 34f);

            ui.closeButton = UiFactory.CreateCozyButton("BtnCloseHub", frame.transform, "Đóng (Esc)", bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14f, 1.4f, true);
            var closeRt = ui.closeButton.GetComponent<RectTransform>();
            closeRt.anchorMin = closeRt.anchorMax = closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-30f, -26f);
            closeRt.sizeDelta = new Vector2(124f, 38f);

            // Inner body cleanly below top ornate ribbon curls & ribbon tails
            var body = UiFactory.CreateRect("HubBody", frame.transform);
            UiFactory.StretchFill(body, 36f, 24f, 36f, 122f);

            // Tab row + live wallet/stat pill
            var topRow = UiFactory.CreateRect("TopTabRow", body);
            topRow.anchorMin = new Vector2(0f, 1f);
            topRow.anchorMax = new Vector2(1f, 1f);
            topRow.pivot = new Vector2(0.5f, 1f);
            topRow.anchoredPosition = Vector2.zero;
            topRow.sizeDelta = new Vector2(0f, 44f);

            ui.tabQuestsButton = UiFactory.CreateCozyButton("TabQuests", topRow, "Nhiệm vụ", displayBold, woodSelSp, UiTheme.InkPrimary, out ui.tabQuestsLabel, 15.5f, 1.4f, true);
            ui.tabQuestsImage = ui.tabQuestsButton.GetComponent<Image>();
            var tqRt = ui.tabQuestsButton.GetComponent<RectTransform>();
            tqRt.anchorMin = tqRt.anchorMax = tqRt.pivot = new Vector2(0f, 0.5f);
            tqRt.anchoredPosition = new Vector2(0f, 0f);
            tqRt.sizeDelta = new Vector2(175f, 42f);

            ui.tabShopButton = UiFactory.CreateCozyButton("TabShop", topRow, "Vật phẩm", displayBold, woodBtnSp, UiTheme.InkOnWood, out ui.tabShopLabel, 15.5f, 1.4f, true);
            ui.tabShopImage = ui.tabShopButton.GetComponent<Image>();
            var tsRt = ui.tabShopButton.GetComponent<RectTransform>();
            tsRt.anchorMin = tsRt.anchorMax = tsRt.pivot = new Vector2(0f, 0.5f);
            tsRt.anchoredPosition = new Vector2(185f, 0f);
            tsRt.sizeDelta = new Vector2(175f, 42f);

            var statsPill = UiFactory.CreatePanel("WalletPill", topRow, Color.white, sectionBoxSp, false, 1.3f);
            statsPill.rectTransform.anchorMin = statsPill.rectTransform.anchorMax = statsPill.rectTransform.pivot = new Vector2(1f, 0.5f);
            statsPill.rectTransform.anchoredPosition = Vector2.zero;
            statsPill.rectTransform.sizeDelta = new Vector2(380f, 40f);
            ui.playerStatsLineText = UiFactory.CreateText("WalletTxt", statsPill.transform, "", bodyBold, 13f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            UiFactory.StretchFill(ui.playerStatsLineText.rectTransform, 10f, 2f, 10f, 2f);

            // Content panel
            var contentBox = UiFactory.CreatePanel("ContentBox", body, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(contentBox.rectTransform, 0f, 26f, 0f, 52f);

            // Bottom footer subtitle (never overlaps top decorative ribbon)
            ui.subtitleText = UiFactory.CreateText("HubSubtitle", body, "", bodyBold, 13f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            ui.subtitleText.rectTransform.anchorMin = new Vector2(0f, 0f);
            ui.subtitleText.rectTransform.anchorMax = new Vector2(1f, 0f);
            ui.subtitleText.rectTransform.pivot = new Vector2(0.5f, 0f);
            ui.subtitleText.rectTransform.anchoredPosition = Vector2.zero;
            ui.subtitleText.rectTransform.sizeDelta = new Vector2(0f, 22f);

            // Tab 0: Quests list container
            var qTab = UiFactory.CreateRect("QuestsTabContent", contentBox.transform);
            UiFactory.StretchFill(qTab, 14f, 14f, 14f, 14f);
            var qVlg = qTab.gameObject.AddComponent<VerticalLayoutGroup>();
            qVlg.spacing = 12f;
            qVlg.childControlWidth = true;
            qVlg.childControlHeight = true;
            qVlg.childForceExpandHeight = false;
            ui.questsTabContent = qTab.gameObject;

            for (int i = 0; i < MaxQuestCards; i++)
                ui.questCards.Add(CreateQuestCard(qTab, i, displayBold, bodyFont, bodyBold, slotTileSp, greenBtnSp, roundedSp));

            // Tab 1: Visual Shop grid container
            var sTab = UiFactory.CreateRect("ShopTabContent", contentBox.transform);
            UiFactory.StretchFill(sTab, 16f, 14f, 16f, 14f);
            var sHlg = sTab.gameObject.AddComponent<HorizontalLayoutGroup>();
            sHlg.spacing = 16f;
            sHlg.childControlWidth = true;
            sHlg.childControlHeight = true;
            sHlg.childForceExpandWidth = true;
            ui.shopTabContent = sTab.gameObject;

            for (int i = 0; i < MaxShopCards; i++)
                ui.shopCards.Add(CreateShopCard(sTab, i, displayBold, bodyFont, bodyBold, slotTileSp, greenBtnSp, roundedSp));

            dim.gameObject.SetActive(false);
            return ui;
        }

        static QuestCardRefs CreateQuestCard(
            Transform parent, int index, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite slotTileSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            var card = UiFactory.CreatePanel($"QuestCard_{index}", parent, Color.white, slotTileSp, false, 1.3f);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 104f;

            // Left 32-bit Thumbnail frame
            var thumbBg = UiFactory.CreatePanel("ThumbFrame", card.transform, new Color(0.95f, 0.90f, 0.80f, 1f), roundedSp, false);
            thumbBg.rectTransform.anchorMin = thumbBg.rectTransform.anchorMax = thumbBg.rectTransform.pivot = new Vector2(0f, 0.5f);
            thumbBg.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            thumbBg.rectTransform.sizeDelta = new Vector2(78f, 78f);

            var thumbImg = new GameObject("ThumbImg", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            thumbImg.transform.SetParent(thumbBg.transform, false);
            thumbImg.preserveAspect = true;
            UiFactory.StretchFill(thumbImg.rectTransform, 6f, 6f, 6f, 6f);

            // Middle text stack
            var titleTxt = UiFactory.CreateText("QTitle", card.transform, "", displayBold, 17f, UiTheme.WoodBrown, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTxt.rectTransform.pivot = new Vector2(0f, 1f);
            titleTxt.rectTransform.anchoredPosition = new Vector2(106f, -10f);
            titleTxt.rectTransform.sizeDelta = new Vector2(-278f, 24f);

            var descTxt = UiFactory.CreateText("QDesc", card.transform, "", bodyFont, 13f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            descTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            descTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            descTxt.rectTransform.offsetMin = new Vector2(106f, 34f);
            descTxt.rectTransform.offsetMax = new Vector2(-172f, -36f);

            var rewardTxt = UiFactory.CreateText("QReward", card.transform, "", bodyBold, 13f, new Color(0.14f, 0.48f, 0.24f, 1f), TextAlignmentOptions.BottomLeft);
            rewardTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            rewardTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            rewardTxt.rectTransform.pivot = new Vector2(0f, 0f);
            rewardTxt.rectTransform.anchoredPosition = new Vector2(106f, 10f);
            rewardTxt.rectTransform.sizeDelta = new Vector2(-278f, 22f);

            // Right Action button
            var btn = UiFactory.CreateCozyButton($"BtnStartQuest_{index}", card.transform, "Làm ngay", bodyBold, greenBtnSp, UiTheme.InkOnDark, out var btnLbl, 14.5f, 1.4f, true);
            var bRt = btn.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(1f, 0.5f);
            bRt.anchoredPosition = new Vector2(-14f, 0f);
            bRt.sizeDelta = new Vector2(146f, 48f);

            var refs = new QuestCardRefs
            {
                root = card.gameObject,
                thumbImg = thumbImg,
                titleTxt = titleTxt,
                descTxt = descTxt,
                rewardTxt = rewardTxt,
                actionBtn = btn,
                actionBtnImg = btn.GetComponent<Image>(),
                actionBtnTxt = btnLbl
            };
            return refs;
        }

        static ShopCardRefs CreateShopCard(
            Transform parent, int index, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite slotTileSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            var card = UiFactory.CreatePanel($"ShopCard_{index}", parent, Color.white, slotTileSp, false, 1.3f);

            // Product illustration box (large visual food/drink preview!)
            var picBg = UiFactory.CreatePanel("ItemArtworkBox", card.transform, new Color(0.96f, 0.92f, 0.83f, 1f), roundedSp, false);
            picBg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            picBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            picBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            picBg.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            picBg.rectTransform.sizeDelta = new Vector2(138f, 114f);

            var iconImg = new GameObject("ItemArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            iconImg.transform.SetParent(picBg.transform, false);
            iconImg.preserveAspect = true;
            UiFactory.StretchFill(iconImg.rectTransform, 10f, 8f, 10f, 8f);

            var nameTxt = UiFactory.CreateText("ItemName", card.transform, "", displayBold, 16.5f, UiTheme.WoodBrown, TextAlignmentOptions.Center, FontStyles.Bold);
            nameTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            nameTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            nameTxt.rectTransform.offsetMin = new Vector2(10f, 108f);
            nameTxt.rectTransform.offsetMax = new Vector2(-10f, -132f);

            var effectTxt = UiFactory.CreateText("ItemEffect", card.transform, "", bodyBold, 13.5f, new Color(0.16f, 0.50f, 0.26f, 1f), TextAlignmentOptions.Center);
            effectTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            effectTxt.rectTransform.anchorMax = new Vector2(1f, 0f);
            effectTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            effectTxt.rectTransform.anchoredPosition = new Vector2(0f, 66f);
            effectTxt.rectTransform.sizeDelta = new Vector2(-20f, 38f);

            var buyBtn = UiFactory.CreateCozyButton($"BtnBuyItem_{index}", card.transform, "Mua", bodyBold, greenBtnSp, UiTheme.InkOnDark, out var buyLbl, 15f, 1.4f, true);
            var bRt = buyBtn.GetComponent<RectTransform>();
            bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(0.5f, 0f);
            bRt.anchoredPosition = new Vector2(0f, 12f);
            bRt.sizeDelta = new Vector2(176f, 44f);

            var refs = new ShopCardRefs
            {
                root = card.gameObject,
                iconImg = iconImg,
                nameTxt = nameTxt,
                effectTxt = effectTxt,
                buyBtn = buyBtn,
                buyBtnImg = buyBtn.GetComponent<Image>(),
                buyBtnTxt = buyLbl
            };
            return refs;
        }

        void Awake()
        {
            UiModal.CloseOnBackdrop(modalRoot, Close);
            BindRuntimeListeners();
        }

        void BindRuntimeListeners()
        {
            if (listenersBound) return;
            listenersBound = true;

            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (tabQuestsButton != null) tabQuestsButton.onClick.AddListener(() => SelectTab(0));
            if (tabShopButton != null) tabShopButton.onClick.AddListener(() => SelectTab(1));

            for (int i = 0; i < questCards.Count; i++)
            {
                var qCard = questCards[i];
                if (qCard?.actionBtn != null)
                    qCard.actionBtn.onClick.AddListener(() => OnQuestButtonClicked(qCard));
            }
            for (int i = 0; i < shopCards.Count; i++)
            {
                var sCard = shopCards[i];
                if (sCard?.buyBtn != null)
                    sCard.buyBtn.onClick.AddListener(() => OnShopButtonClicked(sCard));
            }
        }

        void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }

            refreshCooldownTimer += Time.unscaledDeltaTime;
            if (refreshCooldownTimer >= 0.4f)
            {
                refreshCooldownTimer = 0f;
                RefreshDynamicStates();
            }
        }

        public void OpenHub(LocationHubInteractable hub)
        {
            if (hub == null) return;
            BindRuntimeListeners();
            currentHub = hub;

            if (titleText != null) titleText.text = hub.LocationTitle;
            if (subtitleText != null) subtitleText.text = hub.LocationSubtitle;

            BindQuests(hub.QuestIds);
            BindShop(hub.ShopItems);

            bool hasQuests = hub.QuestIds != null && hub.QuestIds.Length > 0;
            bool hasShop = hub.ShopItems != null && hub.ShopItems.Length > 0;

            if (tabQuestsButton != null) tabQuestsButton.gameObject.SetActive(hasQuests);
            if (tabShopButton != null) tabShopButton.gameObject.SetActive(hasShop);

            if (tabQuestsLabel != null) tabQuestsLabel.text = $"Nhiệm vụ ({(hasQuests ? hub.QuestIds.Length : 0)})";
            if (tabShopLabel != null) tabShopLabel.text = $"Vật phẩm ({(hasShop ? hub.ShopItems.Length : 0)})";

            int defaultTab = hasQuests ? 0 : 1;
            SelectTab(defaultTab);

            modalRoot.transform.SetAsLastSibling();
            modalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
            RefreshDynamicStates();
        }

        public void SelectTab(int tabIndex)
        {
            bool hasQuests = currentHub != null && currentHub.QuestIds != null && currentHub.QuestIds.Length > 0;
            bool hasShop = currentHub != null && currentHub.ShopItems != null && currentHub.ShopItems.Length > 0;

            if (tabIndex == 1 && !hasShop) tabIndex = 0;
            if (tabIndex == 0 && !hasQuests && hasShop) tabIndex = 1;

            activeTabIndex = tabIndex;
            if (questsTabContent != null) questsTabContent.SetActive(tabIndex == 0);
            if (shopTabContent != null) shopTabContent.SetActive(tabIndex == 1);

            UiSkin.Apply(tabQuestsImage, tabIndex == 0 ? woodBtnSelectedSp : woodBtnNormalSp);
            if (tabQuestsLabel != null) tabQuestsLabel.color = UiSkin.TextColor(tabQuestsLabel.transform, tabIndex == 0 ? UiTheme.InkPrimary : UiTheme.InkOnWood);
            UiSkin.Apply(tabShopImage, tabIndex == 1 ? woodBtnSelectedSp : woodBtnNormalSp);
            if (tabShopLabel != null) tabShopLabel.color = UiSkin.TextColor(tabShopLabel.transform, tabIndex == 1 ? UiTheme.InkPrimary : UiTheme.InkOnWood);
        }

        public void Close()
        {
            if (modalRoot != null) modalRoot.SetActive(false);
            currentHub = null;
            if (InputContextManager.Current == InputContext.Pause)
                InputContextManager.ResetToExploration();
        }

        public bool TryStartQuestAtIndex(int index)
        {
            if (index < 0 || index >= questCards.Count || !questCards[index].root.activeSelf) return false;
            return OnQuestButtonClicked(questCards[index]);
        }

        public bool TryBuyShopItemAtIndex(int index)
        {
            if (index < 0 || index >= shopCards.Count || !shopCards[index].root.activeSelf) return false;
            return OnShopButtonClicked(shopCards[index]);
        }

        void BindQuests(string[] questIds)
        {
            for (int i = 0; i < questCards.Count; i++)
            {
                var card = questCards[i];
                if (questIds == null || i >= questIds.Length || string.IsNullOrEmpty(questIds[i]))
                {
                    card.boundQuestId = "";
                    card.root.SetActive(false);
                    continue;
                }

                string qId = questIds[i];
                var data = RepeatableQuestCatalog.GetQuest(qId);
                card.boundQuestId = qId;
                card.root.SetActive(true);
                card.thumbImg.sprite = FindThumbnail(qId);
                card.thumbImg.color = card.thumbImg.sprite != null ? Color.white : new Color(0.85f, 0.78f, 0.65f, 1f);

                if (data != null)
                {
                    card.titleTxt.text = data.displayName;
                    card.descTxt.text = data.description;
                    card.rewardTxt.text = BuildRewardLine(data);
                }
                else
                {
                    card.titleTxt.text = qId;
                    card.descTxt.text = "";
                    card.rewardTxt.text = "";
                }
            }
        }

        void BindShop(LocationShopItemSpec[] items)
        {
            for (int i = 0; i < shopCards.Count; i++)
            {
                var card = shopCards[i];
                if (items == null || i >= items.Length || items[i] == null)
                {
                    card.boundSpec = null;
                    card.root.SetActive(false);
                    continue;
                }

                var spec = items[i];
                card.boundSpec = spec;
                card.root.SetActive(true);
                card.iconImg.sprite = spec.icon;
                card.iconImg.color = spec.icon != null ? Color.white : new Color(0.85f, 0.78f, 0.65f, 1f);
                card.nameTxt.text = spec.itemName;
                card.effectTxt.text = spec.effectSummary;
                card.buyBtnTxt.text = $"Mua · {spec.priceCoins} Xu";
            }
        }

        void RefreshDynamicStates()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            if (playerStatsLineText != null)
            {
                playerStatsLineText.text =
                    $"<b>{stats.Coins} Xu</b> · Thể lực <b>{Mathf.FloorToInt(stats.Stamina)}/{Mathf.RoundToInt(stats.MaxStamina)}</b> · Tinh thần <b>{Mathf.FloorToInt(stats.Sanity)}/{Mathf.RoundToInt(stats.MaxSanity)}</b>";
            }

            var qMgr = RepeatableQuestManager.EnsureInstance();
            for (int i = 0; i < questCards.Count; i++)
            {
                var card = questCards[i];
                if (!card.root.activeSelf || string.IsNullOrEmpty(card.boundQuestId)) continue;

                float cd = qMgr.GetRemainingCooldown(card.boundQuestId);
                bool canStart = qMgr.CanStartQuest(card.boundQuestId, out _);

                if (canStart)
                {
                    card.actionBtn.interactable = true;
                    if (card.actionBtnImg != null && greenBtnSp != null) UiSkin.Apply(card.actionBtnImg, greenBtnSp);
                    card.actionBtnTxt.color = UiTheme.InkOnDark;
                    card.actionBtnTxt.text = "Làm ngay";
                }
                else if (cd > 0.05f)
                {
                    card.actionBtn.interactable = false;
                    if (card.actionBtnImg != null && woodBtnNormalSp != null) UiSkin.Apply(card.actionBtnImg, woodBtnNormalSp);
                    card.actionBtnTxt.color = new Color(0.95f, 0.85f, 0.72f, 0.85f);
                    card.actionBtnTxt.text = $"Chờ {RepeatableQuestManager.FormatCooldown(cd)}";
                }
                else
                {
                    card.actionBtn.interactable = false;
                    if (card.actionBtnImg != null && woodBtnNormalSp != null) UiSkin.Apply(card.actionBtnImg, woodBtnNormalSp);
                    card.actionBtnTxt.color = new Color(1f, 0.72f, 0.65f, 0.95f);
                    bool curfewBlocked = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
                    bool missingIdCard = card.boundQuestId == GameIds.RQ_01 && !stats.HasStudentCard;
                    bool missingCoffeeCoins = card.boundQuestId == GameIds.RQ_11 && stats.Coins < 15;
                    var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                    int day = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);
                    bool regClosed = card.boundQuestId == GameIds.RQ_04 && slot != null && !slot.CanRegisterCourses(day);
                    bool coursesDoneToday = card.boundQuestId == GameIds.RQ_03 && slot != null
                        && slot.registeredCourseIds != null && slot.registeredCourseIds.Count > 0 && !slot.HasAnyCourseReadyToStudy(day);

                    card.actionBtnTxt.text = curfewBlocked
                        ? "Về ngủ (>17:30)"
                        : (missingIdCard
                            ? "Cần Thẻ SV"
                            : (missingCoffeeCoins
                                ? "Cần 15 Xu"
                                : (regClosed
                                    ? $"Mở Ngày {slot.nextCourseRegistrationDay}"
                                    : (coursesDoneToday
                                        ? "Chờ ngày mai"
                                        : (stats.IsOverthinking ? "Overthinking" : "Thiếu Thể lực")))));
                }
            }

            for (int i = 0; i < shopCards.Count; i++)
            {
                var card = shopCards[i];
                if (!card.root.activeSelf || card.boundSpec == null) continue;
                bool affordable = stats.Coins >= card.boundSpec.priceCoins;
                card.buyBtn.interactable = affordable;
                if (card.buyBtnImg != null)
                    UiSkin.Apply(card.buyBtnImg, affordable ? greenBtnSp : woodBtnNormalSp);
                card.buyBtnTxt.color = affordable ? UiTheme.InkOnDark : new Color(0.92f, 0.82f, 0.72f, 0.75f);
            }
        }

        bool OnQuestButtonClicked(QuestCardRefs refs)
        {
            if (refs == null || string.IsNullOrEmpty(refs.boundQuestId)) return false;
            string qid = refs.boundQuestId;
            if (qid == GameIds.RQ_03 && currentHub != null)
                HocKyDauTien.Game.Minigames.PersonA.RQ03_LectureQteMinigame.SetEnteredBuildingContext(currentHub.LocationTitle);
            Close();
            return RepeatableQuestManager.EnsureInstance().TryStartQuest(qid);
        }

        bool OnShopButtonClicked(ShopCardRefs refs)
        {
            if (refs?.boundSpec == null) return false;
            var spec = refs.boundSpec;
            var stats = PlayerStatsManager.EnsureInstance();
            if (!stats.TrySpendCoins(spec.priceCoins, spec.itemName, out _))
                return false;

            if (spec.restoreStamina > 0f) stats.ModifyStamina(spec.restoreStamina, spec.itemName);
            if (spec.restoreSanity > 0f) stats.ModifySanity(spec.restoreSanity, spec.itemName);
            GameSession.Instance.SaveCurrentSlot();

            var parts = new List<string>();
            if (spec.restoreStamina > 0f) parts.Add($"+{Mathf.RoundToInt(spec.restoreStamina)} Thể lực");
            if (spec.restoreSanity > 0f) parts.Add($"+{Mathf.RoundToInt(spec.restoreSanity)} Tinh thần");
            GameEventManager.RaiseSystemToast($"Đã mua {spec.itemName} ({string.Join(", ", parts)})!", ToastSeverity.Positive);

            RefreshDynamicStates();
            return true;
        }

        Sprite FindThumbnail(string questId)
        {
            if (questThumbnails == null) return null;
            for (int i = 0; i < questThumbnails.Length; i++)
            {
                if (questThumbnails[i] != null && questThumbnails[i].questId == questId)
                    return questThumbnails[i].thumbnail;
            }
            return null;
        }

        static string BuildRewardLine(RepeatableQuestDataSO data)
        {
            var tokens = new List<string>();
            if (data.rewardCoins > 0) tokens.Add($"+{data.rewardCoins} Xu");
            if (data.rewardKnowledge > 0) tokens.Add($"+{data.rewardKnowledge} Kiến thức");
            if (data.rewardStamina > 0f) tokens.Add($"+{Mathf.RoundToInt(data.rewardStamina)} Thể lực");
            if (data.rewardMaxStaminaBonus > 0f) tokens.Add($"+{Mathf.RoundToInt(data.rewardMaxStaminaBonus)} Max Thể lực");
            if (data.rewardSanity > 0f) tokens.Add($"+{Mathf.RoundToInt(data.rewardSanity)} Tinh thần");
            if (data.rewardFriendlyPoints > 0) tokens.Add($"+{data.rewardFriendlyPoints} Thân thiện");
            if (data.unlocksFastTravelDorm) tokens.Add("Mở Fast-Travel");
            if (data.staminaCost > 0f) tokens.Add($"<color=#FF9B8C>(-{Mathf.RoundToInt(data.staminaCost)} Thể lực)</color>");
            return string.Join(" · ", tokens);
        }
    }
}
