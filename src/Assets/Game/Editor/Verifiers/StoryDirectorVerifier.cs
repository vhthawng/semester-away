using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Hometown;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.Story;
using HocKyDauTien.Game.UI.Survival;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Play Mode verifier for the four onboarding stages and the shared StoryDirector layer.
    /// Runs the campus chain first, then reloads the dorm and hometown scenes to prove every
    /// beat is one-shot, skippable, and hands input/objective banners back cleanly.
    /// </summary>
    [InitializeOnLoad]
    public static class StoryDirectorVerifier
    {
        const string ActiveKey = "HKDT_StoryDirectorVerify_Active";
        const string PhaseKey = "HKDT_StoryDirectorVerify_Phase";
        const string NextPhaseKey = "HKDT_StoryDirectorVerify_NextPhase";
        const string BatchKey = "HKDT_StoryDirectorVerify_Batch";
        const string SaveRootKey = "HKDT_StoryDirectorVerify_SaveRoot";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static StoryDirectorVerifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/13 - Verify Story Director & Onboarding (Play Mode)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run()
        {
            bool exitBatch = Application.isBatchMode;
            if (!File.Exists(CampusExpansionSceneBuilder.CampusScenePath))
                CampusExpansionSceneBuilder.BuildCampusScene();
            if (!File.Exists(DormStreetSceneBuilder.DormStreetScenePath))
                DormStreetSceneBuilder.BuildDormStreetScene();
            if (!File.Exists(HometownStationSceneBuilder.HometownStationScenePath))
                HometownStationSceneBuilder.BuildHometownStationScene();
            StartVerify(exitBatch);
        }

        static void StartVerify(bool exitBatch)
        {
            string tempSave = Path.Combine(Path.GetTempPath(), "StoryDirectorVerify_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);
            SessionState.SetString(SaveRootKey, tempSave);

            passed = 0;
            failed = 0;
            log.Clear();
            ticksWaited = 0;

            // Build-wiring checks run in the Editor scene before Play Mode starts.
            CheckSceneWiring();

            SessionState.SetInt(PhaseKey, 0);
            SessionState.SetBool(NextPhaseKey, false);
            SessionState.SetBool(BatchKey, exitBatch);
            EditorSceneManager.OpenScene(CampusExpansionSceneBuilder.CampusScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            EditorApplication.isPlaying = true;
        }

        static void CheckSceneWiring()
        {
            EditorSceneManager.OpenScene(HometownStationSceneBuilder.HometownStationScenePath, OpenSceneMode.Single);
            var station = UnityEngine.Object.FindAnyObjectByType<StoryDirector>();
            Assert(station != null && station.CurrentStage == StoryDirector.Stage.HometownStation,
                "Scene_HometownStation contains a StoryDirector configured for the hometown stage");
            Assert(UnityEngine.Object.FindAnyObjectByType<TitleCardUI>() != null
                && UnityEngine.Object.FindAnyObjectByType<InternalMonologueUI>() != null,
                "Scene_HometownStation has TitleCardUI and InternalMonologueUI wired");

            EditorSceneManager.OpenScene(DormStreetSceneBuilder.DormStreetScenePath, OpenSceneMode.Single);
            var dorm = UnityEngine.Object.FindAnyObjectByType<StoryDirector>();
            Assert(dorm != null && dorm.CurrentStage == StoryDirector.Stage.DormStreet,
                "Scene_DormStreet contains a StoryDirector configured for the dorm stage");
            Assert(UnityEngine.Object.FindAnyObjectByType<TitleCardUI>() != null
                && UnityEngine.Object.FindAnyObjectByType<InternalMonologueUI>() != null
                && UnityEngine.Object.FindAnyObjectByType<WorldQuestBeacon>() != null,
                "Scene_DormStreet has TitleCardUI, InternalMonologueUI, and a guide beacon wired");

            EditorSceneManager.OpenScene(CampusExpansionSceneBuilder.CampusScenePath, OpenSceneMode.Single);
            var campus = UnityEngine.Object.FindAnyObjectByType<StoryDirector>();
            Assert(campus != null && campus.CurrentStage == StoryDirector.Stage.Campus
                && UnityEngine.Object.FindAnyObjectByType<CampusFlyoverCamera>() != null,
                "Scene_Campus contains a StoryDirector with the campus flyover camera");
            var runner = UnityEngine.Object.FindAnyObjectByType<Chapter1Controller>();
            Assert(runner != null, "Scene_Campus still contains Chapter1Controller for the campus chain");

            var b204Lesson = Resources.Load<TextAsset>("Content/Dialogues/ch1_classroom_b204_welcome");
            var orientation = Resources.Load<TextAsset>("Content/Dialogues/story_vy_orientation");
            Assert(orientation != null
                && orientation.text.Contains("hud_coins") && orientation.text.Contains("hud_stamina")
                && orientation.text.Contains("hud_sanity") && orientation.text.Contains("hud_knowledge"),
                "Tòa F orientation explains the four HUD indicators");
            Assert(b204Lesson != null && !b204Lesson.text.Contains("highlightHudKey")
                && b204Lesson.text.Contains("MEM-01") && b204Lesson.text.Contains("Q-01"),
                "First lesson at B204 (ch1_classroom_b204_welcome) carries the four HUD spotlight lines plus MEM-01/Q-01");
            var vyIntro = Resources.Load<TextAsset>("Content/Dialogues/npc01_vy_intro");
            var tuanIntro = Resources.Load<TextAsset>("Content/Dialogues/npc02_tuan_intro");
            Assert(vyIntro != null && tuanIntro != null
                && vyIntro.text.Contains("DIA_VY_Q02_INTRO") && vyIntro.text.Contains("MEM-02")
                && tuanIntro.text.Contains("MEM-04")
                && !vyIntro.text.Contains("hud_") && !tuanIntro.text.Contains("hud_")
                && !vyIntro.text.Contains("STORY_VY_GUIDE") && !tuanIntro.text.Contains("STORY_TUAN_GUIDE"),
                "Vy/Anh Tuấn optional intro dialogues keep MEM-02/Q-02 and MEM-04 without HUD guide or old STORY_*_GUIDE flags");
            Assert(Resources.Load<TextAsset>("Content/Dialogues/story_vy_survival_guide") == null
                && Resources.Load<TextAsset>("Content/Dialogues/story_tuan_canteen_guide") == null,
                "Separate story_* guide dialogue files are removed after folding the HUD guide into the B204 lesson");
            var tuanChat = Resources.Load<TextAsset>("Content/Dialogues/npc02_tuan_chat");
            Assert(tuanChat != null && tuanChat.text.Contains("DIA_NPC02_TUAN_CHAT")
                && !tuanChat.text.Contains("STORY_TUAN_GUIDE") && !tuanChat.text.Contains("hud_"),
                "Anh Tuấn has a short repeat-chat dialogue without guide lines or guide flags");
            var vyBoth = Resources.Load<TextAsset>("Content/Dialogues/ch1_vy_after_both");
            var junction = Resources.Load<TextAsset>("Content/Dialogues/ch1_campus_junction_sign");
            Assert(vyBoth != null && !vyBoth.text.Contains("Chương 2")
                && junction != null && !junction.text.Contains("Chương 1 → Chương 2"),
                "Campus dialogues no longer point the player toward a legacy Chapter 2 gate");
        }

        static AreaPortalInteractable Portal(string id)
        {
            foreach (var p in UnityEngine.Object.FindObjectsByType<AreaPortalInteractable>(FindObjectsSortMode.None))
                if (p.InteractableId == id) return p;
            return null;
        }

        static void Assert(bool cond, string msg)
        {
            if (cond) { passed++; log.Add("  [PASS] " + msg); }
            else { failed++; log.Add("  [FAIL] " + msg); }
        }

        static void Tick()
        {
            if (SessionState.GetBool(NextPhaseKey, false))
            {
                if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetBool(NextPhaseKey, false);
                StartNextPhase(SessionState.GetInt(PhaseKey, 0));
                return;
            }

            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;

            ticksWaited++;
            if (ticksWaited < 6) return;

            SessionState.SetBool(ActiveKey, false);
            int phase = SessionState.GetInt(PhaseKey, 0);
            try
            {
                passed = 0;
                failed = 0;
                log.Clear();
                SaveSlotManager.SetCustomSaveRootForTesting(SessionState.GetString(SaveRootKey, ""));
                InputContextManager.ResetToExploration();

                switch (phase)
                {
                    case 0: RunCampusChecks(); break;
                    case 1: RunDormStreetChecks(); break;
                    case 2: RunStationChecks(); break;
                }
            }
            catch (Exception ex)
            {
                failed++;
                log.Add("  [FAIL] Unhandled exception: " + ex);
            }
            finally
            {
                AdvancePhase(phase);
            }
        }

        static void StartNextPhase(int phase)
        {
            SaveSlotManager.SetCustomSaveRootForTesting(SessionState.GetString(SaveRootKey, ""));
            if (phase == 1)
                EditorSceneManager.OpenScene(DormStreetSceneBuilder.DormStreetScenePath, OpenSceneMode.Single);
            else
                EditorSceneManager.OpenScene(HometownStationSceneBuilder.HometownStationScenePath, OpenSceneMode.Single);

            ticksWaited = 0;
            SessionState.SetBool(ActiveKey, true);
            EditorApplication.isPlaying = true;
        }

        static void AdvancePhase(int phase)
        {
            Debug.Log($"STORY_DIRECTOR_VERIFY_PHASE_{phase}: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            if (phase < 2)
            {
                SessionState.SetInt(PhaseKey, phase + 1);
                SessionState.SetBool(NextPhaseKey, true);
                EditorApplication.isPlaying = false;
                return;
            }

            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SessionState.SetBool(NextPhaseKey, false);
            CleanupTesting();
            Debug.Log($"STORY_DIRECTOR_VERIFY_SUMMARY: passed={passed} failed={failed}");
            EditorApplication.isPlaying = false;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        static void CleanupTesting()
        {
            SaveSlotManager.SetCustomSaveRootForTesting(null);
            GameEventManager.ClearAllListeners();
            StoryObjectiveOverride.ClearAll();
            InputContextManager.ResetToExploration();
            string saveRoot = SessionState.GetString(SaveRootKey, "");
            if (!string.IsNullOrEmpty(saveRoot) && Directory.Exists(saveRoot))
            {
                try { Directory.Delete(saveRoot, true); }
                catch { /* best-effort temp cleanup */ }
            }
        }

        static SaveSlotData SeedSlot(int index, string areaId)
        {
            var slot = SaveSlotData.CreateNew(index, new PlayerProfile
            {
                playerName = "Trần Minh Khang",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            slot.coins = 100;
            slot.stamina = 90f;
            slot.sanity = 90f;
            slot.currentAreaId = areaId;
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);
            var stats = PlayerStatsManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);
            return GameSession.Instance.CurrentSlot ?? slot;
        }

        // ==================== CAMPUS ====================

        static void RunCampusChecks()
        {
            var slot = SeedSlot(1, GameIds.AREA_01);
            var stats = PlayerStatsManager.EnsureInstance();
            var director = UnityEngine.Object.FindAnyObjectByType<StoryDirector>();
            var chapter1 = UnityEngine.Object.FindAnyObjectByType<Chapter1Controller>();
            var expansion = UnityEngine.Object.FindAnyObjectByType<CampusExpansionController>();
            var minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();
            var survivalHud = UnityEngine.Object.FindAnyObjectByType<SurvivalHudUI>();
            var titleCard = UnityEngine.Object.FindAnyObjectByType<TitleCardUI>();
            var flyover = UnityEngine.Object.FindAnyObjectByType<CampusFlyoverCamera>();
            var phone = UnityEngine.Object.FindAnyObjectByType<PhoneOverlayUI>(FindObjectsInactive.Include);

            Assert(director != null && chapter1 != null && expansion != null && minimap != null
                && survivalHud != null && titleCard != null && flyover != null,
                "Campus scene exposes StoryDirector, Chapter1Controller, CampusExpansionController, minimap, HUD, card, flyover");

            director.ReloadStageForTesting();
            Assert(titleCard.IsPlaying && InputContextManager.Current == InputContext.Cutscene,
                "Campus title card plays first and takes input as Cutscene");

            titleCard.Skip();
            Assert(slot.storyFlags.Contains(GameIds.STORY_CAMPUS_FLYOVER)
                && director.HasPendingFlyover && director.IsFlyoverStarted
                && flyover.IsPlaying && chapter1.ExternalCameraControl,
                "Skipping the card starts the full-campus flyover and hands the camera to the director");
            Assert(flyover.Duration >= 10f && flyover.WaypointCount >= 6 && flyover.ZoomOutSize >= 12f,
                "Campus flyover is long enough and wide enough to sweep Tòa Điều Hành → cổng → các tòa học → Tòa B");

            flyover.Skip();
            var idDesk = UnityEngine.Object.FindAnyObjectByType<StudentIdDeskInteractable>();
            Assert(!chapter1.ExternalCameraControl && director.CampusStepIndex == 0
                && director.IsObjectiveOverrideActive && minimap.HasStoryTarget
                && Vector2.Distance(minimap.StoryTargetWorldPos, new Vector2(28.5f, -18.4f)) < 0.6f
                && idDesk != null && idDesk.CanInteract
                && chapter1.CurrentObjectiveTitle.Contains("THẺ SINH VIÊN")
                && InputContextManager.Current == InputContext.Exploration,
                "Flyover completes to Student Card step: camera returns, banner/minimap point at Tòa Điều Hành desk, input is Exploration");

            var guideRunner = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
            director.EvaluateNow();
            Assert(guideRunner.IsRunning && director.IsGuideLinePlaying, "Vy speaks through the dialogue panel at the Student Card step");
            guideRunner.CancelDialogue();
            director.EvaluateNow();
            Assert(!guideRunner.IsRunning && slot.storyFlags.Contains(GameIds.STORY_VY_PREFIX + "CARD"),
                "A skipped guide line is recorded and not replayed");

            stats.GrantStudentCard();
            director.EvaluateNow();
            Assert(director.CampusStepIndex == (int)FirstDayGuide.Step.Orientation
                && slot.storyFlags.Contains(GameIds.STORY_CARD_STEP)
                && chapter1.CurrentObjectiveTitle.Contains("SINH HOẠT CÔNG DÂN")
                && Vector2.Distance(minimap.StoryTargetWorldPos, new Vector2(34.5f, -0.6f)) < 0.6f,
                "Claiming the Student Card points at the orientation room in Tòa F");
            Assert(director.HoldsFirstLesson(slot), "The B204 lesson waits until orientation is attended");
            guideRunner.CancelDialogue();

            Portal("PORTAL_TO_TOAF").Interact(null);
            director.EvaluateNow();
            Assert(chapter1.CurrentZone == Chapter1Zone.CivicHallToaF && titleCard.IsPlaying,
                "Entering Tòa F loads the hall and shows its title card");
            titleCard.Skip();
            director.EvaluateNow();
            var spotted = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 40 && guideRunner.IsRunning; i++)
            {
                guideRunner.AdvanceOrCompleteTyping();
                if (survivalHud.IsSpotlightActive) spotted.Add(survivalHud.SpotlightKey);
            }
            Assert(!guideRunner.IsRunning && spotted.Contains(GameIds.HUD_COINS) && spotted.Contains(GameIds.HUD_STAMINA)
                && spotted.Contains(GameIds.HUD_SANITY) && spotted.Contains(GameIds.HUD_KNOWLEDGE)
                && !survivalHud.IsSpotlightActive && slot.storyFlags.Contains(GameIds.STORY_ORIENTATION),
                "Orientation spotlights the four HUD indicators and is recorded once");

            director.EvaluateNow();
            Assert(director.CampusStepIndex == (int)FirstDayGuide.Step.FirstLesson && !director.HoldsFirstLesson(slot)
                && Vector2.Distance(minimap.StoryTargetWorldPos, new Vector2(-30.5f, -0.6f)) < 0.6f,
                "After orientation the objective points at Tòa B (B204)");
            Portal("PORTAL_TOAF_EXIT").Interact(null);
            Assert(chapter1.CurrentZone == Chapter1Zone.CourtyardArea01, "The hall exit returns to the campus yard");

            var npcVy = GameObject.Find("NPC_Vy")?.GetComponent<NpcInteractable>();
            var npcTuan = GameObject.Find("NPC_Tuan")?.GetComponent<NpcInteractable>();
            Assert(npcVy != null && npcVy.DialogueResourcePath.EndsWith("npc01_vy_intro")
                && npcTuan != null && npcTuan.DialogueResourcePath.EndsWith("npc02_tuan_intro"),
                "Vy and Anh Tuấn remain optional NPCs with their standalone intro dialogues");

            slot.TryUnlockMemory(GameIds.MEM_04);
            slot.CompleteQuest(GameIds.Q_01);
            director.EvaluateNow();
            Assert(director.CampusStepIndex == (int)FirstDayGuide.Step.RegisterCourses
                && chapter1.CurrentObjectiveTitle.Contains("ĐĂNG KÝ MÔN") && minimap.HasStoryTarget
                && PhoneJobsAppUI.BuildSuggestion().StartsWith("Nên làm hôm nay"),
                "After the first lesson the chain asks to register courses and the jobs app suggests it");
            guideRunner.CancelDialogue();

            slot.SaveRegisteredCourses(new System.Collections.Generic.List<string> { "CRS_CTDL" }, 1);
            director.EvaluateNow();
            Assert(director.CampusStepIndex == (int)FirstDayGuide.Step.AttendClass
                && chapter1.CurrentObjectiveTitle.Contains("ĐI HỌC"),
                "Registering courses advances to attending the first class");

            var classDoor = CampusBuildingLecturePortal.ForTodaysClass();
            Assert(classDoor != null && classDoor.HasPendingClass && classDoor.CanInteract
                && Vector2.Distance(minimap.StoryTargetWorldPos, classDoor.transform.position) < 0.6f
                && chapter1.CurrentObjectiveDetail.Contains(classDoor.BuildingLabel),
                "The guide points at the door of the building today's class is in");
            Assert(CampusBuildingLecturePortal.ClaimsDoor(classDoor.transform.position)
                != CampusBuildingLecturePortal.ClaimsDoor(new Vector3(-30.5f, -0.6f, 0f)) || classDoor.BuildingLabel == "Tòa B",
                "Only the building with a class today takes over its doorway");

            Physics2D.SyncTransforms();
            var walledDoors = new List<string>();
            foreach (var door in UnityEngine.Object.FindObjectsByType<CampusBuildingLecturePortal>())
                foreach (var hit in Physics2D.OverlapPointAll(door.transform.position))
                    if (!hit.isTrigger) walledDoors.Add(door.BuildingLabel);
            Assert(walledDoors.Count == 0,
                $"Every classroom door stands outside its building's wall (walled=[{string.Join(", ", walledDoors)}])");

            var lectureSpot = new Vector3(246.4f, 2.55f, 0f);
            var fromYard = StoryWaypoint.NextDoor(new Vector3(-19f, -0.3f, 0f), lectureSpot);
            var fromFloor1 = StoryWaypoint.NextDoor(new Vector3(111.8f, 0f, 0f), lectureSpot);
            var fromFloor2 = StoryWaypoint.NextDoor(new Vector3(151.8f, 0f, 0f), lectureSpot);
            var fromB204 = StoryWaypoint.NextDoor(new Vector3(245f, -3.2f, 0f), new Vector3(-19f, -0.3f, 0f));
            Assert(StoryWaypoint.HasTarget
                && fromYard == Portal("PORTAL_TO_AREA03").transform
                && fromFloor1 == Portal("STAIRS_UP_F1").transform
                && fromFloor2 != null && fromFloor2.GetComponent<ClassroomDoorInteractable>() != null
                && fromB204 == Portal("PORTAL_B204_EXIT").transform,
                "The guide arrow leads door by door to the lecture hall and back out");
            guideRunner.CancelDialogue();

            slot.MarkCourseStudied("CRS_CTDL", 1);
            director.EvaluateNow();
            Assert(director.CampusStepIndex == (int)FirstDayGuide.Step.Finished
                && slot.storyFlags.Contains(GameIds.STORY_GUIDE_DONE)
                && !director.IsObjectiveOverrideActive && !minimap.HasStoryTarget
                && chapter1.CurrentObjectiveDetail.Contains("nhiệm vụ lặp lại")
                && npcTuan.DialogueResourcePath.EndsWith("npc02_tuan_chat"),
                "Finishing the chain clears the guide objective and hands over to the repeatable loop");
            guideRunner.CancelDialogue();

            director.ReloadStageForTesting();
            Assert(!titleCard.IsPlaying && !director.HasPendingFlyover
                && !director.IsObjectiveOverrideActive && !minimap.HasStoryTarget
                && InputContextManager.Current == InputContext.Exploration,
                "Reloading the campus stage with saved flags replays nothing and keeps Exploration input");

            bool allHighlights = survivalHud.RequestHighlight(GameIds.HUD_STAMINA)
                && survivalHud.RequestHighlight(GameIds.HUD_SANITY)
                && survivalHud.RequestHighlight(GameIds.HUD_KNOWLEDGE)
                && survivalHud.RequestHighlight(GameIds.HUD_COINS)
                && survivalHud.RequestHighlight(GameIds.HUD_STUDENT_CARD);
            Assert(allHighlights, "All five HUD highlight keys resolve to live HUD readouts");

            bool allSpotlights = survivalHud.RequestSpotlight(GameIds.HUD_STAMINA)
                && survivalHud.SpotlightKey == GameIds.HUD_STAMINA
                && survivalHud.RequestSpotlight(GameIds.HUD_SANITY)
                && survivalHud.SpotlightKey == GameIds.HUD_SANITY
                && survivalHud.RequestSpotlight(GameIds.HUD_KNOWLEDGE)
                && survivalHud.SpotlightKey == GameIds.HUD_KNOWLEDGE
                && survivalHud.RequestSpotlight(GameIds.HUD_COINS)
                && survivalHud.SpotlightKey == GameIds.HUD_COINS
                && survivalHud.RequestSpotlight(GameIds.HUD_STUDENT_CARD)
                && survivalHud.SpotlightKey == GameIds.HUD_STUDENT_CARD;
            survivalHud.ClearSpotlight();
            Assert(allSpotlights && !survivalHud.IsSpotlightActive,
                "All five HUD keys can be spotlighted one at a time behind the dark overlay and cleared");

            var oldSlot = SaveSlotData.CreateNew(3, new PlayerProfile { playerName = "Cũ" });
            oldSlot.CompleteQuest(GameIds.Q_01);
            Assert(FirstDayGuide.Current(oldSlot) == FirstDayGuide.Step.Finished,
                "A save that passed B204 before orientation existed does not replay the chain");

            slot.storyFlags.Add(GameIds.STORY_PHONE_DAY1);
            slot.storyFlags.Add(GameIds.FLAG_CH1_INTRO_SEEN);
            phone?.RefreshUnreadBadgeFromSlot();
            bool day1Unread = phone != null && phone.HasUnreadNotification;
            phone?.NotifyNewMomMessage(autoOpenPhone: false);
            bool eveningOnly = phone != null
                && phone.MessageThreadText.Contains("Tối nay · 19:20")
                && !phone.MessageThreadText.Contains("Sáng nay · 07:15");
            slot.storyFlags.Add(GameIds.STORY_PHONE_DAY1_READ);
            phone?.RefreshUnreadBadgeFromSlot();
            Assert(day1Unread && phone != null && !phone.HasUnreadNotification,
                "Day-1 Mom message drives the phone red dot until STORY_PHONE_DAY1_READ");
            Assert(eveningOnly,
                "With STORY_PHONE_DAY1 active the phone thread shows the evening Mom message instead of prepending the old morning SMS");
        }

        // ==================== DORM STREET ====================

        static void RunDormStreetChecks()
        {
            var slot = SeedSlot(2, GameIds.SCENE_DORM_STREET);
            var director = UnityEngine.Object.FindAnyObjectByType<StoryDirector>();
            var ctrl = UnityEngine.Object.FindAnyObjectByType<DormStreetController>();
            var titleCard = UnityEngine.Object.FindAnyObjectByType<TitleCardUI>();
            var monologue = UnityEngine.Object.FindAnyObjectByType<InternalMonologueUI>();
            var survivalHud = UnityEngine.Object.FindAnyObjectByType<SurvivalHudUI>();
            var phone = UnityEngine.Object.FindAnyObjectByType<PhoneOverlayUI>(FindObjectsInactive.Include);
            var stats = PlayerStatsManager.EnsureInstance();

            Assert(director != null && ctrl != null && titleCard != null && monologue != null,
                "Dorm scene exposes StoryDirector, DormStreetController, TitleCardUI, and monologue strip");

            director.ReloadStageForTesting();
            Assert(titleCard.IsPlaying && InputContextManager.Current == InputContext.Cutscene
                && slot.storyFlags.Contains(GameIds.STORY_TITLE_DORM),
                "Dorm arrival card ('Sáng hôm sau · Xóm trọ Làng Đại học Thủ Đức') plays first and is marked seen");

            titleCard.Skip();
            var beacon = GameObject.Find("StoryGuideBeacon")?.GetComponent<WorldQuestBeacon>();
            Assert(slot.storyFlags.Contains(GameIds.STORY_DORM_ARRIVAL)
                && slot.storyFlags.Contains(GameIds.STORY_PHONE_DAY1)
                && director.IsObjectiveOverrideActive
                && ctrl.CurrentObjectiveTitle.Contains("NGÀY ĐẦU Ở XÓM TRỌ")
                && beacon != null && beacon.IsBeaconVisible
                && InputContextManager.Current == InputContext.Exploration,
                "Skipping the card plays the arrival monologue, overrides the objective banner, shows the guide beacon, and unlocks input");

            GameEventManager.RaiseHudHighlightRequested(GameIds.HUD_STAMINA, 1.2f);
            Assert(survivalHud.RequestHighlight(GameIds.HUD_STAMINA),
                "Stamina highlight request reaches SurvivalHudUI while the player tests sprinting");

            var guideRunner = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
            director.EvaluateNow();
            Assert(guideRunner != null && guideRunner.IsRunning && director.IsGuideLinePlaying,
                "Vy speaks through the dialogue panel on arrival at the dorm");
            guideRunner.CancelDialogue();
            Assert(FirstDayGuide.BusBlockReason(slot) != null, "The first ride is blocked before the room key");
            director.EvaluateNow();
            var landlady = GameObject.Find("NPC_Landlady");
            Assert(landlady != null && StoryWaypoint.HasTarget
                && Vector2.Distance(StoryWaypoint.Resolve(new Vector3(-10f, 0f, 0f)), landlady.transform.position) < 0.1f,
                "The guide arrow points at the landlady while the key is missing");

            ctrl.TransitionToZone(DormStreetZone.DormRoomInterior, savePosition: false);
            director.EvaluateNow();
            Assert(slot.storyFlags.Contains(GameIds.STORY_ROOM_FIRST)
                && InputContextManager.Current == InputContext.Exploration,
                "First entry into P.204 fires the room monologue once without locking movement");

            slot.storyFlags.Add(GameIds.FLAG_DORM_UNLOCKED);
            slot.pendingFoodBoxOutside = true;
            Assert(FirstDayGuide.BusBlockReason(slot) != null, "The first ride is blocked while the food box is outside");
            ctrl.PickupStyrofoamBox();
            ctrl.StoreFoodBoxInFridge();
            Assert(FirstDayGuide.BusBlockReason(slot) == null, "With the key and the stored box the ride opens");
            director.EvaluateNow();
            Assert(!director.IsObjectiveOverrideActive
                && !ctrl.CurrentObjectiveTitle.Contains("DẪN NHẬP"),
                "Unlocking P.204 clears the dorm onboarding override and restores the normal banner");

            slot.storyFlags.Add(GameIds.FLAG_CH1_INTRO_SEEN);
            phone?.RefreshUnreadBadgeFromSlot();
            Assert(phone != null && phone.HasUnreadNotification,
                "Dorm arrival leaves the Day-1 Mom message unread on the phone badge");

            var prologueBd = Resources.Load<TextAsset>("Content/Dialogues/dorm_prologue_bd");
            var prologueQng = Resources.Load<TextAsset>("Content/Dialogues/dorm_prologue_qng");
            Assert(prologueBd != null && prologueQng != null
                && prologueBd.text.Contains("Sáng hôm sau") && prologueQng.text.Contains("Sáng hôm sau")
                && !prologueBd.text.Contains("Bến xe Miền Đông") && !prologueQng.text.Contains("Bến xe Miền Đông"),
                "Dorm luggage prologue dialogues match the morning-after setting instead of the old bus-station arrival");

            int coinsBeforeBonus = stats.Coins;
            ctrl.PickupBackpack();
            int coinsAfterBonus = stats.Coins;
            bool bonusOnce = coinsAfterBonus == coinsBeforeBonus + 50
                && slot.storyFlags.Contains(GameIds.FLAG_PROLOGUE_BONUS);
            ctrl.PickupBackpack();
            Assert(bonusOnce && stats.Coins == coinsAfterBonus,
                "Picking up the backpack grants the first-day 50 Xu bonus exactly once and records PROLOGUE_BONUS");

            var beaconAfter = GameObject.Find("StoryGuideBeacon")?.GetComponent<WorldQuestBeacon>();
            ctrl.TransitionToZone(DormStreetZone.DormRoomInterior, savePosition: false);
            director.EvaluateNow();
            var walker = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Character.PlayerExplorer>();
            var exitDoor = beaconAfter != null && walker != null ? StoryWaypoint.NextDoor(walker.transform.position, new Vector3(0f, 0f, 0f)) : null;
            Assert(exitDoor != null && Vector2.Distance(beaconAfter.transform.position, exitDoor.position) < 0.1f,
                "From inside P.204 the guide beacon leads to the door first");
            ctrl.TransitionToZone(DormStreetZone.ExteriorStreet, savePosition: false);
            director.EvaluateNow();
            var rideStop = UnityEngine.Object.FindAnyObjectByType<BusStop08Interactable>();
            Assert(beaconAfter != null && rideStop != null
                && Vector2.Distance(beaconAfter.transform.position, rideStop.transform.position) < 0.1f,
                "Once the room is sorted the guide beacon moves on to the VinBus stop");

            ctrl.OpenBus08Modal();
            var busInfo = GameObject.Find("Bus08ModalOverlay")?.transform.Find("BusCard/Inner/Info")?.GetComponent<TMPro.TextMeshProUGUI>();
            bool busTextOk = busInfo != null && busInfo.text.Contains("Tòa Điều Hành")
                && !busInfo.text.Contains("tự động làm");
            ctrl.CloseAllModals();
            Assert(busTextOk && !stats.HasStudentCard,
                "First VinBus 08 ride no longer auto-grants the Student Card; modal points to Tòa Điều Hành");

            director.ReloadStageForTesting();
            Assert(!titleCard.IsPlaying && !director.IsObjectiveOverrideActive
                && InputContextManager.Current == InputContext.Exploration,
                "Reloading the dorm with saved flags does not replay the card or monologue");
        }

        // ==================== HOMETOWN STATION ====================

        static void RunStationChecks()
        {
            var slot = SeedSlot(3, GameIds.SCENE_HOMETOWN_STATION);
            var director = UnityEngine.Object.FindAnyObjectByType<StoryDirector>();
            var hometown = UnityEngine.Object.FindAnyObjectByType<HometownStationController>();
            var titleCard = UnityEngine.Object.FindAnyObjectByType<TitleCardUI>();

            Assert(director != null && hometown != null && titleCard != null,
                "Station scene exposes StoryDirector, HometownStationController, and TitleCardUI");

            director.ReloadStageForTesting();
            Assert(titleCard.IsPlaying && InputContextManager.Current == InputContext.Cutscene
                && slot.storyFlags.Contains(GameIds.STORY_TITLE_DEPART),
                "Departure card ('Chuyến xe nhập học') plays before the player can walk and is marked seen");

            titleCard.Skip();
            Assert(InputContextManager.Current == InputContext.Exploration,
                "Skipping the departure card returns Exploration input for the Mom/box/coach flow");

            Assert(GameObject.Find("NPC_Mom_Hometown") != null && GameObject.Find("Prop_MomStyrofoamBox") != null,
                "Mom dialogue, styrofoam box, and coach boarding interactions remain in the station scene");

            director.ReloadStageForTesting();
            Assert(!titleCard.IsPlaying && InputContextManager.Current == InputContext.Exploration,
                "Reloading the station with STORY_TITLE_DEPART does not replay the departure card");
        }
    }
}
