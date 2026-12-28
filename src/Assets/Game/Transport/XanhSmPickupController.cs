using System;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Transport
{
    /// <summary>
    /// Reusable controller for calling Anh Tý's Xanh SM electric scooter in both directions:
    /// - Scene_BusTerminal (Arrival): drives Left -> Right (-25.5 -> -2.6), takes player to Scene_DormStreet.
    /// - Scene_DormStreet (Departure): drives Right -> Left (+26.5 -> +16.2), takes player to Scene_BusTerminal (DepartureHome).
    /// Handles: player world-space thinking bubble (dismissed ONLY when phone opens), smooth motorbike arrival,
    /// 2-expression Anh Tý dialogue modal (grin sunglasses <-> rosy whistle), and launching XanhSmCutscenePlayer.
    /// </summary>
    public sealed class XanhSmPickupController : MonoBehaviour
    {
        public static XanhSmPickupController ActiveInstance { get; private set; }

        [Header("Route Configuration")]
        [SerializeField] XanhSmRideMode rideMode = XanhSmRideMode.BusTerminalToDorm;
        [SerializeField] string targetSceneName = GameIds.SCENE_DORM_STREET;
        [SerializeField] float pickupZoneMinX = -7.5f;
        [SerializeField] float pickupZoneMaxX = 2.5f;
        [SerializeField] float pickupZoneMinY = -3.8f;
        [SerializeField] float pickupZoneMaxY = 2.4f;
        [SerializeField] float driverSpawnX = -25.5f;
        [SerializeField] float driverStopX = -2.6f;
        [SerializeField] float driverRoadY = -4.35f;
        [SerializeField] float driveDurationSec = 3.2f;

        [Header("Scene Links")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] PhoneOverlayUI phoneOverlay;
        [SerializeField] XanhSmCutscenePlayer cutscenePlayer;

        [Header("Player Thinking Bubble")]
        [SerializeField] Transform playerBubbleRoot;
        [SerializeField] TextMeshPro playerBubbleText;
        [SerializeField] AutoSizeSpeechBubble2D playerBubbleAuto;
        [SerializeField] string thinkingBubblePrompt = "Mở điện thoại [P]\nđặt Xanh SM thôi!";

        [Header("Driver Scooter Rig")]
        [SerializeField] Transform driverRigRoot;
        [SerializeField] Transform driverChassisRoot;
        [SerializeField] Transform driverRearWheel;
        [SerializeField] Transform driverFrontWheel;
        [SerializeField] SpriteRenderer driverBodySr;
        [SerializeField] Sprite driverRide0;
        [SerializeField] Sprite driverRide1;
        [SerializeField] GameObject turnSignalGlow;
        [SerializeField] GameObject arrivalBeacon;
        [SerializeField] XanhSmDriverInteractable driverInteractable;

        [Header("2-Expression Dialogue Modal")]
        [SerializeField] GameObject dialogueModalRoot;
        [SerializeField] Image dialoguePortraitImg;
        [SerializeField] Sprite portraitGrinSp;
        [SerializeField] Sprite portraitWhistleSp;
        [SerializeField] TextMeshProUGUI dialogueSpeakerText;
        [SerializeField] TextMeshProUGUI dialogueBodyText;
        [SerializeField] Button dialogueNextButton;
        [SerializeField] TextMeshProUGUI dialogueNextLabel;

        Func<bool> externalEligibilityCheck;
        Func<string> externalBlockedReasonProvider;

        bool bubbleDismissedByPhone;
        bool isDriverEnRoute;
        bool isDriverWaiting;
        float driveElapsed;
        float lastDriverX;
        float rideAnimTimer;
        int rideFrame;

        bool isDialogueOpen;
        int dialogueOpenedFrame = -1;
        int dialogueIdx;
        XanhSmDialogueBeat[] dialogueBeats;

        public XanhSmRideMode RideMode => rideMode;
        public bool IsDriverEnRoute => isDriverEnRoute;
        public bool IsDriverWaitingForPlayer => isDriverWaiting;
        public bool IsThinkingBubbleVisible => playerBubbleRoot != null && playerBubbleRoot.gameObject.activeSelf;
        public AutoSizeSpeechBubble2D PlayerBubbleAuto => playerBubbleAuto;
        public bool IsDialogueOpen => isDialogueOpen;
        public Transform DriverRigTransform => driverRigRoot;
        public float DriverSpawnX => driverSpawnX;
        public float DriverStopX => driverStopX;
        public XanhSmCutscenePlayer CutscenePlayer => cutscenePlayer;

        public string PickupDisplayName => rideMode == XanhSmRideMode.BusTerminalToDorm
            ? "Bến xe Miền Đông"
            : "Xóm trọ Thủ Đức (P.204)";

        public string DestinationDisplayName => rideMode == XanhSmRideMode.BusTerminalToDorm
            ? "Xóm trọ Thủ Đức"
            : "Bến xe Miền Đông";

        public int FareCoins => rideMode == XanhSmRideMode.BusTerminalToDorm ? 0 : 15;

        public string FareDisplayText => rideMode == XanhSmRideMode.BusTerminalToDorm
            ? "Cước phí: Miễn phí (Tân sinh viên)"
            : "Cước phí: 15 Xu (Giảm 0 Xu nếu thiếu)";

        public bool IsEligibleForRide
        {
            get
            {
                if (externalEligibilityCheck != null)
                    return externalEligibilityCheck();
                if (rideMode == XanhSmRideMode.DormToBusTerminal)
                {
                    var slot = GameSession.Instance.CurrentSlot;
                    return slot != null && slot.isReadyToGoHome;
                }
                return true;
            }
        }

        public bool IsPlayerInPickupZone
        {
            get
            {
                if (player == null) return false;
                Vector3 p = player.transform.position;
                return p.x >= pickupZoneMinX && p.x <= pickupZoneMaxX
                    && p.y >= pickupZoneMinY && p.y <= pickupZoneMaxY;
            }
        }

        public bool CanBookRideNow => IsEligibleForRide && !isDriverEnRoute && !isDriverWaiting;

        public string BlockedReasonText
        {
            get
            {
                if (externalBlockedReasonProvider != null)
                {
                    string custom = externalBlockedReasonProvider();
                    if (!string.IsNullOrEmpty(custom)) return custom;
                }
                return rideMode == XanhSmRideMode.BusTerminalToDorm
                    ? "Hãy tới cạnh hông xe khách đỏ lấy Thùng xốp trước, rồi ra khu Điểm đón Xanh SM đặt xe nha!"
                    : "Hãy hoàn tất dọn đồ vào Vali tại Phòng trọ P.204 trước khi đặt Xanh SM ra Bến xe về quê!";
            }
        }

        public void SetEligibilityGate(Func<bool> check, Func<string> blockedReason = null)
        {
            externalEligibilityCheck = check;
            externalBlockedReasonProvider = blockedReason;
        }

        public void WireReferences(
            XanhSmRideMode mode, string destScene,
            float zoneMinX, float zoneMaxX, float zoneMinY, float zoneMaxY,
            float spawnX, float stopX, float roadY,
            PlayerExplorer explorer, PhoneOverlayUI phone, XanhSmCutscenePlayer cutscene,
            Transform bubbleRoot, TextMeshPro bubbleTxt, AutoSizeSpeechBubble2D bubbleAuto, string bubblePrompt,
            Transform rigRoot, Transform chassisRoot, Transform rWheel, Transform fWheel,
            SpriteRenderer drvSr, Sprite drv0, Sprite drv1, GameObject signalGlow, GameObject beaconObj,
            XanhSmDriverInteractable interactable,
            GameObject dlgRoot, Image dlgPortrait, Sprite grinSp, Sprite whistleSp,
            TextMeshProUGUI dlgSpeaker, TextMeshProUGUI dlgBody, Button dlgNextBtn, TextMeshProUGUI dlgNextLbl)
        {
            rideMode = mode;
            targetSceneName = destScene;
            pickupZoneMinX = zoneMinX;
            pickupZoneMaxX = zoneMaxX;
            pickupZoneMinY = zoneMinY;
            pickupZoneMaxY = zoneMaxY;
            driverSpawnX = spawnX;
            driverStopX = stopX;
            driverRoadY = roadY;
            player = explorer;
            phoneOverlay = phone;
            cutscenePlayer = cutscene;
            playerBubbleRoot = bubbleRoot;
            playerBubbleText = bubbleTxt;
            playerBubbleAuto = bubbleAuto;
            thinkingBubblePrompt = bubblePrompt;
            driverRigRoot = rigRoot;
            driverChassisRoot = chassisRoot;
            driverRearWheel = rWheel;
            driverFrontWheel = fWheel;
            driverBodySr = drvSr;
            driverRide0 = drv0;
            driverRide1 = drv1;
            turnSignalGlow = signalGlow;
            arrivalBeacon = beaconObj;
            driverInteractable = interactable;
            dialogueModalRoot = dlgRoot;
            dialoguePortraitImg = dlgPortrait;
            portraitGrinSp = grinSp;
            portraitWhistleSp = whistleSp;
            dialogueSpeakerText = dlgSpeaker;
            dialogueBodyText = dlgBody;
            dialogueNextButton = dlgNextBtn;
            dialogueNextLabel = dlgNextLbl;
        }

        void OnEnable()
        {
            ActiveInstance = this;
            if (phoneOverlay != null)
                phoneOverlay.OnPhoneOpened += HandlePhoneOpened;
        }

        void OnDisable()
        {
            if (ActiveInstance == this) ActiveInstance = null;
            if (phoneOverlay != null)
                phoneOverlay.OnPhoneOpened -= HandlePhoneOpened;
        }

        void Awake()
        {
            if (dialogueNextButton != null)
                dialogueNextButton.onClick.AddListener(AdvanceDialogue);
            if (dialogueModalRoot != null)
                dialogueModalRoot.SetActive(false);
            if (driverRigRoot != null)
                driverRigRoot.gameObject.SetActive(false);
            if (playerBubbleRoot != null)
                playerBubbleRoot.gameObject.SetActive(false);
            if (arrivalBeacon != null)
                arrivalBeacon.SetActive(false);
            if (playerBubbleAuto != null && !string.IsNullOrEmpty(thinkingBubblePrompt))
                playerBubbleAuto.SetText(thinkingBubblePrompt);
            else if (playerBubbleText != null && !string.IsNullOrEmpty(thinkingBubblePrompt))
                playerBubbleText.text = thinkingBubblePrompt;
        }

        public void ForceShowThinkingBubbleForTesting()
        {
            bubbleDismissedByPhone = false;
            isDriverEnRoute = false;
            isDriverWaiting = false;
            UpdateThinkingBubbleAndBadge();
            if (playerBubbleAuto != null) playerBubbleAuto.RefreshLayout();
        }

        void HandlePhoneOpened()
        {
            if (IsThinkingBubbleVisible || IsEligibleForRide)
            {
                bubbleDismissedByPhone = true;
                if (playerBubbleRoot != null)
                    playerBubbleRoot.gameObject.SetActive(false);
            }
        }

        public void ResetBubbleForTesting()
        {
            bubbleDismissedByPhone = false;
        }

        public void DispatchDriver()
        {
            if (isDriverEnRoute || isDriverWaiting) return;
            bubbleDismissedByPhone = true;
            if (playerBubbleRoot != null) playerBubbleRoot.gameObject.SetActive(false);
            if (phoneOverlay != null) phoneOverlay.SetXanhSmBadge(false);

            isDriverEnRoute = true;
            isDriverWaiting = false;
            driveElapsed = 0f;
            lastDriverX = driverSpawnX;

            if (driverRigRoot != null)
            {
                float dirX = driverStopX >= driverSpawnX ? 1f : -1f;
                Vector3 ls = driverRigRoot.localScale;
                float absX = Mathf.Abs(ls.x) > 0.01f ? Mathf.Abs(ls.x) : 1f;
                driverRigRoot.localScale = new Vector3(dirX * absX, ls.y, 1f);
                driverRigRoot.position = new Vector3(driverSpawnX, driverRoadY, 0f);
                driverRigRoot.gameObject.SetActive(true);
                if (arrivalBeacon != null)
                {
                    Vector3 bs = arrivalBeacon.transform.localScale;
                    arrivalBeacon.transform.localScale = new Vector3(Mathf.Abs(bs.x) * dirX, bs.y, bs.z);
                }
            }

            if (arrivalBeacon != null) arrivalBeacon.SetActive(false);
            if (turnSignalGlow != null) turnSignalGlow.SetActive(false);

            var det = FindAnyObjectByType<InteractionDetector>();
            det?.RefreshRegistry();
        }

        public void ForceArriveDriverForTesting()
        {
            if (!isDriverEnRoute && !isDriverWaiting) DispatchDriver();
            driveElapsed = driveDurationSec;
            CompleteDriverArrival();
        }

        public void OnPlayerInteractWithDriver()
        {
            if (!isDriverWaiting || isDialogueOpen) return;
            if (cutscenePlayer != null && cutscenePlayer.IsPlaying) return;

            var slot = GameSession.Instance.CurrentSlot;
            string hometown = GameIds.HometownDisplayName(slot != null ? slot.profile.hometown : HometownId.BinhDinh);

            if (rideMode == XanhSmRideMode.BusTerminalToDorm)
            {
                dialogueBeats = new[]
                {
                    new XanhSmDialogueBeat(
                        "Anh Tý · Xanh SM",
                        "\"Hú hú! Tân sinh viên đặt Xanh SM đúng hông em? Lên xe anh chở cái vèo về Thủ Đức — thùng xốp để gác trước anh kẹp chân cho, tay lái hạng A+ không rung lấy một cọng rau!\"",
                        useWhistlePortrait: false),
                    new XanhSmDialogueBeat(
                        "Anh Tý · Xanh SM",
                        $"\"Từ {hometown} vô KHTN luôn ha! Vô đó nhớ né kèo rớt Giải tích với coi chừng mấy em gái căng-tin hớp hồn nha~ Ngồi chắc vô anh kéo ga nè!\"",
                        useWhistlePortrait: true)
                };
            }
            else
            {
                dialogueBeats = new[]
                {
                    new XanhSmDialogueBeat(
                        "Anh Tý · Xanh SM",
                        "\"Ủa cái đứa hồi đầu năm ôm thùng xốp ngơ ngác ngoài Bến xe đây hả? Nay thi xong Học kỳ 1 kéo vali bự chà bá luôn dữ thần!\"",
                        useWhistlePortrait: false),
                    new XanhSmDialogueBeat(
                        "Anh Tý · Xanh SM",
                        $"\"Ê về {hometown} ăn Tết có đặc sản hay kèo mai mối gì cho anh tài xế ruột hông đó? Haha giỡn thôi, lên xe anh đóng thẳng ra Cổng 03 kẻo lỡ chuyến xe giường nằm, nhớ chấm 5 sao nha!\"",
                        useWhistlePortrait: true)
                };
            }

            isDialogueOpen = true;
            dialogueIdx = 0;
            dialogueOpenedFrame = Time.frameCount;
            InputContextManager.SetContext(InputContext.Dialogue);

            if (dialogueModalRoot != null)
            {
                UiModal.BringToFront(dialogueModalRoot);
                dialogueModalRoot.SetActive(true);
            }
            RefreshDialogueUi();
        }

        public void AdvanceDialogue()
        {
            if (!isDialogueOpen) return;
            dialogueIdx++;
            if (dialogueBeats == null || dialogueIdx >= dialogueBeats.Length)
            {
                isDialogueOpen = false;
                if (dialogueModalRoot != null) dialogueModalRoot.SetActive(false);
                StartCutsceneRide();
                return;
            }
            RefreshDialogueUi();
        }

        void RefreshDialogueUi()
        {
            if (dialogueBeats == null || dialogueIdx < 0 || dialogueIdx >= dialogueBeats.Length) return;
            var beat = dialogueBeats[dialogueIdx];
            if (dialogueSpeakerText != null) dialogueSpeakerText.text = beat.speaker;
            if (dialogueBodyText != null) dialogueBodyText.text = beat.line;
            if (dialoguePortraitImg != null)
                dialoguePortraitImg.sprite = beat.useWhistlePortrait && portraitWhistleSp != null
                    ? portraitWhistleSp
                    : portraitGrinSp;
            if (dialogueNextLabel != null)
                dialogueNextLabel.text = dialogueIdx >= dialogueBeats.Length - 1
                    ? "Lên xe ngay [E / Space]"
                    : "Tiếp tục [E / Space]";
        }

        void StartCutsceneRide()
        {
            if (cutscenePlayer != null)
            {
                if (driverRigRoot != null) driverRigRoot.gameObject.SetActive(false);
                cutscenePlayer.Play(rideMode, targetSceneName);
            }
            else
            {
                InputContextManager.ResetToExploration();
            }
        }

        void Update()
        {
            if (cutscenePlayer != null && cutscenePlayer.IsPlaying)
                return;

            if (isDialogueOpen)
            {
                if (Time.frameCount != dialogueOpenedFrame &&
                    (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                {
                    AdvanceDialogue();
                }
                return;
            }

            UpdateThinkingBubbleAndBadge();
            UpdateDriverDriveIn(Time.deltaTime);
        }

        void UpdateThinkingBubbleAndBadge()
        {
            bool eligible = IsEligibleForRide;
            bool inZone = IsPlayerInPickupZone;
            bool shouldBadge = eligible && !isDriverEnRoute && !isDriverWaiting;

            if (phoneOverlay != null)
                phoneOverlay.SetXanhSmBadge(shouldBadge);

            if (playerBubbleRoot != null && player != null)
            {
                bool showBubble = eligible && inZone && !bubbleDismissedByPhone && !isDriverEnRoute && !isDriverWaiting;
                if (playerBubbleRoot.gameObject.activeSelf != showBubble)
                    playerBubbleRoot.gameObject.SetActive(showBubble);
                if (showBubble)
                {
                    if (playerBubbleRoot.gameObject.activeSelf && playerBubbleAuto != null)
                        playerBubbleAuto.SetText(thinkingBubblePrompt);
                    float bob = Mathf.Sin(Time.time * 3.2f) * 0.05f;
                    playerBubbleRoot.position = player.transform.position + new Vector3(0f, 2.02f + bob, 0f);
                }
            }
        }

        void UpdateDriverDriveIn(float dt)
        {
            if (isDriverEnRoute && driverRigRoot != null)
            {
                driveElapsed += dt;
                float u = Mathf.Clamp01(driveElapsed / Mathf.Max(0.25f, driveDurationSec));
                // Smooth cubic ease-out deceleration as Anh Tý pulls up to the curb
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                float curX = Mathf.Lerp(driverSpawnX, driverStopX, eased);
                float dx = curX - lastDriverX;
                lastDriverX = curX;

                driverRigRoot.position = new Vector3(curX, driverRoadY, 0f);

                float wheelDelta = -(Mathf.Abs(dx) / 0.32f) * Mathf.Rad2Deg;
                if (driverRearWheel != null) driverRearWheel.Rotate(0f, 0f, wheelDelta);
                if (driverFrontWheel != null) driverFrontWheel.Rotate(0f, 0f, wheelDelta);

                if (driverChassisRoot != null)
                    driverChassisRoot.localPosition = new Vector3(0f, Mathf.Sin(driveElapsed * 18f) * 0.02f * (1f - u), 0f);

                // Blink amber turn signal as he slows down near pickup curb
                if (turnSignalGlow != null)
                    turnSignalGlow.SetActive(u >= 0.55f && (Mathf.FloorToInt(driveElapsed * 6f) % 2 == 0));

                rideAnimTimer += dt;
                if (rideAnimTimer >= 0.16f)
                {
                    rideAnimTimer = 0f;
                    rideFrame = 1 - rideFrame;
                    if (driverBodySr != null && driverRide0 != null && driverRide1 != null)
                        driverBodySr.sprite = rideFrame == 0 ? driverRide0 : driverRide1;
                }

                if (u >= 1f)
                    CompleteDriverArrival();
            }
            else if (isDriverWaiting && driverChassisRoot != null)
            {
                // Subtle idle hum while Anh Tý waits with hazard/turn signal blinking
                driverChassisRoot.localPosition = new Vector3(0f, Mathf.Sin(Time.time * 5.5f) * 0.008f, 0f);
                if (turnSignalGlow != null)
                    turnSignalGlow.SetActive(Mathf.FloorToInt(Time.time * 2.5f) % 2 == 0);
            }
        }

        void CompleteDriverArrival()
        {
            isDriverEnRoute = false;
            isDriverWaiting = true;
            if (driverRigRoot != null)
                driverRigRoot.position = new Vector3(driverStopX, driverRoadY, 0f);
            if (driverBodySr != null && driverRide0 != null)
                driverBodySr.sprite = driverRide0;
            if (arrivalBeacon != null)
                arrivalBeacon.SetActive(true);
            var det = FindAnyObjectByType<InteractionDetector>();
            det?.RefreshRegistry();
        }
    }
}
