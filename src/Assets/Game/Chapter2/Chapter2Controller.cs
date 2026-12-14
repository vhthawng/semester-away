using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter2
{
    /// <summary>
    /// Orchestrates Chapter 2 (Hòa nhập) on the full Đông Hòa Campus + AREA-06 (Quán nước / Khu sinh hoạt CLB).
    /// Handles Q-06 / MG-04 drink mixing separation (winning MG-04 != delivering to Vy),
    /// Carrying Drink HUD badge, environmental trace (club flyer + cup), DIA-01 reminiscence,
    /// and Chapter 2 -> 3 gate (meeting NPC-02 Anh Tuấn).
    /// </summary>
    public sealed class Chapter2Controller : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] PlayerExplorer player;
        [SerializeField] Camera mainCamera;
        [SerializeField] NpcInteractable npcVy;
        [SerializeField] NpcInteractable npcTuan;
        [SerializeField] DialogueRunner dialogueRunner;
        [SerializeField] DrinkMixMinigameUI drinkMixUi;
        [SerializeField] PhoneOverlayUI phoneOverlay;
        [SerializeField] PauseAndMapOverlayUI pauseMapOverlay;
        [SerializeField] GameObject drinkTraceObject;

        [Header("HUD Objective & Carrying Badge")]
        [SerializeField] TextMeshProUGUI objectiveTitleText;
        [SerializeField] TextMeshProUGUI objectiveDetailText;
        [SerializeField] GameObject carryingDrinkBadgeRoot;
        [SerializeField] TextMeshProUGUI carryingDrinkBadgeText;
        [SerializeField] Sprite heldDrinkWorldSprite;
        [SerializeField] GameObject transientStatusRoot;
        [SerializeField] TextMeshProUGUI transientStatusText;

        [Header("Chapter 2 -> 3 Gate Modal")]
        [SerializeField] GameObject gateModalRoot;
        [SerializeField] TextMeshProUGUI gateTitleText;
        [SerializeField] TextMeshProUGUI gateBodyText;
        [SerializeField] Button gateStayButton;
        [SerializeField] TextMeshProUGUI gateStayLabel;
        [SerializeField] Button gateProceedButton;

        [Header("Zone Spawn Points")]
        [SerializeField] Vector3 campusSpawnPos = new Vector3(-16.8f, 8.2f, 0f);
        [SerializeField] Vector3 clubArea06SpawnPos = new Vector3(120.0f, -3.5f, 0f);

        Chapter2Zone currentZone = Chapter2Zone.CampusArea02;
        float transientTimer;
        bool pendingAdvanceAfterTuan;

        public Chapter2Zone CurrentZone => currentZone;
        public bool IsDrinkTraceVisible => drinkTraceObject != null && drinkTraceObject.activeSelf;
        public bool IsCarryingBadgeVisible => carryingDrinkBadgeRoot != null && carryingDrinkBadgeRoot.activeSelf;
        public bool IsGateModalOpen => gateModalRoot != null && gateModalRoot.activeSelf;
        public string CurrentObjectiveDetail => objectiveDetailText != null ? objectiveDetailText.text : "";
        public string LastTransientStatus => transientStatusText != null ? transientStatusText.text : "";

        public void WireReferences(
            PlayerExplorer explorer, Camera cam, NpcInteractable vy, NpcInteractable tuan,
            DialogueRunner runner, DrinkMixMinigameUI mg04, PhoneOverlayUI phone, PauseAndMapOverlayUI pauseMap,
            GameObject traceObj, TextMeshProUGUI objTitle, TextMeshProUGUI objDetail,
            GameObject carryRoot, TextMeshProUGUI carryTxt,
            GameObject statusRoot, TextMeshProUGUI statusTxt,
            GameObject gRoot, TextMeshProUGUI gTitle, TextMeshProUGUI gBody,
            Button gStayBtn, TextMeshProUGUI gStayLbl, Button gProceedBtn)
        {
            player = explorer;
            mainCamera = cam;
            npcVy = vy;
            npcTuan = tuan;
            dialogueRunner = runner;
            drinkMixUi = mg04;
            phoneOverlay = phone;
            pauseMapOverlay = pauseMap;
            drinkTraceObject = traceObj;
            objectiveTitleText = objTitle;
            objectiveDetailText = objDetail;
            carryingDrinkBadgeRoot = carryRoot;
            carryingDrinkBadgeText = carryTxt;
            transientStatusRoot = statusRoot;
            transientStatusText = statusTxt;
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
            if (gateProceedButton != null) gateProceedButton.onClick.AddListener(ConfirmAdvanceToChapter3);
            if (gateModalRoot != null) gateModalRoot.SetActive(false);
            if (transientStatusRoot != null) transientStatusRoot.SetActive(false);
        }

        void OnEnable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted += HandleDialogueCompleted;
            if (drinkMixUi != null) drinkMixUi.OnDrinkBrewed += HandleDrinkBrewed;
        }

        void OnDisable()
        {
            if (dialogueRunner != null) dialogueRunner.OnDialogueCompleted -= HandleDialogueCompleted;
            if (drinkMixUi != null) drinkMixUi.OnDrinkBrewed -= HandleDrinkBrewed;
        }

        void Start()
        {
            EnsureActiveSessionForStandaloneRun();
            RestoreSavedSpawnZone();
            RefreshAllState();
            if (phoneOverlay != null)
                phoneOverlay.RefreshUnreadBadgeFromSlot();
        }

        void Update()
        {
            if (transientTimer > 0f)
            {
                transientTimer -= Time.unscaledDeltaTime;
                if (transientTimer <= 0f && transientStatusRoot != null)
                    transientStatusRoot.SetActive(false);
            }

            if (IsGateModalOpen && Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
                CloseGateModal();
        }

        void LateUpdate()
        {
            SnapCameraToPlayer(instant: false);
        }

        void EnsureActiveSessionForStandaloneRun()
        {
            if (GameSession.Instance.CurrentSlot != null)
            {
                if (GameSession.Instance.CurrentSlot.currentChapter < 2)
                    GameSession.Instance.CurrentSlot.currentChapter = 2;
                return;
            }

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
            demo.currentChapter = 2;
            demo.currentAreaId = GameIds.AREA_02;
            demo.safeSpawnId = "campus_ch2";
            demo.CompleteQuest(GameIds.Q_01);
            demo.CompleteQuest(GameIds.Q_02);
            demo.TryUnlockMemory(GameIds.MEM_01);
            demo.TryUnlockMemory(GameIds.MEM_02);
            GameSession.Instance.LoadSlot(demo);
        }

        public void RestoreSavedSpawnZone()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && (slot.currentAreaId == GameIds.AREA_06 || slot.safeSpawnId == "club_area06"))
                TransitionToZone(Chapter2Zone.ClubCafeArea06, savePosition: false);
            else
                TransitionToZone(Chapter2Zone.CampusArea02, savePosition: false);
        }

        public void TransitionToZone(Chapter2Zone zone, bool savePosition = true)
        {
            currentZone = zone;
            Vector3 target = zone == Chapter2Zone.ClubCafeArea06 ? clubArea06SpawnPos : campusSpawnPos;
            if (player != null)
            {
                player.transform.position = target;
                var rb = player.GetComponent<Rigidbody2D>();
                if (rb != null) rb.linearVelocity = Vector2.zero;
            }

            if (mainCamera != null)
            {
                mainCamera.backgroundColor = zone == Chapter2Zone.ClubCafeArea06
                    ? new Color(0.14f, 0.11f, 0.09f, 1f)
                    : new Color(0.28f, 0.43f, 0.25f, 1f);
            }

            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null && savePosition)
            {
                slot.currentAreaId = zone == Chapter2Zone.ClubCafeArea06 ? GameIds.AREA_06 : GameIds.AREA_02;
                slot.safeSpawnId = zone == Chapter2Zone.ClubCafeArea06 ? "club_area06" : "campus_ch2";
                GameSession.Instance.SaveCurrentSlot();
            }

            SnapCameraToPlayer(instant: true);
            RefreshAllState();
        }

        public void RefreshAllState()
        {
            RefreshDrinkTrace();
            RefreshCarryingHud();
            RefreshNpcDialogues();
            RefreshObjectiveHud();
        }

        void HandleDrinkBrewed()
        {
            ShowTransientStatus("Đã pha xong ly Trà đào đá! Hãy mang lại bàn CLB giao cho Vy.");
            RefreshAllState();
        }

        void HandleDialogueCompleted(string dialogueId)
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                if (dialogueId == "DIA_CH2_VY_Q06_REQUEST")
                {
                    if (!slot.completedQuests.Contains(GameIds.Q_06) && !slot.activeQuests.Contains(GameIds.Q_06))
                        slot.activeQuests.Add(GameIds.Q_06);
                    GameSession.Instance.SaveCurrentSlot();
                }
                else if (dialogueId == "DIA_CH2_VY_Q06_DELIVER")
                {
                    // Delivery dialogue just completed: clear carryingItem = None and save!
                    slot.carryingItem = CarryingItemId.None;
                    if (!slot.storyFlags.Contains(GameIds.FLAG_DRINK_TRACE_AREA06))
                        slot.storyFlags.Add(GameIds.FLAG_DRINK_TRACE_AREA06);
                    GameSession.Instance.SaveCurrentSlot();
                }
                else if (dialogueId == "DIA_CH2_TUAN_GATE_INTRO" && pendingAdvanceAfterTuan)
                {
                    pendingAdvanceAfterTuan = false;
                    FinalizeAdvanceToChapter3();
                }
            }

            RefreshAllState();
        }

        public void RefreshDrinkTrace()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool hasTrace = slot != null && (
                slot.storyFlags.Contains(GameIds.FLAG_DRINK_TRACE_AREA06) ||
                slot.completedQuests.Contains(GameIds.Q_06));
            if (drinkTraceObject != null)
                drinkTraceObject.SetActive(hasTrace);
        }

        public void SetHeldDrinkWorldSprite(Sprite spr)
        {
            heldDrinkWorldSprite = spr;
        }

        public void RefreshCarryingHud()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool carryingDrink = slot != null && slot.carryingItem == CarryingItemId.Drink;
            if (carryingDrinkBadgeRoot != null)
                carryingDrinkBadgeRoot.SetActive(carryingDrink);
            if (carryingDrinkBadgeText != null)
                carryingDrinkBadgeText.text = "Đang cầm: Khay Trà đào đá (Giao cho Vy)";
            if (player != null && player.Visual != null)
                player.Visual.SetHeldItemSprite(carryingDrink ? heldDrinkWorldSprite : null);
        }

        public void RefreshNpcDialogues()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (npcVy != null)
            {
                bool q6Done = slot != null && slot.completedQuests.Contains(GameIds.Q_06);
                bool hasMem03 = slot != null && slot.unlockedMemories.Contains(GameIds.MEM_03);
                bool carryingDrink = slot != null && slot.carryingItem == CarryingItemId.Drink;
                bool q6Accepted = slot != null && (slot.storyFlags.Contains(GameIds.FLAG_Q06_ACCEPTED) || slot.activeQuests.Contains(GameIds.Q_06));

                string vyPath = "Content/Dialogues/ch2_vy_q06_request";
                if (q6Done || hasMem03)
                    vyPath = "Content/Dialogues/ch2_vy_dia01_reminisce";
                else if (carryingDrink)
                    vyPath = "Content/Dialogues/ch2_vy_q06_deliver";
                else if (q6Accepted)
                    vyPath = "Content/Dialogues/ch2_vy_q06_waiting";

                npcVy.SetDialoguePath(vyPath);
            }

            if (npcTuan != null)
            {
                bool q6Done = slot != null && slot.completedQuests.Contains(GameIds.Q_06);
                npcTuan.SetDialoguePath(q6Done
                    ? "Content/Dialogues/ch2_tuan_gate_intro"
                    : "Content/Dialogues/npc02_tuan_intro");
            }
        }

        public void RefreshObjectiveHud()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            var hud = FindAnyObjectByType<CharacterPlaygroundHud>();
            if (hud != null) hud.RefreshLabels();

            bool q6Done = slot.completedQuests.Contains(GameIds.Q_06);
            bool carryingDrink = slot.carryingItem == CarryingItemId.Drink;
            bool q6Accepted = slot.storyFlags.Contains(GameIds.FLAG_Q06_ACCEPTED) || slot.activeQuests.Contains(GameIds.Q_06);

            if (objectiveTitleText != null)
            {
                objectiveTitleText.text = slot.currentChapter >= 3
                    ? "CHƯƠNG 3 — GIỮA KỲ (ĐÃ MỞ KHÓA)"
                    : "CHƯƠNG 2 — HÒA NHẬP";
            }

            if (objectiveDetailText != null)
            {
                if (slot.currentChapter >= 3)
                {
                    objectiveDetailText.text = "✓ Đã hoàn tất Chương 2 (Q-06 · MEM-03) và gặp Anh Tuấn. Sẵn sàng sang Chương 3!";
                }
                else if (q6Done)
                {
                    objectiveDetailText.text = "✓ Đã giao ly nước cho Vy (MEM-03). Có thể trò chuyện lại với Vy (DIA-01) hoặc ra Cổng Chương 3 gặp Anh Tuấn.";
                }
                else if (carryingDrink)
                {
                    objectiveDetailText.text = "• [Q-06] Đang mang ly Trà đào đá — quay lại bàn CLB giao cho Vy tại AREA-06!";
                }
                else if (q6Accepted)
                {
                    objectiveDetailText.text = "• [Q-06] Pha ly Trà đào đá tại Quầy pha nước trong Khu sinh hoạt CLB (AREA-06).";
                }
                else
                {
                    objectiveDetailText.text = "• [Q-06] Vào Khu sinh hoạt CLB & Quán nước (AREA-06) gần Căn-tin để gặp Vy.";
                }
            }
        }

        public void ShowTransientStatus(string text)
        {
            if (transientStatusText != null) transientStatusText.text = text;
            if (transientStatusRoot != null) transientStatusRoot.SetActive(true);
            transientTimer = 3.5f;
        }

        public void OpenChapter2GateModal()
        {
            var slot = GameSession.Instance.CurrentSlot;
            bool q6Done = slot != null && slot.completedQuests.Contains(GameIds.Q_06);

            if (gateTitleText != null)
                gateTitleText.text = q6Done ? "Chuyển sang Chương 3: Giữa kỳ?" : "Chưa thể chuyển sang Chương 3";

            if (gateBodyText != null)
            {
                if (q6Done)
                {
                    gateBodyText.text =
                        "Bạn đã hoàn thành hoạt động Chương 2 — Hòa nhập:\n" +
                        "✓ Pha và giao ly Trà đào đá cho Vy tại AREA-06 (Q-06 · MEM-03)\n\n" +
                        "Xác nhận chuyển chương để gặp Anh Tuấn ở sân và mở khóa Chương 3 — Giữa kỳ?";
                }
                else
                {
                    bool carrying = slot != null && slot.carryingItem == CarryingItemId.Drink;
                    string hint = carrying
                        ? "• [Q-06] Bạn đang cầm ly Trà đào đá — hãy mang giao cho Vy tại bàn CLB (AREA-06)."
                        : "• [Q-06] Vào Khu sinh hoạt CLB (AREA-06), nhận đơn từ Vy, pha Trà đào đá và giao lại cho Vy.";
                    gateBodyText.text = "Hãy hoàn thành mục tiêu còn thiếu trước khi chuyển chương:\n\n" + hint;
                }
            }

            if (gateProceedButton != null) gateProceedButton.gameObject.SetActive(q6Done);
            if (gateStayLabel != null) gateStayLabel.text = q6Done ? "Đi dạo thêm" : "Tiếp tục khám phá";

            if (gateModalRoot != null) gateModalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.Dialogue);
        }

        public void CloseGateModal()
        {
            if (gateModalRoot != null) gateModalRoot.SetActive(false);
            if (InputContextManager.Current == InputContext.Dialogue)
                InputContextManager.SetContext(InputContext.Exploration);
        }

        public void ConfirmAdvanceToChapter3()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null || !slot.completedQuests.Contains(GameIds.Q_06))
                return;

            if (gateModalRoot != null) gateModalRoot.SetActive(false);

            bool alreadyMetTuan = slot.storyFlags.Contains(GameIds.FLAG_CH2_TUAN_MET);
            if (!alreadyMetTuan && dialogueRunner != null)
            {
                pendingAdvanceAfterTuan = true;
                dialogueRunner.StartDialogueFromResource("Content/Dialogues/ch2_tuan_gate_intro");
            }
            else
            {
                FinalizeAdvanceToChapter3();
            }
        }

        void FinalizeAdvanceToChapter3()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            slot.currentChapter = Mathf.Max(slot.currentChapter, 3);
            slot.currentAreaId = GameIds.AREA_02;
            slot.safeSpawnId = "campus_ch2";
            if (!slot.storyFlags.Contains(GameIds.FLAG_CH2_MOM_TRANSITION_SEEN))
                slot.storyFlags.Add(GameIds.FLAG_CH2_MOM_TRANSITION_SEEN);
            GameSession.Instance.SaveCurrentSlot();

            RefreshAllState();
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
            if (currentZone == Chapter2Zone.ClubCafeArea06)
            {
                cx = Mathf.Clamp(target.x, 117.5f, 122.5f);
                cy = Mathf.Clamp(target.y, -1.5f, 1.2f);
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
