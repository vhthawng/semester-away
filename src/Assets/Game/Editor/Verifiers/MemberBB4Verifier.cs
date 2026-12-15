using System;
using System.Collections.Generic;
using System.IO;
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
                null);
            hub.RegisterAllWithQuestManager();

            // 1. RQ-05 Find Classroom Maze
            bool s5 = questMgr.TryStartQuest(GameIds.RQ_05);
            var mg5 = hub.ResolveMinigame(GameIds.RQ_05) as RQ05_FindClassroomMazeMinigame;
            Assert(s5 && mg5 != null && InputContextManager.Current == InputContext.MinigameUI, "RQ-05 Maze launched");
            mg5.CompleteForTesting();
            Assert(stats.Coins >= 50 && questMgr.IsOnCooldown(GameIds.RQ_05) && InputContextManager.Current == InputContext.Exploration,
                $"RQ-05 awarded Coins (total={stats.Coins}), started cooldown, and restored Exploration");

            // 2. RQ-06 Canteen Tray Balance (+70 Xu, +20 Stamina)
            int coinsBefore6 = stats.Coins;
            float stamBefore6 = stats.Stamina;
            bool s6 = questMgr.TryStartQuest(GameIds.RQ_06);
            var mg6 = hub.ResolveMinigame(GameIds.RQ_06) as RQ06_CanteenTrayBalanceMinigame;
            mg6.CompleteForTesting();
            Assert(s6 && stats.Coins >= coinsBefore6 + 70 && stats.Stamina >= stamBefore6 + 19f && questMgr.IsOnCooldown(GameIds.RQ_06),
                $"RQ-06 restored +20 Stamina and awarded >=70 Coins (Stamina={stats.Stamina:0.0})");

            // 3. RQ-09 Make Friends (+60 Xu, +10 Friendly)
            int coinsBefore9 = stats.Coins;
            bool s9 = questMgr.TryStartQuest(GameIds.RQ_09);
            var mg9 = hub.ResolveMinigame(GameIds.RQ_09) as RQ09_MakeFriendsDialogueMinigame;
            mg9.CompleteForTesting();
            Assert(s9 && stats.Coins == coinsBefore9 + 60 && stats.FriendlyPoints == 10 && questMgr.IsOnCooldown(GameIds.RQ_09),
                $"RQ-09 awarded +60 Coins and +10 FriendlyPoints (Friendly={stats.FriendlyPoints})");

            // 4. RQ-10 Street Iced Tea (+90 Xu, +50 Sanity, Patrol alert dodge)
            int coinsBefore10 = stats.Coins;
            bool s10 = questMgr.TryStartQuest(GameIds.RQ_10);
            var mg10 = hub.ResolveMinigame(GameIds.RQ_10) as RQ10_StreetIcedTeaMinigame;
            mg10.CompleteForTesting();
            Assert(s10 && !mg10.IsPatrolAlertActive && stats.Coins >= coinsBefore10 + 90 && Mathf.Approximately(stats.Sanity, 90f),
                $"RQ-10 dodged patrol, awarded >=90 Coins and +50 Sanity (Sanity={stats.Sanity:0.0})");

            // 5. RQ-11 Dorm Coffee Making (-30 Stamina cost, +150 Xu + 15 bonus)
            float stamBefore11 = stats.Stamina;
            int coinsBefore11 = stats.Coins;
            bool s11 = questMgr.TryStartQuest(GameIds.RQ_11);
            var mg11 = hub.ResolveMinigame(GameIds.RQ_11) as RQ11_DormCoffeeMakingMinigame;
            mg11.CompleteForTesting();
            Assert(s11 && Mathf.Approximately(stats.Stamina, stamBefore11 - 30f) && stats.Coins >= coinsBefore11 + 150,
                $"RQ-11 deducted 30 Stamina and awarded >=150 Coins (Stamina={stats.Stamina:0.0}, Coins={stats.Coins})");

            // 6. RQ-12 Parking Lot Rush Hour Puzzle (11 real moves solving Board 1 -> +85 Xu)
            int coinsBefore12 = stats.Coins;
            bool s12 = questMgr.TryStartQuest(GameIds.RQ_12);
            var mg12 = hub.ResolveMinigame(GameIds.RQ_12) as RQ12_ParkingLotPuzzleMinigame;
            mg12.SolveForTesting();
            Assert(s12 && mg12.MoveCount == 11 && stats.Coins >= coinsBefore12 + 85 && questMgr.IsOnCooldown(GameIds.RQ_12),
                $"RQ-12 solved 6x6 Klotski puzzle in 11 moves and awarded >=85 Coins (Coins={stats.Coins})");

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
