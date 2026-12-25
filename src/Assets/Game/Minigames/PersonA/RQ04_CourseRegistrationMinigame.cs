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
        const float StageWidth = 1120f;
        const float StageHeight = 700f;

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
                laptopStageSp, new Vector2(StageWidth, StageHeight));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            if (shell.StageBackground != null)
            {
                shell.StageBackground.color = Color.white;
                shell.StageBackground.preserveAspect = false;
            }

            // Clean compact Esc button (no header banner or clutter!)
            var escBtn = UiFactory.CreateCozyButton("BtnExitCourseReg", stage, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.1f, true);
            var escRt = escBtn.GetComponent<RectTransform>();
            escRt.anchorMin = new Vector2(0.91f, 0.92f);
            escRt.anchorMax = new Vector2(0.985f, 0.98f);
            escRt.offsetMin = Vector2.zero;
            escRt.offsetMax = Vector2.zero;
            escBtn.onClick.AddListener(CancelMinigame);

            // 1. Laptop screen viewport framed flush inside q1-library-stage.png bezel (x=98..342, y=18..142 on 440x248)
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

            // 2. Active keycap flash highlight + crisp QWERTY keyboard labels
            keyHighlightImg = UiFactory.CreatePanel("ActiveKeyHighlight", stage, new Color(0.28f, 0.92f, 0.48f, 0f), null, false);
            keyHighlightRt = keyHighlightImg.rectTransform;
            keyHighlightRt.anchorMin = keyHighlightRt.anchorMax = new Vector2(0.5f, 0.5f);
            keyHighlightRt.anchoredPosition = KeyGridToStagePos(4, 5, 11);
            keyHighlightRt.sizeDelta = new Vector2(228f, 21f);

            BuildKeyboardKeyLabels(stage, bodyBold);
        }

        void BuildLoginPhaseUi(Transform parent, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            loginPanel = new GameObject("LoginPhasePanel", typeof(RectTransform));
            loginPanel.transform.SetParent(parent, false);
            UiFactory.StretchFill(loginPanel.GetComponent<RectTransform>());

            // Clean minimal HCMUS Portal header + light neutral backdrop (no fake links/checkbox clutter!)
            var bg = UiFactory.CreatePanel("LoginBg", loginPanel.transform, new Color(0.92f, 0.94f, 0.96f, 1f), null, false);
            UiFactory.StretchFill(bg.rectTransform);

            var topBar = UiFactory.CreatePanel("MaroonHeaderBg", loginPanel.transform, new Color(0.50f, 0.09f, 0.15f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.84f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            var portalTitle = UiFactory.CreateText("PortalLoginTitle", topBar.transform, "HCMUS Portal · Đăng nhập",
                bodyBold, 15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(portalTitle.rectTransform);

            // Clean centered Login Card (spacious, readable, zero redundant text)
            var formCard = UiFactory.CreatePanel("LoginFormCard", loginPanel.transform, Color.white, roundedSp, false);
            formCard.rectTransform.anchorMin = new Vector2(0.14f, 0.10f);
            formCard.rectTransform.anchorMax = new Vector2(0.86f, 0.78f);
            formCard.rectTransform.offsetMin = Vector2.zero;
            formCard.rectTransform.offsetMax = Vector2.zero;

            CreatePrefilledFieldBox(formCard.transform, "PrefilledUsername", $"MSSV: {PreFilledUsername}", bodyBold,
                new Vector2(0.06f, 0.72f), new Vector2(0.56f, 0.90f));
            CreatePrefilledFieldBox(formCard.transform, "PrefilledPassword", $"MK: {PreFilledPasswordMask}", bodyBold,
                new Vector2(0.58f, 0.72f), new Vector2(0.94f, 0.90f));

            loginStatusText = UiFactory.CreateText("LoginStatusText", formCard.transform,
                "Cổng đang nghẽn (4,912 SV)",
                bodyBold, 11.5f, new Color(0.74f, 0.16f, 0.14f, 1f), TextAlignmentOptions.Center);
            loginStatusText.rectTransform.anchorMin = new Vector2(0.06f, 0.54f);
            loginStatusText.rectTransform.anchorMax = new Vector2(0.94f, 0.69f);
            loginStatusText.rectTransform.offsetMin = Vector2.zero;
            loginStatusText.rectTransform.offsetMax = Vector2.zero;

            var lagTrack = UiFactory.CreatePanel("LagBarTrack", formCard.transform, new Color(0.15f, 0.19f, 0.25f, 1f), roundedSp, false);
            lagTrack.rectTransform.anchorMin = new Vector2(0.06f, 0.34f);
            lagTrack.rectTransform.anchorMax = new Vector2(0.94f, 0.52f);
            lagTrack.rectTransform.offsetMin = Vector2.zero;
            lagTrack.rectTransform.offsetMax = Vector2.zero;

            lagBarFill = UiFactory.CreatePanel("LagBarFill", lagTrack.transform, new Color(0.20f, 0.56f, 0.84f, 1f), roundedSp, false);
            lagBarFill.rectTransform.anchorMin = Vector2.zero;
            lagBarFill.rectTransform.anchorMax = new Vector2(0.12f, 1f);
            lagBarFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            lagBarFill.rectTransform.offsetMax = new Vector2(-2f, -2f);

            lagBarPercentText = UiFactory.CreateText("LagPct", lagTrack.transform, "12%",
                bodyBold, 12f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(lagBarPercentText.rectTransform);

            var btnImg = UiFactory.CreatePanel("BtnLoginSubmit", formCard.transform, new Color(0.15f, 0.42f, 0.72f, 1f), roundedSp, true);
            loginSubmitBtnRt = btnImg.rectTransform;
            loginSubmitBtnRt.anchorMin = new Vector2(0.22f, 0.08f);
            loginSubmitBtnRt.anchorMax = new Vector2(0.78f, 0.28f);
            loginSubmitBtnRt.offsetMin = Vector2.zero;
            loginSubmitBtnRt.offsetMax = Vector2.zero;

            loginSubmitButton = btnImg.gameObject.AddComponent<Button>();
            loginSubmitButton.targetGraphic = btnImg;
            var btnColors = loginSubmitButton.colors;
            btnColors.normalColor = Color.white;
            btnColors.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            btnColors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            btnColors.selectedColor = Color.white;
            loginSubmitButton.colors = btnColors;
            loginSubmitButton.onClick.AddListener(HandleLoginSpamPressed);

            var btnTxt = UiFactory.CreateText("Label", btnImg.transform, "ĐĂNG NHẬP [SPACE]",
                bodyBold, 13f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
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
                font, 11.5f, new Color(0.12f, 0.18f, 0.28f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(txt.rectTransform, 6f, 0f, 6f, 0f);
        }

        void BuildCourseSelectionUi(Transform parent, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp)
        {
            courseListPanel = new GameObject("CourseListPhasePanel", typeof(RectTransform));
            courseListPanel.transform.SetParent(parent, false);
            UiFactory.StretchFill(courseListPanel.GetComponent<RectTransform>());

            var panelBg = UiFactory.CreatePanel("CoursePanelBg", courseListPanel.transform, Color.white, null, false);
            UiFactory.StretchFill(panelBg.rectTransform);

            // Clean full-width maroon top bar (timer + progress + online count, NO fake sidebar!)
            var topBar = UiFactory.CreatePanel("PortalTopBar", courseListPanel.transform, new Color(0.48f, 0.08f, 0.14f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.875f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            selectionSummaryLineText = UiFactory.CreateText("SummaryLine", topBar.transform, "00:40 · 0/5 môn",
                bodyBold, 13.5f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            selectionSummaryLineText.richText = true;
            selectionSummaryLineText.rectTransform.anchorMin = new Vector2(0.03f, 0f);
            selectionSummaryLineText.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            selectionSummaryLineText.rectTransform.offsetMin = Vector2.zero;
            selectionSummaryLineText.rectTransform.offsetMax = Vector2.zero;

            portalOnlineText = UiFactory.CreateText("OnlineCount", topBar.transform, "4,912 SV",
                bodyBold, 11.5f, new Color(0.68f, 1f, 0.76f, 1f), TextAlignmentOptions.MidlineRight);
            portalOnlineText.rectTransform.anchorMin = new Vector2(0.62f, 0f);
            portalOnlineText.rectTransform.anchorMax = new Vector2(0.97f, 1f);
            portalOnlineText.rectTransform.offsetMin = Vector2.zero;
            portalOnlineText.rectTransform.offsetMax = Vector2.zero;

            // Compact target courses strip (single clean light-gold bar — easy to scan!)
            var infoBox = UiFactory.CreatePanel("InfoBanner", courseListPanel.transform, new Color(0.96f, 0.97f, 0.99f, 1f), null, false);
            infoBox.rectTransform.anchorMin = new Vector2(0f, 0.745f);
            infoBox.rectTransform.anchorMax = new Vector2(1f, 0.875f);
            infoBox.rectTransform.offsetMin = Vector2.zero;
            infoBox.rectTransform.offsetMax = Vector2.zero;

            targetCoursesLineText = UiFactory.CreateText("TargetsLine", infoBox.transform, "",
                bodyBold, 10.5f, new Color(0.16f, 0.22f, 0.30f, 1f), TextAlignmentOptions.MidlineLeft);
            targetCoursesLineText.richText = true;
            targetCoursesLineText.rectTransform.anchorMin = new Vector2(0.025f, 0.05f);
            targetCoursesLineText.rectTransform.anchorMax = new Vector2(0.975f, 0.95f);
            targetCoursesLineText.rectTransform.offsetMin = Vector2.zero;
            targetCoursesLineText.rectTransform.offsetMax = Vector2.zero;

            // Clean full-width Table Header
            var tableHeader = UiFactory.CreatePanel("TableHeader", courseListPanel.transform, new Color(0.90f, 0.92f, 0.95f, 1f), null, false);
            tableHeader.rectTransform.anchorMin = new Vector2(0f, 0.665f);
            tableHeader.rectTransform.anchorMax = new Vector2(1f, 0.745f);
            tableHeader.rectTransform.offsetMin = Vector2.zero;
            tableHeader.rectTransform.offsetMax = Vector2.zero;

            CreateTableHeaderCell(tableHeader.transform, "Mã HP", bodyBold, 0.025f, 0.20f, TextAlignmentOptions.MidlineLeft);
            CreateTableHeaderCell(tableHeader.transform, "Tên học phần", bodyBold, 0.21f, 0.72f, TextAlignmentOptions.MidlineLeft);
            CreateTableHeaderCell(tableHeader.transform, "Slot", bodyBold, 0.73f, 0.86f, TextAlignmentOptions.Center);
            CreateTableHeaderCell(tableHeader.transform, "Chọn", bodyBold, 0.87f, 0.98f, TextAlignmentOptions.Center);

            // Spacious ScrollRect filling the bottom 66% of the screen (no bloated footer!)
            var scrollGo = new GameObject("CoursesScroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            scrollGo.transform.SetParent(courseListPanel.transform, false);
            var sRt = scrollGo.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0f, 0.01f);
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
            vlg.spacing = 2f;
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
            coursesScrollRect.scrollSensitivity = 32f;

            courseRows.Clear();
            var all = CourseCatalog.AllCourses;
            for (int i = 0; i < all.Length; i++)
            {
                CourseSpec spec = all[i];
                var rowBg = UiFactory.CreatePanel($"CourseRow_{spec.courseId}", cRt, Color.white, null, false);
                rowBg.rectTransform.sizeDelta = new Vector2(0f, 30f);
                var rowLe = rowBg.gameObject.AddComponent<LayoutElement>();
                rowLe.minHeight = 30f;
                rowLe.preferredHeight = 30f;

                var divider = UiFactory.CreatePanel("Divider", rowBg.transform, new Color(0.89f, 0.91f, 0.94f, 1f), null, false);
                divider.rectTransform.anchorMin = new Vector2(0f, 0f);
                divider.rectTransform.anchorMax = new Vector2(1f, 0.04f);
                divider.rectTransform.offsetMin = Vector2.zero;
                divider.rectTransform.offsetMax = Vector2.zero;

                var codeTxt = UiFactory.CreateText("Code", rowBg.transform, spec.courseCode,
                    bodyBold, 11f, new Color(0.18f, 0.22f, 0.28f, 1f), TextAlignmentOptions.MidlineLeft);
                codeTxt.rectTransform.anchorMin = new Vector2(0.025f, 0.04f);
                codeTxt.rectTransform.anchorMax = new Vector2(0.20f, 0.98f);
                codeTxt.rectTransform.offsetMin = Vector2.zero;
                codeTxt.rectTransform.offsetMax = Vector2.zero;

                var nameTxt = UiFactory.CreateText("CourseName", rowBg.transform, spec.courseName,
                    bodyFont, 11f, new Color(0.14f, 0.18f, 0.24f, 1f), TextAlignmentOptions.MidlineLeft);
                nameTxt.overflowMode = TextOverflowModes.Ellipsis;
                nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
                nameTxt.rectTransform.anchorMin = new Vector2(0.21f, 0.04f);
                nameTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.98f);
                nameTxt.rectTransform.offsetMin = Vector2.zero;
                nameTxt.rectTransform.offsetMax = Vector2.zero;

                var seatsTxt = UiFactory.CreateText("Seats", rowBg.transform, "25/40",
                    bodyBold, 10.8f, new Color(0.18f, 0.44f, 0.24f, 1f), TextAlignmentOptions.Center);
                seatsTxt.rectTransform.anchorMin = new Vector2(0.73f, 0.04f);
                seatsTxt.rectTransform.anchorMax = new Vector2(0.86f, 0.98f);
                seatsTxt.rectTransform.offsetMin = Vector2.zero;
                seatsTxt.rectTransform.offsetMax = Vector2.zero;

                // Generous, crisp clickable checkbox button
                var checkBorder = UiFactory.CreatePanel("BtnRegBorder", rowBg.transform, new Color(0.42f, 0.50f, 0.62f, 1f), null, false);
                checkBorder.rectTransform.anchorMin = checkBorder.rectTransform.anchorMax = new Vector2(0.925f, 0.52f);
                checkBorder.rectTransform.sizeDelta = new Vector2(20f, 20f);
                checkBorder.rectTransform.anchoredPosition = Vector2.zero;

                var btnImg = UiFactory.CreatePanel("BtnReg", checkBorder.transform, Color.white, null, true);
                UiFactory.StretchFill(btnImg.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                var cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(0.88f, 0.95f, 1f, 1f);
                cb.pressedColor = new Color(0.74f, 0.86f, 0.98f, 1f);
                cb.disabledColor = new Color(0.86f, 0.88f, 0.90f, 1f);
                btn.colors = cb;

                var btnTxt = UiFactory.CreateText("Mark", btnImg.transform, "",
                    bodyBold, 11.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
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

            courseListPanel.SetActive(false);
        }

        static void CreateTableHeaderCell(Transform parent, string label, TMP_FontAsset font,
            float xMin, float xMax, TextAlignmentOptions align)
        {
            var txt = UiFactory.CreateText("Hdr_" + label, parent, label,
                font, 11f, new Color(0.16f, 0.20f, 0.26f, 1f), align, FontStyles.Bold);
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
                SpawnKeyLabel(layer.transform, font, row0[c], KeyGridToStagePos(0, c, row0.Length), row0[c].Length > 1 ? 10.5f : 12.2f, 46f);
            for (int c = 0; c < row1.Length; c++)
                SpawnKeyLabel(layer.transform, font, row1[c], KeyGridToStagePos(1, c, row1.Length), 12.2f, 48f);
            for (int c = 0; c < row2.Length; c++)
                SpawnKeyLabel(layer.transform, font, row2[c], KeyGridToStagePos(2, c, row2.Length), row2[c].Length > 1 ? 10.5f : 12.2f, 48f);
            for (int c = 0; c < row3.Length; c++)
                SpawnKeyLabel(layer.transform, font, row3[c], KeyGridToStagePos(3, c, row3.Length), 12.2f, 50f);

            float[] botFracs = { 0.07f, 0.205f, 0.50f, 0.795f, 0.93f };
            string[] botLabels = { "CTRL", "ALT", "SPACE", "ALT", "FN" };
            float[] botWidths = { 68f, 60f, 228f, 60f, 68f };
            for (int i = 0; i < botLabels.Length; i++)
            {
                Vector2 pos = BottomRowFracToStagePos(botFracs[i]);
                SpawnKeyLabel(layer.transform, font, botLabels[i], pos, botLabels[i] == "SPACE" ? 11.5f : 9.8f, botWidths[i]);
            }
        }

        static void SpawnKeyLabel(Transform parent, TMP_FontAsset font, string label, Vector2 stagePos, float fontSize, float boxWidth)
        {
            var txt = UiFactory.CreateText("Key_" + label, parent, label, font, fontSize,
                new Color(0.88f, 0.92f, 0.96f, 0.95f), TextAlignmentOptions.Center, FontStyles.Bold);
            txt.raycastTarget = false;
            txt.rectTransform.anchorMin = txt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            txt.rectTransform.anchoredPosition = stagePos;
            txt.rectTransform.sizeDelta = new Vector2(boxWidth, 22f);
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

            float sx = (xMid440 - 220f) * (StageWidth / 440f);
            float sy = (124f - yMid440) * (StageHeight / 248f);
            return new Vector2(sx, sy);
        }

        static Vector2 BottomRowFracToStagePos(float frac)
        {
            const float t0 = 4f / 5f;
            float yMid440 = 158f + 4f * 9f + 3.5f;
            float lx0 = 106f - t0 * 18f;
            float rx0 = 334f + t0 * 18f;
            float xMid440 = lx0 + frac * (rx0 - lx0);
            return new Vector2((xMid440 - 220f) * (StageWidth / 440f), (124f - yMid440) * (StageHeight / 248f));
        }

        void FlashKeyboardKey(int row, int col, int colsInRow, bool isSpace)
        {
            if (keyHighlightRt == null || keyHighlightImg == null) return;
            keyHighlightRt.anchoredPosition = isSpace
                ? KeyGridToStagePos(4, 5, 11)
                : KeyGridToStagePos(row, col, colsInRow);
            keyHighlightRt.sizeDelta = isSpace ? new Vector2(228f, 21f) : new Vector2(46f, 21f);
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
                "ĐĂNG KÝ TÍN CHỈ · HCMUS PORTAL",
                "• <b>Pha 1:</b> Spam <b>Đăng nhập</b> (Click / Space) vượt nghẽn mạng\n" +
                "• <b>Pha 2:</b> Tích đủ <b>5 môn đánh dấu (*)</b> trước khi hết chỗ",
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
                    $"Còn <color=#FFD966><b>{mm:00}:{ss:00}</b></color> · Đã chọn <b>{registeredTargetOrder.Count}/{RequiredTargets}</b> môn";
            }

            if (targetCoursesLineText != null)
            {
                var sb = new System.Text.StringBuilder(192);
                sb.Append("Mục tiêu (*): ");
                bool first = true;
                for (int i = 0; i < courseRows.Count; i++)
                {
                    var r = courseRows[i];
                    if (!r.isTarget) continue;
                    if (!first) sb.Append(" · ");
                    first = false;
                    sb.Append(r.registered
                        ? $"<color=#1E7A3A><b>[OK] {r.spec.courseCode}</b></color>"
                        : $"<color=#B44A0E><b>{r.spec.courseCode}</b></color>");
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
