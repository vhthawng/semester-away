using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Minigames.PersonB;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI.Survival;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Automated Play Mode verifier for Member B Step B2 (Scene_Campus.unity):
    /// checks Survival HUD integration without UI overlaps, 8 minimap quest markers,
    /// Student ID desk, Canteen food modal, VinBus 08 return modal, RQ-01 minigame launch,
    /// and captures a 1440x900 visual screenshot.
    /// </summary>
    [InitializeOnLoad]
    public static class MemberBB2Verifier
    {
        const string ActiveKey = "HKDT_MemberBB2Verify_Active";
        const string ModeKey = "HKDT_MemberBB2Verify_Mode";
        const string BatchKey = "HKDT_MemberBB2Verify_Batch";
        const string SaveRootKey = "HKDT_MemberBB2Verify_SaveRoot";
        const string OutDirKey = "HKDT_MemberBB2Verify_OutDir";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static MemberBB2Verifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/10 - Verify Member B2 Scene_Campus (Play Mode)")]
        public static void RunFromMenu() => StartVerify(Path.Combine(Path.GetTempPath(), "MemberBB2Verify"), false, "Campus");

        [MenuItem("Học Kỳ Đầu Tiên/12 - Verify DormStreet P.204 & Hubs (Play Mode)")]
        public static void RunDormFromMenu() => StartVerify(Path.Combine(Path.GetTempPath(), "MemberBB2Verify"), false, "DormStreet");

        public static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("CAMPUS_VERIFY_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Path.GetTempPath(), "MemberBB2Verify");
            StartVerify(outDir, Application.isBatchMode, "Campus");
        }

        public static void VerifyDormStreetQuick()
        {
            string outDir = Environment.GetEnvironmentVariable("CAMPUS_VERIFY_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Path.GetTempPath(), "MemberBB2Verify");
            StartVerify(outDir, Application.isBatchMode, "DormStreet");
        }

        static void StartVerify(string outDir, bool exitBatch, string mode)
        {
            Directory.CreateDirectory(outDir);
            string tempSave = Path.Combine(outDir, "TempSaves_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            if (mode == "DormStreet")
            {
                if (!File.Exists(DormStreetSceneBuilder.DormStreetScenePath))
                    DormStreetSceneBuilder.BuildDormStreetScene();
                EditorSceneManager.OpenScene(DormStreetSceneBuilder.DormStreetScenePath, OpenSceneMode.Single);
            }
            else
            {
                if (!File.Exists(CampusExpansionSceneBuilder.CampusScenePath))
                    CampusExpansionSceneBuilder.BuildCampusScene();
                EditorSceneManager.OpenScene(CampusExpansionSceneBuilder.CampusScenePath, OpenSceneMode.Single);
            }

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(ModeKey, mode);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetString(SaveRootKey, tempSave);
            SessionState.SetString(OutDirKey, outDir);
            ticksWaited = 0;
            EditorApplication.isPlaying = true;
        }

        static void Assert(bool cond, string msg)
        {
            if (cond) { passed++; log.Add("  [PASS] " + msg); }
            else { failed++; log.Add("  [FAIL] " + msg); }
        }

        static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;

            ticksWaited++;
            if (ticksWaited < 5) return;

            string mode = SessionState.GetString(ModeKey, "Campus");
            try
            {
                if (mode == "DormStreet") RunDormStreetChecks();
                else RunAllChecks();
            }
            catch (Exception ex) { failed++; log.Add("  [FAIL] Unhandled exception: " + ex); }
            finally { Finish(); }
        }

        static void RunAllChecks()
        {
            passed = 0;
            failed = 0;
            log.Clear();

            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SaveSlotManager.SetCustomSaveRootForTesting(saveRoot);
            InputContextManager.ResetToExploration();

            // Seed clean test slot
            var slot = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Nguyễn Văn An",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            slot.coins = 100;
            slot.stamina = 30f;
            slot.currentAreaId = GameIds.AREA_01;
            slot.safeSpawnId = "courtyard_entrance";
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);

            var stats = PlayerStatsManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);

            var explorer = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            var ctrl = UnityEngine.Object.FindAnyObjectByType<CampusExpansionController>();
            var survivalHud = UnityEngine.Object.FindAnyObjectByType<SurvivalHudUI>();
            var minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();
            var questMgr = RepeatableQuestManager.EnsureInstance();
            var canvasObj = GameObject.Find("Chapter1HudCanvas");
            var canvas = canvasObj != null ? canvasObj.GetComponent<Canvas>() : UnityEngine.Object.FindAnyObjectByType<Canvas>();

            if (survivalHud != null) survivalHud.RefreshAllFromManagers(instant: true);

            Assert(explorer != null && explorer.SurvivalModeEnabled, "PlayerExplorer has SurvivalModeEnabled on Scene_Campus");
            Assert(ctrl != null && survivalHud != null && minimap != null && minimap.QuestMarkerCount == 8,
                $"Scene_Campus controllers, SurvivalHudUI, and 8 minimap quest markers active (markers={minimap?.QuestMarkerCount ?? 0})");

            // Capture 1440x900 visual screenshot & verify HUD panels do not overlap at 1440x900
            bool hudClean = false;
            string shotPath = CaptureScreen("scene_campus_b2_preview.png", 1440, 900,
                () => hudClean = CheckHudRectsNonOverlapping(canvas != null ? canvas.transform : null));
            Assert(hudClean, "Top-left / top-center / bottom-left / bottom-center HUD panels do not overlap at 1440x900");
            Assert(File.Exists(shotPath) && new FileInfo(shotPath).Length > 1024, "Captured Scene_Campus 1440x900 preview screenshot");

            // 1. Student ID Desk & RQ-01 ID Gate
            var idDesk = UnityEngine.Object.FindAnyObjectByType<StudentIdDeskInteractable>();
            Assert(idDesk != null && !stats.HasStudentCard, "StudentIdDeskInteractable found and player starts without Student ID");
            Assert(!questMgr.CanStartQuest(GameIds.RQ_01, out _),
                "Library study RQ-01 is blocked until player obtains Student ID Card");
            idDesk.Interact(explorer);
            var activeSlot = GameSession.Instance.CurrentSlot;
            Assert(stats.HasStudentCard && activeSlot != null && activeSlot.storyFlags.Contains(GameIds.FLAG_HAS_STUDENT_CARD),
                "StudentIdDeskInteractable grants plastic Student ID and sets FLAG_HAS_STUDENT_CARD");
            Assert(questMgr.CanStartQuest(GameIds.RQ_01, out _),
                "Library study RQ-01 unlocks immediately after obtaining Student ID Card");

            // 2. Unified Canteen Location Hub: Quest Tab (RQ-06) + Visual Food Shop Tab & Yellow "!" Beacon
            var clickInteractor = UnityEngine.Object.FindAnyObjectByType<WorldClickInteractor>();
            Assert(clickInteractor != null, "WorldClickInteractor present on Scene_Campus for E / Mouse Click interaction");

            var allHubs = UnityEngine.Object.FindObjectsByType<LocationHubInteractable>(FindObjectsSortMode.None);
            LocationHubInteractable canteenHub = null, libraryHub = null;
            for (int i = 0; i < allHubs.Length; i++)
            {
                if (allHubs[i].HubId == "HUB_CAMPUS_CANTEEN") canteenHub = allHubs[i];
                else if (allHubs[i].HubId == "HUB_CAMPUS_LIBRARY") libraryHub = allHubs[i];
            }
            Assert(allHubs.Length == 6 && canteenHub != null && libraryHub != null,
                $"All 6 LocationHubInteractable stations placed in Scene_Campus (found {allHubs.Length})");

            var foliage = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.World.AmbientFoliage>();
            Assert(foliage != null && foliage.TreeCount > 0 && Shader.Find("Freshman/TreeSway") != null,
                $"Campus trees are picked up for swaying and falling leaves (trees={(foliage != null ? foliage.TreeCount : 0)})");

            var hubModal = UnityEngine.Object.FindAnyObjectByType<LocationHubModalUI>(FindObjectsInactive.Include);
            var canteenBeacon = canteenHub != null ? canteenHub.GetComponent<WorldQuestBeacon>() : null;
            var libraryBeacon = libraryHub != null ? libraryHub.GetComponent<WorldQuestBeacon>() : null;
            Assert(hubModal != null && canteenBeacon != null && canteenBeacon.IsBeaconVisible && libraryBeacon != null && libraryBeacon.IsBeaconVisible,
                "Yellow '!' WorldQuestBeacon active above Canteen and Library hubs");

            canteenHub.Interact(explorer);
            Assert(hubModal.IsOpen && hubModal.ActiveTabIndex == 0 && hubModal.VisibleQuestCardCount == 1
                && InputContextManager.Current == InputContext.Pause,
                "Canteen hub opens 2-tab LocationHubModalUI on Quests tab (RQ-06) and locks exploration input");
            string questsShot = CaptureScreen("scene_campus_canteen_quests.png", 1440, 900);
            Assert(File.Exists(questsShot) && new FileInfo(questsShot).Length > 1024, "Captured 1440x900 Canteen visual quests modal screenshot");

            hubModal.SelectTab(1);
            Assert(hubModal.ActiveTabIndex == 1 && hubModal.VisibleShopCardCount == 3,
                $"Canteen Shop tab shows 3 illustrated food/drink product cards (visible={hubModal.VisibleShopCardCount})");
            string shopShot = CaptureScreen("scene_campus_canteen_shop.png", 1440, 900);
            Assert(File.Exists(shopShot) && new FileInfo(shopShot).Length > 1024, "Captured 1440x900 Canteen visual shop modal screenshot");

            bool bought = hubModal.TryBuyShopItemAtIndex(1);
            hubModal.Close();
            Assert(bought && stats.Coins == 70 && stats.Stamina >= 84.9f && stats.Stamina <= 95f
                && !hubModal.IsOpen && InputContextManager.Current == InputContext.Exploration,
                "Canteen Shop item deducts 30 Coins, restores +55 Stamina, and closes cleanly to Exploration");

            // 3. VinBus 08 Return Modal (before & after Fast-Travel unlock)
            var busStop = UnityEngine.Object.FindAnyObjectByType<CampusBus08Interactable>();
            Assert(busStop != null, "CampusBus08Interactable present at Main Gate");
            busStop.Interact(explorer);
            var busBtnLbl = GameObject.Find("BtnBoardBus")?.GetComponentInChildren<TextMeshProUGUI>();
            string beforeFastText = busBtnLbl != null ? busBtnLbl.text : "";
            ctrl.CloseAllModals();

            stats.UnlockFastTravelDorm();
            busStop.Interact(explorer);
            string afterFastText = busBtnLbl != null ? busBtnLbl.text : "";
            ctrl.CloseAllModals();
            Assert(beforeFastText.Contains("5 Xu") && afterFastText.Contains("Miễn phí")
                && !ctrl.IsBusModalOpen && InputContextManager.Current == InputContext.Exploration,
                $"VinBus 08 modal switches ticket label on Fast-Travel unlock ('{beforeFastText}' -> '{afterFastText}')");

            // 4. Library Hub (RQ-01 & RQ-04) launch via LocationHubModalUI -> PersonAMinigameHub
            libraryHub.Interact(explorer);
            Assert(hubModal.IsOpen && hubModal.VisibleQuestCardCount == 2,
                $"Library hub lists both RQ-01 & RQ-04 quest cards (visible={hubModal.VisibleQuestCardCount})");

            bool startedRq01 = hubModal.TryStartQuestAtIndex(0);
            var rq01Mg = UnityEngine.Object.FindAnyObjectByType<RQ01_LibraryStudyMinigame>();
            Assert(startedRq01 && questMgr.IsAnyMinigameRunning && rq01Mg != null && rq01Mg.IsRunning
                && InputContextManager.Current == InputContext.MinigameUI,
                "Library hub launches Member A's RQ01_LibraryStudyMinigame cleanly via RepeatableQuestManager");

            rq01Mg.PrepareShowcaseForTesting('D');
            CaptureScreen("scene_campus_q1_laptop.png", 1440, 900);
            rq01Mg.CancelMinigame();
            Assert(!questMgr.IsAnyMinigameRunning && InputContextManager.Current == InputContext.Exploration,
                "Cancelling RQ-01 restores Exploration input cleanly");

            // 5. Landmark Relocation, Open Gate, Outside VinBus, Living Traffic & Post-17:30 Curfew
            Assert(GameObject.Find("Campus_LibraryDeskDecor") == null,
                "Old standalone Library desk decor prop removed");
            AssertTriggerOnlyLandmark("Campus_CanteenFoodCounter", new Vector2(-7.5f, 10.9f), "Căn-tin KHTN");
            AssertTriggerOnlyLandmark("Campus_LibraryHub", new Vector2(-19.0f, -0.3f), "Thư viện · Tòa C");
            AssertTriggerOnlyLandmark("Quest_RQ05_FindRoom", new Vector2(-27.8f, -0.4f), "Tìm phòng · Tòa B–C");
            AssertTriggerOnlyLandmark("Quest_RQ12_ParkingLot", new Vector2(-16.0f, -18.3f), "Bãi giữ xe");
            AssertTriggerOnlyLandmark("Campus_StudentIdDesk", new Vector2(28.5f, -18.4f), "Tòa Điều Hành · Thẻ SV");

            var parkingBeacon = GameObject.Find("Quest_RQ12_ParkingLot")?.GetComponent<WorldQuestBeacon>();
            Assert(parkingBeacon != null && parkingBeacon.IsBeaconVisible,
                "Parking Lot 1 keeps yellow '!' WorldQuestBeacon active before curfew");

            var gateGo = GameObject.Find("Cong truong");
            Assert(gateGo != null && gateGo.GetComponents<BoxCollider2D>().Length == 2,
                "Main gate Cong truong uses 2 split post colliders with open center passage");
            Assert(busStop.transform.position.y < -22.2f && Mathf.Abs(busStop.transform.position.x - 0.2f) < 1.0f,
                "VinBus 08 shelter sits on the south sidewalk across the road");

            var signGo = GameObject.Find("Bang hieu");
            var westPlaza = GameObject.Find("CampusExp_WestBrickPlaza");
            var boulevRoad = GameObject.Find("Duong noi E - Bai xe");
            Assert(signGo != null && Mathf.Abs(signGo.transform.position.y - (-19.90f)) < 0.25f
                && westPlaza != null && boulevRoad != null && boulevRoad.transform.localScale.x >= 52f,
                "Campus sign aligned level with gate, western brick plaza paved, and E-Parking boulevard connected");

            // Idle Stamina auto-regen & Full Interactive Minimap check
            stats.ModifyStamina(-25f, "VerifyIdleRegen");
            float beforeIdleRegen = stats.Stamina;
            explorer.TickMovementInput(Vector2.zero, false, 1.5f);
            explorer.TickMovementInput(Vector2.zero, false, 1.0f);
            Assert(stats.Stamina > beforeIdleRegen,
                $"Standing idle regenerates stamina automatically ({beforeIdleRegen:0.0} -> {stats.Stamina:0.0})");

            minimap.OpenFullMap();
            minimap.SelectFullMapQuest(GameIds.RQ_06);
            Assert(minimap.IsFullMapOpen && minimap.SelectedFullMapQuestId == GameIds.RQ_06
                && minimap.SelectedQuestDetailText.Contains("Bưng khay cơm"),
                "Clickable Minimap opens Full Map Modal and displays quest details on pin click");
            minimap.CloseFullMap();
            Assert(!minimap.IsFullMapOpen && InputContextManager.Current == InputContext.Exploration,
                "Closing Full Map Modal restores Exploration input");

            var vyGo = GameObject.Find("NPC_Vy");
            var tuanGo = GameObject.Find("NPC_Tuan");
            var bookwormGo = GameObject.Find("BgStudent_Bookworm");
            var gamerGo = GameObject.Find("BgStudent_Gamer");
            var trafficCtrl = UnityEngine.Object.FindAnyObjectByType<CampusAmbientTrafficController>();
            var weatherCtrl = UnityEngine.Object.FindAnyObjectByType<CampusWeatherAndEasterEggsController>();

            Assert(vyGo != null && vyGo.activeSelf && tuanGo != null && tuanGo.activeSelf
                && bookwormGo != null && bookwormGo.activeSelf && gamerGo != null && gamerGo.activeSelf,
                "Campus friends (Vy, Anh Tuấn, Bookworm, Gamer) are present before 17:30");
            Assert(trafficCtrl != null && trafficCtrl.CommuterCount >= 6 && trafficCtrl.PedestrianCount >= 20
                && trafficCtrl.HasModularMotorbikeSprites
                && !trafficCtrl.IsTrafficSuspendedForCurfew,
                $"Ambient campus traffic configured ({trafficCtrl?.CommuterCount} modular motorbike commuters + {trafficCtrl?.PedestrianCount} distributed pedestrians) and active before curfew");

            var cycle = DayCycleManager.EnsureInstance();
            var busBeacon = busStop.GetComponent<WorldQuestBeacon>();
            Assert(busBeacon != null && !busBeacon.IsBeaconVisible,
                "Campus VinBus 08 curfew beacon stays hidden before 17:30");

            cycle.AdvanceSeconds(470f);
            Assert(cycle.IsPastCurfew && cycle.MustReturnHomeToSleep
                && !canteenBeacon.IsBeaconVisible && busBeacon.IsBeaconVisible
                && busStop.PromptLabel.Contains("về Phòng trọ ngủ"),
                $"Past 17:30 hides Canteen quest beacon, activates VinBus 08 beacon, and updates prompt ('{busStop.PromptLabel}')");
            Assert(!vyGo.activeSelf && !tuanGo.activeSelf && !bookwormGo.activeSelf && !gamerGo.activeSelf
                && trafficCtrl.IsTrafficSuspendedForCurfew,
                "Past 17:30 curfew hides all campus friends and suspends ambient student traffic");

            busStop.Interact(explorer);
            Assert(ctrl.IsBusModalOpen, "Past 17:30 VinBus 08 return modal remains accessible to ride home");
            ctrl.CloseAllModals();

            // 6. Random 2-5 Day Rain Schedule, Aura Farming Student, 3 Easter Eggs & Proximity Audio Clips
            cycle.EnsureRainScheduleInitialized();
            var slotAfterInit = GameSession.Instance.CurrentSlot;
            Assert(slotAfterInit != null && slotAfterInit.nextRainDay >= 3 && slotAfterInit.nextRainDay <= 6,
                $"Rain schedule initializes within 2-5 days from Day 1 (nextRainDay={slotAfterInit?.nextRainDay})");

            for (int d = 0; d < 6 && !cycle.IsRainingToday; d++)
                cycle.SleepUntilMorning();

            Assert(cycle.IsRainingToday && weatherCtrl != null
                && weatherCtrl.IsRainingVisualActive && weatherCtrl.IsAuraFarmingActive,
                $"Random rain activates within 2-5 days (day={cycle.DayIndex}) and spawns Parking Lot Aura Farming student");
            Assert(vyGo.activeSelf && tuanGo.activeSelf && !trafficCtrl.IsTrafficSuspendedForCurfew,
                "Morning 06:00 restores campus friends and ambient student traffic");

            weatherCtrl.ForceSpawnEasterEggsForTesting();
            Assert(weatherCtrl.IsMuStudentActive && weatherCtrl.IsT1FakerActive && weatherCtrl.IsRonaldoStudentActive
                && weatherCtrl.HasAnimatedEasterEggFrames,
                "All 3 periodic Easter Egg students (MU, T1 Faker Wheelchair, Ronaldo) spawn cleanly with 4-frame movement animations");

            var auraClip = Resources.Load<AudioClip>("Audio/EasterEggs/aura_farming");
            var muClip = Resources.Load<AudioClip>("Audio/EasterEggs/glory_glory_mu");
            var cr7Clip = Resources.Load<AudioClip>("Audio/EasterEggs/ronaldo_siuuu");
            Assert(auraClip != null && auraClip.length > 5f
                && muClip != null && muClip.length > 5f
                && cr7Clip != null && cr7Clip.length > 5f,
                "Easter Egg AudioClips loaded from Resources/Audio/EasterEggs/");

            // 7. Special Campus NPCs (Độ Mixi khô gà, MU at Gym, T1 Faker rolling loop, CR7) & Shared UI Avatar
            var doMixiGo = GameObject.Find("NPC_DoMixi_KhoGa");
            var doMixiNpc = doMixiGo != null ? doMixiGo.GetComponent<CampusSpecialNpcInteractable>() : null;
            bool doMixiOk = false;
            if (doMixiGo != null && doMixiNpc != null
                && doMixiGo.transform.position.x >= -5f && doMixiGo.transform.position.x <= 1f
                && doMixiGo.transform.position.y >= 8.5f && doMixiGo.transform.position.y <= 12.5f)
            {
                doMixiNpc.Interact(null);
                doMixiOk = weatherCtrl.IsSpecialNpcDialogueOpen
                    && (weatherCtrl.ActiveDialogueLine.Contains("khô gà") || weatherCtrl.ActiveDialogueLine.Contains("Độ Mixi"));
                weatherCtrl.CloseSpecialNpcDialogue();
                doMixiOk &= InputContextManager.Current == InputContext.Exploration;
            }
            Assert(doMixiOk, "NPC Phùng Thanh Độ (Khô Gà) stands near Căn-tin and opens talkable idol dialogue");

            Vector3 muPos = weatherCtrl.GetPeriodicEggPosition("EASTER_MU");
            var muGo = GameObject.Find("EASTER_MU");
            var muNpc = muGo != null ? muGo.GetComponent<CampusSpecialNpcInteractable>() : null;
            bool muOk = false;
            if (muNpc != null && muPos.x >= 20f && muPos.x <= 30f && muPos.y >= 8f && muPos.y <= 12f)
            {
                muNpc.Interact(null);
                muOk = weatherCtrl.IsSpecialNpcDialogueOpen && weatherCtrl.ActiveDialogueLine.Contains("MU");
                weatherCtrl.CloseSpecialNpcDialogue();
            }
            Assert(muOk, $"EASTER_MU stands at Nhà Thi Đấu ({muPos.x:0.1}, {muPos.y:0.1}) and opens idol praise dialogue");

            var t1Go = GameObject.Find("EASTER_T1_FAKER");
            var t1Npc = t1Go != null ? t1Go.GetComponent<CampusSpecialNpcInteractable>() : null;
            string t1Bubble = weatherCtrl.GetPeriodicEggBubbleText("EASTER_T1_FAKER");
            bool t1Ok = false;
            if (t1Npc != null && weatherCtrl.IsPeriodicEggRoadLoop("EASTER_T1_FAKER")
                && t1Bubble.Contains("Xương rồng đơm lá đơm hoa"))
            {
                t1Npc.Interact(null);
                t1Ok = weatherCtrl.IsSpecialNpcDialogueOpen && weatherCtrl.ActiveDialogueLine.Contains("Faker");
                weatherCtrl.CloseSpecialNpcDialogue();
            }
            Assert(t1Ok, $"EASTER_T1_FAKER rolls on campus roads with '{t1Bubble}' and opens idol praise dialogue");

            var cr7Go = GameObject.Find("EASTER_RONALDO");
            var cr7Npc = cr7Go != null ? cr7Go.GetComponent<CampusSpecialNpcInteractable>() : null;
            bool cr7Ok = false;
            if (cr7Npc != null)
            {
                cr7Npc.Interact(null);
                cr7Ok = weatherCtrl.IsSpecialNpcDialogueOpen && weatherCtrl.ActiveDialogueLine.Contains("Ronaldo");
                weatherCtrl.CloseSpecialNpcDialogue();
            }
            Assert(cr7Ok, "EASTER_RONALDO opens idol praise dialogue");

            var personBHub = UnityEngine.Object.FindAnyObjectByType<PersonBMinigameHub>();
            bool uiAvatarOk = false;
            if (personBHub != null && personBHub.Catalog != null && canvas != null)
            {
                var verifyAvatar = UiLayeredCharacterAvatar.Create(canvas.transform, "VerifyUiAvatar", new Vector2(96f, 112f));
                verifyAvatar.ApplyPlayerOrDefaultProfile(personBHub.Catalog);
                uiAvatarOk = verifyAvatar.HasValidSprites;
                UnityEngine.Object.Destroy(verifyAvatar.gameObject);
            }
            Assert(uiAvatarOk, "PersonBMinigameHub carries CharacterAppearanceCatalog and UiLayeredCharacterAvatar renders layered sprites");

            // 8. Slice 3 Batch A: RQ-01 Typing, RQ-04 20-Course Reg (60d CD), RQ-03 Registered Class + 1st-Person Board (1d CD)
            var verifySlot = GameSession.Instance.CurrentSlot;
            verifySlot.stamina = 100f;
            verifySlot.sanity = 100f;
            verifySlot.SetQuestCooldown(GameIds.RQ_01, 0f);
            stats.SyncFromCurrentSlot(emitEvents: false);

            int coinsBefore1 = stats.Coins;
            int knowBefore1 = stats.Knowledge;
            bool startRq01Full = questMgr.TryStartQuest(GameIds.RQ_01);
            var mg1 = UnityEngine.Object.FindAnyObjectByType<RQ01_LibraryStudyMinigame>();
            bool rq01KeyboardAndSnippet = startRq01Full && mg1 != null && mg1.IsRunning
                && mg1.HasKeyboardReady && !string.IsNullOrEmpty(mg1.ActiveSnippetText);
            mg1?.CompleteForTesting();
            Assert(rq01KeyboardAndSnippet && !questMgr.IsAnyMinigameRunning
                && stats.Coins >= coinsBefore1 + 80 && stats.Knowledge >= knowBefore1 + 30,
                $"RQ-01 laptop typing displays labeled keyboard + code snippet and grants Coins/Knowledge (know={stats.Knowledge})");

            bool startRq04 = questMgr.TryStartQuest(GameIds.RQ_04);
            var mg4 = UnityEngine.Object.FindAnyObjectByType<RQ04_CourseRegistrationMinigame>();
            bool rq04SetupOk = startRq04 && mg4 != null && mg4.IsRunning
                && mg4.HasVisiblePeople && mg4.TotalCourseCount == 20 && mg4.RequiredTargetCount == 5;
            mg4?.PrepareShowcaseForTesting(courseSelectionPhase: false);
            CaptureScreen("scene_campus_rq04_login.png", 1440, 900);
            mg4?.PrepareShowcaseForTesting(courseSelectionPhase: true, sampleFilter: "");
            CaptureScreen("scene_campus_rq04_courses.png", 1440, 900);
            mg4?.CompleteForTesting();
            int dayAfterReg = cycle.DayIndex;
            bool rq04Locked60Days = !questMgr.CanStartQuest(GameIds.RQ_04, out _)
                && !verifySlot.CanRegisterCourses(dayAfterReg)
                && verifySlot.registeredCourseIds != null && verifySlot.registeredCourseIds.Count == 5
                && verifySlot.nextCourseRegistrationDay == dayAfterReg + SaveSlotData.CourseRegistrationCooldownDays;
            Assert(rq04SetupOk && rq04Locked60Days,
                $"RQ-04 registers 5 random courses from 20-course list with visible people and locks for 60 days (nextDay={verifySlot.nextCourseRegistrationDay})");

            var phoneUi = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Chapter1.PhoneOverlayUI>();
            if (phoneUi != null)
            {
                phoneUi.Open(1);
                CaptureScreen("scene_campus_phone_tkb.png", 1440, 900);
                phoneUi.Close();
            }

            bool startRq03 = questMgr.TryStartQuest(GameIds.RQ_03);
            var mg3 = UnityEngine.Object.FindAnyObjectByType<RQ03_LectureQteMinigame>();
            mg3?.BeginPickerForTesting();
            CaptureScreen("scene_campus_rq03_hallway.png", 1440, 900);
            mg3?.EnterClassroomForTesting(0);
            CaptureScreen("scene_campus_rq03_classroom_seated.png", 1440, 900);
            bool rq03People = startRq03 && mg3 != null && mg3.IsRunning && mg3.HasVisiblePeople;
            mg3?.EnterFirstPersonBoardForTesting();
            bool rq03Board = mg3 != null && mg3.IsFirstPersonBoardActive;
            int knowBefore3 = stats.Knowledge;
            CaptureScreen("scene_campus_rq03_board.png", 1440, 900);
            mg3?.CompleteForTesting();
            string firstRegCourse = verifySlot.registeredCourseIds.Count > 0 ? verifySlot.registeredCourseIds[0] : "";
            bool rq03Studied = !questMgr.IsAnyMinigameRunning && stats.Knowledge >= knowBefore3 + 6
                && !string.IsNullOrEmpty(firstRegCourse) && !verifySlot.CanStudyCourse(firstRegCourse, dayAfterReg);

            for (int c = 1; c < verifySlot.registeredCourseIds.Count; c++)
                verifySlot.MarkCourseStudied(verifySlot.registeredCourseIds[c], dayAfterReg);
            bool rq03BlockedSameDay = !questMgr.CanStartQuest(GameIds.RQ_03, out _);
            cycle.SleepUntilMorning();
            bool rq03ResetNextDay = verifySlot.CanStudyCourse(firstRegCourse, cycle.DayIndex)
                && questMgr.CanStartQuest(GameIds.RQ_03, out _);
            Assert(rq03People && rq03Board && rq03Studied && rq03BlockedSameDay && rq03ResetNextDay,
                $"RQ-03 classroom + 1st-person board awards +Knowledge/+Sanity and enforces 1-day per-course cooldown (nextDay={cycle.DayIndex})");

            if (questMgr.TryStartQuest(GameIds.RQ_13))
            {
                var mg13 = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Minigames.PersonB.RQ13_GymPenaltyMinigame>();
                mg13?.BeginAimForTesting();
                CaptureScreen("scene_campus_rq13_gym_penalty.png", 1440, 900);
                mg13?.CancelMinigame();
            }

            if (questMgr.TryStartQuest(GameIds.RQ_09))
            {
                var mg9 = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Minigames.PersonB.RQ09_MakeFriendsDialogueMinigame>();
                mg9?.BeginMemorizeForTesting();
                CaptureScreen("scene_campus_rq09_friends.png", 1440, 900);
                mg9?.CancelMinigame();
            }
        }

        static void AssertTriggerOnlyLandmark(string goName, Vector2 expectedPos, string label)
        {
            var go = GameObject.Find(goName);
            var col = go != null ? go.GetComponent<BoxCollider2D>() : null;
            Assert(go != null && go.GetComponent<SpriteRenderer>() == null
                && col != null && col.isTrigger
                && Vector2.Distance(go.transform.position, expectedPos) < 0.5f,
                $"Landmark '{label}' ({goName}) is trigger-only without extra prop at {expectedPos}");
        }

        static void RunDormStreetChecks()
        {
            passed = 0;
            failed = 0;
            log.Clear();

            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SaveSlotManager.SetCustomSaveRootForTesting(saveRoot);
            InputContextManager.ResetToExploration();

            var slot = SaveSlotData.CreateNew(2, new PlayerProfile
            {
                playerName = "Lê Thị Bình",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_BOB,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.QuangNgai
            });
            slot.coins = 100;
            slot.stamina = 80f;
            slot.sanity = 60f;
            slot.currentAreaId = GameIds.SCENE_DORM_STREET;
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);

            var stats = PlayerStatsManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);
            UnityEngine.Object.FindAnyObjectByType<SurvivalHudUI>()?.RefreshAllFromManagers(instant: true);
            var activeSlot = GameSession.Instance.CurrentSlot;

            var explorer = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            var clickInteractor = UnityEngine.Object.FindAnyObjectByType<WorldClickInteractor>();
            var hubModal = UnityEngine.Object.FindAnyObjectByType<LocationHubModalUI>(FindObjectsInactive.Include);
            Assert(explorer != null && clickInteractor != null && hubModal != null,
                "Scene_DormStreet has PlayerExplorer, WorldClickInteractor, and LocationHubModalUI");

            // 1. Test-only practice board & modal completely removed
            Assert(GameObject.Find("MvpPracticeBoard_6Minigames") == null
                && GameObject.Find("PracticeBoardModalOverlay") == null,
                "Test-only MvpPracticeBoard_6Minigames and PracticeBoardModalOverlay removed from Scene_DormStreet");

            // 2. Drink Stall & Interior Coffee Hubs + Yellow Beacons
            var hubs = UnityEngine.Object.FindObjectsByType<LocationHubInteractable>(FindObjectsSortMode.None);
            LocationHubInteractable drinkHub = null, coffeeHub = null;
            for (int i = 0; i < hubs.Length; i++)
            {
                if (hubs[i].HubId == "HUB_DORM_DRINK_STALL") drinkHub = hubs[i];
                else if (hubs[i].HubId == "HUB_DORM_COFFEE_CORNER") coffeeHub = hubs[i];
            }
            var drinkBeacon = drinkHub != null ? drinkHub.GetComponent<WorldQuestBeacon>() : null;
            var coffeeBeacon = coffeeHub != null ? coffeeHub.GetComponent<WorldQuestBeacon>() : null;
            Assert(drinkHub != null && drinkBeacon != null && drinkBeacon.IsBeaconVisible
                && drinkHub.QuestIds != null && drinkHub.QuestIds.Length == 1 && drinkHub.QuestIds[0] == GameIds.RQ_10
                && drinkHub.ShopItems != null && drinkHub.ShopItems.Length == 3,
                "HUB_DORM_DRINK_STALL has visible yellow '!' beacon, RQ-10, and 3 drink shop cards");
            Assert(coffeeHub != null && coffeeBeacon != null && coffeeBeacon.IsBeaconVisible
                && coffeeHub.QuestIds != null && coffeeHub.QuestIds.Length == 1 && coffeeHub.QuestIds[0] == GameIds.RQ_11,
                "HUB_DORM_COFFEE_CORNER has visible yellow '!' beacon and RQ-11");

            // 3. Portal_EnterDormP204 collider, lock gate, and P.204 interior transition
            var enterObj = GameObject.Find("Portal_EnterDormP204");
            var enterPortal = enterObj != null ? enterObj.GetComponent<DormDoorPortalInteractable>() : null;
            var enterCol = enterObj != null ? enterObj.GetComponent<BoxCollider2D>() : null;
            Assert(enterPortal != null && enterCol != null && enterCol.isTrigger,
                "Portal_EnterDormP204 has valid DormDoorPortalInteractable and trigger BoxCollider2D");

            enterPortal.Interact(explorer);
            Assert(explorer.transform.position.x < 50f && (activeSlot == null || activeSlot.safeSpawnId != "dorm_room_p204"),
                "Portal_EnterDormP204 stays locked before FLAG_DORM_UNLOCKED is set");

            activeSlot.storyFlags.Add(GameIds.FLAG_DORM_UNLOCKED);
            enterPortal.Interact(explorer);
            Assert(explorer.transform.position.x > 100f && activeSlot.safeSpawnId == "dorm_room_p204",
                $"Portal_EnterDormP204 enters Dorm P.204 after unlock (playerX={explorer.transform.position.x:0.0})");

            string dormShot = CaptureScreen("scene_dormstreet_p204_preview.png", 1440, 900);
            Assert(File.Exists(dormShot) && new FileInfo(dormShot).Length > 1024, "Captured 1440x900 Dorm P.204 preview screenshot");

            // 4. Test launching Q11 from Dorm Coffee Hub & buying drink at Drink Stall Hub
            coffeeHub.Interact(explorer);
            bool startedQ11 = hubModal.TryStartQuestAtIndex(0);
            var rq11Mg = UnityEngine.Object.FindAnyObjectByType<RQ11_DormCoffeeMakingMinigame>();
            Assert(startedQ11 && rq11Mg != null && rq11Mg.IsRunning && InputContextManager.Current == InputContext.MinigameUI,
                "HUB_DORM_COFFEE_CORNER launches RQ11_DormCoffeeMakingMinigame cleanly");
            rq11Mg?.PrepareShowcaseForTesting();
            CaptureScreen("scene_dormstreet_q11_coffee.png", 1440, 900);
            rq11Mg.CancelMinigame();
            Assert(InputContextManager.Current == InputContext.Exploration, "Cancelling Q11 restores Exploration input");

            drinkHub.Interact(explorer);
            hubModal.SelectTab(1);
            bool boughtDrink = hubModal.TryBuyShopItemAtIndex(0);
            hubModal.Close();
            Assert(boughtDrink && stats.Coins == 90 && Mathf.Approximately(stats.Sanity, 85f)
                && !hubModal.IsOpen && InputContextManager.Current == InputContext.Exploration,
                "Drink Stall shop item deducts 10 Coins, restores +25 Sanity, and closes cleanly");

            drinkHub.Interact(explorer);
            bool startedQ10 = hubModal.TryStartQuestAtIndex(0);
            var rq10Mg = UnityEngine.Object.FindAnyObjectByType<RQ10_StreetIcedTeaMinigame>();
            Assert(startedQ10 && rq10Mg != null && rq10Mg.IsRunning && rq10Mg.HasVisiblePeople
                && InputContextManager.Current == InputContext.MinigameUI,
                "HUB_DORM_DRINK_STALL launches RQ10_StreetIcedTeaMinigame with created player avatar cleanly");
            rq10Mg?.PrepareShowcaseForTesting();
            CaptureScreen("scene_dormstreet_q10_tea.png", 1440, 900);
            rq10Mg?.CancelMinigame();
            Assert(InputContextManager.Current == InputContext.Exploration, "Cancelling Q10 restores Exploration input");

            var storyTitleCard = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Story.TitleCardUI>();
            if (storyTitleCard != null) storyTitleCard.gameObject.SetActive(false);

            var hubA = UnityEngine.Object.FindAnyObjectByType<PersonAMinigameHub>();
            if (hubA != null && hubA.LaunchMinigame(GameIds.RQ_08))
            {
                var rq08Mg = hubA.ResolveMinigame(GameIds.RQ_08) as RQ08_TrashThrowMinigame;
                rq08Mg?.PrepareShowcaseForTesting();
                CaptureScreen("scene_dormstreet_rq08_balcony.png", 1440, 900);
                rq08Mg?.CancelMinigame();
            }

            if (hubA != null && hubA.LaunchMinigame(GameIds.RQ_04))
            {
                var mg4 = hubA.ResolveMinigame(GameIds.RQ_04) as RQ04_CourseRegistrationMinigame;
                bool rq04SetupOk = mg4 != null && mg4.IsRunning
                    && mg4.HasVisiblePeople && mg4.TotalCourseCount == 20 && mg4.RequiredTargetCount == 5;
                mg4?.PrepareShowcaseForTesting(courseSelectionPhase: false);
                CaptureScreen("scene_campus_rq04_login.png", 1440, 900);
                mg4?.PrepareShowcaseForTesting(courseSelectionPhase: true, sampleFilter: "");
                CaptureScreen("scene_campus_rq04_courses.png", 1440, 900);
                mg4?.CompleteForTesting();
                int dayAfterReg = DayCycleManager.EnsureInstance().DayIndex;
                bool rq04SavedAndLocked = activeSlot.registeredCourseIds != null
                    && activeSlot.registeredCourseIds.Count == 5
                    && !activeSlot.CanRegisterCourses(dayAfterReg)
                    && activeSlot.nextCourseRegistrationDay == dayAfterReg + SaveSlotData.CourseRegistrationCooldownDays;
                Assert(rq04SetupOk && rq04SavedAndLocked,
                    $"RQ-04 3-zone desk portal registers 5 courses from 20-course list and locks 60 days (nextDay={activeSlot.nextCourseRegistrationDay})");
            }

            bool rq07Launched = hubA != null && hubA.LaunchMinigame(GameIds.RQ_07);
            if (rq07Launched)
            {
                var rq07Mg = hubA.ResolveMinigame(GameIds.RQ_07) as RQ07_BusChaseRunnerMinigame;
                CaptureScreen("scene_dormstreet_rq07_intro.png", 1440, 900);
                rq07Mg?.PrepareShowcaseForTesting();
                CaptureScreen("scene_dormstreet_rq07_buschase.png", 1440, 900);
                rq07Mg?.CompleteForTesting();
            }
            Assert(rq07Launched && stats.FastTravelDormUnlocked, "RQ-07 2.5D chase completion unlocks Fast-Travel back to Dorm");

            if (activeSlot.stamina < 25f)
            {
                activeSlot.stamina = 100f;
                stats.SyncFromCurrentSlot(emitEvents: false);
            }
            bool rq03Launched = hubA != null && hubA.LaunchMinigame(GameIds.RQ_03);
            if (rq03Launched)
            {
                var mg3 = hubA.ResolveMinigame(GameIds.RQ_03) as RQ03_LectureQteMinigame;
                mg3?.BeginPickerForTesting();
                CaptureScreen("scene_dormstreet_rq03_hallway.png", 1440, 900);
                mg3?.EnterClassroomForTesting(0);
                CaptureScreen("scene_dormstreet_rq03_classroom.png", 1440, 900);
                mg3?.EnterFirstPersonBoardForTesting();
                bool rq03Board = mg3 != null && mg3.IsFirstPersonBoardActive;
                bool rq03People = mg3 != null && mg3.HasVisiblePeople;
                int knowBefore3 = stats.Knowledge;
                CaptureScreen("scene_dormstreet_rq03_board.png", 1440, 900);
                mg3?.CompleteForTesting();
                string firstRegCourse = activeSlot.registeredCourseIds.Count > 0 ? activeSlot.registeredCourseIds[0] : "";
                int studyDay = DayCycleManager.EnsureInstance().DayIndex;
                bool rq03AwardedAndCooled = stats.Knowledge == knowBefore3 + 6
                    && !string.IsNullOrEmpty(firstRegCourse) && !activeSlot.CanStudyCourse(firstRegCourse, studyDay)
                    && InputContextManager.Current == InputContext.Exploration;
                Assert(rq03Board && rq03People && rq03AwardedAndCooled,
                    $"RQ-03 Full-Bleed hallway/classroom/6-question chalkboard grants +6 Knowledge and 1-day per-course cooldown (deltaKnow={stats.Knowledge - knowBefore3})");
            }
            else
            {
                Assert(false, "RQ-03 launches cleanly from DormStreet Hub");
            }

            // 5. Post-17:30 Curfew & Mandatory Overnight Sleep to End Day
            var ctrl = UnityEngine.Object.FindAnyObjectByType<DormStreetController>();
            var cycle = DayCycleManager.EnsureInstance();
            var questMgr = RepeatableQuestManager.EnsureInstance();
            var survivalHud = UnityEngine.Object.FindAnyObjectByType<SurvivalHudUI>();
            Assert(ctrl != null && survivalHud != null, "DormStreetController and SurvivalHudUI present for curfew test");

            activeSlot.dayIndex = 1;
            activeSlot.dayElapsedSeconds = 120f;
            survivalHud.RefreshAllFromManagers(instant: true);

            var bed = UnityEngine.Object.FindAnyObjectByType<DormBedInteractable>();
            var bedBeacon = bed != null ? bed.GetComponent<WorldQuestBeacon>() : null;

            ctrl.OpenSleepModal();
            var sleepMorningBtnBefore = GameObject.Find("BtnSleepMorning")?.GetComponent<Button>();
            Assert(sleepMorningBtnBefore != null && !sleepMorningBtnBefore.interactable
                && !cycle.IsPastCurfew && coffeeBeacon.IsBeaconVisible
                && bedBeacon != null && !bedBeacon.IsBeaconVisible,
                "Before 17:30: BtnSleepMorning disabled, bed beacon hidden, coffee quest beacon visible");
            ctrl.CloseAllModals();

            cycle.AdvanceSeconds(700f); // 120 + 700 = 820 > 720 -> clamps at 23:59 instead of auto-advancing Day
            Assert(cycle.DayIndex == 1 && cycle.FormattedClock == "23:59"
                && cycle.IsPastCurfew && cycle.MustReturnHomeToSleep
                && !questMgr.CanStartQuest(GameIds.RQ_11, out _) && !coffeeBeacon.IsBeaconVisible
                && bedBeacon != null && bedBeacon.IsBeaconVisible
                && survivalHud.DisplayedDayShiftText.Contains("Về nhà ngủ"),
                $"Past 17:30 clamps at Day 1 23:59, blocks quests, lights up bed beacon, and shows 'Về nhà ngủ' (clock={cycle.FormattedClock})");

            cycle.BeginNightRestrictedActivity("Khu Hội Kín");
            Assert(!cycle.MustReturnHomeToSleep && questMgr.CanStartQuest(GameIds.RQ_11, out _),
                "BeginNightRestrictedActivity allows Restricted Zone / night exception past 17:30");
            cycle.EndNightRestrictedActivity();
            Assert(cycle.MustReturnHomeToSleep && !questMgr.CanStartQuest(GameIds.RQ_11, out _),
                "EndNightRestrictedActivity restores curfew prompt until sleeping at dorm");

            ctrl.OpenSleepModal();
            var sleepMorningBtnAfter = GameObject.Find("BtnSleepMorning")?.GetComponent<Button>();
            Assert(sleepMorningBtnAfter != null && sleepMorningBtnAfter.interactable,
                "After 17:30: BtnSleepMorning enabled so player can sleep to end the day");
            sleepMorningBtnAfter.onClick.Invoke();
            Assert(cycle.DayIndex == 2 && cycle.CurrentShift == DayShiftId.Morning
                && !cycle.IsPastCurfew && coffeeBeacon.IsBeaconVisible,
                $"Sleeping in P.204 advances to Day {cycle.DayIndex} Morning and restores quest beacons");

            // 6. P.204 Dorm Storage (Desk Backpack + Fridge Food Box), Fridge/Kitchen Recovery & 15-Day Resupply
            var groundBox = GameObject.Find("Prop_StyrofoamBox");
            var storedBp = GameObject.Find("Zone_Interior_DormRoomP204")?.transform.Find("Dorm_StoredBackpack")?.gameObject;
            var deskInteract = UnityEngine.Object.FindAnyObjectByType<DormDeskInteractable>();
            var fridgeInteract = UnityEngine.Object.FindAnyObjectByType<DormFridgeInteractable>();
            var kitchenInteract = UnityEngine.Object.FindAnyObjectByType<DormKitchenInteractable>();
            Assert(deskInteract != null && fridgeInteract != null && kitchenInteract != null && storedBp != null,
                "DormDeskInteractable, DormFridgeInteractable, DormKitchenInteractable, and Dorm_StoredBackpack exist in P.204");

            ctrl.PickupBackpack();
            deskInteract.Interact(explorer);
            Assert(!ctrl.IsWearingBackpack && activeSlot.backpackStoredAtDesk && storedBp.activeSelf,
                "Desk stores carried backpack cleanly and sets backpackStoredAtDesk");

            ctrl.PickupStyrofoamBox();
            fridgeInteract.Interact(explorer);
            Assert(!ctrl.IsCarryingStyrofoamBox && activeSlot.fridgeFoodServings == SaveSlotData.FoodBoxServingsPerDelivery
                && !activeSlot.pendingFoodBoxOutside && activeSlot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_DONE),
                $"Fridge stores hometown food box (+{SaveSlotData.FoodBoxServingsPerDelivery} servings) and clears pending box outside");

            stats.ModifyStamina(-75f, "TestDrain");
            stats.ModifySanity(-65f, "TestDrain");
            float stBeforeEat = stats.Stamina;
            float saBeforeEat = stats.Sanity;

            fridgeInteract.Interact(explorer);
            var eatColdBtn = GameObject.Find("BtnFridgeEatCold")?.GetComponent<Button>();
            Assert(ctrl.IsFridgeModalOpen && eatColdBtn != null && eatColdBtn.interactable,
                "Fridge modal opens with Eat Cold action");
            eatColdBtn.onClick.Invoke();
            ctrl.CloseAllModals();
            Assert(activeSlot.fridgeFoodServings == 4
                && Mathf.Approximately(stats.Stamina, Mathf.Min(stats.MaxStamina, stBeforeEat + 25f))
                && Mathf.Approximately(stats.Sanity, Mathf.Min(stats.MaxSanity, saBeforeEat + 20f)),
                $"Eating cold food from Fridge leaves {activeSlot.fridgeFoodServings} servings and restores +25 Stamina / +20 Sanity");

            float stBeforeCook = stats.Stamina;
            float saBeforeCook = stats.Sanity;
            kitchenInteract.Interact(explorer);
            var kitchenUi = UnityEngine.Object.FindAnyObjectByType<DormKitchenModalUI>(FindObjectsInactive.Include);
            var cardHomeBtn = GameObject.Find("CardRecipeHomeMeal")?.GetComponent<Button>();
            var cardNoodleBtn = GameObject.Find("CardRecipeNoodle")?.GetComponent<Button>();
            var stageIngBtn = GameObject.Find("BtnStageIngredient")?.GetComponent<Button>();
            var stirBtn = GameObject.Find("BtnStirPot")?.GetComponent<Button>();
            Assert(ctrl.IsKitchenModalOpen && kitchenUi != null && cardHomeBtn != null && cardNoodleBtn != null
                && stageIngBtn != null && stirBtn != null,
                "Interactive Kitchen modal opens with recipe cards, ingredient slot, and stir button");

            if (stageIngBtn != null) stageIngBtn.onClick.Invoke();
            Assert(kitchenUi != null && kitchenUi.IsIngredientStaged,
                "Kitchen ingredient slot stages ingredient into pot");
            Canvas.ForceUpdateCanvases();
            var kitchenCardRt = GameObject.Find("KitchenModalOverlay")?.transform.Find("Card") as RectTransform;
            Assert(kitchenCardRt != null && kitchenCardRt.rect.width > 500f && kitchenCardRt.rect.height > 400f,
                "Kitchen modal Card RectTransform has positive non-zero layout bounds");
            string kitchenShot = CaptureScreen("scene_dormstreet_kitchen_ui.png", 1440, 900);
            Assert(File.Exists(kitchenShot) && new FileInfo(kitchenShot).Length > 1024,
                "Captured 1440x900 interactive Kitchen UI screenshot");

            if (cardNoodleBtn != null) cardNoodleBtn.onClick.Invoke();
            var cookNoodleBtn = GameObject.Find("BtnKitchenCookNoodle")?.GetComponent<Button>();
            Assert(kitchenUi != null && kitchenUi.SelectedRecipe == DormKitchenModalUI.RecipeKind.Noodle
                && cookNoodleBtn != null && cookNoodleBtn.gameObject.activeInHierarchy,
                "Selecting Noodle card activates Noodle cook action");

            if (cardHomeBtn != null) cardHomeBtn.onClick.Invoke();
            var cookHomeBtn = GameObject.Find("BtnKitchenCookHome")?.GetComponent<Button>();
            Assert(ctrl.IsKitchenModalOpen && cookHomeBtn != null && cookHomeBtn.interactable,
                "Selecting Home Meal card activates Cook Home Meal action");
            cookHomeBtn.onClick.Invoke();
            ctrl.CloseAllModals();
            Assert(activeSlot.fridgeFoodServings == 3
                && Mathf.Approximately(stats.Stamina, Mathf.Min(stats.MaxStamina, stBeforeCook + 65f))
                && Mathf.Approximately(stats.Sanity, Mathf.Min(stats.MaxSanity, saBeforeCook + 45f)),
                $"Cooking home meal at Kitchen leaves {activeSlot.fridgeFoodServings} servings and restores +65 Stamina / +45 Sanity");

            // Advance to Day 16 (15 days after initial Day 1 delivery) via overnight sleep -> new food box delivered outside
            activeSlot.dayIndex = 15;
            activeSlot.lastFoodBoxDeliveryDay = 1;
            activeSlot.pendingFoodBoxOutside = false;
            if (groundBox != null) groundBox.SetActive(false);

            cycle.SleepUntilMorning();
            Assert(cycle.DayIndex == 16 && activeSlot.pendingFoodBoxOutside
                && activeSlot.lastFoodBoxDeliveryDay == 16 && (groundBox == null || groundBox.activeSelf),
                $"15-day resupply delivered new hometown food box on Day {cycle.DayIndex}");
        }

        static bool CheckHudRectsNonOverlapping(Transform canvasRoot)
        {
            if (canvasRoot == null) return false;
            // Four-corner layout (refactor-hud-phone-jobs): StudentCard is merged into the stats header and
            // the bottom controls bar moved into the pause menu.
            string[] names = { "SurvivalStatsPanel", "DayShiftClockCard", "CampusMinimapHud", "ObjectiveCard",
                "BtnPhoneHud", "BtnOpenJournal", "BtnPauseMenu" };
            var rects = new RectTransform[names.Length];
            for (int k = 0; k < names.Length; k++)
            {
                rects[k] = canvasRoot.Find(names[k]) as RectTransform;
                if (rects[k] == null) return false;
            }
            if (canvasRoot.Find("StudentCard") != null || canvasRoot.Find("BottomControlsBar") != null)
                return false;

            for (int a = 0; a < rects.Length; a++)
                for (int b = a + 1; b < rects.Length; b++)
                    if (Overlaps(rects[a], rects[b])) return false;
            return true;
        }

        static bool Overlaps(RectTransform a, RectTransform b)
        {
            var ra = GetRectInCanvas(a);
            var rb = GetRectInCanvas(b);
            return ra.Overlaps(rb);
        }

        static Rect GetRectInCanvas(RectTransform rt)
        {
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float xMin = Mathf.Min(corners[0].x, corners[2].x) + 1f;
            float xMax = Mathf.Max(corners[0].x, corners[2].x) - 1f;
            float yMin = Mathf.Min(corners[0].y, corners[2].y) + 1f;
            float yMax = Mathf.Max(corners[0].y, corners[2].y) - 1f;
            return Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin, xMax), Mathf.Max(yMin, yMax));
        }

        static string CaptureScreen(string fileName, int width, int height, Action onRenderedLayoutReady = null)
        {
            string outDir = SessionState.GetString(OutDirKey, Path.GetTempPath());
            string fullPath = Path.Combine(outDir, fileName);

            var cam = Camera.main;
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            var prevModes = new RenderMode[canvases.Length];
            var prevCams = new Camera[canvases.Length];
            var prevDists = new float[canvases.Length];
            int prevMask = cam.cullingMask;

            var rt = new RenderTexture(width, height, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                if (cam.cullingMask == 0) cam.cullingMask = ~0;
                for (int i = 0; i < canvases.Length; i++)
                {
                    prevModes[i] = canvases[i].renderMode;
                    prevCams[i] = canvases[i].worldCamera;
                    prevDists[i] = canvases[i].planeDistance;
                    if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                        canvases[i].worldCamera = cam;
                        canvases[i].planeDistance = 5f;
                    }
                }
                cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                onRenderedLayoutReady?.Invoke();
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("CAMPUS_B2_CAPTURE: " + fullPath);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                cam.cullingMask = prevMask;
                for (int i = 0; i < canvases.Length; i++)
                {
                    canvases[i].renderMode = prevModes[i];
                    canvases[i].worldCamera = prevCams[i];
                    canvases[i].planeDistance = prevDists[i];
                }
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }

            return fullPath;
        }

        static void Finish()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SessionState.SetBool(ActiveKey, false);
            SaveSlotManager.SetCustomSaveRootForTesting(null);
            GameEventManager.ClearAllListeners();
            InputContextManager.ResetToExploration();

            if (!string.IsNullOrEmpty(saveRoot) && Directory.Exists(saveRoot))
            {
                try { Directory.Delete(saveRoot, true); }
                catch { /* best-effort temp cleanup */ }
            }

            Debug.Log($"MEMBER_B_B2_VERIFY_SUMMARY: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }
    }
}
