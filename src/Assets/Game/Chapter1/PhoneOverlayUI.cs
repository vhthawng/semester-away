using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Journal;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Transport;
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
        public enum PhoneScreen { Home = -1, Messages = 0, Schedule = 1, Jobs = 2, XanhSm = 3 }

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
        [SerializeField] GameObject xanhSmScreen;

        [Header("Home app icons")]
        [SerializeField] Button appMessagesButton;
        [SerializeField] Button appJobsButton;
        [SerializeField] Button appScheduleButton;
        [SerializeField] Button appXanhSmButton;
        [SerializeField] GameObject messagesAppBadge;
        [SerializeField] GameObject xanhSmAppBadge;

        [Header("App content")]
        [SerializeField] Image momPortraitImage;
        [SerializeField] TextMeshProUGUI messageThreadText;
        [SerializeField] TextMeshProUGUI scheduleBodyText;
        [SerializeField] PhoneJobsAppUI jobsApp;
        [SerializeField] PhoneXanhSmAppUI xanhSmApp;

        PhoneScreen currentScreen = PhoneScreen.Home;
        bool hasUnreadMessage = true;
        bool hasXanhSmBadge;
        InputContext? contextBeforeOpen;
        LayeredCharacterVisual activePhoneVisual;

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
        public PhoneXanhSmAppUI XanhSmApp => xanhSmApp;
        public Button PhoneHudButton => phoneHudButton;

        public event Action OnPhoneStateChanged;
        public event Action OnPhoneOpened;

        public void WireXanhSmApp(GameObject screen, Button appBtn, GameObject badge, PhoneXanhSmAppUI appUi)
        {
            xanhSmScreen = screen;
            appXanhSmButton = appBtn;
            xanhSmAppBadge = badge;
            xanhSmApp = appUi;
            if (xanhSmAppBadge != null) xanhSmAppBadge.SetActive(false);
        }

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
            if (appXanhSmButton != null) appXanhSmButton.onClick.AddListener(() => OpenApp(PhoneScreen.XanhSm));
            if (homeIndicatorButton != null) homeIndicatorButton.onClick.AddListener(GoHome);
            if (backButtons != null)
                foreach (var b in backButtons)
                    if (b != null) b.onClick.AddListener(Back);
            if (jobsApp != null) jobsApp.OnGuidanceStarted += Close;
            if (xanhSmApp != null) xanhSmApp.OnClosePhoneRequested += Close;
            UiModal.CloseOnBackdrop(phoneModalRoot, Close);
            if (phoneModalRoot != null) phoneModalRoot.SetActive(false);
        }

        void OnDestroy()
        {
            ReleasePhonePose();
            if (jobsApp != null) jobsApp.OnGuidanceStarted -= Close;
            if (xanhSmApp != null) xanhSmApp.OnClosePhoneRequested -= Close;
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

        public void OpenXanhSmApp() => OpenApp(PhoneScreen.XanhSm);

        public void SetXanhSmBadge(bool active)
        {
            if (hasXanhSmBadge == active && (xanhSmAppBadge == null || xanhSmAppBadge.activeSelf == active))
                return;
            hasXanhSmBadge = active;
            if (xanhSmAppBadge != null) xanhSmAppBadge.SetActive(active);
            if (redNotificationDot != null) redNotificationDot.SetActive(hasUnreadMessage || hasXanhSmBadge);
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
            ReleasePhonePose();
            InputContext restore = contextBeforeOpen ?? InputContext.Exploration;
            contextBeforeOpen = null;
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(restore);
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
            3 => PhoneScreen.XanhSm,
            -1 => PhoneScreen.Home,
            _ => PhoneScreen.Messages
        };

        void ShowModal()
        {
            if (!contextBeforeOpen.HasValue)
                contextBeforeOpen = InputContextManager.Current;
            UiModal.BringToFront(phoneModalRoot);
            if (phoneModalRoot != null) phoneModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
            EngagePhonePose();
            RefreshClock();
            OnPhoneOpened?.Invoke();
        }

        void EngagePhonePose()
        {
            var explorer = FindAnyObjectByType<PlayerExplorer>();
            if (explorer != null && explorer.Visual != null && explorer.Visual.IsMasterSheetActive
                && !explorer.Visual.IsRidingMotorbike
                && explorer.Visual.ActiveAction == CharacterActionState.Locomotion)
            {
                activePhoneVisual = explorer.Visual;
                activePhoneVisual.PlayAction(CharacterActionState.PhoneUse, overrideFacing: 0, overrideFlipX: false, loop: true);
            }
        }

        void ReleasePhonePose()
        {
            if (activePhoneVisual != null)
            {
                if (activePhoneVisual.ActiveAction == CharacterActionState.PhoneUse)
                    activePhoneVisual.ClearAction();
                activePhoneVisual = null;
            }
        }

        void ShowScreen(PhoneScreen screen)
        {
            currentScreen = screen;
            if (homeScreen != null) homeScreen.SetActive(screen == PhoneScreen.Home);
            if (messagesScreen != null) messagesScreen.SetActive(screen == PhoneScreen.Messages);
            if (scheduleScreen != null) scheduleScreen.SetActive(screen == PhoneScreen.Schedule);
            if (jobsScreen != null) jobsScreen.SetActive(screen == PhoneScreen.Jobs);
            if (xanhSmScreen != null) xanhSmScreen.SetActive(screen == PhoneScreen.XanhSm);
            if (screen == PhoneScreen.Jobs && jobsApp != null) jobsApp.ShowList();
            if (screen == PhoneScreen.XanhSm && xanhSmApp != null) xanhSmApp.RefreshView();
            ApplyScreenSideEffects();
            RefreshContent();
        }

        void SetUnreadVisuals(bool unread)
        {
            if (redNotificationDot != null) redNotificationDot.SetActive(unread || hasXanhSmBadge);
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
                if (slot != null && slot.IsFinalExamUnlocked)
                {
                    int currentDay = DayCycleManager.Instance != null
                        ? DayCycleManager.Instance.DayIndex
                        : Mathf.Max(1, slot.dayIndex);
                    bool studied = slot.examStudiedAtDorm;
                    int stage = slot.examStageCompleted;
                    bool hasTurnToday = slot.lastExamAttemptDay != currentDay;

                    var sb = new System.Text.StringBuilder();
                    sb.AppendLine("<b>LỊCH THI KẾT THÚC HỌC PHẦN (300/300 KIẾN THỨC)</b>");
                    sb.AppendLine($"Sinh viên: <b>{name}</b> · Ngày {currentDay}");
                    sb.AppendLine("<color=#9CA3AF><i>(Các môn trong Lịch học đã hoàn tất và đóng lại)</i></color>");
                    sb.AppendLine();

                    string studyTag = studied
                        ? "<color=#B9F5A0>[ĐÃ ÔN BÀI ✓]</color>"
                        : "<color=#FF9E9E>[CHƯA ÔN BÀI — BẮT BUỘC]</color>";
                    sb.AppendLine($"• <b>Chuẩn bị tại Phòng trọ:</b> {studyTag}");
                    if (stage < 2)
                        sb.AppendLine($"• <b>Tài liệu Tiệm Photo (chỉ dùng cho Môn 1 &amp; 2):</b> <color=#FDE68A>{slot.examDocCount} bản</color>");
                    else
                        sb.AppendLine("• <b>Tài liệu Tiệm Photo:</b> <color=#9CA3AF>Không áp dụng cho Môn Thể chất</color>");

                    string turnTag = hasTurnToday
                        ? "<color=#B9F5A0>Còn 1/1 lượt thi hôm nay</color>"
                        : "<color=#FFC27A>Đã dùng lượt hôm nay — ngủ qua ngày mới để thi tiếp</color>";
                    sb.AppendLine($"• <b>Lượt thi trong ngày:</b> {turnTag}");
                    sb.AppendLine();

                    sb.AppendLine("<b>DANH SÁCH MÔN THI (THEO THỨ TỰ):</b>");
                    sb.AppendLine($"1. <b>Lý thuyết (Canh Giám Thị &amp; Dùng AI)</b> · Tòa B · Có đếm ngược {(stage >= 1 ? "<color=#B9F5A0>[ĐÃ QUA ✓]</color>" : "<color=#FFC27A>[CHƯA THI]</color>")}");
                    sb.AppendLine($"2. <b>Tự luận (Truyền Phao &amp; Cái Ho Chiến Thuật)</b> · Tòa B · Có đếm ngược {(stage >= 2 ? "<color=#B9F5A0>[ĐÃ QUA ✓]</color>" : (stage == 1 ? "<color=#FFC27A>[TIẾP THEO]</color>" : "<color=#9CA3AF>[KHÓA]</color>"))}");
                    sb.AppendLine($"3. <b>Thể chất (Đạt max điểm 1 môn)</b> · Nhà Thể Dục · Không đếm ngược {(stage >= 3 ? "<color=#B9F5A0>[ĐÃ QUA ✓]</color>" : (stage == 2 ? "<color=#FFC27A>[TIẾP THEO]</color>" : "<color=#9CA3AF>[KHÓA]</color>"))}");
                    sb.AppendLine();

                    if (!studied)
                        sb.AppendLine("<color=#FDE68A><b>Hướng dẫn:</b> Về <b>Phòng trọ P.204</b> bấm vào Bàn học để <b>Thức đêm Ôn thi</b> trước khi vào phòng thi (vẫn có thể tự do làm nhiệm vụ khác).</color>");
                    else if (stage < 2)
                        sb.AppendLine("<color=#FDE68A><b>Hướng dẫn:</b> Đến <b>Tòa B (B204)</b> để thi Môn " + (stage + 1) + ", hoặc ghé <b>Tiệm Photo</b> bắn bóng kiếm tài liệu hỗ trợ!</color>");
                    else if (stage == 2)
                        sb.AppendLine("<color=#FDE68A><b>Hướng dẫn:</b> Ra <b>Nhà Thể Dục KHTN</b>, đạt điểm tối đa 1 môn bất kỳ (Penalty / Bóng rổ / Aerobic) để hoàn thành kỳ thi!</color>");
                    else if (!slot.examPackingCompleted)
                        sb.AppendLine("<color=#B9F5A0><b>Hoàn thành kỳ thi!</b> Về <b>Phòng trọ P.204</b> đi lấy đồ bỏ vào <b>Vali</b> chuẩn bị về quê đoàn tụ!</color>");
                    else
                        sb.AppendLine("<color=#B9F5A0><b>Hoàn tất Học kỳ 1!</b> Bạn đã sẵn sàng ra Bến xe về quê đoàn tụ cùng gia đình!</color>");

                    scheduleBodyText.text = sb.ToString();
                }
                else if (slot != null && slot.registeredCourseIds != null && slot.registeredCourseIds.Count > 0)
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
                            ? $"<color=#FFC27A>Chưa học · Đến {todaySpec.buildingName}, vào phòng {todayRoom}</color>"
                            : "<color=#B9F5A0>Đã hoàn thành buổi học hôm nay</color>";
                        sb.AppendLine($"<b>• HÔM NAY (Môn {todayIdx + 1}/{count}):</b> <color=#A9D2FF><b>{todaySpec.courseCode} — {todaySpec.courseName}</b></color>");
                        sb.AppendLine($"• <b>Phòng học:</b> <color=#A9D2FF><b>{todayRoom} — {todaySpec.buildingName}</b></color>");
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
                            ? (studiedToday ? "<color=#B9F5A0>[HÔM NAY ✓]</color>" : "<color=#FFC27A>[HÔM NAY]</color>")
                            : (studiedToday ? "<color=#B9F5A0>[Đã học]</color>" : "<color=#C9D3E0>[Theo lịch]</color>");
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
                        "• <b>Phòng học:</b> <color=#A9D2FF><b>B204 — Tầng 2, Tòa B</b></color>\n" +
                        "• <b>Cách đi:</b> Từ Cổng đi thẳng tới ngã tư, rẽ trái dọc dãy Giảng đường A–E tới <b>Tòa B</b> (ngay sau biểu tượng We Love HCMUS), leo cầu thang lên <b>Tầng 2</b>.";
                }
            }
        }
    }
}
