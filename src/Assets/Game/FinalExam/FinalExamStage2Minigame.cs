using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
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
    /// Màn 4 (Chặng 2) — Truyền Phao Cứu Bạn tại Phòng thi Tòa B (32-bit Hi-Bit tách lớp hoàn toàn):
    /// - Xây trực tiếp trên Phòng học Tòa B tách lớp (MinigameClassroomKit + 12 bàn 160x136 đồng bộ Màn 3).
    /// - Nhân vật chính (Nam đầu cua / Nữ tóc ngắn Polo KHTN) ngồi hàng cuối cột 2, truyền phao sang bạn áo hoodie xanh lá ở cột 3.
    /// - Thầy Đăng (lecturer-dang) làm Giám thị coi thi: viết bảng 2 nhịp → cảnh báo [!] → bước xuống bục đi tuần tra dọc lối đi (walk0..3 + glare cầm sổ).
    /// - Tính năng [C] Ho Chiến Thuật: bạn hàng đầu góc phải giả vờ ho đánh lạc hướng Thầy Đăng 2.8s.
    /// - Toàn bộ HUD, Modal, Bubble thoại chuẩn UiModalKit + ThinWoodPanel, ExclusiveMinigameCanvasGuard (31800) và âm thanh trọn vẹn.
    /// </summary>
    public sealed class FinalExamStage2Minigame : MonoBehaviour
    {
        enum ProctorPhase { WritingSafe, TurningWarn, PatrollingDanger }

        const string M3ResPrefix = "FinalExam/Stage1M3/";
        const string M4ResPrefix = "FinalExam/Stage2M4/";
        const string LecturerDangPrefix = "Minigames/Lecture/Lecturers/lecturer-dang-";
        const string LectureDeskPrefix = "Minigames/Lecture/Desks/";
        const string ClassroomResPrefix = "Minigames/Classroom/";

        const int TargetPasses = 6;
        const float ExamDurationSec = 105f;
        const int PlayerSeatRow = 2;
        const int PlayerSeatCol = 1;
        const int FriendSeatRow = 2;
        const int FriendSeatCol = 2;
        const int CoughSeatRow = 0;
        const int CoughSeatCol = 3;

        // Slightly closer center pair (-138 & +138) so hand-to-hand cheat sheet passing across the aisle reads naturally!
        static readonly float[] DeskColXs = { -418f, -138f, 138f, 418f };
        static readonly float[] DeskRowYs = { 62f, -94f, -252f };

        static readonly string[] ChalkLines =
        {
            "KỲ THI CUỐI KỲ I · KHTN CS2 · PHÒNG B204",
            "Môn: Cấu trúc Dữ liệu & Cơ sở Dữ liệu  |  Thời gian: 105 phút",
            "Câu 1: Cài đặt cây AVL và chứng minh độ phức tạp thao tác xoay...",
            "Câu 2: Chuẩn hóa lược đồ quan hệ BCNF và viết truy vấn SQL...",
            "Lưu ý: Nghiêm cấm trao đổi tài liệu hoặc quay cóp trong phòng thi!"
        };

        static readonly string[] WritingBubbles =
        {
            "Câu 2 chuẩn hóa BCNF thầy ôn kỹ rồi nha, cứ tách khóa cẩn thận là ăn trọn điểm!",
            "Để thầy ghi rõ thêm điều kiện ràng buộc khóa ngoại lên bảng cho các em khỏi nhầm...",
            "Ai viết xong câu 1 nhớ kiểm tra lại trường hợp con trỏ NULL nha!",
            "Phòng thi B204 hôm nay làm bài trật tự quá, tốt lắm các em!",
            "Còn nhiều thời gian, đọc kỹ đề SQL đừng quên mệnh đề GROUP BY nha!",
            "Để coi... ví dụ cây nhị phân này vẽ thêm nhánh phải cho dễ nhìn..."
        };

        static readonly string[] WarnBubbles =
        {
            "Khoan đã... tiếng giấy sột soạt ở dãy dưới phải không ta?",
            "Hửm...? Hình như có ai vừa rướn người sang bàn bên cạnh?",
            "Ủa dãy cuối góc giữa có chuyện gì mà cứ xì xầm thế?"
        };

        static readonly string[] PatrolBubbles =
        {
            "Thầy xuống đi kiểm tra một vòng nha, các em tập trung làm bài của mình!",
            "Giữ khoảng cách, mắt nhìn thẳng vào tờ giấy thi của mình hết cho thầy!",
            "Đừng tưởng thầy đeo kính cận mà không thấy dãy dưới đang làm gì nha!",
            "Nghiêm túc làm bài nào, không trao đổi giấy tờ dưới mọi hình thức!"
        };

        static readonly string[] FriendPleas =
        {
            "Cứu câu 2 với bro ơi!!",
            "Hết nhớ công thức BCNF rồi...",
            "Tranh thủ lúc thầy viết bảng đi!!",
            "Thêm tờ nữa là qua môn rồi!!"
        };

        static readonly string[] FriendThanks =
        {
            "Ngon lành! Cảm ơn bro!!",
            "Quá đỉnh!! Cứu được câu nữa!",
            "Chuẩn bài luôn, tiếp tục nào!",
            "Ơn cứu mạng này ghi nhớ cả đời!!"
        };

        // Loaded crisp 32-bit sprites
        readonly Sprite[] playerWriteSprites = new Sprite[2];
        readonly Sprite[] playerPassSprites = new Sprite[2];
        readonly Sprite[] friendIdleSprites = new Sprite[2];
        readonly Sprite[] friendRecvSprites = new Sprite[2];
        readonly Sprite[] otherMateSprites = new Sprite[7]; // exam-mate-1..7 (keeping mate-0 unique for the receiving friend!)
        readonly Sprite[] dangWalkSprites = new Sprite[4];
        Sprite dangWrite0, dangWrite1, dangWarn, dangGlare, dangIdle, dangTalk, dangPoint;
        Sprite clockSp, noticeboardSp, plantSp;
        Texture2D radialGlowTex;
        Sprite softDiscSp;
        Texture2D foldedPaperTex;
        Sprite foldedPaperSp;

        // UI & Stage refs
        Canvas canvas;
        RectTransform stageRoot;
        RectTransform cameraShakeRoot;

        // Classroom actors
        TextMeshProUGUI chalkboardText;
        RectTransform proctorRt;
        Image proctorImg;
        RectTransform scanConeRt;
        Image scanConeImg;
        RectTransform alertPopRt;
        Image alertPopImg;
        TextMeshProUGUI alertPopTxt;

        // Thầy Đăng speech bubble
        GameObject proctorBubbleGo;
        RectTransform proctorBubbleRt;
        TextMeshProUGUI proctorBubbleTxt;
        CanvasGroup proctorBubbleCg;

        // Protagonist & Receiving Friend desks + tags + friend quick-bubble
        RectTransform playerDeskRt;
        Image playerDeskImg;
        RectTransform playerTagRt;
        RectTransform friendDeskRt;
        Image friendDeskImg;
        RectTransform friendTagRt;
        GameObject friendBubbleGo;
        TextMeshProUGUI friendBubbleTxt;
        CanvasGroup friendBubbleCg;
        float friendBubbleTimer;

        // Cough Distraction Buddy (Row 0 Col 3)
        RectTransform coughMateRt;
        GameObject coughBubbleGo;
        TextMeshProUGUI coughBubbleTxt;
        CanvasGroup coughBubbleCg;
        float coughShakeTimer;

        // Arcing Folded Cheat Sheet + Aisle Pass Meter + Floating "+1 PHAO!"
        RectTransform flyingPaperRt;
        Image flyingPaperImg;
        GameObject aisleMeterGo;
        RectTransform aisleMeterRt;
        Image aisleMeterFill;
        TextMeshProUGUI aisleMeterTxt;
        RectTransform plusOneRt;
        TextMeshProUGUI plusOneTxt;
        CanvasGroup plusOneCg;

        // Diegetic screen-edge danger vignette & suspended stamp
        Image vignetteTop, vignetteBottom, vignetteLeft, vignetteRight;
        float vignetteAlpha;
        Color vignetteColor = new Color(1f, 0.65f, 0.12f, 0f);
        RectTransform stampRt;
        Image stampImg;
        float stampAnimT;

        // ThinWoodPanel HUD (100% consistent with Màn 3!)
        Image progressFill;
        readonly Image[] passPipImgs = new Image[TargetPasses];
        TextMeshProUGUI progressText;
        TextMeshProUGUI timerText;
        Image statusPillBg;
        TextMeshProUGUI statusPillText;
        TextMeshProUGUI bottomPassHintTxt;

        // Bottom-Right Tactical Cough Control Card (ThinWoodPanel)
        Button coughBtn;
        Image coughBtnBg;
        TextMeshProUGUI coughBtnTxt;
        Image coughActiveBarFill;

        // UiModalKit Intro & Result Modals
        GameObject introModalRoot;
        GameObject resultModalRoot;
        TextMeshProUGUI resultTitleTxt;
        RectTransform resultBodyRoot;
        RectTransform resultFooterRoot;
        int modalShownFrame = -1;
        bool resultIsWin;

        // Core gameplay state (100% faithful to Chặng 2 rules!)
        ProctorPhase phase = ProctorPhase.WritingSafe;
        float phaseTimer;
        float animTimer;
        float proctorX;
        float proctorY;
        float proctorTargetX;
        float patrolPauseTimer;
        bool patrolIsPausing;
        bool proctorFacingLeft;
        float proctorWalkStepTimer;
        int consecutiveQuickChecks;
        float writingChatterTimer;
        int writingBubbleCursor;
        float distractedTimer;
        int coughLeft = 2;

        int passesDone;
        float currentPassPct;
        float displayedTotalFrac;
        float passSpeedMult = 1f;
        float plusOneTimer;
        float timeLeft = ExamDurationSec;
        bool usedDocBuff;
        bool hasHeistBuff;
        bool isFemalePlayer;
        bool hasDedicatedPassSprites;
        bool hasDedicatedFriendSprites;

        float screenShakeTimer;
        bool running;
        bool caught;
        bool finishedModalOpen;
        bool previewForcePass;
        bool testHoldInput;
        float caughtCloseTimer;
        string lastFailReason = "";
        int launchedFrame = -1;
        Action<bool> onComplete;

        // Exam Audio (Minigame BGM + crisp procedural paper/cough/chalk/heartbeat SFX)
        AudioSource examSfxSource;
        AudioClip sfxChalkScratch;
        AudioClip sfxPaperRustle;
        AudioClip sfxCough;
        AudioClip sfxHeartbeat;
        bool musicStarted;
        bool wasHoldingLastFrame;
        float chalkSfxTimer;
        float paperSfxTimer;
        float heartbeatSfxTimer;
        int lastUrgentSecond = -1;

        public bool IsRunning => running;
        public bool IsProctorSafe => phase == ProctorPhase.WritingSafe;
        public bool IsProctorWarning => phase == ProctorPhase.TurningWarn;
        public bool IsProctorPatrol => phase == ProctorPhase.PatrollingDanger;
        public int PassesDone => passesDone;

        public void SetTestHoldPass(bool hold) => testHoldInput = hold;
        public void SetPassSpeedMultForTest(float mult) => passSpeedMult = mult;
        public void TriggerCoughForTest() => TriggerCough();
        public void SelectSeatForTest(int deskIndex) { }

        public void ForceProctorPhaseForTest(int p, float holdSeconds = -1f)
        {
            SwitchPhase((ProctorPhase)Mathf.Clamp(p, 0, 2));
            if (holdSeconds > 0f) phaseTimer = holdSeconds;
        }

        public void DismissIntroForTest()
        {
            if (introModalRoot != null) introModalRoot.SetActive(false);
        }

        public void SnapPreviewForTest(int deskIndex, int doneCount, float passPct, bool passingActive)
        {
            DismissIntroForTest();
            passesDone = Mathf.Clamp(doneCount, 0, TargetPasses - 1);
            currentPassPct = Mathf.Clamp(passPct, 0f, 99f);
            displayedTotalFrac = (passesDone + currentPassPct / 100f) / TargetPasses;
            previewForcePass = passingActive;
            SwitchPhase(ProctorPhase.WritingSafe, silent: true);
            phaseTimer = 99f;
            RefreshProgressUi();
            UpdatePassingVisuals(passingActive, 0f);
        }

        public void Launch(bool useDocBuff, int friendlyPoints, Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            caught = false;
            finishedModalOpen = false;
            previewForcePass = false;
            testHoldInput = false;
            timeLeft = ExamDurationSec;
            passesDone = 0;
            currentPassPct = 0f;
            displayedTotalFrac = 0f;
            plusOneTimer = 0f;
            distractedTimer = 0f;
            coughShakeTimer = 0f;
            friendBubbleTimer = 2.5f;
            screenShakeTimer = 0f;
            stampAnimT = 0f;
            consecutiveQuickChecks = 0;
            proctorX = 0f;
            proctorY = 168f;
            proctorTargetX = 0f;
            patrolIsPausing = false;
            patrolPauseTimer = 0f;
            proctorWalkStepTimer = 0f;
            wasHoldingLastFrame = false;
            chalkSfxTimer = 0.25f;
            paperSfxTimer = 0.10f;
            heartbeatSfxTimer = 0f;
            lastUrgentSecond = -1;
            launchedFrame = Time.frameCount;

            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            isFemalePlayer = slot != null && slot.profile != null && slot.profile.gender == GenderId.Female;
            hasHeistBuff = slot != null && slot.examHeistSpeedBuff;
            usedDocBuff = useDocBuff;
            coughLeft = friendlyPoints >= 20 ? 3 : 2;
            passSpeedMult = useDocBuff ? 1.32f : 1.0f;

            InputContextManager.SetContext(InputContext.MinigameUI);
            InitExamAudio();
            StartMinigameMusicSafely();
            LoadSprites();
            BuildUi();
            SwitchPhase(ProctorPhase.WritingSafe, silent: true);
            RefreshProgressUi();
            RefreshCoughButtonUi();
            UpdatePassingVisuals(false, 0f);
            ShowFriendBubble(FriendPleas[0], 3.5f);
            ShowIntroModal();
        }

        void LoadSprites()
        {
            string genderSlug = isFemalePlayer ? "female" : "male";
            for (int i = 0; i < 2; i++)
            {
                playerWriteSprites[i] = LoadSharpSprite($"{M3ResPrefix}exam-desk-{genderSlug}-{i}")
                    ?? LoadSharpSprite($"{M3ResPrefix}exam-desk-male-{i}");

                var passSp = LoadSharpSprite($"{M4ResPrefix}exam-pass-{genderSlug}-{i}")
                    ?? LoadSharpSprite($"{M4ResPrefix}exam-pass-male-{i}");
                if (passSp != null) hasDedicatedPassSprites = true;
                playerPassSprites[i] = passSp ?? playerWriteSprites[i];
            }

            Sprite fallbackFriend = LoadSharpSprite($"{M3ResPrefix}exam-mate-0")
                ?? LoadSharpSprite($"{LectureDeskPrefix}desk-seated-0");
            for (int i = 0; i < 2; i++)
            {
                var idleSp = LoadSharpSprite($"{M4ResPrefix}friend-idle-{i}");
                var recvSp = LoadSharpSprite($"{M4ResPrefix}friend-recv-{i}");
                if (recvSp != null) hasDedicatedFriendSprites = true;
                friendIdleSprites[i] = idleSp ?? fallbackFriend;
                friendRecvSprites[i] = recvSp ?? idleSp ?? fallbackFriend;
            }

            // Use classmates 1..7 for all other 10 desks so our receiving friend (olive hoodie mate-0) stands out uniquely!
            for (int i = 0; i < 7; i++)
            {
                otherMateSprites[i] = LoadSharpSprite($"{M3ResPrefix}exam-mate-{i + 1}")
                    ?? LoadSharpSprite($"{LectureDeskPrefix}desk-seated-{(i + 1) % 6}");
            }

            // Thầy Đăng Proctor sprites (Stage2M4 custom 2x2 + existing Lecture walk0..3 / idle / talk / point!)
            dangIdle = LoadSharpSprite($"{LecturerDangPrefix}idle");
            dangTalk = LoadSharpSprite($"{LecturerDangPrefix}talk") ?? dangIdle;
            dangPoint = LoadSharpSprite($"{LecturerDangPrefix}point") ?? dangIdle;
            for (int i = 0; i < 4; i++)
                dangWalkSprites[i] = LoadSharpSprite($"{LecturerDangPrefix}walk{i}") ?? dangIdle;

            dangWrite0 = LoadSharpSprite($"{M4ResPrefix}dang-proctor-write-0") ?? dangIdle;
            dangWrite1 = LoadSharpSprite($"{M4ResPrefix}dang-proctor-write-1") ?? dangWrite0;
            dangWarn = LoadSharpSprite($"{M4ResPrefix}dang-proctor-warn") ?? dangPoint ?? dangIdle;
            dangGlare = LoadSharpSprite($"{M4ResPrefix}dang-proctor-glare") ?? dangIdle;

            clockSp = LoadSharpSprite($"{ClassroomResPrefix}decor-clock");
            noticeboardSp = LoadSharpSprite($"{ClassroomResPrefix}decor-noticeboard");
            plantSp = LoadSharpSprite($"{ClassroomResPrefix}decor-plant");

            if (radialGlowTex != null) Destroy(radialGlowTex);
            radialGlowTex = BuildSoftDiscTexture(64);
            softDiscSp = Sprite.Create(radialGlowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);

            if (foldedPaperTex != null) Destroy(foldedPaperTex);
            foldedPaperTex = BuildFoldedCheatSheetTexture();
            foldedPaperSp = Sprite.Create(foldedPaperTex, new Rect(0, 0, foldedPaperTex.width, foldedPaperTex.height), new Vector2(0.5f, 0.5f), 24f);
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
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Pow(1f - d, 1.85f));
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        static Texture2D BuildFoldedCheatSheetTexture()
        {
            // Crisp 24x18 32-bit pixel folded cheat-sheet slip (works identically in Editor & Standalone builds!)
            const int w = 24;
            const int h = 18;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var px = new Color[w * h];
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(0.22f, 0.14f, 0.09f, 1f);
            Color paper = new Color(0.99f, 0.97f, 0.90f, 1f);
            Color foldShadow = new Color(0.84f, 0.80f, 0.72f, 1f);
            Color blueInk = new Color(0.20f, 0.44f, 0.78f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = clear;
                    if (x >= 2 && x <= 21 && y >= 2 && y <= 15)
                    {
                        bool isDogEar = (x >= 18 && y >= 12 && (x - 18) + (y - 12) > 3);
                        if (!isDogEar)
                        {
                            bool isEdge = x == 2 || x == 21 || y == 2 || y == 15 || (x >= 17 && y >= 11 && (x - 18) + (y - 12) == 3);
                            if (isEdge) c = outline;
                            else if (x >= 17 && y >= 11) c = foldShadow;
                            else if (y == 3 || x == 20) c = foldShadow;
                            else c = paper;

                            // Tiny handwritten blue ink lines
                            if (c == paper && x >= 5 && x <= 16 && (y == 12 || y == 9 || y == 6) && (x % 5 != 0))
                                c = blueInk;
                        }
                    }
                    px[y * w + x] = c;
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
            // ExclusiveMinigameCanvasGuard (sortingOrder 31800) cleanly hides Exploration HUD while keeping [F9] Dev Mode!
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamStage2Canvas", 31800);

            stageRoot = UiFactory.CreateRect("StageRoot", canvas.transform);
            UiFactory.StretchFill(stageRoot);

            cameraShakeRoot = UiFactory.CreateRect("CameraShakeRoot", stageRoot);
            UiFactory.StretchFill(cameraShakeRoot);

            // 1. Building B 32-bit Modular Classroom Stage
            BuildClassroomStage(cameraShakeRoot, font);

            // 2. Diegetic Edge Danger Vignette
            BuildDangerVignette(stageRoot);

            // 3. Red Suspended Stamp (Centered, Punch-Scale on Caught)
            stampImg = FinalExamAssets.CreateImage("SuspendedStamp", stageRoot, FinalExamAssets.PropStampSuspended, Color.white);
            stampImg.preserveAspect = true;
            stampImg.raycastTarget = false;
            stampRt = stampImg.rectTransform;
            stampRt.anchorMin = stampRt.anchorMax = stampRt.pivot = new Vector2(0.5f, 0.5f);
            stampRt.sizeDelta = new Vector2(360f, 240f);
            stampImg.enabled = false;

            // 4. Consistent ThinWoodPanel HUD (Top-Left, Top-Right, Bottom-Left Hint, Bottom-Right Cough Control)
            BuildTopAndBottomHud(stageRoot, font);

            // 5. UiModalKit Intro & Result Modals
            BuildIntroAndResultModals(canvas.transform, font);
        }

        void BuildClassroomStage(Transform parent, TMP_FontAsset font)
        {
            var bgBase = UiFactory.CreatePanel("RoomBase", parent, new Color(0.89f, 0.85f, 0.77f, 1f), null, false);
            UiFactory.StretchFill(bgBase.rectTransform);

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

            var floorRaw = MinigameHallwayKit.CreateTiledRaw("ClassroomFloor", parent, MinigameClassroomKit.FloorTexture, Color.white, 96f, 96f, stretchY: false);
            floorRaw.rectTransform.anchorMin = Vector2.zero;
            floorRaw.rectTransform.anchorMax = new Vector2(1f, 0.615f);
            floorRaw.rectTransform.offsetMin = Vector2.zero;
            floorRaw.rectTransform.offsetMax = Vector2.zero;

            var baseboard = UiFactory.CreatePanel("Baseboard", parent, new Color(0.32f, 0.19f, 0.11f, 0.95f), null, false);
            baseboard.rectTransform.anchorMin = new Vector2(0f, 0.605f);
            baseboard.rectTransform.anchorMax = new Vector2(1f, 0.620f);
            baseboard.rectTransform.offsetMin = Vector2.zero;
            baseboard.rectTransform.offsetMax = Vector2.zero;

            var roomFrame = UiFactory.CreateRect("ClassroomFrame", parent);
            roomFrame.anchorMin = roomFrame.anchorMax = roomFrame.pivot = new Vector2(0.5f, 0.5f);
            roomFrame.sizeDelta = new Vector2(1440f, 900f);

            // Wall Props (identical Building B architecture to Màn 3!)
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

            // Chalkboard + Chặng 2 Exam Header
            var boardImg = CreateCenterSprite(roomFrame, "Chalkboard", MinigameClassroomKit.ChalkboardSprite, new Vector2(0f, 272f), new Vector2(468f, 198f));
            chalkboardText = UiFactory.CreateText("ChalkLines", boardImg.transform, "", font,
                13.5f, new Color(0.95f, 0.98f, 0.91f, 0.94f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            chalkboardText.lineSpacing = 6f;
            chalkboardText.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.StretchFill(chalkboardText.rectTransform, 26f, 24f, 26f, 22f);

            // Lecture Podium
            CreateCenterSprite(roomFrame, "LecturePodium", MinigameClassroomKit.PodiumSprite, new Vector2(0f, 154f), new Vector2(310f, 68f));

            // Scanning Spotlight Cone (drawn OVER floor, UNDER Thầy Đăng & desks)
            var coneGo = new GameObject("ProctorScanCone", typeof(RectTransform), typeof(Image));
            coneGo.transform.SetParent(roomFrame, false);
            scanConeRt = coneGo.GetComponent<RectTransform>();
            scanConeRt.anchorMin = scanConeRt.anchorMax = new Vector2(0.5f, 0.5f);
            scanConeRt.pivot = new Vector2(0.5f, 1f);
            scanConeRt.anchoredPosition = new Vector2(0f, 170f);
            scanConeRt.sizeDelta = new Vector2(580f, 520f);
            scanConeImg = coneGo.GetComponent<Image>();
            scanConeImg.sprite = softDiscSp;
            scanConeImg.color = new Color(1f, 0.34f, 0.24f, 0f);
            scanConeImg.raycastTarget = false;

            // Thầy Đăng Proctor Rig (patrols down off the podium during PatrollingDanger!)
            var procGo = new GameObject("ThayDangProctorRig", typeof(RectTransform));
            procGo.transform.SetParent(roomFrame, false);
            proctorRt = procGo.GetComponent<RectTransform>();
            proctorRt.anchorMin = proctorRt.anchorMax = new Vector2(0.5f, 0.5f);
            proctorRt.pivot = new Vector2(0.5f, 0f);
            proctorRt.anchoredPosition = new Vector2(0f, 168f);
            proctorRt.sizeDelta = new Vector2(138f, 138f);

            var procShadow = UiFactory.CreatePanel("Shadow", proctorRt, new Color(0.08f, 0.05f, 0.03f, 0.36f), softDiscSp, false);
            procShadow.rectTransform.anchorMin = procShadow.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            procShadow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            procShadow.rectTransform.anchoredPosition = new Vector2(0f, 7f);
            procShadow.rectTransform.sizeDelta = new Vector2(74f, 20f);

            proctorImg = UiFactory.CreatePanel("ProctorSprite", proctorRt, Color.white, dangWrite0 ?? dangIdle, false);
            proctorImg.preserveAspect = true;
            UiFactory.StretchFill(proctorImg.rectTransform);

            // Warning [!] Pop-in Badge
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

            // 12 Student Exam Desks (3 rows x 4 cols, back-to-front draw order!)
            int variantCursor = 0;
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < 4; c++)
                {
                    bool isPlayer = (r == PlayerSeatRow && c == PlayerSeatCol);
                    bool isFriend = (r == FriendSeatRow && c == FriendSeatCol);
                    bool isCoughMate = (r == CoughSeatRow && c == CoughSeatCol);
                    Vector2 pos = new Vector2(DeskColXs[c], DeskRowYs[r]);

                    var dSh = UiFactory.CreatePanel($"DeskShadow_{r}_{c}", roomFrame,
                        new Color(0.08f, 0.05f, 0.03f, 0.22f), softDiscSp, false);
                    dSh.rectTransform.anchorMin = dSh.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    dSh.rectTransform.anchoredPosition = pos + new Vector2(0f, -56f);
                    dSh.rectTransform.sizeDelta = new Vector2(188f, 38f);

                    if (isPlayer)
                    {
                        var seatHalo = UiFactory.CreatePanel("PlayerSeatRing", roomFrame,
                            new Color(1f, 0.86f, 0.30f, 0.26f), softDiscSp, false);
                        seatHalo.rectTransform.anchorMin = seatHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        seatHalo.rectTransform.anchoredPosition = pos + new Vector2(0f, -38f);
                        seatHalo.rectTransform.sizeDelta = new Vector2(224f, 74f);

                        playerDeskImg = CreateCenterSprite(roomFrame, "PlayerExamDesk", playerWriteSprites[0], pos, new Vector2(196f, 166f));
                        playerDeskRt = playerDeskImg.rectTransform;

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
                    else if (isFriend)
                    {
                        var friendHalo = UiFactory.CreatePanel("FriendSeatRing", roomFrame,
                            new Color(0.32f, 0.92f, 0.72f, 0.24f), softDiscSp, false);
                        friendHalo.rectTransform.anchorMin = friendHalo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                        friendHalo.rectTransform.anchoredPosition = pos + new Vector2(0f, -38f);
                        friendHalo.rectTransform.sizeDelta = new Vector2(224f, 74f);

                        friendDeskImg = CreateCenterSprite(roomFrame, "FriendExamDesk", friendIdleSprites[0], pos, new Vector2(196f, 166f));
                        friendDeskRt = friendDeskImg.rectTransform;

                        var fTagBg = UiFactory.CreatePanel("FriendSeatTag", roomFrame,
                            new Color(0.76f, 0.96f, 0.88f, 1f), UiDesignTokens.ThinWoodPanel, false, 4.4f);
                        friendTagRt = fTagBg.rectTransform;
                        friendTagRt.anchorMin = friendTagRt.anchorMax = new Vector2(0.5f, 0.5f);
                        friendTagRt.anchoredPosition = pos + new Vector2(0f, 92f);
                        friendTagRt.sizeDelta = new Vector2(114f, 24f);
                        var fTagTxt = UiFactory.CreateText("FriendTagTxt", friendTagRt, "BẠN CẦN CỨU", font,
                            11f, new Color(0.10f, 0.24f, 0.16f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                        UiFactory.StretchFill(fTagTxt.rectTransform, 6f, 1f, 6f, 1f);
                        fTagTxt.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                    else
                    {
                        Sprite mateSp = otherMateSprites[variantCursor % otherMateSprites.Length];
                        variantCursor++;
                        var deskImg = CreateCenterSprite(roomFrame, $"ExamDesk_{r}_{c}", mateSp, pos, new Vector2(196f, 166f));
                        if (isCoughMate) coughMateRt = deskImg.rectTransform;
                    }
                }
            }

            // Arcing Folded Cheat-Sheet Paper flying between Player (Col 1) and Friend (Col 2)
            var paperImg = CreateCenterSprite(roomFrame, "FlyingCheatSheet", foldedPaperSp, new Vector2(0f, DeskRowYs[PlayerSeatRow]), new Vector2(44f, 34f));
            flyingPaperImg = paperImg;
            flyingPaperRt = paperImg.rectTransform;
            flyingPaperImg.enabled = false;

            // Compact ThinWoodPanel Pass Meter floating cleanly right above the center aisle between Player & Friend
            var meterPanel = UiFactory.CreatePanel("AislePassMeter", roomFrame, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.8f);
            aisleMeterGo = meterPanel.gameObject;
            aisleMeterRt = meterPanel.rectTransform;
            aisleMeterRt.anchorMin = aisleMeterRt.anchorMax = new Vector2(0.5f, 0.5f);
            aisleMeterRt.anchoredPosition = new Vector2(0f, DeskRowYs[PlayerSeatRow] + 92f);
            aisleMeterRt.sizeDelta = new Vector2(178f, 44f);

            aisleMeterTxt = UiFactory.CreateText("MeterTxt", aisleMeterRt, "ĐANG TRUYỀN · 0%", font,
                11.5f, new Color(0.68f, 0.96f, 1f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            aisleMeterTxt.textWrappingMode = TextWrappingModes.NoWrap;
            aisleMeterTxt.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            aisleMeterTxt.rectTransform.anchorMax = new Vector2(1f, 0.95f);
            aisleMeterTxt.rectTransform.offsetMin = new Vector2(8f, 0f);
            aisleMeterTxt.rectTransform.offsetMax = new Vector2(-8f, 0f);

            var mTrack = UiFactory.CreatePanel("MeterTrack", aisleMeterRt, new Color(0.06f, 0.04f, 0.02f, 0.78f), null, false);
            mTrack.rectTransform.anchorMin = new Vector2(0f, 0f);
            mTrack.rectTransform.anchorMax = new Vector2(1f, 0f);
            mTrack.rectTransform.pivot = new Vector2(0.5f, 0f);
            mTrack.rectTransform.offsetMin = new Vector2(12f, 8f);
            mTrack.rectTransform.offsetMax = new Vector2(-12f, 16f);

            aisleMeterFill = UiFactory.CreatePanel("MeterFill", mTrack.transform, new Color(0.24f, 0.84f, 0.98f, 1f), null, false);
            aisleMeterFill.rectTransform.anchorMin = Vector2.zero;
            aisleMeterFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            aisleMeterFill.rectTransform.offsetMin = Vector2.zero;
            aisleMeterFill.rectTransform.offsetMax = Vector2.zero;
            aisleMeterGo.SetActive(false);

            // Floating "+1 PHAO!" popup above Friend's desk
            var pOneGo = new GameObject("PlusOnePhaoPopup", typeof(RectTransform), typeof(CanvasGroup));
            pOneGo.transform.SetParent(roomFrame, false);
            plusOneRt = pOneGo.GetComponent<RectTransform>();
            plusOneRt.anchorMin = plusOneRt.anchorMax = new Vector2(0.5f, 0.5f);
            plusOneRt.sizeDelta = new Vector2(140f, 34f);
            plusOneRt.anchoredPosition = new Vector2(DeskColXs[FriendSeatCol], DeskRowYs[FriendSeatRow] + 115f);
            plusOneCg = pOneGo.GetComponent<CanvasGroup>();
            plusOneCg.blocksRaycasts = false;
            plusOneCg.alpha = 0f;
            plusOneTxt = UiFactory.CreateText("PlusOneTxt", plusOneRt, "+1 PHAO!", font,
                22f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            plusOneTxt.outlineWidth = 0.28f;
            plusOneTxt.outlineColor = new Color(0.16f, 0.09f, 0.03f, 0.96f);
            UiFactory.StretchFill(plusOneTxt.rectTransform);
            pOneGo.SetActive(false);

            // Friend quick-plea / thank-you bubble (right side of friend's head)
            friendBubbleGo = BuildMiniRpgBubble(roomFrame, "FriendSpeechBubble",
                new Vector2(DeskColXs[FriendSeatCol] + 125f, DeskRowYs[FriendSeatRow] + 108f),
                new Vector2(214f, 40f), font, out friendBubbleTxt, out friendBubbleCg);

            // Tactical Cough Buddy speech bubble (above Row 0 Col 3 classmate!)
            coughBubbleGo = BuildMiniRpgBubble(roomFrame, "CoughSpeechBubble",
                new Vector2(DeskColXs[CoughSeatCol] - 35f, DeskRowYs[CoughSeatRow] + 102f),
                new Vector2(276f, 48f), font, out coughBubbleTxt, out coughBubbleCg);

            // Thầy Đăng Speech Bubble (always drawn on top of desks, clear of top HUD!)
            proctorBubbleGo = BuildMiniRpgBubble(roomFrame, "ProctorSpeechBubble",
                new Vector2(170f, 260f), new Vector2(368f, 54f), font, out proctorBubbleTxt, out proctorBubbleCg);
            proctorBubbleRt = proctorBubbleGo.GetComponent<RectTransform>();
        }

        static GameObject BuildMiniRpgBubble(
            Transform parent,
            string name,
            Vector2 pos,
            Vector2 size,
            TMP_FontAsset font,
            out TextMeshProUGUI txt,
            out CanvasGroup cg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            cg = go.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.alpha = 0f;

            var bOuter = UiFactory.CreatePanel("BubbleBorder", rt, new Color(0.24f, 0.15f, 0.09f, 1f), null, false);
            UiFactory.StretchFill(bOuter.rectTransform);
            var bFill = UiFactory.CreatePanel("BubbleFill", bOuter.transform, new Color(0.99f, 0.96f, 0.89f, 0.98f), null, false);
            UiFactory.StretchFill(bFill.rectTransform, 3f, 3f, 3f, 3f);

            txt = UiFactory.CreateText("BubbleText", bFill.transform, "", font,
                13.5f, new Color(0.19f, 0.11f, 0.06f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 10f;
            txt.fontSizeMax = 13.5f;
            txt.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.StretchFill(txt.rectTransform, 10f, 4f, 10f, 4f);
            go.SetActive(false);
            return go;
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

        void BuildTopAndBottomHud(Transform parent, TMP_FontAsset font)
        {
            // Top-Left Progress Pill (ThinWoodPanel + 6 golden cheat-sheet pip slots + continuous cyan bar!)
            var leftPill = UiFactory.CreatePanel("ExamHeaderPill", parent, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.0f);
            var lRt = leftPill.rectTransform;
            lRt.anchorMin = lRt.anchorMax = lRt.pivot = new Vector2(0f, 1f);
            lRt.anchoredPosition = new Vector2(20f, -16f);
            lRt.sizeDelta = new Vector2(468f, 66f);

            string buffSuffix = "";
            if (usedDocBuff && hasHeistBuff) buffSuffix = " · +52% Buff";
            else if (usedDocBuff) buffSuffix = " · Photo +32%";
            else if (hasHeistBuff) buffSuffix = " · Đề trộm +20%";

            var titleTxt = UiFactory.CreateText("Title", lRt, "CHẶNG 2 · TRUYỀN PHAO" + buffSuffix, font,
                14f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.46f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.76f, 0.94f);
            titleTxt.rectTransform.offsetMin = new Vector2(18f, 0f);
            titleTxt.rectTransform.offsetMax = Vector2.zero;
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;
            titleTxt.overflowMode = TextOverflowModes.Ellipsis;

            progressText = UiFactory.CreateText("ProgCount", lRt, $"0 / {TargetPasses}", font,
                15f, UiTheme.BannerGold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            progressText.rectTransform.anchorMin = new Vector2(0.76f, 0.46f);
            progressText.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            progressText.rectTransform.offsetMin = Vector2.zero;
            progressText.rectTransform.offsetMax = new Vector2(-18f, 0f);
            progressText.textWrappingMode = TextWrappingModes.NoWrap;

            // 6 crisp cheat-sheet indicator pips right above the smooth progress track
            var pipRow = UiFactory.CreateRect("PassPipsRow", lRt);
            pipRow.anchorMin = new Vector2(0f, 0f);
            pipRow.anchorMax = new Vector2(1f, 0f);
            pipRow.pivot = new Vector2(0.5f, 0f);
            pipRow.offsetMin = new Vector2(18f, 22f);
            pipRow.offsetMax = new Vector2(-18f, 30f);
            var pipHlg = pipRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            pipHlg.spacing = 6f;
            pipHlg.childControlWidth = true;
            pipHlg.childControlHeight = true;
            pipHlg.childForceExpandWidth = true;
            pipHlg.childForceExpandHeight = true;
            for (int i = 0; i < TargetPasses; i++)
            {
                passPipImgs[i] = UiFactory.CreatePanel($"Pip_{i}", pipRow, new Color(0.10f, 0.07f, 0.04f, 0.72f), null, false);
            }

            var track = UiFactory.CreatePanel("ProgressTrack", lRt, new Color(0.06f, 0.04f, 0.02f, 0.76f), null, false);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.offsetMin = new Vector2(18f, 10f);
            track.rectTransform.offsetMax = new Vector2(-18f, 17f);

            progressFill = UiFactory.CreatePanel("ProgressFill", track.transform, new Color(0.24f, 0.80f, 0.98f, 1f), null, false);
            progressFill.rectTransform.anchorMin = Vector2.zero;
            progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            progressFill.rectTransform.offsetMin = Vector2.zero;
            progressFill.rectTransform.offsetMax = Vector2.zero;

            // Top-Right Strip: Proctor Status Pill + Timer Pill + Exit Button
            var rightStrip = UiFactory.CreateRect("TopRightStrip", parent);
            rightStrip.anchorMin = rightStrip.anchorMax = rightStrip.pivot = new Vector2(1f, 1f);
            rightStrip.anchoredPosition = new Vector2(-20f, -18f);
            rightStrip.sizeDelta = new Vector2(560f, 46f);

            var hlg = rightStrip.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            statusPillBg = UiFactory.CreatePanel("ProctorStatusPill", rightStrip, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.4f);
            var stLe = statusPillBg.gameObject.AddComponent<LayoutElement>();
            stLe.preferredWidth = 278f;
            stLe.preferredHeight = 44f;
            statusPillText = UiFactory.CreateText("StatusTxt", statusPillBg.transform, "Thầy Đăng đang viết bảng", font,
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
            timerText = UiFactory.CreateText("TimerTxt", timerPill.transform, "01:45", font,
                16f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            timerText.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.StretchFill(timerText.rectTransform, 8f, 2f, 8f, 2f);

            UiModalKit.CreateActionButton(rightStrip, "ExitBtn", "Thoát [ESC]", font,
                primary: false, onClick: () => Close(false), preferredHeight: 44f, preferredWidth: 118f, maxFontSize: 13f);

            // Bottom-Left Action Hint Pill (ThinWoodPanel)
            var leftHint = UiFactory.CreatePanel("PassHintPill", parent, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.4f);
            var lhRt = leftHint.rectTransform;
            lhRt.anchorMin = lhRt.anchorMax = lhRt.pivot = new Vector2(0f, 0f);
            lhRt.anchoredPosition = new Vector2(20f, 18f);
            lhRt.sizeDelta = new Vector2(342f, 44f);
            bottomPassHintTxt = UiFactory.CreateText("PassHintTxt", lhRt, "GIỮ [SPACE] / [E] · TRUYỀN PHAO", font,
                13f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            bottomPassHintTxt.textWrappingMode = TextWrappingModes.NoWrap;
            bottomPassHintTxt.enableAutoSizing = true;
            bottomPassHintTxt.fontSizeMin = 10f;
            bottomPassHintTxt.fontSizeMax = 13f;
            UiFactory.StretchFill(bottomPassHintTxt.rectTransform, 12f, 4f, 12f, 4f);

            // Bottom-Right Tactical Cough Button Card (ThinWoodPanel + live distraction bar)
            var coughCard = UiFactory.CreatePanel("TacticalCoughBtn", parent, UiDesignTokens.PrimaryButtonTint, UiDesignTokens.ThinWoodPanel, true, 3.4f);
            var cRt = coughCard.rectTransform;
            cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(1f, 0f);
            cRt.anchoredPosition = new Vector2(-20f, 18f);
            cRt.sizeDelta = new Vector2(316f, 52f);
            coughBtnBg = coughCard;
            coughBtn = coughCard.gameObject.AddComponent<Button>();
            coughBtn.targetGraphic = coughCard;
            coughBtn.onClick.AddListener(TriggerCough);

            coughBtnTxt = UiFactory.CreateText("CoughTxt", cRt, $"HO CHIẾN THUẬT [C]  ({coughLeft})", font,
                13.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            coughBtnTxt.textWrappingMode = TextWrappingModes.NoWrap;
            coughBtnTxt.enableAutoSizing = true;
            coughBtnTxt.fontSizeMin = 10.5f;
            coughBtnTxt.fontSizeMax = 13.5f;
            coughBtnTxt.rectTransform.anchorMin = new Vector2(0f, 0.24f);
            coughBtnTxt.rectTransform.anchorMax = new Vector2(1f, 0.94f);
            coughBtnTxt.rectTransform.offsetMin = new Vector2(12f, 0f);
            coughBtnTxt.rectTransform.offsetMax = new Vector2(-12f, 0f);

            var cTrack = UiFactory.CreatePanel("CoughBarTrack", cRt, new Color(0.06f, 0.04f, 0.02f, 0.72f), null, false);
            cTrack.rectTransform.anchorMin = new Vector2(0f, 0f);
            cTrack.rectTransform.anchorMax = new Vector2(1f, 0f);
            cTrack.rectTransform.pivot = new Vector2(0.5f, 0f);
            cTrack.rectTransform.offsetMin = new Vector2(14f, 7f);
            cTrack.rectTransform.offsetMax = new Vector2(-14f, 12f);
            coughActiveBarFill = UiFactory.CreatePanel("CoughBarFill", cTrack.transform, new Color(0.38f, 0.94f, 0.64f, 1f), null, false);
            coughActiveBarFill.rectTransform.anchorMin = Vector2.zero;
            coughActiveBarFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            coughActiveBarFill.rectTransform.offsetMin = Vector2.zero;
            coughActiveBarFill.rectTransform.offsetMax = Vector2.zero;
        }

        void BuildIntroAndResultModals(Transform parent, TMP_FontAsset font)
        {
            var intro = UiModalKit.CreateStandardModal(
                parent,
                "Stage2IntroModal",
                "CHẶNG 2 · TRUYỀN PHAO CỨU BẠN (TÒA B · B204)",
                new Vector2(690f, 405f),
                font, font, withDimBackdrop: true, onClose: () => Close(false));
            introModalRoot = intro.overlayRoot;

            UiModalKit.AddInfoRow(intro.bodyRoot, "TRUYỀN PHAO",
                "Khi Thầy Đăng <b>quay lưng viết bảng</b>: <b>GIỮ [SPACE]</b> hoặc <b>[E]</b> (hoặc giữ Chuột trái) để truyền phao cho bạn áo xanh lá bàn bên cạnh.",
                font, font, highlightCard: false);
            UiModalKit.AddInfoRow(intro.bodyRoot, "TUẦN TRA",
                "Khi Thầy Đăng khựng phấn <b>[!]</b> hoặc <b>bước xuống đi tuần tra</b>: <b>THẢ PHÍM NGAY</b> để cả hai thu tay giả vờ viết bài!",
                font, font, highlightCard: false);
            UiModalKit.AddInfoRow(intro.bodyRoot, "HO [C]",
                $"Bấm <b>[C] HO CHIẾN THUẬT</b> ({coughLeft} lượt) để bạn góc trên giả vờ ho đánh lạc hướng Thầy Đăng trong <b>2.8 giây</b>!",
                font, font, highlightCard: false);

            string goalLine = $"Truyền đủ <b>{TargetPasses} / {TargetPasses} tờ phao</b> trong 01:45 để qua Môn 2!";
            if (usedDocBuff) goalLine += " Đã kích hoạt <b>Tài liệu Tiệm Photo (+32% tốc độ)</b>!";
            else if (hasHeistBuff) goalLine += " Đã kích hoạt <b>Buff Đề thi (+20% tốc độ)</b>!";
            UiModalKit.AddInfoRow(intro.bodyRoot, "MỤC TIÊU", goalLine, font, font, highlightCard: true);

            UiModalKit.CreateActionButton(intro.footerRoot, "StartStage2Btn", "BẮT ĐẦU TRUYỀN PHAO  [Space]", font,
                primary: true, onClick: DismissIntroModal, preferredHeight: 44f, preferredWidth: 320f, maxFontSize: 15f);
            introModalRoot.SetActive(false);

            var res = UiModalKit.CreateStandardModal(
                parent,
                "Stage2ResultModal",
                "KẾT QUẢ CHẶNG 2",
                new Vector2(675f, 345f),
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

        void SwitchPhase(ProctorPhase next, bool silent = false)
        {
            ProctorPhase prev = phase;
            phase = next;
            float tension = Mathf.Clamp01((float)passesDone / TargetPasses);

            switch (next)
            {
                case ProctorPhase.WritingSafe:
                {
                    bool quickDoubleCheck = prev == ProctorPhase.PatrollingDanger && consecutiveQuickChecks < 2
                        && UnityEngine.Random.value < (0.38f + tension * 0.22f);
                    if (quickDoubleCheck)
                    {
                        consecutiveQuickChecks++;
                        phaseTimer = UnityEngine.Random.Range(0.45f, 0.95f);
                    }
                    else
                    {
                        consecutiveQuickChecks = 0;
                        phaseTimer = UnityEngine.Random.Range(
                            Mathf.Lerp(1.05f, 0.68f, tension),
                            Mathf.Lerp(2.70f, 1.82f, tension));
                    }

                    proctorTargetX = UnityEngine.Random.Range(-115f, 115f);
                    if (alertPopRt != null) alertPopRt.gameObject.SetActive(false);
                    if (proctorImg != null)
                    {
                        proctorImg.sprite = dangWrite0 ?? dangIdle;
                        proctorImg.rectTransform.localScale = Vector3.one;
                    }
                    writingChatterTimer = UnityEngine.Random.Range(2.1f, 3.2f);
                    chalkSfxTimer = 0.20f;
                    if (distractedTimer <= 0f)
                    {
                        ShowProctorBubble(WritingBubbles[writingBubbleCursor % WritingBubbles.Length], playChatter: !silent);
                        writingBubbleCursor++;
                        SetStatusPill("An toàn · Thầy Đăng đang viết bảng", new Color(0.76f, 0.98f, 0.80f, 1f), Color.white);
                    }
                    break;
                }
                case ProctorPhase.TurningWarn:
                {
                    phaseTimer = UnityEngine.Random.Range(Mathf.Lerp(0.45f, 0.34f, tension), Mathf.Lerp(0.68f, 0.50f, tension));
                    if (alertPopRt != null)
                    {
                        alertPopRt.gameObject.SetActive(true);
                        alertPopRt.localScale = Vector3.one * 1.45f;
                    }
                    if (proctorImg != null)
                    {
                        proctorImg.sprite = dangWarn ?? dangGlare ?? dangIdle;
                        proctorImg.rectTransform.localScale = new Vector3(1.06f, 0.95f, 1f);
                    }
                    ShowProctorBubble(WarnBubbles[UnityEngine.Random.Range(0, WarnBubbles.Length)], playChatter: !silent);
                    SetStatusPill("CẢNH BÁO! Thầy sắp đi tuần!", new Color(1f, 0.90f, 0.38f, 1f), new Color(1f, 0.92f, 0.72f, 1f));
                    if (!silent) MinigameAudioController.EnsureInstance()?.PlayPop();
                    break;
                }
                case ProctorPhase.PatrollingDanger:
                {
                    phaseTimer = UnityEngine.Random.Range(1.25f, 2.65f);
                    patrolIsPausing = false;
                    patrolPauseTimer = UnityEngine.Random.Range(0.55f, 0.85f);
                    proctorTargetX = UnityEngine.Random.value < 0.5f ? -215f : 215f;
                    proctorFacingLeft = proctorTargetX < proctorX;
                    heartbeatSfxTimer = 0.65f;
                    if (alertPopRt != null) alertPopRt.gameObject.SetActive(false);
                    ShowProctorBubble(PatrolBubbles[UnityEngine.Random.Range(0, PatrolBubbles.Length)], playChatter: !silent);
                    SetStatusPill("NGUY HIỂM! Thầy Đăng đang đi tuần!", new Color(1f, 0.48f, 0.44f, 1f), new Color(1f, 0.76f, 0.74f, 1f));
                    if (!silent)
                    {
                        MinigameAudioController.EnsureInstance()?.PlayClink();
                        PlayExamSfx(sfxHeartbeat, 0.35f, 1.0f);
                    }
                    break;
                }
            }
        }

        void TriggerCough()
        {
            if (!running || caught || finishedModalOpen || coughLeft <= 0 || distractedTimer > 0f) return;
            if (introModalRoot != null && introModalRoot.activeSelf) return;

            coughLeft--;
            distractedTimer = 2.8f;
            coughShakeTimer = 0.55f;
            phase = ProctorPhase.WritingSafe;
            phaseTimer = 2.95f;
            proctorTargetX = 215f;
            if (alertPopRt != null) alertPopRt.gameObject.SetActive(false);

            PlayExamSfx(sfxCough, 0.52f, UnityEngine.Random.Range(0.95f, 1.06f));
            MinigameAudioController.EnsureInstance()?.PlayNpcChatter();

            if (coughBubbleGo != null && coughBubbleTxt != null)
            {
                coughBubbleTxt.text = "KHỤ!! KHỤ!! Thầy ơi cho em xin uống ngụm nước!!";
                coughBubbleGo.SetActive(true);
            }

            ShowProctorBubble("Ủa em góc kia ho dữ vậy? Cứ uống nước từ từ đi nha!", playChatter: false);
            SetStatusPill("ĐÁNH LẠC HƯỚNG! Truyền phao ngay!", new Color(0.62f, 0.98f, 0.78f, 1f), new Color(0.84f, 1f, 0.90f, 1f));
            RefreshCoughButtonUi();
        }

        void RefreshCoughButtonUi()
        {
            if (coughBtnTxt != null)
            {
                if (distractedTimer > 0f)
                {
                    coughBtnTxt.text = $"ĐANG ĐÁNH LẠC HƯỚNG · {distractedTimer:0.0}s";
                    coughBtnTxt.color = new Color(0.64f, 0.98f, 0.78f, 1f);
                }
                else
                {
                    coughBtnTxt.text = $"HO CHIẾN THUẬT [C]  ({coughLeft})";
                    coughBtnTxt.color = coughLeft > 0 ? UiTheme.BannerGold : new Color(0.72f, 0.68f, 0.64f, 0.78f);
                }
            }
            if (coughBtn != null) coughBtn.interactable = coughLeft > 0 && distractedTimer <= 0f;
            if (coughBtnBg != null)
            {
                coughBtnBg.color = distractedTimer > 0f
                    ? new Color(0.76f, 0.98f, 0.84f, 1f)
                    : (coughLeft > 0 ? UiDesignTokens.PrimaryButtonTint : new Color(0.72f, 0.68f, 0.65f, 0.72f));
            }
            if (coughActiveBarFill != null)
            {
                float frac = distractedTimer > 0f ? Mathf.Clamp01(distractedTimer / 2.8f) : 0f;
                coughActiveBarFill.rectTransform.anchorMax = new Vector2(frac, 1f);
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

        void ShowFriendBubble(string text, float duration)
        {
            if (friendBubbleGo == null || friendBubbleTxt == null) return;
            friendBubbleTxt.text = text;
            friendBubbleGo.SetActive(true);
            friendBubbleTimer = duration;
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null || stageRoot == null) { running = false; return; }

            float dt = Time.unscaledDeltaTime;

            // 1. Intro Modal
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

            // 2. Result Modal
            if (finishedModalOpen)
            {
                if (Time.frameCount != modalShownFrame &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)))
                {
                    Close(resultIsWin);
                }
                return;
            }

            // 3. Caught Dramatic Beat -> Result Modal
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
                        title: "ĐÌNH CHỈ THI · CHƯA QUA CHẶNG 2",
                        row1Tag: "LÝ DO",
                        row1Text: lastFailReason,
                        row2Tag: "HẬU QUẢ",
                        row2Text: $"Đã truyền: <b>{passesDone} / {TargetPasses}</b> tờ phao (-15 Tinh thần). Hãy về <b>Phòng trọ P.204</b> ngủ qua ngày mới rồi quay lại Tòa B thi lại Chặng 2!",
                        btnLabel: "ĐÓNG  [Space]");
                }
                return;
            }

            if (Time.frameCount != launchedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                Close(false);
                return;
            }
            if (Input.GetKeyDown(KeyCode.C)) TriggerCough();

            // 4. Countdown Timer (+ subtle tick during final 15s)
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
                TriggerFail("Hết giờ làm bài! Bạn chưa kịp truyền đủ 6 tờ phao cứu bạn.", showStamp: false);
                return;
            }

            // 5. Distraction & Proctor Patrol State Machine
            if (distractedTimer > 0f)
            {
                distractedTimer = Mathf.Max(0f, distractedTimer - dt);
                RefreshCoughButtonUi();
                if (distractedTimer <= 0f)
                {
                    if (coughBubbleGo != null) coughBubbleGo.SetActive(false);
                    SetStatusPill("An toàn · Thầy Đăng đang viết bảng", new Color(0.76f, 0.98f, 0.80f, 1f), Color.white);
                }
            }

            phaseTimer -= dt;
            animTimer += dt;
            UpdateProctorVisuals(dt);
            UpdateCoughAndFriendBubbles(dt);

            if (phaseTimer <= 0f && distractedTimer <= 0f)
            {
                if (phase == ProctorPhase.WritingSafe) SwitchPhase(ProctorPhase.TurningWarn);
                else if (phase == ProctorPhase.TurningWarn)
                {
                    bool fakeOut = UnityEngine.Random.value < 0.24f;
                    SwitchPhase(fakeOut ? ProctorPhase.WritingSafe : ProctorPhase.PatrollingDanger);
                }
                else
                {
                    SwitchPhase(ProctorPhase.WritingSafe);
                }
            }

            // 6. Player Input (ignore mouse hold over UI buttons!)
            bool mouseHeldOnStage = Input.GetMouseButton(0) &&
                (EventSystem.current == null || !IsPointerOverButton());
            bool holding = previewForcePass || testHoldInput || Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.E) || mouseHeldOnStage;

            if (holding != wasHoldingLastFrame)
            {
                wasHoldingLastFrame = holding;
                if (holding)
                {
                    paperSfxTimer = 0.06f;
                    PlayExamSfx(sfxPaperRustle, 0.26f, 0.96f);
                }
            }

            // 7. Apply Core Passing Progress & Caught Detection
            if (holding && !previewForcePass)
            {
                if (phase == ProctorPhase.PatrollingDanger && distractedTimer <= 0f)
                {
                    TriggerFail("BỊ BẮT QUẢ TANG! Thầy Đăng đi tuần phát hiện bạn đang truyền phao cho bạn!", showStamp: true);
                    return;
                }

                float heistMult = hasHeistBuff ? 1.20f : 1.0f;
                currentPassPct += 38f * passSpeedMult * heistMult * dt;

                paperSfxTimer -= dt;
                if (paperSfxTimer <= 0f)
                {
                    paperSfxTimer = 0.30f;
                    float pitch = Mathf.Lerp(0.92f, 1.26f, Mathf.Clamp01(currentPassPct / 100f));
                    PlayExamSfx(sfxPaperRustle, 0.22f, pitch);
                }

                if (currentPassPct >= 100f)
                {
                    currentPassPct = 0f;
                    passesDone++;
                    plusOneTimer = 1.15f;
                    if (plusOneRt != null) plusOneRt.gameObject.SetActive(true);
                    MinigameAudioController.EnsureInstance()?.PlaySuccess();
                    ShowFriendBubble(FriendThanks[(passesDone - 1) % FriendThanks.Length], 1.8f);
                    RefreshProgressUi();

                    if (passesDone >= TargetPasses)
                    {
                        GameEventManager.RaiseSystemToast("XUẤT SẮC! Bạn đã truyền đủ 6 tờ phao cứu bạn — Qua Chặng 2!", ToastSeverity.Positive);
                        string rem = $"{Mathf.FloorToInt(timeLeft / 60f):00}:{Mathf.FloorToInt(timeLeft % 60f):00}";
                        ShowResultModal(
                            won: true,
                            title: "HOÀN THÀNH CHẶNG 2 / 3 · QUA MÔN TRUYỀN PHAO!",
                            row1Tag: "KẾT QUẢ",
                            row1Text: $"Truyền gọn <b>{TargetPasses} / {TargetPasses} tờ phao</b> cứu bạn an toàn (còn dư {rem})! Tiến độ kỳ thi: <b>2 / 3 môn</b>.",
                            row2Tag: "TIẾP THEO",
                            row2Text: "Về <b>Phòng trọ P.204</b> ngủ qua ngày mới, sau đó ra <b>Nhà Thể Dục KHTN</b> (dấu <b>[!]</b> vàng) đạt điểm tối đa 1 môn (Penalty / Bóng rổ / Aerobic)!",
                            btnLabel: "TIẾP TỤC  [Space]");
                        return;
                    }
                }
            }

            // 8. Smooth Visual Updates
            float targetTotalFrac = Mathf.Clamp01((passesDone + currentPassPct / 100f) / TargetPasses);
            displayedTotalFrac = Mathf.Lerp(displayedTotalFrac, targetTotalFrac, Mathf.Clamp01(dt * 12f));
            if (Mathf.Abs(targetTotalFrac - displayedTotalFrac) < 0.002f) displayedTotalFrac = targetTotalFrac;

            RefreshProgressUi();
            UpdateChalkboardLines();
            UpdatePassingVisuals(holding, dt);
            UpdateDangerVignette(dt);
            UpdateScreenShake(dt);

            float tagBob = Mathf.Sin(Time.unscaledTime * 4.2f) * 3.5f;
            if (playerTagRt != null)
                playerTagRt.anchoredPosition = new Vector2(DeskColXs[PlayerSeatCol], DeskRowYs[PlayerSeatRow] + 92f + tagBob);
            if (friendTagRt != null)
                friendTagRt.anchoredPosition = new Vector2(DeskColXs[FriendSeatCol], DeskRowYs[FriendSeatRow] + 92f - tagBob * 0.7f);
        }

        static bool IsPointerOverButton()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var ped = new PointerEventData(es) { position = Input.mousePosition };
            var results = new List<RaycastResult>(4);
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

            if (distractedTimer > 0f)
            {
                // Thầy Đăng turns toward the coughing student in Row 0 Col 3!
                proctorY = Mathf.Lerp(proctorY, 152f, Mathf.Clamp01(dt * 7f));
                proctorX = Mathf.Lerp(proctorX, 215f, Mathf.Clamp01(dt * 3.2f));
                bool walkingThere = Mathf.Abs(proctorX - 215f) > 12f;
                if (walkingThere)
                {
                    int wf = Mathf.FloorToInt(animTimer * 7f) % 4;
                    proctorImg.sprite = dangWalkSprites[wf] ?? dangTalk ?? dangIdle;
                }
                else
                {
                    proctorImg.sprite = dangTalk ?? dangPoint ?? dangIdle;
                }
                proctorImg.rectTransform.localScale = new Vector3(1f, 1f, 1f);
            }
            else if (phase == ProctorPhase.WritingSafe)
            {
                proctorY = Mathf.Lerp(proctorY, 168f, Mathf.Clamp01(dt * 7f));
                proctorX = Mathf.Lerp(proctorX, proctorTargetX, Mathf.Clamp01(dt * 1.5f));
                if (Mathf.Abs(proctorX - proctorTargetX) < 10f)
                    proctorTargetX = UnityEngine.Random.Range(-115f, 115f);

                writingChatterTimer -= dt;
                if (writingChatterTimer <= 0f)
                {
                    writingChatterTimer = UnityEngine.Random.Range(2.4f, 3.6f);
                    ShowProctorBubble(WritingBubbles[writingBubbleCursor % WritingBubbles.Length], playChatter: true);
                    writingBubbleCursor++;
                }

                chalkSfxTimer -= dt;
                if (chalkSfxTimer <= 0f)
                {
                    chalkSfxTimer = UnityEngine.Random.Range(0.46f, 0.72f);
                    PlayExamSfx(sfxChalkScratch, 0.16f, UnityEngine.Random.Range(0.86f, 1.18f));
                }

                int wf = Mathf.FloorToInt(animTimer * 3.6f) % 2;
                proctorImg.sprite = (wf == 0 ? dangWrite0 : dangWrite1) ?? dangIdle;
                proctorImg.rectTransform.localScale = Vector3.Lerp(proctorImg.rectTransform.localScale, Vector3.one, dt * 12f);
            }
            else if (phase == ProctorPhase.TurningWarn)
            {
                proctorY = Mathf.Lerp(proctorY, 164f, Mathf.Clamp01(dt * 9f));
                proctorImg.sprite = dangWarn ?? dangGlare ?? dangIdle;
                proctorImg.rectTransform.localScale = Vector3.Lerp(proctorImg.rectTransform.localScale, Vector3.one, dt * 14f);

                if (alertPopRt != null && alertPopRt.gameObject.activeSelf)
                {
                    float pulse = 1.0f + Mathf.Sin(Time.unscaledTime * 18f) * 0.10f;
                    alertPopRt.localScale = Vector3.Lerp(alertPopRt.localScale, Vector3.one * pulse, dt * 14f);
                }
            }
            else // PatrollingDanger: Thầy Đăng steps DOWN off the podium and patrols across the classroom front!
            {
                proctorY = Mathf.Lerp(proctorY, 106f, Mathf.Clamp01(dt * 6.5f));
                patrolPauseTimer -= dt;
                if (patrolIsPausing)
                {
                    proctorImg.sprite = dangGlare ?? dangIdle;
                    proctorImg.rectTransform.localScale = new Vector3(proctorFacingLeft ? -1f : 1f, 1f, 1f);
                    if (patrolPauseTimer <= 0f)
                    {
                        patrolIsPausing = false;
                        patrolPauseTimer = UnityEngine.Random.Range(0.65f, 1.05f);
                        proctorTargetX = proctorX >= 0f ? -230f : 230f;
                        proctorFacingLeft = proctorTargetX < proctorX;
                    }
                }
                else
                {
                    float step = 195f * dt;
                    proctorX = Mathf.MoveTowards(proctorX, proctorTargetX, step);
                    proctorFacingLeft = proctorTargetX < proctorX;

                    int walkFrame = Mathf.FloorToInt(animTimer * 7.5f) % 4;
                    proctorImg.sprite = dangWalkSprites[walkFrame] ?? dangGlare ?? dangIdle;
                    // lecturer-dang-walk0..3 face RIGHT natively -> flip X when walking LEFT!
                    proctorImg.rectTransform.localScale = new Vector3(proctorFacingLeft ? -1f : 1f, 1f, 1f);

                    proctorWalkStepTimer -= dt;
                    if (proctorWalkStepTimer <= 0f)
                    {
                        proctorWalkStepTimer = 0.28f;
                        MinigameAudioController.EnsureInstance()?.PlayStep();
                    }

                    if (Mathf.Abs(proctorX - proctorTargetX) < 6f || patrolPauseTimer <= 0f)
                    {
                        patrolIsPausing = true;
                        patrolPauseTimer = UnityEngine.Random.Range(0.45f, 0.72f);
                    }
                }

                heartbeatSfxTimer -= dt;
                if (heartbeatSfxTimer <= 0f)
                {
                    heartbeatSfxTimer = 0.70f;
                    PlayExamSfx(sfxHeartbeat, 0.34f, UnityEngine.Random.Range(0.96f, 1.04f));
                }
            }

            proctorRt.anchoredPosition = new Vector2(proctorX, proctorY);

            // Smooth Thầy Đăng speech bubble tracking (never hits top HUD!)
            if (proctorBubbleGo != null && proctorBubbleGo.activeSelf && proctorBubbleRt != null)
            {
                float bubbleX = proctorX >= 0f ? proctorX - 210f : proctorX + 210f;
                proctorBubbleRt.anchoredPosition = new Vector2(Mathf.Clamp(bubbleX, -420f, 420f), proctorY + 96f);
                proctorBubbleCg.alpha = Mathf.MoveTowards(proctorBubbleCg.alpha, 1f, dt * 9f);
            }
            else if (proctorBubbleCg != null)
            {
                proctorBubbleCg.alpha = 0f;
            }

            // Smooth Scanning Vision Cone
            if (scanConeImg != null && scanConeRt != null)
            {
                bool activeDanger = phase == ProctorPhase.PatrollingDanger && distractedTimer <= 0f;
                bool activeWarn = phase == ProctorPhase.TurningWarn && distractedTimer <= 0f;
                float targetConeAlpha = activeDanger ? 0.25f : (activeWarn ? 0.11f : 0f);
                Color coneTint = activeDanger ? new Color(1f, 0.28f, 0.22f, 1f) : new Color(1f, 0.78f, 0.20f, 1f);
                float curA = Mathf.Lerp(scanConeImg.color.a, targetConeAlpha, Mathf.Clamp01(dt * 10f));
                scanConeImg.color = new Color(coneTint.r, coneTint.g, coneTint.b, curA);
                scanConeRt.anchoredPosition = new Vector2(proctorX, proctorY + 14f);

                float targetRot = activeDanger ? (proctorFacingLeft ? -20f : 20f) : 0f;
                float zRot = Mathf.LerpAngle(scanConeRt.localEulerAngles.z, targetRot, Mathf.Clamp01(dt * 6f));
                scanConeRt.localRotation = Quaternion.Euler(0f, 0f, zRot);
            }
        }

        void UpdateCoughAndFriendBubbles(float dt)
        {
            if (coughMateRt != null)
            {
                Vector2 basePos = new Vector2(DeskColXs[CoughSeatCol], DeskRowYs[CoughSeatRow]);
                if (coughShakeTimer > 0f)
                {
                    coughShakeTimer = Mathf.Max(0f, coughShakeTimer - dt);
                    float jx = Mathf.Sin(Time.unscaledTime * 55f) * 4.5f;
                    float jy = Mathf.Abs(Mathf.Cos(Time.unscaledTime * 42f)) * 3.5f;
                    coughMateRt.anchoredPosition = basePos + new Vector2(jx, jy);
                }
                else
                {
                    coughMateRt.anchoredPosition = Vector2.Lerp(coughMateRt.anchoredPosition, basePos, Mathf.Clamp01(dt * 16f));
                }
            }

            if (coughBubbleGo != null && coughBubbleGo.activeSelf && coughBubbleCg != null)
                coughBubbleCg.alpha = Mathf.MoveTowards(coughBubbleCg.alpha, 1f, dt * 10f);
            else if (coughBubbleCg != null)
                coughBubbleCg.alpha = 0f;

            if (friendBubbleGo != null && friendBubbleGo.activeSelf)
            {
                friendBubbleTimer -= dt;
                friendBubbleCg.alpha = friendBubbleTimer > 0.3f
                    ? Mathf.MoveTowards(friendBubbleCg.alpha, 1f, dt * 10f)
                    : Mathf.MoveTowards(friendBubbleCg.alpha, 0f, dt * 6f);
                if (friendBubbleTimer <= 0f) friendBubbleGo.SetActive(false);
            }
            else if (phase == ProctorPhase.WritingSafe && !wasHoldingLastFrame && UnityEngine.Random.value < dt * 0.14f)
            {
                ShowFriendBubble(FriendPleas[UnityEngine.Random.Range(0, FriendPleas.Length)], 2.2f);
            }

            if (plusOneTimer > 0f && plusOneRt != null && plusOneCg != null)
            {
                plusOneTimer = Mathf.Max(0f, plusOneTimer - dt);
                float t = 1f - (plusOneTimer / 1.15f);
                plusOneRt.anchoredPosition = new Vector2(DeskColXs[FriendSeatCol], DeskRowYs[FriendSeatRow] + 108f + t * 44f);
                plusOneCg.alpha = t < 0.72f ? 1f : Mathf.Clamp01((1f - t) / 0.28f);
                if (plusOneTimer <= 0f) plusOneRt.gameObject.SetActive(false);
            }
        }

        void UpdatePassingVisuals(bool holding, float dt)
        {
            int writeFrame = (Mathf.FloorToInt(animTimer * 2.2f) % 2 == 0) ? 0 : 1;
            int passFrame = (Mathf.FloorToInt(animTimer * 3.6f) % 2 == 0) ? 0 : 1;

            if (playerDeskImg != null)
            {
                playerDeskImg.sprite = holding ? playerPassSprites[passFrame] : playerWriteSprites[writeFrame];
                float targetX = DeskColXs[PlayerSeatCol] + (holding ? (hasDedicatedPassSprites ? 4f : 11f) : 0f);
                float targetTilt = (holding && !hasDedicatedPassSprites) ? -5f : 0f;
                Vector2 cur = playerDeskRt.anchoredPosition;
                playerDeskRt.anchoredPosition = new Vector2(
                    Mathf.Lerp(cur.x, targetX, Mathf.Clamp01(dt * 16f + 0.04f)),
                    DeskRowYs[PlayerSeatRow]);
                playerDeskRt.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.LerpAngle(playerDeskRt.localEulerAngles.z, targetTilt, Mathf.Clamp01(dt * 16f + 0.04f)));
            }

            if (friendDeskImg != null)
            {
                friendDeskImg.sprite = holding ? friendRecvSprites[passFrame] : friendIdleSprites[writeFrame];
                float targetX = DeskColXs[FriendSeatCol] + (holding ? (hasDedicatedFriendSprites ? -4f : -11f) : 0f);
                float targetTilt = (holding && !hasDedicatedFriendSprites) ? 5f : 0f;
                Vector2 cur = friendDeskRt.anchoredPosition;
                friendDeskRt.anchoredPosition = new Vector2(
                    Mathf.Lerp(cur.x, targetX, Mathf.Clamp01(dt * 16f + 0.04f)),
                    DeskRowYs[FriendSeatRow]);
                friendDeskRt.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.LerpAngle(friendDeskRt.localEulerAngles.z, targetTilt, Mathf.Clamp01(dt * 16f + 0.04f)));
            }

            // Arcing Folded Cheat Sheet across the center aisle between Player & Friend
            float normT = Mathf.Clamp01(currentPassPct / 100f);
            if (flyingPaperImg != null && flyingPaperRt != null)
            {
                flyingPaperImg.enabled = holding || currentPassPct > 1f;
                if (flyingPaperImg.enabled)
                {
                    float startX = DeskColXs[PlayerSeatCol] + 74f;
                    float endX = DeskColXs[FriendSeatCol] - 74f;
                    float px = Mathf.Lerp(startX, endX, normT);
                    float py = DeskRowYs[PlayerSeatRow] + 8f + Mathf.Sin(normT * Mathf.PI) * 34f;
                    flyingPaperRt.anchoredPosition = new Vector2(px, py);
                    flyingPaperRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(16f, -18f, normT));
                    float sc = holding ? (1.0f + Mathf.Sin(Time.unscaledTime * 12f) * 0.08f) : 0.88f;
                    flyingPaperRt.localScale = Vector3.one * sc;
                }
            }

            // Aisle Pass Progress Meter Chip
            if (aisleMeterGo != null)
            {
                bool showMeter = holding || currentPassPct > 1f;
                aisleMeterGo.SetActive(showMeter);
                if (showMeter)
                {
                    int pct = Mathf.FloorToInt(currentPassPct);
                    if (aisleMeterTxt != null)
                    {
                        aisleMeterTxt.text = holding ? $"ĐANG TRUYỀN · {pct}%" : $"TẠM DỪNG · {pct}%";
                        aisleMeterTxt.color = holding ? new Color(0.68f, 0.96f, 1f, 1f) : UiTheme.BannerGold;
                    }
                    if (aisleMeterFill != null)
                    {
                        aisleMeterFill.rectTransform.anchorMax = new Vector2(normT, 1f);
                        aisleMeterFill.color = holding ? new Color(0.24f, 0.84f, 0.98f, 1f) : new Color(0.95f, 0.74f, 0.24f, 1f);
                    }
                }
            }

            if (bottomPassHintTxt != null)
            {
                if (holding)
                {
                    bottomPassHintTxt.text = "ĐANG TRUYỀN PHAO · THẢ KHI THẦY QUAY!";
                    bottomPassHintTxt.color = new Color(0.56f, 0.96f, 1f, 1f);
                }
                else
                {
                    bottomPassHintTxt.text = (phase == ProctorPhase.WritingSafe || distractedTimer > 0f)
                        ? "GIỮ [SPACE] / [E] · TRUYỀN PHAO"
                        : "ĐANG GIẢ VỜ VIẾT BÀI";
                    bottomPassHintTxt.color = UiTheme.BannerGold;
                }
            }
        }

        void RefreshProgressUi()
        {
            if (progressFill != null) progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(displayedTotalFrac), 1f);
            if (progressText != null) progressText.text = $"{passesDone} / {TargetPasses}";
            for (int i = 0; i < TargetPasses; i++)
            {
                if (passPipImgs[i] == null) continue;
                if (i < passesDone) passPipImgs[i].color = UiTheme.BannerGold;
                else if (i == passesDone && currentPassPct > 1f) passPipImgs[i].color = new Color(0.24f, 0.80f, 0.98f, 0.95f);
                else passPipImgs[i].color = new Color(0.10f, 0.07f, 0.04f, 0.72f);
            }
        }

        void UpdateChalkboardLines()
        {
            if (chalkboardText == null) return;
            float elapsed = ExamDurationSec - timeLeft;
            int visibleLines = Mathf.Clamp(2 + Mathf.FloorToInt(elapsed / 16f), 2, ChalkLines.Length);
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
            else if (phase == ProctorPhase.PatrollingDanger && distractedTimer <= 0f)
            {
                targetA = 0.24f + Mathf.Sin(Time.unscaledTime * 8f) * 0.06f;
                targetCol = new Color(0.95f, 0.20f, 0.18f, 1f);
            }
            else if (phase == ProctorPhase.TurningWarn && distractedTimer <= 0f)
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
            caughtCloseTimer = 1.90f;
            screenShakeTimer = 0.34f;
            stampAnimT = 0f;

            if (proctorImg != null)
            {
                // ALWAYS use stern clipboard glare frame (dangGlare), never smiling lecture frame!
                proctorImg.sprite = dangGlare ?? dangWarn ?? dangIdle;
                proctorImg.rectTransform.localScale = Vector3.one;
            }
            if (alertPopRt != null) alertPopRt.gameObject.SetActive(true);
            ShowProctorBubble(showStamp
                ? "EM HÀNG CUỐI KIA!! TRUYỀN PHAO HẢ?! NỘP BÀI NGAY!!"
                : "HẾT GIỜ RỒI! Cả lớp dừng bút nộp bài!");
            SetStatusPill("ĐÌNH CHỈ THI · BỊ PHÁT HIỆN!", new Color(1f, 0.38f, 0.34f, 1f), new Color(1f, 0.72f, 0.70f, 1f));

            if (stampImg != null)
            {
                stampImg.enabled = showStamp && stampImg.sprite != null;
                if (stampImg.enabled && stampRt != null) stampRt.localScale = Vector3.one * 1.85f;
            }

            MinigameAudioController.EnsureInstance()?.PlayAlertWhistle();
            MinigameAudioController.EnsureInstance()?.PlayFail();
            GameEventManager.RaiseSystemToast(reason, ToastSeverity.Critical);
        }

        // ==================== AUDIO SUITE ====================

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
                uint seed = 0x51A7E213u;
                float prev = 0f;
                sfxChalkScratch = CreateExamClip("Exam2Sfx_Chalk", 0.09f, t =>
                {
                    seed = seed * 1664525u + 1013904223u;
                    float white = ((seed >> 16) & 0xFFFF) / 32768f - 1f;
                    float hp = white - prev * 0.72f;
                    prev = white;
                    float burst = Mathf.Sin(Mathf.Clamp01(t / 0.09f) * Mathf.PI);
                    float grain = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 52f * t);
                    return hp * burst * grain * 0.34f;
                });
            }

            if (sfxPaperRustle == null)
            {
                // Crisp folded-paper slide/rustle texture
                uint seed = 0x73B9C105u;
                float prev1 = 0f;
                float lp = 0f;
                sfxPaperRustle = CreateExamClip("Exam2Sfx_Paper", 0.11f, t =>
                {
                    seed = seed * 1664525u + 1013904223u;
                    float white = ((seed >> 16) & 0xFFFF) / 32768f - 1f;
                    float hp = white - prev1 * 0.65f;
                    prev1 = white;
                    lp = lp * 0.45f + hp * 0.55f;
                    float env = Mathf.Sin(Mathf.Clamp01(t / 0.11f) * Mathf.PI);
                    float crinkle = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 38f * t);
                    return lp * env * crinkle * 0.46f;
                });
            }

            if (sfxCough == null)
            {
                // Unmistakable comical double-cough ("Khụ! Khụ!") for Tactical Cough [C]
                uint seed = 0x39A12F77u;
                float lp = 0f;
                sfxCough = CreateExamClip("Exam2Sfx_Cough", 0.34f, t =>
                {
                    seed = seed * 1664525u + 1013904223u;
                    float white = ((seed >> 16) & 0xFFFF) / 32768f - 1f;
                    lp = lp * 0.68f + white * 0.32f;
                    float sample = 0f;
                    if (t < 0.13f)
                    {
                        float env1 = Mathf.Sin(Mathf.Clamp01(t / 0.13f) * Mathf.PI) * Mathf.Exp(-t * 11f);
                        float throat1 = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(210f, 125f, t / 0.13f) * t);
                        sample += (lp * 0.72f + throat1 * 0.42f) * env1 * 0.85f;
                    }
                    float t2 = t - 0.17f;
                    if (t2 >= 0f && t2 < 0.15f)
                    {
                        float env2 = Mathf.Sin(Mathf.Clamp01(t2 / 0.15f) * Mathf.PI) * Mathf.Exp(-t2 * 10f);
                        float throat2 = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(195f, 110f, t2 / 0.15f) * t2);
                        sample += (lp * 0.75f + throat2 * 0.38f) * env2 * 0.90f;
                    }
                    return sample;
                });
            }

            if (sfxHeartbeat == null)
            {
                sfxHeartbeat = CreateExamClip("Exam2Sfx_Heartbeat", 0.30f, t =>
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

        static AudioClip CreateExamClip(string clipName, float durationSec, Func<float, float> sampleFunc)
        {
            const int sampleRate = 22050;
            int count = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSec));
            var samples = new float[count];
            for (int i = 0; i < count; i++)
                samples[i] = Mathf.Clamp(sampleFunc(i / (float)sampleRate), -0.95f, 0.95f);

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

        void CleanupResources()
        {
            StopMinigameMusicSafely();
            if (sfxChalkScratch != null) { Destroy(sfxChalkScratch); sfxChalkScratch = null; }
            if (sfxPaperRustle != null) { Destroy(sfxPaperRustle); sfxPaperRustle = null; }
            if (sfxCough != null) { Destroy(sfxCough); sfxCough = null; }
            if (sfxHeartbeat != null) { Destroy(sfxHeartbeat); sfxHeartbeat = null; }
            if (radialGlowTex != null) { Destroy(radialGlowTex); radialGlowTex = null; }
            if (foldedPaperTex != null) { Destroy(foldedPaperTex); foldedPaperTex = null; }
            if (canvas != null) { Destroy(canvas.gameObject); canvas = null; }
        }

        void Close(bool won)
        {
            running = false;
            caught = false;
            finishedModalOpen = false;
            previewForcePass = false;
            testHoldInput = false;
            wasHoldingLastFrame = false;

            CleanupResources();
            InputContextManager.ResetToExploration();
            var cb = onComplete;
            onComplete = null;
            cb?.Invoke(won);
        }

        void OnDestroy()
        {
            CleanupResources();
        }
    }
}
