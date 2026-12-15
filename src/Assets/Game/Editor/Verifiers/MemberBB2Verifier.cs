using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI.Survival;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Automated Play Mode verifier for Member B Step B2 (Scene_Campus.unity):
    /// checks Survival HUD integration without UI overlaps, 8 minimap quest markers,
    /// Student ID desk, Canteen food modal, VinBus 08 return modal, RQ-01 minigame launch,
    /// and captures a 1440x900 visual screenshot.
    /// </summary>
    [InitializeOnLoad]
    public static class MemberBB2Verifier
    {
        const string ActiveKey = "HKDT_MemberBB2Verify_Active";
        const string BatchKey = "HKDT_MemberBB2Verify_Batch";
        const string SaveRootKey = "HKDT_MemberBB2Verify_SaveRoot";
        const string OutDirKey = "HKDT_MemberBB2Verify_OutDir";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static MemberBB2Verifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/10 - Verify Member B2 Scene_Campus (Play Mode)")]
        public static void RunFromMenu() => StartVerify(Path.Combine(Path.GetTempPath(), "MemberBB2Verify"), false);

        public static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("CAMPUS_VERIFY_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Path.GetTempPath(), "MemberBB2Verify");
            StartVerify(outDir, Application.isBatchMode);
        }

        static void StartVerify(string outDir, bool exitBatch)
        {
            Directory.CreateDirectory(outDir);
            string tempSave = Path.Combine(outDir, "TempSaves_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            if (!File.Exists(CampusExpansionSceneBuilder.CampusScenePath))
                CampusExpansionSceneBuilder.BuildCampusScene();

            EditorSceneManager.OpenScene(CampusExpansionSceneBuilder.CampusScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetString(SaveRootKey, tempSave);
            SessionState.SetString(OutDirKey, outDir);
            ticksWaited = 0;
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
            InputContextManager.ResetToExploration();

            // Seed clean test slot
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
            slot.coins = 100;
            slot.stamina = 30f;
            slot.currentAreaId = GameIds.AREA_01;
            slot.safeSpawnId = "courtyard_entrance";
            GameSession.Instance.LoadSlot(slot);
            SaveSlotManager.SaveSlot(slot);

            var stats = PlayerStatsManager.EnsureInstance();
            stats.SyncFromCurrentSlot(emitEvents: true);

            var explorer = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
            var ctrl = UnityEngine.Object.FindAnyObjectByType<CampusExpansionController>();
            var survivalHud = UnityEngine.Object.FindAnyObjectByType<SurvivalHudUI>();
            var minimap = UnityEngine.Object.FindAnyObjectByType<CampusMinimapHud>();
            var questMgr = RepeatableQuestManager.EnsureInstance();
            var canvasObj = GameObject.Find("Chapter1HudCanvas");
            var canvas = canvasObj != null ? canvasObj.GetComponent<Canvas>() : UnityEngine.Object.FindAnyObjectByType<Canvas>();

            if (survivalHud != null) survivalHud.RefreshAllFromManagers(instant: true);

            Assert(explorer != null && explorer.SurvivalModeEnabled, "PlayerExplorer has SurvivalModeEnabled on Scene_Campus");
            Assert(ctrl != null && survivalHud != null && minimap != null && minimap.QuestMarkerCount == 8,
                $"Scene_Campus controllers, SurvivalHudUI, and 8 minimap quest markers active (markers={minimap?.QuestMarkerCount ?? 0})");

            // Capture 1440x900 visual screenshot & verify HUD panels do not overlap at 1440x900
            bool hudClean = false;
            string shotPath = CaptureScreen("scene_campus_b2_preview.png", 1440, 900,
                () => hudClean = CheckHudRectsNonOverlapping(canvas != null ? canvas.transform : null));
            Assert(hudClean, "Top-left / top-center / bottom-left / bottom-center HUD panels do not overlap at 1440x900");
            Assert(File.Exists(shotPath) && new FileInfo(shotPath).Length > 1024, "Captured Scene_Campus 1440x900 preview screenshot");

            // 1. Student ID Desk
            var idDesk = UnityEngine.Object.FindAnyObjectByType<StudentIdDeskInteractable>();
            Assert(idDesk != null && !stats.HasStudentCard, "StudentIdDeskInteractable found and player starts without Student ID");
            idDesk.Interact(explorer);
            var activeSlot = GameSession.Instance.CurrentSlot;
            Assert(stats.HasStudentCard && activeSlot != null && activeSlot.storyFlags.Contains(GameIds.FLAG_HAS_STUDENT_CARD),
                "StudentIdDeskInteractable grants plastic Student ID and sets FLAG_HAS_STUDENT_CARD");

            // 2. Canteen Food Counter Modal & Stamina recovery
            var canteen = UnityEngine.Object.FindAnyObjectByType<CanteenFoodCounterInteractable>();
            Assert(canteen != null, "CanteenFoodCounterInteractable present at Canteen");
            canteen.Interact(explorer);
            Assert(ctrl.IsCanteenModalOpen && InputContextManager.Current == InputContext.Pause,
                "Canteen counter opens modal and locks exploration input");
            bool bought = ctrl.BuyMeal(30, 55f, 0f, "Cơm tấm sườn trứng");
            ctrl.CloseAllModals();
            Assert(bought && stats.Coins == 70 && Mathf.Approximately(stats.Stamina, 85f)
                && !ctrl.IsCanteenModalOpen && InputContextManager.Current == InputContext.Exploration,
                "Canteen meal deducts 30 Coins, restores +55 Stamina, and closes cleanly to Exploration");

            // 3. VinBus 08 Return Modal (before & after Fast-Travel unlock)
            var busStop = UnityEngine.Object.FindAnyObjectByType<CampusBus08Interactable>();
            Assert(busStop != null, "CampusBus08Interactable present at Main Gate");
            busStop.Interact(explorer);
            var busBtnLbl = GameObject.Find("BtnBoardBus")?.GetComponentInChildren<TextMeshProUGUI>();
            string beforeFastText = busBtnLbl != null ? busBtnLbl.text : "";
            ctrl.CloseAllModals();

            stats.UnlockFastTravelDorm();
            busStop.Interact(explorer);
            string afterFastText = busBtnLbl != null ? busBtnLbl.text : "";
            ctrl.CloseAllModals();
            Assert(beforeFastText.Contains("5 Xu") && afterFastText.Contains("Miễn phí")
                && !ctrl.IsBusModalOpen && InputContextManager.Current == InputContext.Exploration,
                $"VinBus 08 modal switches ticket label on Fast-Travel unlock ('{beforeFastText}' -> '{afterFastText}')");

            // 4. RQ-01 Library Study launch via RepeatableQuestInteractable -> PersonAMinigameHub
            RepeatableQuestInteractable rq01Trigger = null;
            var allRq = UnityEngine.Object.FindObjectsByType<RepeatableQuestInteractable>(FindObjectsSortMode.None);
            for (int i = 0; i < allRq.Length; i++)
            {
                if (allRq[i].QuestId == GameIds.RQ_01)
                {
                    rq01Trigger = allRq[i];
                    break;
                }
            }
            Assert(rq01Trigger != null && allRq.Length == 8, $"All 8 RepeatableQuestInteractable stations placed in Scene_Campus (found {allRq.Length})");

            rq01Trigger.Interact(explorer);
            var rq01Mg = UnityEngine.Object.FindAnyObjectByType<RQ01_LibraryStudyMinigame>();
            Assert(questMgr.IsAnyMinigameRunning && rq01Mg != null && rq01Mg.IsRunning
                && InputContextManager.Current == InputContext.MinigameUI,
                "RQ-01 station launches Member A's RQ01_LibraryStudyMinigame cleanly via RepeatableQuestManager");

            rq01Mg.CancelMinigame();
            Assert(!questMgr.IsAnyMinigameRunning && InputContextManager.Current == InputContext.Exploration,
                "Cancelling RQ-01 restores Exploration input cleanly");
        }

        static bool CheckHudRectsNonOverlapping(Transform canvasRoot)
        {
            if (canvasRoot == null) return false;
            var studentCard = canvasRoot.Find("StudentCard") as RectTransform;
            var statsPanel = canvasRoot.Find("SurvivalStatsPanel") as RectTransform;
            var objCard = canvasRoot.Find("ObjectiveCard") as RectTransform;
            var clockCard = canvasRoot.Find("DayShiftClockCard") as RectTransform;
            var journalBtn = canvasRoot.Find("BtnOpenJournal") as RectTransform;
            var minimap = canvasRoot.Find("CampusMinimapHud") as RectTransform;
            var bottomBar = canvasRoot.Find("BottomControlsBar") as RectTransform;
            var phoneBtn = canvasRoot.Find("BtnPhoneHud") as RectTransform;

            if (studentCard == null || statsPanel == null || objCard == null || clockCard == null ||
                journalBtn == null || minimap == null || bottomBar == null || phoneBtn == null)
                return false;

            return !Overlaps(studentCard, statsPanel)
                && !Overlaps(statsPanel, objCard)
                && !Overlaps(objCard, minimap)
                && !Overlaps(clockCard, journalBtn)
                && !Overlaps(minimap, bottomBar)
                && !Overlaps(bottomBar, phoneBtn);
        }

        static bool Overlaps(RectTransform a, RectTransform b)
        {
            var ra = GetRectInCanvas(a);
            var rb = GetRectInCanvas(b);
            return ra.Overlaps(rb);
        }

        static Rect GetRectInCanvas(RectTransform rt)
        {
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float xMin = Mathf.Min(corners[0].x, corners[2].x) + 1f;
            float xMax = Mathf.Max(corners[0].x, corners[2].x) - 1f;
            float yMin = Mathf.Min(corners[0].y, corners[2].y) + 1f;
            float yMax = Mathf.Max(corners[0].y, corners[2].y) - 1f;
            return Rect.MinMaxRect(xMin, yMin, Mathf.Max(xMin, xMax), Mathf.Max(yMin, yMax));
        }

        static string CaptureScreen(string fileName, int width, int height, Action onRenderedLayoutReady = null)
        {
            string outDir = SessionState.GetString(OutDirKey, Path.GetTempPath());
            string fullPath = Path.Combine(outDir, fileName);

            var cam = Camera.main;
            var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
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
                cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                onRenderedLayoutReady?.Invoke();
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("CAMPUS_B2_CAPTURE: " + fullPath);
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

            return fullPath;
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

            Debug.Log($"MEMBER_B_B2_VERIFY_SUMMARY: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }
    }
}
