using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Hometown;
using HocKyDauTien.Game.Transport;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.BusTerminal
{
    /// <summary>
    /// Orchestrates Scene_BusTerminal (Bến xe Miền Đông — bustling horizontal 2D bus yard) in both story directions:
    /// - Arrival (5:00 AM Dawn): pick up Mom's styrofoam box beside Gate 03 coach -> walk left to Xanh SM zone ->
    ///   thinking bubble prompts Phone [P] -> book Xanh SM -> Anh Tý drives Left->Right -> cutscene to Scene_DormStreet.
    /// - DepartureHome (Golden Sunset pre-Tet): arrive with suitcase -> Tet decor + Vy & Tuấn optional farewell ->
    ///   check ticket at blue-roof Quầy Vé -> board Gate 03 coach -> Reverse Coastal Cutscene (TP.HCM -> Hometown) ->
    ///   Gói 1 soft completion panel.
    /// </summary>
    public sealed class BusTerminalController : MonoBehaviour
    {
        const float ReverseRideDurationSec = 18f;

        [Header("Core References")]
        [SerializeField] Camera mainCamera;
        [SerializeField] PlayerExplorer player;
        [SerializeField] InteractionDetector interactionDetector;
        [SerializeField] PhoneOverlayUI phoneOverlay;
        [SerializeField] XanhSmPickupController xanhSmPickup;

        [Header("Terminal Mode Visuals")]
        [SerializeField] SpriteRenderer skyBackdropSr;
        [SerializeField] SpriteRenderer atmosphereTintSr;
        [SerializeField] SpriteRenderer[] yardBackdropRenderers;
        [SerializeField] Sprite dawnBackdropSprite;
        [SerializeField] Sprite sunsetBackdropSprite;
        [SerializeField] SpriteRenderer morningMistSr;
        [SerializeField] SpriteRenderer[] yardLampGlowRenderers;
        [SerializeField] HometownStationController.PassingCoachSpec[] yardMovingCoaches;
        [SerializeField] GameObject arrivalClusterRoot;
        [SerializeField] GameObject departureClusterRoot;
        [SerializeField] GameObject arrivalBoxObj;
        [SerializeField] GameObject arrivalBoxBeacon;
        [SerializeField] GameObject ticketBeacon;
        [SerializeField] GameObject coachBoardBeacon;
        [SerializeField] TextMeshPro ledBoardText;
        [SerializeField] Sprite boxDownSprite, boxUpSprite, boxSideSprite;
        [SerializeField] Sprite bpDownSprite, bpUpSprite, bpSideSprite;

        [Header("Gate 03 Red Sleeper Coach")]
        [SerializeField] HometownStationController.CoachRigRefs parkedCoachRig;
        [SerializeField] Sprite reverseCoachBodySprite;

        [Header("HUD & Prompt")]
        [SerializeField] TextMeshProUGUI objectiveTitleText;
        [SerializeField] TextMeshProUGUI objectiveDetailText;
        [SerializeField] GameObject promptBannerRoot;
        [SerializeField] TextMeshProUGUI promptBannerText;
        [SerializeField] GameObject toastRoot;
        [SerializeField] TextMeshProUGUI toastText;

        [Header("Simple Terminal Dialogue Modal (ThinWoodPanel)")]
        [SerializeField] GameObject dialogueModalRoot;
        [SerializeField] Image dialoguePortraitImg;
        [SerializeField] Sprite vyPortraitSp;
        [SerializeField] Sprite tuanPortraitSp;
        [SerializeField] TextMeshProUGUI dialogueSpeakerText;
        [SerializeField] TextMeshProUGUI dialogueBodyText;
        [SerializeField] Button dialogueNextButton;
        [SerializeField] TextMeshProUGUI dialogueNextLabel;

        [Header("Reverse Coastal Sleeper Coach Cutscene")]
        [SerializeField] GameObject reverseStageRoot;
        [SerializeField] Vector3 reverseCameraPos = new Vector3(420f, 0f, -10f);
        [SerializeField] HometownStationController.ParallaxStripRig[] reverseParallaxLayers;
        [SerializeField] SpriteRenderer[] reverseTwilightSkyRenderers;
        [SerializeField] SpriteRenderer[] reverseOceanWaveRenderers;
        [SerializeField] Sprite oceanWave0;
        [SerializeField] Sprite oceanWave1;
        [SerializeField] SpriteRenderer reverseHeadlightConeSr;
        [SerializeField] SpriteRenderer reverseDuskOverlaySr;
        [SerializeField] Transform reverseThoughtRoot;
        [SerializeField] SpriteRenderer reverseThoughtBgSr;
        [SerializeField] TextMeshPro reverseThoughtTmp;
        [SerializeField] GameObject reverseHudRoot;
        [SerializeField] TextMeshProUGUI reverseRouteText;
        [SerializeField] TextMeshProUGUI reverseTimerText;
        [SerializeField] Image reverseProgressFill;
        [SerializeField] Button reverseSkipButton;
        [SerializeField] Image fadeCurtainImg;

        [Header("Goi 1 Soft Completion Modal")]
        [SerializeField] GameObject completionModalRoot;
        [SerializeField] TextMeshProUGUI completionTitleText;
        [SerializeField] TextMeshProUGUI completionBodyText;
        [SerializeField] Button btnReturnMenu;
        [SerializeField] Button btnBackToDorm;

        BusTerminalMode activeMode = BusTerminalMode.Arrival;
        bool hasPickedUpArrivalBox;
        bool hasCheckedReturnTicket;
        bool isDialogueOpen;
        int dialogueOpenedFrame = -1;
        string[] activeLines;
        int activeLineIdx;

        bool isPlayingReverseCoach;
        bool isFadingReverseOut;
        float reverseElapsed;
        float reverseFadeAlpha;
        float oceanTimer;
        int oceanFrame;
        float yardHumPhase;
        string[] reverseBeats;
        readonly System.Collections.Generic.List<GameObject> hiddenReverseHudObjs = new System.Collections.Generic.List<GameObject>();
        AudioSource musicSource;
        float toastTimer;

        public BusTerminalMode ActiveMode => activeMode;
        public bool IsDepartureMode => activeMode == BusTerminalMode.DepartureHome;
        public bool CanPickUpArrivalBox => activeMode == BusTerminalMode.Arrival && !hasPickedUpArrivalBox;
        public bool HasPickedUpArrivalBox => hasPickedUpArrivalBox;
        public bool HasCheckedReturnTicket => hasCheckedReturnTicket;
        public bool IsPlayingReverseCoach => isPlayingReverseCoach;
        public bool IsCompletionModalOpen => completionModalRoot != null && completionModalRoot.activeSelf;
        public XanhSmPickupController XanhSmPickup => xanhSmPickup;
        public PhoneOverlayUI PhoneOverlay => phoneOverlay;

        public void WireReferences(
            Camera cam, PlayerExplorer explorer, InteractionDetector detector, PhoneOverlayUI phone, XanhSmPickupController pickup,
            SpriteRenderer skySr, SpriteRenderer atmoSr,
            SpriteRenderer[] backdropSrs, Sprite dawnSp, Sprite sunsetSp, SpriteRenderer mistSr, SpriteRenderer[] lampGlows,
            HometownStationController.PassingCoachSpec[] movingCoaches,
            GameObject arrRoot, GameObject depRoot, GameObject arrBox, GameObject arrBoxBcn, GameObject tktBcn, GameObject coachBcn,
            TextMeshPro ledTmp, Sprite bxD, Sprite bxU, Sprite bxS, Sprite bpD, Sprite bpU, Sprite bpS,
            HometownStationController.CoachRigRefs coachRig,
            TextMeshProUGUI objTitle, TextMeshProUGUI objDetail, GameObject promptRoot, TextMeshProUGUI promptTxt,
            GameObject tRoot, TextMeshProUGUI tTxt,
            GameObject dlgRoot, Image dlgPort, Sprite vyPort, Sprite tuanPort,
            TextMeshProUGUI dlgSpk, TextMeshProUGUI dlgBody, Button dlgNext, TextMeshProUGUI dlgNextLbl,
            GameObject revStage, Vector3 revCamPos, HometownStationController.ParallaxStripRig[] revLayers,
            SpriteRenderer[] revTwi, SpriteRenderer[] revOcean, Sprite ow0, Sprite ow1,
            SpriteRenderer revHead, SpriteRenderer revDusk, Transform revThRoot, SpriteRenderer revThBg, TextMeshPro revThTmp,
            GameObject revHud, TextMeshProUGUI revRoute, TextMeshProUGUI revTimer, Image revFill, Button revSkip, Image fadeImg,
            GameObject compRoot, TextMeshProUGUI compTitle, TextMeshProUGUI compBody, Button menuBtn, Button dormBtn,
            Sprite reverseCoachCleanBody = null)
        {
            mainCamera = cam;
            player = explorer;
            interactionDetector = detector;
            phoneOverlay = phone;
            xanhSmPickup = pickup;
            skyBackdropSr = skySr;
            atmosphereTintSr = atmoSr;
            yardBackdropRenderers = backdropSrs;
            dawnBackdropSprite = dawnSp;
            sunsetBackdropSprite = sunsetSp;
            morningMistSr = mistSr;
            yardLampGlowRenderers = lampGlows;
            yardMovingCoaches = movingCoaches;
            arrivalClusterRoot = arrRoot;
            departureClusterRoot = depRoot;
            arrivalBoxObj = arrBox;
            arrivalBoxBeacon = arrBoxBcn;
            ticketBeacon = tktBcn;
            coachBoardBeacon = coachBcn;
            ledBoardText = ledTmp;
            boxDownSprite = bxD; boxUpSprite = bxU; boxSideSprite = bxS;
            bpDownSprite = bpD; bpUpSprite = bpU; bpSideSprite = bpS;
            parkedCoachRig = coachRig;
            objectiveTitleText = objTitle;
            objectiveDetailText = objDetail;
            promptBannerRoot = promptRoot;
            promptBannerText = promptTxt;
            toastRoot = tRoot;
            toastText = tTxt;
            dialogueModalRoot = dlgRoot;
            dialoguePortraitImg = dlgPort;
            vyPortraitSp = vyPort;
            tuanPortraitSp = tuanPort;
            dialogueSpeakerText = dlgSpk;
            dialogueBodyText = dlgBody;
            dialogueNextButton = dlgNext;
            dialogueNextLabel = dlgNextLbl;
            reverseStageRoot = revStage;
            reverseCameraPos = revCamPos;
            reverseParallaxLayers = revLayers;
            reverseTwilightSkyRenderers = revTwi;
            reverseOceanWaveRenderers = revOcean;
            oceanWave0 = ow0; oceanWave1 = ow1;
            reverseHeadlightConeSr = revHead;
            reverseDuskOverlaySr = revDusk;
            reverseThoughtRoot = revThRoot;
            reverseThoughtBgSr = revThBg;
            reverseThoughtTmp = revThTmp;
            reverseHudRoot = revHud;
            reverseRouteText = revRoute;
            reverseTimerText = revTimer;
            reverseProgressFill = revFill;
            reverseSkipButton = revSkip;
            fadeCurtainImg = fadeImg;
            completionModalRoot = compRoot;
            completionTitleText = compTitle;
            completionBodyText = compBody;
            btnReturnMenu = menuBtn;
            btnBackToDorm = dormBtn;
            reverseCoachBodySprite = reverseCoachCleanBody;
        }

        void Awake()
        {
            if (dialogueNextButton != null) dialogueNextButton.onClick.AddListener(AdvanceDialogue);
            if (reverseSkipButton != null) reverseSkipButton.onClick.AddListener(RequestSkipReverseCoach);
            if (btnReturnMenu != null) btnReturnMenu.onClick.AddListener(HandleReturnToMainMenu);
            if (btnBackToDorm != null) btnBackToDorm.onClick.AddListener(HandleBackToDormFreePlay);

            if (dialogueModalRoot != null) dialogueModalRoot.SetActive(false);
            if (reverseStageRoot != null) reverseStageRoot.SetActive(false);
            if (reverseHudRoot != null) reverseHudRoot.SetActive(false);
            if (completionModalRoot != null) completionModalRoot.SetActive(false);
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        void Start()
        {
            var slot = EnsureSlotForStandalonePlay();
            activeMode = BusTerminalSessionBridge.ResolveAndConsume(slot);
            ApplyModeSetup(slot);
        }

        public void ForceSwitchModeForTesting(BusTerminalMode mode)
        {
            xanhSmPickup?.CutscenePlayer?.ForceStopForTesting();
            SetReverseSceneHudVisible(true);
            var slot = EnsureSlotForStandalonePlay();
            activeMode = mode;
            hasPickedUpArrivalBox = false;
            hasCheckedReturnTicket = false;
            isPlayingReverseCoach = false;
            isFadingReverseOut = false;
            toastTimer = 0f;
            if (toastRoot != null) toastRoot.SetActive(false);
            if (promptBannerRoot != null) promptBannerRoot.SetActive(false);
            if (completionModalRoot != null) completionModalRoot.SetActive(false);
            if (reverseStageRoot != null) reverseStageRoot.SetActive(false);
            if (reverseHudRoot != null) reverseHudRoot.SetActive(false);
            ApplyModeSetup(slot);
        }

        void ApplyModeSetup(SaveSlotData slot)
        {
            string hometown = GameIds.HometownDisplayName(slot != null ? slot.profile.hometown : HometownId.BinhDinh);
            bool departure = activeMode == BusTerminalMode.DepartureHome;

            if (arrivalClusterRoot != null) arrivalClusterRoot.SetActive(!departure);
            if (departureClusterRoot != null) departureClusterRoot.SetActive(departure);

            Sprite activeBg = departure ? sunsetBackdropSprite : dawnBackdropSprite;
            if (yardBackdropRenderers != null && activeBg != null)
            {
                for (int i = 0; i < yardBackdropRenderers.Length; i++)
                    if (yardBackdropRenderers[i] != null) yardBackdropRenderers[i].sprite = activeBg;
            }

            if (skyBackdropSr != null)
                skyBackdropSr.color = departure
                    ? new Color(0.56f, 0.28f, 0.32f, 1f)  // Golden twilight sky backing
                    : new Color(0.16f, 0.23f, 0.38f, 1f); // 5:00 AM cool pre-dawn sky backing

            if (mainCamera != null)
                mainCamera.backgroundColor = departure
                    ? new Color(0.56f, 0.28f, 0.32f, 1f)
                    : new Color(0.16f, 0.23f, 0.38f, 1f);

            if (atmosphereTintSr != null)
                atmosphereTintSr.color = departure
                    ? new Color(0.95f, 0.44f, 0.14f, 0.22f) // Warm golden sunset ambient cast
                    : new Color(0.12f, 0.22f, 0.46f, 0.28f); // Cool 5:00 AM dawn ambient cast

            if (morningMistSr != null)
                morningMistSr.color = departure
                    ? new Color(1.0f, 0.68f, 0.36f, 0.12f)
                    : new Color(0.76f, 0.86f, 0.98f, 0.16f);

            if (yardLampGlowRenderers != null)
            {
                Color lampCol = departure
                    ? new Color(1.0f, 0.78f, 0.38f, 0.46f)
                    : new Color(1.0f, 0.90f, 0.56f, 0.62f);
                for (int i = 0; i < yardLampGlowRenderers.Length; i++)
                    if (yardLampGlowRenderers[i] != null) yardLampGlowRenderers[i].color = lampCol;
            }

            if (ledBoardText != null)
            {
                ledBoardText.text = departure
                    ? $"17:45 · VỀ {hometown.ToUpperInvariant()}\nCỔNG 03 · SẮP XUẤT BẾN"
                    : $"05:10 · {hometown.ToUpperInvariant()} → TP.HCM\nCỔNG 03 · CHÀO TÂN SV";
            }

            if (player != null)
            {
                player.SurvivalModeEnabled = false;
                player.gameObject.SetActive(true);
                player.Visual?.EnableProtagonistMasterMode(true);
                player.Visual?.ClearAction();
                player.Visual?.ApplyProfile(slot.profile, player.Catalog);
                if (departure)
                {
                    // Dropped off by Anh Tý at the left edge of the bus yard
                    player.transform.position = new Vector3(-9.6f, -1.65f, 0f);
                    player.Visual?.SetWearingBackpack(true, bpDownSprite, bpUpSprite, bpSideSprite);
                    player.Visual?.SetCarryingStyrofoamBox(false, null);
                }
                else
                {
                    // 5:00 AM Arrival: just stepped off Gate 03 sleeper coach inside the bustling bus yard!
                    player.transform.position = new Vector3(11.6f, -0.55f, 0f);
                    player.Visual?.SetWearingBackpack(true, bpDownSprite, bpUpSprite, bpSideSprite);
                    player.Visual?.SetCarryingStyrofoamBox(false, null);
                }
            }

            if (arrivalBoxObj != null) arrivalBoxObj.SetActive(!departure && !hasPickedUpArrivalBox);

            // Configure Xanh SM pickup gate: only active in Arrival mode once player has picked up Mom's styrofoam box!
            if (xanhSmPickup != null)
            {
                xanhSmPickup.SetEligibilityGate(
                    () => activeMode == BusTerminalMode.Arrival && hasPickedUpArrivalBox,
                    () => activeMode == BusTerminalMode.DepartureHome
                        ? "Bạn vừa tới Bến xe Miền Đông rồi! Hãy ghé Quầy Vé và ra Cổng 03 lên xe về quê."
                        : "Hãy tới hông xe khách đỏ (Cổng 03) lấy Thùng xốp Mẹ gửi trước khi gọi Xanh SM nhé!");
            }

            if (mainCamera != null && player != null)
            {
                float cx = Mathf.Clamp(player.transform.position.x, -11.5f, 11.5f);
                mainCamera.transform.position = new Vector3(cx, 0.7f, -10f);
            }

            InputContextManager.ResetToExploration();
            interactionDetector?.RefreshRegistry();
            RefreshObjectivesAndBeacons(hometown);
        }

        public void PickUpArrivalBox()
        {
            if (!CanPickUpArrivalBox) return;
            hasPickedUpArrivalBox = true;
            if (arrivalBoxObj != null) arrivalBoxObj.SetActive(false);
            player?.Visual?.SetCarryingStyrofoamBox(true, boxDownSprite, boxUpSprite, boxSideSprite);
            ShowToast("Đã nhận Thùng xốp Mẹ gửi! Đi sang trái tới Điểm đón Xanh SM và mở Điện thoại [P] đặt xe về trọ.");
            interactionDetector?.RefreshRegistry();
            RefreshPromptBanner();
            RefreshObjectivesAndBeacons();
        }

        public void DismissToastForTesting()
        {
            toastTimer = 0f;
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        public void CheckReturnTicket()
        {
            if (!IsDepartureMode || isDialogueOpen) return;
            hasCheckedReturnTicket = true;
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && !slot.storyFlags.Contains(GameIds.FLAG_BUS_TERMINAL_TICKET_CHECKED))
            {
                slot.storyFlags.Add(GameIds.FLAG_BUS_TERMINAL_TICKET_CHECKED);
                GameSession.Instance.SaveCurrentSlot();
            }
            string hometown = GameIds.HometownDisplayName(slot != null ? slot.profile.hometown : HometownId.BinhDinh);
            OpenDialogue("Nhân viên Quầy Vé", null, new[]
            {
                $"\"Vé giường nằm tuyến TP.HCM → {hometown} (Giường B12 · Cổng 03) hợp lệ rồi nha em!\"",
                "\"Xe sắp lăn bánh lúc 17:45, em tranh thủ chào bạn bè rồi ra Cổng 03 bên phải lên xe kịp giờ nha!\""
            });
            RefreshObjectivesAndBeacons(hometown);
        }

        public void TalkToFarewellFriend(string npcId)
        {
            if (!IsDepartureMode || isDialogueOpen) return;
            var slot = GameSession.Instance.CurrentSlot;
            string hometown = GameIds.HometownDisplayName(slot != null ? slot.profile.hometown : HometownId.BinhDinh);

            if (npcId == GameIds.NPC_01)
            {
                OpenDialogue("Vy · Bạn cùng lớp", vyPortraitSp, new[]
                {
                    $"\"Trời ơi mới ngày đầu còn chạy tìm phòng B204 mà giờ sắp về {hometown} ăn Tết rồi đó!\"",
                    "\"Về nhà nghỉ ngơi cho đã, ăn thật nhiều món mẹ nấu rồi ra Tết nhớ mang đặc sản lên chia cho tụi mình nha!\""
                });
            }
            else
            {
                OpenDialogue("Anh Tuấn · Khóa trên", tuanPortraitSp, new[]
                {
                    "\"Vượt ải Học kỳ 1 trót lọt luôn ha! Kỳ đầu sinh viên KHTN trụ vững như vậy là quá đỉnh rồi.\"",
                    $"\"Thượng lộ bình an về {hometown} nhé em! Qua năm mới gặp lại ở sân trường Đông Hòa!\""
                });
            }
        }

        public void TryBoardReturnCoach()
        {
            if (!IsDepartureMode || isPlayingReverseCoach || isDialogueOpen) return;
            if (!hasCheckedReturnTicket)
            {
                ShowToast("Ghé Quầy Vé bên trái soát vé trước khi lên xe khách Cổng 03 nha!");
                return;
            }
            StartReverseCoastalCoachCutscene();
        }

        public void StartReverseCoastalCoachCutscene()
        {
            if (isPlayingReverseCoach) return;
            isPlayingReverseCoach = true;
            isFadingReverseOut = false;
            reverseElapsed = 0f;
            reverseFadeAlpha = 1f;

            InputContextManager.SetContext(InputContext.Dialogue);
            SetReverseSceneHudVisible(false);
            if (player != null) player.gameObject.SetActive(false);
            if (promptBannerRoot != null) promptBannerRoot.SetActive(false);

            var slot = GameSession.Instance.CurrentSlot;
            string hometown = GameIds.HometownDisplayName(slot != null ? slot.profile.hometown : HometownId.BinhDinh);

            reverseBeats = new[]
            {
                "Chiếc xe giường nằm rời Bến xe Miền Đông, bỏ lại ánh đèn Sài Gòn rực rỡ phía sau...",
                "Nửa năm qua đầy những lần săn tín chỉ, chạy xe buýt 08, thức đêm ôn thi cuối kỳ cùng bạn bè KHTN...",
                "Trên khoang xe đầy tiếng cười nói của những người con miền Trung cùng chung chuyến tàu xe về quê ăn Tết...",
                $"Bình minh dần ló dạng trên cung đường ven biển. {hometown} ơi, con sắp về tới nhà rồi!"
            };

            if (reverseStageRoot != null) reverseStageRoot.SetActive(true);
            if (reverseHudRoot != null) reverseHudRoot.SetActive(true);
            if (reverseRouteText != null)
                reverseRouteText.text = $"QL1A VEN BIỂN · TP.HCM → {hometown.ToUpperInvariant()} (CHUYẾN XE ĐOÀN TỤ)";

            if (parkedCoachRig != null && parkedCoachRig.root != null)
            {
                // Repurpose sleeper coach facing LEFT using text-free livery so flipped text is never backwards!
                if (reverseCoachBodySprite != null && parkedCoachRig.bodyRenderer != null)
                    parkedCoachRig.bodyRenderer.sprite = reverseCoachBodySprite;
                parkedCoachRig.root.position = new Vector3(reverseCameraPos.x + 1.5f, -4.62f, 0f);
                parkedCoachRig.root.localScale = new Vector3(-1.48f, 1.48f, 1f);
                if (parkedCoachRig.openDoorOverlay != null) parkedCoachRig.openDoorOverlay.SetActive(false);
                if (parkedCoachRig.boardingGlow != null) parkedCoachRig.boardingGlow.SetActive(false);
                if (parkedCoachRig.brakeLightGlow != null) parkedCoachRig.brakeLightGlow.SetActive(false);
                if (parkedCoachRig.headlightGlow != null) parkedCoachRig.headlightGlow.SetActive(true);
            }

            if (reverseHeadlightConeSr != null)
            {
                // Flip headlight beam leftwards for westbound/northbound return ride
                Vector3 lp = reverseHeadlightConeSr.transform.localPosition;
                reverseHeadlightConeSr.transform.localPosition = new Vector3(-Mathf.Abs(lp.x), lp.y, lp.z);
                Vector3 ls = reverseHeadlightConeSr.transform.localScale;
                reverseHeadlightConeSr.transform.localScale = new Vector3(-Mathf.Abs(ls.x), ls.y, ls.z);
            }

            if (mainCamera != null)
            {
                var snap = mainCamera.GetComponent<PixelSnapCamera2D>();
                if (snap != null) snap.enabled = false;
                mainCamera.transform.position = reverseCameraPos;
                mainCamera.backgroundColor = new Color(0.08f, 0.11f, 0.22f, 1f);
            }

            PlayCoachMusic();
            SetFadeAlpha(1f);
            UpdateReverseAtmosphere(0f);
            UpdateReverseThought(0f);
            UpdateReverseHud();
        }

        public void RequestSkipReverseCoach()
        {
            if (!isPlayingReverseCoach || isFadingReverseOut) return;
            isFadingReverseOut = true;
        }

        public void ClearReverseFadeForTesting()
        {
            reverseFadeAlpha = 0f;
            SetFadeAlpha(0f);
        }

        void Update()
        {
            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastRoot != null)
                    toastRoot.SetActive(false);
            }

            if (isPlayingReverseCoach)
            {
                TickReverseCoastalCutscene(Mathf.Min(Time.deltaTime, 0.05f));
                return;
            }

            if (isDialogueOpen)
            {
                if (Time.frameCount != dialogueOpenedFrame &&
                    (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                {
                    AdvanceDialogue();
                }
                return;
            }

            if (xanhSmPickup != null && xanhSmPickup.CutscenePlayer != null && xanhSmPickup.CutscenePlayer.IsPlaying)
                return;

            TickYardMovingCoaches(Time.deltaTime);
            RefreshPromptBanner();
        }

        void LateUpdate()
        {
            if (mainCamera == null || isPlayingReverseCoach) return;
            if (xanhSmPickup != null && xanhSmPickup.CutscenePlayer != null && xanhSmPickup.CutscenePlayer.IsPlaying)
                return;
            if (player == null) return;

            float cx = Mathf.Clamp(player.transform.position.x, -11.5f, 11.5f);
            float cy = Mathf.Clamp(player.transform.position.y + 1.45f, 0.25f, 1.85f);
            mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, new Vector3(cx, cy, -10f), Time.deltaTime * 9f);
        }

        void TickYardMovingCoaches(float dt)
        {
            yardHumPhase += dt * 4.5f;
            if (yardMovingCoaches == null || yardMovingCoaches.Length == 0) return;

            for (int i = 0; i < yardMovingCoaches.Length; i++)
            {
                var c = yardMovingCoaches[i];
                if (c == null || c.rig == null || c.rig.root == null || !c.rig.root.gameObject.activeSelf) continue;

                float dir = c.goingEast ? 1f : -1f;
                Vector3 pos = c.rig.root.position;
                pos.x += dir * c.speed * dt;
                if (c.goingEast && pos.x > c.wrapMaxX) pos.x = c.wrapMinX;
                else if (!c.goingEast && pos.x < c.wrapMinX) pos.x = c.wrapMaxX;
                c.rig.root.position = pos;

                float wheelDelta = -(dir * c.speed / 0.42f) * Mathf.Rad2Deg * dt;
                if (c.rig.rearWheel != null) c.rig.rearWheel.Rotate(0f, 0f, wheelDelta);
                if (c.rig.frontWheel != null) c.rig.frontWheel.Rotate(0f, 0f, wheelDelta);
                if (c.rig.chassisRoot != null)
                    c.rig.chassisRoot.localPosition = new Vector3(0f, Mathf.Sin(yardHumPhase + i * 1.9f) * 0.01f, 0f);
            }
        }

        void TickReverseCoastalCutscene(float dt)
        {
            if (reverseElapsed >= 0.7f && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)))
                RequestSkipReverseCoach();

            if (isFadingReverseOut)
            {
                reverseFadeAlpha = Mathf.MoveTowards(reverseFadeAlpha, 1f, dt * 2.0f);
                SetFadeAlpha(reverseFadeAlpha);
                if (reverseFadeAlpha >= 0.995f)
                    FinishReverseCoastalCutscene();
                return;
            }

            if (reverseFadeAlpha > 0f)
            {
                reverseFadeAlpha = Mathf.MoveTowards(reverseFadeAlpha, 0f, dt * 1.6f);
                SetFadeAlpha(reverseFadeAlpha);
            }

            reverseElapsed += dt;
            float progress = Mathf.Clamp01(reverseElapsed / ReverseRideDurationSec);

            // Scroll parallax RIGHTWARDS (reverse of Hometown -> HCMC!)
            if (reverseParallaxLayers != null)
            {
                for (int i = 0; i < reverseParallaxLayers.Length; i++)
                {
                    var layer = reverseParallaxLayers[i];
                    if (layer == null || layer.tileA == null || layer.tileB == null) continue;
                    float dx = layer.scrollSpeed * dt;
                    Vector3 pa = layer.tileA.localPosition + new Vector3(dx, 0f, 0f);
                    Vector3 pb = layer.tileB.localPosition + new Vector3(dx, 0f, 0f);
                    if (pa.x >= layer.tileWidth) pa.x = pb.x - layer.tileWidth;
                    if (pb.x >= layer.tileWidth) pb.x = pa.x - layer.tileWidth;
                    layer.tileA.localPosition = pa;
                    layer.tileB.localPosition = pb;
                }
            }

            oceanTimer += dt;
            if (oceanTimer >= 0.45f)
            {
                oceanTimer = 0f;
                oceanFrame = 1 - oceanFrame;
                Sprite ow = oceanFrame == 0 ? oceanWave0 : oceanWave1;
                if (ow != null && reverseOceanWaveRenderers != null)
                    foreach (var sr in reverseOceanWaveRenderers)
                        if (sr != null) sr.sprite = ow;
            }

            if (parkedCoachRig != null)
            {
                float wheelDelta = (18f / 0.42f) * Mathf.Rad2Deg * dt;
                if (parkedCoachRig.rearWheel != null) parkedCoachRig.rearWheel.Rotate(0f, 0f, wheelDelta);
                if (parkedCoachRig.frontWheel != null) parkedCoachRig.frontWheel.Rotate(0f, 0f, wheelDelta);
                if (parkedCoachRig.chassisRoot != null)
                    parkedCoachRig.chassisRoot.localPosition = new Vector3(0f, Mathf.Sin(reverseElapsed * 12f) * 0.016f, 0f);
            }

            UpdateReverseAtmosphere(progress);
            UpdateReverseThought(reverseElapsed);
            UpdateReverseHud();

            if (reverseElapsed >= ReverseRideDurationSec)
                isFadingReverseOut = true;
        }

        void UpdateReverseAtmosphere(float progress)
        {
            // Reverse crossfade: Indigo Starry Night -> Warm Homecoming Morning Sunrise!
            float twilightAlpha = Mathf.SmoothStep(0.92f, 0.0f, Mathf.Clamp01((progress - 0.10f) / 0.80f));
            if (reverseTwilightSkyRenderers != null)
                foreach (var sr in reverseTwilightSkyRenderers)
                    if (sr != null) sr.color = new Color(1f, 1f, 1f, twilightAlpha);

            if (reverseHeadlightConeSr != null)
                reverseHeadlightConeSr.color = new Color(1f, 0.96f, 0.80f, Mathf.Lerp(0.88f, 0.15f, progress));
            if (reverseDuskOverlaySr != null)
                reverseDuskOverlaySr.color = new Color(0.08f, 0.11f, 0.26f, Mathf.Lerp(0.24f, 0f, progress));
        }

        void UpdateReverseThought(float elapsed)
        {
            if (reverseBeats == null || reverseBeats.Length == 0) return;
            float beatLen = ReverseRideDurationSec / reverseBeats.Length;
            int idx = Mathf.Clamp(Mathf.FloorToInt(elapsed / beatLen), 0, reverseBeats.Length - 1);
            float localT = elapsed - idx * beatLen;
            float alpha = 1f;
            if (localT < 0.55f) alpha = Mathf.Clamp01(localT / 0.55f);
            else if (localT > beatLen - 0.55f) alpha = Mathf.Clamp01((beatLen - localT) / 0.55f);

            if (reverseThoughtRoot != null) reverseThoughtRoot.gameObject.SetActive(alpha > 0.02f);
            if (reverseThoughtBgSr != null) reverseThoughtBgSr.color = new Color(1f, 1f, 1f, alpha * 0.96f);
            if (reverseThoughtTmp != null)
            {
                reverseThoughtTmp.text = reverseBeats[idx];
                reverseThoughtTmp.color = new Color(0.20f, 0.12f, 0.07f, alpha);
            }
        }

        void UpdateReverseHud()
        {
            int sec = Mathf.CeilToInt(Mathf.Max(0f, ReverseRideDurationSec - reverseElapsed));
            if (reverseTimerText != null) reverseTimerText.text = $"Đang về quê đón Tết · Còn 00:{sec:00}";
            if (reverseProgressFill != null) reverseProgressFill.fillAmount = Mathf.Clamp01(reverseElapsed / ReverseRideDurationSec);
        }

        void FinishReverseCoastalCutscene()
        {
            isPlayingReverseCoach = false;
            isFadingReverseOut = false;
            if (musicSource != null && musicSource.isPlaying) musicSource.Stop();
            if (reverseHudRoot != null) reverseHudRoot.SetActive(false);
            SetFadeAlpha(0f);

            var slot = GameSession.Instance.CurrentSlot;
            string hometown = GameIds.HometownDisplayName(slot != null ? slot.profile.hometown : HometownId.BinhDinh);

            if (completionTitleText != null)
                completionTitleText.text = $"CHUYẾN XE VỀ {hometown.ToUpperInvariant()} ĐÃ KHỞI HÀNH";
            if (completionBodyText != null)
            {
                completionBodyText.text =
                    $"Chúc mừng bạn đã hoàn thành trọn vẹn chặng đường Học kỳ 1 từ Bến xe Miền Đông cho đến chuyến xe Tết trở về <b>{hometown}</b>!\n\n" +
                    "<i>(Hết Gói 1 — Cảnh đoàn tụ cùng Mẹ & chọn 3 Kỷ niệm học kỳ cuối sẽ tiếp nối ngay từ ô lưu này ở Gói 2. Ô lưu hiện tại vẫn được giữ nguyên để bạn quay lại Xóm trọ tự do khám phá!)</i>";
            }

            if (completionModalRoot != null)
            {
                UiModal.BringToFront(completionModalRoot);
                completionModalRoot.SetActive(true);
            }
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        void SetReverseSceneHudVisible(bool visible)
        {
            if (reverseHudRoot == null || reverseHudRoot.transform.parent == null) return;
            if (!visible)
            {
                hiddenReverseHudObjs.Clear();
                var canvasTr = reverseHudRoot.transform.parent;
                for (int i = 0; i < canvasTr.childCount; i++)
                {
                    var child = canvasTr.GetChild(i).gameObject;
                    if (!child.activeSelf) continue;
                    if (child == reverseHudRoot || (fadeCurtainImg != null && child == fadeCurtainImg.gameObject) || child == completionModalRoot)
                        continue;
                    child.SetActive(false);
                    hiddenReverseHudObjs.Add(child);
                }
            }
            else
            {
                for (int i = 0; i < hiddenReverseHudObjs.Count; i++)
                {
                    if (hiddenReverseHudObjs[i] != null)
                        hiddenReverseHudObjs[i].SetActive(true);
                }
                hiddenReverseHudObjs.Clear();
            }
        }

        void HandleReturnToMainMenu()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                slot.currentAreaId = GameIds.SCENE_DORM_STREET;
                slot.safeSpawnId = "entrance";
                GameSession.Instance.SaveCurrentSlot();
            }
            InputContextManager.ResetToExploration();
            if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_MAIN_MENU))
                SceneManager.LoadScene(GameIds.SCENE_MAIN_MENU);
        }

        void HandleBackToDormFreePlay()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                slot.currentAreaId = GameIds.SCENE_DORM_STREET;
                slot.safeSpawnId = "entrance";
                GameSession.Instance.SaveCurrentSlot();
            }
            InputContextManager.ResetToExploration();
            if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_DORM_STREET))
                SceneManager.LoadScene(GameIds.SCENE_DORM_STREET);
        }

        void OpenDialogue(string speaker, Sprite portrait, string[] lines)
        {
            isDialogueOpen = true;
            activeLines = lines;
            activeLineIdx = 0;
            dialogueOpenedFrame = Time.frameCount;
            InputContextManager.SetContext(InputContext.Dialogue);
            if (player != null && player.Visual != null && player.Visual.IsMasterSheetActive)
                player.Visual.PlayAction(CharacterActionState.Talk, overrideFacing: 0, overrideFlipX: false, loop: true);
            if (dialogueSpeakerText != null) dialogueSpeakerText.text = speaker;
            if (dialoguePortraitImg != null)
            {
                dialoguePortraitImg.sprite = portrait;
                dialoguePortraitImg.gameObject.SetActive(portrait != null);
            }
            if (dialogueModalRoot != null)
            {
                UiModal.BringToFront(dialogueModalRoot);
                dialogueModalRoot.SetActive(true);
            }
            RefreshDialoguePage();
        }

        public void AdvanceDialogue()
        {
            if (!isDialogueOpen) return;
            activeLineIdx++;
            if (activeLines == null || activeLineIdx >= activeLines.Length)
            {
                isDialogueOpen = false;
                if (dialogueModalRoot != null) dialogueModalRoot.SetActive(false);
                if (player != null && player.Visual != null && player.Visual.ActiveAction == CharacterActionState.Talk)
                    player.Visual.ClearAction();
                InputContextManager.ResetToExploration();
                return;
            }
            RefreshDialoguePage();
        }

        void RefreshDialoguePage()
        {
            if (activeLines == null || activeLineIdx >= activeLines.Length) return;
            if (dialogueBodyText != null) dialogueBodyText.text = activeLines[activeLineIdx];
            if (dialogueNextLabel != null)
                dialogueNextLabel.text = activeLineIdx >= activeLines.Length - 1 ? "Đóng [E / Space]" : "Tiếp tục [E / Space]";
        }

        void RefreshObjectivesAndBeacons(string hometown = null)
        {
            if (string.IsNullOrEmpty(hometown))
            {
                var slot = GameSession.Instance.CurrentSlot;
                hometown = GameIds.HometownDisplayName(slot != null ? slot.profile.hometown : HometownId.BinhDinh);
            }

            if (activeMode == BusTerminalMode.Arrival)
            {
                if (objectiveTitleText != null) objectiveTitleText.text = "BẾN XE MIỀN ĐÔNG · 5H SÁNG NHẬP HỌC";
                if (objectiveDetailText != null)
                {
                    objectiveDetailText.text = !hasPickedUpArrivalBox
                        ? "• Lấy Thùng xốp Mẹ gửi cạnh xe khách đỏ (Cổng 03 bên phải).\n• Sau đó đi sang trái ra Điểm đón Xanh SM về trọ."
                        : "• Ra khu Điểm đón Xanh SM (trái) → mở Điện thoại [P] đặt xe về Xóm trọ Thủ Đức!";
                }
                if (arrivalBoxBeacon != null) arrivalBoxBeacon.SetActive(!hasPickedUpArrivalBox);
                if (ticketBeacon != null) ticketBeacon.SetActive(false);
                if (coachBoardBeacon != null) coachBoardBeacon.SetActive(false);
            }
            else
            {
                if (objectiveTitleText != null) objectiveTitleText.text = $"BẾN XE MIỀN ĐÔNG · CHIỀU VỀ {hometown.ToUpperInvariant()}";
                if (objectiveDetailText != null)
                {
                    objectiveDetailText.text = !hasCheckedReturnTicket
                        ? "• Ghé Quầy Vé mái tôn xanh (giữa bãi) soát vé (có thể chào Vy & Anh Tuấn).\n• Sau đó tới Cổng 03 bên phải lên xe giường nằm!"
                        : $"• Vé đã sẵn sàng! Chào bạn bè (tùy chọn) rồi tới Cổng 03 lên xe về {hometown}!";
                }
                if (arrivalBoxBeacon != null) arrivalBoxBeacon.SetActive(false);
                if (ticketBeacon != null) ticketBeacon.SetActive(!hasCheckedReturnTicket);
                if (coachBoardBeacon != null) coachBoardBeacon.SetActive(hasCheckedReturnTicket);
            }
        }

        void RefreshPromptBanner()
        {
            if (promptBannerRoot == null || promptBannerText == null || interactionDetector == null) return;
            var cur = interactionDetector.CurrentTarget;
            if (cur == null || !cur.CanInteract || (cur is MonoBehaviour mb && !mb.gameObject.activeInHierarchy))
            {
                if (promptBannerRoot.activeSelf) promptBannerRoot.SetActive(false);
                return;
            }
            if (!promptBannerRoot.activeSelf) promptBannerRoot.SetActive(true);
            promptBannerText.text = InteractionDetector.DisplayLabel(cur.PromptLabel);
        }

        void PlayCoachMusic()
        {
            var clip = Resources.Load<AudioClip>("Audio/Hometown/coach_bolero");
            if (clip == null) return;
            if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = clip;
            musicSource.loop = true;
            musicSource.volume = 0.72f * Audio.AudioDirector.MusicVolume;
            musicSource.Play();
        }

        void SetFadeAlpha(float a)
        {
            if (fadeCurtainImg == null) return;
            var c = fadeCurtainImg.color;
            fadeCurtainImg.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
            fadeCurtainImg.gameObject.SetActive(a > 0.005f);
        }

        void ShowToast(string msg)
        {
            if (toastRoot == null || toastText == null) return;
            toastText.text = msg;
            toastRoot.SetActive(true);
            toastTimer = 4.5f;
        }

        static SaveSlotData EnsureSlotForStandalonePlay()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null) return slot;
            var demo = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Nguyễn Văn An",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            demo.currentAreaId = GameIds.SCENE_BUS_TERMINAL;
            GameSession.Instance.LoadSlot(demo);
            return demo;
        }
    }
}
