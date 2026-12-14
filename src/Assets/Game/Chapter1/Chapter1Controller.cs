using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// Orchestrates Chapter 1 on the full Đông Hòa Campus + 3-floor Tòa B (AREA-03) + B204 classroom.
    /// Integrates Student Smartphone (Mom messages & Schedule), live corner Minimap, order-independent
    /// Q-01/Q-02 progression, chalkboard chalk trace, and Chapter 1->2 gate.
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

        [Header("Chapter Gate Modal")]
        [SerializeField] GameObject gateModalRoot;
        [SerializeField] TextMeshProUGUI gateTitleText;
        [SerializeField] TextMeshProUGUI gateBodyText;
        [SerializeField] Button gateStayButton;
        [SerializeField] TextMeshProUGUI gateStayLabel;
        [SerializeField] Button gateProceedButton;

        [Header("Zone Spawn Points")]
        [SerializeField] Vector3 courtyardSpawnPos = new Vector3(10.6f, -15.5f, 0f);
        [SerializeField] Vector3 floor1SpawnPos = new Vector3(111.8f, 0.0f, 0f);
        [SerializeField] Vector3 floor2SpawnPos = new Vector3(151.8f, 0.0f, 0f);
        [SerializeField] Vector3 floor3SpawnPos = new Vector3(191.8f, 0.0f, 0f);
        [SerializeField] Vector3 classroomSpawnPos = new Vector3(245f, -3.2f, 0f);

        Chapter1Zone currentZone = Chapter1Zone.CourtyardArea01;
        bool b204DialoguePending;

        public Chapter1Zone CurrentZone => currentZone;
        public bool IsChalkTraceVisible => chalkTraceObject != null && chalkTraceObject.activeSelf;
        public bool IsGateModalOpen => gateModalRoot != null && gateModalRoot.activeSelf;
        public string CurrentObjectiveDetail => objectiveDetailText != null ? objectiveDetailText.text : "";

        public void WireReferences(
            PlayerExplorer explorer, Camera cam, NpcInteractable vy, DialogueRunner runner,
            RoomSearchMinigame mg03, PhoneOverlayUI phone, PauseAndMapOverlayUI pauseMap,
            GameObject chalkObj, TextMeshProUGUI objTitle, TextMeshProUGUI objDetail,
            GameObject gRoot, TextMeshProUGUI gTitle, TextMeshProUGUI gBody,
            Button gStayBtn, TextMeshProUGUI gStayLbl, Button gProceedBtn)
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
            gateModalRoot = gRoot;
            gateTitleText = gTitle;
            gateBodyText = gBody;
            gateStayButton = gStayBtn;
            gateStayLabel = gStayLbl;
            gateProceedButton = gProceedBtn;
        }

        void Awake()
        {
            if (gateStayButton != null) gateStayButton.onClick.AddListener(CloseGateModal);
            if (gateProceedButton != null) gateProceedButton.onClick.AddListener(ConfirmAdvanceToChapter2);
            if (gateModalRoot != null) gateModalRoot.SetActive(false);
        }

        void OnEnable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted += HandleDialogueCompleted;
            if (phoneOverlay != null) phoneOverlay.OnPhoneStateChanged += HandlePhoneChanged;
        }

        void OnDisable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted -= HandleDialogueCompleted;
            if (phoneOverlay != null) phoneOverlay.OnPhoneStateChanged -= HandlePhoneChanged;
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

        void Update()
        {
            if (IsGateModalOpen && Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
                CloseGateModal();
        }

        void LateUpdate()
        {
            UpdateLiveCampusAreaId();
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
            else if (p.x > 12.5f && p.y > -4.0f) slot.currentAreaId = GameIds.AREA_06;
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
                slot.currentAreaId = zone == Chapter1Zone.CourtyardArea01 ? GameIds.AREA_01 : GameIds.AREA_03;
                slot.safeSpawnId = zone switch
                {
                    Chapter1Zone.CorridorFloor1 => "corridor_floor1",
                    Chapter1Zone.CorridorFloor2 => "corridor_floor2",
                    Chapter1Zone.CorridorFloor3 => "corridor_floor3",
                    Chapter1Zone.ClassroomB204Area03 => "b204_inside",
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
                if (zone == Chapter1Zone.ClassroomB204Area03)
                {
                    mainCamera.backgroundColor = new Color(0.16f, 0.14f, 0.12f, 1f); // Cozy dark interior framing
                    mainCamera.orthographicSize = 6.2f;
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
            bool alreadyCompleted = slot != null && slot.completedQuests.Contains(GameIds.Q_01);
            if (!alreadyCompleted && dialogueRunner != null)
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

            bool q1Done = slot.completedQuests.Contains(GameIds.Q_01);
            bool q2Done = slot.completedQuests.Contains(GameIds.Q_02);
            bool knows = KnowsRoomB204();

            if (objectiveTitleText != null)
            {
                objectiveTitleText.text = slot.currentChapter >= 2
                    ? "Mục tiêu · Chương 2: Hòa nhập"
                    : "Mục tiêu · Chương 1: Ngày đầu";
            }

            if (objectiveDetailText != null)
            {
                if (slot.currentChapter >= 2)
                {
                    objectiveDetailText.text = "Đã mở Chương 2! Mở Điện thoại [P] xem tin nhắn Mẹ.";
                }
                else if (q1Done && q2Done)
                {
                    objectiveDetailText.text = "Đã xong Q-01 (B204) & Q-02 (Vy). Ra Cổng trường để sang Chương 2!";
                }
                else if (!q1Done && !q2Done)
                {
                    objectiveDetailText.text = knows
                        ? "• Vào Tòa B → lên Tầng 2 tìm Phòng B204\n• Trò chuyện với Vy gần lối vào sân"
                        : "• Mở Điện thoại [P] xem tin Mẹ & Lịch học\n• Gặp bạn cùng lớp Vy trên trục cổng chính";
                }
                else if (!q1Done)
                {
                    objectiveDetailText.text = "Đã quen Vy (Q-02). Tiếp theo: Tới Tòa B (We Love HCMUS) → Tầng 2 tìm B204.";
                }
                else
                {
                    objectiveDetailText.text = "Đã tìm thấy Phòng B204 (Q-01). Tiếp theo: Trò chuyện với Vy gần cổng chính.";
                }
            }
        }

        public void OpenChapterGateModal()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool q1Done = slot != null && slot.completedQuests.Contains(GameIds.Q_01);
            bool q2Done = slot != null && slot.completedQuests.Contains(GameIds.Q_02);
            bool ready = q1Done && q2Done;

            if (gateTitleText != null)
                gateTitleText.text = ready ? "Sẵn sàng sang Chương 2: Hòa nhập" : "Chưa hoàn thành việc ngày đầu";

            if (gateBodyText != null)
            {
                if (ready)
                {
                    gateBodyText.text =
                        "Bạn đã hoàn thành cả hai mục tiêu Chương 1:\n" +
                        "✓ Tìm đúng Giảng đường B204 — Tầng 2, Tòa B (Q-01 / MG-03)\n" +
                        "✓ Làm quen với bạn cùng lớp Vy (Q-02)\n\n" +
                        "Bạn muốn dạo thêm quanh khuôn viên hay chuyển sang Chương 2?";
                }
                else
                {
                    string missing = "";
                    if (!q1Done) missing += "• [Q-01] Vào Tòa B → lên Tầng 2 tìm đúng Phòng B204.\n";
                    if (!q2Done) missing += "• [Q-02] Trò chuyện làm quen với Vy gần lối vào sân.\n";
                    gateBodyText.text = "Hãy hoàn thành các mục tiêu còn thiếu trước khi chuyển chương:\n\n" + missing;
                }
            }

            if (gateProceedButton != null) gateProceedButton.gameObject.SetActive(ready);
            if (gateStayLabel != null) gateStayLabel.text = ready ? "Đi dạo thêm" : "Tiếp tục khám phá";

            if (gateModalRoot != null) gateModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        public void CloseGateModal()
        {
            if (gateModalRoot != null) gateModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        public void ConfirmAdvanceToChapter2()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null || !slot.completedQuests.Contains(GameIds.Q_01) || !slot.completedQuests.Contains(GameIds.Q_02))
                return;

            bool alreadyCh2 = slot.currentChapter >= 2 && slot.storyFlags.Contains(GameIds.FLAG_CH1_MOM_TRANSITION_SEEN);
            if (alreadyCh2 && Application.CanStreamedLevelBeLoaded("Chapter2_Integration"))
            {
                if (gateModalRoot != null) gateModalRoot.SetActive(false);
                UnityEngine.SceneManagement.SceneManager.LoadScene("Chapter2_Integration");
                return;
            }

            slot.currentChapter = 2;
            slot.currentAreaId = GameIds.AREA_02;
            if (!slot.storyFlags.Contains(GameIds.FLAG_CH1_MOM_TRANSITION_SEEN))
                slot.storyFlags.Add(GameIds.FLAG_CH1_MOM_TRANSITION_SEEN);
            GameSession.Instance.SaveCurrentSlot();

            if (gateModalRoot != null) gateModalRoot.SetActive(false);
            RefreshObjectiveHud();

            if (phoneOverlay != null)
                phoneOverlay.NotifyNewMomMessage(autoOpenPhone: true);
            else
                InputContextManager.SetContext(InputContext.Exploration);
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
