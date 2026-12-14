using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Chapter2;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// End-to-end automated Play Mode verifier for Step 5 (Chapter 2: Hòa nhập — AREA-06, Q-06, MG-04, MEM-03, DIA-01).
    /// Covers:
    /// 1. Campus -> AREA-06 portal, accepting Q-06 from Vy.
    /// 2. MG-04 Hint immediately at step 0 and mid-turn at step 1 (closing Hint preserves step 1 & MinigameUI).
    /// 3. MG-04 wrong ingredient clears current order with clear feedback & zero penalty; leaving early resets to step 0.
    /// 4. Winning MG-04 sets MG-04_DONE + carryingItem = Drink + HUD badge, WITHOUT completing Q-06 / MEM-03 / relationship!
    /// 5. Reload persistence while carrying Drink: preserves carryingItem = Drink, does not force re-brew, not auto-delivered.
    /// 6. Delivering Drink to Vy clears carryingItem, completes Q-06, unlocks MEM-03 once, +1 NPC-01 once, shows environmental trace.
    /// 7. Reload idempotency + DIA-01 reminiscence (sets FLAG_DIA01_DONE, adds NO extra memory or relationship).
    /// 8. Chapter 2 -> 3 Gate blocks before Q-06_DONE (Slot 2) and advances cleanly to Chapter 3 after Q-06_DONE.
    /// </summary>
    [InitializeOnLoad]
    public static class Chapter2IntegrationVerifier
    {
        const string ActiveKey = "HKDT_Ch2Verify_Active";
        const string BatchKey = "HKDT_Ch2Verify_Batch";
        const string SaveRootKey = "HKDT_Ch2Verify_SaveRoot";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static Chapter2IntegrationVerifier()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("Học Kỳ Đầu Tiên/Verify Chapter 2 Integration (Play Mode)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run() => StartVerify(true);

        static void StartVerify(bool exitBatch)
        {
            string tempSave = Path.Combine(Path.GetTempPath(), "HKDT_Ch2Verify_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetString(SaveRootKey, tempSave);

            EditorSceneManager.OpenScene(Chapter2SceneBuilder.Chapter2ScenePath, OpenSceneMode.Single);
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

            try
            {
                RunAllChecks();
            }
            catch (Exception ex)
            {
                failed++;
                log.Add("  [FAIL] Unhandled exception: " + ex);
            }
            finally
            {
                Finish();
            }
        }

        static void RunAllChecks()
        {
            passed = 0;
            failed = 0;
            log.Clear();

            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SaveSlotManager.SetCustomSaveRootForTesting(saveRoot);

            var ch2 = UnityEngine.Object.FindAnyObjectByType<Chapter2Controller>();
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            var dialogue = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
            var mg04 = UnityEngine.Object.FindAnyObjectByType<DrinkMixMinigameUI>();
            var hintCtrl = UnityEngine.Object.FindAnyObjectByType<MinigameHintController>();
            var phoneUi = UnityEngine.Object.FindAnyObjectByType<PhoneOverlayUI>();
            var minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();

            Assert(ch2 != null && player != null && dialogue != null && mg04 != null && hintCtrl != null,
                "All Chapter 2 core systems present (Chapter2Controller, Player, Dialogue, MG-04, Hint)");
            Assert(phoneUi != null && minimap != null,
                "Smartphone HUD and live Corner Minimap present in Chapter 2");

            // Prepare clean Slot 1 entering Chapter 2 (with Ch.1 completed)
            var slot1 = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Nguyễn Minh Khôi",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            slot1.currentChapter = 2;
            slot1.currentAreaId = GameIds.AREA_02;
            slot1.CompleteQuest(GameIds.Q_01);
            slot1.CompleteQuest(GameIds.Q_02);
            slot1.TryUnlockMemory(GameIds.MEM_01);
            slot1.TryUnlockMemory(GameIds.MEM_02);
            slot1.TryApplyRelationshipEvent(GameIds.REL_NPC01_Q02, GameIds.NPC_01, 1);
            GameSession.Instance.LoadSlot(slot1);
            SaveSlotManager.SaveSlot(slot1);
            ch2.RefreshAllState();

            // 1. Enter AREA-06 from Đông Hòa Campus
            var toArea06 = FindInteractableById("PORTAL_TO_AREA06");
            Assert(toArea06 != null, "Portal to AREA-06 exists on campus");
            toArea06.Interact(player);
            Assert(ch2.CurrentZone == Chapter2Zone.ClubCafeArea06 && !ch2.IsDrinkTraceVisible,
                "Entering AREA-06 loads Club Cafe interior with environmental trace initially hidden");

            // 2. Trying counter before accepting Q-06 prompts to talk to Vy
            var counter = FindInteractableById("COUNTER_AREA06");
            Assert(counter != null, "Drink Counter interactable present in AREA-06");
            counter.Interact(player);
            Assert(!mg04.IsOpen && ch2.LastTransientStatus.Contains("Vy"),
                "Counter before accepting Q-06 gently directs player to talk to Vy first");

            // 3. Talk to Vy -> accept Q-06
            var vy = FindNpcById(GameIds.NPC_01);
            Assert(vy != null, "NPC-01 Vy present at AREA-06 club table");
            vy.Interact(player);
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            Assert(InputContextManager.Current == InputContext.Exploration && GameSession.Instance.CurrentSlot.activeQuests.Contains(GameIds.Q_06),
                "Accepting Vy's request activates Q-06");

            // 4. Open MG-04 at counter -> test Hint at step 0, Hint mid-turn at step 1, wrong ingredient, leave early
            counter.Interact(player);
            Assert(mg04.IsOpen && InputContextManager.Current == InputContext.MinigameUI && hintCtrl.IsHintVisibleOnHud,
                "MG-04 opens cleanly, locks movement (MinigameUI), and shows fixed Hint button");

            hintCtrl.OpenHint();
            Assert(hintCtrl.IsHintOpen, "MG-04 Hint opens immediately at step 0");
            hintCtrl.CloseHint();
            Assert(!hintCtrl.IsHintOpen && mg04.IsOpen && InputContextManager.Current == InputContext.MinigameUI,
                "Closing Hint at step 0 returns cleanly to MG-04 (MinigameUI)");

            // Select Step 1 (PeachTea) -> cup changes -> open & close Hint mid-turn -> step 1 preserved!
            var emptySprite = mg04.CurrentCupSprite;
            Assert(mg04.SelectIngredient(DrinkIngredientId.PeachTea) && mg04.CurrentStep == 1 && mg04.CurrentCupSprite != emptySprite,
                "Selecting Step 1 (Trà đào) advances to step 1 and updates cup visual");

            hintCtrl.OpenHint();
            hintCtrl.CloseHint();
            Assert(mg04.IsOpen && mg04.CurrentStep == 1 && InputContextManager.Current == InputContext.MinigameUI,
                "Opening & closing Hint mid-turn preserves Step 1 without resetting MG-04");

            // Select wrong ingredient (FreshMilk) at step 2 -> resets current order with clear text feedback, zero penalty
            bool wrongRes = mg04.SelectIngredient(DrinkIngredientId.FreshMilk);
            Assert(!wrongRes && mg04.CurrentStep == 0 && mg04.LastFeedbackText.Contains("Bước 2"),
                "Wrong ingredient clears current order with clear Vietnamese step feedback and zero penalty");

            // Leave MG-04 after Step 1 -> re-open starts fresh at Step 0
            mg04.SelectIngredient(DrinkIngredientId.PeachTea);
            mg04.CloseAndReset();
            Assert(!mg04.IsOpen && InputContextManager.Current == InputContext.Exploration,
                "Leaving MG-04 returns to Exploration");
            counter.Interact(player);
            Assert(mg04.IsOpen && mg04.CurrentStep == 0 && mg04.CurrentOrderIndex == 0,
                "Re-entering MG-04 after leaving mid-turn resets cleanly to Step 0");

            // 5. Win MG-04: Drink 1 (PeachTea -> PeachSlices -> IceCubes -> MintLeaf -> Stir x3) + Drink 2 (PeachTea -> FreshMilk -> IceCubes -> Stir x3)
            mg04.SelectIngredient(DrinkIngredientId.PeachTea);
            mg04.SelectIngredient(DrinkIngredientId.PeachSlices);
            mg04.SelectIngredient(DrinkIngredientId.IceCubes);
            mg04.SelectIngredient(DrinkIngredientId.MintLeaf);
            mg04.PerformStir(); mg04.PerformStir(); mg04.PerformStir();
            mg04.SelectIngredient(DrinkIngredientId.PeachTea);
            mg04.SelectIngredient(DrinkIngredientId.FreshMilk);
            mg04.SelectIngredient(DrinkIngredientId.IceCubes);
            mg04.PerformStir(); mg04.PerformStir(); mg04.PerformStir();
            var afterBrew = GameSession.Instance.CurrentSlot;
            Assert(!mg04.IsOpen
                && afterBrew.wonMinigames.Contains(GameIds.MG_04)
                && afterBrew.carryingItem == CarryingItemId.Drink
                && ch2.IsCarryingBadgeVisible,
                "Winning MG-04 records MG-04, sets carryingItem=Drink, and shows Carrying Drink HUD badge");
            Assert(!afterBrew.completedQuests.Contains(GameIds.Q_06)
                && !afterBrew.unlockedMemories.Contains(GameIds.MEM_03)
                && afterBrew.GetRelationshipLevel(GameIds.NPC_01) == 1,
                "STRICT SEPARATION: Winning MG-04 does NOT complete Q-06, unlock MEM-03, or increment NPC-01 relationship");

            // 6. Reload persistence while carrying Drink
            var reloadedCarry = SaveSlotManager.InspectSlot(1);
            Assert(reloadedCarry.status == SaveSlotStatus.Valid
                && reloadedCarry.data.carryingItem == CarryingItemId.Drink
                && !reloadedCarry.data.completedQuests.Contains(GameIds.Q_06)
                && !reloadedCarry.data.unlockedMemories.Contains(GameIds.MEM_03),
                "Reloading slot while carrying Drink preserves carryingItem=Drink without auto-delivering");
            GameSession.Instance.LoadSlot(reloadedCarry.data);
            ch2.RestoreSavedSpawnZone();
            counter.Interact(player);
            Assert(!mg04.IsOpen && ch2.IsCarryingBadgeVisible,
                "Reloaded player carrying Drink is NOT forced to re-brew at counter");

            // 7. Deliver Drink to Vy -> completes Q-06, clears carryingItem, unlocks MEM-03, +1 NPC-01, reveals trace
            vy.Interact(player);
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            var afterDeliver = GameSession.Instance.CurrentSlot;
            Assert(afterDeliver.carryingItem == CarryingItemId.None
                && !ch2.IsCarryingBadgeVisible
                && afterDeliver.completedQuests.Contains(GameIds.Q_06)
                && afterDeliver.unlockedMemories.Contains(GameIds.MEM_03)
                && afterDeliver.GetRelationshipLevel(GameIds.NPC_01) == 2
                && ch2.IsDrinkTraceVisible,
                "Delivering Drink to Vy clears carryingItem, completes Q-06, unlocks MEM-03, raises Vy relationship to 2, and reveals club flyer+drink trace");

            // 8. Reload idempotency + DIA-01 side dialogue
            var reloadedDone = SaveSlotManager.InspectSlot(1);
            GameSession.Instance.LoadSlot(reloadedDone.data);
            ch2.RestoreSavedSpawnZone();
            int memCountBeforeDia01 = GameSession.Instance.CurrentSlot.unlockedMemories.Count;
            int relBeforeDia01 = GameSession.Instance.CurrentSlot.GetRelationshipLevel(GameIds.NPC_01);
            Assert(ch2.IsDrinkTraceVisible && relBeforeDia01 == 2,
                "Reloaded post-Q-06 slot preserves environmental trace and relationship level without duplication");

            vy.Interact(player);
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            var afterDia01 = GameSession.Instance.CurrentSlot;
            Assert(afterDia01.storyFlags.Contains(GameIds.FLAG_DIA01_DONE)
                && afterDia01.unlockedMemories.Count == memCountBeforeDia01
                && afterDia01.GetRelationshipLevel(GameIds.NPC_01) == relBeforeDia01,
                "DIA-01 reminiscence completes cleanly with zero extra memory or relationship grant");

            // 9. Chapter 2 -> 3 Gate: Confirm advances to Ch.3 after meeting Anh Tuấn
            FindInteractableById("PORTAL_EXIT_AREA06").Interact(player);
            Assert(ch2.CurrentZone == Chapter2Zone.CampusArea02, "Exit portal returns to Đông Hòa campus");
            ch2.OpenChapter2GateModal();
            ch2.ConfirmAdvanceToChapter3();
            // Advance Anh Tuấn intro + choose caring option (+1 NPC-02)
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping();
            dialogue.SelectChoice(0);
            dialogue.AdvanceOrCompleteTyping(); dialogue.AdvanceOrCompleteTyping();
            Assert(GameSession.Instance.CurrentSlot.currentChapter == 3
                && GameSession.Instance.CurrentSlot.GetRelationshipLevel(GameIds.NPC_02) == 1
                && phoneUi.IsOpen,
                "Confirming Ch.2->Ch.3 meets Anh Tuấn (+1 NPC-02), advances to Chapter 3, and opens Mom's Ch.3 phone message");
            phoneUi.Close();

            // 10. Clean Slot 2 Gate blocking test before Q-06_DONE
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
            slot2.currentChapter = 2;
            GameSession.Instance.LoadSlot(slot2);
            SaveSlotManager.SaveSlot(slot2);
            ch2.OpenChapter2GateModal();
            Assert(ch2.IsGateModalOpen && GameSession.Instance.CurrentSlot.currentChapter == 2,
                "Chapter 2 -> 3 Gate blocks cleanly when Q-06 is not yet completed");
            ch2.CloseGateModal();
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

            Debug.Log($"CH2_VERIFY_SUMMARY: passed={passed} failed={failed}");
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
