using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Journal
{
    /// <summary>
    /// Cozy Wood Memory Journal opened via Tab (or HUD button) during Exploration.
    /// Tab 1: 9 fixed memory cards (MEM-01..09) with locked ??? hint, unlocked postcard/story, and New badge clearing.
    /// Tab 2: 2 main NPCs (NPC-01 Vy, NPC-02 Tuan) with relationship status strictly scoped to the active save slot.
    /// </summary>
    public sealed class MemoryJournalUI : MonoBehaviour
    {
        [Serializable]
        public sealed class MemoryCardRefs
        {
            public string memoryId;
            public Button button;
            public Image bgImage;
            public Image thumbImage;
            public GameObject lockedIconRoot;
            public TextMeshProUGUI titleText;
            public TextMeshProUGUI categoryText;
            public GameObject newBadgeRoot;
        }

        [Serializable]
        public sealed class NpcCardRefs
        {
            public string npcId;
            public Image portraitImage;
            public TextMeshProUGUI nameText;
            public TextMeshProUGUI roleText;
            public TextMeshProUGUI relationBadgeText;
            public TextMeshProUGUI descriptionText;
        }

        [SerializeField] MemoryCatalog catalog;
        [SerializeField] Sprite tabNormalSprite;
        [SerializeField] Sprite tabSelectedSprite;
        [SerializeField] Sprite cardNormalSprite;
        [SerializeField] Sprite cardSelectedSprite;

        [SerializeField] GameObject modalRoot;
        [SerializeField] Button tabMemoriesButton;
        [SerializeField] Image tabMemoriesBg;
        [SerializeField] Button tabFriendsButton;
        [SerializeField] Image tabFriendsBg;
        [SerializeField] Button closeButton;
        [SerializeField] TextMeshProUGUI progressText;

        [SerializeField] GameObject memoriesTabPanel;
        [SerializeField] MemoryCardRefs[] memoryCards;
        [SerializeField] Image detailImage;
        [SerializeField] GameObject detailLockedRoot;
        [SerializeField] TextMeshProUGUI detailTitleText;
        [SerializeField] TextMeshProUGUI detailCategoryText;
        [SerializeField] TextMeshProUGUI detailBodyText;

        [SerializeField] GameObject friendsTabPanel;
        [SerializeField] NpcCardRefs[] npcCards;

        int activeTab; // 0 = Memories, 1 = Friends
        string selectedMemoryId = GameIds.MEM_01;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;
        public int ActiveTab => activeTab;
        public MemoryCatalog Catalog => catalog;

        public void WireReferences(
            MemoryCatalog memoryCatalog,
            Sprite tabNormal, Sprite tabSelected, Sprite cardNormal, Sprite cardSelected,
            GameObject root,
            Button memTabBtn, Image memTabBg, Button frTabBtn, Image frTabBg, Button closeBtn, TextMeshProUGUI progTxt,
            GameObject memPanel, MemoryCardRefs[] memCards,
            Image detImg, GameObject detLocked, TextMeshProUGUI detTitle, TextMeshProUGUI detCat, TextMeshProUGUI detBody,
            GameObject frPanel, NpcCardRefs[] npcs)
        {
            catalog = memoryCatalog;
            tabNormalSprite = tabNormal;
            tabSelectedSprite = tabSelected;
            cardNormalSprite = cardNormal;
            cardSelectedSprite = cardSelected;
            modalRoot = root;
            tabMemoriesButton = memTabBtn;
            tabMemoriesBg = memTabBg;
            tabFriendsButton = frTabBtn;
            tabFriendsBg = frTabBg;
            closeButton = closeBtn;
            progressText = progTxt;
            memoriesTabPanel = memPanel;
            memoryCards = memCards;
            detailImage = detImg;
            detailLockedRoot = detLocked;
            detailTitleText = detTitle;
            detailCategoryText = detCat;
            detailBodyText = detBody;
            friendsTabPanel = frPanel;
            npcCards = npcs;
        }

        void Awake()
        {
            if (tabMemoriesButton != null) tabMemoriesButton.onClick.AddListener(() => SwitchTab(0));
            if (tabFriendsButton != null) tabFriendsButton.onClick.AddListener(() => SwitchTab(1));
            if (closeButton != null) closeButton.onClick.AddListener(Close);

            if (memoryCards != null)
            {
                for (int i = 0; i < memoryCards.Length; i++)
                {
                    var card = memoryCards[i];
                    if (card == null || card.button == null) continue;
                    string id = card.memoryId;
                    card.button.onClick.AddListener(() => SelectMemory(id));
                }
            }

            UiModal.CloseOnBackdrop(modalRoot, Close);
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab) && InputContextManager.CanToggleJournal)
            {
                Toggle();
            }
            else if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open(int? forcedTab = null)
        {
            if (!InputContextManager.CanToggleJournal && !IsOpen) return;
            if (forcedTab.HasValue) activeTab = Mathf.Clamp(forcedTab.Value, 0, 1);
            UiModal.BringToFront(modalRoot);
            if (modalRoot != null) modalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Journal);
            RefreshView();
        }

        public void Close()
        {
            if (modalRoot != null) modalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Journal)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        public void SwitchTab(int tabIndex)
        {
            activeTab = Mathf.Clamp(tabIndex, 0, 1);
            RefreshView();
        }

        public void SelectMemory(string memoryId)
        {
            if (string.IsNullOrEmpty(memoryId)) return;
            selectedMemoryId = memoryId;

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && slot.unlockedMemories.Contains(memoryId) && !slot.seenMemories.Contains(memoryId))
            {
                slot.seenMemories.Add(memoryId);
                GameSession.Instance.SaveCurrentSlot();
            }

            RefreshView();
        }

        public void RefreshView()
        {
            var slot = GameSession.Instance.CurrentSlot;
            int unlockedCount = slot != null ? slot.unlockedMemories.Count : 0;

            if (progressText != null)
            {
                string slotTag = slot != null ? $"Ô {slot.slotIndex} · {slot.profile.playerName}" : "Chưa tải ô";
                progressText.text = $"{slotTag}  ·  Đã mở {unlockedCount}/9 Kỷ niệm";
            }

            if (memoriesTabPanel != null) memoriesTabPanel.SetActive(activeTab == 0);
            if (friendsTabPanel != null) friendsTabPanel.SetActive(activeTab == 1);

            if (tabMemoriesBg != null) tabMemoriesBg.sprite = activeTab == 0 ? tabSelectedSprite : tabNormalSprite;
            if (tabFriendsBg != null) tabFriendsBg.sprite = activeTab == 1 ? tabSelectedSprite : tabNormalSprite;

            RefreshMemoriesTab(slot);
            RefreshFriendsTab(slot);
        }

        void RefreshMemoriesTab(SaveSlotData slot)
        {
            if (catalog == null || memoryCards == null) return;

            for (int i = 0; i < memoryCards.Length; i++)
            {
                var card = memoryCards[i];
                if (card == null) continue;
                var def = catalog.FindMemory(card.memoryId);
                bool unlocked = slot != null && slot.unlockedMemories.Contains(card.memoryId);
                bool isNew = unlocked && !slot.seenMemories.Contains(card.memoryId);
                bool isSelected = card.memoryId == selectedMemoryId;

                if (card.bgImage != null)
                    card.bgImage.sprite = isSelected ? cardSelectedSprite : cardNormalSprite;

                if (card.thumbImage != null)
                {
                    card.thumbImage.gameObject.SetActive(unlocked && def != null && def.illustration != null);
                    if (unlocked && def != null) card.thumbImage.sprite = def.illustration;
                }
                if (card.lockedIconRoot != null) card.lockedIconRoot.SetActive(!unlocked);
                if (card.newBadgeRoot != null) card.newBadgeRoot.SetActive(isNew);

                if (card.titleText != null)
                    card.titleText.text = unlocked && def != null ? def.title : "???";

                if (card.categoryText != null)
                    card.categoryText.text = def != null ? def.CategoryDisplayName : "";
            }

            // Detail panel for selected memory
            var selDef = catalog.FindMemory(selectedMemoryId);
            bool selUnlocked = slot != null && slot.unlockedMemories.Contains(selectedMemoryId);

            if (detailImage != null)
            {
                detailImage.gameObject.SetActive(selUnlocked && selDef != null && selDef.illustration != null);
                if (selUnlocked && selDef != null) detailImage.sprite = selDef.illustration;
            }
            if (detailLockedRoot != null) detailLockedRoot.SetActive(!selUnlocked);

            if (detailTitleText != null)
                detailTitleText.text = selUnlocked && selDef != null ? selDef.title : "Trang kỷ niệm chưa mở";

            if (detailCategoryText != null)
            {
                if (selDef != null)
                {
                    string scope = selDef.isSemesterMemory ? "Kỷ niệm học kỳ" : "Chuyến về quê";
                    detailCategoryText.text = $"{selDef.memoryId} · {selDef.CategoryDisplayName} · {scope}";
                }
                else detailCategoryText.text = "";
            }

            if (detailBodyText != null)
            {
                if (selDef == null) detailBodyText.text = "";
                else if (selUnlocked) detailBodyText.text = selDef.reflectionText;
                else detailBodyText.text = $"Gợi ý mở khóa:\n{selDef.lockedHint}";
            }
        }

        void RefreshFriendsTab(SaveSlotData slot)
        {
            if (catalog == null || npcCards == null) return;

            for (int i = 0; i < npcCards.Length; i++)
            {
                var card = npcCards[i];
                if (card == null) continue;
                var def = catalog.FindNpc(card.npcId);
                if (def == null) continue;

                int level = slot != null ? slot.GetRelationshipLevel(def.npcId) : 0;

                if (card.portraitImage != null)
                {
                    card.portraitImage.sprite = def.portrait;
                    card.portraitImage.gameObject.SetActive(def.portrait != null);
                }
                if (card.nameText != null) card.nameText.text = def.displayName;
                if (card.roleText != null) card.roleText.text = def.roleTitle;
                if (card.relationBadgeText != null)
                {
                    card.relationBadgeText.text = $"Mức thân: {def.GetLevelLabel(level)} ({level}/2)";
                    card.relationBadgeText.color = level >= 2 ? UiTheme.ForestDeep : (level == 1 ? UiTheme.NavyKhtn : UiTheme.InkSecondary);
                }
                if (card.descriptionText != null)
                    card.descriptionText.text = def.GetLevelDescription(level);
            }
        }
    }
}
