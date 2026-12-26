using System;
using System.Collections.Generic;
using System.Text;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-04: Bàn Săn Tín Chỉ (1120x700 Full-Bleed — Papers, Please style 3-zone desk + 100% authentic HCMUS Portal).
    /// - Left prop: Handwritten Sticky Plan Note (rq04-desk-note) with 5 random target courses (Priority + Backup class/shift).
    /// - Center laptop: Authentic 1-column HCMUS Portal UI with Login Timing Wave (429 lockout on overload), Search Code input,
    ///   Dept Filter tabs (Tất cả/CSC/MTH/BAA/Khác), Batch Selection + Real Save Delay & Errors (40/40, Trùng lịch, 504 Timeout),
    ///   and "Vét Slot 39/40" comeback mechanic so the player always has a fair, exciting clutch recovery.
    /// - Right prop: Student Smartphone (rq04-desk-phone) with live class group chat alerts & interactive Wi-Fi <-> 4G Hotspot toggle.
    /// Completing saves 5 registered courses into SaveSlotData (unlocking RQ-03 with 60-day cooldown).
    /// </summary>
    public sealed class RQ04_CourseRegistrationMinigame : MinigameBase
    {
        const string PreFilledUsername = "24120001";
        const string PreFilledPasswordMask = "••••••••••";
        const int RequiredTargets = 5;
        const int MaxCapacity = 40;
        const float KeyFlashDuration = 0.14f;
        const float StageWidth = 1120f;
        const float StageHeight = 700f;

        static readonly string[] AllShifts =
        {
            "T2 Sáng", "T2 Chiều",
            "T3 Sáng", "T3 Chiều",
            "T4 Sáng", "T4 Chiều",
            "T5 Sáng", "T5 Chiều",
            "T6 Sáng", "T6 Chiều"
        };

        enum Phase { Intro, LoginTiming, CourseSelection, Result }
        enum DeptFilter { All, CSC, MTH, BAA, Other }

        sealed class TargetPlanEntry
        {
            public CourseSpec spec;
            public string priorityClassCode;
            public string priorityShift;
            public string backupClassCode;
            public string backupShift;
            public bool vetTriggered;
            public float vetPendingTimer;
            public TextMeshProUGUI lineText;
        }

        sealed class CourseRowUi
        {
            public CourseSpec spec;
            public string classCode;
            public string shiftName;
            public bool isTarget;
            public bool isPriorityClass;

            public GameObject rowGo;
            public Image bgImg;
            public TextMeshProUGUI codeTxt;
            public TextMeshProUGUI nameTxt;
            public TextMeshProUGUI classShiftTxt;
            public TextMeshProUGUI seatsTxt;
            public Button selectBtn;
            public Image selectBtnImg;
            public TextMeshProUGUI selectBtnTxt;

            public float openSeatsFloat;
            public float drainRate;
            public bool pendingSelected;
            public bool registered;
            public float vetFlashTimer;
        }

        MinigameStageShell shell;

        // Keyboard highlight & visuals
        Image keyHighlightImg;
        RectTransform keyHighlightRt;
        float keyFlashTimer;

        // Desk Left Prop: Handwritten Plan Note
        Image deskNoteImg;
        readonly List<TargetPlanEntry> targetPlans = new List<TargetPlanEntry>(RequiredTargets);

        // Desk Right Prop: Smartphone Group Chat + Wi-Fi/4G Hotspot
        Image deskPhoneImg;
        TextMeshProUGUI phoneNetBadgeText;
        TextMeshProUGUI phoneDataText;
        Image phoneDataFillImg;
        Button phoneToggle4GBtn;
        Image phoneToggle4GBg;
        TextMeshProUGUI phoneToggle4GLabel;
        readonly TextMeshProUGUI[] phoneChatLines = new TextMeshProUGUI[3];
        readonly Image[] phoneChatBubbles = new Image[3];
        readonly List<string> chatHistory = new List<string>(8);

        // Phase 1 UI (HCMUS Portal — Canh nhịp Đăng nhập)
        GameObject loginPanel;
        TextMeshProUGUI loginStatusText;
        RectTransform timingGreenZoneRt;
        RectTransform timingCursorRt;
        Image lagBarFill;
        TextMeshProUGUI lagBarPercentText;
        Button loginSubmitButton;
        RectTransform loginSubmitBtnRt;
        float loginBtnBounceTimer;

        // Phase 2 UI (HCMUS Portal — Đăng Ký Học Phần)
        GameObject courseListPanel;
        TextMeshProUGUI portalProgressText;
        TextMeshProUGUI portalNetText;
        TextMeshProUGUI portalOnlineText;
        TextMeshProUGUI searchDisplayText;
        Image searchBoxBg;
        readonly Button[] deptTabBtns = new Button[5];
        readonly Image[] deptTabBgs = new Image[5];
        readonly TextMeshProUGUI[] deptTabLabels = new TextMeshProUGUI[5];

        TextMeshProUGUI footerFeedbackText;
        Button saveResultsBtn;
        Image saveResultsBtnImg;
        TextMeshProUGUI saveResultsBtnLabel;
        Button refreshF5Btn;
        ScrollRect coursesScrollRect;

        readonly List<CourseRowUi> courseRows = new List<CourseRowUi>(32);
        readonly Dictionary<string, TargetPlanEntry> planByCourseId = new Dictionary<string, TargetPlanEntry>();
        readonly List<string> registeredTargetOrder = new List<string>(RequiredTargets);
        readonly Dictionary<string, string> savedClassByCourseId = new Dictionary<string, string>();
        readonly Dictionary<string, string> savedShiftByCourseId = new Dictionary<string, string>();

        Phase phase;
        DeptFilter activeDept = DeptFilter.All;
        string searchQuery = "";
        float caretBlinkTimer;

        // Network & timing state
        bool using4G;
        float data4GPercent = 100f;
        bool wifiOutageActive;
        float wifiOutageTimer;
        float nextOutageCooldown = 14f;

        // Phase 1 state
        float timingPhase;
        float timingCursorNorm = 0.5f;
        float loginProgress;
        float loginLockoutTimer;
        int lastLoginSpamFrame = -1;

        // Phase 2 save & pacing state
        bool savingInProgress;
        float saveDelayTimer;
        bool hotAlertSent;
        float elapsedInSelection;
        float onlineJitterTimer;
        float feedbackResetTimer;
        int currentOnlineCount = 4912;
        int priorityRegisteredCount;
        int errorCount;

        MinigameResult pendingResult;

        // Verifier hooks (preserve 100% compatibility with MemberBB2Verifier & PersonAMvpVerifier)
        public int TotalCourseCount => CourseCatalog.AllCourses.Length;
        public int RequiredTargetCount => RequiredTargets;
        public bool IsInCourseListPhase => phase == Phase.CourseSelection;
        public bool HasVisiblePeople =>
            shell != null && shell.StageViewport != null
            && shell.StageViewport.gameObject.activeInHierarchy;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite laptopStageSp, Sprite f5KeySp, Sprite roundedSp,
            CharacterAppearanceCatalog catalog = null, Sprite shadowSp = null)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ04_CourseRegistration",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                laptopStageSp, new Vector2(StageWidth, StageHeight));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            if (shell.StageBackground != null)
            {
                shell.StageBackground.color = Color.white;
                shell.StageBackground.preserveAspect = false;
            }

            // 1. Left Desk Prop: Handwritten Sticky Plan Note
            BuildDeskNoteUi(stage, bodyFont, bodyBold, roundedSp);

            // 2. Right Desk Prop: Student Smartphone (Group Chat + Wi-Fi/4G Toggle)
            BuildDeskPhoneUi(stage, bodyFont, bodyBold, roundedSp);

            // 3. Center Laptop Viewport flush inside q1-library-stage.png screen bezel
            var screenGo = new GameObject("PortalLaptopScreen", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            screenGo.transform.SetParent(stage, false);
            var screenRt = screenGo.GetComponent<RectTransform>();
            screenRt.anchorMin = new Vector2(0.223f, 0.427f);
            screenRt.anchorMax = new Vector2(0.777f, 0.927f);
            screenRt.offsetMin = Vector2.zero;
            screenRt.offsetMax = Vector2.zero;
            screenGo.GetComponent<Image>().color = new Color(0.95f, 0.96f, 0.98f, 1f);

            BuildLoginPhaseUi(screenRt, bodyFont, bodyBold, roundedSp);
            BuildCourseSelectionUi(screenRt, bodyFont, bodyBold, roundedSp);

            // 4. Shared QWERTY Keyboard Labels + Keycap Flash Highlight
            keyHighlightImg = UiFactory.CreatePanel("ActiveKeyHighlight", stage, new Color(0.28f, 0.92f, 0.48f, 0f), null, false);
            keyHighlightRt = keyHighlightImg.rectTransform;
            keyHighlightRt.anchorMin = keyHighlightRt.anchorMax = new Vector2(0.5f, 0.5f);
            keyHighlightRt.anchoredPosition = RQ01_LibraryStudyMinigame.KeyGridToStagePos(4, 5, 11);
            keyHighlightRt.sizeDelta = new Vector2(228f, 21f);
            RQ01_LibraryStudyMinigame.BuildKeyboardKeyLabels(stage, bodyBold);

            // 5. Compact Esc Button top-right cleanly above Smartphone
            var escBtn = UiFactory.CreateCozyButton("BtnExitCourseReg", stage, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.1f, true);
            var escRt = escBtn.GetComponent<RectTransform>();
            escRt.anchorMin = new Vector2(0.915f, 0.922f);
            escRt.anchorMax = new Vector2(0.986f, 0.978f);
            escRt.offsetMin = Vector2.zero;
            escRt.offsetMax = Vector2.zero;
            escBtn.onClick.AddListener(CancelMinigame);
        }

        void BuildDeskNoteUi(RectTransform stage, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            Sprite noteSp = Resources.Load<Sprite>("Minigames/CourseReg/rq04-desk-note");
            deskNoteImg = UiFactory.CreatePanel("DeskNotePanel", stage,
                noteSp != null ? Color.white : new Color(0.99f, 0.96f, 0.78f, 1f),
                noteSp ?? roundedSp, false);
            deskNoteImg.preserveAspect = false;
            var rt = deskNoteImg.rectTransform;
            rt.anchorMin = new Vector2(0.008f, 0.372f);
            rt.anchorMax = new Vector2(0.214f, 0.935f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var title = UiFactory.CreateText("NoteHeader", deskNoteImg.transform, "KẾ HOẠCH ĐKHP",
                bodyBold, 12.5f, new Color(0.44f, 0.24f, 0.08f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0.08f, 0.745f);
            title.rectTransform.anchorMax = new Vector2(0.92f, 0.810f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            targetPlans.Clear();
            const float topY = 0.732f;
            const float stepY = 0.125f;
            for (int i = 0; i < RequiredTargets; i++)
            {
                float yMax = topY - i * stepY;
                float yMin = yMax - 0.118f;
                var lineTxt = UiFactory.CreateText($"TargetNoteLine_{i}", deskNoteImg.transform, "",
                    bodyBold, 10.2f, new Color(0.18f, 0.16f, 0.14f, 1f), TextAlignmentOptions.TopLeft);
                lineTxt.richText = true;
                lineTxt.lineSpacing = 2f;
                lineTxt.rectTransform.anchorMin = new Vector2(0.085f, yMin);
                lineTxt.rectTransform.anchorMax = new Vector2(0.92f, yMax);
                lineTxt.rectTransform.offsetMin = Vector2.zero;
                lineTxt.rectTransform.offsetMax = Vector2.zero;
                targetPlans.Add(new TargetPlanEntry { lineText = lineTxt });
            }
        }

        void BuildDeskPhoneUi(RectTransform stage, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            Sprite phoneSp = Resources.Load<Sprite>("Minigames/CourseReg/rq04-desk-phone");
            deskPhoneImg = UiFactory.CreatePanel("DeskPhonePanel", stage,
                phoneSp != null ? Color.white : new Color(0.14f, 0.16f, 0.22f, 1f),
                phoneSp ?? roundedSp, false);
            deskPhoneImg.preserveAspect = false;
            var rt = deskPhoneImg.rectTransform;
            rt.anchorMin = new Vector2(0.790f, 0.295f);
            rt.anchorMax = new Vector2(0.986f, 0.895f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var viewportGo = new GameObject("PhoneScreenViewport", typeof(RectTransform), typeof(RectMask2D));
            viewportGo.transform.SetParent(deskPhoneImg.transform, false);
            var vpRt = viewportGo.GetComponent<RectTransform>();
            vpRt.anchorMin = new Vector2(0.085f, 0.065f);
            vpRt.anchorMax = new Vector2(0.905f, 0.915f);
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            // Top status bar
            var bar = UiFactory.CreatePanel("PhoneTopBar", vpRt, new Color(0.12f, 0.16f, 0.24f, 1f), null, false);
            bar.rectTransform.anchorMin = new Vector2(0f, 0.885f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.offsetMin = Vector2.zero;
            bar.rectTransform.offsetMax = Vector2.zero;

            var groupTxt = UiFactory.CreateText("GroupTitle", bar.transform, "Nhóm KHTN-24",
                bodyBold, 10.5f, new Color(0.90f, 0.94f, 1f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            groupTxt.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            groupTxt.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            groupTxt.rectTransform.offsetMin = Vector2.zero;
            groupTxt.rectTransform.offsetMax = Vector2.zero;

            phoneNetBadgeText = UiFactory.CreateText("PhoneNetBadge", bar.transform, "Wi-Fi",
                bodyBold, 10f, new Color(0.46f, 0.94f, 0.62f, 1f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            phoneNetBadgeText.rectTransform.anchorMin = new Vector2(0.60f, 0f);
            phoneNetBadgeText.rectTransform.anchorMax = new Vector2(0.94f, 1f);
            phoneNetBadgeText.rectTransform.offsetMin = Vector2.zero;
            phoneNetBadgeText.rectTransform.offsetMax = Vector2.zero;

            // 3 Compact Group Chat Bubbles
            const float chatTop = 0.865f;
            const float chatStep = 0.195f;
            for (int i = 0; i < 3; i++)
            {
                float yMax = chatTop - i * chatStep;
                float yMin = yMax - 0.180f;
                var bubble = UiFactory.CreatePanel($"ChatBubble_{i}", vpRt, new Color(0.18f, 0.23f, 0.32f, 0.96f), roundedSp, false);
                bubble.rectTransform.anchorMin = new Vector2(0.05f, yMin);
                bubble.rectTransform.anchorMax = new Vector2(0.95f, yMax);
                bubble.rectTransform.offsetMin = Vector2.zero;
                bubble.rectTransform.offsetMax = Vector2.zero;
                phoneChatBubbles[i] = bubble;

                var cTxt = UiFactory.CreateText($"Msg_{i}", bubble.transform, "",
                    bodyFont, 9.6f, new Color(0.92f, 0.95f, 0.99f, 1f), TextAlignmentOptions.MidlineLeft);
                cTxt.richText = true;
                cTxt.enableAutoSizing = true;
                cTxt.fontSizeMin = 8f;
                cTxt.fontSizeMax = 10f;
                UiFactory.StretchFill(cTxt.rectTransform, 6f, 3f, 6f, 3f);
                phoneChatLines[i] = cTxt;
            }

            // Bottom 4G Hotspot Toggle + Data Gauge
            var controlCard = UiFactory.CreatePanel("PhoneNetControls", vpRt, new Color(0.13f, 0.17f, 0.25f, 1f), roundedSp, false);
            controlCard.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            controlCard.rectTransform.anchorMax = new Vector2(0.95f, 0.255f);
            controlCard.rectTransform.offsetMin = Vector2.zero;
            controlCard.rectTransform.offsetMax = Vector2.zero;

            phoneDataText = UiFactory.CreateText("DataLabel", controlCard.transform, "Data 4G: 100%",
                bodyBold, 9.5f, new Color(0.76f, 0.88f, 0.98f, 1f), TextAlignmentOptions.MidlineLeft);
            phoneDataText.rectTransform.anchorMin = new Vector2(0.06f, 0.72f);
            phoneDataText.rectTransform.anchorMax = new Vector2(0.94f, 0.96f);
            phoneDataText.rectTransform.offsetMin = Vector2.zero;
            phoneDataText.rectTransform.offsetMax = Vector2.zero;

            var dTrack = UiFactory.CreatePanel("DataTrack", controlCard.transform, new Color(0.06f, 0.08f, 0.12f, 1f), roundedSp, false);
            dTrack.rectTransform.anchorMin = new Vector2(0.06f, 0.56f);
            dTrack.rectTransform.anchorMax = new Vector2(0.94f, 0.70f);
            dTrack.rectTransform.offsetMin = Vector2.zero;
            dTrack.rectTransform.offsetMax = Vector2.zero;

            phoneDataFillImg = UiFactory.CreatePanel("DataFill", dTrack.transform, new Color(0.24f, 0.76f, 0.96f, 1f), roundedSp, false);
            phoneDataFillImg.rectTransform.anchorMin = Vector2.zero;
            phoneDataFillImg.rectTransform.anchorMax = Vector2.one;
            phoneDataFillImg.rectTransform.offsetMin = Vector2.zero;
            phoneDataFillImg.rectTransform.offsetMax = Vector2.zero;

            phoneToggle4GBg = UiFactory.CreatePanel("BtnToggle4G", controlCard.transform, new Color(0.22f, 0.44f, 0.76f, 1f), roundedSp, true);
            phoneToggle4GBg.rectTransform.anchorMin = new Vector2(0.06f, 0.08f);
            phoneToggle4GBg.rectTransform.anchorMax = new Vector2(0.94f, 0.48f);
            phoneToggle4GBg.rectTransform.offsetMin = Vector2.zero;
            phoneToggle4GBg.rectTransform.offsetMax = Vector2.zero;
            phoneToggle4GBtn = phoneToggle4GBg.gameObject.AddComponent<Button>();
            phoneToggle4GBtn.targetGraphic = phoneToggle4GBg;
            phoneToggle4GBtn.onClick.AddListener(ToggleHotspot4G);

            phoneToggle4GLabel = UiFactory.CreateText("Toggle4GLabel", phoneToggle4GBg.transform, "BẬT 4G HOTSPOT [TAB]",
                bodyBold, 10f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            phoneToggle4GLabel.enableAutoSizing = true;
            phoneToggle4GLabel.fontSizeMin = 8.5f;
            phoneToggle4GLabel.fontSizeMax = 10.5f;
            UiFactory.StretchFill(phoneToggle4GLabel.rectTransform, 4f, 2f, 4f, 2f);
        }

        void BuildLoginPhaseUi(Transform parent, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            loginPanel = new GameObject("LoginPhasePanel", typeof(RectTransform));
            loginPanel.transform.SetParent(parent, false);
            UiFactory.StretchFill(loginPanel.GetComponent<RectTransform>());

            var bg = UiFactory.CreatePanel("LoginBg", loginPanel.transform, new Color(0.92f, 0.94f, 0.96f, 1f), null, false);
            UiFactory.StretchFill(bg.rectTransform);

            var topBar = UiFactory.CreatePanel("MaroonHeaderBg", loginPanel.transform, new Color(0.50f, 0.09f, 0.15f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.85f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            var portalTitle = UiFactory.CreateText("PortalLoginTitle", topBar.transform, "HCMUS Portal · Đăng nhập ĐKHP",
                bodyBold, 14.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(portalTitle.rectTransform);

            var formCard = UiFactory.CreatePanel("LoginFormCard", loginPanel.transform, Color.white, roundedSp, false);
            formCard.rectTransform.anchorMin = new Vector2(0.09f, 0.08f);
            formCard.rectTransform.anchorMax = new Vector2(0.91f, 0.80f);
            formCard.rectTransform.offsetMin = Vector2.zero;
            formCard.rectTransform.offsetMax = Vector2.zero;

            CreatePrefilledFieldBox(formCard.transform, "PrefilledUsername", $"MSSV: {PreFilledUsername}", bodyBold,
                new Vector2(0.05f, 0.75f), new Vector2(0.54f, 0.92f));
            CreatePrefilledFieldBox(formCard.transform, "PrefilledPassword", $"MK: {PreFilledPasswordMask}", bodyBold,
                new Vector2(0.56f, 0.75f), new Vector2(0.95f, 0.92f));

            loginStatusText = UiFactory.CreateText("LoginStatusText", formCard.transform,
                "Canh kim vào VÙNG XANH để vào cổng!",
                bodyBold, 11.5f, new Color(0.14f, 0.36f, 0.62f, 1f), TextAlignmentOptions.Center);
            loginStatusText.rectTransform.anchorMin = new Vector2(0.05f, 0.58f);
            loginStatusText.rectTransform.anchorMax = new Vector2(0.95f, 0.72f);
            loginStatusText.rectTransform.offsetMin = Vector2.zero;
            loginStatusText.rectTransform.offsetMax = Vector2.zero;

            // Timing Wave Bar (Red overload ends + Center Green open window + Sliding needle)
            var timingTrack = UiFactory.CreatePanel("TimingWaveTrack", formCard.transform, new Color(0.76f, 0.22f, 0.20f, 1f), roundedSp, false);
            timingTrack.rectTransform.anchorMin = new Vector2(0.05f, 0.41f);
            timingTrack.rectTransform.anchorMax = new Vector2(0.95f, 0.55f);
            timingTrack.rectTransform.offsetMin = Vector2.zero;
            timingTrack.rectTransform.offsetMax = Vector2.zero;

            var greenZone = UiFactory.CreatePanel("TimingGreenZone", timingTrack.transform, new Color(0.18f, 0.72f, 0.38f, 1f), roundedSp, false);
            timingGreenZoneRt = greenZone.rectTransform;
            timingGreenZoneRt.anchorMin = new Vector2(0.34f, 0.08f);
            timingGreenZoneRt.anchorMax = new Vector2(0.66f, 0.92f);
            timingGreenZoneRt.offsetMin = Vector2.zero;
            timingGreenZoneRt.offsetMax = Vector2.zero;

            var gzTxt = UiFactory.CreateText("ZoneTxt", greenZone.transform, "LUỒNG THOÁNG",
                bodyBold, 9.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(gzTxt.rectTransform);

            var cursor = UiFactory.CreatePanel("TimingCursor", timingTrack.transform, new Color(1f, 0.96f, 0.55f, 1f), null, false);
            timingCursorRt = cursor.rectTransform;
            timingCursorRt.anchorMin = new Vector2(0.5f, 0f);
            timingCursorRt.anchorMax = new Vector2(0.5f, 1f);
            timingCursorRt.sizeDelta = new Vector2(6f, 6f);

            // Progress Track
            var lagTrack = UiFactory.CreatePanel("LagBarTrack", formCard.transform, new Color(0.16f, 0.20f, 0.27f, 1f), roundedSp, false);
            lagTrack.rectTransform.anchorMin = new Vector2(0.05f, 0.25f);
            lagTrack.rectTransform.anchorMax = new Vector2(0.95f, 0.37f);
            lagTrack.rectTransform.offsetMin = Vector2.zero;
            lagTrack.rectTransform.offsetMax = Vector2.zero;

            lagBarFill = UiFactory.CreatePanel("LagBarFill", lagTrack.transform, new Color(0.20f, 0.56f, 0.84f, 1f), roundedSp, false);
            lagBarFill.rectTransform.anchorMin = Vector2.zero;
            lagBarFill.rectTransform.anchorMax = new Vector2(0.10f, 1f);
            lagBarFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            lagBarFill.rectTransform.offsetMax = new Vector2(-2f, -2f);

            lagBarPercentText = UiFactory.CreateText("LagPct", lagTrack.transform, "ĐANG VÀO PORTAL: 0%",
                bodyBold, 11f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(lagBarPercentText.rectTransform);

            var btnImg = UiFactory.CreatePanel("BtnLoginSubmit", formCard.transform, new Color(0.14f, 0.42f, 0.74f, 1f), roundedSp, true);
            loginSubmitBtnRt = btnImg.rectTransform;
            loginSubmitBtnRt.anchorMin = new Vector2(0.20f, 0.04f);
            loginSubmitBtnRt.anchorMax = new Vector2(0.80f, 0.21f);
            loginSubmitBtnRt.offsetMin = Vector2.zero;
            loginSubmitBtnRt.offsetMax = Vector2.zero;

            loginSubmitButton = btnImg.gameObject.AddComponent<Button>();
            loginSubmitButton.targetGraphic = btnImg;
            loginSubmitButton.onClick.AddListener(HandleLoginTimingPressed);

            var btnTxt = UiFactory.CreateText("Label", btnImg.transform, "ĐĂNG NHẬP [SPACE]",
                bodyBold, 12.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(btnTxt.rectTransform, 6f, 2f, 6f, 2f);
        }

        static void CreatePrefilledFieldBox(Transform parent, string name, string value, TMP_FontAsset font,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            var inner = UiFactory.CreatePanel(name, parent, new Color(0.91f, 0.94f, 0.98f, 1f), null, false);
            inner.rectTransform.anchorMin = anchorMin;
            inner.rectTransform.anchorMax = anchorMax;
            inner.rectTransform.offsetMin = Vector2.zero;
            inner.rectTransform.offsetMax = Vector2.zero;

            var txt = UiFactory.CreateText("Value", inner.transform, value,
                font, 11f, new Color(0.12f, 0.18f, 0.28f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(txt.rectTransform, 4f, 0f, 4f, 0f);
        }

        void BuildCourseSelectionUi(Transform parent, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            courseListPanel = new GameObject("CourseListPhasePanel", typeof(RectTransform));
            courseListPanel.transform.SetParent(parent, false);
            UiFactory.StretchFill(courseListPanel.GetComponent<RectTransform>());

            var panelBg = UiFactory.CreatePanel("CoursePanelBg", courseListPanel.transform, Color.white, null, false);
            UiFactory.StretchFill(panelBg.rectTransform);

            // 1. Authentic HCMUS Maroon Header
            var topBar = UiFactory.CreatePanel("PortalTopBar", courseListPanel.transform, new Color(0.48f, 0.08f, 0.14f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.87f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            portalProgressText = UiFactory.CreateText("PortalProgress", topBar.transform, "HCMUS Portal · ĐKHP · Chốt: 0/5",
                bodyBold, 12.5f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            portalProgressText.richText = true;
            portalProgressText.rectTransform.anchorMin = new Vector2(0.025f, 0f);
            portalProgressText.rectTransform.anchorMax = new Vector2(0.60f, 1f);
            portalProgressText.rectTransform.offsetMin = Vector2.zero;
            portalProgressText.rectTransform.offsetMax = Vector2.zero;

            portalNetText = UiFactory.CreateText("PortalNet", topBar.transform, "Wi-Fi",
                bodyBold, 11f, new Color(0.55f, 0.98f, 0.68f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            portalNetText.rectTransform.anchorMin = new Vector2(0.60f, 0f);
            portalNetText.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            portalNetText.rectTransform.offsetMin = Vector2.zero;
            portalNetText.rectTransform.offsetMax = Vector2.zero;

            portalOnlineText = UiFactory.CreateText("OnlineCount", topBar.transform, "● 4,912 SV",
                bodyBold, 11f, new Color(0.92f, 0.96f, 0.98f, 1f), TextAlignmentOptions.MidlineRight);
            portalOnlineText.rectTransform.anchorMin = new Vector2(0.76f, 0f);
            portalOnlineText.rectTransform.anchorMax = new Vector2(0.975f, 1f);
            portalOnlineText.rectTransform.offsetMin = Vector2.zero;
            portalOnlineText.rectTransform.offsetMax = Vector2.zero;

            // 2. Search Code Bar + Department Filter Tabs
            var filterStrip = UiFactory.CreatePanel("FilterStrip", courseListPanel.transform, new Color(0.95f, 0.96f, 0.98f, 1f), null, false);
            filterStrip.rectTransform.anchorMin = new Vector2(0f, 0.742f);
            filterStrip.rectTransform.anchorMax = new Vector2(1f, 0.87f);
            filterStrip.rectTransform.offsetMin = Vector2.zero;
            filterStrip.rectTransform.offsetMax = Vector2.zero;

            searchBoxBg = UiFactory.CreatePanel("SearchBoxBg", filterStrip.transform, Color.white, roundedSp, true);
            searchBoxBg.rectTransform.anchorMin = new Vector2(0.015f, 0.14f);
            searchBoxBg.rectTransform.anchorMax = new Vector2(0.395f, 0.86f);
            searchBoxBg.rectTransform.offsetMin = Vector2.zero;
            searchBoxBg.rectTransform.offsetMax = Vector2.zero;
            var sBtn = searchBoxBg.gameObject.AddComponent<Button>();
            sBtn.targetGraphic = searchBoxBg;
            sBtn.onClick.AddListener(() => ShowPortalFeedback("Gõ trực tiếp bàn phím để lọc mã môn!", new Color(0.16f, 0.40f, 0.72f, 1f)));

            searchDisplayText = UiFactory.CreateText("SearchQuery", searchBoxBg.transform, "Gõ mã HP...",
                bodyBold, 11f, new Color(0.46f, 0.50f, 0.58f, 1f), TextAlignmentOptions.MidlineLeft);
            searchDisplayText.rectTransform.anchorMin = new Vector2(0.05f, 0f);
            searchDisplayText.rectTransform.anchorMax = new Vector2(0.84f, 1f);
            searchDisplayText.rectTransform.offsetMin = Vector2.zero;
            searchDisplayText.rectTransform.offsetMax = Vector2.zero;

            var clearBg = UiFactory.CreatePanel("BtnClearSearch", searchBoxBg.transform, new Color(0.88f, 0.90f, 0.94f, 1f), roundedSp, true);
            clearBg.rectTransform.anchorMin = new Vector2(0.85f, 0.14f);
            clearBg.rectTransform.anchorMax = new Vector2(0.97f, 0.86f);
            clearBg.rectTransform.offsetMin = Vector2.zero;
            clearBg.rectTransform.offsetMax = Vector2.zero;
            var clearBtn = clearBg.gameObject.AddComponent<Button>();
            clearBtn.targetGraphic = clearBg;
            clearBtn.onClick.AddListener(() =>
            {
                searchQuery = "";
                RefreshFilterAndRowsVisibility();
            });
            var clearTxt = UiFactory.CreateText("X", clearBg.transform, "×", bodyBold, 12f, new Color(0.26f, 0.30f, 0.38f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(clearTxt.rectTransform);

            string[] tabLabels = { "Tất cả", "CSC", "MTH", "BAA", "Khác" };
            const float tabsLeft = 0.410f;
            const float tabWidth = 0.112f;
            for (int t = 0; t < 5; t++)
            {
                int capturedIdx = t;
                float x0 = tabsLeft + t * (tabWidth + 0.005f);
                var tabBg = UiFactory.CreatePanel($"Tab_{tabLabels[t]}", filterStrip.transform, Color.white, roundedSp, true);
                tabBg.rectTransform.anchorMin = new Vector2(x0, 0.14f);
                tabBg.rectTransform.anchorMax = new Vector2(x0 + tabWidth, 0.86f);
                tabBg.rectTransform.offsetMin = Vector2.zero;
                tabBg.rectTransform.offsetMax = Vector2.zero;

                var tabBtn = tabBg.gameObject.AddComponent<Button>();
                tabBtn.targetGraphic = tabBg;
                tabBtn.onClick.AddListener(() =>
                {
                    MinigameAudioController.EnsureInstance()?.PlayClick();
                    activeDept = (DeptFilter)capturedIdx;
                    RefreshDeptTabVisuals();
                    RefreshFilterAndRowsVisibility();
                });

                var tabTxt = UiFactory.CreateText("Txt", tabBg.transform, tabLabels[t],
                    bodyBold, 10.5f, new Color(0.20f, 0.24f, 0.32f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(tabTxt.rectTransform, 2f, 0f, 2f, 0f);

                deptTabBtns[t] = tabBtn;
                deptTabBgs[t] = tabBg;
                deptTabLabels[t] = tabTxt;
            }

            // 3. Authentic Portal Table Header
            var tableHeader = UiFactory.CreatePanel("TableHeader", courseListPanel.transform, new Color(0.89f, 0.91f, 0.95f, 1f), null, false);
            tableHeader.rectTransform.anchorMin = new Vector2(0f, 0.665f);
            tableHeader.rectTransform.anchorMax = new Vector2(1f, 0.742f);
            tableHeader.rectTransform.offsetMin = Vector2.zero;
            tableHeader.rectTransform.offsetMax = Vector2.zero;

            CreateTableHeaderCell(tableHeader.transform, "Mã HP", bodyBold, 0.02f, 0.175f, TextAlignmentOptions.MidlineLeft);
            CreateTableHeaderCell(tableHeader.transform, "Tên học phần", bodyBold, 0.18f, 0.54f, TextAlignmentOptions.MidlineLeft);
            CreateTableHeaderCell(tableHeader.transform, "Lớp · Ca", bodyBold, 0.545f, 0.78f, TextAlignmentOptions.MidlineLeft);
            CreateTableHeaderCell(tableHeader.transform, "SL", bodyBold, 0.785f, 0.89f, TextAlignmentOptions.Center);
            CreateTableHeaderCell(tableHeader.transform, "Chọn", bodyBold, 0.895f, 0.985f, TextAlignmentOptions.Center);

            // 4. Scrollable Portal Course Rows
            var scrollGo = new GameObject("CoursesScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(courseListPanel.transform, false);
            var sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.142f);
            sRt.anchorMax = new Vector2(1f, 0.662f);
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            scrollGo.GetComponent<Image>().color = Color.white;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewport.transform.SetParent(scrollGo.transform, false);
            var vpRt = viewport.GetComponent<RectTransform>();
            UiFactory.StretchFill(vpRt);
            viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.sizeDelta = Vector2.zero;

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 1f;
            vlg.padding = new RectOffset(0, 0, 2, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = content.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            coursesScrollRect = scrollGo.GetComponent<ScrollRect>();
            coursesScrollRect.viewport = vpRt;
            coursesScrollRect.content = cRt;
            coursesScrollRect.horizontal = false;
            coursesScrollRect.vertical = true;
            coursesScrollRect.scrollSensitivity = 34f;

            // Build reusable row container reference
            courseRows.Clear();
            // Create max pool rows (20 courses + up to 5 backup target rows = 25 rows)
            var all = CourseCatalog.AllCourses;
            for (int i = 0; i < all.Length + RequiredTargets; i++)
            {
                var rowBg = UiFactory.CreatePanel($"CourseRow_{i}", cRt, Color.white, null, false);
                rowBg.rectTransform.sizeDelta = new Vector2(0f, 29f);
                var rowLe = rowBg.gameObject.AddComponent<LayoutElement>();
                rowLe.minHeight = 29f;
                rowLe.preferredHeight = 29f;

                var divider = UiFactory.CreatePanel("Divider", rowBg.transform, new Color(0.90f, 0.92f, 0.95f, 1f), null, false);
                divider.rectTransform.anchorMin = new Vector2(0f, 0f);
                divider.rectTransform.anchorMax = new Vector2(1f, 0.04f);
                divider.rectTransform.offsetMin = Vector2.zero;
                divider.rectTransform.offsetMax = Vector2.zero;

                var codeTxt = UiFactory.CreateText("Code", rowBg.transform, "",
                    bodyBold, 10.5f, new Color(0.18f, 0.22f, 0.28f, 1f), TextAlignmentOptions.MidlineLeft);
                codeTxt.rectTransform.anchorMin = new Vector2(0.02f, 0.04f);
                codeTxt.rectTransform.anchorMax = new Vector2(0.175f, 0.98f);
                codeTxt.rectTransform.offsetMin = Vector2.zero;
                codeTxt.rectTransform.offsetMax = Vector2.zero;

                var nameTxt = UiFactory.CreateText("CourseName", rowBg.transform, "",
                    bodyFont, 10.5f, new Color(0.14f, 0.18f, 0.24f, 1f), TextAlignmentOptions.MidlineLeft);
                nameTxt.overflowMode = TextOverflowModes.Ellipsis;
                nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
                nameTxt.rectTransform.anchorMin = new Vector2(0.18f, 0.04f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.54f, 0.98f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                var classShiftTxt = UiFactory.CreateText("ClassShift", rowBg.transform, "",
                    bodyFont, 10f, new Color(0.22f, 0.28f, 0.36f, 1f), TextAlignmentOptions.MidlineLeft);
                classShiftTxt.overflowMode = TextOverflowModes.Ellipsis;
                classShiftTxt.textWrappingMode = TextWrappingModes.NoWrap;
                classShiftTxt.rectTransform.anchorMin = new Vector2(0.545f, 0.04f);
                classShiftTxt.rectTransform.anchorMax = new Vector2(0.78f, 0.98f);
                classShiftTxt.rectTransform.offsetMin = Vector2.zero;
                classShiftTxt.rectTransform.offsetMax = Vector2.zero;

                var seatsTxt = UiFactory.CreateText("Seats", rowBg.transform, "25/40",
                    bodyBold, 10.5f, new Color(0.18f, 0.44f, 0.24f, 1f), TextAlignmentOptions.Center);
                seatsTxt.rectTransform.anchorMin = new Vector2(0.785f, 0.04f);
                seatsTxt.rectTransform.anchorMax = new Vector2(0.89f, 0.98f);
                seatsTxt.rectTransform.offsetMin = Vector2.zero;
                seatsTxt.rectTransform.offsetMax = Vector2.zero;

                var checkBorder = UiFactory.CreatePanel("BtnRegBorder", rowBg.transform, new Color(0.42f, 0.50f, 0.62f, 1f), null, false);
                checkBorder.rectTransform.anchorMin = checkBorder.rectTransform.anchorMax = new Vector2(0.94f, 0.52f);
                checkBorder.rectTransform.sizeDelta = new Vector2(19f, 19f);
                checkBorder.rectTransform.anchoredPosition = Vector2.zero;

                var btnImg = UiFactory.CreatePanel("BtnReg", checkBorder.transform, Color.white, null, true);
                UiFactory.StretchFill(btnImg.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;

                var btnTxt = UiFactory.CreateText("Mark", btnImg.transform, "",
                    bodyBold, 11f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(btnTxt.rectTransform);

                var row = new CourseRowUi
                {
                    rowGo = rowBg.gameObject,
                    bgImg = rowBg,
                    codeTxt = codeTxt,
                    nameTxt = nameTxt,
                    classShiftTxt = classShiftTxt,
                    seatsTxt = seatsTxt,
                    selectBtn = btn,
                    selectBtnImg = btnImg,
                    selectBtnTxt = btnTxt
                };
                btn.onClick.AddListener(() => HandleCourseCheckToggled(row));
                courseRows.Add(row);
            }

            // 5. Authentic Portal Footer Bar (Status feedback + F5 + Lưu kết quả)
            var footer = UiFactory.CreatePanel("PortalFooterBar", courseListPanel.transform, new Color(0.93f, 0.95f, 0.98f, 1f), null, false);
            footer.rectTransform.anchorMin = Vector2.zero;
            footer.rectTransform.anchorMax = new Vector2(1f, 0.142f);
            footer.rectTransform.offsetMin = Vector2.zero;
            footer.rectTransform.offsetMax = Vector2.zero;

            var topBorder = UiFactory.CreatePanel("FooterTopBorder", footer.transform, new Color(0.80f, 0.84f, 0.90f, 1f), null, false);
            topBorder.rectTransform.anchorMin = new Vector2(0f, 0.96f);
            topBorder.rectTransform.anchorMax = Vector2.one;
            topBorder.rectTransform.offsetMin = Vector2.zero;
            topBorder.rectTransform.offsetMax = Vector2.zero;

            footerFeedbackText = UiFactory.CreateText("FooterFeedback", footer.transform,
                "Tích chọn theo giấy note rồi bấm Lưu kết quả", bodyBold, 10.5f,
                new Color(0.24f, 0.28f, 0.36f, 1f), TextAlignmentOptions.MidlineLeft);
            footerFeedbackText.enableAutoSizing = true;
            footerFeedbackText.fontSizeMin = 9f;
            footerFeedbackText.fontSizeMax = 11f;
            footerFeedbackText.rectTransform.anchorMin = new Vector2(0.02f, 0.04f);
            footerFeedbackText.rectTransform.anchorMax = new Vector2(0.60f, 0.94f);
            footerFeedbackText.rectTransform.offsetMin = Vector2.zero;
            footerFeedbackText.rectTransform.offsetMax = Vector2.zero;

            var f5Img = UiFactory.CreatePanel("BtnF5", footer.transform, new Color(0.82f, 0.86f, 0.92f, 1f), roundedSp, true);
            f5Img.rectTransform.anchorMin = new Vector2(0.61f, 0.14f);
            f5Img.rectTransform.anchorMax = new Vector2(0.69f, 0.86f);
            f5Img.rectTransform.offsetMin = Vector2.zero;
            f5Img.rectTransform.offsetMax = Vector2.zero;
            refreshF5Btn = f5Img.gameObject.AddComponent<Button>();
            refreshF5Btn.targetGraphic = f5Img;
            refreshF5Btn.onClick.AddListener(HandleRefreshF5);
            var f5Txt = UiFactory.CreateText("Label", f5Img.transform, "F5", bodyBold, 11f, new Color(0.16f, 0.22f, 0.32f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(f5Txt.rectTransform);

            saveResultsBtnImg = UiFactory.CreatePanel("BtnSaveResults", footer.transform, new Color(0.13f, 0.42f, 0.74f, 1f), roundedSp, true);
            saveResultsBtnImg.rectTransform.anchorMin = new Vector2(0.705f, 0.14f);
            saveResultsBtnImg.rectTransform.anchorMax = new Vector2(0.985f, 0.86f);
            saveResultsBtnImg.rectTransform.offsetMin = Vector2.zero;
            saveResultsBtnImg.rectTransform.offsetMax = Vector2.zero;
            saveResultsBtn = saveResultsBtnImg.gameObject.AddComponent<Button>();
            saveResultsBtn.targetGraphic = saveResultsBtnImg;
            saveResultsBtn.onClick.AddListener(BeginSavePendingSelection);

            saveResultsBtnLabel = UiFactory.CreateText("Label", saveResultsBtnImg.transform, "Lưu kết quả (0)",
                bodyBold, 11.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(saveResultsBtnLabel.rectTransform, 4f, 2f, 4f, 2f);

            courseListPanel.SetActive(false);
        }

        static void CreateTableHeaderCell(Transform parent, string label, TMP_FontAsset font,
            float xMin, float xMax, TextAlignmentOptions align)
        {
            var txt = UiFactory.CreateText("Hdr_" + label, parent, label,
                font, 10.5f, new Color(0.16f, 0.20f, 0.26f, 1f), align, FontStyles.Bold);
            txt.rectTransform.anchorMin = new Vector2(xMin, 0f);
            txt.rectTransform.anchorMax = new Vector2(xMax, 1f);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
        }

        public void EnterCourseSelectionForTesting()
        {
            if (!IsRunning) return;
            if (shell != null && shell.IsIntroVisible) shell.HideIntro();
            EnsureSessionInitialized();
            EnterCourseSelectionPhase();
        }

        public void PrepareShowcaseForTesting(bool courseSelectionPhase = true, string sampleFilter = "CSC")
        {
            if (!IsRunning) return;
            if (shell != null && shell.IsIntroVisible) shell.HideIntro();
            EnsureSessionInitialized();
            if (!courseSelectionPhase)
            {
                BeginLoginTimingPhase();
                timingCursorNorm = 0.50f;
                loginProgress = 58f;
                RefreshLoginTimingUi();
                return;
            }
            EnterCourseSelectionPhase();
            searchQuery = sampleFilter ?? "";
            if (courseRows.Count > 0 && courseRows[0].isTarget)
            {
                var r0 = courseRows[0];
                r0.registered = true;
                registeredTargetOrder.Add(r0.spec.courseId);
                savedClassByCourseId[r0.spec.courseId] = r0.classCode;
                savedShiftByCourseId[r0.spec.courseId] = r0.shiftName;
                priorityRegisteredCount = 1;
            }
            PushPhoneMessage("<color=#FFD966><b>Lớp:</b></color> Nhanh tay chốt lớp ưu tiên trước kẻo full!", isUrgent: false);
            RefreshDeskNoteUi();
            RefreshPhoneUi();
            RefreshFilterAndRowsVisibility();
            RefreshCourseListUi();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            EnsureSessionInitialized();
            registeredTargetOrder.Clear();
            priorityRegisteredCount = 0;
            foreach (var plan in targetPlans)
            {
                if (plan.spec == null) continue;
                registeredTargetOrder.Add(plan.spec.courseId);
                savedClassByCourseId[plan.spec.courseId] = plan.priorityClassCode;
                savedShiftByCourseId[plan.spec.courseId] = plan.priorityShift;
                priorityRegisteredCount++;
            }
            FinishRegistration();
            shell?.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            EnsureSessionInitialized();

            phase = Phase.Intro;
            using4G = false;
            data4GPercent = 100f;
            wifiOutageActive = false;
            wifiOutageTimer = 0f;
            nextOutageCooldown = Random.Range(14f, 20f);
            savingInProgress = false;
            hotAlertSent = false;
            elapsedInSelection = 0f;
            searchQuery = "";
            activeDept = DeptFilter.All;
            loginProgress = 0f;
            loginLockoutTimer = 0f;
            timingPhase = 0f;
            feedbackResetTimer = 0f;
            keyFlashTimer = 0f;
            loginBtnBounceTimer = 0f;
            errorCount = 0;
            priorityRegisteredCount = 0;
            registeredTargetOrder.Clear();
            savedClassByCourseId.Clear();
            savedShiftByCourseId.Clear();

            chatHistory.Clear();
            PushPhoneMessage("<b>Bí thư:</b> Cổng sắp mở rồi đó, canh vạch xanh bấm Đăng nhập!", false);
            PushPhoneMessage("<b>Bạn cùng phòng:</b> Wi-Fi thư viện lag thì bật <b>4G Hotspot</b> nha!", false);

            if (keyHighlightImg != null) keyHighlightImg.color = new Color(0.28f, 0.92f, 0.48f, 0f);
            if (loginPanel != null) loginPanel.SetActive(true);
            if (courseListPanel != null) courseListPanel.SetActive(false);

            RefreshDeskNoteUi();
            RefreshPhoneUi();
            RefreshLoginTimingUi();

            shell.ShowIntro(
                "BÀN SĂN TÍN CHỈ · HCMUS PORTAL",
                "• <b>Pha 1:</b> Canh kim vào vùng xanh để <b>Đăng nhập</b> (spam bừa sẽ bị khóa 429)\n" +
                "• <b>Pha 2:</b> Xem <b>Giấy Note</b> bên trái → gõ mã/lọc khoa → tích chọn & bấm <b>Lưu kết quả</b>\n" +
                "• <b>Mẹo:</b> Theo dõi <b>Điện thoại</b> bên phải để xoay <b>4G</b> khi rớt Wi-Fi & <b>Vét Slot</b>!",
                BeginLoginTimingPhase);
        }

        void EnsureSessionInitialized()
        {
            planByCourseId.Clear();
            var pickedIds = CourseCatalog.PickRandomTargetCourseIds(RequiredTargets);
            var targetSet = new HashSet<string>(pickedIds);

            // Shuffle 10 weekly shifts so all 5 Priority classes NEVER conflict with each other
            var shifts = new List<string>(AllShifts);
            for (int i = shifts.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (shifts[i], shifts[j]) = (shifts[j], shifts[i]);
            }

            for (int i = 0; i < RequiredTargets; i++)
            {
                var spec = CourseCatalog.FindById(pickedIds[i]);
                string dept = GetDeptPrefix(spec != null ? spec.courseCode : "CSC10001");
                string priCode = $"24{dept}1";
                string bakCode = $"24{dept}2";
                string priShift = shifts[i];
                // Backup shifts: 3 safe distinct shifts, 2 intentionally overlapping another priority shift for tactical awareness
                string bakShift = i < 3 ? shifts[5 + i] : shifts[(i + 1) % 3];

                var entry = targetPlans[i];
                entry.spec = spec;
                entry.priorityClassCode = priCode;
                entry.priorityShift = priShift;
                entry.backupClassCode = bakCode;
                entry.backupShift = bakShift;
                entry.vetTriggered = false;
                entry.vetPendingTimer = 0f;
                if (spec != null)
                    planByCourseId[spec.courseId] = entry;
            }

            // Populate scrollable course row pool: targets appear in two classes (Priority + Backup), non-targets in 1 class
            var builtSpecs = new List<(CourseSpec spec, string cls, string shift, bool isTarget, bool isPri)>(25);
            var all = CourseCatalog.AllCourses;
            for (int i = 0; i < all.Length; i++)
            {
                var sp = all[i];
                if (planByCourseId.TryGetValue(sp.courseId, out var plan))
                {
                    builtSpecs.Add((sp, plan.priorityClassCode, plan.priorityShift, true, true));
                    builtSpecs.Add((sp, plan.backupClassCode, plan.backupShift, true, false));
                }
                else
                {
                    string d = GetDeptPrefix(sp.courseCode);
                    builtSpecs.Add((sp, $"24{d}3", AllShifts[Random.Range(0, AllShifts.Length)], false, false));
                }
            }

            for (int i = 0; i < courseRows.Count; i++)
            {
                var row = courseRows[i];
                if (i >= builtSpecs.Count)
                {
                    row.spec = null;
                    row.rowGo.SetActive(false);
                    continue;
                }
                var info = builtSpecs[i];
                row.spec = info.spec;
                row.classCode = info.cls;
                row.shiftName = info.shift;
                row.isTarget = info.isTarget;
                row.isPriorityClass = info.isPri;
                row.pendingSelected = false;
                row.registered = false;
                row.vetFlashTimer = 0f;

                if (info.isTarget && info.isPri)
                {
                    // Hot priority classes have tighter remaining seats
                    row.openSeatsFloat = Random.Range(9f, 18f);
                    row.drainRate = Random.Range(0.28f, 0.56f);
                }
                else if (info.isTarget)
                {
                    row.openSeatsFloat = Random.Range(16f, 26f);
                    row.drainRate = Random.Range(0.14f, 0.30f);
                }
                else
                {
                    row.openSeatsFloat = Random.Range(6f, 24f);
                    row.drainRate = Random.Range(0.12f, 0.38f);
                }

                row.codeTxt.text = row.spec.courseCode;
                row.nameTxt.text = row.spec.courseName;
                row.classShiftTxt.text = $"{row.classCode} · {ShortShift(row.shiftName)}";
                row.rowGo.SetActive(true);
            }
        }

        static string GetDeptPrefix(string courseCode)
        {
            if (string.IsNullOrEmpty(courseCode) || courseCode.Length < 3) return "CSC";
            return courseCode.Substring(0, 3).ToUpperInvariant();
        }

        static string ShortShift(string fullShift)
        {
            if (string.IsNullOrEmpty(fullShift)) return "";
            return fullShift.Replace(" Sáng", " S").Replace(" Chiều", " C");
        }

        void BeginLoginTimingPhase()
        {
            shell.HideIntro();
            phase = Phase.LoginTiming;
            loginProgress = 0f;
            loginLockoutTimer = 0f;
            timingPhase = 0.25f;
            lastLoginSpamFrame = Time.frameCount;
            if (loginPanel != null) loginPanel.SetActive(true);
            if (courseListPanel != null) courseListPanel.SetActive(false);
            RefreshLoginTimingUi();
            RefreshPhoneUi();
        }

        void EnterCourseSelectionPhase()
        {
            phase = Phase.CourseSelection;
            savingInProgress = false;
            saveDelayTimer = 0f;
            elapsedInSelection = 0f;
            feedbackResetTimer = 0f;
            searchQuery = "";
            activeDept = DeptFilter.All;
            if (loginPanel != null) loginPanel.SetActive(false);
            if (courseListPanel != null) courseListPanel.SetActive(true);
            if (coursesScrollRect != null) coursesScrollRect.verticalNormalizedPosition = 1f;
            PushPhoneMessage("<b>Portal đã mở!</b> Đọc tờ Note bên trái, lọc mã HP rồi bấm <b>Lưu kết quả</b>!", false);
            ResetFooterFeedback();
            RefreshDeptTabVisuals();
            RefreshFilterAndRowsVisibility();
            RefreshDeskNoteUi();
            RefreshPhoneUi();
            RefreshCourseListUi();
        }

        void ToggleHotspot4G()
        {
            if (phase != Phase.LoginTiming && phase != Phase.CourseSelection) return;
            MinigameAudioController.EnsureInstance()?.PlayClick();
            if (!using4G && data4GPercent < 12f)
            {
                PushPhoneMessage("<color=#FFD966><b>4G sắp cạn:</b></color> Chờ nạp lại chút nhé!", true);
                RefreshPhoneUi();
                return;
            }
            using4G = !using4G;
            if (using4G && wifiOutageActive)
            {
                wifiOutageActive = false;
                if (phase == Phase.CourseSelection)
                    ShowPortalFeedback("Đã chuyển 4G LTE! Kết nối ổn định trở lại.", new Color(0.10f, 0.54f, 0.42f, 1f));
            }
            RefreshPhoneUi();
            if (phase == Phase.LoginTiming) RefreshLoginTimingUi();
            else if (phase == Phase.CourseSelection) RefreshCourseListUi();
        }

        void PushPhoneMessage(string msg, bool isUrgent)
        {
            if (!string.IsNullOrEmpty(msg))
            {
                chatHistory.Add(msg);
                while (chatHistory.Count > 3)
                    chatHistory.RemoveAt(0);
            }
            for (int i = 0; i < 3; i++)
            {
                if (phoneChatLines[i] == null || phoneChatBubbles[i] == null) continue;
                if (i < chatHistory.Count)
                {
                    phoneChatBubbles[i].gameObject.SetActive(true);
                    phoneChatLines[i].text = chatHistory[i];
                    bool newest = i == chatHistory.Count - 1;
                    phoneChatBubbles[i].color = newest && isUrgent
                        ? new Color(0.36f, 0.16f, 0.18f, 0.98f)
                        : (newest ? new Color(0.20f, 0.30f, 0.44f, 0.98f) : new Color(0.17f, 0.22f, 0.31f, 0.90f));
                }
                else
                {
                    phoneChatBubbles[i].gameObject.SetActive(false);
                }
            }
        }

        void Update()
        {
            if (!IsRunning) return;

            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            if (keyFlashTimer > 0f)
            {
                keyFlashTimer = Mathf.Max(0f, keyFlashTimer - dt);
                if (keyHighlightImg != null)
                {
                    Color c = keyHighlightImg.color;
                    c.a = Mathf.Clamp01(keyFlashTimer / KeyFlashDuration) * 0.80f;
                    keyHighlightImg.color = c;
                }
            }

            if (loginBtnBounceTimer > 0f)
            {
                loginBtnBounceTimer = Mathf.Max(0f, loginBtnBounceTimer - dt);
                if (loginSubmitBtnRt != null)
                {
                    float s = 1f + 0.05f * Mathf.Clamp01(loginBtnBounceTimer / 0.10f);
                    loginSubmitBtnRt.localScale = new Vector3(s, s, 1f);
                }
            }

            // Update 4G data resource (available across LoginTiming + CourseSelection)
            if (phase == Phase.LoginTiming || phase == Phase.CourseSelection)
            {
                if (Input.GetKeyDown(KeyCode.Tab))
                    ToggleHotspot4G();

                if (using4G)
                {
                    data4GPercent = Mathf.Max(0f, data4GPercent - 8.5f * dt);
                    if (data4GPercent <= 0.01f)
                    {
                        using4G = false;
                        PushPhoneMessage("<color=#FFD966><b>4G hết dung lượng tạm!</b></color> Đang nạp lại pin sóng...", true);
                    }
                }
                else
                {
                    data4GPercent = Mathf.Min(100f, data4GPercent + 10.5f * dt);
                }
                RefreshPhoneDataUiOnly();
            }

            onlineJitterTimer -= dt;
            if (onlineJitterTimer <= 0f)
            {
                onlineJitterTimer = 0.42f;
                currentOnlineCount = Random.Range(4740, 5260);
                if (portalOnlineText != null)
                    portalOnlineText.text = $"● {currentOnlineCount:N0} SV";
            }

            if (phase == Phase.LoginTiming)
                TickLoginTiming(dt);
            else if (phase == Phase.CourseSelection)
                TickCourseSelection(dt);
        }

        void TickLoginTiming(float dt)
        {
            timingPhase += dt * 1.45f;
            timingCursorNorm = 0.5f + 0.45f * Mathf.Sin(timingPhase * Mathf.PI);

            if (loginLockoutTimer > 0f)
                loginLockoutTimer = Mathf.Max(0f, loginLockoutTimer - dt);

            loginProgress = Mathf.Max(0f, loginProgress - 4.5f * dt);

            if (Input.GetKeyDown(KeyCode.Space))
            {
                FlashKey(4, 5, 11, true, true);
                HandleLoginTimingPressed();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                FlashKey(2, 10, 11, false, true);
                HandleLoginTimingPressed();
            }
            else if (Input.GetKeyDown(KeyCode.F5))
            {
                FlashKey(0, 5, 12, false, true);
                HandleLoginTimingPressed();
            }

            if (phase == Phase.LoginTiming)
                RefreshLoginTimingUi();
        }

        void HandleLoginTimingPressed()
        {
            if (phase != Phase.LoginTiming) return;
            if (Time.frameCount == lastLoginSpamFrame) return;
            lastLoginSpamFrame = Time.frameCount;

            if (loginLockoutTimer > 0f)
            {
                MinigameAudioController.EnsureInstance()?.PlayFail();
                return;
            }

            float halfWidth = using4G ? 0.27f : 0.16f;
            bool inGreen = Mathf.Abs(timingCursorNorm - 0.5f) <= halfWidth;
            loginBtnBounceTimer = 0.10f;

            if (inGreen)
            {
                MinigameAudioController.EnsureInstance()?.PlayPop();
                loginProgress = Mathf.Min(100f, loginProgress + (using4G ? 38f : 30f));
                if (loginProgress >= 100f)
                    EnterCourseSelectionPhase();
                else
                    RefreshLoginTimingUi();
            }
            else
            {
                errorCount++;
                loginLockoutTimer = 1.45f;
                shell.TriggerShake(4f, 0.14f);
                MinigameAudioController.EnsureInstance()?.PlayFail();
                RefreshLoginTimingUi();
            }
        }

        void RefreshLoginTimingUi()
        {
            float halfW = using4G ? 0.27f : 0.16f;
            if (timingGreenZoneRt != null)
            {
                timingGreenZoneRt.anchorMin = new Vector2(0.5f - halfW, 0.08f);
                timingGreenZoneRt.anchorMax = new Vector2(0.5f + halfW, 0.92f);
            }
            if (timingCursorRt != null)
            {
                timingCursorRt.anchorMin = new Vector2(timingCursorNorm, 0f);
                timingCursorRt.anchorMax = new Vector2(timingCursorNorm, 1f);
            }
            if (loginStatusText != null)
            {
                if (loginLockoutTimer > 0f)
                {
                    loginStatusText.text = $"429 Too Many Requests! Khóa {loginLockoutTimer:0.0}s";
                    loginStatusText.color = new Color(0.78f, 0.16f, 0.14f, 1f);
                }
                else
                {
                    loginStatusText.text = using4G
                        ? $"[4G] Luồng mở rộng ({currentOnlineCount:N0} SV) · Canh vùng xanh!"
                        : $"Cổng {currentOnlineCount:N0} SV · Canh kim vào VÙNG XANH!";
                    loginStatusText.color = new Color(0.14f, 0.36f, 0.62f, 1f);
                }
            }
            if (lagBarFill != null)
                lagBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(loginProgress / 100f), 1f);
            if (lagBarPercentText != null)
                lagBarPercentText.text = $"VÀO CỔNG: {loginProgress:0}%";
            if (loginSubmitButton != null)
                loginSubmitButton.interactable = loginLockoutTimer <= 0f;
        }

        void TickCourseSelection(float dt)
        {
            elapsedInSelection += dt;
            caretBlinkTimer += dt;

            if (feedbackResetTimer > 0f)
            {
                feedbackResetTimer -= dt;
                if (feedbackResetTimer <= 0f && !savingInProgress)
                    ResetFooterFeedback();
            }

            // Keyboard typing directly into Search box (A-Z, 0-9, Backspace, Enter, F5)
            HandleTypingShortcuts();

            if (!hotAlertSent && elapsedInSelection >= 6f)
            {
                hotAlertSent = true;
                PushPhoneMessage("<color=#FFD966><b>Lớp:</b></color> Các môn CSC/MTH đang trôi slot nhanh lắm!", false);
                RefreshPhoneUi();
            }

            // Occasional Wi-Fi library drop unless 4G is active
            if (wifiOutageActive)
            {
                wifiOutageTimer -= dt;
                if (wifiOutageTimer <= 0f)
                {
                    wifiOutageActive = false;
                    ShowPortalFeedback("Wi-Fi thư viện đã hồi phục!", new Color(0.14f, 0.50f, 0.24f, 1f));
                    RefreshPhoneUi();
                }
            }
            else
            {
                nextOutageCooldown -= dt;
                if (nextOutageCooldown <= 0f)
                {
                    nextOutageCooldown = Random.Range(15f, 22f);
                    if (!using4G)
                    {
                        wifiOutageActive = true;
                        wifiOutageTimer = 5.5f;
                        PushPhoneMessage("<color=#FF7878><b>Rớt Wi-Fi thư viện!</b></color> Bật 4G hoặc bấm F5 gấp!", true);
                        RefreshPhoneUi();
                    }
                }
            }

            // Simulate continuous seat drain + Phase 3 "Vét Slot 39/40" comeback
            bool anyNoteDirty = false;
            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                if (r.spec == null) continue;
                if (r.vetFlashTimer > 0f) r.vetFlashTimer = Mathf.Max(0f, r.vetFlashTimer - dt);
                if (!r.registered && r.openSeatsFloat > 0f)
                {
                    int before = Mathf.CeilToInt(r.openSeatsFloat);
                    r.openSeatsFloat = Mathf.Max(0f, r.openSeatsFloat - r.drainRate * dt);
                    int after = Mathf.CeilToInt(r.openSeatsFloat);
                    if (before > 0 && after == 0)
                    {
                        r.pendingSelected = false;
                        if (r.isTarget && r.isPriorityClass) anyNoteDirty = true;
                    }
                }
            }

            // Check if any unregistered target course has BOTH classes empty -> trigger Vét Slot!
            for (int p = 0; p < targetPlans.Count; p++)
            {
                var plan = targetPlans[p];
                if (plan.spec == null || savedClassByCourseId.ContainsKey(plan.spec.courseId)) continue;
                if (AreBothTargetClassesFull(plan.spec.courseId))
                {
                    plan.vetPendingTimer += dt;
                    if (plan.vetPendingTimer >= 2.0f)
                    {
                        plan.vetPendingTimer = 0f;
                        TriggerVetSlotForCourse(plan);
                        anyNoteDirty = true;
                    }
                }
            }

            if (anyNoteDirty) RefreshDeskNoteUi();

            if (savingInProgress)
            {
                saveDelayTimer -= dt;
                if (saveDelayTimer <= 0f)
                    ExecuteSavePendingSelection();
            }

            RefreshCourseListUi();
        }

        void HandleTypingShortcuts()
        {
            if (Input.GetKeyDown(KeyCode.F5))
            {
                FlashKey(0, 5, 12, false, true);
                HandleRefreshF5();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                FlashKey(2, 10, 11, false, true);
                BeginSavePendingSelection();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Backspace) && searchQuery.Length > 0)
            {
                searchQuery = searchQuery.Substring(0, searchQuery.Length - 1);
                FlashKey(0, 11, 12, false, true);
                RefreshFilterAndRowsVisibility();
                return;
            }

            string typed = Input.inputString;
            if (string.IsNullOrEmpty(typed)) return;
            bool changed = false;
            for (int i = 0; i < typed.Length; i++)
            {
                char ch = typed[i];
                if (char.IsLetterOrDigit(ch) && searchQuery.Length < 10)
                {
                    searchQuery += char.ToUpperInvariant(ch);
                    changed = true;
                    if (RQ01_LibraryStudyMinigame.TryMapCharToQwertyKey(ch, out int r, out int c, out int cols, out bool isSp))
                        FlashKey(r, c, cols, isSp, true);
                }
            }
            if (changed) RefreshFilterAndRowsVisibility();
        }

        void FlashKey(int row, int col, int colsInRow, bool isSpace, bool isPositive)
        {
            if (keyHighlightRt == null || keyHighlightImg == null) return;
            keyHighlightRt.anchoredPosition = isSpace
                ? RQ01_LibraryStudyMinigame.KeyGridToStagePos(4, 5, 11)
                : RQ01_LibraryStudyMinigame.KeyGridToStagePos(row, col, colsInRow);
            keyHighlightRt.sizeDelta = isSpace ? new Vector2(228f, 21f) : new Vector2(46f, 21f);
            keyHighlightImg.color = isPositive
                ? new Color(0.28f, 0.92f, 0.48f, 0.80f)
                : new Color(1f, 0.42f, 0.38f, 0.80f);
            keyFlashTimer = KeyFlashDuration;
        }

        bool AreBothTargetClassesFull(string courseId)
        {
            bool foundAny = false;
            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                if (r.spec == null || r.spec.courseId != courseId) continue;
                foundAny = true;
                if (Mathf.CeilToInt(r.openSeatsFloat) > 0) return false;
            }
            return foundAny;
        }

        void TriggerVetSlotForCourse(TargetPlanEntry plan)
        {
            CourseRowUi candidate = null;
            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                if (r.spec == null || r.spec.courseId != plan.spec.courseId) continue;
                if (!HasSavedScheduleConflict(r.shiftName))
                {
                    candidate = r;
                    break;
                }
                if (candidate == null) candidate = r;
            }
            if (candidate == null) return;

            plan.vetTriggered = true;
            candidate.openSeatsFloat = Random.Range(2f, 5f); // Re-opens around 36-38/40 -> 39/40 clutch!
            candidate.drainRate = 0.08f; // Slow drain during adjustment window
            candidate.vetFlashTimer = 3.5f;

            MinigameAudioController.EnsureInstance()?.PlayAlertWhistle();
            PushPhoneMessage($"<color=#56F090><b>VÉT SLOT!</b></color> Có SV hủy <b>{plan.spec.courseCode}</b> ({candidate.classCode}), mở lại chỗ kìa!", false);
            ShowPortalFeedback($"Đợt hiệu chỉnh: {plan.spec.courseCode} vừa mở thêm slot!", new Color(0.10f, 0.56f, 0.32f, 1f));
            RefreshPhoneUi();
        }

        bool HasSavedScheduleConflict(string shiftName)
        {
            foreach (var kv in savedShiftByCourseId)
                if (kv.Value == shiftName) return true;
            return false;
        }

        void HandleCourseCheckToggled(CourseRowUi row)
        {
            if (phase != Phase.CourseSelection || savingInProgress || row == null || row.spec == null || row.registered)
                return;
            if (savedClassByCourseId.ContainsKey(row.spec.courseId))
            {
                ShowPortalFeedback($"Đã chốt môn {row.spec.courseCode} rồi!", new Color(0.18f, 0.44f, 0.24f, 1f));
                return;
            }
            if (Mathf.CeilToInt(row.openSeatsFloat) <= 0)
            {
                errorCount++;
                ShowPortalFeedback($"{row.classCode}: 40/40 Đủ sĩ số!", new Color(0.76f, 0.16f, 0.14f, 1f));
                return;
            }

            MinigameAudioController.EnsureInstance()?.PlayClick();
            bool nextState = !row.pendingSelected;
            if (nextState)
            {
                // Ensure only 1 class per course is checked at a time
                for (int i = 0; i < courseRows.Count; i++)
                {
                    var other = courseRows[i];
                    if (other != row && other.spec != null && other.spec.courseId == row.spec.courseId)
                        other.pendingSelected = false;
                }
            }
            row.pendingSelected = nextState;
            RefreshCourseListUi();
        }

        void HandleRefreshF5()
        {
            if (phase != Phase.CourseSelection || savingInProgress) return;
            MinigameAudioController.EnsureInstance()?.PlayClick();
            if (wifiOutageActive)
            {
                wifiOutageActive = false;
                ShowPortalFeedback("F5 thành công! Đã kết nối lại cổng ĐKHP.", new Color(0.14f, 0.50f, 0.24f, 1f));
                RefreshPhoneUi();
            }
            else
            {
                ShowPortalFeedback("Đã làm mới sĩ số các lớp học phần!", new Color(0.16f, 0.36f, 0.62f, 1f));
            }
        }

        void BeginSavePendingSelection()
        {
            if (phase != Phase.CourseSelection || savingInProgress) return;

            int pendingCount = CountPendingRows();
            if (pendingCount == 0)
            {
                ShowPortalFeedback("Hãy tích chọn ít nhất 1 lớp trước khi Lưu!", new Color(0.74f, 0.38f, 0.08f, 1f));
                return;
            }

            MinigameAudioController.EnsureInstance()?.PlayClick();
            savingInProgress = true;
            saveDelayTimer = using4G ? 0.72f : 1.55f;
            ShowPortalFeedback(using4G ? "Đang gửi dữ liệu qua 4G..." : "Đang lưu kết quả lên HCMUS Portal...", new Color(0.14f, 0.40f, 0.72f, 1f));
            RefreshCourseListUi();
        }

        void ExecuteSavePendingSelection()
        {
            savingInProgress = false;

            if (wifiOutageActive && !using4G)
            {
                errorCount++;
                shell.TriggerShake(5f, 0.16f);
                MinigameAudioController.EnsureInstance()?.PlayFail();
                ShowPortalFeedback("504 Gateway Time-out! Bật 4G hoặc bấm F5!", new Color(0.80f, 0.14f, 0.14f, 1f));
                RefreshCourseListUi();
                return;
            }

            int savedNow = 0;
            int nonTargetIgnored = 0;
            string firstErr = null;
            var batchShifts = new HashSet<string>(savedShiftByCourseId.Values);

            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                if (r.spec == null || !r.pendingSelected) continue;
                r.pendingSelected = false;

                if (!r.isTarget)
                {
                    errorCount++;
                    nonTargetIgnored++;
                    continue;
                }
                if (savedClassByCourseId.ContainsKey(r.spec.courseId))
                    continue;

                if (Mathf.CeilToInt(r.openSeatsFloat) <= 0)
                {
                    errorCount++;
                    firstErr = firstErr ?? $"{r.spec.courseCode} ({r.classCode}): 40/40 Đủ sĩ số! Chọn lớp DP!";
                    continue;
                }
                if (batchShifts.Contains(r.shiftName))
                {
                    errorCount++;
                    firstErr = firstErr ?? $"Trùng lịch học ({r.shiftName})! Chọn lớp khác!";
                    continue;
                }

                // Commit valid target registration!
                r.registered = true;
                batchShifts.Add(r.shiftName);
                savedClassByCourseId[r.spec.courseId] = r.classCode;
                savedShiftByCourseId[r.spec.courseId] = r.shiftName;
                if (!registeredTargetOrder.Contains(r.spec.courseId))
                    registeredTargetOrder.Add(r.spec.courseId);
                if (r.isPriorityClass) priorityRegisteredCount++;
                savedNow++;
            }

            if (savedNow > 0 && string.IsNullOrEmpty(firstErr))
            {
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
                ShowPortalFeedback($"Đã lưu thành công {savedNow} môn! ({registeredTargetOrder.Count}/{RequiredTargets})",
                    new Color(0.12f, 0.54f, 0.24f, 1f));
            }
            else if (!string.IsNullOrEmpty(firstErr))
            {
                shell.TriggerShake(4f, 0.14f);
                MinigameAudioController.EnsureInstance()?.PlayFail();
                ShowPortalFeedback(firstErr, new Color(0.78f, 0.16f, 0.14f, 1f));
            }
            else if (nonTargetIgnored > 0)
            {
                shell.TriggerShake(4f, 0.12f);
                MinigameAudioController.EnsureInstance()?.PlayFail();
                ShowPortalFeedback("Môn không có trong Giấy Note kế hoạch!", new Color(0.78f, 0.16f, 0.14f, 1f));
            }

            RefreshDeskNoteUi();
            RefreshCourseListUi();

            if (registeredTargetOrder.Count >= RequiredTargets)
                FinishRegistration();
        }

        int CountPendingRows()
        {
            int count = 0;
            for (int i = 0; i < courseRows.Count; i++)
                if (courseRows[i].spec != null && courseRows[i].pendingSelected) count++;
            return count;
        }

        void RefreshDeptTabVisuals()
        {
            for (int t = 0; t < 5; t++)
            {
                bool active = (int)activeDept == t;
                if (deptTabBgs[t] != null)
                    deptTabBgs[t].color = active ? new Color(0.48f, 0.08f, 0.14f, 1f) : new Color(0.87f, 0.89f, 0.93f, 1f);
                if (deptTabLabels[t] != null)
                    deptTabLabels[t].color = active ? Color.white : new Color(0.20f, 0.24f, 0.32f, 1f);
            }
        }

        void RefreshFilterAndRowsVisibility()
        {
            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                if (r.spec == null)
                {
                    r.rowGo.SetActive(false);
                    continue;
                }

                bool matchesDept = activeDept switch
                {
                    DeptFilter.All => true,
                    DeptFilter.CSC => r.spec.courseCode.StartsWith("CSC", StringComparison.OrdinalIgnoreCase),
                    DeptFilter.MTH => r.spec.courseCode.StartsWith("MTH", StringComparison.OrdinalIgnoreCase),
                    DeptFilter.BAA => r.spec.courseCode.StartsWith("BAA", StringComparison.OrdinalIgnoreCase),
                    _ => !r.spec.courseCode.StartsWith("CSC", StringComparison.OrdinalIgnoreCase)
                         && !r.spec.courseCode.StartsWith("MTH", StringComparison.OrdinalIgnoreCase)
                         && !r.spec.courseCode.StartsWith("BAA", StringComparison.OrdinalIgnoreCase)
                };

                bool matchesQuery = string.IsNullOrEmpty(searchQuery)
                    || r.spec.courseCode.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0
                    || r.classCode.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0
                    || r.spec.courseName.IndexOf(searchQuery, StringComparison.OrdinalIgnoreCase) >= 0;

                r.rowGo.SetActive(matchesDept && matchesQuery);
            }

            if (coursesScrollRect != null)
                coursesScrollRect.verticalNormalizedPosition = 1f;
        }

        void RefreshDeskNoteUi()
        {
            for (int i = 0; i < targetPlans.Count; i++)
            {
                var p = targetPlans[i];
                if (p.lineText == null || p.spec == null) continue;

                if (savedClassByCourseId.TryGetValue(p.spec.courseId, out string savedCls))
                {
                    p.lineText.text =
                        $"<color=#1B6E35><b>[OK] <s>{p.spec.courseCode} · {savedCls}</s></b></color>\n" +
                        $"<size=9><color=#4F7A5A>Đã chốt ({savedShiftByCourseId[p.spec.courseId]})</color></size>";
                }
                else
                {
                    bool priFull = IsSpecificClassFull(p.spec.courseId, p.priorityClassCode);
                    bool vetActive = p.vetTriggered && !AreBothTargetClassesFull(p.spec.courseId);
                    string line1 = priFull
                        ? $"<color=#A83C12><b>[!] {p.spec.courseCode}</b></color> · <s>{p.priorityClassCode}</s>"
                        : $"<color=#232A38><b>[ ] {p.spec.courseCode}</b> · {p.priorityClassCode}</color>";
                    string line2 = vetActive
                        ? $"<size=9><color=#157038><b>VÉT SLOT! Chọn {p.priorityClassCode}/{p.backupClassCode}</b></color></size>"
                        : (priFull
                            ? $"<size=9><color=#9C4A08><b>DP: {p.backupClassCode} ({ShortShift(p.backupShift)})</b></color></size>"
                            : $"<size=9><color=#545C68>{ShortShift(p.priorityShift)} · DP: {p.backupClassCode}</color></size>");
                    p.lineText.text = line1 + "\n" + line2;
                }
            }
        }

        bool IsSpecificClassFull(string courseId, string classCode)
        {
            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                if (r.spec != null && r.spec.courseId == courseId && r.classCode == classCode)
                    return Mathf.CeilToInt(r.openSeatsFloat) <= 0;
            }
            return false;
        }

        void RefreshPhoneUi()
        {
            if (phoneNetBadgeText != null)
            {
                if (using4G)
                {
                    phoneNetBadgeText.text = "4G LTE";
                    phoneNetBadgeText.color = new Color(0.36f, 0.90f, 1f, 1f);
                }
                else if (wifiOutageActive)
                {
                    phoneNetBadgeText.text = "RỚT MẠNG";
                    phoneNetBadgeText.color = new Color(1f, 0.44f, 0.40f, 1f);
                }
                else
                {
                    phoneNetBadgeText.text = "Wi-Fi ●";
                    phoneNetBadgeText.color = new Color(0.46f, 0.94f, 0.62f, 1f);
                }
            }
            if (phoneToggle4GBg != null && phoneToggle4GLabel != null)
            {
                phoneToggle4GBg.color = using4G
                    ? new Color(0.14f, 0.60f, 0.56f, 1f)
                    : new Color(0.20f, 0.44f, 0.76f, 1f);
                phoneToggle4GLabel.text = using4G ? "TẮT 4G · VỀ WI-FI [TAB]" : "BẬT 4G HOTSPOT [TAB]";
            }
            RefreshPhoneDataUiOnly();
        }

        void RefreshPhoneDataUiOnly()
        {
            if (phoneDataText != null)
                phoneDataText.text = using4G ? $"4G Đang bật: {data4GPercent:0}%" : $"Data 4G: {data4GPercent:0}%";
            if (phoneDataFillImg != null)
            {
                phoneDataFillImg.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(data4GPercent / 100f), 1f);
                phoneDataFillImg.color = data4GPercent > 25f
                    ? new Color(0.26f, 0.78f, 0.96f, 1f)
                    : new Color(0.96f, 0.54f, 0.24f, 1f);
            }
        }

        void RefreshCourseListUi()
        {
            if (portalProgressText != null)
                portalProgressText.text = $"HCMUS Portal · Chốt: <color=#FFD966><b>{registeredTargetOrder.Count}/{RequiredTargets}</b></color>";

            if (portalNetText != null)
            {
                if (using4G)
                {
                    portalNetText.text = "4G LTE";
                    portalNetText.color = new Color(0.48f, 0.92f, 1f, 1f);
                }
                else if (wifiOutageActive)
                {
                    portalNetText.text = "Mất mạng!";
                    portalNetText.color = new Color(1f, 0.48f, 0.42f, 1f);
                }
                else
                {
                    portalNetText.text = "Wi-Fi ●";
                    portalNetText.color = new Color(0.56f, 0.96f, 0.68f, 1f);
                }
            }

            if (searchDisplayText != null)
            {
                if (string.IsNullOrEmpty(searchQuery))
                {
                    searchDisplayText.text = "Gõ mã HP...";
                    searchDisplayText.color = new Color(0.48f, 0.52f, 0.60f, 1f);
                }
                else
                {
                    bool caretOn = Mathf.FloorToInt(caretBlinkTimer * 2f) % 2 == 0;
                    searchDisplayText.text = caretOn ? searchQuery + "|" : searchQuery;
                    searchDisplayText.color = new Color(0.10f, 0.16f, 0.28f, 1f);
                }
            }

            int pendingCount = CountPendingRows();
            if (saveResultsBtn != null && saveResultsBtnImg != null && saveResultsBtnLabel != null)
            {
                saveResultsBtn.interactable = !savingInProgress;
                saveResultsBtnImg.color = savingInProgress
                    ? new Color(0.42f, 0.52f, 0.66f, 1f)
                    : (pendingCount > 0 ? new Color(0.12f, 0.46f, 0.78f, 1f) : new Color(0.32f, 0.44f, 0.58f, 1f));
                saveResultsBtnLabel.text = savingInProgress
                    ? "Đang lưu..."
                    : $"Lưu kết quả ({pendingCount})";
            }

            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                if (r.spec == null || !r.rowGo.activeSelf) continue;

                int openSeats = Mathf.Clamp(Mathf.CeilToInt(r.openSeatsFloat), 0, MaxCapacity);
                int enrolled = MaxCapacity - openSeats;
                bool courseDone = savedClassByCourseId.ContainsKey(r.spec.courseId);

                r.seatsTxt.text = $"{enrolled}/{MaxCapacity}";
                r.seatsTxt.color = openSeats <= 0
                    ? new Color(0.76f, 0.16f, 0.14f, 1f)
                    : (openSeats <= 5 ? new Color(0.82f, 0.42f, 0.06f, 1f) : new Color(0.16f, 0.46f, 0.24f, 1f));

                if (r.registered)
                    r.bgImg.color = new Color(0.86f, 0.96f, 0.89f, 1f);
                else if (r.pendingSelected)
                    r.bgImg.color = new Color(0.87f, 0.93f, 1f, 1f);
                else if (r.vetFlashTimer > 0f && Mathf.Sin(r.vetFlashTimer * 10f) > 0f)
                    r.bgImg.color = new Color(0.84f, 0.98f, 0.86f, 1f);
                else
                    r.bgImg.color = (i % 2 == 0) ? Color.white : new Color(0.965f, 0.975f, 0.99f, 1f);

                bool canClick = !r.registered && !courseDone && openSeats > 0 && !savingInProgress;
                r.selectBtn.interactable = canClick;

                if (r.registered)
                {
                    r.selectBtnImg.color = new Color(0.16f, 0.58f, 0.30f, 1f);
                    r.selectBtnTxt.text = "V";
                    r.selectBtnTxt.color = Color.white;
                }
                else if (r.pendingSelected)
                {
                    r.selectBtnImg.color = new Color(0.15f, 0.46f, 0.80f, 1f);
                    r.selectBtnTxt.text = "*";
                    r.selectBtnTxt.color = Color.white;
                }
                else if (openSeats <= 0)
                {
                    r.selectBtnImg.color = new Color(0.88f, 0.88f, 0.90f, 1f);
                    r.selectBtnTxt.text = "×";
                    r.selectBtnTxt.color = new Color(0.58f, 0.30f, 0.30f, 1f);
                }
                else
                {
                    r.selectBtnImg.color = Color.white;
                    r.selectBtnTxt.text = "";
                }
            }
        }

        void ShowPortalFeedback(string msg, Color col)
        {
            if (footerFeedbackText == null) return;
            footerFeedbackText.text = msg;
            footerFeedbackText.color = col;
            feedbackResetTimer = 2.4f;
        }

        void ResetFooterFeedback()
        {
            if (footerFeedbackText == null) return;
            footerFeedbackText.text = "Tích chọn theo giấy note rồi bấm Lưu kết quả [Enter]";
            footerFeedbackText.color = new Color(0.24f, 0.28f, 0.36f, 1f);
        }

        void FinishRegistration()
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            int bonusCoins = priorityRegisteredCount >= 4 && errorCount <= 2
                ? 40
                : (priorityRegisteredCount >= 3 ? 20 : 0);

            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            int currentDay = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);
            if (slot != null)
            {
                slot.SaveRegisteredCourses(registeredTargetOrder, currentDay);
                GameSession.Instance?.SaveCurrentSlot();
            }

            var names = new List<string>(registeredTargetOrder.Count);
            for (int i = 0; i < registeredTargetOrder.Count; i++)
            {
                var spec = CourseCatalog.FindById(registeredTargetOrder[i]);
                names.Add(spec != null ? $"{spec.courseCode} ({spec.buildingName})" : registeredTargetOrder[i]);
            }

            string rank = (priorityRegisteredCount >= 4 && errorCount <= 2)
                ? "RANK S"
                : (priorityRegisteredCount >= 2 ? "RANK A" : "RANK B");
            Color rCol = rank == "RANK S"
                ? new Color(0.86f, 0.52f, 0.06f, 1f)
                : new Color(0.18f, 0.56f, 0.30f, 1f);

            pendingResult = MinigameResult.Success(q.questId,
                $"Hoàn thành Đăng ký Tín chỉ: 5/20 học phần (mở lại Ngày {currentDay + SaveSlotData.CourseRegistrationCooldownDays})!",
                bonusCoins: bonusCoins);

            shell.ShowResult(rank, rCol, "CHỐT SỔ TÍN CHỈ THÀNH CÔNG!",
                $"Đã đăng ký <b>5/5</b> học phần ({priorityRegisteredCount}/5 lớp ưu tiên): <b>{string.Join(", ", names)}</b>\n" +
                $"Thưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b> · Vào lớp học ở <b>Tòa học</b> (hồi 1 ngày/môn). Đợt mới sau 2 tháng!",
                () => CompleteMinigame(pendingResult));
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            savingInProgress = false;
            if (shell != null) shell.HideAll();
        }
    }
}
