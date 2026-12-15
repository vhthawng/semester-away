using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI;
using HocKyDauTien.Game.UI.Survival;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Fast automated Play Mode verifier for Person A Wave 1 (A1 Core Survival + Player FSM + A2 Survival HUD & Overthinking VFX).
    /// </summary>
    [InitializeOnLoad]
    public static class SurvivalCoreVerifier
    {
        const string ActiveKey = "HKDT_SurvivalVerify_Active";
        const string BatchKey = "HKDT_SurvivalVerify_Batch";
        const string SaveRootKey = "HKDT_SurvivalVerify_SaveRoot";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static SurvivalCoreVerifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/Verify Person A Wave 1 (Core & Survival HUD)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run() => StartVerify(true);

        static void StartVerify(bool exitBatch)
        {
            string tempSave = Path.Combine(Path.GetTempPath(), "HKDT_SurvivalVerify_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetString(SaveRootKey, tempSave);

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

            // Load clean v2 save slot
            var slot = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Nguyễn Minh Khôi",
                gender = GenderId.Male,
                hometown = HometownId.BinhDinh
            });
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);

            var stats = PlayerStatsManager.EnsureInstance();
            var cycle = DayCycleManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);

            // Create minimal runtime scene objects (Camera, PlayerExplorer, SurvivalHudBuilder kit)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;

            var playerGo = new GameObject("Player");
            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            var explorer = playerGo.AddComponent<PlayerExplorer>();
            explorer.SurvivalModeEnabled = true;

            var canvas = UiFactory.CreateRootCanvas("TestSurvivalCanvas", out _);
            SurvivalHudBuilder.BuildSurvivalOverlayKit(canvas, explorer, cam, out var hud, out var lighting, out var ovtUi);
            hud.RefreshAllFromManagers(instant: true);

            // 1. Stats & Observer events
            int statEvents = 0;
            GameEventManager.OnStatChanged += _ => statEvents++;
            stats.AddCoins(120, "Test");
            stats.AddKnowledge(305, "Test");
            stats.AddMaxStamina(5f, "Q2");
            Assert(stats.Coins == 120 && stats.Knowledge == 305 && Mathf.Approximately(stats.MaxStamina, 105f) && statEvents >= 3,
                "PlayerStatsManager updates Coins/Knowledge/MaxStamina and broadcasts Observer events");

            // 2. Player 8-direction FSM: Idle -> Walk -> Sprint -> Exhausted -> Recover
            explorer.TickMovementInput(Vector2.zero, false, 0.05f);
            Assert(explorer.CurrentState == PlayerStateId.Idle, "FSM enters Idle when stationary");

            explorer.TickMovementInput(new Vector2(1f, 1f), false, 0.05f);
            Assert(explorer.CurrentState == PlayerStateId.Walk && Mathf.Approximately(explorer.Movement.magnitude, 1f),
                "FSM normalizes 8-direction diagonal movement in Walk state");

            float stamBeforeSprint = stats.Stamina;
            explorer.TickMovementInput(Vector2.right, true, 0.5f);
            Assert(explorer.CurrentState == PlayerStateId.Sprint && stats.Stamina < stamBeforeSprint
                && explorer.EffectiveMoveSpeed > explorer.BaseMoveSpeed * 1.4f,
                "FSM Sprint increases speed (1.55x) and drains Stamina");

            // Drop Stamina to 0 -> Exhausted (-60% speed, Sprint blocked, HUD badge shown)
            stats.ModifyStamina(-999f, "Drain");
            explorer.TickMovementInput(Vector2.right, true, 0.05f);
            Assert(stats.IsExhausted && explorer.CurrentState == PlayerStateId.Exhausted
                && Mathf.Approximately(explorer.EffectiveMoveSpeed, explorer.BaseMoveSpeed * 0.40f)
                && hud.IsExhaustedBadgeVisible,
                "Exhausted triggers at 0 Stamina, reduces speed by 60%, blocks Sprint, and shows HUD badge");

            // Hysteresis check: +10 Stamina stays Exhausted; +10 more (>=15) recovers!
            stats.ModifyStamina(10f, "Snack");
            Assert(stats.IsExhausted, "Exhausted hysteresis keeps state active below recovery threshold (15)");
            stats.ModifyStamina(10f, "Meal");
            Assert(!stats.IsExhausted && !hud.IsExhaustedBadgeVisible, "Exhausted clears cleanly at >= 15 Stamina");

            // 3. Overthinking activation, activity block, OverthinkingEffectUI & recovery
            stats.ModifySanity(-999f, "Stress");
            explorer.TickMovementInput(Vector2.right, false, 0.05f);
            Assert(stats.IsOverthinking && explorer.CurrentState == PlayerStateId.Overthinking
                && Mathf.Approximately(explorer.EffectiveMoveSpeed, explorer.BaseMoveSpeed * 0.50f)
                && !stats.CanAcceptActivity(0f, true, out _)
                && hud.IsOverthinkingBadgeVisible && ovtUi.IsOverthinkingActive && ovtUi.IsBubbleVisible,
                "Overthinking triggers at 0 Sanity, reduces speed by 50%, blocks study/quests, and activates OverthinkingEffectUI + thought bubble");

            stats.ModifySanity(30f, "Trà đá");
            Assert(!stats.IsOverthinking && !ovtUi.IsOverthinkingActive && stats.CanAcceptActivity(0f, true, out _),
                "Recovering Sanity clears Overthinking, hides thought bubble, and re-enables activities");

            // 4. DayCycleManager: Morning -> Afternoon -> Night (Sanity drain) -> SleepUntilMorning -> Day 2
            Assert(cycle.CurrentShift == DayShiftId.Morning && cycle.DayIndex == 1, "DayCycle starts at Day 1 Morning");
            cycle.AdvanceSeconds(250f);
            Assert(cycle.CurrentShift == DayShiftId.Afternoon && hud.DisplayedDayShiftText.Contains("Ca Chiều"),
                "DayCycle transitions to Afternoon and updates HUD via Observer");

            float sanityBeforeNight = stats.Sanity;
            cycle.AdvanceSeconds(260f); // enters Night + 30s -> triggers Sanity drain
            Assert(cycle.CurrentShift == DayShiftId.Night && stats.Sanity < sanityBeforeNight,
                "DayCycle enters Night shift and applies periodic late-night Sanity drain");

            cycle.SleepUntilMorning();
            Assert(cycle.DayIndex == 2 && cycle.CurrentShift == DayShiftId.Morning
                && Mathf.Approximately(stats.Stamina, stats.MaxStamina),
                "SleepUntilMorning advances to Day 2 Morning, restores full Stamina, and saves slot");

            // 5. Quest completion + SaveSlotData v2 persistence across Reload
            var testQuest = ScriptableObject.CreateInstance<RepeatableQuestDataSO>();
            testQuest.questId = GameIds.RQ_07;
            testQuest.displayName = "Đón xe buýt giờ chót";
            testQuest.rewardCoins = 90;
            testQuest.cooldownSeconds = 240f;
            testQuest.unlocksFastTravelDorm = true;
            stats.ApplyMinigameCompletion(testQuest, MinigameResult.Success(GameIds.RQ_07));

            var reloaded = SaveSlotManager.InspectSlot(1);
            Assert(reloaded.status == SaveSlotStatus.Valid
                && reloaded.data.schemaVersion == SaveSlotData.CurrentSchemaVersion
                && reloaded.data.coins == 210
                && reloaded.data.dayIndex == 2
                && reloaded.data.fastTravelDormUnlocked
                && reloaded.data.GetQuestCooldown(GameIds.RQ_07) > 200f,
                "SaveSlotData v2 persists Coins, DayIndex, FastTravel unlock, and QuestCooldown accurately on disk");

            UnityEngine.Object.Destroy(testQuest);
        }

        static void Finish()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SessionState.SetBool(ActiveKey, false);
            SaveSlotManager.SetCustomSaveRootForTesting(null);
            GameEventManager.ClearAllListeners();
            InputContextManager.ResetToExploration();

            Debug.Log($"SURVIVAL_VERIFY_SUMMARY: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }
    }
}
