using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Fast headless Play Mode verifier for unified Full Đông Hòa Campus + 3-floor Tòa B + B204 Classroom
    /// + Student Smartphone (Mom messages & Schedule) + Corner Minimap (zero screenshot overhead).
    /// </summary>
    [InitializeOnLoad]
    public static class Chapter1FirstDayVerifier
    {
        const string ActiveKey = "Ch1Verify_Active";
        const string SaveRootKey = "Ch1Verify_SaveRoot";
        const string BatchKey = "Ch1Verify_Batch";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int stage;
        static int waitFrames;

        static PlayerExplorer player;
        static Chapter1Controller ch1;
        static RoomSearchMinigame mg03;
        static MinigameHintController hintCtrl;
        static PhoneOverlayUI phoneUi;
        static CampusMinimapHud minimap;
        static PauseAndMapOverlayUI pauseMap;
        static DialogueRunner dialogue;

        static Chapter1FirstDayVerifier()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("Học Kỳ Đầu Tiên/06 - Verify Chapter 1 First Day (Play Mode)")]
        public static void Run()
        {
            string tempSaveRoot = Path.Combine(Path.GetTempPath(), "hkdt-ch1-verify-saves");
            if (Directory.Exists(tempSaveRoot)) Directory.Delete(tempSaveRoot, true);
            Directory.CreateDirectory(tempSaveRoot);

            if (!File.Exists(Chapter1SceneBuilder.Chapter1ScenePath))
                Chapter1SceneBuilder.BuildChapter1Scene();

            EditorSceneManager.OpenScene(Chapter1SceneBuilder.Chapter1ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(SaveRootKey, tempSaveRoot);
            SessionState.SetBool(BatchKey, Application.isBatchMode);

            passed = 0;
            failed = 0;
            log.Clear();
            stage = 0;
            waitFrames = 5;
            EditorApplication.isPlaying = true;
        }

        static void Assert(bool cond, string label)
        {
            if (cond) { passed++; log.Add($"  [PASS] {label}"); }
            else { failed++; log.Add($"  [FAIL] {label}"); }
        }

        static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;
            if (waitFrames > 0) { waitFrames--; return; }

            try
            {
                switch (stage)
                {
                    case 0:
                        SetupAndVerifyPhoneAndMinimap();
                        stage = 1;
                        waitFrames = 2;
                        break;

                    case 1:
                        VerifyPhoneTabsAndOrderA_VyFirst();
                        stage = 2;
                        waitFrames = 1;
                        break;

                    case 2:
                        VerifyThreeFloorBuildingMg03AndB204();
                        stage = 3;
                        waitFrames = 1;
                        break;

                    case 3:
                        VerifyReloadPersistenceAndOrderB();
                        Finish();
                        break;
                }
            }
            catch (Exception ex)
            {
                failed++;
                log.Add($"  [EXCEPTION stage={stage}] {ex}");
                Finish();
            }
        }

        static void SetupAndVerifyPhoneAndMinimap()
        {
            SaveSlotManager.SetCustomSaveRootForTesting(SessionState.GetString(SaveRootKey, ""));
            var slot1 = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Nguyễn Minh Khôi",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            GameSession.Instance.LoadSlot(slot1);
            SaveSlotManager.SaveSlot(slot1);

            player = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            ch1 = UnityEngine.Object.FindAnyObjectByType<Chapter1Controller>();
            if (player != null) player.RefreshVisual();
            var hud = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.UI.CharacterPlaygroundHud>();
            if (hud != null) hud.RefreshLabels();

            mg03 = UnityEngine.Object.FindAnyObjectByType<RoomSearchMinigame>();
            hintCtrl = UnityEngine.Object.FindAnyObjectByType<MinigameHintController>();
            phoneUi = UnityEngine.Object.FindAnyObjectByType<PhoneOverlayUI>();
            minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();
            pauseMap = UnityEngine.Object.FindAnyObjectByType<PauseAndMapOverlayUI>();
            dialogue = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();

            Assert(player != null && ch1 != null && mg03 != null && hintCtrl != null && phoneUi != null && minimap != null && pauseMap != null,
                "All Chapter 1 controllers (Phone, Minimap, 3-floor MG-03, Pause) present");

            Assert(GameObject.Find("Toa B") != null && GameObject.Find("Can tin") != null
                && GameObject.Find("Ho trung tam") != null && GameObject.Find("Cong truong") != null,
                "Full Đông Hòa campus landmarks present");

            Assert(GameObject.Find("ScheduleBoard") == null && GameObject.Find("CorridorPillar_1") == null,
                "Fake stone schedule boards and useless corridor pillars removed");

            Assert(minimap.IsVisible, "Live Corner Minimap is visible on HUD");
            phoneUi.RefreshUnreadBadgeFromSlot();
            Assert(phoneUi.HasUnreadNotification && !phoneUi.IsOpen && InputContextManager.CanMove,
                "Phone icon shows red unread dot on start without blocking player movement");
        }

        static void VerifyPhoneTabsAndOrderA_VyFirst()
        {
            // Open Phone Tab 0 (Mom message) -> clears red dot & sets CH1_INTRO_SEEN
            phoneUi.Open(0);
            Assert(phoneUi.IsOpen && !phoneUi.HasUnreadNotification
                && GameSession.Instance.CurrentSlot.storyFlags.Contains(GameIds.FLAG_CH1_INTRO_SEEN),
                "Opening Phone Messages clears red dot and records CH1_INTRO_SEEN");

            // Switch to Tab 1 (Schedule KHTN) -> records KNOWS_ROOM_B204
            phoneUi.SwitchTab(1);
            Assert(ch1.KnowsRoomB204(), "Viewing Phone Schedule tab records KNOWS_ROOM_B204");
            phoneUi.Close();
            Assert(!phoneUi.IsOpen && InputContextManager.CanMove, "Closing Phone returns to Exploration");

            // Complete Q-02 with Vy
            var vy = FindNpcById(GameIds.NPC_01);
            var tuan = FindNpcById(GameIds.NPC_02);
            Assert(vy != null && tuan != null, "Both NPC-01 Vy and NPC-02 Tuan present on campus");
            vy.Interact(player);
            AdvanceUntilChoices();
            dialogue.SelectChoice(0);
            AdvanceDialogueToEnd();

            var slot = GameSession.Instance.CurrentSlot;
            Assert(slot.completedQuests.Contains(GameIds.Q_02) && slot.unlockedMemories.Contains(GameIds.MEM_02)
                && slot.GetRelationshipLevel(GameIds.NPC_01) == 1,
                "Completing Q-02 unlocks MEM-02 and raises Vy relationship to 1");

            // Pause & Static Campus Map check
            pauseMap.OpenPause();
            pauseMap.OpenMapFromPause();
            var minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();
            Assert(minimap != null && minimap.IsFullMapOpen && !pauseMap.IsMapOpen && !pauseMap.IsPauseOpen,
                "Pause menu 'Bản đồ trường' opens the same interactive map as the minimap");
            minimap.CloseFullMap();
            Assert(!minimap.IsFullMapOpen && InputContextManager.Current == InputContext.Exploration,
                "Closing the campus map returns to exploration");
            pauseMap.CloseAll();
        }

        static void VerifyThreeFloorBuildingMg03AndB204()
        {
            // Enter Tòa B -> Floor 1 (B101..B104)
            FindInteractableById("PORTAL_TO_AREA03").Interact(player);
            Assert(ch1.CurrentZone == Chapter1Zone.CorridorFloor1 && mg03.CurrentFloor == 1 && hintCtrl.IsHintVisibleOnHud,
                "Entering Tòa B starts at Floor 1 (B101-104) with fixed Hint button visible");

            // Immediate Hint test preserving player position
            Vector3 posBefore = player.transform.position;
            hintCtrl.OpenHint();
            Assert(hintCtrl.IsHintOpen, "MG-03 Hint opens immediately on Floor 1");
            hintCtrl.CloseHint();
            Assert(!hintCtrl.IsHintOpen && Vector3.Distance(player.transform.position, posBefore) < 0.001f,
                "Closing Hint preserves player position");

            // Try wrong room B102 on Floor 1 -> feedback mentions Tầng 2
            FindDoor("B102").Interact(player);
            Assert(mg03.IsFeedbackVisible && mg03.LastFeedbackText.Contains("B102"),
                "Trying B102 on Floor 1 gives clear floor guidance feedback");

            // Go Stairs Up to Floor 2 -> Stairs Up to Floor 3 -> try B302 -> Stairs Down back to Floor 2
            FindInteractableById("STAIRS_UP_F1").Interact(player);
            Assert(ch1.CurrentZone == Chapter1Zone.CorridorFloor2 && mg03.CurrentFloor == 2,
                "Stairs Up from Floor 1 reaches Floor 2 (B201-204)");

            FindInteractableById("STAIRS_UP_F2").Interact(player);
            Assert(ch1.CurrentZone == Chapter1Zone.CorridorFloor3 && mg03.CurrentFloor == 3,
                "Stairs Up from Floor 2 reaches Floor 3 (B301-304)");
            FindDoor("B302").Interact(player);
            Assert(mg03.LastFeedbackText.Contains("B302"), "Trying B302 on Floor 3 shows wrong-floor guidance");

            FindInteractableById("STAIRS_DOWN_F3").Interact(player);
            Assert(ch1.CurrentZone == Chapter1Zone.CorridorFloor2, "Stairs Down from Floor 3 returns to Floor 2");

            // Enter B204 -> Lecturer + Vy seated + 12 desks + chalk trace
            FindDoor("B204").Interact(player);
            Assert(ch1.CurrentZone == Chapter1Zone.ClassroomB204Area03 && dialogue.IsRunning,
                "Entering B204 loads upgraded classroom and starts Lecturer + Vy welcome dialogue");

            Assert(GameObject.Find("NPC_Lecturer") != null && GameObject.Find("NPC_Vy_InClass") != null
                && GameObject.Find("Desk_R3_C4") != null,
                "Classroom B204 contains Lecturer on podium, Vy seated, and 4x3 (12) student desks");

            var spotted = new HashSet<string>();
            AdvanceDialogueToEnd(spotted);
            Assert(!spotted.Contains(GameIds.HUD_COINS) && !spotted.Contains(GameIds.HUD_KNOWLEDGE),
                "First lesson at B204 no longer repeats the HUD tutorial (moved to orientation)");

            var slot = GameSession.Instance.CurrentSlot;
            Assert(slot.wonMinigames.Contains(GameIds.MG_03) && slot.completedQuests.Contains(GameIds.Q_01)
                && slot.unlockedMemories.Contains(GameIds.MEM_01) && slot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON)
                && ch1.IsChalkTraceVisible,
                "Completing B204 records MG-03, Q-01, MEM-01, STORY_FIRST_LESSON and displays \"Chào lớp mới!\" chalk trace");
            Assert(!ch1.CurrentObjectiveDetail.Contains("Chương 2") && ch1.CurrentObjectiveDetail.Contains("nhiệm vụ lặp lại"),
                "Campus objective banner hands the player to the repeatable quest loop without any legacy Chapter 2 reminder");
        }

        static void VerifyReloadPersistenceAndOrderB()
        {
            var reloaded = SaveSlotManager.InspectSlot(1);
            Assert(reloaded.status == SaveSlotStatus.Valid && reloaded.data.unlockedMemories.Count == 2
                && reloaded.data.completedQuests.Contains(GameIds.Q_01) && reloaded.data.completedQuests.Contains(GameIds.Q_02)
                && reloaded.data.storyFlags.Contains(GameIds.STORY_FIRST_LESSON),
                "Reloaded Slot 1 preserves Q-01, Q-02, STORY_FIRST_LESSON, MEM-01 & MEM-02 without duplicates");

            // Order B on Slot 2 (B204 first -> Q-01 done -> optional Q-02 -> stays on campus loop, no Chapter 2 advance)
            var slot2 = SaveSlotData.CreateNew(2, new PlayerProfile
            {
                playerName = "Trần Ngọc Thảo",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_LONG,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_FIT_CNTT,
                hometown = HometownId.QuangNgai
            });
            slot2.storyFlags.Add(GameIds.FLAG_CH1_INTRO_SEEN);
            GameSession.Instance.LoadSlot(slot2);
            SaveSlotManager.SaveSlot(slot2);

            FindInteractableById("PORTAL_TO_AREA03").Interact(player);
            FindInteractableById("STAIRS_UP_F1").Interact(player);
            FindDoor("B204").Interact(player);
            AdvanceDialogueToEnd();
            Assert(GameSession.Instance.CurrentSlot.completedQuests.Contains(GameIds.Q_01)
                && GameSession.Instance.CurrentSlot.storyFlags.Contains(GameIds.STORY_FIRST_LESSON),
                "Order B: entering B204 first completes the first lesson without needing Q-02");

            FindInteractableById("PORTAL_B204_EXIT").Interact(player);
            FindInteractableById("STAIRS_DOWN_F2").Interact(player);
            FindInteractableById("PORTAL_TO_AREA01").Interact(player);

            var vy = FindNpcById(GameIds.NPC_01);
            ch1.RefreshVyDialogueState();
            vy.Interact(player);
            AdvanceUntilChoices();
            dialogue.SelectChoice(2);
            AdvanceDialogueToEnd();

            var slotNow = GameSession.Instance.CurrentSlot;
            Assert(slotNow.currentChapter == 1 && !phoneUi.IsOpen && !string.IsNullOrEmpty(ch1.CurrentObjectiveDetail)
                && slotNow.completedQuests.Contains(GameIds.Q_02) && slotNow.unlockedMemories.Contains(GameIds.MEM_02),
                "Order B: optional Q-02 after B204 stays on campus, keeps phone closed, and shows the repeatable loop objective");

            var diskSlot2 = SaveSlotManager.InspectSlot(2);
            Assert(diskSlot2.status == SaveSlotStatus.Valid && diskSlot2.data.currentChapter == 1
                && diskSlot2.data.unlockedMemories.Count == 2
                && diskSlot2.data.storyFlags.Contains(GameIds.STORY_FIRST_LESSON),
                "Slot 2 persists onboarding state cleanly on disk without entering any legacy Chapter 2");
        }

        static void AdvanceDialogueToEnd(HashSet<string> spotlights = null)
        {
            void OnSpotlight(string key, float seconds)
            {
                if (!string.IsNullOrEmpty(key)) spotlights?.Add(key);
            }
            if (spotlights != null) GameEventManager.OnHudSpotlightChanged += OnSpotlight;
            try
            {
                for (int i = 0; i < 80 && dialogue != null && dialogue.IsRunning; i++)
                {
                    var node = dialogue.CurrentNode;
                    if (!dialogue.IsTyping && node != null && node.choices != null && node.choices.Count > 0)
                        return;
                    dialogue.AdvanceOrCompleteTyping();
                }
            }
            finally
            {
                if (spotlights != null) GameEventManager.OnHudSpotlightChanged -= OnSpotlight;
            }
        }

        static void AdvanceUntilChoices()
        {
            for (int i = 0; i < 40 && dialogue != null && dialogue.IsRunning; i++)
            {
                var node = dialogue.CurrentNode;
                if (!dialogue.IsTyping && node != null && node.choices != null && node.choices.Count > 0)
                    return;
                dialogue.AdvanceOrCompleteTyping();
            }
        }

        static ClassroomDoorInteractable FindDoor(string code)
        {
            foreach (var d in UnityEngine.Object.FindObjectsByType<ClassroomDoorInteractable>())
                if (d.RoomCode == code) return d;
            return null;
        }

        static NpcInteractable FindNpcById(string npcId)
        {
            foreach (var n in UnityEngine.Object.FindObjectsByType<NpcInteractable>())
                if (n.InteractableId == npcId) return n;
            return null;
        }

        static IInteractable FindInteractableById(string id)
        {
            foreach (var mb in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
                if (mb is IInteractable it && it.InteractableId == id) return it;
            return null;
        }

        static void Finish()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SessionState.SetBool(ActiveKey, false);
            SaveSlotManager.SetCustomSaveRootForTesting(null);
            InputContextManager.ResetToExploration();

            Debug.Log($"CH1_VERIFY_SUMMARY: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
            {
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
            }
        }
    }
}
