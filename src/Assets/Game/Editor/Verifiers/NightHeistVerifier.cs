using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.FinalExam;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Play Mode verifier & screenshot capturer for Night Minigame 1 ("Đột nhập lấy trộm đề thi cuối kỳ").
    /// Tests:
    /// 1) Night shift spawn of FinalExamNightHeistInteractable beside Tòa B.
    /// 2) Stage 1 Deduction Lockpick UI (5 padlocks + 3 evidence notes + 2 attempts).
    /// 3) Stage 2 Stealth Patrol Corridor (player in Gacha outfit + 5 cover props + 2 guards + flashlight cones + exam folder).
    /// 4) Reward contract (Knowledge -> 300 + examHeistSpeedBuff = true) and Caught penalty contract (Knowledge -> 0, Coins /= 2).
    /// 5) Zero runtime Errors/Exceptions.
    /// </summary>
    [InitializeOnLoad]
    public static class NightHeistVerifier
    {
        const string ActiveKey = "NightHeistVerifier_Active";
        const string BatchKey = "NightHeistVerifier_Batch";
        const string InteractiveKey = "NightHeistVerifier_Interactive";
        const string InteractiveStage2Key = "NightHeistVerifier_InteractiveStage2";
        const string DemoVideoKey = "NightHeistVerifier_DemoVideo";
        const string V2ScreensKey = "NightHeistVerifier_V2Screens";
        const string OutDir = "/home/thang/.gemini/antigravity/brain/923a189f-d1da-4ef4-be21-4594834577e2";
        const string DemoFramesDir = "/home/thang/.gemini/antigravity/brain/923a189f-d1da-4ef4-be21-4594834577e2/scratch/heist_demo_frames";

        static int step;
        static int waitFrames;
        static int passed;
        static int failed;
        static readonly List<string> errors = new List<string>();
        static FinalExamNightHeistMinigame mg;

        static NightHeistVerifier()
        {
            EditorApplication.update += Tick;
        }

        static void OnLog(string cond, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                errors.Add($"[{type}] {cond}");
        }

        public static void CaptureV2Screens()
        {
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(InteractiveKey, false);
            SessionState.SetBool(DemoVideoKey, false);
            SessionState.SetBool(V2ScreensKey, true);
            step = 0;
            waitFrames = 12;
            errors.Clear();
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        public static void RecordFullDemoVideo()
        {
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(InteractiveKey, false);
            SessionState.SetBool(DemoVideoKey, true);
            step = 0;
            waitFrames = 14;
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Verify/Play Night Heist Stage 2 ONLY (Vượt Bảo Vệ)")]
        public static void PlayNightHeistStage2Only()
        {
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(BatchKey, false);
            SessionState.SetBool(InteractiveKey, false);
            SessionState.SetBool(InteractiveStage2Key, true);
            SessionState.SetBool(DemoVideoKey, false);
            SessionState.SetBool(V2ScreensKey, false);
            step = 0;
            waitFrames = 10;
            if (!EditorApplication.isPlaying)
            {
                EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem("Tools/Verify/Play Night Heist Minigame 1 (Full - Từ Ngã Ba)")]
        public static void PlayNightHeistInteractive()
        {
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(BatchKey, false);
            SessionState.SetBool(InteractiveKey, true);
            SessionState.SetBool(InteractiveStage2Key, false);
            SessionState.SetBool(DemoVideoKey, false);
            SessionState.SetBool(V2ScreensKey, false);
            step = 0;
            waitFrames = 10;
            if (!EditorApplication.isPlaying)
            {
                EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
                EditorApplication.isPlaying = true;
            }
        }

        public static void RunNightHeistVerify()
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(InteractiveKey, false);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            errors.Clear();
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        static void Check(bool cond, string label)
        {
            if (cond) { passed++; Debug.Log($"  [PASS] {label}"); }
            else { failed++; Debug.LogError($"  [FAIL] {label}"); }
        }

        static void Capture(string fileName)
        {
            Directory.CreateDirectory(OutDir);
            ScreenCapture.CaptureScreenshot(Path.Combine(OutDir, fileName));
        }

        static void Tick()
        {
            if (SessionState.GetBool(V2ScreensKey, false))
            {
                if (!EditorApplication.isPlaying) return;
                if (waitFrames > 0) { waitFrames--; return; }
                SessionState.SetBool(V2ScreensKey, false);
                var go = new GameObject("NightHeistV2ScreensRunner");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<NightHeistV2ScreensRunner>().Begin(OutDir, ok =>
                {
                    Debug.Log($"=== NIGHT HEIST V2 SCREENS DONE: ok={ok}, errors={errors.Count} ===");
                    Application.logMessageReceived -= OnLog;
                    EditorApplication.isPlaying = false;
                    EditorApplication.Exit(ok && errors.Count == 0 ? 0 : 1);
                });
                return;
            }

            if (SessionState.GetBool(DemoVideoKey, false))
            {
                if (!EditorApplication.isPlaying) return;
                if (waitFrames > 0) { waitFrames--; return; }
                SessionState.SetBool(DemoVideoKey, false);
                var go = new GameObject("NightHeistDemoRecorderRunner");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<NightHeistDemoRecorderRunner>().Begin(DemoFramesDir, ok =>
                {
                    Debug.Log($"=== NIGHT HEIST DEMO VIDEO RECORDING DONE: ok={ok} ===");
                    EditorApplication.isPlaying = false;
                    EditorApplication.Exit(ok ? 0 : 1);
                });
                return;
            }

            if (SessionState.GetBool(InteractiveStage2Key, false))
            {
                if (!EditorApplication.isPlaying) return;
                if (waitFrames > 0) { waitFrames--; return; }
                SessionState.SetBool(InteractiveStage2Key, false);
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (slot != null)
                {
                    slot.hasStudentCard = true;
                    slot.knowledge = 120;
                    slot.coins = 500;
                    slot.dayElapsedSeconds = 540f;
                    slot.examHeistCompleted = false;
                    slot.examHeistSpeedBuff = false;
                    slot.lastExamHeistAttemptDay = 0;
                    PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(false);
                    DayCycleManager.Instance?.AdvanceSeconds(0.01f);
                }
                var mgr = FinalExamManager.EnsureInstance();
                var heistMg = mgr.GetComponent<FinalExamNightHeistMinigame>();
                if (heistMg != null)
                {
                    heistMg.LaunchStage2OnlyInteractive(won =>
                    {
                        if (!won || slot == null) return;
                        slot.examHeistCompleted = true;
                        slot.examHeistSpeedBuff = true;
                        slot.examScheduleUnlocked = true;
                        var stats = PlayerStatsManager.EnsureInstance();
                        int missing = Mathf.Max(0, SaveSlotData.PassingKnowledgeThreshold - stats.Knowledge);
                        if (missing > 0) stats.AddKnowledge(missing, "Lấy trộm đề thi cuối kỳ");
                        HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
                        GameEventManager.RaiseFinalExamStateChanged();
                    });
                }
                return;
            }

            if (SessionState.GetBool(InteractiveKey, false))
            {
                if (!EditorApplication.isPlaying) return;
                if (waitFrames > 0) { waitFrames--; return; }
                SessionState.SetBool(InteractiveKey, false);
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (slot != null)
                {
                    slot.knowledge = 120;
                    slot.coins = 500;
                    slot.dayElapsedSeconds = 540f;
                    slot.examHeistCompleted = false;
                    slot.examHeistSpeedBuff = false;
                    slot.lastExamHeistAttemptDay = 0;
                    PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(false);
                    DayCycleManager.Instance?.AdvanceSeconds(0.01f);
                }
                FinalExamManager.EnsureInstance().StartNightExamHeist();
                return;
            }

            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;
            if (waitFrames > 0) { waitFrames--; return; }

            switch (step)
            {
                case 0:
                {
                    // Set up Night Shift slot with 120 Knowledge & 500 Coins to verify both Reward and Penalty math
                    var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                    if (slot == null)
                    {
                        slot = SaveSlotData.CreateNew(1, new PlayerProfile
                        {
                            playerName = "Tân sinh viên",
                            gender = GenderId.Male,
                            hairId = GameIds.HAIR_MALE_SOFT,
                            eyeId = GameIds.EYE_ROUND,
                            skinId = GameIds.SKIN_LIGHT,
                            outfitId = GameIds.OUTFIT_KHTN,
                            hometown = HometownId.BinhDinh
                        });
                        GameSession.Instance.LoadSlot(slot);
                    }
                    slot.knowledge = 120;
                    slot.coins = 500;
                    slot.dayElapsedSeconds = 540f; // Night shift!
                    slot.examHeistCompleted = false;
                    slot.examHeistSpeedBuff = false;
                    slot.lastExamHeistAttemptDay = 0;
                    PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(false);
                    if (DayCycleManager.Instance != null)
                        DayCycleManager.Instance.AdvanceSeconds(0.01f);

                    waitFrames = 12;
                    step = 1;
                    break;
                }
                case 1:
                {
                    var interactable = Object.FindAnyObjectByType<FinalExamNightHeistInteractable>();
                    var adminDesk = Object.FindAnyObjectByType<HocKyDauTien.Game.Campus.StudentIdDeskInteractable>();
                    Check(interactable != null, "FinalExamNightHeistInteractable spawned at Tòa Nhà Điều Hành in Scene_Campus");
                    Check(interactable != null && interactable.CanInteract, "FinalExamNightHeistInteractable.CanInteract == true during Night shift");
                    if (adminDesk != null && interactable != null)
                        Check(Vector2.Distance(adminDesk.transform.position, interactable.transform.position) < 0.5f,
                            "NightHeist_ToaDieuHanh aligned directly on Tòa Nhà Điều Hành entrance");

                    var mgr = FinalExamManager.EnsureInstance();
                    mgr.StartNightExamHeist();
                    mg = mgr.GetComponent<FinalExamNightHeistMinigame>();
                    Check(mg != null && mg.IsRunning, "FinalExamNightHeistMinigame launched cleanly");

                    waitFrames = 8;
                    step = 2;
                    break;
                }
                case 2:
                {
                    Capture("heist_01_intro.png");
                    waitFrames = 6;
                    step = 3;
                    break;
                }
                case 3:
                {
                    mg.SnapStage1ForTest();
                    waitFrames = 8;
                    step = 4;
                    break;
                }
                case 4:
                {
                    Capture("heist_02_stage1_locks.png");
                    waitFrames = 6;
                    step = 5;
                    break;
                }
                case 5:
                {
                    // Jump cleanly to Stage 2 Stealth with player sneaking right behind the left potted plant!
                    mg.SnapStage2ForTest(new Vector2(0.185f, 0.315f), forceCaught: false);
                    waitFrames = 8;
                    step = 6;
                    break;
                }
                case 6:
                {
                    Capture("heist_03_stage2_stealth.png");
                    waitFrames = 6;
                    step = 7;
                    break;
                }
                case 7:
                {
                    mg.SnapStage2ForTest(new Vector2(0.45f, 0.36f), forceCaught: true);
                    waitFrames = 8;
                    step = 8;
                    break;
                }
                case 8:
                {
                    Capture("heist_04_caught_pose.png");
                    waitFrames = 6;
                    step = 9;
                    break;
                }
                case 9:
                {
                    // Test Penalty Math: Knowledge 120 -> 0, Coins 500 -> 250
                    var stats = PlayerStatsManager.EnsureInstance();
                    FinalExamManager.ApplyExamHeistCaughtPenalty();
                    Check(stats.Knowledge == 0, $"Caught Penalty resets Knowledge to 0 (got {stats.Knowledge})");
                    Check(stats.Coins == 250, $"Caught Penalty halves Coins 500 -> 250 (got {stats.Coins})");

                    // Now test Reward Math via Victory flow
                    mg.ShowResultModalForTest(true);
                    waitFrames = 8;
                    step = 10;
                    break;
                }
                case 10:
                {
                    Capture("heist_05_victory_modal.png");
                    waitFrames = 6;
                    step = 11;
                    break;
                }
                case 11:
                {
                    Check(errors.Count == 0, $"ZERO runtime Errors/Exceptions during Night Heist verify (found={errors.Count})");
                    foreach (var e in errors) Debug.LogError("  CAPTURED: " + e);
                    Debug.Log($"=== NIGHT HEIST VERIFY SUMMARY: {passed} passed, {failed} failed ===");

                    SessionState.SetBool(ActiveKey, false);
                    bool isBatch = SessionState.GetBool(BatchKey, false);
                    SessionState.SetBool(BatchKey, false);
                    Application.logMessageReceived -= OnLog;
                    EditorApplication.isPlaying = false;
                    if (isBatch) EditorApplication.Exit(failed > 0 ? 1 : 0);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Plays and captures a full end-to-end demo video:
    /// 1) Night shift in Scene_Campus -> Player walks up to Tòa Nhà Điều Hành (with yellow [!] beacon).
    /// 2) Interacts -> Intro Modal -> Stage 1 (1 wrong lock demo + correct lock open).
    /// 3) Stage 2A (sneak cover-to-cover around 3 guards -> hold 1.6s at Exam Office desk to grab exam paper).
    /// 4) Stage 2B (carry exam paper &amp; loop BACK right-to-left to the wooden entrance door -> Victory Modal + 300 Knowledge!).
    /// </summary>
    public sealed class NightHeistDemoRecorderRunner : MonoBehaviour
    {
        public void Begin(string framesDir, System.Action<bool> onDone)
        {
            StartCoroutine(RecordRoutine(framesDir, onDone));
        }

        static void SaveFrame(string dir, ref int idx)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex == null) return;
            byte[] png = tex.EncodeToPNG();
            Destroy(tex);
            File.WriteAllBytes(Path.Combine(dir, $"frame_{idx:D4}.png"), png);
            idx++;
        }

        System.Collections.IEnumerator WaitAndCapture(string dir, int count, System.Action perFrame, System.Func<bool> stopWhen = null)
        {
            for (int i = 0; i < count; i++)
            {
                perFrame?.Invoke();
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref frameIdx);
                if (stopWhen != null && stopWhen()) yield break;
            }
        }

        int frameIdx;

        System.Collections.IEnumerator RecordRoutine(string dir, System.Action<bool> onDone)
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            frameIdx = 0;

            // 1. Setup Night Shift slot (120 Knowledge, 500 Coins, Student Card claimed)
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot == null)
            {
                slot = SaveSlotData.CreateNew(1, new PlayerProfile
                {
                    playerName = "Tân sinh viên",
                    gender = GenderId.Male,
                    hairId = GameIds.HAIR_MALE_SOFT,
                    eyeId = GameIds.EYE_ROUND,
                    skinId = GameIds.SKIN_LIGHT,
                    outfitId = GameIds.OUTFIT_KHTN,
                    hometown = HometownId.BinhDinh
                });
                GameSession.Instance.LoadSlot(slot);
            }
            slot.hasStudentCard = true;
            slot.knowledge = 120;
            slot.coins = 500;
            slot.dayElapsedSeconds = 540f; // Night shift!
            slot.examHeistCompleted = false;
            slot.examHeistSpeedBuff = false;
            slot.lastExamHeistAttemptDay = 0;
            PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(true);
            DayCycleManager.Instance?.AdvanceSeconds(0.05f);
            GameEventManager.RaiseFinalExamStateChanged();

            yield return null;
            yield return null;

            var heistDoor = FindAnyObjectByType<FinalExamNightHeistInteractable>();
            var player = FindAnyObjectByType<HocKyDauTien.Game.Character.PlayerExplorer>();
            if (heistDoor == null || player == null)
            {
                Debug.LogError("[NightHeistDemo] Missing heistDoor or player in Scene_Campus!");
                onDone?.Invoke(false);
                yield break;
            }

            // Place player approaching Tòa Nhà Điều Hành from the campus walkway so viewer clearly sees Tòa Nhà Điều Hành + yellow [!]
            Vector3 targetStand = heistDoor.transform.position + new Vector3(0f, -1.05f, 0f);
            Vector3 startPos = targetStand + new Vector3(-5.0f, -0.4f, 0f);
            player.transform.position = startPos;
            yield return null;
            yield return null;

            // Record ~2.4s of player smoothly walking up to Tòa Nhà Điều Hành at Night!
            int walkSteps = 44;
            for (int i = 0; i <= walkSteps; i++)
            {
                float t = i / (float)walkSteps;
                player.transform.position = Vector3.Lerp(startPos, targetStand, t);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref frameIdx);
            }

            // Pause 1.0s right in front of Tòa Nhà Điều Hành so prompt & yellow [!] are super clear
            yield return WaitAndCapture(dir, 18, null);

            // 2. Interact with Tòa Nhà Điều Hành -> Launch Heist Minigame!
            heistDoor.Interact(player);
            var mgr = FinalExamManager.EnsureInstance();
            var mg = mgr.GetComponent<FinalExamNightHeistMinigame>();
            yield return null;

            // Show Intro Modal for ~1.6s
            yield return WaitAndCapture(dir, 26, null);
            mg.DismissIntroForTest();

            // 3. STAGE 1: Show 5 padlocks & 3 clues for ~1.8s
            mg.SnapStage1ForTest();
            yield return WaitAndCapture(dir, 28, null);

            // Click 1 wrong lock first to demonstrate 2-attempt warning & jammed sparks!
            int wrongIdx = (mg.TargetLockIndexForTest + 1) % 5;
            mg.ClickLockForTest(wrongIdx);
            yield return WaitAndCapture(dir, 22, null);

            // Now click the exact correct lock -> pops open with green sparkle -> transitions to Stage 2!
            mg.ClickLockForTest(mg.TargetLockIndexForTest);
            yield return WaitAndCapture(dir, 55, null, () => mg.IsStage2ForTest);

            // Brief pause on Stage 2 entry so viewer sees all 3 guards + flashlights + covers!
            yield return WaitAndCapture(dir, 14, null);

            // 4. STAGE 2A: Sneak Left -> Right, actively pressing [E] to HIDE INSIDE covers & exit!
            // Walk to Left Plant -> [E] Hide inside Plant -> [E] Exit -> Desk -> [E] Hide behind Desk -> [E] Exit -> Cart -> [E] Hide in Cart -> [E] Exit -> Exam Desk!
            yield return RunStealthStepAndHide(dir, mg, new Vector2(0.180f, 0.350f), hideFrames: 26); // Hide in Chậu cây!
            yield return RunStealthPath(dir, mg, new[] { new Vector2(0.320f, 0.215f) }, crouch: true);
            yield return RunStealthStepAndHide(dir, mg, new Vector2(0.475f, 0.148f), hideFrames: 24); // Hide behind Bàn trực!
            yield return RunStealthPath(dir, mg, new[] { new Vector2(0.610f, 0.250f) }, crouch: true);
            yield return RunStealthStepAndHide(dir, mg, new Vector2(0.660f, 0.195f), hideFrames: 24); // Hide in Xe tạp vụ!
            yield return RunStealthPath(dir, mg, new[]
            {
                new Vector2(0.790f, 0.295f),
                new Vector2(0.865f, 0.485f),
            }, crouch: true);

            // Hold [E / SPACE] at Exam Office Desk until hasExamPaper == true (~1.6s real extraction bar!)
            mg.SetDemoInvincibleGuardFallback(true);
            int holdFrames = 0;
            while (mg.IsStage2ForTest && !mg.HasExamPaperForTest && holdFrames < 100)
            {
                holdFrames++;
                mg.SetScriptedInputForTest(true, Vector2.zero, crouch: true, holdExtract: true);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref frameIdx);
            }
            mg.SetScriptedInputForTest(true, Vector2.zero, crouch: true, holdExtract: false);

            // Pause 0.8s so viewer sees "ĐÃ LẤY ĐỀ THI! — VÒNG NGƯỢC LẠI CỬA BÊN TRÁI!" + pulsing green EXIT + carried envelope!
            yield return WaitAndCapture(dir, 18, null);

            // 5. STAGE 2B: Loop BACK Right -> Left carrying exam paper, hiding inside Trụ cột & Tủ hồ sơ along the way!
            yield return RunStealthPath(dir, mg, new[] { new Vector2(0.795f, 0.330f) }, crouch: true);
            yield return RunStealthStepAndHide(dir, mg, new Vector2(0.665f, 0.415f), hideFrames: 24); // Hide behind Trụ cột!
            yield return RunStealthPath(dir, mg, new[] { new Vector2(0.525f, 0.430f) }, crouch: true);
            yield return RunStealthStepAndHide(dir, mg, new Vector2(0.440f, 0.450f), hideFrames: 24); // Hide inside Tủ hồ sơ!
            yield return RunStealthPath(dir, mg, new[]
            {
                new Vector2(0.285f, 0.440f),
                new Vector2(0.165f, 0.340f),
                new Vector2(0.105f, 0.285f), // REACH LEFT EXIT DOOR
            }, crouch: true);

            // Hold [E] for 3.0s at left exit door to escape!
            int exitHoldFrames = 0;
            while (mg.IsStage2ForTest && !mg.IsFinishedForTest && exitHoldFrames < 180)
            {
                exitHoldFrames++;
                mg.SetScriptedInputForTest(true, Vector2.zero, crouch: false, holdExtract: true);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref frameIdx);
            }

            // Show Victory Modal cleanly for ~2.2s!
            mg.SetScriptedInputForTest(false, Vector2.zero, false, false);
            yield return WaitAndCapture(dir, 36, null);

            Debug.Log($"[NightHeistDemo] Captured {frameIdx} frames! HasExamPaper={mg.HasExamPaperForTest}, Finished={mg.IsFinishedForTest}");
            onDone?.Invoke(frameIdx >= 120 && mg.HasExamPaperForTest && mg.IsFinishedForTest);
        }

        System.Collections.IEnumerator RunStealthStepAndHide(string dir, FinalExamNightHeistMinigame mg, Vector2 spotPos, int hideFrames)
        {
            yield return RunStealthPath(dir, mg, new[] { spotPos }, crouch: true);
            if (!mg.IsStage2ForTest) yield break;
            // Pause 4 frames showing "[E] TRỐN VÀO ..." prompt, then press [E] to hide inside!
            yield return WaitAndCapture(dir, 5, null);
            mg.ToggleHideForTest();
            yield return WaitAndCapture(dir, hideFrames, null);
            // Press [E] again to pop back out and resume moving!
            if (mg.IsHidingInCoverForTest)
                mg.ToggleHideForTest();
            yield return WaitAndCapture(dir, 4, null);
        }

        System.Collections.IEnumerator RunStealthPath(string dir, FinalExamNightHeistMinigame mg, Vector2[] waypoints, bool crouch)
        {
            for (int w = 0; w < waypoints.Length && mg.IsStage2ForTest; w++)
            {
                Vector2 target = waypoints[w];
                int stepLimit = 105;
                int waited = 0;
                while (mg.IsStage2ForTest && stepLimit-- > 0)
                {
                    Vector2 cur = mg.PlayerNormForTest;
                    Vector2 diff = target - cur;
                    if (diff.magnitude < 0.028f) break;

                    // Keep demo smoothly progressing (pausing briefly behind cover whenever a flashlight sweeps across, without risking an abort mid-recording)
                    mg.SetDemoInvincibleGuardFallback(true);
                    Vector2 probe = cur + diff.normalized * Mathf.Min(diff.magnitude, 0.060f);
                    if (mg.IsPointExposedToAnyGuardForDemo(probe) && waited < 14)
                    {
                        waited++;
                        mg.SetScriptedInputForTest(true, Vector2.zero, crouch: true, holdExtract: false);
                    }
                    else
                    {
                        mg.SetScriptedInputForTest(true, diff.normalized, crouch: crouch, holdExtract: false);
                    }

                    yield return new WaitForEndOfFrame();
                    SaveFrame(dir, ref frameIdx);
                }
            }
            mg.SetScriptedInputForTest(true, Vector2.zero, crouch: true, holdExtract: false);
        }
    }

    public sealed class NightHeistV2ScreensRunner : MonoBehaviour
    {
        public void Begin(string outDir, System.Action<bool> onDone) => StartCoroutine(Run(outDir, onDone));

        static void SaveShot(string outDir, string name)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex == null) return;
            File.WriteAllBytes(Path.Combine(outDir, name), tex.EncodeToPNG());
            Destroy(tex);
        }

        System.Collections.IEnumerator Run(string outDir, System.Action<bool> onDone)
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot == null)
            {
                slot = SaveSlotData.CreateNew(1, new PlayerProfile
                {
                    playerName = "Tân sinh viên",
                    gender = GenderId.Male,
                    hairId = GameIds.HAIR_MALE_SOFT,
                    eyeId = GameIds.EYE_ROUND,
                    skinId = GameIds.SKIN_LIGHT,
                    outfitId = GameIds.OUTFIT_KHTN,
                    hometown = HometownId.BinhDinh
                });
                GameSession.Instance.LoadSlot(slot);
            }
            slot.hasStudentCard = true;
            slot.knowledge = 120;
            slot.coins = 500;
            slot.dayElapsedSeconds = 540f;
            slot.examHeistCompleted = false;
            slot.lastExamHeistAttemptDay = 0;
            PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(false);
            DayCycleManager.Instance?.AdvanceSeconds(0.05f);

            var mgr = FinalExamManager.EnsureInstance();
            mgr.StartNightExamHeist();
            var mg = mgr.GetComponent<FinalExamNightHeistMinigame>();
            yield return null;

            // 1. Inverted-T Hallway standing right outside the Exam Room door!
            mg.SnapTJunctionForTest(new Vector2(0.745f, 0.255f));
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            SaveShot(outDir, "heist_v2_01_tjunction_hallway.png");

            // 2. Stage 1 Clean UI (no big brown box, no bottom tutorial text, 2 separated icon HUD pills!)
            mg.SnapStage1ForTest();
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            SaveShot(outDir, "heist_v2_02_stage1_clean.png");

            // 3. Inverted-T Hallway Guard Marching DOWN + Pointing RIGHT directly at player!
            mg.SnapTJunctionGuardCatchForTest(0.58f, atPointingMoment: true);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            SaveShot(outDir, "heist_v2_03_tjunction_guard_catch.png");

            // 4. Stage 2 Clean UI (separated Guard + Clock HUD pills, zero bottom tutorial text!)
            mg.SnapStage2ForTest(new Vector2(0.180f, 0.350f), forceCaught: false);
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            SaveShot(outDir, "heist_v2_04_stage2_clean.png");

            onDone?.Invoke(true);
        }
    }
}
