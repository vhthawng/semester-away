using System;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.UI.Survival;
using TMPro;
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

            if (sleepModalRoot != null) sleepModalRoot.SetActive(false);
            if (busModalRoot != null) busModalRoot.SetActive(false);
            if (practiceModalRoot != null) practiceModalRoot.SetActive(false);
        }

        void OnEnable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted += HandleDialogueCompleted;
            GameEventManager.OnShiftChanged += HandleShiftChanged;
        }

        void OnDisable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted -= HandleDialogueCompleted;
            GameEventManager.OnShiftChanged -= HandleShiftChanged;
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
            prologueBonusGranted = slot != null && slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE);
            if (prologueBonusGranted)
            {
                wearingBackpack = true;
                if (groundBackpackObj != null) groundBackpackObj.SetActive(false);
                if (groundBoxObj != null) groundBoxObj.SetActive(false);
                if (roomPlacedBoxObj != null) roomPlacedBoxObj.SetActive(true);
                player?.Visual?.SetWearingBackpack(true, bpDownSprite, bpUpSprite, bpSideSprite);
            }

            if (slot != null && slot.safeSpawnId == "dorm_room_p204")
                TransitionToZone(DormStreetZone.DormRoomInterior, savePosition: false);
            else if (slot != null && slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
                TransitionToZone(DormStreetZone.ExteriorStreet, savePosition: false, spawnAtDormDoor: true);
            else
                TransitionToZone(DormStreetZone.ExteriorStreet, savePosition: false, spawnAtDormDoor: false);

            RefreshNightGlows(cycle.CurrentShift == DayShiftId.Night);
            RefreshLandladyState();
            RefreshObjectiveBanner();
            survivalHud?.RefreshAllFromManagers(instant: true);
            phoneOverlay?.RefreshUnreadBadgeFromSlot();
        }

        void Update()
        {
            if ((IsSleepModalOpen || IsBusModalOpen || IsPracticeModalOpen)
                && Time.frameCount != InputContextManager.LastChangedFrame
                && Input.GetKeyDown(KeyCode.Escape))
            {
                CloseAllModals();
            }

            if (IsPracticeModalOpen)
                RefreshPracticeBoardLabels();
        }

        void LateUpdate() => SnapCameraToPlayer(instant: false);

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

            if (!prologueBonusGranted)
            {
                prologueBonusGranted = true;
                var stats = PlayerStatsManager.EnsureInstance();
                stats.AddCoins(50, "Tiền trợ cấp trong Balo");
                GameSession.Instance.SaveCurrentSlot();
                phoneOverlay?.NotifyNewMomMessage(autoOpenPhone: false);
            }
            GameEventManager.RaiseSystemToast("Đã đeo Balo tân sinh viên! (+50 Xu · giữ Shift để chạy nhanh)", ToastSeverity.Positive);
            RefreshObjectiveBanner();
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

        public void PlaceStyrofoamBoxInDorm()
        {
            if (!carryingStyrofoamBox) return;
            carryingStyrofoamBox = false;
            player?.Visual?.SetCarryingStyrofoamBox(false, null);
            if (roomPlacedBoxObj != null) roomPlacedBoxObj.SetActive(true);
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && !slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE))
                slot.storyFlags.Add(GameIds.FLAG_PROLOGUE_DONE);
            GameSession.Instance.SaveCurrentSlot();
            GameEventManager.RaiseSystemToast("Đã đặt Thùng xốp đặc sản quê gọn gàng cạnh bàn học!", ToastSeverity.Positive);
            RefreshObjectiveBanner();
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
            if (sleepInfoText != null)
            {
                sleepInfoText.text =
                    $"Hiện tại: <b>Ngày {cycle.DayIndex} · {GameIds.DayShiftDisplayName(cycle.CurrentShift)} ({cycle.FormattedClock})</b>\n" +
                    $"Thể lực: {Mathf.RoundToInt(stats.Stamina)}/{Mathf.RoundToInt(stats.MaxStamina)}  ·  Tinh thần: {Mathf.RoundToInt(stats.Sanity)}/{Mathf.RoundToInt(stats.MaxSanity)}\n\n" +
                    "Chọn chế độ nghỉ ngơi (tự động lưu tiến độ):";
            }
            if (sleepModalRoot != null) sleepModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        void HandleNapNextShift()
        {
            CloseAllModals();
            DayCycleManager.EnsureInstance().SleepNextShift();
        }

        void HandleSleepMorning()
        {
            CloseAllModals();
            DayCycleManager.EnsureInstance().SleepUntilMorning();
        }

        public void OpenBus08Modal()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            bool freeRide = stats.FastTravelDormUnlocked || !stats.HasStudentCard;
            if (busInfoText != null)
            {
                string fareLine = stats.FastTravelDormUnlocked
                    ? "<color=#24573A><b>✓ Đã mở khóa Fast-Travel miễn phí (từ Q7)!</b></color>"
                    : (!stats.HasStudentCard
                        ? "Lượt đầu nhập học: <b>Miễn phí</b> + tự động làm <b>Thẻ SV Nhựa KHTN</b> tại cổng trường!"
                        : "Giá vé VinBus 08: <b>7 Xu / lượt</b> (Hoàn thành Q7 để mở Fast-Travel miễn phí).");
                busInfoText.text =
                    "<b>TUYẾN XE BUÝT ĐIỆN VINBUS 08</b>\n" +
                    "Lộ trình: Bến xe Miền Đông ↔ Xóm Trọ Làng ĐH ↔ ĐH KHTN Cơ sở 2\n\n" +
                    fareLine;
            }
            if (rideToCampusLabel != null)
                rideToCampusLabel.text = freeRide ? "Lên VinBus 08 sang KHTN (Miễn phí)" : "Lên VinBus 08 sang KHTN (7 Xu)";

            if (busModalRoot != null) busModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        public void HandleRideVinBusToCampus()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            bool freeRide = stats.FastTravelDormUnlocked || !stats.HasStudentCard;
            if (!freeRide && !stats.TrySpendCoins(7, "Vé VinBus 08", out _))
                return;

            if (!stats.HasStudentCard)
                stats.GrantStudentCard();

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                slot.currentAreaId = GameIds.AREA_01;
                slot.safeSpawnId = "entrance";
                GameSession.Instance.SaveCurrentSlot();
            }

            CloseAllModals();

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
                    ? "<color=#B83227>[Khóa: Overthinking]</color>"
                    : (cd > 0.5f
                        ? $"<color=#7A583B>[Hồi chiêu {Mathf.FloorToInt(cd / 60f):00}:{Mathf.FloorToInt(cd % 60f):00}]</color>"
                        : "<color=#24573A>[Sẵn sàng]</color>");
                practiceQuestLabels[i].text = $"{PersonAQuestNames[i]}  {status}";
            }
        }

        public void RequestMinigame(string questId)
        {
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
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        void HandleDialogueCompleted(string dialogueId)
        {
            if ((dialogueId == "DIA_DORM_PROLOGUE_BD" || dialogueId == "DIA_DORM_PROLOGUE_QNG") && !prologueBonusGranted)
            {
                prologueBonusGranted = true;
                var stats = PlayerStatsManager.EnsureInstance();
                stats.AddCoins(50, "Tiền trợ cấp ngày đầu");
                GameSession.Instance.SaveCurrentSlot();
                phoneOverlay?.NotifyNewMomMessage(autoOpenPhone: false);
            }

            RefreshLandladyState();
            RefreshObjectiveBanner();
        }

        void HandleShiftChanged(ShiftChangedEvent e)
        {
            RefreshNightGlows(e.currentShift == DayShiftId.Night);
        }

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

            bool prologueDone = slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE);
            bool dormUnlocked = slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED);
            bool hasCard = slot.hasStudentCard;

            if (objectiveTitleText != null)
                objectiveTitleText.text = hasCard ? "GIAI ĐOẠN 2 — VÒNG LẶP SINH TỒN" : "GIAI ĐOẠN 1 — NHẬP HỌC TP.HCM";

            if (objectiveDetailText != null)
            {
                if (!prologueDone)
                    objectiveDetailText.text = "• [Xóm trọ Thủ Đức] Nhấn E đeo Balo & khiêng Thùng xốp đặc sản quê vào P.204 (+50 Xu).";
                else if (!dormUnlocked)
                    objectiveDetailText.text = "• [Xóm trọ Thủ Đức] Đi sang phải gặp Cô Chủ Trọ nhận chìa khóa Phòng P.204 (giữ Shift chạy nhanh).";
                else if (!hasCard)
                    objectiveDetailText.text = "• [Trạm VinBus 08] Lên xe buýt điện 08 sang KHTN CS2 nhận Thẻ SV Nhựa & tìm lớp B204!";
                else
                    objectiveDetailText.text = "• Cân bằng Xu · Thể lực · Tinh thần · Kiến thức (/300). Ghé Bảng Luyện Tập hoặc Ban công P.204 (Q8)!";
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
