using System.Collections;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Hometown;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// Per-scene story director for the onboarding stages:
    /// Hometown station departure card, dorm arrival monologue, dorm room first look,
    /// and the campus flyover + Student Card → first lesson at B204 (HUD 4 chỉ số) chain.
    /// Every beat is gated by a one-shot STORY_* flag stored in SaveSlotData.storyFlags.
    /// </summary>
    public sealed class StoryDirector : MonoBehaviour
    {
        public enum Stage
        {
            HometownStation = 0,
            DormStreet = 1,
            Campus = 2
        }

        const string ObjectiveOwner = "story_director";
        const string TuanChatPath = "Content/Dialogues/npc02_tuan_chat";

        [Header("Stage")]
        [SerializeField] Stage stage;

        [Header("Shared")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] Camera mainCamera;
        [SerializeField] TitleCardUI titleCard;
        [SerializeField] InternalMonologueUI monologue;
        [SerializeField] WorldQuestBeacon storyBeacon;
        [SerializeField] TMP_FontAsset font;

        [Header("Hometown Station")]
        [SerializeField] HometownStationController hometown;

        [Header("Dorm Street")]
        [SerializeField] DormStreetController dormStreet;
        [SerializeField] PhoneOverlayUI phoneOverlay;

        [Header("Campus")]
        [SerializeField] Chapter1Controller chapter1;
        [SerializeField] CampusExpansionController campusExpansion;
        [SerializeField] CampusMinimapHud minimap;
        [SerializeField] CampusFlyoverCamera flyover;
        [SerializeField] DialogueRunner dialogueRunner;
        [SerializeField] NpcInteractable npcVy;
        [SerializeField] NpcInteractable npcTuan;
        [SerializeField] Vector3 campusAdminPos = new Vector3(28.5f, -18.2f, 0f);
        [SerializeField] Vector3 campusGatePos = new Vector3(10.6f, -18.8f, 0f);
        [SerializeField] Vector3 campusCourtyardPos = new Vector3(20.0f, -2.5f, 0f);
        [SerializeField] Vector3 campusToaFGPos = new Vector3(34.5f, 1.0f, 0f);
        [SerializeField] Vector3 campusToaEPos = new Vector3(4.0f, 2.5f, 0f);
        [SerializeField] Vector3 campusCanteenPos = new Vector3(-7.5f, 7.5f, 0f);
        [SerializeField] Vector3 campusToaCPos = new Vector3(-19.0f, 0.5f, 0f);
        [SerializeField] Vector3 campusToaBPos = new Vector3(-30.5f, 0f, 0f);
        [SerializeField] Vector3 campusCivicDoorPos = new Vector3(34.5f, -0.6f, 0f);
        [SerializeField] Vector3 campusB204Pos = new Vector3(245f, -3.2f, 0f);
        [SerializeField] Vector3 campusCardDeskPos = new Vector3(28.5f, -18.4f, 0f);
        [SerializeField] Vector3 campusVyPos = new Vector3(13f, -12.6f, 0f);
        [SerializeField] Vector3 campusTuanPos = new Vector3(-7.5f, 9.6f, 0f);
        [SerializeField] float flyoverSeconds = 15f;
        [SerializeField] float flyoverZoomSize = 17f;

        bool booted;
        bool flyoverPending;
        bool flyoverStarted;
        int campusStep = -1;
        bool staminaHintPlayed;
        DialogueRunner hookedRunner;
        string pendingGuideFlag;
        string pendingGuideDialogueId;
        float guideDelay;
        bool orientationCardShown;
        Coroutine monologueRoutine;

        public Stage CurrentStage => stage;
        public int CampusStepIndex => campusStep;
        public bool HasPendingFlyover => flyoverPending;
        public bool IsFlyoverStarted => flyoverStarted;
        public bool IsObjectiveOverrideActive => StoryObjectiveOverride.HasOverride;
        public bool IsGuideLinePlaying => !string.IsNullOrEmpty(pendingGuideFlag);

        /// <summary>A new-flow save must attend orientation in Tòa F before the B204 lesson.</summary>
        public bool HoldsFirstLesson(SaveSlotData slot)
            => stage == Stage.Campus && slot != null
               && slot.storyFlags.Contains(GameIds.STORY_CAMPUS_FLYOVER)
               && !slot.storyFlags.Contains(GameIds.STORY_ORIENTATION);

        /// <summary>
        /// Play Mode verifier hook: cancels any in-flight overlay and replays the stage
        /// from the persisted flags without changing them.
        /// </summary>
        public void ReloadStageForTesting()
        {
            StopAllCoroutines();
            monologueRoutine = null;
            titleCard?.Cancel();
            monologue?.Hide();
            hometown?.SetCurtainAlpha(0f);
            if (flyover != null && flyover.IsPlaying) flyover.Skip();
            campusStep = -1;
            flyoverPending = false;
            flyoverStarted = false;
            staminaHintPlayed = false;
            pendingGuideFlag = null;
            orientationCardShown = false;
            guideDelay = 0f;
            booted = true;
            StoryObjectiveOverride.Clear(ObjectiveOwner);
            StoryWaypoint.Clear();
            if (chapter1 != null) chapter1.ExternalCameraControl = false;
            RunStage();
        }

        /// <summary>Play Mode verifier hook: runs one frame-equivalent story tick.</summary>
        public void EvaluateNow()
        {
            guideDelay = 0f;
            switch (stage)
            {
                case Stage.DormStreet:
                    TickDormStreet();
                    break;
                case Stage.Campus:
                    TickCampus();
                    break;
            }
            FollowWaypoint();
        }

        public void ConfigureShared(PlayerExplorer explorer, Camera cam, TitleCardUI card,
            InternalMonologueUI mono, WorldQuestBeacon beacon, TMP_FontAsset fontAsset)
        {
            player = explorer;
            mainCamera = cam;
            titleCard = card;
            monologue = mono;
            storyBeacon = beacon;
            font = fontAsset;
        }

        public void ConfigureHometown(HometownStationController controller)
        {
            stage = Stage.HometownStation;
            hometown = controller;
        }

        public void ConfigureDormStreet(DormStreetController controller, PhoneOverlayUI phone)
        {
            stage = Stage.DormStreet;
            dormStreet = controller;
            phoneOverlay = phone;
        }

        public void ConfigureCampus(Chapter1Controller ch1, CampusExpansionController expansion,
            CampusMinimapHud map, CampusFlyoverCamera flyoverCamera, DialogueRunner runner,
            NpcInteractable vy, NpcInteractable tuan)
        {
            stage = Stage.Campus;
            chapter1 = ch1;
            campusExpansion = expansion;
            minimap = map;
            flyover = flyoverCamera;
            dialogueRunner = runner;
            npcVy = vy;
            npcTuan = tuan;
        }

        void Awake()
        {
            if (stage == Stage.Campus)
                PrepareCampusCameraOwnership();
        }

        void OnDestroy()
        {
            StoryWaypoint.Clear();
            StoryObjectiveOverride.Clear(ObjectiveOwner);
            if (chapter1 != null) chapter1.ExternalCameraControl = false;
        }

        IEnumerator Start()
        {
            // Let scene controllers finish their own Start() spawn/teleport work first.
            yield return null;
            booted = true;
            RunStage();
        }

        void Update()
        {
            if (!booted) return;

            switch (stage)
            {
                case Stage.DormStreet:
                    TickDormStreet();
                    break;
                case Stage.Campus:
                    TickCampus();
                    break;
            }
            FollowWaypoint();
        }

        void RunStage()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            switch (stage)
            {
                case Stage.HometownStation:
                    RunHometown(slot);
                    break;
                case Stage.DormStreet:
                    RunDormStreet(slot);
                    break;
                case Stage.Campus:
                    RunCampus(slot);
                    break;
            }
        }

        // ==================== HOMETOWN STATION ====================

        void RunHometown(SaveSlotData slot)
        {
            if (slot.storyFlags.Contains(GameIds.STORY_TITLE_DEPART)) return;

            MarkSeen(slot, GameIds.STORY_TITLE_DEPART);
            string hometownName = GameIds.HometownDisplayName(slot.profile.hometown);

            // Station starts under a short black curtain so the card lands before the player moves.
            if (hometown != null)
            {
                hometown.SetCurtainAlpha(1f);
                StartCoroutine(FadeHometownCurtain());
            }

            ShowCard("Chuyến xe nhập học", $"{hometownName} → TP.HCM", 3.8f, null);
        }

        IEnumerator FadeHometownCurtain()
        {
            const float fadeOutSeconds = 0.4f;
            float elapsedFade = 0f;
            while (elapsedFade < fadeOutSeconds)
            {
                elapsedFade += Time.unscaledDeltaTime;
                hometown.SetCurtainAlpha(1f - Mathf.Clamp01(elapsedFade / fadeOutSeconds));
                yield return null;
            }
            hometown.SetCurtainAlpha(0f);
        }

        // ==================== DORM STREET ====================

        void RunDormStreet(SaveSlotData slot)
        {
            // Only old saves that predate the onboarding layer skip the arrival beat.
            // A new save may already hold PROLOGUE_DONE from the dorm luggage dialogue mid-onboarding.
            bool legacyArrived = !slot.storyFlags.Contains(GameIds.STORY_TITLE_DORM)
                                 && (slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED)
                                     || slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE));

            if (legacyArrived)
            {
                // Old saves that already lived the arrival never replay it.
                MarkSeen(slot, GameIds.STORY_TITLE_DORM);
                MarkSeen(slot, GameIds.STORY_DORM_ARRIVAL);
                if (slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE))
                    MarkSeen(slot, GameIds.STORY_ROOM_FIRST);
            }

            if (slot.storyFlags.Contains(GameIds.STORY_TITLE_DORM))
            {
                PlayDormArrival(slot);
                return;
            }

            MarkSeen(slot, GameIds.STORY_TITLE_DORM);
            ShowCard("Sáng hôm sau", "Xóm trọ Làng Đại học Thủ Đức", 3.6f,
                () => PlayDormArrival(GameSession.Instance.CurrentSlot));
        }

        void PlayDormArrival(SaveSlotData slot)
        {
            if (slot == null) return;
            if (slot.storyFlags.Contains(GameIds.STORY_DORM_ARRIVAL))
            {
                ApplyDormObjective(slot);
                return;
            }

            MarkSeen(slot, GameIds.STORY_DORM_ARRIVAL);
            MarkSeen(slot, GameIds.STORY_PHONE_DAY1);
            phoneOverlay?.RefreshUnreadBadgeFromSlot();
            ApplyDormObjective(slot);
        }

        void ApplyDormObjective(SaveSlotData slot)
        {
            if (slot == null) return;
            if (slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
            {
                ClearObjectiveOverride();
                return;
            }

            StoryObjectiveOverride.Set(ObjectiveOwner,
                "DẪN NHẬP · NGÀY ĐẦU Ở XÓM TRỌ",
                "• Nhặt Balo và Thùng xốp ngay cạnh chân (E / Click).\n• Giữ Shift chạy thử, rồi theo mũi tên gặp Cô Chủ Trọ nhận chìa khóa.");
            UpdateDormTarget(slot);
        }

        /// <summary>Points at the next thing Vy asked for before (or on the way back to) campus.</summary>
        void UpdateDormTarget(SaveSlotData slot)
        {
            if (!slot.storyFlags.Contains(GameIds.STORY_DORM_ARRIVAL)) return;

            var step = FirstDayGuide.Current(slot);
            bool headingToClass = step == FirstDayGuide.Step.RegisterCourses || step == FirstDayGuide.Step.AttendClass;
            bool firstRide = !slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON);

            Transform target = null;
            if (firstRide && !slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
                target = FindLandlady();
            else if (firstRide && slot.pendingFoodBoxOutside)
                target = dormStreet != null && dormStreet.IsCarryingStyrofoamBox
                    ? FindTransform<DormFridgeInteractable>()
                    : FindTransform<PickupStyrofoamBoxInteractable>();
            else if (firstRide || headingToClass)
                target = FindTransform<BusStop08Interactable>();

            if (target != null) SetStoryTarget(target.position);
            else ClearStoryTarget();
        }

        static Transform FindTransform<T>() where T : Component
        {
            var found = FindAnyObjectByType<T>();
            return found != null ? found.transform : null;
        }

        static Transform FindLandlady()
        {
            foreach (var npc in FindObjectsByType<NpcInteractable>(FindObjectsSortMode.None))
                if (npc.InteractableId == "NPC-LANDLADY") return npc.transform;
            return null;
        }

        void TickDormStreet()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            if (slot.storyFlags.Contains(GameIds.STORY_DORM_ARRIVAL) && FirstDayGuide.BusBlockReason(slot) != null)
                TryPlayGuideLine(slot, "dorm");

            if (StoryObjectiveOverride.HasOverride && slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
            {
                ClearObjectiveOverride();
                dormStreet?.RefreshObjectiveBanner();
            }
            UpdateDormTarget(slot);

            if (!slot.storyFlags.Contains(GameIds.STORY_ROOM_FIRST)
                && dormStreet != null
                && dormStreet.CurrentZone == DormStreetZone.DormRoomInterior)
            {
                MarkSeen(slot, GameIds.STORY_ROOM_FIRST);
                ShowMonologue("Căn phòng nhỏ mà ấm. Cất đồ mẹ gửi vào tủ lạnh trước đã.", 4.8f);
            }

            if (!staminaHintPlayed
                && slot.storyFlags.Contains(GameIds.STORY_DORM_ARRIVAL)
                && !slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED)
                && player != null
                && player.CurrentState == PlayerStateId.Sprint)
            {
                staminaHintPlayed = true;
                GameEventManager.RaiseHudHighlightRequested(GameIds.HUD_STAMINA, 2.4f);
                ShowMonologue("Đó — chạy nhanh làm tụt Thể lực. Thanh bên trái đang nháy kìa, thấy chưa?", 3.4f);
            }
        }

        // ==================== CAMPUS ====================

        void PrepareCampusCameraOwnership()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool legacyCampus = slot != null && IsLegacyCampusProgress(slot);
            bool flyoverSeen = slot != null && slot.storyFlags.Contains(GameIds.STORY_CAMPUS_FLYOVER);

            flyoverPending = !legacyCampus && !flyoverSeen;
            if (flyoverPending && chapter1 != null)
                chapter1.ExternalCameraControl = true;
        }

        static bool IsLegacyCampusProgress(SaveSlotData slot)
        {
            bool hasOldProgress = slot.completedQuests.Contains(GameIds.Q_01)
                                  || slot.completedQuests.Contains(GameIds.Q_02)
                                  || slot.storyFlags.Contains(GameIds.FLAG_KNOWS_ROOM_B204);
            if (slot.storyFlags.Contains(GameIds.STORY_ORIENTATION)) return false;
            if (!hasOldProgress) return false;

            // New-flow saves also complete Q-01/Q-02; only treat them as legacy when no STORY_* marker exists.
            return !slot.storyFlags.Contains(GameIds.STORY_TITLE_DEPART)
                   && !slot.storyFlags.Contains(GameIds.STORY_TITLE_DORM)
                   && !slot.storyFlags.Contains(GameIds.STORY_DORM_ARRIVAL)
                   && !slot.storyFlags.Contains(GameIds.STORY_CAMPUS_FLYOVER)
                   && !slot.storyFlags.Contains(GameIds.STORY_CARD_STEP)
                   && !slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON);
        }

        static bool IsFirstLessonDone(SaveSlotData slot)
        {
            return slot != null
                   && (slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON)
                       || slot.completedQuests.Contains(GameIds.Q_01));
        }

        void RunCampus(SaveSlotData slot)
        {
            if (IsLegacyCampusProgress(slot))
            {
                MarkSeen(slot, GameIds.STORY_CAMPUS_FLYOVER);
                MarkSeen(slot, GameIds.STORY_CARD_STEP);
                if (slot.completedQuests.Contains(GameIds.Q_01))
                    MarkSeen(slot, GameIds.STORY_FIRST_LESSON);
                if (chapter1 != null) chapter1.ExternalCameraControl = false;
                flyoverPending = false;
                ClearObjectiveOverride();
                return;
            }

            if (IsFirstLessonDone(slot))
            {
                ContinueAfterFirstLesson(slot);
                return;
            }

            // StoryDirector is the single objective source during onboarding,
            // including while the title card or the flyover is playing.
            campusStep = ResolveCampusStep(slot);
            ApplyCampusStep(slot);

            if (slot.storyFlags.Contains(GameIds.STORY_CAMPUS_FLYOVER))
            {
                flyoverPending = false;
                if (chapter1 != null) chapter1.ExternalCameraControl = false;
                return;
            }

            flyoverPending = true;
            if (chapter1 != null) chapter1.ExternalCameraControl = true;
            ShowCard("ĐH Khoa học Tự nhiên", "Cơ sở 2 · Đông Hòa, Thủ Đức", 3.4f, StartFlyover);
        }

        void StartFlyover()
        {
            flyoverStarted = true;
            var slot = GameSession.Instance.CurrentSlot;
            MarkSeen(slot, GameIds.STORY_CAMPUS_FLYOVER);
            if (chapter1 != null) chapter1.ExternalCameraControl = true;

            if (flyover == null || mainCamera == null)
            {
                EndFlyover();
                return;
            }

            flyover.SetFont(font);
            flyover.Begin(mainCamera,
                new[]
                {
                    campusAdminPos,
                    campusGatePos,
                    campusCourtyardPos,
                    campusToaFGPos,
                    campusToaEPos,
                    campusCanteenPos,
                    campusToaCPos,
                    campusToaBPos
                },
                flyoverSeconds, flyoverZoomSize, EndFlyover);
        }

        void EndFlyover()
        {
            flyoverPending = false;
            flyoverStarted = false;
            if (chapter1 != null) chapter1.ExternalCameraControl = false;
            StartCampusSteps(GameSession.Instance.CurrentSlot);
        }

        int ResolveCampusStep(SaveSlotData slot) => (int)FirstDayGuide.Current(slot);

        void StartCampusSteps(SaveSlotData slot)
        {
            if (slot == null) return;

            if (IsFirstLessonDone(slot))
            {
                ContinueAfterFirstLesson(slot);
                return;
            }

            // Re-apply once the card/flyover finishes so the beacon, minimap target,
            // and the Student Card HUD pulse land where the player can actually see them.
            campusStep = ResolveCampusStep(slot);
            ApplyCampusStep(slot);
        }

        void ContinueAfterFirstLesson(SaveSlotData slot)
        {
            flyoverPending = false;
            if (chapter1 != null) chapter1.ExternalCameraControl = false;
            MarkSeen(slot, GameIds.STORY_FIRST_LESSON);
            MarkSeen(slot, GameIds.STORY_CARD_STEP);

            campusStep = ResolveCampusStep(slot);
            if (campusStep == (int)FirstDayGuide.Step.Finished) FinishCampusOnboarding();
            else ApplyCampusStep(slot);
        }

        void ApplyCampusStep(SaveSlotData slot)
        {
            switch ((FirstDayGuide.Step)campusStep)
            {
                case FirstDayGuide.Step.StudentCard:
                    StoryObjectiveOverride.Set(ObjectiveOwner,
                        "NGÀY ĐẦU · NHẬN THẺ SINH VIÊN",
                        "• Tòa Điều Hành nằm bên phải cổng trường (theo biển '!' vàng) — bấm E nhận Thẻ SV nhựa KHTN.");
                    SetStoryTarget(campusCardDeskPos);
                    GameEventManager.RaiseHudHighlightRequested(GameIds.HUD_STUDENT_CARD, 2.2f);
                    break;
                case FirstDayGuide.Step.Orientation:
                    StoryObjectiveOverride.Set(ObjectiveOwner,
                        "NGÀY ĐẦU · SINH HOẠT CÔNG DÂN",
                        "• Tới Tòa F (phía đông, bên kia Hồ trung tâm) → bấm E ở cửa để vào phòng sinh hoạt.");
                    SetStoryTarget(campusCivicDoorPos);
                    break;
                case FirstDayGuide.Step.FirstLesson:
                    StoryObjectiveOverride.Set(ObjectiveOwner,
                        "NGÀY ĐẦU · BUỔI HỌC ĐẦU TIÊN",
                        "• Tới Tòa B (sau biểu tượng We Love HCMUS) → vào cổng, lên Tầng 2 vào đúng Phòng B204.");
                    SetStoryTarget(campusB204Pos);
                    break;
                case FirstDayGuide.Step.RegisterCourses:
                    StoryObjectiveOverride.Set(ObjectiveOwner,
                        "NGÀY ĐẦU · ĐĂNG KÝ MÔN",
                        "• Theo mũi tên tới Thư viện (Tòa C).\n• Bấm E → chọn 'Đăng ký Tín chỉ' → 'Làm ngay'.");
                    SetQuestTarget(GameIds.RQ_04);
                    break;
                case FirstDayGuide.Step.AttendClass:
                    StoryObjectiveOverride.Set(ObjectiveOwner,
                        "NGÀY ĐẦU · ĐI HỌC MÔN ĐẦU TIÊN",
                        AttendClassDetail());
                    SetQuestTarget(GameIds.RQ_03);
                    break;
            }
            chapter1?.RefreshObjectiveHud();
        }

        static string AttendClassDetail()
        {
            var course = CampusBuildingLecturePortal.TodaysClass();
            string building = CourseCatalog.NormalizeBuildingName(course.buildingName);
            return $"• Theo mũi tên tới {building} → bấm E ở cửa.\n• Vào phòng {CourseCatalog.GetRoomCode(course)} học môn {course.courseName}.";
        }

        void SetQuestTarget(string questId)
        {
            var destination = QuestGuidance.FindTargetFor(questId);
            if (destination != null) SetStoryTarget(destination.position);
            else ClearStoryTarget();
        }

        void TickCampus()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            RefreshCompanionDialoguePaths(slot);
            if (campusStep < 0 || flyoverPending) return;

            var next = ResolveCampusStep(slot);
            if (next != campusStep)
            {
                if (campusStep == (int)FirstDayGuide.Step.StudentCard) MarkSeen(slot, GameIds.STORY_CARD_STEP);
                campusStep = next;
                if (next == (int)FirstDayGuide.Step.Finished) FinishCampusOnboarding();
                else ApplyCampusStep(slot);
            }

            TickCampusGuide(slot);
        }

        void TickCampusGuide(SaveSlotData slot)
        {
            var zone = chapter1 != null ? chapter1.CurrentZone : Chapter1Zone.CourtyardArea01;
            bool outdoors = zone == Chapter1Zone.CourtyardArea01;
            switch ((FirstDayGuide.Step)campusStep)
            {
                case FirstDayGuide.Step.StudentCard:
                    if (outdoors) TryPlayGuideLine(slot, "card");
                    break;
                case FirstDayGuide.Step.Orientation:
                    if (outdoors) TryPlayGuideLine(slot, "toaf");
                    else if (zone == Chapter1Zone.CivicHallToaF) PlayOrientation(slot);
                    break;
                case FirstDayGuide.Step.RegisterCourses:
                    TryPlayGuideLine(slot, "register");
                    break;
                case FirstDayGuide.Step.AttendClass:
                    TryPlayGuideLine(slot, "class");
                    break;
                case FirstDayGuide.Step.Finished:
                    if (slot.storyFlags.Contains(GameIds.STORY_GUIDE_DONE)
                        && slot.storyFlags.Contains(GameIds.STORY_ORIENTATION))
                        TryPlayGuideLine(slot, "free");
                    break;
            }
        }

        void PlayOrientation(SaveSlotData slot)
        {
            if (!orientationCardShown)
            {
                orientationCardShown = true;
                ShowCard("Sinh hoạt công dân", "Tòa F · Tuần lễ đầu khóa", 2.6f, null);
                return;
            }
            StartGuideDialogue("orientation", GameIds.STORY_ORIENTATION);
        }

        // ==================== VY (NHÂN VẬT DẪN CHUYỆN) ====================

        void TryPlayGuideLine(SaveSlotData slot, string key)
        {
            string flag = GameIds.STORY_VY_PREFIX + key.ToUpperInvariant();
            if (slot.storyFlags.Contains(flag)) return;
            StartGuideDialogue(key, flag);
        }

        /// <summary>Opens a guide dialogue once the screen is free. Closing or skipping it records the flag.</summary>
        void StartGuideDialogue(string key, string flag)
        {
            if (IsGuideLinePlaying) return;
            if (InputContextManager.Current != InputContext.Exploration || (titleCard != null && titleCard.IsPlaying)) return;
            guideDelay -= Time.unscaledDeltaTime;
            if (guideDelay > 0f) return;

            var runner = HookRunner();
            if (runner == null) return;
            pendingGuideFlag = flag;
            pendingGuideDialogueId = "DIA_VY_GUIDE_" + key.ToUpperInvariant();
            if (!runner.StartDialogueFromResource("Content/Dialogues/story_vy_" + key))
                pendingGuideFlag = null;
        }

        DialogueRunner HookRunner()
        {
            if (hookedRunner != null) return hookedRunner;
            hookedRunner = dialogueRunner != null ? dialogueRunner : FindAnyObjectByType<DialogueRunner>();
            if (hookedRunner == null) return null;
            hookedRunner.OnDialogueCompleted += HandleGuideClosed;
            hookedRunner.OnDialogueCancelled += HandleGuideClosed;
            return hookedRunner;
        }

        void HandleGuideClosed(string dialogueId)
        {
            if (!IsGuideLinePlaying || dialogueId != pendingGuideDialogueId) return;
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null) MarkSeen(slot, pendingGuideFlag);
            pendingGuideFlag = null;
            guideDelay = 0.4f;
        }

        void RefreshCompanionDialoguePaths(SaveSlotData slot)
        {
            if (slot == null || npcTuan == null) return;
            if (slot.unlockedMemories.Contains(GameIds.MEM_04)
                && npcTuan.DialogueResourcePath.EndsWith("npc02_tuan_intro"))
                npcTuan.SetDialoguePath(TuanChatPath);
        }

        void FinishCampusOnboarding()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && (slot.completedQuests.Contains(GameIds.Q_01)
                || slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON)))
            {
                MarkSeen(slot, GameIds.STORY_FIRST_LESSON);
                MarkSeen(slot, GameIds.STORY_CARD_STEP);
            }

            campusStep = (int)FirstDayGuide.Step.Finished;
            if (slot != null && slot.storyFlags.Contains(GameIds.STORY_ORIENTATION))
                MarkSeen(slot, GameIds.STORY_GUIDE_DONE);
            ClearObjectiveOverride();
            chapter1?.RefreshObjectiveHud();
            campusExpansion?.RefreshObjectiveText();
            ClearStoryTarget();
            RefreshCompanionDialoguePaths(slot);
        }

        // ==================== SHARED HELPERS ====================

        void ShowCard(string title, string subtitle, float seconds, System.Action completed)
        {
            if (titleCard == null)
            {
                completed?.Invoke();
                return;
            }
            titleCard.Show(title, subtitle, seconds, completed);
        }

        void ShowMonologue(string line, float seconds)
        {
            if (monologue == null) return;
            monologue.Show(line, seconds);
        }

        void SetStoryTarget(Vector3 worldPos)
        {
            StoryWaypoint.Set(worldPos);
            if (minimap != null)
            {
                // The minimap only draws the campus grounds, so mark the outdoor entrance for indoor targets.
                var entrance = StoryWaypoint.NextDoor(campusGatePos, worldPos);
                minimap.SetStoryTarget(entrance != null ? entrance.position : worldPos);
            }
            FollowWaypoint();
        }

        void ClearStoryTarget()
        {
            StoryWaypoint.Clear();
            minimap?.ClearStoryTarget();
            SetBeacon(Vector3.zero, false);
        }

        void FollowWaypoint()
        {
            if (!StoryWaypoint.HasTarget || player == null) return;
            SetBeacon(StoryWaypoint.Resolve(player.transform.position), true);
        }

        void SetBeacon(Vector3 worldPos, bool visible)
        {
            if (storyBeacon == null) return;
            if (visible)
            {
                storyBeacon.transform.position = worldPos;
                if (!storyBeacon.gameObject.activeSelf) storyBeacon.gameObject.SetActive(true);
                storyBeacon.RefreshVisibility();
            }
            else if (storyBeacon.gameObject.activeSelf)
            {
                storyBeacon.gameObject.SetActive(false);
            }
        }

        void ClearObjectiveOverride()
        {
            StoryObjectiveOverride.Clear(ObjectiveOwner);
        }

        void MarkSeen(SaveSlotData slot, string flag)
        {
            if (slot == null || string.IsNullOrEmpty(flag)) return;
            if (slot.storyFlags.Contains(flag)) return;
            slot.storyFlags.Add(flag);
            GameSession.Instance.SaveCurrentSlot();
        }
    }
}
