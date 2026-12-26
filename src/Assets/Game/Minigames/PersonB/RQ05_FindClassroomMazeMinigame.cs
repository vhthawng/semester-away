using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-05: Tìm phòng học (Tòa B · B201-B206) — Giao diện Full-Bleed Minimal 1120x700.
    /// - Xem ảnh chụp phòng học gửi trong nhóm lớp trên Smartphone [F] (không lộ chữ đáp án).
    /// - Đi dọc sảnh Tòa B tìm cửa B201-B206 với bubble gợi ý nổi trên cửa gần nhất.
    /// - Bước vào phòng kiểm tra giảng viên (áo/trái-phải bảng) &amp; dãy bàn sinh viên ngồi thật (lib-seated-0..3).
    /// </summary>
    public sealed class RQ05_FindClassroomMazeMinigame : MinigameBase
    {
        struct RoomConfig
        {
            public string roomCode;
            public string boardTopic;
            public int shirtVariant;      // 0 = KHTN xanh, 1 = Áo trắng, 2 = Áo đỏ
            public bool teacherOnRight;   // false = bên trái bảng, true = bên phải bảng
            public int deskRows;          // 2, 3, hoặc 4 dãy bàn
            public GenderId teacherGender;
            public string teacherHairId;
            public string teacherEyeId;
            public string teacherSkinId;
        }

        static readonly string[] RoomCodes = { "B201", "B202", "B203", "B204", "B205", "B206" };
        static readonly string[] BoardTopics =
        {
            "Giải tích 1\nf(x) = lim (1 + 1/n)^n",
            "Nhập môn Lập trình\nfor (int i = 0; i < n; i++)",
            "Cấu trúc Rời rạc\nA => B  <=>  !A v B",
            "Đại số Tuyến tính\ndet(A - xI) = 0",
            "Cơ sở Dữ liệu\nSELECT * FROM SinhVien",
            "Mạng Máy Tính\nTCP 3-Way Handshake"
        };

        const float StageW = 1120f;
        const float StageH = 700f;
        const float MaxTimeSeconds = 55f;
        const int MaxAttempts = 3;
        const float PlayerMoveSpeed = 290f;
        const float DoorInteractRadius = 112f;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiDisplayBold;
        TMP_FontAsset uiBodyFont;
        TMP_FontAsset uiBodyBold;

        // Corner Minimal HUD (no header bar or dark full-width strip)
        TextMeshProUGUI statusPillText;
        TextMeshProUGUI photoButtonLabel;
        Button photoToggleButton;

        // View 1: Walkable Full-Bleed Hallway (B201-B206)
        GameObject hallwayRoot;
        UiLayeredCharacterAvatar hallwayPlayerAvatar;
        UiLayeredCharacterAvatar hallwayNpcA;
        UiLayeredCharacterAvatar hallwayNpcB;
        readonly Vector2[] doorAnchors = new Vector2[6];
        readonly Vector2[] doorMatPositions = new Vector2[6];
        readonly MinigameHallwayKit.DoorUi[] doorUis = new MinigameHallwayKit.DoorUi[6];
        readonly Image[] doorMatImages = new Image[6];
        GameObject doorBubbleGo;
        RectTransform doorBubbleRt;
        TextMeshProUGUI doorBubbleTxt;
        RectTransform hallwayMinimapPlayerDot;
        Image[] hallwayMinimapDoorDots;
        readonly bool[] visitedRooms = new bool[6];
        Vector2 hallwayPlayerPos;
        float npcTimer;
        const float HallwayHalfWidth = 490f;
        const float HallwayMinY = -124f;
        const float HallwayMaxY = 104f;
        static readonly Color BadgeVisitedColor = new Color(0.12f, 0.42f, 0.24f, 0.92f);
        static readonly Color BadgeWrongColor = new Color(0.56f, 0.18f, 0.16f, 0.94f);

        // View 2: Walk-in Classroom Interior (1120x700 full-bleed)
        GameObject roomRoot;
        MinigameClassroomKit.Backdrop roomBackdrop;
        TextMeshProUGUI roomTitleText;
        TextMeshProUGUI roomBoardText;
        RectTransform roomTeacherRt;
        UiLayeredCharacterAvatar roomTeacherAvatar;
        UiLayeredCharacterAvatar roomPlayerAvatar;
        readonly List<MinigameClassroomKit.ClassroomSeat> roomSeats = new List<MinigameClassroomKit.ClassroomSeat>();
        readonly List<Image> roomSeatedImages = new List<Image>();
        readonly List<RectTransform> roomSeatRows = new List<RectTransform>();
        MinigameClassroomKit.ClassroomSeat roomNearestSeat;
        Vector2 roomPlayerPos;
        const float RoomRootHeight = StageH;
        const float RoomTalkRadius = 148f;
        const float RoomDeskWidth = 108f;
        const float RoomDeskHeight = 64f;
        const float RoomDeskGap = 28f;
        const float RoomDeskTopLimit = 364f;
        static readonly float[] RoomDeskColumnXs = { -295f, -162f, 162f, 295f };

        GameObject roomSpeechBubbleGo;
        RectTransform roomSpeechBubbleRt;
        TextMeshProUGUI roomSpeechBubbleTxt;
        float roomSpeechHideTimer;
        static readonly string[] RoomSeatNames =
        {
            "An", "Bình", "Chi", "Dũng",
            "Giang", "Hà", "Khang", "Lan",
            "Minh", "Ngân", "Phúc", "Quyên",
            "Sang", "Thảo", "Uyên", "Vũ"
        };

        // Seated sprites (real seated KHTN students from Library pack)
        readonly Sprite[] seatedStudentSps = new Sprite[4];
        Sprite decorPlantSp;
        Sprite decorNoticeSp;
        Sprite decorClockSp;
        Sprite decorPhoneSp;

        // View 3: Smartphone Reference Photo Overlay [F]
        GameObject photoOverlayRoot;
        RectTransform photoTeacherRt;
        UiLayeredCharacterAvatar photoTeacherAvatar;
        readonly GameObject[] photoDeskRows = new GameObject[4];
        TextMeshProUGUI photoBoardMiniText;

        // Round state
        readonly RoomConfig[] rooms = new RoomConfig[6];
        int correctRoomIndex;
        int inspectedRoomIndex = -1;
        int nearestDoorIndex = -1;
        int attemptsLeft = MaxAttempts;
        int bumpCount;
        float remainingTime;
        string targetClueText = "";
        bool isPhotoOpen;
        bool playing;
        bool waitingResult;

        public bool IsPhotoOpen => isPhotoOpen;
        public int CurrentInspectedRoom => inspectedRoomIndex;
        public int CorrectRoomIndex => correctRoomIndex;
        public string TargetClueText => targetClueText;
        public float RemainingTime => remainingTime;
        public int BumpCount => bumpCount;

        public bool HasVisiblePeople =>
            hallwayPlayerAvatar != null
            && roomTeacherAvatar != null
            && photoTeacherAvatar != null
            && (appearanceCatalog == null
                || (hallwayPlayerAvatar.HasValidSprites
                    && roomTeacherAvatar.HasValidSprites
                    && photoTeacherAvatar.HasValidSprites));

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp,
            CharacterAppearanceCatalog catalog = null)
        {
            appearanceCatalog = catalog;
            uiDisplayBold = displayBold;
            uiBodyFont = bodyFont;
            uiBodyBold = bodyBold;

            for (int i = 0; i < 4; i++)
                seatedStudentSps[i] = Resources.Load<Sprite>($"Minigames/Classroom/seated-back-{i}");
            decorPlantSp = Resources.Load<Sprite>("Minigames/Classroom/decor-plant");
            decorNoticeSp = Resources.Load<Sprite>("Minigames/Classroom/decor-noticeboard");
            decorClockSp = Resources.Load<Sprite>("Minigames/Classroom/decor-clock");
            decorPhoneSp = Resources.Load<Sprite>("Minigames/Classroom/decor-phone-frame");

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ05_ClassroomFinder",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(StageW, StageH));
            shell.SetFullBleedMode(true);
            shell.StageBackground.color = new Color(0.16f, 0.20f, 0.26f, 1f);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            BuildHallwayView(stage, woodBtnSp, roundedSp);
            BuildRoomInteriorView(stage, woodBtnSp, greenBtnSp, roundedSp);
            BuildReferencePhotoOverlay(stage, greenBtnSp, roundedSp);
            BuildCornerHud(stage, woodBtnSp, roundedSp);

            photoOverlayRoot.SetActive(false);
            roomRoot.SetActive(false);
            hallwayRoot.SetActive(true);
        }

        void BuildCornerHud(RectTransform stage, Sprite woodBtnSp, Sprite roundedSp)
        {
            // Top-Left compact glass timer & attempts pill
            var pill = UiFactory.CreatePanel("CornerTimerPill", stage, new Color(0.08f, 0.12f, 0.18f, 0.86f), roundedSp, false);
            var pRt = pill.rectTransform;
            pRt.anchorMin = pRt.anchorMax = pRt.pivot = new Vector2(0f, 1f);
            pRt.anchoredPosition = new Vector2(14f, -12f);
            pRt.sizeDelta = new Vector2(196f, 34f);

            statusPillText = UiFactory.CreateText("StatusPillTxt", pill.transform, "55.0s · 3/3 lượt",
                uiBodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(statusPillText.rectTransform, 8f, 2f, 8f, 2f);

            // Top-Right Ảnh [F] button
            photoToggleButton = UiFactory.CreateCozyButton("BtnTogglePhoto", stage,
                "Ảnh [F]", uiBodyBold, woodBtnSp, UiTheme.InkOnWood, out photoButtonLabel, 13.5f, 1.3f, true);
            var fRt = photoToggleButton.GetComponent<RectTransform>();
            fRt.anchorMin = fRt.anchorMax = fRt.pivot = new Vector2(1f, 1f);
            fRt.anchoredPosition = new Vector2(-84f, -12f);
            fRt.sizeDelta = new Vector2(106f, 34f);
            photoToggleButton.onClick.AddListener(() => TogglePhoto(!isPhotoOpen));

            // Top-Right clean Esc button (plain text, zero missing glyphs)
            var escBtn = UiFactory.CreateCozyButton("BtnEsc", stage,
                "Esc", uiBodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13.5f, 1.3f, true);
            var eRt = escBtn.GetComponent<RectTransform>();
            eRt.anchorMin = eRt.anchorMax = eRt.pivot = new Vector2(1f, 1f);
            eRt.anchoredPosition = new Vector2(-14f, -12f);
            eRt.sizeDelta = new Vector2(62f, 34f);
            escBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });
        }

        void BuildHallwayView(RectTransform stage, Sprite woodBtnSp, Sprite roundedSp)
        {
            var corridor = MinigameHallwayKit.BuildCorridor(stage, "HallwayView", roundedSp, uiBodyBold, floorSignText: null);
            var rootRt = corridor.root;
            UiFactory.StretchFill(rootRt);
            hallwayRoot = corridor.root.gameObject;

            // Orthogonal cork noticeboard centered on wall between B203 and B204
            if (decorNoticeSp != null)
            {
                var boardImg = UiFactory.CreatePanel("HallwayNoticeboard", corridor.doorsLayer, Color.white, decorNoticeSp, false);
                boardImg.preserveAspect = true;
                var bRt = boardImg.rectTransform;
                bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0.5f);
                bRt.pivot = new Vector2(0.5f, 0f);
                bRt.anchoredPosition = new Vector2(0f, 108f);
                bRt.sizeDelta = new Vector2(78f, 52f);
            }

            // Potted corridor plants flanking left and right corridor ends (inward enough to avoid edge clipping)
            if (decorPlantSp != null)
            {
                float[] plantXs = { -476f, 476f };
                for (int p = 0; p < plantXs.Length; p++)
                {
                    var plantImg = UiFactory.CreatePanel($"HallwayPlant_{p}", corridor.doorsLayer, Color.white, decorPlantSp, false);
                    plantImg.preserveAspect = true;
                    var pRt = plantImg.rectTransform;
                    pRt.anchorMin = pRt.anchorMax = new Vector2(0.5f, 0.5f);
                    pRt.pivot = new Vector2(0.5f, 0f);
                    pRt.anchoredPosition = new Vector2(plantXs[p], 36f);
                    pRt.sizeDelta = new Vector2(64f, 82f);
                }
            }

            // 6 spacious classroom doors spaced across the full 1120px Tòa B corridor (B201-B206)
            const float doorWidth = 82f;
            const float doorHeight = 144f;
            const float doorBottomY = 40f;
            const float matY = 106f; // in walkArea local space (top of walkArea = +147)
            const float doorSpacing = 154f;
            for (int i = 0; i < 6; i++)
            {
                int roomIdx = i;
                float x = (i - 2.5f) * doorSpacing;
                doorAnchors[i] = new Vector2(x, doorBottomY);
                doorMatPositions[i] = new Vector2(x, matY);

                var mat = UiFactory.CreatePanel($"DoorMat_{i}", corridor.walkArea, new Color(0.46f, 0.34f, 0.24f, 0.36f), roundedSp, false);
                mat.rectTransform.anchorMin = mat.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                mat.rectTransform.anchoredPosition = doorMatPositions[i];
                mat.rectTransform.sizeDelta = new Vector2(88f, 18f);
                doorMatImages[i] = mat;

                doorUis[i] = MinigameHallwayKit.CreateDoor(
                    corridor.doorsLayer,
                    $"Door_{RoomCodes[i]}",
                    RoomCodes[i],
                    doorAnchors[i],
                    new Vector2(doorWidth, doorHeight),
                    uiBodyBold,
                    uiBodyBold,
                    roundedSp,
                    () => OnDoorClicked(roomIdx),
                    initialBadge: null);
            }

            // Centered pixel speech bubble floating above the nearest door when approaching
            var bubbleImg = UiFactory.CreatePanel("DoorPromptBubble", corridor.doorsLayer,
                Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp, false);
            doorBubbleRt = bubbleImg.rectTransform;
            doorBubbleRt.anchorMin = doorBubbleRt.anchorMax = new Vector2(0.5f, 0.5f);
            doorBubbleRt.pivot = new Vector2(0.5f, 0f);
            doorBubbleRt.sizeDelta = new Vector2(158f, 52f);
            doorBubbleTxt = UiFactory.CreateText("DoorPromptTxt", bubbleImg.transform, "[E] Vào B201",
                uiBodyBold, 13.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            doorBubbleTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            doorBubbleTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            doorBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            doorBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            doorBubbleGo = bubbleImg.gameObject;
            doorBubbleGo.SetActive(false);

            // Walking students + Player on corridor floor (proportioned to 144px corridor doors)
            hallwayNpcA = UiLayeredCharacterAvatar.Create(corridor.walkArea, "HallwayStudentA", new Vector2(110f, 124f));
            hallwayNpcB = UiLayeredCharacterAvatar.Create(corridor.walkArea, "HallwayStudentB", new Vector2(110f, 124f));
            hallwayPlayerAvatar = UiLayeredCharacterAvatar.Create(corridor.walkArea, "HallwayPlayer", new Vector2(118f, 132f));

            // Compact corridor minimap above bottom balcony railing
            MinigameHallwayKit.BuildMinimap(
                corridor.root,
                new Vector2(1f, 0f),
                new Vector2(-14f, 84f),
                new Vector2(174f, 76f),
                "Tòa B · Tầng 2",
                6,
                uiBodyBold,
                roundedSp,
                out hallwayMinimapPlayerDot,
                out hallwayMinimapDoorDots);
        }

        void BuildRoomInteriorView(RectTransform stage, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            var rootGo = new GameObject("RoomInteriorView", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(rootRt);
            roomRoot = rootGo;

            roomBackdrop = MinigameClassroomKit.BuildBackdrop(rootGo.transform, "ClassroomBackdrop", roundedSp);

            // Classroom wall clock hanging between chalkboard & right window
            if (decorClockSp != null)
            {
                var clk = UiFactory.CreatePanel("ClassroomWallClock", roomBackdrop.root, Color.white, decorClockSp, false);
                clk.preserveAspect = true;
                clk.rectTransform.anchorMin = clk.rectTransform.anchorMax = new Vector2(0.70f, 0.83f);
                clk.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                clk.rectTransform.sizeDelta = new Vector2(48f, 48f);
            }

            // Compact blue room code badge tucked directly below top-left timer pill
            var roomTag = UiFactory.CreatePanel("RoomPlaque", roomBackdrop.overlayLayer,
                new Color(0.11f, 0.23f, 0.41f, 0.94f), roundedSp, false);
            var tagRt = roomTag.rectTransform;
            tagRt.anchorMin = tagRt.anchorMax = tagRt.pivot = new Vector2(0f, 1f);
            tagRt.anchoredPosition = new Vector2(14f, -52f);
            tagRt.sizeDelta = new Vector2(118f, 28f);
            roomTitleText = UiFactory.CreateText("RoomTitle", roomTag.transform, "B201",
                uiDisplayBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(roomTitleText.rectTransform, 4f, 2f, 4f, 2f);

            // Chalkboard text inside board frame
            roomBoardText = UiFactory.CreateText("BoardText", roomBackdrop.boardSurface, "",
                uiBodyBold, 12.5f, new Color(0.95f, 0.98f, 0.92f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(roomBoardText.rectTransform);

            // Lecturer avatar beside chalkboard (left or right side)
            roomTeacherAvatar = UiLayeredCharacterAvatar.Create(roomBackdrop.teacherLayer, "RoomTeacher", new Vector2(124f, 138f));
            roomTeacherRt = roomTeacherAvatar.GetComponent<RectTransform>();
            roomTeacherRt.anchorMin = roomTeacherRt.anchorMax = new Vector2(0.5f, 0.5f);
            roomTeacherRt.pivot = new Vector2(0.5f, 0f);
            roomTeacherRt.anchoredPosition = new Vector2(-310f, 20f);

            // 4 rows x 4 columns of wooden-steel desks with REAL seated student sprites (lib-seated-0..3)!
            roomSeatRows.Clear();
            roomSeats.Clear();
            roomSeatedImages.Clear();
            for (int r = 0; r < 4; r++)
            {
                var rowRoot = MinigameClassroomKit.CreateRowRoot(roomBackdrop.deskLayer, $"RoomDeskRow_{r}", 0f);
                roomSeatRows.Add(rowRoot);
                for (int c = 0; c < RoomDeskColumnXs.Length; c++)
                {
                    int seatIndex = r * RoomDeskColumnXs.Length + c;
                    var seat = MinigameClassroomKit.CreateSeat(
                        rowRoot,
                        $"RoomSeat_{r}_{c}",
                        RoomDeskColumnXs[c],
                        0f,
                        r,
                        c,
                        new Vector2(RoomDeskWidth, RoomDeskHeight),
                        new Vector2(72f, 88f),
                        16f);
                    seat.displayName = RoomSeatNames[Mathf.Clamp(seatIndex, 0, RoomSeatNames.Length - 1)];
                    seat.chatLines = BuildRoomChatLines(seatIndex);

                    // Hide standing-legs-cut visual body while preserving seat.student for centered speech bubble!
                    var clipMask = seat.student.transform.Find("SeatedClipMask");
                    if (clipMask != null) clipMask.gameObject.SetActive(false);

                    // Seated student facing UP (toward chalkboard) rendered ON TOP of the lower bench of DeskSprite!
                    var seatedImg = UiFactory.CreatePanel("SeatedStudentSprite", seat.rect, Color.white, null, false);
                    seatedImg.preserveAspect = true;
                    var sRt = seatedImg.rectTransform;
                    sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0f);
                    sRt.pivot = new Vector2(0.5f, 0f);
                    sRt.anchoredPosition = new Vector2(0f, -2f);
                    sRt.sizeDelta = new Vector2(72f, 84f);
                    int deskIdx = seat.deskImage.transform.GetSiblingIndex();
                    seatedImg.transform.SetSiblingIndex(deskIdx + 1);

                    roomSeats.Add(seat);
                    roomSeatedImages.Add(seatedImg);
                    var capturedSeat = seat;
                    MinigameClassroomKit.AddSeatClickTarget(seat, () => OnRoomSeatClicked(capturedSeat));
                }
            }
            MinigameClassroomKit.LayoutDeskRows(roomSeatRows, 3, RoomDeskTopLimit, RoomDeskHeight, RoomDeskGap);

            // Player avatar inspecting aisles
            roomPlayerAvatar = UiLayeredCharacterAvatar.Create(roomBackdrop.playerLayer, "RoomPlayer", new Vector2(116f, 130f));
            var playerRt = roomPlayerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.pivot = new Vector2(0.5f, 0f);
            roomPlayerPos = new Vector2(-420f, -150f);
            playerRt.anchoredPosition = roomPlayerPos;

            // Floating Speech Bubble on overlayLayer so player/desks never overlap classmate dialogue!
            var rBubbleImg = UiFactory.CreatePanel("RoomSeatSpeechBubble", roomBackdrop.overlayLayer,
                Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp, false);
            roomSpeechBubbleRt = rBubbleImg.rectTransform;
            roomSpeechBubbleRt.anchorMin = roomSpeechBubbleRt.anchorMax = new Vector2(0.5f, 0.5f);
            roomSpeechBubbleRt.pivot = new Vector2(0.5f, 0f);
            roomSpeechBubbleRt.sizeDelta = new Vector2(192f, 56f);
            roomSpeechBubbleTxt = UiFactory.CreateText("BubbleText", rBubbleImg.transform, "",
                uiBodyBold, 12f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            roomSpeechBubbleTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            roomSpeechBubbleTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            roomSpeechBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            roomSpeechBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            roomSpeechBubbleTxt.enableAutoSizing = true;
            roomSpeechBubbleTxt.fontSizeMin = 9.5f;
            roomSpeechBubbleTxt.fontSizeMax = 12.5f;
            roomSpeechBubbleGo = rBubbleImg.gameObject;
            roomSpeechBubbleGo.SetActive(false);

            // Compact Bottom-Right Room Action Buttons (zero verbose clue banner!)
            var btnBack = UiFactory.CreateCozyButton("BtnExitRoom", roomBackdrop.overlayLayer, "[Q] Ra sảnh",
                uiBodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13.5f, 1.3f, true);
            var bBackRt = btnBack.GetComponent<RectTransform>();
            bBackRt.anchorMin = bBackRt.anchorMax = bBackRt.pivot = new Vector2(1f, 0f);
            bBackRt.anchoredPosition = new Vector2(-218f, 14f);
            bBackRt.sizeDelta = new Vector2(126f, 38f);
            btnBack.onClick.AddListener(ExitRoomToHallway);

            var btnPick = UiFactory.CreateCozyButton("BtnConfirmRoom", roomBackdrop.overlayLayer, "[E] Chốt phòng này",
                uiBodyBold, greenBtnSp, Color.white, out _, 14f, 1.3f, true);
            var bPickRt = btnPick.GetComponent<RectTransform>();
            bPickRt.anchorMin = bPickRt.anchorMax = bPickRt.pivot = new Vector2(1f, 0f);
            bPickRt.anchoredPosition = new Vector2(-14f, 14f);
            bPickRt.sizeDelta = new Vector2(196f, 38f);
            btnPick.onClick.AddListener(ConfirmCurrentRoom);
        }

        static string[] BuildRoomChatLines(int seatIndex)
        {
            switch (seatIndex % 5)
            {
                case 0: return new[] { "Thầy giảng cuốn ghê!", "Nhìn kỹ ảnh trước khi chốt nha!" };
                case 1: return new[] { "Nhớ coi áo thầy với dãy bàn đó!", "Lớp nay ngồi cũng gần đủ rồi." };
                case 2: return new[] { "Bên nào bảng nhỉ?", "Chúc bạn tìm đúng phòng!" };
                case 3: return new[] { "Bài hôm nay hơi căng ha.", "Đừng chọn nhầm lộn phòng nhé!" };
                default: return new[] { "Coi kỹ ảnh mẫu [F] chưa?", "Cố lên nha bạn!" };
            }
        }

        void BuildReferencePhotoOverlay(RectTransform stage, Sprite greenBtnSp, Sprite roundedSp)
        {
            var backdrop = UiFactory.CreatePanel("PhotoOverlayBackdrop", stage, new Color(0.05f, 0.06f, 0.10f, 0.78f), null, true);
            UiFactory.StretchFill(backdrop.rectTransform);
            photoOverlayRoot = backdrop.gameObject;

            // Smartphone Frame centered cleanly (decor-phone-frame exact aspect ~334x632)
            var phoneFrame = UiFactory.CreatePanel("PhoneFrame", backdrop.transform, Color.white, decorPhoneSp, false);
            phoneFrame.preserveAspect = true;
            var pfRt = phoneFrame.rectTransform;
            pfRt.anchorMin = pfRt.anchorMax = pfRt.pivot = new Vector2(0.5f, 0.5f);
            pfRt.anchoredPosition = Vector2.zero;
            pfRt.sizeDelta = new Vector2(334f, 632f);

            // Inner Smartphone Screen safely inside dark navy bezel & below top speaker notch
            var screenGo = new GameObject("PhoneScreen", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            screenGo.transform.SetParent(phoneFrame.transform, false);
            var scrRt = screenGo.GetComponent<RectTransform>();
            scrRt.anchorMin = new Vector2(0.072f, 0.042f);
            scrRt.anchorMax = new Vector2(0.928f, 0.925f);
            scrRt.offsetMin = Vector2.zero;
            scrRt.offsetMax = Vector2.zero;
            screenGo.GetComponent<Image>().color = new Color(0.10f, 0.13f, 0.20f, 1f);

            // Compact Chat App Top Bar
            var chatTop = UiFactory.CreatePanel("ChatHeader", scrRt, new Color(0.12f, 0.22f, 0.36f, 1f), null, false);
            chatTop.rectTransform.anchorMin = new Vector2(0f, 0.91f);
            chatTop.rectTransform.anchorMax = new Vector2(1f, 1f);
            chatTop.rectTransform.offsetMin = Vector2.zero;
            chatTop.rectTransform.offsetMax = Vector2.zero;
            var chatTitle = UiFactory.CreateText("ChatTitle", chatTop.transform, "Nhóm Lớp KHTN · 07:28",
                uiBodyBold, 13f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(chatTitle.rectTransform, 6f, 2f, 6f, 2f);

            // One single concise chat bubble (no spoiler bullet list!)
            var msgBubble = UiFactory.CreatePanel("ChatMsgBubble", scrRt, new Color(0.96f, 0.95f, 0.90f, 1f), roundedSp, false);
            msgBubble.rectTransform.anchorMin = new Vector2(0.06f, 0.81f);
            msgBubble.rectTransform.anchorMax = new Vector2(0.94f, 0.895f);
            msgBubble.rectTransform.offsetMin = Vector2.zero;
            msgBubble.rectTransform.offsetMax = Vector2.zero;
            var msgTxt = UiFactory.CreateText("ChatMsgTxt", msgBubble.transform, "Phòng học sáng nay nè bạn ơi!",
                uiBodyBold, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(msgTxt.rectTransform, 8f, 2f, 8f, 2f);

            // Embedded Mini Classroom Photo Snapshot
            var snapBg = UiFactory.CreatePanel("SnapshotBg", scrRt, new Color(0.90f, 0.86f, 0.78f, 1f), roundedSp, false);
            snapBg.rectTransform.anchorMin = new Vector2(0.05f, 0.145f);
            snapBg.rectTransform.anchorMax = new Vector2(0.95f, 0.785f);
            snapBg.rectTransform.offsetMin = Vector2.zero;
            snapBg.rectTransform.offsetMax = Vector2.zero;

            var snapWall = MinigameHallwayKit.CreateTiledRaw("SnapWall", snapBg.transform,
                MinigameClassroomKit.WallTexture, Color.white, 48f, 48f, stretchY: true);
            snapWall.rectTransform.anchorMin = new Vector2(0f, 0.56f);
            snapWall.rectTransform.anchorMax = Vector2.one;
            snapWall.rectTransform.offsetMin = Vector2.zero;
            snapWall.rectTransform.offsetMax = Vector2.zero;
            if (MinigameClassroomKit.WallTexture == null)
                snapWall.color = new Color(0.94f, 0.90f, 0.82f, 1f);

            var snapFloor = MinigameHallwayKit.CreateTiledRaw("SnapFloor", snapBg.transform,
                MinigameClassroomKit.FloorTexture, Color.white, 34f, 34f, stretchY: false);
            snapFloor.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            snapFloor.rectTransform.anchorMax = new Vector2(1f, 0.565f);
            snapFloor.rectTransform.offsetMin = Vector2.zero;
            snapFloor.rectTransform.offsetMax = Vector2.zero;
            if (MinigameClassroomKit.FloorTexture == null)
                snapFloor.color = new Color(0.85f, 0.81f, 0.71f, 1f);

            var snapBaseboard = UiFactory.CreatePanel("SnapBaseboard", snapBg.transform, new Color(0.42f, 0.29f, 0.18f, 1f), null, false);
            snapBaseboard.rectTransform.anchorMin = new Vector2(0f, 0.553f);
            snapBaseboard.rectTransform.anchorMax = new Vector2(1f, 0.578f);
            snapBaseboard.rectTransform.offsetMin = Vector2.zero;
            snapBaseboard.rectTransform.offsetMax = Vector2.zero;

            float[] miniWinX = { 0.13f, 0.87f };
            for (int i = 0; i < miniWinX.Length; i++)
            {
                var win = UiFactory.CreatePanel($"SnapWindow_{i}", snapBg.transform,
                    MinigameClassroomKit.WindowSprite != null ? Color.white : new Color(0.55f, 0.78f, 0.86f, 1f),
                    MinigameClassroomKit.WindowSprite, false);
                win.rectTransform.anchorMin = win.rectTransform.anchorMax = new Vector2(miniWinX[i], 0.77f);
                win.rectTransform.sizeDelta = new Vector2(24f, 20f);
                if (MinigameClassroomKit.WindowSprite != null) win.preserveAspect = true;
            }

            if (decorClockSp != null)
            {
                var miniClk = UiFactory.CreatePanel("SnapClock", snapBg.transform, Color.white, decorClockSp, false);
                miniClk.preserveAspect = true;
                miniClk.rectTransform.anchorMin = miniClk.rectTransform.anchorMax = new Vector2(0.79f, 0.855f);
                miniClk.rectTransform.sizeDelta = new Vector2(16f, 16f);
            }

            var miniBoard = UiFactory.CreatePanel("MiniBoardFrame", snapBg.transform,
                MinigameClassroomKit.ChalkboardSprite != null ? Color.white : new Color(0.11f, 0.32f, 0.22f, 1f),
                MinigameClassroomKit.ChalkboardSprite, false);
            miniBoard.rectTransform.anchorMin = miniBoard.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
            miniBoard.rectTransform.sizeDelta = new Vector2(114f, 48f);
            if (MinigameClassroomKit.ChalkboardSprite != null) miniBoard.preserveAspect = true;

            var miniSurfaceGo = new GameObject("MiniBoardSurface", typeof(RectTransform));
            miniSurfaceGo.transform.SetParent(miniBoard.rectTransform, false);
            var miniSurfaceRt = miniSurfaceGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(miniSurfaceRt, 8f, 6f, 8f, 6f);
            photoBoardMiniText = UiFactory.CreateText("MiniBoardTxt", miniSurfaceRt, "",
                uiBodyBold, 7.5f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(photoBoardMiniText.rectTransform);

            var miniPodium = UiFactory.CreatePanel("MiniPodium", snapBg.transform,
                MinigameClassroomKit.PodiumSprite != null ? Color.white : new Color(0.55f, 0.36f, 0.20f, 1f),
                MinigameClassroomKit.PodiumSprite, false);
            miniPodium.rectTransform.anchorMin = miniPodium.rectTransform.anchorMax = new Vector2(0.5f, 0.59f);
            miniPodium.rectTransform.sizeDelta = new Vector2(76f, 19f);
            if (MinigameClassroomKit.PodiumSprite != null) miniPodium.preserveAspect = true;

            // Mini desk rows with real seated student sprites (lib-seated-0..3) behind desks
            const float miniDeskW = 44f;
            const float miniDeskH = 26f;
            const float miniDeskGap = 11f;
            const float miniTopLimit = 182f;
            float[] miniCols = { -86f, -34f, 34f, 86f };
            for (int r = 0; r < 4; r++)
            {
                float bottom = miniTopLimit - miniDeskH - r * (miniDeskH + miniDeskGap);
                var dRow = UiFactory.CreateRect($"PhotoDeskRow_{r}", snapBg.transform);
                dRow.anchorMin = dRow.anchorMax = new Vector2(0.5f, 0f);
                dRow.pivot = new Vector2(0.5f, 0f);
                dRow.anchoredPosition = new Vector2(0f, bottom);
                dRow.sizeDelta = Vector2.zero;

                for (int c = 0; c < miniCols.Length; c++)
                {
                    var desk = UiFactory.CreatePanel($"PhotoDesk_{r}_{c}", dRow,
                        MinigameClassroomKit.DeskRowSprite != null ? Color.white : new Color(0.62f, 0.40f, 0.20f, 1f),
                        MinigameClassroomKit.DeskRowSprite, false);
                    desk.rectTransform.anchorMin = desk.rectTransform.anchorMax = new Vector2(0f, 0f);
                    desk.rectTransform.pivot = new Vector2(0.5f, 0f);
                    desk.rectTransform.anchoredPosition = new Vector2(miniCols[c], 0f);
                    desk.rectTransform.sizeDelta = new Vector2(miniDeskW, miniDeskH);
                    if (MinigameClassroomKit.DeskRowSprite != null) desk.preserveAspect = true;

                    if ((r + c) % 2 == 0 && seatedStudentSps[(r + c) % 4] != null)
                    {
                        var stu = UiFactory.CreatePanel($"PhotoSeated_{r}_{c}", dRow, Color.white, seatedStudentSps[(r + c) % 4], false);
                        stu.preserveAspect = true;
                        stu.rectTransform.anchorMin = stu.rectTransform.anchorMax = new Vector2(0f, 0f);
                        stu.rectTransform.pivot = new Vector2(0.5f, 0f);
                        stu.rectTransform.anchoredPosition = new Vector2(miniCols[c], -1f);
                        stu.rectTransform.sizeDelta = new Vector2(29f, 34f);
                    }
                }
                photoDeskRows[r] = dRow.gameObject;
            }

            // Target Lecturer Avatar inside snapshot
            photoTeacherAvatar = UiLayeredCharacterAvatar.Create(snapBg.transform, "PhotoTeacher", new Vector2(54f, 64f));
            photoTeacherRt = photoTeacherAvatar.GetComponent<RectTransform>();
            photoTeacherRt.anchorMin = photoTeacherRt.anchorMax = new Vector2(0.5f, 0.5f);
            photoTeacherRt.pivot = new Vector2(0.5f, 0f);
            photoTeacherRt.anchoredPosition = new Vector2(-88f, 14f);

            // Bottom Close Phone CTA
            var btnClosePhoto = UiFactory.CreateCozyButton("BtnClosePhoto", scrRt,
                "Đóng ảnh [F]", uiBodyBold, greenBtnSp, Color.white, out _, 14f, 1.3f, true);
            var cRt = btnClosePhoto.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.14f, 0.03f);
            cRt.anchorMax = new Vector2(0.86f, 0.115f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;
            btnClosePhoto.onClick.AddListener(() => TogglePhoto(false));
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            GenerateRoundRooms();
            SetupHallwayPeople();

            inspectedRoomIndex = -1;
            nearestDoorIndex = -1;
            attemptsLeft = MaxAttempts;
            bumpCount = 0;
            remainingTime = MaxTimeSeconds;
            isPhotoOpen = false;
            playing = false;
            waitingResult = false;
            hallwayPlayerPos = new Vector2(0f, -20f);

            photoOverlayRoot.SetActive(false);
            roomRoot.SetActive(false);
            hallwayRoot.SetActive(true);
            if (doorBubbleGo != null) doorBubbleGo.SetActive(false);
            RefreshCornerHud();
            BindPhotoCard();
            ApplyTeacherAppearance(roomTeacherAvatar, rooms[0]);
            ApplyRoomSeats(0);
            roomPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);

            shell.ShowIntro(
                "TÌM PHÒNG HỌC TÒA B",
                "• Mở <b>Ảnh [F]</b> xem phòng học nhóm lớp vừa gửi\n" +
                "• Đi dọc sảnh B201–B206 tìm đúng phòng khớp ảnh\n" +
                "• Nhấn <b>[E]</b> chọn phòng trước khi hết giờ",
                BeginPlay);
        }

        void GenerateRoundRooms()
        {
            int[] comboIndices = { 0, 1, 2, 3, 4, 5 };
            for (int i = comboIndices.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (comboIndices[i], comboIndices[j]) = (comboIndices[j], comboIndices[i]);
            }

            int[] deskCounts = { 2, 3, 4, 2, 3, 4 };
            for (int i = deskCounts.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (deskCounts[i], deskCounts[j]) = (deskCounts[j], deskCounts[i]);
            }

            correctRoomIndex = Random.Range(0, 6);

            for (int i = 0; i < 6; i++)
            {
                int combo = comboIndices[i];
                bool isFemale = (i % 3 == 1);
                rooms[i] = new RoomConfig
                {
                    roomCode = RoomCodes[i],
                    boardTopic = BoardTopics[(i + combo) % BoardTopics.Length],
                    shirtVariant = combo / 2,
                    teacherOnRight = (combo % 2) == 1,
                    deskRows = deskCounts[i],
                    teacherGender = isFemale ? GenderId.Female : GenderId.Male,
                    teacherHairId = isFemale ? GameIds.HAIR_FEMALE_BOB : (i % 2 == 0 ? GameIds.HAIR_MALE_SOFT : GameIds.HAIR_MALE_BUZZ),
                    teacherEyeId = (i % 2 == 0) ? GameIds.EYE_GLASSES : GameIds.EYE_ROUND,
                    teacherSkinId = (i % 2 == 0) ? GameIds.SKIN_LIGHT : GameIds.SKIN_TAN
                };
                visitedRooms[i] = false;
                MinigameHallwayKit.SetBadge(doorUis[i], "", BadgeVisitedColor, visible: false);
                if (doorUis[i].image != null)
                    doorUis[i].image.color = Color.white;
                if (doorUis[i].highlight != null)
                    doorUis[i].highlight.gameObject.SetActive(false);
                if (doorMatImages[i] != null)
                    doorMatImages[i].color = new Color(0.46f, 0.34f, 0.24f, 0.36f);
            }

            var target = rooms[correctRoomIndex];
            targetClueText = $"{GetShirtLabel(target.shirtVariant)} · {(target.teacherOnRight ? "phải bảng" : "trái bảng")} · {target.deskRows} dãy";
        }

        void SetupHallwayPeople()
        {
            hallwayPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            hallwayPlayerAvatar?.SetFacing(0, false, 0);
            if (hallwayPlayerAvatar != null)
                hallwayPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = hallwayPlayerPos;

            hallwayNpcA?.ApplyProfile(new PlayerProfile
            {
                playerName = "SV A",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_FIT_CNTT
            }, appearanceCatalog);
            hallwayNpcA?.SetFacing(2, false, 0);

            hallwayNpcB?.ApplyProfile(new PlayerProfile
            {
                playerName = "SV B",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_LONG,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_BIO_POLO
            }, appearanceCatalog);
            hallwayNpcB?.SetFacing(2, true, 0);
        }

        void BindPhotoCard()
        {
            var target = rooms[correctRoomIndex];
            ApplyTeacherAppearance(photoTeacherAvatar, target);
            photoTeacherAvatar?.SetFacing(0, false, 0);

            if (photoTeacherRt != null)
                photoTeacherRt.anchoredPosition = new Vector2(target.teacherOnRight ? 88f : -88f, 14f);

            if (photoBoardMiniText != null)
                photoBoardMiniText.text = target.boardTopic;

            for (int r = 0; r < 4; r++)
            {
                if (photoDeskRows[r] != null)
                    photoDeskRows[r].SetActive(r < target.deskRows);
            }
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
            TogglePhoto(true);
        }

        public void TogglePhoto(bool open)
        {
            isPhotoOpen = open;
            if (photoOverlayRoot != null) photoOverlayRoot.SetActive(open);
            if (photoButtonLabel != null)
                photoButtonLabel.text = open ? "Đóng [F]" : "Ảnh [F]";
        }

        void OnDoorClicked(int roomIndex)
        {
            if (!playing || waitingResult || isPhotoOpen) return;
            hallwayPlayerPos = new Vector2(doorMatPositions[roomIndex].x, doorMatPositions[roomIndex].y - 16f);
            EnterRoom(roomIndex);
        }

        public void InspectRoomForTesting(int roomIndex)
        {
            if (roomIndex < 0 || roomIndex >= 6) return;
            if (isPhotoOpen) TogglePhoto(false);
            EnterRoom(roomIndex);
        }

        /// <summary>Hàm phục vụ chụp ảnh minh họa hành lang Tòa B kèm bubble cửa B203.</summary>
        public void PrepareHallwayShowcaseForTesting()
        {
            if (!IsRunning) return;
            if (shell != null && shell.IsIntroVisible) BeginPlay();
            if (isPhotoOpen) TogglePhoto(false);
            ExitRoomToHallway();

            hallwayPlayerPos = new Vector2(doorMatPositions[2].x, doorMatPositions[2].y - 14f);
            hallwayPlayerAvatar?.SetFacing(1, false, 0);
            if (hallwayPlayerAvatar != null)
                hallwayPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = hallwayPlayerPos;

            hallwayNpcA?.SetFacing(2, false, 0);
            if (hallwayNpcA != null)
                hallwayNpcA.GetComponent<RectTransform>().anchoredPosition = new Vector2(-210f, -26f);

            hallwayNpcB?.SetFacing(2, true, 0);
            if (hallwayNpcB != null)
                hallwayNpcB.GetComponent<RectTransform>().anchoredPosition = new Vector2(240f, 18f);

            nearestDoorIndex = 2;
            for (int i = 0; i < 6; i++)
            {
                bool isNearest = i == 2;
                if (doorMatImages[i] != null)
                    doorMatImages[i].color = isNearest ? new Color(0.95f, 0.78f, 0.22f, 0.92f) : new Color(0.46f, 0.34f, 0.24f, 0.36f);
                if (doorUis[i].highlight != null)
                    doorUis[i].highlight.gameObject.SetActive(isNearest);
            }

            if (doorBubbleGo != null && doorBubbleRt != null && doorBubbleTxt != null)
            {
                doorBubbleGo.SetActive(true);
                doorBubbleRt.anchoredPosition = doorAnchors[2] + new Vector2(0f, 150f);
                doorBubbleTxt.text = $"[E] Vào {RoomCodes[2]}";
            }

            MinigameHallwayKit.UpdateMinimapDot(
                hallwayMinimapPlayerDot, hallwayPlayerPos,
                -HallwayHalfWidth, HallwayHalfWidth, HallwayMinY, HallwayMaxY,
                2, hallwayMinimapDoorDots);
        }

        /// <summary>Hàm phục vụ chụp ảnh minh họa phòng học kèm hội thoại bạn cùng lớp.</summary>
        public void PrepareClassroomShowcaseForTesting(int roomIndex = -1)
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            if (isPhotoOpen) TogglePhoto(false);
            int targetIdx = roomIndex >= 0 && roomIndex < 6 ? roomIndex : correctRoomIndex;
            EnterRoom(targetIdx);
            roomPlayerPos = new Vector2(0f, -72f);
            roomPlayerAvatar?.SetFacing(2, true, 0);
            if (roomPlayerAvatar != null)
                roomPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = roomPlayerPos;
            if (roomSeats.Count > 1)
                SpeakWithRoomSeat(roomSeats[1]);
        }

        void EnterRoom(int roomIndex)
        {
            inspectedRoomIndex = roomIndex;
            visitedRooms[roomIndex] = true;

            MinigameHallwayKit.SetBadge(doorUis[roomIndex], "Đã xem", BadgeVisitedColor, visible: true);
            if (doorUis[roomIndex].image != null)
                doorUis[roomIndex].image.color = Color.white;
            if (doorMatImages[roomIndex] != null)
                doorMatImages[roomIndex].color = new Color(0.24f, 0.52f, 0.30f, 0.72f);

            var cfg = rooms[roomIndex];
            if (roomTitleText != null) roomTitleText.text = cfg.roomCode;
            if (roomBoardText != null) roomBoardText.text = cfg.boardTopic;

            ApplyTeacherAppearance(roomTeacherAvatar, cfg);
            roomTeacherAvatar?.SetFacing(0, false, 0);
            if (roomTeacherRt != null)
                roomTeacherRt.anchoredPosition = new Vector2(cfg.teacherOnRight ? 310f : -310f, 20f);

            MinigameClassroomKit.LayoutDeskRows(roomSeatRows, cfg.deskRows, RoomDeskTopLimit, RoomDeskHeight, RoomDeskGap);
            ApplyRoomSeats(roomIndex);

            roomPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            roomPlayerAvatar?.SetFacing(1, false, 0);
            roomPlayerAvatar?.SetSeated(false);
            roomPlayerPos = new Vector2(-420f, -150f);
            if (roomPlayerAvatar != null)
                roomPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = roomPlayerPos;

            roomNearestSeat = null;
            hallwayRoot.SetActive(false);
            roomRoot.SetActive(true);
            RefreshCornerHud();
        }

        public void ExitRoomToHallway()
        {
            if (!playing && !waitingResult) return;
            inspectedRoomIndex = -1;
            roomNearestSeat = null;
            HideAllRoomSpeechTags();
            roomRoot.SetActive(false);
            hallwayRoot.SetActive(true);
            RefreshCornerHud();
        }

        public void ConfirmCurrentRoom()
        {
            if (!playing || waitingResult || inspectedRoomIndex < 0) return;

            if (inspectedRoomIndex == correctRoomIndex)
            {
                FinishResult(true);
                return;
            }

            bumpCount++;
            attemptsLeft--;
            shell.TriggerShake(5f, 0.16f);

            MinigameHallwayKit.SetBadge(doorUis[inspectedRoomIndex], "Sai phòng", BadgeWrongColor, visible: true);
            if (doorMatImages[inspectedRoomIndex] != null)
                doorMatImages[inspectedRoomIndex].color = new Color(0.62f, 0.22f, 0.18f, 0.78f);

            if (attemptsLeft <= 0)
            {
                FinishResult(false);
                return;
            }

            roomPlayerAvatar?.ShowSpeechTag($"Sai rồi! Còn {attemptsLeft} lượt", uiBodyBold, new Color(0.75f, 0.18f, 0.16f, 1f), 2.0f);
            RefreshCornerHud();
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            if (!playing || waitingResult) return;

            remainingTime -= Time.deltaTime;
            RefreshCornerHud();

            if (remainingTime <= 0f)
            {
                FinishResult(false);
                return;
            }

            if (Input.GetKeyDown(KeyCode.F))
            {
                TogglePhoto(!isPhotoOpen);
                return;
            }

            if (isPhotoOpen)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    TogglePhoto(false);
                return;
            }

            if (inspectedRoomIndex < 0)
                UpdateHallway(Time.deltaTime);
            else
            {
                if (roomSpeechHideTimer > 0f)
                {
                    roomSpeechHideTimer -= Time.deltaTime;
                    if (roomSpeechHideTimer <= 0f && roomSpeechBubbleGo != null)
                        roomSpeechBubbleGo.SetActive(false);
                }
                UpdateInsideRoom(Time.deltaTime);
            }
        }

        void UpdateHallway(float dt)
        {
            npcTimer += dt;
            if (hallwayNpcA != null)
            {
                float xA = Mathf.Sin(npcTimer * 0.85f) * 140f - 180f;
                bool right = Mathf.Cos(npcTimer * 0.85f) >= 0f;
                hallwayNpcA.SetFacing(2, !right);
                hallwayNpcA.TickWalk(dt, 6f);
                hallwayNpcA.GetComponent<RectTransform>().anchoredPosition = new Vector2(xA, -28f);
            }
            if (hallwayNpcB != null)
            {
                float xB = Mathf.Cos(npcTimer * 0.72f) * 140f + 180f;
                bool right = -Mathf.Sin(npcTimer * 0.72f) >= 0f;
                hallwayNpcB.SetFacing(2, !right);
                hallwayNpcB.TickWalk(dt, 6f);
                hallwayNpcB.GetComponent<RectTransform>().anchoredPosition = new Vector2(xB, 18f);
            }

            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                hallwayPlayerPos += move * PlayerMoveSpeed * dt;
                hallwayPlayerPos.x = Mathf.Clamp(hallwayPlayerPos.x, -HallwayHalfWidth, HallwayHalfWidth);
                hallwayPlayerPos.y = Mathf.Clamp(hallwayPlayerPos.y, HallwayMinY, HallwayMaxY);

                if (Mathf.Abs(move.x) >= Mathf.Abs(move.y))
                    hallwayPlayerAvatar?.SetFacing(2, move.x < 0f);
                else
                    hallwayPlayerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false);

                hallwayPlayerAvatar?.TickWalk(dt, 9f);
            }
            else
            {
                hallwayPlayerAvatar?.ResetIdle();
            }

            if (hallwayPlayerAvatar != null)
                hallwayPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = hallwayPlayerPos;

            int bestDoor = -1;
            float bestDist = DoorInteractRadius;
            for (int i = 0; i < 6; i++)
            {
                float d = Vector2.Distance(hallwayPlayerPos, doorMatPositions[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestDoor = i;
                }
            }

            nearestDoorIndex = bestDoor;
            for (int i = 0; i < 6; i++)
            {
                bool isNearest = i == nearestDoorIndex;
                if (doorMatImages[i] != null)
                {
                    bool visited = visitedRooms[i];
                    doorMatImages[i].color = isNearest
                        ? new Color(0.95f, 0.78f, 0.22f, 0.92f)
                        : (visited ? new Color(0.24f, 0.52f, 0.30f, 0.62f) : new Color(0.46f, 0.34f, 0.24f, 0.36f));
                }
                if (doorUis[i].highlight != null)
                    doorUis[i].highlight.gameObject.SetActive(isNearest);
            }

            if (doorBubbleGo != null)
            {
                bool show = nearestDoorIndex >= 0;
                doorBubbleGo.SetActive(show);
                if (show && doorBubbleRt != null && doorBubbleTxt != null)
                {
                    doorBubbleRt.anchoredPosition = doorAnchors[nearestDoorIndex] + new Vector2(0f, 150f);
                    doorBubbleTxt.text = $"[E] Vào {RoomCodes[nearestDoorIndex]}";
                }
            }

            MinigameHallwayKit.UpdateMinimapDot(
                hallwayMinimapPlayerDot,
                hallwayPlayerPos,
                -HallwayHalfWidth,
                HallwayHalfWidth,
                HallwayMinY,
                HallwayMaxY,
                nearestDoorIndex,
                hallwayMinimapDoorDots);

            if (nearestDoorIndex >= 0 && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                EnterRoom(nearestDoorIndex);
        }

        void UpdateInsideRoom(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Backspace))
            {
                ExitRoomToHallway();
                return;
            }
            if (Input.GetKeyDown(KeyCode.E))
            {
                ConfirmCurrentRoom();
                return;
            }

            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                roomPlayerPos += move * (PlayerMoveSpeed * 0.9f) * dt;
                roomPlayerPos.x = Mathf.Clamp(roomPlayerPos.x, -480f, 480f);
                roomPlayerPos.y = Mathf.Clamp(roomPlayerPos.y, -260f, 20f);

                if (Mathf.Abs(move.x) >= Mathf.Abs(move.y))
                    roomPlayerAvatar?.SetFacing(2, move.x < 0f);
                else
                    roomPlayerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false);
                roomPlayerAvatar?.TickWalk(dt, 8f);
            }
            else
            {
                roomPlayerAvatar?.ResetIdle();
            }

            if (roomPlayerAvatar != null)
                roomPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = roomPlayerPos;

            if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.R))
            {
                if (roomNearestSeat != null)
                    SpeakWithRoomSeat(roomNearestSeat);
            }

            roomNearestSeat = MinigameClassroomKit.FindNearestSeat(
                roomSeats, roomPlayerPos, RoomRootHeight, RoomTalkRadius);
        }

        void OnRoomSeatClicked(MinigameClassroomKit.ClassroomSeat seat)
        {
            if (!playing || waitingResult || isPhotoOpen || inspectedRoomIndex < 0 || seat == null) return;
            SpeakWithRoomSeat(seat);
        }

        void SpeakWithRoomSeat(MinigameClassroomKit.ClassroomSeat seat)
        {
            if (seat == null || seat.chatLines == null || seat.chatLines.Length == 0) return;
            string line = seat.chatLines[seat.chatCursor % seat.chatLines.Length];
            seat.chatCursor++;
            if (roomSpeechBubbleGo != null && roomSpeechBubbleRt != null && roomSpeechBubbleTxt != null)
            {
                Vector2 seatCenter = MinigameClassroomKit.GetSeatLocalCenter(seat, RoomRootHeight);
                roomSpeechBubbleRt.anchoredPosition = seatCenter + new Vector2(0f, 62f);
                roomSpeechBubbleTxt.text = line;
                roomSpeechBubbleGo.SetActive(true);
                roomSpeechHideTimer = 2.8f;
                MinigameAudioController.EnsureInstance()?.PlayNpcChatter();
            }
        }

        void ApplyRoomSeats(int seed)
        {
            for (int i = 0; i < roomSeats.Count; i++)
            {
                var seat = roomSeats[i];
                if (seat == null) continue;
                int vIdx = ((seed + i) % 4 + 4) % 4;
                if (i < roomSeatedImages.Count && roomSeatedImages[i] != null && seatedStudentSps[vIdx] != null)
                {
                    roomSeatedImages[i].sprite = seatedStudentSps[vIdx];
                    roomSeatedImages[i].enabled = true;
                }
            }
        }

        void HideAllRoomSpeechTags()
        {
            for (int i = 0; i < roomSeats.Count; i++)
                roomSeats[i]?.student?.HideSpeechTag();
            roomPlayerAvatar?.HideSpeechTag();
            roomSpeechHideTimer = 0f;
            if (roomSpeechBubbleGo != null) roomSpeechBubbleGo.SetActive(false);
        }

        void RefreshCornerHud()
        {
            if (statusPillText == null) return;
            float t = Mathf.Max(0f, remainingTime);
            statusPillText.text = $"{t:0.0}s · {attemptsLeft}/{MaxAttempts} lượt";
            statusPillText.color = t <= 12f
                ? new Color(1f, 0.44f, 0.36f, 1f)
                : UiTheme.BannerGold;
        }

        public void DismissIntroForTesting()
        {
            if (IsRunning && shell != null && shell.IsIntroVisible)
                BeginPlay();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            if (isPhotoOpen) TogglePhoto(false);
            EnterRoom(correctRoomIndex);
            ConfirmCurrentRoom();
            shell?.ConfirmResultForTesting();
        }

        void FinishResult(bool won)
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;
            var target = rooms[correctRoomIndex];

            if (won)
            {
                var result = MinigameResult.Success(q.questId, $"Tìm đúng phòng {target.roomCode} từ ảnh mẫu!");
                shell.ShowResult("ĐÚNG PHÒNG!", new Color(0.18f, 0.56f, 0.30f, 1f),
                    $"VÀO ĐÚNG PHÒNG {target.roomCode}!",
                    $"Bạn đã đối chiếu chuẩn xác ảnh mẫu ({GetShirtLabel(target.shirtVariant)}, {(target.teacherOnRight ? "đứng bên phải bảng" : "đứng bên trái bảng")}, {target.deskRows} dãy bàn).\nThưởng: <b>+{q.rewardCoins} Xu</b>!",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, "Chưa kịp vào đúng phòng học trước giờ điểm danh.");
                shell.ShowResult("TRỄ GIỜ!", new Color(0.58f, 0.24f, 0.20f, 1f),
                    "CHƯA TÌM ĐÚNG PHÒNG HỌC!",
                    $"Phòng đúng là <b>{target.roomCode}</b> ({GetShirtLabel(target.shirtVariant)}, {target.deskRows} dãy bàn).\nLần sau nhớ mở lại Ảnh mẫu [F] đối chiếu kỹ từng phòng nhé!",
                    () => CompleteMinigame(result));
            }
        }

        void ApplyTeacherAppearance(UiLayeredCharacterAvatar avatar, RoomConfig cfg)
        {
            if (avatar == null) return;
            string outfitId = cfg.shirtVariant == 0
                ? GameIds.OUTFIT_KHTN
                : (cfg.shirtVariant == 1 ? GameIds.OUTFIT_KHTN_WHITE : GameIds.OUTFIT_RED_POLO);
            avatar.ApplyProfile(new PlayerProfile
            {
                playerName = "Giảng viên",
                gender = cfg.teacherGender,
                hairId = cfg.teacherHairId,
                eyeId = cfg.teacherEyeId,
                skinId = cfg.teacherSkinId,
                outfitId = outfitId
            }, appearanceCatalog);
        }

        static string GetShirtLabel(int shirtVariant)
        {
            if (shirtVariant == 0) return "Áo KHTN xanh dương";
            if (shirtVariant == 1) return "Áo trắng";
            return "Áo polo đỏ";
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            isPhotoOpen = false;
            inspectedRoomIndex = -1;
            roomNearestSeat = null;
            if (doorBubbleGo != null) doorBubbleGo.SetActive(false);
            HideAllRoomSpeechTags();
            if (shell != null) shell.HideAll();
        }
    }
}
