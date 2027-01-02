#if UNITY_EDITOR || DEVELOPMENT_BUILD
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.FinalExam;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Core
{
    /// <summary>
    /// Dev Mode Quick-Jump Panel (chỉ chạy trong Unity Editor / Development Build).
    /// Dùng chung chuẩn UiModalKit + ThinWoodPanel của toàn dự án (nhấn [F9] ở bất kỳ scene nào).
    /// </summary>
    public sealed class DevQuickJumpOverlay : MonoBehaviour
    {
        static DevQuickJumpOverlay instance;

        Canvas canvas;
        GameObject panelRoot;
        TextMeshProUGUI statusText;
        TextMeshProUGUI genderToggleLabel;
        GenderId preferredDevGender = GenderId.Male;
        bool isOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("DevQuickJumpOverlay");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DevQuickJumpOverlay>();
        }

        void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9))
                SetOpen(!isOpen);
            else if (isOpen && Input.GetKeyDown(KeyCode.Escape))
                SetOpen(false);
        }

        void SetOpen(bool open)
        {
            isOpen = open;
            if (isOpen && canvas == null)
                BuildUi();
            if (canvas != null)
            {
                canvas.enabled = isOpen;
                if (panelRoot != null) panelRoot.SetActive(isOpen);
            }
            if (isOpen) RefreshStatus();
        }

        void BuildUi()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;

            var go = new GameObject("FinalExamDevQuickJumpCanvas");
            DontDestroyOnLoad(go);
            canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32700;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();

            var modal = UiModalKit.CreateStandardModal(
                go.transform,
                "DevModeOverlay",
                "DEV MODE · NHẢY NHANH TEST GAME [F9]",
                new Vector2(840f, 745f),
                font,
                font,
                withDimBackdrop: true,
                onClose: () => SetOpen(false));

            panelRoot = modal.overlayRoot;

            // Status summary line at top of body
            statusText = UiFactory.CreateText("StatusLine", modal.bodyRoot, "", font,
                13.5f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
            statusText.textWrappingMode = TextWrappingModes.NoWrap;
            statusText.overflowMode = TextOverflowModes.Ellipsis;
            var statusLe = statusText.gameObject.AddComponent<LayoutElement>();
            statusLe.minHeight = 22f;
            statusLe.preferredHeight = 22f;

            // Section 1: Tuần lễ Thi Cuối Kỳ
            UiModalKit.CreateSectionHeader(modal.bodyRoot, "1. TUẦN LỄ THI CUỐI KỲ (Tự nạp 300 Kiến thức vào Ô lưu 3)", font, withTopDivider: true);

            var r1 = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r1, "JumpM1", "Màn 1 · Vào P.204 (Trigger Bàn học [E])", font, true, JumpToM1DormStudyTrigger, 38f, 0f, 13.5f);
            UiModalKit.CreateActionButton(r1, "PlayM1", "Phát thẳng Cutscene Màn 1", font, false, LaunchM1CutsceneDirect, 38f, 235f, 13.5f);

            var r2 = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r2, "JumpM2", "Màn 2 · Vào P.204 (Trigger Gấp Vali [E])", font, false, JumpToM2PackingTrigger, 38f, 0f, 13.5f);
            UiModalKit.CreateActionButton(r2, "PlayM2", "Mở thẳng Màn 2 Gấp Vali", font, false, LaunchM2PackingDirect, 38f, 235f, 13.5f);

            var r3 = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r3, "JumpM3", "Màn 3 · Tòa B (Sân)", font, false, JumpToM3ExamStage1, 38f, 168f, 12.5f);
            UiModalKit.CreateActionButton(r3, "PlayM3", "Mở thẳng Màn 3 (Tra AI)", font, true, LaunchM3ExamStage1Direct, 38f, 0f, 12.5f);
            UiModalKit.CreateActionButton(r3, "JumpM4", "Màn 4 · Sân", font, false, JumpToM4ExamStage2, 38f, 118f, 12.5f);
            UiModalKit.CreateActionButton(r3, "PlayM4", "Mở thẳng Màn 4 (Truyền phao)", font, true, LaunchM4ExamStage2Direct, 38f, 0f, 12.5f);

            var r3b = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r3b, "JumpNightHeist", "Đột nhập Canh Đêm · Vào Tòa ĐH [E]", font, false, JumpToNightHeistCampus, 38f, 0f, 13f);
            UiModalKit.CreateActionButton(r3b, "PlayNightHeistFull", "Mở thẳng Đột nhập (Ngã 3+M1)", font, false, LaunchNightHeistDirect, 38f, 225f, 13f);
            UiModalKit.CreateActionButton(r3b, "PlayNightHeistS2", "Mở thẳng M2 (Stealth)", font, false, LaunchNightHeistStage2Direct, 38f, 175f, 13f);

            // Section 2: Bến xe & Bản đồ
            UiModalKit.CreateSectionHeader(modal.bodyRoot, "2. BẾN XE MIỀN ĐÔNG & BẢN ĐỒ", font, withTopDivider: true);

            var r4 = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r4, "BusDawn", "Bến xe Miền Đông (Sáng 05:00 Nhập học)", font, false, () => JumpToBusTerminal(false), 38f, 0f, 13.5f);
            UiModalKit.CreateActionButton(r4, "BusSunset", "Bến xe Miền Đông (Hoàng hôn Về quê)", font, false, () => JumpToBusTerminal(true), 38f, 0f, 13.5f);

            var r5 = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r5, "DormStreet", "Xóm trọ Thủ Đức (Ngoài hẻm)", font, false, () => JumpToDormZone("dorm_street_door"), 38f, 0f, 13.5f);
            UiModalKit.CreateActionButton(r5, "Campus", "Khuôn viên KHTN CS2 (Đã có thẻ SV)", font, false, JumpToCampusFreeRoam, 38f, 0f, 13.5f);

            // Section 3: Tiện ích chỉ số & thời gian tại chỗ
            UiModalKit.CreateSectionHeader(modal.bodyRoot, "3. CHỈNH NHANH CHỈ SỐ & CA NGÀY TẠI CHỖ", font, withTopDivider: true);

            var r6 = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r6, "UtilStats", "+500 Xu · Đầy TL/TT", font, false, GrantCoinsAndFullStats, 36f, 0f, 13f);
            UiModalKit.CreateActionButton(r6, "UtilKT", "Đặt 300 Kiến thức", font, false, GrantMaxKnowledge, 36f, 0f, 13f);
            UiModalKit.CreateActionButton(r6, "UtilTurn", "Reset lượt thi hôm nay", font, false, ResetTodayExamAttempt, 36f, 0f, 13f);

            var r7 = CreateButtonRow(modal.bodyRoot);
            UiModalKit.CreateActionButton(r7, "ShiftM", "Ca Sáng (07:00)", font, false, () => SetCurrentShift(DayShiftId.Morning), 36f, 0f, 13f);
            UiModalKit.CreateActionButton(r7, "ShiftA", "Ca Chiều (15:00)", font, false, () => SetCurrentShift(DayShiftId.Afternoon), 36f, 0f, 13f);
            UiModalKit.CreateActionButton(r7, "ShiftN", "Ca Đêm (20:30)", font, false, () => SetCurrentShift(DayShiftId.Night), 36f, 0f, 13f);

            var r8 = CreateButtonRow(modal.bodyRoot);
            var genderBtn = UiModalKit.CreateActionButton(r8, "ToggleGender", "Đổi NV: Nam đầu cua ↔ Nữ tóc ngắn", font, true, ToggleActiveGender, 36f, 0f, 13f);
            genderToggleLabel = genderBtn.GetComponentInChildren<TextMeshProUGUI>();
            UiModalKit.CreateActionButton(r8, "OpenCharCreate", "Mở màn Tạo nhân vật (Test tạo hình)", font, false, OpenCharacterCreateForTest, 36f, 300f, 13f);

            // Footer hint
            var footerHint = UiFactory.CreateText("FooterHint", modal.footerRoot,
                "Dữ liệu preset luôn lưu riêng vào Ô lưu 3 · Nhấn [F9] hoặc [ESC] để đóng.",
                font, 12.5f, UiTheme.TextMuted, TextAlignmentOptions.Center, FontStyles.Normal);
            footerHint.textWrappingMode = TextWrappingModes.NoWrap;
        }

        static Transform CreateButtonRow(Transform parent)
        {
            var rowRt = UiFactory.CreateRect("BtnRow", parent);
            var hlg = rowRt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            var le = rowRt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 36f;
            return rowRt;
        }

        void RefreshStatus()
        {
            if (statusText == null) return;
            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            GenderId activeGender = slot != null && slot.profile != null ? slot.profile.gender : preferredDevGender;
            preferredDevGender = activeGender;
            if (genderToggleLabel != null)
            {
                genderToggleLabel.text = activeGender == GenderId.Female
                    ? "Đổi NV: đang là Nữ tóc ngắn → Nam đầu cua"
                    : "Đổi NV: đang là Nam đầu cua → Nữ tóc ngắn";
            }

            string sceneName = SceneManager.GetActiveScene().name;
            string genderTag = activeGender == GenderId.Female ? "Nữ Bob" : "Nam Cua";
            if (slot == null)
            {
                statusText.text = $"Scene: <b>{sceneName}</b> · NV: <b>{genderTag}</b> · Chưa nạp ô lưu (chọn preset bên dưới vào Ô 3)";
                return;
            }

            string studyTag = slot.examStudiedAtDorm ? "<color=#B9F5A0>XONG</color>" : "<color=#FF9E9E>CHƯA</color>";
            string valiTag = slot.examPackingCompleted ? "<color=#B9F5A0>XONG</color>" : "<color=#FF9E9E>CHƯA</color>";
            statusText.text = $"Scene: <b>{sceneName}</b> · NV: <b>{genderTag}</b> · Ô {slot.slotIndex} · Ngày {slot.dayIndex} · KT: <b>{slot.knowledge}/300</b> · Ôn: {studyTag} · Môn: {slot.examStageCompleted}/3 · Vali: {valiTag}";
        }

        // ==================== PRESET BUILDERS (Writes cleanly to Dev Slot 3) ====================

        SaveSlotData CreateBaseDevSlot(string labelName)
        {
            GenderId targetGender = (GameSession.HasInstance && GameSession.Instance.CurrentSlot != null && GameSession.Instance.CurrentSlot.profile != null)
                ? GameSession.Instance.CurrentSlot.profile.gender
                : preferredDevGender;
            preferredDevGender = targetGender;

            var profile = new PlayerProfile
            {
                playerName = labelName,
                gender = targetGender,
                hairId = MasterCharacterSheetRegistry.ResolveCanonicalHairId(targetGender),
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            };
            var slot = SaveSlotData.CreateNew(3, profile);
            slot.coins = 500;
            slot.stamina = 90f;
            slot.sanity = 90f;
            slot.knowledge = 300;
            slot.friendlyPoints = 35;
            slot.dayIndex = 6;
            slot.dayElapsedSeconds = 360f;
            slot.hasStudentCard = true;
            slot.fastTravelDormUnlocked = true;
            slot.fridgeFoodServings = 4;
            slot.lastFoodBoxDeliveryDay = 5;
            slot.pendingFoodBoxOutside = false;
            slot.backpackStoredAtDesk = true;
            slot.nextRainDay = 10;
            slot.nextCourseRegistrationDay = 61;
            slot.registeredCourseIds.AddRange(new[] { "CRS_MMT", "CRS_HDH", "CRS_VLDC", "CRS_TTHCM", "CRS_GT1B" });
            slot.completedQuests.Add(GameIds.Q_01);
            slot.wonMinigames.Add(GameIds.MG_03);
            slot.unlockedMemories.Add(GameIds.MEM_01);
            slot.equippedOutfitId = GameIds.OUTFIT_KHTN;
            slot.equippedCardId = GameIds.ITEM_CARD_PLASTIC;

            string[] flags =
            {
                GameIds.STORY_TITLE_DEPART, GameIds.FLAG_HOMETOWN_DEPARTED,
                GameIds.STORY_TITLE_DORM, GameIds.STORY_DORM_ARRIVAL,
                GameIds.STORY_PHONE_DAY1, GameIds.STORY_PHONE_DAY1_READ,
                "STORY_VY_DORM", GameIds.FLAG_PROLOGUE_BONUS, GameIds.FLAG_PROLOGUE_DONE,
                GameIds.FLAG_DORM_UNLOCKED, GameIds.STORY_ROOM_FIRST, GameIds.STORY_CAMPUS_FLYOVER,
                "STORY_VY_CARD", GameIds.FLAG_HAS_STUDENT_CARD, GameIds.STORY_CARD_STEP,
                "STORY_VY_TOAF", GameIds.STORY_ORIENTATION, GameIds.FLAG_CHALK_TRACE_AREA03,
                GameIds.FLAG_KNOWS_ROOM_B204, GameIds.STORY_FIRST_LESSON,
                "STORY_VY_REGISTER", "STORY_VY_CLASS", GameIds.FLAG_BUS_TERMINAL_ARRIVAL_DONE
            };
            for (int i = 0; i < flags.Length; i++)
                if (!slot.storyFlags.Contains(flags[i])) slot.storyFlags.Add(flags[i]);

            slot.examScheduleUnlocked = true;
            slot.examPortalChecked = true;
            return slot;
        }

        void CommitAndLoad(SaveSlotData slot, string targetScene)
        {
            slot.currentAreaId = targetScene;
            SaveSlotManager.SaveSlot(slot);
            GameSession.Instance.LoadSlot(slot);
            SetOpen(false);
            InputContextManager.SetContext(InputContext.Exploration);

            if (Application.CanStreamedLevelBeLoaded(targetScene))
                SceneManager.LoadScene(targetScene);
            else if (targetScene == GameIds.SCENE_CAMPUS && Application.CanStreamedLevelBeLoaded(GameIds.SCENE_CHAPTER1_FIRST_DAY))
                SceneManager.LoadScene(GameIds.SCENE_CHAPTER1_FIRST_DAY);
            else
                GameEventManager.RaiseSystemToast($"Không tìm thấy scene '{targetScene}' trong Build Settings!", ToastSeverity.Warning);
        }

        void JumpToM1DormStudyTrigger()
        {
            var slot = CreateBaseDevSlot("Dev · Màn 1 Ôn thi");
            slot.safeSpawnId = "dorm_room_p204";
            slot.examStudiedAtDorm = false;
            slot.examStageCompleted = 0;
            slot.examPackingCompleted = false;
            slot.isReadyToGoHome = false;
            CommitAndLoad(slot, GameIds.SCENE_DORM_STREET);
        }

        void LaunchM1CutsceneDirect()
        {
            if (SceneManager.GetActiveScene().name == GameIds.SCENE_DORM_STREET)
            {
                var slot = GameSession.Instance.CurrentSlot ?? CreateBaseDevSlot("Dev · Màn 1 Ôn thi");
                slot.knowledge = Mathf.Max(300, slot.knowledge);
                slot.examScheduleUnlocked = true;
                slot.examStudiedAtDorm = false;
                slot.backpackStoredAtDesk = true;
                SaveSlotManager.SaveSlot(slot);
                GameSession.Instance.LoadSlot(slot);

                var dorm = FindAnyObjectByType<HocKyDauTien.Game.DormStreet.DormStreetController>();
                if (dorm != null)
                    dorm.TransitionToZone(HocKyDauTien.Game.DormStreet.DormStreetZone.DormRoomInterior, savePosition: false);

                SetOpen(false);
                FinalExamManager.EnsureInstance().StartNightStudy();
            }
            else
            {
                JumpToM1DormStudyTrigger();
            }
        }

        void JumpToM2PackingTrigger()
        {
            var slot = CreateBaseDevSlot("Dev · Màn 2 Gấp Vali");
            slot.safeSpawnId = "dorm_room_p204";
            slot.dayElapsedSeconds = 120f;
            slot.examStudiedAtDorm = true;
            slot.examStageCompleted = 3;
            slot.examPackingCompleted = false;
            slot.isReadyToGoHome = false;
            CommitAndLoad(slot, GameIds.SCENE_DORM_STREET);
        }

        void LaunchM2PackingDirect()
        {
            if (SceneManager.GetActiveScene().name == GameIds.SCENE_DORM_STREET)
            {
                var slot = GameSession.Instance.CurrentSlot ?? CreateBaseDevSlot("Dev · Màn 2 Gấp Vali");
                slot.knowledge = Mathf.Max(300, slot.knowledge);
                slot.examScheduleUnlocked = true;
                slot.examStudiedAtDorm = true;
                slot.examStageCompleted = 3;
                slot.examPackingCompleted = false;
                slot.isReadyToGoHome = false;
                slot.backpackStoredAtDesk = true;
                SaveSlotManager.SaveSlot(slot);
                GameSession.Instance.LoadSlot(slot);

                var dorm = FindAnyObjectByType<HocKyDauTien.Game.DormStreet.DormStreetController>();
                if (dorm != null)
                    dorm.TransitionToZone(HocKyDauTien.Game.DormStreet.DormStreetZone.DormRoomInterior, savePosition: false);

                SetOpen(false);
                FinalExamManager.EnsureInstance().StartPackingForHome();
            }
            else
            {
                JumpToM2PackingTrigger();
            }
        }

        void JumpToM3ExamStage1()
        {
            var slot = CreateBaseDevSlot("Dev · Màn 3 Thi Chặng 1");
            slot.safeSpawnId = "entrance";
            slot.dayElapsedSeconds = 90f;
            slot.examStudiedAtDorm = true;
            slot.examStageCompleted = 0;
            slot.lastExamAttemptDay = 0;
            slot.examDocCount = 2;
            CommitAndLoad(slot, GameIds.SCENE_CAMPUS);
        }

        void LaunchM3ExamStage1Direct()
        {
            var slot = GameSession.Instance.CurrentSlot ?? CreateBaseDevSlot("Dev · Màn 3 Thi Chặng 1");
            slot.knowledge = Mathf.Max(300, slot.knowledge);
            slot.examScheduleUnlocked = true;
            slot.examStudiedAtDorm = true;
            slot.examStageCompleted = 0;
            slot.lastExamAttemptDay = 0;
            SaveSlotManager.SaveSlot(slot);
            GameSession.Instance.LoadSlot(slot);
            SetOpen(false);
            FinalExamManager.EnsureInstance().StartClassroomExamStage1Direct(useDocBuff: slot.examDocCount > 0);
        }

        void JumpToM4ExamStage2()
        {
            var slot = CreateBaseDevSlot("Dev · Màn 4 Thi Chặng 2");
            slot.safeSpawnId = "entrance";
            slot.dayElapsedSeconds = 90f;
            slot.examStudiedAtDorm = true;
            slot.examStageCompleted = 1;
            slot.lastExamAttemptDay = 0;
            slot.examDocCount = 2;
            slot.friendlyPoints = 45;
            CommitAndLoad(slot, GameIds.SCENE_CAMPUS);
        }

        void LaunchM4ExamStage2Direct()
        {
            var slot = GameSession.Instance.CurrentSlot ?? CreateBaseDevSlot("Dev · Màn 4 Thi Chặng 2");
            slot.knowledge = Mathf.Max(300, slot.knowledge);
            slot.examScheduleUnlocked = true;
            slot.examStudiedAtDorm = true;
            slot.examStageCompleted = 1;
            slot.lastExamAttemptDay = 0;
            slot.friendlyPoints = Mathf.Max(35, slot.friendlyPoints);
            SaveSlotManager.SaveSlot(slot);
            GameSession.Instance.LoadSlot(slot);
            SetOpen(false);
            FinalExamManager.EnsureInstance().StartClassroomExamStage2Direct(
                useDocBuff: slot.examDocCount > 0,
                friendlyPoints: slot.friendlyPoints);
        }

        void JumpToNightHeistCampus()
        {
            var slot = CreateBaseDevSlot("Dev · Đột nhập Canh Đêm");
            slot.safeSpawnId = "entrance";
            slot.dayElapsedSeconds = 540f; // Canh Đêm (~20:30)
            slot.knowledge = 150;
            slot.examScheduleUnlocked = false;
            slot.examStudiedAtDorm = false;
            slot.examStageCompleted = 0;
            slot.examHeistCompleted = false;
            slot.examHeistSpeedBuff = false;
            slot.lastExamHeistAttemptDay = 0;
            CommitAndLoad(slot, GameIds.SCENE_CAMPUS);
        }

        void LaunchNightHeistDirect()
        {
            var slot = PrepareNightHeistSlotInPlace();
            SaveSlotManager.SaveSlot(slot);
            GameSession.Instance.LoadSlot(slot);
            SetOpen(false);
            FinalExamManager.EnsureInstance().StartNightExamHeist();
        }

        void LaunchNightHeistStage2Direct()
        {
            var slot = PrepareNightHeistSlotInPlace();
            SaveSlotManager.SaveSlot(slot);
            GameSession.Instance.LoadSlot(slot);
            SetOpen(false);
            FinalExamManager.EnsureInstance().StartNightExamHeistStage2Direct();
        }

        SaveSlotData PrepareNightHeistSlotInPlace()
        {
            var slot = GameSession.Instance.CurrentSlot ?? CreateBaseDevSlot("Dev · Đột nhập Canh Đêm");
            slot.dayElapsedSeconds = 540f; // Ép Canh Đêm để thỏa điều kiện StartNightExamHeist
            slot.examStageCompleted = Mathf.Min(slot.examStageCompleted, 1);
            slot.examHeistCompleted = false;
            slot.lastExamHeistAttemptDay = 0;
            if (DayCycleManager.Instance != null)
            {
                var prev = slot.CurrentShift;
                GameEventManager.RaiseShiftChanged(new ShiftChangedEvent(prev, DayShiftId.Night, slot.dayIndex));
            }
            return slot;
        }

        void JumpToBusTerminal(bool homecoming)
        {
            var slot = CreateBaseDevSlot(homecoming ? "Dev · Bến xe Về quê" : "Dev · Bến xe Nhập học");
            slot.safeSpawnId = "ben_xe_mien_dong";
            if (homecoming)
            {
                slot.dayElapsedSeconds = 400f;
                slot.examStudiedAtDorm = true;
                slot.examStageCompleted = 3;
                slot.examPackingCompleted = true;
                slot.isReadyToGoHome = true;
            }
            else
            {
                slot.dayIndex = 1;
                slot.dayElapsedSeconds = 0f;
                slot.knowledge = 0;
                slot.examScheduleUnlocked = false;
                slot.examStudiedAtDorm = false;
                slot.examStageCompleted = 0;
                slot.examPackingCompleted = false;
                slot.isReadyToGoHome = false;
                slot.backpackStoredAtDesk = false;
                slot.storyFlags.Remove(GameIds.FLAG_BUS_TERMINAL_ARRIVAL_DONE);
                slot.storyFlags.Remove(GameIds.FLAG_BUS_TERMINAL_TICKET_CHECKED);
            }
            CommitAndLoad(slot, GameIds.SCENE_BUS_TERMINAL);
        }

        void JumpToDormZone(string spawnId)
        {
            var slot = CreateBaseDevSlot("Dev · Xóm trọ");
            slot.safeSpawnId = spawnId;
            CommitAndLoad(slot, GameIds.SCENE_DORM_STREET);
        }

        void JumpToCampusFreeRoam()
        {
            var slot = CreateBaseDevSlot("Dev · KHTN CS2");
            slot.safeSpawnId = "entrance";
            slot.dayElapsedSeconds = 90f;
            CommitAndLoad(slot, GameIds.SCENE_CAMPUS);
        }

        // ==================== LIVE IN-PLACE UTILITIES ====================

        void GrantCoinsAndFullStats()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) { GameEventManager.RaiseSystemToast("Chưa có ô lưu đang mở — chọn 1 preset phía trên trước!", ToastSeverity.Warning); return; }
            slot.coins += 500;
            slot.stamina = slot.maxStamina;
            slot.sanity = slot.maxSanity;
            SaveSlotManager.SaveSlot(slot);
            PlayerStatsManager.Instance?.SyncFromCurrentSlot(emitEvents: true);
            GameEventManager.RaiseSystemToast("[Dev] +500 Xu · Đầy 100% Thể lực & Tinh thần!", ToastSeverity.Positive);
            RefreshStatus();
        }

        void GrantMaxKnowledge()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) { GameEventManager.RaiseSystemToast("Chưa có ô lưu đang mở!", ToastSeverity.Warning); return; }
            slot.knowledge = 300;
            slot.examScheduleUnlocked = true;
            SaveSlotManager.SaveSlot(slot);
            PlayerStatsManager.Instance?.SyncFromCurrentSlot(emitEvents: true);
            GameEventManager.RaiseFinalExamStateChanged();
            GameEventManager.RaiseSystemToast("[Dev] Đã đặt 300/300 Kiến thức & mở khóa Tuần thi cuối kỳ!", ToastSeverity.Positive);
            RefreshStatus();
        }

        void ResetTodayExamAttempt()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) { GameEventManager.RaiseSystemToast("Chưa có ô lưu đang mở!", ToastSeverity.Warning); return; }
            slot.lastExamAttemptDay = 0;
            SaveSlotManager.SaveSlot(slot);
            GameEventManager.RaiseFinalExamStateChanged();
            GameEventManager.RaiseSystemToast("[Dev] Đã reset lượt thi hôm nay (1/1 sẵn sàng)!", ToastSeverity.Positive);
            RefreshStatus();
        }

        void SetCurrentShift(DayShiftId shift)
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) { GameEventManager.RaiseSystemToast("Chưa có ô lưu đang mở!", ToastSeverity.Warning); return; }
            var prev = slot.CurrentShift;
            slot.dayElapsedSeconds = shift == DayShiftId.Morning ? 60f : (shift == DayShiftId.Afternoon ? 360f : 560f);
            SaveSlotManager.SaveSlot(slot);
            GameEventManager.RaiseShiftChanged(new ShiftChangedEvent(prev, shift, slot.dayIndex));
            GameEventManager.RaiseSystemToast($"[Dev] Đã chuyển sang {GameIds.DayShiftDisplayName(shift)}!", ToastSeverity.Info);
            RefreshStatus();
        }

        void ToggleActiveGender()
        {
            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            if (slot != null && slot.profile != null)
            {
                GenderId next = slot.profile.gender == GenderId.Male ? GenderId.Female : GenderId.Male;
                preferredDevGender = next;
                slot.profile.gender = next;
                slot.profile.hairId = MasterCharacterSheetRegistry.ResolveCanonicalHairId(next);
                slot.profile.outfitId = GameIds.OUTFIT_KHTN;
                slot.equippedOutfitId = GameIds.OUTFIT_KHTN;
                SaveSlotManager.SaveSlot(slot);

                var explorers = FindObjectsByType<PlayerExplorer>(FindObjectsInactive.Exclude);
                for (int i = 0; i < explorers.Length; i++)
                {
                    if (explorers[i] != null) explorers[i].RefreshVisual();
                }

                string label = next == GenderId.Female ? "Nữ tóc ngắn (KHTN)" : "Nam đầu cua (KHTN)";
                GameEventManager.RaiseSystemToast($"[Dev] Đã chuyển nhân vật chính sang {label}!", ToastSeverity.Positive);
            }
            else
            {
                preferredDevGender = preferredDevGender == GenderId.Male ? GenderId.Female : GenderId.Male;
                string label = preferredDevGender == GenderId.Female ? "Nữ tóc ngắn (KHTN)" : "Nam đầu cua (KHTN)";
                GameEventManager.RaiseSystemToast($"[Dev] Preset tiếp theo sẽ dùng nhân vật {label}!", ToastSeverity.Info);
            }
            RefreshStatus();
        }

        void OpenCharacterCreateForTest()
        {
            SetOpen(false);
            InputContextManager.SetContext(InputContext.Exploration);
            if (Application.CanStreamedLevelBeLoaded(GameIds.SCENE_CHARACTER_CREATE))
                SceneManager.LoadScene(GameIds.SCENE_CHARACTER_CREATE);
            else
                GameEventManager.RaiseSystemToast($"Không tìm thấy scene '{GameIds.SCENE_CHARACTER_CREATE}' trong Build Settings!", ToastSeverity.Warning);
        }
    }
}
#endif
