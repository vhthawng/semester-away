using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Màn 1 Tuần lễ Thi Cuối Kỳ — Cutscene In-Engine hoàn chỉnh với 12 frame spritesheet 32-bit Hi-Bit chuyên biệt
    /// chạy trực tiếp trong Phòng trọ thật P.204 (~36.2s, nhịp chậm rãi tự nhiên + Bubble Chat nổi trên đầu nhân vật):
    /// - Sheet 1 (desk-study-0..3): Lật trang sách -> Gõ laptop màn sáng xanh -> Cầm bút ghi vở -> Vươn vai mệt lả.
    /// - Sheet 2 (fridge-coffee-0..3): Kéo mở cửa tủ lạnh thật thấy đồ bên trong -> Gãi đầu -> Vẫy tay từ chối cà phê -> Dụi mắt đi ngủ.
    /// - Sheet 3 (bed-sleep-0..3): Kéo chăn buồn ngủ -> Nhắm mắt ngủ say -> Sáng he hé một mắt -> Bật dậy giơ 2 tay hoảng hốt!
    /// </summary>
    public sealed class FinalExamStudyNightMinigame : MonoBehaviour
    {
        public static bool IsCutscenePlaying { get; private set; }

        const float TotalDuration = 36.2f;
        const string CutsceneResPrefix = "FinalExam/StudyCutscene/";

        // Real P.204 world anchors (Zone_Interior_DormRoomP204, cx = 120f)
        static readonly Vector3 RoomCenter = new Vector3(120.0f, -0.1f, -10f);
        static readonly Vector3 DeskPropPos = new Vector3(119.90f, 1.80f, 0f);
        static readonly Vector3 DeskChairPos = new Vector3(119.90f, 1.76f, 0f);
        static readonly Vector3 DeskStandFrontPos = new Vector3(119.90f, 1.00f, 0f);
        static readonly Vector3 FridgePropPos = new Vector3(125.80f, -0.15f, 0f);
        static readonly Vector3 FridgeWalkPos = new Vector3(124.75f, -0.10f, 0f);
        static readonly Vector3 CoffeePropPos = new Vector3(125.65f, -2.90f, 0f);
        static readonly Vector3 CoffeeWalkPos = new Vector3(124.55f, -2.65f, 0f);
        static readonly Vector3 BedPropPos = new Vector3(115.25f, 0.65f, 0f);
        static readonly Vector3 BedWalkPos = new Vector3(117.15f, 0.72f, 0f);

        Canvas canvas;
        RectTransform canvasRect;
        Image progressFill;
        TextMeshProUGUI clockBadgeText;
        UiModalKit.SpeechBubbleView speechBubble;
        Image blackTransitionOverlay;
        TextMeshProUGUI transitionCaptionText;
        GameObject completionOverlayRoot;
        GameObject dormRoomLabelObj;

        // Live scene references saved for spotless restore
        PlayerExplorer livePlayer;
        Rigidbody2D livePlayerRb;
        readonly List<SpriteRenderer> livePlayerRenderers = new List<SpriteRenderer>();
        bool prevPlayerEnabled;
        bool prevBodySimulated;
        Vector3 prevPlayerPos;

        Camera liveCamera;
        Vector3 prevCamPos;
        float prevCamOrthoSize;

        Transform senkoFanTransform;
        Quaternion prevFanRot;

        SpriteRenderer liveDeskSr;
        SpriteRenderer liveFridgeSr;
        SpriteRenderer liveCoffeeSr;
        SpriteRenderer liveBedSr;

        // Store ONLY beacon components & YellowQuestBeacon visual children (NEVER deactivate furniture parent GameObjects!)
        readonly List<WorldQuestBeacon> pausedBeacons = new List<WorldQuestBeacon>();
        readonly List<GameObject> hiddenBeaconVisuals = new List<GameObject>();

        // Loaded 12 animated cutscene sprites + empty wooden chair
        readonly Sprite[] deskStudySprites = new Sprite[4];
        readonly Sprite[] fridgeCoffeeSprites = new Sprite[4];
        readonly Sprite[] bedSleepSprites = new Sprite[4];
        Sprite emptyChairSprite;

        // Temporary in-world cutscene rig (100% destroyed on close)
        GameObject worldRigRoot;
        SpriteRenderer chairSr;
        SpriteRenderer deskAnimSr;
        SpriteRenderer fridgeAnimSr;
        SpriteRenderer coffeeAnimSr;
        SpriteRenderer sleepyWalkSr;
        SpriteRenderer bedAnimSr;

        SpriteRenderer roomNightTintSr;
        SpriteRenderer balconyNightMaskSr;
        SpriteRenderer deskLampGlowSr;
        SpriteRenderer laptopGlowSr;
        SpriteRenderer bedLampGlowSr;
        SpriteRenderer fridgeLightSr;
        readonly List<SpriteRenderer> morningSunbeams = new List<SpriteRenderer>();

        Texture2D radialGlowTex;
        Texture2D solidWhiteTex;

        bool running;
        bool showingCompletion;
        float elapsed;
        float walkCycleTimer;
        int launchedFrame = -1;
        int completionShownFrame = -1;
        Vector3 startWalkPos;
        Action<bool> onComplete;

        public bool IsRunning => running;
        public float Progress => Mathf.Clamp01(elapsed / TotalDuration);
        public float Alertness => 100f;

        public void Launch(Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            IsCutscenePlaying = true;
            showingCompletion = false;
            elapsed = 0f;
            walkCycleTimer = 0f;
            launchedFrame = Time.frameCount;
            completionShownFrame = -1;

            InputContextManager.SetContext(InputContext.MinigameUI);
            LoadCutsceneSprites();
            CaptureLiveSceneAndBuildRig();
            BuildUi();
            ApplyCutsceneAtTime(0f, 0f);
        }

        public void DismissIntroForTest() { }
        public void ShowResultForTest(bool won) => ShowCompletionCard();
        public void SetDaytimeForTest(bool daytime) { }
        public void SimulateStudyTapForTest() => ShowCompletionCard();
        public void SimulateCoffeeForTest() { }
        public void SimulateTeaForTest() { }
        public void SnapActionFrameForTest(string action, int frameIdx, string popupText = "") { }

        void LoadCutsceneSprites()
        {
            bool isFemale = GameSession.HasInstance
                && GameSession.Instance.CurrentSlot != null
                && GameSession.Instance.CurrentSlot.profile != null
                && GameSession.Instance.CurrentSlot.profile.gender == GenderId.Female;
            string genderSub = isFemale ? "Female/" : "";

            for (int i = 0; i < 4; i++)
            {
                deskStudySprites[i] = LoadPpu48Sprite($"{CutsceneResPrefix}{genderSub}desk-study-{i}", new Vector2(0.50f, 0.075f))
                    ?? LoadPpu48Sprite($"{CutsceneResPrefix}desk-study-{i}", new Vector2(0.50f, 0.075f));
            }

            fridgeCoffeeSprites[0] = LoadPpu48Sprite($"{CutsceneResPrefix}fridge-coffee-0", new Vector2(0.745f, 0.02f));
            fridgeCoffeeSprites[1] = LoadPpu48Sprite($"{CutsceneResPrefix}fridge-coffee-1", new Vector2(0.724f, 0.02f));
            fridgeCoffeeSprites[2] = LoadPpu48Sprite($"{CutsceneResPrefix}fridge-coffee-2", new Vector2(0.741f, 0.00f));
            fridgeCoffeeSprites[3] = LoadPpu48Sprite($"{CutsceneResPrefix}fridge-coffee-3", new Vector2(0.50f, 0.03f));

            for (int i = 0; i < 4; i++)
            {
                bedSleepSprites[i] = LoadPpu48Sprite($"{CutsceneResPrefix}{genderSub}bed-sleep-{i}", new Vector2(0.50f, 0.00f))
                    ?? LoadPpu48Sprite($"{CutsceneResPrefix}bed-sleep-{i}", new Vector2(0.50f, 0.00f));
            }

            emptyChairSprite = LoadPpu48Sprite("FinalExam/dorm-study-chair", new Vector2(0.50f, 0.50f))
                ?? FinalExamAssets.LoadAssetSprite("Assets/Game/Art/FinalExam/Sprites/dorm-study-chair.png");
        }

        static Sprite LoadPpu48Sprite(string resourcePath, Vector2 pivot)
        {
            Texture2D tex = null;
            var existingSp = Resources.Load<Sprite>(resourcePath);
            if (existingSp != null && existingSp.texture != null)
                tex = existingSp.texture;
            else
                tex = Resources.Load<Texture2D>(resourcePath);

            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, 48f);
        }

        void CaptureLiveSceneAndBuildRig()
        {
            CleanupWorldRig();

            livePlayer = FindAnyObjectByType<PlayerExplorer>();
            liveCamera = Camera.main;

            livePlayerRenderers.Clear();
            if (livePlayer != null)
            {
                prevPlayerPos = livePlayer.transform.position;
                prevPlayerEnabled = livePlayer.enabled;
                livePlayerRb = livePlayer.GetComponent<Rigidbody2D>();
                if (livePlayerRb != null)
                {
                    prevBodySimulated = livePlayerRb.simulated;
                    livePlayerRb.linearVelocity = Vector2.zero;
                    livePlayerRb.simulated = false;
                }
                livePlayer.enabled = false;
                if (livePlayer.Visual != null)
                {
                    livePlayer.Visual.EnableProtagonistMasterMode(true);
                    livePlayer.Visual.ClearAction();
                }
                livePlayer.GetComponentsInChildren(true, livePlayerRenderers);

                startWalkPos = new Vector3(119.90f, Mathf.Clamp(prevPlayerPos.y, -2.2f, -0.5f), 0f);
                if (Vector3.Distance(prevPlayerPos, DeskStandFrontPos) < 4.5f)
                    startWalkPos = new Vector3(Mathf.Clamp(prevPlayerPos.x, 118.2f, 121.8f), Mathf.Clamp(prevPlayerPos.y, -2.0f, 0.1f), 0f);
                livePlayer.transform.position = startWalkPos;
            }
            else
            {
                startWalkPos = new Vector3(119.90f, -1.5f, 0f);
            }

            if (liveCamera != null)
            {
                prevCamPos = liveCamera.transform.position;
                prevCamOrthoSize = liveCamera.orthographicSize;
            }

            // Locate live P.204 prop SpriteRenderers (keep all furniture active — only toggle individual SpriteRenderers on swap!)
            liveDeskSr = FindPropRenderer("Dorm_StudyDesk_BlackLaptop");
            liveFridgeSr = FindPropRenderer("Dorm_MiniFridge_RightWall");
            liveCoffeeSr = FindPropRenderer("Dorm_CoffeeCorner_Q11");
            liveBedSr = FindPropRenderer("Dorm_Bed_SavePoint");

            var fanObj = GameObject.Find("Dorm_SenkoFan");
            if (fanObj != null)
            {
                senkoFanTransform = fanObj.transform;
                prevFanRot = senkoFanTransform.localRotation;
            }

            dormRoomLabelObj = GameObject.Find("Label_DormRoom");
            if (dormRoomLabelObj != null)
                dormRoomLabelObj.SetActive(false);

            // Hide ONLY the floating "YellowQuestBeacon" child visuals — NEVER deactivate parent furniture (Bed, Coffee Corner)!
            pausedBeacons.Clear();
            hiddenBeaconVisuals.Clear();
            var beacons = FindObjectsByType<WorldQuestBeacon>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < beacons.Length; i++)
            {
                var b = beacons[i];
                if (b == null) continue;
                if (b.enabled)
                {
                    b.enabled = false;
                    pausedBeacons.Add(b);
                }
                for (int c = 0; c < b.transform.childCount; c++)
                {
                    var child = b.transform.GetChild(c).gameObject;
                    if (child.name == "YellowQuestBeacon" && child.activeSelf)
                    {
                        child.SetActive(false);
                        hiddenBeaconVisuals.Add(child);
                    }
                }
            }

            // Also catch any standalone/nested YellowQuestBeacon visual objects in the room (e.g., floor/balcony/desk markers)
            var allTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                var tr = allTransforms[i];
                if (tr != null && tr.name == "YellowQuestBeacon" && tr.gameObject.activeSelf)
                {
                    tr.gameObject.SetActive(false);
                    if (!hiddenBeaconVisuals.Contains(tr.gameObject))
                        hiddenBeaconVisuals.Add(tr.gameObject);
                }
            }

            // Utility textures strictly for soft lighting halos & diagonal morning sunbeams
            solidWhiteTex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var whitePx = new Color32[16];
            for (int i = 0; i < 16; i++) whitePx[i] = new Color32(255, 255, 255, 255);
            solidWhiteTex.SetPixels32(whitePx);
            solidWhiteTex.Apply(false, false);

            radialGlowTex = BuildRadialGlowTexture(64);
            var whiteSp = Sprite.Create(solidWhiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            var glowSp = Sprite.Create(radialGlowTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);

            worldRigRoot = new GameObject("StudyNightCutsceneRig");

            // 1. Empty wooden chair visible whenever player is NOT seated at the desk
            if (emptyChairSprite != null)
            {
                chairSr = CreateWorldSprite("StudyChairEmpty", emptyChairSprite, DeskChairPos,
                    new Vector3(0.96f, 0.96f, 1f), Color.white, Mathf.RoundToInt(-DeskChairPos.y * 100f));
            }

            // 2. Prop-integrated animated sprites (pixel-aligned to exact P.204 props!)
            Vector3 deskPos = liveDeskSr != null ? liveDeskSr.transform.position : DeskPropPos;
            Vector3 deskScale = liveDeskSr != null ? liveDeskSr.transform.lossyScale : new Vector3(1.18f, 1.18f, 1f);
            int deskOrder = liveDeskSr != null ? liveDeskSr.sortingOrder + 2 : -178;
            deskAnimSr = CreateWorldSprite("Anim_DeskStudy", deskStudySprites[0], deskPos, deskScale, Color.white, deskOrder);
            deskAnimSr.enabled = false;

            Vector3 fridgePos = liveFridgeSr != null ? liveFridgeSr.transform.position : FridgePropPos;
            Vector3 fridgeScale = liveFridgeSr != null ? liveFridgeSr.transform.lossyScale : new Vector3(1.12f, 1.12f, 1f);
            int fridgeOrder = liveFridgeSr != null ? liveFridgeSr.sortingOrder + 2 : 17;
            fridgeAnimSr = CreateWorldSprite("Anim_FridgeInteract", fridgeCoffeeSprites[0], fridgePos, fridgeScale, Color.white, fridgeOrder);
            fridgeAnimSr.enabled = false;

            Vector3 coffeePos = liveCoffeeSr != null ? liveCoffeeSr.transform.position : CoffeePropPos;
            Vector3 coffeeScale = liveCoffeeSr != null ? liveCoffeeSr.transform.lossyScale : new Vector3(1.10f, 1.10f, 1f);
            int coffeeOrder = liveCoffeeSr != null ? liveCoffeeSr.sortingOrder + 2 : 292;
            coffeeAnimSr = CreateWorldSprite("Anim_CoffeeNo", fridgeCoffeeSprites[2], coffeePos, coffeeScale, Color.white, coffeeOrder);
            coffeeAnimSr.enabled = false;

            sleepyWalkSr = CreateWorldSprite("Anim_SleepyWalk", fridgeCoffeeSprites[3], CoffeeWalkPos,
                new Vector3(0.96f, 0.96f, 1f), Color.white, 100);
            sleepyWalkSr.enabled = false;

            Vector3 bedPos = liveBedSr != null ? liveBedSr.transform.position : BedPropPos;
            Vector3 bedScale = liveBedSr != null ? liveBedSr.transform.lossyScale : new Vector3(1.18f, 1.18f, 1f);
            int bedOrder = liveBedSr != null ? liveBedSr.sortingOrder + 2 : -63;
            bedAnimSr = CreateWorldSprite("Anim_BedSleepWake", bedSleepSprites[0], bedPos, bedScale, Color.white, bedOrder);
            bedAnimSr.enabled = false;

            // 3. Room ambient lighting overlay & tight balcony glass night mask
            roomNightTintSr = CreateWorldSprite("RoomAmbientTint", whiteSp, new Vector3(120.0f, 0.4f, 0f),
                new Vector3(16.0f, 12.0f, 1f), new Color(0.06f, 0.10f, 0.28f, 0f), 14800);
            balconyNightMaskSr = CreateWorldSprite("BalconyNightMask", whiteSp, new Vector3(124.45f, 3.92f, 0f),
                new Vector3(2.14f, 1.92f, 1f), new Color(0.05f, 0.09f, 0.24f, 0f), -4020);

            // 4. Warm golden lamp halos, cyan laptop screen glow & cool icy-white open fridge spill
            deskLampGlowSr = CreateWorldSprite("DeskLampGlow", glowSp, new Vector3(120.65f, 2.55f, 0f),
                new Vector3(4.3f, 3.4f, 1f), new Color(1.0f, 0.78f, 0.34f, 0f), 14820);
            laptopGlowSr = CreateWorldSprite("LaptopScreenGlow", glowSp, new Vector3(119.90f, 2.45f, 0f),
                new Vector3(2.6f, 2.1f, 1f), new Color(0.45f, 0.92f, 1.0f, 0f), 14825);
            bedLampGlowSr = CreateWorldSprite("BedsideLampGlow", glowSp, new Vector3(114.35f, 2.25f, 0f),
                new Vector3(3.6f, 3.2f, 1f), new Color(1.0f, 0.76f, 0.34f, 0f), 14820);
            fridgeLightSr = CreateWorldSprite("FridgeOpenLight", glowSp, new Vector3(124.85f, 0.25f, 0f),
                new Vector3(3.4f, 2.3f, 1f), new Color(0.74f, 0.94f, 1.0f, 0f), 14830);

            // 5. Three diagonal golden Morning Sunbeams streaming down-left from the balcony!
            morningSunbeams.Clear();
            Vector3[] beamPositions =
            {
                new Vector3(122.4f, 1.75f, 0f),
                new Vector3(121.0f, 0.45f, 0f),
                new Vector3(123.3f, 0.20f, 0f)
            };
            Vector3[] beamScales =
            {
                new Vector3(1.15f, 6.2f, 1f),
                new Vector3(0.85f, 5.6f, 1f),
                new Vector3(0.70f, 5.0f, 1f)
            };
            for (int i = 0; i < beamPositions.Length; i++)
            {
                var beam = CreateWorldSprite($"MorningSunbeam_{i}", whiteSp, beamPositions[i], beamScales[i],
                    new Color(1.0f, 0.92f, 0.56f, 0f), 14840);
                beam.transform.localRotation = Quaternion.Euler(0f, 0f, -38f);
                morningSunbeams.Add(beam);
            }
        }

        static SpriteRenderer FindPropRenderer(string goName)
        {
            var go = GameObject.Find(goName);
            return go != null ? go.GetComponent<SpriteRenderer>() ?? go.GetComponentInChildren<SpriteRenderer>() : null;
        }

        SpriteRenderer CreateWorldSprite(string name, Sprite sp, Vector3 pos, Vector3 scale, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(worldRigRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        static Texture2D BuildRadialGlowTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (size - 1) * 0.5f;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - d, 2.2f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        void SetLivePlayerVisible(bool visible)
        {
            for (int i = 0; i < livePlayerRenderers.Count; i++)
            {
                var sr = livePlayerRenderers[i];
                if (sr != null)
                    sr.enabled = visible && sr.sprite != null;
            }
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamStudyNightCanvas", 1450);
            canvasRect = canvas.GetComponent<RectTransform>();

            // Minimalist top-bar HUD only (bubble chat floats directly over character — zero bottom bar!)
            UiModalKit.CreateCutsceneHud(
                canvas.transform,
                "ĐÊM ÔN THI CUỐI KỲ · PHÒNG P.204",
                font,
                out clockBadgeText,
                out progressFill,
                out _,
                out _,
                out _,
                ShowCompletionCard,
                withSubtitleBar: false);

            // Live RPG Speech Bubble floating cleanly above the student's head!
            speechBubble = UiModalKit.CreateSpeechBubble(canvas.transform, font, maxTextWidth: 360f);

            // Comedic "5 phút sau -> 06:00 SÁNG!!" fade curtain
            blackTransitionOverlay = FinalExamAssets.CreateImage("BlackFadeCurtain", canvas.transform, null, new Color(0.04f, 0.03f, 0.02f, 0f));
            FinalExamAssets.Stretch(blackTransitionOverlay.rectTransform);
            blackTransitionOverlay.raycastTarget = false;

            transitionCaptionText = UiFactory.CreateText("TransitionCaption", blackTransitionOverlay.transform,
                "\"Chợp mắt đúng 5 phút thôi…\"", font,
                26f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(transitionCaptionText.rectTransform, 40f, 40f, 40f, 40f);

            BuildCompletionOverlay(canvas.transform, font);
        }

        void BuildCompletionOverlay(Transform parent, TMP_FontAsset font)
        {
            var modal = UiModalKit.CreateStandardModal(
                parent,
                "CompletionOverlay",
                "HOÀN THÀNH ÔN THI · SÁNG HÔM SAU (06:00)",
                new Vector2(680f, 350f),
                font,
                font,
                withDimBackdrop: true,
                onClose: null);

            completionOverlayRoot = modal.overlayRoot;

            UiModalKit.AddInfoRow(modal.bodyRoot, "KẾT QUẢ",
                "\"5 phút\" thành tới sáng — nhưng bạn đã tổng ôn xong đề cương tại Phòng P.204!",
                font, font, highlightCard: true);
            UiModalKit.AddInfoRow(modal.bodyRoot, "MỞ KHÓA",
                "Đã mở khóa quyền vào phòng thi <b>Tòa B</b> (Chặng 1 Lý thuyết & Chặng 2 Truyền phao).",
                font, font, highlightCard: false);
            UiModalKit.AddInfoRow(modal.bodyRoot, "GỢI Ý",
                "Có thể ghé <b>Tiệm Photo</b> chuẩn bị thêm tài liệu hỗ trợ trước giờ thi.",
                font, font, highlightCard: false);

            UiModalKit.CreateActionButton(
                modal.footerRoot,
                "ContinueBtn",
                "TIẾP TỤC · LÊN TÒA B THI  [Space]",
                font,
                primary: true,
                onClick: () => Close(true),
                preferredHeight: 44f,
                preferredWidth: 340f,
                maxFontSize: 15.5f);

            completionOverlayRoot.SetActive(false);
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null) { running = false; IsCutscenePlaying = false; return; }

            if (showingCompletion)
            {
                if (Time.frameCount != completionShownFrame &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Escape)))
                {
                    Close(true);
                }
                return;
            }

            if (Time.frameCount != launchedFrame &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return)))
            {
                ShowCompletionCard();
                return;
            }

            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            ApplyCutsceneAtTime(elapsed, dt);

            if (elapsed >= TotalDuration)
                ShowCompletionCard();
        }

        void ApplyCutsceneAtTime(float t, float dt)
        {
            if (progressFill != null)
                progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(t / TotalDuration), 1f);

            bool showLivePlayer = false;
            bool showSleepyWalker = false;
            int deskFrame = -1;
            int fridgeFrame = -1;
            int coffeeFrame = -1;
            int bedFrame = -1;

            float nightAlpha = 0f;
            Color nightColor = new Color(0.06f, 0.10f, 0.28f, 1f);
            float lampAlpha = 0f;
            float laptopAlpha = 0f;
            float fridgeAlpha = 0f;
            float sunbeamAlpha = 0f;
            float blackFade = 0f;
            float captionAlpha = 0f;
            string captionStr = "";

            Vector3 camTarget = RoomCenter;
            float camOrtho = 5.15f;
            Vector3 shakeOffset = Vector3.zero;

            Vector3 livePlayerPos = DeskStandFrontPos;
            Vector3 sleepyWalkerPos = CoffeeWalkPos;
            int facing = 1;
            bool flipX = false;
            bool isWalking = false;
            float walkFpsOverride = 6.5f;
            CharacterActionState desiredAction = CharacterActionState.Locomotion;
            bool useMasterStanding = livePlayer != null && livePlayer.Visual != null && livePlayer.Visual.IsMasterSheetActive;

            string bubbleText = "";
            Vector3 bubbleAnchor = DeskPropPos + new Vector3(0f, 2.35f, 0f);

            // Gentle Senko fan wobble while studying at night
            if (senkoFanTransform != null)
            {
                float fanActive = (t >= 3.5f && t < 30.8f) ? 1f : 0f;
                senkoFanTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6.5f) * 2.2f * fanActive);
            }

            // ================= ACT 1 (0.0s - 3.5s): Calm Walk to Study Desk (16:30 Afternoon) =================
            if (t < 3.5f)
            {
                SetClock("16:30 · Chiều muộn");
                float p = Mathf.SmoothStep(0f, 1f, t / 3.2f);
                camTarget = Vector3.Lerp(RoomCenter, new Vector3(119.9f, 1.35f, -10f), p);
                camOrtho = Mathf.Lerp(5.35f, 4.45f, p);

                showLivePlayer = true;
                livePlayerPos = Vector3.Lerp(startWalkPos, DeskStandFrontPos, Mathf.Clamp01(t / 2.8f));
                facing = 1;
                isWalking = t < 2.75f;

                bubbleText = "Sáng mai thi cuối kỳ rồi… vô bàn tổng ôn lại đống đề cương ngay thôi!";
                bubbleAnchor = livePlayerPos + new Vector3(0f, 1.62f, 0f);
            }
            // ================= ACT 2 (3.5s - 14.4s): Calm Sunset -> Night Studying (All 4 Desk Frames!) =================
            else if (t < 14.4f)
            {
                float local = t - 3.5f; // 0..10.9s
                camTarget = new Vector3(119.9f, 1.45f, -10f);
                camOrtho = Mathf.Lerp(4.45f, 4.15f, Mathf.SmoothStep(0f, 1f, local / 4.5f));
                bubbleAnchor = DeskPropPos + new Vector3(0f, 2.32f, 0f);

                if (local < 2.6f)
                {
                    float sp = local / 2.6f;
                    nightColor = Color.Lerp(new Color(0.75f, 0.34f, 0.14f, 1f), new Color(0.06f, 0.10f, 0.28f, 1f), sp);
                    nightAlpha = Mathf.Lerp(0.04f, 0.38f, sp);
                    lampAlpha = Mathf.SmoothStep(0f, 0.56f, sp);
                    laptopAlpha = Mathf.SmoothStep(0f, 0.44f, sp);
                }
                else
                {
                    nightAlpha = 0.40f;
                    lampAlpha = 0.56f + Mathf.Sin(t * 2.8f) * 0.04f;
                    laptopAlpha = 0.44f + Mathf.Sin(t * 9.0f) * 0.06f;
                }

                if (local < 2.7f)
                {
                    SetClock("18:45 · Hoàng hôn");
                    deskFrame = 0; // Left hand flipping textbook pages
                    bubbleText = "Học kỳ 1 nhiều môn quá… lật lại từ chương 1 coi có sót phần nào không.";
                }
                else if (local < 5.9f)
                {
                    SetClock("21:45 · Buổi tối");
                    deskFrame = ((int)((local - 2.7f) * 1.3f) % 3 == 2) ? 0 : 1; // Actively typing on glowing laptop
                    bubbleText = "Gõ lại công thức, chạy thử mấy đề mẫu… ráng nhớ hết phần trọng tâm!";
                }
                else if (local < 8.9f)
                {
                    SetClock("23:30 · Đêm khuya");
                    deskFrame = ((int)((local - 5.9f) * 1.0f) % 3 == 2) ? 1 : 2; // Holding pen writing notes
                    bubbleText = "Ghi vắn tắt mấy ý hay ra thi vô tờ nháp này cho chắc ăn…";
                }
                else
                {
                    SetClock("00:30 · Khuya");
                    deskFrame = 3; // Both hands stretched behind head yawning tiredly!
                    bubbleText = "Ui mỏi cổ quá… nghỉ tay xíu ra tủ lạnh kiếm gì uống cho tỉnh.";
                }
            }
            // ================= ACT 3 (14.4s - 24.0s): Calm Walk -> Open Fridge -> Coffee Corner "No!" =================
            else if (t < 24.0f)
            {
                float local = t - 14.4f; // 0..9.6s
                nightAlpha = 0.40f;
                lampAlpha = 0.50f;
                laptopAlpha = 0.38f;

                if (local < 2.2f)
                {
                    SetClock("00:45 · Khuya");
                    float wp = local / 2.2f;
                    showLivePlayer = true;
                    livePlayerPos = Vector3.Lerp(DeskStandFrontPos, FridgeWalkPos, wp);
                    facing = 2; flipX = false; isWalking = true;
                    camTarget = Vector3.Lerp(new Vector3(119.9f, 1.45f, -10f), new Vector3(122.7f, 0.35f, -10f), wp);
                    camOrtho = Mathf.Lerp(4.15f, 4.40f, wp);
                    bubbleText = "Để coi trong tủ lạnh còn gì ăn đêm không…";
                    bubbleAnchor = livePlayerPos + new Vector3(0f, 1.62f, 0f);
                }
                else if (local < 4.7f)
                {
                    SetClock("00:50 · Khuya");
                    fridgeAlpha = 0.65f + Mathf.Sin(t * 7f) * 0.04f;
                    camTarget = new Vector3(122.7f, 0.35f, -10f);
                    camOrtho = 4.40f;
                    bubbleText = "Toàn đồ ăn mẹ gửi từ quê lên… thôi để mai hâm ăn, giờ uống ngụm nước vậy.";
                    bubbleAnchor = FridgeWalkPos + new Vector3(-0.30f, 1.75f, 0f);
                    if (useMasterStanding)
                    {
                        showLivePlayer = true;
                        livePlayerPos = FridgeWalkPos + new Vector3(-0.10f, -0.05f, 0f);
                        facing = 2; flipX = false;
                        desiredAction = CharacterActionState.InteractReach;
                    }
                    else
                    {
                        fridgeFrame = 0;
                    }
                }
                else if (local < 6.1f)
                {
                    SetClock("00:55 · Khuya");
                    camTarget = new Vector3(122.7f, 0.35f, -10f);
                    camOrtho = 4.40f;
                    bubbleText = "Hay làm một ly cà phê phin cho tỉnh táo tới sáng nhỉ…?";
                    bubbleAnchor = FridgeWalkPos + new Vector3(-0.30f, 1.75f, 0f);
                    if (useMasterStanding)
                    {
                        showLivePlayer = true;
                        livePlayerPos = FridgeWalkPos + new Vector3(-0.14f, -0.05f, 0f);
                        facing = 0; flipX = false;
                        desiredAction = CharacterActionState.Think;
                    }
                    else
                    {
                        fridgeFrame = 1;
                    }
                }
                else if (local < 7.2f)
                {
                    SetClock("01:00 · Khuya");
                    float wp = (local - 6.1f) / 1.1f;
                    showLivePlayer = true;
                    livePlayerPos = Vector3.Lerp(FridgeWalkPos, CoffeeWalkPos, wp);
                    facing = 0; isWalking = true;
                    camTarget = Vector3.Lerp(new Vector3(122.7f, 0.35f, -10f), new Vector3(122.7f, -1.25f, -10f), wp);
                    camOrtho = 4.40f;
                    bubbleText = "";
                }
                else
                {
                    SetClock("01:05 · Khuya");
                    camTarget = new Vector3(122.7f, -1.25f, -10f);
                    camOrtho = 4.40f;
                    bubbleText = "Thôi khuya rồi, uống cà phê phin giờ này là thức trắng luôn mất!";
                    bubbleAnchor = CoffeeWalkPos + new Vector3(-0.35f, 1.75f, 0f);
                    if (useMasterStanding)
                    {
                        showLivePlayer = true;
                        livePlayerPos = CoffeeWalkPos + new Vector3(-0.06f, 0f, 0f);
                        facing = 0; flipX = false;
                        desiredAction = CharacterActionState.Talk;
                    }
                    else
                    {
                        coffeeFrame = 2;
                    }
                }
            }
            // ================= ACT 4 (24.0s - 30.8s): Slow Sleepy Walk -> Pull Blanket & Sleep =================
            else if (t < 30.8f)
            {
                float local = t - 24.0f; // 0..6.8s
                SetClock("02:15 · Rất khuya");
                nightAlpha = 0.44f;
                lampAlpha = 0.46f;
                laptopAlpha = 0.34f;

                if (local < 3.2f)
                {
                    float wp = local / 3.2f;
                    float stepBob = Mathf.Abs(Mathf.Sin(local * 4.6f)) * 0.06f;
                    Vector3 walkTarget = Vector3.Lerp(CoffeeWalkPos, BedWalkPos, wp) + new Vector3(0f, stepBob, 0f);
                    camTarget = Vector3.Lerp(new Vector3(122.7f, -1.25f, -10f), new Vector3(117.3f, 1.35f, -10f), wp);
                    camOrtho = Mathf.Lerp(4.40f, 4.15f, wp);
                    bubbleText = "Ôi díp mắt quá rồi… qua giường chợp mắt đúng 5 phút thôi rồi dậy ôn nốt…";
                    if (useMasterStanding)
                    {
                        showLivePlayer = true;
                        livePlayerPos = walkTarget;
                        facing = 2; flipX = true; isWalking = true; walkFpsOverride = 4.4f;
                        bubbleAnchor = livePlayerPos + new Vector3(0f, 1.65f, 0f);
                    }
                    else
                    {
                        showSleepyWalker = true;
                        sleepyWalkerPos = walkTarget;
                        bubbleAnchor = sleepyWalkerPos + new Vector3(0f, 1.68f, 0f);
                    }
                }
                else if (local < 4.8f)
                {
                    bedFrame = 0; // Pulling up blue-striped blanket sleepily
                    camTarget = new Vector3(117.3f, 1.35f, -10f);
                    camOrtho = 4.15f;
                    bubbleText = "Đúng 5 phút thôi đó nha… không ngủ quên đâu…";
                    bubbleAnchor = BedPropPos + new Vector3(0.45f, 2.95f, 0f);
                }
                else
                {
                    bedFrame = 1; // Deep peaceful sleep with eyes shut
                    camTarget = new Vector3(117.3f, 1.35f, -10f);
                    camOrtho = 4.15f;
                    bubbleText = ((int)((local - 4.8f) * 2f) % 2 == 0) ? "Z z…" : "Z z z…";
                    bubbleAnchor = BedPropPos + new Vector3(0.45f, 2.95f, 0f);
                }
            }
            // ================= ACT 5 (30.8s - 32.6s): Comedic "5 phút sau -> 06:00 SÁNG!!" Blink =================
            else if (t < 32.6f)
            {
                float local = t - 30.8f; // 0..1.8s
                camTarget = new Vector3(118.2f, 1.30f, -10f);
                camOrtho = 4.70f;
                bubbleText = "";

                if (local < 0.35f)
                {
                    bedFrame = 1;
                    blackFade = local / 0.35f;
                    nightAlpha = 0.44f;
                }
                else if (local < 1.45f)
                {
                    bedFrame = 2;
                    blackFade = 1f;
                    captionAlpha = 1f;
                    captionStr = local < 0.90f ? "\"Chợp mắt đúng 5 phút thôi…\"" : "5 PHÚT SAU  →  06:00 SÁNG!!";
                    SetClock("06:00 · Sáng hôm sau!");
                    nightAlpha = 0f;
                    sunbeamAlpha = 0.32f;
                }
                else
                {
                    bedFrame = 2;
                    float fp = (local - 1.45f) / 0.35f;
                    blackFade = 1f - fp;
                    captionAlpha = 1f - fp;
                    captionStr = "5 PHÚT SAU  →  06:00 SÁNG!!";
                    SetClock("06:00 · Sáng hôm sau!");
                    nightAlpha = 0f;
                    sunbeamAlpha = 0.32f;
                }
            }
            // ================= ACT 6 (32.6s - 36.2s): Golden Morning Sunbeams -> Groggy -> COMIC JUMP AWAKE! =================
            else
            {
                float local = t - 32.6f; // 0..3.6s
                SetClock("06:00 · SÁNG RỒI!!");
                nightAlpha = 0f;
                lampAlpha = 0f;
                laptopAlpha = 0f;
                sunbeamAlpha = 0.30f + Mathf.Sin(t * 2.5f) * 0.04f;
                camTarget = new Vector3(118.2f, 1.30f, -10f);
                camOrtho = 4.70f;

                if (local < 1.30f)
                {
                    bedFrame = 2; // Groggy one-eye squint in morning sunbeams
                    bubbleText = "Ủa… sao ngoài ban công sáng trưng vậy ta…?";
                    bubbleAnchor = BedPropPos + new Vector3(0.45f, 2.95f, 0f);
                }
                else
                {
                    bedFrame = 3; // BOLTING UPRIGHT BOTH ARMS FLUNG HIGH IN COMIC SHOCK!
                    float shockLocal = local - 1.30f;
                    if (shockLocal < 0.34f)
                    {
                        float decay = 1f - (shockLocal / 0.34f);
                        shakeOffset = new Vector3(Mathf.Sin(t * 72f) * 0.11f * decay, Mathf.Cos(t * 58f) * 0.08f * decay, 0f);
                    }
                    bubbleText = "Ơ SÁNG LUÔN RỒI?! \"5 phút\" kiểu gì tới sáng vậy trời — chạy lên Tòa B gấp!!";
                    bubbleAnchor = BedPropPos + new Vector3(0.45f, 3.12f, 0f);
                }
            }

            // Apply seamless prop-swapping (keeping every non-swapped furniture 100% visible!)
            if (liveDeskSr != null) liveDeskSr.enabled = (deskFrame < 0);
            if (chairSr != null) chairSr.enabled = (deskFrame < 0);
            if (deskAnimSr != null)
            {
                deskAnimSr.enabled = (deskFrame >= 0 && deskStudySprites[deskFrame] != null);
                if (deskAnimSr.enabled) deskAnimSr.sprite = deskStudySprites[deskFrame];
            }

            if (liveFridgeSr != null) liveFridgeSr.enabled = (fridgeFrame < 0);
            if (fridgeAnimSr != null)
            {
                fridgeAnimSr.enabled = (fridgeFrame >= 0 && fridgeCoffeeSprites[fridgeFrame] != null);
                if (fridgeAnimSr.enabled) fridgeAnimSr.sprite = fridgeCoffeeSprites[fridgeFrame];
            }

            if (liveCoffeeSr != null) liveCoffeeSr.enabled = (coffeeFrame < 0);
            if (coffeeAnimSr != null)
            {
                coffeeAnimSr.enabled = (coffeeFrame >= 0 && fridgeCoffeeSprites[coffeeFrame] != null);
                if (coffeeAnimSr.enabled) coffeeAnimSr.sprite = fridgeCoffeeSprites[coffeeFrame];
            }

            if (liveBedSr != null) liveBedSr.enabled = (bedFrame < 0);
            if (bedAnimSr != null)
            {
                bedAnimSr.enabled = (bedFrame >= 0 && bedSleepSprites[bedFrame] != null);
                if (bedAnimSr.enabled) bedAnimSr.sprite = bedSleepSprites[bedFrame];
            }

            if (sleepyWalkSr != null)
            {
                sleepyWalkSr.enabled = showSleepyWalker && fridgeCoffeeSprites[3] != null;
                if (sleepyWalkSr.enabled)
                {
                    sleepyWalkSr.transform.position = sleepyWalkerPos;
                    sleepyWalkSr.sortingOrder = Mathf.RoundToInt(-sleepyWalkerPos.y * 100f);
                }
            }

            // Apply live Player walk & unified Master Spritesheet actions between stations
            if (showLivePlayer && livePlayer != null)
            {
                livePlayer.transform.position = livePlayerPos;
                if (livePlayer.Visual != null)
                {
                    if (desiredAction != CharacterActionState.Locomotion)
                    {
                        if (livePlayer.Visual.ActiveAction != desiredAction)
                            livePlayer.Visual.PlayAction(desiredAction, overrideFacing: facing, overrideFlipX: flipX, loop: true);
                        else
                            livePlayer.Visual.TickActionAnimation(dt);
                        livePlayer.Visual.SetBaseSortingOrder(Mathf.RoundToInt(-livePlayerPos.y * 100f));
                    }
                    else
                    {
                        if (livePlayer.Visual.ActiveAction != CharacterActionState.Locomotion)
                            livePlayer.Visual.ClearAction();

                        int frame = 0;
                        if (isWalking)
                        {
                            walkCycleTimer += dt * walkFpsOverride;
                            frame = Mathf.FloorToInt(walkCycleTimer) % 4;
                        }
                        else
                        {
                            walkCycleTimer = 0f;
                        }

                        livePlayer.Visual.SetPose(facing, flipX, frame);
                        livePlayer.Visual.SetBaseSortingOrder(Mathf.RoundToInt(-livePlayerPos.y * 100f));
                    }
                }
            }
            SetLivePlayerVisible(showLivePlayer);

            // Apply live Camera pan/zoom/shake BEFORE tracking speech bubble in screen space!
            if (liveCamera != null)
            {
                liveCamera.transform.position = camTarget + shakeOffset;
                liveCamera.orthographicSize = camOrtho;
            }

            // Update floating RPG Speech Bubble above character's head
            if (speechBubble != null)
            {
                if (showingCompletion || blackFade > 0.35f || string.IsNullOrEmpty(bubbleText))
                {
                    speechBubble.SetVisible(false);
                }
                else
                {
                    speechBubble.SetText(bubbleText);
                    speechBubble.TrackWorldPoint(bubbleAnchor, liveCamera, canvasRect);
                    speechBubble.FadeStep(dt);
                }
            }

            // Apply world lighting & halos
            if (roomNightTintSr != null)
                roomNightTintSr.color = new Color(nightColor.r, nightColor.g, nightColor.b, nightAlpha);
            if (balconyNightMaskSr != null)
                balconyNightMaskSr.color = new Color(0.05f, 0.09f, 0.26f, nightAlpha * 1.45f);
            if (deskLampGlowSr != null)
                deskLampGlowSr.color = new Color(1.0f, 0.78f, 0.34f, lampAlpha);
            if (bedLampGlowSr != null)
                bedLampGlowSr.color = new Color(1.0f, 0.76f, 0.34f, lampAlpha * 0.80f);
            if (laptopGlowSr != null)
                laptopGlowSr.color = new Color(0.45f, 0.92f, 1.0f, laptopAlpha);
            if (fridgeLightSr != null)
                fridgeLightSr.color = new Color(0.74f, 0.94f, 1.0f, fridgeAlpha);

            for (int i = 0; i < morningSunbeams.Count; i++)
            {
                if (morningSunbeams[i] != null)
                    morningSunbeams[i].color = new Color(1.0f, 0.92f, 0.56f, sunbeamAlpha * (i == 0 ? 1f : 0.78f));
            }

            if (blackTransitionOverlay != null)
                blackTransitionOverlay.color = new Color(0.04f, 0.03f, 0.02f, blackFade);
            if (transitionCaptionText != null)
            {
                transitionCaptionText.text = captionStr;
                transitionCaptionText.color = new Color(1f, 0.93f, 0.72f, captionAlpha);
            }
        }

        void SetClock(string text)
        {
            if (clockBadgeText != null && clockBadgeText.text != text)
                clockBadgeText.text = text;
        }

        void ShowCompletionCard()
        {
            if (showingCompletion) return;
            showingCompletion = true;
            completionShownFrame = Time.frameCount;

            ApplyCutsceneAtTime(TotalDuration - 0.1f, 0f);
            speechBubble?.SetVisible(false);
            if (blackTransitionOverlay != null)
                blackTransitionOverlay.color = new Color(0.04f, 0.03f, 0.02f, 0f);
            if (transitionCaptionText != null)
                transitionCaptionText.color = new Color(1f, 0.93f, 0.72f, 0f);
            if (progressFill != null)
                progressFill.rectTransform.anchorMax = new Vector2(1f, 1f);

            if (completionOverlayRoot != null)
            {
                completionOverlayRoot.transform.SetAsLastSibling();
                completionOverlayRoot.SetActive(true);
            }
        }

        void Close(bool won)
        {
            running = false;
            IsCutscenePlaying = false;
            RestoreLiveScene(leaveBesideBed: won);
            CleanupWorldRig();

            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }

            InputContextManager.SetContext(InputContext.Exploration);
            var cb = onComplete;
            onComplete = null;
            cb?.Invoke(won);
        }

        void RestoreLiveScene(bool leaveBesideBed)
        {
            if (liveDeskSr != null) liveDeskSr.enabled = true;
            if (liveFridgeSr != null) liveFridgeSr.enabled = true;
            if (liveCoffeeSr != null) liveCoffeeSr.enabled = true;
            if (liveBedSr != null) liveBedSr.enabled = true;

            if (senkoFanTransform != null)
                senkoFanTransform.localRotation = prevFanRot;
            if (dormRoomLabelObj != null)
                dormRoomLabelObj.SetActive(true);

            if (livePlayer != null)
            {
                livePlayer.transform.position = leaveBesideBed ? BedWalkPos : prevPlayerPos;
                if (livePlayer.Visual != null)
                {
                    livePlayer.Visual.ClearAction();
                    livePlayer.Visual.SetPose(0, false, 0);
                    livePlayer.Visual.SetBaseSortingOrder(Mathf.RoundToInt(-livePlayer.transform.position.y * 100f));
                }
                SetLivePlayerVisible(true);
                if (livePlayerRb != null)
                {
                    livePlayerRb.linearVelocity = Vector2.zero;
                    livePlayerRb.simulated = prevBodySimulated;
                }
                livePlayer.enabled = prevPlayerEnabled;
            }

            if (liveCamera != null)
            {
                liveCamera.orthographicSize = prevCamOrthoSize;
                liveCamera.transform.position = prevCamPos;
            }

            for (int i = 0; i < hiddenBeaconVisuals.Count; i++)
            {
                if (hiddenBeaconVisuals[i] != null)
                    hiddenBeaconVisuals[i].SetActive(true);
            }
            hiddenBeaconVisuals.Clear();

            for (int i = 0; i < pausedBeacons.Count; i++)
            {
                if (pausedBeacons[i] != null)
                {
                    pausedBeacons[i].enabled = true;
                    pausedBeacons[i].RefreshVisibility();
                }
            }
            pausedBeacons.Clear();
        }

        void CleanupWorldRig()
        {
            if (worldRigRoot != null)
            {
                Destroy(worldRigRoot);
                worldRigRoot = null;
            }
            if (radialGlowTex != null)
            {
                Destroy(radialGlowTex);
                radialGlowTex = null;
            }
            if (solidWhiteTex != null)
            {
                Destroy(solidWhiteTex);
                solidWhiteTex = null;
            }
            morningSunbeams.Clear();
            chairSr = null;
            deskAnimSr = null;
            fridgeAnimSr = null;
            coffeeAnimSr = null;
            sleepyWalkSr = null;
            bedAnimSr = null;
            roomNightTintSr = null;
            balconyNightMaskSr = null;
            deskLampGlowSr = null;
            laptopGlowSr = null;
            bedLampGlowSr = null;
            fridgeLightSr = null;
        }

        void OnDestroy()
        {
            if (running)
            {
                IsCutscenePlaying = false;
                RestoreLiveScene(leaveBesideBed: false);
            }
            CleanupWorldRig();
            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }
        }
    }
}
