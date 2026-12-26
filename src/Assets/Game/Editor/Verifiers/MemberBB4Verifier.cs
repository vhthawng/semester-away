using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.PersonB;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Automated Play Mode verifier for Member B Step B4:
    /// builds PersonBMinigameHub + all 6 minigames (RQ-05, RQ-06, RQ-09, RQ-10, RQ-11, RQ-12),
    /// exercises gameplay mechanics via RepeatableQuestManager, and verifies InputContext,
    /// rewards, stamina deduction, cooldowns, and SaveSlotData v2 persistence.
    /// </summary>
    [InitializeOnLoad]
    public static class MemberBB4Verifier
    {
        const string ActiveKey = "HKDT_MemberBB4Verify_Active";
        const string BatchKey = "HKDT_MemberBB4Verify_Batch";
        const string SaveRootKey = "HKDT_MemberBB4Verify_SaveRoot";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static MemberBB4Verifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/11 - Verify Member B4 All 6 Minigames (Play Mode)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run() => StartVerify(true);

        static void StartVerify(bool exitBatch)
        {
            string tempSave = Path.Combine(Path.GetTempPath(), "HKDT_MemberBB4Verify_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetString(SaveRootKey, tempSave);
            ticksWaited = 0;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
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
            if (ticksWaited < 3) return;

            try { RunAllChecks(); }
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
            GameEventManager.ClearAllListeners();
            InputContextManager.ResetToExploration();
            RepeatableQuestCatalog.ClearCache();

            var slot = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Phạm Minh Quân",
                gender = GenderId.Male,
                hometown = HometownId.BinhDinh
            });
            slot.stamina = 90f;
            slot.sanity = 40f;
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);

            var stats = PlayerStatsManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);
            var questMgr = RepeatableQuestManager.EnsureInstance();

            var canvas = UiFactory.CreateRootCanvas("B4VerifyCanvas", out _);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            var hubGo = new GameObject("PersonBMinigameHub");
            var hub = hubGo.AddComponent<PersonBMinigameHub>();
            hub.WireReferences(
                canvas, displayBold, bodyFont, bodyBold,
                AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodModalFramePath),
                AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SectionGroupBoxPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.GreenButtonPrimaryPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q6-rice-tray.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q10-iced-tea.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-coffee-phin.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q12-motorbike-topdown.png"),
                null,
                catalog,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/bus-shelter-hcmc.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/vinbus-08-hcmc.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/saigon-drink-cart.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/saigon-cafe-table.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/dorm-building-hcmc.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/tile-sidewalk-hcmc-32bit.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-coffee-stage.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-coffee-bag.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-ice-bucket.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-milk-can.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-kettle-pour.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-glass-cup.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-phin-top.png"));
            hub.RegisterAllWithQuestManager();

            // 1. RQ-05 Reference Photo + Hallway Doors + Walk-in Classroom Finder
            bool s5 = questMgr.TryStartQuest(GameIds.RQ_05);
            var mg5 = hub.ResolveMinigame(GameIds.RQ_05) as RQ05_FindClassroomMazeMinigame;
            Assert(s5 && mg5 != null && mg5.HasVisiblePeople && !string.IsNullOrEmpty(mg5.TargetClueText) && InputContextManager.Current == InputContext.MinigameUI,
                "RQ-05 Classroom Finder launched with people avatars & clue");
            mg5.DismissIntroForTesting();
            Assert(mg5.IsPhotoOpen, "RQ-05 opens reference photo on start");
            mg5.TogglePhoto(false);
            mg5.InspectRoomForTesting(0);
            Assert(!mg5.IsPhotoOpen && mg5.CurrentInspectedRoom == 0, "RQ-05 steps from hallway door into classroom interior");
            mg5.ExitRoomToHallway();
            Assert(mg5.CurrentInspectedRoom == -1, "RQ-05 returns cleanly to hallway");
            mg5.CompleteForTesting();
            Assert(stats.Coins >= 50 && questMgr.IsOnCooldown(GameIds.RQ_05) && InputContextManager.Current == InputContext.Exploration,
                $"RQ-05 awarded Coins (total={stats.Coins}), started cooldown, and restored Exploration");

            // 2. RQ-06 Top-Down Canteen Tray Delivery (+70 Xu, +20 Stamina)
            int coinsBefore6 = stats.Coins;
            float stamBefore6 = stats.Stamina;
            bool s6 = questMgr.TryStartQuest(GameIds.RQ_06);
            var mg6 = hub.ResolveMinigame(GameIds.RQ_06) as RQ06_CanteenTrayBalanceMinigame;
            Assert(s6 && mg6 != null && mg6.HasVisiblePeople, "RQ-06 Canteen Delivery has visible customer & moving NPC avatars");
            mg6.CompleteForTesting();
            Assert(s6 && stats.Coins >= coinsBefore6 + 70 && stats.Stamina >= stamBefore6 + 19f && questMgr.IsOnCooldown(GameIds.RQ_06),
                $"RQ-06 restored +20 Stamina and awarded >=70 Coins (Stamina={stats.Stamina:0.0})");

            // 3. RQ-09 Make Friends (+60 Xu, +10 Friendly)
            int coinsBefore9 = stats.Coins;
            bool s9 = questMgr.TryStartQuest(GameIds.RQ_09);
            var mg9 = hub.ResolveMinigame(GameIds.RQ_09) as RQ09_MakeFriendsDialogueMinigame;
            Assert(s9 && mg9 != null && mg9.HasVisiblePeople, "RQ-09 Make Friends renders facing student avatars");
            mg9.CompleteForTesting();
            Assert(s9 && stats.Coins == coinsBefore9 + 60 && stats.FriendlyPoints == 10 && questMgr.IsOnCooldown(GameIds.RQ_09),
                $"RQ-09 awarded +60 Coins and +10 FriendlyPoints (Friendly={stats.FriendlyPoints})");

            // 4. RQ-10 Sidewalk Iced-Tea Cutscene (+90 Xu, +50 Sanity)
            int coinsBefore10 = stats.Coins;
            bool s10 = questMgr.TryStartQuest(GameIds.RQ_10);
            var mg10 = hub.ResolveMinigame(GameIds.RQ_10) as RQ10_StreetIcedTeaMinigame;
            Assert(s10 && mg10 != null && mg10.IsRunning && mg10.HasVisiblePeople,
                "RQ-10 starts sidewalk iced-tea cutscene with player & cafe owner avatars");
            mg10.PrepareShowcaseForTesting();
            bool seatedDuringShowcase = mg10.IsPlayerSeated;
            mg10.CompleteForTesting();
            Assert(s10 && seatedDuringShowcase && !mg10.IsPatrolAlertActive && !mg10.IsPlayerSeated && stats.Coins >= coinsBefore10 + 90 && Mathf.Approximately(stats.Sanity, 90f),
                $"RQ-10 played seated cutscene & finished cleanly, awarded >=90 Coins and +50 Sanity (Sanity={stats.Sanity:0.0})");

            // 5. RQ-11 Dorm Coffee Making (Coffee 15 + Milk 10 + Ice 5 = -30 Xu, +45 Stamina, +35 Sanity)
            stats.ModifyStamina(-(stats.Stamina - 40f), "SetupRQ11");
            stats.ModifySanity(-(stats.Sanity - 50f), "SetupRQ11Sanity");
            float stamBefore11 = stats.Stamina;
            float sanBefore11 = stats.Sanity;
            int coinsBefore11 = stats.Coins;
            bool s11 = questMgr.TryStartQuest(GameIds.RQ_11);
            var mg11 = hub.ResolveMinigame(GameIds.RQ_11) as RQ11_DormCoffeeMakingMinigame;
            Assert(s11 && mg11 != null && mg11.IsRunning && InputContextManager.Current == InputContext.MinigameUI,
                "RQ-11 launches symmetrical countertop coffee station cleanly");
            mg11.CompleteForTesting();
            Assert(s11 && Mathf.Approximately(stats.Stamina, stamBefore11 + 45f)
                && Mathf.Approximately(stats.Sanity, sanBefore11 + 35f)
                && stats.Coins == coinsBefore11 - RQ11_DormCoffeeMakingMinigame.IngredientCostCoins,
                $"RQ-11 deducted {RQ11_DormCoffeeMakingMinigame.IngredientCostCoins} Coins and restored +45 Stamina / +35 Sanity (Stamina={stats.Stamina:0.0}, Sanity={stats.Sanity:0.0}, Coins={stats.Coins})");

            // 6. RQ-12 Rush Hour Parking Escape Puzzle (9-12 vehicles, BFS solvable -> +85 Xu)
            int coinsBefore12 = stats.Coins;
            bool s12 = questMgr.TryStartQuest(GameIds.RQ_12);
            var mg12 = hub.ResolveMinigame(GameIds.RQ_12) as RQ12_ParkingLotPuzzleMinigame;
            Assert(s12 && mg12 != null && mg12.HasVisiblePeople && mg12.VehicleCount >= 9,
                $"RQ-12 spawns {mg12?.VehicleCount ?? 0} vehicles (>=9) with player & guard avatars");
            mg12.SolveForTesting();
            Assert(s12 && mg12.MoveCount > 0 && mg12.IsHeroEscaped && stats.Coins >= coinsBefore12 + 85 && questMgr.IsOnCooldown(GameIds.RQ_12),
                $"RQ-12 escaped crowded lot in {mg12?.MoveCount ?? 0} moves and awarded >=85 Coins (Coins={stats.Coins})");

            // 7. Reload persistence check
            var reloaded = SaveSlotManager.InspectSlot(1);
            Assert(reloaded.status == SaveSlotStatus.Valid
                && reloaded.data.coins == stats.Coins
                && reloaded.data.friendlyPoints == 10
                && reloaded.data.GetQuestCooldown(GameIds.RQ_12) > 250f,
                "All B4 minigame rewards and cooldowns persisted cleanly onto SaveSlotData v2");

            UnityEngine.Object.Destroy(questMgr.gameObject);
            UnityEngine.Object.Destroy(stats.gameObject);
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

            Debug.Log($"MEMBER_B_B4_VERIFY_SUMMARY: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }
    }
}
