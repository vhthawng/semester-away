using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Journal;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Student Smartphone HUD icon (bottom-right with red unread badge) and overlay modal.
    /// Tab 0: Tin nhắn từ Mẹ (FAM-01). Tab 1: Lịch học KHTN (records KNOWS_ROOM_B204 when checked).
    /// </summary>
    public sealed class PhoneOverlayUI : MonoBehaviour
    {
        [SerializeField] MemoryCatalog catalog;
        [SerializeField] Button phoneHudButton;
        [SerializeField] GameObject redNotificationDot;
        [SerializeField] GameObject phoneModalRoot;

        [SerializeField] Button tabMessagesButton;
        [SerializeField] Image tabMessagesBg;
        [SerializeField] Button tabScheduleButton;
        [SerializeField] Image tabScheduleBg;
        [SerializeField] Button closeButton;

        [SerializeField] GameObject messagesPanel;
        [SerializeField] Image momPortraitImage;
        [SerializeField] TextMeshProUGUI messageThreadText;

        [SerializeField] GameObject schedulePanel;
        [SerializeField] TextMeshProUGUI scheduleBodyText;

        [SerializeField] Sprite tabNormalSprite;
        [SerializeField] Sprite tabSelectedSprite;

        int activeTab; // 0 = Messages, 1 = Schedule
        bool hasUnreadMessage = true;

        public bool IsOpen => phoneModalRoot != null && phoneModalRoot.activeSelf;
        public bool HasUnreadNotification => hasUnreadMessage && redNotificationDot != null && redNotificationDot.activeSelf;
        public int ActiveTab => activeTab;
        public string MessageThreadText => messageThreadText != null ? messageThreadText.text : "";

        public event Action OnPhoneStateChanged;

        public void WireReferences(
            MemoryCatalog memCatalog, Button hudBtn, GameObject redDot, GameObject modalRoot,
            Button tabMsgBtn, Image tabMsgBg, Button tabSchBtn, Image tabSchBg, Button clsBtn,
            GameObject msgPanel, Image momImg, TextMeshProUGUI msgThread,
            GameObject schPanel, TextMeshProUGUI schBody,
            Sprite tabNorm, Sprite tabSel)
        {
            catalog = memCatalog;
            phoneHudButton = hudBtn;
            redNotificationDot = redDot;
            phoneModalRoot = modalRoot;
            tabMessagesButton = tabMsgBtn;
            tabMessagesBg = tabMsgBg;
            tabScheduleButton = tabSchBtn;
            tabScheduleBg = tabSchBg;
            closeButton = clsBtn;
            messagesPanel = msgPanel;
            momPortraitImage = momImg;
            messageThreadText = msgThread;
            schedulePanel = schPanel;
            scheduleBodyText = schBody;
            tabNormalSprite = tabNorm;
            tabSelectedSprite = tabSel;
        }

        void Awake()
        {
            if (phoneHudButton != null) phoneHudButton.onClick.AddListener(() => Toggle());
            if (tabMessagesButton != null) tabMessagesButton.onClick.AddListener(() => SwitchTab(0));
            if (tabScheduleButton != null) tabScheduleButton.onClick.AddListener(() => SwitchTab(1));
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (phoneModalRoot != null) phoneModalRoot.SetActive(false);
        }

        void Start()
        {
            RefreshUnreadBadgeFromSlot();
        }

        void Update()
        {
            if (Time.frameCount == InputContextManager.LastChangedFrame) return;

            if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            if (Input.GetKeyDown(KeyCode.P))
            {
                if (IsOpen) Close();
                else if (InputContextManager.Current == InputContext.Exploration) Open(0);
            }
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else if (InputContextManager.Current == InputContext.Exploration) Open(0);
        }

        public void Open(int tabIndex = 0)
        {
            activeTab = Mathf.Clamp(tabIndex, 0, 1);
            if (phoneModalRoot != null) phoneModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
            ApplyTabSideEffects();
            RefreshContent();
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (phoneModalRoot != null) phoneModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        public void SwitchTab(int tabIndex)
        {
            activeTab = Mathf.Clamp(tabIndex, 0, 1);
            ApplyTabSideEffects();
            RefreshContent();
        }

        public void NotifyNewMomMessage(bool autoOpenPhone = false)
        {
            hasUnreadMessage = true;
            if (redNotificationDot != null) redNotificationDot.SetActive(true);
            if (autoOpenPhone) Open(0);
            else RefreshContent();
        }

        public void RefreshUnreadBadgeFromSlot()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool ch1Unread = slot != null && !slot.storyFlags.Contains(GameIds.FLAG_CH1_INTRO_SEEN);
            bool day1Unread = slot != null
                && slot.storyFlags.Contains(GameIds.STORY_PHONE_DAY1)
                && !slot.storyFlags.Contains(GameIds.STORY_PHONE_DAY1_READ);
            hasUnreadMessage = ch1Unread || day1Unread;
            if (redNotificationDot != null) redNotificationDot.SetActive(hasUnreadMessage);
        }

        void ApplyTabSideEffects()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;
            bool dirty = false;

            if (activeTab == 0)
            {
                hasUnreadMessage = false;
                if (redNotificationDot != null) redNotificationDot.SetActive(false);
                if (!slot.storyFlags.Contains(GameIds.FLAG_CH1_INTRO_SEEN))
                {
                    slot.storyFlags.Add(GameIds.FLAG_CH1_INTRO_SEEN);
                    dirty = true;
                }
                if (slot.storyFlags.Contains(GameIds.STORY_PHONE_DAY1) &&
                    !slot.storyFlags.Contains(GameIds.STORY_PHONE_DAY1_READ))
                {
                    slot.storyFlags.Add(GameIds.STORY_PHONE_DAY1_READ);
                    dirty = true;
                }
            }
            else if (activeTab == 1)
            {
                if (!slot.storyFlags.Contains(GameIds.FLAG_KNOWS_ROOM_B204))
                {
                    slot.storyFlags.Add(GameIds.FLAG_KNOWS_ROOM_B204);
                    dirty = true;
                }
            }

            if (dirty)
            {
                GameSession.Instance.SaveCurrentSlot();
                OnPhoneStateChanged?.Invoke();
            }
        }

        void RefreshContent()
        {
            if (messagesPanel != null) messagesPanel.SetActive(activeTab == 0);
            if (schedulePanel != null) schedulePanel.SetActive(activeTab == 1);
            if (tabMessagesBg != null) tabMessagesBg.sprite = activeTab == 0 ? tabSelectedSprite : tabNormalSprite;
            if (tabScheduleBg != null) tabScheduleBg.sprite = activeTab == 1 ? tabSelectedSprite : tabNormalSprite;

            if (momPortraitImage != null && catalog != null && catalog.momPortrait != null)
                momPortraitImage.sprite = catalog.momPortrait;

            var slot = GameSession.Instance.CurrentSlot;
            string name = slot != null && !string.IsNullOrWhiteSpace(slot.profile.playerName)
                ? slot.profile.playerName
                : "Tân sinh viên";
            bool day1Sent = slot != null && slot.storyFlags.Contains(GameIds.STORY_PHONE_DAY1);

            if (messageThreadText != null)
            {
                // When the dorm Day-1 message is active, it replaces the legacy morning SMS so the
                // thread does not show two conflicting "day 1" morning/evening messages back to back.
                string thread = day1Sent
                    ? "<b>[Tối nay · 19:20] Mẹ (FAM-01):</b>\n" +
                      "\"Con tới xóm trọ chưa? Nhớ cất thùng đồ ăn quê vô tủ lạnh cho khỏi hư, rồi soạn balo đi học ngày mai nghe. Mẹ ở nhà vẫn khỏe, đừng lo!\""
                    : "<b>[Sáng nay · 07:15] Mẹ (FAM-01):</b>\n" +
                      "\"Đến trường rồi thì báo mẹ nhé. Ngày đầu nhập học nhớ ăn sáng đầy đủ, tìm đúng phòng học rồi làm quen thêm bạn mới nha con!\"";

                messageThreadText.text = thread;
            }

            if (scheduleBodyText != null)
            {
                scheduleBodyText.text =
                    $"<b>CỔNG THÔNG TIN SINH VIÊN KHTN CƠ SỞ 2</b>\n" +
                    $"Sinh viên: <b>{name}</b>\n\n" +
                    "• <b>Môn học:</b> Giải tích 1A (Tiết đầu buổi sáng)\n" +
                    "• <b>Phòng học:</b> <color=#1C3B69><b>B204 — Tầng 2, Tòa B</b></color>\n" +
                    "• <b>Cách đi:</b> Từ Cổng đi thẳng tới ngã tư, rẽ trái dọc dãy Giảng đường A–E tới <b>Tòa B</b> (ngay sau biểu tượng We Love HCMUS), leo cầu thang lên <b>Tầng 2</b>.";
            }
        }
    }
}
