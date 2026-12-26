using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-07: Đuổi Chuyến VinBus 08 — 2.5D Behind-the-Back Subway Surfers Runner (1120x700 Full-Bleed).
    /// - Real-time 60fps 3D perspective boulevard (3 wide asphalt lanes, scrolling dashed dividers,
    ///   terracotta sidewalks, concrete curbs, green verges, and golden-hour sunset sky parallax).
    /// - 4 variant-matched dead-straight back-view runners (4-frame run cycle + jump + slide)
    ///   with [A/D] 3-lane switch, [W/Space] jump, [S] slide/fast-fall, and swipe gestures.
    /// - 2 Modes:
    ///   1) Đuổi Chuyến 08 (1.000m, 3 chặng): catch gap <= 0m early OR reach 1.000m within <= 25m of bus (+90 Xu + Fast-Travel).
    ///   2) Chạy Vô Tận (Endless): endless acceleration, coin farming & persistent best distance on SaveSlotData.
    /// </summary>
    public sealed class RQ07_BusChaseRunnerMinigame : MinigameBase
    {
        const float StageW = 1120f;
        const float StageH = 700f;
        const float HorizonY = 395f;
        const float RoadCenterX = 560f;
        const float HorizonHalfW = 38f;
        const float BottomHalfW = 365f;
        const float PerspectiveK = 1.55f;
        const float PlayerZ = 0.08f;

        const float ChaseTotalMeters = 1000f;
        const float StartBusDistance = 35f;
        const float EscapeBusDistance = 60f;
        const float StopWinMarginMeters = 25f;

        const float JumpDuration = 0.64f;
        const float JumpPeakHeight = 124f;
        const float SlideDuration = 0.68f;
        const float BoostDuration = 2.6f;

        static readonly float[] LaneOffsets = { -0.66f, 0f, 0.66f };

        enum RunMode { Chase = 0, Endless = 1 }
        enum RunnerPose { Run0 = 0, Run1 = 1, Run2 = 2, Run3 = 3, Jump = 4, Slide = 5 }
        enum EntityKind { LowBarricade, HighBarrier, ParkedScooter, Puddle, Coin, IcedTeaBoost, Tree, Lamp, BusStopSign }

        sealed class RoadEntity
        {
            public EntityKind kind;
            public int lane;
            public float laneOffset;
            public float z;
            public float yOffset;
            public Vector2 baseSize;
            public Vector2 shadowSize;
            public bool flipX;
            public bool hitOrCollected;
            public RectTransform rt;
            public Image img;
            public RectTransform shadowRt;
            public Image shadowImg;
        }

        /// <summary>
        /// Single-draw-call 60fps 3D perspective boulevard renderer synced to world depth Z.
        /// Draws asphalt lane bands, white shoulders, scrolling lane dashes, concrete curbs,
        /// terracotta sidewalks, green parkway verges, and horizon sunset haze.
        /// </summary>
        sealed class PerspectiveRoadGraphic : MaskableGraphic
        {
            const int StripCount = 48;
            float roadScrollZ;
            float cameraShiftX;

            public void SetScroll(float scrollZ, float camShiftX)
            {
                if (Mathf.Abs(roadScrollZ - scrollZ) < 0.00001f && Mathf.Abs(cameraShiftX - camShiftX) < 0.01f)
                    return;
                roadScrollZ = scrollZ;
                cameraShiftX = camShiftX;
                SetVerticesDirty();
            }

            public void ForceRefresh(float scrollZ, float camShiftX)
            {
                roadScrollZ = scrollZ;
                cameraShiftX = camShiftX;
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                Rect r = GetPixelAdjustedRect();
                float ox = r.width > 10f ? r.x : -StageW * 0.5f;
                float oy = r.height > 10f ? r.y : -StageH * 0.5f;
                float minX = ox - 40f;
                float maxX = ox + StageW + 40f;

                Color32 grassA = new Color32(84, 134, 62, 255);
                Color32 grassB = new Color32(72, 120, 52, 255);
                Color32 brickA = new Color32(176, 108, 86, 255);
                Color32 brickB = new Color32(164, 98, 78, 255);
                Color32 brickMortar = new Color32(134, 76, 60, 255);
                Color32 curbA = new Color32(170, 166, 158, 255);
                Color32 curbB = new Color32(142, 138, 130, 255);
                Color32 curbShadow = new Color32(44, 48, 56, 255);
                Color32 roadA = new Color32(58, 63, 73, 255);
                Color32 roadB = new Color32(52, 57, 67, 255);
                Color32 shoulderCol = new Color32(236, 232, 218, 235);
                Color32 dashCol = new Color32(248, 242, 218, 242);

                for (int i = 0; i < StripCount; i++)
                {
                    // Concentrate more geometry strips near the distant horizon so perspective & dashes stay smooth
                    float u0 = i / (float)StripCount;
                    float u1 = (i + 1) / (float)StripCount;
                    float t0 = Mathf.Pow(u0, 1.55f);
                    float t1 = Mathf.Pow(u1, 1.55f);

                    float y0 = Mathf.Lerp(HorizonY, 0f, t0) + oy;
                    float y1 = Mathf.Lerp(HorizonY, 0f, t1) + oy;

                    float zMid = TToZ((t0 + t1) * 0.5f);
                    float worldCoord = zMid + roadScrollZ;

                    float tilePhase = Mathf.Repeat(worldCoord * 10f, 1f);
                    bool evenBand = Mathf.FloorToInt(worldCoord * 10f) % 2 == 0;
                    bool mortarRow = tilePhase < 0.12f;
                    bool drawDash = Mathf.Repeat(worldCoord * 5.5f, 1f) < 0.44f;

                    float cx0 = CenterXAtT(t0, cameraShiftX) + ox;
                    float cx1 = CenterXAtT(t1, cameraShiftX) + ox;
                    float hw0 = Mathf.Lerp(HorizonHalfW, BottomHalfW, t0);
                    float hw1 = Mathf.Lerp(HorizonHalfW, BottomHalfW, t1);

                    // 1. Green Verge Parkway (outer)
                    Color32 gCol = evenBand ? grassA : grassB;
                    float swOut0 = 1.92f * hw0;
                    float swOut1 = 1.92f * hw1;
                    AddQuad(vh, minX, y1, minX, y0, cx0 - swOut0, y0, cx1 - swOut1, y1, gCol);
                    AddQuad(vh, cx1 + swOut1, y1, cx0 + swOut0, y0, maxX, y0, maxX, y1, gCol);

                    // 2. Red Brick Sidewalk (1.09 .. 1.92 * hw)
                    Color32 bCol = mortarRow ? brickMortar : (evenBand ? brickA : brickB);
                    float curbOut0 = 1.09f * hw0;
                    float curbOut1 = 1.09f * hw1;
                    AddQuad(vh, cx1 - swOut1, y1, cx0 - swOut0, y0, cx0 - curbOut0, y0, cx1 - curbOut1, y1, bCol);
                    AddQuad(vh, cx1 + curbOut1, y1, cx0 + curbOut0, y0, cx0 + swOut0, y0, cx1 + swOut1, y1, bCol);

                    // 3. Concrete Curb (1.00 .. 1.09 * hw)
                    Color32 cCol = evenBand ? curbA : curbB;
                    AddQuad(vh, cx1 - curbOut1, y1, cx0 - curbOut0, y0, cx0 - hw0, y0, cx1 - hw1, y1, cCol);
                    AddQuad(vh, cx1 + hw1, y1, cx0 + hw0, y0, cx0 + curbOut0, y0, cx1 + curbOut1, y1, cCol);

                    // 4. Asphalt 3-Lane Road (-1.00 .. +1.00 * hw)
                    Color32 rCol = evenBand ? roadA : roadB;
                    AddQuad(vh, cx1 - hw1, y1, cx0 - hw0, y0, cx0 + hw0, y0, cx1 + hw1, y1, rCol);

                    // Curb inner shadow edge
                    float shIn0 = 0.985f * hw0;
                    float shIn1 = 0.985f * hw1;
                    AddQuad(vh, cx1 - hw1, y1, cx0 - hw0, y0, cx0 - shIn0, y0, cx1 - shIn1, y1, curbShadow);
                    AddQuad(vh, cx1 + shIn1, y1, cx0 + shIn0, y0, cx0 + hw0, y0, cx1 + hw1, y1, curbShadow);

                    // 5. Tapered White Shoulder Lines (0.935 .. 0.968 * hw)
                    float wl0a = 0.968f * hw0, wl0b = 0.935f * hw0;
                    float wl1a = 0.968f * hw1, wl1b = 0.935f * hw1;
                    AddQuad(vh, cx1 - wl1a, y1, cx0 - wl0a, y0, cx0 - wl0b, y0, cx1 - wl1b, y1, shoulderCol);
                    AddQuad(vh, cx1 + wl1b, y1, cx0 + wl0b, y0, cx0 + wl0a, y0, cx1 + wl1a, y1, shoulderCol);

                    // 6. Tapered Scrolling Lane Dividers (+/- 0.333 * hw)
                    if (drawDash)
                    {
                        float dw0 = 0.017f * hw0;
                        float dw1 = 0.017f * hw1;
                        float lCenter0 = cx0 - 0.333f * hw0;
                        float lCenter1 = cx1 - 0.333f * hw1;
                        float rCenter0 = cx0 + 0.333f * hw0;
                        float rCenter1 = cx1 + 0.333f * hw1;
                        AddQuad(vh, lCenter1 - dw1, y1, lCenter0 - dw0, y0, lCenter0 + dw0, y0, lCenter1 + dw1, y1, dashCol);
                        AddQuad(vh, rCenter1 - dw1, y1, rCenter0 - dw0, y0, rCenter0 + dw0, y0, rCenter1 + dw1, y1, dashCol);
                    }
                }

                // 7. Golden sunset horizon haze bridging distant road smoothly into sky-horizon-bg
                Color32 fogClear = new Color32(244, 210, 148, 0);
                Color32 fogGlow = new Color32(244, 212, 154, 150);
                float hy = HorizonY + oy;
                AddGradQuad(vh, minX, hy - 58f, minX, hy, maxX, hy, maxX, hy - 58f, fogClear, fogGlow);
                AddGradQuad(vh, minX, hy, minX, hy + 14f, maxX, hy + 14f, maxX, hy, fogGlow, fogClear);
            }

            static void AddQuad(VertexHelper vh, float xBL, float yBL, float xTL, float yTL,
                float xTR, float yTR, float xBR, float yBR, Color32 col)
            {
                int idx = vh.currentVertCount;
                vh.AddVert(new Vector3(xBL, yBL, 0f), col, Vector2.zero);
                vh.AddVert(new Vector3(xTL, yTL, 0f), col, new Vector2(0f, 1f));
                vh.AddVert(new Vector3(xTR, yTR, 0f), col, Vector2.one);
                vh.AddVert(new Vector3(xBR, yBR, 0f), col, new Vector2(1f, 0f));
                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx, idx + 2, idx + 3);
            }

            static void AddGradQuad(VertexHelper vh, float xBL, float yBL, float xTL, float yTL,
                float xTR, float yTR, float xBR, float yBR, Color32 colBottom, Color32 colTop)
            {
                int idx = vh.currentVertCount;
                vh.AddVert(new Vector3(xBL, yBL, 0f), colBottom, Vector2.zero);
                vh.AddVert(new Vector3(xTL, yTL, 0f), colTop, new Vector2(0f, 1f));
                vh.AddVert(new Vector3(xTR, yTR, 0f), colTop, Vector2.one);
                vh.AddVert(new Vector3(xBR, yBR, 0f), colBottom, new Vector2(1f, 0f));
                vh.AddTriangle(idx, idx + 1, idx + 2);
                vh.AddTriangle(idx, idx + 2, idx + 3);
            }
        }

        MinigameStageShell shell;
        Sprite roundedSpCache;
        Sprite shadowSpCache;

        // 4 character variants x 6 poses (Run0, Run1, Run2, Run3, Jump, Slide)
        readonly Sprite[,] runnerPoses = new Sprite[4, 6];

        // Loaded 2.5D sprites
        Sprite skyHorizonSp;
        Sprite roadBgSp;
        Sprite vinbusRearSp;
        Sprite treeSp;
        Sprite lampSp;
        Sprite busStopSignSp;
        Sprite lowBarricadeSp;
        Sprite highBarrierSp;
        Sprite scooterSp;
        Sprite puddleSp;
        Sprite coinSp;
        Sprite boostSp;

        // Scene Hierarchy
        RectTransform stageRoot;
        RectTransform skyBackdropRt;
        PerspectiveRoadGraphic roadGraphic;
        RectTransform depthWorldLayer;
        RectTransform speedLinesLayer;
        readonly RectTransform[] speedStreaks = new RectTransform[6];

        // VinBus 08 ahead on center lane
        RectTransform busRt;
        Image busImg;
        Image busShadowImg;

        // Player back-view runner
        RectTransform playerRt;
        RectTransform playerSpriteRt;
        Image playerImg;
        Image playerShadowImg;

        // Pooled 2.5D entities (obstacles, coins, boosts, roadside trees/lamps/signs)
        readonly List<RoadEntity> activeEntities = new List<RoadEntity>(48);
        readonly Stack<RoadEntity> entityPool = new Stack<RoadEntity>(32);

        // Mode-select intro card
        GameObject modeIntroOverlay;
        TextMeshProUGUI modeIntroRecordText;

        // Minimal HUD
        readonly Image[] heartPips = new Image[3];
        TextMeshProUGUI coinHudText;
        TextMeshProUGUI comboHudText;
        TextMeshProUGUI progressTopText;
        TextMeshProUGUI distanceBadgeText;
        Image progressBarFill;
        GameObject turboBarGo;
        Image turboBarFill;
        TextMeshProUGUI calloutText;
        float calloutTimer;
        float calloutPopTimer;
        GameObject controlHintPill;
        float controlHintFadeTimer;

        // Swipe input tracking
        bool pointerDown;
        Vector2 pointerDownLocal;

        // Active Run State
        RunMode activeMode = RunMode.Chase;
        bool playing;
        bool waitingResult;
        int activeVariantIdx;

        int currentLane = 1;
        float visualLaneOffset;
        float jumpTimer;
        float slideTimer;
        float bufferedJumpTimer;
        float bufferedSlideTimer;
        float stunTimer;
        float boostTimer;
        float invulnTimer;

        float runDistanceMeters;
        float roadScrollZ;
        float busDistance;
        float currentSpeedMps;
        int staminaHearts;
        int roadCoinsCollected;
        int dodgeCombo;
        int obstaclesCleared;
        int currentStageIdx = 1;

        float nextPatternMeter;
        float nextBoostMeter;
        bool spawnedSign300;
        bool spawnedSign700;
        bool spawnedSign1000;
        float sceneryCycleAccum;
        bool sceneryNextTree = true;
        float stepAnimTimer;
        float screenShakeFlash;
        MinigameResult pendingResult;

        public void BuildStage(
            Transform canvasRoot,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite parkBgSp, Sprite busBodySp, Sprite busWheelSp,
            Sprite barricadeSprite, Sprite puddleSprite, Sprite roundedSp, Sprite shadowSp)
        {
            roundedSpCache = roundedSp;
            shadowSpCache = shadowSp;
            LoadBusChaseAssets(barricadeSprite, puddleSprite);

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ07_BusChase",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(StageW, StageH));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            stageRoot = shell.StageViewport;
            if (shell.StageBackground != null)
            {
                shell.StageBackground.color = new Color(0.95f, 0.72f, 0.45f, 1f);
                shell.StageBackground.preserveAspect = false;
            }

            // 1. Parallax Sunset Skyline Backdrop (sky-horizon-bg, wider 1180x700 so horizon stays crisp at Y=395)
            var skyImg = UiFactory.CreatePanel("SkyHorizonBackdrop", stageRoot, Color.white, skyHorizonSp ?? roadBgSp ?? parkBgSp, false);
            skyImg.preserveAspect = false;
            skyBackdropRt = skyImg.rectTransform;
            skyBackdropRt.anchorMin = skyBackdropRt.anchorMax = skyBackdropRt.pivot = new Vector2(0.5f, 0.5f);
            skyBackdropRt.anchoredPosition = Vector2.zero;
            skyBackdropRt.sizeDelta = new Vector2(1180f, StageH);

            // 2. Real-time 60fps 3D Perspective Boulevard Graphic
            var roadGo = new GameObject("PerspectiveBoulevard3D", typeof(RectTransform), typeof(CanvasRenderer), typeof(PerspectiveRoadGraphic));
            roadGo.transform.SetParent(stageRoot, false);
            var roadRt = roadGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(roadRt);
            roadGraphic = roadGo.GetComponent<PerspectiveRoadGraphic>();
            roadGraphic.raycastTarget = false;

            // 3. Unified Depth-Sorted 2.5D Entity World Layer (VinBus + Trees + Obstacles + Items + Player)
            var worldGo = new GameObject("World25DLayer", typeof(RectTransform));
            worldGo.transform.SetParent(stageRoot, false);
            depthWorldLayer = worldGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(depthWorldLayer);

            BuildVinBusActor();
            BuildPlayerRunnerActor();

            // 4. Turbo Boost Speed Lines along screen borders
            var slGo = new GameObject("SpeedLinesLayer", typeof(RectTransform));
            slGo.transform.SetParent(stageRoot, false);
            speedLinesLayer = slGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(speedLinesLayer);
            for (int i = 0; i < speedStreaks.Length; i++)
            {
                bool rightSide = i % 2 == 1;
                var st = UiFactory.CreatePanel($"SpeedLine_{i}", speedLinesLayer, new Color(0.76f, 0.96f, 1f, 0.55f), roundedSp, false);
                st.rectTransform.anchorMin = st.rectTransform.anchorMax = Vector2.zero;
                st.rectTransform.anchoredPosition = new Vector2(rightSide ? 1055f - (i * 12f) : 55f + (i * 12f), 260f + (i % 3) * 110f);
                st.rectTransform.sizeDelta = new Vector2(5f, 92f);
                speedStreaks[i] = st.rectTransform;
            }
            speedLinesLayer.gameObject.SetActive(false);

            // 5. Swipe Input Overlay (under HUD & Mode overlay)
            var swipeGo = UiFactory.CreatePanel("SwipeInputCatcher", stageRoot, new Color(1f, 1f, 1f, 0f), null, true);
            UiFactory.StretchFill(swipeGo.rectTransform);
            var trig = swipeGo.gameObject.AddComponent<EventTrigger>();
            AddPointerEvent(trig, EventTriggerType.PointerDown, OnStagePointerDown);
            AddPointerEvent(trig, EventTriggerType.PointerUp, OnStagePointerUp);

            // 6. Minimal Studio HUD + Compact Mode-Select Overlay + Clickable Top-Right Esc
            BuildMinimalHud(displayBold, bodyFont, bodyBold, woodBtnSp, roundedSp);
            BuildModeIntroOverlay(displayBold, bodyFont, bodyBold, sectionBoxSp, woodBtnSp, greenBtnSp);
            stageRoot.Find("BtnEsc")?.SetAsLastSibling();
        }

        void LoadBusChaseAssets(Sprite fallbackBarricade, Sprite fallbackPuddle)
        {
            skyHorizonSp = Resources.Load<Sprite>("Minigames/BusChase/sky-horizon-bg");
            roadBgSp = Resources.Load<Sprite>("Minigames/BusChase/road-horizon-bg");
            vinbusRearSp = Resources.Load<Sprite>("Minigames/BusChase/vinbus-rear");
            treeSp = Resources.Load<Sprite>("Minigames/BusChase/roadside-tree");
            lampSp = Resources.Load<Sprite>("Minigames/BusChase/roadside-lamp");
            busStopSignSp = Resources.Load<Sprite>("Minigames/BusChase/bus-stop-sign");
            lowBarricadeSp = Resources.Load<Sprite>("Minigames/BusChase/obs-low-barricade") ?? fallbackBarricade;
            highBarrierSp = Resources.Load<Sprite>("Minigames/BusChase/obs-high-barrier");
            scooterSp = Resources.Load<Sprite>("Minigames/BusChase/obs-parked-scooter");
            puddleSp = Resources.Load<Sprite>("Minigames/BusChase/obs-puddle") ?? fallbackPuddle;
            coinSp = Resources.Load<Sprite>("Minigames/BusChase/item-coin");
            boostSp = Resources.Load<Sprite>("Minigames/BusChase/item-iced-tea-boost");

            string[] poseNames = { "run0", "run1", "run2", "run3", "jump", "slide" };
            for (int v = 0; v < 4; v++)
            {
                for (int p = 0; p < 6; p++)
                    runnerPoses[v, p] = Resources.Load<Sprite>($"Minigames/BusChase/runner-{v}-{poseNames[p]}");
            }
        }

        void BuildVinBusActor()
        {
            var busGo = new GameObject("VinBus08Rear", typeof(RectTransform));
            busGo.transform.SetParent(depthWorldLayer, false);
            busRt = busGo.GetComponent<RectTransform>();
            busRt.anchorMin = busRt.anchorMax = Vector2.zero;
            busRt.pivot = new Vector2(0.5f, 0f);
            busRt.sizeDelta = new Vector2(214f, 232f);

            busShadowImg = UiFactory.CreatePanel("BusShadow", busRt, new Color(0.02f, 0.03f, 0.05f, 0.50f), shadowSpCache, false);
            busShadowImg.rectTransform.anchorMin = busShadowImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            busShadowImg.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            busShadowImg.rectTransform.sizeDelta = new Vector2(216f, 28f);

            busImg = UiFactory.CreatePanel("BusSprite", busRt, Color.white, vinbusRearSp, false);
            busImg.preserveAspect = true;
            UiFactory.StretchFill(busImg.rectTransform);
        }

        void BuildPlayerRunnerActor()
        {
            var pGo = new GameObject("RunnerAnchor", typeof(RectTransform));
            pGo.transform.SetParent(depthWorldLayer, false);
            playerRt = pGo.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = Vector2.zero;
            playerRt.pivot = new Vector2(0.5f, 0f);
            playerRt.sizeDelta = new Vector2(168f, 168f);

            playerShadowImg = UiFactory.CreatePanel("PlayerShadow", playerRt, new Color(0.03f, 0.04f, 0.06f, 0.52f), shadowSpCache, false);
            playerShadowImg.rectTransform.anchorMin = playerShadowImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            playerShadowImg.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            playerShadowImg.rectTransform.sizeDelta = new Vector2(82f, 22f);

            playerImg = UiFactory.CreatePanel("PlayerSprite", playerRt, Color.white, runnerPoses[0, 0], false);
            playerImg.preserveAspect = true;
            playerSpriteRt = playerImg.rectTransform;
            playerSpriteRt.anchorMin = playerSpriteRt.anchorMax = new Vector2(0.5f, 0f);
            playerSpriteRt.pivot = new Vector2(0.5f, 0f);
            playerSpriteRt.anchoredPosition = Vector2.zero;
            playerSpriteRt.sizeDelta = new Vector2(168f, 168f);
        }

        void BuildMinimalHud(TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite woodBtnSp, Sprite roundedSp)
        {
            // Top-Left: 3 Nhịp Chạy pips + Collected Coins + Combo
            var leftPill = UiFactory.CreatePanel("LeftHudPill", stageRoot, new Color(0.11f, 0.14f, 0.18f, 0.86f), roundedSp, false);
            leftPill.rectTransform.anchorMin = leftPill.rectTransform.anchorMax = leftPill.rectTransform.pivot = new Vector2(0f, 1f);
            leftPill.rectTransform.anchoredPosition = new Vector2(14f, -12f);
            leftPill.rectTransform.sizeDelta = new Vector2(268f, 40f);

            for (int i = 0; i < 3; i++)
            {
                var pip = UiFactory.CreatePanel($"HeartPip_{i}", leftPill.transform, new Color(0.26f, 0.90f, 0.48f, 1f), roundedSp, false);
                pip.rectTransform.anchorMin = pip.rectTransform.anchorMax = new Vector2(0.08f + i * 0.085f, 0.50f);
                pip.rectTransform.sizeDelta = new Vector2(16f, 16f);
                heartPips[i] = pip;
            }

            if (coinSp != null)
            {
                var cIcon = UiFactory.CreatePanel("CoinHudIcon", leftPill.transform, Color.white, coinSp, false);
                cIcon.preserveAspect = true;
                cIcon.rectTransform.anchorMin = cIcon.rectTransform.anchorMax = new Vector2(0.38f, 0.50f);
                cIcon.rectTransform.sizeDelta = new Vector2(22f, 22f);
            }

            coinHudText = UiFactory.CreateText("CoinHudTxt", leftPill.transform, "0",
                bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            coinHudText.rectTransform.anchorMin = new Vector2(0.45f, 0f);
            coinHudText.rectTransform.anchorMax = new Vector2(0.68f, 1f);
            coinHudText.rectTransform.offsetMin = Vector2.zero;
            coinHudText.rectTransform.offsetMax = Vector2.zero;

            comboHudText = UiFactory.CreateText("ComboHudTxt", leftPill.transform, "",
                bodyBold, 13.5f, new Color(0.48f, 0.96f, 1f, 1f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            comboHudText.rectTransform.anchorMin = new Vector2(0.66f, 0f);
            comboHudText.rectTransform.anchorMax = new Vector2(0.95f, 1f);
            comboHudText.rectTransform.offsetMin = Vector2.zero;
            comboHudText.rectTransform.offsetMax = Vector2.zero;

            // Top-Center: Route / Distance Progress Pill + Bus Distance Badge
            var centerPill = UiFactory.CreatePanel("RouteProgressPill", stageRoot, new Color(0.11f, 0.14f, 0.18f, 0.86f), roundedSp, false);
            centerPill.rectTransform.anchorMin = centerPill.rectTransform.anchorMax = centerPill.rectTransform.pivot = new Vector2(0.5f, 1f);
            centerPill.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            centerPill.rectTransform.sizeDelta = new Vector2(436f, 40f);

            progressTopText = UiFactory.CreateText("RouteTxt", centerPill.transform, "Chặng 1/3 · 0 / 1.000m",
                bodyBold, 12.5f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            progressTopText.rectTransform.anchorMin = new Vector2(0.04f, 0.36f);
            progressTopText.rectTransform.anchorMax = new Vector2(0.68f, 0.96f);
            progressTopText.rectTransform.offsetMin = Vector2.zero;
            progressTopText.rectTransform.offsetMax = Vector2.zero;

            distanceBadgeText = UiFactory.CreateText("BusDistTxt", centerPill.transform, "Cách buýt: 35m",
                bodyBold, 12.5f, new Color(1f, 0.86f, 0.36f, 1f), TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            distanceBadgeText.rectTransform.anchorMin = new Vector2(0.64f, 0.36f);
            distanceBadgeText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            distanceBadgeText.rectTransform.offsetMin = Vector2.zero;
            distanceBadgeText.rectTransform.offsetMax = Vector2.zero;

            var track = UiFactory.CreatePanel("RouteTrack", centerPill.transform, new Color(0.05f, 0.06f, 0.09f, 1f), roundedSp, false);
            track.rectTransform.anchorMin = new Vector2(0.04f, 0.12f);
            track.rectTransform.anchorMax = new Vector2(0.96f, 0.30f);
            track.rectTransform.offsetMin = Vector2.zero;
            track.rectTransform.offsetMax = Vector2.zero;

            progressBarFill = UiFactory.CreatePanel("RouteFill", track.transform, new Color(0.24f, 0.84f, 0.46f, 1f), roundedSp, false);
            progressBarFill.rectTransform.anchorMin = Vector2.zero;
            progressBarFill.rectTransform.anchorMax = new Vector2(0.02f, 1f);
            progressBarFill.rectTransform.offsetMin = Vector2.zero;
            progressBarFill.rectTransform.offsetMax = Vector2.zero;

            // Slim Turbo gauge under center pill (only shown during Trà Đá Boost)
            var turboBg = UiFactory.CreatePanel("TurboBar", stageRoot, new Color(0.10f, 0.12f, 0.16f, 0.84f), roundedSp, false);
            turboBarGo = turboBg.gameObject;
            turboBg.rectTransform.anchorMin = turboBg.rectTransform.anchorMax = turboBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            turboBg.rectTransform.anchoredPosition = new Vector2(0f, -56f);
            turboBg.rectTransform.sizeDelta = new Vector2(220f, 10f);
            turboBarFill = UiFactory.CreatePanel("TurboFill", turboBg.transform, new Color(0.26f, 0.90f, 1f, 1f), roundedSp, false);
            UiFactory.StretchFill(turboBarFill.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
            turboBarGo.SetActive(false);

            // Top-Right: Plain Esc button
            var escBtn = UiFactory.CreateCozyButton("BtnEsc", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.2f, true);
            var escRt = escBtn.GetComponent<RectTransform>();
            escRt.anchorMin = escRt.anchorMax = escRt.pivot = new Vector2(1f, 1f);
            escRt.anchoredPosition = new Vector2(-14f, -12f);
            escRt.sizeDelta = new Vector2(64f, 40f);
            escBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });

            // Center Callout with dark readable badge so bright sky never washes it out
            var calloutBadge = UiFactory.CreatePanel("CenterCalloutPill", stageRoot, new Color(0.08f, 0.10f, 0.14f, 0.78f), roundedSp, false);
            calloutBadge.rectTransform.anchorMin = calloutBadge.rectTransform.anchorMax = new Vector2(0.5f, 0.78f);
            calloutBadge.rectTransform.sizeDelta = new Vector2(460f, 44f);
            calloutText = UiFactory.CreateText("CenterCallout", calloutBadge.transform, "",
                displayBold, 22f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(calloutText.rectTransform, 14f, 2f, 14f, 2f);
            var outl = calloutText.gameObject.AddComponent<Outline>();
            outl.effectColor = new Color(0.05f, 0.06f, 0.09f, 0.95f);
            outl.effectDistance = new Vector2(1.6f, -1.6f);
            calloutBadge.gameObject.SetActive(false);

            // Subtle temporary control hint pill at bottom-center
            var hintPill = UiFactory.CreatePanel("ControlHintPill", stageRoot, new Color(0.10f, 0.12f, 0.16f, 0.80f), roundedSp, false);
            controlHintPill = hintPill.gameObject;
            hintPill.rectTransform.anchorMin = hintPill.rectTransform.anchorMax = hintPill.rectTransform.pivot = new Vector2(0.5f, 0f);
            hintPill.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            hintPill.rectTransform.sizeDelta = new Vector2(440f, 30f);
            var hTxt = UiFactory.CreateText("HintTxt", hintPill.transform, "[A / D] Lách làn  ·  [W / Space] Nhảy  ·  [S] Cúi trượt",
                bodyBold, 12f, new Color(0.92f, 0.96f, 0.98f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(hTxt.rectTransform, 8f, 2f, 8f, 2f);
        }

        void BuildModeIntroOverlay(TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp)
        {
            var dim = UiFactory.CreatePanel("ModeSelectOverlay", stageRoot, new Color(0.06f, 0.07f, 0.10f, 0.66f), null, true);
            modeIntroOverlay = dim.gameObject;
            UiFactory.StretchFill(dim.rectTransform);

            var card = UiFactory.CreatePanel("ModeSelectCard", dim.transform, Color.white, sectionBoxSp, false, 1.3f);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(650f, 282f);

            var title = UiFactory.CreateText("Title", card.transform, "ĐUỔI CHUYẾN VINBUS 08",
                displayBold, 22f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(-40f, 36f);

            var desc = UiFactory.CreateText("Desc", card.transform,
                "• <b>[A / D]</b> Lách 3 làn · <b>[W / Space]</b> Nhảy qua rào · <b>[S]</b> Trượt gầm\n" +
                "• Nhặt <b>Trà Đá</b> kích hoạt <b>Turbo Boost</b> bứt tốc bắt kịp xe buýt!",
                bodyFont, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            desc.lineSpacing = 8f;
            desc.rectTransform.anchorMin = new Vector2(0.04f, 0.44f);
            desc.rectTransform.anchorMax = new Vector2(0.96f, 0.78f);
            desc.rectTransform.offsetMin = Vector2.zero;
            desc.rectTransform.offsetMax = Vector2.zero;

            modeIntroRecordText = UiFactory.CreateText("EndlessRecordTxt", card.transform, "",
                bodyBold, 13.5f, new Color(0.18f, 0.46f, 0.24f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            modeIntroRecordText.rectTransform.anchorMin = new Vector2(0.06f, 0.30f);
            modeIntroRecordText.rectTransform.anchorMax = new Vector2(0.94f, 0.42f);
            modeIntroRecordText.rectTransform.offsetMin = Vector2.zero;
            modeIntroRecordText.rectTransform.offsetMax = Vector2.zero;

            var chaseBtn = UiFactory.CreateCozyButton("BtnChaseMode", card.transform, "ĐUỔI CHUYẾN 08 (1.000m)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 14.5f, 1.35f, true);
            var chRt = chaseBtn.GetComponent<RectTransform>();
            chRt.anchorMin = chRt.anchorMax = new Vector2(0.28f, 0.16f);
            chRt.sizeDelta = new Vector2(246f, 44f);
            chaseBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                BeginRun(RunMode.Chase);
            });

            var endBtn = UiFactory.CreateCozyButton("BtnEndlessMode", card.transform, "CHẠY VÔ TẬN (ENDLESS)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14.5f, 1.35f, true);
            var enRt = endBtn.GetComponent<RectTransform>();
            enRt.anchorMin = enRt.anchorMax = new Vector2(0.72f, 0.16f);
            enRt.sizeDelta = new Vector2(236f, 44f);
            endBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                BeginRun(RunMode.Endless);
            });

            modeIntroOverlay.SetActive(false);
        }

        static void AddPointerEvent(EventTrigger trig, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> cb)
        {
            var e = new EventTrigger.Entry { eventID = type };
            e.callback.AddListener(cb);
            trig.triggers.Add(e);
        }

        int ResolvePlayerVariantIndex()
        {
            var profile = GameSession.HasInstance ? GameSession.Instance.CurrentSlot?.profile : null;
            if (profile == null) return 0;
            if (profile.gender == GenderId.Female)
                return profile.hairId == GameIds.HAIR_FEMALE_BOB ? 3 : 2;
            return profile.hairId == GameIds.HAIR_MALE_BUZZ ? 1 : 0;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            activeVariantIdx = ResolvePlayerVariantIndex();
            ClearWorldEntities();
            playing = false;
            waitingResult = false;
            currentLane = 1;
            visualLaneOffset = LaneOffsets[1];
            jumpTimer = 0f;
            slideTimer = 0f;
            bufferedJumpTimer = 0f;
            bufferedSlideTimer = 0f;
            stunTimer = 0f;
            boostTimer = 0f;
            invulnTimer = 0f;
            runDistanceMeters = 0f;
            roadScrollZ = 0f;
            busDistance = StartBusDistance;
            staminaHearts = 3;
            roadCoinsCollected = 0;
            dodgeCombo = 0;
            obstaclesCleared = 0;
            currentStageIdx = 1;
            stepAnimTimer = 0f;
            calloutTimer = 0f;
            if (calloutText != null)
            {
                calloutText.text = "";
                calloutText.transform.parent.gameObject.SetActive(false);
            }
            if (speedLinesLayer != null) speedLinesLayer.gameObject.SetActive(false);

            SeedInitialScenery();
            ApplyPlayerPose(RunnerPose.Run0);
            roadGraphic?.ForceRefresh(roadScrollZ, 0f);
            RefreshPerspectiveEntities(0f);

            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            int bestRec = slot != null ? slot.bestBusRunMeters : 0;
            if (modeIntroRecordText != null)
            {
                modeIntroRecordText.text = bestRec > 0
                    ? $"Kỷ lục Chạy Vô Tận: <b>{bestRec:N0}m</b>"
                    : "Bắt kịp chuyến 08 để mở khóa <b>Fast-Travel về Xóm trọ miễn phí!</b>";
            }

            shell.ShowStageOnly();
            if (modeIntroOverlay != null) modeIntroOverlay.SetActive(true);
        }

        void BeginRun(RunMode mode)
        {
            activeMode = mode;
            if (modeIntroOverlay != null) modeIntroOverlay.SetActive(false);
            playing = true;
            waitingResult = false;
            currentLane = 1;
            visualLaneOffset = LaneOffsets[1];
            jumpTimer = 0f;
            slideTimer = 0f;
            bufferedJumpTimer = 0f;
            bufferedSlideTimer = 0f;
            stunTimer = 0f;
            boostTimer = 0f;
            invulnTimer = 0f;
            runDistanceMeters = 0f;
            busDistance = StartBusDistance;
            staminaHearts = 3;
            roadCoinsCollected = 0;
            dodgeCombo = 0;
            obstaclesCleared = 0;
            currentStageIdx = 1;
            nextPatternMeter = 28f;
            nextBoostMeter = 110f;
            spawnedSign300 = false;
            spawnedSign700 = false;
            spawnedSign1000 = false;
            controlHintFadeTimer = 4.5f;
            if (controlHintPill != null) controlHintPill.SetActive(true);

            ClearGameplayObstaclesOnly();
            ShowCallout(mode == RunMode.Chase ? "CHẶNG 1 · XUẤT PHÁT!" : "CHẠY VÔ TẬN · BỨT TỐC!", new Color(0.55f, 0.98f, 0.68f, 1f));
            roadGraphic?.ForceRefresh(roadScrollZ, 0f);
            RefreshPerspectiveEntities(0f);
        }

        /// <summary>Chuẩn bị trạng thái giữa màn chạy đuổi xe buýt để kiểm chứng và chụp ảnh UI.</summary>
        public void PrepareShowcaseForTesting()
        {
            if (!IsRunning) return;
            shell?.ShowStageOnly();
            BeginRun(RunMode.Chase);
            runDistanceMeters = 460f;
            roadScrollZ = 0.24f;
            currentStageIdx = 2;
            busDistance = 30f;
            roadCoinsCollected = 18;
            dodgeCombo = 7;
            staminaHearts = 3;
            currentLane = 1;
            visualLaneOffset = LaneOffsets[1];
            stepAnimTimer = 0f;
            ClearGameplayObstaclesOnly();

            // Place clear readable showcase props across the 3 wide 2.5D lanes
            SpawnEntity(EntityKind.LowBarricade, 0, LaneOffsets[0], 0.28f, new Vector2(142f, 60f));
            SpawnEntity(EntityKind.HighBarrier, 2, LaneOffsets[2], 0.32f, new Vector2(138f, 146f));
            SpawnEntity(EntityKind.ParkedScooter, 0, LaneOffsets[0], 0.52f, new Vector2(102f, 134f));
            SpawnEntity(EntityKind.Coin, 1, LaneOffsets[1], 0.22f, new Vector2(44f, 44f));
            SpawnEntity(EntityKind.Coin, 1, LaneOffsets[1], 0.32f, new Vector2(44f, 44f));
            SpawnEntity(EntityKind.IcedTeaBoost, 1, LaneOffsets[1], 0.44f, new Vector2(56f, 74f), yOffset: 8f);

            ShowCallout("CHẶNG 2 · LÀNG ĐH TAN TẦM!", new Color(1f, 0.88f, 0.42f, 1f));
            ApplyPlayerPose(RunnerPose.Run0);
            roadGraphic?.ForceRefresh(roadScrollZ, 0f);
            RefreshPerspectiveEntities(0f);
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (modeIntroOverlay != null) modeIntroOverlay.SetActive(false);
            activeMode = RunMode.Chase;
            runDistanceMeters = 860f;
            busDistance = 0f;
            roadCoinsCollected = 24;
            obstaclesCleared = 18;
            FinishChase(won: true, earlyCatch: true);
            shell?.ConfirmResultForTesting();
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

            if (calloutTimer > 0f && calloutText != null)
            {
                calloutTimer -= dt;
                if (calloutPopTimer > 0f)
                {
                    calloutPopTimer = Mathf.Max(0f, calloutPopTimer - dt * 5f);
                    float sc = 1f + Mathf.Sin(calloutPopTimer * Mathf.PI) * 0.16f;
                    calloutText.rectTransform.localScale = new Vector3(sc, sc, 1f);
                }
                if (calloutTimer <= 0f)
                {
                    calloutText.text = "";
                    calloutText.transform.parent.gameObject.SetActive(false);
                }
            }

            if (screenShakeFlash > 0f && playerImg != null)
            {
                screenShakeFlash = Mathf.Max(0f, screenShakeFlash - dt);
                bool flick = Mathf.Sin(Time.unscaledTime * 34f) > 0f;
                playerImg.color = flick ? new Color(1f, 0.46f, 0.42f, 1f) : Color.white;
            }
            else if (playerImg != null)
            {
                playerImg.color = boostTimer > 0f ? new Color(0.84f, 1f, 0.98f, 1f) : Color.white;
            }

            // While on Mode Select screen, animate subtle lively boulevard scroll + steady jog preview
            if (!playing || waitingResult)
            {
                float previewStep = 0.24f * dt;
                roadScrollZ += previewStep;
                UpdateScenerySpawning(previewStep);
                StepSceneryOnly(previewStep);
                UpdateRunnerAnimation(dt, previewOnly: true);
                RefreshPerspectiveEntities(dt);
                return;
            }

            if (controlHintFadeTimer > 0f && controlHintPill != null)
            {
                controlHintFadeTimer -= dt;
                if (controlHintFadeTimer <= 0f) controlHintPill.SetActive(false);
            }

            HandleRunnerInputs(dt);

            // Compute smooth stage speed & zStep (~1.85s Stage 1 horizon->player)
            float baseMps = activeMode == RunMode.Chase
                ? (runDistanceMeters < 300f ? 14.5f : (runDistanceMeters < 700f ? 17.2f : 19.5f))
                : Mathf.Min(25f, 15.0f + runDistanceMeters * 0.0042f);

            float mult = 1f;
            if (boostTimer > 0f) mult = 1.45f;
            else if (stunTimer > 0f) mult = 0.56f;
            else mult += Mathf.Min(0.14f, dodgeCombo * 0.008f);

            currentSpeedMps = baseMps * mult;
            float zStep = (currentSpeedMps * 0.032f) * dt;
            roadScrollZ += zStep;
            runDistanceMeters += currentSpeedMps * dt;

            if (stunTimer > 0f) stunTimer = Mathf.Max(0f, stunTimer - dt);
            if (invulnTimer > 0f) invulnTimer = Mathf.Max(0f, invulnTimer - dt);
            if (boostTimer > 0f)
            {
                boostTimer = Mathf.Max(0f, boostTimer - dt);
                UpdateSpeedLines(dt);
                if (boostTimer <= 0f && speedLinesLayer != null) speedLinesLayer.gameObject.SetActive(false);
            }

            // Bus distance dynamics (Chase mode)
            if (activeMode == RunMode.Chase)
            {
                if (boostTimer > 0f)
                    busDistance = Mathf.Max(0f, busDistance - 4.4f * dt);
                else if (stunTimer <= 0f)
                {
                    float catchRate = runDistanceMeters >= 700f ? 0.85f : (runDistanceMeters >= 300f ? 0.45f : 0.30f);
                    catchRate += Mathf.Min(0.40f, dodgeCombo * 0.025f);
                    busDistance = Mathf.Max(0f, busDistance - catchRate * dt);
                }

                CheckStageTransitions();
            }

            UpdateScenerySpawning(zStep);
            UpdatePatternSpawning();
            StepEntitiesAndCollisions(zStep, dt);
            UpdateRunnerAnimation(dt, previewOnly: false);
            RefreshPerspectiveEntities(dt);

            if (activeMode == RunMode.Chase)
            {
                if (busDistance <= 0f)
                {
                    FinishChase(won: true, earlyCatch: true);
                    return;
                }
                if (busDistance >= EscapeBusDistance || staminaHearts <= 0)
                {
                    FinishChase(won: false, earlyCatch: false);
                    return;
                }
                if (runDistanceMeters >= ChaseTotalMeters)
                {
                    FinishChase(won: busDistance <= StopWinMarginMeters, earlyCatch: false);
                }
            }
            else if (staminaHearts <= 0)
            {
                FinishEndless();
            }
        }

        void HandleRunnerInputs(float dt)
        {
            if (Time.frameCount == InputContextManager.LastChangedFrame) return;

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                TryShiftLane(-1);
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                TryShiftLane(+1);

            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space))
                bufferedJumpTimer = 0.18f;
            else
                bufferedJumpTimer = Mathf.Max(0f, bufferedJumpTimer - dt);

            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                if (jumpTimer > 0f)
                {
                    jumpTimer = 0f;
                    slideTimer = SlideDuration;
                }
                else
                {
                    bufferedSlideTimer = 0.18f;
                }
            }
            else
            {
                bufferedSlideTimer = Mathf.Max(0f, bufferedSlideTimer - dt);
            }

            if (bufferedJumpTimer > 0f && jumpTimer <= 0f)
            {
                bufferedJumpTimer = 0f;
                slideTimer = 0f;
                jumpTimer = JumpDuration;
                MinigameAudioController.EnsureInstance()?.PlayPop();
            }
            else if (bufferedSlideTimer > 0f && jumpTimer <= 0f && slideTimer <= 0f)
            {
                bufferedSlideTimer = 0f;
                slideTimer = SlideDuration;
                MinigameAudioController.EnsureInstance()?.PlayStep();
            }

            if (jumpTimer > 0f) jumpTimer = Mathf.Max(0f, jumpTimer - dt);
            if (slideTimer > 0f) slideTimer = Mathf.Max(0f, slideTimer - dt);
        }

        void TryShiftLane(int delta)
        {
            int next = Mathf.Clamp(currentLane + delta, 0, 2);
            if (next != currentLane)
            {
                currentLane = next;
                MinigameAudioController.EnsureInstance()?.PlayStep();
            }
        }

        void OnStagePointerDown(BaseEventData data)
        {
            if (!playing || waitingResult) return;
            if (data is PointerEventData pe && RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRoot, pe.position, pe.pressEventCamera, out var lp))
            {
                pointerDown = true;
                pointerDownLocal = lp;
            }
        }

        void OnStagePointerUp(BaseEventData data)
        {
            if (!pointerDown || !playing || waitingResult) return;
            pointerDown = false;
            if (data is PointerEventData pe && RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRoot, pe.position, pe.pressEventCamera, out var lp))
            {
                Vector2 delta = lp - pointerDownLocal;
                if (delta.magnitude < 24f) return;
                if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                    TryShiftLane(delta.x > 0f ? +1 : -1);
                else if (delta.y > 0f)
                    bufferedJumpTimer = 0.18f;
                else
                {
                    if (jumpTimer > 0f) { jumpTimer = 0f; slideTimer = SlideDuration; }
                    else bufferedSlideTimer = 0.18f;
                }
            }
        }

        void CheckStageTransitions()
        {
            int nextStage = runDistanceMeters < 300f ? 1 : (runDistanceMeters < 700f ? 2 : 3);
            if (nextStage != currentStageIdx)
            {
                currentStageIdx = nextStage;
                ShowCallout(currentStageIdx == 2
                    ? "CHẶNG 2 · LÀNG ĐH TAN TẦM!"
                    : "CHẶNG 3 · NƯỚC RÚT VỀ TRẠM!",
                    currentStageIdx == 2 ? new Color(1f, 0.86f, 0.38f, 1f) : new Color(0.54f, 0.96f, 1f, 1f));
                MinigameAudioController.EnsureInstance()?.PlayAlertWhistle();
            }

            if (runDistanceMeters >= 245f && !spawnedSign300)
            {
                spawnedSign300 = true;
                SpawnEntity(EntityKind.BusStopSign, 2, +1.16f, 1.0f, new Vector2(44f, 148f));
            }
            if (runDistanceMeters >= 645f && !spawnedSign700)
            {
                spawnedSign700 = true;
                SpawnEntity(EntityKind.BusStopSign, 2, +1.16f, 1.0f, new Vector2(44f, 148f));
            }
            if (runDistanceMeters >= 945f && !spawnedSign1000)
            {
                spawnedSign1000 = true;
                SpawnEntity(EntityKind.BusStopSign, 2, +1.16f, 1.0f, new Vector2(44f, 148f));
            }
        }

        void SeedInitialScenery()
        {
            sceneryCycleAccum = 0f;
            sceneryNextTree = false;
            float[] seedZs = { 0.80f, 0.54f, 0.28f };
            for (int i = 0; i < seedZs.Length; i++)
            {
                bool isTree = i % 2 == 0;
                float off = isTree ? 1.50f : 1.05f;
                Vector2 sz = isTree ? new Vector2(166f, 166f) : new Vector2(68f, 180f);
                SpawnEntity(isTree ? EntityKind.Tree : EntityKind.Lamp, -1, -off, seedZs[i], sz);
                SpawnEntity(isTree ? EntityKind.Tree : EntityKind.Lamp, 3, +off, seedZs[i], sz, flipX: !isTree);
            }
        }

        void UpdateScenerySpawning(float zStep)
        {
            sceneryCycleAccum += zStep;
            if (sceneryCycleAccum >= 0.25f)
            {
                sceneryCycleAccum -= 0.25f;
                bool isTree = sceneryNextTree;
                sceneryNextTree = !sceneryNextTree;
                float off = isTree ? 1.50f : 1.05f;
                Vector2 sz = isTree ? new Vector2(166f, 166f) : new Vector2(68f, 180f);
                SpawnEntity(isTree ? EntityKind.Tree : EntityKind.Lamp, -1, -off, 1.0f, sz);
                SpawnEntity(isTree ? EntityKind.Tree : EntityKind.Lamp, 3, +off, 1.0f, sz, flipX: !isTree);
            }
        }

        void StepSceneryOnly(float zStep)
        {
            for (int i = activeEntities.Count - 1; i >= 0; i--)
            {
                var ent = activeEntities[i];
                ent.z -= zStep;
                if (ent.z < -0.06f)
                    RecycleEntity(i);
            }
        }

        void UpdatePatternSpawning()
        {
            if (activeMode == RunMode.Chase && runDistanceMeters > ChaseTotalMeters - 45f)
                return;

            if (runDistanceMeters < nextPatternMeter)
                return;

            float spacingMeters = activeMode == RunMode.Chase
                ? (currentStageIdx == 1 ? Random.Range(28f, 35f) : (currentStageIdx == 2 ? Random.Range(24f, 30f) : Random.Range(20f, 27f)))
                : Mathf.Max(18f, Random.Range(22f, 29f) - runDistanceMeters * 0.002f);
            nextPatternMeter = runDistanceMeters + spacingMeters;

            bool spawnBoost = runDistanceMeters >= nextBoostMeter;
            if (spawnBoost)
                nextBoostMeter = runDistanceMeters + Random.Range(115f, 155f);

            int pattern = currentStageIdx == 1 ? Random.Range(0, 4) : Random.Range(0, 6);
            int laneA = Random.Range(0, 3);
            int laneB = (laneA + Random.Range(1, 3)) % 3;
            int openLane = 3 - laneA - laneB;

            switch (pattern)
            {
                case 0: // Low barricade + overhead jump coins + optional boost
                    SpawnEntity(EntityKind.LowBarricade, laneA, LaneOffsets[laneA], 1.0f, new Vector2(142f, 60f));
                    SpawnCoinLine(laneA, zStart: 0.96f, count: 3, stepZ: 0.055f, yOff: 58f);
                    if (spawnBoost) SpawnEntity(EntityKind.IcedTeaBoost, openLane, LaneOffsets[openLane], 1.0f, new Vector2(56f, 74f), yOffset: 8f);
                    break;

                case 1: // High overhead barrier (slide under) + low coin trail underneath
                    SpawnEntity(EntityKind.HighBarrier, laneA, LaneOffsets[laneA], 1.0f, new Vector2(138f, 146f));
                    SpawnCoinLine(laneA, zStart: 0.95f, count: 3, stepZ: 0.055f, yOff: 0f);
                    break;

                case 2: // Puddle + adjacent coin trail
                    SpawnEntity(EntityKind.Puddle, laneA, LaneOffsets[laneA], 1.0f, new Vector2(130f, 44f));
                    SpawnCoinLine(laneB, zStart: 0.95f, count: 3, stepZ: 0.055f, yOff: 0f);
                    if (spawnBoost) SpawnEntity(EntityKind.IcedTeaBoost, openLane, LaneOffsets[openLane], 1.0f, new Vector2(56f, 74f), yOffset: 8f);
                    break;

                case 3: // Parked scooter blocking 1 lane + boost or coin line
                    SpawnEntity(EntityKind.ParkedScooter, laneA, LaneOffsets[laneA], 1.0f, new Vector2(102f, 134f));
                    if (spawnBoost) SpawnEntity(EntityKind.IcedTeaBoost, laneB, LaneOffsets[laneB], 1.0f, new Vector2(56f, 74f), yOffset: 8f);
                    else SpawnCoinLine(laneB, zStart: 0.95f, count: 3, stepZ: 0.055f, yOff: 0f);
                    break;

                case 4: // Double-lane scooter squeeze -> guarantees 1 crisp open lane!
                    SpawnEntity(EntityKind.ParkedScooter, laneA, LaneOffsets[laneA], 1.0f, new Vector2(102f, 134f));
                    SpawnEntity(EntityKind.ParkedScooter, laneB, LaneOffsets[laneB], 1.0f, new Vector2(102f, 134f));
                    if (spawnBoost) SpawnEntity(EntityKind.IcedTeaBoost, openLane, LaneOffsets[openLane], 1.0f, new Vector2(56f, 74f), yOffset: 8f);
                    else SpawnCoinLine(openLane, zStart: 0.95f, count: 3, stepZ: 0.055f, yOff: 0f);
                    break;

                default: // Multi-lane combo: Scooter in laneA, Low Barricade in laneB, High Barrier in openLane!
                    SpawnEntity(EntityKind.ParkedScooter, laneA, LaneOffsets[laneA], 1.0f, new Vector2(102f, 134f));
                    SpawnEntity(EntityKind.LowBarricade, laneB, LaneOffsets[laneB], 1.0f, new Vector2(142f, 60f));
                    SpawnEntity(EntityKind.HighBarrier, openLane, LaneOffsets[openLane], 1.0f, new Vector2(138f, 146f));
                    SpawnCoinLine(openLane, zStart: 0.95f, count: 2, stepZ: 0.06f, yOff: 0f);
                    break;
            }
        }

        void SpawnCoinLine(int lane, float zStart, int count, float stepZ, float yOff)
        {
            for (int c = 0; c < count; c++)
                SpawnEntity(EntityKind.Coin, lane, LaneOffsets[lane], zStart + c * stepZ, new Vector2(44f, 44f), yOffset: yOff);
        }

        RoadEntity SpawnEntity(EntityKind kind, int lane, float laneOffset, float z, Vector2 baseSize, bool flipX = false, float yOffset = 0f)
        {
            RoadEntity ent = entityPool.Count > 0 ? entityPool.Pop() : CreateEntityNode();
            ent.kind = kind;
            ent.lane = lane;
            ent.laneOffset = laneOffset;
            ent.z = z;
            ent.yOffset = yOffset;
            ent.baseSize = baseSize;
            ent.flipX = flipX;
            ent.hitOrCollected = false;

            ent.img.sprite = kind switch
            {
                EntityKind.LowBarricade => lowBarricadeSp,
                EntityKind.HighBarrier => highBarrierSp,
                EntityKind.ParkedScooter => scooterSp,
                EntityKind.Puddle => puddleSp,
                EntityKind.Coin => coinSp,
                EntityKind.IcedTeaBoost => boostSp,
                EntityKind.Tree => treeSp,
                EntityKind.Lamp => lampSp,
                EntityKind.BusStopSign => busStopSignSp,
                _ => coinSp
            };

            ent.shadowSize = kind switch
            {
                EntityKind.LowBarricade => new Vector2(134f, 22f),
                EntityKind.HighBarrier => new Vector2(132f, 22f),
                EntityKind.ParkedScooter => new Vector2(90f, 22f),
                EntityKind.Coin => new Vector2(30f, 12f),
                EntityKind.IcedTeaBoost => new Vector2(44f, 14f),
                EntityKind.Tree => new Vector2(116f, 22f),
                EntityKind.Lamp => new Vector2(42f, 14f),
                EntityKind.BusStopSign => new Vector2(36f, 12f),
                _ => Vector2.zero
            };

            bool showShadow = kind != EntityKind.Puddle && ent.shadowSize.x > 1f;
            if (ent.shadowImg != null)
                ent.shadowImg.gameObject.SetActive(showShadow);

            ent.img.color = Color.white;
            ent.rt.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
            ent.rt.gameObject.SetActive(true);
            activeEntities.Add(ent);
            return ent;
        }

        RoadEntity CreateEntityNode()
        {
            var go = new GameObject("Entity25D", typeof(RectTransform));
            go.transform.SetParent(depthWorldLayer, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0f);

            var shadowImg = UiFactory.CreatePanel("Shadow", rt, new Color(0.03f, 0.04f, 0.06f, 0.42f), shadowSpCache, false);
            shadowImg.rectTransform.anchorMin = shadowImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            shadowImg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            shadowImg.rectTransform.anchoredPosition = Vector2.zero;

            var img = UiFactory.CreatePanel("Sprite", rt, Color.white, null, false);
            img.preserveAspect = true;
            UiFactory.StretchFill(img.rectTransform);

            return new RoadEntity
            {
                rt = rt,
                img = img,
                shadowRt = shadowImg.rectTransform,
                shadowImg = shadowImg
            };
        }

        void StepEntitiesAndCollisions(float zStep, float dt)
        {
            bool isJumpingHigh = jumpTimer > 0.05f && jumpTimer < JumpDuration - 0.07f;
            bool isSliding = slideTimer > 0.03f;

            for (int i = activeEntities.Count - 1; i >= 0; i--)
            {
                var ent = activeEntities[i];
                float prevZ = ent.z;
                ent.z -= zStep;

                // Forgiving visual-matched lane hitbox so last-millisecond swerves escape cleanly!
                bool inLaneBand = Mathf.Abs(visualLaneOffset - ent.laneOffset) < 0.40f;
                bool crossedPlayer = !ent.hitOrCollected && inLaneBand && prevZ >= PlayerZ - 0.038f && ent.z <= PlayerZ + 0.046f;
                if (crossedPlayer)
                {
                    if (ent.kind == EntityKind.Coin)
                    {
                        ent.hitOrCollected = true;
                        roadCoinsCollected++;
                        MinigameAudioController.EnsureInstance()?.PlayPop();
                        RecycleEntity(i);
                        continue;
                    }
                    if (ent.kind == EntityKind.IcedTeaBoost)
                    {
                        ent.hitOrCollected = true;
                        boostTimer = BoostDuration;
                        invulnTimer = BoostDuration + 0.4f;
                        dodgeCombo += 2;
                        if (speedLinesLayer != null) speedLinesLayer.gameObject.SetActive(true);
                        ShowCallout("TRÀ ĐÁ TURBO!", new Color(0.36f, 0.96f, 1f, 1f));
                        MinigameAudioController.EnsureInstance()?.PlaySuccess();
                        RecycleEntity(i);
                        continue;
                    }

                    bool isObstacle = ent.kind == EntityKind.LowBarricade || ent.kind == EntityKind.HighBarrier
                                      || ent.kind == EntityKind.ParkedScooter || ent.kind == EntityKind.Puddle;
                    if (isObstacle)
                    {
                        bool dodged = (ent.kind == EntityKind.LowBarricade && isJumpingHigh)
                                   || (ent.kind == EntityKind.Puddle && isJumpingHigh)
                                   || (ent.kind == EntityKind.HighBarrier && isSliding);

                        if (dodged)
                        {
                            ent.hitOrCollected = true;
                            dodgeCombo++;
                            obstaclesCleared++;
                            if (dodgeCombo > 0 && dodgeCombo % 10 == 0)
                                ShowCallout($"NÉ ĐỈNH ×{dodgeCombo}!", new Color(0.46f, 0.98f, 0.56f, 1f));
                        }
                        else if (invulnTimer > 0f || boostTimer > 0f)
                        {
                            ent.hitOrCollected = true;
                            obstaclesCleared++;
                            MinigameAudioController.EnsureInstance()?.PlayClink();
                        }
                        else
                        {
                            ent.hitOrCollected = true;
                            HandleObstacleHit(ent.kind);
                        }
                    }
                }

                if (ent.z < -0.06f)
                {
                    if (!ent.hitOrCollected && IsGameplayObstacle(ent.kind))
                    {
                        dodgeCombo++;
                        obstaclesCleared++;
                    }
                    RecycleEntity(i);
                }
            }
        }

        static bool IsGameplayObstacle(EntityKind kind)
        {
            return kind == EntityKind.LowBarricade || kind == EntityKind.HighBarrier
                || kind == EntityKind.ParkedScooter || kind == EntityKind.Puddle;
        }

        void HandleObstacleHit(EntityKind kind)
        {
            dodgeCombo = 0;
            screenShakeFlash = 0.55f;
            shell.TriggerShake(8f, 0.22f);

            if (kind == EntityKind.Puddle)
            {
                stunTimer = 0.45f;
                invulnTimer = 0.85f;
                if (activeMode == RunMode.Chase) busDistance += 6f;
                MinigameAudioController.EnsureInstance()?.PlayFail();
                ShowCallout("DẪM VŨNG NƯỚC! +6m", new Color(1f, 0.72f, 0.34f, 1f));
            }
            else
            {
                staminaHearts = Mathf.Max(0, staminaHearts - 1);
                stunTimer = 0.70f;
                invulnTimer = 1.15f;
                if (activeMode == RunMode.Chase) busDistance += 12f;
                MinigameAudioController.EnsureInstance()?.PlayAlertWhistle();
                MinigameAudioController.EnsureInstance()?.PlayFail();
                ShowCallout(kind == EntityKind.HighBarrier ? "ĐỤNG BARIE! Bấm [S] trượt!" : "VA RÀO CHẮN! -1 Nhịp",
                    new Color(1f, 0.40f, 0.36f, 1f));
            }
        }

        void UpdateRunnerAnimation(float dt, bool previewOnly)
        {
            if (!previewOnly && jumpTimer > 0f)
            {
                ApplyPlayerPose(RunnerPose.Jump);
                return;
            }
            if (!previewOnly && slideTimer > 0f)
            {
                ApplyPlayerPose(RunnerPose.Slide);
                return;
            }

            float cycleRate = previewOnly ? 8.5f : (boostTimer > 0f ? 15f : (stunTimer > 0f ? 6f : 11.5f));
            stepAnimTimer += dt * cycleRate;
            int stepIdx = Mathf.FloorToInt(stepAnimTimer) % 4;
            ApplyPlayerPose((RunnerPose)stepIdx);
        }

        void ApplyPlayerPose(RunnerPose pose)
        {
            if (playerImg == null) return;
            Sprite sp = runnerPoses[activeVariantIdx, (int)pose] ?? runnerPoses[0, (int)pose];
            if (sp != null) playerImg.sprite = sp;
        }

        void UpdateSpeedLines(float dt)
        {
            for (int i = 0; i < speedStreaks.Length; i++)
            {
                if (speedStreaks[i] == null) continue;
                var p = speedStreaks[i].anchoredPosition;
                p.y -= 920f * dt;
                if (p.y < -80f) p.y = 720f;
                speedStreaks[i].anchoredPosition = p;
            }
        }

        void RefreshPerspectiveEntities(float dt)
        {
            // 1. Update visual lane glide + subtle camera parallax shift
            float targetOffset = LaneOffsets[currentLane];
            visualLaneOffset = dt > 0f ? Mathf.Lerp(visualLaneOffset, targetOffset, dt * 16f) : targetOffset;
            float camShiftX = -visualLaneOffset * 34f;
            float leanDeg = Mathf.Clamp((targetOffset - visualLaneOffset) * -7f, -6f, 6f);

            if (skyBackdropRt != null)
                skyBackdropRt.anchoredPosition = new Vector2(camShiftX * 0.25f, 0f);
            roadGraphic?.SetScroll(roadScrollZ, camShiftX);

            float tPlayer = ZToT(PlayerZ);
            float py = Mathf.Lerp(HorizonY, 0f, tPlayer);
            float halfWp = Mathf.Lerp(HorizonHalfW, BottomHalfW, tPlayer);
            float px = CenterXAtT(tPlayer, camShiftX) + visualLaneOffset * halfWp;
            float pScale = ScaleAtT(tPlayer);

            if (playerRt != null)
            {
                playerRt.anchoredPosition = new Vector2(px, py);
                playerRt.sizeDelta = new Vector2(168f * pScale, 168f * pScale);
            }

            float jumpY = 0f;
            if (jumpTimer > 0f)
            {
                float norm = 1f - (jumpTimer / JumpDuration);
                jumpY = Mathf.Sin(norm * Mathf.PI) * JumpPeakHeight * pScale;
            }
            else if (slideTimer <= 0f)
            {
                // Crisp subtle vertical stride spring while running straight ahead
                jumpY = Mathf.Abs(Mathf.Sin(stepAnimTimer * Mathf.PI * 0.5f)) * 3.2f * pScale;
            }

            if (playerSpriteRt != null)
            {
                playerSpriteRt.anchoredPosition = new Vector2(0f, jumpY);
                playerSpriteRt.localRotation = Quaternion.Euler(0f, 0f, leanDeg);
                playerSpriteRt.sizeDelta = new Vector2(168f * pScale, 168f * pScale);
            }
            if (playerShadowImg != null)
            {
                float shS = Mathf.Lerp(1f, 0.50f, jumpY / (JumpPeakHeight * pScale + 1f));
                playerShadowImg.rectTransform.localScale = new Vector3(shS, shS, 1f);
            }

            // 2. Position VinBus 08 ahead on center lane based on distance (0m..60m)
            float busZ = activeMode == RunMode.Chase
                ? Mathf.Lerp(0.24f, 0.88f, Mathf.Clamp01(busDistance / EscapeBusDistance))
                : 0.76f;
            float tBus = ZToT(busZ);
            float busY = Mathf.Lerp(HorizonY, 0f, tBus);
            float busScale = ScaleAtT(tBus) * 0.92f;
            float bounce = Mathf.Sin(Time.unscaledTime * 15f) * 2.2f * busScale;

            if (busRt != null)
            {
                busRt.anchoredPosition = new Vector2(CenterXAtT(tBus, camShiftX), busY + bounce);
                busRt.sizeDelta = new Vector2(214f * busScale, 232f * busScale);
                busRt.gameObject.SetActive(activeMode == RunMode.Chase || !playing);
            }

            // 3. Position every road/sidewalk 2.5D entity & ground-projected shadow
            float hoverAnim = Mathf.Sin(Time.unscaledTime * 5.2f) * 3.5f;
            for (int i = 0; i < activeEntities.Count; i++)
            {
                var ent = activeEntities[i];
                float t = ZToT(Mathf.Clamp(ent.z, -0.05f, 1.08f));
                float uy = Mathf.Lerp(HorizonY, 0f, t);
                float halfW = Mathf.Lerp(HorizonHalfW, BottomHalfW, t);
                float ux = CenterXAtT(t, camShiftX) + ent.laneOffset * halfW;
                float s = ScaleAtT(t);
                float dynYOff = ent.yOffset + (ent.kind == EntityKind.IcedTeaBoost ? hoverAnim : 0f);
                ent.rt.anchoredPosition = new Vector2(ux, uy + dynYOff * s);
                ent.rt.sizeDelta = ent.baseSize * s;

                float fadeAlpha = Mathf.Clamp01(t * 7.5f);
                ent.img.color = new Color(1f, 1f, 1f, fadeAlpha);

                if (ent.shadowRt != null && ent.shadowImg != null && ent.shadowImg.gameObject.activeSelf)
                {
                    ent.shadowRt.anchoredPosition = new Vector2(0f, -dynYOff * s);
                    ent.shadowRt.sizeDelta = ent.shadowSize * s;
                    float hoverDim = ent.yOffset > 10f ? 0.65f : 1f;
                    ent.shadowImg.color = new Color(0.03f, 0.04f, 0.06f, 0.44f * fadeAlpha * hoverDim);
                }
            }

            // 4. Depth-sort ALL children inside World25DLayer by descending z (painter's algorithm!)
            depthSortScratch.Clear();
            if (busRt != null && busRt.gameObject.activeSelf)
                depthSortScratch.Add((busZ, busRt));
            if (playerRt != null)
                depthSortScratch.Add((PlayerZ, playerRt));
            for (int i = 0; i < activeEntities.Count; i++)
                depthSortScratch.Add((activeEntities[i].z, activeEntities[i].rt));

            depthSortScratch.Sort((a, b) => b.z.CompareTo(a.z));
            for (int i = 0; i < depthSortScratch.Count; i++)
                depthSortScratch[i].rt.SetSiblingIndex(i);

            // 5. Update Minimal HUD
            RefreshHud();
        }

        readonly List<(float z, RectTransform rt)> depthSortScratch = new List<(float z, RectTransform rt)>(52);

        static float CenterXAtT(float t, float camShiftX) => RoadCenterX + Mathf.Lerp(0.25f, 1.0f, t) * camShiftX;

        static float ZToT(float z)
        {
            float p = 1f / (1f + Mathf.Max(-0.08f, z) * PerspectiveK);
            const float pMin = 1f / (1f + PerspectiveK);
            return Mathf.Clamp01((p - pMin) / (1f - pMin));
        }

        static float TToZ(float t)
        {
            const float pMin = 1f / (1f + PerspectiveK);
            float p = Mathf.Lerp(pMin, 1f, Mathf.Clamp01(t));
            return ((1f / p) - 1f) / PerspectiveK;
        }

        static float ScaleAtT(float t) => Mathf.Lerp(0.16f, 1.06f, t);

        void RefreshHud()
        {
            for (int i = 0; i < 3; i++)
            {
                if (heartPips[i] != null)
                    heartPips[i].color = i < staminaHearts
                        ? new Color(0.28f, 0.92f, 0.50f, 1f)
                        : new Color(0.24f, 0.26f, 0.30f, 0.85f);
            }

            if (coinHudText != null) coinHudText.text = roadCoinsCollected.ToString();
            if (comboHudText != null)
                comboHudText.text = dodgeCombo >= 3 ? $"×{dodgeCombo}" : "";

            if (activeMode == RunMode.Chase)
            {
                if (progressTopText != null)
                    progressTopText.text = $"Chặng {currentStageIdx}/3 · {Mathf.Min(ChaseTotalMeters, runDistanceMeters):0} / {ChaseTotalMeters:0}m";
                if (distanceBadgeText != null)
                {
                    distanceBadgeText.text = $"Cách xe: {busDistance:0}m";
                    distanceBadgeText.color = busDistance <= 18f
                        ? new Color(0.46f, 0.98f, 0.56f, 1f)
                        : (busDistance >= 45f ? new Color(1f, 0.44f, 0.40f, 1f) : new Color(1f, 0.86f, 0.38f, 1f));
                }
                if (progressBarFill != null)
                {
                    progressBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(runDistanceMeters / ChaseTotalMeters), 1f);
                    progressBarFill.color = new Color(0.26f, 0.84f, 0.48f, 1f);
                }
            }
            else
            {
                var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
                int rec = slot != null ? Mathf.Max(slot.bestBusRunMeters, Mathf.FloorToInt(runDistanceMeters)) : Mathf.FloorToInt(runDistanceMeters);
                if (progressTopText != null)
                    progressTopText.text = $"Vô Tận · {runDistanceMeters:0}m";
                if (distanceBadgeText != null)
                {
                    distanceBadgeText.text = $"Kỷ lục: {rec}m";
                    distanceBadgeText.color = new Color(1f, 0.86f, 0.38f, 1f);
                }
                if (progressBarFill != null)
                {
                    progressBarFill.rectTransform.anchorMax = new Vector2(1f, 1f);
                    progressBarFill.color = new Color(0.26f, 0.78f, 0.96f, 1f);
                }
            }

            if (turboBarGo != null && turboBarFill != null)
            {
                bool active = boostTimer > 0f;
                turboBarGo.SetActive(active);
                if (active)
                    turboBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(boostTimer / BoostDuration), 1f);
            }
        }

        void FinishChase(bool won, bool earlyCatch)
        {
            playing = false;
            waitingResult = true;
            if (speedLinesLayer != null) speedLinesLayer.gameObject.SetActive(false);

            var q = ActiveQuest;
            int coinBonus = Mathf.Min(50, roadCoinsCollected);

            if (won)
            {
                string rank = (earlyCatch || (staminaHearts == 3 && busDistance <= 8f))
                    ? "RANK S"
                    : (staminaHearts >= 2 ? "RANK A" : "RANK B");
                Color rCol = rank == "RANK S"
                    ? new Color(0.86f, 0.52f, 0.06f, 1f)
                    : new Color(0.18f, 0.56f, 0.30f, 1f);

                MinigameAudioController.EnsureInstance()?.PlaySuccess();
                pendingResult = MinigameResult.Success(q.questId,
                    $"Lên kịp VinBus 08 ({runDistanceMeters:0}m · nhặt {roadCoinsCollected} Xu)! Mở khóa Fast-Travel về trọ.",
                    bonusCoins: coinBonus);

                shell.ShowResult(rank, rCol, earlyCatch ? "BẮT KỊP CỬA VINBUS 08!" : "LÊN XE TẠI TRẠM CUỐI THÀNH CÔNG!",
                    $"Quãng đường: <b>{runDistanceMeters:0}m</b> · Né: <b>{obstaclesCleared}</b> · Xu đường: <b>+{coinBonus} Xu</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins + coinBonus} Xu</b> · <b>Mở khóa Fast-Travel về Phòng trọ miễn phí!</b>",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                MinigameAudioController.EnsureInstance()?.PlayFail();
                string reason = staminaHearts <= 0
                    ? "Đụng vật cản hết 3 nhịp chạy nên hụt hơi!"
                    : "Đuôi xe VinBus 08 chạy khuất xa quá 60m!";
                pendingResult = MinigameResult.Failure(q.questId, "Hụt chuyến VinBus 08!");
                shell.ShowResult("HỤT CHUYẾN", new Color(0.58f, 0.28f, 0.22f, 1f), "LỠ CHUYẾN BUÝT 08 RỒI!",
                    $"{reason}\nQuãng đường: <b>{runDistanceMeters:0}m</b> · Hãy chờ chuyến tiếp theo và thử lại nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void FinishEndless()
        {
            playing = false;
            waitingResult = true;
            if (speedLinesLayer != null) speedLinesLayer.gameObject.SetActive(false);

            int meters = Mathf.FloorToInt(runDistanceMeters);
            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            int prevBest = slot != null ? slot.bestBusRunMeters : 0;
            bool isNewRecord = meters > prevBest;
            if (slot != null && isNewRecord)
            {
                slot.bestBusRunMeters = meters;
                GameSession.Instance?.SaveCurrentSlot();
            }

            int totalXu = Mathf.Clamp(roadCoinsCollected + Mathf.FloorToInt(meters / 40f), 10, 120);
            MinigameAudioController.EnsureInstance()?.PlaySuccess();
            pendingResult = MinigameResult.Success(ActiveQuest.questId,
                $"Chạy Vô Tận đạt {meters:N0}m (+{totalXu} Xu)!",
                bonusCoins: Mathf.Max(0, totalXu - ActiveQuest.rewardCoins));

            string badge = isNewRecord ? "KỶ LỤC MỚI!" : "HOÀN THÀNH";
            shell.ShowResult(badge, new Color(0.86f, 0.52f, 0.06f, 1f),
                isNewRecord ? $"PHÁ KỶ LỤC {meters:N0} MÉT!" : $"CHẠY ĐƯỢC {meters:N0} MÉT!",
                $"Xu nhặt được: <b>{roadCoinsCollected}</b> · Né chướng ngại: <b>{obstaclesCleared}</b>\n" +
                $"Thưởng thêm tổng quy đổi đường chạy & Fast-Travel!",
                () => CompleteMinigame(pendingResult));
        }

        void ShowCallout(string msg, Color col)
        {
            if (calloutText == null) return;
            calloutText.transform.parent.gameObject.SetActive(true);
            calloutText.text = msg;
            calloutText.color = col;
            calloutTimer = 1.4f;
            calloutPopTimer = 1f;
        }

        void RecycleEntity(int activeIdx)
        {
            var ent = activeEntities[activeIdx];
            ent.rt.gameObject.SetActive(false);
            activeEntities.RemoveAt(activeIdx);
            entityPool.Push(ent);
        }

        void ClearGameplayObstaclesOnly()
        {
            for (int i = activeEntities.Count - 1; i >= 0; i--)
            {
                var k = activeEntities[i].kind;
                if (k != EntityKind.Tree && k != EntityKind.Lamp)
                    RecycleEntity(i);
            }
        }

        void ClearWorldEntities()
        {
            for (int i = activeEntities.Count - 1; i >= 0; i--)
                RecycleEntity(i);
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            pointerDown = false;
            if (modeIntroOverlay != null) modeIntroOverlay.SetActive(false);
            if (speedLinesLayer != null) speedLinesLayer.gameObject.SetActive(false);
            ClearWorldEntities();
            if (shell != null) shell.HideAll();
        }
    }
}
