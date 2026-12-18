using System.Collections.Generic;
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

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-04: Đăng ký Tín chỉ (1st-person Library Laptop — HCMUS Portal).
    /// Uses the same 32-bit library desk &amp; laptop backdrop as RQ-01 (no overlaid hands).
    /// Phase 1: Credentials are pre-filled; spam the Đăng nhập button (Click / Space / Enter / F5) to push through portal congestion.
    /// Phase 2: HCMUS Portal course registration table with 20 courses and 5 randomly assigned target courses while seats drop continuously.
    /// Completing locks RQ-04 for 60 in-game days (2 months) and unlocks those 5 courses inside RQ-03.
    /// </summary>
    public sealed class RQ04_CourseRegistrationMinigame : MinigameBase
    {
        const string PreFilledUsername = "24120001";
        const string PreFilledPasswordMask = "••••••••••";
        const float LagDrainPerSecond = 16.0f;
        const float LagSpamGain = 12.5f;
        const float SelectionDurationSeconds = 40.0f;
        const float KeyFlashDuration = 0.14f;
        const int RequiredTargets = 5;

        enum Phase { Intro, LoginSpam, CourseSelection, Result }

        sealed class CourseRowUi
        {
            public CourseSpec spec;
            public GameObject rowGo;
            public Image bgImg;
            public TextMeshProUGUI codeTxt;
            public TextMeshProUGUI nameTxt;
            public TextMeshProUGUI seatsTxt;
            public Button selectBtn;
            public Image selectBtnImg;
            public TextMeshProUGUI selectBtnTxt;
            public float seatsFloat;
            public float drainRate;
            public bool isTarget;
            public bool registered;
        }

        MinigameStageShell shell;

        // Keyboard highlight over the 5-row QWERTY keyboard (matching RQ-01)
        Image keyHighlightImg;
        RectTransform keyHighlightRt;
        float keyFlashTimer;

        // Phase 1 UI (HCMUS Portal – Đăng nhập)
        GameObject loginPanel;
        TextMeshProUGUI loginStatusText;
        Image lagBarFill;
        TextMeshProUGUI lagBarPercentText;
        Button loginSubmitButton;
        RectTransform loginSubmitBtnRt;
        float loginBtnBounceTimer;

        // Phase 2 UI (HCMUS Portal – Đăng Ký Học Phần)
        GameObject courseListPanel;
        TextMeshProUGUI portalOnlineText;
        TextMeshProUGUI selectionSummaryLineText;
        TextMeshProUGUI targetCoursesLineText;
        TextMeshProUGUI footerFeedbackText;
        TextMeshProUGUI footerProgressBadgeText;
        ScrollRect coursesScrollRect;
        readonly List<CourseRowUi> courseRows = new List<CourseRowUi>(20);
        readonly HashSet<string> targetCourseIdSet = new HashSet<string>();
        readonly List<string> registeredTargetOrder = new List<string>(RequiredTargets);

        Phase phase;
        float lagProgress;
        float selectionTimeLeft;
        float onlineJitterTimer;
        float feedbackResetTimer;
        int currentOnlineCount = 4912;
        int lastLoginSpamFrame = -1;
        MinigameResult pendingResult;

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
                laptopStageSp, new Vector2(880f, 495f));
            shell.SetHeader("Q4 · ĐĂNG KÝ TÍN CHỈ KHTN — HCMUS PORTAL",
                "Tài khoản đã điền sẵn · Spam nút Đăng nhập [Click / Space / Enter] rồi chọn đủ 5/20 môn mục tiêu");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            if (shell.StageBackground != null)
            {
                shell.StageBackground.color = Color.white;
                shell.StageBackground.preserveAspect = false;
            }

            // 1. Laptop screen viewport framed flush inside q1-library-stage.png bezel (x=98..342, y=18..142 on 440x248)
            var screenGo = new GameObject("PortalLaptopScreen", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            screenGo.transform.SetParent(stage, false);
            var screenRt = screenGo.GetComponent<RectTransform>();
            screenRt.anchorMin = new Vector2(0.223f, 0.427f);
            screenRt.anchorMax = new Vector2(0.777f, 0.927f);
            screenRt.offsetMin = Vector2.zero;
            screenRt.offsetMax = Vector2.zero;
            screenGo.GetComponent<Image>().color = new Color(0.84f, 0.84f, 0.84f, 1f);

            BuildLoginPhaseUi(screenRt, bodyFont, bodyBold, roundedSp);
            BuildCourseSelectionUi(screenRt, bodyFont, bodyBold, roundedSp);

            // 2. Active keycap flash highlight + crisp QWERTY keyboard labels (matching RQ-01, no overlaid hands)
            keyHighlightImg = UiFactory.CreatePanel("ActiveKeyHighlight", stage, new Color(0.28f, 0.92f, 0.48f, 0f), null, false);
            keyHighlightRt = keyHighlightImg.rectTransform;
            keyHighlightRt.anchorMin = keyHighlightRt.anchorMax = new Vector2(0.5f, 0.5f);
            keyHighlightRt.anchoredPosition = KeyGridToStagePos(4, 5, 11);
            keyHighlightRt.sizeDelta = new Vector2(180f, 15f);

            BuildKeyboardKeyLabels(stage, bodyBold);
        }

        void BuildLoginPhaseUi(Transform parent, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            loginPanel = new GameObject("LoginPhasePanel", typeof(RectTransform));
            loginPanel.transform.SetParent(parent, false);
            UiFactory.StretchFill(loginPanel.GetComponent<RectTransform>());

            // Background stripes matching HCMUS Portal – Đăng nhập
            var maroonTop = UiFactory.CreatePanel("MaroonHeaderBg", loginPanel.transform, new Color(0.557f, 0.106f, 0.169f, 1f), null, false);
            maroonTop.rectTransform.anchorMin = new Vector2(0f, 0.62f);
            maroonTop.rectTransform.anchorMax = new Vector2(1f, 1f);
            maroonTop.rectTransform.offsetMin = Vector2.zero;
            maroonTop.rectTransform.offsetMax = Vector2.zero;

            var portalTitle = UiFactory.CreateText("PortalLoginTitle", loginPanel.transform, "HCMUS Portal – Đăng nhập",
                bodyBold, 12.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Italic);
            portalTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.88f);
            portalTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.99f);
            portalTitle.rectTransform.offsetMin = Vector2.zero;
            portalTitle.rectTransform.offsetMax = Vector2.zero;

            var crimsonStripe = UiFactory.CreatePanel("CrimsonStripe", loginPanel.transform, new Color(0.769f, 0.145f, 0.188f, 1f), null, false);
            crimsonStripe.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            crimsonStripe.rectTransform.anchorMax = new Vector2(1f, 0.62f);
            crimsonStripe.rectTransform.offsetMin = Vector2.zero;
            crimsonStripe.rectTransform.offsetMax = Vector2.zero;

            var midGreyBand = UiFactory.CreatePanel("MidGreyBand", loginPanel.transform, new Color(0.651f, 0.651f, 0.651f, 1f), null, false);
            midGreyBand.rectTransform.anchorMin = new Vector2(0f, 0.43f);
            midGreyBand.rectTransform.anchorMax = new Vector2(1f, 0.56f);
            midGreyBand.rectTransform.offsetMin = Vector2.zero;
            midGreyBand.rectTransform.offsetMax = Vector2.zero;

            var bottomGreyBg = UiFactory.CreatePanel("BottomGreyBg", loginPanel.transform, new Color(0.835f, 0.835f, 0.835f, 1f), null, false);
            bottomGreyBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomGreyBg.rectTransform.anchorMax = new Vector2(1f, 0.43f);
            bottomGreyBg.rectTransform.offsetMin = Vector2.zero;
            bottomGreyBg.rectTransform.offsetMax = Vector2.zero;

            // Decorative subtle links below card (matching HCMUS Portal)
            CreateSubtleFooterPill(loginPanel.transform, "ForgotPill", "Quên mật khẩu?", bodyFont,
                new Vector2(0.28f, 0.025f), new Vector2(0.49f, 0.105f), roundedSp);
            CreateSubtleFooterPill(loginPanel.transform, "ActivatePill", "Kích hoạt tài khoản?", bodyFont,
                new Vector2(0.51f, 0.025f), new Vector2(0.72f, 0.105f), roundedSp);

            // Centered White Login Form Card
            var cardBorder = UiFactory.CreatePanel("LoginCardBorder", loginPanel.transform, new Color(0.76f, 0.76f, 0.76f, 1f), null, false);
            cardBorder.rectTransform.anchorMin = new Vector2(0.248f, 0.125f);
            cardBorder.rectTransform.anchorMax = new Vector2(0.752f, 0.875f);
            cardBorder.rectTransform.offsetMin = Vector2.zero;
            cardBorder.rectTransform.offsetMax = Vector2.zero;

            var formCard = UiFactory.CreatePanel("LoginFormCard", cardBorder.transform, Color.white, null, false);
            UiFactory.StretchFill(formCard.rectTransform, 1f, 1f, 1f, 1f);

            var hintTxt = UiFactory.CreateText("LoginHint", formCard.transform, "Hãy dùng tài khoản của bạn để đăng nhập",
                bodyFont, 8.0f, new Color(0.32f, 0.34f, 0.38f, 1f), TextAlignmentOptions.MidlineLeft);
            hintTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.885f);
            hintTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.975f);
            hintTxt.rectTransform.offsetMin = Vector2.zero;
            hintTxt.rectTransform.offsetMax = Vector2.zero;

            var userLbl = UiFactory.CreateText("UserLabel", formCard.transform, "Tên đăng nhập",
                bodyBold, 8.2f, new Color(0.14f, 0.16f, 0.20f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            userLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.79f);
            userLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.88f);
            userLbl.rectTransform.offsetMin = Vector2.zero;
            userLbl.rectTransform.offsetMax = Vector2.zero;

            CreatePrefilledFieldBox(formCard.transform, "PrefilledUsername", PreFilledUsername, bodyBold,
                new Vector2(0.06f, 0.665f), new Vector2(0.94f, 0.79f));

            var passLbl = UiFactory.CreateText("PassLabel", formCard.transform, "Mật khẩu",
                bodyBold, 8.2f, new Color(0.14f, 0.16f, 0.20f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            passLbl.rectTransform.anchorMin = new Vector2(0.06f, 0.57f);
            passLbl.rectTransform.anchorMax = new Vector2(0.94f, 0.655f);
            passLbl.rectTransform.offsetMin = Vector2.zero;
            passLbl.rectTransform.offsetMax = Vector2.zero;

            CreatePrefilledFieldBox(formCard.transform, "PrefilledPassword", PreFilledPasswordMask, bodyBold,
                new Vector2(0.06f, 0.445f), new Vector2(0.94f, 0.57f));

            // Middle verification / queue spam box (replaces reCAPTCHA slot with live spam progress)
            var queueBoxBorder = UiFactory.CreatePanel("QueueBoxBorder", formCard.transform, new Color(0.82f, 0.84f, 0.87f, 1f), null, false);
            queueBoxBorder.rectTransform.anchorMin = new Vector2(0.06f, 0.20f);
            queueBoxBorder.rectTransform.anchorMax = new Vector2(0.94f, 0.415f);
            queueBoxBorder.rectTransform.offsetMin = Vector2.zero;
            queueBoxBorder.rectTransform.offsetMax = Vector2.zero;

            var queueBox = UiFactory.CreatePanel("QueueBoxInner", queueBoxBorder.transform, new Color(0.976f, 0.980f, 0.988f, 1f), null, false);
            UiFactory.StretchFill(queueBox.rectTransform, 1f, 1f, 1f, 1f);

            loginStatusText = UiFactory.CreateText("LoginStatusText", queueBox.transform,
                "Cổng đang nghẽn (4,912 SV) · Spam Đăng nhập!",
                bodyBold, 7.6f, new Color(0.72f, 0.16f, 0.14f, 1f), TextAlignmentOptions.MidlineLeft);
            loginStatusText.rectTransform.anchorMin = new Vector2(0.04f, 0.52f);
            loginStatusText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            loginStatusText.rectTransform.offsetMin = Vector2.zero;
            loginStatusText.rectTransform.offsetMax = Vector2.zero;

            var lagTrack = UiFactory.CreatePanel("LagBarTrack", queueBox.transform, new Color(0.16f, 0.20f, 0.27f, 1f), roundedSp, false);
            lagTrack.rectTransform.anchorMin = new Vector2(0.04f, 0.10f);
            lagTrack.rectTransform.anchorMax = new Vector2(0.96f, 0.50f);
            lagTrack.rectTransform.offsetMin = Vector2.zero;
            lagTrack.rectTransform.offsetMax = Vector2.zero;

            lagBarFill = UiFactory.CreatePanel("LagBarFill", lagTrack.transform, new Color(0.20f, 0.56f, 0.84f, 1f), roundedSp, false);
            lagBarFill.rectTransform.anchorMin = Vector2.zero;
            lagBarFill.rectTransform.anchorMax = new Vector2(0.12f, 1f);
            lagBarFill.rectTransform.offsetMin = new Vector2(1.5f, 1.5f);
            lagBarFill.rectTransform.offsetMax = new Vector2(-1.5f, -1.5f);

            lagBarPercentText = UiFactory.CreateText("LagPct", lagTrack.transform, "ĐANG VÀO PORTAL: 12%",
                bodyBold, 7.8f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(lagBarPercentText.rectTransform);

            // Bottom row: [v] Lưu thông tin (left) + dark charcoal Đăng nhập button (right)
            var checkBorder = UiFactory.CreatePanel("SaveInfoCheckBorder", formCard.transform, new Color(0.55f, 0.58f, 0.62f, 1f), null, false);
            checkBorder.rectTransform.anchorMin = checkBorder.rectTransform.anchorMax = new Vector2(0.085f, 0.105f);
            checkBorder.rectTransform.sizeDelta = new Vector2(11f, 11f);
            checkBorder.rectTransform.anchoredPosition = Vector2.zero;

            var checkFill = UiFactory.CreatePanel("SaveInfoCheckFill", checkBorder.transform, new Color(0.20f, 0.48f, 0.72f, 1f), null, false);
            UiFactory.StretchFill(checkFill.rectTransform, 1f, 1f, 1f, 1f);

            var checkMark = UiFactory.CreateText("CheckMark", checkFill.transform, "V",
                bodyBold, 7.0f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(checkMark.rectTransform);

            var saveInfoTxt = UiFactory.CreateText("SaveInfoTxt", formCard.transform, "Lưu thông tin",
                bodyFont, 7.8f, new Color(0.32f, 0.34f, 0.38f, 1f), TextAlignmentOptions.MidlineLeft);
            saveInfoTxt.rectTransform.anchorMin = new Vector2(0.125f, 0.045f);
            saveInfoTxt.rectTransform.anchorMax = new Vector2(0.52f, 0.165f);
            saveInfoTxt.rectTransform.offsetMin = Vector2.zero;
            saveInfoTxt.rectTransform.offsetMax = Vector2.zero;

            var btnImg = UiFactory.CreatePanel("BtnLoginSubmit", formCard.transform, new Color(0.18f, 0.18f, 0.18f, 1f), roundedSp, true);
            loginSubmitBtnRt = btnImg.rectTransform;
            loginSubmitBtnRt.anchorMin = new Vector2(0.54f, 0.04f);
            loginSubmitBtnRt.anchorMax = new Vector2(0.94f, 0.17f);
            loginSubmitBtnRt.offsetMin = Vector2.zero;
            loginSubmitBtnRt.offsetMax = Vector2.zero;

            loginSubmitButton = btnImg.gameObject.AddComponent<Button>();
            loginSubmitButton.targetGraphic = btnImg;
            var btnColors = loginSubmitButton.colors;
            btnColors.normalColor = Color.white;
            btnColors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            btnColors.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            btnColors.selectedColor = Color.white;
            loginSubmitButton.colors = btnColors;
            loginSubmitButton.onClick.AddListener(HandleLoginSpamPressed);

            var btnTxt = UiFactory.CreateText("Label", btnImg.transform, "Đăng nhập",
                bodyBold, 9.2f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(btnTxt.rectTransform, 4f, 1f, 4f, 1f);
        }

        static void CreatePrefilledFieldBox(Transform parent, string name, string value, TMP_FontAsset font,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            var border = UiFactory.CreatePanel(name + "_Border", parent, new Color(0.72f, 0.78f, 0.87f, 1f), null, false);
            border.rectTransform.anchorMin = anchorMin;
            border.rectTransform.anchorMax = anchorMax;
            border.rectTransform.offsetMin = Vector2.zero;
            border.rectTransform.offsetMax = Vector2.zero;

            var inner = UiFactory.CreatePanel(name, border.transform, new Color(0.902f, 0.933f, 0.980f, 1f), null, false);
            UiFactory.StretchFill(inner.rectTransform, 1f, 1f, 1f, 1f);

            var txt = UiFactory.CreateText("Value", inner.transform, value,
                font, 9.2f, new Color(0.11f, 0.16f, 0.25f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.StretchFill(txt.rectTransform, 6f, 0f, 6f, 0f);
        }

        static void CreateSubtleFooterPill(Transform parent, string name, string label, TMP_FontAsset font,
            Vector2 anchorMin, Vector2 anchorMax, Sprite roundedSp)
        {
            var pill = UiFactory.CreatePanel(name, parent, new Color(0.90f, 0.90f, 0.90f, 0.96f), roundedSp, false);
            pill.rectTransform.anchorMin = anchorMin;
            pill.rectTransform.anchorMax = anchorMax;
            pill.rectTransform.offsetMin = Vector2.zero;
            pill.rectTransform.offsetMax = Vector2.zero;

            var txt = UiFactory.CreateText("Text", pill.transform, label,
                font, 7.2f, new Color(0.36f, 0.36f, 0.36f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(txt.rectTransform, 3f, 0f, 3f, 0f);
        }

        void BuildCourseSelectionUi(Transform parent, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            courseListPanel = new GameObject("CourseListPhasePanel", typeof(RectTransform));
            courseListPanel.transform.SetParent(parent, false);
            UiFactory.StretchFill(courseListPanel.GetComponent<RectTransform>());

            // Top maroon portal header bar
            var topBar = UiFactory.CreatePanel("PortalTopBar", courseListPanel.transform, new Color(0.478f, 0.067f, 0.125f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.875f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            var brandTxt = UiFactory.CreateText("Brand", topBar.transform, "HCMUS Portal",
                bodyBold, 11.2f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Italic);
            brandTxt.rectTransform.anchorMin = new Vector2(0.025f, 0f);
            brandTxt.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            brandTxt.rectTransform.offsetMin = Vector2.zero;
            brandTxt.rectTransform.offsetMax = Vector2.zero;

            portalOnlineText = UiFactory.CreateText("OnlineCount", topBar.transform, "● 4,912 SV online",
                bodyBold, 8.2f, new Color(0.62f, 1f, 0.72f, 1f), TextAlignmentOptions.MidlineRight);
            portalOnlineText.rectTransform.anchorMin = new Vector2(0.55f, 0f);
            portalOnlineText.rectTransform.anchorMax = new Vector2(0.975f, 1f);
            portalOnlineText.rectTransform.offsetMin = Vector2.zero;
            portalOnlineText.rectTransform.offsetMax = Vector2.zero;

            // Left grey sidebar matching HCMUS Portal
            var sidebar = UiFactory.CreatePanel("PortalSidebar", courseListPanel.transform, new Color(0.882f, 0.882f, 0.882f, 1f), null, false);
            sidebar.rectTransform.anchorMin = new Vector2(0f, 0f);
            sidebar.rectTransform.anchorMax = new Vector2(0.205f, 0.875f);
            sidebar.rectTransform.offsetMin = Vector2.zero;
            sidebar.rectTransform.offsetMax = Vector2.zero;

            CreateSidebarItem(sidebar.transform, "NavGroup", "Đăng ký HP", bodyBold,
                new Color(0.20f, 0.478f, 0.718f, 1f), Color.white, FontStyles.Bold, 0.87f, 1.00f);
            CreateSidebarItem(sidebar.transform, "NavActive", "Đăng ký HP", bodyFont,
                new Color(0.40f, 0.40f, 0.40f, 1f), Color.white, FontStyles.Normal, 0.74f, 0.87f);
            CreateSidebarItem(sidebar.transform, "NavResult", "Kết quả ĐKHP", bodyFont,
                Color.clear, new Color(0.20f, 0.20f, 0.20f, 1f), FontStyles.Normal, 0.61f, 0.74f);
            CreateSidebarItem(sidebar.transform, "NavHistory", "Lịch sử ĐKHP", bodyFont,
                Color.clear, new Color(0.20f, 0.20f, 0.20f, 1f), FontStyles.Normal, 0.48f, 0.61f);

            // Right white main content area
            var mainArea = UiFactory.CreatePanel("PortalMainContent", courseListPanel.transform, Color.white, null, false);
            mainArea.rectTransform.anchorMin = new Vector2(0.205f, 0f);
            mainArea.rectTransform.anchorMax = new Vector2(1f, 0.875f);
            mainArea.rectTransform.offsetMin = Vector2.zero;
            mainArea.rectTransform.offsetMax = Vector2.zero;

            var pageHeading = UiFactory.CreateText("PageHeading", mainArea.transform, "Đăng Ký Học Phần 26-27/HK1",
                bodyBold, 10.8f, new Color(0.11f, 0.286f, 0.471f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            pageHeading.rectTransform.anchorMin = new Vector2(0.03f, 0.885f);
            pageHeading.rectTransform.anchorMax = new Vector2(0.97f, 0.99f);
            pageHeading.rectTransform.offsetMin = Vector2.zero;
            pageHeading.rectTransform.offsetMax = Vector2.zero;

            // Light blue-grey info box (time left, count, target courses)
            var infoBox = UiFactory.CreatePanel("InfoBanner", mainArea.transform, new Color(0.945f, 0.961f, 0.976f, 1f), roundedSp, false);
            infoBox.rectTransform.anchorMin = new Vector2(0.03f, 0.655f);
            infoBox.rectTransform.anchorMax = new Vector2(0.97f, 0.875f);
            infoBox.rectTransform.offsetMin = Vector2.zero;
            infoBox.rectTransform.offsetMax = Vector2.zero;

            selectionSummaryLineText = UiFactory.CreateText("SummaryLine", infoBox.transform, "",
                bodyFont, 8.2f, new Color(0.16f, 0.20f, 0.26f, 1f), TextAlignmentOptions.MidlineLeft);
            selectionSummaryLineText.richText = true;
            selectionSummaryLineText.rectTransform.anchorMin = new Vector2(0.02f, 0.56f);
            selectionSummaryLineText.rectTransform.anchorMax = new Vector2(0.98f, 0.96f);
            selectionSummaryLineText.rectTransform.offsetMin = Vector2.zero;
            selectionSummaryLineText.rectTransform.offsetMax = Vector2.zero;

            targetCoursesLineText = UiFactory.CreateText("TargetsLine", infoBox.transform, "",
                bodyFont, 7.4f, new Color(0.20f, 0.24f, 0.30f, 1f), TextAlignmentOptions.TopLeft);
            targetCoursesLineText.richText = true;
            targetCoursesLineText.rectTransform.anchorMin = new Vector2(0.02f, 0.04f);
            targetCoursesLineText.rectTransform.anchorMax = new Vector2(0.98f, 0.56f);
            targetCoursesLineText.rectTransform.offsetMin = Vector2.zero;
            targetCoursesLineText.rectTransform.offsetMax = Vector2.zero;

            // Table header row
            var tableHeader = UiFactory.CreatePanel("TableHeader", mainArea.transform, new Color(0.910f, 0.922f, 0.937f, 1f), null, false);
            tableHeader.rectTransform.anchorMin = new Vector2(0.03f, 0.565f);
            tableHeader.rectTransform.anchorMax = new Vector2(0.97f, 0.642f);
            tableHeader.rectTransform.offsetMin = Vector2.zero;
            tableHeader.rectTransform.offsetMax = Vector2.zero;

            CreateTableHeaderCell(tableHeader.transform, "Mã MH", bodyBold, 0.01f, 0.21f, TextAlignmentOptions.MidlineLeft);
            CreateTableHeaderCell(tableHeader.transform, "Tên môn học", bodyBold, 0.22f, 0.68f, TextAlignmentOptions.MidlineLeft);
            CreateTableHeaderCell(tableHeader.transform, "Chỗ trống", bodyBold, 0.69f, 0.85f, TextAlignmentOptions.Center);
            CreateTableHeaderCell(tableHeader.transform, "Chọn", bodyBold, 0.86f, 0.99f, TextAlignmentOptions.Center);

            // ScrollRect for all 20 courses
            var scrollGo = new GameObject("CoursesScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(mainArea.transform, false);
            var sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.03f, 0.135f);
            sRt.anchorMax = new Vector2(0.97f, 0.562f);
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
            vlg.padding = new RectOffset(0, 0, 1, 2);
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
            coursesScrollRect.scrollSensitivity = 26f;

            courseRows.Clear();
            var all = CourseCatalog.AllCourses;
            for (int i = 0; i < all.Length; i++)
            {
                CourseSpec spec = all[i];
                var rowBg = UiFactory.CreatePanel($"CourseRow_{spec.courseId}", cRt, Color.white, null, false);
                rowBg.rectTransform.sizeDelta = new Vector2(0f, 20f);
                var rowLe = rowBg.gameObject.AddComponent<LayoutElement>();
                rowLe.minHeight = 20f;
                rowLe.preferredHeight = 20f;

                // Subtle bottom divider
                var divider = UiFactory.CreatePanel("Divider", rowBg.transform, new Color(0.89f, 0.91f, 0.93f, 1f), null, false);
                divider.rectTransform.anchorMin = new Vector2(0f, 0f);
                divider.rectTransform.anchorMax = new Vector2(1f, 0.05f);
                divider.rectTransform.offsetMin = Vector2.zero;
                divider.rectTransform.offsetMax = Vector2.zero;

                var codeTxt = UiFactory.CreateText("Code", rowBg.transform, spec.courseCode,
                    bodyBold, 7.8f, new Color(0.18f, 0.22f, 0.28f, 1f), TextAlignmentOptions.MidlineLeft);
                codeTxt.rectTransform.anchorMin = new Vector2(0.01f, 0.05f);
                codeTxt.rectTransform.anchorMax = new Vector2(0.21f, 0.98f);
                codeTxt.rectTransform.offsetMin = Vector2.zero;
                codeTxt.rectTransform.offsetMax = Vector2.zero;

                var nameTxt = UiFactory.CreateText("CourseName", rowBg.transform, spec.courseName,
                    bodyFont, 7.8f, new Color(0.14f, 0.18f, 0.24f, 1f), TextAlignmentOptions.MidlineLeft);
                nameTxt.overflowMode = TextOverflowModes.Ellipsis;
                nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
                nameTxt.rectTransform.anchorMin = new Vector2(0.22f, 0.05f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.68f, 0.98f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                var seatsTxt = UiFactory.CreateText("Seats", rowBg.transform, "25/40",
                    bodyBold, 7.6f, new Color(0.18f, 0.44f, 0.24f, 1f), TextAlignmentOptions.Center);
                seatsTxt.rectTransform.anchorMin = new Vector2(0.69f, 0.05f);
                seatsTxt.rectTransform.anchorMax = new Vector2(0.85f, 0.98f);
                seatsTxt.rectTransform.offsetMin = Vector2.zero;
                seatsTxt.rectTransform.offsetMax = Vector2.zero;

                // Checkbox-style register button in "Chọn" column
                var checkBorder = UiFactory.CreatePanel("BtnRegBorder", rowBg.transform, new Color(0.55f, 0.62f, 0.70f, 1f), null, false);
                checkBorder.rectTransform.anchorMin = checkBorder.rectTransform.anchorMax = new Vector2(0.925f, 0.52f);
                checkBorder.rectTransform.sizeDelta = new Vector2(13f, 13f);
                checkBorder.rectTransform.anchoredPosition = Vector2.zero;

                var btnImg = UiFactory.CreatePanel("BtnReg", checkBorder.transform, Color.white, null, true);
                UiFactory.StretchFill(btnImg.rectTransform, 1f, 1f, 1f, 1f);
                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                var cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(0.90f, 0.96f, 1f, 1f);
                cb.pressedColor = new Color(0.78f, 0.88f, 0.98f, 1f);
                cb.disabledColor = new Color(0.86f, 0.88f, 0.90f, 1f);
                btn.colors = cb;

                var btnTxt = UiFactory.CreateText("Mark", btnImg.transform, "",
                    bodyBold, 8.2f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(btnTxt.rectTransform);

                var row = new CourseRowUi
                {
                    spec = spec,
                    rowGo = rowBg.gameObject,
                    bgImg = rowBg,
                    codeTxt = codeTxt,
                    nameTxt = nameTxt,
                    seatsTxt = seatsTxt,
                    selectBtn = btn,
                    selectBtnImg = btnImg,
                    selectBtnTxt = btnTxt
                };
                btn.onClick.AddListener(() => HandleCourseRegisterClicked(row));
                courseRows.Add(row);
            }

            // Bottom footer: hint/feedback left + HCMUS blue badge right (matching screenshot)
            footerFeedbackText = UiFactory.CreateText("FooterFeedback", mainArea.transform,
                "Cuộn bảng & tích chọn đủ 5 môn mục tiêu (*)",
                bodyFont, 7.6f, new Color(0.32f, 0.36f, 0.42f, 1f), TextAlignmentOptions.MidlineLeft);
            footerFeedbackText.rectTransform.anchorMin = new Vector2(0.03f, 0.015f);
            footerFeedbackText.rectTransform.anchorMax = new Vector2(0.71f, 0.125f);
            footerFeedbackText.rectTransform.offsetMin = Vector2.zero;
            footerFeedbackText.rectTransform.offsetMax = Vector2.zero;

            var blueBadge = UiFactory.CreatePanel("PortalActionBadge", mainArea.transform, new Color(0.20f, 0.478f, 0.718f, 1f), roundedSp, false);
            blueBadge.rectTransform.anchorMin = new Vector2(0.73f, 0.02f);
            blueBadge.rectTransform.anchorMax = new Vector2(0.97f, 0.12f);
            blueBadge.rectTransform.offsetMin = Vector2.zero;
            blueBadge.rectTransform.offsetMax = Vector2.zero;

            footerProgressBadgeText = UiFactory.CreateText("BadgeText", blueBadge.transform, "Đăng ký (0/5)",
                bodyBold, 8.2f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(footerProgressBadgeText.rectTransform, 3f, 0f, 3f, 0f);

            courseListPanel.SetActive(false);
        }

        static void CreateSidebarItem(Transform parent, string name, string label, TMP_FontAsset font,
            Color bgCol, Color textCol, FontStyles style, float yMin, float yMax)
        {
            var itemBg = UiFactory.CreatePanel(name, parent, bgCol, null, false);
            itemBg.rectTransform.anchorMin = new Vector2(0f, yMin);
            itemBg.rectTransform.anchorMax = new Vector2(1f, yMax);
            itemBg.rectTransform.offsetMin = Vector2.zero;
            itemBg.rectTransform.offsetMax = Vector2.zero;

            var txt = UiFactory.CreateText("Label", itemBg.transform, label,
                font, 8.2f, textCol, TextAlignmentOptions.MidlineLeft, style);
            UiFactory.StretchFill(txt.rectTransform, 7f, 0f, 4f, 0f);
        }

        static void CreateTableHeaderCell(Transform parent, string label, TMP_FontAsset font,
            float xMin, float xMax, TextAlignmentOptions align)
        {
            var txt = UiFactory.CreateText("Hdr_" + label, parent, label,
                font, 7.8f, new Color(0.16f, 0.20f, 0.26f, 1f), align, FontStyles.Bold);
            txt.rectTransform.anchorMin = new Vector2(xMin, 0f);
            txt.rectTransform.anchorMax = new Vector2(xMax, 1f);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
        }

        static void BuildKeyboardKeyLabels(RectTransform stage, TMP_FontAsset font)
        {
            var layer = new GameObject("KeyboardKeyLabels", typeof(RectTransform));
            layer.transform.SetParent(stage, false);
            UiFactory.StretchFill(layer.GetComponent<RectTransform>());

            string[] row0 = { "`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "BS" };
            string[] row1 = { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[" };
            string[] row2 = { "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "ENT" };
            string[] row3 = { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/", "'" };

            for (int c = 0; c < row0.Length; c++)
                SpawnKeyLabel(layer.transform, font, row0[c], KeyGridToStagePos(0, c, row0.Length), row0[c].Length > 1 ? 8.2f : 9.8f, 36f);
            for (int c = 0; c < row1.Length; c++)
                SpawnKeyLabel(layer.transform, font, row1[c], KeyGridToStagePos(1, c, row1.Length), 9.8f, 38f);
            for (int c = 0; c < row2.Length; c++)
                SpawnKeyLabel(layer.transform, font, row2[c], KeyGridToStagePos(2, c, row2.Length), row2[c].Length > 1 ? 8.2f : 9.8f, 38f);
            for (int c = 0; c < row3.Length; c++)
                SpawnKeyLabel(layer.transform, font, row3[c], KeyGridToStagePos(3, c, row3.Length), 9.8f, 40f);

            float[] botFracs = { 0.07f, 0.205f, 0.50f, 0.795f, 0.93f };
            string[] botLabels = { "CTRL", "ALT", "SPACE", "ALT", "FN" };
            float[] botWidths = { 54f, 48f, 180f, 48f, 54f };
            for (int i = 0; i < botLabels.Length; i++)
            {
                Vector2 pos = BottomRowFracToStagePos(botFracs[i]);
                SpawnKeyLabel(layer.transform, font, botLabels[i], pos, botLabels[i] == "SPACE" ? 9.5f : 7.8f, botWidths[i]);
            }
        }

        static void SpawnKeyLabel(Transform parent, TMP_FontAsset font, string label, Vector2 stagePos, float fontSize, float boxWidth)
        {
            var txt = UiFactory.CreateText("Key_" + label, parent, label, font, fontSize,
                new Color(0.88f, 0.92f, 0.96f, 0.95f), TextAlignmentOptions.Center, FontStyles.Bold);
            txt.raycastTarget = false;
            txt.rectTransform.anchorMin = txt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            txt.rectTransform.anchoredPosition = stagePos;
            txt.rectTransform.sizeDelta = new Vector2(boxWidth, 16f);
        }

        static Vector2 KeyGridToStagePos(int row, int col, int colsInRow)
        {
            float t0 = row / 5f;
            float yMid440 = 158f + row * 9f + 3.5f;
            float lx0 = 106f - t0 * 18f;
            float rx0 = 334f + t0 * 18f;
            float xMid440 = row == 4
                ? 220f
                : lx0 + (col + 0.5f) * (rx0 - lx0) / Mathf.Max(1, colsInRow);

            float sx = (xMid440 - 220f) * 2.0f;
            float sy = (124f - yMid440) * (495f / 248f);
            return new Vector2(sx, sy);
        }

        static Vector2 BottomRowFracToStagePos(float frac)
        {
            const float t0 = 4f / 5f;
            float yMid440 = 158f + 4f * 9f + 3.5f;
            float lx0 = 106f - t0 * 18f;
            float rx0 = 334f + t0 * 18f;
            float xMid440 = lx0 + frac * (rx0 - lx0);
            return new Vector2((xMid440 - 220f) * 2.0f, (124f - yMid440) * (495f / 248f));
        }

        void FlashKeyboardKey(int row, int col, int colsInRow, bool isSpace)
        {
            if (keyHighlightRt == null || keyHighlightImg == null) return;
            keyHighlightRt.anchoredPosition = isSpace
                ? KeyGridToStagePos(4, 5, 11)
                : KeyGridToStagePos(row, col, colsInRow);
            keyHighlightRt.sizeDelta = isSpace ? new Vector2(180f, 15f) : new Vector2(38f, 15f);
            keyHighlightImg.color = new Color(0.28f, 0.92f, 0.48f, 0.80f);
            keyFlashTimer = KeyFlashDuration;
        }

        public void EnterCourseSelectionForTesting()
        {
            if (!IsRunning) return;
            if (shell != null && shell.IsIntroVisible) shell.HideIntro();
            EnsureRandomTargetsInitialized();
            EnterCourseSelectionPhase();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            EnsureRandomTargetsInitialized();
            registeredTargetOrder.Clear();
            for (int i = 0; i < courseRows.Count; i++)
            {
                if (courseRows[i].isTarget)
                {
                    courseRows[i].registered = true;
                    registeredTargetOrder.Add(courseRows[i].spec.courseId);
                }
            }
            FinishRegistration(won: true);
            shell?.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            EnsureRandomTargetsInitialized();

            phase = Phase.Intro;
            lagProgress = 12f;
            selectionTimeLeft = SelectionDurationSeconds;
            feedbackResetTimer = 0f;
            keyFlashTimer = 0f;
            loginBtnBounceTimer = 0f;
            registeredTargetOrder.Clear();

            if (keyHighlightImg != null) keyHighlightImg.color = new Color(0.28f, 0.92f, 0.48f, 0f);
            if (loginPanel != null) loginPanel.SetActive(true);
            if (courseListPanel != null) courseListPanel.SetActive(false);
            RefreshLoginSpamUi();

            shell.ShowIntro(
                "ĐĂNG KÝ TÍN CHỈ — HCMUS PORTAL",
                "• <b>Pha 1:</b> Tài khoản & mật khẩu đã được điền sẵn trên HCMUS Portal — <b>spam liên tục nút Đăng nhập (Click / Space / Enter)</b> để vượt nghẽn mạng vào trang!\n" +
                "• <b>Pha 2:</b> Cuộn danh sách <b>20 học phần</b> và tích chọn đủ <b>5 môn mục tiêu ngẫu nhiên</b> trước khi lớp hết chỗ hoặc hết giờ (hồi sau 2 tháng).",
                BeginLoginSpamPhase);
        }

        void EnsureRandomTargetsInitialized()
        {
            targetCourseIdSet.Clear();
            var picked = CourseCatalog.PickRandomTargetCourseIds(RequiredTargets);
            for (int i = 0; i < picked.Count; i++)
                targetCourseIdSet.Add(picked[i]);

            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                r.isTarget = targetCourseIdSet.Contains(r.spec.courseId);
                r.registered = false;
                r.seatsFloat = r.isTarget ? Random.Range(24f, 34f) : Random.Range(14f, 30f);
                r.drainRate = r.isTarget ? Random.Range(0.95f, 1.45f) : Random.Range(0.75f, 1.35f);
            }
        }

        void BeginLoginSpamPhase()
        {
            shell.HideIntro();
            phase = Phase.LoginSpam;
            lagProgress = 12f;
            lastLoginSpamFrame = Time.frameCount;
            if (loginPanel != null) loginPanel.SetActive(true);
            if (courseListPanel != null) courseListPanel.SetActive(false);
            RefreshLoginSpamUi();
        }

        void EnterCourseSelectionPhase()
        {
            phase = Phase.CourseSelection;
            selectionTimeLeft = SelectionDurationSeconds;
            feedbackResetTimer = 0f;
            if (loginPanel != null) loginPanel.SetActive(false);
            if (courseListPanel != null) courseListPanel.SetActive(true);
            if (coursesScrollRect != null) coursesScrollRect.verticalNormalizedPosition = 1f;
            ResetFooterFeedback();
            RefreshCourseListUi();
        }

        void ResetFooterFeedback()
        {
            if (footerFeedbackText == null) return;
            footerFeedbackText.text = "Cuộn bảng & tích chọn đủ 5 môn mục tiêu (*)";
            footerFeedbackText.color = new Color(0.32f, 0.36f, 0.42f, 1f);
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

            onlineJitterTimer -= dt;
            if (onlineJitterTimer <= 0f)
            {
                onlineJitterTimer = 0.38f;
                currentOnlineCount = Random.Range(4750, 5220);
                if (portalOnlineText != null)
                    portalOnlineText.text = $"● {currentOnlineCount:N0} SV online";
                if (phase == Phase.LoginSpam)
                    RefreshLoginSpamUi();
            }

            if (phase == Phase.LoginSpam)
            {
                lagProgress = Mathf.Max(0f, lagProgress - LagDrainPerSecond * dt);

                if (Input.GetKeyDown(KeyCode.Space))
                {
                    FlashKeyboardKey(4, 5, 11, isSpace: true);
                    HandleLoginSpamPressed();
                }
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    FlashKeyboardKey(2, 10, 11, isSpace: false);
                    HandleLoginSpamPressed();
                }
                else if (Input.GetKeyDown(KeyCode.F5))
                {
                    FlashKeyboardKey(0, 5, 12, isSpace: false);
                    HandleLoginSpamPressed();
                }

                if (phase == Phase.LoginSpam)
                    RefreshLoginSpamUi();
            }
            else if (phase == Phase.CourseSelection)
            {
                if (feedbackResetTimer > 0f)
                {
                    feedbackResetTimer -= dt;
                    if (feedbackResetTimer <= 0f)
                        ResetFooterFeedback();
                }

                selectionTimeLeft = Mathf.Max(0f, selectionTimeLeft - dt);
                for (int i = 0; i < courseRows.Count; i++)
                {
                    var r = courseRows[i];
                    if (!r.registered && r.seatsFloat > 0f)
                        r.seatsFloat = Mathf.Max(0f, r.seatsFloat - r.drainRate * dt);
                }

                bool targetMissed = false;
                for (int i = 0; i < courseRows.Count; i++)
                {
                    if (courseRows[i].isTarget && !courseRows[i].registered && Mathf.CeilToInt(courseRows[i].seatsFloat) <= 0)
                    {
                        targetMissed = true;
                        break;
                    }
                }

                RefreshCourseListUi();
                if (targetMissed || selectionTimeLeft <= 0f)
                    FinishRegistration(won: false);
            }
        }

        void HandleLoginSpamPressed()
        {
            if (phase != Phase.LoginSpam) return;
            if (Time.frameCount == lastLoginSpamFrame) return;
            lastLoginSpamFrame = Time.frameCount;

            lagProgress = Mathf.Min(100f, lagProgress + LagSpamGain);
            loginBtnBounceTimer = 0.10f;
            RefreshLoginSpamUi();

            if (lagProgress >= 100f)
                EnterCourseSelectionPhase();
        }

        void RefreshLoginSpamUi()
        {
            if (loginStatusText != null)
            {
                loginStatusText.text = lagProgress >= 75f
                    ? $"Sắp vào được rồi! ({currentOnlineCount:N0} SV) · Bấm tiếp!"
                    : $"Cổng đang nghẽn ({currentOnlineCount:N0} SV) · Spam Đăng nhập!";
                loginStatusText.color = lagProgress >= 75f
                    ? new Color(0.12f, 0.48f, 0.24f, 1f)
                    : new Color(0.72f, 0.16f, 0.14f, 1f);
            }
            if (lagBarFill != null)
            {
                lagBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(lagProgress / 100f), 1f);
                lagBarFill.color = lagProgress >= 75f
                    ? new Color(0.20f, 0.72f, 0.38f, 1f)
                    : new Color(0.20f, 0.56f, 0.84f, 1f);
            }
            if (lagBarPercentText != null)
                lagBarPercentText.text = $"ĐANG VÀO PORTAL: {lagProgress:0}%";
        }

        void HandleCourseRegisterClicked(CourseRowUi row)
        {
            if (phase != Phase.CourseSelection || row == null || row.registered) return;
            if (!row.isTarget)
            {
                shell.TriggerShake(4f, 0.12f);
                if (footerFeedbackText != null)
                {
                    footerFeedbackText.text = "Nhầm môn rồi! Chọn đúng môn đánh dấu (*) nhé.";
                    footerFeedbackText.color = new Color(0.76f, 0.18f, 0.14f, 1f);
                    feedbackResetTimer = 1.6f;
                }
                return;
            }
            if (Mathf.CeilToInt(row.seatsFloat) <= 0)
                return;

            row.registered = true;
            if (!registeredTargetOrder.Contains(row.spec.courseId))
                registeredTargetOrder.Add(row.spec.courseId);

            if (footerFeedbackText != null)
            {
                footerFeedbackText.text = $"Đã đăng ký {row.spec.courseCode} ({registeredTargetOrder.Count}/{RequiredTargets})!";
                footerFeedbackText.color = new Color(0.14f, 0.50f, 0.24f, 1f);
                feedbackResetTimer = 1.4f;
            }

            RefreshCourseListUi();
            if (registeredTargetOrder.Count >= RequiredTargets)
                FinishRegistration(won: true);
        }

        void RefreshCourseListUi()
        {
            int secs = Mathf.Max(0, Mathf.CeilToInt(selectionTimeLeft));
            int mm = secs / 60;
            int ss = secs % 60;
            if (selectionSummaryLineText != null)
            {
                selectionSummaryLineText.text =
                    $"Thời gian đăng ký còn: <color=#FF9B8C><b>{mm:00}:{ss:00}</b></color> · Đã đăng ký: <b>{registeredTargetOrder.Count}/{RequiredTargets} môn</b>";
            }

            if (targetCoursesLineText != null)
            {
                var sb = new System.Text.StringBuilder(192);
                sb.Append("Cần đăng ký: ");
                bool first = true;
                for (int i = 0; i < courseRows.Count; i++)
                {
                    var r = courseRows[i];
                    if (!r.isTarget) continue;
                    if (!first) sb.Append(", ");
                    first = false;
                    sb.Append(r.registered
                        ? $"<color=#B9F5A0><b>[OK] {r.spec.courseName}</b></color>"
                        : $"<color=#FFC27A><b>{r.spec.courseName}</b></color>");
                }
                targetCoursesLineText.text = sb.ToString();
            }

            if (footerProgressBadgeText != null)
                footerProgressBadgeText.text = $"Đăng ký ({registeredTargetOrder.Count}/{RequiredTargets})";

            for (int i = 0; i < courseRows.Count; i++)
            {
                var r = courseRows[i];
                int seats = Mathf.Max(0, Mathf.CeilToInt(r.seatsFloat));

                r.nameTxt.text = r.isTarget ? $"* {r.spec.courseName}" : r.spec.courseName;
                r.nameTxt.color = r.isTarget
                    ? (r.registered ? new Color(0.11f, 0.44f, 0.21f, 1f) : new Color(0.12f, 0.20f, 0.34f, 1f))
                    : new Color(0.24f, 0.27f, 0.32f, 1f);

                r.seatsTxt.text = seats > 0 ? $"{seats}/40" : "Hết";
                r.seatsTxt.color = seats <= 5 ? new Color(0.78f, 0.16f, 0.14f, 1f) : new Color(0.18f, 0.44f, 0.24f, 1f);

                r.bgImg.color = r.registered
                    ? new Color(0.88f, 0.97f, 0.90f, 1f)
                    : (r.isTarget ? new Color(1f, 0.972f, 0.882f, 1f) : Color.white);

                bool canClick = !r.registered && seats > 0;
                r.selectBtn.interactable = canClick;
                if (r.registered)
                {
                    r.selectBtnImg.color = new Color(0.18f, 0.58f, 0.30f, 1f);
                    r.selectBtnTxt.text = "V";
                    r.selectBtnTxt.color = Color.white;
                }
                else if (seats <= 0)
                {
                    r.selectBtnImg.color = new Color(0.86f, 0.88f, 0.90f, 1f);
                    r.selectBtnTxt.text = "X";
                    r.selectBtnTxt.color = new Color(0.50f, 0.52f, 0.56f, 1f);
                }
                else
                {
                    r.selectBtnImg.color = Color.white;
                    r.selectBtnTxt.text = "";
                }
            }
        }

        void FinishRegistration(bool won)
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            int bonusCoins = (won && selectionTimeLeft > 12.0f) ? 30 : 0;

            if (won)
            {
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

                string rank = selectionTimeLeft > 16f ? "RANK S" : (selectionTimeLeft > 8f ? "RANK A" : "RANK B");
                Color rCol = selectionTimeLeft > 16f ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Hoàn thành Đăng ký Tín chỉ: 5/20 học phần (mở lại Ngày {currentDay + SaveSlotData.CourseRegistrationCooldownDays})!",
                    bonusCoins: bonusCoins);

                shell.ShowResult(rank, rCol, "HOÀN THÀNH ĐĂNG KÝ TÍN CHỈ!",
                    $"Đã hoàn thành đăng ký <b>5/20</b> học phần: <b>{string.Join(", ", names)}</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b> · Vào lớp học các môn này (hồi 1 ngày/môn). Đợt ĐKMH mới mở sau 2 tháng!",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, "Chưa kịp chốt đủ 5 môn trước khi lớp hết chỗ!");
                shell.ShowResult("HẾT SLOT", new Color(0.62f, 0.22f, 0.18f, 1f), "SĂN TÍN CHỈ CHƯA THÀNH CÔNG!",
                    "Một số môn mục tiêu đã kín 40/40 chỗ hoặc hết giờ!\nHãy thử spam đăng nhập & chọn nhanh hơn ngay nhé.",
                    () => CompleteMinigame(pendingResult));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            if (shell != null) shell.HideAll();
        }
    }
}
