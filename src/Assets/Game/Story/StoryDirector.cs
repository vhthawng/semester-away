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
        [SerializeField] Vector3 dormLuggagePos = new Vector3(-18.6f, -0.45f, 0f);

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
        Coroutine monologueRoutine;

        public Stage CurrentStage => stage;
        public int CampusStepIndex => campusStep;
        public bool HasPendingFlyover => flyoverPending;
        public bool IsFlyoverStarted => flyoverStarted;
        public bool IsObjectiveOverrideActive => StoryObjectiveOverride.HasOverride;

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
            booted = true;
            StoryObjectiveOverride.Clear(ObjectiveOwner);
            if (chapter1 != null) chapter1.ExternalCameraControl = false;
            RunStage();
        }

        /// <summary>Play Mode verifier hook: runs one frame-equivalent story tick.</summary>
        public void EvaluateNow()
        {
            switch (stage)
            {
                case Stage.DormStreet:
                    TickDormStreet();
                    break;
                case Stage.Campus:
                    TickCampus();
                    break;
            }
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

            if (monologueRoutine != null) StopCoroutine(monologueRoutine);
            monologueRoutine = StartCoroutine(DormArrivalMonologue());
        }

        IEnumerator DormArrivalMonologue()
        {
            yield return new WaitForSecondsRealtime(0.5f);
            ShowMonologue("Con hẻm nhỏ dẫn vào xóm trọ lạ hoắc. Đây là Thủ Đức rồi...", 3.6f);
            yield return new WaitForSecondsRealtime(3.8f);
            ShowMonologue("Balo và thùng xốp vẫn nằm cạnh chân. Nhặt lên đi, rồi giữ Shift chạy thử một đoạn cho quen.", 4.6f);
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
                "• Nhặt Balo và Thùng xốp ngay cạnh chân (E / Click).\n• Giữ Shift chạy thử, rồi gặp Cô Chủ Trọ nhận chìa khóa P.204.");

            SetBeacon(dormLuggagePos, true);
        }

        void TickDormStreet()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            if (StoryObjectiveOverride.HasOverride && slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
            {
                ClearObjectiveOverride();
                dormStreet?.RefreshObjectiveBanner();
                SetBeacon(Vector3.zero, false);
            }

            if (!slot.storyFlags.Contains(GameIds.STORY_ROOM_FIRST)
                && dormStreet != null
                && dormStreet.CurrentZone == DormStreetZone.DormRoomInterior)
            {
                MarkSeen(slot, GameIds.STORY_ROOM_FIRST);
                ShowMonologue("Phòng P.204 nhỏ mà ấm. Cất thùng đồ ăn vô tủ lạnh mini rồi sắp balo cho ngày mai thôi.", 4.8f);
                SetBeacon(Vector3.zero, false);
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
                FinishCampusOnboarding();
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

        int ResolveCampusStep(SaveSlotData slot)
        {
            bool hasCard = PlayerStatsManager.Instance != null && PlayerStatsManager.Instance.HasStudentCard;
            if (!hasCard && !slot.storyFlags.Contains(GameIds.STORY_CARD_STEP))
                return 0;
            return 1;
        }

        void StartCampusSteps(SaveSlotData slot)
        {
            if (slot == null) return;

            if (IsFirstLessonDone(slot))
            {
                FinishCampusOnboarding();
                return;
            }

            // Re-apply once the card/flyover finishes so the beacon, minimap target,
            // and the Student Card HUD pulse land where the player can actually see them.
            campusStep = ResolveCampusStep(slot);
            ApplyCampusStep(slot);
        }

        void ApplyCampusStep(SaveSlotData slot)
        {
            switch (campusStep)
            {
                case 0:
                    StoryObjectiveOverride.Set(ObjectiveOwner,
                        "DẪN NHẬP · NHẬN THẺ SINH VIÊN",
                        "• Tòa Điều Hành nằm bên phải cổng trường (theo biển '!' vàng) — bấm E nhận Thẻ SV nhựa KHTN.\n• Có thẻ rồi mới vào Tòa B tìm phòng B204.");
                    SetStoryTarget(campusCardDeskPos);
                    GameEventManager.RaiseHudHighlightRequested(GameIds.HUD_STUDENT_CARD, 2.2f);
                    break;
                case 1:
                    StoryObjectiveOverride.Set(ObjectiveOwner,
                        "DẪN NHẬP · TÌM PHÒNG HỌC & BUỔI HỌC ĐẦU TIÊN",
                        "• Tới Tòa B (sau biểu tượng We Love HCMUS) → vào cổng, lên Tầng 2 tìm đúng Phòng B204.\n• Vào lớp B204 dự buổi học đầu tiên — Vy sẽ chỉ bốn chỉ số trên HUD.");
                    SetStoryTarget(campusToaBPos);
                    break;
            }
        }

        void TickCampus()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            RefreshCompanionDialoguePaths(slot);
            if (campusStep < 0) return;

            switch (campusStep)
            {
                case 0:
                    if (PlayerStatsManager.Instance != null && PlayerStatsManager.Instance.HasStudentCard)
                    {
                        MarkSeen(slot, GameIds.STORY_CARD_STEP);
                        campusStep = 1;
                        ApplyCampusStep(slot);
                    }
                    break;
                case 1:
                    if (IsFirstLessonDone(slot))
                        FinishCampusOnboarding();
                    break;
            }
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

            campusStep = 3;
            ClearObjectiveOverride();
            chapter1?.RefreshObjectiveHud();
            campusExpansion?.RefreshObjectiveText();
            SetBeacon(Vector3.zero, false);
            minimap?.ClearStoryTarget();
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
            minimap?.SetStoryTarget(worldPos);
            SetBeacon(worldPos, true);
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
