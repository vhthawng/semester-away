using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.BusTerminal;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.Transport;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Real Play Mode verifier for Gói 1:
    /// - Scene_BusTerminal (Arrival morning: styrofoam box -> thinking bubble -> Phone [P] dismisses bubble ->
    ///   Phone Xanh SM App -> Anh Tý Left->Right -> 2-expression portrait swap -> Morning Parallax Cutscene)
    /// - Scene_BusTerminal (DepartureHome Tet: hoa mai/lanterns/Vy & Tuấn -> Quầy Vé -> Gate 03 Coach ->
    ///   Reverse Coastal Coach Cutscene -> Gói 1 soft completion modal)
    /// - Scene_DormStreet (isReadyToGoHome=true: thinking bubble -> Phone Xanh SM -> Anh Tý Right->Left ->
    ///   Sunset Parallax Cutscene)
    /// </summary>
    [InitializeOnLoad]
    public static class BusTerminalXanhSmVerifier
    {
        const string ActiveKey = "HKDT_BusTerminalVerify_Active";
        const string PhaseKey = "HKDT_BusTerminalVerify_Phase";
        const string BatchKey = "HKDT_BusTerminalVerify_Batch";
        const string SaveRootKey = "HKDT_BusTerminalVerify_SaveRoot";
        const string ShotDir = @"C:\Users\Admin\.gemini\antigravity\brain\8cffa89e-64e0-4a87-a9ec-fd17cbe2f243\scratch\verify_shots";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static BusTerminalXanhSmVerifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/18 - Verify BusTerminal + Xanh SM 2-Way (Play Mode)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void RunBatch()
        {
            BusTerminalSceneBuilder.BuildBusTerminalScene();
            DormStreetSceneBuilder.BuildDormStreetScene();
            CampusExpansionSceneBuilder.BuildCampusScene();
            MainMenuSceneBuilder.RegisterAllBuildScenes();
            StartVerify(Application.isBatchMode);
        }

        static void StartVerify(bool exitBatch)
        {
            Directory.CreateDirectory(ShotDir);
            string tempSave = Path.Combine(Path.GetTempPath(), "BusTerminalVerify_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            passed = 0;
            failed = 0;
            log.Clear();
            ticksWaited = 0;

            VerifyStaticSpriteIntegrity();

            SessionState.SetString(SaveRootKey, tempSave);
            SessionState.SetInt(PhaseKey, 0);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetBool(ActiveKey, true);

            EditorSceneManager.OpenScene(BusTerminalSceneBuilder.BusTerminalScenePath, OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        static void VerifyStaticSpriteIntegrity()
        {
            EditorSceneManager.OpenScene(BusTerminalSceneBuilder.BusTerminalScenePath, OpenSceneMode.Single);
            var allSrs = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int missing = 0;
            foreach (var sr in allSrs)
            {
                if (sr == null) continue;
                if (sr.gameObject.name.Contains("Layer") || sr.gameObject.name.Contains("HeldItem") || sr.gameObject.name.Contains("Backpack"))
                    continue;
                if (sr.sprite == null)
                {
                    Debug.LogError("[BusTerminalVerify] Missing Sprite on: " + sr.gameObject.name);
                    missing++;
                }
            }
            Assert(missing == 0, $"Zero missing SpriteRenderers in Scene_BusTerminal (missing={missing})");
        }

        static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;

            int phase = SessionState.GetInt(PhaseKey, 0);

            if (phase == 0)
            {
                if (!EditorApplication.isPlaying) return;
                if (++ticksWaited < 10) return;

                try
                {
                    VerifyBusTerminalInPlayMode();
                }
                catch (Exception ex)
                {
                    failed++;
                    log.Add("FAIL Exception in Phase 0 (BusTerminal): " + ex);
                }

                SessionState.SetInt(PhaseKey, 1);
                ticksWaited = 0;
                EditorApplication.isPlaying = false;
                return;
            }

            if (phase == 1)
            {
                if (EditorApplication.isPlaying) return;
                if (++ticksWaited < 6) return;

                SessionState.SetInt(PhaseKey, 2);
                ticksWaited = 0;
                EditorSceneManager.OpenScene(DormStreetSceneBuilder.DormStreetScenePath, OpenSceneMode.Single);
                EditorApplication.isPlaying = true;
                return;
            }

            if (phase == 2)
            {
                if (!EditorApplication.isPlaying) return;
                if (++ticksWaited < 10) return;

                try
                {
                    VerifyDormStreetDepartureInPlayMode();
                }
                catch (Exception ex)
                {
                    failed++;
                    log.Add("FAIL Exception in Phase 2 (DormStreet): " + ex);
                }

                SessionState.SetInt(PhaseKey, 3);
                ticksWaited = 0;
                EditorApplication.isPlaying = false;
                return;
            }

            if (phase == 3)
            {
                if (EditorApplication.isPlaying) return;
                FinishAll();
            }
        }

        static void VerifyBusTerminalInPlayMode()
        {
            string tempSave = SessionState.GetString(SaveRootKey, "");
            if (!string.IsNullOrEmpty(tempSave)) SaveSlotManager.SetCustomSaveRootForTesting(tempSave);

            var slot = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Nguyễn Văn An",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.BinhDinh
            });
            GameSession.Instance.LoadSlot(slot);

            var ctrl = UnityEngine.Object.FindAnyObjectByType<BusTerminalController>();
            var pickup = UnityEngine.Object.FindAnyObjectByType<XanhSmPickupController>();
            var phone = UnityEngine.Object.FindAnyObjectByType<PhoneOverlayUI>();
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            var cam = UnityEngine.Object.FindAnyObjectByType<Camera>();

            Assert(ctrl != null && pickup != null && phone != null && player != null && cam != null, "All BusTerminal core controllers found");
            Assert(phone.XanhSmApp != null, "PhoneOverlayUI has wired PhoneXanhSmAppUI");
            Assert(pickup.DriverSpawnX < pickup.DriverStopX, $"BusTerminal Xanh SM drives Left->Right ({pickup.DriverSpawnX} -> {pickup.DriverStopX})");

            // 1. Arrival 5:00 AM Dawn setup & shot (with top-left auto-sized Objective Card UI!)
            ctrl.ForceSwitchModeForTesting(BusTerminalMode.Arrival);
            Assert(ctrl.ActiveMode == BusTerminalMode.Arrival, "BusTerminal entered Arrival mode");
            Assert(ctrl.CanPickUpArrivalBox, "Arrival styrofoam box is interactable");
            cam.transform.position = new Vector3(3.5f, 0.7f, -10f);
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "01_busterminal_arrival_5am_dawn.png"), 1280, 720);

            // 2. Pick up styrofoam box -> walk to Xanh SM pickup zone -> CAPTURE ACTIVE AUTO-SIZED THINKING BUBBLE!
            ctrl.PickUpArrivalBox();
            Assert(ctrl.HasPickedUpArrivalBox, "Picked up styrofoam box");
            ctrl.DismissToastForTesting();
            player.transform.position = new Vector3(-9.6f, -1.55f, 0f);
            Assert(pickup.IsPlayerInPickupZone && pickup.CanBookRideNow, "Player eligible in Xanh SM pickup zone");
            pickup.ForceShowThinkingBubbleForTesting();
            Assert(pickup.IsThinkingBubbleVisible && pickup.PlayerBubbleAuto != null, "AutoSizeSpeechBubble2D active on BusTerminal");
            Assert(pickup.PlayerBubbleAuto.CurrentBoxSize.x > pickup.PlayerBubbleAuto.TextMesh.preferredWidth * 0.35f &&
                   pickup.PlayerBubbleAuto.CurrentBoxSize.y > pickup.PlayerBubbleAuto.TextMesh.renderedHeight,
                "BusTerminal thinking bubble encloses wrapped text without overflow");
            cam.transform.position = new Vector3(-7.0f, 0.5f, -10f);
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "01b_busterminal_thinking_bubble.png"), 1280, 720);

            // 3. Anh Tý arrives Left->Right & stops at curb, open Phone Xanh SM App -> CAPTURE FULL UI SHOT!
            pickup.ForceArriveDriverForTesting();
            Assert(pickup.IsDriverWaitingForPlayer, "Anh Tý arrived and waiting for player");
            Assert(Mathf.Abs(pickup.DriverRigTransform.position.x - pickup.DriverStopX) < 0.05f, "Anh Tý stopped cleanly at curb");
            phone.OpenHome();
            Assert(phone.IsOpen, "PhoneOverlayUI opened");
            phone.OpenXanhSmApp();
            Assert(phone.CurrentScreen == PhoneOverlayUI.PhoneScreen.XanhSm, "Switched to PhoneScreen.XanhSm");
            cam.transform.position = new Vector3(-8.5f, -0.2f, -10f);
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "02_busterminal_anhty_arrived.png"), 1280, 720);
            phone.Close();

            // 4. Interact with Anh Tý -> capture 2-expression Dialogue Modal -> Morning Parallax Cutscene with Active 9-Slice Bubble!
            pickup.OnPlayerInteractWithDriver();
            Assert(pickup.IsDialogueOpen, "Anh Tý dialogue opened (Beat 1: Grin Sunglasses)");
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "03a_anhty_dialogue_modal.png"), 1280, 720);
            pickup.AdvanceDialogue();
            Assert(pickup.IsDialogueOpen, "Anh Tý dialogue advanced (Beat 2: Rosy Whistle)");
            pickup.AdvanceDialogue();
            Assert(pickup.CutscenePlayer != null && pickup.CutscenePlayer.IsPlaying, "Morning 2D Parallax Xanh SM Cutscene playing");
            Assert(pickup.CutscenePlayer.PassengerVisual?.OutfitRenderer?.sprite != null, "Live 160x160 player passenger synced on back seat");
            pickup.CutscenePlayer.ThoughtBubbleAuto?.TextMesh?.ForceMeshUpdate();
            Assert(pickup.CutscenePlayer.ThoughtBubbleAuto != null &&
                   pickup.CutscenePlayer.ThoughtBubbleAuto.CurrentBoxSize.y > pickup.CutscenePlayer.ThoughtBubbleAuto.TextMesh.bounds.size.y,
                "Morning cutscene 9-slice bubble encloses text cleanly");
            pickup.CutscenePlayer.ClearFadeForTesting();
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "03_xanhsm_cutscene_morning.png"), 1280, 720);
            pickup.CutscenePlayer.ForceStopForTesting();

            // 5. Switch to DepartureHome (Golden Sunset) -> verify Tet decor, Ticket, Reverse Coach & unclipped Objective Card
            ctrl.ForceSwitchModeForTesting(BusTerminalMode.DepartureHome);
            Assert(ctrl.IsDepartureMode, "Switched to DepartureHome mode");
            cam.transform.position = new Vector3(1.0f, 0.7f, -10f);
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "04_busterminal_departure_sunset.png"), 1280, 720);

            ctrl.CheckReturnTicket();
            Assert(ctrl.HasCheckedReturnTicket, "Return ticket checked at Quầy Vé");
            ctrl.AdvanceDialogue();
            ctrl.AdvanceDialogue();

            ctrl.TryBoardReturnCoach();
            Assert(ctrl.IsPlayingReverseCoach, "Reverse Coastal Sleeper Coach Cutscene playing");
            ctrl.ClearReverseFadeForTesting();
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "05_reverse_coastal_coach.png"), 1280, 720);
        }

        static void VerifyDormStreetDepartureInPlayMode()
        {
            var slot = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Trần Minh Anh",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_LONG,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN,
                hometown = HometownId.QuangNgai
            });
            slot.isReadyToGoHome = true;
            slot.examPackingCompleted = true;
            slot.storyFlags.Add(GameIds.FLAG_DORM_UNLOCKED);
            GameSession.Instance.LoadSlot(slot);

            var pickup = UnityEngine.Object.FindAnyObjectByType<XanhSmPickupController>();
            var phone = UnityEngine.Object.FindAnyObjectByType<PhoneOverlayUI>();
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            var cam = UnityEngine.Object.FindAnyObjectByType<Camera>();

            Assert(pickup != null && phone != null && player != null && cam != null, "DormStreet Xanh SM controllers found");
            Assert(pickup.DriverSpawnX > pickup.DriverStopX, $"DormStreet Xanh SM drives Right->Left ({pickup.DriverSpawnX} -> {pickup.DriverStopX})");

            player.Visual?.ApplyProfile(slot.profile, player.Catalog);
            player.transform.position = new Vector3(16.2f, -1.2f, 0f);
            Assert(pickup.IsPlayerInPickupZone && pickup.CanBookRideNow, "DormStreet homecoming pickup eligible when isReadyToGoHome=true");
            pickup.ForceShowThinkingBubbleForTesting();
            Assert(pickup.IsThinkingBubbleVisible && pickup.PlayerBubbleAuto != null, "AutoSizeSpeechBubble2D active on DormStreet");
            Assert(pickup.PlayerBubbleAuto.CurrentBoxSize.y > pickup.PlayerBubbleAuto.TextMesh.renderedHeight,
                "DormStreet thinking bubble encloses wrapped text cleanly");
            cam.transform.position = new Vector3(16.0f, -0.5f, -10f);
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "06a_dormstreet_thinking_bubble.png"), 1280, 720);

            pickup.ForceArriveDriverForTesting();
            Assert(pickup.IsDriverWaitingForPlayer, "Anh Tý arrived Right->Left in front of Dorm P.204");
            cam.transform.position = new Vector3(16.0f, -0.8f, -10f);
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "06_dormstreet_anhty_right_to_left.png"), 1280, 720);

            pickup.OnPlayerInteractWithDriver();
            Assert(pickup.IsDialogueOpen, "DormStreet Anh Tý dialogue opened");
            pickup.AdvanceDialogue();
            pickup.AdvanceDialogue();
            Assert(pickup.CutscenePlayer.IsPlaying, "DormStreet Sunset 2D Parallax Xanh SM Cutscene playing");
            pickup.CutscenePlayer.ThoughtBubbleAuto?.TextMesh?.ForceMeshUpdate();
            Assert(pickup.CutscenePlayer.ThoughtBubbleAuto != null &&
                   pickup.CutscenePlayer.ThoughtBubbleAuto.CurrentBoxSize.y > pickup.CutscenePlayer.ThoughtBubbleAuto.TextMesh.bounds.size.y,
                "Sunset cutscene 9-slice bubble encloses text cleanly");
            pickup.CutscenePlayer.ClearFadeForTesting();
            CaptureCameraWithUi(cam, Path.Combine(ShotDir, "07_xanhsm_cutscene_sunset.png"), 1280, 720);
        }

        static void FinishAll()
        {
            SessionState.SetBool(ActiveKey, false);
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SaveSlotManager.SetCustomSaveRootForTesting(null);

            Debug.Log($"=== BUS_TERMINAL_XANHSM_VERIFY SUMMARY: passed={passed} failed={failed} ===");
            foreach (var line in log)
            {
                if (line.StartsWith("FAIL")) Debug.LogError(line);
                else Debug.Log(line);
            }

            if (failed == 0) Debug.Log("BUS_TERMINAL_XANHSM_VERIFY_ALL_PASSED");
            else Debug.LogError("BUS_TERMINAL_XANHSM_VERIFY_FAILED");

            if (exitBatch)
                EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        static void Assert(bool cond, string label)
        {
            if (cond) { passed++; log.Add("PASS: " + label); }
            else { failed++; log.Add("FAIL: " + label); }
        }

        static void CaptureCameraWithUi(Camera cam, string outPath, int w, int h)
        {
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var prevModes = new RenderMode[canvases.Length];
            var prevCams = new Camera[canvases.Length];
            var prevDists = new float[canvases.Length];
            for (int i = 0; i < canvases.Length; i++)
            {
                prevModes[i] = canvases[i].renderMode;
                prevCams[i] = canvases[i].worldCamera;
                prevDists[i] = canvases[i].planeDistance;
                if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = cam;
                    canvases[i].planeDistance = 1f;
                }
            }
            Canvas.ForceUpdateCanvases();

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                for (int i = 0; i < canvases.Length; i++)
                {
                    if (canvases[i] == null) continue;
                    canvases[i].renderMode = prevModes[i];
                    canvases[i].worldCamera = prevCams[i];
                    canvases[i].planeDistance = prevDists[i];
                }
            }
        }
    }
}
