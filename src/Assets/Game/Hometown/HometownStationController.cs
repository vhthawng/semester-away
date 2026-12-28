using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.Transport;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Hometown
{
    /// <summary>
    /// Orchestrates Scene_HometownStation.unity (Prologue):
    /// 1. Station Phase: Hometown Petrolimex station (Bình Định / Quảng Ngãi), continuous
    ///    passing sleeper coaches along Quốc lộ 1A, Mom farewell dialogue, boarding the parked coach.
    /// 2. Coastal Highway Cutscene Phase (28s, skippable anytime): Smoothly transitions to a dedicated
    ///    32-bit Hi-Bit 5-layer Central Vietnam coastal ocean parallax highway (sunset -> indigo twilight,
    ///    animated ocean surf, coastal mountains & lighthouse, swaying palms & QL1A guardrail, asphalt road)
    ///    with Rumba Bolero music and 4 fading opening narration captions before arriving at Scene_DormStreet.
    /// </summary>
    public sealed class HometownStationController : MonoBehaviour
    {
        public const float RideDurationSeconds = 28f;
        const float HighwayTilePeriod = 64f;
        const float CoastalCoachRoadSpeed = 12.5f;
        const float TransitionFadeDuration = 0.55f;

        [Serializable]
        public sealed class CoachRigRefs
        {
            public Transform root;
            public Transform chassisRoot;
            public SpriteRenderer bodyRenderer;
            public Transform rearWheel;
            public Transform frontWheel;
            public GameObject openDoorOverlay;
            public GameObject headlightGlow;
            public GameObject boardingGlow;
            public GameObject turnSignalGlow;
            public GameObject brakeLightGlow;
            public SpriteRenderer doorRenderer;
            public SpriteRenderer rearWheelRenderer;
            public SpriteRenderer frontWheelRenderer;
        }

        [Serializable]
        public sealed class PassingCoachSpec
        {
            public CoachRigRefs rig;
            public float speed;
            public bool goingEast;
            public float baseScale = 1.42f;
            public float wrapMinX;
            public float wrapMaxX;
        }

        [Serializable]
        public sealed class ParallaxStripRig
        {
            public Transform tileA;
            public Transform tileB;
            public float tileWidth = 25.6f;
            public float scrollSpeed = 4f;
        }

        [Header("World & Character")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] InteractionDetector interactionDetector;
        [SerializeField] Camera mainCamera;
        [SerializeField] CoachRigRefs departureCoachRig;
        [SerializeField] Transform momTransform;
        [SerializeField] GameObject styrofoamBoxGo;
        [SerializeField] WorldQuestBeacon momBeacon;
        [SerializeField] WorldQuestBeacon boxBeacon;
        [SerializeField] WorldQuestBeacon coachBeacon;
        [SerializeField] GameObject boardingZoneVisual;
        [SerializeField] SpriteRenderer boardingPadSr;
        [SerializeField] TextMeshPro boardingZoneLabel;
        [SerializeField] Sprite boxCarryDownSprite;
        [SerializeField] Sprite boxCarryUpSprite;
        [SerializeField] Sprite boxCarrySideSprite;
        [SerializeField] TextMeshPro petrolimexSignText;
        [SerializeField] Transform[] highwayLoopChunks = Array.Empty<Transform>();
        [SerializeField] PassingCoachSpec[] passingCoaches = Array.Empty<PassingCoachSpec>();

        [Header("Coastal Highway 28s Cutscene Stage")]
        [SerializeField] GameObject coastalStageRoot;
        [SerializeField] Vector3 coastalCameraPos = new Vector3(220f, 0f, -10f);
        [SerializeField] ParallaxStripRig[] coastalParallaxLayers = Array.Empty<ParallaxStripRig>();
        [SerializeField] SpriteRenderer[] twilightSkyRenderers = Array.Empty<SpriteRenderer>();
        [SerializeField] SpriteRenderer[] oceanWaveRenderers = Array.Empty<SpriteRenderer>();
        [SerializeField] Sprite oceanWaveFrame0;
        [SerializeField] Sprite oceanWaveFrame1;
        [SerializeField] SpriteRenderer coastalHeadlightConeSr;
        [SerializeField] SpriteRenderer coastalDuskOverlaySr;
        [SerializeField] CoachRigRefs coastalOncomingCoach;
        [SerializeField] Transform coachThoughtBubbleRoot;
        [SerializeField] SpriteRenderer coachThoughtBubbleBgSr;
        [SerializeField] TextMeshPro coachThoughtBubbleText;

        [Header("Station UI")]
        [SerializeField] GameObject stationHudRoot;
        [SerializeField] TextMeshProUGUI objectiveTitleText;
        [SerializeField] TextMeshProUGUI objectiveDetailText;
        [SerializeField] TextMeshProUGUI stationHintText;
        [SerializeField] TextMeshProUGUI promptBannerText;
        [SerializeField] GameObject promptBannerRoot;
        [SerializeField] GameObject toastBannerRoot;
        [SerializeField] TextMeshProUGUI toastBannerText;

        [Header("Mom Dialogue Modal")]
        [SerializeField] GameObject dialogueModalRoot;
        [SerializeField] Image dialoguePortraitImg;
        [SerializeField] TextMeshProUGUI dialogueSpeakerText;
        [SerializeField] TextMeshProUGUI dialogueBodyText;
        [SerializeField] Button dialogueNextBtn;
        [SerializeField] TextMeshProUGUI dialogueNextLabel;

        [Header("Coach Ride Cutscene HUD")]
        [SerializeField] GameObject rideHudRoot;
        [SerializeField] TextMeshProUGUI rideRouteText;
        [SerializeField] TextMeshProUGUI rideTimerText;
        [SerializeField] TextMeshProUGUI rideMusicText;
        [SerializeField] Image rideProgressFill;
        [SerializeField] Button skipRideBtn;
        [SerializeField] Button muteMusicBtn;
        [SerializeField] TextMeshProUGUI muteMusicLabel;
        [SerializeField] CanvasGroup storyCaptionGroup;
        [SerializeField] TextMeshProUGUI storyCaptionText;
        [SerializeField] Image fadeCurtainImg;

        [Header("Audio")]
        [SerializeField] AudioClip coachMusicClip;

        AudioSource musicSource;
        bool hasTalkedToMom;
        bool hasPickedUpBox;
        bool isDialogueOpen;
        bool isRidingCoach;
        bool isFadingToCoastal;
        bool isFadingInCoastal;
        bool isFadingToDorm;
        bool isMuted;
        bool transitioningOut;
        int dialogueIndex;
        string[] dialogueLines = Array.Empty<string>();
        string[] momLines = Array.Empty<string>();
        bool playerSpeaking;
        bool saidFarewell;
        int dialogueOpenedFrame;
        UiLayeredCharacterAvatar playerPortrait;
        string[] rideStoryBeats = Array.Empty<string>();
        float rideRemainingSec = RideDurationSeconds;
        float rideElapsedSec;
        float fadeTimer;
        float humPhase;
        float waveAnimTimer;
        bool waveFrameToggle;
        float oncomingCooldown = 5.5f;
        bool oncomingActive;
        float toastTimer;
        string hometownLabel = "Bình Định";

        public bool HasTalkedToMom => hasTalkedToMom;
        public bool HasPickedUpBox => hasPickedUpBox;
        public bool IsInStationPhase => !isRidingCoach && !isFadingToCoastal && !transitioningOut;
        public bool IsRidingCoach => isRidingCoach;
        public bool HasCoastalCutsceneStage =>
            coastalStageRoot != null
            && coastalParallaxLayers != null && coastalParallaxLayers.Length >= 5
            && oceanWaveFrame0 != null && oceanWaveFrame1 != null;

        public void WireReferences(
            PlayerExplorer explorerRef,
            InteractionDetector detectorRef,
            Camera camRef,
            CoachRigRefs coachRig,
            Transform momTr,
            GameObject boxGo,
            WorldQuestBeacon momBcn,
            WorldQuestBeacon coachBcn,
            TextMeshPro signTmp,
            Transform[] loopChunks,
            PassingCoachSpec[] passingSpecs,
            GameObject stHudRoot,
            TextMeshProUGUI objTitle,
            TextMeshProUGUI objDetail,
            TextMeshProUGUI stHint,
            GameObject pBannerRoot,
            TextMeshProUGUI pBannerTxt,
            GameObject tBannerRoot,
            TextMeshProUGUI tBannerTxt,
            GameObject dlgRoot,
            Image dlgPortrait,
            TextMeshProUGUI dlgSpeaker,
            TextMeshProUGUI dlgBody,
            Button dlgNextBtn,
            TextMeshProUGUI dlgNextLbl,
            GameObject rideRoot,
            TextMeshProUGUI rideRoute,
            TextMeshProUGUI rideTimer,
            TextMeshProUGUI rideMusic,
            Image rideFill,
            Button skipBtn,
            Button muteBtn,
            TextMeshProUGUI muteLbl,
            AudioClip musicClip)
        {
            player = explorerRef;
            interactionDetector = detectorRef;
            mainCamera = camRef;
            departureCoachRig = coachRig;
            momTransform = momTr;
            styrofoamBoxGo = boxGo;
            momBeacon = momBcn;
            coachBeacon = coachBcn;
            petrolimexSignText = signTmp;
            highwayLoopChunks = loopChunks ?? Array.Empty<Transform>();
            passingCoaches = passingSpecs ?? Array.Empty<PassingCoachSpec>();
            stationHudRoot = stHudRoot;
            objectiveTitleText = objTitle;
            objectiveDetailText = objDetail;
            stationHintText = stHint;
            promptBannerRoot = pBannerRoot;
            promptBannerText = pBannerTxt;
            toastBannerRoot = tBannerRoot;
            toastBannerText = tBannerTxt;
            dialogueModalRoot = dlgRoot;
            dialoguePortraitImg = dlgPortrait;
            dialogueSpeakerText = dlgSpeaker;
            dialogueBodyText = dlgBody;
            dialogueNextBtn = dlgNextBtn;
            dialogueNextLabel = dlgNextLbl;
            rideHudRoot = rideRoot;
            rideRouteText = rideRoute;
            rideTimerText = rideTimer;
            rideMusicText = rideMusic;
            rideProgressFill = rideFill;
            skipRideBtn = skipBtn;
            muteMusicBtn = muteBtn;
            muteMusicLabel = muteLbl;
            coachMusicClip = musicClip;
        }

        public void WireCoastalCutsceneReferences(
            GameObject stageRoot,
            Vector3 stageCamPos,
            ParallaxStripRig[] parallaxLayers,
            SpriteRenderer[] twilightSkies,
            SpriteRenderer[] oceanWaves,
            Sprite wave0,
            Sprite wave1,
            SpriteRenderer headlightCone,
            SpriteRenderer duskOverlay,
            CoachRigRefs oncomingCoach,
            Transform thoughtRoot,
            SpriteRenderer thoughtBgSr,
            TextMeshPro thoughtTmp,
            CanvasGroup captionGroup,
            TextMeshProUGUI captionTxt,
            Image fadeImg)
        {
            coastalStageRoot = stageRoot;
            coastalCameraPos = stageCamPos;
            coastalParallaxLayers = parallaxLayers ?? Array.Empty<ParallaxStripRig>();
            twilightSkyRenderers = twilightSkies ?? Array.Empty<SpriteRenderer>();
            oceanWaveRenderers = oceanWaves ?? Array.Empty<SpriteRenderer>();
            oceanWaveFrame0 = wave0;
            oceanWaveFrame1 = wave1;
            coastalHeadlightConeSr = headlightCone;
            coastalDuskOverlaySr = duskOverlay;
            coastalOncomingCoach = oncomingCoach;
            coachThoughtBubbleRoot = thoughtRoot;
            coachThoughtBubbleBgSr = thoughtBgSr;
            coachThoughtBubbleText = thoughtTmp;
            storyCaptionGroup = captionGroup;
            storyCaptionText = captionTxt;
            fadeCurtainImg = fadeImg;
        }

        public void WireBoxAndBoardingReferences(
            WorldQuestBeacon boxBcn,
            GameObject boardingRoot,
            SpriteRenderer padSr,
            TextMeshPro padLbl,
            Sprite boxDown,
            Sprite boxUp,
            Sprite boxSide)
        {
            boxBeacon = boxBcn;
            boardingZoneVisual = boardingRoot;
            boardingPadSr = padSr;
            boardingZoneLabel = padLbl;
            boxCarryDownSprite = boxDown;
            boxCarryUpSprite = boxUp;
            boxCarrySideSprite = boxSide;
        }

        void Awake()
        {
            InputContextManager.ResetToExploration();
            EnsureAudioListener();
            SetupMusicSource();

            if (dialogueNextBtn != null)
                dialogueNextBtn.onClick.AddListener(AdvanceDialogue);
            if (skipRideBtn != null)
                skipRideBtn.onClick.AddListener(BeginExitToDorm);
            if (muteMusicBtn != null)
                muteMusicBtn.onClick.AddListener(ToggleMuteMusic);
        }

        void Start()
        {
            var slot = EnsureSlotForCurrentPlay();
            hometownLabel = GameIds.HometownDisplayName(slot.profile.hometown);
            if (!slot.storyFlags.Contains(GameIds.FLAG_HOMETOWN_DEPARTED) &&
                slot.currentAreaId != GameIds.SCENE_HOMETOWN_STATION)
            {
                slot.currentAreaId = GameIds.SCENE_HOMETOWN_STATION;
                GameSession.Instance.SaveCurrentSlot();
            }

            if (player != null)
                player.RefreshVisual();

            if (petrolimexSignText != null)
                petrolimexSignText.text = $"CÂY XĂNG PETROLIMEX\n{hometownLabel.ToUpperInvariant()}";

            BuildMomDialogueLines();
            BuildCoastalStoryBeats();

            if (coastalStageRoot != null) coastalStageRoot.SetActive(false);
            if (dialogueModalRoot != null) dialogueModalRoot.SetActive(false);
            if (rideHudRoot != null) rideHudRoot.SetActive(false);
            if (stationHudRoot != null) stationHudRoot.SetActive(true);
            if (toastBannerRoot != null) toastBannerRoot.SetActive(false);
            SetFadeAlpha(0f);

            RefreshStationObjectivesAndBeacons();
            interactionDetector?.RefreshRegistry();
            ApplyParkedCoachVisuals(0f);

            ShowToast($"Quê nhà {hometownLabel} — Hãy lại nói chuyện tạm biệt Mẹ trước khi lên xe khách nhé!");
        }

        void Update()
        {
            float dt = Time.deltaTime;
            // The coach plays its own music; keep the background track quiet meanwhile.
            if (musicSource != null && musicSource.isPlaying)
            {
                Audio.AudioDirector.HoldForExternalMusic();
                if (!isFadingToDorm) musicSource.volume = 0.72f * Audio.AudioDirector.MusicVolume;
            }
            humPhase += dt * 10f;
            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                if (toastTimer <= 0f && toastBannerRoot != null)
                    toastBannerRoot.SetActive(false);
            }

            if (isFadingToDorm)
            {
                fadeTimer += dt;
                float a = Mathf.Clamp01(fadeTimer / TransitionFadeDuration);
                SetFadeAlpha(a);
                if (musicSource != null && musicSource.isPlaying)
                    musicSource.volume = Mathf.Lerp(0.72f, 0f, a) * Audio.AudioDirector.MusicVolume;
                if (a >= 1f)
                    ArriveAtMienDong();
                return;
            }

            if (isFadingToCoastal)
            {
                fadeTimer += dt;
                float a = Mathf.Clamp01(fadeTimer / TransitionFadeDuration);
                SetFadeAlpha(a);
                if (a >= 1f)
                    EnterCoastalCutsceneStage();
                return;
            }

            if (isRidingCoach)
            {
                if (isFadingInCoastal)
                {
                    fadeTimer += dt;
                    float a = 1f - Mathf.Clamp01(fadeTimer / 0.65f);
                    SetFadeAlpha(a);
                    if (a <= 0.001f)
                    {
                        SetFadeAlpha(0f);
                        isFadingInCoastal = false;
                    }
                }

                TickCoachRide(dt);
                if (rideElapsedSec > 0.65f &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)))
                {
                    BeginExitToDorm();
                }
                return;
            }

            TickPassingCoaches(dt);

            if (isDialogueOpen)
            {
                ApplyParkedCoachVisuals(dt);
                // Phím vừa mở hộp thoại không được tính là bấm qua câu đầu.
                if (Time.frameCount == dialogueOpenedFrame) return;
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    AdvanceDialogue();
                return;
            }

            ApplyParkedCoachVisuals(dt);
            RefreshPromptBanner();
        }

        void LateUpdate()
        {
            if (mainCamera == null) return;

            if (isRidingCoach)
            {
                if (HasCoastalCutsceneStage)
                {
                    // Steady scenic coastal framing with ultra-subtle organic road suspension feel
                    float camBob = Mathf.Sin(humPhase * 0.7f) * 0.015f;
                    mainCamera.transform.position = new Vector3(coastalCameraPos.x, coastalCameraPos.y + camBob, -10f);
                }
                else if (departureCoachRig != null && departureCoachRig.root != null)
                {
                    Vector3 target = new Vector3(departureCoachRig.root.position.x + 1.5f, 0.2f, -10f);
                    mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, target, Time.deltaTime * 8f);
                    WrapHighwayChunksAround(mainCamera.transform.position.x);
                }
                return;
            }

            if (player != null && !isFadingToCoastal)
            {
                float cx = Mathf.Clamp(player.transform.position.x, -16f, 16f);
                float cy = Mathf.Clamp(player.transform.position.y, -2.5f, 2.5f);
                Vector3 camTarget = new Vector3(cx, cy, -10f);
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, camTarget, Time.deltaTime * 10f);
            }
        }

        public void OpenMomDialogue()
        {
            if (!IsInStationPhase || isDialogueOpen) return;
            OpenDialogue($"Mẹ ({hometownLabel})", momLines, false);
        }

        // Nhân vật chào Mẹ khi đã nghe dặn xong và đã ôm thùng xốp, việc nào xong sau thì nói lúc đó.
        void SayFarewell()
        {
            if (saidFarewell || !hasTalkedToMom || !hasPickedUpBox) return;
            saidFarewell = true;
            string name = GameSession.Instance.CurrentSlot?.profile.playerName;
            OpenDialogue(string.IsNullOrWhiteSpace(name) ? "Mình" : name, new[] { "\"Con đi nha mẹ!!\"" }, true);
        }

        void OpenDialogue(string speaker, string[] lines, bool fromPlayer)
        {
            isDialogueOpen = true;
            playerSpeaking = fromPlayer;
            dialogueLines = lines;
            dialogueIndex = 0;
            dialogueOpenedFrame = Time.frameCount;
            InputContextManager.SetContext(InputContext.Dialogue);

            if (dialogueSpeakerText != null)
                dialogueSpeakerText.text = speaker;
            ShowPortrait(fromPlayer);
            if (dialogueModalRoot != null)
                dialogueModalRoot.SetActive(true);

            UpdateDialoguePageUi();
        }

        void ShowPortrait(bool fromPlayer)
        {
            if (dialoguePortraitImg == null) return;
            dialoguePortraitImg.enabled = !fromPlayer;
            if (fromPlayer && playerPortrait == null && player != null)
            {
                playerPortrait = UiLayeredCharacterAvatar.Create(dialoguePortraitImg.transform.parent, "PlayerPortrait", new Vector2(118f, 130f));
                var rect = (RectTransform)playerPortrait.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2(0f, 10f);
                playerPortrait.ApplyPlayerOrDefaultProfile(player.Catalog);
                playerPortrait.SetFacing(0, false);
            }
            if (playerPortrait != null) playerPortrait.gameObject.SetActive(fromPlayer);
        }

        public void AdvanceDialogue()
        {
            if (!isDialogueOpen) return;

            dialogueIndex++;
            if (dialogueIndex >= dialogueLines.Length)
            {
                isDialogueOpen = false;
                if (dialogueModalRoot != null) dialogueModalRoot.SetActive(false);
                InputContextManager.ResetToExploration();

                if (playerSpeaking)
                    ShowToast("Giờ bước vào Cửa lên xe (ô xanh phát sáng) bấm [E] / Click để đi TP.HCM!");
                else if (!hasTalkedToMom)
                {
                    hasTalkedToMom = true;
                    RefreshStationObjectivesAndBeacons();
                    if (!hasPickedUpBox)
                        ShowToast("Mẹ đã dặn dò xong! Hãy bấm [E] / Click khiêng thùng xốp đặc sản lên rồi ra Cửa lên xe nhé.");
                    else
                        SayFarewell();
                }
                return;
            }

            UpdateDialoguePageUi();
        }

        public void PickupStyrofoamBox()
        {
            if (!IsInStationPhase || isDialogueOpen || hasPickedUpBox) return;

            hasPickedUpBox = true;
            if (styrofoamBoxGo != null)
                styrofoamBoxGo.SetActive(false);

            if (player != null && player.Visual != null)
            {
                player.Visual.SetCarryingStyrofoamBox(true, boxCarryDownSprite, boxCarryUpSprite, boxCarrySideSprite);
            }

            RefreshStationObjectivesAndBeacons();
            interactionDetector?.ForceRefresh();

            if (!hasTalkedToMom)
                ShowToast("Đã khiêng thùng xốp đặc sản! Nhớ nói chuyện tạm biệt Mẹ trước khi lên xe nhé.");
            else
                SayFarewell();
        }

        public void TryBoardCoach()
        {
            if (!IsInStationPhase || isDialogueOpen) return;

            if (!hasTalkedToMom)
            {
                ShowToast("Mẹ vẫn đang đứng đợi cạnh thùng xốp kìa — lại chào Mẹ một tiếng trước khi lên xe!");
                return;
            }

            if (!hasPickedUpBox)
            {
                ShowToast("Khoan đã! Nhớ bấm [E] / Click khiêng thùng xốp đặc sản Mẹ gói mang lên xe nhé!");
                return;
            }

            StartCoachRide();
        }

        /// <summary>
        /// Story onboarding black curtain. Kept public so StoryDirector can darken the
        /// station before the departure title card and fade it back out in 0.4 seconds.
        /// </summary>
        public void SetCurtainAlpha(float alpha) => SetFadeAlpha(alpha);

        public void StartCoachRide()
        {
            if (isRidingCoach || isFadingToCoastal || transitioningOut) return;

            InputContextManager.SetContext(InputContext.Dialogue);
            if (promptBannerRoot != null) promptBannerRoot.SetActive(false);
            if (stationHudRoot != null) stationHudRoot.SetActive(false);
            if (toastBannerRoot != null) toastBannerRoot.SetActive(false);
            if (momBeacon != null) momBeacon.gameObject.SetActive(false);
            if (boxBeacon != null) boxBeacon.gameObject.SetActive(false);
            if (coachBeacon != null) coachBeacon.gameObject.SetActive(false);
            if (boardingZoneVisual != null) boardingZoneVisual.SetActive(false);
            if (player != null && player.Visual != null)
                player.Visual.SetCarryingStyrofoamBox(false);

            PlayCoachMusic();

            if (HasCoastalCutsceneStage && fadeCurtainImg != null)
            {
                isFadingToCoastal = true;
                fadeTimer = 0f;
            }
            else
            {
                EnterCoastalCutsceneStage();
            }
        }

        void EnterCoastalCutsceneStage()
        {
            isFadingToCoastal = false;
            isRidingCoach = true;
            isFadingInCoastal = fadeCurtainImg != null;
            fadeTimer = 0f;
            rideElapsedSec = 0f;
            rideRemainingSec = RideDurationSeconds;
            waveAnimTimer = 0f;
            waveFrameToggle = false;
            oncomingCooldown = 6.5f;
            oncomingActive = false;

            if (player != null) player.gameObject.SetActive(false);
            if (styrofoamBoxGo != null) styrofoamBoxGo.SetActive(false);

            // Hide station passing coaches so nothing ever overlaps on the coastal highway
            if (passingCoaches != null)
            {
                for (int i = 0; i < passingCoaches.Length; i++)
                {
                    if (passingCoaches[i]?.rig?.root != null)
                        passingCoaches[i].rig.root.gameObject.SetActive(false);
                }
            }

            if (coastalStageRoot != null)
                coastalStageRoot.SetActive(true);

            if (coastalOncomingCoach?.root != null)
                coastalOncomingCoach.root.gameObject.SetActive(false);

            if (departureCoachRig != null && departureCoachRig.root != null)
            {
                if (departureCoachRig.openDoorOverlay != null) departureCoachRig.openDoorOverlay.SetActive(false);
                if (departureCoachRig.boardingGlow != null) departureCoachRig.boardingGlow.SetActive(false);
                if (departureCoachRig.brakeLightGlow != null) departureCoachRig.brakeLightGlow.SetActive(false);
                if (departureCoachRig.turnSignalGlow != null) departureCoachRig.turnSignalGlow.SetActive(false);
                if (departureCoachRig.headlightGlow != null) departureCoachRig.headlightGlow.SetActive(true);
                var coachLabel = departureCoachRig.root.Find("WorldStatusLabel");
                if (coachLabel != null) coachLabel.gameObject.SetActive(false);

                if (HasCoastalCutsceneStage)
                {
                    // Place our Red Sleeper Coach proudly on the lower eastbound coastal QL1A lane!
                    departureCoachRig.root.position = new Vector3(coastalCameraPos.x - 1.6f, -4.62f, 0f);
                    departureCoachRig.root.localScale = new Vector3(1.48f, 1.48f, 1f);
                    UpdateRigSortingOrder(departureCoachRig, 500);
                }
            }

            if (mainCamera != null && HasCoastalCutsceneStage)
            {
                mainCamera.transform.position = coastalCameraPos;
                mainCamera.backgroundColor = new Color(0.08f, 0.11f, 0.22f, 1f);
            }

            if (rideHudRoot != null) rideHudRoot.SetActive(true);
            if (rideRouteText != null)
                rideRouteText.text = $"QL1A VEN BIỂN · {hometownLabel.ToUpperInvariant()} → TP.HCM";

            UpdateCoastalAtmosphere(0f);
            UpdateStoryCaption(0f);
            UpdateRideTimerUi();
        }

        public void BeginExitToDorm()
        {
            if (transitioningOut || isFadingToDorm) return;
            if (fadeCurtainImg != null)
            {
                isFadingToDorm = true;
                fadeTimer = 0f;
            }
            else
            {
                ArriveAtMienDong();
            }
        }

        public void ArriveAtMienDong()
        {
            if (transitioningOut) return;
            transitioningOut = true;

            if (musicSource != null && musicSource.isPlaying)
                musicSource.Stop();

            var slot = GameSession.Instance.CurrentSlot;
            bool hasBusTerminal = Application.CanStreamedLevelBeLoaded(GameIds.SCENE_BUS_TERMINAL);
            if (slot != null)
            {
                if (!slot.storyFlags.Contains(GameIds.FLAG_HOMETOWN_DEPARTED))
                    slot.storyFlags.Add(GameIds.FLAG_HOMETOWN_DEPARTED);
                slot.currentAreaId = hasBusTerminal ? GameIds.SCENE_BUS_TERMINAL : GameIds.SCENE_DORM_STREET;
                slot.safeSpawnId = "entrance";
                GameSession.Instance.SaveCurrentSlot();
            }

            InputContextManager.ResetToExploration();
            if (hasBusTerminal)
            {
                BusTerminalSessionBridge.RequestArrival();
                SceneManager.LoadScene(GameIds.SCENE_BUS_TERMINAL);
            }
            else if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_DORM_STREET))
            {
                SceneManager.LoadScene(GameIds.SCENE_DORM_STREET);
            }
            else
            {
                ShowToast("Chưa thêm Scene_BusTerminal / Scene_DormStreet vào Build Settings!");
            }
        }

        void ApplyParkedCoachVisuals(float dt)
        {
            if (departureCoachRig == null) return;
            if (departureCoachRig.chassisRoot != null)
                departureCoachRig.chassisRoot.localPosition = new Vector3(0f, Mathf.Sin(humPhase) * 0.007f, 0f);
            if (departureCoachRig.openDoorOverlay != null)
                departureCoachRig.openDoorOverlay.SetActive(true);
            if (departureCoachRig.boardingGlow != null)
                departureCoachRig.boardingGlow.SetActive(Mathf.Sin(Time.time * 3.0f) > 0.1f);
            if (departureCoachRig.brakeLightGlow != null)
                departureCoachRig.brakeLightGlow.SetActive(true);
            if (departureCoachRig.turnSignalGlow != null)
                departureCoachRig.turnSignalGlow.SetActive(false);
            if (departureCoachRig.headlightGlow != null)
                departureCoachRig.headlightGlow.SetActive(true);

            if (boardingPadSr != null)
            {
                bool ready = hasTalkedToMom && hasPickedUpBox;
                float pulse = 0.55f + 0.35f * Mathf.Sin(Time.time * (ready ? 4.5f : 2.0f));
                boardingPadSr.color = ready
                    ? new Color(0.28f, 0.92f, 0.44f, pulse)
                    : new Color(0.95f, 0.80f, 0.32f, 0.32f);
            }
        }

        void TickCoachRide(float dt)
        {
            rideElapsedSec += dt;
            float progress = Mathf.Clamp01(rideElapsedSec / RideDurationSeconds);

            if (HasCoastalCutsceneStage)
            {
                // 1. Scroll all 6 seamless 32-bit coastal parallax layers leftward smoothly
                float leftLimit = coastalCameraPos.x - 25.6f;
                for (int i = 0; i < coastalParallaxLayers.Length; i++)
                {
                    var layer = coastalParallaxLayers[i];
                    if (layer == null || layer.tileA == null || layer.tileB == null) continue;
                    float dx = layer.scrollSpeed * dt;
                    layer.tileA.position -= new Vector3(dx, 0f, 0f);
                    layer.tileB.position -= new Vector3(dx, 0f, 0f);

                    float limit = coastalCameraPos.x - layer.tileWidth;
                    if (layer.tileA.position.x <= limit)
                        layer.tileA.position = new Vector3(layer.tileB.position.x + layer.tileWidth, layer.tileA.position.y, layer.tileA.position.z);
                    if (layer.tileB.position.x <= limit)
                        layer.tileB.position = new Vector3(layer.tileA.position.x + layer.tileWidth, layer.tileB.position.y, layer.tileB.position.z);
                }

                // 2. Animate 2-frame shimmering ocean waves & surf foam
                if (oceanWaveFrame0 != null && oceanWaveFrame1 != null && oceanWaveRenderers != null)
                {
                    waveAnimTimer += dt;
                    if (waveAnimTimer >= 0.42f)
                    {
                        waveAnimTimer -= 0.42f;
                        waveFrameToggle = !waveFrameToggle;
                        Sprite activeWave = waveFrameToggle ? oceanWaveFrame1 : oceanWaveFrame0;
                        for (int i = 0; i < oceanWaveRenderers.Length; i++)
                        {
                            if (oceanWaveRenderers[i] != null)
                                oceanWaveRenderers[i].sprite = activeWave;
                        }
                    }
                }

                // 3. Spin red coach wheels + organic coastal road bounce + subtle forward cruise drift
                if (departureCoachRig != null && departureCoachRig.root != null)
                {
                    float wheelAngleDelta = -(CoastalCoachRoadSpeed / 0.44f) * Mathf.Rad2Deg * dt;
                    if (departureCoachRig.rearWheel != null) departureCoachRig.rearWheel.Rotate(0f, 0f, wheelAngleDelta);
                    if (departureCoachRig.frontWheel != null) departureCoachRig.frontWheel.Rotate(0f, 0f, wheelAngleDelta);

                    if (departureCoachRig.chassisRoot != null)
                    {
                        float bounceY = Mathf.Sin(humPhase * 1.9f) * 0.016f + Mathf.Cos(humPhase * 0.8f) * 0.008f;
                        departureCoachRig.chassisRoot.localPosition = new Vector3(0f, bounceY, 0f);
                    }

                    // Gentle scenic easing from slightly left to center-left over the 28s journey
                    float coachX = coastalCameraPos.x - 2.1f + Mathf.Sin(progress * Mathf.PI) * 0.9f;
                    departureCoachRig.root.position = new Vector3(coachX, -4.62f, 0f);
                    if (coastalHeadlightConeSr != null)
                        coastalHeadlightConeSr.transform.position = new Vector3(coachX + 6.0f, -4.90f, 0f);
                    if (coachThoughtBubbleRoot != null)
                    {
                        float floatBob = Mathf.Sin(rideElapsedSec * 2.4f) * 0.06f;
                        coachThoughtBubbleRoot.position = new Vector3(coachX + 0.65f, -0.95f + floatBob, 0f);
                    }
                }

                // 4. Occasional oncoming coach cleanly on the far upper westbound lane (never overlaps ours!)
                TickCoastalOncomingCoach(dt);

                // 5. Sunset -> Indigo Twilight atmosphere progression & headlight beam intensification
                UpdateCoastalAtmosphere(progress);

                // 6. Cinematic 4-beat opening narration captions
                UpdateStoryCaption(rideElapsedSec);
            }
            else if (departureCoachRig != null && departureCoachRig.root != null)
            {
                Vector3 pos = departureCoachRig.root.position;
                pos.x += 7.4f * dt;
                departureCoachRig.root.position = new Vector3(pos.x, Mathf.MoveTowards(pos.y, -6.75f, dt * 2.4f), 0f);
                float wheelAngleDelta = -(7.4f / 0.44f) * Mathf.Rad2Deg * dt;
                if (departureCoachRig.rearWheel != null) departureCoachRig.rearWheel.Rotate(0f, 0f, wheelAngleDelta);
                if (departureCoachRig.frontWheel != null) departureCoachRig.frontWheel.Rotate(0f, 0f, wheelAngleDelta);
            }

            rideRemainingSec = Mathf.Max(0f, rideRemainingSec - dt);
            UpdateRideTimerUi();

            if (rideRemainingSec <= 0f)
                BeginExitToDorm();
        }

        void TickCoastalOncomingCoach(float dt)
        {
            if (coastalOncomingCoach == null || coastalOncomingCoach.root == null) return;

            if (!oncomingActive)
            {
                oncomingCooldown -= dt;
                if (oncomingCooldown <= 0f)
                {
                    oncomingActive = true;
                    coastalOncomingCoach.root.position = new Vector3(coastalCameraPos.x + 17.5f, -2.55f, 0f);
                    coastalOncomingCoach.root.gameObject.SetActive(true);
                    UpdateRigSortingOrder(coastalOncomingCoach, 200);
                }
                return;
            }

            float speed = 19.5f;
            Vector3 p = coastalOncomingCoach.root.position;
            p.x -= speed * dt;
            coastalOncomingCoach.root.position = p;

            float wheelDelta = (speed / 0.40f) * Mathf.Rad2Deg * dt;
            if (coastalOncomingCoach.rearWheel != null) coastalOncomingCoach.rearWheel.Rotate(0f, 0f, wheelDelta);
            if (coastalOncomingCoach.frontWheel != null) coastalOncomingCoach.frontWheel.Rotate(0f, 0f, wheelDelta);
            if (coastalOncomingCoach.chassisRoot != null)
                coastalOncomingCoach.chassisRoot.localPosition = new Vector3(0f, Mathf.Sin(humPhase * 2.1f) * 0.012f, 0f);

            if (p.x < coastalCameraPos.x - 18.5f)
            {
                oncomingActive = false;
                coastalOncomingCoach.root.gameObject.SetActive(false);
                oncomingCooldown = UnityEngine.Random.Range(8.5f, 11.5f);
            }
        }

        void UpdateCoastalAtmosphere(float progress)
        {
            // Cross-fade Sunset -> Indigo Starry Twilight smoothly across the 28s ride
            float twilightAlpha = Mathf.SmoothStep(0f, 0.94f, Mathf.Clamp01((progress - 0.14f) / 0.78f));
            if (twilightSkyRenderers != null)
            {
                for (int i = 0; i < twilightSkyRenderers.Length; i++)
                {
                    if (twilightSkyRenderers[i] != null)
                        twilightSkyRenderers[i].color = new Color(1f, 1f, 1f, twilightAlpha);
                }
            }

            if (coastalHeadlightConeSr != null)
            {
                float beamAlpha = Mathf.Lerp(0.24f, 0.92f, Mathf.Clamp01((progress - 0.15f) / 0.75f));
                coastalHeadlightConeSr.color = new Color(1f, 0.96f, 0.80f, beamAlpha);
            }

            if (coastalDuskOverlaySr != null)
            {
                float tintAlpha = Mathf.Lerp(0f, 0.24f, Mathf.Clamp01((progress - 0.28f) / 0.72f));
                coastalDuskOverlaySr.color = new Color(0.08f, 0.11f, 0.26f, tintAlpha);
            }
        }

        void UpdateStoryCaption(float elapsed)
        {
            if (rideStoryBeats == null || rideStoryBeats.Length == 0)
                return;

            float beatLen = RideDurationSeconds / rideStoryBeats.Length; // 7s per thought
            int idx = Mathf.Clamp(Mathf.FloorToInt(elapsed / beatLen), 0, rideStoryBeats.Length - 1);
            float localT = elapsed - idx * beatLen;

            // Smooth 0.75s fade-in, steady hold, smooth 0.75s fade-out
            float alpha = 1f;
            if (localT < 0.75f)
                alpha = Mathf.Clamp01(localT / 0.75f);
            else if (localT > beatLen - 0.75f)
                alpha = Mathf.Clamp01((beatLen - localT) / 0.75f);

            string activeLine = rideStoryBeats[idx];

            if (coachThoughtBubbleBgSr != null && coachThoughtBubbleText != null)
            {
                bool show = alpha > 0.01f;
                if (coachThoughtBubbleRoot != null && coachThoughtBubbleRoot.gameObject.activeSelf != show)
                    coachThoughtBubbleRoot.gameObject.SetActive(show);

                coachThoughtBubbleBgSr.color = new Color(1f, 1f, 1f, alpha * 0.96f);
                coachThoughtBubbleText.text = activeLine;
                coachThoughtBubbleText.color = new Color(0.20f, 0.12f, 0.07f, alpha);
                if (storyCaptionGroup != null) storyCaptionGroup.alpha = 0f;
            }
            else if (storyCaptionGroup != null && storyCaptionText != null)
            {
                storyCaptionText.text = activeLine;
                storyCaptionGroup.alpha = alpha;
            }
        }

        void SetFadeAlpha(float a)
        {
            if (fadeCurtainImg == null) return;
            var c = fadeCurtainImg.color;
            fadeCurtainImg.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
            fadeCurtainImg.gameObject.SetActive(a > 0.002f);
        }

        void TickPassingCoaches(float dt)
        {
            if (passingCoaches == null || passingCoaches.Length == 0) return;

            float camX = mainCamera != null ? mainCamera.transform.position.x : 0f;
            for (int i = 0; i < passingCoaches.Length; i++)
            {
                var c = passingCoaches[i];
                if (c == null || c.rig == null || c.rig.root == null || !c.rig.root.gameObject.activeSelf) continue;

                float dir = c.goingEast ? 1f : -1f;
                Vector3 pos = c.rig.root.position;
                pos.x += dir * c.speed * dt;

                float minX = camX + c.wrapMinX;
                float maxX = camX + c.wrapMaxX;
                if (c.goingEast && pos.x > maxX) pos.x = minX;
                else if (!c.goingEast && pos.x < minX) pos.x = maxX;

                c.rig.root.position = pos;
                UpdateRigSortingOrder(c.rig, Mathf.RoundToInt(-pos.y * 100f));

                float wheelAngleDelta = -(dir * c.speed / 0.42f) * Mathf.Rad2Deg * dt;
                if (c.rig.rearWheel != null) c.rig.rearWheel.Rotate(0f, 0f, wheelAngleDelta);
                if (c.rig.frontWheel != null) c.rig.frontWheel.Rotate(0f, 0f, wheelAngleDelta);

                if (c.rig.chassisRoot != null)
                {
                    float bounceY = Mathf.Sin(humPhase * 1.6f + i * 2.1f) * 0.011f;
                    c.rig.chassisRoot.localPosition = new Vector3(0f, bounceY, 0f);
                }
            }
        }

        static void UpdateRigSortingOrder(CoachRigRefs rig, int baseOrder)
        {
            if (rig.bodyRenderer != null) rig.bodyRenderer.sortingOrder = baseOrder;
            if (rig.headlightGlow != null && rig.headlightGlow.TryGetComponent(out SpriteRenderer headSr)) headSr.sortingOrder = baseOrder + 1;
            if (rig.rearWheelRenderer != null) rig.rearWheelRenderer.sortingOrder = baseOrder + 2;
            if (rig.frontWheelRenderer != null) rig.frontWheelRenderer.sortingOrder = baseOrder + 2;
            if (rig.doorRenderer != null) rig.doorRenderer.sortingOrder = baseOrder + 3;
            if (rig.boardingGlow != null && rig.boardingGlow.TryGetComponent(out SpriteRenderer boardSr)) boardSr.sortingOrder = baseOrder + 4;
            if (rig.turnSignalGlow != null && rig.turnSignalGlow.TryGetComponent(out SpriteRenderer sigSr)) sigSr.sortingOrder = baseOrder + 5;
            if (rig.brakeLightGlow != null && rig.brakeLightGlow.TryGetComponent(out SpriteRenderer brkSr)) brkSr.sortingOrder = baseOrder + 5;
        }

        void WrapHighwayChunksAround(float centerX)
        {
            if (highwayLoopChunks == null || highwayLoopChunks.Length == 0) return;
            float span = HighwayTilePeriod * highwayLoopChunks.Length;
            float halfSpan = span * 0.5f;

            for (int i = 0; i < highwayLoopChunks.Length; i++)
            {
                var chunk = highwayLoopChunks[i];
                if (chunk == null) continue;
                float dx = chunk.position.x - centerX;
                if (dx < -halfSpan)
                    chunk.position += new Vector3(span, 0f, 0f);
                else if (dx > halfSpan)
                    chunk.position -= new Vector3(span, 0f, 0f);
            }
        }

        void UpdateRideTimerUi()
        {
            int sec = Mathf.CeilToInt(rideRemainingSec);
            int mm = sec / 60;
            int ss = sec % 60;
            if (rideTimerText != null)
                rideTimerText.text = $"Đang vào TP.HCM · Còn {mm:00}:{ss:00}";

            if (rideProgressFill != null)
                rideProgressFill.fillAmount = Mathf.Clamp01(1f - rideRemainingSec / RideDurationSeconds);
        }

        void RefreshPromptBanner()
        {
            if (promptBannerRoot == null || promptBannerText == null || interactionDetector == null) return;
            var cur = interactionDetector.CurrentTarget;
            if (cur == null)
            {
                if (promptBannerRoot.activeSelf) promptBannerRoot.SetActive(false);
                return;
            }

            if (!promptBannerRoot.activeSelf) promptBannerRoot.SetActive(true);
            promptBannerText.text = InteractionDetector.DisplayLabel(cur.PromptLabel);
        }

        void RefreshStationObjectivesAndBeacons()
        {
            if (objectiveTitleText != null)
                objectiveTitleText.text = $"Mở đầu · Cây xăng {hometownLabel}";

            if (boardingZoneVisual != null)
                boardingZoneVisual.SetActive(true);

            if (!hasTalkedToMom)
            {
                if (objectiveDetailText != null)
                    objectiveDetailText.text = "• Nói chuyện tạm biệt Mẹ trước khi lên xe khách.\n• Khiêng thùng xốp đặc sản quê nhà mang lên xe.";
                if (momBeacon != null) momBeacon.gameObject.SetActive(true);
                if (boxBeacon != null) boxBeacon.gameObject.SetActive(!hasPickedUpBox);
                if (coachBeacon != null) coachBeacon.gameObject.SetActive(false);
                if (boardingZoneLabel != null) boardingZoneLabel.text = "Cửa lên xe\n(Chào Mẹ trước)";
            }
            else if (!hasPickedUpBox)
            {
                if (objectiveDetailText != null)
                    objectiveDetailText.text = "• Khiêng thùng xốp đặc sản Mẹ gói (E / Click).\n• Sau đó bước tới Cửa lên xe khách vào TP.HCM.";
                if (momBeacon != null) momBeacon.gameObject.SetActive(false);
                if (boxBeacon != null) boxBeacon.gameObject.SetActive(true);
                if (coachBeacon != null) coachBeacon.gameObject.SetActive(false);
                if (boardingZoneLabel != null) boardingZoneLabel.text = "Cửa lên xe\n(Nhớ lấy thùng xốp!)";
            }
            else
            {
                if (objectiveDetailText != null)
                    objectiveDetailText.text = "• Bước vào ô xanh Cửa lên xe khách bấm [E] / Click để khởi hành vào TP.HCM!";
                if (momBeacon != null) momBeacon.gameObject.SetActive(false);
                if (boxBeacon != null) boxBeacon.gameObject.SetActive(false);
                if (coachBeacon != null) coachBeacon.gameObject.SetActive(true);
                if (boardingZoneLabel != null) boardingZoneLabel.text = "▼ CỬA LÊN XE ▼\nBấm [E] / Click";
            }
        }

        void BuildMomDialogueLines()
        {
            momLines = new[]
            {
                "\"Gần tới giờ xe chạy rồi đó con! Coi chuẩn bị rồi lên xe.\"",
                "\"Mẹ có gói ít đồ nhà trong thùng xốp, tới nơi nhớ lấy cất tủ lạnh, rồi coi ăn uống cho đầy đủ.\"",
                "\"Coi rồi lên xe đi, tới nơi nhớ điện cho mẹ. Vô đó ráng học, ăn uống, ngủ nghỉ rồi Tết về.\""
            };
        }

        void BuildCoastalStoryBeats()
        {
            rideStoryBeats = new[]
            {
                "Rời bến xe, chiếc xe khách lao vào con đường ven biển quen thuộc của miền Trung...",
                "Cả chuyến xe đã ngủ say, chỉ còn tiếng máy nổ đều đều...",
                "Trong balo là giấy báo trúng tuyển KHTN, còn dưới gầm xe là thùng xốp mẹ thức từ 4 giờ sáng gói ghém...",
                "Trời dần sập tối. Chuyến xe xuyên đêm đưa mình thẳng về TP.HCM... Học kỳ đầu tiên sắp bắt đầu rồi."
            };
        }

        void UpdateDialoguePageUi()
        {
            if (dialogueBodyText != null && dialogueIndex < dialogueLines.Length)
                dialogueBodyText.text = dialogueLines[dialogueIndex];
            if (dialogueNextLabel != null)
                dialogueNextLabel.text = dialogueIndex >= dialogueLines.Length - 1
                    ? playerSpeaking ? "Xong (E / Space)" : "Ôm tạm biệt Mẹ (Xong)"
                    : "Tiếp tục (E / Space)";
        }

        void SetupMusicSource()
        {
            if (coachMusicClip == null)
                coachMusicClip = Resources.Load<AudioClip>("Audio/Hometown/coach_bolero");

            musicSource = gameObject.GetComponent<AudioSource>();
            if (musicSource == null)
                musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = coachMusicClip;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = 0.72f * Audio.AudioDirector.MusicVolume;
        }

        void PlayCoachMusic()
        {
            if (coachMusicClip == null)
                coachMusicClip = Resources.Load<AudioClip>("Audio/Hometown/coach_bolero");
            if (musicSource == null || coachMusicClip == null) return;
            musicSource.clip = coachMusicClip;
            musicSource.volume = 0.72f * Audio.AudioDirector.MusicVolume;
            musicSource.mute = isMuted;
            musicSource.Play();
        }

        void ToggleMuteMusic()
        {
            isMuted = !isMuted;
            if (musicSource != null)
                musicSource.mute = isMuted;
            if (muteMusicLabel != null)
                muteMusicLabel.text = isMuted ? "Bật nhạc xe khách" : "Tắt tiếng nhạc";
            if (rideMusicText != null)
                rideMusicText.text = isMuted
                    ? "♪ Nhạc xe khách Rumba Bolero (Đang tắt tiếng)"
                    : "♪ Đang phát: Nhạc Xe Khách Rumba Bolero";
        }

        static void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null) return;
            var cam = Camera.main ?? FindAnyObjectByType<Camera>();
            if (cam != null)
                cam.gameObject.AddComponent<AudioListener>();
        }

        static SaveSlotData EnsureSlotForCurrentPlay()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null) return slot;

            var demo = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Nguyễn Văn An",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            demo.currentAreaId = GameIds.SCENE_HOMETOWN_STATION;
            GameSession.Instance.LoadSlot(demo);
            return demo;
        }

        void ShowToast(string msg)
        {
            if (toastBannerRoot == null || toastBannerText == null) return;
            toastBannerText.text = msg;
            toastBannerRoot.SetActive(true);
            toastTimer = 4.5f;
        }
    }
}
