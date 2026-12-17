using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Handles Campus Weather (random rain every 2-5 days + diagonal 2D rain VFX),
    /// the rainy-day Parking Lot 1 "Aura Farming" student with proximity audio,
    /// and 3 periodic campus Easter Egg students (MU seller, T1 Faker wheelchair,
    /// Ronaldo #7 with "Siuuu!" + highlight audio).
    /// </summary>
    public sealed class CampusWeatherAndEasterEggsController : MonoBehaviour
    {
        const float ParkingStartX = -36.5f;
        const float ParkingEndX = -7.5f;
        const float ParkingWalkY = -15.7f;
        const float AuraWalkSpeed = 1.65f;
        const float AudioProximityRadius = 8.2f;
        const float NoteProximityRadius = 4.6f;

        [Header("Scene References")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] LayeredCharacterVisual auraFarmingVisual;
        [SerializeField] GameObject auraBubbleGo;
        [SerializeField] TMP_FontAsset labelFont;
        [SerializeField] Sprite shadowSprite;

        [Header("Easter Egg Sprites")]
        [SerializeField] Sprite muStudentSprite;
        [SerializeField] Sprite t1FakerWheelchairSprite;
        [SerializeField] Sprite ronaldoStudentSprite;
        [SerializeField] Sprite[] muWalkFrames;
        [SerializeField] Sprite[] t1WalkFrames;
        [SerializeField] Sprite[] ronaldoWalkFrames;

        [Header("Dialogue UI Kit (Optional)")]
        [SerializeField] TMP_FontAsset dialogueBodyFont;
        [SerializeField] Sprite dialogueFrameSprite;
        [SerializeField] Sprite dialogueButtonSprite;

        static readonly int[] EggWalkSequence = { 1, 2, 3, 0 };

        sealed class PeriodicEggAgent
        {
            public string id;
            public string audioResourcePath;
            public string bubbleText;
            public Vector3 pointA;
            public Vector3 pointB;
            public float speed;
            public float initialDelay;
            public float staySeconds;
            public float cooldownMin;
            public float cooldownMax;
            public bool flipWhenMovingLeft;
            public bool restartFromStartOnReenter;
            public Vector3[] roadWaypoints;
            public int currentWaypointIdx;
            public bool continuousRoadLoop;
            public string speakerName;
            public string promptLabel;
            public string[] idolPraiseLines;

            public GameObject rootGo;
            public Transform visualTr;
            public SpriteRenderer spriteRenderer;
            public SpriteRenderer shadowRenderer;
            public GameObject bubbleGo;
            public AudioSource audioSource;
            public AudioClip audioClip;
            public CampusSpecialNpcInteractable interactable;
            public Sprite[] walkFrames;
            public float walkAnimTimer;
            public bool isActive;
            public bool movingAToB;
            public float timer;
            public bool wasInAudioRange;
        }

        // Special NPC dialogue overlay UI
        Canvas specialDialogueCanvas;
        TextMeshProUGUI specialDialogueSpeakerTxt;
        TextMeshProUGUI specialDialogueBodyTxt;
        TextMeshProUGUI specialDialogueNextBtnTxt;
        string[] activeLines;
        int activeLineIndex;
        bool dialogueOpen;
        int dialogueOpenedFrame = -1;

        // Rain overlay UI
        Canvas rainCanvas;
        RawImage rainStreakLayerA;
        RawImage rainStreakLayerB;
        Image rainAtmosphereTint;
        Texture2D rainStreakTex;

        // Aura farming student state
        AudioSource auraAudioSource;
        AudioClip auraClip;
        bool auraGoingEast = true;
        bool auraWasInRange;

        PeriodicEggAgent[] periodicEggs;
        bool isRainingActive;
        bool isCurfewActive;

        public bool IsRainingVisualActive => isRainingActive;
        public bool IsAuraFarmingActive => auraFarmingVisual != null && auraFarmingVisual.gameObject.activeSelf;

        public bool IsMuStudentActive => periodicEggs != null && periodicEggs.Length > 0 && periodicEggs[0].isActive;
        public bool IsT1FakerActive => periodicEggs != null && periodicEggs.Length > 1 && periodicEggs[1].isActive;
        public bool IsRonaldoStudentActive => periodicEggs != null && periodicEggs.Length > 2 && periodicEggs[2].isActive;
        public bool IsSpecialNpcDialogueOpen => dialogueOpen;
        public string ActiveDialogueSpeaker => specialDialogueSpeakerTxt != null ? specialDialogueSpeakerTxt.text : string.Empty;
        public string ActiveDialogueLine => specialDialogueBodyTxt != null ? specialDialogueBodyTxt.text : string.Empty;
        public bool HasAnimatedEasterEggFrames =>
            muWalkFrames != null && muWalkFrames.Length >= 4 && muWalkFrames[0] != null
            && t1WalkFrames != null && t1WalkFrames.Length >= 4 && t1WalkFrames[0] != null
            && ronaldoWalkFrames != null && ronaldoWalkFrames.Length >= 4 && ronaldoWalkFrames[0] != null;

        public Vector3 GetPeriodicEggPosition(string eggId)
        {
            var egg = FindEgg(eggId);
            return egg != null && egg.rootGo != null ? egg.rootGo.transform.position : Vector3.zero;
        }

        public string GetPeriodicEggBubbleText(string eggId)
        {
            var egg = FindEgg(eggId);
            return egg != null ? egg.bubbleText : string.Empty;
        }

        public bool IsPeriodicEggRoadLoop(string eggId)
        {
            var egg = FindEgg(eggId);
            return egg != null && egg.continuousRoadLoop;
        }

        PeriodicEggAgent FindEgg(string eggId)
        {
            if (periodicEggs == null) return null;
            for (int i = 0; i < periodicEggs.Length; i++)
            {
                if (periodicEggs[i].id == eggId) return periodicEggs[i];
            }
            return null;
        }

        public void ConfigureDialogueUi(TMP_FontAsset bodyFont, Sprite modalFrame, Sprite woodBtn)
        {
            dialogueBodyFont = bodyFont;
            dialogueFrameSprite = modalFrame;
            dialogueButtonSprite = woodBtn;
        }

        public void Configure(
            PlayerExplorer explorerRef,
            LayeredCharacterVisual auraVisual,
            TMP_FontAsset font,
            Sprite shadowSp,
            Sprite muSprite,
            Sprite t1FakerSprite,
            Sprite ronaldoSprite)
        {
            player = explorerRef;
            auraFarmingVisual = auraVisual;
            labelFont = font;
            shadowSprite = shadowSp;
            muStudentSprite = muSprite;
            t1FakerWheelchairSprite = t1FakerSprite;
            ronaldoStudentSprite = ronaldoSprite;
        }

        public void ConfigureWalkFrames(Sprite[] muFrames, Sprite[] t1Frames, Sprite[] ronaldoFrames)
        {
            muWalkFrames = muFrames;
            t1WalkFrames = t1Frames;
            ronaldoWalkFrames = ronaldoFrames;
        }

        void Awake()
        {
            EnsureAudioListener();
            EnsureRainOverlay();
            SetupAuraFarmingAudio();
            BuildPeriodicEasterEggs();
        }

        void OnEnable()
        {
            GameEventManager.OnWeatherChanged += HandleWeatherChanged;
            GameEventManager.OnCurfewChanged += HandleCurfewChanged;
            GameEventManager.OnDayAdvanced += HandleDayAdvanced;
        }

        void OnDisable()
        {
            GameEventManager.OnWeatherChanged -= HandleWeatherChanged;
            GameEventManager.OnCurfewChanged -= HandleCurfewChanged;
            GameEventManager.OnDayAdvanced -= HandleDayAdvanced;
        }

        void OnDestroy()
        {
            if (rainStreakTex != null)
            {
                Destroy(rainStreakTex);
                rainStreakTex = null;
            }
        }

        void Start()
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerExplorer>();

            DayCycleManager.Instance?.EnsureRainScheduleInitialized();
            RefreshStatesFromManagers();
            FindAnyObjectByType<InteractionDetector>()?.RefreshRegistry();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool curfewNow = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            bool rainNow = DayCycleManager.Instance != null && DayCycleManager.Instance.IsRainingToday;
            if (curfewNow != isCurfewActive || rainNow != isRainingActive)
                ApplyStates(rainNow, curfewNow);

            if (isRainingActive)
                AnimateRainOverlay(dt);

            if (dialogueOpen)
            {
                if (Time.frameCount > dialogueOpenedFrame)
                {
                    if (Input.GetKeyDown(KeyCode.Escape))
                    {
                        CloseSpecialNpcDialogue();
                        return;
                    }
                    if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    {
                        AdvanceOrCloseSpecialNpcDialogue();
                        return;
                    }
                }
                return;
            }

            if (!isCurfewActive)
            {
                TickAuraFarmingStudent(dt);
                TickPeriodicEggs(dt);
            }
        }

        public void OpenSpecialNpcDialogue(string speaker, string[] lines)
        {
            EnsureSpecialDialogueUi();
            activeLines = (lines != null && lines.Length > 0)
                ? lines
                : new[] { "Chào bạn tân sinh viên KHTN nhé!" };
            activeLineIndex = 0;
            dialogueOpen = true;
            dialogueOpenedFrame = Time.frameCount;

            if (specialDialogueSpeakerTxt != null)
                specialDialogueSpeakerTxt.text = string.IsNullOrEmpty(speaker) ? "Sinh viên KHTN" : speaker;

            UpdateSpecialDialogueLineUi();
            if (specialDialogueCanvas != null)
                specialDialogueCanvas.gameObject.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        public void AdvanceOrCloseSpecialNpcDialogue()
        {
            if (!dialogueOpen) return;
            activeLineIndex++;
            if (activeLines == null || activeLineIndex >= activeLines.Length)
            {
                CloseSpecialNpcDialogue();
                return;
            }
            UpdateSpecialDialogueLineUi();
        }

        public void CloseSpecialNpcDialogue()
        {
            dialogueOpen = false;
            if (specialDialogueCanvas != null)
                specialDialogueCanvas.gameObject.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        void UpdateSpecialDialogueLineUi()
        {
            if (specialDialogueBodyTxt != null && activeLines != null && activeLineIndex >= 0 && activeLineIndex < activeLines.Length)
                specialDialogueBodyTxt.text = activeLines[activeLineIndex];
            if (specialDialogueNextBtnTxt != null && activeLines != null)
                specialDialogueNextBtnTxt.text = activeLineIndex < activeLines.Length - 1 ? "Tiếp tục (E)" : "Xong (E)";
        }

        void EnsureSpecialDialogueUi()
        {
            if (specialDialogueCanvas != null) return;

            var canvasGo = new GameObject("SpecialNpcDialogueCanvas");
            canvasGo.transform.SetParent(transform, false);
            specialDialogueCanvas = canvasGo.AddComponent<Canvas>();
            specialDialogueCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            specialDialogueCanvas.sortingOrder = 21500;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            TMP_FontAsset font = dialogueBodyFont != null ? dialogueBodyFont : labelFont;
            var boxImg = UiFactory.CreatePanel("DialogueBox", canvasGo.transform, Color.white, dialogueFrameSprite, true, 1.15f);
            if (dialogueFrameSprite == null) boxImg.color = UiTheme.PanelPaper;
            var boxRt = boxImg.rectTransform;
            boxRt.anchorMin = new Vector2(0.5f, 0f);
            boxRt.anchorMax = new Vector2(0.5f, 0f);
            boxRt.pivot = new Vector2(0.5f, 0f);
            boxRt.anchoredPosition = new Vector2(0f, 34f);
            boxRt.sizeDelta = new Vector2(760f, 210f);

            var namePill = UiFactory.CreatePanel("SpeakerPill", boxRt, UiTheme.WoodBrown, null, false);
            var nameRt = namePill.rectTransform;
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(0f, 1f);
            nameRt.pivot = new Vector2(0f, 1f);
            nameRt.anchoredPosition = new Vector2(30f, -20f);
            nameRt.sizeDelta = new Vector2(310f, 36f);

            specialDialogueSpeakerTxt = UiFactory.CreateText("SpeakerName", nameRt, "Sinh viên KHTN",
                font, 17f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.StretchFill(specialDialogueSpeakerTxt.rectTransform, 14f, 4f, 14f, 4f);

            var innerPaper = UiFactory.CreatePanel("BodyPaper", boxRt, UiTheme.PanelSoft, null, false);
            UiFactory.StretchFill(innerPaper.rectTransform, 30f, 66f, 30f, 62f);

            specialDialogueBodyTxt = UiFactory.CreateText("DialogueBody", innerPaper.transform, "",
                font, 16.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft, FontStyles.Normal);
            UiFactory.StretchFill(specialDialogueBodyTxt.rectTransform, 16f, 10f, 16f, 10f);

            var closeBtn = UiFactory.CreateCozyButton("BtnCloseDialogue", boxRt, "Đóng (Esc)",
                font, dialogueButtonSprite, dialogueButtonSprite != null ? UiTheme.InkOnWood : UiTheme.InkPrimary,
                out _, 14.5f, 1.5f, dialogueButtonSprite != null);
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(0f, 0f);
            closeRt.anchorMax = new Vector2(0f, 0f);
            closeRt.pivot = new Vector2(0f, 0f);
            closeRt.anchoredPosition = new Vector2(30f, 20f);
            closeRt.sizeDelta = new Vector2(140f, 38f);
            closeBtn.onClick.AddListener(CloseSpecialNpcDialogue);

            var nextBtn = UiFactory.CreateCozyButton("BtnNextDialogue", boxRt, "Tiếp tục (E)",
                font, dialogueButtonSprite, dialogueButtonSprite != null ? UiTheme.InkOnWood : UiTheme.InkPrimary,
                out specialDialogueNextBtnTxt, 15f, 1.5f, dialogueButtonSprite != null);
            var nextRt = nextBtn.GetComponent<RectTransform>();
            nextRt.anchorMin = new Vector2(1f, 0f);
            nextRt.anchorMax = new Vector2(1f, 0f);
            nextRt.pivot = new Vector2(1f, 0f);
            nextRt.anchoredPosition = new Vector2(-30f, 20f);
            nextRt.sizeDelta = new Vector2(170f, 38f);
            nextBtn.onClick.AddListener(AdvanceOrCloseSpecialNpcDialogue);

            canvasGo.SetActive(false);
        }

        /// <summary>
        /// Immediately spawns all 3 periodic Easter Egg students for QA / Play Mode verification.
        /// </summary>
        public void ForceSpawnEasterEggsForTesting()
        {
            if (periodicEggs == null) BuildPeriodicEasterEggs();
            for (int i = 0; i < periodicEggs.Length; i++)
            {
                var egg = periodicEggs[i];
                egg.isActive = true;
                egg.movingAToB = true;
                egg.timer = egg.staySeconds;
                if (egg.rootGo != null)
                {
                    if (egg.continuousRoadLoop && egg.roadWaypoints != null && egg.roadWaypoints.Length > 0)
                    {
                        egg.rootGo.transform.position = egg.roadWaypoints[0];
                        egg.currentWaypointIdx = egg.roadWaypoints.Length > 1 ? 1 : 0;
                    }
                    else
                    {
                        egg.rootGo.transform.position = Vector3.Lerp(egg.pointA, egg.pointB, 0.35f + i * 0.1f);
                    }
                    egg.rootGo.SetActive(true);
                }
            }
            FindAnyObjectByType<InteractionDetector>()?.RefreshRegistry();
        }

        public void RefreshStatesFromManagers()
        {
            bool rain = DayCycleManager.Instance != null && DayCycleManager.Instance.IsRainingToday;
            bool curfew = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            ApplyStates(rain, curfew);
        }

        void HandleWeatherChanged(bool raining) => RefreshStatesFromManagers();
        void HandleCurfewChanged(bool _) => RefreshStatesFromManagers();
        void HandleDayAdvanced(int _) => RefreshStatesFromManagers();

        void ApplyStates(bool rainNow, bool curfewNow)
        {
            isRainingActive = rainNow;
            isCurfewActive = curfewNow;

            if (rainCanvas != null)
                rainCanvas.gameObject.SetActive(rainNow);

            bool showAura = rainNow && !curfewNow;
            if (auraFarmingVisual != null)
            {
                if (showAura && !auraFarmingVisual.gameObject.activeSelf)
                {
                    auraFarmingVisual.transform.position = new Vector3(ParkingStartX, ParkingWalkY, 0f);
                    auraGoingEast = true;
                }
                auraFarmingVisual.gameObject.SetActive(showAura);
            }
            if (!showAura && auraAudioSource != null && auraAudioSource.isPlaying)
                auraAudioSource.Stop();

            if (periodicEggs != null)
            {
                foreach (var egg in periodicEggs)
                {
                    if (curfewNow)
                    {
                        egg.isActive = false;
                        if (egg.rootGo != null) egg.rootGo.SetActive(false);
                        if (egg.audioSource != null && egg.audioSource.isPlaying) egg.audioSource.Stop();
                    }
                    else if (egg.continuousRoadLoop)
                    {
                        egg.isActive = true;
                        if (egg.rootGo != null && !egg.rootGo.activeSelf)
                            egg.rootGo.SetActive(true);
                    }
                }
            }
        }

        static void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main ?? FindAnyObjectByType<Camera>();
            if (cam != null)
                cam.gameObject.AddComponent<AudioListener>();
        }

        void SetupAuraFarmingAudio()
        {
            if (auraFarmingVisual == null) return;
            auraClip = Resources.Load<AudioClip>("Audio/EasterEggs/aura_farming");
            auraAudioSource = auraFarmingVisual.gameObject.GetComponent<AudioSource>();
            if (auraAudioSource == null)
                auraAudioSource = auraFarmingVisual.gameObject.AddComponent<AudioSource>();

            auraAudioSource.clip = auraClip;
            auraAudioSource.loop = true;
            auraAudioSource.playOnAwake = false;
            auraAudioSource.spatialBlend = 0f; // Manual 2D distance falloff avoids orthographic Z offset loss
            auraAudioSource.volume = 0f;

            if (auraBubbleGo == null && labelFont != null)
            {
                auraBubbleGo = CreateProximityTag(auraFarmingVisual.transform, "Aura Farming", new Vector3(0f, 1.9f, 0f));
                auraBubbleGo.SetActive(false);
            }
        }

        void BuildPeriodicEasterEggs()
        {
            periodicEggs = new[]
            {
                new PeriodicEggAgent
                {
                    id = "EASTER_MU",
                    audioResourcePath = "Audio/EasterEggs/glory_glory_mu",
                    bubbleText = "Áo MU nè bạn ơi!",
                    pointA = new Vector3(21.4f, 9.6f, 0f),
                    pointB = new Vector3(28.4f, 9.6f, 0f),
                    speed = 1.65f,
                    initialDelay = 3f,
                    staySeconds = 28f,
                    cooldownMin = 30f,
                    cooldownMax = 50f,
                    flipWhenMovingLeft = true,
                    restartFromStartOnReenter = false,
                    speakerName = "Sinh viên Fan MU",
                    promptLabel = "Nói chuyện với fan MU (E)",
                    idolPraiseLines = new[]
                    {
                        "Quỷ Đỏ MU mãi đỉnh bạn ơi! Hồi xưa xem Rooney, Ronaldo, Bruno kéo team mà nổi cả da gà.",
                        "Đứng ngay trước Nhà Thi Đấu mà nghe 'Glory Glory Man United' là tự nhiên thấy tinh thần thi đấu lên hẳn luôn!"
                    }
                },
                new PeriodicEggAgent
                {
                    id = "EASTER_T1_FAKER",
                    audioResourcePath = null,
                    bubbleText = "Xương rồng đơm lá đơm hoa...",
                    continuousRoadLoop = true,
                    roadWaypoints = new[]
                    {
                        new Vector3(10.6f, -15.5f, 0f),
                        new Vector3(10.6f, -10.8f, 0f),
                        new Vector3(-18.0f, -10.8f, 0f),
                        new Vector3(-18.0f, -15.5f, 0f)
                    },
                    speed = 2.35f,
                    initialDelay = 0f,
                    staySeconds = 999f,
                    cooldownMin = 0f,
                    cooldownMax = 0f,
                    flipWhenMovingLeft = true,
                    restartFromStartOnReenter = false,
                    speakerName = "Fan T1 · Áo Faker",
                    promptLabel = "Nói chuyện với fan T1 Faker (E)",
                    idolPraiseLines = new[]
                    {
                        "Xương rồng đơm lá đơm hoa... Quỷ Vương Faker bất tử với 5 chiếc cúp vô địch thế giới CKTG cùng T1 đó bạn!",
                        "Mùa nào T1 gặp khó, cứ nhớ pha Azir đẩy thần thánh với Orianna của chủ tịch là lại có động lực cày đồ án xuyên đêm!"
                    }
                },
                new PeriodicEggAgent
                {
                    id = "EASTER_RONALDO",
                    audioResourcePath = "Audio/EasterEggs/ronaldo_siuuu",
                    bubbleText = "SIUUU! CR7",
                    pointA = new Vector3(9.4f, -8.8f, 0f),
                    pointB = new Vector3(9.4f, 0.8f, 0f),
                    speed = 1.75f,
                    initialDelay = 12f,
                    staySeconds = 26f,
                    cooldownMin = 35f,
                    cooldownMax = 55f,
                    flipWhenMovingLeft = false,
                    restartFromStartOnReenter = true,
                    speakerName = "Fan Cristiano Ronaldo",
                    promptLabel = "Nói chuyện với fan CR7 (E)",
                    idolPraiseLines = new[]
                    {
                        "SIUUU! Anh Bảy Cristiano Ronaldo là hình mẫu kỷ luật số 1 luôn — 39-40 tuổi vẫn tập luyện như ngày đầu!",
                        "Mỗi lần nản chuyện học hành là mình lại bật highlight CR7 để nhớ câu nói: Tài năng mà không nỗ lực thì cũng vô nghĩa."
                    }
                }
            };

            Sprite[] sprites = { muStudentSprite, t1FakerWheelchairSprite, ronaldoStudentSprite };
            Sprite[][] frameSets = { muWalkFrames, t1WalkFrames, ronaldoWalkFrames };
            float[] scales = { 1.12f, 1.12f, 1.12f };

            for (int i = 0; i < periodicEggs.Length; i++)
            {
                var egg = periodicEggs[i];
                egg.walkFrames = frameSets[i];
                Vector3 startPos = egg.continuousRoadLoop && egg.roadWaypoints != null && egg.roadWaypoints.Length > 0
                    ? egg.roadWaypoints[0]
                    : egg.pointA;

                var go = new GameObject(egg.id);
                go.transform.SetParent(transform, false);
                go.transform.position = startPos;
                go.transform.localScale = Vector3.one * scales[i];

                var col = go.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.4f, 1.8f);
                col.offset = new Vector2(0f, 0.7f);

                var npcInteractable = go.AddComponent<CampusSpecialNpcInteractable>();
                npcInteractable.Configure(egg.id, egg.speakerName, egg.promptLabel, egg.idolPraiseLines, this);
                egg.interactable = npcInteractable;

                var visGo = new GameObject("Visual");
                visGo.transform.SetParent(go.transform, false);
                var sr = visGo.AddComponent<SpriteRenderer>();
                sr.sprite = (egg.walkFrames != null && egg.walkFrames.Length > 0 && egg.walkFrames[0] != null)
                    ? egg.walkFrames[0]
                    : sprites[i];
                sr.sortingOrder = Mathf.RoundToInt(-startPos.y * 100f);
                egg.visualTr = visGo.transform;

                if (shadowSprite != null)
                {
                    var sh = new GameObject("Shadow");
                    sh.transform.SetParent(go.transform, false);
                    sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                    sh.transform.localScale = i == 1 ? new Vector3(1.25f, 1.0f, 1f) : new Vector3(1.02f, 1.0f, 1f);
                    var shSr = sh.AddComponent<SpriteRenderer>();
                    shSr.sprite = shadowSprite;
                    shSr.sortingOrder = Mathf.RoundToInt(-startPos.y * 100f) - 1;
                    egg.shadowRenderer = shSr;
                }

                if (labelFont != null)
                {
                    float bubbleY = i == 1 ? 2.15f : 1.75f;
                    egg.bubbleGo = CreateProximityTag(go.transform, egg.bubbleText, new Vector3(0f, bubbleY, 0f));
                    egg.bubbleGo.SetActive(false);
                }

                if (!string.IsNullOrEmpty(egg.audioResourcePath))
                {
                    egg.audioClip = Resources.Load<AudioClip>(egg.audioResourcePath);
                    egg.audioSource = go.AddComponent<AudioSource>();
                    egg.audioSource.clip = egg.audioClip;
                    egg.audioSource.loop = true;
                    egg.audioSource.playOnAwake = false;
                    egg.audioSource.spatialBlend = 0f;
                    egg.audioSource.volume = 0f;
                }

                egg.rootGo = go;
                egg.spriteRenderer = sr;
                if (egg.continuousRoadLoop)
                {
                    egg.isActive = true;
                    egg.currentWaypointIdx = (egg.roadWaypoints != null && egg.roadWaypoints.Length > 1) ? 1 : 0;
                    go.SetActive(true);
                }
                else
                {
                    egg.isActive = false;
                    egg.timer = egg.initialDelay;
                    go.SetActive(false);
                }
            }
            FindAnyObjectByType<InteractionDetector>()?.RefreshRegistry();
        }

        void TickAuraFarmingStudent(float dt)
        {
            if (auraFarmingVisual == null || !auraFarmingVisual.gameObject.activeSelf)
                return;

            float targetX = auraGoingEast ? ParkingEndX : ParkingStartX;
            Vector3 target = new Vector3(targetX, ParkingWalkY, 0f);
            bool arrived = CampusAmbientTrafficController.MoveWalkerStep(auraFarmingVisual, target, AuraWalkSpeed, dt);
            if (arrived)
                auraGoingEast = !auraGoingEast;

            float dist = GetPlayerDistance2D(auraFarmingVisual.transform.position);
            UpdateProximityAudio(auraAudioSource, auraClip, dist, 0.80f, false, ref auraWasInRange, dt);
            if (auraBubbleGo != null)
                auraBubbleGo.SetActive(dist <= NoteProximityRadius);
        }

        void TickPeriodicEggs(float dt)
        {
            if (periodicEggs == null) return;

            for (int i = 0; i < periodicEggs.Length; i++)
            {
                var egg = periodicEggs[i];
                if (egg.continuousRoadLoop && egg.roadWaypoints != null && egg.roadWaypoints.Length >= 2)
                {
                    egg.isActive = true;
                    if (egg.rootGo == null) continue;
                    if (!egg.rootGo.activeSelf) egg.rootGo.SetActive(true);

                    Vector3 target = egg.roadWaypoints[egg.currentWaypointIdx % egg.roadWaypoints.Length];
                    Vector3 pos = egg.rootGo.transform.position;
                    Vector2 delta = target - pos;
                    if (delta.magnitude <= 0.1f)
                    {
                        egg.currentWaypointIdx = (egg.currentWaypointIdx + 1) % egg.roadWaypoints.Length;
                    }
                    else
                    {
                        StepPeriodicEggVisual(egg, i, pos, target, delta, dt);
                    }

                    float roadDist = GetPlayerDistance2D(egg.rootGo.transform.position);
                    UpdateProximityAudio(egg.audioSource, egg.audioClip, roadDist, 0.82f, egg.restartFromStartOnReenter, ref egg.wasInAudioRange, dt);
                    if (egg.bubbleGo != null)
                        egg.bubbleGo.SetActive(roadDist <= NoteProximityRadius);
                    continue;
                }

                if (!egg.isActive)
                {
                    egg.timer -= dt;
                    if (egg.timer <= 0f)
                    {
                        egg.isActive = true;
                        egg.movingAToB = true;
                        egg.wasInAudioRange = false;
                        egg.timer = egg.staySeconds;
                        if (egg.rootGo != null)
                        {
                            egg.rootGo.transform.position = egg.pointA;
                            egg.rootGo.SetActive(true);
                        }
                    }
                    continue;
                }

                egg.timer -= dt;
                if (egg.timer <= 0f)
                {
                    egg.isActive = false;
                    egg.wasInAudioRange = false;
                    egg.timer = UnityEngine.Random.Range(egg.cooldownMin, egg.cooldownMax);
                    if (egg.audioSource != null && egg.audioSource.isPlaying)
                        egg.audioSource.Stop();
                    if (egg.rootGo != null)
                        egg.rootGo.SetActive(false);
                    continue;
                }

                if (egg.rootGo != null)
                {
                    Vector3 target = egg.movingAToB ? egg.pointB : egg.pointA;
                    Vector3 pos = egg.rootGo.transform.position;
                    Vector2 delta = target - pos;
                    if (delta.magnitude <= 0.08f)
                    {
                        egg.movingAToB = !egg.movingAToB;
                    }
                    else
                    {
                        StepPeriodicEggVisual(egg, i, pos, target, delta, dt);
                    }

                    float dist = GetPlayerDistance2D(egg.rootGo.transform.position);
                    UpdateProximityAudio(egg.audioSource, egg.audioClip, dist, 0.82f, egg.restartFromStartOnReenter, ref egg.wasInAudioRange, dt);
                    if (egg.bubbleGo != null)
                        egg.bubbleGo.SetActive(dist <= NoteProximityRadius);
                }
            }
        }

        void StepPeriodicEggVisual(PeriodicEggAgent egg, int index, Vector3 pos, Vector3 target, Vector2 delta, float dt)
        {
            Vector3 next = Vector3.MoveTowards(pos, target, egg.speed * dt);
            float bob = Mathf.Abs(Mathf.Sin(Time.time * 7.5f + index)) * 0.025f;
            egg.rootGo.transform.position = new Vector3(next.x, next.y, 0f);
            int order = Mathf.RoundToInt(-next.y * 100f);
            if (egg.shadowRenderer != null)
                egg.shadowRenderer.sortingOrder = order - 1;
            if (egg.spriteRenderer != null)
            {
                egg.spriteRenderer.sortingOrder = order;
                if (egg.flipWhenMovingLeft && Mathf.Abs(delta.x) > 0.02f)
                    egg.spriteRenderer.flipX = delta.x < -0.02f;

                if (egg.walkFrames != null && egg.walkFrames.Length >= 4)
                {
                    float animFps = index == 1 ? 8.5f : 7.5f;
                    egg.walkAnimTimer += dt * animFps;
                    int seqIdx = Mathf.FloorToInt(egg.walkAnimTimer) % EggWalkSequence.Length;
                    Sprite nextFrame = egg.walkFrames[EggWalkSequence[seqIdx]];
                    if (nextFrame != null)
                        egg.spriteRenderer.sprite = nextFrame;
                }
            }
            if (egg.visualTr != null)
                egg.visualTr.localPosition = new Vector3(0f, bob, 0f);
            if (egg.bubbleGo != null)
                egg.bubbleGo.transform.localPosition = new Vector3(0f, (index == 1 ? 2.15f : 1.75f) + bob * 0.5f, 0f);
        }

        float GetPlayerDistance2D(Vector3 targetPos)
        {
            if (player == null)
                player = FindAnyObjectByType<PlayerExplorer>();
            if (player == null) return 999f;
            return Vector2.Distance(player.transform.position, targetPos);
        }

        static void UpdateProximityAudio(
            AudioSource source,
            AudioClip clip,
            float distance,
            float maxVol,
            bool restartOnReenter,
            ref bool wasInRange,
            float dt)
        {
            if (source == null || clip == null) return;

            bool inRange = distance <= AudioProximityRadius;
            float targetVol = inRange
                ? maxVol * Mathf.Clamp01(1f - (distance - 1.5f) / (AudioProximityRadius - 1.5f))
                : 0f;
            targetVol *= Audio.AudioDirector.SfxVolume;
            if (source.isPlaying && source.volume > 0.1f) Audio.AudioDirector.HoldForExternalMusic();

            if (inRange && !wasInRange && restartOnReenter)
            {
                source.Stop();
                source.time = 0f;
            }
            wasInRange = inRange;

            if (targetVol > 0.01f)
            {
                if (!source.isPlaying)
                    source.Play();
                source.volume = Mathf.MoveTowards(source.volume, targetVol, dt * 1.8f);
            }
            else if (source.isPlaying)
            {
                source.volume = Mathf.MoveTowards(source.volume, 0f, dt * 1.5f);
                if (source.volume <= 0.01f)
                    source.Stop();
            }
        }

        GameObject CreateProximityTag(Transform parent, string text, Vector3 localPos)
        {
            var go = new GameObject("ProximityTag");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            float inv = Mathf.Abs(parent.localScale.x) > 0.001f ? 1f / parent.localScale.x : 1f;
            go.transform.localScale = new Vector3(inv, inv, 1f);

            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = labelFont;
            tmp.text = text;
            tmp.fontSize = 2.65f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.96f, 0.72f, 1f);
            tmp.outlineWidth = 0.36f;
            tmp.outlineColor = new Color(0.10f, 0.08f, 0.05f, 1f);
            tmp.sortingOrder = 25200;
            tmp.rectTransform.sizeDelta = new Vector2(6.8f, 1.1f);
            return go;
        }

        void EnsureRainOverlay()
        {
            if (rainCanvas != null) return;

            var go = new GameObject("CampusRainOverlayCanvas");
            go.transform.SetParent(transform, false);
            rainCanvas = go.AddComponent<Canvas>();
            rainCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rainCanvas.sortingOrder = 18000; // Below Chapter1HudCanvas (~20000+) & modals, above world

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);

            // Subtle rainy blue-slate tint
            var tintGo = new GameObject("RainTint");
            tintGo.transform.SetParent(go.transform, false);
            var tintRt = tintGo.AddComponent<RectTransform>();
            tintRt.anchorMin = Vector2.zero;
            tintRt.anchorMax = Vector2.one;
            tintRt.offsetMin = Vector2.zero;
            tintRt.offsetMax = Vector2.zero;
            rainAtmosphereTint = tintGo.AddComponent<Image>();
            rainAtmosphereTint.color = new Color(0.14f, 0.24f, 0.42f, 0.14f);
            rainAtmosphereTint.raycastTarget = false;

            rainStreakTex = BuildDiagonalRainTexture(128, 128);

            rainStreakLayerA = CreateRainStreakLayer(go.transform, "RainStreaksFront", new Color(0.82f, 0.92f, 1f, 0.42f), new Rect(0f, 0f, 5.5f, 3.2f));
            rainStreakLayerB = CreateRainStreakLayer(go.transform, "RainStreaksBack", new Color(0.72f, 0.85f, 0.98f, 0.24f), new Rect(0.35f, 0.2f, 7.5f, 4.4f));

            go.SetActive(false);
        }

        RawImage CreateRainStreakLayer(Transform parent, string name, Color tint, Rect uv)
        {
            var layerGo = new GameObject(name);
            layerGo.transform.SetParent(parent, false);
            var rt = layerGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var raw = layerGo.AddComponent<RawImage>();
            raw.texture = rainStreakTex;
            raw.color = tint;
            raw.uvRect = uv;
            raw.raycastTarget = false;
            return raw;
        }

        void AnimateRainOverlay(float dt)
        {
            if (rainStreakLayerA != null)
            {
                var r = rainStreakLayerA.uvRect;
                r.x = (r.x + dt * 0.48f) % 1f;
                r.y = (r.y + dt * 1.95f) % 1f;
                rainStreakLayerA.uvRect = r;
            }
            if (rainStreakLayerB != null)
            {
                var r = rainStreakLayerB.uvRect;
                r.x = (r.x + dt * 0.30f) % 1f;
                r.y = (r.y + dt * 1.35f) % 1f;
                rainStreakLayerB.uvRect = r;
            }
        }

        static Texture2D BuildDiagonalRainTexture(int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var clear = new Color32[width * height];
            tex.SetPixels32(clear);

            // Procedural crisp pixel-art diagonal raindrops (tiled seamlessly)
            int[] seedsX = { 7, 23, 39, 55, 71, 89, 105, 121, 14, 48, 82, 112 };
            int[] seedsY = { 10, 62, 28, 94, 44, 14, 78, 52, 86, 18, 104, 34 };
            int[] lengths = { 13, 10, 15, 11, 14, 9, 12, 16, 11, 13, 10, 14 };

            for (int s = 0; s < seedsX.Length; s++)
            {
                int sx = seedsX[s];
                int sy = seedsY[s];
                int len = lengths[s];
                for (int step = 0; step < len; step++)
                {
                    int px = (sx - step / 3 + width * 4) % width;
                    int py = (sy - step + height * 4) % height;
                    byte alpha = (byte)Mathf.RoundToInt(220f * (1f - step / (float)(len + 2)));
                    tex.SetPixel(px, py, new Color32(235, 246, 255, alpha));
                }
            }

            tex.Apply(false, false);
            return tex;
        }
    }
}
