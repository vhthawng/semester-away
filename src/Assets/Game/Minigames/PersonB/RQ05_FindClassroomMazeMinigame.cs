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
    /// RQ-05: Tìm phòng học (Tòa B · B201-B206).
    /// Flow:
    /// 1) Mở ảnh mẫu phòng học [F] để ghi nhớ 3 đặc điểm bố trí (áo giảng viên, đứng trái/phải bảng, số dãy bàn).
    /// 2) Đóng ảnh và đi dọc hành lang Tòa B (WASD / Mũi tên) tới 6 cánh cửa B201..B206.
    /// 3) Bấm [E] hoặc click cửa để bước vào từng phòng xem bố trí thực tế với giảng viên &amp; sinh viên.
    /// 4) Bấm [Q] quay ra sảnh kiểm tra phòng khác, hoặc [E] chốt chọn khi tìm đúng phòng khớp ảnh mẫu.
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

        const float MaxTimeSeconds = 55f;
        const int MaxAttempts = 3;
        const float PlayerMoveSpeed = 245f;
        const float DoorInteractRadius = 92f;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiDisplayBold;
        TMP_FontAsset uiBodyFont;
        TMP_FontAsset uiBodyBold;

        // Always-visible top HUD inside stage
        TextMeshProUGUI timerText;
        TextMeshProUGUI locationStatusText;
        TextMeshProUGUI photoButtonLabel;
        Button photoToggleButton;

        // View 1: Walkable Hallway (6 doors along the Tòa B corridor wall)
        GameObject hallwayRoot;
        UiLayeredCharacterAvatar hallwayPlayerAvatar;
        UiLayeredCharacterAvatar hallwayNpcA;
        UiLayeredCharacterAvatar hallwayNpcB;
        TextMeshProUGUI hallwayHintText;
        readonly Vector2[] doorAnchors = new Vector2[6];
        readonly Vector2[] doorMatPositions = new Vector2[6];
        readonly MinigameHallwayKit.DoorUi[] doorUis = new MinigameHallwayKit.DoorUi[6];
        readonly Image[] doorMatImages = new Image[6];
        RectTransform hallwayMinimapPlayerDot;
        Image[] hallwayMinimapDoorDots;
        readonly bool[] visitedRooms = new bool[6];
        Vector2 hallwayPlayerPos;
        float npcTimer;
        const float HallwayHalfWidth = 360f;
        const float HallwayMinY = -78f;
        const float HallwayMaxY = 58f;
        static readonly Color BadgeUnseenColor = new Color(0.10f, 0.13f, 0.20f, 0.88f);
        static readonly Color BadgeVisitedColor = new Color(0.12f, 0.38f, 0.22f, 0.92f);
        static readonly Color BadgeWrongColor = new Color(0.52f, 0.18f, 0.16f, 0.94f);

        // View 2: Walk-in Classroom Interior
        GameObject roomRoot;
        MinigameClassroomKit.Backdrop roomBackdrop;
        TextMeshProUGUI roomTitleText;
        TextMeshProUGUI roomBoardText;
        TextMeshProUGUI roomFeedbackText;
        RectTransform roomTeacherRt;
        UiLayeredCharacterAvatar roomTeacherAvatar;
        UiLayeredCharacterAvatar roomStudentA;
        UiLayeredCharacterAvatar roomStudentB;
        UiLayeredCharacterAvatar roomPlayerAvatar;
        readonly List<MinigameClassroomKit.ClassroomSeat> roomSeats = new List<MinigameClassroomKit.ClassroomSeat>();
        readonly List<RectTransform> roomSeatRows = new List<RectTransform>();
        MinigameClassroomKit.ClassroomSeat roomNearestSeat;
        bool roomFeedbackLocked;
        bool roomFeedbackTransient;
        float roomFeedbackUntil;
        Vector2 roomPlayerPos;
        const float RoomRootHeight = 428f;
        const float RoomTalkRadius = 112f;
        const float RoomDeskWidth = 62f;
        const float RoomDeskHeight = 37f;
        const float RoomDeskGap = 2f;
        const float RoomDeskTopLimit = 236f;
        static readonly float[] RoomDeskColumnXs = { -166f, -86f, 86f, 166f };
        static readonly string[] RoomSeatNames =
        {
            "An", "Bình", "Chi", "Dũng",
            "Giang", "Hà", "Khang", "Lan",
            "Minh", "Ngân", "Phúc", "Quyên"
        };
        const string DefaultRoomFeedbackText =
            "Quan sát áo giảng viên, vị trí trái/phải bảng và số dãy bàn rồi đối chiếu Ảnh mẫu [F]! · Lại gần bạn học bấm [T]/Click để trò chuyện.";

        // View 3: Reference Photo Overlay (toggleable with [F])
        GameObject photoOverlayRoot;
        RectTransform photoTeacherRt;
        UiLayeredCharacterAvatar photoTeacherAvatar;
        UiLayeredCharacterAvatar photoStudentA;
        UiLayeredCharacterAvatar photoStudentB;
        readonly GameObject[] photoDeskRows = new GameObject[4];
        TextMeshProUGUI photoBoardMiniText;
        TextMeshProUGUI photoClueBulletsText;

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

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ05_ClassroomFinder",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.16f, 0.20f, 0.26f, 1f);
            shell.SetHeader(
                "Q5 · TÌM ĐÚNG PHÒNG HỌC TÒA B",
                "Mở ảnh mẫu [F] để nhớ bố trí -> đi sảnh Tòa B [WASD] vào xem từng phòng [E / Click] -> chọn đúng phòng [E]!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            BuildTopHudBar(stage, woodBtnSp, roundedSp);
            BuildHallwayView(stage, sectionBoxSp, woodBtnSp, roundedSp);
            BuildRoomInteriorView(stage, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp);
            BuildReferencePhotoOverlay(stage, sectionBoxSp, greenBtnSp, roundedSp);

            photoOverlayRoot.SetActive(false);
            roomRoot.SetActive(false);
            hallwayRoot.SetActive(true);
        }

        void BuildTopHudBar(RectTransform stage, Sprite woodBtnSp, Sprite roundedSp)
        {
            var topBar = UiFactory.CreatePanel("TopHudBar", stage, new Color(0.10f, 0.12f, 0.17f, 0.92f), roundedSp, false);
            topBar.rectTransform.anchorMin = new Vector2(0.02f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            topBar.rectTransform.sizeDelta = new Vector2(0f, 40f);

            var timerPill = UiFactory.CreatePanel("TimerPill", topBar.transform, new Color(0.18f, 0.22f, 0.30f, 1f), roundedSp, false);
            timerPill.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            timerPill.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            timerPill.rectTransform.pivot = new Vector2(0f, 0.5f);
            timerPill.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            timerPill.rectTransform.sizeDelta = new Vector2(138f, 30f);
            timerText = UiFactory.CreateText("TimerText", timerPill.transform, "Còn 55.0s", uiBodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(timerText.rectTransform, 6f, 2f, 6f, 2f);

            locationStatusText = UiFactory.CreateText("LocationStatus", topBar.transform,
                "Sảnh Tầng 2 Tòa B (B201 - B206) · Lượt: 3/3", uiBodyBold, 14.5f, Color.white, TextAlignmentOptions.Center);
            locationStatusText.rectTransform.anchorMin = new Vector2(0f, 0f);
            locationStatusText.rectTransform.anchorMax = new Vector2(1f, 1f);
            locationStatusText.rectTransform.offsetMin = new Vector2(156f, 2f);
            locationStatusText.rectTransform.offsetMax = new Vector2(-190f, -2f);

            photoToggleButton = UiFactory.CreateCozyButton("BtnTogglePhoto", topBar.transform,
                "Ảnh mẫu [F]", uiBodyBold, woodBtnSp, UiTheme.InkOnWood, out photoButtonLabel, 13.5f, 1.4f, true);
            var pRt = photoToggleButton.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(1f, 0.5f);
            pRt.anchorMax = new Vector2(1f, 0.5f);
            pRt.pivot = new Vector2(1f, 0.5f);
            pRt.anchoredPosition = new Vector2(-10f, 0f);
            pRt.sizeDelta = new Vector2(170f, 32f);
            photoToggleButton.onClick.AddListener(() => TogglePhoto(!isPhotoOpen));
        }

        void BuildHallwayView(RectTransform stage, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite roundedSp)
        {
            var corridor = MinigameHallwayKit.BuildCorridor(stage, "HallwayView", roundedSp, uiBodyBold, "TẦNG 2 · TÒA B");
            var rootRt = corridor.root;
            rootRt.anchorMin = new Vector2(0.02f, 0.03f);
            rootRt.anchorMax = new Vector2(0.98f, 0.895f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            hallwayRoot = corridor.root.gameObject;

            // 6 wooden classroom doors spaced along the north corridor wall (B201-B206)
            const float doorWidth = 62f;
            const float doorHeight = 108f;
            const float doorBottomY = 33f;
            const float matY = 70f;
            const float doorSpacing = 128f;
            for (int i = 0; i < 6; i++)
            {
                int roomIdx = i;
                float x = (i - 2.5f) * doorSpacing;
                doorAnchors[i] = new Vector2(x, doorBottomY);
                doorMatPositions[i] = new Vector2(x, matY);

                // Subtle threshold mat on the tiled floor
                var mat = UiFactory.CreatePanel($"DoorMat_{i}", corridor.walkArea, new Color(0.46f, 0.34f, 0.24f, 0.36f), roundedSp, false);
                mat.rectTransform.anchorMin = mat.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                mat.rectTransform.anchoredPosition = doorMatPositions[i];
                mat.rectTransform.sizeDelta = new Vector2(70f, 14f);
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
                    "Chưa xem");
            }

            // Top-down classmates + player avatar on the tiled floor
            hallwayNpcA = UiLayeredCharacterAvatar.Create(corridor.walkArea, "HallwayStudentA", new Vector2(64f, 74f));
            hallwayNpcB = UiLayeredCharacterAvatar.Create(corridor.walkArea, "HallwayStudentB", new Vector2(64f, 74f));
            hallwayPlayerAvatar = UiLayeredCharacterAvatar.Create(corridor.walkArea, "HallwayPlayer", new Vector2(74f, 82f));

            // Compact floor minimap HUD at bottom-right (above balcony railing)
            MinigameHallwayKit.BuildMinimap(
                corridor.root,
                new Vector2(1f, 0f),
                new Vector2(-12f, 58f),
                new Vector2(176f, 84f),
                "Tòa B · Tầng 2",
                6,
                uiBodyBold,
                roundedSp,
                out hallwayMinimapPlayerDot,
                out hallwayMinimapDoorDots);

            // Compact hallway hint pill above the railing, clear of the minimap
            var hintBar = UiFactory.CreatePanel("HallwayHintBar", corridor.root, new Color(0.14f, 0.10f, 0.07f, 0.84f), roundedSp, false);
            hintBar.rectTransform.anchorMin = new Vector2(0.15f, 0.124f);
            hintBar.rectTransform.anchorMax = new Vector2(0.70f, 0.205f);
            hintBar.rectTransform.offsetMin = Vector2.zero;
            hintBar.rectTransform.offsetMax = Vector2.zero;

            hallwayHintText = UiFactory.CreateText("HallwayHint", hintBar.transform,
                "Đi dọc hành lang [WASD / Mũi tên] tới cửa [E] hoặc Click để vào xem phòng · [F] Ảnh mẫu",
                uiBodyBold, 12.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(hallwayHintText.rectTransform, 10f, 2f, 10f, 2f);
        }

        void BuildRoomInteriorView(RectTransform stage, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            var rootImg = UiFactory.CreatePanel("RoomInteriorView", stage, new Color(0.91f, 0.87f, 0.78f, 1f), sectionBoxSp, false, 1.3f);
            rootImg.rectTransform.anchorMin = new Vector2(0.02f, 0.03f);
            rootImg.rectTransform.anchorMax = new Vector2(0.98f, 0.895f);
            rootImg.rectTransform.offsetMin = Vector2.zero;
            rootImg.rectTransform.offsetMax = Vector2.zero;
            roomRoot = rootImg.gameObject;

            // Shared illustrated KHTN classroom backdrop (tiled wall/floor, windows, chalkboard, podium)
            roomBackdrop = MinigameClassroomKit.BuildBackdrop(rootImg.transform, "ClassroomBackdrop", roundedSp);

            // Classroom room plaque on the wall top-left
            var roomTag = UiFactory.CreatePanel("RoomPlaque", roomBackdrop.overlayLayer,
                new Color(0.11f, 0.23f, 0.41f, 0.96f), roundedSp, false);
            roomTag.rectTransform.anchorMin = new Vector2(0.025f, 0.905f);
            roomTag.rectTransform.anchorMax = new Vector2(0.215f, 0.972f);
            roomTag.rectTransform.offsetMin = Vector2.zero;
            roomTag.rectTransform.offsetMax = Vector2.zero;
            roomTitleText = UiFactory.CreateText("RoomTitle", roomTag.transform, "PHÒNG B201",
                uiDisplayBold, 14.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(roomTitleText.rectTransform, 4f, 2f, 4f, 2f);

            // Chalkboard topic written inside the framed board
            roomBoardText = UiFactory.CreateText("BoardText", roomBackdrop.boardSurface, "",
                uiBodyBold, 11.5f, new Color(0.95f, 0.98f, 0.92f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(roomBoardText.rectTransform);

            // Teacher avatar standing beside the chalkboard (left or right is one of the room clues)
            roomTeacherAvatar = UiLayeredCharacterAvatar.Create(roomBackdrop.teacherLayer, "RoomTeacher", new Vector2(92f, 106f));
            roomTeacherRt = roomTeacherAvatar.GetComponent<RectTransform>();
            roomTeacherRt.anchorMin = roomTeacherRt.anchorMax = new Vector2(0.5f, 0.5f);
            roomTeacherRt.pivot = new Vector2(0.5f, 0f);
            roomTeacherRt.anchoredPosition = new Vector2(-262f, 10f);

            // Up to 4 rows x 4 columns of wooden-steel desks with seated classmates tucked behind them
            roomSeatRows.Clear();
            roomSeats.Clear();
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
                        new Vector2(66f, 78f),
                        12f);
                    seat.displayName = RoomSeatNames[Mathf.Clamp(seatIndex, 0, RoomSeatNames.Length - 1)];
                    seat.chatLines = BuildRoomChatLines(seatIndex);
                    roomSeats.Add(seat);
                    var capturedSeat = seat;
                    MinigameClassroomKit.AddSeatClickTarget(seat, () => OnRoomSeatClicked(capturedSeat));
                }
            }
            MinigameClassroomKit.LayoutDeskRows(roomSeatRows, 3, RoomDeskTopLimit, RoomDeskHeight, RoomDeskGap);

            // Two featured seated classmates in the always-visible front row
            if (roomSeats.Count > 2)
            {
                roomStudentA = roomSeats[1].student;
                roomStudentB = roomSeats[2].student;
            }

            // Player avatar inspecting the room (walks the aisles)
            roomPlayerAvatar = UiLayeredCharacterAvatar.Create(roomBackdrop.playerLayer, "RoomPlayer", new Vector2(80f, 90f));
            var playerRt = roomPlayerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.pivot = new Vector2(0.5f, 0f);
            roomPlayerPos = new Vector2(-320f, -100f);
            playerRt.anchoredPosition = roomPlayerPos;

            // Feedback message above bottom buttons
            roomFeedbackText = UiFactory.CreateText("RoomFeedback", roomBackdrop.overlayLayer,
                DefaultRoomFeedbackText, uiBodyBold, 12.2f, UiTheme.WoodBrown, TextAlignmentOptions.Center);
            roomFeedbackText.rectTransform.anchorMin = new Vector2(0.03f, 0.115f);
            roomFeedbackText.rectTransform.anchorMax = new Vector2(0.97f, 0.188f);
            roomFeedbackText.rectTransform.offsetMin = Vector2.zero;
            roomFeedbackText.rectTransform.offsetMax = Vector2.zero;

            // Bottom action buttons: [Q] Back to hallway, [F] View Photo, [E] Confirm this room
            var btnBack = UiFactory.CreateCozyButton("BtnExitRoom", roomBackdrop.overlayLayer, "[Q] Quay ra sảnh",
                uiBodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14f, 1.4f, true);
            var bBackRt = btnBack.GetComponent<RectTransform>();
            bBackRt.anchorMin = new Vector2(0.03f, 0.015f);
            bBackRt.anchorMax = new Vector2(0.30f, 0.108f);
            bBackRt.offsetMin = Vector2.zero;
            bBackRt.offsetMax = Vector2.zero;
            btnBack.onClick.AddListener(ExitRoomToHallway);

            var btnPhoto = UiFactory.CreateCozyButton("BtnOpenPhotoInRoom", roomBackdrop.overlayLayer, "[F] Xem lại ảnh mẫu",
                uiBodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14f, 1.4f, true);
            var bPhotoRt = btnPhoto.GetComponent<RectTransform>();
            bPhotoRt.anchorMin = new Vector2(0.33f, 0.015f);
            bPhotoRt.anchorMax = new Vector2(0.60f, 0.108f);
            bPhotoRt.offsetMin = Vector2.zero;
            bPhotoRt.offsetMax = Vector2.zero;
            btnPhoto.onClick.AddListener(() => TogglePhoto(true));

            var btnPick = UiFactory.CreateCozyButton("BtnConfirmRoom", roomBackdrop.overlayLayer, "[E] CHỌN PHÒNG NÀY!",
                uiBodyBold, greenBtnSp, Color.white, out _, 14.5f, 1.4f, true);
            var bPickRt = btnPick.GetComponent<RectTransform>();
            bPickRt.anchorMin = new Vector2(0.63f, 0.015f);
            bPickRt.anchorMax = new Vector2(0.97f, 0.108f);
            bPickRt.offsetMin = Vector2.zero;
            bPickRt.offsetMax = Vector2.zero;
            btnPick.onClick.AddListener(ConfirmCurrentRoom);
        }

        static string[] BuildRoomChatLines(int seatIndex)
        {
            switch (seatIndex % 5)
            {
                case 0:
                    return new[] { "Thầy giảng bài này cuốn ghê!", "Ngồi gần bảng nghe rõ hơn hẳn." };
                case 1:
                    return new[] { "Bạn nhớ đối chiếu ảnh mẫu kỹ nha!", "Mình vừa ghi chép xong phần đầu rồi." };
                case 2:
                    return new[] { "Lớp hôm nay đông đủ quá ta!", "Nhìn kỹ bố trí lớp rồi chọn đúng phòng nhé!" };
                case 3:
                    return new[] { "Bài tập hôm nay hơi khó đó.", "Cố lên, chọn đúng phòng là thắng ngay!" };
                default:
                    return new[] { "Bạn cần hỏi gì về lớp không?", "Chúc bạn chọn đúng phòng học nha!" };
            }
        }

        void BuildReferencePhotoOverlay(RectTransform stage, Sprite sectionBoxSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            var backdrop = UiFactory.CreatePanel("PhotoOverlayBackdrop", stage, new Color(0.05f, 0.06f, 0.09f, 0.78f), null, true);
            UiFactory.StretchFill(backdrop.rectTransform, 0f, 0f, 0f, 0f);
            photoOverlayRoot = backdrop.gameObject;

            // Polaroid photo card
            var card = UiFactory.CreatePanel("PhotoCard", backdrop.transform, new Color(0.98f, 0.96f, 0.91f, 1f), sectionBoxSp, false, 1.3f);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(0.5f, 0.48f);
            card.rectTransform.sizeDelta = new Vector2(690f, 385f);

            var title = UiFactory.CreateText("PhotoHeader", card.transform,
                "ẢNH MẪU PHÒNG HỌC ĐÚNG (GỬI TỪ NHÓM LỚP KHTN)", uiDisplayBold, 18f, UiTheme.WoodBrown, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0.04f, 0.85f);
            title.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            // Left: Visual Snapshot inside Polaroid frame (styled with the illustrated KHTN classroom assets)
            var snapBg = UiFactory.CreatePanel("SnapshotBg", card.transform, new Color(0.90f, 0.86f, 0.78f, 1f), roundedSp, false);
            snapBg.rectTransform.anchorMin = new Vector2(0.04f, 0.20f);
            snapBg.rectTransform.anchorMax = new Vector2(0.52f, 0.83f);
            snapBg.rectTransform.offsetMin = Vector2.zero;
            snapBg.rectTransform.offsetMax = Vector2.zero;

            // Tiled classroom wall (cream + maroon stripe) and cream pan-tile floor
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

            // 4 tiny teal-curtained windows flanking the mini chalkboard
            float[] miniWinX = { 0.12f, 0.23f, 0.77f, 0.88f };
            for (int i = 0; i < miniWinX.Length; i++)
            {
                var win = UiFactory.CreatePanel($"SnapWindow_{i}", snapBg.transform,
                    MinigameClassroomKit.WindowSprite != null ? Color.white : new Color(0.55f, 0.78f, 0.86f, 1f),
                    MinigameClassroomKit.WindowSprite, false);
                win.rectTransform.anchorMin = win.rectTransform.anchorMax = new Vector2(miniWinX[i], 0.77f);
                win.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                win.rectTransform.anchoredPosition = Vector2.zero;
                win.rectTransform.sizeDelta = new Vector2(26f, 22f);
                if (MinigameClassroomKit.WindowSprite != null) win.preserveAspect = true;
            }

            // Tiny wall AC unit + pulled-down projector screen
            var miniAc = UiFactory.CreatePanel("SnapACUnit", snapBg.transform,
                MinigameClassroomKit.AcUnitSprite != null ? Color.white : new Color(0.86f, 0.88f, 0.90f, 1f),
                MinigameClassroomKit.AcUnitSprite, false);
            miniAc.rectTransform.anchorMin = miniAc.rectTransform.anchorMax = new Vector2(0.36f, 0.945f);
            miniAc.rectTransform.sizeDelta = new Vector2(28f, 12f);
            if (MinigameClassroomKit.AcUnitSprite != null) miniAc.preserveAspect = true;

            var miniProj = UiFactory.CreatePanel("SnapProjector", snapBg.transform,
                MinigameClassroomKit.ProjectorSprite != null ? Color.white : new Color(0.88f, 0.90f, 0.92f, 1f),
                MinigameClassroomKit.ProjectorSprite, false);
            miniProj.rectTransform.anchorMin = miniProj.rectTransform.anchorMax = new Vector2(0.64f, 0.945f);
            miniProj.rectTransform.sizeDelta = new Vector2(34f, 15f);
            if (MinigameClassroomKit.ProjectorSprite != null) miniProj.preserveAspect = true;

            // Mini green chalkboard centered on the front wall
            var miniBoard = UiFactory.CreatePanel("MiniBoardFrame", snapBg.transform,
                MinigameClassroomKit.ChalkboardSprite != null ? Color.white : new Color(0.11f, 0.32f, 0.22f, 1f),
                MinigameClassroomKit.ChalkboardSprite, false);
            miniBoard.rectTransform.anchorMin = miniBoard.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
            miniBoard.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            miniBoard.rectTransform.anchoredPosition = Vector2.zero;
            miniBoard.rectTransform.sizeDelta = new Vector2(138f, 59f);
            if (MinigameClassroomKit.ChalkboardSprite != null) miniBoard.preserveAspect = true;

            var miniSurfaceGo = new GameObject("MiniBoardSurface", typeof(RectTransform));
            miniSurfaceGo.transform.SetParent(miniBoard.rectTransform, false);
            var miniSurfaceRt = miniSurfaceGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(miniSurfaceRt, 10f, 8f, 10f, 8f);
            photoBoardMiniText = UiFactory.CreateText("MiniBoardTxt", miniSurfaceRt, "f(x) = lim...",
                uiBodyBold, 8.2f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(photoBoardMiniText.rectTransform);

            // Mini wooden podium
            var miniPodium = UiFactory.CreatePanel("MiniPodium", snapBg.transform,
                MinigameClassroomKit.PodiumSprite != null ? Color.white : new Color(0.55f, 0.36f, 0.20f, 1f),
                MinigameClassroomKit.PodiumSprite, false);
            miniPodium.rectTransform.anchorMin = miniPodium.rectTransform.anchorMax = new Vector2(0.5f, 0.585f);
            miniPodium.rectTransform.sizeDelta = new Vector2(92f, 23f);
            if (MinigameClassroomKit.PodiumSprite != null) miniPodium.preserveAspect = true;

            // Tiny seated classmates drawn before desks (desks tuck over their lower bodies)
            var miniPeopleGo = new GameObject("MiniPeople", typeof(RectTransform));
            miniPeopleGo.transform.SetParent(snapBg.transform, false);
            UiFactory.StretchFill(miniPeopleGo.GetComponent<RectTransform>());

            photoStudentA = UiLayeredCharacterAvatar.Create(miniPeopleGo.transform, "PhotoStudentA", new Vector2(28f, 34f));
            var psARt = photoStudentA.GetComponent<RectTransform>();
            psARt.anchorMin = psARt.anchorMax = new Vector2(0.5f, 0.5f);
            psARt.pivot = new Vector2(0.5f, 0f);
            psARt.anchoredPosition = new Vector2(-44f, -6.25f);

            photoStudentB = UiLayeredCharacterAvatar.Create(miniPeopleGo.transform, "PhotoStudentB", new Vector2(28f, 34f));
            var psBRt = photoStudentB.GetComponent<RectTransform>();
            psBRt.anchorMin = psBRt.anchorMax = new Vector2(0.5f, 0.5f);
            psBRt.pivot = new Vector2(0.5f, 0f);
            psBRt.anchoredPosition = new Vector2(44f, -6.25f);

            // Mini wooden-steel desk rows (2..4 rows active depending on the room)
            const float miniDeskW = 32f;
            const float miniDeskH = 19f;
            const float miniDeskGap = 3f;
            const float miniTopLimit = 130f;
            float[] miniCols = { -80f, -44f, 44f, 80f };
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
                }
                photoDeskRows[r] = dRow.gameObject;
            }

            // Target Lecturer Avatar inside snapshot (left or right of the mini board)
            photoTeacherAvatar = UiLayeredCharacterAvatar.Create(snapBg.transform, "PhotoTeacher", new Vector2(62f, 74f));
            photoTeacherRt = photoTeacherAvatar.GetComponent<RectTransform>();
            photoTeacherRt.anchorMin = photoTeacherRt.anchorMax = new Vector2(0.5f, 0.5f);
            photoTeacherRt.pivot = new Vector2(0.5f, 0f);
            photoTeacherRt.anchoredPosition = new Vector2(-112f, 12f);

            // Right: Clear bullet clues
            var clueBox = UiFactory.CreatePanel("CluePanel", card.transform, new Color(0.95f, 0.91f, 0.80f, 1f), roundedSp, false);
            clueBox.rectTransform.anchorMin = new Vector2(0.54f, 0.20f);
            clueBox.rectTransform.anchorMax = new Vector2(0.96f, 0.83f);
            clueBox.rectTransform.offsetMin = Vector2.zero;
            clueBox.rectTransform.offsetMax = Vector2.zero;

            photoClueBulletsText = UiFactory.CreateText("ClueBullets", clueBox.transform, "", uiBodyFont, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(photoClueBulletsText.rectTransform, 14f, 12f, 14f, 12f);

            // Close photo CTA
            var btnClosePhoto = UiFactory.CreateCozyButton("BtnClosePhoto", card.transform,
                "Đóng ảnh để đi tìm phòng [F / Space]", uiBodyBold, greenBtnSp, Color.white, out _, 15f, 1.4f, true);
            var cRt = btnClosePhoto.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.18f, 0.04f);
            cRt.anchorMax = new Vector2(0.82f, 0.165f);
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
            hallwayPlayerPos = Vector2.zero;

            photoOverlayRoot.SetActive(false);
            roomRoot.SetActive(false);
            hallwayRoot.SetActive(true);
            RefreshLocationHeader();
            BindPhotoCard();
            ApplyTeacherAppearance(roomTeacherAvatar, rooms[0]);
            ApplyRoomSeats(0);
            roomPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);

            shell.ShowIntro(
                "TÌM ĐÚNG PHÒNG HỌC TÒA B",
                "Bạn nhận được 1 bức ảnh chụp phòng học từ nhóm lớp.\n" +
                "- Bước 1: Xem kỹ ảnh mẫu (áo giảng viên, đứng trái/phải bảng, số dãy bàn).\n" +
                "- Bước 2: Đóng ảnh, đi dọc hành lang Tòa B (WASD) vào từng cửa B201 - B206 kiểm tra.\n" +
                "- Bước 3: Bấm [E] chọn đúng phòng khớp ảnh trước khi chuông reo!",
                BeginPlay);
        }

        void GenerateRoundRooms()
        {
            // All 6 unique (shirtVariant 0..2, teacherOnRight false/true) combinations
            int[] comboIndices = { 0, 1, 2, 3, 4, 5 };
            for (int i = comboIndices.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (comboIndices[i], comboIndices[j]) = (comboIndices[j], comboIndices[i]);
            }

            // Desk row variants (each count appears twice across the 6 rooms)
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
                MinigameHallwayKit.SetBadge(doorUis[i], "Chưa xem", BadgeUnseenColor);
                if (doorUis[i].image != null)
                    doorUis[i].image.color = Color.white;
                if (doorUis[i].highlight != null)
                    doorUis[i].highlight.gameObject.SetActive(false);
                if (doorMatImages[i] != null)
                    doorMatImages[i].color = new Color(0.46f, 0.34f, 0.24f, 0.36f);
            }

            var target = rooms[correctRoomIndex];
            string shirtLabel = GetShirtLabel(target.shirtVariant);
            string sideLabel = target.teacherOnRight ? "bên PHẢI bảng" : "bên TRÁI bảng";
            targetClueText =
                $"Hãy tìm phòng học có bố trí giống hệt ảnh:\n" +
                $"- Giảng viên mặc: {shirtLabel}\n" +
                $"- Vị trí đứng: {sideLabel}\n" +
                $"- Số dãy bàn học: {target.deskRows} dãy bàn\n\n" +
                $"Mẹo: Bấm [F] mở/đóng lại ảnh bất cứ lúc nào khi đang ở sảnh hoặc trong phòng!";
        }

        void SetupHallwayPeople()
        {
            hallwayPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            hallwayPlayerAvatar?.SetFacing(0, false, 0);
            if (hallwayPlayerAvatar != null)
                hallwayPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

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
                photoTeacherRt.anchoredPosition = new Vector2(target.teacherOnRight ? 112f : -112f, 12f);

            if (photoBoardMiniText != null)
                photoBoardMiniText.text = target.boardTopic;

            for (int r = 0; r < 4; r++)
            {
                if (photoDeskRows[r] != null)
                    photoDeskRows[r].SetActive(r < target.deskRows);
            }

            ApplyRoomStudents(photoStudentA, photoStudentB, correctRoomIndex);

            if (photoClueBulletsText != null)
                photoClueBulletsText.text = targetClueText;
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
                photoButtonLabel.text = open ? "Đóng ảnh [F]" : "Ảnh mẫu [F]";
        }

        void OnDoorClicked(int roomIndex)
        {
            if (!playing || waitingResult || isPhotoOpen) return;
            hallwayPlayerPos = new Vector2(doorMatPositions[roomIndex].x, doorMatPositions[roomIndex].y - 14f);
            EnterRoom(roomIndex);
        }

        public void InspectRoomForTesting(int roomIndex)
        {
            if (roomIndex < 0 || roomIndex >= 6) return;
            if (isPhotoOpen) TogglePhoto(false);
            EnterRoom(roomIndex);
        }

        void EnterRoom(int roomIndex)
        {
            inspectedRoomIndex = roomIndex;
            visitedRooms[roomIndex] = true;

            MinigameHallwayKit.SetBadge(doorUis[roomIndex], "Đã xem", BadgeVisitedColor);
            if (doorUis[roomIndex].image != null)
                doorUis[roomIndex].image.color = Color.white;
            if (doorMatImages[roomIndex] != null)
                doorMatImages[roomIndex].color = new Color(0.24f, 0.52f, 0.30f, 0.72f);

            var cfg = rooms[roomIndex];
            if (roomTitleText != null) roomTitleText.text = $"PHÒNG {cfg.roomCode}";
            if (roomBoardText != null) roomBoardText.text = cfg.boardTopic;

            ApplyTeacherAppearance(roomTeacherAvatar, cfg);
            roomTeacherAvatar?.SetFacing(0, false, 0);
            if (roomTeacherRt != null)
                roomTeacherRt.anchoredPosition = new Vector2(cfg.teacherOnRight ? 262f : -262f, 10f);

            // Lay out 2..4 rows of desks from the front wall backwards and seat classmates behind them
            MinigameClassroomKit.LayoutDeskRows(roomSeatRows, cfg.deskRows, RoomDeskTopLimit, RoomDeskHeight, RoomDeskGap);
            ApplyRoomSeats(roomIndex);

            roomPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            roomPlayerAvatar?.SetFacing(1, false, 0);
            roomPlayerAvatar?.SetSeated(false);
            roomPlayerPos = new Vector2(-320f, -100f);
            if (roomPlayerAvatar != null)
                roomPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = roomPlayerPos;

            roomNearestSeat = null;
            roomFeedbackLocked = false;
            roomFeedbackTransient = false;
            roomFeedbackUntil = 0f;
            UpdateRoomFeedbackPrompt();

            hallwayRoot.SetActive(false);
            roomRoot.SetActive(true);
            RefreshLocationHeader();
        }

        public void ExitRoomToHallway()
        {
            if (!playing && !waitingResult) return;
            inspectedRoomIndex = -1;
            roomNearestSeat = null;
            roomFeedbackLocked = false;
            roomFeedbackTransient = false;
            roomFeedbackUntil = 0f;
            HideAllRoomSpeechTags();
            roomRoot.SetActive(false);
            hallwayRoot.SetActive(true);
            RefreshLocationHeader();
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

            MinigameHallwayKit.SetBadge(doorUis[inspectedRoomIndex], "Sai phòng", BadgeWrongColor);
            if (doorMatImages[inspectedRoomIndex] != null)
                doorMatImages[inspectedRoomIndex].color = new Color(0.62f, 0.22f, 0.18f, 0.78f);

            if (attemptsLeft <= 0)
            {
                FinishResult(false);
                return;
            }

            if (roomFeedbackText != null)
            {
                roomFeedbackText.text = $"Phòng {rooms[inspectedRoomIndex].roomCode} chưa khớp ảnh mẫu! (Còn {attemptsLeft} lượt) — Bấm [F] xem lại ảnh hoặc [Q] ra sảnh.";
                roomFeedbackText.color = UiTheme.ErrorText;
            }
            roomFeedbackLocked = true;
            roomFeedbackTransient = false;
            RefreshLocationHeader();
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
            if (timerText != null)
                timerText.text = $"Còn {Mathf.Max(0f, remainingTime):0.0}s";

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
                UpdateInsideRoom(Time.deltaTime);
        }

        void UpdateHallway(float dt)
        {
            // Light NPC corridor stroll
            npcTimer += dt;
            if (hallwayNpcA != null)
            {
                float xA = Mathf.Sin(npcTimer * 0.9f) * 85f - 140f;
                bool right = Mathf.Cos(npcTimer * 0.9f) >= 0f;
                hallwayNpcA.SetFacing(2, !right);
                hallwayNpcA.TickWalk(dt, 6f);
                hallwayNpcA.GetComponent<RectTransform>().anchoredPosition = new Vector2(xA, -18f);
            }
            if (hallwayNpcB != null)
            {
                float xB = Mathf.Cos(npcTimer * 0.75f) * 85f + 140f;
                bool right = -Mathf.Sin(npcTimer * 0.75f) >= 0f;
                hallwayNpcB.SetFacing(2, !right);
                hallwayNpcB.TickWalk(dt, 6f);
                hallwayNpcB.GetComponent<RectTransform>().anchoredPosition = new Vector2(xB, 18f);
            }

            // Player WASD / Arrow movement along corridor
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

            // Detect closest classroom door mat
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

            MinigameHallwayKit.UpdateMinimapDot(
                hallwayMinimapPlayerDot,
                hallwayPlayerPos,
                -HallwayHalfWidth,
                HallwayHalfWidth,
                -90f,
                90f,
                nearestDoorIndex,
                hallwayMinimapDoorDots);

            if (hallwayHintText != null)
            {
                hallwayHintText.text = nearestDoorIndex >= 0
                    ? $"Trước cửa Phòng {RoomCodes[nearestDoorIndex]} → Bấm [E] hoặc Click để bước vào xem bố trí!"
                    : "Đi dọc hành lang [WASD / Mũi tên] lại gần cửa B201 - B206 bấm [E] hoặc Click cửa · [F] Ảnh mẫu";
            }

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

            // Allow player to walk around the aisles to inspect the room closely
            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                roomPlayerPos += move * (PlayerMoveSpeed * 0.85f) * dt;
                roomPlayerPos.x = Mathf.Clamp(roomPlayerPos.x, -350f, 350f);
                roomPlayerPos.y = Mathf.Clamp(roomPlayerPos.y, -190f, 20f);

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

            // Optional neighbor chat ([T] / click a nearby seated classmate); never blocks [E] room confirm
            if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.R))
            {
                if (roomNearestSeat != null)
                    SpeakWithRoomSeat(roomNearestSeat);
                else
                    ShowRoomTransientFeedback("Hãy bước lại gần một bạn học rồi bấm [T] hoặc Click để trò chuyện!", 1.8f);
            }

            var nearest = MinigameClassroomKit.FindNearestSeat(
                roomSeats, roomPlayerPos, RoomRootHeight, RoomTalkRadius);
            if (nearest != roomNearestSeat)
            {
                roomNearestSeat = nearest;
                if (!roomFeedbackTransient && !roomFeedbackLocked)
                    UpdateRoomFeedbackPrompt();
            }
            else if (roomFeedbackTransient && !roomFeedbackLocked && Time.time >= roomFeedbackUntil)
            {
                roomFeedbackTransient = false;
                UpdateRoomFeedbackPrompt();
            }
        }

        void UpdateRoomFeedbackPrompt()
        {
            if (roomFeedbackText == null || roomFeedbackLocked) return;
            if (roomFeedbackTransient && Time.time < roomFeedbackUntil) return;
            if (roomNearestSeat != null)
            {
                roomFeedbackText.text =
                    $"Bạn {roomNearestSeat.displayName} ngồi kế bên: bấm [T] hoặc Click để trò chuyện · [E] vẫn chọn phòng này";
                roomFeedbackText.color = new Color(0.22f, 0.30f, 0.48f, 1f);
            }
            else
            {
                roomFeedbackText.text = DefaultRoomFeedbackText;
                roomFeedbackText.color = UiTheme.WoodBrown;
            }
        }

        void ShowRoomTransientFeedback(string text, float duration)
        {
            if (string.IsNullOrEmpty(text)) return;
            roomFeedbackUntil = Time.time + Mathf.Max(0.1f, duration);
            roomFeedbackTransient = true;
            if (roomFeedbackLocked || roomFeedbackText == null) return;
            roomFeedbackText.text = text;
            roomFeedbackText.color = new Color(0.20f, 0.22f, 0.36f, 1f);
        }

        void OnRoomSeatClicked(MinigameClassroomKit.ClassroomSeat seat)
        {
            if (!playing || waitingResult || isPhotoOpen || inspectedRoomIndex < 0 || seat == null) return;
            float d = Vector2.Distance(roomPlayerPos, MinigameClassroomKit.GetSeatLocalCenter(seat, RoomRootHeight));
            if (d <= RoomTalkRadius)
                SpeakWithRoomSeat(seat);
            else
                ShowRoomTransientFeedback($"Bạn {seat.displayName} ở xa quá — lại gần rồi bấm [T] hoặc Click nhé!", 1.8f);
        }

        void SpeakWithRoomSeat(MinigameClassroomKit.ClassroomSeat seat)
        {
            if (seat == null) return;
            string line = MinigameClassroomKit.TalkToSeat(
                seat, uiBodyBold, new Color(0.16f, 0.28f, 0.44f, 0.96f), 3.0f);
            if (!string.IsNullOrEmpty(line))
                ShowRoomTransientFeedback($"Bạn {seat.displayName}: \"{line}\"", 2.8f);
        }

        void ApplyRoomSeats(int seed)
        {
            for (int i = 0; i < roomSeats.Count; i++)
            {
                var seat = roomSeats[i];
                if (seat == null || seat.student == null) continue;
                if (seat.student == roomStudentA || seat.student == roomStudentB) continue;
                ApplyRoomSeatProfile(seat.student, seed, i);
            }
            ApplyRoomStudents(roomStudentA, roomStudentB, seed);
        }

        void ApplyRoomSeatProfile(UiLayeredCharacterAvatar avatar, int seed, int seatIndex)
        {
            if (avatar == null) return;
            int variant = ((seed + seatIndex) % 6 + 6) % 6;
            PlayerProfile profile;
            switch (variant)
            {
                case 0:
                    profile = new PlayerProfile
                    {
                        playerName = "SV A", gender = GenderId.Male, hairId = GameIds.HAIR_MALE_BUZZ,
                        eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_TAN, outfitId = GameIds.OUTFIT_KHTN
                    };
                    break;
                case 1:
                    profile = new PlayerProfile
                    {
                        playerName = "SV B", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_BOB,
                        eyeId = GameIds.EYE_GLASSES, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_KHTN_WHITE
                    };
                    break;
                case 2:
                    profile = new PlayerProfile
                    {
                        playerName = "SV C", gender = GenderId.Male, hairId = GameIds.HAIR_MALE_SOFT,
                        eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_JACKET
                    };
                    break;
                case 3:
                    profile = new PlayerProfile
                    {
                        playerName = "SV D", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_LONG,
                        eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_TAN, outfitId = GameIds.OUTFIT_FIT_CNTT
                    };
                    break;
                case 4:
                    profile = new PlayerProfile
                    {
                        playerName = "SV E", gender = GenderId.Male, hairId = GameIds.HAIR_MALE_SOFT,
                        eyeId = GameIds.EYE_GLASSES, skinId = GameIds.SKIN_TAN, outfitId = GameIds.OUTFIT_BIO_POLO
                    };
                    break;
                default:
                    profile = new PlayerProfile
                    {
                        playerName = "SV F", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_BOB,
                        eyeId = GameIds.EYE_GLASSES, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_RED_POLO
                    };
                    break;
            }
            avatar.ApplyProfile(profile, appearanceCatalog);
            avatar.SetFacing(1, false, 0);
            avatar.SetSeated(true);
        }

        void HideAllRoomSpeechTags()
        {
            for (int i = 0; i < roomSeats.Count; i++)
                roomSeats[i]?.student?.HideSpeechTag();
        }

        void RefreshLocationHeader()
        {
            if (locationStatusText == null) return;
            locationStatusText.text = inspectedRoomIndex < 0
                ? $"Sảnh Tầng 2 Tòa B (6 phòng B201 - B206) · Lượt: {attemptsLeft}/{MaxAttempts}"
                : $"Đang xem Phòng {RoomCodes[inspectedRoomIndex]} · Lượt: {attemptsLeft}/{MaxAttempts}";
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

        void ApplyRoomStudents(UiLayeredCharacterAvatar stuA, UiLayeredCharacterAvatar stuB, int seed)
        {
            if (stuA != null)
            {
                stuA.ApplyProfile(new PlayerProfile
                {
                    playerName = "SV 1",
                    gender = GenderId.Male,
                    hairId = (seed % 2 == 0) ? GameIds.HAIR_MALE_BUZZ : GameIds.HAIR_MALE_SOFT,
                    eyeId = GameIds.EYE_ROUND,
                    skinId = GameIds.SKIN_TAN,
                    outfitId = GameIds.OUTFIT_JACKET
                }, appearanceCatalog);
                stuA.SetFacing(1, false, 0);
                stuA.SetSeated(true);
            }
            if (stuB != null)
            {
                stuB.ApplyProfile(new PlayerProfile
                {
                    playerName = "SV 2",
                    gender = GenderId.Female,
                    hairId = (seed % 2 == 0) ? GameIds.HAIR_FEMALE_BOB : GameIds.HAIR_FEMALE_LONG,
                    eyeId = GameIds.EYE_GLASSES,
                    skinId = GameIds.SKIN_LIGHT,
                    outfitId = GameIds.OUTFIT_KHTN
                }, appearanceCatalog);
                stuB.SetFacing(1, false, 0);
                stuB.SetSeated(true);
            }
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
            roomFeedbackLocked = false;
            roomFeedbackTransient = false;
            HideAllRoomSpeechTags();
            if (shell != null) shell.HideAll();
        }
    }
}
