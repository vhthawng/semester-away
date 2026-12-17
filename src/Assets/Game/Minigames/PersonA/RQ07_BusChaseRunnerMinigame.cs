using System.Collections.Generic;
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
    /// RQ-07: Đón xe buýt giờ chót (10-second 3-Lane Side-Scrolling Runner).
    /// Player's actual 32-bit layered character sprints across 3 Thu Duc asphalt lanes chasing
    /// an animated VinBus 08 (with spinning 5-spoke wheels!), switching lanes (W/S or Up/Down)
    /// and jumping (Space) over pooled road barricades and rainwater puddles.
    /// Reward: +90 Xu + permanently unlocks Fast-Travel back to Dorm!
    /// </summary>
    public sealed class RQ07_BusChaseRunnerMinigame : MinigameBase
    {
        const float TotalRunDuration = 22.0f;
        const float StartBusDistance = 16.0f;  // meters ahead
        const float FailBusDistance = 28.0f;   // bus escapes out of sight
        const float CatchBusDistance = 0.0f;   // instant early win!
        const float StunDuration = 0.65f;
        const float JumpDuration = 0.56f;
        const float JumpPeakHeight = 68f;
        const float PlayerScreenX = -270f;

        // 3 road lane Y positions (anchored relative to bottom of 880x495 stage)
        static readonly float[] LaneYs = { 210f, 134f, 58f };

        sealed class ActiveObstacle
        {
            public int lane;
            public float x;
            public bool isBarricade;
            public bool hit;
            public Image visual;
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;

        RectTransform skyTileA;
        RectTransform skyTileB;
        readonly List<RectTransform> roadDashes = new List<RectTransform>(16);
        float bgScrollX;
        float roadScrollX;

        // Player's actual 32-bit layered character sprite!
        RectTransform runnerAnchor;
        RectTransform runnerSpriteRoot;
        RectTransform runnerShadowRect;
        Image runnerOutfitImg;
        Image runnerHairImg;
        Image runnerEyesImg;
        Sprite[] runOutfitFrames;
        Sprite[] runHairFrames;
        Sprite[] runEyesFrames;
        float runAnimTimer;

        // Animated VinBus 08 ahead on the right (with 2 real spinning wheels!)
        RectTransform busRoot;
        UiLayeredCharacterAvatar busDriverAvatar;
        RectTransform busRearWheel;
        RectTransform busFrontWheel;

        // Pooled road obstacles (barricades & puddles)
        RectTransform obstacleLayer;
        LightweightUiPool<Image> obstaclePool;
        readonly List<ActiveObstacle> activeObstacles = new List<ActiveObstacle>(12);
        Sprite barricadeSp;
        Sprite puddleSp;

        // Top HUD chips & Bus Distance meter
        TextMeshProUGUI timerChipText;
        TextMeshProUGUI distanceChipText;
        Image distanceBarFill;
        TextMeshProUGUI feedbackPopupText;

        bool playing;
        bool waitingResult;
        int currentLane; // 0=top, 1=mid, 2=bot
        float visualLaneY;
        float jumpTimer;
        float stunTimer;
        float timeRemaining;
        float busDistance;
        float spawnTimer;
        int obstaclesDodged;
        int hitsTaken;
        float feedbackTimer;
        MinigameResult pendingResult;

        public void BuildStage(
            Transform canvasRoot,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite parkBgSp, Sprite busBodySp, Sprite busWheelSp,
            Sprite barricadeSprite, Sprite puddleSprite, Sprite roundedSp, Sprite shadowSp)
        {
            appearanceCatalog = catalog;
            barricadeSp = barricadeSprite;
            puddleSp = puddleSprite;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ07_BusChase",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.SetHeader("Q7 · ĐÓN XE BUÝT VINBUS 08 GIỜ CHÓT", "[W/S] hoặc [↑/↓] đổi 3 làn · [Space] nhảy né vũng nước & rào chắn · Bắt kịp xe buýt trong 22 giây!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // 1. Upper scrolling Thu Duc roadside greenery & sky backdrop
            var sA = UiFactory.CreatePanel("SkyA", stage, Color.white, parkBgSp, false);
            sA.type = Image.Type.Simple;
            skyTileA = sA.rectTransform;
            skyTileA.anchorMin = skyTileA.anchorMax = skyTileA.pivot = new Vector2(0f, 1f);
            skyTileA.sizeDelta = new Vector2(880f, 360f);
            skyTileA.anchoredPosition = new Vector2(0f, 36f);

            var sB = UiFactory.CreatePanel("SkyB", stage, Color.white, parkBgSp, false);
            sB.type = Image.Type.Simple;
            skyTileB = sB.rectTransform;
            skyTileB.anchorMin = skyTileB.anchorMax = skyTileB.pivot = new Vector2(0f, 1f);
            skyTileB.sizeDelta = new Vector2(880f, 360f);
            skyTileB.anchoredPosition = new Vector2(880f, 36f);

            // 2. Sidewalk curb + 3-lane HCMC dark asphalt road!
            var curb = UiFactory.CreatePanel("SidewalkCurb", stage, new Color(0.68f, 0.65f, 0.58f, 1f), null, false);
            curb.rectTransform.anchorMin = new Vector2(0f, 0f); curb.rectTransform.anchorMax = new Vector2(1f, 0f);
            curb.rectTransform.pivot = new Vector2(0.5f, 0f);
            curb.rectTransform.anchoredPosition = new Vector2(0f, 260f);
            curb.rectTransform.sizeDelta = new Vector2(0f, 18f);

            var asphalt = UiFactory.CreatePanel("AsphaltRoad3Lanes", stage, new Color(0.24f, 0.26f, 0.29f, 1f), null, false);
            asphalt.rectTransform.anchorMin = new Vector2(0f, 0f); asphalt.rectTransform.anchorMax = new Vector2(1f, 0f);
            asphalt.rectTransform.pivot = new Vector2(0.5f, 0f);
            asphalt.rectTransform.anchoredPosition = Vector2.zero;
            asphalt.rectTransform.sizeDelta = new Vector2(0f, 260f);

            // Scrolling white dashed dividers separating the 3 lanes (y = 172 and y = 96)
            float[] dividerYs = { 172f, 96f };
            foreach (float dy in dividerYs)
            {
                for (int i = 0; i < 8; i++)
                {
                    var dash = UiFactory.CreatePanel($"RoadDash_{dy}_{i}", stage, new Color(0.95f, 0.92f, 0.78f, 0.85f), null, false);
                    dash.rectTransform.anchorMin = dash.rectTransform.anchorMax = new Vector2(0f, 0f);
                    dash.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    dash.rectTransform.sizeDelta = new Vector2(64f, 7f);
                    dash.rectTransform.anchoredPosition = new Vector2(i * 128f, dy);
                    roadDashes.Add(dash.rectTransform);
                }
            }

            // 3. Pooled Obstacles Layer
            var obsGo = new GameObject("ObstacleLayer", typeof(RectTransform));
            obsGo.transform.SetParent(stage, false);
            obstacleLayer = obsGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(obstacleLayer);

            obstaclePool = new LightweightUiPool<Image>(obstacleLayer, parent =>
            {
                var go = new GameObject("PooledObstacle", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(92f, 64f);
                var img = go.GetComponent<Image>();
                img.preserveAspect = true;
                img.raycastTarget = false;
                return img;
            }, prewarmCount: 10);

            // 4. Player's ACTUAL 32-bit Character Runner + Ground Shadow
            var rAnchorGo = new GameObject("PlayerRunnerAnchor", typeof(RectTransform));
            rAnchorGo.transform.SetParent(stage, false);
            runnerAnchor = rAnchorGo.GetComponent<RectTransform>();
            runnerAnchor.anchorMin = runnerAnchor.anchorMax = new Vector2(0.5f, 0f);
            runnerAnchor.pivot = new Vector2(0.5f, 0f);
            runnerAnchor.anchoredPosition = new Vector2(PlayerScreenX, LaneYs[1]);
            runnerAnchor.sizeDelta = new Vector2(96f, 110f);

            var rSh = UiFactory.CreatePanel("RunnerGroundShadow", runnerAnchor, new Color(0.04f, 0.05f, 0.07f, 0.52f), shadowSp, false);
            runnerShadowRect = rSh.rectTransform;
            runnerShadowRect.anchorMin = runnerShadowRect.anchorMax = new Vector2(0.5f, 0f);
            runnerShadowRect.anchoredPosition = new Vector2(0f, 6f);
            runnerShadowRect.sizeDelta = new Vector2(68f, 22f);

            var rSprGo = new GameObject("RunnerSprite", typeof(RectTransform));
            rSprGo.transform.SetParent(runnerAnchor, false);
            runnerSpriteRoot = rSprGo.GetComponent<RectTransform>();
            runnerSpriteRoot.anchorMin = runnerSpriteRoot.anchorMax = new Vector2(0.5f, 0f);
            runnerSpriteRoot.pivot = new Vector2(0.5f, 0f);
            runnerSpriteRoot.sizeDelta = new Vector2(96f, 108f);

            runnerOutfitImg = CreateLayerImg("Outfit", runnerSpriteRoot);
            runnerHairImg = CreateLayerImg("Hair", runnerSpriteRoot);
            runnerEyesImg = CreateLayerImg("Eyes", runnerSpriteRoot);

            // 5. Real Animated VinBus 08 (Chassis + 2 Spinning 5-Spoke Wheels!) running ahead on the right!
            var busGo = new GameObject("VinBus08Target", typeof(RectTransform));
            busGo.transform.SetParent(stage, false);
            busRoot = busGo.GetComponent<RectTransform>();
            busRoot.anchorMin = busRoot.anchorMax = new Vector2(0.5f, 0f);
            busRoot.pivot = new Vector2(0.5f, 0f);
            busRoot.anchoredPosition = new Vector2(260f, 118f);
            busRoot.sizeDelta = new Vector2(284f, 134f);

            var busSh = UiFactory.CreatePanel("BusShadow", busRoot, new Color(0.02f, 0.03f, 0.05f, 0.56f), shadowSp, false);
            busSh.rectTransform.anchorMin = busSh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            busSh.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            busSh.rectTransform.sizeDelta = new Vector2(270f, 32f);

            var busBody = UiFactory.CreatePanel("BusChassis", busRoot, Color.white, busBodySp, false);
            busBody.preserveAspect = true;
            UiFactory.StretchFill(busBody.rectTransform);

            busDriverAvatar = UiLayeredCharacterAvatar.Create(busRoot, "BusDriverWaving", new Vector2(46f, 54f));
            var bdRt = busDriverAvatar.GetComponent<RectTransform>();
            bdRt.anchorMin = bdRt.anchorMax = new Vector2(0.84f, 0.36f);
            bdRt.anchoredPosition = Vector2.zero;

            if (busWheelSp != null)
            {
                // Exact wheel centers scaled from 237x112 -> 284x134
                var rw = UiFactory.CreatePanel("RearWheel", busRoot, Color.white, busWheelSp, false);
                busRearWheel = rw.rectTransform;
                busRearWheel.anchorMin = busRearWheel.anchorMax = new Vector2(0.249f, 0.152f);
                busRearWheel.sizeDelta = new Vector2(36f, 36f);

                var fw = UiFactory.CreatePanel("FrontWheel", busRoot, Color.white, busWheelSp, false);
                busFrontWheel = fw.rectTransform;
                busFrontWheel.anchorMin = busFrontWheel.anchorMax = new Vector2(0.684f, 0.152f);
                busFrontWheel.sizeDelta = new Vector2(36f, 36f);
            }

            // 6. Top HUD Bar: Time Left + Bus Distance Gauge + Feedback Popup
            var timePill = UiFactory.CreatePanel("TimePill", stage, new Color(0.14f, 0.16f, 0.22f, 0.88f), roundedSp, false);
            timePill.rectTransform.anchorMin = timePill.rectTransform.anchorMax = timePill.rectTransform.pivot = new Vector2(0f, 1f);
            timePill.rectTransform.anchoredPosition = new Vector2(16f, -14f);
            timePill.rectTransform.sizeDelta = new Vector2(178f, 36f);
            timerChipText = UiFactory.CreateText("TimerTxt", timePill.transform, "⏱ Còn 22.0s",
                displayBold, 16f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(timerChipText.rectTransform, 6f, 2f, 6f, 2f);

            var distPill = UiFactory.CreatePanel("DistancePill", stage, new Color(0.14f, 0.16f, 0.22f, 0.88f), roundedSp, false);
            distPill.rectTransform.anchorMin = distPill.rectTransform.anchorMax = distPill.rectTransform.pivot = new Vector2(1f, 1f);
            distPill.rectTransform.anchoredPosition = new Vector2(-16f, -14f);
            distPill.rectTransform.sizeDelta = new Vector2(350f, 36f);

            var distBarBg = UiFactory.CreatePanel("DistBg", distPill.transform, new Color(0.08f, 0.10f, 0.14f, 1f), roundedSp, false);
            distBarBg.rectTransform.anchorMin = new Vector2(0.04f, 0.18f);
            distBarBg.rectTransform.anchorMax = new Vector2(0.56f, 0.82f);
            distBarBg.rectTransform.offsetMin = Vector2.zero;
            distBarBg.rectTransform.offsetMax = Vector2.zero;

            distanceBarFill = UiFactory.CreatePanel("DistFill", distBarBg.transform, new Color(0.30f, 0.86f, 0.44f, 1f), roundedSp, false);
            distanceBarFill.rectTransform.anchorMin = Vector2.zero;
            distanceBarFill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            distanceBarFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            distanceBarFill.rectTransform.offsetMax = new Vector2(-2f, -2f);

            distanceChipText = UiFactory.CreateText("DistTxt", distPill.transform, "Cách Buýt: 12.0m",
                bodyBold, 13.5f, Color.white, TextAlignmentOptions.Right);
            distanceChipText.rectTransform.anchorMin = new Vector2(0.57f, 0f);
            distanceChipText.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            distanceChipText.rectTransform.offsetMin = Vector2.zero;
            distanceChipText.rectTransform.offsetMax = Vector2.zero;

            feedbackPopupText = UiFactory.CreateText("BusFeedback", stage, "",
                displayBold, 26f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            feedbackPopupText.rectTransform.anchorMin = feedbackPopupText.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
            feedbackPopupText.rectTransform.sizeDelta = new Vector2(400f, 44f);
            var fbShadow = feedbackPopupText.gameObject.AddComponent<Shadow>();
            fbShadow.effectColor = new Color(0.10f, 0.08f, 0.06f, 0.92f);
            fbShadow.effectDistance = new Vector2(2f, -2f);
        }

        static Image CreateLayerImg(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            UiFactory.StretchFill(go.GetComponent<RectTransform>());
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        void SyncPlayerSprites()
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

            busDriverAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Bác Tài Xế",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN_WHITE
            }, appearanceCatalog);
            busDriverAvatar?.SetFacing(2, true, 0);
            ApplyRunnerFrame(0);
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
            SyncPlayerSprites();
            ClearObstacles();
            playing = false;
            waitingResult = false;
            currentLane = 1;
            visualLaneY = LaneYs[1];
            jumpTimer = 0f;
            stunTimer = 0f;
            timeRemaining = TotalRunDuration;
            busDistance = StartBusDistance;
            spawnTimer = 0.75f;
            obstaclesDodged = 0;
            hitsTaken = 0;
            feedbackTimer = 0f;
            feedbackPopupText.text = "";
            SetRunnerTint(Color.white);
            RefreshVisualPositions(0f);

            shell.ShowIntro(
                "ĐÓN XE BUÝT VINBUS 08 GIỜ CHÓT",
                "Xe buýt điện 08 vừa lăn bánh rời trạm — chạy đuổi theo trong <b>22 giây</b> (tăng tốc ở 10 giây cuối)!\n" +
                "• Bấm <b>[W / S]</b> hoặc <b>[↑ / ↓]</b> đổi giữa 3 làn đường.\n" +
                "• Bấm <b>[Space]</b> nhảy vọt qua <b>vũng nước mưa</b> & <b>rào chắn</b> (đụng bị choáng 0.65s!).\n" +
                "• Bắt kịp xe buýt nhận <b>+90 Xu</b> & <b>Mở khóa Fast-Travel về Phòng trọ</b>!",
                BeginRun);
        }

        void BeginRun()
        {
            shell.HideIntro();
            playing = true;
            spawnTimer = 0.6f;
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

            if (feedbackTimer > 0f)
            {
                feedbackTimer -= dt;
                if (feedbackTimer <= 0f) feedbackPopupText.text = "";
            }

            // Always spin VinBus wheels & drift scenery slightly during intro, fast during chase!
            float speedFactor = playing ? (stunTimer > 0f ? 0.40f : 1.0f) : 0.25f;
            bgScrollX = (bgScrollX + 165f * speedFactor * dt) % 880f;
            if (skyTileA != null) skyTileA.anchoredPosition = new Vector2(-bgScrollX, 36f);
            if (skyTileB != null) skyTileB.anchoredPosition = new Vector2(880f - bgScrollX, 36f);

            roadScrollX = (roadScrollX + 430f * speedFactor * dt) % 128f;
            for (int i = 0; i < roadDashes.Count; i++)
            {
                int col = i % 8;
                var p = roadDashes[i].anchoredPosition;
                p.x = col * 128f - roadScrollX;
                roadDashes[i].anchoredPosition = p;
            }

            float wheelSpin = -540f * (playing ? 1f : 0.35f) * dt;
            if (busRearWheel != null) busRearWheel.Rotate(0f, 0f, wheelSpin);
            if (busFrontWheel != null) busFrontWheel.Rotate(0f, 0f, wheelSpin);

            if (!playing || waitingResult) return;

            timeRemaining = Mathf.Max(0f, timeRemaining - dt);

            // Handle stun state
            if (stunTimer > 0f)
            {
                stunTimer -= dt;
                bool flash = Mathf.Sin(Time.unscaledTime * 28f) > 0f;
                SetRunnerTint(flash ? new Color(1f, 0.45f, 0.42f, 1f) : Color.white);
                busDistance += 5.4f * dt; // Bus pulls away while player is stunned!
                if (stunTimer <= 0f) SetRunnerTint(Color.white);
            }
            else
            {
                // Lane switch & Jump inputs
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
                    currentLane = Mathf.Max(0, currentLane - 1);
                else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
                    currentLane = Mathf.Min(2, currentLane + 1);

                if (Input.GetKeyDown(KeyCode.Space) && jumpTimer <= 0f)
                    jumpTimer = JumpDuration;

                // Clean sprinting steadily closes gap with the VinBus across the 22s chase!
                float closeRate = timeRemaining <= 10.0f ? 0.92f : 0.68f;
                busDistance = Mathf.Max(0f, busDistance - closeRate * dt);
            }

            if (jumpTimer > 0f)
                jumpTimer = Mathf.Max(0f, jumpTimer - dt);

            // Animate 4-frame sprint cycle (accelerates in the final 10s sprint phase!)
            bool sprintPhase = timeRemaining <= 10.0f;
            runAnimTimer += dt * (stunTimer > 0f ? 4f : (sprintPhase ? 14f : 11.5f));
            ApplyRunnerFrame(Mathf.FloorToInt(runAnimTimer));

            // Spawn pooled obstacles steadily across the 3 lanes (faster in final 10s!)
            spawnTimer -= dt;
            if (spawnTimer <= 0f && timeRemaining > 1.4f)
            {
                SpawnObstacle();
                spawnTimer = sprintPhase ? Random.Range(0.58f, 0.88f) : Random.Range(0.78f, 1.12f);
            }

            // Move obstacles & check collision
            float obsSpeed = (sprintPhase ? 490f : 420f) * speedFactor;
            bool isJumpingHigh = jumpTimer > 0.08f && jumpTimer < JumpDuration - 0.08f;

            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                var obs = activeObstacles[i];
                obs.x -= obsSpeed * dt;
                obs.visual.rectTransform.anchoredPosition = new Vector2(obs.x, LaneYs[obs.lane]);

                // Collision check when passing player's X in same lane
                if (!obs.hit && obs.lane == currentLane && Mathf.Abs(obs.x - PlayerScreenX) < 42f)
                {
                    if (!isJumpingHigh)
                    {
                        obs.hit = true;
                        hitsTaken++;
                        stunTimer = StunDuration;
                        busDistance += 2.2f;
                        shell.TriggerShake(9f, 0.24f);
                        ShowPopup(obs.isBarricade ? "ĐỤNG RÀO CHẮN! Choáng 0.65s!" : "DẪM VŨNG NƯỚC! Văng tung tóe!",
                            new Color(1f, 0.44f, 0.36f, 1f));
                    }
                }

                if (obs.x < -520f)
                {
                    if (!obs.hit) obstaclesDodged++;
                    obstaclePool.Return(obs.visual);
                    activeObstacles.RemoveAt(i);
                }
            }

            RefreshVisualPositions(dt);

            // Check Win / Loss conditions
            if (busDistance >= FailBusDistance)
            {
                FinishChase(won: false, earlyCatch: false);
                return;
            }
            if (busDistance <= CatchBusDistance)
            {
                FinishChase(won: true, earlyCatch: true);
                return;
            }
            if (timeRemaining <= 0f)
            {
                FinishChase(won: busDistance <= 19.5f, earlyCatch: false);
            }
        }

        void SpawnObstacle()
        {
            var img = obstaclePool.Rent();
            if (img == null) return;

            int lane = Random.Range(0, 3);
            bool isBar = Random.value > 0.45f;
            img.sprite = isBar ? barricadeSp : puddleSp;
            img.rectTransform.sizeDelta = isBar ? new Vector2(96f, 72f) : new Vector2(118f, 44f);
            float startX = 480f;
            img.rectTransform.anchoredPosition = new Vector2(startX, LaneYs[lane]);

            activeObstacles.Add(new ActiveObstacle
            {
                lane = lane,
                x = startX,
                isBarricade = isBar,
                hit = false,
                visual = img
            });
        }

        void RefreshVisualPositions(float dt)
        {
            visualLaneY = dt > 0f
                ? Mathf.Lerp(visualLaneY, LaneYs[currentLane], dt * 16f)
                : LaneYs[currentLane];

            float jumpNorm = jumpTimer > 0f ? 1f - (jumpTimer / JumpDuration) : 0f;
            float jumpY = jumpTimer > 0f ? Mathf.Sin(jumpNorm * Mathf.PI) * JumpPeakHeight : 0f;

            runnerAnchor.anchoredPosition = new Vector2(PlayerScreenX, visualLaneY);
            runnerSpriteRoot.anchoredPosition = new Vector2(0f, jumpY);
            float shScale = Mathf.Lerp(1f, 0.55f, jumpY / JumpPeakHeight);
            runnerShadowRect.localScale = new Vector3(shScale, shScale, 1f);

            // Position VinBus 08 dynamically based on busDistance (0m = right beside player, 24m = off right edge!)
            float busX = Mathf.Lerp(PlayerScreenX + 185f, 540f, Mathf.Clamp01(busDistance / FailBusDistance));
            float busBounce = Mathf.Sin(Time.unscaledTime * 16f) * 2.5f;
            busRoot.anchoredPosition = new Vector2(busX, 118f + busBounce);

            // HUD updates
            if (timerChipText != null)
                timerChipText.text = $"⏱ Còn {timeRemaining:0.1}s";
            if (distanceChipText != null)
                distanceChipText.text = $"Cách Buýt: {busDistance:0.1}m";
            if (distanceBarFill != null)
            {
                float closeness = 1f - Mathf.Clamp01(busDistance / FailBusDistance);
                distanceBarFill.rectTransform.anchorMax = new Vector2(closeness, 1f);
                distanceBarFill.color = closeness > 0.45f
                    ? new Color(0.28f, 0.86f, 0.46f, 1f)
                    : new Color(0.96f, 0.42f, 0.28f, 1f);
            }
        }

        void FinishChase(bool won, bool earlyCatch)
        {
            playing = false;
            waitingResult = true;
            SetRunnerTint(Color.white);
            var q = ActiveQuest;

            if (won)
            {
                string rank = (earlyCatch || hitsTaken == 0) ? "RANK S" : (hitsTaken <= 1 ? "RANK A" : "RANK B");
                Color rCol = rank == "RANK S" ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Lên kịp VinBus 08 (né {obstaclesDodged} chướng ngại vật)! Đã mở khóa Fast-Travel về trọ.");

                shell.ShowResult(rank, rCol, "LÊN KỊP VINBUS 08!",
                    $"Né thành công: <b>{obstaclesDodged}</b> chướng ngại · Va chạm: <b>{hitsTaken}</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>Mở khóa Fast-Travel về Phòng trọ!</b>",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, "Xe buýt VinBus 08 chạy mất tiêu rồi!");
                shell.ShowResult("LỠ CHUYẾN", new Color(0.58f, 0.28f, 0.22f, 1f), "LỠ CHUYẾN BUÝT 08!",
                    $"Va chạm {hitsTaken} lần khiến xe buýt bỏ xa quá 24m.\nChờ chuyến kế tiếp rồi chạy né mượt hơn nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void SetRunnerTint(Color col)
        {
            if (runnerOutfitImg != null) runnerOutfitImg.color = col;
            if (runnerHairImg != null) runnerHairImg.color = col;
        }

        void ShowPopup(string msg, Color col)
        {
            if (feedbackPopupText == null) return;
            feedbackPopupText.text = msg;
            feedbackPopupText.color = col;
            feedbackTimer = 0.85f;
        }

        void ClearObstacles()
        {
            for (int i = 0; i < activeObstacles.Count; i++)
                obstaclePool?.Return(activeObstacles[i].visual);
            activeObstacles.Clear();
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            ClearObstacles();
            if (shell != null) shell.HideAll();
        }
    }
}
