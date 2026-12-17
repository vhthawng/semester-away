using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Pooling;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Automated Play Mode verifier for Member B Step B1:
    /// 12 RQ assets, GenericObjectPool, RepeatableQuestManager (Overthinking/Stamina/Cooldown/Single-payout/Save),
    /// RepeatableQuestInteractable, and CampusMinimapHud quest markers.
    /// </summary>
    [InitializeOnLoad]
    public static class MemberBB1Verifier
    {
        const string ActiveKey = "HKDT_MemberBB1Verify_Active";
        const string BatchKey = "HKDT_MemberBB1Verify_Batch";
        const string SaveRootKey = "HKDT_MemberBB1Verify_SaveRoot";

        sealed class MockQuestMinigame : MinigameBase
        {
            public bool fireDuplicateCompletion;
            public int startCount;

            protected override void OnMinigameStart(RepeatableQuestDataSO questData)
            {
                startCount++;
            }

            public void TriggerSuccess()
            {
                string id = QuestId;
                CompleteMinigame(MinigameResult.Success(id, "Mock OK"));
                if (fireDuplicateCompletion)
                    CompleteMinigame(MinigameResult.Success(id, "Duplicate should be ignored"));
            }
        }

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static MemberBB1Verifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/08 - Verify Member B1 Quest Framework & Pool")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run() => StartVerify(true);

        static void StartVerify(bool exitBatch)
        {
            string tempSave = Path.Combine(Path.GetTempPath(), "HKDT_MemberBB1Verify_" + Guid.NewGuid().ToString("N"));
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
            RepeatableQuestCatalog.ClearCache();

            var slot = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Trần Thị Minh Thư",
                gender = GenderId.Female,
                hometown = HometownId.QuangNgai
            });
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);

            var stats = PlayerStatsManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);
            var questMgr = RepeatableQuestManager.EnsureInstance();

            // 1. Verify all 12 serialized SO assets in Resources/Quests/
            int loadedAssets = 0;
            for (int i = 0; i < RepeatableQuestCatalog.AllQuestIds.Length; i++)
            {
                string id = RepeatableQuestCatalog.AllQuestIds[i];
                var directAsset = Resources.Load<RepeatableQuestDataSO>("Quests/" + id);
                if (directAsset != null && directAsset.questId == id)
                    loadedAssets++;
            }
            var rq02 = RepeatableQuestCatalog.GetQuest(GameIds.RQ_02);
            var rq07 = RepeatableQuestCatalog.GetQuest(GameIds.RQ_07);
            var rq11 = RepeatableQuestCatalog.GetQuest(GameIds.RQ_11);
            Assert(loadedAssets == 12
                && rq02 != null && Mathf.Approximately(rq02.rewardMaxStaminaBonus, 5f)
                && rq07 != null && rq07.unlocksFastTravelDorm
                && rq11 != null && rq11.rewardCoins == 0
                && Mathf.Approximately(rq11.staminaCost, 0f)
                && Mathf.Approximately(rq11.rewardStamina, 45f),
                $"All 12 Resources/Quests/RQ-01..12 assets load cleanly with exact specs ({loadedAssets}/12)");

            // 2. GenericObjectPool lifecycle & double-release safety
            var poolContainer = new GameObject("TestPoolRoot").transform;
            int factoryCalls = 0;
            var pool = new GenericObjectPool<RectTransform>(
                () =>
                {
                    factoryCalls++;
                    return new GameObject("Item_" + factoryCalls, typeof(RectTransform)).GetComponent<RectTransform>();
                },
                poolContainer,
                prewarmCount: 3);

            Assert(pool.InactiveCount == 3 && pool.ActiveCount == 0 && pool.TotalCount == 3,
                "GenericObjectPool prewarms 3 inactive items");

            var a = pool.Get();
            var b = pool.Get();
            var c = pool.Get();
            var d = pool.Get();
            Assert(pool.ActiveCount == 4 && pool.InactiveCount == 0 && a.gameObject.activeSelf && d.gameObject.activeSelf,
                "GenericObjectPool Get() reuses prewarmed items and expands when exhausted");

            pool.Release(a);
            pool.Release(a); // duplicate release must be ignored
            Assert(pool.ActiveCount == 3 && pool.InactiveCount == 1 && !a.gameObject.activeSelf,
                "GenericObjectPool Release() deactivates item and ignores duplicate release");

            pool.ReleaseAll();
            Assert(pool.ActiveCount == 0 && pool.InactiveCount == 4, "GenericObjectPool ReleaseAll() returns all active items");
            pool.Clear();
            Assert(pool.TotalCount == 0, "GenericObjectPool Clear() empties and destroys pooled objects");

            // 3. RepeatableQuestManager: ExternalCooldownOwner, Overthinking vs Sanity-recovery, Stamina check, Single payout & Save persistence
            Assert(stats.ExternalCooldownOwner, "RepeatableQuestManager claims ExternalCooldownOwner on PlayerStatsManager");

            var mockGo = new GameObject("MockMinigameHost");
            var mockMg = mockGo.AddComponent<MockQuestMinigame>();
            mockMg.fireDuplicateCompletion = true;
            questMgr.RegisterMinigame(GameIds.RQ_01, mockMg);
            questMgr.RegisterMinigame(GameIds.RQ_10, mockMg);

            // Force Overthinking (Sanity = 0)
            stats.ModifySanity(-999f, "TestStress");
            bool rq01BlockedInOverthinking = !questMgr.CanStartQuest(GameIds.RQ_01, out _) && !questMgr.TryStartQuest(GameIds.RQ_01);
            bool rq10StartedInOverthinking = questMgr.TryStartQuest(GameIds.RQ_10);
            Assert(InputContextManager.Current == InputContext.MinigameUI, "MinigameBase switches InputContextManager to MinigameUI");
            mockMg.TriggerSuccess();

            Assert(rq01BlockedInOverthinking
                && rq10StartedInOverthinking
                && !stats.IsOverthinking
                && stats.Coins == 90
                && Mathf.Approximately(stats.Sanity, 50f)
                && InputContextManager.Current == InputContext.Exploration,
                "Overthinking blocks RQ-01 but allows Sanity-recovery RQ-10 (+90 Coins, +50 Sanity) and restores Exploration context");

            // Insufficient stamina check & Student ID Card prerequisite
            stats.GrantStudentCard();
            stats.ModifyStamina(-95f, "TestDrain"); // Stamina = 5, RQ-01 requires 10
            bool rq01BlockedLowStamina = !questMgr.CanStartQuest(GameIds.RQ_01, out _) && !questMgr.TryStartQuest(GameIds.RQ_01);
            Assert(rq01BlockedLowStamina, "RepeatableQuestManager blocks RQ-01 when Stamina is below staminaCost");

            // Valid RQ-01 completion with duplicate completion guard
            stats.ModifyStamina(95f, "Restore"); // Stamina = 100
            bool rq01Started = questMgr.TryStartQuest(GameIds.RQ_01);
            mockMg.TriggerSuccess();
            Assert(rq01Started
                && Mathf.Approximately(stats.Stamina, 90f)
                && stats.Coins == 170
                && stats.Knowledge == 25
                && questMgr.IsOnCooldown(GameIds.RQ_01)
                && Mathf.Approximately(questMgr.GetRemainingCooldown(GameIds.RQ_01), 300f),
                "RQ-01 deducts Stamina (10), pays exact single reward (+80 Coins, +25 Knowledge) despite duplicate CompleteMinigame, and starts 300s cooldown");

            // Cooldown tick + disk save/reload persistence
            questMgr.TickCooldowns(120f);
            SaveSlotManager.SaveSlot(GameSession.Instance.CurrentSlot);
            var reloaded = SaveSlotManager.InspectSlot(1);
            Assert(reloaded.status == SaveSlotStatus.Valid
                && reloaded.data.coins == 170
                && reloaded.data.knowledge == 25
                && Mathf.Approximately(reloaded.data.GetQuestCooldown(GameIds.RQ_01), 180f)
                && RepeatableQuestManager.FormatCooldown(reloaded.data.GetQuestCooldown(GameIds.RQ_01)) == "03:00",
                "Cooldown ticks deterministically and persists accurately across Save/InspectSlot reload");

            // 4. RepeatableQuestInteractable & CampusMinimapHud markers
            var worldLabelGo = new GameObject("WorldLabel", typeof(TextMeshPro));
            var interactGo = new GameObject("RQ01_Interactable");
            var interactable = interactGo.AddComponent<RepeatableQuestInteractable>();
            interactable.Configure(GameIds.RQ_01, null, worldLabelGo.GetComponent<TextMeshPro>());

            string cdPrompt = interactable.PromptLabel;
            questMgr.TickCooldowns(185f);
            string readyPrompt = interactable.PromptLabel;
            Assert(cdPrompt.Contains("03:00") && readyPrompt.Contains("Sẵn sàng"),
                $"RepeatableQuestInteractable formats cooldown ({cdPrompt}) and ready state ({readyPrompt})");

            // Minimap marker colors (cooldown gray vs ready green)
            var canvasGo = new GameObject("MinimapCanvas", typeof(Canvas));
            var rootGo = new GameObject("MinimapRoot", typeof(RectTransform));
            rootGo.transform.SetParent(canvasGo.transform, false);
            var mapAreaGo = new GameObject("MapArea", typeof(RectTransform), typeof(Image));
            mapAreaGo.transform.SetParent(rootGo.transform, false);
            var pDotGo = new GameObject("PlayerDot", typeof(RectTransform), typeof(Image));
            pDotGo.transform.SetParent(mapAreaGo.transform, false);
            var tDotGo = new GameObject("TargetDot", typeof(RectTransform), typeof(Image));
            tDotGo.transform.SetParent(mapAreaGo.transform, false);

            var minimap = canvasGo.AddComponent<CampusMinimapHud>();
            minimap.WireReferences(rootGo, mapAreaGo.GetComponent<RectTransform>(),
                pDotGo.GetComponent<RectTransform>(), tDotGo.GetComponent<RectTransform>(), null, null, null);
            minimap.RegisterQuestMarker(GameIds.RQ_01, new Vector2(-10f, 5f));
            Color readyColor = minimap.GetQuestMarkerColor(GameIds.RQ_01);

            GameSession.Instance.CurrentSlot.SetQuestCooldown(GameIds.RQ_01, 60f);
            GameEventManager.RaiseQuestCooldownUpdated(GameIds.RQ_01, 60f);
            Color cooldownColor = minimap.GetQuestMarkerColor(GameIds.RQ_01);

            Assert(minimap.QuestMarkerCount == 1 && readyColor.g > readyColor.r && cooldownColor.r > 0.5f && Mathf.Abs(cooldownColor.r - cooldownColor.g) < 0.1f,
                "CampusMinimapHud registers repeatable quest markers and switches green (Ready) <-> gray (Cooldown)");

            minimap.ClearQuestMarkers();
            Assert(minimap.QuestMarkerCount == 0, "CampusMinimapHud ClearQuestMarkers clears markers cleanly");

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

            Debug.Log($"MEMBER_B_B1_VERIFY_SUMMARY: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }
    }
}
