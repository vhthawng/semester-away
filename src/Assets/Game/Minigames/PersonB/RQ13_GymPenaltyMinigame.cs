using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-13: Nhà Thể Dục KHTN — Đá Penalty (5 lượt, chọn 1 trong 5 hồng tâm khung thành + thanh Lực sút Cozy Wood, không đồng hồ đếm ngược).
    /// </summary>
    public sealed class RQ13_GymPenaltyMinigame : MinigameBase
    {
        enum Phase { Intro, AimAndPower, BallFlight, RoundPause, Result }
        Phase phase = Phase.Intro;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        TextMeshProUGUI scoreHudText;
        TextMeshProUGUI feedbackText;
        Button shootButton;
        TextMeshProUGUI shootBtnLabel;

        RectTransform courtRoot;
        RectTransform powerCursorRt;
        RectTransform ballRt;
        UiLayeredCharacterAvatar strikerAvatar;
        UiLayeredCharacterAvatar keeperAvatar;
        RectTransform strikerRt;
        RectTransform keeperRt;

        readonly Button[] aimButtons = new Button[5];
        readonly Image[] aimRingImages = new Image[5];
        readonly Vector2[] aimAnchors =
        {
            new Vector2(0.365f, 0.72f), // 0: Góc cao trái
            new Vector2(0.365f, 0.54f), // 1: Góc thấp trái
            new Vector2(0.500f, 0.64f), // 2: Chính giữa
            new Vector2(0.635f, 0.72f), // 3: Góc cao phải
            new Vector2(0.635f, 0.54f), // 4: Góc thấp phải
        };

        const int TotalShots = 5;
        const float SweetSpotMin = 0.54f;
        const float SweetSpotMax = 0.80f;
        const float OverHitThreshold = 0.86f;

        int selectedAim = 3; // Default top-right
        int shotIndex;
        int goalsScored;
        float powerVal;
        float powerDir = 1f;
        float powerSpeed = 1.45f;

        Vector2 ballStartAnchor = new Vector2(0.50f, 0.16f);
        Vector2 ballEndAnchor;
        Vector2 keeperBaseAnchor = new Vector2(0.50f, 0.49f);
        Vector2 keeperDiveAnchor;
        int keeperDiveDir;
        bool keeperHighDive;
        float flightTimer;
        const float FlightDuration = 0.42f;
        bool roundGoalScored;
        string roundOutcomeMsg = "";
        float roundPauseUntil;

        public void BuildStage(
            Transform canvasTransform,
            TMP_FontAsset displayBold,
            TMP_FontAsset bodyFont,
            TMP_FontAsset bodyBold,
            Sprite modalFrameSp,
            Sprite sectionBoxSp,
            Sprite woodBtnSp,
            Sprite greenBtnSp,
            Sprite roundedSp,
            CharacterAppearanceCatalog catalog)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(
                canvasTransform, "RQ13_GymPenaltyStage",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp,
                new Vector2(900f, 560f));
            shell.SetHeader("NHÀ THỂ DỤC KHTN — ĐÁ PENALTY",
                "Chọn 1 trong 5 điểm ngắm [1-5 / Click] · Canh Lực sút vào vùng xanh rồi bấm [Space / SÚT BÓNG!]");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // 1. Gymnasium futsal court backdrop
            var courtGo = new GameObject("GymCourtStage", typeof(RectTransform));
            courtGo.transform.SetParent(stage, false);
            courtRoot = courtGo.GetComponent<RectTransform>();
            courtRoot.anchorMin = new Vector2(0.02f, 0.16f);
            courtRoot.anchorMax = new Vector2(0.98f, 0.96f);
            courtRoot.offsetMin = Vector2.zero;
            courtRoot.offsetMax = Vector2.zero;

            var courtSp = Resources.Load<Sprite>("Minigames/Gym/gym-penalty-court");
            var courtImg = courtGo.AddComponent<Image>();
            courtImg.sprite = courtSp;
            courtImg.color = courtSp != null ? Color.white : new Color(0.24f, 0.56f, 0.30f, 1f);
            courtImg.preserveAspect = false;

            // Top score pill inside court
            var scorePill = UiFactory.CreatePanel("ScoreHudPill", courtRoot, new Color(0.11f, 0.14f, 0.18f, 0.88f), roundedSp, false);
            scorePill.rectTransform.anchorMin = new Vector2(0.35f, 0.90f);
            scorePill.rectTransform.anchorMax = new Vector2(0.65f, 0.985f);
            scorePill.rectTransform.offsetMin = Vector2.zero;
            scorePill.rectTransform.offsetMax = Vector2.zero;
            scoreHudText = UiFactory.CreateText("ScoreHudText", scorePill.transform,
                "Bàn thắng: 0/5 · Lượt 1/5", bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(scoreHudText.rectTransform, 6f, 2f, 6f, 2f);

            // 2. Five clickable aim reticles inside the goal
            for (int i = 0; i < 5; i++)
            {
                int captured = i;
                var retGo = new GameObject($"AimReticle_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                retGo.transform.SetParent(courtRoot, false);
                var rt = retGo.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = aimAnchors[i];
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(46f, 46f);

                var ringImg = retGo.GetComponent<Image>();
                ringImg.sprite = roundedSp;
                ringImg.color = new Color(0.75f, 0.94f, 1f, 0.42f);

                var inner = UiFactory.CreatePanel($"AimCore_{i}", retGo.transform, new Color(1f, 1f, 1f, 0.25f), roundedSp, false);
                UiFactory.StretchFill(inner.rectTransform, 12f, 12f, 12f, 12f);

                var numTxt = UiFactory.CreateText($"AimNum_{i}", retGo.transform, $"{i + 1}",
                    bodyBold, 12.5f, Color.white, TextAlignmentOptions.Center);
                UiFactory.StretchFill(numTxt.rectTransform);

                var btn = retGo.GetComponent<Button>();
                btn.onClick.AddListener(() => SelectAim(captured));
                aimButtons[i] = btn;
                aimRingImages[i] = ringImg;
            }

            // 3. Goalkeeper (in-code orange/red jersey avatar)
            keeperAvatar = UiLayeredCharacterAvatar.Create(courtRoot, "GymGoalkeeper", new Vector2(76f, 88f));
            keeperRt = keeperAvatar.GetComponent<RectTransform>();
            keeperRt.anchorMin = keeperRt.anchorMax = keeperBaseAnchor;
            keeperRt.pivot = new Vector2(0.5f, 0f);
            keeperRt.anchoredPosition = Vector2.zero;
            keeperAvatar.ApplyProfile(new PlayerProfile
            {
                playerName = "Thủ môn",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_RED_POLO
            }, appearanceCatalog);
            keeperAvatar.SetFacing(0, false, 0);

            // 4. Soccer ball
            var ballGo = new GameObject("PenaltySoccerBall", typeof(RectTransform), typeof(Image));
            ballGo.transform.SetParent(courtRoot, false);
            ballRt = ballGo.GetComponent<RectTransform>();
            ballRt.anchorMin = ballRt.anchorMax = ballStartAnchor;
            ballRt.pivot = new Vector2(0.5f, 0.5f);
            ballRt.sizeDelta = new Vector2(28f, 28f);
            var ballImg = ballGo.GetComponent<Image>();
            var ballSp = Resources.Load<Sprite>("Minigames/Gym/soccer-ball-32bit");
            ballImg.sprite = ballSp;
            ballImg.color = ballSp != null ? Color.white : Color.white;
            ballImg.preserveAspect = true;

            // 5. Player striker at penalty spot
            strikerAvatar = UiLayeredCharacterAvatar.Create(courtRoot, "GymStriker", new Vector2(88f, 102f));
            strikerRt = strikerAvatar.GetComponent<RectTransform>();
            strikerRt.anchorMin = strikerRt.anchorMax = new Vector2(0.44f, 0.08f);
            strikerRt.pivot = new Vector2(0.5f, 0f);
            strikerRt.anchoredPosition = Vector2.zero;

            // Feedback banner above bottom bar
            feedbackText = UiFactory.CreateText("PenaltyFeedback", courtRoot,
                "Chọn điểm ngắm (1-5) rồi canh Lực sút vào vùng xanh!",
                bodyBold, 14f, Color.white, TextAlignmentOptions.Center);
            feedbackText.rectTransform.anchorMin = new Vector2(0.10f, 0.01f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.90f, 0.08f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;

            // 6. Bottom Cozy Wood control bar: "Lực sút" meter + "SÚT BÓNG!" button
            var barPanel = UiFactory.CreatePanel("PowerControlBar", stage, new Color(0.32f, 0.20f, 0.11f, 0.96f), roundedSp, false);
            barPanel.rectTransform.anchorMin = new Vector2(0.02f, 0.02f);
            barPanel.rectTransform.anchorMax = new Vector2(0.98f, 0.145f);
            barPanel.rectTransform.offsetMin = Vector2.zero;
            barPanel.rectTransform.offsetMax = Vector2.zero;

            var powerLbl = UiFactory.CreateText("PowerLabel", barPanel.transform, "Lực sút",
                displayBold, 15.5f, UiTheme.BannerGold, TextAlignmentOptions.Right);
            powerLbl.rectTransform.anchorMin = new Vector2(0.02f, 0.15f);
            powerLbl.rectTransform.anchorMax = new Vector2(0.14f, 0.85f);
            powerLbl.rectTransform.offsetMin = Vector2.zero;
            powerLbl.rectTransform.offsetMax = Vector2.zero;

            var meterTrack = UiFactory.CreatePanel("PowerMeterTrack", barPanel.transform, new Color(0.14f, 0.10f, 0.07f, 1f), roundedSp, false);
            meterTrack.rectTransform.anchorMin = new Vector2(0.16f, 0.26f);
            meterTrack.rectTransform.anchorMax = new Vector2(0.75f, 0.74f);
            meterTrack.rectTransform.offsetMin = Vector2.zero;
            meterTrack.rectTransform.offsetMax = Vector2.zero;

            // Color zones inside track: yellow-orange (0..0.54), green sweet spot (0.54..0.80), red over-hit (0.80..1.0)
            var zoneLow = UiFactory.CreatePanel("ZoneLow", meterTrack.transform, new Color(0.86f, 0.64f, 0.20f, 1f), null, false);
            zoneLow.rectTransform.anchorMin = new Vector2(0.01f, 0.14f);
            zoneLow.rectTransform.anchorMax = new Vector2(SweetSpotMin, 0.86f);
            zoneLow.rectTransform.offsetMin = Vector2.zero;
            zoneLow.rectTransform.offsetMax = Vector2.zero;

            var zoneSweet = UiFactory.CreatePanel("ZoneSweet", meterTrack.transform, new Color(0.24f, 0.76f, 0.30f, 1f), null, false);
            zoneSweet.rectTransform.anchorMin = new Vector2(SweetSpotMin, 0.14f);
            zoneSweet.rectTransform.anchorMax = new Vector2(SweetSpotMax, 0.86f);
            zoneSweet.rectTransform.offsetMin = Vector2.zero;
            zoneSweet.rectTransform.offsetMax = Vector2.zero;

            var zoneRed = UiFactory.CreatePanel("ZoneOver", meterTrack.transform, new Color(0.82f, 0.24f, 0.18f, 1f), null, false);
            zoneRed.rectTransform.anchorMin = new Vector2(SweetSpotMax, 0.14f);
            zoneRed.rectTransform.anchorMax = new Vector2(0.99f, 0.86f);
            zoneRed.rectTransform.offsetMin = Vector2.zero;
            zoneRed.rectTransform.offsetMax = Vector2.zero;

            var cursorGo = new GameObject("PowerCursor", typeof(RectTransform), typeof(Image));
            cursorGo.transform.SetParent(meterTrack.transform, false);
            powerCursorRt = cursorGo.GetComponent<RectTransform>();
            powerCursorRt.anchorMin = new Vector2(0.5f, 0f);
            powerCursorRt.anchorMax = new Vector2(0.5f, 1f);
            powerCursorRt.sizeDelta = new Vector2(8f, 8f);
            cursorGo.GetComponent<Image>().color = Color.white;

            shootButton = UiFactory.CreateCozyButton("BtnShootBall", barPanel.transform, "SÚT BÓNG!",
                displayBold, greenBtnSp, UiTheme.InkOnDark, out shootBtnLabel, 15.5f, 1.3f, true);
            var sbRt = shootButton.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.775f, 0.14f);
            sbRt.anchorMax = new Vector2(0.98f, 0.86f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;
            shootButton.onClick.AddListener(HandleShootPressed);

            shell.HideAll();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            strikerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            strikerAvatar?.SetFacing(1, false, 0);
            strikerAvatar?.ResetIdle();
            keeperAvatar?.SetFacing(0, false, 0);
            keeperAvatar?.ResetIdle();

            shotIndex = 0;
            goalsScored = 0;
            selectedAim = 3;
            powerVal = 0.25f;
            powerDir = 1f;
            phase = Phase.Intro;

            ResetPositions();
            SelectAim(selectedAim);
            RefreshScoreHud();

            shell.ShowIntro(
                "NHÀ THỂ DỤC KHTN — ĐÁ PENALTY",
                "• <b>5 lượt sút</b> vào khung thành (không đếm ngược thời gian).\n" +
                "• Chọn 1 trong <b>5 điểm ngắm</b> (phím <b>1–5</b> hoặc Click).\n" +
                "• Canh thanh <b>Lực sút</b> vào vùng <b>xanh lá</b> rồi bấm <b>[Space] / SÚT BÓNG!</b>. Ghi từ <b>3/5 bàn</b> để thắng lớn!",
                BeginAimPhase);
        }

        public void BeginAimForTesting()
        {
            if (!IsRunning) return;
            BeginAimPhase();
        }

        void BeginAimPhase()
        {
            shell.HideIntro();
            phase = Phase.AimAndPower;
            powerSpeed = 1.35f + shotIndex * 0.14f;
            ResetPositions();
            RefreshScoreHud();
            if (shootButton != null) shootButton.interactable = true;
            if (feedbackText != null)
            {
                feedbackText.text = $"Lượt {shotIndex + 1}/{TotalShots}: Chọn điểm ngắm (1-5) và canh lực sút!";
                feedbackText.color = Color.white;
            }
        }

        void ResetPositions()
        {
            if (ballRt != null)
            {
                ballRt.anchorMin = ballRt.anchorMax = ballStartAnchor;
                ballRt.anchoredPosition = Vector2.zero;
                ballRt.localScale = Vector3.one;
            }
            if (keeperRt != null)
            {
                keeperRt.anchorMin = keeperRt.anchorMax = keeperBaseAnchor;
                keeperRt.anchoredPosition = Vector2.zero;
                keeperRt.localRotation = Quaternion.identity;
            }
            keeperAvatar?.SetFacing(0, false, 0);
            keeperAvatar?.ResetIdle();
        }

        void SelectAim(int index)
        {
            selectedAim = Mathf.Clamp(index, 0, 4);
            for (int i = 0; i < 5; i++)
            {
                if (aimRingImages[i] == null) continue;
                bool sel = i == selectedAim;
                aimRingImages[i].color = sel
                    ? new Color(0.32f, 0.96f, 0.44f, 0.92f)
                    : new Color(0.75f, 0.94f, 1f, 0.42f);
                aimRingImages[i].rectTransform.localScale = sel ? Vector3.one * 1.15f : Vector3.one;
            }
        }

        void RefreshScoreHud()
        {
            if (scoreHudText != null)
                scoreHudText.text = $"Bàn thắng: {goalsScored}/{TotalShots} · Lượt {Mathf.Min(shotIndex + 1, TotalShots)}/{TotalShots}";
        }

        void HandleShootPressed()
        {
            if (phase != Phase.AimAndPower) return;
            phase = Phase.BallFlight;
            if (shootButton != null) shootButton.interactable = false;
            flightTimer = 0f;

            bool sweetSpot = powerVal >= SweetSpotMin && powerVal <= SweetSpotMax;
            bool overHit = powerVal > OverHitThreshold;

            int keeperChoice = Random.Range(0, 5);
            float kx = aimAnchors[keeperChoice].x;
            keeperDiveDir = kx < 0.45f ? -1 : (kx > 0.55f ? 1 : 0);
            keeperHighDive = aimAnchors[keeperChoice].y > 0.65f;
            keeperDiveAnchor = new Vector2(
                keeperDiveDir < 0 ? 0.37f : (keeperDiveDir > 0 ? 0.63f : 0.50f),
                keeperHighDive ? 0.55f : 0.48f);
            keeperAvatar?.SetFacing(keeperDiveDir == 0 ? 0 : 2, keeperDiveDir < 0, 1);

            if (overHit)
            {
                roundGoalScored = false;
                ballEndAnchor = new Vector2(aimAnchors[selectedAim].x, 0.88f); // Over crossbar
                roundOutcomeMsg = "Lực quá mạnh — bóng vọt xà ngang!";
            }
            else if (keeperChoice == selectedAim && !sweetSpot)
            {
                roundGoalScored = false;
                ballEndAnchor = aimAnchors[selectedAim];
                roundOutcomeMsg = "Thủ môn đoán đúng hướng và cản phá!";
            }
            else if (!sweetSpot && powerVal < 0.30f && keeperChoice != 2)
            {
                roundGoalScored = false;
                ballEndAnchor = new Vector2(aimAnchors[selectedAim].x, 0.48f);
                roundOutcomeMsg = "Sút hơi nhẹ — thủ môn bắt gọn bóng!";
            }
            else
            {
                roundGoalScored = true;
                goalsScored++;
                ballEndAnchor = aimAnchors[selectedAim];
                roundOutcomeMsg = sweetSpot
                    ? "SIÊU PHẨM! Cú sút găm thẳng vào góc lưới!"
                    : "VÀO! Bóng lăn qua tầm với của thủ môn!";
            }

            MinigameAudioController.EnsureInstance()?.PlayPop();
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

            if (phase == Phase.AimAndPower)
            {
                powerVal += powerDir * powerSpeed * dt;
                if (powerVal >= 1f) { powerVal = 1f; powerDir = -1f; }
                else if (powerVal <= 0f) { powerVal = 0f; powerDir = 1f; }

                if (powerCursorRt != null)
                {
                    powerCursorRt.anchorMin = new Vector2(powerVal, 0f);
                    powerCursorRt.anchorMax = new Vector2(powerVal, 1f);
                }

                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) SelectAim(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) SelectAim(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) SelectAim(2);
                else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) SelectAim(3);
                else if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) SelectAim(4);
                else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E)) HandleShootPressed();
            }
            else if (phase == Phase.BallFlight)
            {
                flightTimer += dt;
                float t = Mathf.Clamp01(flightTimer / FlightDuration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);

                if (ballRt != null)
                {
                    Vector2 cur = Vector2.Lerp(ballStartAnchor, ballEndAnchor, ease);
                    cur.y += Mathf.Sin(t * Mathf.PI) * 0.08f;
                    ballRt.anchorMin = ballRt.anchorMax = cur;
                    ballRt.localScale = Vector3.one * Mathf.Lerp(1f, 0.58f, ease);
                }

                if (keeperRt != null)
                {
                    Vector2 kCur = Vector2.Lerp(keeperBaseAnchor, keeperDiveAnchor, ease);
                    kCur.y += Mathf.Sin(t * Mathf.PI) * (keeperHighDive || keeperDiveDir == 0 ? 0.08f : 0.04f);
                    keeperRt.anchorMin = keeperRt.anchorMax = kCur;
                    float diveAngle = -keeperDiveDir * 72f * ease;
                    keeperRt.localRotation = Quaternion.Euler(0f, 0f, diveAngle);
                }

                if (t >= 1f)
                {
                    phase = Phase.RoundPause;
                    roundPauseUntil = Time.unscaledTime + 1.05f;
                    RefreshScoreHud();

                    if (roundGoalScored)
                    {
                        MinigameAudioController.EnsureInstance()?.PlaySuccess();
                        shell?.TriggerShake(7f, 0.20f);
                        strikerAvatar?.ShowSpeechTag("Vào rồi!!", uiBodyBold, new Color(0.14f, 0.42f, 0.22f, 0.96f), 1.0f, 0f);
                        keeperAvatar?.ShowSpeechTag("Sút hiểm quá!", uiBodyBold, new Color(0.14f, 0.22f, 0.36f, 0.96f), 1.0f, 0f);
                        if (feedbackText != null)
                        {
                            feedbackText.text = roundOutcomeMsg;
                            feedbackText.color = new Color(0.56f, 1f, 0.64f, 1f);
                        }
                    }
                    else
                    {
                        MinigameAudioController.EnsureInstance()?.PlayFail();
                        keeperAvatar?.ShowSpeechTag("Bắt bài nhé!", uiBodyBold, new Color(0.14f, 0.22f, 0.36f, 0.96f), 1.0f, 0f);
                        if (feedbackText != null)
                        {
                            feedbackText.text = roundOutcomeMsg;
                            feedbackText.color = new Color(1f, 0.64f, 0.58f, 1f);
                        }
                    }
                }
            }
            else if (phase == Phase.RoundPause && Time.unscaledTime >= roundPauseUntil)
            {
                shotIndex++;
                if (shotIndex >= TotalShots)
                    FinishPenaltySession();
                else
                    BeginAimPhase();
            }
        }

        void FinishPenaltySession()
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            bool won = goalsScored >= 3;

            if (won)
            {
                int bonusCoins = (goalsScored - 2) * 15;
                float bonusSanity = goalsScored * 2f;
                var result = MinigameResult.Success(q.questId,
                    $"Ghi {goalsScored}/{TotalShots} bàn tại Nhà Thể Dục KHTN! +{q.rewardCoins + bonusCoins} Xu, +{q.rewardSanity + bonusSanity:0} Tinh thần!",
                    bonusCoins: bonusCoins,
                    bonusSanity: bonusSanity);

                shell.ShowResult("THẮNG TRẬN!", new Color(0.16f, 0.56f, 0.26f, 1f),
                    $"VUA PHÁ LƯỚI NHÀ THỂ DỤC ({goalsScored}/{TotalShots} BÀN)",
                    $"• Số bàn thắng: <b>{goalsScored}/{TotalShots}</b>\n" +
                    $"• Thưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b> · <b>+{q.rewardSanity + bonusSanity:0} Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Success(q.questId,
                    $"Ghi {goalsScored}/{TotalShots} bàn — Giao hữu vui vẻ (+25 Xu, +5 Tinh thần)!",
                    bonusCoins: -Mathf.Max(0, q.rewardCoins - 25),
                    bonusSanity: -Mathf.Max(0f, q.rewardSanity - 5f));

                shell.ShowResult("HOÀN THÀNH", new Color(0.64f, 0.42f, 0.14f, 1f),
                    $"KẾT THÚC 5 LƯỢT SÚT ({goalsScored}/{TotalShots} BÀN)",
                    $"• Cần ít nhất <b>3/{TotalShots} bàn</b> để nhận trọn thưởng.\n" +
                    $"• Giao hữu lấy tinh thần: <b>+25 Xu</b> · <b>+5 Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            strikerAvatar?.HideSpeechTag();
            keeperAvatar?.HideSpeechTag();
            if (shell != null) shell.HideAll();
        }
    }
}
