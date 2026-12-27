using System.Collections.Generic;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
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
    /// RQ-03: Lớp học KHTN — Full-Bleed 1120x700 4-phase lecture experience styled after Chapter 1 Tòa B &amp; B204:
    /// 1) Tòa B style campus corridor with 4 clean doors (no spoiler signs above doors), 6 strolling NPCs with shadows,
    ///    and real Smartphone Timetable integration ([P] / Phone icon) that keeps reminder bubble until phone opens.
    /// 2) Cinematic B204 classroom cutscene with letterbox bars, smooth camera pan &amp; zoom, 4 custom animated lecturers
    ///    walking &amp; pointing on the podium, 6 composite seated-at-desk sprites (matching player hero), and classmate reaction.
    /// 3) Interactive classroom where player can raise hand ([E]) or walk around ([WASD]) and chat with classmates.
    /// 4) First-person close-up chalkboard with 6 random course questions, chalk hand animation, 50/50 help &amp; AI button.
    /// </summary>
    public sealed class RQ03_LectureQteMinigame : MinigameBase
    {
        const float StageW = 1120f;
        const float StageH = 700f;
        const float PlayerMoveSpeed = 275f;
        const float BoardTriggerRadius = 118f;
        const int ExercisesPerSession = 6;
        const int HallwayNpcCount = 6;
        const int DeskRowCount = 3;
        const int DeskColCount = 4;
        const int PlayerSeatIndex = 5; // row 1, col 1 (aisle-side seat)

        static readonly Vector2 BoardTargetPos = new Vector2(0f, 102f);

        static readonly string[] TeacherLifeLessons =
        {
            "Sáng nay thầy cũng kẹt trên chuyến VinBus 08 Thủ Đức. Đời sinh viên vất vả vậy đó, nhưng sau này nhìn lại là kỷ niệm đẹp nhất!",
            "Các em đừng đợi sát ngày thi mới thức trắng đêm ôn bài nha, giữ sức khỏe và học đều từng tuần mới đi đường dài được.",
            "Lập trình hay làm toán mà gặp lỗi thì hít thở sâu rồi gỡ từng bước, tuyệt đối đừng nản hay chép bài của bạn cho xong chuyện.",
            "Thầy khuyên thật: hãy quý những người bạn cùng ngồi học ở thư viện với mình, nhiều người trong số họ sẽ đi cùng các em rất xa.",
            "Kiến thức trên lớp là nền tảng, nhưng cách các em tự tìm tài liệu, đặt câu hỏi và giải quyết vấn đề mới giúp các em vững nghề.",
            "Lúc còn sinh viên thầy cũng từng rớt một môn đại cương, buồn mất mấy ngày rồi đứng dậy học lại từ đầu. Quan trọng là đừng bỏ cuộc!",
            "Đừng chỉ cắm đầu vào màn hình cả ngày, chiều nhớ ra sân vận động chạy bộ hay đánh cầu lông với bạn cho đầu óc tỉnh táo nha.",
            "Làm đồ án nhóm thì chịu khó lắng nghe nhau chút; sau này đi làm công ty cũng giống hệt như quản lý một đồ án lớn vậy đó.",
            "Mỗi ngày tiến bộ hơn hôm qua một chút thôi — giải trọn vẹn một bài tập nhỏ cũng là chiến thắng rồi.",
            "Ở KHTN đề thi có thể khó, nhưng đề khó mới rèn cho các em bản lĩnh bình tĩnh trước mọi bài toán thực tế ngoài kia!"
        };

        static readonly string[] ClassmateReactions =
        {
            "Thầy lại kể chuyện thời sinh viên rồi kìa haha!",
            "Nghe thấm thật sự luôn á, cố lên nha bồ!",
            "Mình ghi chép lại câu của thầy liền luôn!",
            "Chuẩn luôn, hồi sáng mình cũng suýt trễ xe 08!"
        };

        enum Phase { CoursePicker, ClassroomCutscene, Classroom, FirstPersonBoard, Result }

        sealed class CoursePanelDoor
        {
            public CourseSpec spec;
            public string roomCode;
            public bool isScheduledRoom;
            public MinigameHallwayKit.DoorUi door;
            public Vector2 interactPos;
        }

        sealed class StrollingNpc
        {
            public UiLayeredCharacterAvatar avatar;
            public RectTransform rect;
            public float y;
            public float minX;
            public float maxX;
            public float speed;
            public float pauseTimer;
            public bool movingLeft;
        }

        sealed class LecturerPack
        {
            public string slug;
            public string displayName;
            public Sprite idle;
            public Sprite talk;
            public Sprite point;
            public Sprite welcome;
            public readonly Sprite[] walk = new Sprite[4];

            public bool HasAll => idle != null && walk[0] != null;
        }

        sealed class ClassroomDeskSlot
        {
            public RectTransform root;
            public Image spriteImage;
            public GameObject seatHighlightGo;
            public Vector2 centerPos;
            public string displayName;
            public string[] chatLines;
            public int chatCursor;
            public int variantIndex;
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        Sprite greenBtnSprite;
        Sprite woodBtnSprite;
        Sprite roundedSpCache;
        Sprite shadowSpCache;
        TMP_FontAsset uiDisplayBold;
        TMP_FontAsset uiBodyFont;
        TMP_FontAsset uiBodyBold;

        static string enteredBuildingContext;
        static CourseSpec pendingDirectClassroomCourse;
        public static void SetEnteredBuildingContext(string buildingLabel)
        {
            enteredBuildingContext = buildingLabel ?? "";
            pendingDirectClassroomCourse = null;
        }
        public static void SetDirectClassroomEntry(string buildingLabel, CourseSpec course)
        {
            enteredBuildingContext = buildingLabel ?? "";
            pendingDirectClassroomCourse = course;
        }

        // Corner Minimal HUD (always unscaled on top of stage)
        GameObject hudStatusPillGo;
        TextMeshProUGUI hudStatusPillText;

        // Phase 1: Tòa B Style Hallway (4 spacious doors, 6 strolling NPCs with shadows, Smartphone Timetable)
        GameObject pickerPanel;
        RectTransform hallwayWalkArea;
        readonly List<CoursePanelDoor> pickerDoors = new List<CoursePanelDoor>(4);
        readonly List<StrollingNpc> hallwayNpcs = new List<StrollingNpc>(HallwayNpcCount);
        UiLayeredCharacterAvatar pickerPlayerAvatar;
        RectTransform pickerPlayerRt;
        Vector2 pickerPlayerPos;
        int nearestPickerDoor = -1;

        GameObject pickerDoorBubbleGo;
        RectTransform pickerDoorBubbleRt;
        TextMeshProUGUI pickerDoorBubbleTxt;

        GameObject phoneReminderBubbleGo;
        RectTransform phoneReminderBubbleRt;
        TextMeshProUGUI phoneReminderBubbleTxt;
        bool phoneOpenedInHallway;

        Button phoneHudBtn;
        GameObject phoneUnreadDotGo;
        PhoneOverlayUI cachedPhoneOverlay;
        GameObject fallbackPhoneModalGo;
        TextMeshProUGUI fallbackPhoneBodyTxt;

        CourseSpec todayScheduledSpec;
        bool pickerWrongBuilding;
        string pickerWrongBuildingMsg = "";
        string pickerFloorLabel = "TẦNG 1 · TÒA B";
        TextMeshProUGUI wallFloorSignTxt;

        const float PickerHalfWidth = 465f;
        const float PickerMinY = -168f;
        const float PickerMaxY = 128f;
        static readonly float[] HallwayDoorXs = { -335f, -112f, 112f, 335f };
        const float HallwayDoorY = 148f;
        const float PickerInteractDist = 116f;
        static readonly Vector2 ExitMatPos = new Vector2(-445f, -68f);

        // Phase 2 & 3: B204 Classroom + Camera Rig + Letterbox + 4 Animated Lecturers + 6 Seated Desks
        GameObject classroomPanel;
        RectTransform classroomCameraRig;
        float camCurrentScale = 1f;
        Vector2 camCurrentPos = Vector2.zero;
        float letterboxProgress;
        RectTransform letterboxTopRt;
        RectTransform letterboxBotRt;

        TextMeshProUGUI lectureRoomHeaderText;
        RectTransform boardZoneHighlight;
        UiLayeredCharacterAvatar classroomPlayerAvatar;
        RectTransform playerRt;
        Image lecturerImg;
        RectTransform lecturerRt;
        UiLayeredCharacterAvatar fallbackLecturerAvatar;

        readonly List<LecturerPack> lecturerPacks = new List<LecturerPack>(4);
        int activeLecturerIndex;
        float lecturerAnimTimer;
        float lecturerWalkX = -255f;

        readonly Sprite[] deskSeatedSprites = new Sprite[6];
        Sprite deskEmptySprite;
        readonly List<ClassroomDeskSlot> classroomDesks = new List<ClassroomDeskSlot>(DeskRowCount * DeskColCount);
        ClassroomDeskSlot neighborDesk;
        ClassroomDeskSlot nearestDesk;

        static readonly float[] DeskColumnXs = { -335f, -155f, 155f, 335f };
        static readonly float[] DeskRowYs = { 18f, -116f, -250f };
        const float DeskInteractRadius = 152f;

        GameObject classroomSpeechBubbleGo;
        RectTransform classroomSpeechBubbleRt;
        TextMeshProUGUI classroomSpeechBubbleTxt;
        float classroomBubbleHideAt;

        GameObject cutsceneSkipBtnGo;
        GameObject raiseHandBtnGo;
        Button interactBoardButton;

        Vector2 playerLocalPos;
        Vector2 playerSeatWalkPos;
        bool isSeated;
        bool nearChalkboard;

        // Cutscene timeline state
        float cutsceneTimer;
        int cutsceneBeat = -1;
        bool cutsceneReachedAisle;
        bool cutsceneSatDown;
        string cutsceneLesson = "";
        string cutsceneReaction = "";
        static readonly Vector2 ClassroomDoorStartPos = new Vector2(0f, -296f);
        static readonly Vector2 ClassroomAisleTurnPos = new Vector2(0f, -124f);

        // Phase 4: First-Person Close-up Chalkboard (6 questions, no timer)
        GameObject firstPersonBoardPanel;
        Sprite boardCloseupBgSp;
        Sprite chalkHandSp;
        Sprite aiStarSp;
        TextMeshProUGUI boardSubjectTitleText;
        TextMeshProUGUI boardStreakText;
        TextMeshProUGUI boardQuestionText;
        TextMeshProUGUI boardSolutionText;
        readonly Image[] progressDots = new Image[ExercisesPerSession];
        readonly Button[] choiceButtons = new Button[4];
        readonly TextMeshProUGUI[] choiceTexts = new TextMeshProUGUI[4];
        readonly Image[] choiceBorders = new Image[4];

        RectTransform chalkHandRt;
        Image chalkDustImg;
        bool handAnimating;
        float handAnimTimer;
        Vector2 handAnimTarget;
        readonly Vector2 handHomePos = new Vector2(1116f, -2f);

        Button friendHintButton;
        TextMeshProUGUI friendHintLabel;
        GameObject friendWhisperBubbleGo;
        TextMeshProUGUI friendWhisperTxt;
        float friendWhisperHideAt;
        bool friendHintUsedThisSession;

        Button aiSolveButton;
        Image aiSolveBg;
        TextMeshProUGUI aiSolveLabel;
        bool aiUsedThisSession;

        // Quiz / Session tracking
        CourseExercise[] sessionExercises = System.Array.Empty<CourseExercise>();
        int currentExerciseIndex;
        int exercisesSolved;
        int exercisesAttempted;
        int currentStreak;
        int bestStreak;
        readonly int[] questionResults = new int[ExercisesPerSession];
        bool answeredCurrentBoard;
        bool pendingBoardAdvance;
        bool boardAdvanceToFinish;
        float boardAdvanceAt;

        Phase phase;
        CourseSpec selectedCourse;
        MinigameResult pendingResult;

        static readonly string[] ClassroomSeatNames =
        {
            "Hùng", "Mai", "Khoa", "Linh",
            "Nam", "Bạn", "Thảo", "Ngọc",
            "Dũng", "Hân", "Bảo", "My"
        };

        public bool IsFirstPersonBoardActive => phase == Phase.FirstPersonBoard;
        public bool HasVisiblePeople =>
            pickerPlayerAvatar != null && classroomPlayerAvatar != null
            && (HasLoadedLecturers() || fallbackLecturerAvatar != null)
            && (appearanceCatalog == null
                || (pickerPlayerAvatar.HasValidSprites
                    && classroomPlayerAvatar.HasValidSprites
                    && (HasLoadedLecturers() || (fallbackLecturerAvatar != null && fallbackLecturerAvatar.HasValidSprites))));

        bool HasLoadedLecturers()
        {
            for (int i = 0; i < lecturerPacks.Count; i++)
                if (lecturerPacks[i].HasAll) return true;
            return false;
        }

        public void BuildStage(
            Transform canvasRoot,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite chalkboardSp, Sprite lecturerSp, Sprite[] laneArrowSprites, Sprite hitPadSp, Sprite roundedSp,
            Sprite shadowSp = null)
        {
            BuildStage(canvasRoot, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                chalkboardSp, lecturerSp, laneArrowSprites, hitPadSp, roundedSp, catalog, shadowSp);
        }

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
            roundedSpCache = roundedSp;
            shadowSpCache = shadowSp;
            uiDisplayBold = displayBold;
            uiBodyFont = bodyFont;
            uiBodyBold = bodyBold;

            LoadCustomLectureAssets(chalkboardSp);

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ03_LectureQTE",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(StageW, StageH));
            shell.SetFullBleedMode(true);
            shell.StageBackground.color = new Color(0.14f, 0.17f, 0.22f, 1f);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            BuildCoursePickerPanel(stage, roundedSp, shadowSp);
            BuildClassroomPanel(stage, roundedSp, shadowSp);
            BuildFirstPersonBoardPanel(stage, roundedSp);
            BuildCornerHud(stage, roundedSp);

            pickerPanel.SetActive(true);
            classroomPanel.SetActive(false);
            firstPersonBoardPanel.SetActive(false);
        }

        void LoadCustomLectureAssets(Sprite fallbackChalkboard)
        {
            lecturerPacks.Clear();
            string[] slugs = { "dang", "dung", "hai", "mat" };
            string[] names = { "Thầy Đăng", "Thầy Dũng", "Thầy Hải", "Thầy Mát" };
            for (int i = 0; i < slugs.Length; i++)
            {
                string prefix = $"Minigames/Lecture/Lecturers/lecturer-{slugs[i]}";
                var pack = new LecturerPack
                {
                    slug = slugs[i],
                    displayName = names[i],
                    idle = Resources.Load<Sprite>($"{prefix}-idle"),
                    talk = Resources.Load<Sprite>($"{prefix}-talk"),
                    point = Resources.Load<Sprite>($"{prefix}-point"),
                    welcome = Resources.Load<Sprite>($"{prefix}-welcome")
                };
                for (int w = 0; w < 4; w++)
                    pack.walk[w] = Resources.Load<Sprite>($"{prefix}-walk{w}");
                if (pack.HasAll)
                    lecturerPacks.Add(pack);
            }

            for (int i = 0; i < deskSeatedSprites.Length; i++)
                deskSeatedSprites[i] = Resources.Load<Sprite>($"Minigames/Lecture/Desks/desk-seated-{i}");
            deskEmptySprite = Resources.Load<Sprite>("Minigames/Lecture/Desks/desk-empty");

            boardCloseupBgSp = Resources.Load<Sprite>("Minigames/Lecture/chalkboard-closeup-bg") ?? fallbackChalkboard;
            chalkHandSp = Resources.Load<Sprite>("Minigames/Lecture/chalk-hand");
            aiStarSp = Resources.Load<Sprite>("Minigames/Lecture/icon-ai-star");
        }

        void BuildCornerHud(RectTransform stage, Sprite roundedSp)
        {
            var statusPill = UiFactory.CreatePanel("CornerStatusPill", stage, new Color(0.08f, 0.12f, 0.18f, 0.88f), roundedSp, false);
            hudStatusPillGo = statusPill.gameObject;
            var sRt = statusPill.rectTransform;
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(0f, 1f);
            sRt.anchoredPosition = new Vector2(14f, -12f);
            sRt.sizeDelta = new Vector2(315f, 34f);

            hudStatusPillText = UiFactory.CreateText("StatusTxt", statusPill.transform, "Hành lang giảng đường",
                uiBodyBold, 13f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(hudStatusPillText.rectTransform, 10f, 2f, 10f, 2f);
            hudStatusPillText.textWrappingMode = TextWrappingModes.NoWrap;
            hudStatusPillText.overflowMode = TextOverflowModes.Ellipsis;
            hudStatusPillText.enableAutoSizing = true;
            hudStatusPillText.fontSizeMin = 9.5f;
            hudStatusPillText.fontSizeMax = 13f;

            var escBtn = UiFactory.CreateCozyButton("BtnEsc", stage, "Esc",
                uiBodyBold, woodBtnSprite, UiTheme.InkOnWood, out _, 13.5f, 1.3f, true);
            var eRt = escBtn.GetComponent<RectTransform>();
            eRt.anchorMin = eRt.anchorMax = eRt.pivot = new Vector2(1f, 1f);
            eRt.anchoredPosition = new Vector2(-14f, -12f);
            eRt.sizeDelta = new Vector2(64f, 34f);
            escBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });
        }

        // --- Phase 1: Tòa B Style Hallway + Smartphone Integration ---

        void BuildCoursePickerPanel(Transform stage, Sprite roundedSp, Sprite shadowSp)
        {
            var rootGo = new GameObject("CoursePickerHallwayPanel", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            var rootRt = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(rootRt);
            pickerPanel = rootGo;

            // 1. Outdoor Campus Vista below the balcony (matching Tòa B screenshot!)
            var grassTex = Resources.Load<Texture2D>("Minigames/Lecture/vista-grass");
            var grassRaw = MinigameHallwayKit.CreateTiledRaw("VistaGrass", rootGo.transform, grassTex,
                new Color(0.84f, 0.90f, 0.78f, 1f), 96f, 96f, stretchY: false);
            grassRaw.rectTransform.anchorMin = Vector2.zero;
            grassRaw.rectTransform.anchorMax = new Vector2(1f, 0.16f);
            grassRaw.rectTransform.offsetMin = Vector2.zero;
            grassRaw.rectTransform.offsetMax = Vector2.zero;

            var courtyardTex = Resources.Load<Texture2D>("Minigames/Lecture/vista-courtyard-tile");
            var walkRaw = MinigameHallwayKit.CreateTiledRaw("VistaCourtyard", rootGo.transform, courtyardTex,
                new Color(0.90f, 0.88f, 0.82f, 1f), 64f, 64f, stretchY: false);
            walkRaw.rectTransform.anchorMin = new Vector2(0f, 0.06f);
            walkRaw.rectTransform.anchorMax = new Vector2(1f, 0.155f);
            walkRaw.rectTransform.offsetMin = Vector2.zero;
            walkRaw.rectTransform.offsetMax = Vector2.zero;

            var treeSp = Resources.Load<Sprite>("Minigames/Lecture/vista-tree");
            if (treeSp != null)
            {
                float[] treeXs = { -405f, -135f, 135f, 405f };
                for (int i = 0; i < treeXs.Length; i++)
                {
                    var tr = UiFactory.CreatePanel($"VistaTree_{i}", rootGo.transform,
                        new Color(0.88f, 0.94f, 0.86f, 0.96f), treeSp, false);
                    tr.preserveAspect = true;
                    tr.rectTransform.anchorMin = tr.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                    tr.rectTransform.pivot = new Vector2(0.5f, 0f);
                    tr.rectTransform.anchoredPosition = new Vector2(treeXs[i], -62f);
                    tr.rectTransform.sizeDelta = new Vector2(142f, 148f);
                }
            }

            // 2. Wide cream tile corridor floor matching Tòa B exact tile scale (~5.4 large tiles tall)
            var floorRaw = MinigameHallwayKit.CreateTiledRaw("TiledHallwayFloor", rootGo.transform,
                MinigameHallwayKit.FloorTexture, Color.white, 130f, 130f, stretchY: false);
            floorRaw.rectTransform.anchorMin = new Vector2(0f, 0.198f);
            floorRaw.rectTransform.anchorMax = new Vector2(1f, 0.73f);
            floorRaw.rectTransform.offsetMin = Vector2.zero;
            floorRaw.rectTransform.offsetMax = Vector2.zero;
            if (MinigameHallwayKit.FloorTexture == null)
                floorRaw.color = new Color(0.88f, 0.84f, 0.75f, 1f);

            // 3. Sleek Tòa B North Wall (73% .. 97.5%) & roof trim
            var wallRaw = MinigameHallwayKit.CreateTiledRaw("NorthWall", rootGo.transform,
                MinigameHallwayKit.WallTexture, Color.white, 108f, 108f, stretchY: true);
            wallRaw.rectTransform.anchorMin = new Vector2(0f, 0.73f);
            wallRaw.rectTransform.anchorMax = new Vector2(1f, 0.975f);
            wallRaw.rectTransform.offsetMin = Vector2.zero;
            wallRaw.rectTransform.offsetMax = Vector2.zero;
            if (MinigameHallwayKit.WallTexture == null)
                wallRaw.color = new Color(0.94f, 0.90f, 0.82f, 1f);

            var topTrim = UiFactory.CreatePanel("RoofTrim", rootGo.transform, new Color(0.24f, 0.21f, 0.19f, 1f), null, false);
            topTrim.rectTransform.anchorMin = new Vector2(0f, 0.975f);
            topTrim.rectTransform.anchorMax = Vector2.one;
            topTrim.rectTransform.offsetMin = Vector2.zero;
            topTrim.rectTransform.offsetMax = Vector2.zero;

            var baseboard = UiFactory.CreatePanel("Baseboard", rootGo.transform, new Color(0.42f, 0.29f, 0.18f, 1f), null, false);
            baseboard.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            baseboard.rectTransform.anchorMax = new Vector2(1f, 0.734f);
            baseboard.rectTransform.offsetMin = Vector2.zero;
            baseboard.rectTransform.offsetMax = Vector2.zero;

            // 4. Open Tòa B Balcony Railing (contains both open white railing slats + warm orange balcony wall!)
            var railingRaw = MinigameHallwayKit.CreateTiledRaw("BalconyRailing", rootGo.transform,
                MinigameHallwayKit.RailingTexture, Color.white, 112f, 112f, stretchY: true);
            railingRaw.rectTransform.anchorMin = new Vector2(0f, 0.135f);
            railingRaw.rectTransform.anchorMax = new Vector2(1f, 0.242f);
            railingRaw.rectTransform.offsetMin = Vector2.zero;
            railingRaw.rectTransform.offsetMax = Vector2.zero;

            // 5. Left Floor Plaque on wall & Exit Wooden Mat on left floor (matching Tòa B screenshot!)
            var wallSignBg = UiFactory.CreatePanel("HallwayFloorPlaque", rootGo.transform,
                new Color(0.11f, 0.23f, 0.41f, 0.96f), roundedSp, false);
            wallSignBg.rectTransform.anchorMin = wallSignBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            wallSignBg.rectTransform.anchoredPosition = new Vector2(-446f, 238f);
            wallSignBg.rectTransform.sizeDelta = new Vector2(118f, 28f);
            wallFloorSignTxt = UiFactory.CreateText("WallSignTxt", wallSignBg.transform, "TẦNG 1 · TÒA B",
                uiDisplayBold, 12f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(wallFloorSignTxt.rectTransform, 4f, 2f, 4f, 2f);
            wallFloorSignTxt.enableAutoSizing = true;
            wallFloorSignTxt.fontSizeMin = 9f;
            wallFloorSignTxt.fontSizeMax = 12.5f;

            var exitMatImg = UiFactory.CreatePanel("BtnHallwayExitMat", rootGo.transform,
                new Color(0.74f, 0.43f, 0.21f, 1f), roundedSp, true);
            var exRt = exitMatImg.rectTransform;
            exRt.anchorMin = exRt.anchorMax = new Vector2(0.5f, 0.5f);
            exRt.anchoredPosition = ExitMatPos;
            exRt.sizeDelta = new Vector2(98f, 38f);
            var exOutline = exitMatImg.gameObject.AddComponent<Outline>();
            exOutline.effectColor = new Color(0.32f, 0.17f, 0.08f, 0.95f);
            exOutline.effectDistance = new Vector2(2f, -2f);
            var exitMatBtn = exitMatImg.gameObject.AddComponent<Button>();
            exitMatBtn.targetGraphic = exitMatImg;
            exitMatBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });
            var exitMatLbl = UiFactory.CreateText("ExitMatLabel", exitMatImg.transform, "Ra ngoài [E]",
                uiBodyBold, 11.5f, UiTheme.InkOnWood, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(exitMatLbl.rectTransform, 6f, 2f, 6f, 2f);

            // 6. Doors Layer (4 clean, evenly spaced doors — NO extra panels above doors!)
            var doorsGo = new GameObject("ClassroomDoors", typeof(RectTransform));
            doorsGo.transform.SetParent(rootGo.transform, false);
            var doorsLayer = doorsGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(doorsLayer);

            pickerDoors.Clear();
            const float doorW = 114f;
            const float doorH = 186f;
            for (int i = 0; i < 4; i++)
            {
                int slotIdx = i;
                float x = HallwayDoorXs[i];
                var door = MinigameHallwayKit.CreateDoor(
                    doorsLayer,
                    $"CourseDoor_{i}",
                    $"B20{i + 1}",
                    new Vector2(x, HallwayDoorY),
                    new Vector2(doorW, doorH),
                    uiBodyBold,
                    uiBodyBold,
                    roundedSp,
                    () => TryEnterPickerDoor(slotIdx));

                MinigameHallwayKit.SetBadge(door, "", Color.clear, false);
                pickerDoors.Add(new CoursePanelDoor
                {
                    door = door,
                    interactPos = new Vector2(x, PickerMaxY)
                });
            }

            // 7. Walk Area Layer (Player + 6 Ambient Students with shadows + speech bubbles)
            var walkGo = new GameObject("HallwayWalkArea", typeof(RectTransform));
            walkGo.transform.SetParent(rootGo.transform, false);
            hallwayWalkArea = walkGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(hallwayWalkArea);

            hallwayNpcs.Clear();
            for (int i = 0; i < HallwayNpcCount; i++)
            {
                var npcAv = UiLayeredCharacterAvatar.Create(hallwayWalkArea, $"HallwayNpc_{i}", new Vector2(160f, 160f), shadowSp);
                TightenAvatarShadow(npcAv, 160f);
                var npcRt = npcAv.GetComponent<RectTransform>();
                npcRt.anchorMin = npcRt.anchorMax = new Vector2(0.5f, 0.5f);
                npcRt.pivot = new Vector2(0.5f, 0f);
                hallwayNpcs.Add(new StrollingNpc { avatar = npcAv, rect = npcRt });
            }

            pickerPlayerAvatar = UiLayeredCharacterAvatar.Create(hallwayWalkArea, "PickerHallwayPlayer", new Vector2(160f, 160f), shadowSp);
            TightenAvatarShadow(pickerPlayerAvatar, 160f);
            pickerPlayerRt = pickerPlayerAvatar.GetComponent<RectTransform>();
            pickerPlayerRt.anchorMin = pickerPlayerRt.anchorMax = new Vector2(0.5f, 0.5f);
            pickerPlayerRt.pivot = new Vector2(0.5f, 0f);

            // Clean speech bubble popping above nearest door when walking close
            var bImg = UiFactory.CreatePanel("DoorPromptBubble", rootGo.transform,
                Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp, false);
            pickerDoorBubbleRt = bImg.rectTransform;
            pickerDoorBubbleRt.anchorMin = pickerDoorBubbleRt.anchorMax = new Vector2(0.5f, 0.5f);
            pickerDoorBubbleRt.pivot = new Vector2(0.5f, 0f);
            pickerDoorBubbleRt.sizeDelta = new Vector2(184f, 52f);
            pickerDoorBubbleTxt = UiFactory.CreateText("DoorBubbleTxt", bImg.transform, "[E] Vào lớp",
                uiBodyBold, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            pickerDoorBubbleTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            pickerDoorBubbleTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            pickerDoorBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            pickerDoorBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            pickerDoorBubbleTxt.enableAutoSizing = true;
            pickerDoorBubbleTxt.fontSizeMin = 9.5f;
            pickerDoorBubbleTxt.fontSizeMax = 13f;
            pickerDoorBubbleGo = bImg.gameObject;
            pickerDoorBubbleGo.SetActive(false);

            // Persistent Reminder Bubble attached over Player until player opens Smartphone [P]
            var rBubble = UiFactory.CreatePanel("PhoneReminderBubble", rootGo.transform,
                Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp, false);
            phoneReminderBubbleRt = rBubble.rectTransform;
            phoneReminderBubbleRt.anchorMin = phoneReminderBubbleRt.anchorMax = new Vector2(0.5f, 0.5f);
            phoneReminderBubbleRt.pivot = new Vector2(0.5f, 0f);
            phoneReminderBubbleRt.sizeDelta = new Vector2(256f, 66f);
            phoneReminderBubbleTxt = UiFactory.CreateText("ReminderTxt", rBubble.transform,
                "Hôm nay học phòng nào nhỉ?\nMở điện thoại [P] xem TKB!",
                uiBodyBold, 11.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            phoneReminderBubbleTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            phoneReminderBubbleTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            phoneReminderBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            phoneReminderBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            phoneReminderBubbleTxt.enableAutoSizing = true;
            phoneReminderBubbleTxt.fontSizeMin = 9.5f;
            phoneReminderBubbleTxt.fontSizeMax = 12f;
            phoneReminderBubbleGo = rBubble.gameObject;
            phoneReminderBubbleGo.SetActive(false);

            // 8. Bottom-Right Smartphone Button (opens real PhoneOverlayUI Schedule app!)
            var phoneSp = Resources.Load<Sprite>("Minigames/Lecture/icon-phone");
            var phoneImg = UiFactory.CreatePanel("BtnOpenPhoneTkb", rootGo.transform, Color.white, phoneSp, true);
            phoneImg.preserveAspect = true;
            var pBtnRt = phoneImg.rectTransform;
            pBtnRt.anchorMin = pBtnRt.anchorMax = pBtnRt.pivot = new Vector2(1f, 0f);
            pBtnRt.anchoredPosition = new Vector2(-16f, 14f);
            pBtnRt.sizeDelta = new Vector2(56f, 56f);

            phoneHudBtn = phoneImg.gameObject.AddComponent<Button>();
            phoneHudBtn.targetGraphic = phoneImg;
            phoneHudBtn.onClick.AddListener(OpenTimetablePhone);

            var keyTag = UiFactory.CreatePanel("PhoneKeyBadge", phoneImg.transform,
                new Color(0.08f, 0.12f, 0.18f, 0.90f), roundedSp, false);
            keyTag.rectTransform.anchorMin = keyTag.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            keyTag.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            keyTag.rectTransform.anchoredPosition = new Vector2(0f, 2f);
            keyTag.rectTransform.sizeDelta = new Vector2(50f, 18f);
            var keyTxt = UiFactory.CreateText("Txt", keyTag.transform, "TKB [P]", uiBodyBold, 9.5f,
                UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(keyTxt.rectTransform, 2f, 0f, 2f, 0f);

            var redDot = UiFactory.CreatePanel("PhoneUnreadDot", phoneImg.transform,
                new Color(0.90f, 0.20f, 0.18f, 1f), roundedSp, false);
            redDot.rectTransform.anchorMin = redDot.rectTransform.anchorMax = new Vector2(1f, 1f);
            redDot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            redDot.rectTransform.anchoredPosition = new Vector2(-6f, -6f);
            redDot.rectTransform.sizeDelta = new Vector2(18f, 18f);
            var dotTxt = UiFactory.CreateText("Dot", redDot.transform, "!", uiBodyBold, 11f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(dotTxt.rectTransform);
            phoneUnreadDotGo = redDot.gameObject;

            BuildFallbackPhoneOverlay(rootGo.transform, roundedSp);
        }

        void BuildFallbackPhoneOverlay(Transform parent, Sprite roundedSp)
        {
            var dim = UiFactory.CreatePanel("FallbackPhoneModal", parent, new Color(0.03f, 0.04f, 0.07f, 0.58f), null, true);
            UiFactory.StretchFill(dim.rectTransform);

            var frame = UiFactory.CreatePanel("Frame", dim.transform, new Color(0.09f, 0.09f, 0.12f, 1f), roundedSp, true);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            frame.rectTransform.pivot = new Vector2(1f, 0.5f);
            frame.rectTransform.anchoredPosition = new Vector2(-30f, 0f);
            frame.rectTransform.sizeDelta = new Vector2(320f, 520f);

            var screen = UiFactory.CreatePanel("Screen", frame.transform, new Color(0.95f, 0.96f, 0.98f, 1f), roundedSp, false);
            UiFactory.StretchFill(screen.rectTransform, 10f, 10f, 10f, 10f);

            var header = UiFactory.CreatePanel("Header", screen.transform, new Color(0.14f, 0.28f, 0.52f, 1f), null, false);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = Vector2.one;
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.sizeDelta = new Vector2(0f, 48f);
            var hTxt = UiFactory.CreateText("Title", header.transform, "LỊCH HỌC HÔM NAY", uiDisplayBold, 15f,
                Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(hTxt.rectTransform);

            fallbackPhoneBodyTxt = UiFactory.CreateText("Body", screen.transform, "", uiBodyFont, 13.5f,
                new Color(0.13f, 0.14f, 0.18f, 1f), TextAlignmentOptions.TopLeft);
            fallbackPhoneBodyTxt.rectTransform.anchorMin = new Vector2(0.07f, 0.15f);
            fallbackPhoneBodyTxt.rectTransform.anchorMax = new Vector2(0.93f, 0.87f);
            fallbackPhoneBodyTxt.rectTransform.offsetMin = Vector2.zero;
            fallbackPhoneBodyTxt.rectTransform.offsetMax = Vector2.zero;
            fallbackPhoneBodyTxt.lineSpacing = 6f;

            var closeBtn = UiFactory.CreateCozyButton("BtnClosePhone", screen.transform, "Đóng [P / Esc]",
                uiBodyBold, woodBtnSprite, UiTheme.InkOnWood, out _, 13f, 1.3f, true);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 14f);
            cRt.sizeDelta = new Vector2(180f, 36f);
            closeBtn.onClick.AddListener(CloseFallbackPhone);

            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.onClick.AddListener(CloseFallbackPhone);

            fallbackPhoneModalGo = dim.gameObject;
            fallbackPhoneModalGo.SetActive(false);
        }

        // --- Phase 2 & 3: B204 Classroom + Camera Rig + Animated Lecturers + 6 Seated Desks ---

        void BuildClassroomPanel(Transform stage, Sprite roundedSp, Sprite shadowSp)
        {
            classroomPanel = new GameObject("ClassroomViewPanel", typeof(RectTransform));
            classroomPanel.transform.SetParent(stage, false);
            UiFactory.StretchFill(classroomPanel.GetComponent<RectTransform>());

            // Camera Rig wraps the entire B204 room so Cutscene can pan & zoom smoothly!
            var rigGo = new GameObject("ClassroomCameraRig", typeof(RectTransform));
            rigGo.transform.SetParent(classroomPanel.transform, false);
            classroomCameraRig = rigGo.GetComponent<RectTransform>();
            classroomCameraRig.anchorMin = classroomCameraRig.anchorMax = new Vector2(0.5f, 0.5f);
            classroomCameraRig.pivot = new Vector2(0.5f, 0.5f);
            classroomCameraRig.anchoredPosition = Vector2.zero;
            classroomCameraRig.sizeDelta = new Vector2(StageW, StageH);

            // 1. B204 Architecture: Sleek north wall (70.5%..97%), spacious floor (0%..70.5%)
            var baseImg = UiFactory.CreatePanel("ClassroomBase", classroomCameraRig, new Color(0.90f, 0.86f, 0.78f, 1f), null, false);
            UiFactory.StretchFill(baseImg.rectTransform);

            var floorRaw = MinigameHallwayKit.CreateTiledRaw("ClassroomFloor", classroomCameraRig,
                MinigameClassroomKit.FloorTexture, Color.white, 108f, 108f, stretchY: false);
            floorRaw.rectTransform.anchorMin = Vector2.zero;
            floorRaw.rectTransform.anchorMax = new Vector2(1f, 0.705f);
            floorRaw.rectTransform.offsetMin = Vector2.zero;
            floorRaw.rectTransform.offsetMax = Vector2.zero;

            var wallRaw = MinigameHallwayKit.CreateTiledRaw("ClassroomWall", classroomCameraRig,
                MinigameClassroomKit.WallTexture, Color.white, 96f, 96f, stretchY: true);
            wallRaw.rectTransform.anchorMin = new Vector2(0f, 0.705f);
            wallRaw.rectTransform.anchorMax = new Vector2(1f, 0.975f);
            wallRaw.rectTransform.offsetMin = Vector2.zero;
            wallRaw.rectTransform.offsetMax = Vector2.zero;

            var topTrim = UiFactory.CreatePanel("CeilingTrim", classroomCameraRig, new Color(0.24f, 0.20f, 0.17f, 1f), null, false);
            topTrim.rectTransform.anchorMin = new Vector2(0f, 0.975f);
            topTrim.rectTransform.anchorMax = Vector2.one;
            topTrim.rectTransform.offsetMin = Vector2.zero;
            topTrim.rectTransform.offsetMax = Vector2.zero;

            var baseboard = UiFactory.CreatePanel("Baseboard", classroomCameraRig, new Color(0.36f, 0.22f, 0.14f, 0.95f), null, false);
            baseboard.rectTransform.anchorMin = new Vector2(0f, 0.695f);
            baseboard.rectTransform.anchorMax = new Vector2(1f, 0.71f);
            baseboard.rectTransform.offsetMin = Vector2.zero;
            baseboard.rectTransform.offsetMax = Vector2.zero;

            // Bottom center exit mat matching B204 entrance
            var exitMat = UiFactory.CreatePanel("ClassExitMat", classroomCameraRig,
                new Color(0.74f, 0.43f, 0.21f, 0.96f), roundedSp, false);
            exitMat.rectTransform.anchorMin = exitMat.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            exitMat.rectTransform.anchoredPosition = new Vector2(0f, -318f);
            exitMat.rectTransform.sizeDelta = new Vector2(104f, 36f);
            var cmOutline = exitMat.gameObject.AddComponent<Outline>();
            cmOutline.effectColor = new Color(0.32f, 0.17f, 0.08f, 0.95f);
            cmOutline.effectDistance = new Vector2(2f, -2f);
            var cmLbl = UiFactory.CreateText("ClassExitLabel", exitMat.transform, "Ra hành lang",
                uiBodyBold, 11.5f, UiTheme.InkOnWood, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(cmLbl.rectTransform, 6f, 2f, 6f, 2f);

            // 2. B204 Wall Props: 4 Teal Windows, AC, Projector Screen, Clock, Large Chalkboard, Podium
            float[] winXs = { -465f, -315f, 315f, 465f };
            for (int i = 0; i < winXs.Length; i++)
                CreateCenterSprite(classroomCameraRig, $"Window_{i}", MinigameClassroomKit.WindowSprite,
                    new Vector2(winXs[i], 244f), new Vector2(64f, 54f), new Color(0.55f, 0.78f, 0.86f, 1f));

            CreateCenterSprite(classroomCameraRig, "WallACUnit", MinigameClassroomKit.AcUnitSprite,
                new Vector2(-168f, 326f), new Vector2(64f, 28f), new Color(0.86f, 0.88f, 0.90f, 1f));
            CreateCenterSprite(classroomCameraRig, "ProjectorScreen", MinigameClassroomKit.ProjectorSprite,
                new Vector2(218f, 312f), new Vector2(84f, 36f), new Color(0.88f, 0.90f, 0.92f, 1f));

            var clockSp = Resources.Load<Sprite>("Minigames/Classroom/decor-clock");
            if (clockSp != null)
                CreateCenterSprite(classroomCameraRig, "WallClock", clockSp, new Vector2(232f, 242f), new Vector2(46f, 46f), Color.white);

            var boardImg = CreateCenterSprite(classroomCameraRig, "ClassroomChalkboard", MinigameClassroomKit.ChalkboardSprite,
                new Vector2(0f, 236f), new Vector2(360f, 144f), new Color(0.11f, 0.32f, 0.22f, 1f));

            lectureRoomHeaderText = UiFactory.CreateText("BoardRoomTitle", boardImg.transform, "",
                uiDisplayBold, 14f, new Color(0.95f, 0.98f, 0.90f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(lectureRoomHeaderText.rectTransform, 24f, 20f, 24f, 22f);
            lectureRoomHeaderText.enableAutoSizing = true;
            lectureRoomHeaderText.fontSizeMin = 10f;
            lectureRoomHeaderText.fontSizeMax = 14.5f;

            CreateCenterSprite(classroomCameraRig, "LecturePodium", MinigameClassroomKit.PodiumSprite,
                new Vector2(0f, 146f), new Vector2(220f, 48f), new Color(0.55f, 0.36f, 0.20f, 1f));

            // 3. Actor Layers inside Camera Rig
            var actorLayer = new GameObject("ActorLayer", typeof(RectTransform));
            actorLayer.transform.SetParent(classroomCameraRig, false);
            var actorRt = actorLayer.GetComponent<RectTransform>();
            UiFactory.StretchFill(actorRt);

            boardZoneHighlight = UiFactory.CreatePanel("PodiumInteractZone", actorRt,
                new Color(1f, 0.84f, 0.22f, 0.24f), roundedSp, false).rectTransform;
            boardZoneHighlight.anchorMin = boardZoneHighlight.anchorMax = new Vector2(0.5f, 0.5f);
            boardZoneHighlight.anchoredPosition = BoardTargetPos;
            boardZoneHighlight.sizeDelta = new Vector2(168f, 44f);
            var pTag = UiFactory.CreateText("PodiumTag", boardZoneHighlight, "Bục bảng [E]",
                uiBodyBold, 12f, new Color(0.28f, 0.16f, 0.04f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(pTag.rectTransform);

            // Animated Lecturer (with shadow) on Podium
            var lecGo = new GameObject("ClassroomLecturerRig", typeof(RectTransform));
            lecGo.transform.SetParent(actorRt, false);
            lecturerRt = lecGo.GetComponent<RectTransform>();
            lecturerRt.anchorMin = lecturerRt.anchorMax = new Vector2(0.5f, 0.5f);
            lecturerRt.pivot = new Vector2(0.5f, 0f);
            lecturerRt.anchoredPosition = new Vector2(-255f, 108f);
            lecturerRt.sizeDelta = new Vector2(102f, 102f);

            if (shadowSp != null)
            {
                var lSh = UiFactory.CreatePanel("Shadow", lecGo.transform, new Color(0.08f, 0.06f, 0.04f, 0.42f), shadowSp, false);
                lSh.rectTransform.anchorMin = lSh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                lSh.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                lSh.rectTransform.anchoredPosition = new Vector2(0f, 5f);
                lSh.rectTransform.sizeDelta = new Vector2(64f, 18f);
            }

            lecturerImg = UiFactory.CreatePanel("LecturerSprite", lecGo.transform, Color.white, null, false);
            lecturerImg.preserveAspect = true;
            UiFactory.StretchFill(lecturerImg.rectTransform);

            fallbackLecturerAvatar = UiLayeredCharacterAvatar.Create(lecGo.transform, "FallbackLecturer", new Vector2(96f, 114f), null);
            fallbackLecturerAvatar.ApplyProfile(new PlayerProfile
            {
                playerName = "Giảng viên", gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT, eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_TAN, outfitId = GameIds.OUTFIT_KHTN_WHITE
            }, appearanceCatalog);
            fallbackLecturerAvatar.SetFacing(0, false, 0);

            // 12 Composite Student Desks (no overlapping detached legs!)
            BuildClassroomDesks(actorRt, roundedSp);

            // Walking Player Avatar on Classroom Floor (exact 2x integer scale 160x160 of 80x80 for crisp pixels!)
            classroomPlayerAvatar = UiLayeredCharacterAvatar.Create(actorRt, "ClassroomPlayerAvatar", new Vector2(160f, 160f), shadowSp);
            TightenAvatarShadow(classroomPlayerAvatar, 160f);
            playerRt = classroomPlayerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.pivot = new Vector2(0.5f, 0f);
            playerRt.anchoredPosition = ClassroomDoorStartPos;

            // Speech bubble inside Camera Rig so it stays anchored to speaker during camera zoom/pan!
            var cBubbleImg = UiFactory.CreatePanel("ClassroomSpeechBubble", classroomCameraRig,
                Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp, false);
            classroomSpeechBubbleRt = cBubbleImg.rectTransform;
            classroomSpeechBubbleRt.anchorMin = classroomSpeechBubbleRt.anchorMax = new Vector2(0.5f, 0.5f);
            classroomSpeechBubbleRt.pivot = new Vector2(0.5f, 0f);
            classroomSpeechBubbleRt.sizeDelta = new Vector2(266f, 76f);
            classroomSpeechBubbleTxt = UiFactory.CreateText("BubbleText", cBubbleImg.transform, "",
                uiBodyBold, 11.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            classroomSpeechBubbleTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.31f);
            classroomSpeechBubbleTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.90f);
            classroomSpeechBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            classroomSpeechBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            classroomSpeechBubbleTxt.enableAutoSizing = true;
            classroomSpeechBubbleTxt.fontSizeMin = 9f;
            classroomSpeechBubbleTxt.fontSizeMax = 12f;
            classroomSpeechBubbleGo = cBubbleImg.gameObject;
            classroomSpeechBubbleGo.SetActive(false);

            // 4. Letterbox Movie Bars & Overlay Controls OUTSIDE Camera Rig (always screen-locked!)
            var lbTop = UiFactory.CreatePanel("LetterboxTop", classroomPanel.transform, new Color(0.04f, 0.04f, 0.06f, 0.96f), null, false);
            letterboxTopRt = lbTop.rectTransform;
            letterboxTopRt.anchorMin = new Vector2(0f, 1f);
            letterboxTopRt.anchorMax = Vector2.one;
            letterboxTopRt.pivot = new Vector2(0.5f, 1f);
            letterboxTopRt.anchoredPosition = Vector2.zero;
            letterboxTopRt.sizeDelta = new Vector2(0f, 0f);

            var lbBot = UiFactory.CreatePanel("LetterboxBottom", classroomPanel.transform, new Color(0.04f, 0.04f, 0.06f, 0.96f), null, false);
            letterboxBotRt = lbBot.rectTransform;
            letterboxBotRt.anchorMin = Vector2.zero;
            letterboxBotRt.anchorMax = new Vector2(1f, 0f);
            letterboxBotRt.pivot = new Vector2(0.5f, 0f);
            letterboxBotRt.anchoredPosition = Vector2.zero;
            letterboxBotRt.sizeDelta = new Vector2(0f, 0f);

            var skipBtn = UiFactory.CreateCozyButton("BtnSkipCutscene", classroomPanel.transform,
                "Bỏ qua [Space]", uiBodyBold, woodBtnSprite, UiTheme.InkOnWood, out _, 13f, 1.3f, true);
            var skRt = skipBtn.GetComponent<RectTransform>();
            skRt.anchorMin = skRt.anchorMax = skRt.pivot = new Vector2(1f, 0f);
            skRt.anchoredPosition = new Vector2(-14f, 10f);
            skRt.sizeDelta = new Vector2(148f, 34f);
            skipBtn.onClick.AddListener(SkipCutsceneNow);
            cutsceneSkipBtnGo = skipBtn.gameObject;
            cutsceneSkipBtnGo.SetActive(false);

            interactBoardButton = UiFactory.CreateCozyButton("BtnWriteOnBoard", classroomPanel.transform,
                "[E] Giơ tay lên bảng", uiBodyBold, greenBtnSprite, Color.white, out _, 14f, 1.3f, true);
            var ibRt = interactBoardButton.GetComponent<RectTransform>();
            ibRt.anchorMin = ibRt.anchorMax = ibRt.pivot = new Vector2(1f, 0f);
            ibRt.anchoredPosition = new Vector2(-14f, 14f);
            ibRt.sizeDelta = new Vector2(210f, 40f);
            interactBoardButton.onClick.AddListener(HandleGoToBoardAction);
            raiseHandBtnGo = interactBoardButton.gameObject;
            raiseHandBtnGo.SetActive(false);

            classroomPanel.SetActive(false);
        }

        static void TightenAvatarShadow(UiLayeredCharacterAvatar av, float squareSize)
        {
            if (av == null) return;
            var sh = av.transform.Find("Shadow") as RectTransform;
            if (sh == null) return;
            sh.anchoredPosition = new Vector2(0f, squareSize * 0.055f);
            sh.sizeDelta = new Vector2(squareSize * 0.42f, squareSize * 0.115f);
        }

        static Image CreateCenterSprite(Transform parent, string name, Sprite sp, Vector2 pos, Vector2 size, Color fallback)
        {
            var img = UiFactory.CreatePanel(name, parent, sp != null ? Color.white : fallback, sp, false);
            img.preserveAspect = sp != null;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        void BuildClassroomDesks(Transform actorLayer, Sprite roundedSp)
        {
            classroomDesks.Clear();
            int idx = 0;
            for (int r = 0; r < DeskRowCount; r++)
            {
                for (int c = 0; c < DeskColCount; c++)
                {
                    int deskIdx = idx++;
                    Vector2 cPos = new Vector2(DeskColumnXs[c], DeskRowYs[r]);
                    var deskGo = new GameObject($"ClassroomDesk_{r}_{c}", typeof(RectTransform));
                    deskGo.transform.SetParent(actorLayer, false);
                    var dRt = deskGo.GetComponent<RectTransform>();
                    dRt.anchorMin = dRt.anchorMax = new Vector2(0.5f, 0.5f);
                    dRt.pivot = new Vector2(0.5f, 0.5f);
                    dRt.anchoredPosition = cPos;
                    dRt.sizeDelta = new Vector2(150f, 128f);

                    GameObject highlightGo = null;
                    if (deskIdx == PlayerSeatIndex)
                    {
                        var halo = UiFactory.CreatePanel("PlayerSeatHalo", deskGo.transform,
                            new Color(1f, 0.86f, 0.26f, 0.28f), roundedSp, false);
                        UiFactory.StretchFill(halo.rectTransform, 6f, 6f, 6f, 18f);
                        highlightGo = halo.gameObject;
                        highlightGo.SetActive(false);
                    }

                    var dImg = UiFactory.CreatePanel("DeskCompositeSprite", deskGo.transform, Color.white, null, deskIdx != PlayerSeatIndex);
                    dImg.preserveAspect = true;
                    UiFactory.StretchFill(dImg.rectTransform);

                    var slot = new ClassroomDeskSlot
                    {
                        root = dRt,
                        spriteImage = dImg,
                        seatHighlightGo = highlightGo,
                        centerPos = cPos,
                        displayName = ClassroomSeatNames[Mathf.Clamp(deskIdx, 0, ClassroomSeatNames.Length - 1)],
                        chatLines = BuildClassmateChatLines(deskIdx)
                    };

                    if (deskIdx != PlayerSeatIndex)
                    {
                        var btn = deskGo.AddComponent<Button>();
                        btn.targetGraphic = dImg;
                        btn.onClick.AddListener(() => OnClassmateDeskClicked(slot));
                    }
                    else
                    {
                        slot.displayName = "Chỗ của bạn";
                    }

                    classroomDesks.Add(slot);
                }
            }

            if (PlayerSeatIndex >= 0 && PlayerSeatIndex < classroomDesks.Count)
            {
                var pDesk = classroomDesks[PlayerSeatIndex];
                playerSeatWalkPos = new Vector2(pDesk.centerPos.x + 82f, pDesk.centerPos.y - 16f);
                neighborDesk = classroomDesks[PlayerSeatIndex - 1];
            }
        }

        static string[] BuildClassmateChatLines(int seatIndex)
        {
            if (seatIndex == 4)
                return new[]
                {
                    "Lên bảng cứ bình tĩnh làm nhé!",
                    "Bí quá thì nháy mình, mình nhắc 50/50 cho!",
                    "Hôm nay đề cũng vừa sức á!"
                };
            if (seatIndex == 6)
                return new[]
                {
                    "Mình chép công thức kỹ rồi nè!",
                    "Tự tin giơ tay lấy +Kiến thức nha!",
                    "Chút cần mình phụ nhắc bài cứ bấm Hỏi bạn nhé!"
                };
            return (seatIndex % 2 == 0)
                ? new[] { "Nghe giảng chăm ghê ta!", "Lát lên bảng thử sức nha bạn!" }
                : new[] { "Cố lên, mỗi câu đúng được +1 Kiến thức đó!", "Chúc làm bài tốt nha!" };
        }

        // --- Phase 4: First-Person Close-up Chalkboard (kept intact) ---

        void BuildFirstPersonBoardPanel(Transform stage, Sprite roundedSp)
        {
            firstPersonBoardPanel = new GameObject("FirstPersonChalkboardPanel", typeof(RectTransform));
            firstPersonBoardPanel.transform.SetParent(stage, false);
            UiFactory.StretchFill(firstPersonBoardPanel.GetComponent<RectTransform>());

            var boardImg = UiFactory.CreatePanel("FirstPersonBoardBg", firstPersonBoardPanel.transform,
                boardCloseupBgSp != null ? Color.white : new Color(0.10f, 0.28f, 0.19f, 1f), boardCloseupBgSp, false);
            boardImg.preserveAspect = false;
            UiFactory.StretchFill(boardImg.rectTransform);

            var writingArea = new GameObject("BoardWritingArea", typeof(RectTransform));
            writingArea.transform.SetParent(firstPersonBoardPanel.transform, false);
            var wRt = writingArea.GetComponent<RectTransform>();
            wRt.anchorMin = new Vector2(0.075f, 0.18f);
            wRt.anchorMax = new Vector2(0.925f, 0.855f);
            wRt.offsetMin = Vector2.zero;
            wRt.offsetMax = Vector2.zero;

            boardSubjectTitleText = UiFactory.CreateText("BoardSubject", writingArea.transform, "",
                uiDisplayBold, 17.5f, new Color(1f, 0.90f, 0.48f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            boardSubjectTitleText.rectTransform.anchorMin = new Vector2(0.01f, 0.88f);
            boardSubjectTitleText.rectTransform.anchorMax = new Vector2(0.60f, 0.99f);
            boardSubjectTitleText.rectTransform.offsetMin = Vector2.zero;
            boardSubjectTitleText.rectTransform.offsetMax = Vector2.zero;
            boardSubjectTitleText.enableAutoSizing = true;
            boardSubjectTitleText.fontSizeMin = 13f;
            boardSubjectTitleText.fontSizeMax = 18f;

            for (int i = 0; i < ExercisesPerSession; i++)
            {
                var dot = UiFactory.CreatePanel($"ProgressDot_{i}", writingArea.transform,
                    new Color(0.75f, 0.84f, 0.78f, 0.32f), roundedSp, false);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = new Vector2(0.625f + i * 0.036f, 0.935f);
                dot.rectTransform.sizeDelta = new Vector2(18f, 18f);
                progressDots[i] = dot;
            }

            boardStreakText = UiFactory.CreateText("StreakBadge", writingArea.transform, "",
                uiBodyBold, 15f, new Color(0.54f, 0.98f, 0.66f, 1f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            boardStreakText.rectTransform.anchorMin = new Vector2(0.85f, 0.88f);
            boardStreakText.rectTransform.anchorMax = new Vector2(0.99f, 0.99f);
            boardStreakText.rectTransform.offsetMin = Vector2.zero;
            boardStreakText.rectTransform.offsetMax = Vector2.zero;

            var divider = UiFactory.CreatePanel("ChalkDivider", writingArea.transform,
                new Color(0.88f, 0.94f, 0.86f, 0.35f), null, false);
            divider.rectTransform.anchorMin = new Vector2(0.01f, 0.865f);
            divider.rectTransform.anchorMax = new Vector2(0.99f, 0.872f);
            divider.rectTransform.offsetMin = Vector2.zero;
            divider.rectTransform.offsetMax = Vector2.zero;

            boardQuestionText = UiFactory.CreateText("BoardQuestion", writingArea.transform, "",
                uiBodyBold, 21f, new Color(0.96f, 0.98f, 0.93f, 1f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            boardQuestionText.rectTransform.anchorMin = new Vector2(0.02f, 0.57f);
            boardQuestionText.rectTransform.anchorMax = new Vector2(0.98f, 0.84f);
            boardQuestionText.rectTransform.offsetMin = Vector2.zero;
            boardQuestionText.rectTransform.offsetMax = Vector2.zero;
            boardQuestionText.lineSpacing = 6f;
            boardQuestionText.enableAutoSizing = true;
            boardQuestionText.fontSizeMin = 15.5f;
            boardQuestionText.fontSizeMax = 22f;

            boardSolutionText = UiFactory.CreateText("BoardSolution", writingArea.transform, "",
                uiBodyBold, 15.5f, new Color(0.62f, 0.96f, 0.72f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            boardSolutionText.rectTransform.anchorMin = new Vector2(0.02f, 0.45f);
            boardSolutionText.rectTransform.anchorMax = new Vector2(0.98f, 0.56f);
            boardSolutionText.rectTransform.offsetMin = Vector2.zero;
            boardSolutionText.rectTransform.offsetMax = Vector2.zero;
            boardSolutionText.enableAutoSizing = true;
            boardSolutionText.fontSizeMin = 12f;
            boardSolutionText.fontSizeMax = 16f;

            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float xMin = col == 0 ? 0.02f : 0.515f;
                float xMax = col == 0 ? 0.485f : 0.98f;
                float yTop = row == 0 ? 0.42f : 0.21f;
                float yBot = yTop - 0.175f;

                var btnImg = UiFactory.CreatePanel($"BtnChalkChoice_{i}", writingArea.transform,
                    new Color(0.08f, 0.20f, 0.14f, 0.76f), roundedSp, true);
                var bRt = btnImg.rectTransform;
                bRt.anchorMin = new Vector2(xMin, yBot);
                bRt.anchorMax = new Vector2(xMax, yTop);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                var outline = btnImg.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.84f, 0.92f, 0.82f, 0.65f);
                outline.effectDistance = new Vector2(1.8f, -1.8f);

                var btn = btnImg.gameObject.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.18f, 1.15f, 0.95f, 1f);
                colors.pressedColor = new Color(0.88f, 0.96f, 0.88f, 1f);
                colors.disabledColor = new Color(0.55f, 0.58f, 0.56f, 0.68f);
                btn.colors = colors;

                var cTxt = UiFactory.CreateText("ChoiceTxt", btnImg.transform, "", uiBodyBold, 15.5f,
                    new Color(0.96f, 0.98f, 0.94f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                UiFactory.StretchFill(cTxt.rectTransform, 14f, 4f, 12f, 4f);
                cTxt.enableAutoSizing = true;
                cTxt.fontSizeMin = 12f;
                cTxt.fontSizeMax = 16.5f;

                int captured = i;
                btn.onClick.AddListener(() => SubmitBoardAnswer(captured));
                choiceButtons[i] = btn;
                choiceTexts[i] = cTxt;
                choiceBorders[i] = btnImg;
            }

            friendHintButton = UiFactory.CreateCozyButton("BtnFriendHint5050", firstPersonBoardPanel.transform,
                "Hỏi bạn (50/50)", uiBodyBold, woodBtnSprite, UiTheme.InkOnWood, out friendHintLabel, 13f, 1.3f, true);
            var fhRt = friendHintButton.GetComponent<RectTransform>();
            fhRt.anchorMin = fhRt.anchorMax = fhRt.pivot = new Vector2(0f, 0f);
            fhRt.anchoredPosition = new Vector2(16f, 10f);
            fhRt.sizeDelta = new Vector2(168f, 36f);
            friendHintButton.onClick.AddListener(OnClickFriend5050);

            var fwBubble = UiFactory.CreatePanel("FriendWhisperBubble", firstPersonBoardPanel.transform,
                Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp, false);
            fwBubble.rectTransform.anchorMin = fwBubble.rectTransform.anchorMax = fwBubble.rectTransform.pivot = new Vector2(0f, 0f);
            fwBubble.rectTransform.anchoredPosition = new Vector2(18f, 52f);
            fwBubble.rectTransform.sizeDelta = new Vector2(276f, 64f);
            friendWhisperTxt = UiFactory.CreateText("WhisperTxt", fwBubble.transform, "",
                uiBodyBold, 11.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            friendWhisperTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            friendWhisperTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            friendWhisperTxt.rectTransform.offsetMin = Vector2.zero;
            friendWhisperTxt.rectTransform.offsetMax = Vector2.zero;
            friendWhisperBubbleGo = fwBubble.gameObject;
            friendWhisperBubbleGo.SetActive(false);

            var aiBtnGo = new GameObject("BtnUseGeminiAI", typeof(RectTransform));
            aiBtnGo.transform.SetParent(firstPersonBoardPanel.transform, false);
            var aiRt = aiBtnGo.GetComponent<RectTransform>();
            aiRt.anchorMin = aiRt.anchorMax = aiRt.pivot = new Vector2(0f, 0f);
            aiRt.anchoredPosition = new Vector2(194f, 10f);
            aiRt.sizeDelta = new Vector2(74f, 36f);
            var aiBg = aiBtnGo.AddComponent<Image>();
            aiBg.color = new Color(0.11f, 0.16f, 0.25f, 0.94f);
            aiBg.sprite = roundedSp;
            aiSolveBg = aiBg;
            var aiOutline = aiBtnGo.AddComponent<Outline>();
            aiOutline.effectColor = new Color(0.45f, 0.74f, 1f, 0.45f);
            aiOutline.effectDistance = new Vector2(1.2f, -1.2f);

            var starImg = UiFactory.CreatePanel("GeminiLogo", aiBtnGo.transform, Color.white, aiStarSp, false);
            starImg.preserveAspect = true;
            starImg.rectTransform.anchorMin = new Vector2(0.10f, 0.16f);
            starImg.rectTransform.anchorMax = new Vector2(0.48f, 0.84f);
            starImg.rectTransform.offsetMin = Vector2.zero;
            starImg.rectTransform.offsetMax = Vector2.zero;

            aiSolveLabel = UiFactory.CreateText("AiLabel", aiBtnGo.transform, "AI",
                uiBodyBold, 13f, new Color(0.92f, 0.96f, 1f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            aiSolveLabel.rectTransform.anchorMin = new Vector2(0.46f, 0.08f);
            aiSolveLabel.rectTransform.anchorMax = new Vector2(0.94f, 0.92f);
            aiSolveLabel.rectTransform.offsetMin = Vector2.zero;
            aiSolveLabel.rectTransform.offsetMax = Vector2.zero;

            aiSolveButton = aiBtnGo.AddComponent<Button>();
            aiSolveButton.targetGraphic = aiBg;
            aiSolveButton.onClick.AddListener(OnClickUseAi);

            chalkDustImg = UiFactory.CreatePanel("ChalkDustPuff", firstPersonBoardPanel.transform,
                new Color(0.96f, 0.98f, 0.94f, 0f), roundedSp, false);
            chalkDustImg.rectTransform.anchorMin = chalkDustImg.rectTransform.anchorMax = Vector2.zero;
            chalkDustImg.rectTransform.sizeDelta = new Vector2(46f, 46f);
            chalkDustImg.gameObject.SetActive(false);

            var handImg = UiFactory.CreatePanel("ChalkHandFg", firstPersonBoardPanel.transform,
                Color.white, chalkHandSp, false);
            handImg.preserveAspect = true;
            chalkHandRt = handImg.rectTransform;
            chalkHandRt.anchorMin = chalkHandRt.anchorMax = Vector2.zero;
            chalkHandRt.pivot = new Vector2(0.90f, 0.14f);
            chalkHandRt.anchoredPosition = handHomePos;
            chalkHandRt.sizeDelta = new Vector2(165f, 165f);
            handImg.gameObject.SetActive(chalkHandSp != null);

            firstPersonBoardPanel.SetActive(false);
        }

        // --- Public Testing & Verifier Hooks ---

        public void BeginPickerForTesting()
        {
            if (!IsRunning) return;
            shell?.ShowStageOnly();
            BeginPickerPhase();
        }

        public void EnterClassroomForTesting(int courseIndex = 0)
        {
            if (!IsRunning) return;
            CourseSpec pick = ResolveTestCourse(courseIndex);
            shell?.ShowStageOnly();
            BeginNormalClassroom(pick, showInvitation: true);
        }

        public void EnterFirstPersonBoardForTesting()
        {
            if (!IsRunning) return;
            if (selectedCourse == null)
                selectedCourse = ResolveTestCourse(0);
            shell?.ShowStageOnly();
            InitSessionForCourse(selectedCourse);
            EnterFirstPersonBoard();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            EnterFirstPersonBoardForTesting();
            if (selectedCourse != null)
            {
                int total = Mathf.Min(ExercisesPerSession, sessionExercises.Length);
                while (exercisesAttempted < total)
                {
                    var ex = sessionExercises[Mathf.Clamp(currentExerciseIndex, 0, sessionExercises.Length - 1)];
                    SubmitBoardAnswer(ex.correctIndex);
                    if (exercisesAttempted < total)
                    {
                        currentExerciseIndex = exercisesAttempted;
                        pendingBoardAdvance = false;
                        EnterFirstPersonBoard();
                    }
                }
                pendingBoardAdvance = false;
                FinishSession();
            }
            shell?.ConfirmResultForTesting();
        }

        CourseSpec ResolveTestCourse(int courseIndex)
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot != null && slot.registeredCourseIds != null && courseIndex >= 0 && courseIndex < slot.registeredCourseIds.Count)
            {
                var c = CourseCatalog.FindById(slot.registeredCourseIds[courseIndex]);
                if (c != null) return c;
            }
            return CourseCatalog.AllCourses[0];
        }

        // --- Minigame Lifecycle & Avatar Sync ---

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SyncAllAvatars();
            selectedCourse = null;
            answeredCurrentBoard = false;
            pendingBoardAdvance = false;
            aiUsedThisSession = false;
            friendHintUsedThisSession = false;
            phoneOpenedInHallway = false;
            exercisesSolved = 0;
            exercisesAttempted = 0;
            currentExerciseIndex = 0;
            currentStreak = 0;
            bestStreak = 0;
            for (int i = 0; i < ExercisesPerSession; i++) questionResults[i] = 0;
            sessionExercises = System.Array.Empty<CourseExercise>();

            PopulateCoursePicker();
            shell.ShowStageOnly();
            if (pendingDirectClassroomCourse != null)
            {
                var directCourse = pendingDirectClassroomCourse;
                pendingDirectClassroomCourse = null;
                BeginClassroomCutscene(directCourse);
            }
            else
            {
                BeginPickerPhase();
            }
        }

        /// <summary>Matches rq03-seated-desks-sheet layout accurately: 0=MaleBuzz, 1=MaleSoft, 2=FemaleLong, 3=FemaleBob.</summary>
        int ResolvePlayerVariantIndex()
        {
            var p = GameSession.HasInstance ? GameSession.Instance.CurrentSlot?.profile : null;
            if (p == null) return 0;
            if (p.gender == GenderId.Female)
                return p.hairId == GameIds.HAIR_FEMALE_BOB ? 3 : 2;
            return p.hairId == GameIds.HAIR_MALE_SOFT ? 1 : 0;
        }

        void SyncAllAvatars()
        {
            pickerPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            pickerPlayerAvatar?.SetFacing(0, false, 0);

            string[] npcNames = { "Minh", "Hà", "Tuấn", "Linh", "Huy", "Vy" };
            bool[] npcFem = { false, true, false, true, false, true };
            string[] npcHairs = { GameIds.HAIR_MALE_SOFT, GameIds.HAIR_FEMALE_LONG, GameIds.HAIR_MALE_BUZZ, GameIds.HAIR_FEMALE_BOB, GameIds.HAIR_MALE_SOFT, GameIds.HAIR_FEMALE_LONG };
            string[] npcOutfits = { GameIds.OUTFIT_KHTN, GameIds.OUTFIT_KHTN_WHITE, GameIds.OUTFIT_KHTN, GameIds.OUTFIT_KHTN_WHITE, GameIds.OUTFIT_KHTN_WHITE, GameIds.OUTFIT_KHTN };
            string[] npcEyes = { GameIds.EYE_ROUND, GameIds.EYE_GLASSES, GameIds.EYE_ROUND, GameIds.EYE_ROUND, GameIds.EYE_GLASSES, GameIds.EYE_ROUND };
            string[] npcSkins = { GameIds.SKIN_TAN, GameIds.SKIN_LIGHT, GameIds.SKIN_LIGHT, GameIds.SKIN_TAN, GameIds.SKIN_LIGHT, GameIds.SKIN_LIGHT };

            float[] lanes = { 70f, 8f, -72f, 40f, -132f, -28f };
            float[] speeds = { 54f, 62f, 48f, 66f, 56f, 50f };
            float[] minXs = { -420f, -260f, -430f, -60f, -340f, 80f };
            float[] maxXs = { -80f, 220f, 80f, 430f, 180f, 440f };
            float[] startXs = { -310f, -75f, 165f, 340f, -195f, 275f };
            bool[] startLeft = { false, true, false, true, false, true };

            for (int i = 0; i < hallwayNpcs.Count; i++)
            {
                var n = hallwayNpcs[i];
                n.avatar.ApplyProfile(new PlayerProfile
                {
                    playerName = npcNames[i],
                    gender = npcFem[i] ? GenderId.Female : GenderId.Male,
                    hairId = npcHairs[i],
                    eyeId = npcEyes[i],
                    skinId = npcSkins[i],
                    outfitId = npcOutfits[i]
                }, appearanceCatalog);
                n.y = lanes[i];
                n.minX = minXs[i];
                n.maxX = maxXs[i];
                n.speed = speeds[i];
                n.movingLeft = startLeft[i];
                n.pauseTimer = (i % 3) * 0.3f;
                n.rect.anchoredPosition = new Vector2(startXs[i], n.y);
                n.avatar.SetFacing(2, n.movingLeft, i % 4);
            }

            classroomPlayerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            classroomPlayerAvatar?.SetFacing(1, false, 0);
            classroomPlayerAvatar?.SetSeated(false);

            AssignSeatedDeskVariants();
            PickRandomLecturer();
        }

        void AssignSeatedDeskVariants()
        {
            int pVar = ResolvePlayerVariantIndex();
            int[] basePattern = { 0, 4, 2, 5, 1, 0, 3, 5, 4, 2, 1, 3 };
            for (int i = 0; i < classroomDesks.Count; i++)
            {
                var slot = classroomDesks[i];
                if (i == PlayerSeatIndex)
                {
                    slot.variantIndex = pVar;
                    continue;
                }
                int v = basePattern[i % basePattern.Length];
                if ((i == PlayerSeatIndex - 1 || i == PlayerSeatIndex + 1 || i == PlayerSeatIndex - 4 || i == PlayerSeatIndex + 4) && v == pVar)
                    v = (v + 1) % 6;
                slot.variantIndex = v;
                if (slot.spriteImage != null && deskSeatedSprites[v] != null)
                    slot.spriteImage.sprite = deskSeatedSprites[v];
            }
            UpdatePlayerDeskVisual();
        }

        void UpdatePlayerDeskVisual()
        {
            if (PlayerSeatIndex < 0 || PlayerSeatIndex >= classroomDesks.Count) return;
            var pSlot = classroomDesks[PlayerSeatIndex];
            if (pSlot.seatHighlightGo != null) pSlot.seatHighlightGo.SetActive(isSeated);
            if (pSlot.spriteImage != null)
            {
                int v = Mathf.Clamp(pSlot.variantIndex, 0, deskSeatedSprites.Length - 1);
                Sprite targetSp = isSeated ? (deskSeatedSprites[v] ?? deskEmptySprite) : (deskEmptySprite ?? deskSeatedSprites[v]);
                pSlot.spriteImage.sprite = targetSp;
            }
        }

        void PickRandomLecturer()
        {
            if (lecturerPacks.Count > 0)
            {
                activeLecturerIndex = Random.Range(0, lecturerPacks.Count);
                ApplyLecturerVisual(lecturerPacks[activeLecturerIndex].idle, false);
            }
            else
            {
                if (lecturerImg != null) lecturerImg.gameObject.SetActive(false);
                if (fallbackLecturerAvatar != null) fallbackLecturerAvatar.gameObject.SetActive(true);
            }
        }

        void ApplyLecturerVisual(Sprite sp, bool flipX)
        {
            if (sp != null && lecturerImg != null)
            {
                lecturerImg.gameObject.SetActive(true);
                lecturerImg.sprite = sp;
                lecturerImg.rectTransform.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
                if (fallbackLecturerAvatar != null) fallbackLecturerAvatar.gameObject.SetActive(false);
            }
            else
            {
                if (lecturerImg != null) lecturerImg.gameObject.SetActive(false);
                if (fallbackLecturerAvatar != null)
                {
                    fallbackLecturerAvatar.gameObject.SetActive(true);
                    fallbackLecturerAvatar.SetFacing(flipX ? 2 : 0, flipX, 0);
                }
            }
        }

        string ActiveLecturerName =>
            (activeLecturerIndex >= 0 && activeLecturerIndex < lecturerPacks.Count)
                ? lecturerPacks[activeLecturerIndex].displayName
                : "Thầy Giảng Viên";

        // --- Phase 1: Course Picker Hallway & Timetable Phone ---

        void PopulateCoursePicker()
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            int currentDay = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);

            var regIds = slot != null ? slot.registeredCourseIds : null;
            bool hasReg = regIds != null && regIds.Count > 0;

            CourseSpec todaySpec = hasReg ? CourseCatalog.GetTodayScheduledCourse(slot, currentDay) : CourseCatalog.AllCourses[0];
            todayScheduledSpec = todaySpec;

            string enteredBldg = !string.IsNullOrEmpty(enteredBuildingContext)
                ? CourseCatalog.NormalizeBuildingName(enteredBuildingContext)
                : (todaySpec != null ? CourseCatalog.NormalizeBuildingName(todaySpec.buildingName) : "Tòa B");

            bool isCorrectBuilding = todaySpec == null || !hasReg || CourseCatalog.NormalizeBuildingName(todaySpec.buildingName) == enteredBldg;
            pickerWrongBuilding = hasReg && todaySpec != null && !isCorrectBuilding;
            if (pickerWrongBuilding && todaySpec != null)
                pickerWrongBuildingMsg = $"Hôm nay mình học bên {CourseCatalog.NormalizeBuildingName(todaySpec.buildingName)}! Mở ĐT [P] xem TKB!";
            else
                pickerWrongBuildingMsg = "";

            string targetCode = todaySpec != null ? CourseCatalog.GetRoomCode(todaySpec) : "B201";
            char bLetter = enteredBldg.Length > 0 ? char.ToUpperInvariant(enteredBldg[enteredBldg.Length - 1]) : 'B';
            int floorDigit = (targetCode.Length >= 2 && char.IsDigit(targetCode[1])) ? (targetCode[1] - '0') : 2;
            int targetSlot = 0;
            if (targetCode.Length >= 3 && int.TryParse(targetCode.Substring(targetCode.Length - 2), out int roomNum))
                targetSlot = Mathf.Clamp((roomNum - 1) % 4, 0, 3);

            pickerFloorLabel = $"TẦNG {floorDigit} · {enteredBldg.ToUpperInvariant()}";
            if (wallFloorSignTxt != null) wallFloorSignTxt.text = pickerFloorLabel;

            for (int j = 0; j < pickerDoors.Count; j++)
            {
                var ui = pickerDoors[j];
                string code = (j == targetSlot && !pickerWrongBuilding && todaySpec != null)
                    ? targetCode
                    : $"{bLetter}{floorDigit}0{j + 1}";
                bool canStudy = !hasReg || (todaySpec != null && slot.CanStudyCourse(todaySpec.courseId, currentDay));
                bool isTargetDoor = !pickerWrongBuilding && j == targetSlot && canStudy && todaySpec != null;

                ui.roomCode = code;
                ui.spec = isTargetDoor ? todaySpec : null;
                ui.isScheduledRoom = isTargetDoor;

                ui.door.codeText.text = code;
                ui.door.image.color = Color.white; // Keep ALL doors crisp and uniform (never dim inactive doors!)
                ui.door.button.interactable = true;
                MinigameHallwayKit.SetBadge(ui.door, "", Color.clear, false);
            }

            if (hudStatusPillText != null)
                hudStatusPillText.text = $"{enteredBldg} · Tầng {floorDigit} · Hành lang";
        }

        void BeginPickerPhase()
        {
            phase = Phase.CoursePicker;
            if (hudStatusPillGo != null) hudStatusPillGo.SetActive(false); // Keep F101 plaque 100% clear; wall plaque shows floor/building!
            if (pickerPanel != null) pickerPanel.SetActive(true);
            if (classroomPanel != null) classroomPanel.SetActive(false);
            if (firstPersonBoardPanel != null) firstPersonBoardPanel.SetActive(false);
            if (fallbackPhoneModalGo != null) fallbackPhoneModalGo.SetActive(false);

            pickerPlayerPos = new Vector2(-24f, -34f);
            if (pickerPlayerAvatar != null && pickerPlayerRt != null)
            {
                pickerPlayerRt.anchoredPosition = pickerPlayerPos;
                pickerPlayerAvatar.SetFacing(0, false, 0);
                pickerPlayerAvatar.ResetIdle();
                pickerPlayerAvatar.HideSpeechTag();
            }

            nearestPickerDoor = -1;
            if (pickerDoorBubbleGo != null) pickerDoorBubbleGo.SetActive(false);

            if (phoneUnreadDotGo != null) phoneUnreadDotGo.SetActive(!phoneOpenedInHallway);
            UpdatePhoneReminderBubblePosition();
            if (phoneReminderBubbleGo != null)
            {
                if (phoneReminderBubbleTxt != null)
                {
                    phoneReminderBubbleTxt.text = pickerWrongBuilding && !string.IsNullOrEmpty(pickerWrongBuildingMsg)
                        ? pickerWrongBuildingMsg
                        : "Hôm nay học phòng nào nhỉ?\nMở điện thoại [P] xem TKB!";
                }
                phoneReminderBubbleGo.SetActive(!phoneOpenedInHallway);
            }

            SortHallwayDepth();
        }

        void UpdatePhoneReminderBubblePosition()
        {
            if (phoneReminderBubbleRt == null) return;
            float clampedX = Mathf.Clamp(pickerPlayerPos.x, -StageW * 0.5f + 136f, StageW * 0.5f - 136f);
            float clampedY = Mathf.Clamp(pickerPlayerPos.y + 156f, -StageH * 0.5f + 40f, StageH * 0.5f - 76f);
            phoneReminderBubbleRt.anchoredPosition = new Vector2(clampedX, clampedY);
        }

        bool IsPhoneCurrentlyOpen()
        {
            if (fallbackPhoneModalGo != null && fallbackPhoneModalGo.activeSelf) return true;
            if (cachedPhoneOverlay == null)
                cachedPhoneOverlay = FindAnyObjectByType<PhoneOverlayUI>(FindObjectsInactive.Include);
            return cachedPhoneOverlay != null && cachedPhoneOverlay.IsOpen;
        }

        void OpenTimetablePhone()
        {
            if (phase != Phase.CoursePicker) return;
            MinigameAudioController.EnsureInstance()?.PlayClick();

            phoneOpenedInHallway = true;
            if (phoneReminderBubbleGo != null) phoneReminderBubbleGo.SetActive(false);
            if (phoneUnreadDotGo != null) phoneUnreadDotGo.SetActive(false);

            if (cachedPhoneOverlay == null)
                cachedPhoneOverlay = FindAnyObjectByType<PhoneOverlayUI>(FindObjectsInactive.Include);

            if (cachedPhoneOverlay != null)
            {
                cachedPhoneOverlay.OpenApp(PhoneOverlayUI.PhoneScreen.Schedule);
                return;
            }

            if (fallbackPhoneModalGo != null && fallbackPhoneBodyTxt != null)
            {
                if (todayScheduledSpec != null)
                {
                    string rCode = CourseCatalog.GetRoomCode(todayScheduledSpec);
                    fallbackPhoneBodyTxt.text =
                        $"<b>• Môn học hôm nay:</b>\n<color=#1D4ED8><b>{todayScheduledSpec.courseCode} — {todayScheduledSpec.courseName}</b></color>\n\n" +
                        $"<b>• Giảng đường:</b> <b>{todayScheduledSpec.buildingName}</b>\n" +
                        $"<b>• Phòng học:</b> <color=#B91C1C><b>{rCode}</b></color>\n\n" +
                        "Hãy đi tới đúng cửa mang biển phòng <b>" + rCode + "</b> và bấm [E] hoặc Click để vào lớp!";
                }
                else
                {
                    fallbackPhoneBodyTxt.text = "Hôm nay không có tiết học cần điểm danh.";
                }
                fallbackPhoneModalGo.SetActive(true);
            }
        }

        void CloseFallbackPhone()
        {
            if (fallbackPhoneModalGo != null) fallbackPhoneModalGo.SetActive(false);
        }

        void TryEnterPickerDoor(int slotIndex)
        {
            if (phase != Phase.CoursePicker || IsPhoneCurrentlyOpen()) return;
            if (slotIndex < 0 || slotIndex >= pickerDoors.Count) return;
            var ui = pickerDoors[slotIndex];
            MinigameAudioController.EnsureInstance()?.PlayClick();

            if (ui.isScheduledRoom && ui.spec != null)
            {
                BeginClassroomCutscene(ui.spec);
            }
            else
            {
                string msg = !phoneOpenedInHallway
                    ? $"Không phải phòng {ui.roomCode}! Bấm [P] xem TKB trên điện thoại!"
                    : (pickerWrongBuilding && todayScheduledSpec != null
                        ? $"Hôm nay học ở {CourseCatalog.NormalizeBuildingName(todayScheduledSpec.buildingName)} ({CourseCatalog.GetRoomCode(todayScheduledSpec)})!"
                        : $"Phòng {ui.roomCode} đang trống lớp — xem lại TKB [P]!");
                if (phoneReminderBubbleGo != null) phoneReminderBubbleGo.SetActive(false);
                pickerPlayerAvatar?.ShowSpeechTag(msg, uiBodyBold, new Color(0.68f, 0.22f, 0.16f, 1f), 2.4f);
            }
        }

        void UpdatePickerHallway(float dt)
        {
            if (IsPhoneCurrentlyOpen())
            {
                if (fallbackPhoneModalGo != null && fallbackPhoneModalGo.activeSelf
                    && (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape)))
                {
                    CloseFallbackPhone();
                }
                return;
            }

            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.P))
            {
                OpenTimetablePhone();
                return;
            }

            // 6 ambient strolling student NPCs with gentle pauses
            for (int i = 0; i < hallwayNpcs.Count; i++)
            {
                var n = hallwayNpcs[i];
                if (n.pauseTimer > 0f)
                {
                    n.pauseTimer -= dt;
                    n.avatar.ResetIdle();
                    continue;
                }
                float x = n.rect.anchoredPosition.x;
                float dir = n.movingLeft ? -1f : 1f;
                x += dir * n.speed * dt;
                if (x <= n.minX)
                {
                    x = n.minX;
                    n.movingLeft = false;
                    n.pauseTimer = 0.7f + (i % 3) * 0.4f;
                }
                else if (x >= n.maxX)
                {
                    x = n.maxX;
                    n.movingLeft = true;
                    n.pauseTimer = 0.7f + (i % 2) * 0.45f;
                }
                n.rect.anchoredPosition = new Vector2(x, n.y);
                n.avatar.SetFacing(2, n.movingLeft);
                n.avatar.TickWalk(dt, 6.5f);
            }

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
                pickerPlayerAvatar?.TickWalk(dt, 8.5f);
            }
            else
            {
                pickerPlayerAvatar?.ResetIdle();
            }

            if (pickerPlayerRt != null)
                pickerPlayerRt.anchoredPosition = pickerPlayerPos;

            if (!phoneOpenedInHallway && phoneReminderBubbleGo != null && phoneReminderBubbleGo.activeSelf)
                UpdatePhoneReminderBubblePosition();

            SortHallwayDepth();

            int best = -1;
            float bestDist = PickerInteractDist;
            for (int i = 0; i < pickerDoors.Count; i++)
            {
                float d = Vector2.Distance(pickerPlayerPos, pickerDoors[i].interactPos);
                if (d < bestDist) { bestDist = d; best = i; }
            }

            nearestPickerDoor = best;
            for (int i = 0; i < pickerDoors.Count; i++)
            {
                if (pickerDoors[i].door.highlight != null)
                    pickerDoors[i].door.highlight.gameObject.SetActive(i == nearestPickerDoor);
            }

            if (pickerDoorBubbleGo != null && pickerDoorBubbleRt != null)
            {
                if (nearestPickerDoor >= 0)
                {
                    var ui = pickerDoors[nearestPickerDoor];
                    pickerDoorBubbleRt.anchoredPosition = new Vector2(HallwayDoorXs[nearestPickerDoor], 255f);
                    pickerDoorBubbleTxt.text = $"[E] Mở cửa {ui.roomCode}";
                    pickerDoorBubbleTxt.color = UiTheme.InkPrimary;
                    pickerDoorBubbleGo.SetActive(true);
                }
                else
                {
                    pickerDoorBubbleGo.SetActive(false);
                }
            }

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                if (nearestPickerDoor >= 0)
                {
                    TryEnterPickerDoor(nearestPickerDoor);
                }
                else if (Vector2.Distance(pickerPlayerPos, ExitMatPos) <= 84f)
                {
                    MinigameAudioController.EnsureInstance()?.PlayClick();
                    CancelMinigame();
                }
            }
        }

        void SortHallwayDepth()
        {
            var list = new List<(RectTransform rt, float y)>(HallwayNpcCount + 1);
            for (int i = 0; i < hallwayNpcs.Count; i++)
                list.Add((hallwayNpcs[i].rect, hallwayNpcs[i].y));
            if (pickerPlayerRt != null)
                list.Add((pickerPlayerRt, pickerPlayerPos.y));
            list.Sort((a, b) => b.y.CompareTo(a.y));
            for (int i = 0; i < list.Count; i++)
                list[i].rt.SetSiblingIndex(i);
        }

        // --- Phase 2: B204 Cinematic Cutscene (Pan, Zoom, Letterbox & Pacing Lecturer) ---

        void InitSessionForCourse(CourseSpec spec)
        {
            selectedCourse = spec;
            aiUsedThisSession = false;
            friendHintUsedThisSession = false;
            exercisesSolved = 0;
            exercisesAttempted = 0;
            currentExerciseIndex = 0;
            currentStreak = 0;
            bestStreak = 0;
            for (int i = 0; i < ExercisesPerSession; i++) questionResults[i] = 0;
            sessionExercises = CourseQuestionBank.PickSessionQuestions(spec, ExercisesPerSession);
        }

        void SetupClassroomVisuals(CourseSpec spec)
        {
            selectedCourse = spec;
            if (hudStatusPillGo != null) hudStatusPillGo.SetActive(true);
            if (pickerPanel != null) pickerPanel.SetActive(false);
            if (firstPersonBoardPanel != null) firstPersonBoardPanel.SetActive(false);
            if (classroomPanel != null) classroomPanel.SetActive(true);

            AssignSeatedDeskVariants();

            string roomCode = CourseCatalog.GetRoomCode(spec);
            if (lectureRoomHeaderText != null)
                lectureRoomHeaderText.text = $"{spec.courseCode} · {spec.courseName}\nPhòng {roomCode}";
            if (hudStatusPillText != null)
                hudStatusPillText.text = $"Phòng {roomCode} · {spec.courseName}";

            classroomPlayerAvatar?.HideSpeechTag();
            HideClassroomBubble();
        }

        void SetCameraStateImmediate(float scale, Vector2 focusPoint)
        {
            camCurrentScale = Mathf.Clamp(scale, 1f, 1.85f);
            float maxOffX = Mathf.Max(0f, (camCurrentScale - 1f) * (StageW * 0.5f));
            float maxOffY = Mathf.Max(0f, (camCurrentScale - 1f) * (StageH * 0.5f));
            camCurrentPos = new Vector2(
                Mathf.Clamp(-focusPoint.x * camCurrentScale, -maxOffX, maxOffX),
                Mathf.Clamp(-focusPoint.y * camCurrentScale, -maxOffY, maxOffY));

            if (classroomCameraRig != null)
            {
                classroomCameraRig.localScale = new Vector3(camCurrentScale, camCurrentScale, 1f);
                classroomCameraRig.anchoredPosition = camCurrentPos;
            }
        }

        void LerpCameraToward(float targetScale, Vector2 focusPoint, float dt, float speed = 4.2f)
        {
            camCurrentScale = Mathf.Lerp(camCurrentScale, Mathf.Clamp(targetScale, 1f, 1.85f), 1f - Mathf.Exp(-speed * dt));
            float maxOffX = Mathf.Max(0f, (camCurrentScale - 1f) * (StageW * 0.5f));
            float maxOffY = Mathf.Max(0f, (camCurrentScale - 1f) * (StageH * 0.5f));
            Vector2 desiredPos = new Vector2(
                Mathf.Clamp(-focusPoint.x * camCurrentScale, -maxOffX, maxOffX),
                Mathf.Clamp(-focusPoint.y * camCurrentScale, -maxOffY, maxOffY));
            camCurrentPos = Vector2.Lerp(camCurrentPos, desiredPos, 1f - Mathf.Exp(-speed * dt));

            if (classroomCameraRig != null)
            {
                classroomCameraRig.localScale = new Vector3(camCurrentScale, camCurrentScale, 1f);
                classroomCameraRig.anchoredPosition = camCurrentPos;
            }
        }

        void UpdateLetterbox(bool show, float dt)
        {
            letterboxProgress = Mathf.MoveTowards(letterboxProgress, show ? 1f : 0f, dt * 3.8f);
            float h = Mathf.SmoothStep(0f, 38f, letterboxProgress);
            if (letterboxTopRt != null) letterboxTopRt.sizeDelta = new Vector2(0f, h);
            if (letterboxBotRt != null) letterboxBotRt.sizeDelta = new Vector2(0f, h);
        }

        void BeginClassroomCutscene(CourseSpec spec)
        {
            InitSessionForCourse(spec);
            PickRandomLecturer();
            SetupClassroomVisuals(spec);

            phase = Phase.ClassroomCutscene;
            cutsceneTimer = 0f;
            cutsceneBeat = -1;
            cutsceneReachedAisle = false;
            cutsceneSatDown = false;
            lecturerAnimTimer = 0f;
            lecturerWalkX = -86f;
            if (lecturerRt != null) lecturerRt.anchoredPosition = new Vector2(lecturerWalkX, 118f);
            cutsceneLesson = TeacherLifeLessons[Random.Range(0, TeacherLifeLessons.Length)];
            cutsceneReaction = ClassmateReactions[Random.Range(0, ClassmateReactions.Length)];

            playerLocalPos = ClassroomDoorStartPos;
            SetPlayerSeated(false);
            if (playerRt != null) playerRt.anchoredPosition = playerLocalPos;
            classroomPlayerAvatar?.SetFacing(1, false, 0);

            SetCameraStateImmediate(1.22f, new Vector2(0f, -210f));
            letterboxProgress = 0.25f;

            if (cutsceneSkipBtnGo != null) cutsceneSkipBtnGo.SetActive(true);
            if (raiseHandBtnGo != null) raiseHandBtnGo.SetActive(false);
            if (boardZoneHighlight != null) boardZoneHighlight.gameObject.SetActive(false);
        }

        void SkipCutsceneNow()
        {
            if (phase != Phase.ClassroomCutscene) return;
            MinigameAudioController.EnsureInstance()?.PlayClick();
            BeginNormalClassroom(selectedCourse, showInvitation: true);
        }

        void UpdateClassroomCutscene(float dt)
        {
            UpdateLetterbox(true, dt);
            lecturerAnimTimer += dt;

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                SkipCutsceneNow();
                return;
            }

            cutsceneTimer += dt;

            // Beat 0 (0.0 .. 2.1s): Camera follows player walking straight up central aisle -> turning into Seat 5!
            if (cutsceneTimer < 2.1f)
            {
                if (!cutsceneSatDown)
                {
                    Vector2 target = cutsceneReachedAisle ? playerSeatWalkPos : ClassroomAisleTurnPos;
                    playerLocalPos = Vector2.MoveTowards(playerLocalPos, target, 215f * dt);
                    if (playerRt != null) playerRt.anchoredPosition = playerLocalPos;
                    Vector2 delta = target - playerLocalPos;
                    if (delta.sqrMagnitude > 4f)
                    {
                        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                            classroomPlayerAvatar?.SetFacing(2, delta.x < 0f);
                        else
                            classroomPlayerAvatar?.SetFacing(delta.y > 0f ? 1 : 0, false);
                        classroomPlayerAvatar?.TickWalk(dt, 8.5f);
                    }
                    else if (!cutsceneReachedAisle)
                    {
                        cutsceneReachedAisle = true;
                    }
                    else
                    {
                        cutsceneSatDown = true;
                        playerLocalPos = playerSeatWalkPos;
                        SetPlayerSeated(true);
                    }
                }
                LerpCameraToward(1.26f, playerLocalPos + new Vector2(0f, 35f), dt, 4.5f);
                return;
            }

            if (!cutsceneSatDown)
            {
                cutsceneSatDown = true;
                playerLocalPos = playerSeatWalkPos;
                SetPlayerSeated(true);
            }

            LecturerPack lec = activeLecturerIndex >= 0 && activeLecturerIndex < lecturerPacks.Count ? lecturerPacks[activeLecturerIndex] : null;

            // Beat 1 (2.1 .. 7.3s): Zoom in onto podium; Lecturer walks right (0.95s), then speaks welcome + subject intro (~4.25s)
            if (cutsceneTimer < 7.3f)
            {
                if (cutsceneBeat != 1)
                    cutsceneBeat = 1;

                float tBeat = cutsceneTimer - 2.1f;
                if (tBeat < 0.95f)
                {
                    lecturerWalkX = Mathf.Lerp(-86f, 52f, Mathf.SmoothStep(0f, 1f, tBeat / 0.95f));
                    if (lecturerRt != null) lecturerRt.anchoredPosition = new Vector2(lecturerWalkX, 118f);
                    if (lec != null)
                        ApplyLecturerVisual(lec.walk[Mathf.FloorToInt(lecturerAnimTimer * 7.5f) % 4], false);
                    HideClassroomBubble();
                }
                else
                {
                    lecturerWalkX = 52f;
                    if (lecturerRt != null) lecturerRt.anchoredPosition = new Vector2(lecturerWalkX, 118f);
                    if (lec != null)
                    {
                        int posePhase = Mathf.FloorToInt((tBeat - 0.95f) * 1.25f) % 3;
                        ApplyLecturerVisual(posePhase == 1 ? lec.point : lec.talk, false);
                    }
                    ShowClassroomBubble(new Vector2(52f, 224f), new Vector2(286f, 84f),
                        $"Chào lớp! {ActiveLecturerName} đây.\nHôm nay học {selectedCourse.courseName}!", 0f);
                }

                LerpCameraToward(1.48f, new Vector2(lecturerWalkX * 0.55f, 178f), dt, 3.6f);
                return;
            }

            // Beat 2 (7.3 .. 15.1s): Lecturer paces back left (1.0s), then gestures & shares campus life story (~6.8s)
            if (cutsceneTimer < 15.1f)
            {
                if (cutsceneBeat != 2)
                    cutsceneBeat = 2;

                float tBeat = cutsceneTimer - 7.3f;
                if (tBeat < 1.0f)
                {
                    lecturerWalkX = Mathf.Lerp(52f, -68f, Mathf.SmoothStep(0f, 1f, tBeat / 1.0f));
                    if (lecturerRt != null) lecturerRt.anchoredPosition = new Vector2(lecturerWalkX, 118f);
                    if (lec != null)
                        ApplyLecturerVisual(lec.walk[Mathf.FloorToInt(lecturerAnimTimer * 7.5f) % 4], true);
                    HideClassroomBubble();
                }
                else
                {
                    lecturerWalkX = -68f;
                    if (lecturerRt != null) lecturerRt.anchoredPosition = new Vector2(lecturerWalkX, 118f);
                    if (lec != null)
                    {
                        int posePhase = Mathf.FloorToInt((tBeat - 1.0f) * 1.15f) % 3;
                        Sprite sp = posePhase == 0 ? lec.talk : (posePhase == 1 ? lec.point : lec.welcome);
                        ApplyLecturerVisual(sp, false);
                    }
                    ShowClassroomBubble(new Vector2(-68f, 224f), new Vector2(312f, 94f), cutsceneLesson, 0f);
                }

                LerpCameraToward(1.48f, new Vector2(lecturerWalkX * 0.55f, 178f), dt, 3.6f);
                return;
            }

            // Beat 3 (15.1 .. 18.1s): Camera pans down to neighbor desk (Nam) reacting warmly (~3.0s)
            if (cutsceneTimer < 18.1f)
            {
                if (lec != null) ApplyLecturerVisual(lec.idle, false);
                Vector2 seatC = neighborDesk != null ? neighborDesk.centerPos : new Vector2(-335f, -116f);
                if (cutsceneBeat != 3)
                {
                    cutsceneBeat = 3;
                    ShowClassroomBubble(new Vector2(seatC.x, seatC.y + 72f), new Vector2(246f, 72f), cutsceneReaction, 3.1f);
                }
                LerpCameraToward(1.32f, new Vector2(seatC.x + 55f, seatC.y + 38f), dt, 3.8f);
                return;
            }

            BeginNormalClassroom(selectedCourse, showInvitation: true);
        }

        // --- Phase 3: Normal Interactive Classroom ---

        void BeginNormalClassroom(CourseSpec spec, bool showInvitation)
        {
            if (sessionExercises == null || sessionExercises.Length == 0 || selectedCourse != spec)
                InitSessionForCourse(spec);
            if (activeLecturerIndex < 0 || activeLecturerIndex >= lecturerPacks.Count)
                PickRandomLecturer();
            SetupClassroomVisuals(spec);

            phase = Phase.Classroom;
            playerLocalPos = playerSeatWalkPos;
            SetPlayerSeated(true);
            nearestDesk = null;

            lecturerWalkX = -255f;
            if (lecturerRt != null) lecturerRt.anchoredPosition = new Vector2(lecturerWalkX, 108f);
            LecturerPack lec = activeLecturerIndex >= 0 && activeLecturerIndex < lecturerPacks.Count ? lecturerPacks[activeLecturerIndex] : null;
            if (lec != null) ApplyLecturerVisual(lec.welcome ?? lec.idle, false);

            // Reset camera neatly so static captures and immediate post-cutscene frame cleanly
            if (!showInvitation || Time.timeScale == 0f || Application.isBatchMode)
            {
                letterboxProgress = 0f;
                UpdateLetterbox(false, 1f);
                SetCameraStateImmediate(1.0f, Vector2.zero);
            }

            if (cutsceneSkipBtnGo != null) cutsceneSkipBtnGo.SetActive(false);
            if (raiseHandBtnGo != null) raiseHandBtnGo.SetActive(true);
            if (boardZoneHighlight != null) boardZoneHighlight.gameObject.SetActive(true);

            if (showInvitation)
            {
                ShowClassroomBubble(new Vector2(-318f, 210f), new Vector2(276f, 88f),
                    "Thôi quay lại bài chính nha! Có bạn nào xung phong lên bảng làm 6 bài không?", 14f);
            }
            UpdateBoardProximityUi();
        }

        void SetPlayerSeated(bool seated)
        {
            isSeated = seated;
            UpdatePlayerDeskVisual();
            if (classroomPlayerAvatar != null)
            {
                classroomPlayerAvatar.gameObject.SetActive(!seated);
                if (!seated && playerRt != null)
                {
                    playerRt.anchoredPosition = playerLocalPos;
                    classroomPlayerAvatar.SetFacing(1, false, 0);
                    classroomPlayerAvatar.ResetIdle();
                }
            }
        }

        void ShowClassroomBubble(Vector2 localPos, Vector2 size, string text, float duration)
        {
            if (classroomSpeechBubbleGo == null || classroomSpeechBubbleRt == null || classroomSpeechBubbleTxt == null) return;
            classroomSpeechBubbleRt.anchoredPosition = new Vector2(
                Mathf.Clamp(localPos.x, -StageW * 0.5f + size.x * 0.5f + 10f, StageW * 0.5f - size.x * 0.5f - 10f),
                Mathf.Clamp(localPos.y, -StageH * 0.5f + 40f, StageH * 0.5f - size.y - 20f));
            classroomSpeechBubbleRt.sizeDelta = size;
            classroomSpeechBubbleTxt.text = text ?? "";
            classroomSpeechBubbleGo.SetActive(!string.IsNullOrEmpty(text));
            classroomBubbleHideAt = duration > 0f ? Time.unscaledTime + duration : float.MaxValue;
        }

        void HideClassroomBubble()
        {
            if (classroomSpeechBubbleGo != null) classroomSpeechBubbleGo.SetActive(false);
        }

        void UpdateClassroomNormal(float dt)
        {
            UpdateLetterbox(false, dt);
            LerpCameraToward(1.0f, Vector2.zero, dt, 4.5f);

            lecturerAnimTimer += dt;
            if (activeLecturerIndex >= 0 && activeLecturerIndex < lecturerPacks.Count)
            {
                var lec = lecturerPacks[activeLecturerIndex];
                ApplyLecturerVisual((Mathf.FloorToInt(lecturerAnimTimer * 1.4f) % 2 == 0) ? (lec.welcome ?? lec.idle) : lec.idle, false);
            }

            if (classroomSpeechBubbleGo != null && classroomSpeechBubbleGo.activeSelf && Time.unscaledTime >= classroomBubbleHideAt)
                classroomSpeechBubbleGo.SetActive(false);

            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

            if (move.sqrMagnitude > 0.01f)
            {
                if (isSeated) SetPlayerSeated(false);
                move.Normalize();
                playerLocalPos += move * PlayerMoveSpeed * dt;
                playerLocalPos.x = Mathf.Clamp(playerLocalPos.x, -470f, 470f);
                playerLocalPos.y = Mathf.Clamp(playerLocalPos.y, -305f, 108f);
                if (playerRt != null) playerRt.anchoredPosition = playerLocalPos;

                if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                    classroomPlayerAvatar?.SetFacing(2, move.x < 0f);
                else
                    classroomPlayerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false);
                classroomPlayerAvatar?.TickWalk(dt, 8.5f);
            }
            else if (!isSeated)
            {
                classroomPlayerAvatar?.ResetIdle();
            }

            UpdateBoardProximityUi();

            if (!isSeated && Input.GetKeyDown(KeyCode.C) && Vector2.Distance(playerLocalPos, playerSeatWalkPos) <= 95f)
            {
                playerLocalPos = playerSeatWalkPos;
                SetPlayerSeated(true);
            }

            if (Input.GetKeyDown(KeyCode.T) && nearestDesk != null)
                TalkToClassmate(nearestDesk);

            if (Input.GetKeyDown(KeyCode.E) || (isSeated && Input.GetKeyDown(KeyCode.Space)))
            {
                if (isSeated || nearChalkboard) HandleGoToBoardAction();
                else if (nearestDesk != null) TalkToClassmate(nearestDesk);
            }
        }

        void UpdateBoardProximityUi()
        {
            nearChalkboard = Vector2.Distance(playerLocalPos, BoardTargetPos) <= BoardTriggerRadius;

            ClassroomDeskSlot best = null;
            float bestD = DeskInteractRadius;
            for (int i = 0; i < classroomDesks.Count; i++)
            {
                if (i == PlayerSeatIndex) continue;
                float d = Vector2.Distance(playerLocalPos, classroomDesks[i].centerPos);
                if (d < bestD) { bestD = d; best = classroomDesks[i]; }
            }
            nearestDesk = best;

            if (boardZoneHighlight != null)
            {
                var img = boardZoneHighlight.GetComponent<Image>();
                if (img != null)
                    img.color = nearChalkboard ? new Color(0.28f, 0.88f, 0.44f, 0.46f) : new Color(1f, 0.84f, 0.22f, 0.24f);
            }
        }

        void OnClassmateDeskClicked(ClassroomDeskSlot desk)
        {
            if (!IsRunning || phase != Phase.Classroom || desk == null) return;
            float d = Vector2.Distance(playerLocalPos, desk.centerPos);
            if (d <= DeskInteractRadius)
                TalkToClassmate(desk);
            else
                ShowClassroomBubble(new Vector2(desk.centerPos.x, desk.centerPos.y + 72f), new Vector2(210f, 62f),
                    "Lại gần chút rồi bấm [T] nói chuyện nha!", 2.0f);
        }

        void TalkToClassmate(ClassroomDeskSlot desk)
        {
            if (desk == null || desk.chatLines == null || desk.chatLines.Length == 0) return;
            string line = desk.chatLines[desk.chatCursor % desk.chatLines.Length];
            desk.chatCursor++;
            ShowClassroomBubble(new Vector2(desk.centerPos.x, desk.centerPos.y + 72f), new Vector2(238f, 68f),
                $"{desk.displayName}: \"{line}\"", 2.8f);
        }

        void HandleGoToBoardAction()
        {
            if (phase != Phase.Classroom) return;
            MinigameAudioController.EnsureInstance()?.PlayClick();
            HideClassroomBubble();
            EnterFirstPersonBoard();
        }

        // --- Phase 4: First-Person Close-up Chalkboard ---

        void EnterFirstPersonBoard()
        {
            if (selectedCourse == null) return;
            if (hudStatusPillGo != null) hudStatusPillGo.SetActive(true);
            if (sessionExercises == null || sessionExercises.Length == 0)
                sessionExercises = CourseQuestionBank.PickSessionQuestions(selectedCourse, ExercisesPerSession);

            int total = Mathf.Min(ExercisesPerSession, sessionExercises.Length);
            int idx = Mathf.Clamp(currentExerciseIndex, 0, Mathf.Max(0, total - 1));
            CourseExercise ex = sessionExercises[idx];

            phase = Phase.FirstPersonBoard;
            answeredCurrentBoard = false;
            pendingBoardAdvance = false;
            handAnimating = false;
            if (chalkHandRt != null) chalkHandRt.anchoredPosition = handHomePos;
            if (chalkDustImg != null) chalkDustImg.gameObject.SetActive(false);

            if (pickerPanel != null) pickerPanel.SetActive(false);
            if (classroomPanel != null) classroomPanel.SetActive(false);
            if (firstPersonBoardPanel != null) firstPersonBoardPanel.SetActive(true);

            if (boardSubjectTitleText != null)
                boardSubjectTitleText.text = $"{selectedCourse.courseCode} · {selectedCourse.courseName} — Câu {idx + 1}/{total}";
            if (hudStatusPillText != null)
                hudStatusPillText.text = $"Bảng phấn · Câu {idx + 1}/{total} · Đúng {exercisesSolved}";
            if (boardStreakText != null)
                boardStreakText.text = currentStreak >= 2 ? $"Chuỗi ×{currentStreak}" : "";

            for (int i = 0; i < ExercisesPerSession; i++)
            {
                if (progressDots[i] == null) continue;
                if (questionResults[i] > 0)
                    progressDots[i].color = new Color(0.28f, 0.90f, 0.48f, 1f);
                else if (questionResults[i] < 0)
                    progressDots[i].color = new Color(0.95f, 0.38f, 0.34f, 1f);
                else if (i == idx)
                    progressDots[i].color = new Color(1f, 0.88f, 0.38f, 0.92f);
                else
                    progressDots[i].color = new Color(0.76f, 0.86f, 0.78f, 0.30f);
            }

            if (boardQuestionText != null) boardQuestionText.text = ex.question;
            if (boardSolutionText != null) boardSolutionText.text = "";

            for (int i = 0; i < 4; i++)
            {
                bool hasChoice = ex.choices != null && i < ex.choices.Length;
                choiceButtons[i].gameObject.SetActive(hasChoice);
                choiceButtons[i].interactable = true;
                if (choiceBorders[i] != null)
                    choiceBorders[i].color = new Color(0.08f, 0.20f, 0.14f, 0.76f);
                if (hasChoice)
                    choiceTexts[i].text = $"{i + 1}. {ex.choices[i]}";
            }

            RefreshHelperButtonsState();
        }

        void RefreshHelperButtonsState()
        {
            if (friendHintButton != null && friendHintLabel != null)
            {
                bool canHint = !friendHintUsedThisSession && !answeredCurrentBoard && phase == Phase.FirstPersonBoard;
                friendHintButton.interactable = canHint;
                friendHintLabel.text = friendHintUsedThisSession ? "Đã hỏi bạn" : "Hỏi bạn (50/50)";
            }

            if (aiSolveButton != null && aiSolveLabel != null)
            {
                var slot = GameSession.Instance?.CurrentSlot;
                int quota = EquipmentEffectResolver.GetAiAutoSolveCount(ExercisesPerSession, slot);
                bool canUse = !aiUsedThisSession && quota > 0 && phase == Phase.FirstPersonBoard;
                aiSolveButton.interactable = !aiUsedThisSession;
                aiSolveLabel.text = aiUsedThisSession ? "Xong" : "AI";
                aiSolveLabel.color = canUse
                    ? new Color(0.94f, 0.98f, 1f, 1f)
                    : new Color(0.84f, 0.90f, 0.98f, 0.92f);
                if (aiSolveBg != null)
                {
                    aiSolveBg.color = canUse
                        ? new Color(0.12f, 0.19f, 0.34f, 0.96f)
                        : new Color(0.11f, 0.15f, 0.22f, 0.92f);
                }
            }
        }

        void OnClickFriend5050()
        {
            if (friendHintUsedThisSession || answeredCurrentBoard || phase != Phase.FirstPersonBoard || selectedCourse == null)
                return;

            int total = Mathf.Min(ExercisesPerSession, sessionExercises.Length);
            int idx = Mathf.Clamp(currentExerciseIndex, 0, Mathf.Max(0, total - 1));
            var ex = sessionExercises[idx];

            var wrongIndices = new List<int>(3);
            for (int i = 0; i < 4; i++)
            {
                if (choiceButtons[i].gameObject.activeSelf && i != ex.correctIndex)
                    wrongIndices.Add(i);
            }
            if (wrongIndices.Count < 2) return;

            friendHintUsedThisSession = true;
            MinigameAudioController.EnsureInstance()?.PlayClick();

            int pickA = wrongIndices[Random.Range(0, wrongIndices.Count)];
            wrongIndices.Remove(pickA);
            int pickB = wrongIndices[Random.Range(0, wrongIndices.Count)];

            int[] dropped = { pickA, pickB };
            for (int i = 0; i < dropped.Length; i++)
            {
                int w = dropped[i];
                choiceButtons[w].interactable = false;
                if (choiceBorders[w] != null)
                    choiceBorders[w].color = new Color(0.06f, 0.12f, 0.09f, 0.35f);
            }

            if (friendWhisperBubbleGo != null && friendWhisperTxt != null)
            {
                friendWhisperTxt.text = $"Nam thì thầm: Bỏ câu {pickA + 1} và {pickB + 1} nha!";
                friendWhisperBubbleGo.SetActive(true);
                friendWhisperHideAt = Time.unscaledTime + 3.5f;
            }
            RefreshHelperButtonsState();
        }

        void SubmitBoardAnswer(int chosenIdx)
        {
            if (phase != Phase.FirstPersonBoard || answeredCurrentBoard || selectedCourse == null) return;
            answeredCurrentBoard = true;
            for (int i = 0; i < choiceButtons.Length; i++)
                choiceButtons[i].interactable = false;
            RefreshHelperButtonsState();

            if (sessionExercises == null || sessionExercises.Length == 0)
                sessionExercises = CourseQuestionBank.PickSessionQuestions(selectedCourse, ExercisesPerSession);
            int total = Mathf.Min(ExercisesPerSession, sessionExercises.Length);
            int idx = Mathf.Clamp(currentExerciseIndex, 0, Mathf.Max(0, total - 1));
            CourseExercise ex = sessionExercises[idx];

            bool correct = chosenIdx == ex.correctIndex;
            exercisesAttempted++;
            questionResults[idx] = correct ? 1 : -1;

            if (correct)
            {
                exercisesSolved++;
                currentStreak++;
                if (currentStreak > bestStreak) bestStreak = currentStreak;
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
            }
            else
            {
                currentStreak = 0;
                MinigameAudioController.EnsureInstance()?.PlayFail();
            }

            if (progressDots[idx] != null)
                progressDots[idx].color = correct
                    ? new Color(0.28f, 0.90f, 0.48f, 1f)
                    : new Color(0.95f, 0.38f, 0.34f, 1f);

            if (choiceBorders[chosenIdx] != null)
                choiceBorders[chosenIdx].color = correct
                    ? new Color(0.16f, 0.56f, 0.30f, 0.92f)
                    : new Color(0.62f, 0.20f, 0.18f, 0.92f);
            if (!correct && ex.correctIndex >= 0 && ex.correctIndex < choiceBorders.Length && choiceBorders[ex.correctIndex] != null)
                choiceBorders[ex.correctIndex].color = new Color(0.16f, 0.56f, 0.30f, 0.72f);

            if (boardStreakText != null)
                boardStreakText.text = currentStreak >= 2 ? $"Chuỗi ×{currentStreak}" : "";
            if (hudStatusPillText != null)
                hudStatusPillText.text = $"Bảng phấn · Câu {idx + 1}/{total} · Đúng {exercisesSolved}";

            if (boardSolutionText != null)
            {
                boardSolutionText.text = correct
                    ? $"[ĐÚNG {exercisesSolved}/{total}] {ex.solution}"
                    : $"[CHƯA ĐÚNG] {ex.solution}";
                boardSolutionText.color = correct
                    ? new Color(0.56f, 0.98f, 0.68f, 1f)
                    : new Color(1f, 0.58f, 0.52f, 1f);
            }

            int col = chosenIdx % 2;
            int row = chosenIdx / 2;
            handAnimTarget = new Vector2(col == 0 ? 460f : 830f, row == 0 ? 275f : 165f);
            handAnimating = true;
            handAnimTimer = 0f;

            bool finishedAll = exercisesAttempted >= total;
            currentExerciseIndex = Mathf.Min(total - 1, currentExerciseIndex + 1);
            pendingBoardAdvance = true;
            boardAdvanceToFinish = finishedAll;
            boardAdvanceAt = Time.unscaledTime + 1.15f;
        }

        void OnClickUseAi()
        {
            if (aiUsedThisSession || phase != Phase.FirstPersonBoard) return;
            var slot = GameSession.Instance?.CurrentSlot;
            int total = Mathf.Max(1, Mathf.Min(ExercisesPerSession, sessionExercises != null ? sessionExercises.Length : ExercisesPerSession));
            int quota = EquipmentEffectResolver.GetAiAutoSolveCount(total, slot);
            if (quota <= 0)
            {
                if (boardSolutionText != null)
                {
                    boardSolutionText.text = "Chưa trang bị AI! Mở Túi Đồ (B/I) để trang bị Claude Free / Gemini Ultra / Claude Ultra.";
                    boardSolutionText.color = new Color(1f, 0.80f, 0.42f, 1f);
                }
                return;
            }

            aiUsedThisSession = true;
            int remaining = Mathf.Max(0, total - exercisesAttempted);
            int passCount = Mathf.Min(quota, remaining);
            for (int k = 0; k < passCount; k++)
            {
                int qIdx = Mathf.Clamp(currentExerciseIndex + k, 0, total - 1);
                questionResults[qIdx] = 1;
                if (progressDots[qIdx] != null)
                    progressDots[qIdx].color = new Color(0.28f, 0.90f, 0.48f, 1f);
            }
            exercisesSolved += passCount;
            exercisesAttempted += passCount;
            currentStreak += passCount;
            if (currentStreak > bestStreak) bestStreak = currentStreak;
            currentExerciseIndex = Mathf.Min(total - 1, currentExerciseIndex + passCount);
            RefreshHelperButtonsState();

            if (boardSolutionText != null)
            {
                boardSolutionText.text = $"AI đã hỗ trợ giải xong {passCount} câu! (Tổng đúng: {exercisesSolved}/{total})";
                boardSolutionText.color = new Color(0.56f, 0.88f, 1f, 1f);
            }

            pendingBoardAdvance = true;
            boardAdvanceToFinish = exercisesAttempted >= total;
            boardAdvanceAt = Time.unscaledTime + 1.0f;
        }

        void UpdateChalkHandAnimation(float dt)
        {
            if (!handAnimating || chalkHandRt == null) return;
            handAnimTimer += dt;
            const float totalDur = 0.56f;
            if (handAnimTimer >= totalDur)
            {
                handAnimating = false;
                chalkHandRt.anchoredPosition = handHomePos;
                if (chalkDustImg != null) chalkDustImg.gameObject.SetActive(false);
                return;
            }

            float p = handAnimTimer / totalDur;
            Vector2 pos;
            if (p < 0.35f)
            {
                float t = Mathf.SmoothStep(0f, 1f, p / 0.35f);
                pos = Vector2.Lerp(handHomePos, handAnimTarget, t);
            }
            else if (p < 0.72f)
            {
                float w = (p - 0.35f) / 0.37f;
                pos = handAnimTarget + new Vector2(Mathf.Sin(w * Mathf.PI * 3f) * 26f, Mathf.Cos(w * Mathf.PI * 2f) * 10f);
                if (chalkDustImg != null)
                {
                    chalkDustImg.gameObject.SetActive(true);
                    chalkDustImg.rectTransform.anchoredPosition = pos + new Vector2(-148f, 128f);
                    chalkDustImg.color = new Color(0.96f, 0.98f, 0.94f, Mathf.Sin(w * Mathf.PI) * 0.45f);
                }
            }
            else
            {
                if (chalkDustImg != null) chalkDustImg.gameObject.SetActive(false);
                float t = Mathf.SmoothStep(0f, 1f, (p - 0.72f) / 0.28f);
                pos = Vector2.Lerp(handAnimTarget, handHomePos, t);
            }
            chalkHandRt.anchoredPosition = pos;
        }

        void Update()
        {
            if (!IsRunning) return;

            bool phoneOpen = IsPhoneCurrentlyOpen();
            if (!phoneOpen && Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            switch (phase)
            {
                case Phase.CoursePicker:
                    UpdatePickerHallway(dt);
                    break;
                case Phase.ClassroomCutscene:
                    UpdateClassroomCutscene(dt);
                    break;
                case Phase.Classroom:
                    UpdateClassroomNormal(dt);
                    break;
                case Phase.FirstPersonBoard:
                    UpdateChalkHandAnimation(dt);
                    if (friendWhisperBubbleGo != null && friendWhisperBubbleGo.activeSelf && Time.unscaledTime >= friendWhisperHideAt)
                        friendWhisperBubbleGo.SetActive(false);

                    if (pendingBoardAdvance && Time.unscaledTime >= boardAdvanceAt)
                    {
                        pendingBoardAdvance = false;
                        if (boardAdvanceToFinish) FinishSession();
                        else EnterFirstPersonBoard();
                        return;
                    }

                    if (!answeredCurrentBoard)
                    {
                        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SubmitBoardAnswer(0);
                        else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SubmitBoardAnswer(1);
                        else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SubmitBoardAnswer(2);
                        else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SubmitBoardAnswer(3);
                    }
                    break;
            }
        }

        void FinishSession()
        {
            phase = Phase.Result;
            pendingBoardAdvance = false;
            var q = ActiveQuest;
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            int currentDay = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);

            int totalExercises = Mathf.Max(1, Mathf.Min(ExercisesPerSession, sessionExercises != null ? sessionExercises.Length : ExercisesPerSession));
            bool won = exercisesSolved > 0;
            if (won)
            {
                if (slot != null && selectedCourse != null)
                {
                    slot.MarkCourseStudied(selectedCourse.courseId, currentDay);
                    GameSession.Instance?.SaveCurrentSlot();
                }

                int totalKnowledge = exercisesSolved;
                float bonusSan = 2f + exercisesSolved * 0.6f;
                int streakBonusCoins = bestStreak >= 2 ? bestStreak * 3 : 0;

                pendingResult = MinigameResult.Success(q.questId,
                    $"Hoàn thành {exercisesSolved}/{totalExercises} bài môn {selectedCourse?.courseName}! +{totalKnowledge} Kiến thức!",
                    bonusCoins: streakBonusCoins,
                    bonusKnowledge: totalKnowledge - q.rewardKnowledge,
                    bonusSanity: bonusSan);

                string rank = exercisesSolved >= 5 ? "RANK S" : (exercisesSolved >= 3 ? "RANK A" : "RANK B");
                Color rCol = exercisesSolved >= 5 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.20f, 0.56f, 0.32f, 1f);

                shell.ShowResult(rank, rCol, "HOÀN THÀNH BUỔI HỌC!",
                    $"Môn: <b>{selectedCourse?.courseCode} · {selectedCourse?.courseName}</b> ({CourseCatalog.GetRoomCode(selectedCourse)})\n" +
                    $"Số câu đúng: <b>{exercisesSolved}/{totalExercises}</b> · Chuỗi cao nhất: <b>×{bestStreak}</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins + streakBonusCoins} Xu</b> · <b>+{totalKnowledge} Kiến thức</b> · <b>+{bonusSan:0.#} Tinh thần</b>",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                PlayerStatsManager.EnsureInstance().AddKnowledge(-2, "Chưa giải đúng bài trên bảng");
                pendingResult = MinigameResult.Failure(q.questId,
                    $"Chưa giải đúng câu nào môn {selectedCourse?.courseName} (-2 Kiến thức)!");

                shell.ShowResult("CHƯA ĐẠT", new Color(0.58f, 0.24f, 0.20f, 1f), "CHƯA CÓ CÂU ĐÚNG (-2 KIẾN THỨC)",
                    $"Môn: <b>{selectedCourse?.courseCode} · {selectedCourse?.courseName}</b>\n" +
                    $"Số câu đúng: <b>0/{totalExercises}</b> · Bị trừ <b>-2 Kiến thức</b>. Ôn lại bài rồi lên bảng lại nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.CoursePicker;
            enteredBuildingContext = "";
            pendingBoardAdvance = false;
            handAnimating = false;
            if (cachedPhoneOverlay != null && cachedPhoneOverlay.IsOpen)
                cachedPhoneOverlay.Close();
            if (fallbackPhoneModalGo != null) fallbackPhoneModalGo.SetActive(false);
            if (phoneReminderBubbleGo != null) phoneReminderBubbleGo.SetActive(false);
            if (cutsceneSkipBtnGo != null) cutsceneSkipBtnGo.SetActive(false);
            if (raiseHandBtnGo != null) raiseHandBtnGo.SetActive(false);
            if (friendWhisperBubbleGo != null) friendWhisperBubbleGo.SetActive(false);
            HideClassroomBubble();
            pickerPlayerAvatar?.HideSpeechTag();
            classroomPlayerAvatar?.HideSpeechTag();
            fallbackLecturerAvatar?.HideSpeechTag();
            if (shell != null) shell.HideAll();
        }
    }
}
