using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Journal;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Transport;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Builds the smartphone overlay (change refactor-hud-phone-jobs): icon-only HUD button, portrait
    /// phone frame with status bar, home screen (big clock, Ngày &amp; Ca, app grid) and three app screens
    /// (Tin nhắn, Việc làm thêm, Lịch học). Rounded flat panels, no wood frame.
    /// </summary>
    public static class SmartphoneUiBuilder
    {
        public const float FrameWidth = 360f;
        public const float FrameHeight = 700f;
        const float Bezel = 10f;
        const float StatusBarHeight = 30f;
        const float AppHeaderHeight = 48f;

        static readonly Color BezelColor = new Color(0.09f, 0.09f, 0.12f, 1f);
        static readonly Color AppBg = new Color(0.95f, 0.96f, 0.98f, 1f);
        static readonly Color WallTop = new Color(0.16f, 0.30f, 0.56f, 1f);
        static readonly Color WallBottom = new Color(0.20f, 0.56f, 0.60f, 1f);
        static readonly Color InkDark = new Color(0.13f, 0.14f, 0.18f, 1f);
        static readonly Color InkMuted = new Color(0.40f, 0.42f, 0.48f, 1f);
        static readonly Color Accent = new Color(0.20f, 0.36f, 0.62f, 1f);
        static readonly Color BadgeRed = new Color(0.90f, 0.20f, 0.18f, 1f);

        public static PhoneOverlayUI Build(Transform canvasRoot, MemoryCatalog memCatalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold)
        {
            var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            var phoneIcon = AssetDatabase.LoadAssetAtPath<Sprite>(HudIconAssets.PhoneIcon);
            var appMsgSp = HudIconAssets.Load(HudIconAssets.AppMessages);
            var appJobsSp = HudIconAssets.Load(HudIconAssets.AppJobs);
            var appSchSp = HudIconAssets.Load(HudIconAssets.AppSchedule);
            var appXanhSp = HudIconAssets.Load(HudIconAssets.AppXanhSm);
            var driverPortraitSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/XanhSM/driver-portrait-grin.png");

            // ===== HUD icon button (no wood background) =====
            var btnImg = UiFactory.CreatePanel("BtnPhoneHud", canvasRoot, new Color(1f, 1f, 1f, 0f), null, true);
            btnImg.rectTransform.anchorMin = btnImg.rectTransform.anchorMax = new Vector2(1f, 0f);
            btnImg.rectTransform.pivot = new Vector2(1f, 0f);
            btnImg.rectTransform.anchoredPosition = new Vector2(-166f, 14f);
            btnImg.rectTransform.sizeDelta = new Vector2(60f, 60f);
            var phoneBtn = btnImg.gameObject.AddComponent<Button>();
            phoneBtn.targetGraphic = btnImg;

            var iconImg = UiFactory.CreateRect("PhoneIconImg", btnImg.transform).gameObject.AddComponent<Image>();
            UiFactory.StretchFill(iconImg.rectTransform, 2f, 2f, 2f, 2f);
            iconImg.sprite = phoneIcon;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            var redDot = UiFactory.CreatePanel("PhoneRedDot", btnImg.transform, BadgeRed, rounded, false);
            redDot.rectTransform.anchorMin = redDot.rectTransform.anchorMax = new Vector2(1f, 1f);
            redDot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            redDot.rectTransform.anchoredPosition = new Vector2(-8f, -8f);
            redDot.rectTransform.sizeDelta = new Vector2(18f, 18f);
            var dotNum = UiFactory.CreateText("DotMark", redDot.transform, "1", bodyBold, 11f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(dotNum.rectTransform);

            // ===== Overlay: dim + portrait phone =====
            var dim = UiFactory.CreatePanel("PhoneModalRoot", canvasRoot, new Color(0.03f, 0.04f, 0.07f, 0.55f), null, true);
            UiFactory.StretchFill(dim.rectTransform);

            var frame = UiFactory.CreatePanel("PhoneFrame", dim.transform, BezelColor, rounded, true);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            frame.rectTransform.pivot = new Vector2(1f, 0.5f);
            frame.rectTransform.anchoredPosition = new Vector2(-72f, 0f);
            frame.rectTransform.sizeDelta = new Vector2(FrameWidth, FrameHeight);

            var screen = UiFactory.CreatePanel("PhoneScreen", frame.transform, AppBg, rounded, false);
            UiFactory.StretchFill(screen.rectTransform, Bezel, Bezel, Bezel, Bezel);
            screen.gameObject.AddComponent<RectMask2D>();

            // Screens (built before the status bar so the bar draws on top)
            var home = BuildHomeScreen(screen.transform, displayBold, bodyBold, rounded,
                appMsgSp, appJobsSp, appSchSp, appXanhSp,
                out var homeClock, out var homeDate, out var appMsgBtn, out var appJobsBtn, out var appSchBtn, out var appXanhBtn,
                out var msgBadge, out var xanhBadge, out var homeIndicator);

            var messages = BuildAppScreen(screen.transform, "MessagesScreen", "Tin nhắn", displayBold, bodyBold, rounded, out var backMsg, out var msgContent);
            BuildMessagesContent(msgContent, bodyFont, bodyBold, rounded, out var momImg, out var msgThread);

            var schedule = BuildAppScreen(screen.transform, "ScheduleScreen", "Lịch học", displayBold, bodyBold, rounded, out var backSch, out var schContent);
            var schCard = UiFactory.CreatePanel("ScheduleCard", schContent, Color.white, rounded, false);
            UiFactory.StretchFill(schCard.rectTransform, 12f, 12f, 12f, 12f);
            var schBody = UiFactory.CreateText("ScheduleBodyText", schCard.transform, "", bodyFont, 13.5f, InkDark, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(schBody.rectTransform, 14f, 14f, 14f, 14f);

            var jobs = BuildAppScreen(screen.transform, "JobsScreen", "Việc làm thêm", displayBold, bodyBold, rounded, out var backJobs, out var jobsContent);
            var jobsUi = BuildJobsContent(jobs, jobsContent, bodyFont, bodyBold, displayBold, rounded);

            var xanhSm = BuildAppScreen(screen.transform, "XanhSmScreen", "Xanh SM Bike", displayBold, bodyBold, rounded, out var backXanh, out var xanhContent);
            var xanhUi = BuildXanhSmContent(xanhSm, xanhContent, bodyFont, bodyBold, displayBold, rounded, driverPortraitSp);

            BuildStatusBar(screen.transform, bodyBold, rounded, out var statusClock);

            var ctrl = canvasRoot.gameObject.AddComponent<PhoneOverlayUI>();
            ctrl.WireReferences(memCatalog, phoneBtn, redDot.gameObject, dim.gameObject,
                statusClock, homeClock, homeDate, homeIndicator, new[] { backMsg, backSch, backJobs, backXanh },
                home, messages, schedule, jobs,
                appMsgBtn, appJobsBtn, appSchBtn, msgBadge,
                momImg, msgThread, schBody, jobsUi);
            ctrl.WireXanhSmApp(xanhSm, appXanhBtn, xanhBadge, xanhUi);

            messages.SetActive(false);
            schedule.SetActive(false);
            jobs.SetActive(false);
            xanhSm.SetActive(false);
            dim.gameObject.SetActive(false);
            return ctrl;
        }

        static void BuildStatusBar(Transform screen, TMP_FontAsset bodyBold, Sprite rounded, out TextMeshProUGUI clock)
        {
            var bar = UiFactory.CreatePanel("StatusBar", screen, new Color(0f, 0f, 0f, 0.28f), null, false);
            bar.rectTransform.anchorMin = new Vector2(0f, 1f);
            bar.rectTransform.anchorMax = new Vector2(1f, 1f);
            bar.rectTransform.pivot = new Vector2(0.5f, 1f);
            bar.rectTransform.anchoredPosition = Vector2.zero;
            bar.rectTransform.sizeDelta = new Vector2(0f, StatusBarHeight);

            clock = UiFactory.CreateText("StatusClock", bar.transform, "06:00", bodyBold, 13f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.StretchFill(clock.rectTransform, 18f, 0f, 120f, 0f);

            var right = UiFactory.CreateText("StatusRight", bar.transform, "KHTN 4G · 82%", bodyBold, 11.5f, Color.white, TextAlignmentOptions.MidlineRight);
            UiFactory.StretchFill(right.rectTransform, 150f, 0f, 16f, 0f);

            var notch = UiFactory.CreatePanel("CameraNotch", bar.transform, Color.black, rounded, false);
            notch.rectTransform.anchorMin = notch.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            notch.rectTransform.sizeDelta = new Vector2(84f, 18f);
        }

        static GameObject BuildHomeScreen(Transform screen, TMP_FontAsset displayBold, TMP_FontAsset bodyBold, Sprite rounded,
            Sprite appMsgSp, Sprite appJobsSp, Sprite appSchSp, Sprite appXanhSp,
            out TextMeshProUGUI clock, out TextMeshProUGUI date,
            out Button appMsg, out Button appJobs, out Button appSch, out Button appXanh,
            out GameObject msgBadge, out GameObject xanhBadge, out Button homeIndicator)
        {
            var home = UiFactory.CreatePanel("HomeScreen", screen, WallTop, null, false);
            UiFactory.StretchFill(home.rectTransform);

            // Two-tone wallpaper (flat panels): lower half teal, a soft light disc for depth.
            var lower = UiFactory.CreatePanel("WallpaperLower", home.transform, WallBottom, null, false);
            lower.rectTransform.anchorMin = new Vector2(0f, 0f);
            lower.rectTransform.anchorMax = new Vector2(1f, 0.55f);
            lower.rectTransform.offsetMin = lower.rectTransform.offsetMax = Vector2.zero;
            var disc = UiFactory.CreatePanel("WallpaperDisc", home.transform, new Color(1f, 1f, 1f, 0.08f), rounded, false);
            disc.rectTransform.anchorMin = disc.rectTransform.anchorMax = new Vector2(0.78f, 0.62f);
            disc.rectTransform.sizeDelta = new Vector2(300f, 300f);

            date = UiFactory.CreateText("HomeDate", home.transform, "Ngày 1 · Ca Sáng", bodyBold, 16f, new Color(1f, 1f, 1f, 0.92f), TextAlignmentOptions.Center, FontStyles.Bold);
            date.rectTransform.anchorMin = new Vector2(0f, 1f);
            date.rectTransform.anchorMax = new Vector2(1f, 1f);
            date.rectTransform.pivot = new Vector2(0.5f, 1f);
            date.rectTransform.anchoredPosition = new Vector2(0f, -62f);
            date.rectTransform.sizeDelta = new Vector2(0f, 24f);

            clock = UiFactory.CreateText("HomeClock", home.transform, "06:00", displayBold, 66f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            clock.rectTransform.anchorMin = new Vector2(0f, 1f);
            clock.rectTransform.anchorMax = new Vector2(1f, 1f);
            clock.rectTransform.pivot = new Vector2(0.5f, 1f);
            clock.rectTransform.anchoredPosition = new Vector2(0f, -88f);
            clock.rectTransform.sizeDelta = new Vector2(0f, 84f);
            var clockShadow = clock.gameObject.AddComponent<Shadow>();
            clockShadow.effectColor = new Color(0f, 0f, 0f, 0.25f);
            clockShadow.effectDistance = new Vector2(0f, -2f);

            var grid = UiFactory.CreateRect("AppGrid", home.transform);
            grid.anchorMin = new Vector2(0f, 0f);
            grid.anchorMax = new Vector2(1f, 0f);
            grid.pivot = new Vector2(0.5f, 0f);
            grid.anchoredPosition = new Vector2(0f, 52f);
            grid.sizeDelta = new Vector2(0f, 224f);
            var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            glg.childAlignment = TextAnchor.MiddleCenter;
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 2;
            glg.cellSize = new Vector2(104f, 102f);
            glg.spacing = new Vector2(28f, 14f);

            appMsg = BuildAppIcon(grid, "AppMessages", "Tin nhắn", appMsgSp, bodyBold, rounded, out msgBadge);
            appJobs = BuildAppIcon(grid, "AppJobs", "Việc làm thêm", appJobsSp, bodyBold, rounded, out _);
            appSch = BuildAppIcon(grid, "AppSchedule", "Lịch học", appSchSp, bodyBold, rounded, out _);
            appXanh = BuildAppIcon(grid, "AppXanhSm", "Xanh SM", appXanhSp, bodyBold, rounded, out xanhBadge);

            var indicator = UiFactory.CreatePanel("HomeIndicator", home.transform, new Color(1f, 1f, 1f, 0.85f), rounded, true);
            indicator.rectTransform.anchorMin = indicator.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            indicator.rectTransform.pivot = new Vector2(0.5f, 0f);
            indicator.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            indicator.rectTransform.sizeDelta = new Vector2(112f, 6f);
            homeIndicator = indicator.gameObject.AddComponent<Button>();
            homeIndicator.targetGraphic = indicator;
            return home.gameObject;
        }

        static PhoneXanhSmAppUI BuildXanhSmContent(GameObject screenRoot, RectTransform content,
            TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, TMP_FontAsset displayBold, Sprite rounded, Sprite driverPortrait)
        {
            var cyanAccent = new Color(0.00f, 0.68f, 0.70f, 1f);
            var cyanSoft = new Color(0.88f, 0.98f, 0.98f, 1f);

            var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 14, 14);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;

            // Top Xanh SM Brand Banner (clean, zero missing glyphs)
            var banner = UiFactory.CreatePanel("XanhSmBanner", content, cyanAccent, rounded, false);
            banner.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            var bVlg = banner.gameObject.AddComponent<VerticalLayoutGroup>();
            bVlg.padding = new RectOffset(14, 14, 8, 8);
            bVlg.spacing = 2f;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            UiFactory.CreateText("BannerTitle", banner.transform, "XANH SM BIKE", displayBold, 16f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.CreateText("BannerSub", banner.transform, "Xe máy điện - Êm ru, không khói bụi", bodyFont, 11.5f, new Color(0.92f, 1f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft);

            // Route Card (clean auto-height rows, zero overflow!)
            var routeCard = UiFactory.CreatePanel("RouteCard", content, Color.white, rounded, false);
            routeCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 132f;
            var rVlg = routeCard.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.padding = new RectOffset(14, 14, 12, 12);
            rVlg.spacing = 6f;
            rVlg.childControlWidth = true;
            rVlg.childControlHeight = true;

            var pickupTxt = UiFactory.CreateText("PickupLabel", routeCard.transform, "Đón tại: Bến xe Miền Đông", bodyBold, 12.8f, InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var destTxt = UiFactory.CreateText("DestLabel", routeCard.transform, "Đến: Xóm trọ Thủ Đức", bodyBold, 12.8f, cyanAccent, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var fareTxt = UiFactory.CreateText("FareLabel", routeCard.transform, "Cước phí: Miễn phí (Tân sinh viên)", bodyFont, 12f, InkMuted, TextAlignmentOptions.MidlineLeft);

            // Matched Driver Card (shown once booked, crisp 1-line metadata, zero □ glyphs!)
            var drvCard = UiFactory.CreatePanel("DriverCard", content, cyanSoft, rounded, false);
            drvCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            var drvImg = UiFactory.CreatePanel("DriverAvatar", drvCard.transform, Color.white, rounded, false);
            drvImg.sprite = driverPortrait;
            drvImg.preserveAspect = true;
            drvImg.rectTransform.anchorMin = drvImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            drvImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            drvImg.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            drvImg.rectTransform.sizeDelta = new Vector2(60f, 60f);

            var drvName = UiFactory.CreateText("DriverName", drvCard.transform, "Anh Tý - Xanh SM", displayBold, 14.5f, InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            drvName.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            drvName.rectTransform.anchorMax = new Vector2(1f, 1f);
            drvName.rectTransform.offsetMin = new Vector2(84f, 0f);
            drvName.rectTransform.offsetMax = new Vector2(-10f, -10f);

            var drvDetail = UiFactory.CreateText("DriverDetail", drvCard.transform, "59-X3 686.88 - 4.99/5 sao", bodyFont, 11.8f, InkMuted, TextAlignmentOptions.MidlineLeft);
            drvDetail.rectTransform.anchorMin = new Vector2(0f, 0f);
            drvDetail.rectTransform.anchorMax = new Vector2(1f, 0.50f);
            drvDetail.rectTransform.offsetMin = new Vector2(84f, 10f);
            drvDetail.rectTransform.offsetMax = new Vector2(-10f, 0f);
            drvCard.gameObject.SetActive(false);

            // Status Info Box
            var statusCard = UiFactory.CreatePanel("StatusCard", content, Color.white, rounded, false);
            statusCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 96f;
            var statusTxt = UiFactory.CreateText("StatusText", statusCard.transform, "", bodyFont, 12.5f, InkDark, TextAlignmentOptions.MidlineLeft);
            UiFactory.StretchFill(statusTxt.rectTransform, 14f, 10f, 14f, 10f);

            // Primary CTA Button
            var btnPanel = UiFactory.CreatePanel("BtnBookXanhSm", content, cyanAccent, rounded, true);
            btnPanel.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            var bookBtn = btnPanel.gameObject.AddComponent<Button>();
            bookBtn.targetGraphic = btnPanel;
            var bookLbl = UiFactory.CreateText("BookLabel", btnPanel.transform, "ĐẶT XANH SM NGAY", displayBold, 15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(bookLbl.rectTransform, 10f, 4f, 10f, 4f);

            var appUi = screenRoot.AddComponent<PhoneXanhSmAppUI>();
            appUi.WireReferences(pickupTxt, destTxt, fareTxt, statusTxt, bookBtn, bookLbl,
                drvCard.gameObject, drvImg, drvName, drvDetail, driverPortrait);
            return appUi;
        }

        static Button BuildAppIcon(Transform parent, string name, string label, Sprite icon, TMP_FontAsset font, Sprite rounded, out GameObject badge)
        {
            var root = UiFactory.CreateRect(name, parent);
            root.sizeDelta = new Vector2(84f, 100f);

            var img = UiFactory.CreatePanel("Icon", root, Color.white, null, true);
            img.sprite = icon;
            img.preserveAspect = true;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            img.rectTransform.pivot = new Vector2(0.5f, 1f);
            img.rectTransform.anchoredPosition = Vector2.zero;
            img.rectTransform.sizeDelta = new Vector2(68f, 68f);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var lbl = UiFactory.CreateText("Label", root, label, font, 12f, Color.white, TextAlignmentOptions.Top, FontStyles.Bold);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 0f);
            lbl.rectTransform.pivot = new Vector2(0.5f, 0f);
            lbl.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            lbl.rectTransform.sizeDelta = new Vector2(16f, 30f);
            var sh = lbl.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.35f);
            sh.effectDistance = new Vector2(0f, -1f);

            var b = UiFactory.CreatePanel("Badge", img.transform, BadgeRed, rounded, false);
            b.rectTransform.anchorMin = b.rectTransform.anchorMax = new Vector2(1f, 1f);
            b.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            b.rectTransform.anchoredPosition = new Vector2(-4f, -4f);
            b.rectTransform.sizeDelta = new Vector2(20f, 20f);
            var n = UiFactory.CreateText("Count", b.transform, "1", font, 11f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(n.rectTransform);
            b.gameObject.SetActive(false);
            badge = b.gameObject;
            return btn;
        }

        static GameObject BuildAppScreen(Transform screen, string name, string title, TMP_FontAsset displayBold, TMP_FontAsset bodyBold,
            Sprite rounded, out Button back, out RectTransform content)
        {
            var root = UiFactory.CreatePanel(name, screen, AppBg, null, false);
            UiFactory.StretchFill(root.rectTransform);

            var header = UiFactory.CreatePanel("Header", root.transform, Color.white, null, false);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.anchoredPosition = new Vector2(0f, -StatusBarHeight);
            header.rectTransform.sizeDelta = new Vector2(0f, AppHeaderHeight);

            var backImg = UiFactory.CreatePanel("BtnBack", header.transform, new Color(1f, 1f, 1f, 0f), null, true);
            backImg.rectTransform.anchorMin = backImg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            backImg.rectTransform.pivot = new Vector2(0f, 0.5f);
            backImg.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            backImg.rectTransform.sizeDelta = new Vector2(48f, 44f);
            back = backImg.gameObject.AddComponent<Button>();
            back.targetGraphic = backImg;
            var arrow = UiFactory.CreateText("Glyph", backImg.transform, "<", displayBold, 34f, Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(arrow.rectTransform, 0f, 4f, 0f, 0f);

            var t = UiFactory.CreateText("Title", header.transform, title, displayBold, 17f, InkDark, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(t.rectTransform, 56f, 0f, 56f, 0f);

            var line = UiFactory.CreatePanel("Divider", header.transform, new Color(0.86f, 0.87f, 0.90f, 1f), null, false);
            line.rectTransform.anchorMin = new Vector2(0f, 0f);
            line.rectTransform.anchorMax = new Vector2(1f, 0f);
            line.rectTransform.pivot = new Vector2(0.5f, 0f);
            line.rectTransform.sizeDelta = new Vector2(0f, 1f);

            content = UiFactory.CreateRect("Content", root.transform);
            UiFactory.StretchFill(content, 0f, 0f, 0f, StatusBarHeight + AppHeaderHeight);
            return root.gameObject;
        }

        static void BuildMessagesContent(RectTransform content, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite rounded,
            out Image momImg, out TextMeshProUGUI thread)
        {
            var who = UiFactory.CreateRect("Sender", content);
            who.anchorMin = new Vector2(0f, 1f);
            who.anchorMax = new Vector2(1f, 1f);
            who.pivot = new Vector2(0.5f, 1f);
            who.anchoredPosition = new Vector2(0f, -14f);
            who.sizeDelta = new Vector2(0f, 60f);

            var portraitBg = UiFactory.CreatePanel("MomPortraitFrame", who, new Color(0.86f, 0.90f, 0.96f, 1f), rounded, false);
            portraitBg.rectTransform.anchorMin = portraitBg.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            portraitBg.rectTransform.pivot = new Vector2(0f, 0.5f);
            portraitBg.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            portraitBg.rectTransform.sizeDelta = new Vector2(56f, 56f);
            momImg = UiFactory.CreateRect("MomPortrait", portraitBg.transform).gameObject.AddComponent<Image>();
            UiFactory.StretchFill(momImg.rectTransform, 4f, 4f, 4f, 4f);
            momImg.preserveAspect = true;
            momImg.raycastTarget = false;

            var name = UiFactory.CreateText("SenderName", who, "Mẹ", bodyBold, 16f, InkDark, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.StretchFill(name.rectTransform, 82f, 0f, 12f, 0f);

            var bubble = UiFactory.CreatePanel("MessageBubble", content, Color.white, rounded, false);
            bubble.rectTransform.anchorMin = new Vector2(0f, 1f);
            bubble.rectTransform.anchorMax = new Vector2(1f, 1f);
            bubble.rectTransform.pivot = new Vector2(0.5f, 1f);
            bubble.rectTransform.anchoredPosition = new Vector2(0f, -86f);
            bubble.rectTransform.sizeDelta = new Vector2(-28f, 230f);

            thread = UiFactory.CreateText("MessageThreadText", bubble.transform, "", bodyFont, 13.5f, InkDark, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(thread.rectTransform, 14f, 12f, 14f, 12f);
        }

        static PhoneJobsAppUI BuildJobsContent(GameObject jobsScreen, RectTransform content,
            TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, TMP_FontAsset displayBold, Sprite rounded)
        {
            // ----- List view -----
            var list = UiFactory.CreateRect("JobsList", content);
            UiFactory.StretchFill(list);

            var chips = UiFactory.CreateRect("FilterChips", list);
            chips.anchorMin = new Vector2(0f, 1f);
            chips.anchorMax = new Vector2(1f, 1f);
            chips.pivot = new Vector2(0.5f, 1f);
            chips.anchoredPosition = new Vector2(0f, -8f);
            chips.sizeDelta = new Vector2(-20f, 58f);
            var glg = chips.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(102f, 26f);
            glg.spacing = new Vector2(6f, 6f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.childAlignment = TextAnchor.UpperCenter;

            var filterButtons = new Button[5];
            for (int i = 0; i < filterButtons.Length; i++)
            {
                var chip = UiFactory.CreatePanel("Filter_" + i, chips, new Color(0.90f, 0.91f, 0.94f, 1f), rounded, true);
                var b = chip.gameObject.AddComponent<Button>();
                b.targetGraphic = chip;
                var lbl = UiFactory.CreateText("Label", chip.transform, PhoneJobsAppUI.FilterLabel(i), bodyBold, 11.5f, InkDark, TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(lbl.rectTransform, 4f, 0f, 4f, 0f);
                filterButtons[i] = b;
            }

            var suggestion = UiFactory.CreateText("Suggestion", list, "", bodyBold, 12f, new Color(0.62f, 0.36f, 0.06f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            suggestion.rectTransform.anchorMin = new Vector2(0f, 1f);
            suggestion.rectTransform.anchorMax = new Vector2(1f, 1f);
            suggestion.rectTransform.pivot = new Vector2(0.5f, 1f);
            suggestion.rectTransform.anchoredPosition = new Vector2(0f, -70f);
            suggestion.rectTransform.sizeDelta = new Vector2(-24f, 30f);

            var scrollRt = UiFactory.CreateRect("JobsScroll", list);
            UiFactory.StretchFill(scrollRt, 10f, 10f, 10f, 104f);
            var viewport = UiFactory.CreateRect("Viewport", scrollRt);
            UiFactory.StretchFill(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            var viewportImg = viewport.gameObject.AddComponent<Image>();
            viewportImg.color = new Color(1f, 1f, 1f, 0f);
            viewportImg.raycastTarget = true;

            var listContent = UiFactory.CreateRect("ListContent", viewport);
            listContent.anchorMin = new Vector2(0f, 1f);
            listContent.anchorMax = new Vector2(1f, 1f);
            listContent.pivot = new Vector2(0.5f, 1f);
            listContent.anchoredPosition = Vector2.zero;
            listContent.sizeDelta = Vector2.zero;
            var vlg = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(2, 2, 0, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            var fitter = listContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = listContent;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;

            // ----- Detail view -----
            var detail = UiFactory.CreateRect("JobDetail", content);
            UiFactory.StretchFill(detail);

            var card = UiFactory.CreatePanel("DetailCard", detail, Color.white, rounded, false);
            UiFactory.StretchFill(card.rectTransform, 12f, 76f, 12f, 12f);

            var title = UiFactory.CreateText("DetailTitle", card.transform, "", displayBold, 19f, InkDark, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            title.rectTransform.sizeDelta = new Vector2(-28f, 28f);

            var location = UiFactory.CreateText("DetailLocation", card.transform, "", bodyBold, 12f, InkMuted, TextAlignmentOptions.TopLeft);
            location.rectTransform.anchorMin = new Vector2(0f, 1f);
            location.rectTransform.anchorMax = new Vector2(1f, 1f);
            location.rectTransform.pivot = new Vector2(0.5f, 1f);
            location.rectTransform.anchoredPosition = new Vector2(0f, -42f);
            location.rectTransform.sizeDelta = new Vector2(-28f, 20f);

            var body = UiFactory.CreateText("DetailBody", card.transform, "", bodyFont, 13f, InkDark, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(body.rectTransform, 14f, 12f, 14f, 72f);
            body.lineSpacing = 6f;

            var guideBg = UiFactory.CreatePanel("BtnGuide", detail, Accent, rounded, true);
            guideBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            guideBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            guideBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            guideBg.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            guideBg.rectTransform.sizeDelta = new Vector2(-40f, 48f);
            var guideBtn = guideBg.gameObject.AddComponent<Button>();
            guideBtn.targetGraphic = guideBg;
            var guideLbl = UiFactory.CreateText("Label", guideBg.transform, "Dẫn đường", displayBold, 16f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(guideLbl.rectTransform, 8f, 0f, 8f, 0f);
            detail.gameObject.SetActive(false);

            var ui = jobsScreen.AddComponent<PhoneJobsAppUI>();
            ui.WireReferences(list.gameObject, listContent, suggestion, filterButtons,
                detail.gameObject, title, location, body, guideBtn, guideBg, guideLbl,
                bodyFont, bodyBold, rounded);
            return ui;
        }
    }
}
