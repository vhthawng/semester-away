using System;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Story;
using HocKyDauTien.Game.Transport;
using HocKyDauTien.Game.UI.Survival;
using TMPro;
using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>
    /// Orchestrates Scene_DormStreet.unity (Phase 1 Prologue + Dorm Street Exterior + Personal Dorm Room P.204):
    /// - Activates Survival Core (PlayerStatsManager, DayCycleManager, PlayerExplorer 8-dir FSM).
    /// - Drives night-time streetlamp & bedside lamp glow halos.
    /// - Manages Prologue hometown styrofoam box, Landlady key unlock, Sleep modal, VinBus 08 modal,
    ///   Saigon drink kiosk Sanity recovery, and MVP 6-Minigame Quick-Launch hub.
    /// </summary>
    public sealed class DormStreetController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] Camera mainCamera;
        [SerializeField] DialogueRunner dialogueRunner;
        [SerializeField] PhoneOverlayUI phoneOverlay;
        [SerializeField] SurvivalHudUI survivalHud;
        [SerializeField] NpcInteractable landladyNpc;
        [SerializeField] GameObject[] nightGlowObjects;
        [SerializeField] GameObject groundBackpackObj;
        [SerializeField] GameObject groundBoxObj;
        [SerializeField] GameObject roomPlacedBoxObj;
        [SerializeField] Sprite bpDownSprite;
        [SerializeField] Sprite bpUpSprite;
        [SerializeField] Sprite bpSideSprite;
        [SerializeField] Sprite boxDownSprite;
        [SerializeField] Sprite boxUpSprite;
        [SerializeField] Sprite boxSideSprite;

        [Header("Objective Banner")]
        [SerializeField] TextMeshProUGUI objectiveTitleText;
        [SerializeField] TextMeshProUGUI objectiveDetailText;

        [Header("Sleep Modal")]
        [SerializeField] GameObject sleepModalRoot;
        [SerializeField] TextMeshProUGUI sleepInfoText;
        [SerializeField] Button btnNapNextShift;
        [SerializeField] Button btnSleepMorning;
        [SerializeField] Button btnCloseSleep;

        [Header("VinBus 08 Modal")]
        [SerializeField] GameObject busModalRoot;
        [SerializeField] TextMeshProUGUI busInfoText;
        [SerializeField] Button btnRideToCampus;
        [SerializeField] TextMeshProUGUI rideToCampusLabel;
        [SerializeField] Button btnStartQ7BusChase;
        [SerializeField] Button btnCloseBus;

        [Header("MVP 6-Minigame Practice Modal")]
        [SerializeField] GameObject practiceModalRoot;
        [SerializeField] Button[] practiceQuestButtons;
        [SerializeField] TextMeshProUGUI[] practiceQuestLabels;
        [SerializeField] Button btnClosePractice;

        [Header("Home Storage, Fridge & Kitchen Modals")]
        [SerializeField] GameObject deskStoredBackpackObj;
        [SerializeField] GameObject fridgeModalRoot;
        [SerializeField] TextMeshProUGUI fridgeInfoText;
        [SerializeField] Button btnFridgeEatCold;
        [SerializeField] Button btnCloseFridge;
        [SerializeField] GameObject kitchenModalRoot;
        [SerializeField] TextMeshProUGUI kitchenInfoText;
        [SerializeField] Button btnKitchenCookHomeMeal;
        [SerializeField] Button btnKitchenCookNoodle;
        [SerializeField] Button btnCloseKitchen;
        [SerializeField] DormKitchenModalUI kitchenModalUI;

        [Header("Zone Spawn Points")]
        [SerializeField] Vector3 prologueSpawnPos = new Vector3(-18.5f, -1.6f, 0f);
        [SerializeField] Vector3 dormExteriorDoorPos = new Vector3(16.5f, -1.2f, 0f);
        [SerializeField] Vector3 dormInteriorSpawnPos = new Vector3(120.0f, -3.2f, 0f);

        static readonly string[] PersonAQuestIds =
        {
            GameIds.RQ_01, GameIds.RQ_02, GameIds.RQ_03, GameIds.RQ_04, GameIds.RQ_07, GameIds.RQ_08
        };

        static readonly string[] PersonAQuestNames =
        {
            "Q1 · Học bài Thư viện (+80 Xu, +25 Kiến thức)",
            "Q2 · Tập thể dục Công viên (+70 Xu, +5 Max Thể lực)",
            "Q3 · Nghe giảng QTE 4 làn (+80 Xu, +30 Kiến thức)",
            "Q4 · Đăng ký Tín chỉ Kéo co F5 (+120 Xu)",
            "Q7 · Đón xe buýt giờ chót (+90 Xu, Mở Fast-Travel)",
            "Q8 · Dọn phòng & Đổ rác Ban công (+60 Xu, +30 Tinh thần)"
        };

        DormStreetZone currentZone = DormStreetZone.ExteriorStreet;
        bool prologueBonusGranted;
        bool wearingBackpack;
        bool carryingStyrofoamBox;

        public event Action<string> OnMinigameRequested;

        public DormStreetZone CurrentZone => currentZone;
        public bool IsWearingBackpack => wearingBackpack;
        public bool IsCarryingStyrofoamBox => carryingStyrofoamBox;
        public bool IsSleepModalOpen => sleepModalRoot != null && sleepModalRoot.activeSelf;
        public bool IsBusModalOpen => busModalRoot != null && busModalRoot.activeSelf;
        public bool IsPracticeModalOpen => practiceModalRoot != null && practiceModalRoot.activeSelf;
        public bool IsFridgeModalOpen => fridgeModalRoot != null && fridgeModalRoot.activeSelf;
        public bool IsKitchenModalOpen => kitchenModalRoot != null && kitchenModalRoot.activeSelf;
        public string CurrentObjectiveTitle => objectiveTitleText != null ? objectiveTitleText.text : "";
        public string CurrentObjectiveDetail => objectiveDetailText != null ? objectiveDetailText.text : "";
        public Vector3 BackpackWorldPos => groundBackpackObj != null ? groundBackpackObj.transform.position : Vector3.zero;
        public Vector3 StyrofoamBoxWorldPos => groundBoxObj != null ? groundBoxObj.transform.position : Vector3.zero;

        public void WireReferences(
            PlayerExplorer explorer, Camera cam, DialogueRunner runner, PhoneOverlayUI phone,
            SurvivalHudUI hud, NpcInteractable landlady, GameObject[] nightGlows,
            TextMeshProUGUI objTitle, TextMeshProUGUI objDetail,
            GameObject sleepRoot, TextMeshProUGUI sleepInfo, Button napBtn, Button morningBtn, Button closeSleepBtn,
            GameObject busRoot, TextMeshProUGUI busInfo, Button campusBtn, TextMeshProUGUI campusLbl, Button q7Btn, Button closeBusBtn,
            GameObject practiceRoot, Button[] practiceBtns, TextMeshProUGUI[] practiceLbls, Button closePracticeBtn)
        {
            player = explorer;
            mainCamera = cam;
            dialogueRunner = runner;
            phoneOverlay = phone;
            survivalHud = hud;
            landladyNpc = landlady;
            nightGlowObjects = nightGlows;
            objectiveTitleText = objTitle;
            objectiveDetailText = objDetail;
            sleepModalRoot = sleepRoot;
            sleepInfoText = sleepInfo;
            btnNapNextShift = napBtn;
            btnSleepMorning = morningBtn;
            btnCloseSleep = closeSleepBtn;
            busModalRoot = busRoot;
            busInfoText = busInfo;
            btnRideToCampus = campusBtn;
            rideToCampusLabel = campusLbl;
            btnStartQ7BusChase = q7Btn;
            btnCloseBus = closeBusBtn;
            practiceModalRoot = practiceRoot;
            practiceQuestButtons = practiceBtns;
            practiceQuestLabels = practiceLbls;
            btnClosePractice = closePracticeBtn;
        }

        public void WireHomeUtilityReferences(
            GameObject deskBackpack,
            GameObject fridgeRoot, TextMeshProUGUI fridgeInfo, Button eatColdBtn, Button closeFridgeBtn,
            GameObject kitchenRoot, TextMeshProUGUI kitchenInfo, Button cookHomeBtn, Button cookNoodleBtn, Button closeKitchenBtn)
        {
            deskStoredBackpackObj = deskBackpack;
            fridgeModalRoot = fridgeRoot;
            fridgeInfoText = fridgeInfo;
            btnFridgeEatCold = eatColdBtn;
            btnCloseFridge = closeFridgeBtn;
            kitchenModalRoot = kitchenRoot;
            kitchenInfoText = kitchenInfo;
            btnKitchenCookHomeMeal = cookHomeBtn;
            btnKitchenCookNoodle = cookNoodleBtn;
            btnCloseKitchen = closeKitchenBtn;
            kitchenModalUI = kitchenRoot != null ? kitchenRoot.GetComponent<DormKitchenModalUI>() : null;
        }

        void Awake()
        {
            if (btnNapNextShift != null) btnNapNextShift.onClick.AddListener(HandleNapNextShift);
            if (btnSleepMorning != null) btnSleepMorning.onClick.AddListener(HandleSleepMorning);
            if (btnCloseSleep != null) btnCloseSleep.onClick.AddListener(CloseAllModals);

            if (btnRideToCampus != null) btnRideToCampus.onClick.AddListener(HandleRideVinBusToCampus);
            if (btnStartQ7BusChase != null) btnStartQ7BusChase.onClick.AddListener(() => { CloseAllModals(); RequestMinigame(GameIds.RQ_07); });
            if (btnCloseBus != null) btnCloseBus.onClick.AddListener(CloseAllModals);

            if (btnClosePractice != null) btnClosePractice.onClick.AddListener(CloseAllModals);
            if (practiceQuestButtons != null)
            {
                for (int i = 0; i < practiceQuestButtons.Length && i < PersonAQuestIds.Length; i++)
                {
                    string qid = PersonAQuestIds[i];
                    if (practiceQuestButtons[i] != null)
                        practiceQuestButtons[i].onClick.AddListener(() => { CloseAllModals(); RequestMinigame(qid); });
                }
            }

            if (btnFridgeEatCold != null) btnFridgeEatCold.onClick.AddListener(HandleFridgeEatCold);
            if (btnCloseFridge != null) btnCloseFridge.onClick.AddListener(CloseAllModals);

            if (btnKitchenCookHomeMeal != null) btnKitchenCookHomeMeal.onClick.AddListener(HandleKitchenCookHomeMeal);
            if (btnKitchenCookNoodle != null) btnKitchenCookNoodle.onClick.AddListener(HandleKitchenCookNoodle);
            if (btnCloseKitchen != null) btnCloseKitchen.onClick.AddListener(CloseAllModals);

            UiModal.CloseOnBackdrop(sleepModalRoot, CloseAllModals);
            UiModal.CloseOnBackdrop(busModalRoot, CloseAllModals);
            UiModal.CloseOnBackdrop(practiceModalRoot, CloseAllModals);
            UiModal.CloseOnBackdrop(fridgeModalRoot, CloseAllModals);
            UiModal.CloseOnBackdrop(kitchenModalRoot, CloseAllModals);
            if (sleepModalRoot != null) sleepModalRoot.SetActive(false);
            if (busModalRoot != null) busModalRoot.SetActive(false);
            if (practiceModalRoot != null) practiceModalRoot.SetActive(false);
            if (fridgeModalRoot != null) fridgeModalRoot.SetActive(false);
            if (kitchenModalRoot != null) kitchenModalRoot.SetActive(false);
        }

        void OnEnable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted += HandleDialogueCompleted;
            GameEventManager.OnShiftChanged += HandleShiftChanged;
            GameEventManager.OnCurfewChanged += HandleCurfewChanged;
            GameEventManager.OnDayAdvanced += HandleDayAdvanced;
            GameEventManager.OnFoodBoxDelivered += HandleFoodBoxDelivered;
            GameEventManager.OnFinalExamStateChanged += RefreshObjectiveBanner;
            StoryObjectiveOverride.Changed += RefreshObjectiveBanner;
        }

        void OnDisable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted -= HandleDialogueCompleted;
            GameEventManager.OnShiftChanged -= HandleShiftChanged;
            GameEventManager.OnCurfewChanged -= HandleCurfewChanged;
            GameEventManager.OnDayAdvanced -= HandleDayAdvanced;
            GameEventManager.OnFoodBoxDelivered -= HandleFoodBoxDelivered;
            GameEventManager.OnFinalExamStateChanged -= RefreshObjectiveBanner;
            StoryObjectiveOverride.Changed -= RefreshObjectiveBanner;
        }

        void Start()
        {
            EnsureActiveSessionForStandaloneRun();
            var stats = PlayerStatsManager.EnsureInstance();
            var cycle = DayCycleManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);

            if (player != null)
                player.SurvivalModeEnabled = true;

            var slot = GameSession.Instance.CurrentSlot;
            prologueBonusGranted = slot != null
                && (slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE)
                    || slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_BONUS));

            if (slot != null && slot.backpackStoredAtDesk)
            {
                wearingBackpack = false;
                if (groundBackpackObj != null) groundBackpackObj.SetActive(false);
                if (deskStoredBackpackObj != null) deskStoredBackpackObj.SetActive(true);
                player?.Visual?.SetWearingBackpack(false, null);
            }
            else if (prologueBonusGranted)
            {
                wearingBackpack = true;
                if (groundBackpackObj != null) groundBackpackObj.SetActive(false);
                if (deskStoredBackpackObj != null) deskStoredBackpackObj.SetActive(false);
                player?.Visual?.SetWearingBackpack(true, bpDownSprite, bpUpSprite, bpSideSprite);
            }
            else
            {
                if (deskStoredBackpackObj != null) deskStoredBackpackObj.SetActive(false);
            }

            bool showBoxOutside = slot == null || slot.pendingFoodBoxOutside;
            if (groundBoxObj != null) groundBoxObj.SetActive(showBoxOutside && !carryingStyrofoamBox);
            if (roomPlacedBoxObj != null) roomPlacedBoxObj.SetActive(false);

            if (slot != null && slot.safeSpawnId == "dorm_room_p204")
                TransitionToZone(DormStreetZone.DormRoomInterior, savePosition: false);
            else if (slot != null && slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
                TransitionToZone(DormStreetZone.ExteriorStreet, savePosition: false, spawnAtDormDoor: true);
            else
                TransitionToZone(DormStreetZone.ExteriorStreet, savePosition: false, spawnAtDormDoor: false);

            cycle.CheckAndDeliverPeriodicFoodBox();
            RefreshNightGlows(cycle.CurrentShift == DayShiftId.Night);
            RefreshLandladyState();
            RefreshObjectiveBanner();
            AttachCurfewBedBeacon();
            AttachFinalExamDeskBeacon();
            survivalHud?.RefreshAllFromManagers(instant: true);
            phoneOverlay?.RefreshUnreadBadgeFromSlot();
        }

        void AttachCurfewBedBeacon()
        {
            var bed = FindAnyObjectByType<DormBedInteractable>();
            if (bed == null || bed.GetComponent<WorldQuestBeacon>() != null) return;

            var sr = bed.GetComponent<SpriteRenderer>();
            float sy = Mathf.Abs(bed.transform.localScale.y) > 0.001f ? bed.transform.localScale.y : 1f;
            float localTopY = (sr != null && sr.sprite != null) ? sr.sprite.bounds.max.y : 1.4f;
            TMP_FontAsset beaconFont = sleepInfoText != null ? sleepInfoText.font : objectiveDetailText?.font;
            bed.gameObject.AddComponent<WorldQuestBeacon>()
                .ConfigureCurfewBeacon(new Vector3(0f, localTopY + (0.45f / sy), -0.05f), beaconFont, null);
        }

        void AttachFinalExamDeskBeacon()
        {
            var desk = FindAnyObjectByType<DormDeskInteractable>();
            if (desk == null) return;
            TMP_FontAsset beaconFont = sleepInfoText != null ? sleepInfoText.font : objectiveDetailText?.font;
            var bGo = new GameObject("FinalExamBeacon_DormDesk");
            bGo.transform.SetParent(desk.transform, false);
            bGo.AddComponent<WorldQuestBeacon>()
                .ConfigureFinalExamBeacon(WorldQuestBeacon.FinalExamBeaconKind.DormDesk, new Vector3(0f, 1.35f, -0.05f), beaconFont);
        }

        void Update()
        {
            if ((IsSleepModalOpen || IsBusModalOpen || IsPracticeModalOpen || IsFridgeModalOpen || IsKitchenModalOpen)
                && Time.frameCount != InputContextManager.LastChangedFrame
                && Input.GetKeyDown(KeyCode.Escape))
            {
                CloseAllModals();
            }

            if (IsPracticeModalOpen)
                RefreshPracticeBoardLabels();
        }

        void LateUpdate()
        {
            if (HocKyDauTien.Game.FinalExam.FinalExamStudyNightMinigame.IsCutscenePlaying ||
                HocKyDauTien.Game.FinalExam.FinalExamPackingMinigame.IsPackingActive)
                return;
            if (XanhSmPickupController.ActiveInstance?.CutscenePlayer != null &&
                XanhSmPickupController.ActiveInstance.CutscenePlayer.IsPlaying)
                return;
            SnapCameraToPlayer(instant: false);
        }

        void EnsureActiveSessionForStandaloneRun()
        {
            if (GameSession.Instance.CurrentSlot != null) return;
            var demo = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Tân sinh viên",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            demo.currentAreaId = GameIds.SCENE_DORM_STREET;
            demo.safeSpawnId = "ben_xe_mien_dong";
            GameSession.Instance.LoadSlot(demo);
        }

        public void TransitionToZone(DormStreetZone zone, bool savePosition = true, bool spawnAtDormDoor = true)
        {
            currentZone = zone;
            Vector3 target = zone == DormStreetZone.DormRoomInterior
                ? dormInteriorSpawnPos
                : (spawnAtDormDoor ? dormExteriorDoorPos : prologueSpawnPos);

            if (player != null)
            {
                player.transform.position = target;
                var rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }

            if (mainCamera != null)
            {
                mainCamera.backgroundColor = zone == DormStreetZone.DormRoomInterior
                    ? new Color(0.14f, 0.11f, 0.09f, 1f)
                    : new Color(0.28f, 0.36f, 0.28f, 1f);
            }

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && savePosition)
            {
                slot.currentAreaId = GameIds.SCENE_DORM_STREET;
                slot.safeSpawnId = zone == DormStreetZone.DormRoomInterior ? "dorm_room_p204" : "dorm_street_door";
                GameSession.Instance.SaveCurrentSlot();
            }

            SnapCameraToPlayer(instant: true);
            RefreshObjectiveBanner();
        }

        public void WireLuggageVisuals(GameObject groundBackpack, GameObject groundBox, GameObject roomBox,
            Sprite bpDown, Sprite bpUp, Sprite bpSide, Sprite boxDown, Sprite boxUp, Sprite boxSide)
        {
            groundBackpackObj = groundBackpack;
            groundBoxObj = groundBox;
            roomPlacedBoxObj = roomBox;
            bpDownSprite = bpDown;
            bpUpSprite = bpUp;
            bpSideSprite = bpSide;
            boxDownSprite = boxDown;
            boxUpSprite = boxUp;
            boxSideSprite = boxSide;
        }

        public void PickupBackpack()
        {
            wearingBackpack = true;
            if (groundBackpackObj != null) groundBackpackObj.SetActive(false);
            player?.Visual?.SetWearingBackpack(true, bpDownSprite, bpUpSprite, bpSideSprite);

            bool grantedNow = !prologueBonusGranted;
            if (grantedNow)
                GrantPrologueBonus();
            GameEventManager.RaiseSystemToast(
                grantedNow
                    ? "Đã đeo Balo tân sinh viên! (+50 Xu · giữ Shift để chạy nhanh)"
                    : "Đã đeo Balo tân sinh viên! (giữ Shift để chạy nhanh)",
                ToastSeverity.Positive);
            RefreshObjectiveBanner();
        }

        void GrantPrologueBonus()
        {
            if (prologueBonusGranted) return;
            prologueBonusGranted = true;
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && !slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_BONUS))
                slot.storyFlags.Add(GameIds.FLAG_PROLOGUE_BONUS);
            var stats = PlayerStatsManager.EnsureInstance();
            stats.AddCoins(50, "Tiền trợ cấp trong Balo");
            GameSession.Instance.SaveCurrentSlot();
            phoneOverlay?.NotifyNewMomMessage(autoOpenPhone: false);
        }

        public void PickupStyrofoamBox()
        {
            carryingStyrofoamBox = true;
            if (groundBoxObj != null) groundBoxObj.SetActive(false);
            player?.Visual?.SetCarryingStyrofoamBox(true, boxDownSprite, boxUpSprite, boxSideSprite);

            var slot = GameSession.Instance.CurrentSlot;
            bool isQng = slot != null && slot.profile.hometown == HometownId.QuangNgai;
            string path = isQng ? "Content/Dialogues/dorm_prologue_qng" : "Content/Dialogues/dorm_prologue_bd";
            dialogueRunner?.StartDialogueFromResource(path);
            RefreshObjectiveBanner();
        }

        public void PlaceStyrofoamBoxInDorm() => StoreFoodBoxInFridge();

        public void StoreFoodBoxInFridge()
        {
            if (!carryingStyrofoamBox) return;
            carryingStyrofoamBox = false;
            player?.Visual?.SetCarryingStyrofoamBox(false, null);
            if (roomPlacedBoxObj != null) roomPlacedBoxObj.SetActive(false);

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                slot.fridgeFoodServings += SaveSlotData.FoodBoxServingsPerDelivery;
                slot.pendingFoodBoxOutside = false;
                if (!slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE))
                    slot.storyFlags.Add(GameIds.FLAG_PROLOGUE_DONE);
            }
            GameSession.Instance.SaveCurrentSlot();
            GameEventManager.RaiseSystemToast(
                $"Đã cất Thùng đồ ăn quê vào Tủ lạnh mini (+{SaveSlotData.FoodBoxServingsPerDelivery} phần · Tổng: {slot?.fridgeFoodServings ?? 5} phần)!",
                ToastSeverity.Positive);
            RefreshObjectiveBanner();
        }

        public void StoreBackpackAtDesk()
        {
            if (!wearingBackpack) return;
            wearingBackpack = false;
            player?.Visual?.SetWearingBackpack(false, null);
            if (deskStoredBackpackObj != null) deskStoredBackpackObj.SetActive(true);

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
                slot.backpackStoredAtDesk = true;
            GameSession.Instance.SaveCurrentSlot();
            GameEventManager.RaiseSystemToast("Đã cất Balo tân sinh viên gọn gàng bên Bàn học!", ToastSeverity.Positive);
            RefreshObjectiveBanner();
        }

        public void OpenDeskGuide()
        {
            dialogueRunner?.StartDialogueFromResource("Content/Dialogues/dorm_desk_guide");
        }

        public void OpenFridgeModal()
        {
            RefreshFridgeModal();
            UiModal.BringToFront(fridgeModalRoot);
            if (fridgeModalRoot != null) fridgeModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        void RefreshFridgeModal()
        {
            var slot = GameSession.Instance.CurrentSlot;
            var cycle = DayCycleManager.EnsureInstance();
            var stats = PlayerStatsManager.EnsureInstance();
            int servings = slot != null ? slot.fridgeFoodServings : 0;
            int lastDelivery = slot != null ? Mathf.Max(1, slot.lastFoodBoxDeliveryDay) : 1;
            int daysUntilNext = Mathf.Max(0, SaveSlotData.FoodBoxResupplyIntervalDays - (cycle.DayIndex - lastDelivery));
            bool hasOutsideBox = slot != null && slot.pendingFoodBoxOutside;

            string deliveryLine = hasOutsideBox
                ? "<color=#B9F5A0><b>Có thùng đồ ăn mới ngoài cửa.</b></color>"
                : $"Mẹ gửi thùng mới sau <b>{daysUntilNext} ngày</b>.";

            if (fridgeInfoText != null)
            {
                fridgeInfoText.text =
                    $"Còn <b>{servings} phần</b> đồ quê.\n" +
                    deliveryLine;
            }
            if (btnFridgeEatCold != null)
                btnFridgeEatCold.interactable = servings > 0;
        }

        void HandleFridgeEatCold()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null || slot.fridgeFoodServings <= 0)
            {
                GameEventManager.RaiseSystemToast("Tủ lạnh đã hết đồ ăn quê rồi!", ToastSeverity.Warning);
                return;
            }

            slot.fridgeFoodServings--;
            var stats = PlayerStatsManager.EnsureInstance();
            stats.ModifyStamina(25f, "Đồ ăn quê tủ lạnh");
            stats.ModifySanity(20f, "Hương vị quê nhà");
            GameSession.Instance.SaveCurrentSlot();
            GameEventManager.RaiseSystemToast($"Đã dùng 1 phần đồ ăn quê (+25 Thể lực, +20 Tinh thần). Còn {slot.fridgeFoodServings} phần.", ToastSeverity.Positive);
            RefreshFridgeModal();
        }

        public void OpenKitchenModal()
        {
            var slot = GameSession.Instance.CurrentSlot;
            var stats = PlayerStatsManager.EnsureInstance();
            int servings = slot != null ? slot.fridgeFoodServings : 0;

            if (kitchenModalUI != null)
                kitchenModalUI.OnModalOpened(servings, stats);
            else
                RefreshKitchenModal();

            UiModal.BringToFront(kitchenModalRoot);
            if (kitchenModalRoot != null) kitchenModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        void RefreshKitchenModal(bool preserveCelebration = true)
        {
            var slot = GameSession.Instance.CurrentSlot;
            var stats = PlayerStatsManager.EnsureInstance();
            int servings = slot != null ? slot.fridgeFoodServings : 0;

            if (kitchenModalUI != null)
            {
                kitchenModalUI.RefreshState(servings, stats, preserveCelebration);
                return;
            }

            if (kitchenInfoText != null)
            {
                kitchenInfoText.text =
                    $"Nguyên liệu quê trong tủ lạnh: <b>{servings} phần</b>  ·  Xu hiện có: <b>{stats.Coins} Xu</b>\n" +
                    $"Thể lực: {Mathf.RoundToInt(stats.Stamina)}/{Mathf.RoundToInt(stats.MaxStamina)}  ·  Tinh thần: {Mathf.RoundToInt(stats.Sanity)}/{Mathf.RoundToInt(stats.MaxSanity)}\n\n" +
                    "• <b>Nấu bữa cơm quê nhà (tốn 1 phần tủ lạnh):</b> +65 Thể lực, +45 Tinh thần.\n" +
                    "• <b>Nấu mì trứng nhanh (10 Xu):</b> +35 Thể lực, +15 Tinh thần.";
            }
            if (btnKitchenCookHomeMeal != null)
                btnKitchenCookHomeMeal.interactable = servings > 0;
            if (btnKitchenCookNoodle != null)
                btnKitchenCookNoodle.interactable = stats.Coins >= 10;
        }

        void HandleKitchenCookHomeMeal()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null || slot.fridgeFoodServings <= 0)
            {
                GameEventManager.RaiseSystemToast("Tủ lạnh hết đồ quê để nấu — hãy đợi thùng mới hoặc nấu mì nhé!", ToastSeverity.Warning);
                return;
            }

            slot.fridgeFoodServings--;
            var stats = PlayerStatsManager.EnsureInstance();
            stats.ModifyStamina(65f, "Nấu cơm quê tại nhà");
            stats.ModifySanity(45f, "Cơm nóng vị mẹ nấu");
            GameSession.Instance.SaveCurrentSlot();
            GameEventManager.RaiseSystemToast($"Nấu xong bữa cơm quê nóng hổi! (+65 Thể lực, +45 Tinh thần). Còn {slot.fridgeFoodServings} phần.", ToastSeverity.Positive);
            RefreshKitchenModal(preserveCelebration: false);
            kitchenModalUI?.PlayCookCelebration(DormKitchenModalUI.RecipeKind.HomeMeal);
        }

        void HandleKitchenCookNoodle()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            if (!stats.TrySpendCoins(10, "Nấu mì trứng tại trọ", out _)) return;

            stats.ModifyStamina(35f, "Nấu mì trứng");
            stats.ModifySanity(15f, "Mì nóng tự nấu");
            GameSession.Instance.SaveCurrentSlot();
            GameEventManager.RaiseSystemToast("Nấu xong tô mì trứng nóng hổi! (+35 Thể lực, +15 Tinh thần)", ToastSeverity.Positive);
            RefreshKitchenModal(preserveCelebration: false);
            kitchenModalUI?.PlayCookCelebration(DormKitchenModalUI.RecipeKind.Noodle);
        }

        public void TriggerPrologueLuggage() => PickupStyrofoamBox();

        public void BuyQuickSaigonDrink()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            if (!stats.TrySpendCoins(10, "Mua trà tắc vỉa hè", out _)) return;
            stats.ModifySanity(25f, "Quán nước sinh viên");
            GameSession.Instance.SaveCurrentSlot();
            GameEventManager.RaiseSystemToast("Ly trà tắc mát lạnh! Hồi +25 Tinh thần.", ToastSeverity.Positive);
        }

        public void OpenSleepModal()
        {
            var cycle = DayCycleManager.EnsureInstance();
            var stats = PlayerStatsManager.EnsureInstance();
            bool canEndDay = cycle.CanSleepOvernight;

            if (sleepInfoText != null)
            {
                string ruleNote = canEndDay
                    ? $"Ngủ qua đêm để sang <b>Ngày {cycle.DayIndex + 1}</b>."
                    : "Sau <b>17:30</b> mới ngủ qua đêm được.";
                sleepInfoText.text =
                    $"<b>Ngày {cycle.DayIndex} · {cycle.FormattedClock}</b>\n" +
                    ruleNote;
            }

            if (btnNapNextShift != null) btnNapNextShift.gameObject.SetActive(!canEndDay);
            if (btnSleepMorning != null)
            {
                btnSleepMorning.gameObject.SetActive(true);
                btnSleepMorning.interactable = canEndDay;
            }

            UiModal.BringToFront(sleepModalRoot);
            if (sleepModalRoot != null) sleepModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        void HandleNapNextShift()
        {
            CloseAllModals();
            DayCycleManager.EnsureInstance().SleepNextShift();
            RefreshObjectiveBanner();
        }

        void HandleSleepMorning()
        {
            var cycle = DayCycleManager.EnsureInstance();
            if (!cycle.CanSleepOvernight)
            {
                GameEventManager.RaiseSystemToast("Chỉ có thể ngủ qua đêm kết thúc ngày sau 17:30 chiều!", ToastSeverity.Warning);
                return;
            }

            CloseAllModals();
            cycle.SleepUntilMorning();
            RefreshObjectiveBanner();
        }

        public void OpenBus08Modal()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            bool freeRide = stats.FastTravelDormUnlocked || !stats.HasStudentCard;
            bool mustSleep = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            if (busInfoText != null)
            {
                string curfewNote = mustSleep
                    ? "\n<color=#FF9B8C><b>Trễ rồi, về phòng ngủ thôi.</b></color>"
                    : "";
                string fareLine = stats.FastTravelDormUnlocked
                    ? "<color=#B9F5A0><b>Đi lại miễn phí.</b></color>"
                    : (!stats.HasStudentCard
                        ? "Sang trường rồi ghé <b>Tòa Điều Hành</b> nhận <b>Thẻ SV</b> nha."
                        : "Vé <b>7 Xu</b> một lượt.");
                busInfoText.text =
                    fareLine + curfewNote;
            }
            string blocked = Story.FirstDayGuide.BusBlockReason(GameSession.Instance.CurrentSlot);
            if (rideToCampusLabel != null)
                rideToCampusLabel.text = blocked != null ? "Chưa đi được"
                    : freeRide ? "Sang trường KHTN · Miễn phí" : "Sang trường KHTN · 7 Xu";
            if (btnRideToCampus != null) btnRideToCampus.interactable = blocked == null;
            if (blocked != null && busInfoText != null)
                busInfoText.text += "\n\n<color=#FF9B8C><b>" + blocked + "</b></color>";
            if (btnStartQ7BusChase != null)
                btnStartQ7BusChase.interactable = !mustSleep;

            UiModal.BringToFront(busModalRoot);
            if (busModalRoot != null) busModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        public void HandleRideVinBusToCampus()
        {
            string blocked = Story.FirstDayGuide.BusBlockReason(GameSession.Instance.CurrentSlot);
            if (blocked != null)
            {
                GameEventManager.RaiseSystemToast(blocked, ToastSeverity.Info);
                return;
            }

            var stats = PlayerStatsManager.EnsureInstance();
            bool freeRide = stats.FastTravelDormUnlocked || !stats.HasStudentCard;
            if (!freeRide && !stats.TrySpendCoins(7, "Vé VinBus 08", out _))
                return;

            // Student ID is issued at Tòa Điều Hành (Campus_StudentIdDesk) in Scene_Campus,
            // not automatically on the first bus ride, so the campus onboarding step can guide the player there.
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                slot.currentAreaId = GameIds.SCENE_CAMPUS;
                slot.safeSpawnId = "entrance";
                GameSession.Instance.SaveCurrentSlot();
            }

            CloseAllModals();

            // Short skippable ride through Làng Đại học, then load the campus.
            VinBusRideCutscene.Play(VinBusRideDirection.DormToCampus,
                busInfoText != null ? busInfoText.font : null,
                LoadCampusAfterRide);
        }

        void LoadCampusAfterRide()
        {
            // Seamless bridge to Person B's Scene_Campus (falls back to Chapter1_FirstDay until Scene_Campus is merged)
            if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_CAMPUS))
                SceneManager.LoadScene(GameIds.SCENE_CAMPUS);
            else if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_CHAPTER1_FIRST_DAY))
                SceneManager.LoadScene(GameIds.SCENE_CHAPTER1_FIRST_DAY);
            else
                GameEventManager.RaiseSystemToast("Đã lên VinBus 08 tới KHTN CS2 (chưa có Scene_Campus trong BuildSettings).", ToastSeverity.Info);
        }

        public void OpenPracticeBoardModal()
        {
            RefreshPracticeBoardLabels();
            UiModal.BringToFront(practiceModalRoot);
            if (practiceModalRoot != null) practiceModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        void RefreshPracticeBoardLabels()
        {
            if (practiceQuestLabels == null) return;
            var stats = PlayerStatsManager.Instance;
            for (int i = 0; i < practiceQuestLabels.Length && i < PersonAQuestIds.Length; i++)
            {
                if (practiceQuestLabels[i] == null) continue;
                string qid = PersonAQuestIds[i];
                float cd = stats != null ? stats.GetCooldownRemaining(qid) : 0f;
                bool blockedByOvt = stats != null && stats.IsOverthinking && qid != GameIds.RQ_08;

                string status = blockedByOvt
                    ? "<color=#FF9B8C>[Khóa: Overthinking]</color>"
                    : (cd > 0.5f
                        ? $"<color=#D9C5A3>[Hồi chiêu {Mathf.FloorToInt(cd / 60f):00}:{Mathf.FloorToInt(cd % 60f):00}]</color>"
                        : "<color=#B9F5A0>[Sẵn sàng]</color>");
                practiceQuestLabels[i].text = $"{PersonAQuestNames[i]}  {status}";
            }
        }

        public void RequestMinigame(string questId)
        {
            if (DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep)
            {
                GameEventManager.RaiseSystemToast(
                    "Đã quá 17:30 chiều — hãy vào Phòng trọ P.204 lên giường ngủ để bắt đầu ngày mới!",
                    ToastSeverity.Warning);
                return;
            }

            var stats = PlayerStatsManager.EnsureInstance();
            bool blockedByOverthinking = questId != GameIds.RQ_08; // Q8 restores Sanity!
            if (!stats.CanAcceptActivity(0f, blockedByOverthinking, out string reason))
            {
                GameEventManager.RaiseSystemToast(reason, ToastSeverity.Warning);
                return;
            }
            float cd = stats.GetCooldownRemaining(questId);
            if (cd > 0.5f)
            {
                GameEventManager.RaiseSystemToast(
                    $"Hoạt động {questId} đang hồi chiêu ({Mathf.CeilToInt(cd)}s nữa).", ToastSeverity.Info);
                return;
            }

            if (OnMinigameRequested != null)
            {
                OnMinigameRequested.Invoke(questId);
            }
            else
            {
                GameEventManager.RaiseSystemToast(
                    $"Minigame {questId} sẽ được kích hoạt ngay ở Đợt 3 (A4)!", ToastSeverity.Info);
            }
        }

        public void CloseAllModals()
        {
            if (sleepModalRoot != null) sleepModalRoot.SetActive(false);
            if (busModalRoot != null) busModalRoot.SetActive(false);
            if (practiceModalRoot != null) practiceModalRoot.SetActive(false);
            if (fridgeModalRoot != null) fridgeModalRoot.SetActive(false);
            if (kitchenModalRoot != null) kitchenModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        void HandleFoodBoxDelivered(int dayIndex)
        {
            if (!carryingStyrofoamBox && groundBoxObj != null)
                groundBoxObj.SetActive(true);
            phoneOverlay?.NotifyNewMomMessage(autoOpenPhone: false);
            RefreshObjectiveBanner();
        }

        void HandleDialogueCompleted(string dialogueId)
        {
            if ((dialogueId == "DIA_DORM_PROLOGUE_BD" || dialogueId == "DIA_DORM_PROLOGUE_QNG") && !prologueBonusGranted)
                GrantPrologueBonus();

            RefreshLandladyState();
            RefreshObjectiveBanner();
        }

        void HandleShiftChanged(ShiftChangedEvent e)
        {
            RefreshNightGlows(e.currentShift == DayShiftId.Night);
            RefreshObjectiveBanner();
        }

        void HandleCurfewChanged(bool _) => RefreshObjectiveBanner();
        void HandleDayAdvanced(int _) => RefreshObjectiveBanner();

        void RefreshNightGlows(bool isNight)
        {
            if (nightGlowObjects == null) return;
            foreach (var g in nightGlowObjects)
                if (g != null) g.SetActive(isNight);
        }

        void RefreshLandladyState()
        {
            if (landladyNpc == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            bool unlocked = slot != null && slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED);
            landladyNpc.SetDialoguePath(unlocked
                ? "Content/Dialogues/dorm_landlady_chat"
                : "Content/Dialogues/dorm_landlady_unlock");
        }

        public void RefreshObjectiveBanner()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            if (StoryObjectiveOverride.HasOverride)
            {
                if (objectiveTitleText != null) objectiveTitleText.text = StoryObjectiveOverride.Title;
                if (objectiveDetailText != null) objectiveDetailText.text = StoryObjectiveOverride.Detail;
                return;
            }

            if (slot.IsFinalExamUnlocked)
            {
                if (objectiveTitleText != null)
                    objectiveTitleText.text = "TUẦN THI CUỐI KỲ (300/300 KT)";
                if (objectiveDetailText != null)
                    objectiveDetailText.text = HocKyDauTien.Game.Campus.CampusExpansionController.BuildFinalExamObjectiveLine(slot);
                return;
            }

            bool prologueDone = slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE);
            bool dormUnlocked = slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED);
            bool hasCard = slot.hasStudentCard;

            if (objectiveTitleText != null)
                objectiveTitleText.text = hasCard ? "GIAI ĐOẠN 2 — VÒNG LẶP SINH TỒN" : "GIAI ĐOẠN 1 — NHẬP HỌC TP.HCM";

            if (objectiveDetailText != null)
            {
                if (!prologueDone)
                    objectiveDetailText.text = "• [Xóm trọ Thủ Đức] Đeo Balo (cất ở Bàn học) & khiêng Thùng đồ ăn vào Tủ lạnh mini P.204!";
                else if (!dormUnlocked)
                    objectiveDetailText.text = "• [Xóm trọ Thủ Đức] Đi sang phải gặp Cô Chủ Trọ nhận chìa khóa Phòng P.204 (giữ Shift chạy nhanh).";
                else if (slot.pendingFoodBoxOutside)
                    objectiveDetailText.text = "• Mẹ vừa gửi Thùng đồ ăn mới ngoài Xóm trọ! Mang vào Tủ lạnh mini P.204 để dự trữ (+5 phần).";
                else if (DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep)
                    objectiveDetailText.text = $"• Đã quá 17:30 chiều! Vào Phòng trọ P.204 lên giường ngủ để kết thúc Ngày {DayCycleManager.Instance.DayIndex} (trừ khi đi khám phá Khu vực cấm).";
                else if (!hasCard)
                    objectiveDetailText.text = "• [Trạm VinBus 08] Lên xe buýt điện 08 sang KHTN CS2, ghé Tòa Điều Hành nhận Thẻ SV rồi tìm lớp B204!";
                else
                    objectiveDetailText.text = "• Cân bằng Xu · Thể lực · Tinh thần · Kiến thức (/300). Ghé Quán nước vỉa hè, Góc pha chế hoặc Ban công P.204!";
            }
        }

        void SnapCameraToPlayer(bool instant)
        {
            if (mainCamera == null || player == null) return;
            Vector3 target = player.transform.position;
            float cx, cy;
            if (currentZone == DormStreetZone.DormRoomInterior)
            {
                cx = Mathf.Clamp(target.x, 118.2f, 121.8f);
                cy = Mathf.Clamp(target.y, -1.2f, 1.2f);
            }
            else
            {
                cx = Mathf.Clamp(target.x, -16.5f, 16.5f);
                cy = Mathf.Clamp(target.y, -2.5f, 2.5f);
            }
            Vector3 desired = new Vector3(cx, cy, -10f);
            mainCamera.transform.position = instant
                ? desired
                : Vector3.Lerp(mainCamera.transform.position, desired, Time.deltaTime * 10f);
        }
    }
}
