using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Minigame 1 Canh Đêm — "Đột nhập lấy trộm đề thi cuối kỳ" (High Risk — High Reward):
    /// - Mở đầu tại Hành lang ngã ba chữ T ngược (⊥) trong Tòa Nhà Điều Hành:
    ///   Di chuyển (WASD / Click) tới cửa gỗ đôi Phòng Đề Thi bên phải bấm [E] để vào Màn 1.
    /// - Màn 1 (Giải đố logic 5 ổ khóa · 25 giây · 2 lần thử):
    ///   Đọc 3 tờ bằng chứng ghim trực tiếp trên bảng (không che tường, có thể click phóng to từng tờ).
    ///   Mở đúng -> vào Màn 2. Sai 2 lần hoặc hết giờ -> quay về Hành lang chữ T ngược, Bác Bảo Vệ đi từ hành lang
    ///   phía trên xuống ngã ba thổi còi bắt quả tang!
    /// - Màn 2 (Stealth · 2 bảo vệ · Bấm [E] trốn/ra 5 vật phẩm · Giữ [E] 1.6s lấy đề · Vòng ngược ra cửa trái):
    ///   Đứng lộ bị đèn pin soi là bị bắt; bấm [E] gần vật cản để trốn hẳn vào trong (bấm [E] lần nữa để ra).
    /// - Thắng: Knowledge -> 300 + Buff vĩnh viễn +20% tốc độ làm bài thi.
    /// - Thua (Bị bắt): Trừ toàn bộ Knowledge về 0 và mất 1/2 số Xu hiện có!
    /// </summary>
    public sealed class FinalExamNightHeistMinigame : MonoBehaviour
    {
        enum HeistPhase
        {
            TJunctionHallway,
            Stage1Locks,
            TJunctionGuardCatch,
            TransitionToStage2,
            Stage2Stealth,
            CaughtOutro,
            Finished
        }

        enum LockMaterial { Brass, Steel, Iron }
        enum LockTrait { Clean, Scratched, RedRibbon, Cobweb }

        struct LockCandidate
        {
            public LockMaterial material;
            public LockTrait trait;
            public Func<Sprite> spriteGetter;
            public string materialVi;
            public string traitVi;
        }

        struct ClueRule
        {
            public string header;
            public string text;
            public Func<int, bool> matches;
        }

        struct CoverObstacle
        {
            public string name;
            public string labelVi;
            public Vector2 normPos;
            public Vector2 blockHalf;
            public Vector2 visualSize;
            public Func<Sprite> spriteGetter;
            public Func<Sprite> hidingSpriteGetter;
            public Image img;
            public RectTransform rt;
        }

        sealed class GuardAgent
        {
            public Vector2[] waypoints;
            public int wpIdx;
            public Vector2 normPos;
            public Vector2 lookDir;
            public float lookAngleDeg;
            public float targetAngleDeg;
            public float moveSpeed;
            public float pauseTimer;
            public float surpriseTurnTimer;
            public float surpriseCooldown;
            public float investigateTimer;
            public float sweepPhase;
            public float sweepSpeed;
            public float sweepAmplitudeDeg;
            public float coneRangeNorm;
            public float coneHalfAngleDeg;
            public bool canSurpriseBackCheck;
            public bool sweepsIntoOffice;
            public float animTimer;

            public RectTransform rootRt;
            public Image bodyImg;
            public Image coneImg;
            public TextMeshProUGUI badgeTxt;
        }

        static readonly LockCandidate[] AllLockArchetypes =
        {
            new LockCandidate { material = LockMaterial.Brass, trait = LockTrait.Clean,     spriteGetter = () => FinalExamAssets.HeistLockBrassClean,     materialVi = "đồng vàng",  traitVi = "trơn sạch" },
            new LockCandidate { material = LockMaterial.Brass, trait = LockTrait.Scratched, spriteGetter = () => FinalExamAssets.HeistLockBrassScratched, materialVi = "đồng vàng",  traitVi = "có vết trầy xước" },
            new LockCandidate { material = LockMaterial.Steel, trait = LockTrait.Clean,     spriteGetter = () => FinalExamAssets.HeistLockSteelClean,     materialVi = "thép xám",   traitVi = "trơn sạch" },
            new LockCandidate { material = LockMaterial.Steel, trait = LockTrait.RedRibbon, spriteGetter = () => FinalExamAssets.HeistLockSteelRibbon,    materialVi = "thép xám",   traitVi = "buộc dây sáp đỏ" },
            new LockCandidate { material = LockMaterial.Iron,  trait = LockTrait.Clean,     spriteGetter = () => FinalExamAssets.HeistLockIronClean,      materialVi = "sắt đen",    traitVi = "trơn tối màu" },
            new LockCandidate { material = LockMaterial.Iron,  trait = LockTrait.Cobweb,    spriteGetter = () => FinalExamAssets.HeistLockIronCobweb,     materialVi = "sắt đen",    traitVi = "bám mạng nhện" },
        };

        // Stage 1 layout anchors on heist_s1_bg.png
        static readonly float[] S1LockDoorX = { 0.254f, 0.377f, 0.500f, 0.623f, 0.746f };
        const float S1LockDoorY = 0.240f;
        static readonly Vector4[] S1NoteRects =
        {
            new Vector4(0.268f, 0.608f, 0.376f, 0.822f),
            new Vector4(0.382f, 0.556f, 0.488f, 0.772f),
            new Vector4(0.496f, 0.616f, 0.602f, 0.826f),
        };

        // Inverted-T Hallway (heist_tjunction_bg.png) door & walkable geometry
        static readonly Vector2 TJuncDoorTarget = new Vector2(0.825f, 0.310f);
        static readonly Vector2 TJuncPlayerStart = new Vector2(0.230f, 0.220f);
        static readonly Vector2 TJuncJunctionCenter = new Vector2(0.500f, 0.255f);

        // Stage 2 corridor walkable bounds & landmarks
        const float FloorMinX = 0.085f;
        const float FloorMaxX = 0.915f;
        const float FloorMinY = 0.145f;
        const float FloorMaxY = 0.535f;
        static readonly Vector2 ExamFolderAnchor = new Vector2(0.875f, 0.590f);
        static readonly Vector2 ExamInteractCenter = new Vector2(0.868f, 0.495f);
        static readonly Vector2 ExitDoorCenter = new Vector2(0.105f, 0.285f);

        const float Stage1TimeLimit = 25f;
        const float Stage2TimeLimit = 420f; // 7 phút cho màn đột nhập & tẩu thoát
        const float EscapeMinRemainingTime = 60f;
        const float ExtractHoldDuration = 1.6f;
        const float ExitHoldDuration = 2.0f;

        Canvas canvas;
        FinalExamModalOverlay modal;
        RectTransform stageRt;
        Image stageBgImg;
        RectTransform topHudRt;
        RectTransform bottomHudRt;

        // Clean separated top HUD (Title + Timer Pill [Clock] + Attempts/Status Pill [Keys / Guard])
        TextMeshProUGUI headerTxt;
        GameObject timerPillGo;
        Image timerIconImg;
        TextMeshProUGUI timerValTxt;

        GameObject attemptsPillGo;
        readonly Image[] attemptKeyImgs = new Image[2];
        TextMeshProUGUI attemptsValTxt;

        GameObject guardStatusPillGo;
        Image guardStatusIconImg;
        TextMeshProUGUI guardStatusValTxt;

        // Bottom HUD (blank during normal play; brief event toast only when needed)
        TextMeshProUGUI eventFeedbackTxt;
        float eventFeedbackTimer;

        // --- Inverted-T Hallway UI refs ---
        GameObject tjuncRoot;
        LayeredPlayerUiVisual tjuncPlayerVis;
        Image tjuncPlayerShadow;
        TextMeshProUGUI tjuncPlayerBubble;
        Image tjuncDoorGlow;
        RectTransform tjuncGuardRt;
        Image tjuncGuardBody;
        Image tjuncGuardCone;
        TextMeshProUGUI tjuncGuardBadge;
        Vector2 tjuncPlayerNorm;
        Vector2? tjuncClickTarget;
        int tjuncFacing;
        bool tjuncFlipX;
        float tjuncWalkTimer;
        Vector2 tjuncGuardNorm;
        float tjuncGuardAnimTimer;
        int tjuncCatchStage; // 0 = march down vertical stem, 1 = turn right to player, 2 = blow whistle caught!
        float tjuncCatchHoldTimer;

        // --- Stage 1 UI refs (NO big brown box!) ---
        GameObject stage1Root;
        readonly LockCandidate[] activeLocks = new LockCandidate[5];
        readonly Button[] lockBtns = new Button[5];
        readonly Image[] lockImgs = new Image[5];
        readonly TextMeshProUGUI[] lockNumTxts = new TextMeshProUGUI[5];
        readonly bool[] lockEliminated = new bool[5];
        readonly TextMeshProUGUI[] noteTxts = new TextMeshProUGUI[3];
        readonly Image[] wallLedImgs = new Image[2];
        GameObject noteZoomOverlay;
        TextMeshProUGUI noteZoomTxt;
        int targetLockIdx;
        int attemptsLeft;
        float stage1TimeLeft;
        string[] clueTexts = new string[3];
        float transitionTimer;

        // --- Stage 2 UI refs ---
        GameObject stage2Root;
        RectTransform worldLayerRt;
        LayeredPlayerUiVisual playerVis;
        Image playerShadowImg;
        TextMeshProUGUI stealthStateBubble;
        Image detectMeterBg;
        Image detectMeterFill;
        Image extractBarBg;
        Image extractBarFill;
        Image examFolderImg;
        Image examFolderGlow;
        Image carriedExamIcon;
        GameObject exitDoorHintRoot;
        RectTransform exitDoorArrowRt;
        Image redAlertFlash;

        CoverObstacle[] covers;
        readonly List<GuardAgent> guards = new List<GuardAgent>();
        readonly List<(float sortY, RectTransform rt)> depthSortBuffer = new List<(float, RectTransform)>();

        Vector2 playerNorm;
        Vector2? clickTarget;
        int playerFacing;
        bool playerFlipX;
        float playerWalkTimer;
        float detectionMeter;
        float extractProgress;
        float exitProgress;
        bool hasExamPaper;
        float stage2TimeLeft;
        int hidingCoverIdx = -1;
        int nearestCoverIdx = -1;
        bool spottedLastFrame;
        float caughtOutroTimer;
        string caughtReason;

        bool IsHidingInCover => hidingCoverIdx >= 0 && covers != null && hidingCoverIdx < covers.Length;

        bool useScriptedInput;
        Vector2 scriptedMoveDir;
        bool scriptedCrouch;
        bool scriptedHoldExtract;
        bool demoSafeGuard;

        HeistPhase phase;
        bool running;
        Action<bool> onComplete;

        public bool IsRunning => running;

        public void Launch(Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            phase = HeistPhase.TJunctionHallway;
            attemptsLeft = 2;
            stage1TimeLeft = Stage1TimeLimit;
            stage2TimeLeft = Stage2TimeLimit;
            detectionMeter = 0f;
            extractProgress = 0f;
            exitProgress = 0f;
            hasExamPaper = false;
            useScriptedInput = false;
            scriptedMoveDir = Vector2.zero;
            scriptedCrouch = false;
            scriptedHoldExtract = false;
            demoSafeGuard = false;
            transitionTimer = 0f;
            caughtOutroTimer = 0f;
            caughtReason = "";
            eventFeedbackTimer = 0f;

            InputContextManager.SetContext(InputContext.MinigameUI);
            DayCycleManager.Instance?.BeginNightRestrictedActivity("Đột nhập lấy đề thi cuối kỳ");
            GenerateHardDeductionPuzzle();
            BuildUi();
            ShowTJunctionHallway();

            modal.ShowIntro(
                "CANH ĐÊM · ĐỘT NHẬP TÒA NHÀ ĐIỀU HÀNH",
                "• <b>Ngã Ba &amp; Màn 1 (25s · 2 lần thử):</b> Di chuyển (<b>WASD</b> / Click) tới cửa gỗ đôi bên phải bấm <b>[E]</b> để giải đố 5 ổ khóa (ghép cả 3 tờ bằng chứng). Sai 2 lần hoặc hết giờ, bảo vệ sẽ đi từ trên xuống bắt!\n" +
                "• <b>Màn 2 · Vượt Bảo Vệ (7 phút):</b> Né đèn pin 2 bảo vệ, bấm <b>[E]</b> gần vật cản để <b>trốn vào / chui ra</b>. Tới bàn giáo vụ bên phải giữ <b>[E] 1.6s</b> để rút đề thi, sau đó quay về cửa gỗ bên trái <b>giữ [E] 2 giây</b> để mở cửa tẩu thoát!\n" +
                "• <color=#3CC46E><b>THẮNG:</b></color> Kiến thức → <b>300/300</b> + Buff <b>+20% tốc độ thi</b>  |  <color=#FF776B><b>BỊ BẮT:</b></color> Mất toàn bộ Kiến thức &amp; 1/2 Xu!",
                null);
        }

        public void LaunchStage2OnlyInteractive(Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            attemptsLeft = 2;
            stage1TimeLeft = Stage1TimeLimit;
            stage2TimeLeft = Stage2TimeLimit;
            detectionMeter = 0f;
            extractProgress = 0f;
            exitProgress = 0f;
            hasExamPaper = false;
            useScriptedInput = false;
            scriptedMoveDir = Vector2.zero;
            scriptedCrouch = false;
            scriptedHoldExtract = false;
            demoSafeGuard = false;
            transitionTimer = 0f;
            caughtOutroTimer = 0f;
            caughtReason = "";
            eventFeedbackTimer = 0f;

            InputContextManager.SetContext(InputContext.MinigameUI);
            DayCycleManager.Instance?.BeginNightRestrictedActivity("Đột nhập lấy đề thi cuối kỳ");
            GenerateHardDeductionPuzzle();
            BuildUi();
            EnterStage2();

            modal.ShowIntro(
                "MÀN 2 · VƯỢT BẢO VỆ LẤY ĐỀ THI",
                "• <b>Di chuyển:</b> Dùng <b>WASD / phím mũi tên</b> hoặc Click sàn. Né luồng đèn pin của 2 bác bảo vệ.\n" +
                "• <b>Ẩn nấp:</b> Đứng gần vật cản (chậu cây, tủ hồ sơ, bàn trực, trụ cột, xe tạp vụ) bấm <b>[E]</b> để trốn hẳn vào trong, bấm <b>[E]</b> lần nữa để chui ra.\n" +
                "• <b>Lấy đề &amp; Tẩu thoát (7 phút):</b> Tới bàn giáo vụ bên phải giữ <b>[E] 1.6s</b> để lấy tập đề, rồi quay lại cửa gỗ bên trái <b>giữ [E] 2 giây</b> để thoát ra ngoài!",
                null);
        }

        // --- Test / Demo Recorder Helpers ---
        public int TargetLockIndexForTest => targetLockIdx;
        public bool HasExamPaperForTest => hasExamPaper;
        public bool IsHidingInCoverForTest => IsHidingInCover;
        public int NearestCoverIndexForTest => nearestCoverIdx;
        public Vector2 PlayerNormForTest => playerNorm;
        public bool IsTJunctionForTest => phase == HeistPhase.TJunctionHallway;
        public bool IsStage1ForTest => phase == HeistPhase.Stage1Locks;
        public bool IsStage2ForTest => phase == HeistPhase.Stage2Stealth;
        public bool IsFinishedForTest => phase == HeistPhase.Finished;
        public bool IsModalVisibleForTest => modal != null && modal.IsVisible;
        public void ClickLockForTest(int idx) => TryPickLock(idx);
        public void ToggleHideForTest() => TryToggleHideInCover();
        public void DismissIntroForTest() => modal?.Hide();
        public void SetDemoInvincibleGuardFallback(bool enable) => demoSafeGuard = enable;

        public void SetScriptedInputForTest(bool active, Vector2 moveDir, bool crouch, bool holdExtract)
        {
            useScriptedInput = active;
            scriptedMoveDir = moveDir;
            scriptedCrouch = crouch;
            scriptedHoldExtract = holdExtract;
        }

        public void SnapTJunctionForTest(Vector2 pNorm)
        {
            modal?.Hide();
            ShowTJunctionHallway();
            tjuncPlayerNorm = pNorm;
            UpdateTJunctionPlayerVisual(0f, Vector2.zero);
        }

        public void SnapStage1ForTest(int wrongAttemptIdx = -1)
        {
            modal?.Hide();
            ShowStage1();
            if (wrongAttemptIdx >= 0 && wrongAttemptIdx < 5 && wrongAttemptIdx != targetLockIdx)
                TryPickLock(wrongAttemptIdx);
        }

        public void SnapTJunctionGuardCatchForTest(float guardY = 0.56f, bool atPointingMoment = false)
        {
            modal?.Hide();
            StartTJunctionGuardCatch("Thử sai 2 lần! Bảo vệ nghe tiếng động đi từ hành lang phía trên xuống bắt quả tang!");
            if (atPointingMoment)
            {
                tjuncGuardNorm = new Vector2(tjuncPlayerNorm.x - 0.105f, TJuncJunctionCenter.y);
                tjuncCatchStage = 2;
                tjuncGuardBody.sprite = FinalExamAssets.HeistGuardCaught ?? FinalExamAssets.HeistGuardDown(0);
                // guard_caught.png natively points LEFT; flip X = -1f so guard points RIGHT straight at the player!
                tjuncGuardBody.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                tjuncGuardCone.rectTransform.localEulerAngles = new Vector3(0f, 0f, 0f);
                tjuncGuardBadge.text = "BẮT!";
            }
            else
            {
                tjuncGuardNorm = new Vector2(0.50f, guardY);
            }
            UpdateTJunctionGuardVisual();
            tjuncCatchHoldTimer = 99f;
        }

        public void SnapStage2ForTest(Vector2 pNorm, bool forceCaught = false)
        {
            modal?.Hide();
            EnterStage2();
            playerNorm = pNorm;
            clickTarget = null;
            UpdatePlayerVisual(0f, Vector2.zero);
            UpdateGuards(0.05f, false, evaluateDetection: false);
            if (forceCaught)
            {
                TriggerStage2Caught("Bị bác bảo vệ rọi đèn pin bắt quả tang tại hành lang Tòa Nhà Điều Hành!");
                caughtOutroTimer = 99f;
            }
            SortStage2Depth();
        }

        public void ShowResultModalForTest(bool won)
        {
            modal?.Hide();
            if (won) OpenVictoryModal();
            else OpenCaughtModal("Bị bác bảo vệ bắt quả tang tại Tòa Nhà Điều Hành!");
        }

        public bool IsPointExposedToAnyGuardForDemo(Vector2 pt, float extraMargin = 0.045f)
        {
            for (int i = 0; i < guards.Count; i++)
            {
                var g = guards[i];
                Vector2 toPt = pt - g.normPos;
                Vector2 aspect = new Vector2(toPt.x, toPt.y * 0.5625f);
                float dist = aspect.magnitude;
                if (dist > g.coneRangeNorm + extraMargin) continue;
                if (dist < 0.075f) return true;
                float ang = Vector2.Angle(g.lookDir, toPt.normalized);
                if (ang <= g.coneHalfAngleDeg + 14f) return true;
            }
            return false;
        }

        // =========================================================================
        // HARD EINSTEIN-STYLE INTERSECTION PUZZLE GENERATOR
        // =========================================================================
        void GenerateHardDeductionPuzzle()
        {
            for (int attempt = 0; attempt < 220; attempt++)
            {
                for (int i = 0; i < 5; i++)
                {
                    activeLocks[i] = AllLockArchetypes[UnityEngine.Random.Range(0, AllLockArchetypes.Length)];
                    lockEliminated[i] = false;
                }

                int brassCnt = 0, steelCnt = 0, ironCnt = 0;
                for (int i = 0; i < 5; i++)
                {
                    if (activeLocks[i].material == LockMaterial.Brass) brassCnt++;
                    else if (activeLocks[i].material == LockMaterial.Steel) steelCnt++;
                    else ironCnt++;
                }
                if (brassCnt == 5 || steelCnt == 5 || ironCnt == 5) continue;
                if (Mathf.Max(brassCnt, Mathf.Max(steelCnt, ironCnt)) < 2) continue;

                int tIdx = UnityEngine.Random.Range(0, 5);
                var candidates = BuildCandidateRulesForTarget(tIdx);
                if (candidates.Count < 3) continue;

                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
                }

                for (int a = 0; a < candidates.Count; a++)
                {
                    int ma = CountMask(candidates[a].matches);
                    if (BitCount(ma) < 2 || BitCount(ma) > 4) continue;

                    for (int b = a + 1; b < candidates.Count; b++)
                    {
                        if (candidates[a].header == candidates[b].header) continue;
                        int mb = CountMask(candidates[b].matches);
                        int mab = ma & mb;
                        if (BitCount(mb) < 2 || BitCount(mab) < 2) continue;

                        for (int c = b + 1; c < candidates.Count; c++)
                        {
                            if (candidates[c].header == candidates[a].header || candidates[c].header == candidates[b].header) continue;
                            int mc = CountMask(candidates[c].matches);
                            int mac = ma & mc;
                            int mbc = mb & mc;
                            int mabc = mab & mc;

                            if (BitCount(mc) < 2) continue;
                            if (BitCount(mac) < 2 || BitCount(mbc) < 2) continue;
                            if (mabc == (1 << tIdx))
                            {
                                targetLockIdx = tIdx;
                                clueTexts[0] = $"<b>{candidates[a].header}</b>\n{candidates[a].text}";
                                clueTexts[1] = $"<b>{candidates[b].header}</b>\n{candidates[b].text}";
                                clueTexts[2] = $"<b>{candidates[c].header}</b>\n{candidates[c].text}";
                                return;
                            }
                        }
                    }
                }
            }

            activeLocks[0] = AllLockArchetypes[0];
            activeLocks[1] = AllLockArchetypes[3];
            activeLocks[2] = AllLockArchetypes[1];
            activeLocks[3] = AllLockArchetypes[0];
            activeLocks[4] = AllLockArchetypes[5];
            for (int i = 0; i < 5; i++) lockEliminated[i] = false;
            targetLockIdx = 2;
            clueTexts[0] = "<b>SỔ TRỰC BẢO VỆ</b>\nNgăn cất đề dùng ổ <b>đồng vàng</b>.";
            clueTexts[1] = "<b>PHIẾU PHÒNG IN</b>\nHộp đề xếp ở ngăn <b>số LẺ</b> (#1, #3, #5).";
            clueTexts[2] = "<b>NOTE PHỤ TRÁCH</b>\nNgăn đúng nằm <b>bên PHẢI</b> ổ dây sáp đỏ.";
        }

        List<ClueRule> BuildCandidateRulesForTarget(int tIdx)
        {
            var list = new List<ClueRule>();
            var t = activeLocks[tIdx];

            if (t.material != LockMaterial.Iron)
                list.Add(new ClueRule { header = "SỔ TRỰC", text = "Ổ <b>sắt đen</b> chỉ đựng giấy nháp cũ.", matches = i => activeLocks[i].material != LockMaterial.Iron });
            if (t.material != LockMaterial.Steel)
                list.Add(new ClueRule { header = "SỔ TRỰC", text = "Ổ <b>thép xám</b> là tủ dụng cụ, không cất đề.", matches = i => activeLocks[i].material != LockMaterial.Steel });
            if (t.material != LockMaterial.Brass)
                list.Add(new ClueRule { header = "SỔ TRỰC", text = "Ổ <b>đồng vàng</b> bị hư chốt, không dùng.", matches = i => activeLocks[i].material != LockMaterial.Brass });

            list.Add(new ClueRule
            {
                header = "SỔ TRỰC",
                text = $"Ổ khóa đúng làm bằng <b>{t.materialVi}</b>.",
                matches = i => activeLocks[i].material == t.material
            });

            if (t.trait != LockTrait.Cobweb)
                list.Add(new ClueRule { header = "SỔ TRỰC", text = "Ổ <b>bám mạng nhện</b> là ngăn bỏ hoang.", matches = i => activeLocks[i].trait != LockTrait.Cobweb });

            bool targetIsClean = (t.trait == LockTrait.Clean);
            if (targetIsClean)
                list.Add(new ClueRule { header = "PHIẾU IN", text = "Ổ đúng <b>trơn sạch</b> (không trầy, không dây đỏ, không bụi).", matches = i => activeLocks[i].trait == LockTrait.Clean });
            else
                list.Add(new ClueRule { header = "PHIẾU IN", text = "Ổ đúng có <b>dấu vết riêng</b> (KHÔNG phải ổ trơn).", matches = i => activeLocks[i].trait != LockTrait.Clean });

            bool isOdd = ((tIdx + 1) % 2 == 1);
            list.Add(new ClueRule
            {
                header = "PHIẾU IN",
                text = isOdd ? "Đề cất ở ngăn <b>số LẺ</b> (#1, #3, #5)." : "Đề cất ở ngăn <b>số CHẴN</b> (#2, #4).",
                matches = i => ((i + 1) % 2 == 1) == isOdd
            });

            if (tIdx >= 1 && tIdx <= 3)
                list.Add(new ClueRule { header = "PHIẾU IN", text = "Ngăn đúng <b>KHÔNG ở hai đầu</b> (#1 và #5).", matches = i => i >= 1 && i <= 3 });

            if (tIdx >= 2)
                list.Add(new ClueRule { header = "NOTE THẦY", text = "Nằm ở <b>nửa PHẢI</b> tủ (ngăn #3 → #5).", matches = i => i >= 2 });
            if (tIdx <= 2)
                list.Add(new ClueRule { header = "NOTE THẦY", text = "Nằm ở <b>nửa TRÁI</b> tủ (ngăn #1 → #3).", matches = i => i <= 2 });

            for (int refIdx = 0; refIdx < 5; refIdx++)
            {
                if (refIdx == tIdx) continue;
                var r = activeLocks[refIdx];
                int sameCount = 0;
                for (int k = 0; k < 5; k++)
                    if (activeLocks[k].material == r.material && activeLocks[k].trait == r.trait) sameCount++;
                if (sameCount != 1) continue;

                int rPos = refIdx;
                string refDesc = $"ổ {r.materialVi} ({r.traitVi})";
                if (tIdx > rPos)
                    list.Add(new ClueRule { header = "NOTE THẦY", text = $"Nằm <b>bên PHẢI</b> {refDesc}.", matches = i => i > rPos });
                else
                    list.Add(new ClueRule { header = "NOTE THẦY", text = $"Nằm <b>bên TRÁI</b> {refDesc}.", matches = i => i < rPos });

                bool isAdj = Mathf.Abs(tIdx - rPos) == 1;
                if (isAdj)
                    list.Add(new ClueRule { header = "NOTE THẦY", text = $"Nằm <b>kề sát cạnh</b> {refDesc}.", matches = i => Mathf.Abs(i - rPos) == 1 });
                else
                    list.Add(new ClueRule { header = "NOTE THẦY", text = $"<b>KHÔNG kề cạnh</b> {refDesc}.", matches = i => i != rPos && Mathf.Abs(i - rPos) > 1 });
            }

            bool adjIron = (tIdx > 0 && activeLocks[tIdx - 1].material == LockMaterial.Iron) || (tIdx < 4 && activeLocks[tIdx + 1].material == LockMaterial.Iron);
            if (!adjIron)
            {
                list.Add(new ClueRule
                {
                    header = "NOTE THẦY",
                    text = "<b>KHÔNG kề cạnh</b> bất kỳ ổ sắt đen nào.",
                    matches = i => !((i > 0 && activeLocks[i - 1].material == LockMaterial.Iron) || (i < 4 && activeLocks[i + 1].material == LockMaterial.Iron))
                });
            }

            return list;
        }

        static int CountMask(Func<int, bool> pred)
        {
            int mask = 0;
            for (int i = 0; i < 5; i++)
                if (pred(i)) mask |= (1 << i);
            return mask;
        }

        static int BitCount(int mask)
        {
            int c = 0;
            while (mask != 0) { c += mask & 1; mask >>= 1; }
            return c;
        }

        // =========================================================================
        // UI CONSTRUCTION (Clean Canteen/Gym HUD — NO clutter!)
        // =========================================================================
        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamNightHeistCanvas", 31950);

            stageRt = FinalExamAssets.BuildFullBleedExamFrame(
                canvas.transform,
                FinalExamAssets.HeistTJunctionBg,
                out stageBgImg,
                out topHudRt,
                out bottomHudRt);

            // Clean concise title (NO "(CẦN CẢ 3 BẰNG CHỨNG)" suffix!)
            headerTxt = FinalExamAssets.CreateText("Header", topHudRt,
                "TÒA NHÀ ĐIỀU HÀNH · HÀNH LANG NGÃ BA",
                18f, new Color(1f, 0.94f, 0.74f), TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(headerTxt.rectTransform, 0.02f, 0.14f, 0.56f, 0.88f);

            // --- SEPARATED HUD PILL 1: TIMER WITH SYNCHRONIZED CLOCK ICON ---
            var tPillImg = FinalExamAssets.CreatePixelSlicedImage("TimerPill", topHudRt, FinalExamAssets.PxPillNavy, Color.white, 0.45f);
            timerPillGo = tPillImg.gameObject;
            SetAnchors(tPillImg.rectTransform, 0.845f, 0.14f, 0.985f, 0.86f);

            timerIconImg = FinalExamAssets.CreateImage("ClockIcon", tPillImg.rectTransform, FinalExamAssets.HeistHudClock, Color.white);
            SetAnchors(timerIconImg.rectTransform, 0.07f, 0.12f, 0.36f, 0.88f);
            timerIconImg.raycastTarget = false;

            timerValTxt = FinalExamAssets.CreateText("TimerVal", tPillImg.rectTransform,
                "25s", 17f, new Color(1f, 0.92f, 0.56f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(timerValTxt.rectTransform, 0.36f, 0.06f, 0.94f, 0.94f);

            // --- SEPARATED HUD PILL 2A (Stage 1): ATTEMPTS WITH 2 KEY ICONS ---
            var aPillImg = FinalExamAssets.CreatePixelSlicedImage("AttemptsPill", topHudRt, FinalExamAssets.PxPillNavy, Color.white, 0.45f);
            attemptsPillGo = aPillImg.gameObject;
            SetAnchors(aPillImg.rectTransform, 0.655f, 0.14f, 0.832f, 0.86f);

            attemptKeyImgs[0] = FinalExamAssets.CreateImage("KeyIcon_0", aPillImg.rectTransform, FinalExamAssets.HeistHudKeyOn, Color.white);
            SetAnchors(attemptKeyImgs[0].rectTransform, 0.07f, 0.10f, 0.34f, 0.90f);
            attemptKeyImgs[0].raycastTarget = false;

            attemptKeyImgs[1] = FinalExamAssets.CreateImage("KeyIcon_1", aPillImg.rectTransform, FinalExamAssets.HeistHudKeyOn, Color.white);
            SetAnchors(attemptKeyImgs[1].rectTransform, 0.34f, 0.10f, 0.61f, 0.90f);
            attemptKeyImgs[1].raycastTarget = false;

            attemptsValTxt = FinalExamAssets.CreateText("AttemptsVal", aPillImg.rectTransform,
                "2/2", 16.5f, new Color(1f, 0.90f, 0.52f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(attemptsValTxt.rectTransform, 0.62f, 0.06f, 0.94f, 0.94f);

            // --- SEPARATED HUD PILL 2B (Hallway & Stage 2): GUARD STATUS WITH CAP/FLASHLIGHT ICON ---
            var gPillImg = FinalExamAssets.CreatePixelSlicedImage("GuardStatusPill", topHudRt, FinalExamAssets.PxPillNavy, Color.white, 0.45f);
            guardStatusPillGo = gPillImg.gameObject;
            SetAnchors(gPillImg.rectTransform, 0.605f, 0.14f, 0.832f, 0.86f);

            guardStatusIconImg = FinalExamAssets.CreateImage("GuardIcon", gPillImg.rectTransform, FinalExamAssets.HeistHudGuard, Color.white);
            SetAnchors(guardStatusIconImg.rectTransform, 0.05f, 0.10f, 0.27f, 0.90f);
            guardStatusIconImg.raycastTarget = false;

            guardStatusValTxt = FinalExamAssets.CreateText("GuardStatusVal", gPillImg.rectTransform,
                "AN TOÀN", 15.5f, new Color(0.42f, 0.96f, 0.58f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(guardStatusValTxt.rectTransform, 0.27f, 0.06f, 0.95f, 0.94f);

            // Bottom HUD: NO tutorial text clutter! Blank by default; shows brief live event feedback only
            eventFeedbackTxt = FinalExamAssets.CreateText("EventFeedback", bottomHudRt,
                "", 15.5f, new Color(1f, 0.92f, 0.62f), TextAlignmentOptions.Left, FontStyles.Bold);
            SetAnchors(eventFeedbackTxt.rectTransform, 0.02f, 0.12f, 0.84f, 0.88f);

            var quitBtn = FinalExamAssets.CreateCozyButton("BtnQuitHeist", bottomHudRt, "RÚT LUI",
                FinalExamAssets.PxBtnGold ?? FinalExamAssets.UiBtnGold, Color.white, new Color(0.22f, 0.12f, 0.03f),
                () => Close(false, applyPenalty: false), 15f);
            SetAnchors(quitBtn.GetComponent<RectTransform>(), 0.855f, 0.16f, 0.985f, 0.84f);

            BuildTJunctionUi();
            BuildStage1Ui();
            BuildStage2Ui();

            redAlertFlash = FinalExamAssets.CreateImage("RedAlertFlash", stageRt, null, new Color(0.88f, 0.16f, 0.14f, 0f));
            FinalExamAssets.Stretch(redAlertFlash.rectTransform);
            redAlertFlash.raycastTarget = false;

            modal = FinalExamModalOverlay.Create(canvas.transform);
        }

        // =========================================================================
        // INVERTED-T (⊥) HALLWAY HUB + GUARD-MARCH-DOWN-FROM-TOP CATCH SCENE
        // =========================================================================
        void BuildTJunctionUi()
        {
            tjuncRoot = new GameObject("TJunction_Hallway");
            tjuncRoot.transform.SetParent(stageRt, false);
            FinalExamAssets.Stretch(tjuncRoot.AddComponent<RectTransform>());

            // Clickable floor to walk toward Exam Room door
            var floorGo = new GameObject("TJuncFloorClick");
            floorGo.transform.SetParent(tjuncRoot.transform, false);
            var fImg = floorGo.AddComponent<Image>();
            fImg.color = new Color(0f, 0f, 0f, 0f);
            FinalExamAssets.Stretch(fImg.rectTransform);
            var fBtn = floorGo.AddComponent<Button>();
            fBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            fBtn.onClick.AddListener(HandleTJunctionFloorClick);

            // Subtle warm radial glow in front of the right-wing Honey-Wood Double Door
            tjuncDoorGlow = FinalExamAssets.CreateImage("TJuncDoorGlow", tjuncRoot.transform, FinalExamAssets.HeistRadialGlowSprite, new Color(1f, 0.86f, 0.40f, 0.42f));
            SetAnchors(tjuncDoorGlow.rectTransform, TJuncDoorTarget.x - 0.065f, TJuncDoorTarget.y - 0.055f, TJuncDoorTarget.x + 0.065f, TJuncDoorTarget.y + 0.085f);
            tjuncDoorGlow.raycastTarget = false;

            // Player inside T-Junction Hallway (square 144x144 matching 160x160 character sprites so shoes sit flush on shadow!)
            var pRootGo = new GameObject("TJuncPlayerRoot");
            pRootGo.transform.SetParent(tjuncRoot.transform, false);
            var pRootRt = pRootGo.AddComponent<RectTransform>();
            pRootRt.pivot = new Vector2(0.5f, 0.08f);
            pRootRt.sizeDelta = new Vector2(144f, 154f);

            tjuncPlayerShadow = FinalExamAssets.CreateImage("TJuncPlayerShadow", pRootRt, FinalExamAssets.HeistOvalShadowSprite, Color.white);
            tjuncPlayerShadow.rectTransform.anchorMin = tjuncPlayerShadow.rectTransform.anchorMax = new Vector2(0.5f, 0.08f);
            tjuncPlayerShadow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            tjuncPlayerShadow.rectTransform.sizeDelta = new Vector2(52f, 16f);
            tjuncPlayerShadow.raycastTarget = false;

            tjuncPlayerVis = LayeredPlayerUiVisual.Create(pRootRt, "TJuncPlayerAvatar", new Vector2(144f, 144f));
            tjuncPlayerVis.Rect.anchorMin = tjuncPlayerVis.Rect.anchorMax = new Vector2(0.5f, 0.08f);
            tjuncPlayerVis.Rect.pivot = new Vector2(0.5f, 6f / 160f);
            tjuncPlayerVis.Rect.anchoredPosition = Vector2.zero;

            tjuncPlayerBubble = FinalExamAssets.CreateText("TJuncBubble", pRootRt,
                "", 14f, new Color(1f, 0.92f, 0.46f), TextAlignmentOptions.Center, FontStyles.Bold);
            tjuncPlayerBubble.rectTransform.anchorMin = tjuncPlayerBubble.rectTransform.anchorMax = new Vector2(0.5f, 0.98f);
            tjuncPlayerBubble.rectTransform.pivot = new Vector2(0.5f, 0f);
            tjuncPlayerBubble.rectTransform.sizeDelta = new Vector2(240f, 28f);
            tjuncPlayerBubble.rectTransform.anchoredPosition = Vector2.zero;

            // Guard who marches straight DOWN from the upper vertical corridor if player fails Stage 1!
            var gGo = new GameObject("TJuncCatchGuard");
            gGo.transform.SetParent(tjuncRoot.transform, false);
            tjuncGuardRt = gGo.AddComponent<RectTransform>();
            tjuncGuardRt.anchorMin = tjuncGuardRt.anchorMax = new Vector2(0.50f, 0.96f);
            tjuncGuardRt.pivot = new Vector2(0.5f, 0.10f);
            tjuncGuardRt.sizeDelta = new Vector2(134f, 152f);
            tjuncGuardRt.anchoredPosition = Vector2.zero;

            var coneGo = new GameObject("TJuncGuardCone");
            coneGo.transform.SetParent(tjuncGuardRt, false);
            tjuncGuardCone = coneGo.AddComponent<Image>();
            tjuncGuardCone.sprite = FinalExamAssets.HeistFlashlightConeSprite;
            tjuncGuardCone.raycastTarget = false;
            tjuncGuardCone.color = new Color(1f, 0.38f, 0.30f, 0.80f);
            var crt = tjuncGuardCone.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.28f);
            crt.pivot = new Vector2(0f, 0.5f);
            crt.sizeDelta = new Vector2(340f, 300f);
            crt.localEulerAngles = new Vector3(0f, 0f, -90f); // pointing straight DOWN!

            var gSh = FinalExamAssets.CreateImage("TJuncGuardShadow", tjuncGuardRt, FinalExamAssets.HeistOvalShadowSprite, Color.white);
            gSh.rectTransform.anchorMin = gSh.rectTransform.anchorMax = new Vector2(0.5f, 0.08f);
            gSh.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            gSh.rectTransform.sizeDelta = new Vector2(60f, 20f);
            gSh.raycastTarget = false;

            tjuncGuardBody = FinalExamAssets.CreateImage("TJuncGuardBody", tjuncGuardRt, FinalExamAssets.HeistGuardDown(0), Color.white);
            tjuncGuardBody.rectTransform.anchorMin = tjuncGuardBody.rectTransform.anchorMax = new Vector2(0.5f, 0.06f);
            tjuncGuardBody.rectTransform.pivot = new Vector2(0.5f, 0.05f);
            tjuncGuardBody.rectTransform.sizeDelta = new Vector2(134f, 134f);
            tjuncGuardBody.raycastTarget = false;

            tjuncGuardBadge = FinalExamAssets.CreateText("TJuncGuardBadge", tjuncGuardRt,
                "!", 24f, new Color(1f, 0.34f, 0.28f), TextAlignmentOptions.Center, FontStyles.Bold);
            tjuncGuardBadge.rectTransform.anchorMin = tjuncGuardBadge.rectTransform.anchorMax = new Vector2(0.5f, 0.94f);
            tjuncGuardBadge.rectTransform.pivot = new Vector2(0.5f, 0f);
            tjuncGuardBadge.rectTransform.sizeDelta = new Vector2(100f, 34f);

            tjuncGuardRt.gameObject.SetActive(false);
        }

        void ShowTJunctionHallway()
        {
            phase = HeistPhase.TJunctionHallway;
            if (stageBgImg != null && FinalExamAssets.HeistTJunctionBg != null)
                stageBgImg.sprite = FinalExamAssets.HeistTJunctionBg;

            tjuncRoot.SetActive(true);
            stage1Root.SetActive(false);
            stage2Root.SetActive(false);
            tjuncGuardRt.gameObject.SetActive(false);

            tjuncPlayerNorm = TJuncPlayerStart;
            tjuncClickTarget = null;
            tjuncFacing = 2;
            tjuncFlipX = false;
            tjuncWalkTimer = 0f;

            headerTxt.text = "TÒA NHÀ ĐIỀU HÀNH · HÀNH LANG NGÃ BA";
            timerPillGo.SetActive(false);
            attemptsPillGo.SetActive(false);
            guardStatusPillGo.SetActive(true);
            guardStatusValTxt.text = "AN TOÀN";
            guardStatusValTxt.color = new Color(0.42f, 0.96f, 0.58f);
            ClearEventFeedback();

            UpdateTJunctionPlayerVisual(0f, Vector2.zero);
        }

        void HandleTJunctionFloorClick()
        {
            if (phase != HeistPhase.TJunctionHallway || (modal != null && modal.IsVisible)) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRt, Input.mousePosition, null, out var lp))
            {
                var r = stageRt.rect;
                float nx = Mathf.InverseLerp(r.xMin, r.xMax, lp.x);
                float ny = Mathf.InverseLerp(r.yMin, r.yMax, lp.y);
                // If clicking directly on the right-wing Exam Room wooden door when already close, open Stage 1!
                if (nx > 0.75f && ny > 0.28f && Vector2.Distance(tjuncPlayerNorm, TJuncDoorTarget) < 0.14f)
                {
                    ShowStage1();
                    return;
                }
                tjuncClickTarget = ClampToTJunctionWalkable(new Vector2(nx, ny));
            }
        }

        /// <summary>Clamps player movement strictly inside the Inverted-T (⊥) corridor tiles.</summary>
        static Vector2 ClampToTJunctionWalkable(Vector2 p)
        {
            // Horizontal lower crossbar: x in [0.06..0.94], y in [0.12..0.32]
            // Upper vertical stem: x in [0.41..0.59], y in [0.32..0.68]
            float x = Mathf.Clamp(p.x, 0.06f, 0.94f);
            float y = Mathf.Clamp(p.y, 0.12f, 0.68f);
            if (y > 0.32f && (x < 0.41f || x > 0.59f))
            {
                // Keep inside horizontal bar or stem depending on closest edge
                float distToBar = y - 0.32f;
                float distToStem = x < 0.41f ? (0.41f - x) : (x - 0.59f);
                if (distToBar <= distToStem) y = 0.32f;
                else x = Mathf.Clamp(x, 0.41f, 0.59f);
            }
            return new Vector2(x, y);
        }

        void UpdateTJunctionHallway(float dt)
        {
            if (tjuncDoorGlow != null)
            {
                float pulse = 0.28f + 0.20f * Mathf.Sin(Time.unscaledTime * 4.8f);
                tjuncDoorGlow.color = new Color(1f, 0.86f, 0.40f, pulse);
            }

            Vector2 moveDir;
            if (useScriptedInput)
            {
                moveDir = scriptedMoveDir.sqrMagnitude > 0.01f ? scriptedMoveDir.normalized : Vector2.zero;
                tjuncClickTarget = null;
            }
            else
            {
                float ix = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float iy = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                         - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                moveDir = new Vector2(ix, iy);
                if (moveDir.sqrMagnitude > 0.01f)
                {
                    tjuncClickTarget = null;
                    moveDir.Normalize();
                }
                else if (tjuncClickTarget.HasValue)
                {
                    Vector2 diff = tjuncClickTarget.Value - tjuncPlayerNorm;
                    if (diff.magnitude < 0.015f) tjuncClickTarget = null;
                    else moveDir = diff.normalized;
                }
            }

            if (moveDir.sqrMagnitude > 0.01f)
            {
                Vector2 raw = new Vector2(tjuncPlayerNorm.x + moveDir.x * 0.24f * dt, tjuncPlayerNorm.y + moveDir.y * 0.28f * dt);
                tjuncPlayerNorm = ClampToTJunctionWalkable(raw);
            }

            UpdateTJunctionPlayerVisual(dt, moveDir);

            float distDoor = Vector2.Distance(tjuncPlayerNorm, TJuncDoorTarget);
            tjuncPlayerBubble.text = "";
            if (distDoor < 0.135f && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)))
            {
                ShowStage1();
            }
        }

        void UpdateTJunctionPlayerVisual(float dt, Vector2 moveDir)
        {
            if (tjuncPlayerVis == null) return;
            if (tjuncPlayerVis.Rect.parent is RectTransform prt)
            {
                prt.anchorMin = prt.anchorMax = tjuncPlayerNorm;
                prt.anchoredPosition = Vector2.zero;
            }
            bool moving = moveDir.sqrMagnitude > 0.01f;
            if (moving)
            {
                if (Mathf.Abs(moveDir.x) >= Mathf.Abs(moveDir.y))
                {
                    tjuncFacing = 2;
                    tjuncFlipX = moveDir.x < 0f;
                }
                else
                {
                    tjuncFacing = moveDir.y > 0f ? 1 : 0;
                    tjuncFlipX = false;
                }
                tjuncWalkTimer += dt * 7.2f;
            }
            else
            {
                tjuncWalkTimer = 0f;
            }
            int frame = moving ? (Mathf.FloorToInt(tjuncWalkTimer) % 4) : 0;
            tjuncPlayerVis.SetPose(tjuncFacing, tjuncFlipX, frame);
            // Grounded step contact: subtle 2px heel lift on stride frames (1 & 3), firmly planted on floor!
            float bobY = moving && (frame == 1 || frame == 3) ? 2.0f : 0f;
            tjuncPlayerVis.Rect.anchoredPosition = new Vector2(0f, bobY);
            if (tjuncPlayerShadow != null)
            {
                float sx = moving && (frame == 1 || frame == 3) ? 0.90f : 1.0f;
                tjuncPlayerShadow.rectTransform.localScale = new Vector3(sx, 1f, 1f);
            }
        }

        /// <summary>
        /// When player fails Stage 1 (wrong 2 times OR 25s timeout), exits lock close-up back to the Inverted-T Hallway
        /// and plays a dramatic cutscene of the Security Guard marching DOWN from the upper vertical corridor to catch them!
        /// </summary>
        void StartTJunctionGuardCatch(string reason)
        {
            caughtReason = reason;
            phase = HeistPhase.TJunctionGuardCatch;
            if (stageBgImg != null && FinalExamAssets.HeistTJunctionBg != null)
                stageBgImg.sprite = FinalExamAssets.HeistTJunctionBg;

            tjuncRoot.SetActive(true);
            stage1Root.SetActive(false);
            stage2Root.SetActive(false);
            if (noteZoomOverlay != null) noteZoomOverlay.SetActive(false);

            // Player stands frozen right outside the Exam Room double door looking left in panic!
            tjuncPlayerNorm = new Vector2(0.805f, 0.265f);
            tjuncFacing = 2;
            tjuncFlipX = true;
            UpdateTJunctionPlayerVisual(0f, Vector2.zero);
            tjuncPlayerBubble.text = "<b>! BẢO VỆ TỚI !</b>";
            tjuncPlayerBubble.color = new Color(1f, 0.36f, 0.32f);

            // Guard spawns at the TOP of the vertical hallway stem and marches straight DOWN!
            tjuncGuardNorm = new Vector2(0.500f, 0.94f);
            tjuncGuardAnimTimer = 0f;
            tjuncCatchStage = 0;
            tjuncCatchHoldTimer = 0.95f;
            tjuncGuardRt.gameObject.SetActive(true);
            tjuncGuardBadge.text = "!";
            UpdateTJunctionGuardVisual();

            headerTxt.text = "TÒA NHÀ ĐIỀU HÀNH · BẢO VỆ ĐANG TỚI!";
            timerPillGo.SetActive(false);
            attemptsPillGo.SetActive(false);
            guardStatusPillGo.SetActive(true);
            guardStatusValTxt.text = "BỊ PHÁT HIỆN!";
            guardStatusValTxt.color = new Color(1f, 0.38f, 0.34f);
            ShowEventFeedback($"<color=#FF776B><b>BÁO ĐỘNG!</b></color> {reason}", 4f);
        }

        void UpdateTJunctionGuardCatch(float dt)
        {
            tjuncGuardAnimTimer += dt * 7.5f;
            if (redAlertFlash != null)
                redAlertFlash.color = new Color(0.88f, 0.16f, 0.14f, 0.12f + 0.08f * Mathf.Sin(Time.unscaledTime * 14f));

            if (tjuncCatchStage == 0)
            {
                // March straight DOWN from top of Inverted-T stem to the junction center
                tjuncGuardNorm.y = Mathf.MoveTowards(tjuncGuardNorm.y, TJuncJunctionCenter.y, 0.42f * dt);
                tjuncGuardBody.sprite = FinalExamAssets.HeistGuardDown(Mathf.FloorToInt(tjuncGuardAnimTimer));
                tjuncGuardBody.rectTransform.localScale = Vector3.one;
                tjuncGuardCone.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
                if (tjuncGuardNorm.y <= TJuncJunctionCenter.y + 0.005f)
                    tjuncCatchStage = 1;
            }
            else if (tjuncCatchStage == 1)
            {
                // Turn RIGHT along the horizontal hallway straight toward the player outside the door!
                float stopX = tjuncPlayerNorm.x - 0.105f;
                tjuncGuardNorm.x = Mathf.MoveTowards(tjuncGuardNorm.x, stopX, 0.38f * dt);
                tjuncGuardBody.sprite = FinalExamAssets.HeistGuardRight(Mathf.FloorToInt(tjuncGuardAnimTimer));
                tjuncGuardBody.rectTransform.localScale = Vector3.one;
                tjuncGuardCone.rectTransform.localEulerAngles = new Vector3(0f, 0f, 0f);
                if (tjuncGuardNorm.x >= stopX - 0.005f)
                {
                    tjuncCatchStage = 2;
                    tjuncGuardBody.sprite = FinalExamAssets.HeistGuardCaught ?? FinalExamAssets.HeistGuardDown(0);
                    // guard_caught.png natively points LEFT; player stands to the RIGHT -> flip X = -1f to point straight at player!
                    float catchFlipX = tjuncPlayerNorm.x >= tjuncGuardNorm.x ? -1f : 1f;
                    tjuncGuardBody.rectTransform.localScale = new Vector3(catchFlipX, 1f, 1f);
                    tjuncGuardCone.rectTransform.localEulerAngles = new Vector3(0f, 0f, catchFlipX < 0f ? 0f : 180f);
                    tjuncGuardBadge.text = "BẮT!";
                }
            }
            else
            {
                tjuncCatchHoldTimer -= dt;
                if (tjuncCatchHoldTimer <= 0f)
                {
                    phase = HeistPhase.Finished;
                    OpenCaughtModal(caughtReason);
                }
            }

            UpdateTJunctionGuardVisual();
        }

        void UpdateTJunctionGuardVisual()
        {
            if (tjuncGuardRt == null) return;
            tjuncGuardRt.anchorMin = tjuncGuardRt.anchorMax = tjuncGuardNorm;
            tjuncGuardRt.anchoredPosition = Vector2.zero;
        }

        // =========================================================================
        // STAGE 1: CLEAN 5-LOCK DEDUCTION PUZZLE (NO big brown box, NO tutorial bar!)
        // =========================================================================
        void BuildStage1Ui()
        {
            stage1Root = new GameObject("Stage1_LockPuzzle");
            stage1Root.transform.SetParent(stageRt, false);
            FinalExamAssets.Stretch(stage1Root.AddComponent<RectTransform>());

            // 3 Evidence Notes directly on the corkboard papers (clickable to zoom a single clean cream paper if needed!)
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var nGo = new GameObject($"EvidenceNote_{i + 1}");
                nGo.transform.SetParent(stage1Root.transform, false);
                var nImg = nGo.AddComponent<Image>();
                nImg.color = new Color(1f, 0.98f, 0.92f, 0.01f);
                var r = S1NoteRects[i];
                SetAnchors(nImg.rectTransform, r.x, r.y, r.z, r.w);

                var btn = nGo.AddComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                btn.onClick.AddListener(() => ShowNoteZoom(idx));

                var txt = FinalExamAssets.CreateText($"NoteText_{i + 1}", nImg.rectTransform,
                    clueTexts[i], 10.6f, new Color(0.22f, 0.13f, 0.05f), TextAlignmentOptions.TopLeft, FontStyles.Normal);
                txt.textWrappingMode = TextWrappingModes.Normal;
                txt.overflowMode = TextOverflowModes.Overflow;
                txt.lineSpacing = -3f;
                FinalExamAssets.Stretch(txt.rectTransform, 12f);
                noteTxts[i] = txt;
            }

            // 2 Brass Wall Indicator LEDs (now completely unobstructed since the big brown box is deleted!)
            float[] ledYs = { 0.674f, 0.618f };
            for (int i = 0; i < 2; i++)
            {
                var led = FinalExamAssets.CreateImage($"WallLed_{i}", stage1Root.transform, FinalExamAssets.HeistRadialGlowSprite, new Color(0.32f, 0.95f, 0.52f, 0.92f));
                SetAnchors(led.rectTransform, 0.739f, ledYs[i] - 0.022f, 0.761f, ledYs[i] + 0.022f);
                led.raycastTarget = false;
                wallLedImgs[i] = led;
            }

            // 5 Interactive Padlocks on the 5 cabinet doors
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var slotGo = new GameObject($"LockSlot_{i + 1}");
                slotGo.transform.SetParent(stage1Root.transform, false);
                var slotRt = slotGo.AddComponent<RectTransform>();
                float cx = S1LockDoorX[i];
                SetAnchors(slotRt, cx - 0.056f, S1LockDoorY - 0.155f, cx + 0.056f, S1LockDoorY + 0.145f);

                var btnBg = slotGo.AddComponent<Image>();
                btnBg.color = new Color(1f, 0.88f, 0.45f, 0.04f);

                var btn = slotGo.AddComponent<Button>();
                btn.navigation = new Navigation { mode = Navigation.Mode.None };
                var cb = btn.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(1.12f, 1.08f, 0.92f, 1f);
                cb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
                btn.colors = cb;
                btn.onClick.AddListener(() => TryPickLock(idx));
                lockBtns[i] = btn;

                var lImg = FinalExamAssets.CreateImage("PadlockSprite", slotRt, activeLocks[i].spriteGetter(), Color.white);
                SetAnchors(lImg.rectTransform, 0.06f, 0.22f, 0.94f, 0.98f);
                lockImgs[i] = lImg;

                var numBg = FinalExamAssets.CreatePixelSlicedImage("NumPill", slotRt, FinalExamAssets.PxPillNavy, Color.white, 0.55f);
                SetAnchors(numBg.rectTransform, 0.16f, 0.02f, 0.84f, 0.22f);
                var numTxt = FinalExamAssets.CreateText("NumTxt", numBg.rectTransform,
                    $"NGĂN #{i + 1}", 13f, new Color(1f, 0.90f, 0.56f), TextAlignmentOptions.Center, FontStyles.Bold);
                FinalExamAssets.Stretch(numTxt.rectTransform, 2f);
                lockNumTxts[i] = numTxt;
            }

            // Optional tiny zoom card ONLY when player clicks a pinned paper (hidden by default!)
            noteZoomOverlay = new GameObject("NoteZoomOverlay");
            noteZoomOverlay.transform.SetParent(stage1Root.transform, false);
            var dimImg = noteZoomOverlay.AddComponent<Image>();
            dimImg.color = new Color(0.04f, 0.04f, 0.06f, 0.45f);
            FinalExamAssets.Stretch(dimImg.rectTransform);
            var dimBtn = noteZoomOverlay.AddComponent<Button>();
            dimBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            dimBtn.onClick.AddListener(() => noteZoomOverlay.SetActive(false));

            var paperCard = FinalExamAssets.CreatePixelSlicedImage("ZoomPaperCard", noteZoomOverlay.transform, FinalExamAssets.PxFrameGoldNavy, new Color(0.99f, 0.96f, 0.88f, 1f), 0.45f);
            SetAnchors(paperCard.rectTransform, 0.30f, 0.34f, 0.70f, 0.68f);
            noteZoomTxt = FinalExamAssets.CreateText("ZoomTxt", paperCard.rectTransform,
                "", 18f, new Color(0.98f, 0.95f, 0.86f), TextAlignmentOptions.Center, FontStyles.Normal);
            noteZoomTxt.textWrappingMode = TextWrappingModes.Normal;
            FinalExamAssets.Stretch(noteZoomTxt.rectTransform, 22f);
            noteZoomOverlay.SetActive(false);

            stage1Root.SetActive(false);
        }

        void ShowNoteZoom(int idx)
        {
            if (noteZoomOverlay == null || noteZoomTxt == null || idx < 0 || idx >= 3) return;
            noteZoomTxt.text = clueTexts[idx];
            noteZoomOverlay.SetActive(true);
        }

        void ShowStage1()
        {
            phase = HeistPhase.Stage1Locks;
            if (stageBgImg != null && FinalExamAssets.HeistS1Bg != null)
                stageBgImg.sprite = FinalExamAssets.HeistS1Bg;

            tjuncRoot.SetActive(false);
            stage1Root.SetActive(true);
            stage2Root.SetActive(false);
            if (noteZoomOverlay != null) noteZoomOverlay.SetActive(false);

            headerTxt.text = "CANH ĐÊM · MÀN 1/2: GIẢI ĐỐ 5 Ổ KHÓA";
            timerPillGo.SetActive(true);
            attemptsPillGo.SetActive(true);
            guardStatusPillGo.SetActive(false);
            ClearEventFeedback();

            RefreshStage1Hud();
        }

        void RefreshStage1Hud()
        {
            int sec = Mathf.CeilToInt(Mathf.Max(0f, stage1TimeLeft));
            timerValTxt.text = $"{sec:00}s";
            timerValTxt.color = stage1TimeLeft <= 8f ? new Color(1f, 0.38f, 0.34f) : new Color(1f, 0.92f, 0.56f);

            attemptsValTxt.text = $"{attemptsLeft}/2";
            attemptsValTxt.color = attemptsLeft <= 1 ? new Color(1f, 0.58f, 0.32f) : new Color(1f, 0.90f, 0.52f);

            for (int i = 0; i < 2; i++)
            {
                bool avail = i < attemptsLeft;
                if (attemptKeyImgs[i] != null)
                    attemptKeyImgs[i].sprite = avail ? FinalExamAssets.HeistHudKeyOn : FinalExamAssets.HeistHudKeyOff;
                if (wallLedImgs[i] != null)
                    wallLedImgs[i].color = avail ? new Color(0.32f, 0.95f, 0.52f, 0.92f) : new Color(0.95f, 0.28f, 0.24f, 0.95f);
            }
        }

        void TryPickLock(int idx)
        {
            if (phase != HeistPhase.Stage1Locks || lockEliminated[idx]) return;

            if (idx == targetLockIdx)
            {
                if (lockImgs[idx] != null && FinalExamAssets.HeistLockOpenSparkle != null)
                    lockImgs[idx].sprite = FinalExamAssets.HeistLockOpenSparkle;
                if (lockNumTxts[idx] != null)
                {
                    lockNumTxts[idx].text = "ĐÃ MỞ!";
                    lockNumTxts[idx].color = new Color(0.32f, 0.95f, 0.52f);
                }
                for (int i = 0; i < 5; i++) if (lockBtns[i] != null) lockBtns[i].interactable = false;

                phase = HeistPhase.TransitionToStage2;
                transitionTimer = 1.0f;
                ShowEventFeedback($"<b>CẠCH!</b> Ngăn #{idx + 1} bật mở!", 2.5f);
                return;
            }

            attemptsLeft--;
            stage1TimeLeft = Mathf.Max(2f, stage1TimeLeft - 5f);
            lockEliminated[idx] = true;
            if (lockImgs[idx] != null && FinalExamAssets.HeistLockJammedSparks != null)
                lockImgs[idx].sprite = FinalExamAssets.HeistLockJammedSparks;
            if (lockBtns[idx] != null) lockBtns[idx].interactable = false;
            if (lockNumTxts[idx] != null)
            {
                lockNumTxts[idx].text = "SAI [X]";
                lockNumTxts[idx].color = new Color(1f, 0.44f, 0.40f);
            }
            RefreshStage1Hud();

            if (attemptsLeft > 0)
            {
                ShowEventFeedback($"<color=#FFD57A><b>KẸT KHÓA (-5s)!</b></color> Ngăn #{idx + 1} sai — còn 1 lần thử!", 2.6f);
            }
            else
            {
                // Return to Inverted-T Hallway and watch the Guard walk DOWN from the top corridor to catch you!
                StartTJunctionGuardCatch($"Thử sai 2 lần liên tiếp (ngăn #{idx + 1}) làm vang tiếng động — bảo vệ đi từ hành lang phía trên xuống bắt tại trận!");
            }
        }

        // =========================================================================
        // STAGE 2: STEALTH PATROL (2 GUARDS + [E] HIDE/EXIT + 3s HOLD-E ESCAPE)
        // =========================================================================
        void BuildStage2Ui()
        {
            stage2Root = new GameObject("Stage2_StealthPatrol");
            stage2Root.transform.SetParent(stageRt, false);
            FinalExamAssets.Stretch(stage2Root.AddComponent<RectTransform>());

            var floorGo = new GameObject("FloorClickCatcher");
            floorGo.transform.SetParent(stage2Root.transform, false);
            var floorImg = floorGo.AddComponent<Image>();
            floorImg.color = new Color(0f, 0f, 0f, 0f);
            FinalExamAssets.Stretch(floorImg.rectTransform);
            var floorBtn = floorGo.AddComponent<Button>();
            floorBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            floorBtn.onClick.AddListener(HandleStage2FloorClick);

            examFolderGlow = FinalExamAssets.CreateImage("ExamGlow", stage2Root.transform, FinalExamAssets.HeistRadialGlowSprite, new Color(1f, 0.85f, 0.34f, 0.45f));
            SetAnchors(examFolderGlow.rectTransform, ExamFolderAnchor.x - 0.055f, ExamFolderAnchor.y - 0.085f, ExamFolderAnchor.x + 0.055f, ExamFolderAnchor.y + 0.085f);
            examFolderGlow.raycastTarget = false;

            examFolderImg = FinalExamAssets.CreateImage("ExamFolderProp", stage2Root.transform, FinalExamAssets.HeistPropExamFolder, Color.white);
            SetAnchors(examFolderImg.rectTransform, ExamFolderAnchor.x - 0.036f, ExamFolderAnchor.y - 0.056f, ExamFolderAnchor.x + 0.036f, ExamFolderAnchor.y + 0.056f);
            examFolderImg.raycastTarget = false;

            // Minimal escape marker right at the left wooden door (ONLY shown after grabbing exam paper):
            // "TRỐN THOÁT TẠI ĐÂY" + bouncing golden-wood arrow pointing straight at the door (no green box!)
            exitDoorHintRoot = new GameObject("ExitDoorHint");
            exitDoorHintRoot.transform.SetParent(stage2Root.transform, false);
            FinalExamAssets.Stretch(exitDoorHintRoot.AddComponent<RectTransform>());

            var exitTxt = FinalExamAssets.CreateText("ExitDoorHintText", exitDoorHintRoot.transform,
                "TRỐN THOÁT\nTẠI ĐÂY", 13.5f, new Color(1f, 0.92f, 0.46f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(exitTxt.rectTransform, 0.012f, 0.495f, 0.168f, 0.595f);
            exitTxt.raycastTarget = false;

            var exitArrowImg = FinalExamAssets.CreateImage("ExitDoorArrow", exitDoorHintRoot.transform, FinalExamAssets.HeistGuideArrowSprite, Color.white);
            exitDoorArrowRt = exitArrowImg.rectTransform;
            exitDoorArrowRt.anchorMin = exitDoorArrowRt.anchorMax = new Vector2(0.105f, 0.425f);
            exitDoorArrowRt.pivot = new Vector2(0.5f, 0.5f);
            exitDoorArrowRt.sizeDelta = new Vector2(46f, 36f);
            exitDoorArrowRt.anchoredPosition = Vector2.zero;
            exitDoorArrowRt.localEulerAngles = new Vector3(0f, 0f, 180f); // point straight LEFT into the wooden door
            exitArrowImg.raycastTarget = false;

            exitDoorHintRoot.SetActive(false);

            var worldGo = new GameObject("StealthWorldLayer");
            worldGo.transform.SetParent(stage2Root.transform, false);
            worldLayerRt = worldGo.AddComponent<RectTransform>();
            FinalExamAssets.Stretch(worldLayerRt);

            covers = new[]
            {
                new CoverObstacle { name = "Cover_Plant_L",   labelVi = "Chậu cây",  normPos = new Vector2(0.235f, 0.355f), blockHalf = new Vector2(0.032f, 0.044f), visualSize = new Vector2(104f, 116f), spriteGetter = () => FinalExamAssets.HeistCoverPlant,   hidingSpriteGetter = () => FinalExamAssets.HeistCoverPlantHiding },
                new CoverObstacle { name = "Cover_Cabinet_U", labelVi = "Tủ hồ sơ",  normPos = new Vector2(0.385f, 0.455f), blockHalf = new Vector2(0.034f, 0.050f), visualSize = new Vector2(102f, 128f), spriteGetter = () => FinalExamAssets.HeistCoverCabinet, hidingSpriteGetter = () => FinalExamAssets.HeistCoverCabinetHiding },
                new CoverObstacle { name = "Cover_Desk_M",    labelVi = "Bàn trực",  normPos = new Vector2(0.475f, 0.215f), blockHalf = new Vector2(0.046f, 0.040f), visualSize = new Vector2(134f, 106f), spriteGetter = () => FinalExamAssets.HeistCoverDesk,    hidingSpriteGetter = () => FinalExamAssets.HeistCoverDeskHiding },
                new CoverObstacle { name = "Cover_Pillar_R",  labelVi = "Trụ cột",   normPos = new Vector2(0.615f, 0.415f), blockHalf = new Vector2(0.026f, 0.046f), visualSize = new Vector2(86f, 134f),  spriteGetter = () => FinalExamAssets.HeistCoverPillar,  hidingSpriteGetter = () => FinalExamAssets.HeistCoverPillarHiding },
                new CoverObstacle { name = "Cover_Cart_B",    labelVi = "Xe tạp vụ", normPos = new Vector2(0.715f, 0.215f), blockHalf = new Vector2(0.040f, 0.042f), visualSize = new Vector2(114f, 114f), spriteGetter = () => FinalExamAssets.HeistCoverCart,    hidingSpriteGetter = () => FinalExamAssets.HeistCoverCartHiding },
            };

            for (int i = 0; i < covers.Length; i++)
            {
                var c = covers[i];
                var go = new GameObject(c.name);
                go.transform.SetParent(worldLayerRt, false);
                var img = go.AddComponent<Image>();
                img.sprite = c.spriteGetter();
                img.preserveAspect = true;
                img.raycastTarget = false;
                var crt = img.rectTransform;
                crt.anchorMin = crt.anchorMax = c.normPos;
                crt.pivot = new Vector2(0.5f, 0.14f);
                crt.sizeDelta = c.visualSize;
                crt.anchoredPosition = Vector2.zero;
                covers[i].img = img;
                covers[i].rt = crt;
            }

            // Square 138x138 avatar matching 160x160 native sprites with exact 6/160 foot pivot so sneakers rest directly on shadow!
            var pRootGo = new GameObject("StealthPlayerRoot");
            pRootGo.transform.SetParent(worldLayerRt, false);
            var pRootRt = pRootGo.AddComponent<RectTransform>();
            pRootRt.pivot = new Vector2(0.5f, 0.08f);
            pRootRt.sizeDelta = new Vector2(138f, 148f);

            playerShadowImg = FinalExamAssets.CreateImage("PlayerShadow", pRootRt, FinalExamAssets.HeistOvalShadowSprite, Color.white);
            playerShadowImg.rectTransform.anchorMin = playerShadowImg.rectTransform.anchorMax = new Vector2(0.5f, 0.08f);
            playerShadowImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            playerShadowImg.rectTransform.sizeDelta = new Vector2(50f, 15f);
            playerShadowImg.raycastTarget = false;

            playerVis = LayeredPlayerUiVisual.Create(pRootRt, "PlayerAvatar", new Vector2(138f, 138f));
            playerVis.Rect.anchorMin = playerVis.Rect.anchorMax = new Vector2(0.5f, 0.08f);
            playerVis.Rect.pivot = new Vector2(0.5f, 6f / 160f);
            playerVis.Rect.anchoredPosition = Vector2.zero;

            carriedExamIcon = FinalExamAssets.CreateImage("CarriedExamIcon", pRootRt, FinalExamAssets.HeistIconEnvelope ?? FinalExamAssets.HeistPropExamFolder, Color.white);
            carriedExamIcon.rectTransform.anchorMin = carriedExamIcon.rectTransform.anchorMax = new Vector2(0.84f, 0.46f);
            carriedExamIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            carriedExamIcon.rectTransform.sizeDelta = new Vector2(40f, 40f);
            carriedExamIcon.raycastTarget = false;
            carriedExamIcon.enabled = false;

            stealthStateBubble = FinalExamAssets.CreateText("StealthBubble", pRootRt,
                "", 13f, new Color(0.42f, 0.96f, 0.58f), TextAlignmentOptions.Center, FontStyles.Bold);
            stealthStateBubble.rectTransform.anchorMin = stealthStateBubble.rectTransform.anchorMax = new Vector2(0.5f, 0.98f);
            stealthStateBubble.rectTransform.pivot = new Vector2(0.5f, 0f);
            stealthStateBubble.rectTransform.sizeDelta = new Vector2(205f, 26f);
            stealthStateBubble.rectTransform.anchoredPosition = Vector2.zero;

            detectMeterBg = FinalExamAssets.CreateImage("DetectBg", pRootRt, null, new Color(0.12f, 0.06f, 0.06f, 0.92f));
            detectMeterBg.rectTransform.anchorMin = detectMeterBg.rectTransform.anchorMax = new Vector2(0.5f, 0.89f);
            detectMeterBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            detectMeterBg.rectTransform.sizeDelta = new Vector2(76f, 11f);
            detectMeterBg.enabled = false;

            detectMeterFill = FinalExamAssets.CreateImage("DetectFill", detectMeterBg.rectTransform, null, new Color(0.96f, 0.72f, 0.18f, 1f));
            detectMeterFill.type = Image.Type.Filled;
            detectMeterFill.fillMethod = Image.FillMethod.Horizontal;
            detectMeterFill.fillAmount = 0f;
            FinalExamAssets.Stretch(detectMeterFill.rectTransform, 1.5f);
            detectMeterFill.enabled = false;

            extractBarBg = FinalExamAssets.CreateImage("ExtractBg", pRootRt, null, new Color(0.08f, 0.14f, 0.09f, 0.94f));
            extractBarBg.rectTransform.anchorMin = extractBarBg.rectTransform.anchorMax = new Vector2(0.5f, 0.92f);
            extractBarBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            extractBarBg.rectTransform.sizeDelta = new Vector2(96f, 13f);
            extractBarBg.enabled = false;

            extractBarFill = FinalExamAssets.CreateImage("ExtractFill", extractBarBg.rectTransform, null, new Color(0.98f, 0.82f, 0.24f, 1f));
            extractBarFill.type = Image.Type.Filled;
            extractBarFill.fillMethod = Image.FillMethod.Horizontal;
            extractBarFill.fillAmount = 0f;
            FinalExamAssets.Stretch(extractBarFill.rectTransform, 2f);
            extractBarFill.enabled = false;

            guards.Clear();
            guards.Add(CreateGuardAgent("Guard_WestPatrol",
                new[] { new Vector2(0.305f, 0.215f), new Vector2(0.305f, 0.475f), new Vector2(0.450f, 0.340f) },
                moveSpeed: 0.165f, coneRange: 0.285f, coneHalfAngle: 30f, sweepSpeed: 2.3f, sweepAmp: 46f,
                canBackCheck: false, sweepsOffice: false));

            guards.Add(CreateGuardAgent("Guard_CenterBackChecker",
                new[] { new Vector2(0.535f, 0.485f), new Vector2(0.560f, 0.200f), new Vector2(0.680f, 0.350f) },
                moveSpeed: 0.170f, coneRange: 0.295f, coneHalfAngle: 31f, sweepSpeed: 2.7f, sweepAmp: 54f,
                canBackCheck: true, sweepsOffice: false));

            stage2Root.SetActive(false);
        }

        GuardAgent CreateGuardAgent(string name, Vector2[] wps, float moveSpeed, float coneRange, float coneHalfAngle,
            float sweepSpeed, float sweepAmp, bool canBackCheck, bool sweepsOffice)
        {
            var g = new GuardAgent
            {
                waypoints = wps,
                wpIdx = 0,
                normPos = wps[0],
                moveSpeed = moveSpeed,
                coneRangeNorm = coneRange,
                coneHalfAngleDeg = coneHalfAngle,
                sweepSpeed = sweepSpeed,
                sweepAmplitudeDeg = sweepAmp,
                canSurpriseBackCheck = canBackCheck,
                sweepsIntoOffice = sweepsOffice,
                lookAngleDeg = 180f,
                targetAngleDeg = 180f,
                lookDir = Vector2.left,
                pauseTimer = 0.45f,
                surpriseCooldown = 2.8f
            };

            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(worldLayerRt, false);
            g.rootRt = rootGo.AddComponent<RectTransform>();
            g.rootRt.anchorMin = g.rootRt.anchorMax = g.normPos;
            g.rootRt.pivot = new Vector2(0.5f, 0.10f);
            g.rootRt.sizeDelta = new Vector2(130f, 150f);
            g.rootRt.anchoredPosition = Vector2.zero;

            var coneGo = new GameObject("FlashlightCone");
            coneGo.transform.SetParent(g.rootRt, false);
            g.coneImg = coneGo.AddComponent<Image>();
            g.coneImg.sprite = FinalExamAssets.HeistFlashlightConeSprite;
            g.coneImg.raycastTarget = false;
            g.coneImg.color = new Color(1f, 0.93f, 0.58f, 0.78f);
            var crt = g.coneImg.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.28f);
            crt.pivot = new Vector2(0f, 0.5f);
            crt.sizeDelta = new Vector2(coneRange * 1240f, coneRange * 1160f);
            crt.anchoredPosition = Vector2.zero;

            var sh = FinalExamAssets.CreateImage("GuardShadow", g.rootRt, FinalExamAssets.HeistOvalShadowSprite, Color.white);
            sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = new Vector2(0.5f, 0.08f);
            sh.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            sh.rectTransform.sizeDelta = new Vector2(58f, 20f);
            sh.raycastTarget = false;

            g.bodyImg = FinalExamAssets.CreateImage("GuardBody", g.rootRt, FinalExamAssets.HeistGuardDown(0), Color.white);
            g.bodyImg.rectTransform.anchorMin = g.bodyImg.rectTransform.anchorMax = new Vector2(0.5f, 0.06f);
            g.bodyImg.rectTransform.pivot = new Vector2(0.5f, 0.05f);
            g.bodyImg.rectTransform.sizeDelta = new Vector2(132f, 132f);
            g.bodyImg.rectTransform.anchoredPosition = Vector2.zero;
            g.bodyImg.raycastTarget = false;

            g.badgeTxt = FinalExamAssets.CreateText("GuardBadge", g.rootRt, "", 22f,
                new Color(1f, 0.84f, 0.22f), TextAlignmentOptions.Center, FontStyles.Bold);
            g.badgeTxt.rectTransform.anchorMin = g.badgeTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.94f);
            g.badgeTxt.rectTransform.pivot = new Vector2(0.5f, 0f);
            g.badgeTxt.rectTransform.sizeDelta = new Vector2(90f, 34f);

            return g;
        }

        void EnterStage2()
        {
            phase = HeistPhase.Stage2Stealth;
            if (stageBgImg != null && FinalExamAssets.HeistS2Bg != null)
                stageBgImg.sprite = FinalExamAssets.HeistS2Bg;

            tjuncRoot.SetActive(false);
            stage1Root.SetActive(false);
            stage2Root.SetActive(true);

            playerNorm = new Vector2(0.112f, 0.285f);
            clickTarget = null;
            playerFacing = 2;
            playerFlipX = false;
            detectionMeter = 0f;
            extractProgress = 0f;
            exitProgress = 0f;
            hasExamPaper = false;
            stage2TimeLeft = Stage2TimeLimit;
            hidingCoverIdx = -1;
            nearestCoverIdx = -1;
            spottedLastFrame = false;
            RestoreAllCoverSprites();
            SetStandingPlayerVisible(true);

            if (examFolderImg != null) examFolderImg.enabled = true;
            if (examFolderGlow != null) examFolderGlow.enabled = true;
            if (carriedExamIcon != null) carriedExamIcon.enabled = false;
            if (exitDoorHintRoot != null) exitDoorHintRoot.SetActive(false);
            if (extractBarBg != null) extractBarBg.enabled = false;
            if (extractBarFill != null) extractBarFill.enabled = false;
            if (stealthStateBubble != null) stealthStateBubble.text = "";

            if (guards.Count >= 2)
            {
                guards[0].normPos = guards[0].waypoints[1];
                guards[0].wpIdx = 2;
                guards[0].lookAngleDeg = -35f;
                guards[0].targetAngleDeg = -35f;
                guards[0].pauseTimer = 0.55f;

                guards[1].normPos = guards[1].waypoints[0];
                guards[1].wpIdx = 1;
                guards[1].lookAngleDeg = -90f;
                guards[1].targetAngleDeg = -90f;
                guards[1].pauseTimer = 0.70f;
            }

            headerTxt.text = "CANH ĐÊM · MÀN 2/2: VƯỢT BẢO VỆ LẤY ĐỀ";
            timerPillGo.SetActive(true);
            attemptsPillGo.SetActive(false);
            guardStatusPillGo.SetActive(true);
            timerValTxt.text = FormatMinutesSeconds(stage2TimeLeft);
            timerValTxt.color = new Color(1f, 0.92f, 0.56f);
            ClearEventFeedback();

            UpdatePlayerVisual(0f, Vector2.zero);
            UpdateGuards(0.01f, false, evaluateDetection: false);
            SortStage2Depth();
        }

        void HandleStage2FloorClick()
        {
            if (phase != HeistPhase.Stage2Stealth || (modal != null && modal.IsVisible) || IsHidingInCover) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRt, Input.mousePosition, null, out var lp))
            {
                var r = stageRt.rect;
                float nx = Mathf.InverseLerp(r.xMin, r.xMax, lp.x);
                float ny = Mathf.InverseLerp(r.yMin, r.yMax, lp.y);
                clickTarget = new Vector2(Mathf.Clamp(nx, FloorMinX, FloorMaxX), Mathf.Clamp(ny, FloorMinY, FloorMaxY));
            }
        }

        // =========================================================================
        // UPDATE LOOP
        // =========================================================================
        void Update()
        {
            if (!running) return;
            if (canvas == null || stageRt == null) { running = false; return; }
            if (modal != null && modal.IsVisible) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (eventFeedbackTimer > 0f)
            {
                eventFeedbackTimer -= dt;
                if (eventFeedbackTimer <= 0f) ClearEventFeedback();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (noteZoomOverlay != null && noteZoomOverlay.activeSelf)
                {
                    noteZoomOverlay.SetActive(false);
                    return;
                }
                Close(false, applyPenalty: false);
                return;
            }

            if (phase == HeistPhase.TJunctionHallway)
            {
                UpdateTJunctionHallway(dt);
                return;
            }

            if (phase == HeistPhase.Stage1Locks)
            {
                stage1TimeLeft -= dt;
                RefreshStage1Hud();
                if (stage1TimeLeft <= 0f)
                {
                    StartTJunctionGuardCatch("Hết 25 giây! Bác bảo vệ đi từ hành lang phía trên xuống ngã ba và tóm gọn bạn trước cửa phòng!");
                }
                return;
            }

            if (phase == HeistPhase.TJunctionGuardCatch)
            {
                UpdateTJunctionGuardCatch(dt);
                return;
            }

            if (phase == HeistPhase.TransitionToStage2)
            {
                transitionTimer -= dt;
                if (transitionTimer <= 0f)
                    EnterStage2();
                return;
            }

            if (phase == HeistPhase.CaughtOutro)
            {
                caughtOutroTimer -= dt;
                if (redAlertFlash != null)
                    redAlertFlash.color = new Color(0.88f, 0.16f, 0.14f, 0.24f + Mathf.Sin(Time.unscaledTime * 16f) * 0.12f);
                if (caughtOutroTimer <= 0f)
                {
                    phase = HeistPhase.Finished;
                    OpenCaughtModal(caughtReason);
                }
                return;
            }

            if (phase == HeistPhase.Stage2Stealth)
            {
                UpdateStage2(dt);
            }
        }

        void UpdateStage2(float dt)
        {
            stage2TimeLeft -= dt;
            if (stage2TimeLeft <= 0f)
            {
                TriggerStage2Caught("Hết giờ đổi ca trực! Tổ bảo vệ mới ập vào hành lang và bắt quả tang bạn!");
                return;
            }

            if (examFolderGlow != null && !hasExamPaper)
            {
                float pulse = 0.24f + 0.18f * Mathf.Sin(Time.unscaledTime * 5.2f);
                examFolderGlow.color = new Color(1f, 0.85f, 0.34f, pulse);
            }
            if (exitDoorArrowRt != null && hasExamPaper)
            {
                float bobX = Mathf.Sin(Time.unscaledTime * 6.5f) * 5.5f;
                exitDoorArrowRt.anchoredPosition = new Vector2(bobX, 0f);
            }

            nearestCoverIdx = FindNearestCoverIndex(0.112f);
            float distGoalPre = Vector2.Distance(playerNorm, ExamInteractCenter);
            bool nearExamDeskPre = !hasExamPaper && distGoalPre < 0.095f;
            bool nearExitDoorPre = hasExamPaper && Vector2.Distance(playerNorm, ExitDoorCenter) < 0.115f;

            if (!useScriptedInput && Input.GetKeyDown(KeyCode.E) && !nearExamDeskPre && !nearExitDoorPre)
                TryToggleHideInCover();

            Vector2 moveDir = Vector2.zero;
            bool isMoving = false;

            if (!IsHidingInCover)
            {
                if (useScriptedInput)
                {
                    moveDir = scriptedMoveDir.sqrMagnitude > 0.01f ? scriptedMoveDir.normalized : Vector2.zero;
                    clickTarget = null;
                }
                else
                {
                    float ix = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                             - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                    float iy = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                             - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                    moveDir = new Vector2(ix, iy);
                    if (moveDir.sqrMagnitude > 0.01f)
                    {
                        clickTarget = null;
                        moveDir.Normalize();
                    }
                    else if (clickTarget.HasValue)
                    {
                        Vector2 diff = clickTarget.Value - playerNorm;
                        if (diff.magnitude < 0.014f) clickTarget = null;
                        else moveDir = diff.normalized;
                    }
                }

                isMoving = moveDir.sqrMagnitude > 0.01f;
                const float speedX = 0.185f;
                const float speedY = 0.235f;

                if (isMoving)
                {
                    Vector2 nextPos = new Vector2(
                        Mathf.Clamp(playerNorm.x + moveDir.x * speedX * dt, FloorMinX, FloorMaxX),
                        Mathf.Clamp(playerNorm.y + moveDir.y * speedY * dt, FloorMinY, FloorMaxY));

                    Vector2 tryX = new Vector2(nextPos.x, playerNorm.y);
                    if (!CollidesWithCover(tryX, 0.018f)) playerNorm.x = tryX.x;
                    Vector2 tryY = new Vector2(playerNorm.x, nextPos.y);
                    if (!CollidesWithCover(tryY, 0.018f)) playerNorm.y = tryY.y;
                }
            }

            UpdatePlayerVisual(dt, moveDir);
            UpdateGuards(dt, isMoving, evaluateDetection: true);
            if (phase != HeistPhase.Stage2Stealth) return;

            if (IsHidingInCover)
            {
                if (stealthStateBubble != null) stealthStateBubble.text = "";
                if (extractBarBg != null) extractBarBg.enabled = false;
                if (extractBarFill != null) extractBarFill.enabled = false;
                SortStage2Depth();
                return;
            }

            if (!hasExamPaper)
            {
                float distGoal = Vector2.Distance(playerNorm, ExamInteractCenter);
                bool nearGoal = distGoal < 0.095f;
                bool holdingExtract = nearGoal && (useScriptedInput ? scriptedHoldExtract : (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)));

                if (holdingExtract)
                {
                    extractProgress = Mathf.Min(1f, extractProgress + dt / ExtractHoldDuration);
                    if (extractBarBg != null) extractBarBg.enabled = true;
                    if (extractBarFill != null)
                    {
                        extractBarFill.enabled = true;
                        extractBarFill.color = new Color(0.98f, 0.82f, 0.24f, 1f);
                        extractBarFill.fillAmount = extractProgress;
                    }
                    stealthStateBubble.text = $"<b>{Mathf.FloorToInt(extractProgress * 100f)}%</b>";
                    stealthStateBubble.color = new Color(1f, 0.90f, 0.36f);

                    if (extractProgress >= 1f)
                    {
                        hasExamPaper = true;
                        exitProgress = 0f;
                        stage2TimeLeft = Mathf.Max(stage2TimeLeft, EscapeMinRemainingTime);
                        if (examFolderImg != null) examFolderImg.enabled = false;
                        if (examFolderGlow != null) examFolderGlow.enabled = false;
                        if (extractBarBg != null) extractBarBg.enabled = false;
                        if (extractBarFill != null) extractBarFill.enabled = false;
                        if (carriedExamIcon != null) carriedExamIcon.enabled = true;
                        if (exitDoorHintRoot != null) exitDoorHintRoot.SetActive(true);

                        headerTxt.text = "CANH ĐÊM · MÀN 2/2: TẨU THOÁT";
                        stealthStateBubble.text = "";
                    }
                }
                else
                {
                    bool showPartial = extractProgress > 0.02f && nearGoal;
                    if (extractBarBg != null) extractBarBg.enabled = showPartial;
                    if (extractBarFill != null)
                    {
                        extractBarFill.enabled = showPartial;
                        extractBarFill.color = new Color(0.98f, 0.82f, 0.24f, 1f);
                        extractBarFill.fillAmount = extractProgress;
                    }
                    UpdateStandardStealthBubble();
                }
            }
            else
            {
                float distExit = Vector2.Distance(playerNorm, ExitDoorCenter);
                bool nearExit = distExit < 0.115f;
                bool holdingExit = nearExit && (useScriptedInput ? scriptedHoldExtract : (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)));

                if (holdingExit)
                {
                    exitProgress = Mathf.Min(1f, exitProgress + dt / ExitHoldDuration);
                    if (extractBarBg != null) extractBarBg.enabled = true;
                    if (extractBarFill != null)
                    {
                        extractBarFill.enabled = true;
                        extractBarFill.color = new Color(0.32f, 0.96f, 0.56f, 1f);
                        extractBarFill.fillAmount = exitProgress;
                    }
                    float remain = Mathf.Max(0f, ExitHoldDuration * (1f - exitProgress));
                    stealthStateBubble.text = $"<b>{remain:0.0}s</b>";
                    stealthStateBubble.color = new Color(0.42f, 1f, 0.62f);

                    if (exitProgress >= 1f)
                    {
                        if (extractBarBg != null) extractBarBg.enabled = false;
                        if (extractBarFill != null) extractBarFill.enabled = false;
                        stealthStateBubble.text = "";
                        phase = HeistPhase.Finished;
                        OpenVictoryModal();
                        return;
                    }
                }
                else
                {
                    exitProgress = 0f;
                    if (extractBarBg != null) extractBarBg.enabled = false;
                    if (extractBarFill != null) extractBarFill.enabled = false;
                    UpdateStandardStealthBubble();
                }
            }

            SortStage2Depth();
        }

        int FindNearestCoverIndex(float maxDist)
        {
            if (covers == null) return -1;
            int best = -1;
            float bestD = maxDist;
            for (int i = 0; i < covers.Length; i++)
            {
                float d = Vector2.Distance(playerNorm, covers[i].normPos);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        void TryToggleHideInCover()
        {
            if (phase != HeistPhase.Stage2Stealth || covers == null) return;

            if (IsHidingInCover)
            {
                int prev = hidingCoverIdx;
                hidingCoverIdx = -1;
                if (prev >= 0 && prev < covers.Length && covers[prev].img != null)
                    covers[prev].img.sprite = covers[prev].spriteGetter();
                SetStandingPlayerVisible(true);
                return;
            }

            int idx = FindNearestCoverIndex(0.115f);
            if (idx < 0) return;

            if (spottedLastFrame && detectionMeter > 0.45f && !demoSafeGuard)
            {
                ShowEventFeedback("<color=#FF776B><b>QUÁ MUỘN!</b></color> Bảo vệ đã soi thấy bạn!", 1.8f);
                return;
            }

            hidingCoverIdx = idx;
            clickTarget = null;
            detectionMeter = 0f;
            if (covers[idx].img != null && covers[idx].hidingSpriteGetter != null)
                covers[idx].img.sprite = covers[idx].hidingSpriteGetter();
            SetStandingPlayerVisible(false);

            if (playerVis != null && playerVis.Rect.parent is RectTransform prt)
            {
                prt.anchorMin = prt.anchorMax = covers[idx].normPos + new Vector2(0f, 0.03f);
                prt.anchoredPosition = Vector2.zero;
            }
        }

        void RestoreAllCoverSprites()
        {
            if (covers == null) return;
            for (int i = 0; i < covers.Length; i++)
                if (covers[i].img != null && covers[i].spriteGetter != null)
                    covers[i].img.sprite = covers[i].spriteGetter();
        }

        void SetStandingPlayerVisible(bool visible)
        {
            if (playerVis != null) playerVis.gameObject.SetActive(visible);
            if (playerShadowImg != null) playerShadowImg.enabled = visible;
            if (carriedExamIcon != null) carriedExamIcon.enabled = visible && hasExamPaper;
        }

        void UpdateStandardStealthBubble()
        {
            if (stealthStateBubble != null)
                stealthStateBubble.text = "";
        }

        bool CollidesWithCover(Vector2 pt, float radius)
        {
            if (covers == null) return false;
            for (int i = 0; i < covers.Length; i++)
            {
                var c = covers[i];
                if (Mathf.Abs(pt.x - c.normPos.x) < c.blockHalf.x + radius &&
                    Mathf.Abs(pt.y - c.normPos.y) < c.blockHalf.y + radius * 0.8f)
                    return true;
            }
            return false;
        }

        void UpdatePlayerVisual(float dt, Vector2 moveDir)
        {
            if (playerVis == null || IsHidingInCover) return;
            var pRootRt = playerVis.Rect.parent as RectTransform;
            if (pRootRt != null)
            {
                pRootRt.anchorMin = pRootRt.anchorMax = playerNorm;
                pRootRt.anchoredPosition = Vector2.zero;
            }

            bool moving = moveDir.sqrMagnitude > 0.01f;
            if (moving)
            {
                if (Mathf.Abs(moveDir.x) >= Mathf.Abs(moveDir.y))
                {
                    playerFacing = 2;
                    playerFlipX = moveDir.x < 0f;
                }
                else
                {
                    playerFacing = moveDir.y > 0f ? 1 : 0;
                    playerFlipX = false;
                }
                playerWalkTimer += dt * 7.2f;
            }
            else
            {
                playerWalkTimer = 0f;
            }

            int frame = moving ? (Mathf.FloorToInt(playerWalkTimer) % 4) : 0;
            playerVis.SetPose(playerFacing, playerFlipX, frame);
            // Grounded step contact: subtle 2px stride lift on step frames (1 & 3), sneakers planted directly on shadow!
            float bobY = moving && (frame == 1 || frame == 3) ? 2.0f : 0f;
            playerVis.Rect.anchoredPosition = new Vector2(0f, bobY);
            if (playerShadowImg != null)
            {
                float sx = moving && (frame == 1 || frame == 3) ? 0.90f : 1.0f;
                playerShadowImg.rectTransform.localScale = new Vector3(sx, 1f, 1f);
            }

            if (carriedExamIcon != null)
            {
                float exX = playerFlipX ? 0.16f : 0.84f;
                carriedExamIcon.rectTransform.anchorMin = carriedExamIcon.rectTransform.anchorMax = new Vector2(exX, 0.46f);
            }
        }

        void UpdateGuards(float dt, bool playerMoving, bool evaluateDetection)
        {
            bool spottedThisFrame = false;
            bool hiddenSafely = IsHidingInCover;

            for (int i = 0; i < guards.Count; i++)
            {
                var g = guards[i];
                g.surpriseCooldown = Mathf.Max(0f, g.surpriseCooldown - dt);

                if (g.surpriseTurnTimer > 0f)
                {
                    g.surpriseTurnTimer -= dt;
                    g.badgeTxt.text = "!";
                    g.badgeTxt.color = new Color(1f, 0.86f, 0.24f);
                    if (g.surpriseTurnTimer <= 0f)
                    {
                        g.targetAngleDeg = g.lookAngleDeg + 180f;
                        g.pauseTimer = 0.85f;
                    }
                }
                else if (g.pauseTimer > 0f)
                {
                    g.pauseTimer -= dt;
                    g.sweepPhase += dt * g.sweepSpeed;
                    float baseAng = g.sweepsIntoOffice && g.wpIdx == 1 ? 12f : g.targetAngleDeg;
                    float sweepOffset = Mathf.Sin(g.sweepPhase) * g.sweepAmplitudeDeg;
                    g.lookAngleDeg = Mathf.MoveTowardsAngle(g.lookAngleDeg, baseAng + sweepOffset, 220f * dt);
                    g.badgeTxt.text = g.pauseTimer < 0.35f ? "?" : "";
                    g.badgeTxt.color = new Color(1f, 0.86f, 0.30f);
                }
                else
                {
                    g.badgeTxt.text = "";
                    Vector2 targetWp = g.waypoints[g.wpIdx];
                    Vector2 toWp = targetWp - g.normPos;
                    float dist = toWp.magnitude;
                    if (dist < 0.014f)
                    {
                        g.wpIdx = (g.wpIdx + 1) % g.waypoints.Length;
                        g.pauseTimer = UnityEngine.Random.Range(0.75f, 1.35f);
                        Vector2 nextDir = (g.waypoints[g.wpIdx] - g.normPos).normalized;
                        g.targetAngleDeg = Mathf.Atan2(nextDir.y, nextDir.x) * Mathf.Rad2Deg;
                    }
                    else
                    {
                        if (g.canSurpriseBackCheck && g.surpriseCooldown <= 0f && UnityEngine.Random.value < 0.42f * dt)
                        {
                            g.surpriseTurnTimer = 0.38f;
                            g.surpriseCooldown = UnityEngine.Random.Range(3.2f, 5.2f);
                        }
                        else
                        {
                            Vector2 stepDir = toWp / dist;
                            float escapeMult = hasExamPaper ? 1.12f : 1.0f;
                            g.normPos += stepDir * (g.moveSpeed * escapeMult * dt);
                            g.targetAngleDeg = Mathf.Atan2(stepDir.y, stepDir.x) * Mathf.Rad2Deg;
                            g.lookAngleDeg = Mathf.MoveTowardsAngle(g.lookAngleDeg, g.targetAngleDeg, 290f * dt);
                            g.animTimer += dt * 6.5f;
                        }
                    }
                }

                float rad = g.lookAngleDeg * Mathf.Deg2Rad;
                g.lookDir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                g.rootRt.anchorMin = g.rootRt.anchorMax = g.normPos;
                g.rootRt.anchoredPosition = Vector2.zero;
                g.coneImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, g.lookAngleDeg);

                int walkFrame = Mathf.FloorToInt(g.animTimer) % 2;
                if (g.surpriseTurnTimer > 0f)
                {
                    g.bodyImg.sprite = FinalExamAssets.HeistGuardSuspicious ?? FinalExamAssets.HeistGuardDown(0);
                    g.bodyImg.rectTransform.localScale = new Vector3(g.lookDir.x < 0f ? 1f : -1f, 1f, 1f);
                }
                else if (Mathf.Abs(g.lookDir.x) >= Mathf.Abs(g.lookDir.y) * 0.85f)
                {
                    g.bodyImg.sprite = FinalExamAssets.HeistGuardRight(walkFrame);
                    g.bodyImg.rectTransform.localScale = new Vector3(g.lookDir.x < 0f ? -1f : 1f, 1f, 1f);
                }
                else if (g.lookDir.y > 0f)
                {
                    g.bodyImg.sprite = FinalExamAssets.HeistGuardUp(walkFrame);
                    g.bodyImg.rectTransform.localScale = Vector3.one;
                }
                else
                {
                    g.bodyImg.sprite = FinalExamAssets.HeistGuardDown(walkFrame);
                    g.bodyImg.rectTransform.localScale = Vector3.one;
                }

                if (!evaluateDetection) continue;

                if (!hiddenSafely)
                {
                    Vector2 toPlayer = playerNorm - g.normPos;
                    Vector2 aspectDelta = new Vector2(toPlayer.x, toPlayer.y * 0.5625f);
                    float distToPlayer = aspectDelta.magnitude;

                    bool inRange = distToPlayer < g.coneRangeNorm;
                    bool inAngle = false;
                    if (inRange && distToPlayer > 0.001f)
                    {
                        float ang = Vector2.Angle(g.lookDir, toPlayer.normalized);
                        inAngle = ang <= g.coneHalfAngleDeg || distToPlayer < 0.058f;
                    }

                    if (inRange && inAngle)
                    {
                        spottedThisFrame = true;
                        g.coneImg.color = new Color(1f, 0.34f, 0.26f, 0.88f);
                        g.bodyImg.sprite = FinalExamAssets.HeistGuardSuspicious ?? g.bodyImg.sprite;
                        g.badgeTxt.text = "!";
                        g.badgeTxt.color = new Color(1f, 0.32f, 0.26f);
                    }
                    else
                    {
                        g.coneImg.color = new Color(1f, 0.93f, 0.58f, 0.74f);
                    }
                }
                else
                {
                    g.coneImg.color = new Color(1f, 0.93f, 0.58f, 0.74f);
                }
            }

            spottedLastFrame = spottedThisFrame;
            if (!evaluateDetection) return;

            timerValTxt.text = FormatMinutesSeconds(stage2TimeLeft);
            timerValTxt.color = stage2TimeLeft <= 30f ? new Color(1f, 0.38f, 0.34f) : new Color(1f, 0.92f, 0.56f);

            if (spottedThisFrame && !demoSafeGuard)
            {
                detectionMeter = Mathf.Min(1f, detectionMeter + dt / 0.14f);
                guardStatusValTxt.text = "BỊ RỌI ĐÈN!";
                guardStatusValTxt.color = new Color(1f, 0.36f, 0.32f);

                if (detectionMeter >= 1f)
                    TriggerStage2Caught("Bị bác bảo vệ rọi đèn pin bắt quả tang tại hành lang Tòa Nhà Điều Hành!");
            }
            else
            {
                detectionMeter = Mathf.Max(0f, detectionMeter - dt * 1.8f);
                guardStatusValTxt.text = hiddenSafely ? $"TRỐN ({covers[hidingCoverIdx].labelVi})" : "LÉN LÚT";
                guardStatusValTxt.color = hiddenSafely ? new Color(0.40f, 0.96f, 0.58f) : new Color(1f, 0.90f, 0.54f);
            }

            bool showMeter = detectionMeter > 0.02f;
            if (detectMeterBg != null) detectMeterBg.enabled = showMeter;
            if (detectMeterFill != null)
            {
                detectMeterFill.enabled = showMeter;
                detectMeterFill.fillAmount = detectionMeter;
                detectMeterFill.color = Color.Lerp(new Color(0.98f, 0.78f, 0.20f), new Color(0.95f, 0.24f, 0.20f), detectionMeter);
            }
        }

        void SortStage2Depth()
        {
            depthSortBuffer.Clear();
            if (covers != null)
            {
                for (int i = 0; i < covers.Length; i++)
                    if (covers[i].rt != null) depthSortBuffer.Add((covers[i].normPos.y, covers[i].rt));
            }
            if (playerVis != null && playerVis.Rect.parent is RectTransform prt)
                depthSortBuffer.Add((playerNorm.y, prt));
            for (int i = 0; i < guards.Count; i++)
                if (guards[i].rootRt != null) depthSortBuffer.Add((guards[i].normPos.y, guards[i].rootRt));

            depthSortBuffer.Sort((a, b) => b.sortY.CompareTo(a.sortY));
            for (int i = 0; i < depthSortBuffer.Count; i++)
                depthSortBuffer[i].rt.SetSiblingIndex(i);
        }

        // =========================================================================
        // OUTCOMES & HELPERS
        // =========================================================================
        void ShowEventFeedback(string msg, float duration)
        {
            if (eventFeedbackTxt != null) eventFeedbackTxt.text = msg;
            eventFeedbackTimer = duration;
        }

        void ClearEventFeedback()
        {
            if (eventFeedbackTxt != null) eventFeedbackTxt.text = "";
            eventFeedbackTimer = 0f;
        }

        void TriggerStage2Caught(string reason)
        {
            caughtReason = reason;
            phase = HeistPhase.CaughtOutro;
            caughtOutroTimer = 1.15f;

            for (int i = 0; i < guards.Count; i++)
            {
                if (guards[i].bodyImg != null && FinalExamAssets.HeistGuardCaught != null)
                {
                    guards[i].bodyImg.sprite = FinalExamAssets.HeistGuardCaught;
                    // guard_caught.png natively points LEFT; flip X = -1f whenever player is to the RIGHT of this guard!
                    float flipX = playerNorm.x >= guards[i].normPos.x ? -1f : 1f;
                    guards[i].bodyImg.rectTransform.localScale = new Vector3(flipX, 1f, 1f);
                }
                if (guards[i].coneImg != null)
                {
                    Vector2 toP = playerNorm - guards[i].normPos;
                    float ang = Mathf.Atan2(toP.y, toP.x) * Mathf.Rad2Deg;
                    guards[i].coneImg.rectTransform.localEulerAngles = new Vector3(0f, 0f, ang);
                    guards[i].coneImg.color = new Color(1f, 0.34f, 0.26f, 0.88f);
                }
                if (guards[i].badgeTxt != null)
                {
                    guards[i].badgeTxt.text = "BẮT!";
                    guards[i].badgeTxt.color = new Color(1f, 0.30f, 0.25f);
                }
            }

            ShowEventFeedback($"<color=#FF776B><b>BỊ BẮT QUẢ TANG!</b></color> {reason}", 3f);
        }

        void OpenVictoryModal()
        {
            modal.ShowResult(
                true,
                "PHI VỤ ĐÊM THÀNH CÔNG!",
                "TẨU THOÁT AN TOÀN CÙNG ĐỀ THI CUỐI KỲ!",
                "• Bạn đã giải đúng ổ khóa, lẻn vào rút đề thi và <b>vòng ngược lại thoát ra cửa Tòa Nhà Điều Hành</b> qua mặt cả 2 bác bảo vệ!\n" +
                "• <color=#FFE47A><b>PHẦN THƯỞNG 1:</b></color> Điểm <b>Kiến thức nhảy thẳng lên 300/300</b> — mở khóa ngay <b>Tuần Thi Cuối Kỳ</b> không cần cày đi học!\n" +
                "• <color=#FFE47A><b>PHẦN THƯỞNG 2:</b></color> Kích hoạt buff vĩnh viễn <b>+20% tốc độ làm bài thi</b> (áp dụng cho cả Chặng 1 & Chặng 2)!",
                () => Close(true, applyPenalty: false));
        }

        void OpenCaughtModal(string reason)
        {
            var stats = PlayerStatsManager.Instance;
            int curKnow = stats != null ? stats.Knowledge : 0;
            int curCoins = stats != null ? stats.Coins : 0;
            int coinLoss = curCoins / 2;

            modal.ShowResult(
                false,
                "BỊ BẢO VỆ BẮT QUẢ TANG!",
                "PHI VỤ ĐỘT NHẬP THẤT BẠI!",
                $"• {reason}\n" +
                $"• <color=#FF776B><b>HÌNH PHẠT KỶ LUẬT:</b></color> Mất toàn bộ Kiến thức (<b>-{curKnow} Knowledge → về 0</b>)!\n" +
                $"• <color=#FF776B><b>TIỀN PHẠT:</b></color> Mất 1/2 số Xu hiện có (<b>-{coinLoss} Xu</b>)!\n" +
                "• Bạn có thể quay lại phục thù vào Canh Đêm ngày khác.",
                () => Close(false, applyPenalty: true));
        }

        void Close(bool won, bool applyPenalty)
        {
            running = false;
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            InputContextManager.ResetToExploration();
            DayCycleManager.Instance?.EndNightRestrictedActivity();

            if (applyPenalty)
                FinalExamManager.ApplyExamHeistCaughtPenalty();

            onComplete?.Invoke(won);
        }

        static string FormatMinutesSeconds(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            int mins = total / 60;
            int secs = total % 60;
            return $"{mins:00}:{secs:00}";
        }

        static void SetAnchors(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            rt.anchorMin = new Vector2(x0, y0);
            rt.anchorMax = new Vector2(x1, y1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
