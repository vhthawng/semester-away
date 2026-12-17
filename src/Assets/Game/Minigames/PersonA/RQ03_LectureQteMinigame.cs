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
    /// RQ-03: Vào lớp học các môn đã đăng ký (1-day cooldown per course).
    /// Phase 1: Pick a registered course from the student's schedule (or audit sample if unregistered).
    /// Phase 2: Normal top-down classroom view with Lecturer + classmates; walk with WASD to the chalkboard and press E.
    /// Phase 3: 1st-person close-up chalkboard solving view; correct answer grants +Knowledge &amp; +Sanity, wrong deducts Knowledge.
    /// </summary>
    public sealed class RQ03_LectureQteMinigame : MinigameBase
    {
        const float PlayerMoveSpeed = 210f;
        const float BoardTriggerRadius = 96f;
        static readonly Vector2 BoardTargetPos = new Vector2(0f, 36f);

        enum Phase { Intro, CoursePicker, Classroom, FirstPersonBoard, Result }

        sealed class CoursePanelDoor
        {
            public CourseSpec spec;
            public MinigameHallwayKit.DoorUi door;
            public TextMeshProUGUI titleTxt;
            public TextMeshProUGUI statusTxt;
            public Image matImage;
            public RectTransform matRt;
            public Vector2 matPos;
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        Sprite greenBtnSprite;
        Sprite woodBtnSprite;
        TMP_FontAsset uiBodyBold;

        // Phase 1: Registered course picker as the illustrated Tòa B hallway (walk to a classroom door)
        GameObject pickerPanel;
        TextMeshProUGUI pickerHintText;
        readonly List<CoursePanelDoor> pickerDoors = new List<CoursePanelDoor>(5);
        UiLayeredCharacterAvatar pickerPlayerAvatar;
        RectTransform pickerMinimapPlayerDot;
        Image[] pickerMinimapDoorDots;
        Vector2 pickerPlayerPos;
        int nearestPickerDoor = -1;
        string pickerDefaultHint = "";
        const float PickerHalfWidth = 360f;
        const float PickerMinY = -78f;
        const float PickerMaxY = 58f;
        const float PickerDoorSpacing = 158f;
        const float PickerMatY = 70f;
        const float PickerDoorRadius = 76f;

        // Phase 2: Classroom exploration view
        GameObject classroomPanel;
        MinigameClassroomKit.Backdrop classroomBackdrop;
        TextMeshProUGUI lectureRoomHeaderText;
        TextMeshProUGUI lecturerSpeechText;
        TextMeshProUGUI walkBoardPromptText;
        Button interactBoardButton;
        RectTransform boardZoneHighlight;
        UiLayeredCharacterAvatar classroomPlayerAvatar;
        UiLayeredCharacterAvatar classroomLecturerAvatar;
        UiLayeredCharacterAvatar classmateA;
        UiLayeredCharacterAvatar classmateB;
        RectTransform playerRt;
        Vector2 playerLocalPos;
        bool nearChalkboard;
        readonly List<MinigameClassroomKit.ClassroomSeat> classroomSeats = new List<MinigameClassroomKit.ClassroomSeat>();
        MinigameClassroomKit.ClassroomSeat nearestClassmate;
        string transientPromptText = "";
        float transientPromptUntil;
        const float ClassroomRootHeight = 495f;
        const float ClassmateTalkRadius = 124f;

        // Phase 3: 1st-person chalkboard writing view
        GameObject firstPersonBoardPanel;
        TextMeshProUGUI boardSubjectTitleText;
        TextMeshProUGUI boardQuestionText;
        TextMeshProUGUI boardSolutionText;
        readonly Button[] choiceButtons = new Button[4];
        readonly TextMeshProUGUI[] choiceTexts = new TextMeshProUGUI[4];

        Phase phase;
        CourseSpec selectedCourse;
        bool answeredCurrentBoard;
        MinigameResult pendingResult;

        public bool IsFirstPersonBoardActive => phase == Phase.FirstPersonBoard;
        public bool HasVisiblePeople =>
            classroomPlayerAvatar != null && classmateA != null && classmateB != null
            && classroomPlayerAvatar.HasValidSprites
            && classmateA.HasValidSprites
            && classmateB.HasValidSprites;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite chalkboardSp, Sprite lecturerSp, Sprite[] laneArrowSprites, Sprite hitPadSp, Sprite roundedSp,
            CharacterAppearanceCatalog catalog = null, Sprite shadowSp = null)
        {
            appearanceCatalog = catalog;
            greenBtnSprite = greenBtnSp;
            woodBtnSprite = woodBtnSp;
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ03_LectureQTE",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.SetHeader("Q3 · VÀO LỚP HỌC MÔN ĐÃ ĐĂNG KÝ",
                "Chọn môn học trong ngày · Đi lên bục giảng bấm [E] để chuyển góc nhìn thứ 1 viết bảng (hồi sau 1 ngày/môn)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            BuildCoursePickerPanel(stage, displayBold, bodyFont, bodyBold, sectionBoxSp, greenBtnSp, roundedSp);
            BuildClassroomPanel(stage, displayBold, bodyFont, bodyBold, chalkboardSp, lecturerSp, greenBtnSp, roundedSp, shadowSp);
            BuildFirstPersonBoardPanel(stage, displayBold, bodyFont, bodyBold, chalkboardSp, woodBtnSp, roundedSp);
        }

        void BuildCoursePickerPanel(Transform stage, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite sectionBoxSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            pickerPanel = new GameObject("CoursePickerHallwayPanel", typeof(RectTransform));
            pickerPanel.transform.SetParent(stage, false);
            UiFactory.StretchFill(pickerPanel.GetComponent<RectTransform>());

            // Top HUD bar matching the campus corridor presentation
            var topBar = UiFactory.CreatePanel("PickerTopHudBar", pickerPanel.transform, new Color(0.10f, 0.12f, 0.17f, 0.92f), roundedSp, false);
            topBar.rectTransform.anchorMin = new Vector2(0.02f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            topBar.rectTransform.sizeDelta = new Vector2(0f, 40f);
            var topTitle = UiFactory.CreateText("PickerTopTitle", topBar.transform,
                "HÀNH LANG TÒA B · TẦNG 1 — CHỌN CỬA LỚP HỌC HÔM NAY", bodyBold, 14.5f, UiTheme.BannerGold,
                TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(topTitle.rectTransform, 14f, 2f, 14f, 2f);

            // Illustrated tiled hallway (wall + maroon stripe + tile floor + railing)
            var corridor = MinigameHallwayKit.BuildCorridor(pickerPanel.transform, "HallwayCorridor", roundedSp, bodyBold, null);
            var rootRt = corridor.root;
            rootRt.anchorMin = new Vector2(0.02f, 0.03f);
            rootRt.anchorMax = new Vector2(0.98f, 0.895f);
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 5 classroom doors (B101-B105) - one per registered course slot
            const float doorWidth = 62f;
            const float doorHeight = 108f;
            const float doorBottomY = 33f;
            pickerDoors.Clear();
            for (int i = 0; i < 5; i++)
            {
                int slotIdx = i;
                var door = MinigameHallwayKit.CreateDoor(
                    corridor.doorsLayer,
                    $"CourseDoor_{i}",
                    $"B10{i + 1}",
                    new Vector2(0f, doorBottomY),
                    new Vector2(doorWidth, doorHeight),
                    bodyBold,
                    bodyBold,
                    roundedSp,
                    null,
                    null);
                door.button.onClick.AddListener(() => OnPickerDoorClicked(slotIdx));

                // Blue hanging course sign on the wall above the door
                var signBg = UiFactory.CreatePanel("CourseSign", door.rect,
                    new Color(0.11f, 0.23f, 0.41f, 0.96f), roundedSp, false);
                signBg.rectTransform.anchorMin = signBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                signBg.rectTransform.pivot = new Vector2(0.5f, 0f);
                signBg.rectTransform.anchoredPosition = new Vector2(0f, 6f);
                signBg.rectTransform.sizeDelta = new Vector2(152f, 50f);

                var titleTxt = UiFactory.CreateText("CourseSignTitle", signBg.transform, "", bodyBold, 8.3f,
                    Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
                titleTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.37f);
                titleTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.98f);
                titleTxt.rectTransform.offsetMin = Vector2.zero;
                titleTxt.rectTransform.offsetMax = Vector2.zero;
                titleTxt.textWrappingMode = TextWrappingModes.Normal;
                titleTxt.overflowMode = TextOverflowModes.Ellipsis;

                var statusTxt = UiFactory.CreateText("CourseSignStatus", signBg.transform, "", bodyBold, 8.3f,
                    new Color(0.62f, 1f, 0.72f, 1f), TextAlignmentOptions.Center);
                statusTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.02f);
                statusTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.37f);
                statusTxt.rectTransform.offsetMin = Vector2.zero;
                statusTxt.rectTransform.offsetMax = Vector2.zero;
                statusTxt.textWrappingMode = TextWrappingModes.NoWrap;
                statusTxt.overflowMode = TextOverflowModes.Overflow;

                // Threshold mat on the tiled floor
                var mat = UiFactory.CreatePanel($"CourseMat_{i}", corridor.walkArea,
                    new Color(0.46f, 0.34f, 0.24f, 0.36f), roundedSp, false);
                mat.rectTransform.anchorMin = mat.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                mat.rectTransform.sizeDelta = new Vector2(70f, 14f);

                pickerDoors.Add(new CoursePanelDoor
                {
                    door = door,
                    titleTxt = titleTxt,
                    statusTxt = statusTxt,
                    matImage = mat,
                    matRt = mat.rectTransform
                });
            }

            // Top-down student walking the hallway
            pickerPlayerAvatar = UiLayeredCharacterAvatar.Create(corridor.walkArea, "PickerHallwayPlayer", new Vector2(74f, 82f));

            // Minimap HUD at bottom-right, clear of railing
            MinigameHallwayKit.BuildMinimap(
                corridor.root,
                new Vector2(1f, 0f),
                new Vector2(-12f, 58f),
                new Vector2(176f, 84f),
                "Tòa B · Tầng 1",
                5,
                bodyBold,
                roundedSp,
                out pickerMinimapPlayerDot,
                out pickerMinimapDoorDots);

            // Bottom hint pill above the railing
            var hintBar = UiFactory.CreatePanel("PickerHintBar", corridor.root, new Color(0.14f, 0.10f, 0.07f, 0.84f), roundedSp, false);
            hintBar.rectTransform.anchorMin = new Vector2(0.15f, 0.124f);
            hintBar.rectTransform.anchorMax = new Vector2(0.70f, 0.235f);
            hintBar.rectTransform.offsetMin = Vector2.zero;
            hintBar.rectTransform.offsetMax = Vector2.zero;

            pickerHintText = UiFactory.CreateText("PickerHint", hintBar.transform, "",
                bodyBold, 11.6f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(pickerHintText.rectTransform, 10f, 1f, 10f, 1f);
        }

        void BuildClassroomPanel(Transform stage, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite chalkboardSp, Sprite lecturerSp, Sprite greenBtnSp, Sprite roundedSp, Sprite shadowSp)
        {
            classroomPanel = new GameObject("ClassroomViewPanel", typeof(RectTransform));
            classroomPanel.transform.SetParent(stage, false);
            UiFactory.StretchFill(classroomPanel.GetComponent<RectTransform>());

            // Shared illustrated KHTN classroom: tiled cream/maroon wall, pan-tile floor,
            // 4 teal-curtain windows, AC + projector, green chalkboard, wooden podium and desk rows.
            classroomBackdrop = MinigameClassroomKit.BuildBackdrop(classroomPanel.transform, "ClassroomBackdrop", roundedSp);

            lectureRoomHeaderText = UiFactory.CreateText("BoardRoomTitle", classroomBackdrop.boardSurface, "",
                displayBold, 13.5f, new Color(0.95f, 0.98f, 0.90f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(lectureRoomHeaderText.rectTransform, 2f, 2f, 2f, 2f);

            // Lecturer standing beside the chalkboard on the podium side
            classroomLecturerAvatar = UiLayeredCharacterAvatar.Create(
                classroomBackdrop.teacherLayer, "ClassroomLecturer", new Vector2(90f, 104f), shadowSp);
            var lecturerRt = classroomLecturerAvatar.GetComponent<RectTransform>();
            lecturerRt.anchorMin = lecturerRt.anchorMax = new Vector2(0.5f, 0.5f);
            lecturerRt.pivot = new Vector2(0.5f, 0f);
            lecturerRt.anchoredPosition = new Vector2(-286f, 16f);
            classroomLecturerAvatar.ApplyProfile(new PlayerProfile
            {
                playerName = "Giảng viên",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN_WHITE
            }, appearanceCatalog);
            classroomLecturerAvatar.SetFacing(0, false, 0);

            // Lecturer speech card on the wall right of the chalkboard
            var speechCard = UiFactory.CreatePanel("LecturerSpeechCard", classroomBackdrop.overlayLayer,
                new Color(1f, 0.98f, 0.90f, 0.95f), roundedSp, false);
            speechCard.rectTransform.anchorMin = new Vector2(0.715f, 0.635f);
            speechCard.rectTransform.anchorMax = new Vector2(0.975f, 0.95f);
            speechCard.rectTransform.offsetMin = Vector2.zero;
            speechCard.rectTransform.offsetMax = Vector2.zero;

            lecturerSpeechText = UiFactory.CreateText("LecturerSpeech", speechCard.transform, "",
                bodyFont, 12.2f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(lecturerSpeechText.rectTransform, 10f, 8f, 10f, 8f);

            // Board trigger highlight over the podium in front of the chalkboard
            boardZoneHighlight = UiFactory.CreatePanel("PodiumInteractZone", classroomBackdrop.playerLayer,
                new Color(1f, 0.84f, 0.22f, 0.30f), roundedSp, false).rectTransform;
            boardZoneHighlight.anchorMin = boardZoneHighlight.anchorMax = new Vector2(0.5f, 0.5f);
            boardZoneHighlight.anchoredPosition = BoardTargetPos;
            boardZoneHighlight.sizeDelta = new Vector2(154f, 48f);

            var podiumTag = UiFactory.CreateText("PodiumTag", boardZoneHighlight, "Bục bảng [E]",
                bodyBold, 12f, new Color(0.28f, 0.16f, 0.04f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(podiumTag.rectTransform);

            // 3 rows x 4 columns of wooden-steel KHTN student desks; classmates sit tucked behind the desks
            BuildClassroomDesks(deskSize: new Vector2(88f, 52f), avatarSize: new Vector2(84f, 96f),
                studentBottomOffset: 16f, shadowSp);

            // Player avatar walking the aisle / up to the podium
            classroomPlayerAvatar = UiLayeredCharacterAvatar.Create(
                classroomBackdrop.playerLayer, "ClassroomPlayerAvatar", new Vector2(86f, 96f), shadowSp);
            playerRt = classroomPlayerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.pivot = new Vector2(0.5f, 0f);
            playerRt.anchoredPosition = new Vector2(0f, -155f);

            // Bottom action prompt & helper button (overlay layer keeps UI above desks/avatars)
            walkBoardPromptText = UiFactory.CreateText("WalkPrompt", classroomBackdrop.overlayLayer,
                "Di chuyển [WASD / Mũi tên] tới bục bảng nhấn [E] viết bài · Lại gần bạn học nhấn [T]/Click để trò chuyện!",
                bodyBold, 13.2f, UiTheme.WoodBrown, TextAlignmentOptions.Left);
            walkBoardPromptText.rectTransform.anchorMin = new Vector2(0.03f, 0.018f);
            walkBoardPromptText.rectTransform.anchorMax = new Vector2(0.67f, 0.12f);
            walkBoardPromptText.rectTransform.offsetMin = Vector2.zero;
            walkBoardPromptText.rectTransform.offsetMax = Vector2.zero;

            interactBoardButton = UiFactory.CreateCozyButton("BtnWriteOnBoard", classroomBackdrop.overlayLayer,
                "Lên bảng viết bài [E]", bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13.5f, 1.3f, true);
            var ibRt = interactBoardButton.GetComponent<RectTransform>();
            ibRt.anchorMin = new Vector2(0.69f, 0.018f);
            ibRt.anchorMax = new Vector2(0.975f, 0.115f);
            ibRt.offsetMin = Vector2.zero;
            ibRt.offsetMax = Vector2.zero;
            interactBoardButton.onClick.AddListener(HandleGoToBoardAction);

            classroomPanel.SetActive(false);
        }

        void BuildClassroomDesks(Vector2 deskSize, Vector2 avatarSize, float studentBottomOffset, Sprite shadowSp)
        {
            classroomSeats.Clear();
            float[] columns = MinigameClassroomKit.DeskColumnXs;
            const int rowCount = 3;
            const float topLimit = 266f;
            const float gap = 6f;
            float stride = deskSize.y + gap;

            for (int r = 0; r < rowCount; r++)
            {
                float bottomOffset = topLimit - deskSize.y - r * stride;
                var rowRoot = MinigameClassroomKit.CreateRowRoot(
                    classroomBackdrop.deskLayer, $"ClassroomDeskRow_{r}", bottomOffset);
                for (int c = 0; c < columns.Length; c++)
                {
                    int seatIndex = r * columns.Length + c;
                    var seat = MinigameClassroomKit.CreateSeat(
                        rowRoot,
                        $"ClassroomSeat_{r}_{c}",
                        columns[c],
                        0f,
                        r,
                        c,
                        deskSize,
                        avatarSize,
                        studentBottomOffset,
                        shadowSp);
                    MinigameClassroomKit.RefreshSeatCenter(seat, bottomOffset);
                    seat.displayName = ClassroomSeatNames[Mathf.Clamp(seatIndex, 0, ClassroomSeatNames.Length - 1)];
                    seat.chatLines = BuildClassmateChatLines(seatIndex);
                    classroomSeats.Add(seat);
                    var capturedSeat = seat;
                    MinigameClassroomKit.AddSeatClickTarget(seat, () => OnClassmateSeatClicked(capturedSeat));
                }
            }

            // Feature the two named classmates (Nam & Thảo) in seats close to the center aisle.
            if (classroomSeats.Count > 10)
            {
                classmateA = classroomSeats[5].student;   // row 1, col 1
                classmateB = classroomSeats[10].student;  // row 2, col 2
            }
        }

        static readonly string[] ClassroomSeatNames =
        {
            "Hùng", "Mai", "Khoa", "Linh",
            "Trang", "Nam", "Bảo", "Ngọc",
            "Dũng", "Hân", "Thảo", "My"
        };

        static string[] BuildClassmateChatLines(int seatIndex)
        {
            if (seatIndex == 5) // Nam
                return new[]
                {
                    "Bài giảng hôm nay khó ghê!",
                    "Nhớ ôn kỹ công thức rồi lên bảng nha!",
                    "Thầy giảng dễ hiểu lắm."
                };
            if (seatIndex == 10) // Thảo
                return new[]
                {
                    "Mình ghi chú đầy đủ rồi nè!",
                    "Bạn lên bảng cứ tự tin nhé!",
                    "Cần mình chỉ lại phần đầu không?"
                };
            switch (seatIndex % 3)
            {
                case 0:
                    return new[] { "Nghe giảng chăm lắm nha!", "Lát nữa lên bảng thử sức nhé!" };
                case 1:
                    return new[] { "Mình vừa chép xong đề cương.", "Bạn nhớ kiểm tra kỹ đáp án nha!" };
                default:
                    return new[] { "Lớp hôm nay học vui ghê!", "Cố lên, giải đúng được thưởng kiến thức đó!" };
            }
        }

        void BuildFirstPersonBoardPanel(Transform stage, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite chalkboardSp, Sprite woodBtnSp, Sprite roundedSp)
        {
            firstPersonBoardPanel = new GameObject("FirstPersonChalkboardPanel", typeof(RectTransform));
            firstPersonBoardPanel.transform.SetParent(stage, false);
            UiFactory.StretchFill(firstPersonBoardPanel.GetComponent<RectTransform>());

            // Close-up 1st-person full-screen chalkboard
            var boardImg = UiFactory.CreatePanel("FirstPersonBoardBg", firstPersonBoardPanel.transform,
                chalkboardSp != null ? Color.white : new Color(0.10f, 0.28f, 0.19f, 1f), chalkboardSp, false);
            UiFactory.StretchFill(boardImg.rectTransform);

            var tint = UiFactory.CreatePanel("BoardChalkContrast", firstPersonBoardPanel.transform,
                new Color(0.05f, 0.14f, 0.10f, 0.42f), null, false);
            UiFactory.StretchFill(tint.rectTransform);

            boardSubjectTitleText = UiFactory.CreateText("BoardSubject", firstPersonBoardPanel.transform,
                "GÓC NHÌN THỨ 1 — VIẾT BẢNG",
                displayBold, 17f, new Color(1f, 0.90f, 0.45f, 1f), TextAlignmentOptions.Left, FontStyles.Bold);
            boardSubjectTitleText.rectTransform.anchorMin = new Vector2(0.05f, 0.87f);
            boardSubjectTitleText.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            boardSubjectTitleText.rectTransform.offsetMin = Vector2.zero;
            boardSubjectTitleText.rectTransform.offsetMax = Vector2.zero;

            boardQuestionText = UiFactory.CreateText("BoardQuestion", firstPersonBoardPanel.transform, "",
                bodyBold, 19f, new Color(0.96f, 0.98f, 0.94f, 1f), TextAlignmentOptions.TopLeft);
            boardQuestionText.rectTransform.anchorMin = new Vector2(0.06f, 0.63f);
            boardQuestionText.rectTransform.anchorMax = new Vector2(0.94f, 0.85f);
            boardQuestionText.rectTransform.offsetMin = Vector2.zero;
            boardQuestionText.rectTransform.offsetMax = Vector2.zero;

            boardSolutionText = UiFactory.CreateText("BoardSolution", firstPersonBoardPanel.transform, "",
                bodyBold, 15.5f, new Color(0.62f, 0.96f, 0.72f, 1f), TextAlignmentOptions.Center);
            boardSolutionText.rectTransform.anchorMin = new Vector2(0.06f, 0.50f);
            boardSolutionText.rectTransform.anchorMax = new Vector2(0.94f, 0.62f);
            boardSolutionText.rectTransform.offsetMin = Vector2.zero;
            boardSolutionText.rectTransform.offsetMax = Vector2.zero;

            // 2x2 Chalk Answer Buttons (or stack)
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float xMin = col == 0 ? 0.06f : 0.51f;
                float xMax = col == 0 ? 0.49f : 0.94f;
                float yTop = row == 0 ? 0.45f : 0.25f;
                float yBot = yTop - 0.16f;

                var btn = UiFactory.CreateCozyButton($"BtnChalkChoice_{i}", firstPersonBoardPanel.transform, "",
                    bodyBold, woodBtnSp, UiTheme.InkOnWood, out var cTxt, 14f, 1.4f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(xMin, yBot);
                rt.anchorMax = new Vector2(xMax, yTop);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                int captured = i;
                btn.onClick.AddListener(() => SubmitBoardAnswer(captured));
                choiceButtons[i] = btn;
                choiceTexts[i] = cTxt;
            }

            var keyHint = UiFactory.CreateText("ChalkHint", firstPersonBoardPanel.transform,
                "Chọn đáp án đúng để viết phấn lên bảng [Phím 1-4 hoặc Click] (Đúng: +Kiến thức & +Tinh thần | Sai: -Kiến thức)",
                bodyFont, 12.5f, new Color(0.88f, 0.94f, 0.88f, 0.92f), TextAlignmentOptions.Center);
            keyHint.rectTransform.anchorMin = new Vector2(0.05f, 0.02f);
            keyHint.rectTransform.anchorMax = new Vector2(0.95f, 0.08f);
            keyHint.rectTransform.offsetMin = Vector2.zero;
            keyHint.rectTransform.offsetMax = Vector2.zero;

            firstPersonBoardPanel.SetActive(false);
        }

        public void EnterClassroomForTesting(int courseIndex = 0)
        {
            if (!IsRunning) return;
            CourseSpec pick = null;
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot != null && slot.registeredCourseIds != null && courseIndex >= 0 && courseIndex < slot.registeredCourseIds.Count)
                pick = CourseCatalog.FindById(slot.registeredCourseIds[courseIndex]);
            if (pick == null) pick = CourseCatalog.AllCourses[0];
            shell.HideIntro();
            EnterClassroom(pick);
        }

        public void EnterFirstPersonBoardForTesting()
        {
            if (!IsRunning) return;
            if (selectedCourse == null) EnterClassroomForTesting(0);
            playerLocalPos = BoardTargetPos;
            if (playerRt != null) playerRt.anchoredPosition = playerLocalPos;
            nearChalkboard = true;
            EnterFirstPersonBoard();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            EnterFirstPersonBoardForTesting();
            SubmitBoardAnswer(selectedCourse != null ? selectedCourse.correctIndex : 0);
            shell?.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SyncClassroomPeople();
            selectedCourse = null;
            answeredCurrentBoard = false;
            phase = Phase.Intro;

            if (pickerPanel != null) pickerPanel.SetActive(true);
            if (classroomPanel != null) classroomPanel.SetActive(false);
            if (firstPersonBoardPanel != null) firstPersonBoardPanel.SetActive(false);

            PopulateCoursePicker();

            shell.ShowIntro(
                "NGHE GIẢNG LỚP HỌC KHTN",
                "• Chọn 1 môn bạn đã đăng ký trong học kỳ (hồi sau <b>1 ngày</b> cho mỗi môn).\n" +
                "• Vào lớp nghe giảng viên hướng dẫn, dùng <b>WASD / Mũi tên</b> bước lên bục và bấm <b>[E]</b> để chuyển <b>góc nhìn thứ 1 viết bảng</b>.\n" +
                "• Giải đúng tăng <b>Kiến thức & Tinh thần</b> (+Xu); làm sai sẽ bị trừ <b>Kiến thức</b>!",
                BeginPickerPhase);
        }

        void SyncClassroomPeople()
        {
            if (pickerPlayerAvatar != null)
            {
                pickerPlayerAvatar.ApplyPlayerOrDefaultProfile(appearanceCatalog);
                pickerPlayerAvatar.SetFacing(1, false, 0);
            }
            if (classroomPlayerAvatar != null)
            {
                classroomPlayerAvatar.ApplyPlayerOrDefaultProfile(appearanceCatalog);
                classroomPlayerAvatar.SetFacing(1, false, 0);
                classroomPlayerAvatar.SetSeated(false);
            }
            if (classmateA != null)
            {
                classmateA.ApplyProfile(new PlayerProfile
                {
                    playerName = "Nam",
                    gender = GenderId.Male,
                    hairId = GameIds.HAIR_MALE_SOFT,
                    eyeId = GameIds.EYE_ROUND,
                    skinId = GameIds.SKIN_TAN,
                    outfitId = GameIds.OUTFIT_FIT_CNTT
                }, appearanceCatalog);
                classmateA.SetFacing(1, false, 0);
                classmateA.SetSeated(true);
            }
            if (classmateB != null)
            {
                classmateB.ApplyProfile(new PlayerProfile
                {
                    playerName = "Thảo",
                    gender = GenderId.Female,
                    hairId = GameIds.HAIR_FEMALE_BOB,
                    eyeId = GameIds.EYE_GLASSES,
                    skinId = GameIds.SKIN_LIGHT,
                    outfitId = GameIds.OUTFIT_KHTN
                }, appearanceCatalog);
                classmateB.SetFacing(1, false, 0);
                classmateB.SetSeated(true);
            }

            // Fill the remaining desks with varied seated classmates so the room feels like a real class.
            for (int i = 0; i < classroomSeats.Count; i++)
            {
                var seat = classroomSeats[i];
                if (seat == null || seat.student == null) continue;
                if (seat.student == classmateA || seat.student == classmateB) continue;
                ApplyExtraClassmateProfile(seat.student, i);
            }
        }

        void ApplyExtraClassmateProfile(UiLayeredCharacterAvatar avatar, int seatIndex)
        {
            if (avatar == null) return;
            PlayerProfile profile;
            switch (seatIndex % 6)
            {
                case 0:
                    profile = new PlayerProfile
                    {
                        playerName = "Hùng", gender = GenderId.Male, hairId = GameIds.HAIR_MALE_BUZZ,
                        eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_TAN, outfitId = GameIds.OUTFIT_KHTN
                    };
                    break;
                case 1:
                    profile = new PlayerProfile
                    {
                        playerName = "Mai", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_BOB,
                        eyeId = GameIds.EYE_GLASSES, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_BIO_POLO
                    };
                    break;
                case 2:
                    profile = new PlayerProfile
                    {
                        playerName = "Khoa", gender = GenderId.Male, hairId = GameIds.HAIR_MALE_SOFT,
                        eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_FIT_CNTT
                    };
                    break;
                case 3:
                    profile = new PlayerProfile
                    {
                        playerName = "Linh", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_LONG,
                        eyeId = GameIds.EYE_ROUND, skinId = GameIds.SKIN_TAN, outfitId = GameIds.OUTFIT_KHTN_WHITE
                    };
                    break;
                case 4:
                    profile = new PlayerProfile
                    {
                        playerName = "Bảo", gender = GenderId.Male, hairId = GameIds.HAIR_MALE_BUZZ,
                        eyeId = GameIds.EYE_GLASSES, skinId = GameIds.SKIN_TAN, outfitId = GameIds.OUTFIT_JACKET
                    };
                    break;
                default:
                    profile = new PlayerProfile
                    {
                        playerName = "Ngọc", gender = GenderId.Female, hairId = GameIds.HAIR_FEMALE_LONG,
                        eyeId = GameIds.EYE_GLASSES, skinId = GameIds.SKIN_LIGHT, outfitId = GameIds.OUTFIT_RED_POLO
                    };
                    break;
            }
            avatar.ApplyProfile(profile, appearanceCatalog);
            avatar.SetFacing(1, false, 0);
            avatar.SetSeated(true);
        }

        void PopulateCoursePicker()
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            int currentDay = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);

            var regIds = slot != null ? slot.registeredCourseIds : null;
            bool hasRegistered = regIds != null && regIds.Count > 0;
            pickerDefaultHint = hasRegistered
                ? $"Học kỳ Ngày {currentDay}: {regIds.Count} môn đã đăng ký — đi tới cửa lớp bấm [E] hoặc Click để vào học"
                : "Chưa Đăng ký Tín chỉ (RQ-04) — hôm nay học dự thính Giải tích 1B tại Tòa C";
            if (pickerHintText != null) pickerHintText.text = pickerDefaultHint;

            // Resolve the specs for the 5 door slots
            for (int i = 0; i < pickerDoors.Count; i++)
            {
                var ui = pickerDoors[i];
                CourseSpec spec = null;
                if (hasRegistered && i < regIds.Count)
                    spec = CourseCatalog.FindById(regIds[i]);
                else if (!hasRegistered && i == 0)
                    spec = CourseCatalog.AllCourses[0];
                ui.spec = spec;
                if (ui.door.rect != null) ui.door.rect.gameObject.SetActive(spec != null);
                if (ui.matImage != null) ui.matImage.gameObject.SetActive(spec != null);
                if (ui.door.highlight != null) ui.door.highlight.gameObject.SetActive(false);
            }

            // Collect active doors to lay them out evenly along the corridor wall
            var active = new List<CoursePanelDoor>(5);
            for (int i = 0; i < pickerDoors.Count; i++)
            {
                if (pickerDoors[i].spec != null) active.Add(pickerDoors[i]);
            }

            int n = active.Count;
            float spacing = n <= 1 ? 0f : Mathf.Min(PickerDoorSpacing, 640f / (n - 1));
            for (int j = 0; j < n; j++)
            {
                var ui = active[j];
                var spec = ui.spec;
                float x = n == 1 ? 0f : (j - (n - 1) * 0.5f) * spacing;
                ui.door.rect.anchoredPosition = new Vector2(x, 33f);
                ui.door.codeText.text = $"B10{j + 1}";
                ui.matPos = new Vector2(x, PickerMatY);
                ui.matRt.anchoredPosition = ui.matPos;

                bool readyToday = !hasRegistered || slot.CanStudyCourse(spec.courseId, currentDay);
                ui.titleTxt.text = $"{spec.courseCode}\n{spec.courseName}";
                ui.statusTxt.text = readyToday ? "Sẵn sàng · [E/Click]" : "Hồi 1 ngày";
                ui.statusTxt.color = readyToday
                    ? new Color(0.62f, 1f, 0.72f, 1f)
                    : new Color(1f, 0.66f, 0.58f, 1f);
                ui.door.button.interactable = readyToday;
                ui.door.image.color = readyToday ? Color.white : new Color(0.62f, 0.60f, 0.58f, 0.86f);
                ui.matImage.color = new Color(0.46f, 0.34f, 0.24f, 0.36f);
            }

            // Sync minimap door dots with the actual active doors
            if (pickerMinimapDoorDots != null)
            {
                for (int i = 0; i < pickerMinimapDoorDots.Length; i++)
                {
                    var dot = pickerMinimapDoorDots[i];
                    if (dot == null) continue;
                    bool activeSlot = i < n;
                    dot.gameObject.SetActive(activeSlot);
                    if (!activeSlot) continue;
                    float t = n == 1 ? 0.5f : (float)i / (n - 1);
                    dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(Mathf.Lerp(0.12f, 0.88f, t), 0.69f);
                }
            }
        }

        void OnPickerDoorClicked(int slotIndex)
        {
            if (phase != Phase.CoursePicker) return;
            if (slotIndex < 0 || slotIndex >= pickerDoors.Count) return;
            var ui = pickerDoors[slotIndex];
            if (ui.spec == null || ui.door.button == null || !ui.door.button.interactable) return;
            EnterClassroom(ui.spec);
        }

        void UpdatePickerHallway(float dt)
        {
            // Walk along the hallway with WASD / arrow keys
            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                pickerPlayerPos += move * PlayerMoveSpeed * dt;
                pickerPlayerPos.x = Mathf.Clamp(pickerPlayerPos.x, -PickerHalfWidth, PickerHalfWidth);
                pickerPlayerPos.y = Mathf.Clamp(pickerPlayerPos.y, PickerMinY, PickerMaxY);

                if (Mathf.Abs(move.x) >= Mathf.Abs(move.y))
                    pickerPlayerAvatar?.SetFacing(2, move.x < 0f);
                else
                    pickerPlayerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false);
                pickerPlayerAvatar?.TickWalk(dt, 9f);
            }
            else
            {
                pickerPlayerAvatar?.ResetIdle();
            }

            if (pickerPlayerAvatar != null)
                pickerPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = pickerPlayerPos;

            // Find nearest active door threshold
            int best = -1;
            float bestDist = PickerDoorRadius;
            for (int i = 0; i < pickerDoors.Count; i++)
            {
                var ui = pickerDoors[i];
                if (ui.spec == null || ui.door.rect == null || !ui.door.rect.gameObject.activeSelf) continue;
                float d = Vector2.Distance(pickerPlayerPos, ui.matPos);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }

            nearestPickerDoor = best;
            for (int i = 0; i < pickerDoors.Count; i++)
            {
                var ui = pickerDoors[i];
                if (ui.door.rect == null || ui.spec == null) continue;
                bool isNearest = i == nearestPickerDoor;
                if (ui.door.highlight != null) ui.door.highlight.gameObject.SetActive(isNearest);
                if (ui.matImage != null)
                    ui.matImage.color = isNearest
                        ? new Color(0.95f, 0.78f, 0.22f, 0.92f)
                        : new Color(0.46f, 0.34f, 0.24f, 0.36f);
            }

            MinigameHallwayKit.UpdateMinimapDot(
                pickerMinimapPlayerDot,
                pickerPlayerPos,
                -PickerHalfWidth,
                PickerHalfWidth,
                -90f,
                90f,
                nearestPickerDoor,
                pickerMinimapDoorDots);

            if (pickerHintText != null)
            {
                if (nearestPickerDoor >= 0)
                {
                    var ui = pickerDoors[nearestPickerDoor];
                    bool ready = ui.door.button == null || ui.door.button.interactable;
                    pickerHintText.text = ready
                        ? $"{ui.door.codeText.text} · {ui.spec.courseCode} {ui.spec.courseName} — Bấm [E] hoặc Click để vào lớp!"
                        : $"{ui.door.codeText.text} · {ui.spec.courseName} vừa học hôm nay — hồi lại sau 1 ngày";
                }
                else
                {
                    pickerHintText.text = pickerDefaultHint;
                }
            }

            if (nearestPickerDoor >= 0
                && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
            {
                var ui = pickerDoors[nearestPickerDoor];
                if (ui.spec != null && (ui.door.button == null || ui.door.button.interactable))
                    EnterClassroom(ui.spec);
            }
        }

        void BeginPickerPhase()
        {
            shell.HideIntro();
            phase = Phase.CoursePicker;
            pickerPlayerPos = new Vector2(0f, -32f);
            if (pickerPlayerAvatar != null)
            {
                pickerPlayerAvatar.GetComponent<RectTransform>().anchoredPosition = pickerPlayerPos;
                pickerPlayerAvatar.SetFacing(1, false, 0);
                pickerPlayerAvatar.ResetIdle();
            }
            nearestPickerDoor = -1;
            MinigameHallwayKit.UpdateMinimapDot(
                pickerMinimapPlayerDot,
                pickerPlayerPos,
                -PickerHalfWidth,
                PickerHalfWidth,
                -90f,
                90f,
                -1,
                pickerMinimapDoorDots);
            if (pickerHintText != null) pickerHintText.text = pickerDefaultHint;
        }

        void EnterClassroom(CourseSpec spec)
        {
            selectedCourse = spec;
            phase = Phase.Classroom;
            playerLocalPos = new Vector2(0f, -155f);
            if (playerRt != null) playerRt.anchoredPosition = playerLocalPos;
            classroomPlayerAvatar?.SetFacing(1, false, 0);
            classroomPlayerAvatar?.ResetIdle();
            transientPromptText = "";
            transientPromptUntil = 0f;
            nearestClassmate = null;

            if (pickerPanel != null) pickerPanel.SetActive(false);
            if (firstPersonBoardPanel != null) firstPersonBoardPanel.SetActive(false);
            if (classroomPanel != null) classroomPanel.SetActive(true);

            if (lectureRoomHeaderText != null)
                lectureRoomHeaderText.text = $"{spec.courseCode} · {spec.courseName}\n{spec.buildingName}";
            if (lecturerSpeechText != null)
                lecturerSpeechText.text = $"<b>Giảng viên:</b>\n\"{spec.lectureIntro}\"\nHãy bước lên bục bảng bấm <b>[E]</b> giải bài tập nhé!";

            UpdateBoardProximityUi();
        }

        void EnterFirstPersonBoard()
        {
            if (selectedCourse == null) return;
            phase = Phase.FirstPersonBoard;
            answeredCurrentBoard = false;

            if (classroomPanel != null) classroomPanel.SetActive(false);
            if (firstPersonBoardPanel != null) firstPersonBoardPanel.SetActive(true);

            if (boardSubjectTitleText != null)
                boardSubjectTitleText.text = $"GÓC NHÌN THỨ 1 · BẢNG {selectedCourse.courseCode} — {selectedCourse.courseName}";
            if (boardQuestionText != null)
                boardQuestionText.text = selectedCourse.boardQuestion;
            if (boardSolutionText != null)
                boardSolutionText.text = "";

            for (int i = 0; i < 4; i++)
            {
                bool hasChoice = selectedCourse.boardChoices != null && i < selectedCourse.boardChoices.Length;
                choiceButtons[i].gameObject.SetActive(hasChoice);
                choiceButtons[i].interactable = true;
                if (hasChoice)
                    choiceTexts[i].text = $"{i + 1}. {selectedCourse.boardChoices[i]}";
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

            if (phase == Phase.CoursePicker)
            {
                UpdatePickerHallway(dt);
                return;
            }

            if (phase == Phase.Classroom)
            {
                Vector2 move = Vector2.zero;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

                if (move.sqrMagnitude > 0.01f)
                {
                    move.Normalize();
                    playerLocalPos += move * PlayerMoveSpeed * dt;
                    playerLocalPos.x = Mathf.Clamp(playerLocalPos.x, -340f, 340f);
                    playerLocalPos.y = Mathf.Clamp(playerLocalPos.y, -195f, 45f);
                    if (playerRt != null) playerRt.anchoredPosition = playerLocalPos;

                    if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                        classroomPlayerAvatar?.SetFacing(2, move.x < 0f, classroomPlayerAvatar.CurrentFacing == 2 ? 1 : 0);
                    else
                        classroomPlayerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false, 0);
                    classroomPlayerAvatar?.TickWalk(dt, 9f);
                }
                else
                {
                    classroomPlayerAvatar?.ResetIdle();
                }

                UpdateBoardProximityUi();

                if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.R))
                {
                    if (nearestClassmate != null) TalkToClassmate(nearestClassmate);
                    else SetTransientPrompt("Hãy lại gần một bạn học rồi nhấn [T] hoặc Click để trò chuyện!");
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    if (nearChalkboard) EnterFirstPersonBoard();
                    else if (nearestClassmate != null) TalkToClassmate(nearestClassmate);
                }
            }
            else if (phase == Phase.FirstPersonBoard && !answeredCurrentBoard)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SubmitBoardAnswer(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SubmitBoardAnswer(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SubmitBoardAnswer(2);
                else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SubmitBoardAnswer(3);
            }
        }

        void UpdateBoardProximityUi()
        {
            float dist = Vector2.Distance(playerLocalPos, BoardTargetPos);
            nearChalkboard = dist <= BoardTriggerRadius;
            nearestClassmate = MinigameClassroomKit.FindNearestSeat(
                classroomSeats, playerLocalPos, ClassroomRootHeight, ClassmateTalkRadius);

            if (boardZoneHighlight != null)
            {
                var img = boardZoneHighlight.GetComponent<Image>();
                if (img != null)
                    img.color = nearChalkboard ? new Color(0.28f, 0.88f, 0.44f, 0.52f) : new Color(1f, 0.84f, 0.22f, 0.30f);
            }
            if (walkBoardPromptText != null)
            {
                if (Time.unscaledTime < transientPromptUntil && !string.IsNullOrEmpty(transientPromptText))
                {
                    walkBoardPromptText.text = transientPromptText;
                    walkBoardPromptText.color = new Color(0.20f, 0.22f, 0.36f, 1f);
                }
                else if (nearChalkboard)
                {
                    walkBoardPromptText.text = "<b>[OK] Đã tới trước bảng! Nhấn [E] để viết bài (góc nhìn thứ 1)</b> · [T] trò chuyện bạn kế bên";
                    walkBoardPromptText.color = new Color(0.10f, 0.46f, 0.22f, 1f);
                }
                else if (nearestClassmate != null)
                {
                    walkBoardPromptText.text = $"Bạn {nearestClassmate.displayName} ngồi kế bên: [E]/[T] hoặc Click để trò chuyện · [WASD] lên bục bảng";
                    walkBoardPromptText.color = new Color(0.22f, 0.30f, 0.48f, 1f);
                }
                else
                {
                    walkBoardPromptText.text = "Dùng [WASD / Mũi tên] đi lên vùng Bục bảng vàng rồi nhấn [E]! · Lại gần bạn học nhấn [T]/Click để trò chuyện";
                    walkBoardPromptText.color = UiTheme.WoodBrown;
                }
            }
        }

        void SetTransientPrompt(string text, float duration = 1.8f)
        {
            transientPromptText = text ?? "";
            transientPromptUntil = Time.unscaledTime + Mathf.Max(0.1f, duration);
        }

        void OnClassmateSeatClicked(MinigameClassroomKit.ClassroomSeat seat)
        {
            if (!IsRunning || phase != Phase.Classroom || seat == null) return;
            float d = Vector2.Distance(playerLocalPos, MinigameClassroomKit.GetSeatLocalCenter(seat, ClassroomRootHeight));
            if (d <= ClassmateTalkRadius)
                TalkToClassmate(seat);
            else
                SetTransientPrompt($"Bạn {seat.displayName} ở xa quá — lại gần rồi nhấn [T] hoặc Click nhé!");
        }

        void TalkToClassmate(MinigameClassroomKit.ClassroomSeat seat)
        {
            if (seat == null) return;
            string line = MinigameClassroomKit.TalkToSeat(
                seat, uiBodyBold, new Color(0.16f, 0.28f, 0.44f, 0.96f), 3.0f);
            if (!string.IsNullOrEmpty(line))
                SetTransientPrompt($"Bạn {seat.displayName}: \"{line}\"", 2.8f);
        }

        void HandleGoToBoardAction()
        {
            if (phase != Phase.Classroom) return;
            playerLocalPos = BoardTargetPos;
            if (playerRt != null) playerRt.anchoredPosition = playerLocalPos;
            nearChalkboard = true;
            EnterFirstPersonBoard();
        }

        void SubmitBoardAnswer(int chosenIdx)
        {
            if (phase != Phase.FirstPersonBoard || answeredCurrentBoard || selectedCourse == null) return;
            answeredCurrentBoard = true;
            for (int i = 0; i < choiceButtons.Length; i++)
                choiceButtons[i].interactable = false;

            bool correct = chosenIdx == selectedCourse.correctIndex;
            if (boardSolutionText != null)
            {
                boardSolutionText.text = correct
                    ? $"[ĐÚNG] {selectedCourse.chalkSolution}"
                    : $"[SAI] Đáp án: {selectedCourse.chalkSolution}";
                boardSolutionText.color = correct
                    ? new Color(0.56f, 0.98f, 0.68f, 1f)
                    : new Color(1f, 0.56f, 0.52f, 1f);
            }

            FinishClass(won: correct);
        }

        void FinishClass(bool won)
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            int currentDay = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);

            if (won)
            {
                if (slot != null && selectedCourse != null)
                {
                    slot.MarkCourseStudied(selectedCourse.courseId, currentDay);
                    GameSession.Instance?.SaveCurrentSlot();
                }

                const int bonusKnow = 10;
                const float bonusSan = 10f;
                pendingResult = MinigameResult.Success(q.questId,
                    $"Giải đúng bài môn {selectedCourse?.courseName}! +40 Kiến thức, +10 Tinh thần!",
                    bonusKnowledge: bonusKnow,
                    bonusSanity: bonusSan);

                shell.ShowResult("RANK S", new Color(0.86f, 0.52f, 0.06f, 1f), "GIẢI BÀI TRÊN BẢNG XUẤT SẮC!",
                    $"Môn: <b>{selectedCourse?.courseCode} · {selectedCourse?.courseName}</b>\n" +
                    $"Lời giải phấn trắng: <i>{selectedCourse?.chalkSolution}</i>\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardKnowledge + bonusKnow} Kiến thức</b> · <b>+{bonusSan:0} Tinh thần</b> (Môn này hồi sau 1 ngày)",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                PlayerStatsManager.EnsureInstance().AddKnowledge(-10, "Làm sai bài trên bảng");
                pendingResult = MinigameResult.Failure(q.questId,
                    $"Làm sai bài môn {selectedCourse?.courseName} (-10 Kiến thức)!");

                shell.ShowResult("SAI RỒI", new Color(0.58f, 0.24f, 0.20f, 1f), "VIẾT BẢNG CHƯA ĐÚNG (-10 KIẾN THỨC)",
                    $"Môn: <b>{selectedCourse?.courseCode} · {selectedCourse?.courseName}</b>\n" +
                    $"Đáp án đúng: <i>{selectedCourse?.chalkSolution}</i>\n" +
                    $"Bị trừ <b>-10 Kiến thức</b>. Ôn lại bài rồi lên bảng lại nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            transientPromptText = "";
            transientPromptUntil = 0f;
            nearestClassmate = null;
            for (int i = 0; i < classroomSeats.Count; i++)
                classroomSeats[i]?.student?.HideSpeechTag();
            if (shell != null) shell.HideAll();
        }
    }
}
