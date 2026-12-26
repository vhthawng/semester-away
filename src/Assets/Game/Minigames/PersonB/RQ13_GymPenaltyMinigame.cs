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
    /// RQ-13: Nhà Thể Dục KHTN — Đá Penalty.
    /// Sân dựng hoàn toàn từ Tile sàn xanh, viền xanh ngọc, tường KHTN và các Object rời (khung thành, băng ghế, bảng điểm LED, cọc tiêu).
    /// Cơ chế: ngắm tự do trong khung thành + thanh lực + thủ môn 3 pose có vùng phủ phụ thuộc lực sút.
    /// </summary>
    public sealed class RQ13_GymPenaltyMinigame : MinigameBase
    {
        enum Phase { Intro, AimAndPower, RunUp, BallFlight, RoundPause, Result }
        Phase phase = Phase.Intro;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        RectTransform courtRoot;
        RectTransform goalRt;
        RectTransform keeperRt;
        Image keeperImg;
        RectTransform ballShadowRt;
        RectTransform ballRt;
        RectTransform crosshairRt;
        RectTransform powerCursorRt;
        UiLayeredCharacterAvatar strikerAvatar;
        RectTransform strikerRt;

        Sprite gkReadySp;
        Sprite gkDiveLeftSp;
        Sprite gkDiveRightSp;

        readonly Image[] shotDotImgs = new Image[TotalShots];
        TextMeshProUGUI outcomeBannerText;
        Button shootButton;

        const int TotalShots = 5;
        const float SweetSpotMin = 0.55f;
        const float SweetSpotMax = 0.85f;
        const float OverHitThreshold = 0.85f;
        const float UnderHitThreshold = 0.34f;

        // Goal interior normalized bounds matching tiled goal placement
        const float GoalMinX = 0.295f;
        const float GoalMaxX = 0.705f;
        const float GoalMinY = 0.555f;
        const float GoalMaxY = 0.815f;

        static readonly Vector2[] KeeperZoneCenters =
        {
            new Vector2(0.350f, 0.765f), // 0: Top-Left
            new Vector2(0.355f, 0.605f), // 1: Bot-Left
            new Vector2(0.500f, 0.680f), // 2: Center
            new Vector2(0.650f, 0.765f), // 3: Top-Right
            new Vector2(0.645f, 0.605f), // 4: Bot-Right
        };

        readonly System.Random rng = new System.Random();
        Vector2 aimAnchor = new Vector2(0.62f, 0.74f);
        int shotIndex;
        int goalsScored;
        int lastPlayerSide;
        int consecutiveSameSide;

        float powerVal;
        float powerDir = 1f;
        float powerSpeed = 1.40f;

        readonly Vector2 ballStartAnchor = new Vector2(0.50f, 0.22f);
        readonly Vector2 strikerStartAnchor = new Vector2(0.415f, 0.08f);
        readonly Vector2 keeperBaseAnchor = new Vector2(0.50f, 0.545f);

        Vector2 ballEndAnchor;
        Vector2 ballReboundAnchor;
        Vector2 keeperDiveAnchor;
        int keeperDiveDir;
        bool keeperHighDive;
        bool roundGoalScored;
        bool roundOverBar;
        bool ballTuckedBehindNet;
        string roundOutcomeMsg = "";

        float phaseTimer;
        float netShakeTimer;
        const float RunUpDuration = 0.22f;
        const float FlightDuration = 0.44f;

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
                new Vector2(1120f, 700f));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            var rootGo = new GameObject("GymPenaltyTileStage", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            courtRoot = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(courtRoot);

            // 1. TILE-BUILT GYMNASIUM MAP (Wall strip + Teal safety apron + Blue tiled court + Crisp white futsal markings)
            var wallSp = Resources.Load<Sprite>("Minigames/Gym/gym-wall-section");
            CreateTiledBand(courtRoot, "GymBackWall", wallSp, new Vector2(0f, 0.65f), new Vector2(1f, 1f), new Rect(0f, 0f, 2.2f, 1f), new Color(0.82f, 0.90f, 0.96f, 1f));

            var tealSp = Resources.Load<Sprite>("Minigames/Gym/gym-floor-teal");
            CreateTiledBand(courtRoot, "GymTealApron", tealSp, new Vector2(0f, 0.535f), new Vector2(1f, 0.655f), new Rect(0f, 0f, 8.5f, 1.0f), new Color(0.11f, 0.61f, 0.50f, 1f));

            var blueSp = Resources.Load<Sprite>("Minigames/Gym/gym-floor-blue");
            CreateTiledBand(courtRoot, "GymBlueCourt", blueSp, new Vector2(0f, 0f), new Vector2(1f, 0.54f), new Rect(0f, 0f, 8.5f, 4.2f), new Color(0.18f, 0.58f, 0.86f, 1f));

            // Crisp white futsal penalty box markings & penalty spot
            DrawLine(courtRoot, "GoalLine", new Vector2(0.04f, 0.538f), new Vector2(0.96f, 0.545f));
            DrawLine(courtRoot, "BoxBottom", new Vector2(0.19f, 0.255f), new Vector2(0.81f, 0.262f));
            DrawLine(courtRoot, "BoxLeft", new Vector2(0.19f, 0.255f), new Vector2(0.196f, 0.545f));
            DrawLine(courtRoot, "BoxRight", new Vector2(0.804f, 0.255f), new Vector2(0.81f, 0.545f));
            var spotImg = UiFactory.CreatePanel("PenaltySpot", courtRoot, new Color(0.97f, 0.99f, 1f, 0.95f), roundedSp, false);
            spotImg.rectTransform.anchorMin = spotImg.rectTransform.anchorMax = new Vector2(0.50f, 0.215f);
            spotImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            spotImg.rectTransform.sizeDelta = new Vector2(22f, 10f);

            // 2. Modular Court Props (LED Scoreboard, Benches, Cones & Cooler, Ball Cage)
            PlaceProp(courtRoot, "PropScoreboard", "Minigames/Gym/prop-scoreboard", new Vector2(0.13f, 0.78f), new Vector2(126f, 114f));
            PlaceProp(courtRoot, "PropBenchLeft", "Minigames/Gym/prop-bench", new Vector2(0.105f, 0.44f), new Vector2(162f, 90f));
            PlaceProp(courtRoot, "PropBenchRight", "Minigames/Gym/prop-bench", new Vector2(0.895f, 0.44f), new Vector2(162f, 90f));
            PlaceProp(courtRoot, "PropCones", "Minigames/Gym/prop-cones-cooler", new Vector2(0.105f, 0.28f), new Vector2(126f, 70f));
            PlaceProp(courtRoot, "PropBallCage", "Minigames/Gym/prop-ball-cage", new Vector2(0.895f, 0.28f), new Vector2(118f, 106f));

            // 3. Separate Futsal Goal Frame + Transparent Mesh Net (grounded squarely on goal line!)
            var goalGo = new GameObject("FutsalGoalNet", typeof(RectTransform), typeof(Image));
            goalGo.transform.SetParent(courtRoot, false);
            goalRt = goalGo.GetComponent<RectTransform>();
            goalRt.anchorMin = new Vector2(0.26f, 0.535f);
            goalRt.anchorMax = new Vector2(0.74f, 0.875f);
            goalRt.offsetMin = Vector2.zero;
            goalRt.offsetMax = Vector2.zero;
            var goalImg = goalGo.GetComponent<Image>();
            goalImg.sprite = Resources.Load<Sprite>("Minigames/Gym/gym-penalty-goal");
            goalImg.preserveAspect = false;
            goalImg.raycastTarget = false;

            // 4. Dedicated 3-Pose Goalkeeper (Ready / Dive Left / Dive Right)
            gkReadySp = Resources.Load<Sprite>("Minigames/Gym/gk-ready");
            gkDiveLeftSp = Resources.Load<Sprite>("Minigames/Gym/gk-dive-left");
            gkDiveRightSp = Resources.Load<Sprite>("Minigames/Gym/gk-dive-right");

            var gkGo = new GameObject("GoalkeeperSprite", typeof(RectTransform), typeof(Image));
            gkGo.transform.SetParent(courtRoot, false);
            keeperRt = gkGo.GetComponent<RectTransform>();
            keeperRt.anchorMin = keeperRt.anchorMax = keeperBaseAnchor;
            keeperRt.pivot = new Vector2(0.5f, 0f);
            keeperRt.sizeDelta = new Vector2(92f, 150f);
            keeperImg = gkGo.GetComponent<Image>();
            keeperImg.sprite = gkReadySp;
            keeperImg.preserveAspect = true;
            keeperImg.raycastTarget = false;

            // 5. Free-Aim Crosshair
            var crossGo = new GameObject("AimCrosshair", typeof(RectTransform), typeof(Image));
            crossGo.transform.SetParent(courtRoot, false);
            crosshairRt = crossGo.GetComponent<RectTransform>();
            crosshairRt.anchorMin = crosshairRt.anchorMax = aimAnchor;
            crosshairRt.pivot = new Vector2(0.5f, 0.5f);
            crosshairRt.sizeDelta = new Vector2(44f, 44f);
            var crossImg = crossGo.GetComponent<Image>();
            crossImg.sprite = roundedSp;
            crossImg.color = new Color(1f, 0.92f, 0.24f, 0.85f);
            crossImg.raycastTarget = false;
            var innerDot = UiFactory.CreatePanel("CrossDot", crossGo.transform, new Color(0.95f, 0.20f, 0.16f, 0.95f), roundedSp, false);
            UiFactory.StretchFill(innerDot.rectTransform, 16f, 16f, 16f, 16f);

            // 6. Ball Shadow + Soccer Ball
            var shGo = new GameObject("BallShadow", typeof(RectTransform), typeof(Image));
            shGo.transform.SetParent(courtRoot, false);
            ballShadowRt = shGo.GetComponent<RectTransform>();
            ballShadowRt.pivot = new Vector2(0.5f, 0.5f);
            ballShadowRt.sizeDelta = new Vector2(38f, 13f);
            var shImg = shGo.GetComponent<Image>();
            shImg.sprite = roundedSp;
            shImg.color = new Color(0.04f, 0.10f, 0.18f, 0.42f);
            shImg.raycastTarget = false;

            var ballGo = new GameObject("PenaltySoccerBall", typeof(RectTransform), typeof(Image));
            ballGo.transform.SetParent(courtRoot, false);
            ballRt = ballGo.GetComponent<RectTransform>();
            ballRt.pivot = new Vector2(0.5f, 0.5f);
            ballRt.sizeDelta = new Vector2(38f, 38f);
            var ballImg = ballGo.GetComponent<Image>();
            ballImg.sprite = Resources.Load<Sprite>("Minigames/Gym/soccer-ball-32bit");
            ballImg.preserveAspect = true;
            ballImg.raycastTarget = false;

            // 7. Full Foreground-Scale Player Striker (larger than distant goalkeeper, no scale-down!)
            strikerAvatar = UiLayeredCharacterAvatar.Create(courtRoot, "GymStriker", new Vector2(164f, 190f));
            strikerRt = strikerAvatar.GetComponent<RectTransform>();
            strikerRt.anchorMin = strikerRt.anchorMax = strikerStartAnchor;
            strikerRt.pivot = new Vector2(0.5f, 0f);
            strikerRt.anchoredPosition = Vector2.zero;

            // 8. Minimal Top 5-Shot Dots
            var scorePill = UiFactory.CreatePanel("ScoreDotsPill", courtRoot, new Color(0.08f, 0.13f, 0.20f, 0.84f), roundedSp, false);
            scorePill.rectTransform.anchorMin = new Vector2(0.39f, 0.915f);
            scorePill.rectTransform.anchorMax = new Vector2(0.61f, 0.975f);
            scorePill.rectTransform.offsetMin = Vector2.zero;
            scorePill.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < TotalShots; i++)
            {
                var dGo = new GameObject($"ShotDot_{i}", typeof(RectTransform), typeof(Image));
                dGo.transform.SetParent(scorePill.transform, false);
                var dRt = dGo.GetComponent<RectTransform>();
                dRt.anchorMin = dRt.anchorMax = new Vector2(0.12f + i * 0.19f, 0.5f);
                dRt.pivot = new Vector2(0.5f, 0.5f);
                dRt.sizeDelta = new Vector2(22f, 22f);
                var dImg = dGo.GetComponent<Image>();
                dImg.sprite = roundedSp;
                dImg.color = new Color(0.38f, 0.46f, 0.54f, 0.85f);
                shotDotImgs[i] = dImg;
            }

            outcomeBannerText = UiFactory.CreateText("OutcomeBanner", courtRoot, "",
                displayBold, 28f, Color.white, TextAlignmentOptions.Center);
            outcomeBannerText.rectTransform.anchorMin = new Vector2(0.20f, 0.85f);
            outcomeBannerText.rectTransform.anchorMax = new Vector2(0.80f, 0.92f);
            outcomeBannerText.rectTransform.offsetMin = Vector2.zero;
            outcomeBannerText.rectTransform.offsetMax = Vector2.zero;
            outcomeBannerText.raycastTarget = false;

            // 9. Minimal Bottom Power Bar + SÚT button
            var bar = UiFactory.CreatePanel("PowerBar", courtRoot, new Color(0.08f, 0.13f, 0.20f, 0.88f), roundedSp, false);
            bar.rectTransform.anchorMin = new Vector2(0.18f, 0.02f);
            bar.rectTransform.anchorMax = new Vector2(0.82f, 0.095f);
            bar.rectTransform.offsetMin = Vector2.zero;
            bar.rectTransform.offsetMax = Vector2.zero;

            var track = UiFactory.CreatePanel("PowerTrack", bar.transform, new Color(0.14f, 0.18f, 0.24f, 1f), roundedSp, false);
            track.rectTransform.anchorMin = new Vector2(0.03f, 0.24f);
            track.rectTransform.anchorMax = new Vector2(0.74f, 0.76f);
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            CreateZone(track.transform, "ZoneWeak", 0.01f, UnderHitThreshold, new Color(0.56f, 0.62f, 0.68f, 1f));
            CreateZone(track.transform, "ZoneMid", UnderHitThreshold, SweetSpotMin, new Color(0.92f, 0.70f, 0.20f, 1f));
            CreateZone(track.transform, "ZoneSweet", SweetSpotMin, SweetSpotMax, new Color(0.20f, 0.80f, 0.36f, 1f));
            CreateZone(track.transform, "ZoneOver", SweetSpotMax, 0.99f, new Color(0.86f, 0.24f, 0.20f, 1f));

            var curGo = new GameObject("PowerCursor", typeof(RectTransform), typeof(Image));
            curGo.transform.SetParent(track.transform, false);
            powerCursorRt = curGo.GetComponent<RectTransform>();
            powerCursorRt.anchorMin = new Vector2(0.5f, -0.15f);
            powerCursorRt.anchorMax = new Vector2(0.5f, 1.15f);
            powerCursorRt.sizeDelta = new Vector2(8f, 0f);
            curGo.GetComponent<Image>().color = Color.white;

            shootButton = UiFactory.CreateCozyButton("BtnShoot", bar.transform, "SÚT [Space]",
                displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 15f, 1.2f, true);
            var sbRt = shootButton.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(0.765f, 0.14f);
            sbRt.anchorMax = new Vector2(0.975f, 0.86f);
            sbRt.offsetMin = Vector2.zero;
            sbRt.offsetMax = Vector2.zero;
            shootButton.onClick.AddListener(HandleShootPressed);

            var closeBtn = UiFactory.CreateCozyButton("BtnExitPenalty", courtRoot, "Esc",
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
            if (sp != null)
            {
                raw.texture = sp.texture;
                raw.uvRect = uvRect;
                raw.color = Color.white;
            }
            else
            {
                raw.color = fallbackCol;
            }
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

        static void CreateZone(Transform parent, string name, float xMin, float xMax, Color col)
        {
            var img = UiFactory.CreatePanel(name, parent, col, null, false);
            img.rectTransform.anchorMin = new Vector2(xMin, 0.14f);
            img.rectTransform.anchorMax = new Vector2(xMax, 0.86f);
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            strikerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            strikerAvatar?.SetFacing(1, false, 0);
            strikerAvatar?.ResetIdle();

            shotIndex = 0;
            goalsScored = 0;
            lastPlayerSide = 0;
            consecutiveSameSide = 0;
            aimAnchor = new Vector2(0.62f, 0.74f);
            powerVal = 0.25f;
            powerDir = 1f;
            phase = Phase.Intro;

            for (int i = 0; i < TotalShots; i++)
                if (shotDotImgs[i] != null) shotDotImgs[i].color = new Color(0.38f, 0.46f, 0.54f, 0.85f);

            ResetPositions();

            shell.ShowIntro(
                "ĐÁ PENALTY · 5 LƯỢT",
                "• <b>Chuột / WASD</b>: Ngắm góc sút\n" +
                "• <b>Space / Click</b>: Chốt lực sút (vùng xanh căng hiểm, đỏ vọt xà)\n" +
                "• Ghi từ <b>3/5 bàn</b> qua tay thủ môn để thắng",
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
            powerSpeed = 1.38f + shotIndex * 0.12f;
            ResetPositions();
            if (shootButton != null) shootButton.interactable = true;
            if (crosshairRt != null) crosshairRt.gameObject.SetActive(true);
            if (outcomeBannerText != null) outcomeBannerText.text = "";
            if (shotIndex < TotalShots && shotDotImgs[shotIndex] != null)
                shotDotImgs[shotIndex].color = new Color(1f, 0.86f, 0.28f, 1f);
        }

        void ResetPositions()
        {
            ballTuckedBehindNet = false;
            if (goalRt != null) goalRt.anchoredPosition = Vector2.zero;

            if (goalRt != null && keeperRt != null && ballRt != null && strikerRt != null)
            {
                keeperRt.SetSiblingIndex(goalRt.GetSiblingIndex() + 1);
                ballRt.SetSiblingIndex(keeperRt.GetSiblingIndex() + 2);
                strikerRt.SetSiblingIndex(ballRt.GetSiblingIndex() + 1);
            }

            if (keeperRt != null)
            {
                keeperRt.anchorMin = keeperRt.anchorMax = keeperBaseAnchor;
                keeperRt.anchoredPosition = Vector2.zero;
                keeperRt.sizeDelta = new Vector2(92f, 150f);
                if (keeperImg != null && gkReadySp != null) keeperImg.sprite = gkReadySp;
            }
            if (ballShadowRt != null)
            {
                ballShadowRt.anchorMin = ballShadowRt.anchorMax = new Vector2(ballStartAnchor.x, ballStartAnchor.y - 0.015f);
                ballShadowRt.localScale = Vector3.one;
            }
            if (ballRt != null)
            {
                ballRt.anchorMin = ballRt.anchorMax = ballStartAnchor;
                ballRt.anchoredPosition = Vector2.zero;
                ballRt.localScale = Vector3.one;
                ballRt.localRotation = Quaternion.identity;
            }
            if (strikerRt != null)
            {
                strikerRt.anchorMin = strikerRt.anchorMax = strikerStartAnchor;
                strikerAvatar?.SetFacing(1, false, 0);
                strikerAvatar?.ResetIdle();
            }
        }

        void HandleShootPressed()
        {
            if (phase != Phase.AimAndPower) return;
            phase = Phase.RunUp;
            phaseTimer = 0f;
            if (shootButton != null) shootButton.interactable = false;
            if (crosshairRt != null) crosshairRt.gameObject.SetActive(false);

            int playerSide = aimAnchor.x < 0.45f ? -1 : (aimAnchor.x > 0.55f ? 1 : 0);
            if (playerSide != 0 && playerSide == lastPlayerSide) consecutiveSameSide++;
            else consecutiveSameSide = 0;
            lastPlayerSide = playerSide;

            int keeperZone = rng.Next(0, 5);
            if (consecutiveSameSide >= 1 && rng.NextDouble() < 0.42)
            {
                if (playerSide < 0) keeperZone = rng.Next(0, 2);
                else if (playerSide > 0) keeperZone = rng.Next(3, 5);
            }

            Vector2 covCenter = KeeperZoneCenters[keeperZone];
            keeperDiveDir = keeperZone <= 1 ? -1 : (keeperZone >= 3 ? 1 : 0);
            keeperHighDive = keeperZone == 0 || keeperZone == 3;
            keeperDiveAnchor = new Vector2(
                keeperDiveDir < 0 ? 0.37f : (keeperDiveDir > 0 ? 0.63f : 0.50f),
                keeperHighDive ? 0.64f : 0.545f);

            bool overHit = powerVal > OverHitThreshold;
            bool underHit = powerVal < UnderHitThreshold;
            bool sweetSpot = powerVal >= SweetSpotMin && powerVal <= SweetSpotMax;

            float rx = sweetSpot ? 0.088f : (underHit ? 0.175f : 0.135f);
            float ry = sweetSpot ? 0.075f : (underHit ? 0.145f : 0.115f);
            float dx = (aimAnchor.x - covCenter.x) / rx;
            float dy = (aimAnchor.y - covCenter.y) / ry;
            bool insideKeeperCoverage = (dx * dx + dy * dy) <= 1.0f;

            roundOverBar = overHit;
            if (overHit)
            {
                roundGoalScored = false;
                ballEndAnchor = new Vector2(aimAnchor.x, 0.93f);
                ballReboundAnchor = new Vector2(aimAnchor.x, 0.98f);
                roundOutcomeMsg = "VỌT XÀ NGANG!";
            }
            else if (insideKeeperCoverage)
            {
                roundGoalScored = false;
                ballEndAnchor = aimAnchor;
                ballReboundAnchor = new Vector2(
                    Mathf.Clamp(aimAnchor.x + (keeperDiveDir == 0 ? 0.10f : keeperDiveDir * 0.12f), 0.15f, 0.85f),
                    0.42f);
                roundOutcomeMsg = underHit ? "SÚT NHẸ — BẮT GỌN!" : "THỦ MÔN CẢN PHÁ!";
            }
            else
            {
                roundGoalScored = true;
                goalsScored++;
                ballEndAnchor = aimAnchor;
                ballReboundAnchor = new Vector2(aimAnchor.x, 0.56f);
                roundOutcomeMsg = sweetSpot ? "SIÊU PHẨM!" : "VÀO!!";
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

            if (netShakeTimer > 0f && goalRt != null)
            {
                netShakeTimer = Mathf.Max(0f, netShakeTimer - dt);
                float mag = netShakeTimer * 28f;
                goalRt.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 55f) * mag, Mathf.Cos(Time.unscaledTime * 42f) * mag * 0.4f);
                if (netShakeTimer <= 0f) goalRt.anchoredPosition = Vector2.zero;
            }

            if (phase == Phase.AimAndPower)
            {
                UpdateAimInput(dt);

                if (keeperRt != null)
                {
                    float sway = Mathf.Sin(Time.unscaledTime * 4.5f) * 0.018f;
                    float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 9f)) * 4f;
                    keeperRt.anchorMin = keeperRt.anchorMax = new Vector2(keeperBaseAnchor.x + sway, keeperBaseAnchor.y);
                    keeperRt.anchoredPosition = new Vector2(0f, bob);
                }

                powerVal += powerDir * powerSpeed * dt;
                if (powerVal >= 1f) { powerVal = 1f; powerDir = -1f; }
                else if (powerVal <= 0f) { powerVal = 0f; powerDir = 1f; }
                if (powerCursorRt != null)
                {
                    powerCursorRt.anchorMin = new Vector2(powerVal, -0.15f);
                    powerCursorRt.anchorMax = new Vector2(powerVal, 1.15f);
                }

                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E))
                    HandleShootPressed();
            }
            else if (phase == Phase.RunUp)
            {
                phaseTimer += dt;
                float t = Mathf.Clamp01(phaseTimer / RunUpDuration);
                if (strikerRt != null)
                {
                    Vector2 targetRun = new Vector2(ballStartAnchor.x - 0.03f, ballStartAnchor.y - 0.075f);
                    strikerRt.anchorMin = strikerRt.anchorMax = Vector2.Lerp(strikerStartAnchor, targetRun, t);
                    strikerAvatar?.SetFacing(1, false, (int)(t * 3f) % 4);
                }
                if (t >= 1f)
                {
                    phase = Phase.BallFlight;
                    phaseTimer = 0f;
                    MinigameAudioController.EnsureInstance()?.PlayPop();
                    if (keeperImg != null && keeperRt != null)
                    {
                        if (keeperDiveDir < 0 && gkDiveLeftSp != null)
                        {
                            keeperImg.sprite = gkDiveLeftSp;
                            keeperRt.sizeDelta = new Vector2(182f, 116f);
                        }
                        else if (keeperDiveDir > 0 && gkDiveRightSp != null)
                        {
                            keeperImg.sprite = gkDiveRightSp;
                            keeperRt.sizeDelta = new Vector2(182f, 116f);
                        }
                    }
                }
            }
            else if (phase == Phase.BallFlight)
            {
                phaseTimer += dt;
                float t = Mathf.Clamp01(phaseTimer / FlightDuration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);

                if (roundGoalScored && !ballTuckedBehindNet && t > 0.72f && ballRt != null && goalRt != null)
                {
                    ballTuckedBehindNet = true;
                    ballRt.SetSiblingIndex(goalRt.GetSiblingIndex());
                }

                if (ballRt != null)
                {
                    Vector2 cur = Vector2.Lerp(ballStartAnchor, ballEndAnchor, ease);
                    float arc = Mathf.Sin(t * Mathf.PI) * (roundOverBar ? 0.14f : 0.085f);
                    ballRt.anchorMin = ballRt.anchorMax = new Vector2(cur.x, cur.y + arc);
                    ballRt.localScale = Vector3.one * Mathf.Lerp(1.05f, 0.58f, ease);
                    ballRt.localRotation = Quaternion.Euler(0f, 0f, -t * 540f);
                }
                if (ballShadowRt != null)
                {
                    Vector2 shCur = Vector2.Lerp(ballStartAnchor, new Vector2(ballEndAnchor.x, 0.54f), ease);
                    ballShadowRt.anchorMin = ballShadowRt.anchorMax = shCur;
                    ballShadowRt.localScale = Vector3.one * Mathf.Lerp(1.0f, 0.52f, ease);
                }
                if (keeperRt != null)
                {
                    Vector2 kCur = Vector2.Lerp(keeperBaseAnchor, keeperDiveAnchor, ease);
                    float jump = Mathf.Sin(t * Mathf.PI) * (keeperHighDive ? 0.10f : 0.045f);
                    keeperRt.anchorMin = keeperRt.anchorMax = new Vector2(kCur.x, kCur.y + jump);
                }

                if (t >= 1f)
                {
                    phase = Phase.RoundPause;
                    phaseTimer = 0f;
                    if (shotIndex < TotalShots && shotDotImgs[shotIndex] != null)
                        shotDotImgs[shotIndex].color = roundGoalScored
                            ? new Color(0.22f, 0.84f, 0.36f, 1f)
                            : new Color(0.88f, 0.28f, 0.24f, 1f);

                    if (outcomeBannerText != null)
                    {
                        outcomeBannerText.text = roundOutcomeMsg;
                        outcomeBannerText.color = roundGoalScored
                            ? new Color(0.56f, 1f, 0.62f, 1f)
                            : new Color(1f, 0.58f, 0.52f, 1f);
                    }

                    if (roundGoalScored)
                    {
                        netShakeTimer = 0.35f;
                        MinigameAudioController.EnsureInstance()?.PlaySuccess();
                        shell?.TriggerShake(6f, 0.18f);
                        strikerAvatar?.ShowSpeechTag("Vào rồi!!", uiBodyBold, new Color(0.14f, 0.46f, 0.22f, 1f), 0.95f, 0f);
                    }
                    else
                    {
                        MinigameAudioController.EnsureInstance()?.PlayFail();
                        strikerAvatar?.ShowSpeechTag(roundOverBar ? "Mạnh quá!" : "Tiếc quá!", uiBodyBold, new Color(0.68f, 0.18f, 0.14f, 1f), 0.95f, 0f);
                    }
                }
            }
            else if (phase == Phase.RoundPause)
            {
                phaseTimer += dt;
                float rt = Mathf.Clamp01(phaseTimer / 0.32f);
                if (ballRt != null)
                    ballRt.anchorMin = ballRt.anchorMax = Vector2.Lerp(ballEndAnchor, ballReboundAnchor, rt);

                if (phaseTimer >= 1.05f)
                {
                    shotIndex++;
                    if (shotIndex >= TotalShots)
                        FinishPenaltySession();
                    else
                        BeginAimPhase();
                }
            }
        }

        void UpdateAimInput(float dt)
        {
            float mx = 0f, my = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) mx -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) mx += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) my += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) my -= 1f;
            if (Mathf.Abs(mx) > 0.01f || Mathf.Abs(my) > 0.01f)
            {
                aimAnchor.x = Mathf.Clamp(aimAnchor.x + mx * 0.55f * dt, GoalMinX, GoalMaxX);
                aimAnchor.y = Mathf.Clamp(aimAnchor.y + my * 0.55f * dt, GoalMinY, GoalMaxY);
            }
            else if (courtRoot != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(courtRoot, Input.mousePosition, null, out var localPt))
            {
                var rect = courtRoot.rect;
                float nx = (localPt.x - rect.xMin) / Mathf.Max(1f, rect.width);
                float ny = (localPt.y - rect.yMin) / Mathf.Max(1f, rect.height);
                if (nx >= GoalMinX - 0.05f && nx <= GoalMaxX + 0.05f && ny >= GoalMinY - 0.05f && ny <= GoalMaxY + 0.05f)
                {
                    aimAnchor.x = Mathf.Clamp(nx, GoalMinX, GoalMaxX);
                    aimAnchor.y = Mathf.Clamp(ny, GoalMinY, GoalMaxY);
                    if (Input.GetMouseButtonDown(0))
                        HandleShootPressed();
                }
            }

            if (crosshairRt != null)
            {
                crosshairRt.anchorMin = crosshairRt.anchorMax = aimAnchor;
                crosshairRt.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 7f) * 0.08f);
            }
        }

        void FinishPenaltySession()
        {
            phase = Phase.Result;
            var q = ActiveQuest;
            bool won = goalsScored >= 3;
            HocKyDauTien.Game.FinalExam.FinalExamManager.ReportGymScore(q.questId, goalsScored >= TotalShots, $"{goalsScored}/{TotalShots} bàn Penalty");

            if (won)
            {
                int bonusCoins = (goalsScored - 2) * 15;
                float bonusSanity = goalsScored * 2f;
                var result = MinigameResult.Success(q.questId,
                    $"Ghi {goalsScored}/{TotalShots} bàn Penalty! +{q.rewardCoins + bonusCoins} Xu, +{q.rewardSanity + bonusSanity:0} Tinh thần",
                    bonusCoins: bonusCoins, bonusSanity: bonusSanity);

                shell.ShowResult("THẮNG!", new Color(0.16f, 0.58f, 0.28f, 1f),
                    $"GHI {goalsScored}/{TotalShots} BÀN PENALTY",
                    $"Thưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b> · <b>+{q.rewardSanity + bonusSanity:0} Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Success(q.questId,
                    $"Ghi {goalsScored}/{TotalShots} bàn — Giao hữu (+25 Xu, +5 Tinh thần)",
                    bonusCoins: -Mathf.Max(0, q.rewardCoins - 25),
                    bonusSanity: -Mathf.Max(0f, q.rewardSanity - 5f));

                shell.ShowResult("HOÀN THÀNH", new Color(0.64f, 0.42f, 0.14f, 1f),
                    $"GHI {goalsScored}/{TotalShots} BÀN",
                    $"Cần từ <b>3/{TotalShots} bàn</b> để nhận trọn thưởng.\nGiao hữu: <b>+25 Xu</b> · <b>+5 Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            netShakeTimer = 0f;
            strikerAvatar?.HideSpeechTag();
            if (shell != null) shell.HideAll();
        }
    }
}
