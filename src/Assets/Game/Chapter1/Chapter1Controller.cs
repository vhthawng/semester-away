using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Orchestrates the Giai đoạn 1 onboarding on the full Đông Hòa Campus + 3-floor Tòa B (AREA-03)
    /// + B204 classroom. Integrates Student Smartphone (Mom messages & Schedule), live corner Minimap,
    /// optional Q-02 (Vy), mandatory Q-01 first lesson at B204, and chalkboard chalk trace.
    /// </summary>
    public sealed class Chapter1Controller : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] Camera mainCamera;
        [SerializeField] NpcInteractable npcVy;
        [SerializeField] DialogueRunner dialogueRunner;
        [SerializeField] RoomSearchMinigame roomSearch;
        [SerializeField] PhoneOverlayUI phoneOverlay;
        [SerializeField] PauseAndMapOverlayUI pauseMapOverlay;
        [SerializeField] GameObject chalkTraceObject;

        [Header("HUD Objective Banner")]
        [SerializeField] TextMeshProUGUI objectiveTitleText;
        [SerializeField] TextMeshProUGUI objectiveDetailText;

        [Header("Zone Spawn Points")]
        [SerializeField] Vector3 courtyardSpawnPos = new Vector3(10.6f, -15.5f, 0f);
        [SerializeField] Vector3 floor1SpawnPos = new Vector3(111.8f, 0.0f, 0f);
        [SerializeField] Vector3 floor2SpawnPos = new Vector3(151.8f, 0.0f, 0f);
        [SerializeField] Vector3 floor3SpawnPos = new Vector3(191.8f, 0.0f, 0f);
        [SerializeField] Vector3 classroomSpawnPos = new Vector3(245f, -3.2f, 0f);
        [SerializeField] Vector3 civicHallSpawnPos = new Vector3(290f, -3.2f, 0f);

        Chapter1Zone currentZone = Chapter1Zone.CourtyardArea01;
        bool b204DialoguePending;

        public Chapter1Zone CurrentZone => currentZone;
        public bool IsChalkTraceVisible => chalkTraceObject != null && chalkTraceObject.activeSelf;
        public string CurrentObjectiveDetail => objectiveDetailText != null ? objectiveDetailText.text : "";
        public string CurrentObjectiveTitle => objectiveTitleText != null ? objectiveTitleText.text : "";

        /// <summary>
        /// When true the story flyover owns the camera and LateUpdate stops pulling it to the player.
        /// </summary>
        public bool ExternalCameraControl { get; set; }

        public void WireReferences(
            PlayerExplorer explorer, Camera cam, NpcInteractable vy, DialogueRunner runner,
            RoomSearchMinigame mg03, PhoneOverlayUI phone, PauseAndMapOverlayUI pauseMap,
            GameObject chalkObj, TextMeshProUGUI objTitle, TextMeshProUGUI objDetail)
        {
            player = explorer;
            mainCamera = cam;
            npcVy = vy;
            dialogueRunner = runner;
            roomSearch = mg03;
            phoneOverlay = phone;
            pauseMapOverlay = pauseMap;
            chalkTraceObject = chalkObj;
            objectiveTitleText = objTitle;
            objectiveDetailText = objDetail;
        }

        void OnEnable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted += HandleDialogueCompleted;
            if (phoneOverlay != null) phoneOverlay.OnPhoneStateChanged += HandlePhoneChanged;
            StoryObjectiveOverride.Changed += RefreshObjectiveHud;
        }

        void OnDisable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted -= HandleDialogueCompleted;
            if (phoneOverlay != null) phoneOverlay.OnPhoneStateChanged -= HandlePhoneChanged;
            StoryObjectiveOverride.Changed -= RefreshObjectiveHud;
        }

        void Start()
        {
            EnsureActiveSessionForStandaloneRun();
            RestoreSavedSpawnZone();
            RefreshChalkTrace();
            RefreshVyDialogueState();
            RefreshObjectiveHud();

            // Red notification dot alerts player to unread Mom message on Phone (no forced blocking popup!)
            if (phoneOverlay != null)
                phoneOverlay.RefreshUnreadBadgeFromSlot();
        }

        void LateUpdate()
        {
            UpdateLiveCampusAreaId();
            if (ExternalCameraControl) return;
            SnapCameraToPlayer(false);
        }

        void HandlePhoneChanged()
        {
            RefreshObjectiveHud();
        }

        void UpdateLiveCampusAreaId()
        {
            if (currentZone != Chapter1Zone.CourtyardArea01 || player == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null || slot.currentChapter >= 5) return;

            Vector3 p = player.transform.position;
            if (p.y < -10.5f) slot.currentAreaId = GameIds.AREA_01;
            else if (p.x < 0f && p.y > 6.5f) slot.currentAreaId = GameIds.AREA_05;
            else slot.currentAreaId = GameIds.AREA_02;
        }

        void EnsureActiveSessionForStandaloneRun()
        {
            if (GameSession.Instance.CurrentSlot == null)
            {
                var fallback = SaveSlotData.CreateNew(1, new PlayerProfile { playerName = "Tân sinh viên" });
                GameSession.Instance.LoadSlot(fallback);
            }
        }

        void RestoreSavedSpawnZone()
        {
            var slot = GameSession.Instance.CurrentSlot;
            string spawn = slot != null ? slot.safeSpawnId : "";
            if (spawn == "corridor_floor1") TeleportImmediate(Chapter1Zone.CorridorFloor1, floor1SpawnPos, false);
            else if (spawn == "corridor_floor2") TeleportImmediate(Chapter1Zone.CorridorFloor2, floor2SpawnPos, false);
            else if (spawn == "corridor_floor3") TeleportImmediate(Chapter1Zone.CorridorFloor3, floor3SpawnPos, false);
            else if (spawn == "b204_inside") TeleportImmediate(Chapter1Zone.ClassroomB204Area03, classroomSpawnPos, false);
            else if (spawn == "toaf_inside") TeleportImmediate(Chapter1Zone.CivicHallToaF, civicHallSpawnPos, false);
            else if (spawn == "gym_inside") TeleportImmediate(Chapter1Zone.GymnasiumInterior, new Vector3(340f, -4.3f, 0f), false);
            else if (spawn == "library_inside") TeleportImmediate(Chapter1Zone.LibraryInterior, new Vector3(412.2f, -4.45f, 0f), false);
            else TeleportImmediate(Chapter1Zone.CourtyardArea01, courtyardSpawnPos, false);
        }

        public void TransitionPlayerToZone(Chapter1Zone zone, Vector3 position)
        {
            TeleportImmediate(zone, position, true);
        }

        void TeleportImmediate(Chapter1Zone zone, Vector3 position, bool persistSafeSpawn)
        {
            currentZone = zone;
            if (player != null)
                player.transform.position = position;

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && persistSafeSpawn)
            {
                slot.currentAreaId = zone == Chapter1Zone.CourtyardArea01 ? GameIds.AREA_01
                    : zone == Chapter1Zone.CivicHallToaF ? GameIds.AREA_02 : GameIds.AREA_03;
                slot.safeSpawnId = zone switch
                {
                    Chapter1Zone.CorridorFloor1 => "corridor_floor1",
                    Chapter1Zone.CorridorFloor2 => "corridor_floor2",
                    Chapter1Zone.CorridorFloor3 => "corridor_floor3",
                    Chapter1Zone.ClassroomB204Area03 => "b204_inside",
                    Chapter1Zone.CivicHallToaF => "toaf_inside",
                    Chapter1Zone.GymnasiumInterior => "gym_inside",
                    Chapter1Zone.LibraryInterior => "library_inside",
                    Chapter1Zone.AcademicCorridor => "courtyard_entrance",
                    _ => "courtyard_entrance"
                };
                GameSession.Instance.SaveCurrentSlot();
            }

            if (roomSearch != null)
            {
                if (zone == Chapter1Zone.CorridorFloor1) roomSearch.EnterCorridorState(1);
                else if (zone == Chapter1Zone.CorridorFloor2) roomSearch.EnterCorridorState(2);
                else if (zone == Chapter1Zone.CorridorFloor3) roomSearch.EnterCorridorState(3);
                else roomSearch.ExitCorridorState();
            }

            if (mainCamera != null)
            {
                if (zone == Chapter1Zone.ClassroomB204Area03 || zone == Chapter1Zone.CivicHallToaF)
                {
                    mainCamera.backgroundColor = new Color(0.16f, 0.14f, 0.12f, 1f); // Cozy dark interior framing
                    mainCamera.orthographicSize = 6.2f;
                }
                else if (zone == Chapter1Zone.GymnasiumInterior)
                {
                    mainCamera.backgroundColor = new Color(0.09f, 0.16f, 0.24f, 1f);
                    mainCamera.orthographicSize = 6.0f; // Exact 1:1 outdoor character scale (no scale-down)
                }
                else if (zone == Chapter1Zone.LibraryInterior)
                {
                    mainCamera.backgroundColor = new Color(0.12f, 0.16f, 0.21f, 1f);
                    mainCamera.orthographicSize = 6.0f; // Exact 1:1 outdoor character scale
                }
                else if (zone == Chapter1Zone.CourtyardArea01)
                {
                    mainCamera.backgroundColor = new Color(0.87f, 0.90f, 0.83f, 1f);
                    mainCamera.orthographicSize = 6.0f;
                }
                else
                {
                    mainCamera.backgroundColor = new Color(0.62f, 0.74f, 0.56f, 1f); // Campus greenery outside balcony
                    mainCamera.orthographicSize = 5.4f;
                }
            }

            if (player != null)
            {
                var detector = player.GetComponent<InteractionDetector>();
                if (detector != null) detector.ForceRefresh();
            }

            SnapCameraToPlayer(true);
            RefreshObjectiveHud();
        }

        public void EnterClassroomB204(PlayerExplorer explorer)
        {
            TeleportImmediate(Chapter1Zone.ClassroomB204Area03, classroomSpawnPos, true);

            var slot = GameSession.Instance.CurrentSlot;
            bool alreadyCompleted = slot != null && (slot.completedQuests.Contains(GameIds.Q_01)
                || slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON));
            var story = FindAnyObjectByType<Story.StoryDirector>();
            if (!alreadyCompleted && story != null && story.HoldsFirstLesson(slot))
            {
                GameEventManager.RaiseSystemToast("Dự sinh hoạt công dân ở tòa F trước đã.", ToastSeverity.Info);
                RefreshChalkTrace();
            }
            else if (!alreadyCompleted && dialogueRunner != null)
            {
                b204DialoguePending = true;
                dialogueRunner.StartDialogueFromResource("Content/Dialogues/ch1_classroom_b204_welcome");
            }
            else
            {
                RefreshChalkTrace();
            }
        }

        void HandleDialogueCompleted(string dialogueId)
        {
            if (dialogueId == "DIA_CH1_B204_WELCOME" || b204DialoguePending)
            {
                b204DialoguePending = false;
                var slot = GameSession.Instance.CurrentSlot;
                if (slot != null)
                {
                    if (!slot.wonMinigames.Contains(GameIds.MG_03)) slot.wonMinigames.Add(GameIds.MG_03);
                    if (!slot.storyFlags.Contains(GameIds.FLAG_KNOWS_ROOM_B204)) slot.storyFlags.Add(GameIds.FLAG_KNOWS_ROOM_B204);
                    if (!slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON)) slot.storyFlags.Add(GameIds.STORY_FIRST_LESSON);
                    GameSession.Instance.SaveCurrentSlot();
                }
            }
            else if (dialogueId == "DIA_VY_Q02_INTRO")
            {
                var slot = GameSession.Instance.CurrentSlot;
                if (slot != null && !slot.storyFlags.Contains(GameIds.FLAG_KNOWS_ROOM_B204))
                {
                    slot.storyFlags.Add(GameIds.FLAG_KNOWS_ROOM_B204);
                    GameSession.Instance.SaveCurrentSlot();
                }
            }

            RefreshChalkTrace();
            RefreshVyDialogueState();
            RefreshObjectiveHud();
        }

        public bool KnowsRoomB204()
        {
            var slot = GameSession.Instance.CurrentSlot;
            return slot != null && (
                slot.storyFlags.Contains(GameIds.FLAG_KNOWS_ROOM_B204) ||
                slot.storyFlags.Contains(GameIds.FLAG_READ_SCHEDULE_BOARD) ||
                slot.completedQuests.Contains(GameIds.Q_02) ||
                slot.completedQuests.Contains(GameIds.Q_01));
        }

        public void RefreshChalkTrace()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool hasChalk = slot != null && (
                slot.storyFlags.Contains(GameIds.FLAG_CHALK_TRACE_AREA03) ||
                slot.completedQuests.Contains(GameIds.Q_01));
            if (chalkTraceObject != null)
                chalkTraceObject.SetActive(hasChalk);
        }

        public void RefreshVyDialogueState()
        {
            if (npcVy == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            bool q2Done = slot != null && slot.completedQuests.Contains(GameIds.Q_02);
            bool q1Done = slot != null && slot.completedQuests.Contains(GameIds.Q_01);
            bool homeTalk = slot != null && slot.storyFlags.Contains(GameIds.FLAG_HOME_TALK);

            string path = "Content/Dialogues/npc01_vy_intro";
            if (q2Done && q1Done) path = "Content/Dialogues/ch1_vy_after_both";
            else if (q2Done && homeTalk) path = "Content/Dialogues/ch1_vy_after_q02_hometalk";
            else if (q2Done) path = "Content/Dialogues/ch1_vy_after_q02";

            npcVy.SetDialoguePath(path);
        }

        public void RefreshObjectiveHud()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            var hud = FindAnyObjectByType<UI.CharacterPlaygroundHud>();
            if (hud != null) hud.RefreshLabels();

            if (StoryObjectiveOverride.HasOverride)
            {
                if (objectiveTitleText != null) objectiveTitleText.text = StoryObjectiveOverride.Title;
                if (objectiveDetailText != null) objectiveDetailText.text = StoryObjectiveOverride.Detail;
                return;
            }

            bool q1Done = slot.completedQuests.Contains(GameIds.Q_01)
                || slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON);
            bool knows = KnowsRoomB204();

            if (objectiveTitleText != null)
                objectiveTitleText.text = "Mục tiêu · Học kỳ 1";

            if (objectiveDetailText != null)
            {
                if (q1Done)
                {
                    objectiveDetailText.text = "Nhận nhiệm vụ lặp lại (dấu ! vàng trên bản đồ) để kiếm Xu, cân bằng Thể lực – Tinh thần – Kiến thức.";
                }
                else if (knows)
                {
                    objectiveDetailText.text = "• Vào Tòa B → lên Tầng 2 tìm Phòng B204 cho buổi học đầu tiên\n• Có thể trò chuyện làm quen với Vy gần lối vào sân";
                }
                else
                {
                    objectiveDetailText.text = "• Mở Điện thoại [P] xem tin Mẹ & Lịch học\n• Tới Tòa B → lên Tầng 2 tìm Phòng B204";
                }
            }
        }

        void SnapCameraToPlayer(bool instant)
        {
            if (mainCamera == null || player == null) return;
            Vector3 target = player.transform.position;
            float cx, cy;
            if (currentZone == Chapter1Zone.CorridorFloor1)
            {
                cx = Mathf.Clamp(target.x, 116.5f, 127.5f);
                cy = Mathf.Clamp(target.y, -0.6f, 1.2f);
            }
            else if (currentZone == Chapter1Zone.CorridorFloor2)
            {
                cx = Mathf.Clamp(target.x, 156.5f, 167.5f);
                cy = Mathf.Clamp(target.y, -0.6f, 1.2f);
            }
            else if (currentZone == Chapter1Zone.CorridorFloor3)
            {
                cx = Mathf.Clamp(target.x, 196.5f, 207.5f);
                cy = Mathf.Clamp(target.y, -0.6f, 1.2f);
            }
            else if (currentZone == Chapter1Zone.ClassroomB204Area03)
            {
                cx = Mathf.Clamp(target.x, 241.5f, 248.5f);
                cy = Mathf.Clamp(target.y, -0.6f, 1.0f);
            }
            else if (currentZone == Chapter1Zone.CivicHallToaF)
            {
                cx = Mathf.Clamp(target.x, 286.5f, 293.5f);
                cy = Mathf.Clamp(target.y, -0.6f, 1.0f);
            }
            else if (currentZone == Chapter1Zone.GymnasiumInterior)
            {
                cx = Mathf.Clamp(target.x, 329.5f, 350.5f);
                cy = Mathf.Clamp(target.y, -1.6f, 3.0f);
            }
            else if (currentZone == Chapter1Zone.LibraryInterior)
            {
                cx = Mathf.Clamp(target.x, 390.5f, 409.5f);
                cy = Mathf.Clamp(target.y, -1.5f, 2.8f);
            }
            else if (currentZone == Chapter1Zone.AcademicCorridor)
            {
                cx = Mathf.Clamp(target.x, 476.5f, 487.5f);
                cy = Mathf.Clamp(target.y, -0.6f, 1.2f);
            }
            else
            {
                cx = Mathf.Clamp(target.x, -42.0f, 44.0f);
                cy = Mathf.Clamp(target.y, -18.5f, 24.5f);
            }

            Vector3 desired = new Vector3(cx, cy, -10f);
            mainCamera.transform.position = instant
                ? desired
                : Vector3.Lerp(mainCamera.transform.position, desired, Time.deltaTime * 10f);
        }
    }
}
