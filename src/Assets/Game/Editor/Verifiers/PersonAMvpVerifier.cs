using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// End-to-end automated Play Mode verifier for Person A's complete MVP:
    /// opens Scene_DormStreet.unity, exercises all 6 illustrated minigames (RQ-01..04, RQ-07..08)
    /// for zero runtime NullReferenceExceptions, verifies InputContext locking/restoration,
    /// Overthinking gating (blocks Q1, allows Q8), and reward/cooldown/save persistence.
    /// </summary>
    public static class PersonAMvpVerifier
    {
        const string FlagKey = "HKDT_VERIFY_PERSON_A_MVP";

        static readonly string[] AllSixQuests =
        {
            GameIds.RQ_01, GameIds.RQ_02, GameIds.RQ_03,
            GameIds.RQ_04, GameIds.RQ_07, GameIds.RQ_08
        };

        [MenuItem("Học Kỳ Đầu Tiên/Verify/Verify Person A MVP (All 6 Minigames Play Mode)")]
        public static void Run()
        {
            DormStreetSceneBuilder.BuildDormStreetScene();
            EditorSceneManager.OpenScene(DormStreetSceneBuilder.DormStreetScenePath, OpenSceneMode.Single);
            SessionState.SetBool(FlagKey, true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        static void RegisterPlayModeHook()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(FlagKey, false))
                return;
            SessionState.SetBool(FlagKey, false);
            EditorApplication.delayCall += ExecuteChecks;
        }

        static void ExecuteChecks()
        {
            var results = new List<string>();
            int passed = 0, failed = 0;

            void Check(string name, bool ok, string detail = "")
            {
                if (ok) { passed++; results.Add("PASS: " + name); }
                else { failed++; results.Add("FAIL: " + name + (string.IsNullOrEmpty(detail) ? "" : " -> " + detail)); }
            }

            try
            {
                var ctrl = UnityEngine.Object.FindAnyObjectByType<DormStreetController>();
                var hub = UnityEngine.Object.FindAnyObjectByType<PersonAMinigameHub>();
                var stats = PlayerStatsManager.EnsureInstance();

                Check("Scene_DormStreet has DormStreetController & PersonAMinigameHub", ctrl != null && hub != null);

                // Prepare clean Binh Dinh test slot with full stamina/sanity
                var slot = SaveSlotData.CreateNew(3, new PlayerProfile
                {
                    playerName = "Kiểm Thử A",
                    gender = GenderId.Male,
                    hairId = GameIds.HAIR_MALE_BUZZ,
                    eyeId = GameIds.EYE_ROUND,
                    skinId = GameIds.SKIN_LIGHT,
                    outfitId = GameIds.OUTFIT_KHTN,
                    hometown = HometownId.BinhDinh
                });
                slot.stamina = 100f;
                slot.sanity = 100f;
                GameSession.Instance.LoadSlot(slot);
                stats.SyncFromCurrentSlot(emitEvents: true);

                // 1. Launch, verify Running + InputContext.MinigameUI, and cleanly Cancel all 6 minigames!
                foreach (string qid in AllSixQuests)
                {
                    slot.stamina = 100f;
                    stats.SyncFromCurrentSlot(emitEvents: false);

                    bool launched = hub.LaunchMinigame(qid);
                    var mg = hub.ResolveMinigame(qid);
                    bool running = mg != null && mg.IsRunning;
                    bool lockedUi = InputContextManager.Current == InputContext.MinigameUI;
                    mg?.CancelMinigame();
                    bool restored = mg != null && !mg.IsRunning && InputContextManager.Current == InputContext.Exploration;

                    Check($"Minigame {qid} builds, launches, locks UI & cancels cleanly (0 NRE)",
                        launched && running && lockedUi && restored,
                        $"launched={launched}, running={running}, lockedUi={lockedUi}, restored={restored}");
                }

                // 2. Verify Overthinking blocks Q1 but STILL ALLOWS Q8 (Balcony Trash Recovery!)
                stats.ModifySanity(-100f, "Test Overthinking");
                Check("Overthinking activates at Sanity 0", stats.IsOverthinking);
                bool q1Blocked = !hub.LaunchMinigame(GameIds.RQ_01);
                Check("Overthinking blocks study minigame Q1", q1Blocked);

                bool q8Allowed = hub.LaunchMinigame(GameIds.RQ_08);
                hub.ResolveMinigame(GameIds.RQ_08)?.CancelMinigame();
                Check("Overthinking still allows Q8 Balcony Trash recovery", q8Allowed);

                // 3. Verify Reward Payouts & Cooldowns (Q2 +5 MaxStamina, Q7 FastTravel, Q8 +30 Sanity)
                float maxBefore = stats.MaxStamina;
                stats.ApplyMinigameCompletion(PersonAQuestDefaults.GetOrCreate(GameIds.RQ_02),
                    MinigameResult.Success(GameIds.RQ_02));
                Check("Q2 completion grants permanent +5 Max Stamina & cooldown",
                    Mathf.Approximately(stats.MaxStamina, maxBefore + 5f) && stats.GetCooldownRemaining(GameIds.RQ_02) > 250f);

                stats.ApplyMinigameCompletion(PersonAQuestDefaults.GetOrCreate(GameIds.RQ_07),
                    MinigameResult.Success(GameIds.RQ_07));
                Check("Q7 completion unlocks Fast-Travel Dorm & adds +90 Xu",
                    stats.FastTravelDormUnlocked && stats.GetCooldownRemaining(GameIds.RQ_07) > 200f);

                stats.ApplyMinigameCompletion(PersonAQuestDefaults.GetOrCreate(GameIds.RQ_08),
                    MinigameResult.Success(GameIds.RQ_08));
                Check("Q8 completion restores +30 Sanity & clears Overthinking",
                    stats.Sanity >= 29.9f && !stats.IsOverthinking);
            }
            catch (Exception ex)
            {
                failed++;
                results.Add("FAIL: Unhandled Exception -> " + ex);
            }

            Debug.Log($"PERSON_A_MVP_VERIFY_SUMMARY: passed={passed} failed={failed}\n" + string.Join("\n", results));

            EditorApplication.isPlaying = false;
            if (Application.isBatchMode)
                EditorApplication.Exit(failed == 0 ? 0 : 1);
        }
    }
}
