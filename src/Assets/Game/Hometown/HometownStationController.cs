using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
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
    /// 2. Coach Ride Phase: Looping highway travel cut-scene playing Rumba Bolero coach music
    ///    with a 05:00 HUD timer and immediate Skip button to arrive at Bến xe Miền Đông (Scene_DormStreet).
    /// </summary>
    public sealed class HometownStationController : MonoBehaviour
    {
        public const float RideDurationSeconds = 300f; // 5 minutes listener timer (skippable anytime)
        const float HighwayTilePeriod = 64f;
        const float DepartureCoachSpeed = 7.4f;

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

        [Header("World & Character")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] InteractionDetector interactionDetector;
        [SerializeField] Camera mainCamera;
        [SerializeField] CoachRigRefs departureCoachRig;
        [SerializeField] Transform momTransform;
        [SerializeField] GameObject styrofoamBoxGo;
        [SerializeField] WorldQuestBeacon momBeacon;
        [SerializeField] WorldQuestBeacon coachBeacon;
        [SerializeField] TextMeshPro petrolimexSignText;
        [SerializeField] Transform[] highwayLoopChunks = Array.Empty<Transform>();
        [SerializeField] PassingCoachSpec[] passingCoaches = Array.Empty<PassingCoachSpec>();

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

        [Header("Coach Ride HUD")]
        [SerializeField] GameObject rideHudRoot;
        [SerializeField] TextMeshProUGUI rideRouteText;
        [SerializeField] TextMeshProUGUI rideTimerText;
        [SerializeField] TextMeshProUGUI rideMusicText;
        [SerializeField] Image rideProgressFill;
        [SerializeField] Button skipRideBtn;
        [SerializeField] Button muteMusicBtn;
        [SerializeField] TextMeshProUGUI muteMusicLabel;

        [Header("Audio")]
        [SerializeField] AudioClip coachMusicClip;

        AudioSource musicSource;
        bool hasTalkedToMom;
        bool isDialogueOpen;
        bool isRidingCoach;
        bool isMuted;
        bool transitioningOut;
        int dialogueIndex;
        string[] dialogueLines = Array.Empty<string>();
        float rideRemainingSec = RideDurationSeconds;
        float rideElapsedSec;
        float humPhase;
        float toastTimer;
        string hometownLabel = "Bình Định";

        public bool HasTalkedToMom => hasTalkedToMom;
        public bool IsInStationPhase => !isRidingCoach && !transitioningOut;
        public bool IsRidingCoach => isRidingCoach;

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

        void Awake()
        {
            InputContextManager.ResetToExploration();
            EnsureAudioListener();
            SetupMusicSource();

            if (dialogueNextBtn != null)
                dialogueNextBtn.onClick.AddListener(AdvanceDialogue);
            if (skipRideBtn != null)
                skipRideBtn.onClick.AddListener(ArriveAtMienDong);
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

            BuildMomDialogueLines(slot.profile.hometown, slot.profile.playerName);

            if (dialogueModalRoot != null) dialogueModalRoot.SetActive(false);
            if (rideHudRoot != null) rideHudRoot.SetActive(false);
            if (stationHudRoot != null) stationHudRoot.SetActive(true);
            if (toastBannerRoot != null) toastBannerRoot.SetActive(false);

            RefreshStationObjectivesAndBeacons();
            interactionDetector?.RefreshRegistry();
            ApplyParkedCoachVisuals(0f);

            ShowToast($"Quê nhà {hometownLabel} — Hãy lại nói chuyện tạm biệt Mẹ trước khi lên xe khách nhé!");
        }

        void Update()
        {
            float dt = Time.deltaTime;
            humPhase += dt * 10f;
            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                if (toastTimer <= 0f && toastBannerRoot != null)
                    toastBannerRoot.SetActive(false);
            }

            TickPassingCoaches(dt);

            if (isDialogueOpen)
            {
                if (!isRidingCoach) ApplyParkedCoachVisuals(dt);
                if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    AdvanceDialogue();
                return;
            }

            if (isRidingCoach)
            {
                TickCoachRide(dt);
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape))
                    ArriveAtMienDong();
                return;
            }

            ApplyParkedCoachVisuals(dt);
            RefreshPromptBanner();
        }

        void LateUpdate()
        {
            if (mainCamera == null) return;

            if (isRidingCoach && departureCoachRig != null && departureCoachRig.root != null)
            {
                Vector3 target = new Vector3(departureCoachRig.root.position.x + 1.5f, 0.2f, -10f);
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, target, Time.deltaTime * 8f);
                WrapHighwayChunksAround(mainCamera.transform.position.x);
                return;
            }

            if (player != null)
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

            isDialogueOpen = true;
            dialogueIndex = 0;
            InputContextManager.SetContext(InputContext.Dialogue);

            if (dialogueSpeakerText != null)
                dialogueSpeakerText.text = $"Mẹ ({hometownLabel})";
            if (dialogueModalRoot != null)
                dialogueModalRoot.SetActive(true);

            UpdateDialoguePageUi();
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

                if (!hasTalkedToMom)
                {
                    hasTalkedToMom = true;
                    RefreshStationObjectivesAndBeacons();
                    ShowToast("Mẹ đã dặn dò xong! Giờ hãy ra xe khách đang đỗ để khởi hành vào TP.HCM.");
                }
                return;
            }

            UpdateDialoguePageUi();
        }

        public void TryBoardCoach()
        {
            if (!IsInStationPhase || isDialogueOpen) return;

            if (!hasTalkedToMom)
            {
                ShowToast("Mẹ vẫn đang đứng đợi cạnh thùng xốp kìa — lại chào Mẹ một tiếng trước khi lên xe!");
                return;
            }

            StartCoachRide();
        }

        public void StartCoachRide()
        {
            if (isRidingCoach || transitioningOut) return;

            isRidingCoach = true;
            rideElapsedSec = 0f;
            rideRemainingSec = RideDurationSeconds;
            InputContextManager.SetContext(InputContext.Dialogue);

            if (departureCoachRig != null)
            {
                if (departureCoachRig.openDoorOverlay != null) departureCoachRig.openDoorOverlay.SetActive(false);
                if (departureCoachRig.boardingGlow != null) departureCoachRig.boardingGlow.SetActive(false);
                if (departureCoachRig.brakeLightGlow != null) departureCoachRig.brakeLightGlow.SetActive(false);
                if (departureCoachRig.headlightGlow != null) departureCoachRig.headlightGlow.SetActive(true);
                var coachLabel = departureCoachRig.root != null ? departureCoachRig.root.Find("WorldStatusLabel") : null;
                if (coachLabel != null) coachLabel.gameObject.SetActive(false);
            }

            if (player != null) player.gameObject.SetActive(false);
            if (styrofoamBoxGo != null) styrofoamBoxGo.SetActive(false);
            if (momBeacon != null) momBeacon.gameObject.SetActive(false);
            if (coachBeacon != null) coachBeacon.gameObject.SetActive(false);
            if (stationHudRoot != null) stationHudRoot.SetActive(false);
            if (promptBannerRoot != null) promptBannerRoot.SetActive(false);

            if (rideHudRoot != null) rideHudRoot.SetActive(true);
            if (rideRouteText != null)
                rideRouteText.text = $"TUYẾN {hometownLabel.ToUpperInvariant()} → BẾN XE MIỀN ĐÔNG (TP.HCM)";
            UpdateRideTimerUi();

            PlayCoachMusic();
            ShowToast("Xe khách bắt đầu lăn bánh! Thư giãn nghe nhạc xe khách hoặc bấm Bỏ qua để tới bến luôn.");
        }

        public void ArriveAtMienDong()
        {
            if (transitioningOut) return;
            transitioningOut = true;

            if (musicSource != null && musicSource.isPlaying)
                musicSource.Stop();

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                if (!slot.storyFlags.Contains(GameIds.FLAG_HOMETOWN_DEPARTED))
                    slot.storyFlags.Add(GameIds.FLAG_HOMETOWN_DEPARTED);
                slot.currentAreaId = GameIds.SCENE_DORM_STREET;
                slot.safeSpawnId = "entrance";
                GameSession.Instance.SaveCurrentSlot();
            }

            InputContextManager.ResetToExploration();
            if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_DORM_STREET))
            {
                SceneManager.LoadScene(GameIds.SCENE_DORM_STREET);
            }
            else
            {
                ShowToast("Chưa thêm Scene_DormStreet vào Build Settings!");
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
        }

        void TickCoachRide(float dt)
        {
            rideElapsedSec += dt;
            if (departureCoachRig != null && departureCoachRig.root != null)
            {
                Vector3 pos = departureCoachRig.root.position;
                pos.x += DepartureCoachSpeed * dt;
                float targetLaneY = -6.75f;
                pos.y = Mathf.MoveTowards(pos.y, targetLaneY, dt * 2.4f);
                departureCoachRig.root.position = new Vector3(pos.x, pos.y, 0f);

                // Wheel spin matching VinBusLiveBehavior (world wheel radius ~0.44u)
                float wheelAngleDelta = -(DepartureCoachSpeed / 0.44f) * Mathf.Rad2Deg * dt;
                if (departureCoachRig.rearWheel != null) departureCoachRig.rearWheel.Rotate(0f, 0f, wheelAngleDelta);
                if (departureCoachRig.frontWheel != null) departureCoachRig.frontWheel.Rotate(0f, 0f, wheelAngleDelta);

                if (departureCoachRig.chassisRoot != null)
                {
                    float bounceY = Mathf.Sin(humPhase * 1.8f) * 0.014f;
                    departureCoachRig.chassisRoot.localPosition = new Vector3(0f, bounceY, 0f);
                }

                // Blink turn signal briefly during initial lane merge
                if (departureCoachRig.turnSignalGlow != null)
                    departureCoachRig.turnSignalGlow.SetActive(rideElapsedSec < 2.2f && Mathf.Sin(Time.time * 10f) > 0f);

                UpdateRigSortingOrder(departureCoachRig, Mathf.RoundToInt(-pos.y * 100f));
            }

            rideRemainingSec = Mathf.Max(0f, rideRemainingSec - dt);
            UpdateRideTimerUi();

            if (rideRemainingSec <= 0f)
                ArriveAtMienDong();
        }

        void TickPassingCoaches(float dt)
        {
            if (passingCoaches == null || passingCoaches.Length == 0) return;

            float camX = mainCamera != null ? mainCamera.transform.position.x : 0f;
            float depX = (isRidingCoach && departureCoachRig != null && departureCoachRig.root != null)
                ? departureCoachRig.root.position.x
                : 99999f;

            for (int i = 0; i < passingCoaches.Length; i++)
            {
                var c = passingCoaches[i];
                if (c == null || c.rig == null || c.rig.root == null) continue;

                float dir = c.goingEast ? 1f : -1f;
                float activeSpeed = c.speed;
                if (isRidingCoach && c.goingEast && Mathf.Abs(c.rig.root.position.x - depX) < 10f)
                    activeSpeed = Mathf.Max(activeSpeed, DepartureCoachSpeed + 2.8f);

                Vector3 pos = c.rig.root.position;
                pos.x += dir * activeSpeed * dt;

                float relMin = camX + c.wrapMinX;
                float relMax = camX + c.wrapMaxX;
                if (c.goingEast && pos.x > relMax)
                    pos.x = relMin;
                else if (!c.goingEast && pos.x < relMin)
                    pos.x = relMax;

                c.rig.root.position = pos;
                c.rig.root.localScale = new Vector3(c.goingEast ? c.baseScale : -c.baseScale, c.baseScale, 1f);

                // Rotate wheels forward in travel direction (local -Z turns clockwise when facing right, mirrored automatically when facing left)
                float wheelAngleDelta = -(activeSpeed / 0.44f) * Mathf.Rad2Deg * dt;
                if (c.rig.rearWheel != null) c.rig.rearWheel.Rotate(0f, 0f, wheelAngleDelta);
                if (c.rig.frontWheel != null) c.rig.frontWheel.Rotate(0f, 0f, wheelAngleDelta);

                if (c.rig.chassisRoot != null)
                {
                    float bounceY = Mathf.Sin(humPhase * 1.8f + i * 1.7f) * 0.012f;
                    c.rig.chassisRoot.localPosition = new Vector3(0f, bounceY, 0f);
                }
            }
        }

        static void UpdateRigSortingOrder(CoachRigRefs rig, int baseOrder)
        {
            if (rig.bodyRenderer != null) rig.bodyRenderer.sortingOrder = baseOrder;
            if (rig.rearWheelRenderer != null) rig.rearWheelRenderer.sortingOrder = baseOrder + 2;
            if (rig.frontWheelRenderer != null) rig.frontWheelRenderer.sortingOrder = baseOrder + 2;
            if (rig.doorRenderer != null) rig.doorRenderer.sortingOrder = baseOrder + 3;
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
                rideTimerText.text = $"Dự kiến tới Bến xe Miền Đông sau: {mm:00}:{ss:00}";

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
            promptBannerText.text = cur.PromptLabel;
        }

        void RefreshStationObjectivesAndBeacons()
        {
            if (objectiveTitleText != null)
                objectiveTitleText.text = $"Mở đầu · Cây xăng {hometownLabel}";

            if (!hasTalkedToMom)
            {
                if (objectiveDetailText != null)
                    objectiveDetailText.text = "• Nói chuyện tạm biệt Mẹ trước khi lên xe khách.\n• Mang theo thùng xốp đặc sản quê nhà.";
                if (momBeacon != null) momBeacon.gameObject.SetActive(true);
                if (coachBeacon != null) coachBeacon.gameObject.SetActive(false);
            }
            else
            {
                if (objectiveDetailText != null)
                    objectiveDetailText.text = "• Lên xe khách giường nằm đang đỗ để khởi hành vào TP.HCM.";
                if (momBeacon != null) momBeacon.gameObject.SetActive(false);
                if (coachBeacon != null) coachBeacon.gameObject.SetActive(true);
            }
        }

        void BuildMomDialogueLines(HometownId hometown, string studentName)
        {
            string name = string.IsNullOrWhiteSpace(studentName) ? "con" : studentName;
            if (hometown == HometownId.BinhDinh)
            {
                dialogueLines = new[]
                {
                    $"\"{name} ơi, xe khách sắp lăn bánh rồi. Mẹ dặn lại lần nữa cho yên tâm nè.\"",
                    "\"Thùng xốp này mẹ gói kỹ bánh ít lá gai, chả lụa Quy Nhơn với mấy hộp đồ ăn để dành lên trọ ăn đỡ tốn kém.\"",
                    "\"Vô Sài Gòn ráng giữ sức khỏe, đừng bỏ bữa nghe con! Lên xe đi kẻo bác tài chờ.\""
                };
            }
            else
            {
                dialogueLines = new[]
                {
                    $"\"{name} ơi, tới giờ xe chạy rồi. Để mẹ kiểm lại đồ cho con thêm chắc nha.\"",
                    "\"Thùng xốp này mẹ bỏ sẵn kẹo gương, mạch nha với cá bống sông Trà ăn dần ở phòng trọ.\"",
                    "\"Lên đại học nhớ ăn uống đàng hoàng, có gì cứ gọi điện về cho mẹ! Lên xe đi con.\""
                };
            }
        }

        void UpdateDialoguePageUi()
        {
            if (dialogueBodyText != null && dialogueIndex < dialogueLines.Length)
                dialogueBodyText.text = dialogueLines[dialogueIndex];
            if (dialogueNextLabel != null)
                dialogueNextLabel.text = dialogueIndex >= dialogueLines.Length - 1
                    ? "Ôm tạm biệt Mẹ (Xong)"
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
            musicSource.volume = 0.72f;
        }

        void PlayCoachMusic()
        {
            if (coachMusicClip == null)
                coachMusicClip = Resources.Load<AudioClip>("Audio/Hometown/coach_bolero");
            if (musicSource == null || coachMusicClip == null) return;
            musicSource.clip = coachMusicClip;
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
