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
    /// RQ-14: Nhà Thể Dục KHTN — Ném Bóng Rổ (Góc nhìn NGANG Side-View dựng từ Tile + Trụ rổ nhìn ngang bên phải).
    /// Cơ chế: W/S chỉnh góc ném, GIỮ Space / Chuột trái để nạp thanh lực (chạy mượt qua lại, chỉ khi THẢ ra mới ném!),
    /// vật lý parabol nảy thật với bảng rổ + 2 mép vành rổ + Swish rung lưới.
    /// </summary>
    public sealed class RQ14_GymBasketballMinigame : MinigameBase
    {
        enum Phase { Intro, AimCharge, BallFlight, RoundPause, Result }
        Phase phase = Phase.Intro;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        RectTransform stageRoot;
        RectTransform hoopRt;
        RectTransform ballRt;
        RectTransform ballShadowRt;
        UiLayeredCharacterAvatar shooterAvatar;
        RectTransform shooterRt;

        readonly Image[] shotDotImgs = new Image[TotalShots];
        readonly RectTransform[] arcDots = new RectTransform[ArcDotCount];
        Image powerBarFill;
        RectTransform powerBarRoot;
        TextMeshProUGUI scoreValueText;
        TextMeshProUGUI spotBadgeText;
        TextMeshProUGUI outcomeText;

        const int TotalShots = 7;
        const int TargetScore = 10;
        const int ArcDotCount = 9;

        // Exact side-view hoop geometry inside 1120x700 stage (hoop spans x=0.656..1.000, y=0.455..0.775)
        const float RimLeftX = 0.662f;
        const float RimRightX = 0.746f;
        const float RimCenterX = 0.704f;
        const float RimY = 0.576f;
        const float BackboardX = 0.754f;
        const float BackboardMinY = 0.525f;
        const float BackboardMaxY = 0.775f;
        const float FloorY = 0.145f;

        // Left-side shooting spots facing RIGHT toward hoop (closer = 2pt, further = 3pt)
        static readonly (float x, int pts, string label)[] Spots =
        {
            (0.42f, 2, "2Đ"),
            (0.35f, 2, "2Đ"),
            (0.24f, 3, "3Đ"),
            (0.39f, 2, "2Đ"),
            (0.20f, 3, "3Đ"),
            (0.31f, 2, "2Đ"),
            (0.16f, 3, "3Đ"),
        };

        int shotIndex;
        int totalPoints;
        int streak;
        float aimAngleDeg = 56f; // 42..72 deg upward-right
        float powerVal;
        float powerDir = 1f;
        bool isHoldingCharge;

        Vector2 startBallPos;
        Vector2 ballPos;
        Vector2 ballVel;
        const float Gravity = 1.95f;
        float flightTimer;
        bool shotScored;
        bool touchedRimOrBoard;
        bool prevAboveRim;
        float hoopShakeTimer;
        float pauseTimer;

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
                canvasTransform, "RQ14_GymBasketballStage",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp,
                new Vector2(1120f, 700f));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            var bgGo = new GameObject("BasketballSideViewStage", typeof(RectTransform));
            bgGo.transform.SetParent(stage, false);
            stageRoot = bgGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(stageRoot);

            // 1. TILE-BUILT SIDE-VIEW GYMNASIUM COURT (Wall 30..100% + Teal strip + Blue Floor 0..30%)
            var wallSp = Resources.Load<Sprite>("Minigames/Gym/gym-wall-section");
            CreateTiledBand(stageRoot, "GymSideWall", wallSp, new Vector2(0f, 0.29f), new Vector2(1f, 1f), new Rect(0f, 0f, 2.0f, 1f), new Color(0.84f, 0.91f, 0.96f, 1f));

            var tealSp = Resources.Load<Sprite>("Minigames/Gym/gym-floor-teal");
            CreateTiledBand(stageRoot, "GymSideTeal", tealSp, new Vector2(0f, 0.23f), new Vector2(1f, 0.295f), new Rect(0f, 0f, 9f, 0.6f), new Color(0.11f, 0.61f, 0.50f, 1f));

            var blueSp = Resources.Load<Sprite>("Minigames/Gym/gym-floor-blue");
            CreateTiledBand(stageRoot, "GymSideFloor", blueSp, new Vector2(0f, 0f), new Vector2(1f, 0.235f), new Rect(0f, 0f, 9f, 2.2f), new Color(0.18f, 0.58f, 0.86f, 1f));

            // White floor baseline & 3-point divider line
            DrawLine(stageRoot, "SideBaseline", new Vector2(0.03f, 0.232f), new Vector2(0.97f, 0.238f));
            DrawLine(stageRoot, "ThreePtLine", new Vector2(0.28f, 0.06f), new Vector2(0.286f, 0.235f));

            // 2. Modular Gymnasium Props (Scoreboard, Bench, Ball Cage)
            PlaceProp(stageRoot, "PropScoreboard", "Minigames/Gym/prop-scoreboard", new Vector2(0.46f, 0.77f), new Vector2(130f, 118f));
            PlaceProp(stageRoot, "PropBench", "Minigames/Gym/prop-bench", new Vector2(0.08f, 0.235f), new Vector2(146f, 80f));
            PlaceProp(stageRoot, "PropBallCage", "Minigames/Gym/prop-ball-cage", new Vector2(0.91f, 0.20f), new Vector2(124f, 112f));

            // 3. Side-View Basketball Hoop flush against Right Wall!
            var hoopGo = new GameObject("SideBasketballHoop", typeof(RectTransform), typeof(Image));
            hoopGo.transform.SetParent(stageRoot, false);
            hoopRt = hoopGo.GetComponent<RectTransform>();
            hoopRt.anchorMin = new Vector2(0.656f, 0.455f);
            hoopRt.anchorMax = new Vector2(1.000f, 0.775f);
            hoopRt.offsetMin = Vector2.zero;
            hoopRt.offsetMax = Vector2.zero;
            var hoopImg = hoopGo.GetComponent<Image>();
            hoopImg.sprite = Resources.Load<Sprite>("Minigames/Gym/gym-basketball-side-hoop");
            hoopImg.preserveAspect = false;
            hoopImg.raycastTarget = false;

            // 4. Dotted Trajectory Preview (shows launch angle & live charged arc!)
            for (int i = 0; i < ArcDotCount; i++)
            {
                var dGo = new GameObject($"ArcDot_{i}", typeof(RectTransform), typeof(Image));
                dGo.transform.SetParent(stageRoot, false);
                var dRt = dGo.GetComponent<RectTransform>();
                dRt.pivot = new Vector2(0.5f, 0.5f);
                float sz = Mathf.Lerp(12f, 6f, i / (float)ArcDotCount);
                dRt.sizeDelta = new Vector2(sz, sz);
                var dImg = dGo.GetComponent<Image>();
                dImg.sprite = roundedSp;
                dImg.color = new Color(1f, 0.94f, 0.42f, Mathf.Lerp(0.92f, 0.22f, i / (float)ArcDotCount));
                dImg.raycastTarget = false;
                arcDots[i] = dRt;
            }

            // 5. Ball Shadow + Basketball
            var shGo = new GameObject("BasketballShadow", typeof(RectTransform), typeof(Image));
            shGo.transform.SetParent(stageRoot, false);
            ballShadowRt = shGo.GetComponent<RectTransform>();
            ballShadowRt.pivot = new Vector2(0.5f, 0.5f);
            ballShadowRt.sizeDelta = new Vector2(36f, 12f);
            var shImg = shGo.GetComponent<Image>();
            shImg.sprite = roundedSp;
            shImg.color = new Color(0.04f, 0.10f, 0.18f, 0.42f);
            shImg.raycastTarget = false;

            var ballGo = new GameObject("Basketball", typeof(RectTransform), typeof(Image));
            ballGo.transform.SetParent(stageRoot, false);
            ballRt = ballGo.GetComponent<RectTransform>();
            ballRt.pivot = new Vector2(0.5f, 0.5f);
            ballRt.sizeDelta = new Vector2(38f, 38f);
            var bImg = ballGo.GetComponent<Image>();
            bImg.sprite = Resources.Load<Sprite>("Minigames/Gym/gym-basketball-ball");
            bImg.preserveAspect = true;
            bImg.raycastTarget = false;

            // 6. Full-Size Player Shooter facing RIGHT (no scale-down!)
            shooterAvatar = UiLayeredCharacterAvatar.Create(stageRoot, "BasketballShooter", new Vector2(124f, 144f));
            shooterRt = shooterAvatar.GetComponent<RectTransform>();
            shooterRt.pivot = new Vector2(0.5f, 0f);

            spotBadgeText = UiFactory.CreateText("SpotBadge", shooterRt, "2Đ",
                displayBold, 16f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            spotBadgeText.rectTransform.anchorMin = spotBadgeText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            spotBadgeText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            spotBadgeText.rectTransform.sizeDelta = new Vector2(64f, 24f);

            // Vertical Hold-to-Charge Power Bar right behind shooter
            var pbBg = UiFactory.CreatePanel("PowerBarBg", stageRoot, new Color(0.08f, 0.13f, 0.20f, 0.90f), roundedSp, false);
            powerBarRoot = pbBg.rectTransform;
            powerBarRoot.pivot = new Vector2(0.5f, 0f);
            powerBarRoot.sizeDelta = new Vector2(22f, 140f);

            powerBarFill = UiFactory.CreatePanel("PowerBarFill", pbBg.transform, new Color(0.24f, 0.86f, 0.40f, 1f), roundedSp, false);
            powerBarFill.rectTransform.anchorMin = new Vector2(0.14f, 0.04f);
            powerBarFill.rectTransform.anchorMax = new Vector2(0.86f, 0.04f);
            powerBarFill.rectTransform.offsetMin = Vector2.zero;
            powerBarFill.rectTransform.offsetMax = Vector2.zero;

            // 7. Minimal Top Scoreboard Pill (Points + 7 shot dots)
            var topPill = UiFactory.CreatePanel("ScorePill", stageRoot, new Color(0.08f, 0.13f, 0.20f, 0.86f), roundedSp, false);
            topPill.rectTransform.anchorMin = new Vector2(0.32f, 0.915f);
            topPill.rectTransform.anchorMax = new Vector2(0.68f, 0.975f);
            topPill.rectTransform.offsetMin = Vector2.zero;
            topPill.rectTransform.offsetMax = Vector2.zero;

            scoreValueText = UiFactory.CreateText("ScoreVal", topPill.transform, "0 / 10 Đ",
                displayBold, 16f, UiTheme.BannerGold, TextAlignmentOptions.Left);
            scoreValueText.rectTransform.anchorMin = new Vector2(0.05f, 0f);
            scoreValueText.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            scoreValueText.rectTransform.offsetMin = Vector2.zero;
            scoreValueText.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < TotalShots; i++)
            {
                var dGo = new GameObject($"ShotDot_{i}", typeof(RectTransform), typeof(Image));
                dGo.transform.SetParent(topPill.transform, false);
                var dRt = dGo.GetComponent<RectTransform>();
                dRt.anchorMin = dRt.anchorMax = new Vector2(0.41f + i * 0.088f, 0.5f);
                dRt.pivot = new Vector2(0.5f, 0.5f);
                dRt.sizeDelta = new Vector2(16f, 16f);
                var dImg = dGo.GetComponent<Image>();
                dImg.sprite = roundedSp;
                dImg.color = new Color(0.38f, 0.46f, 0.54f, 0.85f);
                shotDotImgs[i] = dImg;
            }

            outcomeText = UiFactory.CreateText("OutcomeBanner", stageRoot, "",
                displayBold, 30f, Color.white, TextAlignmentOptions.Center);
            outcomeText.rectTransform.anchorMin = new Vector2(0.22f, 0.82f);
            outcomeText.rectTransform.anchorMax = new Vector2(0.78f, 0.90f);
            outcomeText.rectTransform.offsetMin = Vector2.zero;
            outcomeText.rectTransform.offsetMax = Vector2.zero;
            outcomeText.raycastTarget = false;

            var closeBtn = UiFactory.CreateCozyButton("BtnExitBB", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.1f, true);
            var clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.91f, 0.92f);
            clRt.anchorMax = new Vector2(0.985f, 0.975f);
            clRt.offsetMin = Vector2.zero;
            clRt.offsetMax = Vector2.zero;
            closeBtn.onClick.AddListener(CancelMinigame);

            shell.HideAll();
        }

        static void CreateTiledBand(Transform parent, string name, Sprite sp, Vector2 aMin, Vector2 aMax, Rect uvRect, Color fallbackCol)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var raw = go.GetComponent<RawImage>();
            if (sp != null) { raw.texture = sp.texture; raw.uvRect = uvRect; raw.color = Color.white; }
            else { raw.color = fallbackCol; }
            raw.raycastTarget = false;
        }

        static void DrawLine(Transform parent, string name, Vector2 aMin, Vector2 aMax)
        {
            var img = UiFactory.CreatePanel(name, parent, new Color(0.97f, 0.99f, 1f, 0.88f), null, false);
            img.rectTransform.anchorMin = aMin;
            img.rectTransform.anchorMax = aMax;
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
            img.raycastTarget = false;
        }

        static void PlaceProp(Transform parent, string name, string resPath, Vector2 anchor, Vector2 size)
        {
            var sp = Resources.Load<Sprite>(resPath);
            if (sp == null) return;
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            shooterAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            shooterAvatar?.SetFacing(2, false, 0); // Facing RIGHT toward hoop
            shooterAvatar?.ResetIdle();

            shotIndex = 0;
            totalPoints = 0;
            streak = 0;
            aimAngleDeg = 56f;
            phase = Phase.Intro;

            for (int i = 0; i < TotalShots; i++)
                if (shotDotImgs[i] != null) shotDotImgs[i].color = new Color(0.38f, 0.46f, 0.54f, 0.85f);

            SetupSpot();
            RefreshScoreText();

            shell.ShowIntro(
                "NÉM BÓNG RỔ · 7 LƯỢT",
                "• <b>W / S</b>: Chỉnh góc ném cao thấp\n" +
                "• <b>Giữ Space / Chuột</b> nạp thanh lực, <b>THẢ RA</b> để ném\n" +
                "• Đạt từ <b>10 điểm</b> (2đ / 3đ + thưởng Swish) để thắng",
                BeginAimPhase);
        }

        void BeginAimPhase()
        {
            shell.HideIntro();
            phase = Phase.AimCharge;
            isHoldingCharge = false;
            powerVal = 0f;
            powerDir = 1f;
            SetupSpot();
            if (outcomeText != null) outcomeText.text = "";
            if (shotIndex < TotalShots && shotDotImgs[shotIndex] != null)
                shotDotImgs[shotIndex].color = new Color(1f, 0.86f, 0.28f, 1f);
        }

        void SetupSpot()
        {
            var sp = Spots[Mathf.Clamp(shotIndex, 0, Spots.Length - 1)];
            if (shooterRt != null)
            {
                shooterRt.anchorMin = shooterRt.anchorMax = new Vector2(sp.x, FloorY);
                shooterRt.anchoredPosition = Vector2.zero;
                shooterAvatar?.SetFacing(2, false, 0);
            }
            if (spotBadgeText != null)
            {
                spotBadgeText.text = sp.label;
                spotBadgeText.color = sp.pts == 3 ? new Color(1f, 0.65f, 0.25f, 1f) : UiTheme.BannerGold;
            }
            if (powerBarRoot != null)
            {
                powerBarRoot.anchorMin = powerBarRoot.anchorMax = new Vector2(sp.x - 0.068f, FloorY + 0.02f);
                powerBarRoot.anchoredPosition = Vector2.zero;
            }

            startBallPos = new Vector2(sp.x + 0.028f, FloorY + 0.145f);
            ballPos = startBallPos;
            if (ballRt != null)
            {
                ballRt.anchorMin = ballRt.anchorMax = startBallPos;
                ballRt.anchoredPosition = Vector2.zero;
                ballRt.localScale = Vector3.one;
                ballRt.localRotation = Quaternion.identity;
            }
            if (ballShadowRt != null)
            {
                ballShadowRt.anchorMin = ballShadowRt.anchorMax = new Vector2(sp.x + 0.028f, FloorY - 0.005f);
                ballShadowRt.localScale = Vector3.one;
            }
            UpdatePowerBarVisual();
            UpdateArcPreview(true);
        }

        void RefreshScoreText()
        {
            if (scoreValueText != null)
                scoreValueText.text = $"{totalPoints} / {TargetScore} Đ";
        }

        Vector2 ComputeLaunchVelocity(float p01)
        {
            // Normalized velocity in 16:9 stage coordinates (aspect 1120/700 = 1.6 -> divide vx by 1.6 so angle looks visually true!)
            float rad = aimAngleDeg * Mathf.Deg2Rad;
            float speed = Mathf.Lerp(0.88f, 2.02f, p01);
            return new Vector2(Mathf.Cos(rad) * speed / 1.45f, Mathf.Sin(rad) * speed);
        }

        void UpdatePowerBarVisual()
        {
            if (powerBarFill == null) return;
            powerBarFill.rectTransform.anchorMax = new Vector2(0.86f, Mathf.Lerp(0.04f, 0.96f, powerVal));
            powerBarFill.color = Color.Lerp(new Color(0.95f, 0.80f, 0.22f, 1f), new Color(0.22f, 0.90f, 0.42f, 1f), Mathf.Clamp01(powerVal * 1.4f));
            if (powerVal > 0.85f) powerBarFill.color = new Color(0.94f, 0.34f, 0.24f, 1f);
        }

        void UpdateArcPreview(bool visible)
        {
            float previewPower = isHoldingCharge ? powerVal : 0.45f;
            Vector2 vel = ComputeLaunchVelocity(previewPower);
            for (int i = 0; i < ArcDotCount; i++)
            {
                if (arcDots[i] == null) continue;
                arcDots[i].gameObject.SetActive(visible);
                if (!visible) continue;
                float t = (i + 1) * 0.055f;
                Vector2 p = startBallPos + vel * t + new Vector2(0f, -0.5f * Gravity * t * t);
                arcDots[i].anchorMin = arcDots[i].anchorMax = p;
                arcDots[i].anchoredPosition = Vector2.zero;
            }
        }

        void ReleaseBall()
        {
            phase = Phase.BallFlight;
            ballPos = startBallPos;
            ballVel = ComputeLaunchVelocity(Mathf.Max(0.10f, powerVal));
            flightTimer = 0f;
            shotScored = false;
            touchedRimOrBoard = false;
            prevAboveRim = false;
            UpdateArcPreview(false);
            shooterAvatar?.SetFacing(2, false, 2);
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

            if (hoopShakeTimer > 0f && hoopRt != null)
            {
                hoopShakeTimer = Mathf.Max(0f, hoopShakeTimer - dt);
                hoopRt.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.unscaledTime * 54f) * hoopShakeTimer * 24f);
                if (hoopShakeTimer <= 0f) hoopRt.anchoredPosition = Vector2.zero;
            }

            if (phase == Phase.AimCharge)
            {
                float ay = 0f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ay += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) ay -= 1f;
                if (Mathf.Abs(ay) > 0.01f)
                    aimAngleDeg = Mathf.Clamp(aimAngleDeg + ay * 42f * dt, 42f, 72f);

                bool down = Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
                bool held = Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0);
                bool up = Input.GetKeyUp(KeyCode.Space) || Input.GetMouseButtonUp(0);

                if (down)
                {
                    isHoldingCharge = true;
                    powerVal = 0.05f;
                    powerDir = 1f;
                }
                if (isHoldingCharge && held)
                {
                    // Smooth ping-pong while holding — STRICTLY never auto-throws until player RELEASES!
                    powerVal += powerDir * dt * 1.15f;
                    if (powerVal >= 1f) { powerVal = 1f; powerDir = -1f; }
                    else if (powerVal <= 0f) { powerVal = 0f; powerDir = 1f; }
                }
                if (isHoldingCharge && up)
                {
                    isHoldingCharge = false;
                    ReleaseBall();
                }

                UpdatePowerBarVisual();
                UpdateArcPreview(true);
            }
            else if (phase == Phase.BallFlight)
            {
                flightTimer += dt;
                float prevY = ballPos.y;
                ballVel.y -= Gravity * dt;
                ballPos += ballVel * dt;

                if (ballPos.y > RimY + 0.02f) prevAboveRim = true;

                // 1. Backboard solid bounce (vertical white board at BackboardX)
                if (ballPos.x >= BackboardX - 0.018f && ballPos.x <= BackboardX + 0.03f
                    && ballPos.y >= BackboardMinY && ballPos.y <= BackboardMaxY && ballVel.x > 0f)
                {
                    ballPos.x = BackboardX - 0.018f;
                    ballVel.x = -Mathf.Abs(ballVel.x) * 0.45f;
                    ballVel.y *= 0.72f;
                    touchedRimOrBoard = true;
                    hoopShakeTimer = 0.16f;
                    MinigameAudioController.EnsureInstance()?.PlayClick();
                }

                // 2. Front & Back Rim Edge Bounces (exact orange hoop corners)
                BounceOffRimPoint(RimLeftX, RimY);
                BounceOffRimPoint(RimRightX, RimY);

                // 3. Score detection: ball crosses downward through rim plane between RimLeftX & RimRightX
                if (!shotScored && prevAboveRim && prevY >= RimY && ballPos.y <= RimY
                    && ballPos.x > RimLeftX + 0.008f && ballPos.x < RimRightX - 0.008f && ballVel.y < 0f)
                {
                    shotScored = true;
                    bool swish = !touchedRimOrBoard;
                    ballVel.x *= 0.25f;
                    ballVel.y = Mathf.Max(ballVel.y * 0.45f, -0.42f);
                    RegisterScore(swish);
                }

                // 4. Floor landing / out-of-bounds ends round
                if (ballPos.y <= FloorY || ballPos.x > 0.99f || ballPos.x < 0.02f || flightTimer > 2.6f)
                {
                    ballPos.y = Mathf.Max(ballPos.y, FloorY);
                    if (!shotScored) RegisterMiss();
                    phase = Phase.RoundPause;
                    pauseTimer = 0f;
                }

                if (ballRt != null)
                {
                    ballRt.anchorMin = ballRt.anchorMax = ballPos;
                    ballRt.localRotation = Quaternion.Euler(0f, 0f, -flightTimer * 440f);
                }
                if (ballShadowRt != null)
                {
                    ballShadowRt.anchorMin = ballShadowRt.anchorMax = new Vector2(ballPos.x, FloorY - 0.005f);
                    float hNorm = Mathf.Clamp01((ballPos.y - FloorY) / 0.72f);
                    ballShadowRt.localScale = Vector3.one * Mathf.Lerp(1.0f, 0.42f, hNorm);
                }
            }
            else if (phase == Phase.RoundPause)
            {
                pauseTimer += dt;
                if (pauseTimer >= 0.85f)
                {
                    shotIndex++;
                    if (shotIndex >= TotalShots) FinishSession();
                    else BeginAimPhase();
                }
            }
        }

        void BounceOffRimPoint(float rx, float ry)
        {
            float dx = (ballPos.x - rx) * 1.6f; // aspect-correct distance
            float dy = ballPos.y - ry;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            const float rimHitR = 0.024f;
            if (dist < rimHitR && dist > 0.0001f)
            {
                float nx = dx / dist;
                float ny = dy / dist;
                ballPos.x = rx + (nx * rimHitR) / 1.6f;
                ballPos.y = ry + ny * rimHitR;
                float dot = ballVel.x * nx + ballVel.y * ny;
                if (dot < 0f)
                {
                    ballVel.x = (ballVel.x - 1.65f * dot * nx) * 0.58f;
                    ballVel.y = (ballVel.y - 1.65f * dot * ny) * 0.58f;
                    touchedRimOrBoard = true;
                    hoopShakeTimer = 0.18f;
                    MinigameAudioController.EnsureInstance()?.PlayClick();
                }
            }
        }

        void RegisterScore(bool swish)
        {
            var sp = Spots[Mathf.Clamp(shotIndex, 0, Spots.Length - 1)];
            streak++;
            int pts = sp.pts + (swish && streak >= 2 ? 1 : 0);
            totalPoints += pts;
            hoopShakeTimer = 0.36f;
            RefreshScoreText();
            MinigameAudioController.EnsureInstance()?.PlaySuccess();

            if (outcomeText != null)
            {
                outcomeText.text = swish ? $"SWISH!! (+{pts}Đ)" : $"VÀO RỔ! (+{pts}Đ)";
                outcomeText.color = swish ? new Color(1f, 0.90f, 0.26f, 1f) : new Color(0.54f, 1f, 0.62f, 1f);
            }
            shooterAvatar?.ShowSpeechTag(swish ? "Swish!!" : "Vào!", uiBodyBold, new Color(0.14f, 0.46f, 0.22f, 1f), 0.9f, 0f);
            if (shotIndex < TotalShots && shotDotImgs[shotIndex] != null)
                shotDotImgs[shotIndex].color = new Color(0.22f, 0.84f, 0.36f, 1f);
        }

        void RegisterMiss()
        {
            streak = 0;
            MinigameAudioController.EnsureInstance()?.PlayFail();
            if (outcomeText != null)
            {
                outcomeText.text = "HỤT RỔ!";
                outcomeText.color = new Color(1f, 0.56f, 0.50f, 1f);
            }
            if (shotIndex < TotalShots && shotDotImgs[shotIndex] != null)
                shotDotImgs[shotIndex].color = new Color(0.88f, 0.28f, 0.24f, 1f);
        }

        void FinishSession()
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            bool won = totalPoints >= TargetScore;
            HocKyDauTien.Game.FinalExam.FinalExamManager.ReportGymScore(q.questId, totalPoints >= TargetScore, $"{totalPoints}/{TargetScore} điểm Bóng Rổ");

            if (won)
            {
                int bonusCoins = Mathf.Max(0, (totalPoints - TargetScore) * 5);
                var result = MinigameResult.Success(q.questId,
                    $"Ném Bóng Rổ đạt {totalPoints} điểm! +{q.rewardCoins + bonusCoins} Xu, +{q.rewardSanity:0} Tinh thần",
                    bonusCoins: bonusCoins);

                shell.ShowResult("THẮNG!", new Color(0.16f, 0.58f, 0.28f, 1f),
                    $"ĐẠT {totalPoints} ĐIỂM BÓNG RỔ",
                    $"Thưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b> · <b>+{q.rewardSanity:0} Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Success(q.questId,
                    $"Đạt {totalPoints} điểm — Luyện tập (+25 Xu, +5 Tinh thần)",
                    bonusCoins: -Mathf.Max(0, q.rewardCoins - 25),
                    bonusSanity: -Mathf.Max(0f, q.rewardSanity - 5f));

                shell.ShowResult("HOÀN THÀNH", new Color(0.64f, 0.42f, 0.14f, 1f),
                    $"ĐẠT {totalPoints} / {TargetScore} ĐIỂM",
                    $"Cần từ <b>{TargetScore} điểm</b> để nhận trọn thưởng.\nLuyện tập: <b>+25 Xu</b> · <b>+5 Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            isHoldingCharge = false;
            hoopShakeTimer = 0f;
            shooterAvatar?.HideSpeechTag();
            if (shell != null) shell.HideAll();
        }
    }
}
