using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-02: Tập thể dục Công viên (Alternating Rhythm A ↔ D).
    /// Genuine parallax scrolling Thu Duc park jogging track with the player's actual 32-bit
    /// layered character sprite visibly running/striding in rhythm, contracting golden heartbeat ring
    /// across 16 beats (Phase 1: 90 BPM warmup → Phase 2: 115 BPM sprint), and tactile A/D foot pedals.
    /// Reward: +70 Xu & permanent +5 Max Stamina!
    /// </summary>
    public sealed class RQ02_ParkExerciseMinigame : MinigameBase
    {
        const int TotalBeats = 16;
        const int Phase1Beats = 8;
        const int RequiredHits = 11; // >= 70%

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;

        RectTransform bgTileA;
        RectTransform bgTileB;
        float bgScrollX;

        // Player's actual 32-bit layered character sprite running on the jogging track!
        RectTransform runnerRoot;
        Image runnerOutfitImg;
        Image runnerHairImg;
        Image runnerEyesImg;
        UiLayeredCharacterAvatar joggingBuddyAvatar;
        Sprite[] runOutfitFrames;
        Sprite[] runHairFrames;
        Sprite[] runEyesFrames;
        int runFrameIndex;
        float strideBobTimer;

        // Contracting heartbeat ring + target core right over the track
        RectTransform pulseRingRect;
        Image pulseRingImg;
        Image targetRingImg;

        // Left (A) & Right (D) tactile foot pedals
        Image leftPedalImg;
        Image rightPedalImg;
        TextMeshProUGUI leftPedalTxt;
        TextMeshProUGUI rightPedalTxt;
        Button leftPedalBtn;
        Button rightPedalBtn;

        TextMeshProUGUI bpmChipText;
        TextMeshProUGUI progressChipText;
        TextMeshProUGUI judgementText;
        TextMeshProUGUI sweatDropText;

        bool playing;
        bool waitingResult;
        int currentBeat;
        int hitCount;
        int perfectCount;
        bool expectLeftFoot; // true = A, false = D
        bool beatResolved;
        float beatTimer;
        float beatInterval;
        float judgementTimer;
        float sweatTimer;
        MinigameResult pendingResult;

        public void BuildStage(
            Transform canvasRoot,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite parkBgSp, Sprite ringSp, Sprite roundedSp, Sprite shadowSp)
        {
            appearanceCatalog = catalog;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ02_ParkExercise",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.SetHeader("Q2 · TẬP THỂ DỤC CÔNG VIÊN THỦ ĐỨC", "Gõ luân phiên [A] (Chân Trái) ↔ [D] (Chân Phải) khi vòng nhịp chạm tâm · 16 nhịp");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Seamless 2-tile Parallax Scrolling Park Background!
            var aImg = UiFactory.CreatePanel("ParkParallaxA", stage, Color.white, parkBgSp, false);
            aImg.type = Image.Type.Simple;
            bgTileA = aImg.rectTransform;
            bgTileA.anchorMin = bgTileA.anchorMax = bgTileA.pivot = new Vector2(0f, 0.5f);
            bgTileA.sizeDelta = new Vector2(880f, 495f);
            bgTileA.anchoredPosition = Vector2.zero;

            var bImg = UiFactory.CreatePanel("ParkParallaxB", stage, Color.white, parkBgSp, false);
            bImg.type = Image.Type.Simple;
            bgTileB = bImg.rectTransform;
            bgTileB.anchorMin = bgTileB.anchorMax = bgTileB.pivot = new Vector2(0f, 0.5f);
            bgTileB.sizeDelta = new Vector2(880f, 495f);
            bgTileB.anchoredPosition = new Vector2(880f, 0f);

            // Ground shadow under runner on the terracotta track
            var shImg = UiFactory.CreatePanel("RunnerShadow", stage, new Color(0.08f, 0.06f, 0.04f, 0.45f), shadowSp, false);
            shImg.rectTransform.anchorMin = shImg.rectTransform.anchorMax = new Vector2(0.32f, 0.12f);
            shImg.rectTransform.sizeDelta = new Vector2(88f, 28f);

            // Player's ACTUAL 32-bit character layered sprite running on the jogging lane!
            var runnerGo = new GameObject("RunnerCharacterRoot", typeof(RectTransform));
            runnerGo.transform.SetParent(stage, false);
            runnerRoot = runnerGo.GetComponent<RectTransform>();
            runnerRoot.anchorMin = runnerRoot.anchorMax = new Vector2(0.32f, 0.12f);
            runnerRoot.pivot = new Vector2(0.5f, 0f);
            runnerRoot.sizeDelta = new Vector2(138f, 152f);

            runnerOutfitImg = CreateRunnerLayer("Outfit", runnerRoot);
            runnerHairImg = CreateRunnerLayer("Hair", runnerRoot);
            runnerEyesImg = CreateRunnerLayer("Eyes", runnerRoot);

            joggingBuddyAvatar = UiLayeredCharacterAvatar.Create(stage, "ParkJoggingBuddy", new Vector2(104f, 116f), shadowSp);
            var jbRt = joggingBuddyAvatar.GetComponent<RectTransform>();
            jbRt.anchorMin = jbRt.anchorMax = new Vector2(0.15f, 0.16f);
            jbRt.anchoredPosition = Vector2.zero;

            sweatDropText = UiFactory.CreateText("SweatFX", stage, "💧",
                displayBold, 22f, new Color(0.52f, 0.88f, 1f, 0f), TextAlignmentOptions.Center);
            sweatDropText.rectTransform.anchorMin = sweatDropText.rectTransform.anchorMax = new Vector2(0.36f, 0.42f);
            sweatDropText.rectTransform.sizeDelta = new Vector2(60f, 36f);

            // Target Rhythm Ring + Contracting Heartbeat Pulse Ring right in front of the runner!
            targetRingImg = UiFactory.CreatePanel("TargetRhythmCore", stage, new Color(0.24f, 0.86f, 0.46f, 0.88f), ringSp, false);
            targetRingImg.rectTransform.anchorMin = targetRingImg.rectTransform.anchorMax = new Vector2(0.64f, 0.45f);
            targetRingImg.rectTransform.sizeDelta = new Vector2(92f, 92f);

            pulseRingImg = UiFactory.CreatePanel("ContractingPulseRing", stage, new Color(1f, 0.90f, 0.34f, 0.95f), ringSp, false);
            pulseRingRect = pulseRingImg.rectTransform;
            pulseRingRect.anchorMin = pulseRingRect.anchorMax = new Vector2(0.64f, 0.45f);
            pulseRingRect.sizeDelta = new Vector2(210f, 210f);

            // Center Judgement Popup inside target ring
            judgementText = UiFactory.CreateText("Judgement", stage, "",
                displayBold, 26f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            judgementText.rectTransform.anchorMin = judgementText.rectTransform.anchorMax = new Vector2(0.64f, 0.67f);
            judgementText.rectTransform.sizeDelta = new Vector2(300f, 44f);
            var jShadow = judgementText.gameObject.AddComponent<Shadow>();
            jShadow.effectColor = new Color(0.14f, 0.09f, 0.04f, 0.92f);
            jShadow.effectDistance = new Vector2(2f, -2f);

            // Tactile Left [A] & Right [D] Foot Pedals below the rhythm ring
            leftPedalBtn = UiFactory.CreateCozyButton("PedalLeftA", stage, "[A] CHÂN TRÁI",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out leftPedalTxt, 15f, 1.4f, true);
            leftPedalImg = leftPedalBtn.GetComponent<Image>();
            var lpRt = leftPedalBtn.GetComponent<RectTransform>();
            lpRt.anchorMin = lpRt.anchorMax = new Vector2(0.54f, 0.17f);
            lpRt.sizeDelta = new Vector2(168f, 48f);
            leftPedalBtn.onClick.AddListener(() => HandleFootStep(isLeft: true));

            rightPedalBtn = UiFactory.CreateCozyButton("PedalRightD", stage, "[D] CHÂN PHẢI",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out rightPedalTxt, 15f, 1.4f, true);
            rightPedalImg = rightPedalBtn.GetComponent<Image>();
            var rpRt = rightPedalBtn.GetComponent<RectTransform>();
            rpRt.anchorMin = rpRt.anchorMax = new Vector2(0.75f, 0.17f);
            rpRt.sizeDelta = new Vector2(168f, 48f);
            rightPedalBtn.onClick.AddListener(() => HandleFootStep(isLeft: false));

            // Top compact HUD chips (BPM & Beat Progress)
            var bpmPill = UiFactory.CreatePanel("BpmPill", stage, new Color(0.14f, 0.16f, 0.22f, 0.84f), roundedSp, false);
            bpmPill.rectTransform.anchorMin = bpmPill.rectTransform.anchorMax = bpmPill.rectTransform.pivot = new Vector2(0f, 1f);
            bpmPill.rectTransform.anchoredPosition = new Vector2(16f, -14f);
            bpmPill.rectTransform.sizeDelta = new Vector2(246f, 34f);
            bpmChipText = UiFactory.CreateText("BpmText", bpmPill.transform, "♥ 90 BPM · Pha 1: Khởi động",
                bodyBold, 13.5f, new Color(1f, 0.84f, 0.42f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(bpmChipText.rectTransform, 8f, 2f, 8f, 2f);

            var progPill = UiFactory.CreatePanel("ProgPill", stage, new Color(0.14f, 0.16f, 0.22f, 0.84f), roundedSp, false);
            progPill.rectTransform.anchorMin = progPill.rectTransform.anchorMax = progPill.rectTransform.pivot = new Vector2(1f, 1f);
            progPill.rectTransform.anchoredPosition = new Vector2(-16f, -14f);
            progPill.rectTransform.sizeDelta = new Vector2(228f, 34f);
            progressChipText = UiFactory.CreateText("ProgText", progPill.transform, "Nhịp 0/16 · Đúng 0 (Cần 11)",
                bodyBold, 13.5f, new Color(0.76f, 0.96f, 0.78f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(progressChipText.rectTransform, 8f, 2f, 8f, 2f);
        }

        static Image CreateRunnerLayer(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            UiFactory.StretchFill(rt);
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        void SyncPlayerRunnerSprites()
        {
            if (appearanceCatalog == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            var prof = slot != null ? slot.profile : new PlayerProfile
            {
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN
            };

            var skin = appearanceCatalog.FindSkin(prof.skinId);
            bool isTan = skin != null && skin.isTan;
            var outfit = appearanceCatalog.FindOutfit(prof.outfitId);
            var hair = appearanceCatalog.FindHair(prof.hairId, prof.gender);
            var eye = appearanceCatalog.FindEye(prof.eyeId);

            runOutfitFrames = outfit != null ? outfit.GetForSkin(isTan)?.side : null;
            runHairFrames = hair != null ? hair.GetForSkin(isTan)?.side : null;
            runEyesFrames = eye != null ? eye.overlay?.side : null;
            ApplyRunnerFrame(0);

            joggingBuddyAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Bạn chạy bộ",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_LONG,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_RED_POLO
            }, appearanceCatalog);
            joggingBuddyAvatar?.SetFacing(2, false, 0);
        }

        void ApplyRunnerFrame(int frame)
        {
            int idx = ((frame % 4) + 4) % 4;
            if (runnerOutfitImg != null && runOutfitFrames != null && idx < runOutfitFrames.Length)
                runnerOutfitImg.sprite = runOutfitFrames[idx];
            if (runnerHairImg != null && runHairFrames != null && idx < runHairFrames.Length)
                runnerHairImg.sprite = runHairFrames[idx];
            if (runnerEyesImg != null && runEyesFrames != null && idx < runEyesFrames.Length)
            {
                runnerEyesImg.sprite = runEyesFrames[idx];
                runnerEyesImg.enabled = runEyesFrames[idx] != null;
            }
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SyncPlayerRunnerSprites();
            playing = false;
            waitingResult = false;
            currentBeat = 0;
            hitCount = 0;
            perfectCount = 0;
            expectLeftFoot = true;
            beatResolved = false;
            beatInterval = 60f / 90f; // 90 BPM Phase 1
            beatTimer = 0f;
            judgementTimer = 0f;
            sweatTimer = 0f;
            judgementText.text = "";
            RefreshHudAndPedals();

            shell.ShowIntro(
                "TẬP THỂ DỤC CÔNG VIÊN THỦ ĐỨC",
                "Chạy bền <b>16 nhịp</b> qua 2 pha: <i>Khởi động 90 BPM</i> → <i>Nước rút 115 BPM</i>.\n" +
                "• Bấm luân phiên <b>[A] Chân Trái ↔ [D] Chân Phải</b> đúng lúc vòng vàng co chạm vòng xanh.\n" +
                "• Đạt từ <b>11/16 nhịp đúng</b> nhận ngay <b>+70 Xu</b> và <b>+5 Max Thể lực vĩnh viễn</b>!",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            beatTimer = 0f;
            beatResolved = false;
            RefreshHudAndPedals();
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

            // Gentle ambient scroll even during intro; crisp running speed during gameplay!
            float scrollSpeed = playing ? (currentBeat >= Phase1Beats ? 290f : 205f) : 45f;
            bgScrollX = (bgScrollX + scrollSpeed * dt) % 880f;
            if (bgTileA != null) bgTileA.anchoredPosition = new Vector2(-bgScrollX, 0f);
            if (bgTileB != null) bgTileB.anchoredPosition = new Vector2(880f - bgScrollX, 0f);

            if (judgementTimer > 0f)
            {
                judgementTimer -= dt;
                if (judgementTimer <= 0f) judgementText.text = "";
            }
            if (sweatTimer > 0f && sweatDropText != null)
            {
                sweatTimer -= dt;
                float t = 1f - Mathf.Clamp01(sweatTimer / 0.55f);
                sweatDropText.rectTransform.anchoredPosition = new Vector2(-t * 28f, t * 24f);
                sweatDropText.color = new Color(0.56f, 0.90f, 1f, 1f - t);
            }

            if (!playing || waitingResult) return;

            // Runner stride bounce animation
            strideBobTimer += dt * (currentBeat >= Phase1Beats ? 10.5f : 7.5f);
            if (runnerRoot != null)
            {
                float hop = Mathf.Abs(Mathf.Sin(strideBobTimer)) * 11f;
                runnerRoot.anchoredPosition = new Vector2(0f, hop);
            }
            joggingBuddyAvatar?.TickWalk(dt, currentBeat >= Phase1Beats ? 10.5f : 7.5f);

            beatTimer += dt;
            float norm = Mathf.Clamp01(beatTimer / beatInterval);
            // Ring contracts from 230px down to 76px (target core is 92px at norm ≈ 0.85)
            float ringSize = Mathf.Lerp(235f, 70f, norm);
            pulseRingRect.sizeDelta = new Vector2(ringSize, ringSize);
            float closeness = 1f - Mathf.Clamp01(Mathf.Abs(norm - 0.85f) / 0.25f);
            pulseRingImg.color = Color.Lerp(new Color(1f, 0.86f, 0.34f, 0.88f), new Color(0.45f, 1f, 0.55f, 1f), closeness);

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                HandleFootStep(isLeft: true);
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                HandleFootStep(isLeft: false);

            // Missed beat if timer runs past the window without pressing
            if (beatTimer >= beatInterval * 1.12f)
            {
                if (!beatResolved)
                {
                    ShowJudgement("MISS! Hụt nhịp", new Color(1f, 0.44f, 0.38f, 1f));
                    shell.TriggerShake(5f, 0.14f);
                }
                AdvanceBeat();
            }
        }

        void HandleFootStep(bool isLeft)
        {
            if (!playing || waitingResult || beatResolved) return;

            beatResolved = true;
            if (isLeft != expectLeftFoot)
            {
                ShowJudgement("VẤP CHÂN! Sai phím", new Color(1f, 0.42f, 0.36f, 1f));
                shell.TriggerShake(7f, 0.18f);
                AdvanceBeat();
                return;
            }

            float norm = beatTimer / beatInterval;
            float delta = Mathf.Abs(norm - 0.85f);

            runFrameIndex = (runFrameIndex + 1) % 4;
            ApplyRunnerFrame(runFrameIndex);
            sweatTimer = 0.55f;

            if (delta <= 0.11f)
            {
                hitCount++;
                perfectCount++;
                ShowJudgement("PERFECT! ★", new Color(1f, 0.90f, 0.24f, 1f));
            }
            else if (delta <= 0.24f)
            {
                hitCount++;
                ShowJudgement("GOOD!", new Color(0.48f, 0.98f, 0.56f, 1f));
            }
            else
            {
                ShowJudgement(norm < 0.85f ? "HƠI SỚM!" : "HƠI TRỄ!", new Color(1f, 0.62f, 0.32f, 1f));
                shell.TriggerShake(4f, 0.12f);
            }

            AdvanceBeat();
        }

        void AdvanceBeat()
        {
            currentBeat++;
            if (currentBeat >= TotalBeats)
            {
                FinishMinigame();
                return;
            }

            expectLeftFoot = !expectLeftFoot;
            beatResolved = false;
            beatTimer = 0f;
            beatInterval = currentBeat >= Phase1Beats ? (60f / 115f) : (60f / 90f);
            RefreshHudAndPedals();
        }

        void FinishMinigame()
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;
            bool won = hitCount >= RequiredHits;
            int pct = Mathf.RoundToInt(hitCount * 100f / TotalBeats);

            if (won)
            {
                string rank = perfectCount >= 11 ? "RANK S" : (hitCount >= 14 ? "RANK A" : "RANK B");
                Color rCol = perfectCount >= 11 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Hoàn thành buổi chạy công viên ({hitCount}/{TotalBeats} nhịp đúng · {pct}%)!");

                shell.ShowResult(rank, rCol, "THỂ LỰC TĂNG VƯỢT TRỘI!",
                    $"Đúng nhịp: <b>{hitCount}/{TotalBeats} ({pct}%)</b> · Perfect: <b>{perfectCount}</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardMaxStaminaBonus:0} Max Thể lực vĩnh viễn!</b>",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, $"Chạy hụt nhịp ({hitCount}/{TotalBeats}, cần {RequiredHits}).");
                shell.ShowResult("HỤT HƠI", new Color(0.56f, 0.30f, 0.24f, 1f), "CHƯA ĐỦ NHỊP CHẠY!",
                    $"Đúng nhịp: <b>{hitCount}/{TotalBeats} ({pct}%)</b> — cần tối thiểu {RequiredHits}/{TotalBeats}.\nThở đều rồi chạy lại nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void RefreshHudAndPedals()
        {
            bool phase2 = currentBeat >= Phase1Beats;
            if (bpmChipText != null)
            {
                bpmChipText.text = phase2 ? "♥ 115 BPM · Pha 2: NƯỚC RÚT!" : "♥ 90 BPM · Pha 1: Khởi động";
                bpmChipText.color = phase2 ? new Color(1f, 0.55f, 0.36f, 1f) : new Color(1f, 0.86f, 0.44f, 1f);
            }
            if (progressChipText != null)
                progressChipText.text = $"Nhịp {Mathf.Min(currentBeat + 1, TotalBeats)}/{TotalBeats} · Đúng {hitCount} (Cần {RequiredHits})";

            Color activeCol = new Color(0.52f, 0.96f, 0.54f, 1f);
            Color idleCol = new Color(0.84f, 0.78f, 0.68f, 0.85f);
            if (leftPedalImg != null) leftPedalImg.color = expectLeftFoot ? activeCol : idleCol;
            if (rightPedalImg != null) rightPedalImg.color = !expectLeftFoot ? activeCol : idleCol;
            if (leftPedalBtn != null) leftPedalBtn.transform.localScale = Vector3.one * (expectLeftFoot ? 1.07f : 0.96f);
            if (rightPedalBtn != null) rightPedalBtn.transform.localScale = Vector3.one * (!expectLeftFoot ? 1.07f : 0.96f);
        }

        void ShowJudgement(string msg, Color col)
        {
            if (judgementText == null) return;
            judgementText.text = msg;
            judgementText.color = col;
            judgementTimer = 0.58f;
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            if (shell != null) shell.HideAll();
        }
    }
}
