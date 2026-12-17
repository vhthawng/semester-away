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
        }

        void OnDisable()
        {
            GameEventManager.OnCurfewChanged -= HandleCurfewChanged;
            GameEventManager.OnDayAdvanced -= HandleDayAdvanced;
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
            RefreshCurfewObjectiveText();
            RefreshFriendsVisibility();

            RegisterCampusQuestMarkers();
            interactionDetector?.RefreshRegistry();
        }

        void AttachCurfewBusBeacon()
        {
            var busStop = FindAnyObjectByType<CampusBus08Interactable>();
            if (busStop == null || busStop.GetComponent<WorldQuestBeacon>() != null) return;

            var sr = busStop.GetComponent<SpriteRenderer>();
            float sy = Mathf.Abs(busStop.transform.localScale.y) > 0.001f ? busStop.transform.localScale.y : 1f;
            float worldTopY = (sr != null && sr.sprite != null) ? sr.sprite.bounds.max.y * sy : 1.8f;
            float localY = Mathf.Max(worldTopY + 0.55f, 2.65f) / sy;
            TMP_FontAsset beaconFont = busInfoText != null ? busInfoText.font : objectiveDetailText?.font;
            busStop.gameObject.AddComponent<WorldQuestBeacon>()
                .ConfigureCurfewBeacon(new Vector3(0f, localY, -0.05f), beaconFont, null);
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
                    ? "<color=#944819><b>Đã quá 17:30 chiều!</b></color> Hãy lên VinBus 08 về Xóm trọ và lên giường P.204 ngủ để bắt đầu ngày mới.\n\n"
                    : "";
                string routeBody = fast
                    ? "<b>Tuyến VinBus 08 · Fast-Travel đã mở khóa!</b>\n" +
                      "Bạn đã mở khóa quyền đi thẳng về trước cửa Xóm trọ miễn phí bất cứ lúc nào."
                    : $"<b>Tuyến VinBus 08 · Cổng KHTN CS2 → Xóm trọ & Bến xe Miền Đông</b>\n" +
                      $"Giá vé lượt thường: <b>{BusNormalFareCoins} Xu</b> (hỗ trợ miễn phí nếu bạn đang cạn Xu). " +
                      "Hoàn thành minigame Q7 ở Trạm Xóm trọ để mở Fast-Travel miễn phí!";
                busInfoText.text = curfewLead + routeBody;
            }
            if (boardBusLabel != null)
            {
                if (fast) boardBusLabel.text = "Fast-Travel về Phòng trọ (Miễn phí)";
                else if (stats.Coins >= BusNormalFareCoins) boardBusLabel.text = $"Lên VinBus 08 ({BusNormalFareCoins} Xu)";
                else boardBusLabel.text = "Lên VinBus 08 (Hỗ trợ SV 0 Xu)";
            }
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
