using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    [InitializeOnLoad]
    public static class MainMenuSaveSlotsVerifier
    {
        const string ActiveKey = "MainMenuVerify_Active";
        const string OutDirKey = "MainMenuVerify_OutDir";
        const string SaveRootKey = "MainMenuVerify_SaveRoot";
        const string BatchKey = "MainMenuVerify_Batch";

        static int stepIndex;
        static double stepStart;
        static double timeoutAt;
        static readonly List<string> Passes = new List<string>();
        static readonly List<string> Failures = new List<string>();

        static MainMenuSaveSlotsVerifier()
        {
            EditorApplication.update += OnUpdate;
        }

        [MenuItem("Học Kỳ Đầu Tiên/04 - Verify Main Menu & 3 Save Slots (Play Mode)")]
        public static void RunFromMenu()
        {
            StartVerify(Path.Combine(Path.GetTempPath(), "MainMenuVerify"), false);
        }

        public static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("MENU_VERIFY_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Path.GetTempPath(), "MainMenuVerify");
            StartVerify(outDir, Application.isBatchMode);
        }

        static void StartVerify(string outDir, bool exitBatch)
        {
            Directory.CreateDirectory(outDir);
            string tempSaveRoot = Path.Combine(outDir, "TempSaves");
            if (Directory.Exists(tempSaveRoot)) Directory.Delete(tempSaveRoot, true);
            Directory.CreateDirectory(tempSaveRoot);

            EditorSceneManager.OpenScene(MainMenuSceneBuilder.MainMenuScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(OutDirKey, outDir);
            SessionState.SetString(SaveRootKey, tempSaveRoot);
            SessionState.SetBool(BatchKey, exitBatch);
            stepIndex = 0;
            Passes.Clear();
            Failures.Clear();
            EditorApplication.isPlaying = true;
        }

        static void OnUpdate()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;

            if (stepIndex == 0)
            {
                timeoutAt = EditorApplication.timeSinceStartup + 60.0;
                stepStart = EditorApplication.timeSinceStartup;
                SaveSlotManager.SetCustomSaveRootForTesting(SessionState.GetString(SaveRootKey, ""));
                stepIndex = 1;
                return;
            }
            if (EditorApplication.timeSinceStartup > timeoutAt)
            {
                Failures.Add("Timed out at step " + stepIndex);
                Finish();
                return;
            }

            double elapsed = EditorApplication.timeSinceStartup - stepStart;

            switch (stepIndex)
            {
                case 1: // Test 3 empty slots, Continue blocked, audio persistence, then seed Slot 1 (Bình Định) & Slot 2 (Corrupted) & Slot 3 (Quảng Ngãi + ENDING_SEEN)
                    if (elapsed < 0.25) return;
                    var menu = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    Assert(menu != null, "MainMenuController found in MainMenu scene");
                    if (menu == null) { Finish(); return; }

                    Assert(menu.IsTitleVisible, "The title screen greets the player before the save slots");
                    menu.ClickStart();
                    Assert(!menu.IsTitleVisible, "BẮT ĐẦU reveals the three save slots");

                    var audio = HocKyDauTien.Game.Audio.AudioDirector.Instance;
                    Assert(audio != null && audio.CurrentTrack == HocKyDauTien.Game.Audio.AudioDirector.Theme
                        && HocKyDauTien.Game.Audio.AudioDirector.TrackForScene(GameIds.SCENE_HOMETOWN_STATION) == HocKyDauTien.Game.Audio.AudioDirector.Silence
                        && HocKyDauTien.Game.Audio.AudioDirector.TrackForScene(GameIds.SCENE_CAMPUS) == HocKyDauTien.Game.Audio.AudioDirector.Daily
                        && HocKyDauTien.Game.Audio.AudioDirector.TrackForScene(GameIds.SCENE_DORM_STREET) == HocKyDauTien.Game.Audio.AudioDirector.Daily,
                        "The menu plays the theme; the station and daily-life scenes have their own tracks");
                    bool sfxReady = true;
                    foreach (var name in new[] { "ui_click", "quest_done", "memory", "footstep_1", "footstep_2", "footstep_3", "footstep_4" })
                        sfxReady &= Resources.Load<AudioClip>("Audio/Sfx/" + name) != null;
                    Assert(sfxReady, "Footstep and interface sounds are imported");

                    // Saves made under the old game name are copied once, never moved.
                    string legacy = Path.Combine(Application.temporaryCachePath, "legacy-saves-test");
                    string fresh = Path.Combine(Application.temporaryCachePath, "renamed-saves-test");
                    if (Directory.Exists(legacy)) Directory.Delete(legacy, true);
                    if (Directory.Exists(fresh)) Directory.Delete(fresh, true);
                    Directory.CreateDirectory(legacy);
                    File.WriteAllText(Path.Combine(legacy, "slot_2.json"), "{}", Encoding.UTF8);
                    Assert(SaveSlotManager.CopyLegacySaves(legacy, fresh) == 1
                        && File.Exists(Path.Combine(fresh, "slot_2.json")) && File.Exists(Path.Combine(legacy, "slot_2.json"))
                        && SaveSlotManager.CopyLegacySaves(legacy, fresh) == 0,
                        "Old-name saves are copied to the new folder once and the originals stay");
                    Directory.Delete(legacy, true);
                    Directory.Delete(fresh, true);

                    menu.RefreshSlots();
                    Assert(menu.Summaries[0].status == SaveSlotStatus.Empty && menu.Summaries[1].status == SaveSlotStatus.Empty && menu.Summaries[2].status == SaveSlotStatus.Empty,
                        "All 3 slots start Empty on clean save folder");
                    Assert(!menu.SlotCards[0].continueButton.interactable && !menu.ClickContinueSlot(1),
                        "Empty slot disables and blocks Continue");

                    // Test Audio 3-channel persistence
                    menu.OpenSettingsModal();
                    menu.SetAudioVolumes(0.60f, 0.45f, 0.90f);
                    CaptureScreen("02-mainmenu-settings-modal.png", 1440, 900);
                    menu.CloseAllModals();
                    var reloadedAudio = SaveSlotManager.LoadAudioSettings();
                    Assert(Mathf.Abs(reloadedAudio.masterVolume - 0.60f) < 0.01f &&
                           Mathf.Abs(reloadedAudio.musicVolume - 0.45f) < 0.01f &&
                           Mathf.Abs(reloadedAudio.sfxVolume - 0.90f) < 0.01f,
                        "3 audio volume channels persisted to settings.json accurately");

                    // Seed Slot 1: Bình Định, FIT CNTT, campus save (AREA/Scene_Campus) + MEM-01 + NPC-01 lv1
                    var slot1 = SaveSlotData.CreateNew(1, new PlayerProfile
                    {
                        playerName = "Nguyễn Minh Khôi",
                        gender = GenderId.Male,
                        hairId = GameIds.HAIR_MALE_SOFT,
                        eyeId = GameIds.EYE_GLASSES,
                        skinId = GameIds.SKIN_LIGHT,
                        outfitId = GameIds.OUTFIT_FIT_CNTT,
                        hometown = HometownId.BinhDinh
                    });
                    slot1.currentAreaId = GameIds.SCENE_CAMPUS;
                    slot1.TryUnlockMemory(GameIds.MEM_01);
                    slot1.TryApplyRelationshipEvent("Q02_CARE", GameIds.NPC_01, 1);
                    var save1Res = SaveSlotManager.SaveSlot(slot1);
                    Assert(save1Res.success, "Atomic save to Slot 1 succeeds");

                    // Seed Slot 2: Corrupted JSON (must NOT be auto-deleted or break Slot 1/3!)
                    string slot2Path = SaveSlotManager.GetSlotFilePath(2);
                    File.WriteAllText(slot2Path, "{ corrupted_json ::: !!!", Encoding.UTF8);

                    // Seed Slot 3: Quảng Ngãi, Ch.5, Polo Đỏ, ENDING_SEEN = true
                    var slot3 = SaveSlotData.CreateNew(3, new PlayerProfile
                    {
                        playerName = "Trần Ngọc Thảo",
                        gender = GenderId.Female,
                        hairId = GameIds.HAIR_FEMALE_LONG,
                        eyeId = GameIds.EYE_GLASSES,
                        skinId = GameIds.SKIN_TAN,
                        outfitId = GameIds.OUTFIT_RED_POLO,
                        hometown = HometownId.QuangNgai
                    });
                    slot3.currentChapter = 5;
                    slot3.endingConfirmed = true;
                    slot3.endingSeen = true;
                    slot3.selectedEndingMemories.AddRange(new[] { GameIds.MEM_01, GameIds.MEM_02, GameIds.MEM_03 });
                    var save3Res = SaveSlotManager.SaveSlot(slot3);
                    Assert(save3Res.success, "Atomic save to Slot 3 (Quảng Ngãi + ENDING_SEEN) succeeds");

                    menu.RefreshSlots();
                    Assert(menu.Summaries[0].status == SaveSlotStatus.Valid &&
                           menu.Summaries[1].status == SaveSlotStatus.Corrupted &&
                           menu.Summaries[2].status == SaveSlotStatus.Valid,
                        "3 slots cleanly report Valid / Corrupted / Valid independently");
                    Assert(File.Exists(slot2Path) && !menu.SlotCards[1].continueButton.interactable && !menu.ClickContinueSlot(2),
                        "Corrupted Slot 2 is NOT auto-deleted and blocks Continue without breaking Slot 1 & 3");
                    Assert(menu.Summaries[0].data.currentAreaId == GameIds.SCENE_CAMPUS
                        && menu.Summaries[0].data.unlockedMemories.Contains(GameIds.MEM_01)
                        && menu.Summaries[0].data.GetRelationshipLevel(GameIds.NPC_01) == 1,
                        "Reloaded Slot 1 preserves campus area, MEM-01, and NPC-01 relationship without duplication");
                    Assert(menu.Summaries[2].data.endingSeen && menu.SlotCards[2].continueLabel.text == "Xem lại kết",
                        "ENDING_SEEN Slot 3 shows Xem lại kết and preserves ending state");

                    Advance(2);
                    break;

                case 2: // Capture populated MainMenu at 1440x900, 1280x720, 1920x1080 + test Overwrite Confirmation & Cancel
                    if (elapsed < 0.15) return;
                    var menu2 = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    CaptureScreen("01-mainmenu-3slots-1440x900.png", 1440, 900);
                    CaptureScreen("03-mainmenu-1280x720.png", 1280, 720);
                    CaptureScreen("04-mainmenu-1920x1080.png", 1920, 1080);

                    // Click New Game on occupied Slot 1 -> Overwrite modal opens with Cancel focused by default!
                    menu2.ClickNewGameSlot(1);
                    Assert(menu2.OverwriteModalRoot.activeSelf, "Overwrite confirmation modal opens when clicking New Game on valid Slot 1");
                    Assert(EventSystem.current != null && EventSystem.current.currentSelectedGameObject == menu2.OverwriteCancelButton.gameObject,
                        "Overwrite modal defaults focus to Cancel (safe non-destructive default)");
                    CaptureScreen("05-mainmenu-overwrite-modal.png", 1440, 900);

                    // Cancel overwrite -> Slot 1 untouched
                    menu2.CancelOverwrite();
                    Assert(!menu2.OverwriteModalRoot.activeSelf && SaveSlotManager.InspectSlot(1).data.profile.playerName == "Nguyễn Minh Khôi",
                        "Cancelling overwrite preserves Slot 1 intact");

                    // Confirm overwrite -> opens CharacterCreate; then Cancel in CharacterCreate MUST still preserve Slot 1 on disk!
                    menu2.ClickNewGameSlot(1);
                    menu2.ConfirmOverwrite();
                    Advance(3);
                    break;

                case 3: // In CharacterCreate: type draft name, click Cancel -> returns to MainMenu with Slot 1 still intact!
                    if (SceneManager.GetActiveScene().name != "CharacterCreate")
                    {
                        if (elapsed > 10.0) { Failures.Add("CharacterCreate did not load from MainMenu"); Finish(); }
                        return;
                    }
                    if (elapsed < 0.25) return;
                    var cc = UnityEngine.Object.FindAnyObjectByType<CharacterCreateController>();
                    Assert(cc != null, "CharacterCreate loaded smoothly from MainMenu");
                    cc.SetNameValue("Nháp Sẽ Bị Hủy");
                    cc.ClickCancel();
                    Advance(4);
                    break;

                case 4: // Back in MainMenu: verify Slot 1 STILL intact on disk, then Continue Slot 1 -> loads GamePlayground!
                    if (SceneManager.GetActiveScene().name != "MainMenu")
                    {
                        if (elapsed > 10.0) { Failures.Add("Did not return to MainMenu on CharacterCreate Cancel"); Finish(); }
                        return;
                    }
                    if (elapsed < 0.25) return;
                    var slot1AfterCancel = SaveSlotManager.InspectSlot(1);
                    Assert(slot1AfterCancel.status == SaveSlotStatus.Valid && slot1AfterCancel.data.profile.playerName == "Nguyễn Minh Khôi",
                        "Cancelling CharacterCreate returns to MainMenu and preserves previous Slot 1 on disk");

                    var menu4 = UnityEngine.Object.FindAnyObjectByType<MainMenuController>();
                    Assert(menu4.ClickContinueSlot(1), "Continue on valid Slot 1 succeeds and loads GamePlayground");
                    Advance(5);
                    break;

                case 5: // In Scene_Campus / Chapter1_FirstDay / GamePlayground: verify Slot 1 loaded with FIT CNTT & Bình Định
                    string sceneNow = SceneManager.GetActiveScene().name;
                    if (sceneNow != "Scene_Campus" && sceneNow != "Chapter1_FirstDay" && sceneNow != "GamePlayground")
                    {
                        if (elapsed > 10.0) { Failures.Add("Gameplay scene did not load on Continue"); Finish(); }
                        return;
                    }
                    if (elapsed < 0.30) return;
                    var hud = UnityEngine.Object.FindAnyObjectByType<CharacterPlaygroundHud>();
                    // Exploration HUD uses the compact "Tên · Quê" header inside the stats block.
                    bool headerOk = hud != null && (hud.CompactHeader
                        ? hud.StudentTitleText.text.StartsWith("Nguyễn Minh Khôi") && hud.StudentTitleText.text.Contains("Bình Định")
                        : hud.StudentTitleText.text == "Nguyễn Minh Khôi" && hud.StudentDetailText.text.Contains("Ô 1") && hud.StudentDetailText.text.Contains("Bình Định"));
                    Assert(headerOk,
                        $"Gameplay scene ({sceneNow}) restored Slot 1 accurately ({hud?.StudentTitleText?.text} | {hud?.StudentDetailText?.text})");
                    Finish();
                    break;
            }
        }

        static void CaptureScreen(string fileName, int width, int height)
        {
            string outDir = SessionState.GetString(OutDirKey, Path.GetTempPath());
            string fullPath = Path.Combine(outDir, fileName);

            var cam = Camera.main;
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>();
            var prevModes = new RenderMode[canvases.Length];
            var prevCams = new Camera[canvases.Length];
            var prevDists = new float[canvases.Length];
            int prevMask = cam.cullingMask;

            var rt = new RenderTexture(width, height, 24);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                if (cam.cullingMask == 0) cam.cullingMask = ~0;
                for (int i = 0; i < canvases.Length; i++)
                {
                    prevModes[i] = canvases[i].renderMode;
                    prevCams[i] = canvases[i].worldCamera;
                    prevDists[i] = canvases[i].planeDistance;
                    if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay)
                    {
                        canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                        canvases[i].worldCamera = cam;
                        canvases[i].planeDistance = 5f;
                    }
                }
                Canvas.ForceUpdateCanvases();
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("MENU_CAPTURE: " + fullPath);
            }
            finally
            {
                cam.targetTexture = prevTarget;
                cam.cullingMask = prevMask;
                for (int i = 0; i < canvases.Length; i++)
                {
                    canvases[i].renderMode = prevModes[i];
                    canvases[i].worldCamera = prevCams[i];
                    canvases[i].planeDistance = prevDists[i];
                }
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        static void Advance(int next)
        {
            stepIndex = next;
            stepStart = EditorApplication.timeSinceStartup;
        }

        static void Assert(bool cond, string msg)
        {
            if (cond) Passes.Add(msg);
            else Failures.Add(msg);
        }

        static void Finish()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SaveSlotManager.SetCustomSaveRootForTesting(null);
            SessionState.SetBool(ActiveKey, false);
            Debug.Log($"MENU_VERIFY_SUMMARY: passed={Passes.Count} failed={Failures.Count}");
            foreach (var p in Passes) Debug.Log("  [PASS] " + p);
            foreach (var f in Failures) Debug.LogError("  [FAIL] " + f);
            EditorApplication.isPlaying = false;
            if (exitBatch)
                EditorApplication.Exit(Failures.Count == 0 ? 0 : 1);
        }
    }
}
