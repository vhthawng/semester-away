using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Màn 3 (Chặng 1) — Thi Lý Thuyết tại Phòng thi Tòa B (32-bit Hi-Bit tách lớp hoàn toàn):
    /// - Xây trực tiếp trên bộ Phòng học Tòa B tách lớp (MinigameClassroomKit + 12 bàn học sinh 160x136).
    /// - Hỗ trợ chuẩn 2 nhân vật chính Nam đầu cua & Nữ tóc ngắn Polo KHTN (4 frame: viết bài 2 nhịp ↔ cúi gầm bàn tra AI sáng xanh).
    /// - Thầy Mát (lecturer-mat) làm Giám thị coi thi: viết bảng 2 nhịp → quay vai cảnh báo [!] → quay mặt cầm bảng điểm quét mắt trái/phải.
    /// - Khung điện thoại pixel góc phải dưới trượt mượt lên/xuống theo thao tác giữ/thả [SPACE], hiển thị tối giản Logo AI sáng xanh + thanh tiến độ đồng bộ góc trái.
    /// - Âm thanh trọn vẹn: nhạc nền MinigameAudioController + SFX viết bảng, trượt điện thoại, nhịp tải AI, nhịp tim căng thẳng và thoại Thầy Mát.
    /// - Toàn bộ HUD, modal hướng dẫn/kết quả và bubble thoại đồng bộ chuẩn UiModalKit + ThinWoodPanel.
    /// </summary>
    public sealed class FinalExamStage1Minigame : MonoBehaviour
    {
        enum ProctorState { WritingBack, Warning, Looking }

        const string M3ResPrefix = "FinalExam/Stage1M3/";
        const string LecturerMatPrefix = "Minigames/Lecture/Lecturers/lecturer-mat-";
        const string LectureDeskPrefix = "Minigames/Lecture/Desks/";
        const string ClassroomResPrefix = "Minigames/Classroom/";

        const float ExamDurationSec = 90f;
        const int PlayerSeatRow = 2; // Bottom row (closest to camera, unobstructed view!)
        const int PlayerSeatCol = 1; // Left-center aisle (crystal-clear focal point)

        static readonly float[] DeskColXs = { -420f, -155f, 155f, 420f };
        static readonly float[] DeskRowYs = { 62f, -94f, -252f };

        static readonly string[] ChalkLines =
        {
            "KỲ THI CUỐI KỲ I · KHTN CS2 · PHÒNG B204",
            "Môn: Giải tích & Nhập môn Lập trình  |  Thời gian: 90 phút",
            "Câu 1: Tính đạo hàm & cực trị hàm số đa biến...",
            "Câu 2: Độ phức tạp thuật toán sắp xếp & tìm kiếm...",
            "Lưu ý: Nghiêm cấm sử dụng điện thoại dưới mọi hình thức!"
        };

        static readonly string[] WritingBubbles =
        {
            "Để thầy ghi thêm phần gợi ý câu 3 lên bảng cho các em dễ làm...",
            "Nhớ trình bày rõ từng bước chứng minh nha, ghi mỗi đáp số là mất nửa điểm đó!",
            "Bài này hôm bữa trên lớp thầy giảng kỹ rồi, đi học đủ là làm vèo cái xong!",
            "Thời gian còn thoải mái, cứ bình tĩnh đọc kỹ đề đừng hấp tấp...",
            "Để coi... công thức tích phân này viết sao cho hàng dưới nhìn rõ ta...",
            "Phòng mình hôm nay im ắng chăm chỉ quá ha, tốt lắm!",
            "Bạn nào làm xong nhớ kiểm tra lại điều kiện biên của câu 2 nha!"
        };

        static readonly string[] WarnBubbles =
        {
            "Hửm...? Tiếng gì lạch cạch dưới kia vậy?",
            "Khoan đã... hình như có ánh sáng xanh dưới bàn nào đó?",
            "Ủa bàn dãy dưới kia sao cứ cúi thấp thế?"
        };

        static readonly string[] LookingBubbles =
        {
            "Tập trung vào tờ giấy thi của mình nha các em!",
            "Thầy đi coi thi mấy chục kỳ rồi, đừng qua mặt thầy nha!",
            "Ngẩng đầu lên nhìn đề, hai tay đặt lên bàn hết cho thầy!",
            "Làm bài nghiêm túc nhé, sắp hết giờ rồi đó!"
        };

        // Loaded crisp sprites (true-chibi 160x136 exam desks + 8 diverse classmates + Thầy Mát 112x112)
        readonly Sprite[] playerDeskSprites = new Sprite[4]; // 0,1 = writing; 2,3 = 3/4 sideways scrolling glowing phone!
        readonly Sprite[] classmateDeskSprites = new Sprite[8];
        Sprite matWrite0, matWrite1, matWarn, matGlare, matIdle;
        Sprite phoneFrameSp, aiStarSp, clockSp, noticeboardSp, plantSp;
        Texture2D radialGlowTex;
        Sprite softDiscSp;

        // UI & Stage refs
        Canvas canvas;
        RectTransform stageRoot;
        RectTransform cameraShakeRoot;

        // Classroom actors
        TextMeshProUGUI chalkboardText;
        RectTransform proctorRt;
        Image proctorImg;
        Image proctorShadowImg;
        RectTransform scanConeRt;
        Image scanConeImg;
        RectTransform alertPopRt;
        Image alertPopImg;
        TextMeshProUGUI alertPopTxt;

        // Proctor speech bubble (compact crisp RPG bubble above Thầy Mát)
        GameObject proctorBubbleGo;
        RectTransform proctorBubbleRt;
        TextMeshProUGUI proctorBubbleTxt;
        CanvasGroup proctorBubbleCg;

        // Protagonist desk + soft cyan under-desk glow + scrolling scan bar + rising AI sparks
        RectTransform playerDeskRt;
        Image playerDeskImg;
        Image playerDeskCyanGlow;
        RectTransform underDeskScrollBarRt;
        Image underDeskScrollBarImg;
        readonly RectTransform[] deskSparkRts = new RectTransform[3];
        readonly TextMeshProUGUI[] deskSparkTxts = new TextMeshProUGUI[3];
        RectTransform playerTagRt;

        // Sliding Under-Desk Pixel AI Smartphone (bottom-right: crisp AI logo + consistent loading bar!)
        RectTransform phoneSlideRt;
        Image phoneScreenBg;
        Image phoneLogoHaloImg;
        Image phoneAiStarImg;
        Image phoneMiniStarAImg;
        Image phoneMiniStarBImg;
        TextMeshProUGUI phoneStatusHeaderTxt;
        TextMeshProUGUI phoneProgressPctTxt;
        Image phoneProgressFill;
        TextMeshProUGUI phoneHintPillTxt;
        float phoneRevealT; // 0 = tucked under desk, 1 = raised reading AI
        float hallucinationFlashTimer;
        float writingChatterTimer;
        int writingBubbleCursor;

        // Exam Audio (Minigame BGM + crisp procedural classroom/AI/tension SFX)
        AudioSource examSfxSource;
        AudioClip sfxChalkScratch;
        AudioClip sfxPhoneSlide;
        AudioClip sfxAiTick;
        AudioClip sfxHeartbeat;
        bool musicStarted;
        bool wasHoldingLastFrame;
        float chalkSfxTimer;
        float aiTickSfxTimer;
        float heartbeatSfxTimer;
        int lastUrgentSecond = -1;

        // Diegetic screen-edge danger vignette (amber for Warning, red for Looking/Caught)
        Image vignetteTop, vignetteBottom, vignetteLeft, vignetteRight;
        float vignetteAlpha;
        Color vignetteColor = new Color(1f, 0.65f, 0.12f, 0f);

        // Red suspended stamp
        RectTransform stampRt;
        Image stampImg;
        float stampAnimT;

        // ThinWoodPanel HUD (matching Màn 1 & Màn 2!)
        Image progressFill;
        TextMeshProUGUI progressText;
        TextMeshProUGUI timerText;
        Image statusPillBg;
        TextMeshProUGUI statusPillText;

        // UiModalKit Modals (Intro & Result)
        GameObject introModalRoot;
        GameObject resultModalRoot;
        TextMeshProUGUI resultTitleTxt;
        RectTransform resultBodyRoot;
        RectTransform resultFooterRoot;
        int modalShownFrame = -1;
        bool resultIsWin;

        // Core gameplay state (100% faithful to original Màn 3 rules!)
        ProctorState proctorState = ProctorState.WritingBack;
        float stateTimer;
        float animTimer;
        float proctorX;
        float proctorY;
        float proctorTargetX;
        float proctorScanFlipTimer;
        bool proctorFacingLeft;
        float proctorPopTimer;
        int consecutiveQuickChecks;

        float timeLeft = ExamDurationSec;
        float progress;
        float displayedProgress;
        float aiSpeedMult = 1f;
        float aiHallucinationChance;
        bool usedDocBuff;
        bool hasHeistBuff;
        bool isFemalePlayer;

        float screenShakeTimer;
        bool running;
        bool caught;
        bool finishedModalOpen;
        bool previewForceHold;
        bool testHoldInput;
        float caughtCloseTimer;
        string lastFailReason = "";
        int launchedFrame = -1;
        Action<bool> onComplete;

        public bool IsRunning => running;
        public bool IsProctorSafe => proctorState == ProctorState.WritingBack;
        public bool IsProctorWarning => proctorState == ProctorState.Warning;
        public bool IsProctorLooking => proctorState == ProctorState.Looking;
        public float Progress => progress;

        public void SetTestHoldSpace(bool hold) => testHoldInput = hold;
        public void SetAiSpeedMultForTest(float mult) => aiSpeedMult = mult;
        public void ForceProctorPhaseForTest(int p) => SwitchProctorState((ProctorState)Mathf.Clamp(p, 0, 2));
        public void SelectSeatForTest(int deskIndex) { }

        public void DismissIntroForTest()
        {
            if (introModalRoot != null) introModalRoot.SetActive(false);
        }

        public void SnapPreviewForTest(int deskIndex, float progressPct, bool holdingPhone)
        {
            DismissIntroForTest();
            progress = Mathf.Clamp(progressPct, 0f, 100f);
            displayedProgress = progress;
            previewForceHold = holdingPhone;
            phoneRevealT = holdingPhone ? 1f : 0f;
            SwitchProctorState(ProctorState.WritingBack);
            stateTimer = 99f;
            UpdateProgressUi();
            UpdatePlayerDeskVisual(holdingPhone, 0f);
            UpdatePhonePanel(holdingPhone, 0f);
        }

        public void Launch(bool useDocBuff, Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            caught = false;
            finishedModalOpen = false;
            previewForceHold = false;
            testHoldInput = false;
            phoneRevealT = 0f;
            hallucinationFlashTimer = 0f;
            screenShakeTimer = 0f;
            stampAnimT = 0f;
            progress = 0f;
            displayedProgress = 0f;
            timeLeft = ExamDurationSec;
            consecutiveQuickChecks = 0;
            proctorX = 0f;
            proctorY = 178f;
            proctorTargetX = 0f;
            launchedFrame = Time.frameCount;
            wasHoldingLastFrame = false;
            chalkSfxTimer = 0.25f;
            aiTickSfxTimer = 0.12f;
            heartbeatSfxTimer = 0f;
            lastUrgentSecond = -1;

            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            isFemalePlayer = slot != null && slot.profile != null && slot.profile.gender == GenderId.Female;
            hasHeistBuff = slot != null && slot.examHeistSpeedBuff;
            usedDocBuff = useDocBuff;

            var buffs = EquipmentEffectResolver.GetCombinedBuffs();
            aiSpeedMult = Mathf.Max(1f, buffs.aiSpeedMultiplier);
            aiHallucinationChance = buffs.aiHallucinationChance;
            if (useDocBuff) aiSpeedMult += 0.30f;

            InputContextManager.SetContext(InputContext.MinigameUI);
            InitExamAudio();
            StartMinigameMusicSafely();
            LoadSprites();
            BuildUi();
            SwitchProctorState(ProctorState.WritingBack, silent: true);
            UpdateProgressUi();
            UpdatePlayerDeskVisual(false, 0f);
            UpdatePhonePanel(false, 0f);
            ShowIntroModal();
        }

        void LoadSprites()
        {
            string genderSlug = isFemalePlayer ? "female" : "male";
            for (int i = 0; i < 4; i++)
            {
                playerDeskSprites[i] = LoadSharpSprite($"{M3ResPrefix}exam-desk-{genderSlug}-{i}")
                    ?? LoadSharpSprite($"{M3ResPrefix}exam-desk-male-{i}");
            }

            for (int i = 0; i < 8; i++)
            {
                classmateDeskSprites[i] = LoadSharpSprite($"{M3ResPrefix}exam-mate-{i}")
                    ?? LoadSharpSprite($"{LectureDeskPrefix}desk-seated-{i % 6}");
            }

            matWrite0 = LoadSharpSprite($"{M3ResPrefix}mat-proctor-write-0");
            matWrite1 = LoadSharpSprite($"{M3ResPrefix}mat-proctor-write-1");
            matWarn = LoadSharpSprite($"{M3ResPrefix}mat-proctor-warn");
            matGlare = LoadSharpSprite($"{M3ResPrefix}mat-proctor-glare");
            matIdle = LoadSharpSprite($"{LecturerMatPrefix}idle");

            phoneFrameSp = LoadSharpSprite($"{ClassroomResPrefix}decor-phone-frame");
            aiStarSp = LoadSharpSprite("Minigames/Lecture/icon-ai-star");
            clockSp = LoadSharpSprite($"{ClassroomResPrefix}decor-clock");
            noticeboardSp = LoadSharpSprite($"{ClassroomResPrefix}decor-noticeboard");
            plantSp = LoadSharpSprite($"{ClassroomResPrefix}decor-plant");

            if (radialGlowTex != null) Destroy(radialGlowTex);
            radialGlowTex = BuildSoftDiscTexture(64);
            softDiscSp = Sprite.Create(radialGlowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);
        }

        static Sprite LoadSharpSprite(string resPath)
        {
            var sp = Resources.Load<Sprite>(resPath);
            if (sp != null)
            {
                if (sp.texture != null) sp.texture.filterMode = FilterMode.Point;
                return sp;
            }
            var tex = Resources.Load<Texture2D>(resPath);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 48f);
        }

        static Texture2D BuildSoftDiscTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (size - 1) * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - d, 1.85f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            // Use FinalExamAssets.CreateOverlayCanvas(31800) so ExclusiveMinigameCanvasGuard cleanly hides
            // Exploration HUD (Avatar, Clock, Minimap, Quest Panel, Backpack/Phone) while keeping [F9] working!
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamStage1Canvas", 31800);

            stageRoot = UiFactory.CreateRect("StageRoot", canvas.transform);
            UiFactory.StretchFill(stageRoot);

            cameraShakeRoot = UiFactory.CreateRect("CameraShakeRoot", stageRoot);
            UiFactory.StretchFill(cameraShakeRoot);

            // ==================== 1. MODULAR BUILDING B CLASSROOM (100% 32-bit Hi-Bit) ====================
            BuildClassroomStage(cameraShakeRoot, font);

            // ==================== 2. DIEGETIC EDGE VIGNETTE (Amber Warning / Crimson Looking) ====================
            BuildDangerVignette(stageRoot);

            // ==================== 3. SLIDING UNDER-DESK AI SMARTPHONE (Bottom-Right) ====================
            BuildSlidingPhonePanel(stageRoot, font);

            // ==================== 4. RED SUSPENDED STAMP (Centered, Punch-Scale on Caught) ====================
            stampImg = FinalExamAssets.CreateImage("SuspendedStamp", stageRoot, FinalExamAssets.PropStampSuspended, Color.white);
            stampImg.preserveAspect = true;
            stampImg.raycastTarget = false;
            stampRt = stampImg.rectTransform;
            stampRt.anchorMin = stampRt.anchorMax = stampRt.pivot = new Vector2(0.5f, 0.5f);
            stampRt.sizeDelta = new Vector2(360f, 240f);
            stampImg.enabled = false;

            // ==================== 5. CONSISTENT THINWOODPANEL HUD (Top-Left + Top-Right) ====================
            BuildTopHud(stageRoot, font);

            // ==================== 6. UIMODALKIT INTRO & RESULT MODALS ====================
            BuildIntroAndResultModals(canvas.transform, font);
        }

        void BuildClassroomStage(Transform parent, TMP_FontAsset font)
        {
            // Warm backing so no seam ever leaks at wide/tall aspect ratios
            var bgBase = UiFactory.CreatePanel("RoomBase", parent, new Color(0.89f, 0.85f, 0.77f, 1f), null, false);
            UiFactory.StretchFill(bgBase.rectTransform);

            // North Wall (Cream + Maroon lower wainscot stripe — exact Building B palette!)
            var wallRaw = MinigameHallwayKit.CreateTiledRaw("ClassroomWall", parent, MinigameClassroomKit.WallTexture, Color.white, 112f, 112f, stretchY: true);
            wallRaw.rectTransform.anchorMin = new Vector2(0f, 0.61f);
            wallRaw.rectTransform.anchorMax = Vector2.one;
            wallRaw.rectTransform.offsetMin = Vector2.zero;
            wallRaw.rectTransform.offsetMax = Vector2.zero;

            var topTrim = UiFactory.CreatePanel("CeilingTrim", parent, new Color(0.24f, 0.17f, 0.12f, 0.96f), null, false);
            topTrim.rectTransform.anchorMin = new Vector2(0f, 0.988f);
            topTrim.rectTransform.anchorMax = Vector2.one;
            topTrim.rectTransform.offsetMin = Vector2.zero;
            topTrim.rectTransform.offsetMax = Vector2.zero;

            // Cream Pan-Tile Floor
            var floorRaw = MinigameHallwayKit.CreateTiledRaw("ClassroomFloor", parent, MinigameClassroomKit.FloorTexture, Color.white, 96f, 96f, stretchY: false);
            floorRaw.rectTransform.anchorMin = Vector2.zero;
            floorRaw.rectTransform.anchorMax = new Vector2(1f, 0.615f);
            floorRaw.rectTransform.offsetMin = Vector2.zero;
            floorRaw.rectTransform.offsetMax = Vector2.zero;

            // Baseboard trim dividing wall & floor
            var baseboard = UiFactory.CreatePanel("Baseboard", parent, new Color(0.32f, 0.19f, 0.11f, 0.95f), null, false);
            baseboard.rectTransform.anchorMin = new Vector2(0f, 0.605f);
            baseboard.rectTransform.anchorMax = new Vector2(1f, 0.620f);
            baseboard.rectTransform.offsetMin = Vector2.zero;
            baseboard.rectTransform.offsetMax = Vector2.zero;

            // Centered 1440x900 classroom actor coordinate frame (identical coordinate logic to RQ03!)
            var roomFrame = UiFactory.CreateRect("ClassroomFrame", parent);
            roomFrame.anchorMin = roomFrame.anchorMax = roomFrame.pivot = new Vector2(0.5f, 0.5f);
            roomFrame.sizeDelta = new Vector2(1440f, 900f);

            // Wall Props: 4 Teal-Curtain Windows, AC, Projector, Clock, Noticeboard, 2 Potted Plants
            float[] winXs = { -575f, -415f, 415f, 575f };
            for (int i = 0; i < winXs.Length; i++)
                CreateCenterSprite(roomFrame, $"Window_{i}", MinigameClassroomKit.WindowSprite, new Vector2(winXs[i], 282f), new Vector2(96f, 82f));

            CreateCenterSprite(roomFrame, "WallACUnit", MinigameClassroomKit.AcUnitSprite, new Vector2(-240f, 386f), new Vector2(92f, 38f));
            CreateCenterSprite(roomFrame, "ProjectorScreen", MinigameClassroomKit.ProjectorSprite, new Vector2(248f, 376f), new Vector2(114f, 48f));
            if (clockSp != null) CreateCenterSprite(roomFrame, "WallClock", clockSp, new Vector2(310f, 286f), new Vector2(54f, 54f));
            if (noticeboardSp != null) CreateCenterSprite(roomFrame, "Noticeboard", noticeboardSp, new Vector2(-315f, 276f), new Vector2(96f, 62f));
            if (plantSp != null)
            {
                CreateCenterSprite(roomFrame, "PlantLeft", plantSp, new Vector2(-635f, 152f), new Vector2(68f, 86f));
                CreateCenterSprite(roomFrame, "PlantRight", plantSp, new Vector2(635f, 152f), new Vector2(68f, 86f));
            }

            // Large Green Chalkboard (center-top) + Live Chalk Lines written by Thầy Mát
            var boardImg = CreateCenterSprite(roomFrame, "Chalkboard", MinigameClassroomKit.ChalkboardSprite, new Vector2(0f, 272f), new Vector2(468f, 198f));
            chalkboardText = UiFactory.CreateText("ChalkLines", boardImg.transform, "", font,
                13.5f, new Color(0.95f, 0.98f, 0.91f, 0.94f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            chalkboardText.lineSpacing = 6f;
            chalkboardText.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.StretchFill(chalkboardText.rectTransform, 26f, 24f, 26f, 22f);

            // Wooden Lecture Podium directly below Chalkboard
            CreateCenterSprite(roomFrame, "LecturePodium", MinigameClassroomKit.PodiumSprite, new Vector2(0f, 154f), new Vector2(310f, 68f));

            // Scanning Spotlight Cone (drawn OVER floor, UNDER desks & Thầy Mát — super clean visual read!)
            var coneGo = new GameObject("ProctorScanCone", typeof(RectTransform), typeof(Image));
            coneGo.transform.SetParent(roomFrame, false);
            scanConeRt = coneGo.GetComponent<RectTransform>();
            scanConeRt.anchorMin = scanConeRt.anchorMax = new Vector2(0.5f, 0.5f);
            scanConeRt.pivot = new Vector2(0.5f, 1f);
            scanConeRt.anchoredPosition = new Vector2(0f, 170f);
            scanConeRt.sizeDelta = new Vector2(560f, 490f);
            scanConeImg = coneGo.GetComponent<Image>();
            scanConeImg.sprite = softDiscSp;
            scanConeImg.color = new Color(1f, 0.36f, 0.24f, 0f);
            scanConeImg.raycastTarget = false;

            // Thầy Mát Proctor Actor Rig (exact crisp 112x112 proportions -> 134x134 UI size)
            var procGo = new GameObject("ThayMatProctorRig", typeof(RectTransform));
            procGo.transform.SetParent(roomFrame, false);
            proctorRt = procGo.GetComponent<RectTransform>();
            proctorRt.anchorMin = proctorRt.anchorMax = new Vector2(0.5f, 0.5f);
            proctorRt.pivot = new Vector2(0.5f, 0f);
            proctorRt.anchoredPosition = new Vector2(0f, 168f);
            proctorRt.sizeDelta = new Vector2(138f, 138f);

            proctorShadowImg = UiFactory.CreatePanel("Shadow", proctorRt, new Color(0.08f, 0.05f, 0.03f, 0.36f), softDiscSp, false);
            proctorShadowImg.rectTransform.anchorMin = proctorShadowImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            proctorShadowImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            proctorShadowImg.rectTransform.anchoredPosition = new Vector2(0f, 7f);
            proctorShadowImg.rectTransform.sizeDelta = new Vector2(74f, 20f);

            proctorImg = UiFactory.CreatePanel("ProctorSprite", proctorRt, Color.white, matWrite0 ?? matIdle, false);
            proctorImg.preserveAspect = true;
            UiFactory.StretchFill(proctorImg.rectTransform);

            // Warning [!] Pop-in Badge right beside Thầy Mát's head
            var alertGo = new GameObject("WarningPopBadge", typeof(RectTransform), typeof(Image));
            alertGo.transform.SetParent(proctorRt, false);
            alertPopRt = alertGo.GetComponent<RectTransform>();
            alertPopRt.anchorMin = alertPopRt.anchorMax = new Vector2(0.5f, 1f);
            alertPopRt.pivot = new Vector2(0.5f, 0.5f);
            alertPopRt.anchoredPosition = new Vector2(46f, -14f);
            alertPopRt.sizeDelta = new Vector2(44f, 44f);
            alertPopImg = alertGo.GetComponent<Image>();
            alertPopImg.sprite = UiDesignTokens.ThinWoodPanel;
            alertPopImg.type = Image.Type.Sliced;
            alertPopImg.pixelsPerUnitMultiplier = 3.8f;
            alertPopImg.color = new Color(1f, 0.84f, 0.24f, 1f);
            alertPopImg.raycastTarget = false;
            alertPopTxt = UiFactory.CreateText("AlertExclaim", alertPopRt, "!", font, 24f,
                new Color(0.68f, 0.08f, 0.04f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(alertPopTxt.rectTransform);
            alertGo.SetActive(false);

            // 12 Modular Student Exam Desks (3 rows x 4 cols — back-to-front draw order for clean overlap!)
            int variantCursor = 0;
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    bool isPlayer = (r == PlayerSeatRow && c == PlayerSeatCol);
                    Vector2 pos = new Vector2(DeskColXs[c], DeskRowYs[r]);

                    // Soft floor contact shadow under every desk
                    var dSh = UiFactory.CreatePanel($"DeskShadow_{r}_{c}", roomFrame,
                        new Color(0.08f, 0.05f, 0.03f, 0.22f), softDiscSp, false);
                    dSh.rectTransform.anchorMin = dSh.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    dSh.rectTransform.anchoredPosition = pos + new Vector2(0f, -56f);
                    dSh.rectTransform.sizeDelta = new Vector2(188f, 38f);

                    if (isPlayer)
                    {
                        // Soft golden seat highlight ring so player immediately recognizes their desk
                        var seatHalo = UiFactory.CreatePanel("PlayerSeatRing", roomFrame,
                            new Color(1f, 0.86f, 0.30f, 0.26f), softDiscSp, false);
                        seatHalo.rectTransform.anchorMin = seatHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        seatHalo.rectTransform.anchoredPosition = pos + new Vector2(0f, -38f);
                        seatHalo.rectTransform.sizeDelta = new Vector2(226f, 76f);

                        // Protagonist Exam Desk (exact 160x136 aspect -> 196x166 crisp pixel art!)
                        playerDeskImg = CreateCenterSprite(roomFrame, "PlayerExamDesk", playerDeskSprites[0], pos, new Vector2(196f, 166f));
                        playerDeskRt = playerDeskImg.rectTransform;

                        // Smooth cyan screen-glow halo centered cleanly over the visible sideways smartphone (right side of protagonist!)
                        playerDeskCyanGlow = UiFactory.CreatePanel("UnderDeskCyanGlow", playerDeskRt,
                            new Color(0.24f, 0.92f, 1f, 0f), softDiscSp, false);
                        playerDeskCyanGlow.rectTransform.anchorMin = playerDeskCyanGlow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        playerDeskCyanGlow.rectTransform.anchoredPosition = new Vector2(26f, -4f);
                        playerDeskCyanGlow.rectTransform.sizeDelta = new Vector2(88f, 64f);

                        // Subtle glowing cyan shimmer pulsing right beside the held smartphone screen
                        underDeskScrollBarImg = UiFactory.CreatePanel("UnderDeskScrollBar", playerDeskRt,
                            new Color(0.58f, 0.98f, 1f, 0f), null, false);
                        underDeskScrollBarRt = underDeskScrollBarImg.rectTransform;
                        underDeskScrollBarRt.anchorMin = underDeskScrollBarRt.anchorMax = new Vector2(0.5f, 0.5f);
                        underDeskScrollBarRt.anchoredPosition = new Vector2(26f, -4f);
                        underDeskScrollBarRt.sizeDelta = new Vector2(18f, 4f);

                        // 3 animated floating AI formula glyphs rising cleanly from the visible glowing phone!
                        string[] sparkLabels = { "AI", "f'(x)", "OK!" };
                        for (int s = 0; s < 3; s++)
                        {
                            var spTxt = UiFactory.CreateText($"DeskAiSpark_{s}", playerDeskRt, sparkLabels[s], font,
                                13f, new Color(0.54f, 0.96f, 1f, 0f), TextAlignmentOptions.Center, FontStyles.Bold);
                            spTxt.outlineWidth = 0.22f;
                            spTxt.outlineColor = new Color(0.04f, 0.14f, 0.22f, 0.95f);
                            spTxt.textWrappingMode = TextWrappingModes.NoWrap;
                            var sRt = spTxt.rectTransform;
                            sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, 0.5f);
                            sRt.sizeDelta = new Vector2(46f, 20f);
                            sRt.anchoredPosition = new Vector2(24f + (s - 1) * 20f, 4f);
                            deskSparkRts[s] = sRt;
                            deskSparkTxts[s] = spTxt;
                        }

                        // Compact floating golden "BẠN" pointer chip right above protagonist's head
                        var tagBg = UiFactory.CreatePanel("PlayerSeatTag", roomFrame,
                            UiDesignTokens.PrimaryButtonTint, UiDesignTokens.ThinWoodPanel, false, 4.4f);
                        playerTagRt = tagBg.rectTransform;
                        playerTagRt.anchorMin = playerTagRt.anchorMax = new Vector2(0.5f, 0.5f);
                        playerTagRt.anchoredPosition = pos + new Vector2(0f, 92f);
                        playerTagRt.sizeDelta = new Vector2(64f, 24f);
                        var tagTxt = UiFactory.CreateText("TagTxt", playerTagRt, "BẠN", font,
                            11.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
                        UiFactory.StretchFill(tagTxt.rectTransform, 4f, 1f, 4f, 1f);
                        tagTxt.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                    else
                    {
                        Sprite mateSp = classmateDeskSprites[variantCursor % classmateDeskSprites.Length];
                        variantCursor++;
                        CreateCenterSprite(roomFrame, $"ExamDesk_{r}_{c}", mateSp, pos, new Vector2(196f, 166f));
                    }
                }
            }

            // Thầy Mát Floating RPG Speech Bubble (drawn ABOVE desks, neatly offset beside Thầy Mát so it NEVER hits top HUD!)
            proctorBubbleGo = new GameObject("ProctorSpeechBubble", typeof(RectTransform), typeof(CanvasGroup));
            proctorBubbleGo.transform.SetParent(roomFrame, false);
            proctorBubbleRt = proctorBubbleGo.GetComponent<RectTransform>();
            proctorBubbleRt.anchorMin = proctorBubbleRt.anchorMax = new Vector2(0.5f, 0.5f);
            proctorBubbleRt.pivot = new Vector2(0.5f, 0f);
            proctorBubbleRt.anchoredPosition = new Vector2(170f, 260f);
            proctorBubbleRt.sizeDelta = new Vector2(360f, 54f);
            proctorBubbleCg = proctorBubbleGo.GetComponent<CanvasGroup>();
            proctorBubbleCg.blocksRaycasts = false;
            proctorBubbleCg.alpha = 0f;

            var bOuter = UiFactory.CreatePanel("BubbleBorder", proctorBubbleRt, new Color(0.24f, 0.15f, 0.09f, 1f), null, false);
            UiFactory.StretchFill(bOuter.rectTransform);
            var bFill = UiFactory.CreatePanel("BubbleFill", bOuter.transform, new Color(0.99f, 0.96f, 0.89f, 0.98f), null, false);
            UiFactory.StretchFill(bFill.rectTransform, 3f, 3f, 3f, 3f);
            proctorBubbleTxt = UiFactory.CreateText("BubbleText", bFill.transform, "", font,
                14f, new Color(0.19f, 0.11f, 0.06f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            proctorBubbleTxt.enableAutoSizing = true;
            proctorBubbleTxt.fontSizeMin = 10.5f;
            proctorBubbleTxt.fontSizeMax = 14f;
            proctorBubbleTxt.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.StretchFill(proctorBubbleTxt.rectTransform, 12f, 5f, 12f, 5f);
            proctorBubbleGo.SetActive(false);
        }

        void BuildDangerVignette(Transform parent)
        {
            vignetteTop = CreateEdgeBand(parent, "VigTop", new Vector2(0f, 0.955f), Vector2.one);
            vignetteBottom = CreateEdgeBand(parent, "VigBottom", Vector2.zero, new Vector2(1f, 0.045f));
            vignetteLeft = CreateEdgeBand(parent, "VigLeft", Vector2.zero, new Vector2(0.025f, 1f));
            vignetteRight = CreateEdgeBand(parent, "VigRight", new Vector2(0.975f, 0f), Vector2.one);
        }

        static Image CreateEdgeBand(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var img = UiFactory.CreatePanel(name, parent, new Color(1f, 0.6f, 0.1f, 0f), null, false);
            img.rectTransform.anchorMin = min;
            img.rectTransform.anchorMax = max;
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
            return img;
        }

        void BuildSlidingPhonePanel(Transform parent, TMP_FontAsset font)
        {
            // Bottom-Right container that slides smoothly UP when [SPACE] is held & tucks DOWN when released!
            phoneSlideRt = UiFactory.CreateRect("SlidingAiPhoneRig", parent);
            phoneSlideRt.anchorMin = phoneSlideRt.anchorMax = phoneSlideRt.pivot = new Vector2(1f, 0f);
            phoneSlideRt.sizeDelta = new Vector2(224f, 356f);
            phoneSlideRt.anchoredPosition = new Vector2(-24f, -298f);

            // Top wooden peek-tab visible even when phone is tucked under the desk!
            var peekTab = UiFactory.CreatePanel("PhonePeekHint", phoneSlideRt, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.6f);
            var tabRt = peekTab.rectTransform;
            tabRt.anchorMin = new Vector2(-0.04f, 1f);
            tabRt.anchorMax = new Vector2(1.04f, 1f);
            tabRt.pivot = new Vector2(0.5f, 0f);
            tabRt.anchoredPosition = new Vector2(0f, 4f);
            tabRt.sizeDelta = new Vector2(0f, 36f);

            phoneHintPillTxt = UiFactory.CreateText("PeekTxt", tabRt, "GIỮ [SPACE] · TRA AI", font,
                12f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            phoneHintPillTxt.textWrappingMode = TextWrappingModes.NoWrap;
            phoneHintPillTxt.enableAutoSizing = true;
            phoneHintPillTxt.fontSizeMin = 9.5f;
            phoneHintPillTxt.fontSizeMax = 12f;
            UiFactory.StretchFill(phoneHintPillTxt.rectTransform, 10f, 2f, 10f, 2f);

            // Soft cyan ambient glow behind phone frame
            var glowBack = UiFactory.CreatePanel("PhoneGlow", phoneSlideRt, new Color(0.24f, 0.86f, 1f, 0.34f), softDiscSp, false);
            UiFactory.StretchFill(glowBack.rectTransform, -24f, -16f, -24f, -16f);

            // IMPORTANT: Draw decor-phone-frame FIRST (its interior is opaque dark navy!) so the glowing cyan AI
            // screen draws cleanly INSIDE the bezel on top of it!
            if (phoneFrameSp != null)
            {
                var bezel = UiFactory.CreatePanel("PhonePixelFrame", phoneSlideRt, Color.white, phoneFrameSp, false);
                bezel.preserveAspect = false;
                UiFactory.StretchFill(bezel.rectTransform);
            }

            // Clean minimalist AI screen inside bezel: glowing AI logo + status/percentage + matching progress bar!
            phoneScreenBg = UiFactory.CreatePanel("PhoneScreenBg", phoneSlideRt, new Color(0.06f, 0.12f, 0.22f, 0.98f), null, false);
            UiFactory.StretchFill(phoneScreenBg.rectTransform, 14f, 16f, 14f, 26f);

            // Soft radial aura pulsing behind the centered AI logo
            phoneLogoHaloImg = UiFactory.CreatePanel("AiLogoHalo", phoneScreenBg.transform, new Color(0.32f, 0.78f, 1f, 0.38f), softDiscSp, false);
            phoneLogoHaloImg.rectTransform.anchorMin = phoneLogoHaloImg.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            phoneLogoHaloImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            phoneLogoHaloImg.rectTransform.anchoredPosition = Vector2.zero;
            phoneLogoHaloImg.rectTransform.sizeDelta = new Vector2(148f, 148f);

            // Centerpiece 4-point AI Star Logo (clean iconic vector-pixel mark, no cluttered chat walls!)
            if (aiStarSp != null)
            {
                phoneAiStarImg = UiFactory.CreatePanel("AiCenterLogo", phoneScreenBg.transform, Color.white, aiStarSp, false);
                phoneAiStarImg.preserveAspect = true;
                phoneAiStarImg.rectTransform.anchorMin = phoneAiStarImg.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                phoneAiStarImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                phoneAiStarImg.rectTransform.anchoredPosition = Vector2.zero;
                phoneAiStarImg.rectTransform.sizeDelta = new Vector2(96f, 96f);

                // Two delicate accent sparkle stars beside the main logo
                phoneMiniStarAImg = UiFactory.CreatePanel("AiMiniStarA", phoneScreenBg.transform, new Color(0.66f, 0.95f, 1f, 0.85f), aiStarSp, false);
                phoneMiniStarAImg.preserveAspect = true;
                phoneMiniStarAImg.rectTransform.anchorMin = phoneMiniStarAImg.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                phoneMiniStarAImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                phoneMiniStarAImg.rectTransform.anchoredPosition = new Vector2(46f, 40f);
                phoneMiniStarAImg.rectTransform.sizeDelta = new Vector2(24f, 24f);

                phoneMiniStarBImg = UiFactory.CreatePanel("AiMiniStarB", phoneScreenBg.transform, new Color(0.76f, 0.66f, 1f, 0.78f), aiStarSp, false);
                phoneMiniStarBImg.preserveAspect = true;
                phoneMiniStarBImg.rectTransform.anchorMin = phoneMiniStarBImg.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
                phoneMiniStarBImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                phoneMiniStarBImg.rectTransform.anchoredPosition = new Vector2(-46f, -34f);
                phoneMiniStarBImg.rectTransform.sizeDelta = new Vector2(18f, 18f);
            }

            // Concise centered label right below the AI Logo
            phoneStatusHeaderTxt = UiFactory.CreateText("AiLogoLabel", phoneScreenBg.transform, "KHTN AI", font,
                15f, new Color(0.78f, 0.96f, 1f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            phoneStatusHeaderTxt.textWrappingMode = TextWrappingModes.NoWrap;
            phoneStatusHeaderTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.31f);
            phoneStatusHeaderTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.41f);
            phoneStatusHeaderTxt.rectTransform.offsetMin = Vector2.zero;
            phoneStatusHeaderTxt.rectTransform.offsetMax = Vector2.zero;

            // Percentage readout matching the Top-Left HUD BannerGold typography
            phoneProgressPctTxt = UiFactory.CreateText("PhoneProgPct", phoneScreenBg.transform, "0%", font,
                15f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            phoneProgressPctTxt.textWrappingMode = TextWrappingModes.NoWrap;
            phoneProgressPctTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.22f);
            phoneProgressPctTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.31f);
            phoneProgressPctTxt.rectTransform.offsetMin = Vector2.zero;
            phoneProgressPctTxt.rectTransform.offsetMax = Vector2.zero;

            // Loading bar underneath styled 100% consistently with the Top-Left progress bar!
            var barFrame = UiFactory.CreatePanel("PhoneProgFrame", phoneScreenBg.transform, new Color(0.38f, 0.26f, 0.16f, 0.92f), null, false);
            barFrame.rectTransform.anchorMin = new Vector2(0.10f, 0.145f);
            barFrame.rectTransform.anchorMax = new Vector2(0.90f, 0.190f);
            barFrame.rectTransform.offsetMin = Vector2.zero;
            barFrame.rectTransform.offsetMax = Vector2.zero;

            var pTrack = UiFactory.CreatePanel("PhoneProgTrack", barFrame.transform, new Color(0.06f, 0.04f, 0.02f, 0.86f), null, false);
            UiFactory.StretchFill(pTrack.rectTransform, 2f, 2f, 2f, 2f);

            phoneProgressFill = UiFactory.CreatePanel("PhoneProgFill", pTrack.transform, new Color(0.24f, 0.80f, 0.98f, 1f), null, false);
            phoneProgressFill.rectTransform.anchorMin = Vector2.zero;
            phoneProgressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            phoneProgressFill.rectTransform.offsetMin = Vector2.zero;
            phoneProgressFill.rectTransform.offsetMax = Vector2.zero;
        }

        void BuildTopHud(Transform parent, TMP_FontAsset font)
        {
            // Top-Left Progress Pill (ThinWoodPanel @ ppu 3.0f — 100% consistent with Màn 1 & Màn 2!)
            var leftPill = UiFactory.CreatePanel("ExamHeaderPill", parent, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.0f);
            var lRt = leftPill.rectTransform;
            lRt.anchorMin = lRt.anchorMax = lRt.pivot = new Vector2(0f, 1f);
            lRt.anchoredPosition = new Vector2(20f, -16f);
            lRt.sizeDelta = new Vector2(450f, 60f);

            string buffSuffix = "";
            if (usedDocBuff && hasHeistBuff) buffSuffix = " · +50% Buff";
            else if (usedDocBuff) buffSuffix = " · Photo +30%";
            else if (hasHeistBuff) buffSuffix = " · Đề trộm +20%";

            var titleTxt = UiFactory.CreateText("Title", lRt, "CHẶNG 1 · THI LÝ THUYẾT" + buffSuffix, font,
                14f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.40f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.76f, 0.92f);
            titleTxt.rectTransform.offsetMin = new Vector2(18f, 0f);
            titleTxt.rectTransform.offsetMax = Vector2.zero;
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;
            titleTxt.overflowMode = TextOverflowModes.Ellipsis;

            progressText = UiFactory.CreateText("ProgPct", lRt, "0%", font,
                15f, UiTheme.BannerGold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            progressText.rectTransform.anchorMin = new Vector2(0.76f, 0.40f);
            progressText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            progressText.rectTransform.offsetMin = Vector2.zero;
            progressText.rectTransform.offsetMax = new Vector2(-18f, 0f);
            progressText.textWrappingMode = TextWrappingModes.NoWrap;

            var track = UiFactory.CreatePanel("ProgressTrack", lRt, new Color(0.06f, 0.04f, 0.02f, 0.72f), null, false);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.offsetMin = new Vector2(18f, 12f);
            track.rectTransform.offsetMax = new Vector2(-18f, 19f);

            progressFill = UiFactory.CreatePanel("ProgressFill", track.transform, new Color(0.24f, 0.80f, 0.98f, 1f), null, false);
            progressFill.rectTransform.anchorMin = Vector2.zero;
            progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            progressFill.rectTransform.offsetMin = Vector2.zero;
            progressFill.rectTransform.offsetMax = Vector2.zero;

            // Top-Right Strip: Proctor Status Pill + Timer Pill + Exit Button (all ThinWoodPanel!)
            var rightStrip = UiFactory.CreateRect("TopRightStrip", parent);
            rightStrip.anchorMin = rightStrip.anchorMax = rightStrip.pivot = new Vector2(1f, 1f);
            rightStrip.anchoredPosition = new Vector2(-20f, -18f);
            rightStrip.sizeDelta = new Vector2(540f, 46f);

            var hlg = rightStrip.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            statusPillBg = UiFactory.CreatePanel("ProctorStatusPill", rightStrip, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.4f);
            var stLe = statusPillBg.gameObject.AddComponent<LayoutElement>();
            stLe.preferredWidth = 258f;
            stLe.preferredHeight = 44f;
            statusPillText = UiFactory.CreateText("StatusTxt", statusPillBg.transform, "Thầy Mát đang viết bảng", font,
                13.5f, new Color(0.76f, 0.98f, 0.80f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            statusPillText.textWrappingMode = TextWrappingModes.NoWrap;
            statusPillText.enableAutoSizing = true;
            statusPillText.fontSizeMin = 10.5f;
            statusPillText.fontSizeMax = 13.5f;
            UiFactory.StretchFill(statusPillText.rectTransform, 10f, 4f, 10f, 4f);

            var timerPill = UiFactory.CreatePanel("TimerPill", rightStrip, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.4f);
            var tmLe = timerPill.gameObject.AddComponent<LayoutElement>();
            tmLe.preferredWidth = 114f;
            tmLe.preferredHeight = 44f;
            timerText = UiFactory.CreateText("TimerTxt", timerPill.transform, "01:30", font,
                16f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            timerText.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.StretchFill(timerText.rectTransform, 8f, 2f, 8f, 2f);

            UiModalKit.CreateActionButton(rightStrip, "ExitBtn", "Thoát [ESC]", font,
                primary: false, onClick: () => Close(false), preferredHeight: 44f, preferredWidth: 118f, maxFontSize: 13f);
        }

        void BuildIntroAndResultModals(Transform parent, TMP_FontAsset font)
        {
            // Intro Modal (100% UiModalKit!)
            var intro = UiModalKit.CreateStandardModal(
                parent,
                "Stage1IntroModal",
                "CHẶNG 1 · PHÒNG THI LÝ THUYẾT (TÒA B · B204)",
                new Vector2(680f, 360f),
                font, font, withDimBackdrop: true, onClose: () => Close(false));
            introModalRoot = intro.overlayRoot;

            UiModalKit.AddInfoRow(intro.bodyRoot, "TRA AI",
                "Khi Thầy Mát <b>quay lưng viết bảng</b>: <b>GIỮ [SPACE]</b> (hoặc giữ Chuột trái) để tra AI dưới gầm bàn.",
                font, font, highlightCard: false);
            UiModalKit.AddInfoRow(intro.bodyRoot, "CẢNH BÁO",
                "Khi Thầy Mát khựng phấn ngoảnh đầu <b>[!]</b> hoặc quay xuống quan sát: <b>THẢ PHÍM NGAY</b> để giả vờ viết bài!",
                font, font, highlightCard: false);

            string goalLine = "Đạt <b>100% Tiến độ</b> trước khi hết 01:30 để qua Môn 1 (mỗi ngày chỉ thi 1 lượt).";
            if (usedDocBuff) goalLine += " Đã kích hoạt <b>Tài liệu Tiệm Photo (+30% tốc độ)</b>!";
            else if (hasHeistBuff) goalLine += " Đã kích hoạt <b>Buff Đề thi (+20% tốc độ)</b>!";
            UiModalKit.AddInfoRow(intro.bodyRoot, "MỤC TIÊU", goalLine, font, font, highlightCard: true);

            UiModalKit.CreateActionButton(intro.footerRoot, "StartExamBtn", "BẮT ĐẦU LÀM BÀI  [Space]", font,
                primary: true, onClick: DismissIntroModal, preferredHeight: 44f, preferredWidth: 290f, maxFontSize: 15f);
            introModalRoot.SetActive(false);

            // Result Modal (100% UiModalKit!)
            var res = UiModalKit.CreateStandardModal(
                parent,
                "Stage1ResultModal",
                "KẾT QUẢ CHẶNG 1",
                new Vector2(670f, 340f),
                font, font, withDimBackdrop: true, onClose: null);
            resultModalRoot = res.overlayRoot;
            resultTitleTxt = res.titleText;
            resultBodyRoot = res.bodyRoot;
            resultFooterRoot = res.footerRoot;
            resultModalRoot.SetActive(false);
        }

        void ShowIntroModal()
        {
            modalShownFrame = Time.frameCount;
            if (introModalRoot != null)
            {
                introModalRoot.transform.SetAsLastSibling();
                introModalRoot.SetActive(true);
            }
        }

        void DismissIntroModal()
        {
            if (introModalRoot != null) introModalRoot.SetActive(false);
            chalkSfxTimer = 0.15f;
            var audio = MinigameAudioController.EnsureInstance();
            audio?.PlayClick();
            audio?.PlayNpcChatter();
        }

        void ShowResultModal(bool won, string title, string row1Tag, string row1Text, string row2Tag, string row2Text, string btnLabel)
        {
            if (finishedModalOpen) return;
            finishedModalOpen = true;
            resultIsWin = won;
            modalShownFrame = Time.frameCount;

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (resultTitleTxt != null) resultTitleTxt.text = title;
            UiModalKit.ClearChildren(resultBodyRoot);
            UiModalKit.ClearChildren(resultFooterRoot);

            UiModalKit.AddInfoRow(resultBodyRoot, row1Tag, row1Text, font, font, highlightCard: won);
            UiModalKit.AddInfoRow(resultBodyRoot, row2Tag, row2Text, font, font, highlightCard: !won);
            UiModalKit.CreateActionButton(resultFooterRoot, "ConfirmResultBtn", btnLabel, font,
                primary: true, onClick: () => Close(won), preferredHeight: 44f, preferredWidth: 300f, maxFontSize: 15f);

            if (resultModalRoot != null)
            {
                resultModalRoot.transform.SetAsLastSibling();
                resultModalRoot.SetActive(true);
            }
        }

        static Image CreateCenterSprite(Transform parent, string name, Sprite sp, Vector2 pos, Vector2 size)
        {
            var img = UiFactory.CreatePanel(name, parent, sp != null ? Color.white : new Color(0.55f, 0.45f, 0.35f, 1f), sp, false);
            img.preserveAspect = sp != null;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return img;
        }

        void SwitchProctorState(ProctorState next, bool silent = false)
        {
            ProctorState prev = proctorState;
            proctorState = next;
            float tension = Mathf.Clamp01(progress / 100f);

            switch (next)
            {
                case ProctorState.WritingBack:
                {
                    bool quickDoubleCheck = prev == ProctorState.Looking && consecutiveQuickChecks < 2
                        && UnityEngine.Random.value < (0.36f + tension * 0.22f);
                    if (quickDoubleCheck)
                    {
                        consecutiveQuickChecks++;
                        stateTimer = UnityEngine.Random.Range(0.48f, 0.95f);
                    }
                    else
                    {
                        consecutiveQuickChecks = 0;
                        float minSafe = Mathf.Lerp(1.10f, 0.68f, tension);
                        float maxSafe = Mathf.Lerp(2.75f, 1.85f, tension);
                        stateTimer = UnityEngine.Random.Range(minSafe, maxSafe);
                    }

                    proctorTargetX = UnityEngine.Random.Range(-110f, 110f);
                    if (alertPopRt != null) alertPopRt.gameObject.SetActive(false);
                    if (proctorImg != null)
                    {
                        proctorImg.sprite = matWrite0 ?? matIdle;
                        proctorImg.rectTransform.localScale = Vector3.one;
                    }
                    // Thầy Mát speaks naturally even while facing and writing on the chalkboard!
                    writingChatterTimer = UnityEngine.Random.Range(2.1f, 3.2f);
                    chalkSfxTimer = 0.20f;
                    ShowProctorBubble(WritingBubbles[writingBubbleCursor % WritingBubbles.Length], playChatter: !silent);
                    writingBubbleCursor++;
                    SetStatusPill("An toàn · Thầy Mát đang viết bảng", new Color(0.76f, 0.98f, 0.80f, 1f), Color.white);
                    break;
                }
                case ProctorState.Warning:
                {
                    stateTimer = UnityEngine.Random.Range(Mathf.Lerp(0.45f, 0.34f, tension), Mathf.Lerp(0.68f, 0.52f, tension));
                    proctorPopTimer = 0.16f;
                    if (alertPopRt != null)
                    {
                        alertPopRt.gameObject.SetActive(true);
                        alertPopRt.localScale = Vector3.one * 1.45f;
                    }
                    if (proctorImg != null)
                    {
                        proctorImg.sprite = matWarn ?? matGlare ?? matIdle;
                        proctorImg.rectTransform.localScale = new Vector3(1.06f, 0.95f, 1f);
                    }
                    ShowProctorBubble(WarnBubbles[UnityEngine.Random.Range(0, WarnBubbles.Length)], playChatter: !silent);
                    SetStatusPill("CẢNH BÁO! Thầy đang quay đầu!", new Color(1f, 0.90f, 0.38f, 1f), new Color(1f, 0.92f, 0.72f, 1f));
                    if (!silent) MinigameAudioController.EnsureInstance()?.PlayPop();
                    break;
                }
                case ProctorState.Looking:
                {
                    stateTimer = UnityEngine.Random.Range(0.82f, 2.25f);
                    proctorScanFlipTimer = 0f;
                    proctorFacingLeft = UnityEngine.Random.value < 0.5f;
                    proctorPopTimer = 0.14f;
                    heartbeatSfxTimer = 0.65f;
                    if (alertPopRt != null) alertPopRt.gameObject.SetActive(false);
                    if (proctorImg != null)
                    {
                        proctorImg.sprite = matGlare ?? matIdle;
                        proctorImg.rectTransform.localScale = new Vector3(proctorFacingLeft ? -1f : 1f, 1f, 1f);
                    }
                    ShowProctorBubble(LookingBubbles[UnityEngine.Random.Range(0, LookingBubbles.Length)], playChatter: !silent);
                    SetStatusPill("NGUY HIỂM! Thầy đang quét lớp!", new Color(1f, 0.48f, 0.44f, 1f), new Color(1f, 0.76f, 0.74f, 1f));
                    if (!silent)
                    {
                        MinigameAudioController.EnsureInstance()?.PlayClink();
                        PlayExamSfx(sfxHeartbeat, 0.36f, 1.0f);
                    }
                    break;
                }
            }
        }

        void SetStatusPill(string text, Color inkColor, Color bgTint)
        {
            if (statusPillText != null)
            {
                statusPillText.text = text;
                statusPillText.color = inkColor;
            }
            if (statusPillBg != null) statusPillBg.color = bgTint;
        }

        void ShowProctorBubble(string text, bool playChatter = false)
        {
            if (proctorBubbleGo == null || proctorBubbleTxt == null) return;
            proctorBubbleTxt.text = text;
            proctorBubbleGo.SetActive(true);
            if (playChatter) MinigameAudioController.EnsureInstance()?.PlayNpcChatter();
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null || stageRoot == null) { running = false; return; }

            float dt = Time.unscaledDeltaTime;

            // 1. Handle Intro Modal
            if (introModalRoot != null && introModalRoot.activeSelf)
            {
                if (Time.frameCount != modalShownFrame)
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E))
                        DismissIntroModal();
                    else if (Input.GetKeyDown(KeyCode.Escape))
                        Close(false);
                }
                return;
            }

            // 2. Handle Result Modal
            if (finishedModalOpen)
            {
                if (Time.frameCount != modalShownFrame &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)))
                {
                    Close(resultIsWin);
                }
                return;
            }

            // 3. Handle Caught Dramatic Beat (Stamp punch + camera shake -> Result Modal)
            if (caught)
            {
                UpdateScreenShake(dt);
                UpdateStampAnimation(dt);
                UpdateDangerVignette(dt);
                caughtCloseTimer -= dt;
                if (caughtCloseTimer <= 0f)
                {
                    ShowResultModal(
                        won: false,
                        title: "ĐÌNH CHỈ THI · CHƯA QUA CHẶNG 1",
                        row1Tag: "LÝ DO",
                        row1Text: lastFailReason,
                        row2Tag: "HẬU QUẢ",
                        row2Text: "Bạn đã dùng hết 1/1 lượt thi hôm nay (-15 Tinh thần). Hãy về <b>Phòng trọ P.204</b> ngủ qua ngày mới rồi quay lại Tòa B thi lại!",
                        btnLabel: "ĐÓNG  [Space]");
                }
                return;
            }

            if (Time.frameCount != launchedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                Close(false);
                return;
            }

            // 4. Countdown Timer (+ subtle tick during final 15 seconds!)
            timeLeft = Mathf.Max(0f, timeLeft - dt);
            if (timeLeft > 0f && timeLeft <= 15f)
            {
                int sec = Mathf.CeilToInt(timeLeft);
                if (sec != lastUrgentSecond)
                {
                    lastUrgentSecond = sec;
                    MinigameAudioController.EnsureInstance()?.PlayClick();
                }
            }
            if (timerText != null)
            {
                timerText.text = $"{Mathf.FloorToInt(timeLeft / 60f):00}:{Mathf.FloorToInt(timeLeft % 60f):00}";
                timerText.color = timeLeft <= 20f
                    ? Color.Lerp(new Color(1f, 0.36f, 0.32f, 1f), UiTheme.BannerGold, Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)))
                    : UiTheme.BannerGold;
            }
            if (timeLeft <= 0f)
            {
                TriggerFail("Hết giờ làm bài! Bạn chưa kịp hoàn thành 100% đề thi Lý thuyết.", showStamp: false);
                return;
            }

            // 5. Proctor State Machine + Smooth Multi-Frame Animation
            stateTimer -= dt;
            animTimer += dt;
            UpdateProctorVisuals(dt);

            if (stateTimer <= 0f)
            {
                if (proctorState == ProctorState.WritingBack)
                {
                    SwitchProctorState(ProctorState.Warning);
                }
                else if (proctorState == ProctorState.Warning)
                {
                    bool fakeOut = UnityEngine.Random.value < 0.22f;
                    SwitchProctorState(fakeOut ? ProctorState.WritingBack : ProctorState.Looking);
                }
                else
                {
                    SwitchProctorState(ProctorState.WritingBack);
                }
            }

            // 6. Player Input (ignore mouse hold if cursor is over top-right Exit button!)
            bool mouseHeldOnStage = Input.GetMouseButton(0) &&
                (EventSystem.current == null || !IsPointerOverButton());
            bool holding = previewForceHold || testHoldInput || Input.GetKey(KeyCode.Space) || mouseHeldOnStage;

            // Tactile phone slide-up / tuck-down SFX on hold edge transition
            if (holding != wasHoldingLastFrame)
            {
                wasHoldingLastFrame = holding;
                PlayExamSfx(sfxPhoneSlide, 0.28f, holding ? 1.08f : 0.78f);
                if (holding) aiTickSfxTimer = 0.08f;
            }

            // 7. Apply Core Progress & Caught Detection
            if (holding && !previewForceHold)
            {
                if (proctorState == ProctorState.Looking)
                {
                    TriggerFail("BỊ BẮT QUẢ TANG! Thầy Mát thấy bạn đang tra AI dưới gầm bàn!", showStamp: true);
                    return;
                }

                float heistMult = hasHeistBuff ? 1.20f : 1.0f;
                float rate = 5.4f * aiSpeedMult * heistMult;
                progress = Mathf.Min(100f, progress + rate * dt);

                // Subtle rising-pitch AI processing tick while loading progress!
                aiTickSfxTimer -= dt;
                if (aiTickSfxTimer <= 0f)
                {
                    aiTickSfxTimer = 0.34f;
                    float pitch = Mathf.Lerp(0.92f, 1.32f, Mathf.Clamp01(progress / 100f));
                    PlayExamSfx(sfxAiTick, 0.17f, pitch);
                }

                if (aiHallucinationChance > 0f && UnityEngine.Random.value < aiHallucinationChance * dt * 0.4f)
                {
                    progress = Mathf.Max(0f, progress - 3.5f);
                    hallucinationFlashTimer = 0.95f;
                    screenShakeTimer = 0.16f;
                    MinigameAudioController.EnsureInstance()?.PlayFail();
                }
            }

            if (hallucinationFlashTimer > 0f) hallucinationFlashTimer = Mathf.Max(0f, hallucinationFlashTimer - dt);

            // 8. Smooth Visual Updates (Zero Snap / Zero Jank!)
            displayedProgress = Mathf.Lerp(displayedProgress, progress, Mathf.Clamp01(dt * 12f));
            if (Mathf.Abs(progress - displayedProgress) < 0.08f) displayedProgress = progress;

            UpdateProgressUi();
            UpdateChalkboardLines();
            UpdatePlayerDeskVisual(holding, dt);
            UpdatePhonePanel(holding, dt);
            UpdateDangerVignette(dt);
            UpdateScreenShake(dt);

            if (playerTagRt != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 4.2f) * 3.5f;
                playerTagRt.anchoredPosition = new Vector2(DeskColXs[PlayerSeatCol], DeskRowYs[PlayerSeatRow] + 92f + bob);
            }

            // 9. Win Condition!
            if (progress >= 100f)
            {
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
                GameEventManager.RaiseSystemToast("CHÚC MỪNG! Bạn đã vượt qua Chặng 1 — Thi Lý Thuyết!", ToastSeverity.Positive);
                string rem = $"{Mathf.FloorToInt(timeLeft / 60f):00}:{Mathf.FloorToInt(timeLeft % 60f):00}";
                ShowResultModal(
                    won: true,
                    title: "HOÀN THÀNH CHẶNG 1 / 3 · QUA MÔN LÝ THUYẾT!",
                    row1Tag: "KẾT QUẢ",
                    row1Text: $"Hoàn thành <b>100%</b> bài thi (còn dư {rem}) mà không bị Thầy Mát phát hiện! Tiến độ kỳ thi: <b>1 / 3 môn</b>.",
                    row2Tag: "TIẾP THEO",
                    row2Text: "Về <b>Phòng trọ P.204</b> ngủ qua ngày mới, sau đó quay lại <b>Tòa B</b> thi <b>Chặng 2 (Truyền phao)</b>!",
                    btnLabel: "TIẾP TỤC  [Space]");
            }
        }

        static bool IsPointerOverButton()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var ped = new PointerEventData(es) { position = Input.mousePosition };
            var results = new System.Collections.Generic.List<RaycastResult>(4);
            es.RaycastAll(ped, results);
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].gameObject != null && results[i].gameObject.GetComponentInParent<Button>() != null)
                    return true;
            }
            return false;
        }

        void UpdateProctorVisuals(float dt)
        {
            if (proctorRt == null || proctorImg == null) return;

            float desiredY = proctorState == ProctorState.Looking ? 148f : 168f;
            proctorY = Mathf.Lerp(proctorY, desiredY, Mathf.Clamp01(dt * 8.5f));

            if (proctorState == ProctorState.WritingBack)
            {
                // Smooth chalk-writing glide across the chalkboard + lively professor commentary!
                proctorX = Mathf.Lerp(proctorX, proctorTargetX, Mathf.Clamp01(dt * 1.4f));
                if (Mathf.Abs(proctorX - proctorTargetX) < 8f)
                    proctorTargetX = UnityEngine.Random.Range(-115f, 115f);

                writingChatterTimer -= dt;
                if (writingChatterTimer <= 0f)
                {
                    writingChatterTimer = UnityEngine.Random.Range(2.4f, 3.6f);
                    ShowProctorBubble(WritingBubbles[writingBubbleCursor % WritingBubbles.Length], playChatter: true);
                    writingBubbleCursor++;
                }

                // Soft chalk-on-board scratching texture while Thầy Mát writes
                chalkSfxTimer -= dt;
                if (chalkSfxTimer <= 0f)
                {
                    chalkSfxTimer = UnityEngine.Random.Range(0.46f, 0.72f);
                    PlayExamSfx(sfxChalkScratch, 0.16f, UnityEngine.Random.Range(0.86f, 1.18f));
                }

                int wf = Mathf.FloorToInt(animTimer * 3.6f) % 2;
                proctorImg.sprite = (wf == 0 ? matWrite0 : matWrite1) ?? matIdle;
                proctorImg.rectTransform.localScale = Vector3.Lerp(proctorImg.rectTransform.localScale, Vector3.one, dt * 12f);
            }
            else if (proctorState == ProctorState.Warning)
            {
                proctorImg.sprite = matWarn ?? matGlare ?? matIdle;
                if (proctorPopTimer > 0f) proctorPopTimer = Mathf.Max(0f, proctorPopTimer - dt);
                proctorImg.rectTransform.localScale = Vector3.Lerp(proctorImg.rectTransform.localScale, Vector3.one, dt * 14f);

                if (alertPopRt != null && alertPopRt.gameObject.activeSelf)
                {
                    float pulse = 1.0f + Mathf.Sin(Time.unscaledTime * 18f) * 0.10f;
                    alertPopRt.localScale = Vector3.Lerp(alertPopRt.localScale, Vector3.one * pulse, dt * 14f);
                }
            }
            else // Looking (Active scanning with smooth gaze sweeps + tense heartbeat pulse!)
            {
                proctorScanFlipTimer += dt;
                if (proctorScanFlipTimer >= 0.72f)
                {
                    proctorScanFlipTimer = 0f;
                    proctorFacingLeft = !proctorFacingLeft;
                }

                heartbeatSfxTimer -= dt;
                if (heartbeatSfxTimer <= 0f)
                {
                    heartbeatSfxTimer = 0.72f;
                    PlayExamSfx(sfxHeartbeat, 0.34f, UnityEngine.Random.Range(0.96f, 1.04f));
                }

                proctorImg.sprite = matGlare ?? matIdle;
                float sx = proctorFacingLeft ? -1f : 1f;
                proctorImg.rectTransform.localScale = new Vector3(sx, 1f, 1f);
            }

            proctorRt.anchoredPosition = new Vector2(proctorX, proctorY);

            // Smooth speech bubble tracking beside/above Thầy Mát (clear of Top HUD!)
            if (proctorBubbleGo != null && proctorBubbleGo.activeSelf)
            {
                float bubbleX = proctorX >= 0f ? proctorX - 205f : proctorX + 205f;
                proctorBubbleRt.anchoredPosition = new Vector2(Mathf.Clamp(bubbleX, -420f, 420f), proctorY + 96f);
                proctorBubbleCg.alpha = Mathf.MoveTowards(proctorBubbleCg.alpha, 1f, dt * 9f);
            }
            else if (proctorBubbleCg != null)
            {
                proctorBubbleCg.alpha = 0f;
            }

            // Smooth scanning cone rotation & alpha
            if (scanConeImg != null && scanConeRt != null)
            {
                float targetConeAlpha = proctorState == ProctorState.Looking
                    ? 0.24f
                    : (proctorState == ProctorState.Warning ? 0.11f : 0f);
                Color coneTint = proctorState == ProctorState.Looking
                    ? new Color(1f, 0.28f, 0.22f, 1f)
                    : new Color(1f, 0.78f, 0.20f, 1f);
                float curA = Mathf.Lerp(scanConeImg.color.a, targetConeAlpha, Mathf.Clamp01(dt * 10f));
                scanConeImg.color = new Color(coneTint.r, coneTint.g, coneTint.b, curA);
                scanConeRt.anchoredPosition = new Vector2(proctorX, proctorY + 16f);

                float targetRot = proctorState == ProctorState.Looking
                    ? (proctorFacingLeft ? -18f : 18f)
                    : 0f;
                float zRot = Mathf.LerpAngle(scanConeRt.localEulerAngles.z, targetRot, Mathf.Clamp01(dt * 5.5f));
                scanConeRt.localRotation = Quaternion.Euler(0f, 0f, zRot);
            }
        }

        void UpdatePlayerDeskVisual(bool holding, float dt)
        {
            if (playerDeskImg == null) return;

            int spriteIdx;
            if (holding)
            {
                // Crisp sideways scrolling & cautious peeking rhythm (3.4 fps: looking at phone <-> glancing nervously at Thầy Mát!)
                spriteIdx = (Mathf.FloorToInt(animTimer * 3.4f) % 2 == 0) ? 2 : 3;
            }
            else
            {
                // Gentle 2-frame pen-writing loop so the character is ALWAYS alive!
                spriteIdx = (Mathf.FloorToInt(animTimer * 2.2f) % 2 == 0) ? 0 : 1;
            }

            if (playerDeskSprites[spriteIdx] != null)
                playerDeskImg.sprite = playerDeskSprites[spriteIdx];

            // Subtle micro-settle when twisting sideways to scroll phone
            if (playerDeskRt != null)
            {
                float swayX = holding ? Mathf.Sin(Time.unscaledTime * 11f) * 1.4f : 0f;
                float targetY = DeskRowYs[PlayerSeatRow] + (holding ? -1.5f : 0f);
                Vector2 cur = playerDeskRt.anchoredPosition;
                playerDeskRt.anchoredPosition = new Vector2(
                    Mathf.Lerp(cur.x, DeskColXs[PlayerSeatCol] + swayX, Mathf.Clamp01(dt * 20f + 0.02f)),
                    Mathf.Lerp(cur.y, targetY, Mathf.Clamp01(dt * 18f + 0.02f)));
            }

            // Soft cyan screen glow right over the visible held smartphone!
            if (playerDeskCyanGlow != null)
            {
                float targetGlow = holding ? (0.48f + Mathf.Sin(Time.unscaledTime * 10f) * 0.12f) : 0f;
                float a = Mathf.Lerp(playerDeskCyanGlow.color.a, targetGlow, Mathf.Clamp01(dt * 16f + 0.02f));
                Color c = hallucinationFlashTimer > 0f
                    ? new Color(1f, 0.34f, 0.30f, a)
                    : new Color(0.24f, 0.94f, 1f, a);
                playerDeskCyanGlow.color = c;
            }

            if (underDeskScrollBarImg != null && underDeskScrollBarRt != null)
            {
                float barAlpha = holding ? (0.70f + Mathf.Sin(Time.unscaledTime * 14f) * 0.18f) : 0f;
                Color bc = hallucinationFlashTimer > 0f
                    ? new Color(1f, 0.42f, 0.36f, barAlpha)
                    : new Color(0.66f, 0.98f, 1f, barAlpha);
                underDeskScrollBarImg.color = Color.Lerp(underDeskScrollBarImg.color, bc, Mathf.Clamp01(dt * 18f + 0.02f));
                float swipeY = Mathf.Sin(Time.unscaledTime * 8.5f) * 8f;
                underDeskScrollBarRt.anchoredPosition = new Vector2(26f, -4f + swipeY);
            }

            // 3 animated AI formula glyphs rising cleanly from the visible glowing smartphone!
            for (int s = 0; s < 3; s++)
            {
                if (deskSparkRts[s] == null || deskSparkTxts[s] == null) continue;
                if (holding)
                {
                    float cycle = (Time.unscaledTime * 1.25f + s * 0.33f) % 1f;
                    float y = Mathf.Lerp(0f, 52f, cycle);
                    float x = 28f + (s - 1) * 18f + Mathf.Sin(cycle * Mathf.PI * 2f + s) * 6f;
                    float alpha = Mathf.Sin(cycle * Mathf.PI) * 0.95f;
                    deskSparkRts[s].anchoredPosition = new Vector2(x, y);
                    deskSparkTxts[s].color = hallucinationFlashTimer > 0f
                        ? new Color(1f, 0.46f, 0.42f, alpha)
                        : new Color(0.54f, 0.97f, 1f, alpha);
                }
                else
                {
                    var curC = deskSparkTxts[s].color;
                    deskSparkTxts[s].color = new Color(curC.r, curC.g, curC.b, Mathf.MoveTowards(curC.a, 0f, dt * 8f));
                }
            }
        }

        void UpdatePhonePanel(bool holding, float dt)
        {
            if (phoneSlideRt == null) return;

            float speed = holding ? 7.5f : 9.0f;
            phoneRevealT = Mathf.MoveTowards(phoneRevealT, holding ? 1f : 0f, dt * speed);
            // Smooth ease-out curve for silky slide up/down under the desk!
            float eased = 1f - Mathf.Pow(1f - phoneRevealT, 3f);
            float yPos = Mathf.Lerp(-298f, 18f, eased);

            float vibX = hallucinationFlashTimer > 0f ? Mathf.Sin(Time.unscaledTime * 55f) * 4.5f : 0f;
            phoneSlideRt.anchoredPosition = new Vector2(-24f + vibX, yPos);

            bool isHallucinating = hallucinationFlashTimer > 0f;

            if (phoneHintPillTxt != null)
            {
                if (holding)
                {
                    phoneHintPillTxt.text = isHallucinating
                        ? "[!] LỖI ẢO GIÁC AI (-3.5%)"
                        : "ĐANG TRA AI · THẢ KHI THẦY QUAY!";
                    phoneHintPillTxt.color = isHallucinating
                        ? new Color(1f, 0.44f, 0.40f, 1f)
                        : new Color(0.56f, 0.96f, 1f, 1f);
                }
                else
                {
                    phoneHintPillTxt.text = proctorState == ProctorState.WritingBack
                        ? "GIỮ [SPACE] · TRA AI"
                        : "ĐANG GIẢ VỜ VIẾT BÀI";
                    phoneHintPillTxt.color = UiTheme.BannerGold;
                }
            }

            if (phoneScreenBg != null)
            {
                Color targetBg = isHallucinating
                    ? new Color(0.28f, 0.07f, 0.10f, 0.98f)
                    : new Color(0.06f, 0.12f, 0.22f, 0.98f);
                phoneScreenBg.color = Color.Lerp(phoneScreenBg.color, targetBg, Mathf.Clamp01(dt * 12f + 0.02f));
            }

            // Smooth pulsing AI Logo + glowing halo + twinkling companion sparkles!
            float tNow = Time.unscaledTime;
            if (phoneLogoHaloImg != null)
            {
                float haloA = holding ? (0.44f + Mathf.Sin(tNow * 6.5f) * 0.16f) : 0.18f;
                phoneLogoHaloImg.color = isHallucinating
                    ? new Color(1f, 0.28f, 0.26f, haloA)
                    : new Color(0.32f, 0.80f, 1f, haloA);
                float haloScale = holding ? (1.0f + Mathf.Sin(tNow * 5.2f) * 0.10f) : 0.88f;
                phoneLogoHaloImg.rectTransform.localScale = Vector3.one * haloScale;
            }

            if (phoneAiStarImg != null)
            {
                float logoScale = holding ? (1.02f + Mathf.Sin(tNow * 7.2f) * 0.07f) : 0.92f;
                phoneAiStarImg.rectTransform.localScale = Vector3.one * logoScale;
                float tilt = holding ? Mathf.Sin(tNow * 3.4f) * 8f : 0f;
                phoneAiStarImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tilt);
                phoneAiStarImg.color = isHallucinating ? new Color(1f, 0.48f, 0.46f, 1f) : Color.white;
            }

            if (phoneMiniStarAImg != null)
            {
                float sa = holding ? (0.65f + Mathf.Sin(tNow * 8.0f) * 0.35f) : 0.30f;
                phoneMiniStarAImg.rectTransform.localScale = Vector3.one * (0.75f + sa * 0.40f);
                phoneMiniStarAImg.color = isHallucinating
                    ? new Color(1f, 0.50f, 0.45f, sa)
                    : new Color(0.66f, 0.96f, 1f, sa);
            }

            if (phoneMiniStarBImg != null)
            {
                float sb = holding ? (0.65f + Mathf.Cos(tNow * 7.0f + 1.2f) * 0.35f) : 0.26f;
                phoneMiniStarBImg.rectTransform.localScale = Vector3.one * (0.75f + sb * 0.40f);
                phoneMiniStarBImg.color = isHallucinating
                    ? new Color(1f, 0.46f, 0.42f, sb)
                    : new Color(0.76f, 0.66f, 1f, sb);
            }

            if (phoneStatusHeaderTxt != null)
            {
                if (isHallucinating)
                {
                    phoneStatusHeaderTxt.text = "[!] ẢO GIÁC AI";
                    phoneStatusHeaderTxt.color = new Color(1f, 0.56f, 0.52f, 1f);
                }
                else if (holding)
                {
                    int dots = (Mathf.FloorToInt(tNow * 3.5f) % 3) + 1;
                    phoneStatusHeaderTxt.text = "KHTN AI" + new string('.', dots);
                    phoneStatusHeaderTxt.color = new Color(0.76f, 0.97f, 1f, 1f);
                }
                else
                {
                    phoneStatusHeaderTxt.text = "KHTN AI";
                    phoneStatusHeaderTxt.color = new Color(0.64f, 0.84f, 0.96f, 0.88f);
                }
            }

            // Sync fill tint on BOTH progress bars consistently during hallucination!
            Color barColor = isHallucinating
                ? new Color(0.98f, 0.36f, 0.32f, 1f)
                : new Color(0.24f, 0.80f, 0.98f, 1f);
            if (phoneProgressFill != null) phoneProgressFill.color = barColor;
            if (progressFill != null) progressFill.color = barColor;
        }

        void UpdateProgressUi()
        {
            float frac = Mathf.Clamp01(displayedProgress / 100f);
            string pctLabel = $"{Mathf.FloorToInt(progress)}%";
            if (progressFill != null) progressFill.rectTransform.anchorMax = new Vector2(frac, 1f);
            if (phoneProgressFill != null) phoneProgressFill.rectTransform.anchorMax = new Vector2(frac, 1f);
            if (progressText != null) progressText.text = pctLabel;
            if (phoneProgressPctTxt != null) phoneProgressPctTxt.text = pctLabel;
        }

        void UpdateChalkboardLines()
        {
            if (chalkboardText == null) return;
            float elapsed = ExamDurationSec - timeLeft;
            int visibleLines = Mathf.Clamp(2 + Mathf.FloorToInt(elapsed / 14f), 2, ChalkLines.Length);
            string s = "";
            for (int i = 0; i < visibleLines; i++)
                s += (i > 0 ? "\n" : "") + ChalkLines[i];
            if (chalkboardText.text != s) chalkboardText.text = s;
        }

        void UpdateDangerVignette(float dt)
        {
            float targetA = 0f;
            Color targetCol = vignetteColor;
            if (caught)
            {
                targetA = 0.42f;
                targetCol = new Color(0.92f, 0.14f, 0.12f, 1f);
            }
            else if (proctorState == ProctorState.Looking)
            {
                targetA = 0.24f + Mathf.Sin(Time.unscaledTime * 8f) * 0.06f;
                targetCol = new Color(0.95f, 0.20f, 0.18f, 1f);
            }
            else if (proctorState == ProctorState.Warning)
            {
                targetA = 0.22f + Mathf.Sin(Time.unscaledTime * 14f) * 0.07f;
                targetCol = new Color(1f, 0.68f, 0.14f, 1f);
            }

            vignetteAlpha = Mathf.Lerp(vignetteAlpha, targetA, Mathf.Clamp01(dt * 12f));
            vignetteColor = Color.Lerp(vignetteColor, targetCol, Mathf.Clamp01(dt * 12f));
            Color c = new Color(vignetteColor.r, vignetteColor.g, vignetteColor.b, vignetteAlpha);
            if (vignetteTop != null) vignetteTop.color = c;
            if (vignetteBottom != null) vignetteBottom.color = c;
            if (vignetteLeft != null) vignetteLeft.color = c;
            if (vignetteRight != null) vignetteRight.color = c;
        }

        void UpdateScreenShake(float dt)
        {
            if (cameraShakeRoot == null) return;
            if (screenShakeTimer > 0f)
            {
                screenShakeTimer = Mathf.Max(0f, screenShakeTimer - dt);
                float mag = screenShakeTimer * 36f;
                cameraShakeRoot.anchoredPosition = new Vector2(
                    Mathf.Sin(Time.unscaledTime * 75f) * mag,
                    Mathf.Cos(Time.unscaledTime * 62f) * mag * 0.7f);
            }
            else if (cameraShakeRoot.anchoredPosition.sqrMagnitude > 0.01f)
            {
                cameraShakeRoot.anchoredPosition = Vector2.zero;
            }
        }

        void UpdateStampAnimation(float dt)
        {
            if (stampImg == null || !stampImg.enabled || stampRt == null) return;
            stampAnimT = Mathf.Min(1f, stampAnimT + dt * 5.5f);
            float s = Mathf.Lerp(1.85f, 1.0f, 1f - Mathf.Pow(1f - stampAnimT, 3f));
            stampRt.localScale = Vector3.one * s;
            stampRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-16f, -9f, stampAnimT));
        }

        void TriggerFail(string reason, bool showStamp)
        {
            caught = true;
            lastFailReason = reason;
            caughtCloseTimer = 1.85f;
            screenShakeTimer = 0.34f;
            stampAnimT = 0f;

            if (proctorImg != null)
            {
                // ALWAYS use stern serious clipboard glare frame (matGlare), never smiling lecture frame!
                proctorImg.sprite = matGlare ?? matWarn ?? matIdle;
                proctorImg.rectTransform.localScale = Vector3.one;
            }
            if (alertPopRt != null) alertPopRt.gameObject.SetActive(true);
            ShowProctorBubble(showStamp
                ? "EM BÀN CUỐI KIA!! BỎ ĐIỆN THOẠI NỘP BÀI NGAY!!"
                : "HẾT GIỜ RỒI! Cả lớp dừng bút nộp bài!");
            SetStatusPill("ĐÌNH CHỈ THI · BỊ PHÁT HIỆN!", new Color(1f, 0.38f, 0.34f, 1f), new Color(1f, 0.72f, 0.70f, 1f));

            if (stampImg != null)
            {
                stampImg.enabled = showStamp;
                if (showStamp && stampRt != null) stampRt.localScale = Vector3.one * 1.85f;
            }

            MinigameAudioController.EnsureInstance()?.PlayAlertWhistle();
            MinigameAudioController.EnsureInstance()?.PlayFail();
            GameEventManager.RaiseSystemToast(reason, ToastSeverity.Critical);
        }

        void InitExamAudio()
        {
            if (examSfxSource == null)
            {
                examSfxSource = gameObject.AddComponent<AudioSource>();
                examSfxSource.playOnAwake = false;
                examSfxSource.loop = false;
                examSfxSource.spatialBlend = 0f;
            }

            if (sfxChalkScratch == null)
            {
                // Soft dry chalk-on-slate scratch texture (filtered pseudo-noise bursts)
                uint seed = 0x51A7E213u;
                float prevSample = 0f;
                sfxChalkScratch = CreateExamClip("ExamSfx_Chalk", 0.09f, (t, i) =>
                {
                    seed = seed * 1664525u + 1013904223u;
                    float white = ((seed >> 16) & 0xFFFF) / 32768f - 1f;
                    // High-pass difference emphasizes dry chalk grit without harsh hiss
                    float hp = white - prevSample * 0.72f;
                    prevSample = white;
                    float burst = Mathf.Sin(Mathf.Clamp01(t / 0.09f) * Mathf.PI);
                    float grain = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 52f * t);
                    return hp * burst * grain * 0.34f;
                });
            }

            if (sfxPhoneSlide == null)
            {
                // Smooth subtle pocket/fabric slide + soft tap
                uint seed = 0x9F2C4A11u;
                float lp = 0f;
                sfxPhoneSlide = CreateExamClip("ExamSfx_PhoneSlide", 0.085f, (t, i) =>
                {
                    seed = seed * 1664525u + 1013904223u;
                    float white = ((seed >> 16) & 0xFFFF) / 32768f - 1f;
                    lp = lp * 0.78f + white * 0.22f;
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.085f) * Mathf.PI);
                    float sweep = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(260f, 520f, t / 0.085f) * t) * 0.38f;
                    return (lp * 0.45f + sweep) * env * 0.55f;
                });
            }

            if (sfxAiTick == null)
            {
                // Gentle crystalline AI loading pulse chime
                sfxAiTick = CreateExamClip("ExamSfx_AiTick", 0.07f, (t, i) =>
                {
                    float env = Mathf.Clamp01(t * 95f) * Mathf.Exp(-t * 42f);
                    float s1 = Mathf.Sin(2f * Mathf.PI * 880f * t);
                    float s2 = Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.42f;
                    return (s1 + s2) * env * 0.38f;
                });
            }

            if (sfxHeartbeat == null)
            {
                // Tense muffled double-thump "lub-dub" while Thầy Mát scans the classroom
                sfxHeartbeat = CreateExamClip("ExamSfx_Heartbeat", 0.30f, (t, i) =>
                {
                    float sample = 0f;
                    if (t < 0.11f)
                    {
                        float env1 = Mathf.Sin(Mathf.Clamp01(t / 0.11f) * Mathf.PI) * Mathf.Exp(-t * 16f);
                        float f1 = Mathf.Lerp(78f, 48f, t / 0.11f);
                        sample += Mathf.Sin(2f * Mathf.PI * f1 * t) * env1 * 0.85f;
                    }
                    float t2 = t - 0.14f;
                    if (t2 >= 0f && t2 < 0.13f)
                    {
                        float env2 = Mathf.Sin(Mathf.Clamp01(t2 / 0.13f) * Mathf.PI) * Mathf.Exp(-t2 * 18f);
                        float f2 = Mathf.Lerp(64f, 42f, t2 / 0.13f);
                        sample += Mathf.Sin(2f * Mathf.PI * f2 * t2) * env2 * 0.65f;
                    }
                    return sample;
                });
            }
        }

        static AudioClip CreateExamClip(string clipName, float durationSec, Func<float, int, float> sampleFunc)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSec));
            var samples = new float[count];
            for (int i = 0; i < count; i++)
                samples[i] = Mathf.Clamp(sampleFunc(i / (float)sampleRate, i), -0.95f, 0.95f);

            var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void PlayExamSfx(AudioClip clip, float baseVol, float pitch)
        {
            if (clip == null || examSfxSource == null) return;
            if (FindAnyObjectByType<AudioListener>() == null && Camera.main != null)
                Camera.main.gameObject.AddComponent<AudioListener>();

            var settings = SaveSlotManager.LoadAudioSettings();
            float vol = Mathf.Clamp01(settings.sfxVolume) * baseVol;
            if (vol <= 0.001f) return;
            examSfxSource.pitch = pitch;
            examSfxSource.PlayOneShot(clip, vol);
        }

        void StartMinigameMusicSafely()
        {
            if (musicStarted) return;
            musicStarted = true;
            MinigameAudioController.EnsureInstance()?.BeginMinigameMusic();
        }

        void StopMinigameMusicSafely()
        {
            if (!musicStarted) return;
            musicStarted = false;
            MinigameAudioController.EnsureInstance()?.EndMinigameMusic();
        }

        void CleanupExamAudio()
        {
            StopMinigameMusicSafely();
            if (sfxChalkScratch != null) { Destroy(sfxChalkScratch); sfxChalkScratch = null; }
            if (sfxPhoneSlide != null) { Destroy(sfxPhoneSlide); sfxPhoneSlide = null; }
            if (sfxAiTick != null) { Destroy(sfxAiTick); sfxAiTick = null; }
            if (sfxHeartbeat != null) { Destroy(sfxHeartbeat); sfxHeartbeat = null; }
        }

        void Close(bool won)
        {
            running = false;
            caught = false;
            finishedModalOpen = false;
            previewForceHold = false;
            testHoldInput = false;
            wasHoldingLastFrame = false;

            CleanupExamAudio();

            if (radialGlowTex != null)
            {
                Destroy(radialGlowTex);
                radialGlowTex = null;
            }
            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }

            InputContextManager.ResetToExploration();
            var cb = onComplete;
            onComplete = null;
            cb?.Invoke(won);
        }

        void OnDestroy()
        {
            CleanupExamAudio();
            if (radialGlowTex != null)
            {
                Destroy(radialGlowTex);
                radialGlowTex = null;
            }
            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }
        }
    }
}
