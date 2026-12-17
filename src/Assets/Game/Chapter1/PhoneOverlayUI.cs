using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Journal;
using HocKyDauTien.Game.Quests;
using TMPro;
using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Student smartphone: HUD icon (bottom-right, red unread dot) and a portrait phone overlay with
    /// a status bar (in-game clock), a home screen (big clock, Ngày &amp; Ca, app icons) and three apps:
    /// Tin nhắn (FAM-01), Việc làm thêm (12 repeatable quests) and Lịch học (B204).
    /// "‹" goes back (app → home, home → close); Esc / P close the phone.
    /// Legacy tab API is kept: Open(0) = Tin nhắn, Open(1) = Lịch học, Open(2) = Việc làm thêm.
    /// </summary>
    public sealed class PhoneOverlayUI : MonoBehaviour
    {
        public enum PhoneScreen { Home = -1, Messages = 0, Schedule = 1, Jobs = 2 }

        [SerializeField] MemoryCatalog catalog;
        [SerializeField] Button phoneHudButton;
        [SerializeField] GameObject redNotificationDot;
        [SerializeField] GameObject phoneModalRoot;

        [Header("Chrome")]
        [SerializeField] TextMeshProUGUI statusClockText;
        [SerializeField] TextMeshProUGUI homeClockText;
        [SerializeField] TextMeshProUGUI homeDateText;
        [SerializeField] Button homeIndicatorButton;
        [SerializeField] Button[] backButtons;

        [Header("Screens")]
        [SerializeField] GameObject homeScreen;
        [SerializeField] GameObject messagesScreen;
        [SerializeField] GameObject scheduleScreen;
        [SerializeField] GameObject jobsScreen;

        [Header("Home app icons")]
        [SerializeField] Button appMessagesButton;
        [SerializeField] Button appJobsButton;
        [SerializeField] Button appScheduleButton;
        [SerializeField] GameObject messagesAppBadge;

        [Header("App content")]
        [SerializeField] Image momPortraitImage;
        [SerializeField] TextMeshProUGUI messageThreadText;
        [SerializeField] TextMeshProUGUI scheduleBodyText;
        [SerializeField] PhoneJobsAppUI jobsApp;

        PhoneScreen currentScreen = PhoneScreen.Home;
        bool hasUnreadMessage = true;

        public bool IsOpen => phoneModalRoot != null && phoneModalRoot.activeSelf;
        public bool HasUnreadNotification => hasUnreadMessage && redNotificationDot != null && redNotificationDot.activeSelf;
        public PhoneScreen CurrentScreen => currentScreen;
        /// <summary>Legacy tab index: 0 = Tin nhắn, 1 = Lịch học, 2 = Việc làm thêm, -1 = màn hình chính.</summary>
        public int ActiveTab => (int)currentScreen;
        public string MessageThreadText => messageThreadText != null ? messageThreadText.text : "";
        public string StatusClockText => statusClockText != null ? statusClockText.text : "";
        public string HomeClockText => homeClockText != null ? homeClockText.text : "";
        public string HomeDateText => homeDateText != null ? homeDateText.text : "";
        public string ScheduleText => scheduleBodyText != null ? scheduleBodyText.text : "";
        public PhoneJobsAppUI JobsApp => jobsApp;
        public Button PhoneHudButton => phoneHudButton;

        public event Action OnPhoneStateChanged;

        public void WireReferences(
            MemoryCatalog memCatalog, Button hudBtn, GameObject redDot, GameObject modalRoot,
            TextMeshProUGUI statusClock, TextMeshProUGUI homeClock, TextMeshProUGUI homeDate,
            Button homeIndicator, Button[] backBtns,
            GameObject home, GameObject messages, GameObject schedule, GameObject jobs,
            Button appMessages, Button appJobs, Button appSchedule, GameObject msgBadge,
            Image momImg, TextMeshProUGUI msgThread, TextMeshProUGUI schBody, PhoneJobsAppUI jobsUi)
        {
            catalog = memCatalog;
            phoneHudButton = hudBtn;
            redNotificationDot = redDot;
            phoneModalRoot = modalRoot;
            statusClockText = statusClock;
            homeClockText = homeClock;
            homeDateText = homeDate;
            homeIndicatorButton = homeIndicator;
            backButtons = backBtns;
            homeScreen = home;
            messagesScreen = messages;
            scheduleScreen = schedule;
            jobsScreen = jobs;
            appMessagesButton = appMessages;
            appJobsButton = appJobs;
            appScheduleButton = appSchedule;
            messagesAppBadge = msgBadge;
            momPortraitImage = momImg;
            messageThreadText = msgThread;
            scheduleBodyText = schBody;
            jobsApp = jobsUi;
        }

        void Awake()
        {
            if (phoneHudButton != null) phoneHudButton.onClick.AddListener(Toggle);
            if (appMessagesButton != null) appMessagesButton.onClick.AddListener(() => OpenApp(PhoneScreen.Messages));
            if (appJobsButton != null) appJobsButton.onClick.AddListener(() => OpenApp(PhoneScreen.Jobs));
            if (appScheduleButton != null) appScheduleButton.onClick.AddListener(() => OpenApp(PhoneScreen.Schedule));
            if (homeIndicatorButton != null) homeIndicatorButton.onClick.AddListener(GoHome);
            if (backButtons != null)
                foreach (var b in backButtons)
                    if (b != null) b.onClick.AddListener(Back);
            if (jobsApp != null) jobsApp.OnGuidanceStarted += Close;
            UiModal.CloseOnBackdrop(phoneModalRoot, Close);
            if (phoneModalRoot != null) phoneModalRoot.SetActive(false);
        }

        void OnDestroy()
        {
            if (jobsApp != null) jobsApp.OnGuidanceStarted -= Close;
        }

        void Start()
        {
            RefreshUnreadBadgeFromSlot();
        }

        void Update()
        {
            if (IsOpen) RefreshClock();

            if (Time.frameCount == InputContextManager.LastChangedFrame) return;

            if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            if (Input.GetKeyDown(KeyCode.P))
            {
                if (IsOpen) Close();
                else if (InputContextManager.Current == InputContext.Exploration) OpenHome();
            }
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else if (InputContextManager.Current == InputContext.Exploration) OpenHome();
        }

        /// <summary>Opens the phone on the home screen.</summary>
        public void OpenHome()
        {
            ShowModal();
            ShowScreen(PhoneScreen.Home);
        }

        /// <summary>Legacy entry point: opens the phone directly in an app (0 Tin nhắn, 1 Lịch học, 2 Việc làm thêm).</summary>
        public void Open(int tabIndex = 0)
        {
            ShowModal();
            ShowScreen(TabToScreen(tabIndex));
        }

        public void OpenApp(PhoneScreen app)
        {
            if (!IsOpen) ShowModal();
            ShowScreen(app);
        }

        /// <summary>Legacy tab switch, now an app switch.</summary>
        public void SwitchTab(int tabIndex) => OpenApp(TabToScreen(tabIndex));

        /// <summary>"‹": job detail → job list → home → close.</summary>
        public void Back()
        {
            if (!IsOpen) return;
            if (currentScreen == PhoneScreen.Jobs && jobsApp != null && jobsApp.Back()) return;
            if (currentScreen != PhoneScreen.Home) ShowScreen(PhoneScreen.Home);
            else Close();
        }

        public void GoHome()
        {
            if (IsOpen) ShowScreen(PhoneScreen.Home);
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (phoneModalRoot != null) phoneModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        public void NotifyNewMomMessage(bool autoOpenPhone = false)
        {
            hasUnreadMessage = true;
            SetUnreadVisuals(true);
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
            SetUnreadVisuals(hasUnreadMessage);
        }

        static PhoneScreen TabToScreen(int tabIndex) => tabIndex switch
        {
            1 => PhoneScreen.Schedule,
            2 => PhoneScreen.Jobs,
            -1 => PhoneScreen.Home,
            _ => PhoneScreen.Messages
        };

        void ShowModal()
        {
            UiModal.BringToFront(phoneModalRoot);
            if (phoneModalRoot != null) phoneModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
            RefreshClock();
        }

        void ShowScreen(PhoneScreen screen)
        {
            currentScreen = screen;
            if (homeScreen != null) homeScreen.SetActive(screen == PhoneScreen.Home);
            if (messagesScreen != null) messagesScreen.SetActive(screen == PhoneScreen.Messages);
            if (scheduleScreen != null) scheduleScreen.SetActive(screen == PhoneScreen.Schedule);
            if (jobsScreen != null) jobsScreen.SetActive(screen == PhoneScreen.Jobs);
            if (screen == PhoneScreen.Jobs && jobsApp != null) jobsApp.ShowList();
            ApplyScreenSideEffects();
            RefreshContent();
        }

        void SetUnreadVisuals(bool unread)
        {
            if (redNotificationDot != null) redNotificationDot.SetActive(unread);
            if (messagesAppBadge != null) messagesAppBadge.SetActive(unread);
        }

        void RefreshClock()
        {
            var cycle = DayCycleManager.Instance;
            string clock = cycle != null ? cycle.FormattedClock : "06:00";
            string date = cycle != null
                ? $"Ngày {cycle.DayIndex} · {GameIds.DayShiftDisplayName(cycle.CurrentShift)}"
                : "Ngày 1 · Ca Sáng";
            if (statusClockText != null && statusClockText.text != clock) statusClockText.text = clock;
            if (homeClockText != null && homeClockText.text != clock) homeClockText.text = clock;
            if (homeDateText != null && homeDateText.text != date) homeDateText.text = date;
        }

        void ApplyScreenSideEffects()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;
            bool dirty = false;

            if (currentScreen == PhoneScreen.Messages)
            {
                hasUnreadMessage = false;
                SetUnreadVisuals(false);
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
            else if (currentScreen == PhoneScreen.Schedule)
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
                messageThreadText.text = day1Sent
                    ? "<b>[Tối nay · 19:20] Mẹ (FAM-01):</b>\n" +
                      "\"Con tới xóm trọ chưa? Nhớ cất thùng đồ ăn quê vô tủ lạnh cho khỏi hư, rồi soạn balo đi học ngày mai nghe. Mẹ ở nhà vẫn khỏe, đừng lo!\""
                    : "<b>[Sáng nay · 07:15] Mẹ (FAM-01):</b>\n" +
                      "\"Đến trường rồi thì báo mẹ nhé. Ngày đầu nhập học nhớ ăn sáng đầy đủ, tìm đúng phòng học rồi làm quen thêm bạn mới nha con!\"";
            }

            if (scheduleBodyText != null)
            {
                if (slot != null && slot.registeredCourseIds != null && slot.registeredCourseIds.Count > 0)
                {
                    int currentDay = DayCycleManager.Instance != null
                        ? DayCycleManager.Instance.DayIndex
                        : Mathf.Max(1, slot.dayIndex);
                    int count = slot.registeredCourseIds.Count;
                    int todayIdx = CourseCatalog.GetTodayScheduledCourseIndex(slot, currentDay);
                    CourseSpec todaySpec = CourseCatalog.GetTodayScheduledCourse(slot, currentDay);
                    string todayRoom = CourseCatalog.GetRoomCode(todaySpec);
                    bool canStudyToday = todaySpec != null && slot.CanStudyCourse(todaySpec.courseId, currentDay);

                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine("<b>CỔNG THÔNG TIN SINH VIÊN KHTN CƠ SỞ 2</b>");
                    sb.AppendLine($"Sinh viên: <b>{name}</b> · Ngày {currentDay}");
                    sb.AppendLine();

                    if (todaySpec != null)
                    {
                        string statusStr = canStudyToday
                            ? $"<color=#9E5216>Chưa học · Đến {todaySpec.buildingName}, vào phòng {todayRoom}</color>"
                            : "<color=#256B38>Đã hoàn thành buổi học hôm nay</color>";
                        sb.AppendLine($"<b>• HÔM NAY (Môn {todayIdx + 1}/{count}):</b> <color=#1C3B69><b>{todaySpec.courseCode} — {todaySpec.courseName}</b></color>");
                        sb.AppendLine($"• <b>Phòng học:</b> <color=#1C3B69><b>{todayRoom} — {todaySpec.buildingName}</b></color>");
                        sb.AppendLine($"• <b>Trạng thái:</b> {statusStr}");
                        sb.AppendLine();
                    }

                    sb.AppendLine($"<b>LỊCH HỌC {count} MÔN ĐÃ ĐĂNG KÝ:</b>");
                    for (int i = 0; i < count; i++)
                    {
                        CourseSpec c = CourseCatalog.FindById(slot.registeredCourseIds[i]);
                        if (c == null) continue;
                        string r = CourseCatalog.GetRoomCode(c);
                        bool isToday = i == todayIdx;
                        bool studiedToday = !slot.CanStudyCourse(c.courseId, currentDay);
                        string tag = isToday
                            ? (studiedToday ? "<color=#256B38>[HÔM NAY ✓]</color>" : "<color=#B35A14>[HÔM NAY]</color>")
                            : (studiedToday ? "<color=#256B38>[Đã học]</color>" : "<color=#5A6878>[Theo lịch]</color>");
                        sb.AppendLine($"{i + 1}. <b>{c.courseName}</b> · {c.buildingName} (<b>{r}</b>) {tag}");
                    }

                    scheduleBodyText.text = sb.ToString();
                }
                else
                {
                    scheduleBodyText.text =
                        "<b>CỔNG THÔNG TIN SINH VIÊN KHTN CƠ SỞ 2</b>\n" +
                        $"Sinh viên: <b>{name}</b>\n\n" +
                        "• <b>Môn học:</b> Giải tích 1A (Tiết đầu buổi sáng)\n" +
                        "• <b>Phòng học:</b> <color=#1C3B69><b>B204 — Tầng 2, Tòa B</b></color>\n" +
                        "• <b>Cách đi:</b> Từ Cổng đi thẳng tới ngã tư, rẽ trái dọc dãy Giảng đường A–E tới <b>Tòa B</b> (ngay sau biểu tượng We Love HCMUS), leo cầu thang lên <b>Tầng 2</b>.";
                }
            }
        }
    }
}
