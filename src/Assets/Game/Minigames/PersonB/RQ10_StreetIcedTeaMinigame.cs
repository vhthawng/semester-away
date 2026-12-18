using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-10: Trà đá vỉa hè &amp; Trốn Trật tự đô thị.
    /// Renders an illustrated 32-bit Hi-Bit Saigon street with live layered player avatar
    /// (preserving the player's created character), friend banter dialogue box with portrait,
    /// interactive "KHAY VỈA HÈ" tray (Trà đá, Trà tắc, Hướng dương), VinBus 08 &amp; Dorm P.204
    /// escape zones, and Urban Patrol chase escape.
    /// </summary>
    public sealed class RQ10_StreetIcedTeaMinigame : MinigameBase
    {
        struct TeaRound
        {
            public string friendLine;
            public string[] cards;
            public int trendIndex;
        }

        static readonly TeaRound[] Rounds =
        {
            new TeaRound
            {
                friendLine = "Nhấp chọn đồ uống hoặc phản ứng cùng bạn trọ:",
                cards = new[]
                {
                    "Cụng ly xả hơi (+TT)",
                    "Chém gió tiếp"
                },
                trendIndex = 0
            },
            new TeaRound
            {
                friendLine = "Coi chừng xe Trật tự đô thị sắp tuần qua đầu hẻm!",
                cards = new[]
                {
                    "Chuẩn bị đứng dậy chạy!",
                    "Ngồi uống thêm chút nữa"
                },
                trendIndex = 0
            }
        };

        static readonly string[] FriendBubbleLines =
        {
            "Ê mới đầu kỳ bài tập dồn dập quá trời!",
            "Coi chừng đầu hẻm có xe Trật tự đô thị!"
        };

        const float PlayerRunSpeed = 275f;
        const float PatrolChaseSpeed = 148f;
        const float CatchRadius = 38f;
        const float EscapeThresholdX = 310f;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        UiLayeredCharacterAvatar playerAvatar;
        UiLayeredCharacterAvatar friendAvatar;
        UiLayeredCharacterAvatar patrolOfficerA;
        UiLayeredCharacterAvatar patrolOfficerB;
        RectTransform playerRt;
        RectTransform patrolARt;
        RectTransform patrolBRt;

        UnityEngine.UI.Image teaCupLeftImg;
        UnityEngine.UI.Image teaCupRightImg;
        UnityEngine.UI.Image snackPlateImg;
        RectTransform tablePropsBounceRt;
        Sprite icedTeaSprite;
        Sprite kumquatTeaSprite;
        Sprite sunflowerSeedsSprite;
        Sprite slotNormalSprite;
        Sprite slotSelectedSprite;

        GameObject banterPanel;
        GameObject sidewalkTrayPanel;
        TextMeshProUGUI promptText;
        UnityEngine.UI.Button[] cardButtons = new UnityEngine.UI.Button[2];
        TextMeshProUGUI[] cardLabels = new TextMeshProUGUI[2];
        UnityEngine.UI.Image[] trayCardBgs = new UnityEngine.UI.Image[3];

        GameObject chaseHudBar;
        TextMeshProUGUI statusText;
        TextMeshProUGUI chaseHintText;
        UnityEngine.UI.Button standUpButton;

        enum Phase { Intro, BanterSeated, PatrolChase, Result }
        Phase phase;

        Vector2 playerPos;
        Vector2 patrolAPos;
        Vector2 patrolBPos;
        int roundIdx;
        int trendHits;
        int selectedTrayIndex;
        float tableBounceTimer;
        bool playerSeated;
        bool patrolActive;
        bool waitingResult;

        static readonly Vector2 TableSeatPos = new Vector2(-5f, 11f);

        public bool IsPatrolAlertActive => patrolActive;
        public bool IsPlayerSeated => playerSeated;
        public bool HasVisiblePeople =>
            playerAvatar != null && friendAvatar != null && patrolOfficerA != null && patrolOfficerB != null
            && (appearanceCatalog == null
                || (playerAvatar.HasValidSprites && friendAvatar.HasValidSprites && patrolOfficerA.HasValidSprites));

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite icedTeaSp,
            CharacterAppearanceCatalog catalog = null,
            Sprite busShelterSp = null, Sprite busVehicleSp = null, Sprite drinkCartSp = null,
            Sprite cafeTableSp = null, Sprite dormBuildingSp = null, Sprite sidewalkTileSp = null,
            Sprite streetBackdropSp = null, Sprite kumquatTeaSp = null, Sprite sunflowerSeedsSp = null,
            Sprite slotNormalSp = null, Sprite slotSelectedSp = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;
            icedTeaSprite = icedTeaSp;
            kumquatTeaSprite = kumquatTeaSp != null ? kumquatTeaSp : icedTeaSp;
            sunflowerSeedsSprite = sunflowerSeedsSp;
            slotNormalSprite = slotNormalSp != null ? slotNormalSp : woodBtnSp;
            slotSelectedSprite = slotSelectedSp != null ? slotSelectedSp : greenBtnSp;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ10_StreetIcedTea",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.22f, 0.25f, 0.28f, 1f);
            shell.SetHeader("Q10 · TRÀ ĐÁ VỈA HÈ & TRỐN TRẬT TỰ ĐÔ THỊ",
                "Chọn đồ uống & trò chuyện cùng bạn — khi còi hú, bấm [Space] đứng dậy chạy ra VinBus 08 hoặc Phòng trọ P.204!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // 1. Full 32-bit Hi-Bit Saigon Sidewalk Backdrop (fallback to tiled sidewalk if null)
            if (streetBackdropSp != null)
            {
                var bgImg = UiFactory.CreatePanel("SaigonStreetBackdrop", stage, Color.white, streetBackdropSp, false);
                bgImg.type = UnityEngine.UI.Image.Type.Simple;
                bgImg.preserveAspect = false;
                UiFactory.StretchFill(bgImg.rectTransform);
            }
            else
            {
                var roadLine = UiFactory.CreatePanel("RoadCenterLine", stage, new Color(0.92f, 0.84f, 0.42f, 0.55f), null, false);
                roadLine.rectTransform.anchorMin = new Vector2(0.02f, 0.07f);
                roadLine.rectTransform.anchorMax = new Vector2(0.98f, 0.085f);
                roadLine.rectTransform.offsetMin = Vector2.zero;
                roadLine.rectTransform.offsetMax = Vector2.zero;

                var curb = UiFactory.CreatePanel("SidewalkCurb", stage, new Color(0.54f, 0.52f, 0.48f, 1f), null, false);
                curb.rectTransform.anchorMin = new Vector2(0f, 0.14f);
                curb.rectTransform.anchorMax = new Vector2(1f, 0.86f);
                curb.rectTransform.offsetMin = Vector2.zero;
                curb.rectTransform.offsetMax = Vector2.zero;

                var sidewalk = UiFactory.CreatePanel("SidewalkFloor", stage,
                    sidewalkTileSp != null ? new Color(0.92f, 0.88f, 0.80f, 1f) : new Color(0.76f, 0.72f, 0.64f, 1f),
                    sidewalkTileSp, false);
                if (sidewalkTileSp != null) sidewalk.type = UnityEngine.UI.Image.Type.Tiled;
                sidewalk.rectTransform.anchorMin = new Vector2(0f, 0.17f);
                sidewalk.rectTransform.anchorMax = new Vector2(1f, 0.83f);
                sidewalk.rectTransform.offsetMin = Vector2.zero;
                sidewalk.rectTransform.offsetMax = Vector2.zero;
            }

            var sPill = UiFactory.CreatePanel("StatusPill", stage, new Color(0.24f, 0.15f, 0.08f, 0.92f), roundedSp, false);
            sPill.rectTransform.anchorMin = sPill.rectTransform.anchorMax = sPill.rectTransform.pivot = new Vector2(0.5f, 1f);
            sPill.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            sPill.rectTransform.sizeDelta = new Vector2(460f, 30f);
            statusText = UiFactory.CreateText("StatusText", sPill.transform, "Pha 1/2 · Nhâm nhi & Chém gió",
                bodyBold, 13.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(statusText.rectTransform, 10f, 2f, 10f, 2f);

            // 2. Left Escape Zone: Framed VinBus 08 Shelter & Bus
            var busZone = UiFactory.CreatePanel("VinBus08EscapeZone", stage, Color.white, sectionBoxSp, false, 1.35f);
            busZone.rectTransform.anchorMin = busZone.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            busZone.rectTransform.anchoredPosition = new Vector2(-346f, 44f);
            busZone.rectTransform.sizeDelta = new Vector2(150f, 192f);

            var busTint = UiFactory.CreatePanel("BusGreenTint", busZone.transform, new Color(0.16f, 0.50f, 0.28f, 0.14f), roundedSp, false);
            UiFactory.StretchFill(busTint.rectTransform, 6f, 6f, 6f, 6f);

            var busBadge = UiFactory.CreatePanel("BusEscapeBadge", busZone.transform, new Color(0.14f, 0.44f, 0.25f, 0.96f), roundedSp, false);
            busBadge.rectTransform.anchorMin = busBadge.rectTransform.anchorMax = busBadge.rectTransform.pivot = new Vector2(0.5f, 1f);
            busBadge.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            busBadge.rectTransform.sizeDelta = new Vector2(138f, 38f);
            var busLbl = UiFactory.CreateText("BusEscapeLbl", busBadge.transform, "TRẠM VINBUS 08\n(Chạy tới trốn)",
                bodyBold, 10.5f, UiTheme.InkOnDark, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(busLbl.rectTransform, 4f, 2f, 4f, 2f);

            if (busShelterSp != null)
            {
                var shImg = UiFactory.CreatePanel("BusShelterArt", busZone.transform, Color.white, busShelterSp, false);
                shImg.preserveAspect = true;
                shImg.rectTransform.anchorMin = shImg.rectTransform.anchorMax = new Vector2(0.5f, 0.52f);
                shImg.rectTransform.sizeDelta = new Vector2(114f, 76f);
            }
            if (busVehicleSp != null)
            {
                var busImg = UiFactory.CreatePanel("VinBusArt", busZone.transform, Color.white, busVehicleSp, false);
                busImg.preserveAspect = true;
                busImg.rectTransform.anchorMin = busImg.rectTransform.anchorMax = new Vector2(0.5f, 0.22f);
                busImg.rectTransform.sizeDelta = new Vector2(124f, 58f);
            }

            // 3. Right Escape Zone: Framed Phòng trọ P.204
            var dormZone = UiFactory.CreatePanel("DormP204EscapeZone", stage, Color.white, sectionBoxSp, false, 1.35f);
            dormZone.rectTransform.anchorMin = dormZone.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dormZone.rectTransform.anchoredPosition = new Vector2(346f, 44f);
            dormZone.rectTransform.sizeDelta = new Vector2(150f, 192f);

            var dormTint = UiFactory.CreatePanel("DormWarmTint", dormZone.transform, new Color(0.56f, 0.34f, 0.16f, 0.12f), roundedSp, false);
            UiFactory.StretchFill(dormTint.rectTransform, 6f, 6f, 6f, 6f);

            var dormBadge = UiFactory.CreatePanel("DormEscapeBadge", dormZone.transform, new Color(0.45f, 0.26f, 0.12f, 0.96f), roundedSp, false);
            dormBadge.rectTransform.anchorMin = dormBadge.rectTransform.anchorMax = dormBadge.rectTransform.pivot = new Vector2(0.5f, 1f);
            dormBadge.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            dormBadge.rectTransform.sizeDelta = new Vector2(138f, 38f);
            var dormLbl = UiFactory.CreateText("DormEscapeLbl", dormBadge.transform, "PHÒNG TRỌ P.204\n(Chạy vào trốn)",
                bodyBold, 10.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(dormLbl.rectTransform, 4f, 2f, 4f, 2f);

            if (dormBuildingSp != null)
            {
                var dormArt = UiFactory.CreatePanel("DormBuildingArt", dormZone.transform, Color.white, dormBuildingSp, false);
                dormArt.preserveAspect = true;
                dormArt.rectTransform.anchorMin = dormArt.rectTransform.anchorMax = new Vector2(0.5f, 0.38f);
                dormArt.rectTransform.sizeDelta = new Vector2(128f, 126f);
            }

            // 4. Center Quán Trà Đá Vỉa Hè: Drink Cart + Plastic Stools + Table + Served Cups/Snack
            if (drinkCartSp != null)
            {
                var cartImg = UiFactory.CreatePanel("DrinkCartArt", stage, Color.white, drinkCartSp, false);
                cartImg.preserveAspect = true;
                cartImg.rectTransform.anchorMin = cartImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                cartImg.rectTransform.anchoredPosition = new Vector2(-108f, 68f);
                cartImg.rectTransform.sizeDelta = new Vector2(108f, 108f);
            }

            var leftStool = UiFactory.CreatePanel("StoolLeft", stage, new Color(0.84f, 0.22f, 0.20f, 1f), roundedSp, false);
            leftStool.rectTransform.anchorMin = leftStool.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            leftStool.rectTransform.anchoredPosition = TableSeatPos + new Vector2(0f, 6f);
            leftStool.rectTransform.sizeDelta = new Vector2(28f, 18f);
            if (cafeTableSp != null) leftStool.gameObject.SetActive(false);

            var rightStool = UiFactory.CreatePanel("StoolRight", stage, new Color(0.22f, 0.48f, 0.84f, 1f), roundedSp, false);
            rightStool.rectTransform.anchorMin = rightStool.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rightStool.rectTransform.anchoredPosition = new Vector2(58f, 10f);
            rightStool.rectTransform.sizeDelta = new Vector2(28f, 18f);
            if (cafeTableSp != null) rightStool.gameObject.SetActive(false);

            if (cafeTableSp != null)
            {
                var tableArt = UiFactory.CreatePanel("SaigonCafeTableArt", stage, Color.white, cafeTableSp, false);
                tableArt.preserveAspect = true;
                tableArt.rectTransform.anchorMin = tableArt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tableArt.rectTransform.anchoredPosition = new Vector2(20f, 22f);
                tableArt.rectTransform.sizeDelta = new Vector2(72f, 56f);
            }
            else
            {
                var teaTable = UiFactory.CreatePanel("TeaTableBlue", stage, new Color(0.22f, 0.52f, 0.84f, 1f), roundedSp, false);
                teaTable.rectTransform.anchorMin = teaTable.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                teaTable.rectTransform.anchoredPosition = new Vector2(20f, 22f);
                teaTable.rectTransform.sizeDelta = new Vector2(74f, 44f);
            }

            tablePropsBounceRt = UiFactory.CreateRect("TablePropsGroup", stage);
            tablePropsBounceRt.anchorMin = tablePropsBounceRt.anchorMax = new Vector2(0.5f, 0.5f);
            tablePropsBounceRt.anchoredPosition = new Vector2(20f, 34f);
            tablePropsBounceRt.sizeDelta = new Vector2(70f, 36f);

            teaCupLeftImg = UiFactory.CreatePanel("TeaCupLeft", tablePropsBounceRt, Color.white, icedTeaSp, false);
            teaCupLeftImg.preserveAspect = true;
            teaCupLeftImg.rectTransform.anchorMin = teaCupLeftImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            teaCupLeftImg.rectTransform.anchoredPosition = new Vector2(-16f, 2f);
            teaCupLeftImg.rectTransform.sizeDelta = new Vector2(22f, 24f);
            if (icedTeaSp == null) teaCupLeftImg.gameObject.SetActive(false);

            teaCupRightImg = UiFactory.CreatePanel("TeaCupRight", tablePropsBounceRt, Color.white, icedTeaSp, false);
            teaCupRightImg.preserveAspect = true;
            teaCupRightImg.rectTransform.anchorMin = teaCupRightImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            teaCupRightImg.rectTransform.anchoredPosition = new Vector2(16f, 2f);
            teaCupRightImg.rectTransform.sizeDelta = new Vector2(22f, 24f);
            if (icedTeaSp == null) teaCupRightImg.gameObject.SetActive(false);

            snackPlateImg = UiFactory.CreatePanel("SnackPlateProp", tablePropsBounceRt, Color.white, sunflowerSeedsSp, false);
            snackPlateImg.preserveAspect = true;
            snackPlateImg.rectTransform.anchorMin = snackPlateImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            snackPlateImg.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            snackPlateImg.rectTransform.sizeDelta = new Vector2(26f, 18f);
            snackPlateImg.gameObject.SetActive(false);

            // 5. Friend & Created Player Avatars (seated on stools!)
            friendAvatar = UiLayeredCharacterAvatar.Create(stage, "TeaFriendAvatar", new Vector2(68f, 76f));
            var fRt = friendAvatar.GetComponent<RectTransform>();
            fRt.anchorMin = fRt.anchorMax = new Vector2(0.5f, 0.5f);
            fRt.anchoredPosition = new Vector2(45f, 11f);

            playerAvatar = UiLayeredCharacterAvatar.Create(stage, "TeaPlayerAvatar", new Vector2(74f, 82f));
            playerRt = playerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.anchoredPosition = TableSeatPos;

            // 6. Animated Urban Patrol Chasers
            patrolOfficerA = UiLayeredCharacterAvatar.Create(stage, "UrbanPatrolA", new Vector2(74f, 82f));
            patrolARt = patrolOfficerA.GetComponent<RectTransform>();
            patrolARt.anchorMin = patrolARt.anchorMax = new Vector2(0.5f, 0.5f);

            patrolOfficerB = UiLayeredCharacterAvatar.Create(stage, "UrbanPatrolB", new Vector2(74f, 82f));
            patrolBRt = patrolOfficerB.GetComponent<RectTransform>();
            patrolBRt.anchorMin = patrolBRt.anchorMax = new Vector2(0.5f, 0.5f);

            // 7. Bottom-Left Banter Action Box (Phase 1 — dialogue lines shown via overhead character bubbles!)
            banterPanel = UiFactory.CreatePanel("BanterCardPanel", stage, Color.white, sectionBoxSp, false, 1.35f).gameObject;
            var bpRt = banterPanel.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0.02f, 0.025f);
            bpRt.anchorMax = new Vector2(0.625f, 0.285f);
            bpRt.offsetMin = Vector2.zero;
            bpRt.offsetMax = Vector2.zero;

            promptText = UiFactory.CreateText("PromptText", banterPanel.transform, "", bodyBold, 14f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            promptText.rectTransform.anchorMin = new Vector2(0.04f, 0.56f);
            promptText.rectTransform.anchorMax = new Vector2(0.96f, 0.90f);
            promptText.rectTransform.offsetMin = Vector2.zero;
            promptText.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 2; i++)
            {
                int idx = i;
                var btn = UiFactory.CreateCozyButton($"BtnTeaCard_{i}", banterPanel.transform, "",
                    bodyBold, i == 0 ? greenBtnSp : woodBtnSp, i == 0 ? UiTheme.InkOnDark : UiTheme.InkOnWood,
                    out var lbl, 13.5f, 1.3f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(i == 0 ? 0.04f : 0.52f, 0.12f);
                rt.anchorMax = new Vector2(i == 0 ? 0.48f : 0.96f, 0.50f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                btn.onClick.AddListener(() => SelectCard(idx));
                cardButtons[i] = btn;
                cardLabels[i] = lbl;
            }

            // 8. Bottom-Right Interactive "KHAY VỈA HÈ" Panel (Phase 1)
            sidewalkTrayPanel = UiFactory.CreatePanel("SidewalkTrayPanel", stage, Color.white, sectionBoxSp, false, 1.35f).gameObject;
            var stRt = sidewalkTrayPanel.GetComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.64f, 0.025f);
            stRt.anchorMax = new Vector2(0.98f, 0.345f);
            stRt.offsetMin = Vector2.zero;
            stRt.offsetMax = Vector2.zero;

            var trayTitle = UiFactory.CreateText("TrayTitle", sidewalkTrayPanel.transform, "KHAY VỈA HÈ",
                displayBold, 14f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            trayTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            trayTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            trayTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            trayTitle.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            trayTitle.rectTransform.sizeDelta = new Vector2(0f, 24f);

            var trayRow = UiFactory.CreateRect("TrayCardsRow", sidewalkTrayPanel.transform);
            UiFactory.StretchFill(trayRow, 10f, 10f, 10f, 32f);
            var hlg = trayRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            string[] trayNames = { "Trà đá", "Trà tắc", "Hướng dương" };
            Sprite[] traySprites = { icedTeaSprite, kumquatTeaSprite, sunflowerSeedsSprite };
            for (int i = 0; i < 3; i++)
            {
                int itemIdx = i;
                var cardBtn = UiFactory.CreateCozySlotCard(
                    $"BtnTrayItem_{i}", trayRow, traySprites[i], trayNames[i],
                    bodyBold, i == 0 ? slotSelectedSprite : slotNormalSprite,
                    out var bgImg, out _, out _, 46f, 11.5f);
                cardBtn.onClick.AddListener(() => SelectTrayItem(itemIdx));
                trayCardBgs[i] = bgImg;
            }

            // 9. Bottom Chase Action Bar (Phase 2)
            chaseHudBar = UiFactory.CreatePanel("ChaseHudBar", stage, new Color(0.55f, 0.14f, 0.12f, 0.94f), roundedSp, false).gameObject;
            var chRt = chaseHudBar.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0.06f, 0.025f);
            chRt.anchorMax = new Vector2(0.94f, 0.15f);
            chRt.offsetMin = Vector2.zero;
            chRt.offsetMax = Vector2.zero;

            chaseHintText = UiFactory.CreateText("ChaseHint", chaseHudBar.transform,
                "[CÒI] TRẬT TỰ ĐÔ THỊ ĐANG LAO TỚI! Bấm [Space] đứng dậy rồi chạy bằng [WASD] ra Bus 08 / Phòng trọ!",
                bodyBold, 13f, Color.white, TextAlignmentOptions.Left);
            chaseHintText.rectTransform.anchorMin = new Vector2(0.02f, 0f);
            chaseHintText.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            chaseHintText.rectTransform.offsetMin = Vector2.zero;
            chaseHintText.rectTransform.offsetMax = Vector2.zero;

            standUpButton = UiFactory.CreateCozyButton("BtnStandUpEscape", chaseHudBar.transform, "ĐỨNG DẬY CHẠY! [SPACE]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13f, 1.3f, true);
            var suRt = standUpButton.GetComponent<RectTransform>();
            suRt.anchorMin = new Vector2(0.73f, 0.12f);
            suRt.anchorMax = new Vector2(0.98f, 0.88f);
            suRt.offsetMin = Vector2.zero;
            suRt.offsetMax = Vector2.zero;
            standUpButton.onClick.AddListener(StandUpFromStool);

            chaseHudBar.SetActive(false);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SyncTeaPeople();

            roundIdx = 0;
            trendHits = 0;
            selectedTrayIndex = 0;
            tableBounceTimer = 0f;
            playerSeated = true;
            patrolActive = false;
            waitingResult = false;
            phase = Phase.Intro;

            playerPos = TableSeatPos;
            if (playerRt != null) playerRt.anchoredPosition = playerPos;
            playerAvatar?.SetSeated(true);
            playerAvatar?.SetFacing(2, false, 0);

            if (teaCupLeftImg != null)
            {
                teaCupLeftImg.sprite = icedTeaSprite;
                teaCupLeftImg.gameObject.SetActive(icedTeaSprite != null);
            }
            if (teaCupRightImg != null)
            {
                teaCupRightImg.sprite = icedTeaSprite;
                teaCupRightImg.gameObject.SetActive(icedTeaSprite != null);
            }
            if (snackPlateImg != null) snackPlateImg.gameObject.SetActive(false);
            UpdateTrayCardHighlights();

            patrolOfficerA?.gameObject.SetActive(false);
            patrolOfficerB?.gameObject.SetActive(false);

            if (banterPanel != null) banterPanel.SetActive(true);
            if (sidewalkTrayPanel != null) sidewalkTrayPanel.SetActive(true);
            if (chaseHudBar != null) chaseHudBar.SetActive(false);
            BindRound(0);

            shell.ShowIntro(
                "TRÀ ĐÁ VỈA HÈ — NÉ TRẬT TỰ ĐÔ THỊ",
                "- Chọn <b>Trà đá</b>, <b>Trà tắc</b>, hoặc <b>Hướng dương</b> ở Khay vỉa hè và cụng ly chém gió cùng bạn trọ.\n" +
                "- Khi <b>Trật tự đô thị</b> hú còi: lập tức bấm <b>[Space]</b> đứng dậy rồi dùng <b>[WASD / Mũi tên]</b> chạy ra <b>VinBus 08</b> hoặc <b>Phòng trọ P.204</b>!\n" +
                "- Trốn thoát nhận <b>+90 Xu</b> & <b>+50 Tinh thần</b>!",
                BeginPlay);
        }

        void SyncTeaPeople()
        {
            // Preserve the exact character created by the player on the stage avatar!
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);

            friendAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Hùng",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN
            }, appearanceCatalog);
            friendAvatar?.SetFacing(2, true, 0);
            friendAvatar?.SetSeated(true);

            var patrolProf = new PlayerProfile
            {
                playerName = "Trật tự đô thị",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN_WHITE
            };
            patrolOfficerA?.ApplyProfile(patrolProf, appearanceCatalog);
            patrolOfficerB?.ApplyProfile(patrolProf, appearanceCatalog);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            phase = Phase.BanterSeated;
            waitingResult = false;
            BindRound(0);
        }

        public void SelectTrayItem(int index)
        {
            if (phase != Phase.BanterSeated || waitingResult) return;
            selectedTrayIndex = Mathf.Clamp(index, 0, 2);
            tableBounceTimer = 0.28f;
            UpdateTrayCardHighlights();
            MinigameAudioController.EnsureInstance()?.PlayClink();

            if (index == 0)
            {
                if (teaCupLeftImg != null) { teaCupLeftImg.sprite = icedTeaSprite; teaCupLeftImg.gameObject.SetActive(icedTeaSprite != null); }
                if (teaCupRightImg != null) { teaCupRightImg.sprite = icedTeaSprite; teaCupRightImg.gameObject.SetActive(icedTeaSprite != null); }
                playerAvatar?.ShowSpeechTag("Làm ly trà đá mát lạnh!", uiBodyBold, new Color(0.18f, 0.45f, 0.28f, 0.94f), 2.2f, -72f);
            }
            else if (index == 1)
            {
                if (teaCupLeftImg != null) { teaCupLeftImg.sprite = kumquatTeaSprite; teaCupLeftImg.gameObject.SetActive(kumquatTeaSprite != null); }
                if (teaCupRightImg != null) { teaCupRightImg.sprite = kumquatTeaSprite; teaCupRightImg.gameObject.SetActive(kumquatTeaSprite != null); }
                playerAvatar?.ShowSpeechTag("Trà tắc chua ngọt tỉnh ngủ!", uiBodyBold, new Color(0.76f, 0.44f, 0.08f, 0.94f), 2.2f, -72f);
            }
            else
            {
                if (snackPlateImg != null && sunflowerSeedsSprite != null)
                {
                    snackPlateImg.sprite = sunflowerSeedsSprite;
                    snackPlateImg.gameObject.SetActive(true);
                }
                playerAvatar?.ShowSpeechTag("Cắn hướng dương chém gió!", uiBodyBold, new Color(0.42f, 0.28f, 0.14f, 0.94f), 2.2f, -72f);
            }
        }

        void UpdateTrayCardHighlights()
        {
            for (int i = 0; i < trayCardBgs.Length; i++)
            {
                if (trayCardBgs[i] != null)
                    UiSkin.Apply(trayCardBgs[i], (i == selectedTrayIndex) ? slotSelectedSprite : slotNormalSprite);
            }
        }

        public void SelectCard(int cardIndex)
        {
            if (phase != Phase.BanterSeated || waitingResult || roundIdx >= Rounds.Length) return;
            var r = Rounds[roundIdx];
            MinigameAudioController.EnsureInstance()?.PlayClink();
            if (cardIndex == r.trendIndex)
            {
                trendHits++;
                tableBounceTimer = 0.28f;
                playerAvatar?.ShowSpeechTag("Dzô! Xả hơi nào!", uiBodyBold, new Color(0.16f, 0.48f, 0.28f, 0.92f), 1.6f, -72f);
                friendAvatar?.ShowSpeechTag("Quá chuẩn luôn!", uiBodyBold, new Color(0.16f, 0.48f, 0.28f, 0.92f), 1.6f, 72f);
            }
            else
            {
                playerAvatar?.ShowSpeechTag("Ngồi chill thêm chút!", uiBodyBold, new Color(0.28f, 0.36f, 0.44f, 0.92f), 1.4f, -72f);
            }
            roundIdx++;
            if (roundIdx >= Rounds.Length)
                StartPatrolChasePhase();
            else
                BindRound(roundIdx);
        }

        void StartPatrolChasePhase()
        {
            phase = Phase.PatrolChase;
            patrolActive = true;
            playerSeated = true;
            playerAvatar?.SetSeated(true);

            if (banterPanel != null) banterPanel.SetActive(false);
            if (sidewalkTrayPanel != null) sidewalkTrayPanel.SetActive(false);
            if (chaseHudBar != null) chaseHudBar.SetActive(true);
            if (standUpButton != null) standUpButton.gameObject.SetActive(true);

            patrolAPos = new Vector2(-190f, 145f);
            patrolBPos = new Vector2(190f, 145f);
            if (patrolOfficerA != null)
            {
                patrolOfficerA.gameObject.SetActive(true);
                patrolARt.anchoredPosition = patrolAPos;
                patrolOfficerA.ShowSpeechTag("Đứng lại kiểm tra!", uiBodyBold, new Color(0.75f, 0.16f, 0.14f, 0.95f), 2.5f);
            }
            if (patrolOfficerB != null)
            {
                patrolOfficerB.gameObject.SetActive(true);
                patrolBRt.anchoredPosition = patrolBPos;
            }
            if (statusText != null) statusText.text = "[CÒI!] ĐỨNG DẬY CHẠY RA VINBUS 08 HOẶC PHÒNG TRỌ!";
            MinigameAudioController.EnsureInstance()?.PlayAlertWhistle();
            shell.TriggerShake(7f, 0.22f);
        }

        public void StandUpFromStool()
        {
            if (phase != Phase.PatrolChase || !playerSeated) return;
            playerSeated = false;
            playerAvatar?.SetSeated(false);
            MinigameAudioController.EnsureInstance()?.PlayPop();
            friendAvatar?.ShowSpeechTag("Chạy lẹ bồ ơi!", uiBodyBold, new Color(0.76f, 0.36f, 0.12f, 0.92f), 1.8f);
            if (standUpButton != null) standUpButton.gameObject.SetActive(false);
            if (chaseHintText != null)
                chaseHintText.text = "[OK] Đã đứng dậy! Dùng [WASD / Mũi tên] chạy sang TRÁI (VinBus 08) hoặc PHẢI (P.204)!";
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }
            if (waitingResult) return;

            float dt = Time.unscaledDeltaTime;

            if (tablePropsBounceRt != null)
            {
                if (tableBounceTimer > 0f)
                {
                    tableBounceTimer -= dt;
                    float s = 1f + Mathf.Sin(Time.unscaledTime * 28f) * 0.08f * Mathf.Clamp01(tableBounceTimer * 3.5f);
                    tablePropsBounceRt.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    tablePropsBounceRt.localScale = Vector3.one;
                }
            }

            if (phase == Phase.BanterSeated)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) SelectCard(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectCard(1);
                return;
            }

            if (phase != Phase.PatrolChase) return;

            if (playerSeated && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A)
                || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D)
                || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)))
            {
                StandUpFromStool();
            }

            if (!playerSeated)
            {
                Vector2 move = Vector2.zero;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

                if (move.sqrMagnitude > 0.01f)
                {
                    move.Normalize();
                    playerPos += move * PlayerRunSpeed * dt;
                    playerPos.x = Mathf.Clamp(playerPos.x, -385f, 385f);
                    playerPos.y = Mathf.Clamp(playerPos.y, -155f, 130f);
                    if (playerRt != null) playerRt.anchoredPosition = playerPos;

                    if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                        playerAvatar?.SetFacing(2, move.x < 0f, 0);
                    else
                        playerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false, 0);
                    playerAvatar?.TickWalk(dt, 11f);
                }
                else
                {
                    playerAvatar?.ResetIdle();
                }

                if (playerPos.x <= -EscapeThresholdX)
                {
                    FinishMinigame(won: true, escapedByBus: true);
                    return;
                }
                if (playerPos.x >= EscapeThresholdX)
                {
                    FinishMinigame(won: true, escapedByBus: false);
                    return;
                }
            }

            if (StepPatrolChaser(patrolOfficerA, patrolARt, ref patrolAPos, dt)
                || StepPatrolChaser(patrolOfficerB, patrolBRt, ref patrolBPos, dt))
            {
                FinishMinigame(won: false, escapedByBus: false);
            }
        }

        bool StepPatrolChaser(UiLayeredCharacterAvatar officer, RectTransform rt, ref Vector2 pos, float dt)
        {
            if (officer == null || !officer.gameObject.activeSelf) return false;
            Vector2 delta = playerPos - pos;
            if (delta.magnitude <= CatchRadius) return true;

            pos = Vector2.MoveTowards(pos, playerPos, PatrolChaseSpeed * dt);
            if (rt != null) rt.anchoredPosition = pos;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                officer.SetFacing(2, delta.x < 0f, 0);
            else
                officer.SetFacing(delta.y > 0f ? 1 : 0, false, 0);
            officer.TickWalk(dt, 14f);
            return false;
        }

        public void PrepareShowcaseForTesting()
        {
            if (!IsRunning) return;
            if (shell != null && shell.IsIntroVisible) BeginPlay();
            SelectTrayItem(1);
            SelectTrayItem(2);
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            playerSeated = false;
            patrolActive = false;
            playerAvatar?.SetSeated(false);
            playerPos = new Vector2(-EscapeThresholdX - 20f, -20f);
            if (playerRt != null) playerRt.anchoredPosition = playerPos;
            FinishMinigame(won: true, escapedByBus: true);
            shell?.ConfirmResultForTesting();
        }

        void BindRound(int idx)
        {
            var r = Rounds[idx];
            if (statusText != null) statusText.text = $"Pha {idx + 1}/2 · Nhâm nhi & Chém gió";
            if (promptText != null) promptText.text = r.friendLine;
            if (idx < FriendBubbleLines.Length)
                friendAvatar?.ShowSpeechTag(FriendBubbleLines[idx], uiBodyBold, new Color(0.24f, 0.16f, 0.10f, 0.92f), 4.0f, 72f);
            for (int i = 0; i < 2; i++)
            {
                if (cardLabels[i] != null) cardLabels[i].text = r.cards[i];
            }
        }

        void FinishMinigame(bool won, bool escapedByBus)
        {
            phase = Phase.Result;
            waitingResult = true;
            patrolActive = false;
            var q = ActiveQuest;

            if (won)
            {
                string route = escapedByBus ? "lên kịp VinBus 08" : "chạy thẳng vào Phòng trọ P.204";
                var result = MinigameResult.Success(q.questId, $"Trốn trật tự đô thị thành công ({route})! +90 Xu, +50 Tinh thần!");
                shell.ShowResult("RANK S", new Color(0.86f, 0.52f, 0.06f, 1f), "THOÁT KHỎI TRẬT TỰ ĐÔ THỊ!",
                    $"Bạn đứng dậy nhanh và {route} an toàn!\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardSanity:0} Tinh thần</b>!",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, "Bị đội Trật tự đô thị giữ lại lập biên bản nhắc nhở!");
                shell.ShowResult("BỊ BẮT!", new Color(0.58f, 0.24f, 0.20f, 1f), "CHẠY KHÔNG KỊP RỒI!",
                    "Hãy bấm [Space] đứng dậy ngay khi nghe còi và chạy thẳng ra VinBus 08 hoặc Phòng trọ nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            patrolActive = false;
            waitingResult = false;
            if (shell != null) shell.HideAll();
        }
    }
}
