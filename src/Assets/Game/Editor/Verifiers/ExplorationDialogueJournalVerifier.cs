using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Journal;
using HocKyDauTien.Game.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Headless Play Mode verifier for Step 3 (Exploration, Interaction, Dialogue/Relationships & Memory Journal).
    /// </summary>
    [InitializeOnLoad]
    public static class ExplorationDialogueJournalVerifier
    {
        const string ActiveKey = "Step3Verify_Active";
        const string OutDirKey = "Step3Verify_OutDir";
        const string SaveRootKey = "Step3Verify_SaveRoot";
        const string BatchKey = "Step3Verify_Batch";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int stage;
        static int waitFrames;

        static PlayerExplorer player;
        static InteractionDetector detector;
        static DialogueRunner dialogue;
        static MemoryJournalUI journal;
        static MemoryToastUI toast;

        static ExplorationDialogueJournalVerifier()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("Học Kỳ Đầu Tiên/05 - Verify Exploration, Dialogue & Journal (Play Mode)")]
        public static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("STEP3_VERIFY_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Path.GetTempPath(), "hkdt-step3-verify");
            Directory.CreateDirectory(outDir);

            string tempSaveRoot = Path.Combine(outDir, "TestSaves");
            if (Directory.Exists(tempSaveRoot)) Directory.Delete(tempSaveRoot, true);
            Directory.CreateDirectory(tempSaveRoot);

            if (!File.Exists(CharacterCreateSceneBuilder.PlaygroundScenePath))
                CharacterCreateSceneBuilder.BuildAll();

            EditorSceneManager.OpenScene(CharacterCreateSceneBuilder.PlaygroundScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(OutDirKey, outDir);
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
                        SetupSessionAndFindComponents();
                        stage = 1;
                        waitFrames = 4;
                        break;

                    case 1:
                        VerifyWorldAndInteractionPrompt();
                        CaptureScreenshot("01-playground-world-npcs.png", 1440, 900);
                        stage = 2;
                        waitFrames = 3;
                        break;

                    case 2:
                        VerifyDialogueTypewriterAndCancel();
                        stage = 3;
                        waitFrames = 3;
                        break;

                    case 3:
                        StartVyDialogueToChoiceNode();
                        CaptureScreenshot("02-dialogue-vy-choices.png", 1440, 900);
                        stage = 4;
                        waitFrames = 3;
                        break;

                    case 4:
                        CompleteVyChoiceAndVerifyIdempotency();
                        stage = 5;
                        waitFrames = 3;
                        break;

                    case 5:
                        OpenJournalMemoriesAndVerifyNewBadge();
                        CaptureScreenshot("03-journal-memories-tab.png", 1440, 900);
                        stage = 6;
                        waitFrames = 3;
                        break;

                    case 6:
                        journal.SwitchTab(1);
                        Canvas.ForceUpdateCanvases();
                        CaptureScreenshot("04-journal-friends-tab.png", 1440, 900);
                        CaptureScreenshot("05-journal-1280x720.png", 1280, 720);
                        VerifySlotIsolationAndClose();
                        stage = 7;
                        waitFrames = 2;
                        break;

                    case 7:
                        Finish();
                        break;
                }
            }
            catch (Exception ex)
            {
                failed++;
                log.Add($"  [FAIL] Unhandled exception at stage {stage}: {ex}");
                Finish();
            }
        }

        static void SetupSessionAndFindComponents()
        {
            SaveSlotManager.SetCustomSaveRootForTesting(SessionState.GetString(SaveRootKey, ""));
            var session = GameSession.Instance;
            session.ResetForTesting();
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
            SaveSlotManager.SaveSlot(slot1);
            session.LoadSlot(slot1);
            InputContextManager.ResetToExploration();

            player = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            detector = UnityEngine.Object.FindAnyObjectByType<InteractionDetector>();
            dialogue = UnityEngine.Object.FindAnyObjectByType<DialogueRunner>();
            journal = UnityEngine.Object.FindAnyObjectByType<MemoryJournalUI>();
            toast = UnityEngine.Object.FindAnyObjectByType<MemoryToastUI>();

            Assert(player != null && detector != null, "PlayerExplorer & InteractionDetector present in GamePlayground");
            Assert(dialogue != null && journal != null && toast != null, "DialogueRunner, MemoryJournalUI & MemoryToastUI present");

            var cat = journal != null ? journal.Catalog : null;
            Assert(cat != null && cat.memories.Count == 9, $"MemoryCatalog has exact 9 memories (count={cat?.memories.Count ?? 0})");
            Assert(cat != null && cat.npcs.Count == 2 && cat.FindNpc(GameIds.NPC_01)?.displayName == "Vy" && cat.FindNpc(GameIds.NPC_02)?.displayName == "Anh Tuấn",
                "MemoryCatalog has exact 2 main NPCs (Vy & Anh Tuấn)");
            Assert(cat != null && cat.FindNpc(GameIds.NPC_01)?.portrait != null && cat.FindNpc(GameIds.NPC_02)?.portrait != null,
                "Both Vy and Anh Tuấn portraits are assigned");
        }

        static void VerifyWorldAndInteractionPrompt()
        {
            // Move player beside NPC_Vy (-2.1, 0.8) so both Vy and player are clearly visible and Vy is prioritized
            player.transform.position = new Vector3(-0.95f, 0.45f, 0f);
            detector.RefreshRegistry();
            var best = detector.FindBestTarget();
            Assert(best != null && best.InteractableId == GameIds.NPC_01, $"InteractionDetector prioritizes NPC-01 Vy near Vy (got={best?.InteractableId ?? "null"})");
        }

        static void VerifyDialogueTypewriterAndCancel()
        {
            bool triggered = detector.TriggerCurrentTarget();
            Assert(triggered && dialogue.IsRunning, "TriggerCurrentTarget launches Vy dialogue");
            Assert(InputContextManager.Current == InputContext.Dialogue && !InputContextManager.CanMove,
                "Dialogue locks InputContext to Dialogue (movement disabled)");
            Assert(dialogue.IsTyping, "Dialogue starts in typewriter state");

            string startId = dialogue.CurrentNode?.id;
            dialogue.AdvanceOrCompleteTyping(); // 1st press completes line
            Assert(!dialogue.IsTyping && dialogue.CurrentNode?.id == startId,
                "1st Advance completes typing current line without skipping node");

            dialogue.AdvanceOrCompleteTyping(); // 2nd press moves to choice node
            Assert(dialogue.CurrentNode?.id == "ask_feeling", "2nd Advance moves to choice node ask_feeling");

            // Cancel mid-dialogue: MUST NOT grant MEM-02 or relationship
            dialogue.CancelDialogue();
            var slot = GameSession.Instance.CurrentSlot;
            Assert(!dialogue.IsRunning && InputContextManager.Current == InputContext.Exploration,
                "Cancelling dialogue restores Exploration context");
            Assert(!slot.unlockedMemories.Contains(GameIds.MEM_02) && slot.GetRelationshipLevel(GameIds.NPC_01) == 0,
                "Cancelling mid-dialogue grants NO memory and NO relationship");
        }

        static void StartVyDialogueToChoiceNode()
        {
            detector.TriggerCurrentTarget();
            dialogue.AdvanceOrCompleteTyping(); // finish start typing
            dialogue.AdvanceOrCompleteTyping(); // move to ask_feeling
            dialogue.AdvanceOrCompleteTyping(); // finish ask_feeling typing so 3 choices appear
            Canvas.ForceUpdateCanvases();
        }

        static void CompleteVyChoiceAndVerifyIdempotency()
        {
            // Pick choice 0 (care -> +1 relationship NPC-01 via REL_NPC01_Q02)
            dialogue.SelectChoice(0);
            dialogue.AdvanceOrCompleteTyping(); // finish reply_care typing
            dialogue.AdvanceOrCompleteTyping(); // finish dialogue -> commit effects!

            var slot = GameSession.Instance.CurrentSlot;
            Assert(!dialogue.IsRunning && InputContextManager.Current == InputContext.Exploration,
                "Completing dialogue returns to Exploration");
            Assert(slot.GetRelationshipLevel(GameIds.NPC_01) == 1,
                $"Completing Vy caring choice raises NPC-01 relationship to 1 (got={slot.GetRelationshipLevel(GameIds.NPC_01)})");
            Assert(slot.unlockedMemories.Contains(GameIds.MEM_02) && slot.unlockedMemories.Count == 1,
                "Completing Vy dialogue unlocks MEM-02 exactly once");
            Assert(toast.IsShowing, "MemoryToastUI displays when unlocking a new memory");

            // Re-run Vy dialogue & pick same caring choice -> MUST NOT increment relationship to 2 or duplicate MEM-02
            detector.TriggerCurrentTarget();
            dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping();
            dialogue.SelectChoice(0);
            dialogue.AdvanceOrCompleteTyping();
            dialogue.AdvanceOrCompleteTyping();

            // Reload from disk to verify persistence + idempotency
            var reloaded = SaveSlotManager.InspectSlot(1);
            Assert(reloaded.status == SaveSlotStatus.Valid && reloaded.data.GetRelationshipLevel(GameIds.NPC_01) == 1,
                "Re-running dialogue & reloading from disk keeps NPC-01 relationship at 1 (idempotent)");
            Assert(reloaded.data.unlockedMemories.Count == 1 && reloaded.data.unlockedMemories[0] == GameIds.MEM_02,
                "Reloaded slot retains MEM-02 without duplication");
        }

        static void OpenJournalMemoriesAndVerifyNewBadge()
        {
            toast.Hide();
            journal.Open(0);
            Assert(journal.IsOpen && InputContextManager.Current == InputContext.Journal && !InputContextManager.CanMove,
                "Opening MemoryJournalUI switches context to Journal and blocks movement");

            var slot = GameSession.Instance.CurrentSlot;
            Assert(!slot.seenMemories.Contains(GameIds.MEM_02), "MEM-02 starts unseen (New badge active) before selection");
            journal.SelectMemory(GameIds.MEM_02);
            Assert(slot.seenMemories.Contains(GameIds.MEM_02), "Selecting MEM-02 marks it seen and clears New badge");
            Canvas.ForceUpdateCanvases();
        }

        static void VerifySlotIsolationAndClose()
        {
            // Switch active session to a clean Slot 2 (Quang Ngai) and verify Journal reflects Slot 2 only
            var slot2 = SaveSlotData.CreateNew(2, new PlayerProfile
            {
                playerName = "Trần Ngọc Thảo",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_LONG,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_RED_POLO,
                hometown = HometownId.QuangNgai
            });
            GameSession.Instance.LoadSlot(slot2);
            journal.RefreshView();

            Assert(GameSession.Instance.CurrentSlot.unlockedMemories.Count == 0
                && GameSession.Instance.CurrentSlot.GetRelationshipLevel(GameIds.NPC_01) == 0,
                "Switching to clean Slot 2 shows 0 memories & 0 relationship (no bleed from Slot 1)");

            journal.Close();
            Assert(!journal.IsOpen && InputContextManager.Current == InputContext.Exploration && InputContextManager.CanMove,
                "Closing MemoryJournalUI restores Exploration context");
        }

        static void CaptureScreenshot(string filename, int width, int height)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;

            // Temporarily render UI canvas in ScreenSpaceCamera so screenshots capture both world + Cozy Wood UI!
            var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
            RenderMode prevMode = canvas != null ? canvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera prevWorldCam = canvas != null ? canvas.worldCamera : null;
            float prevPlane = canvas != null ? canvas.planeDistance : 100f;

            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                Canvas.ForceUpdateCanvases();
            }

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(SessionState.GetString(OutDirKey, ""), filename), tex.EncodeToPNG());

            if (canvas != null)
            {
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevWorldCam;
                canvas.planeDistance = prevPlane;
            }
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }

        static void Finish()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SessionState.SetBool(ActiveKey, false);
            SaveSlotManager.SetCustomSaveRootForTesting(null);
            InputContextManager.ResetToExploration();

            Debug.Log($"STEP3_VERIFY_SUMMARY: passed={passed} failed={failed}");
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
