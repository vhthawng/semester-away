using System;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Story;
using HocKyDauTien.Game.UI.Survival;
using TMPro;
using HocKyDauTien.Game.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Coordinates Phase 1 &amp; Phase 2 survival systems on Scene_Campus:
    /// Student ID card desk, Canteen food recovery modal, VinBus 08 return modal,
    /// RepeatableQuestManager wiring (RQ-01..04 via PersonAMinigameHub + future B4 minigames),
    /// and Đông Hòa campus minimap markers.
    /// </summary>
    public sealed class CampusExpansionController : MonoBehaviour
    {
        public const int BusNormalFareCoins = 5;

        [Header("Scene Links")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] SurvivalHudUI survivalHud;
        [SerializeField] CampusMinimapHud minimapHud;
        [SerializeField] PersonAMinigameHub personAHub;
        [SerializeField] InteractionDetector interactionDetector;

        [Header("Canteen Modal")]
        [SerializeField] GameObject canteenModalRoot;
        [SerializeField] TextMeshProUGUI canteenInfoText;
        [SerializeField] Button btnMealBanhMi;
        [SerializeField] Button btnMealComSuon;
        [SerializeField] Button btnMealCombo;
        [SerializeField] Button btnCloseCanteen;

        [Header("Bus Return Modal")]
        [SerializeField] GameObject busModalRoot;
        [SerializeField] TextMeshProUGUI busInfoText;
        [SerializeField] Button btnBoardBus;
        [SerializeField] TextMeshProUGUI boardBusLabel;
        [SerializeField] Button btnCloseBus;

        const string CurfewObjectiveMsg =
            "• Đã quá 17:30 chiều! Hãy ra Trạm VinBus 08 (Cổng trường) đón xe về Phòng trọ P.204 ngủ kết thúc ngày.";

        Func<string, IMinigame> boundFallbackResolver;
        TextMeshProUGUI objectiveDetailText;
        string cachedDefaultObjectiveText = "";
        readonly System.Collections.Generic.List<GameObject> campusFriendObjects = new System.Collections.Generic.List<GameObject>();

        public bool IsCanteenModalOpen => canteenModalRoot != null && canteenModalRoot.activeSelf;
        public bool IsBusModalOpen => busModalRoot != null && busModalRoot.activeSelf;

        public void WireReferences(
            PlayerExplorer explorer,
            SurvivalHudUI hud,
            CampusMinimapHud minimap,
            PersonAMinigameHub hub,
            InteractionDetector detector,
            GameObject cRoot, TextMeshProUGUI cInfo, Button cBanhMi, Button cComSuon, Button cCombo, Button cClose,
            GameObject bRoot, TextMeshProUGUI bInfo, Button bBoard, TextMeshProUGUI bBoardLbl, Button bClose)
        {
            player = explorer;
            survivalHud = hud;
            minimapHud = minimap;
            personAHub = hub;
            interactionDetector = detector;
            canteenModalRoot = cRoot;
            canteenInfoText = cInfo;
            btnMealBanhMi = cBanhMi;
            btnMealComSuon = cComSuon;
            btnMealCombo = cCombo;
            btnCloseCanteen = cClose;
            busModalRoot = bRoot;
            busInfoText = bInfo;
            btnBoardBus = bBoard;
            boardBusLabel = bBoardLbl;
            btnCloseBus = bClose;
        }

        void Awake()
        {
            EnsureActiveSessionForStandaloneRun();
            PlayerStatsManager.EnsureInstance();
            DayCycleManager.EnsureInstance();
            RepeatableQuestManager.EnsureInstance();

            if (btnMealBanhMi != null) btnMealBanhMi.onClick.AddListener(() => BuyMeal(15, 25f, 0f, "Bánh mì trứng"));
            if (btnMealComSuon != null) btnMealComSuon.onClick.AddListener(() => BuyMeal(30, 55f, 0f, "Cơm tấm sườn trứng"));
            if (btnMealCombo != null) btnMealCombo.onClick.AddListener(() => BuyMeal(45, 80f, 15f, "Combo Cơm + Trà đá"));
            if (btnCloseCanteen != null) btnCloseCanteen.onClick.AddListener(CloseAllModals);

            if (btnBoardBus != null) btnBoardBus.onClick.AddListener(BoardBusToDorm);
            if (btnCloseBus != null) btnCloseBus.onClick.AddListener(CloseAllModals);

            UiModal.CloseOnBackdrop(canteenModalRoot, CloseAllModals);
            UiModal.CloseOnBackdrop(busModalRoot, CloseAllModals);
            if (canteenModalRoot != null) canteenModalRoot.SetActive(false);
            if (busModalRoot != null) busModalRoot.SetActive(false);
        }

        void OnEnable()
        {
            GameEventManager.OnCurfewChanged += HandleCurfewChanged;
            GameEventManager.OnDayAdvanced += HandleDayAdvanced;
            GameEventManager.OnFinalExamStateChanged += HandleFinalExamChanged;
        }

        void OnDisable()
        {
            GameEventManager.OnCurfewChanged -= HandleCurfewChanged;
            GameEventManager.OnDayAdvanced -= HandleDayAdvanced;
            GameEventManager.OnFinalExamStateChanged -= HandleFinalExamChanged;
        }

        void Start()
        {
            if (player != null)
                player.SurvivalModeEnabled = true;

            var stats = PlayerStatsManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);
            survivalHud?.RefreshAllFromManagers(instant: true);

            var questMgr = RepeatableQuestManager.EnsureInstance();
            if (personAHub != null)
            {
                boundFallbackResolver = personAHub.ResolveMinigame;
                questMgr.FallbackResolver = boundFallbackResolver;
            }

            objectiveDetailText = GameObject.Find("ObjectiveCard")?.transform.Find("ObjectiveDetail")?.GetComponent<TextMeshProUGUI>();
            DayCycleManager.Instance?.EnsureRainScheduleInitialized();
            CacheCampusFriends();
            AttachCurfewBusBeacon();
            AttachFinalExamCampusBeacons();
            RefreshCurfewObjectiveText();
            RefreshFriendsVisibility();

            RegisterCampusQuestMarkers();
            interactionDetector?.RefreshRegistry();
        }

        void AttachCurfewBusBeacon()
        {
            var busStop = FindAnyObjectByType<CampusBus08Interactable>();
            EnsurePhotoShopPlaced(busStop);
            if (busStop == null || busStop.GetComponent<WorldQuestBeacon>() != null) return;

            var sr = busStop.GetComponent<SpriteRenderer>();
            float sy = Mathf.Abs(busStop.transform.localScale.y) > 0.001f ? busStop.transform.localScale.y : 1f;
            float worldTopY = (sr != null && sr.sprite != null) ? sr.sprite.bounds.max.y * sy : 1.8f;
            float localY = Mathf.Max(worldTopY + 0.55f, 2.65f) / sy;
            TMP_FontAsset beaconFont = busInfoText != null ? busInfoText.font : objectiveDetailText?.font;
            busStop.gameObject.AddComponent<WorldQuestBeacon>()
                .ConfigureCurfewBeacon(new Vector3(0f, localY, -0.05f), beaconFont, null);
        }

        void AttachFinalExamCampusBeacons()
        {
            TMP_FontAsset beaconFont = busInfoText != null ? busInfoText.font : objectiveDetailText?.font;

            // 1. Yellow [!] on Building B outdoor entrance portal
            foreach (var portal in FindObjectsByType<CampusBuildingLecturePortal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (portal != null && portal.BuildingLabel == "Tòa B")
                {
                    var bGo = new GameObject("FinalExamBeacon_BuildingB");
                    bGo.transform.SetParent(portal.transform, false);
                    bGo.AddComponent<WorldQuestBeacon>()
                        .ConfigureFinalExamBeacon(WorldQuestBeacon.FinalExamBeaconKind.CampusBuildingB, new Vector3(0f, 2.35f, -0.05f), beaconFont);
                }
            }

            // 1b. Night Minigame 1: Exam Paper Heist at Tòa Nhà Điều Hành (active during Night shift with yellow [!] beacon)
            if (FindAnyObjectByType<HocKyDauTien.Game.FinalExam.FinalExamNightHeistInteractable>() == null)
            {
                var adminDesk = FindAnyObjectByType<StudentIdDeskInteractable>();
                Vector3 adminPos = adminDesk != null ? adminDesk.transform.position : new Vector3(28.5f, -18.4f, 0f);
                var nhGo = new GameObject("NightHeist_ToaDieuHanh");
                nhGo.transform.position = adminPos;
                var col = nhGo.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(5.4f, 2.6f);
                nhGo.AddComponent<HocKyDauTien.Game.FinalExam.FinalExamNightHeistInteractable>();
                nhGo.AddComponent<WorldQuestBeacon>()
                    .ConfigureFinalExamBeacon(WorldQuestBeacon.FinalExamBeaconKind.CampusNightHeist, new Vector3(0f, 2.55f, -0.05f), beaconFont);
            }

            // 2. Yellow [!] on Classroom B204 target door inside Building B
            foreach (var door in FindObjectsByType<HocKyDauTien.Game.Chapter1.ClassroomDoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (door != null && door.IsTargetRoom)
                {
                    var dGo = new GameObject("FinalExamBeacon_RoomB204");
                    dGo.transform.SetParent(door.transform, false);
                    dGo.AddComponent<WorldQuestBeacon>()
                        .ConfigureFinalExamBeacon(WorldQuestBeacon.FinalExamBeaconKind.CampusBuildingB, new Vector3(0f, 1.75f, -0.05f), beaconFont);
                }
            }

            // 3. Yellow [!] on Gymnasium (Nhà Thể Dục) for Stage 3 PE Exam
            foreach (var existing in FindObjectsByType<WorldQuestBeacon>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (existing == null || existing.QuestIds == null) continue;
                bool isGym = false;
                for (int i = 0; i < existing.QuestIds.Length; i++)
                    if (existing.QuestIds[i] == GameIds.RQ_13 || existing.QuestIds[i] == GameIds.RQ_14 || existing.QuestIds[i] == GameIds.RQ_15)
                        isGym = true;
                if (isGym)
                {
                    var gGo = new GameObject("FinalExamBeacon_Gym");
                    gGo.transform.SetParent(existing.transform, false);
                    gGo.AddComponent<WorldQuestBeacon>()
                        .ConfigureFinalExamBeacon(WorldQuestBeacon.FinalExamBeaconKind.CampusGym, new Vector3(0f, 2.45f, -0.05f), beaconFont);
                    break;
                }
            }
        }

        void HandleFinalExamChanged()
        {
            RefreshCurfewObjectiveText();
        }

        void HandleCurfewChanged(bool _)
        {
            RefreshCurfewObjectiveText();
            RefreshFriendsVisibility();
        }

        void HandleDayAdvanced(int _)
        {
            RefreshCurfewObjectiveText();
            RefreshFriendsVisibility();
        }

        /// <summary>
        /// Re-applies the curfew objective line after the onboarding override ends.
        /// </summary>
        public void RefreshObjectiveText() => RefreshCurfewObjectiveText();

        void CacheCampusFriends()
        {
            campusFriendObjects.Clear();
            string[] names = { "BgStudent_Bookworm", "BgStudent_Gamer", "NPC_Vy", "NPC_Tuan" };
            for (int i = 0; i < names.Length; i++)
            {
                var go = GameObject.Find(names[i]);
                if (go != null)
                    campusFriendObjects.Add(go);
            }
        }

        public void RefreshFriendsVisibility()
        {
            bool hideFriends = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            for (int i = 0; i < campusFriendObjects.Count; i++)
            {
                var go = campusFriendObjects[i];
                if (go != null && go.activeSelf == hideFriends)
                    go.SetActive(!hideFriends);
            }
            interactionDetector?.RefreshRegistry();
        }

        void RefreshCurfewObjectiveText()
        {
            if (objectiveDetailText == null) return;

            if (StoryObjectiveOverride.HasOverride)
            {
                if (objectiveDetailText.text != StoryObjectiveOverride.Detail)
                    objectiveDetailText.text = StoryObjectiveOverride.Detail;
                return;
            }

            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot != null && slot.IsFinalExamUnlocked)
            {
                var objTitle = GameObject.Find("ObjectiveCard")?.transform.Find("ObjectiveTitle")?.GetComponent<TextMeshProUGUI>();
                if (objTitle != null) objTitle.text = "TUẦN THI CUỐI KỲ (300/300 KT)";
                objectiveDetailText.text = BuildFinalExamObjectiveLine(slot);
                return;
            }

            bool mustReturn = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            if (mustReturn)
            {
                if (objectiveDetailText.text != CurfewObjectiveMsg)
                    cachedDefaultObjectiveText = objectiveDetailText.text;
                objectiveDetailText.text = CurfewObjectiveMsg;
            }
            else if (objectiveDetailText.text == CurfewObjectiveMsg && !string.IsNullOrEmpty(cachedDefaultObjectiveText))
            {
                objectiveDetailText.text = cachedDefaultObjectiveText;
            }
        }

        public static string BuildFinalExamObjectiveLine(SaveSlotData slot)
        {
            if (slot == null) return "";
            int today = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : Mathf.Max(1, slot.dayIndex);
            bool hasTurn = slot.lastExamAttemptDay != today;

            if (!slot.examStudiedAtDorm)
                return "• [Tuần thi cuối kỳ] Về Phòng trọ P.204 bấm vào Bàn học (dấu [!] vàng) hoàn thành Ôn thi trước khi vào phòng thi!";
            if (slot.examStageCompleted == 0)
                return hasTurn
                    ? $"• [Chặng 1/3] Đến cổng Tòa B (dấu [!] vàng) thi Lý thuyết! Có thể ghé Tiệm Photo săn Tài liệu ({slot.examDocCount} bản)."
                    : "• Đã dùng 1/1 lượt thi hôm nay — về Phòng trọ P.204 ngủ qua ngày mới để thi Chặng 1!";
            if (slot.examStageCompleted == 1)
                return hasTurn
                    ? $"• [Chặng 2/3] Đến cổng Tòa B (dấu [!] vàng) thi Truyền phao cứu bạn! Tài liệu hiện có: {slot.examDocCount} bản."
                    : "• Đã qua Chặng 1/3! Về Phòng trọ P.204 ngủ qua ngày mới để thi tiếp Chặng 2 tại Tòa B!";
            if (slot.examStageCompleted == 2)
                return hasTurn
                    ? "• [Chặng 3/3] Ra Nhà Thể Dục KHTN (dấu [!] vàng) đạt điểm tối đa 1 môn bất kỳ (Penalty / Bóng rổ / Aerobic)!"
                    : "• Đã qua Chặng 2/3! Về Phòng trọ P.204 ngủ qua ngày mới rồi ra Nhà Thể Dục thi Chặng 3!";
            if (!slot.examPackingCompleted)
                return "• [HOÀN THÀNH KỲ THI!] Về Phòng trọ P.204 bấm Bàn học (dấu [!] vàng) gấp 4 món đồ bỏ vào Vali về quê!";
            return "• [SẴN SÀNG VỀ QUÊ!] Ra vỉa hè trước cổng trọ, mở Điện thoại [P] → App Xanh SM đặt xe ra Bến xe Miền Đông về quê!";
        }

        void OnDestroy()
        {
            if (boundFallbackResolver != null &&
                RepeatableQuestManager.Instance != null &&
                RepeatableQuestManager.Instance.FallbackResolver == boundFallbackResolver)
            {
                RepeatableQuestManager.Instance.FallbackResolver = null;
            }
        }

        void Update()
        {
            if ((IsCanteenModalOpen || IsBusModalOpen) &&
                Time.frameCount != InputContextManager.LastChangedFrame &&
                Input.GetKeyDown(KeyCode.Escape))
            {
                CloseAllModals();
            }
        }

        public void RegisterCampusQuestMarkers()
        {
            if (minimapHud == null) return;
            minimapHud.RegisterQuestMarker(GameIds.RQ_01, new Vector2(-19.0f, -0.3f));   // Thư viện Tòa C
            minimapHud.RegisterQuestMarker(GameIds.RQ_02, new Vector2(21.2f, -1.4f));    // Hồ trung tâm
            minimapHud.RegisterQuestMarker(GameIds.RQ_03, new Vector2(-30.5f, 0.0f));    // Tòa B / B204
            minimapHud.RegisterQuestMarker(GameIds.RQ_04, new Vector2(-19.0f, -0.3f));   // Đăng ký tín chỉ (Tòa C)
            minimapHud.RegisterQuestMarker(GameIds.RQ_05, new Vector2(-27.8f, -0.4f));   // Trong dãy Tòa B–C
            minimapHud.RegisterQuestMarker(GameIds.RQ_06, new Vector2(-7.5f, 10.9f));    // Tòa nhà Căn-tin
            minimapHud.RegisterQuestMarker(GameIds.RQ_09, new Vector2(16.8f, 1.6f));     // Sân Vườn Điều
            minimapHud.RegisterQuestMarker(GameIds.RQ_12, new Vector2(-16.0f, -18.3f));  // Cổng Bãi giữ xe 1
        }

        public void ClaimStudentCard()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            if (stats.HasStudentCard)
            {
                GameEventManager.RaiseSystemToast("Bạn đã nhận Thẻ Sinh Viên nhựa KHTN rồi!", ToastSeverity.Info);
                return;
            }
            stats.GrantStudentCard();
        }

        public void OpenCanteenModal()
        {
            CloseAllModals(resetContext: false);
            RefreshCanteenModalText();
            UiModal.BringToFront(canteenModalRoot);
            if (canteenModalRoot != null) canteenModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
        }

        public bool BuyMeal(int cost, float staminaGain, float sanityGain, string mealName)
        {
            var stats = PlayerStatsManager.EnsureInstance();
            if (!stats.TrySpendCoins(cost, mealName, out _))
                return false;

            if (staminaGain > 0f) stats.ModifyStamina(staminaGain, mealName);
            if (sanityGain > 0f) stats.ModifySanity(sanityGain, mealName);
            GameSession.Instance.SaveCurrentSlot();

            RefreshCanteenModalText();
            string msg = sanityGain > 0f
                ? $"Đã dùng {mealName} (+{Mathf.RoundToInt(staminaGain)} Thể lực, +{Mathf.RoundToInt(sanityGain)} Tinh thần)!"
                : $"Đã dùng {mealName} (+{Mathf.RoundToInt(staminaGain)} Thể lực)!";
            GameEventManager.RaiseSystemToast(msg, ToastSeverity.Positive);
            return true;
        }

        public void OpenBusReturnModal()
        {
            CloseAllModals(resetContext: false);
            RefreshBusModalText();
            UiModal.BringToFront(busModalRoot);
            if (busModalRoot != null) busModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Pause);
        }

        public void BoardBusToDorm()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            var slot = GameSession.Instance.CurrentSlot;

            if (!stats.FastTravelDormUnlocked && stats.Coins >= BusNormalFareCoins)
                stats.TrySpendCoins(BusNormalFareCoins, "Vé VinBus 08 về trọ", out _);

            if (slot != null)
            {
                slot.currentAreaId = GameIds.SCENE_DORM_STREET;
                slot.safeSpawnId = slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED)
                    ? "exterior_dorm_door"
                    : "ben_xe_mien_dong";
                GameSession.Instance.SaveCurrentSlot();
            }

            CloseAllModals();

            // Short skippable ride back through Làng Đại học, then load the dorm street.
            VinBusRideCutscene.Play(VinBusRideDirection.CampusToDorm,
                busInfoText != null ? busInfoText.font : null,
                LoadDormAfterRide);
        }

        void LoadDormAfterRide()
        {
            if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_DORM_STREET))
                SceneManager.LoadScene(GameIds.SCENE_DORM_STREET);
            else
                GameEventManager.RaiseSystemToast("Chưa tìm thấy Scene_DormStreet trong BuildSettings.", ToastSeverity.Warning);
        }

        public void CloseAllModals() => CloseAllModals(resetContext: true);

        void CloseAllModals(bool resetContext)
        {
            if (canteenModalRoot != null) canteenModalRoot.SetActive(false);
            if (busModalRoot != null) busModalRoot.SetActive(false);
            if (resetContext && InputContextManager.Current == InputContext.Pause)
                InputContextManager.ResetToExploration();
        }

        void RefreshCanteenModalText()
        {
            if (canteenInfoText == null) return;
            var stats = PlayerStatsManager.EnsureInstance();
            canteenInfoText.text =
                $"Xu hiện có: <b>{stats.Coins} Xu</b>  ·  " +
                $"Thể lực: <b>{Mathf.FloorToInt(stats.Stamina)}/{Mathf.RoundToInt(stats.MaxStamina)}</b>  ·  " +
                $"Tinh thần: <b>{Mathf.FloorToInt(stats.Sanity)}/{Mathf.RoundToInt(stats.MaxSanity)}</b>\n\n" +
                "Chọn món ăn nóng hổi để hồi phục sức lực trước khi tiếp tục học và làm thêm:";
        }

        void RefreshBusModalText()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            bool fast = stats.FastTravelDormUnlocked;
            bool mustSleep = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            if (busInfoText != null)
            {
                string curfewLead = mustSleep
                    ? "<color=#FF9B8C><b>Trễ rồi, về phòng ngủ thôi.</b></color>\n"
                    : "";
                string routeBody = fast
                    ? "Đi lại miễn phí."
                    : $"Vé <b>{BusNormalFareCoins} Xu</b> một lượt. Hết Xu vẫn được đi.";
                busInfoText.text = curfewLead + routeBody;
            }
            if (boardBusLabel != null)
            {
                if (fast) boardBusLabel.text = "Về xóm trọ · Miễn phí";
                else if (stats.Coins >= BusNormalFareCoins) boardBusLabel.text = $"Về xóm trọ · {BusNormalFareCoins} Xu";
                else boardBusLabel.text = "Về xóm trọ · Hỗ trợ sinh viên";
            }
        }

        /// <summary>
        /// Places Tiệm Photocopy Thời Đại cleanly INSIDE the walkable south campus area (to the left of VinBus 08 stop,
        /// directly across from Parking Lot RQ-12), keeping the entire storefront above the -24.5 south world boundary.
        /// </summary>
        void EnsurePhotoShopPlaced(CampusBus08Interactable busStop)
        {
            if (FindAnyObjectByType<HocKyDauTien.Game.FinalExam.FinalExamPhotoShopInteractable>() != null) return;

            // Unscaled root so BoxCollider2D uses true world units and spans both the yellow sidewalk & front grass!
            var shopGo = new GameObject("Campus_TiemPhotoThoiDai");
            shopGo.transform.position = new Vector3(-15.5f, -22.95f, 0f);

            var visGo = new GameObject("Visual");
            visGo.transform.SetParent(shopGo.transform, false);
            var sr = visGo.AddComponent<SpriteRenderer>();
            sr.sprite = HocKyDauTien.Game.FinalExam.FinalExamAssets.PhotoShopExterior;
            // Sort above grass/sidewalk/road tiles (< 0) and cleanly behind the player walking on the front sidewalk (y <= -22.0 -> 2200+)
            sr.sortingOrder = 2125;
            if (sr.sprite != null && sr.sprite.bounds.size.x > 0.01f)
            {
                const float targetWidth = 5.4f;
                float scale = targetWidth / sr.sprite.bounds.size.x;
                visGo.transform.localScale = new Vector3(scale, scale, 1f);
                // Bottom edge at -23.90f (100% on the green grass strip above the -24.5 south boundary — zero grey-void overlap!)
                float halfH = sr.sprite.bounds.size.y * 0.5f * scale;
                visGo.transform.localPosition = new Vector3(0f, -23.90f + halfH - shopGo.transform.position.y, 0f);
            }

            // World label right above the yellow signboard
            var lblGo = new GameObject("WorldStatusLabel");
            lblGo.transform.SetParent(shopGo.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, 1.55f, -0.05f);
            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = "Tiệm Photocopy Thời Đại";
            tmp.fontSize = 3.2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.94f, 0.65f);
            if (objectiveDetailText != null && objectiveDetailText.font != null) tmp.font = objectiveDetailText.font;
            tmp.sortingOrder = 25000;

            var col = shopGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(6.2f, 3.8f);
            shopGo.AddComponent<HocKyDauTien.Game.FinalExam.FinalExamPhotoShopInteractable>();

            // Yellow circular [!] beacon floating right above Tiệm Photocopy Thời Đại whenever player can farm documents!
            TMP_FontAsset beaconFont = busInfoText != null ? busInfoText.font : objectiveDetailText?.font;
            shopGo.AddComponent<WorldQuestBeacon>()
                .ConfigureFinalExamBeacon(WorldQuestBeacon.FinalExamBeaconKind.CampusPhotoShop, new Vector3(0f, 2.35f, -0.05f), beaconFont);
        }

        static void EnsureActiveSessionForStandaloneRun()
        {
            if (GameSession.Instance.CurrentSlot != null) return;
            var fallback = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Tân sinh viên",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            fallback.currentAreaId = GameIds.AREA_01;
            fallback.safeSpawnId = "courtyard_entrance";
            GameSession.Instance.LoadSlot(fallback);
        }
    }
}
