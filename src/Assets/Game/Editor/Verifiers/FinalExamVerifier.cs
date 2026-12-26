using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.FinalExam;
using HocKyDauTien.Game.Quests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Automated Play Mode verifier &amp; in-game screenshot capturer for Final Exam Week.
    /// Waits after each ScreenCapture.CaptureScreenshot before switching screens so every screenshot is exact.
    /// </summary>
    [InitializeOnLoad]
    public static class FinalExamVerifier
    {
        const string ActiveKey = "HKDT_FinalExamVerify_Active";
        const string BatchKey = "HKDT_FinalExamVerify_Batch";
        const string PhotoOnlyKey = "HKDT_FinalExamVerify_PhotoOnly";
        const string ClassroomOnlyKey = "HKDT_FinalExamVerify_ClassroomOnly";
        const string QuickFixKey = "HKDT_FinalExamVerify_QuickFix";
        const string RecordStudyVideoKey = "HKDT_FinalExamVerify_RecordStudyVideo";
        const string RecordThreeVideosKey = "HKDT_FinalExamVerify_RecordThreeVideos";
        const string PackingOnlyKey = "HKDT_FinalExamVerify_PackingOnly";
        const string AllPixelScreensKey = "HKDT_FinalExamVerify_AllPixelScreens";
        const string PolishVerifyKey = "HKDT_FinalExamVerify_PolishVerify";
        const string HealthAuditKey = "HKDT_FinalExamVerify_HealthAudit";
        static readonly List<string> capturedErrors = new List<string>();
        static bool logHooked;
        const string VideoFramesDir = "/tmp/study_night_video_frames";
        const string OutDir = "/home/thang/.gemini/antigravity/brain/923a189f-d1da-4ef4-be21-4594834577e2";

        static int step;
        static int waitFrames;
        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static FinalExamManager mgr;

        static FinalExamVerifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/Verify Final Exam Week (Play Mode + Screenshots)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run() => StartVerify(true, false);

        public static void RunPhotoOnly() => StartVerify(true, true, false);

        public static void RunClassroomOnly() => StartVerify(true, false, true);

        public static void RunQuickFixVerify()
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(PhotoOnlyKey, false);
            SessionState.SetBool(ClassroomOnlyKey, false);
            SessionState.SetBool(QuickFixKey, true);
            SessionState.SetBool(RecordStudyVideoKey, false);
            SessionState.SetBool(RecordThreeVideosKey, false);
            SessionState.SetBool(PackingOnlyKey, false);
            SessionState.SetBool(AllPixelScreensKey, false);
            SessionState.SetBool(PolishVerifyKey, false);
            SessionState.SetBool(HealthAuditKey, false);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        static void OnUnityLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                capturedErrors.Add($"[{type}] {condition}\n{stackTrace}");
        }

        public static void RunFullHealthAudit()
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(PhotoOnlyKey, false);
            SessionState.SetBool(ClassroomOnlyKey, false);
            SessionState.SetBool(QuickFixKey, false);
            SessionState.SetBool(RecordStudyVideoKey, false);
            SessionState.SetBool(RecordThreeVideosKey, false);
            SessionState.SetBool(PackingOnlyKey, false);
            SessionState.SetBool(AllPixelScreensKey, false);
            SessionState.SetBool(PolishVerifyKey, false);
            SessionState.SetBool(HealthAuditKey, true);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();
            capturedErrors.Clear();
            if (!logHooked) { Application.logMessageReceived += OnUnityLog; logHooked = true; }
            EditorSceneManager.OpenScene("Assets/Game/Scenes/MainMenu.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        public static void RunFullPolishVerify()
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(PhotoOnlyKey, false);
            SessionState.SetBool(ClassroomOnlyKey, false);
            SessionState.SetBool(QuickFixKey, false);
            SessionState.SetBool(RecordStudyVideoKey, false);
            SessionState.SetBool(RecordThreeVideosKey, false);
            SessionState.SetBool(PackingOnlyKey, false);
            SessionState.SetBool(AllPixelScreensKey, false);
            SessionState.SetBool(PolishVerifyKey, true);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        public static void RunAllPixelScreens()
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(PhotoOnlyKey, false);
            SessionState.SetBool(ClassroomOnlyKey, false);
            SessionState.SetBool(QuickFixKey, false);
            SessionState.SetBool(RecordStudyVideoKey, false);
            SessionState.SetBool(RecordThreeVideosKey, false);
            SessionState.SetBool(PackingOnlyKey, false);
            SessionState.SetBool(AllPixelScreensKey, true);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        public static void RunPackingOnly()
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(PhotoOnlyKey, false);
            SessionState.SetBool(ClassroomOnlyKey, false);
            SessionState.SetBool(QuickFixKey, false);
            SessionState.SetBool(RecordStudyVideoKey, false);
            SessionState.SetBool(RecordThreeVideosKey, false);
            SessionState.SetBool(PackingOnlyKey, true);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.10f, 1f);
            camGo.tag = "MainCamera";

            EditorApplication.isPlaying = true;
        }

        public static void RecordExamThreeVideos()
        {
            foreach (var d in new[] { "/tmp/video_frames_photo", "/tmp/video_frames_stage1", "/tmp/video_frames_stage2" })
            {
                if (Directory.Exists(d)) Directory.Delete(d, true);
                Directory.CreateDirectory(d);
            }

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(PhotoOnlyKey, false);
            SessionState.SetBool(ClassroomOnlyKey, false);
            SessionState.SetBool(QuickFixKey, false);
            SessionState.SetBool(RecordStudyVideoKey, false);
            SessionState.SetBool(RecordThreeVideosKey, false);
            SessionState.SetBool(PackingOnlyKey, false);
            SessionState.SetBool(RecordThreeVideosKey, true);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.10f, 1f);
            camGo.tag = "MainCamera";

            EditorApplication.isPlaying = true;
        }

        public static void RecordStudyNightVideo()
        {
            if (Directory.Exists(VideoFramesDir)) Directory.Delete(VideoFramesDir, true);
            Directory.CreateDirectory(VideoFramesDir);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, true);
            SessionState.SetBool(PhotoOnlyKey, false);
            SessionState.SetBool(ClassroomOnlyKey, false);
            SessionState.SetBool(QuickFixKey, false);
            SessionState.SetBool(RecordStudyVideoKey, true);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.10f, 1f);
            camGo.tag = "MainCamera";

            EditorApplication.isPlaying = true;
        }

        static void StartVerify(bool exitBatch, bool photoOnly = false, bool classroomOnly = false)
        {
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetBool(PhotoOnlyKey, photoOnly);
            SessionState.SetBool(ClassroomOnlyKey, classroomOnly);
            SessionState.SetBool(QuickFixKey, false);
            SessionState.SetBool(RecordStudyVideoKey, false);
            SessionState.SetBool(RecordThreeVideosKey, false);
            SessionState.SetBool(PackingOnlyKey, false);
            SessionState.SetBool(AllPixelScreensKey, false);
            SessionState.SetBool(PolishVerifyKey, false);
            SessionState.SetBool(HealthAuditKey, false);
            step = 0;
            waitFrames = 0;
            passed = 0;
            failed = 0;
            log.Clear();

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 1f);
            camGo.tag = "MainCamera";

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

            if (waitFrames > 0) { waitFrames--; return; }

            try
            {
                switch (step)
                {
                    case 0:
                    {
                        var slot = SaveSlotData.CreateNew(1, new PlayerProfile { playerName = "SinhVienTest" });
                        // Equip Gacha MU jersey to prove minigames reflect the player's actual equipped outfit!
                        slot.equippedOutfitId = GameIds.ITEM_OUTFIT_MU;
                        slot.profile.outfitId = GameIds.ITEM_OUTFIT_MU;
                        GameSession.Instance.LoadSlot(slot);

                        var stats = PlayerStatsManager.EnsureInstance();
                        stats.AddKnowledge(300, "Verify300");
                        Assert(GameSession.Instance.CurrentSlot.IsFinalExamUnlocked, "300 Knowledge unlocks Final Exam schedule");

                        var qm = RepeatableQuestManager.EnsureInstance();
                        bool canStudy = qm.CanStartQuest(GameIds.RQ_03, out string reason);
                        Assert(!canStudy, $"RQ-03 locked after 300 Knowledge ({reason})");

                        mgr = FinalExamManager.EnsureInstance();
                        if (SessionState.GetBool(PhotoOnlyKey, false))
                        {
                            GameSession.Instance.CurrentSlot.examStudiedAtDorm = true;
                            mgr.StartPhotoShopBubbleShooter();
                            waitFrames = 6;
                            step = 200;
                            break;
                        }
                        if (SessionState.GetBool(HealthAuditKey, false))
                        {
                            if (!logHooked) { Application.logMessageReceived += OnUnityLog; logHooked = true; }
                            Assert(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu", "MainMenu loaded cleanly");
                            waitFrames = 15;
                            step = 800;
                            break;
                        }
                        if (SessionState.GetBool(PolishVerifyKey, false))
                        {
                            // Fire state changed so CampusExpansionController + all FinalExam WorldQuestBeacons refresh for 300 Knowledge!
                            GameEventManager.RaiseFinalExamStateChanged();
                            var shop = UnityEngine.Object.FindAnyObjectByType<FinalExamPhotoShopInteractable>();
                            var shopBeacon = shop != null ? shop.GetComponent<WorldQuestBeacon>() : null;
                            Assert(shopBeacon != null && shopBeacon.IsBeaconVisible, "Yellow [!] beacon visible above Tiệm Photocopy Thời Đại");
                            var objDetail = GameObject.Find("ObjectiveCard")?.transform.Find("ObjectiveDetail")?.GetComponent<TMPro.TextMeshProUGUI>();
                            Assert(objDetail != null && objDetail.text.Contains("P.204"), $"ObjectiveCard updated for Final Exam Week ({objDetail?.text})");

                            var player = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Character.PlayerExplorer>();
                            if (player != null) player.transform.position = new Vector3(-11.4f, -22.5f, 0f);
                            var cam = Camera.main;
                            if (cam != null) cam.transform.position = new Vector3(-13.8f, -22.0f, cam.transform.position.z);
                            waitFrames = 6;
                            step = 700;
                            break;
                        }
                        if (SessionState.GetBool(AllPixelScreensKey, false))
                        {
                            // Hide intro title/cutscene banners so the pixel Photo Shop building on campus is 100% unobstructed!
                            foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                            {
                                if (c != null && (c.gameObject.name.Contains("Intro") || c.gameObject.name.Contains("Title") || c.gameObject.name.Contains("Cutscene")))
                                    c.gameObject.SetActive(false);
                            }
                            var shop = UnityEngine.Object.FindAnyObjectByType<FinalExamPhotoShopInteractable>();
                            Assert(shop != null && shop.CanInteract, "Pixel Campus_TiemPhotoThoiDai spawned & interactable");
                            var player = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Character.PlayerExplorer>();
                            if (player != null) player.transform.position = new Vector3(-11.4f, -22.5f, 0f);
                            var cam = Camera.main;
                            if (cam != null) cam.transform.position = new Vector3(-13.8f, -22.2f, cam.transform.position.z);
                            waitFrames = 8;
                            step = 600;
                            break;
                        }
                        if (SessionState.GetBool(PackingOnlyKey, false))
                        {
                            var sl = GameSession.Instance.CurrentSlot;
                            sl.examStudiedAtDorm = true;
                            sl.examStageCompleted = 3; // Direct to Packing Vali — Portal removed!
                            mgr.StartPackingForHome();
                            waitFrames = 6;
                            step = 500;
                            break;
                        }
                        if (SessionState.GetBool(RecordThreeVideosKey, false))
                        {
                            GameSession.Instance.CurrentSlot.examStudiedAtDorm = true;
                            var recGo = new GameObject("ThreeExamVideosRecorder");
                            var rec = recGo.AddComponent<ExamThreeVideosRecorderRunner>();
                            rec.Begin(mgr, ok =>
                            {
                                Assert(ok, "Recorded all 3 gameplay videos (Photo Shop, Stage 1, Stage 2)");
                                Finish();
                            });
                            step = 999;
                            break;
                        }
                        if (SessionState.GetBool(RecordStudyVideoKey, false))
                        {
                            mgr.StartNightStudy();
                            var recGo = new GameObject("StudyNightVideoRecorder");
                            var rec = recGo.AddComponent<StudyNightVideoRecorderRunner>();
                            rec.Begin(mgr.GetComponent<FinalExamStudyNightMinigame>(), VideoFramesDir, ok =>
                            {
                                Assert(ok, "Recorded full Night Study gameplay video frames (0% -> 100%)");
                                Finish();
                            });
                            step = 999; // Hand off control to coroutine runner
                            break;
                        }
                        if (SessionState.GetBool(QuickFixKey, false))
                        {
                            var shop = UnityEngine.Object.FindAnyObjectByType<FinalExamPhotoShopInteractable>();
                            Assert(shop != null && shop.CanInteract, "Campus_TiemPhotoThoiDai spawned & interactable");
                            if (shop != null)
                            {
                                var visSr = shop.GetComponentInChildren<SpriteRenderer>();
                                float minY = visSr != null ? visSr.bounds.min.y : shop.transform.position.y;
                                Assert(minY >= -24.55f, $"Photo shop bottom ({minY:F2}) is inside south map boundary (-24.5)");
                            }
                            var player = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Character.PlayerExplorer>();
                            if (player != null) player.transform.position = new Vector3(-11.2f, -22.5f, 0f);
                            var cam = Camera.main;
                            if (cam != null) cam.transform.position = new Vector3(-13.5f, -21.8f, cam.transform.position.z);
                            waitFrames = 8;
                            step = 400;
                            break;
                        }
                        if (SessionState.GetBool(ClassroomOnlyKey, false))
                        {
                            GameSession.Instance.CurrentSlot.examStudiedAtDorm = true;
                            mgr.TryStartNextClassroomExam(); // Stage 1 (12 seated desks, random seat!)
                            waitFrames = 6;
                            step = 300;
                            break;
                        }
                        mgr.StartNightStudy();
                        waitFrames = 6;
                        step = 1;
                        break;
                    }
                    case 1:
                    {
                        Capture("ingame_01_study_night.png");
                        Assert(GameObject.Find("FinalExamStudyNightCanvas") != null, "Night Study UI rendered");
                        waitFrames = 4; // wait for CaptureScreenshot flush!
                        step = 101;
                        break;
                    }
                    case 101:
                    {
                        var sn = mgr.GetComponent<FinalExamStudyNightMinigame>();
                        if (sn != null) sn.SnapActionFrameForTest("coffee", 3, "+42% Tỉnh táo");
                        waitFrames = 3;
                        step = 102;
                        break;
                    }
                    case 102:
                    {
                        Capture("ingame_01b_study_drinking.png");
                        waitFrames = 4;
                        step = 103;
                        break;
                    }
                    case 103:
                    {
                        var sn = mgr.GetComponent<FinalExamStudyNightMinigame>();
                        if (sn != null) sn.SnapActionFrameForTest("tea", 0, "+24% Tỉnh táo (Trà êm)");
                        waitFrames = 3;
                        step = 104;
                        break;
                    }
                    case 104:
                    {
                        Capture("ingame_01c_study_tea.png");
                        waitFrames = 4;
                        step = 2;
                        break;
                    }
                    case 2:
                    {
                        DestroyCanvas("FinalExamStudyNightCanvas");
                        GameSession.Instance.CurrentSlot.examStudiedAtDorm = true;
                        mgr.StartPhotoShopBubbleShooter();
                        waitFrames = 6;
                        step = 3;
                        break;
                    }
                    case 3:
                    {
                        Capture("ingame_02_photo_bubble.png");
                        Assert(GameObject.Find("FinalExamPhotoBubbleCanvas") != null, "Photo Shop Bubble Shooter UI rendered");
                        waitFrames = 4;
                        step = 4;
                        break;
                    }
                    case 4:
                    {
                        DestroyCanvas("FinalExamPhotoBubbleCanvas");
                        mgr.TryStartNextClassroomExam(); // Stage 1 — real classroom seat selection!
                        waitFrames = 6;
                        step = 5;
                        break;
                    }
                    case 5:
                    {
                        Capture("ingame_03_exam_stage1_seat.png");
                        Assert(GameObject.Find("FinalExamStage1Canvas") != null, "Stage 1 Real Classroom Seat Selection rendered");
                        waitFrames = 4;
                        step = 6;
                        break;
                    }
                    case 6:
                    {
                        // Sit at back seat (index 4) to capture live Stage 1 exam with Proctor + AI phone!
                        var s1 = mgr.GetComponent<FinalExamStage1Minigame>();
                        if (s1 != null) s1.SelectSeatForTest(4);
                        waitFrames = 6;
                        step = 7;
                        break;
                    }
                    case 7:
                    {
                        Capture("ingame_04_exam_stage1_live.png");
                        waitFrames = 4;
                        step = 8;
                        break;
                    }
                    case 8:
                    {
                        DestroyCanvas("FinalExamStage1Canvas");
                        var slot = GameSession.Instance.CurrentSlot;
                        slot.examStageCompleted = 1;
                        slot.lastExamAttemptDay = 0;
                        mgr.TryStartNextClassroomExam(); // Stage 2 — real classroom!
                        waitFrames = 6;
                        step = 9;
                        break;
                    }
                    case 9:
                    {
                        var s2 = mgr.GetComponent<FinalExamStage2Minigame>();
                        if (s2 != null) s2.SelectSeatForTest(2); // Sit next to Vy!
                        waitFrames = 6;
                        step = 10;
                        break;
                    }
                    case 10:
                    {
                        Capture("ingame_05_exam_stage2_live.png");
                        Assert(GameObject.Find("FinalExamStage2Canvas") != null, "Stage 2 Real Classroom Patrol + Vision Cone rendered");
                        waitFrames = 4;
                        step = 11;
                        break;
                    }
                    case 11:
                    {
                        DestroyCanvas("FinalExamStage2Canvas");
                        var slot = GameSession.Instance.CurrentSlot;
                        slot.examStageCompleted = 3;
                        slot.examPortalChecked = true;
                        mgr.StartPackingForHome();
                        waitFrames = 6;
                        step = 12;
                        break;
                    }
                    case 12:
                    {
                        Capture("ingame_06_packing_box.png");
                        Assert(GameObject.Find("FinalExamPackingCanvas") != null, "Packing Styrofoam Box UI rendered");
                        waitFrames = 4;
                        step = 13;
                        break;
                    }
                    case 200:
                    {
                        Capture("ingame_photo_v2_aim.png");
                        Assert(GameObject.Find("FinalExamPhotoBubbleCanvas") != null, "PhotoV2 Aiming UI rendered");
                        waitFrames = 4;
                        step = 201;
                        break;
                    }
                    case 201:
                    {
                        var pm = mgr.GetComponent<FinalExamPhotoBubbleMinigame>();
                        if (pm != null) pm.SnapStateForTest("win", 0, 10000);
                        waitFrames = 4;
                        step = 202;
                        break;
                    }
                    case 202:
                    {
                        Capture("ingame_photo_v2_win.png");
                        waitFrames = 4;
                        step = 203;
                        break;
                    }
                    case 203:
                    {
                        DestroyCanvas("FinalExamPhotoBubbleCanvas");
                        Finish();
                        break;
                    }
                    case 300:
                    {
                        var s1 = mgr.GetComponent<FinalExamStage1Minigame>();
                        if (s1 != null) s1.SnapPreviewForTest(13, 24f, true);
                        waitFrames = 4;
                        step = 304;
                        break;
                    }
                    case 304:
                    {
                        Capture("ingame_classroom_stage1.png");
                        Assert(GameObject.Find("FinalExamStage1Canvas") != null, "Isometric Stage 1 rendered");
                        waitFrames = 4;
                        step = 301;
                        break;
                    }
                    case 301:
                    {
                        DestroyCanvas("FinalExamStage1Canvas");
                        var sl = GameSession.Instance.CurrentSlot;
                        sl.examStageCompleted = 1;
                        sl.lastExamAttemptDay = 0;
                        mgr.TryStartNextClassroomExam(); // Stage 2 isometric!
                        waitFrames = 6;
                        step = 302;
                        break;
                    }
                    case 302:
                    {
                        var s2 = mgr.GetComponent<FinalExamStage2Minigame>();
                        if (s2 != null) s2.SnapPreviewForTest(12, 3, 75f, true);
                        waitFrames = 4;
                        step = 305;
                        break;
                    }
                    case 305:
                    {
                        Capture("ingame_classroom_stage2.png");
                        Assert(GameObject.Find("FinalExamStage2Canvas") != null, "Isometric Stage 2 passing rendered");
                        waitFrames = 4;
                        step = 306;
                        break;
                    }
                    case 306:
                    {
                        var s2 = mgr.GetComponent<FinalExamStage2Minigame>();
                        if (s2 != null)
                        {
                            s2.SnapPreviewForTest(12, 3, 75f, false);
                            s2.ForceProctorPhaseForTest(2, 99f); // Proctor patrolling / looking down -> sharp high-res sprite!
                        }
                        waitFrames = 4;
                        step = 307;
                        break;
                    }
                    case 307:
                    {
                        Capture("ingame_classroom_stage2_looking.png");
                        waitFrames = 4;
                        step = 303;
                        break;
                    }
                    case 303:
                    {
                        DestroyCanvas("FinalExamStage2Canvas");
                        Finish();
                        break;
                    }
                    case 400:
                    {
                        Capture("verify_fix_photoshop_campus.png");
                        waitFrames = 4;
                        step = 401;
                        break;
                    }
                    case 401:
                    {
                        mgr.StartNightStudy();
                        waitFrames = 6;
                        step = 402;
                        break;
                    }
                    case 402:
                    {
                        // Verify all exploration HUD canvases are hidden while Night Study is open!
                        var allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                        int nonExamVisible = 0;
                        foreach (var c in allCanvases)
                        {
                            if (c != null && c.enabled && !c.gameObject.name.StartsWith("FinalExam"))
                                nonExamVisible++;
                        }
                        Assert(nonExamVisible == 0, $"Exclusive minigame screen hides all other HUD canvases (remaining visible={nonExamVisible})");

                        var studyCanvas = GameObject.Find("FinalExamStudyNightCanvas");
                        bool allNavNone = true;
                        if (studyCanvas != null)
                        {
                            foreach (var b in studyCanvas.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                                if (b.navigation.mode != UnityEngine.UI.Navigation.Mode.None) allNavNone = false;
                        }
                        Assert(allNavNone, "All Night Study buttons have Navigation.Mode.None (Space never re-triggers Tea/Coffee)");
                        Capture("verify_fix_study_clean.png");
                        waitFrames = 4;
                        step = 403;
                        break;
                    }
                    case 403:
                    {
                        DestroyCanvas("FinalExamStudyNightCanvas");
                        waitFrames = 4;
                        step = 404;
                        break;
                    }
                    case 404:
                    {
                        var allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                        int restored = 0;
                        foreach (var c in allCanvases)
                            if (c != null && c.enabled) restored++;
                        Assert(restored > 0, $"Exploration HUD canvases cleanly restored after minigame close (count={restored})");
                        Finish();
                        break;
                    }
                    case 500:
                    {
                        var pk = mgr.GetComponent<FinalExamPackingMinigame>();
                        if (pk != null) pk.SnapStateForTest(new Vector2(0.36f, 0.34f), 3, 1, false);
                        waitFrames = 4;
                        step = 501;
                        break;
                    }
                    case 501:
                    {
                        Capture("ingame_packing_carrying.png");
                        Assert(GameObject.Find("FinalExamPackingCanvas") != null, "Packing Vali Walk-Around UI rendered");
                        waitFrames = 4;
                        step = 502;
                        break;
                    }
                    case 502:
                    {
                        var pk = mgr.GetComponent<FinalExamPackingMinigame>();
                        if (pk != null) pk.SnapStateForTest(new Vector2(0.30f, 0.30f), -1, 4, true);
                        waitFrames = 4;
                        step = 503;
                        break;
                    }
                    case 503:
                    {
                        Capture("ingame_packing_done.png");
                        waitFrames = 4;
                        step = 504;
                        break;
                    }
                    case 504:
                    {
                        DestroyCanvas("FinalExamPackingCanvas");
                        Finish();
                        break;
                    }
                    case 600:
                    {
                        // Hide all exploration overlay canvases (intro letterbox, HUD) purely for an unobstructed close-up of the pixel Photo Shop building!
                        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        {
                            if (c != null && !c.gameObject.name.StartsWith("FinalExam"))
                                c.enabled = false;
                        }
                        waitFrames = 2;
                        step = 615;
                        break;
                    }
                    case 615:
                    {
                        Capture("pixel_01_campus_photoshop.png");
                        waitFrames = 4;
                        step = 601;
                        break;
                    }
                    case 601:
                    {
                        mgr.StartNightStudy();
                        var st = mgr.GetComponent<FinalExamStudyNightMinigame>();
                        if (st != null) st.DismissIntroForTest();
                        waitFrames = 6;
                        step = 602;
                        break;
                    }
                    case 602:
                    {
                        Capture("pixel_02_study_night.png");
                        Assert(GameObject.Find("FinalExamStudyNightCanvas") != null, "Pixel Study Night rendered");
                        waitFrames = 4;
                        step = 603;
                        break;
                    }
                    case 603:
                    {
                        DestroyCanvas("FinalExamStudyNightCanvas");
                        GameSession.Instance.CurrentSlot.examStudiedAtDorm = true;
                        mgr.StartPhotoShopBubbleShooter();
                        var pm = mgr.GetComponent<FinalExamPhotoBubbleMinigame>();
                        if (pm != null) pm.DismissIntroForTest();
                        waitFrames = 6;
                        step = 604;
                        break;
                    }
                    case 604:
                    {
                        Capture("pixel_03_photo_minigame.png");
                        Assert(GameObject.Find("FinalExamPhotoBubbleCanvas") != null, "Pixel Photo Bubble Shooter rendered");
                        waitFrames = 4;
                        step = 605;
                        break;
                    }
                    case 605:
                    {
                        DestroyCanvas("FinalExamPhotoBubbleCanvas");
                        var sl = GameSession.Instance.CurrentSlot;
                        sl.examStageCompleted = 0;
                        sl.lastExamAttemptDay = 0;
                        mgr.TryStartNextClassroomExam();
                        waitFrames = 6;
                        step = 606;
                        break;
                    }
                    case 606:
                    {
                        var s1 = mgr.GetComponent<FinalExamStage1Minigame>();
                        if (s1 != null) s1.SnapPreviewForTest(13, 35f, true);
                        waitFrames = 4;
                        step = 607;
                        break;
                    }
                    case 607:
                    {
                        Capture("pixel_04_stage1.png");
                        Assert(GameObject.Find("FinalExamStage1Canvas") != null, "Pixel Stage 1 rendered");
                        waitFrames = 4;
                        step = 608;
                        break;
                    }
                    case 608:
                    {
                        DestroyCanvas("FinalExamStage1Canvas");
                        var sl = GameSession.Instance.CurrentSlot;
                        sl.examStageCompleted = 1;
                        sl.lastExamAttemptDay = 0;
                        mgr.TryStartNextClassroomExam();
                        waitFrames = 6;
                        step = 609;
                        break;
                    }
                    case 609:
                    {
                        var s2 = mgr.GetComponent<FinalExamStage2Minigame>();
                        if (s2 != null) s2.SnapPreviewForTest(12, 3, 72f, true);
                        waitFrames = 4;
                        step = 610;
                        break;
                    }
                    case 610:
                    {
                        Capture("pixel_05_stage2.png");
                        Assert(GameObject.Find("FinalExamStage2Canvas") != null, "Pixel Stage 2 rendered");
                        waitFrames = 4;
                        step = 611;
                        break;
                    }
                    case 611:
                    {
                        DestroyCanvas("FinalExamStage2Canvas");
                        var sl = GameSession.Instance.CurrentSlot;
                        sl.examStageCompleted = 3;
                        mgr.StartPackingForHome();
                        waitFrames = 6;
                        step = 612;
                        break;
                    }
                    case 612:
                    {
                        var pk = mgr.GetComponent<FinalExamPackingMinigame>();
                        if (pk != null) pk.SnapStateForTest(new Vector2(0.36f, 0.34f), 3, 1, false);
                        waitFrames = 4;
                        step = 613;
                        break;
                    }
                    case 613:
                    {
                        Capture("pixel_06_packing.png");
                        Assert(GameObject.Find("FinalExamPackingCanvas") != null, "Pixel Packing Vali rendered");
                        waitFrames = 4;
                        step = 614;
                        break;
                    }
                    case 614:
                    {
                        DestroyCanvas("FinalExamPackingCanvas");
                        Finish();
                        break;
                    }
                    case 700:
                    {
                        // Hide only the opening letterbox/cutscene canvas while KEEPING ObjectiveCard & HUD visible!
                        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                        {
                            if (c == null) continue;
                            var n = c.gameObject.name;
                            if (n.Contains("Letterbox") || n.Contains("Arrival") || n.Contains("Intro") || n.Contains("Cutscene") || n.Contains("Flyover"))
                                c.enabled = false;
                        }
                        waitFrames = 2;
                        step = 701;
                        break;
                    }
                    case 701:
                    {
                        Capture("verify_new_01_campus_beacon_and_hud.png");
                        waitFrames = 4;
                        step = 702;
                        break;
                    }
                    case 702:
                    {
                        mgr.StartNightStudy();
                        var st = mgr.GetComponent<FinalExamStudyNightMinigame>();
                        if (st != null) st.SetDaytimeForTest(true);
                        waitFrames = 6;
                        step = 703;
                        break;
                    }
                    case 703:
                    {
                        Capture("verify_new_02_study_daytime_intro.png");
                        Assert(GameObject.Find("FinalExamModalOverlay") != null, "Cozy Intro Instruction Card rendered");
                        waitFrames = 4;
                        step = 712;
                        break;
                    }
                    case 712:
                    {
                        var st = mgr.GetComponent<FinalExamStudyNightMinigame>();
                        if (st != null) st.DismissIntroForTest();
                        waitFrames = 4;
                        step = 704;
                        break;
                    }
                    case 704:
                    {
                        Capture("verify_new_03_study_daytime_live.png");
                        waitFrames = 4;
                        step = 705;
                        break;
                    }
                    case 705:
                    {
                        DestroyCanvas("FinalExamStudyNightCanvas");
                        GameSession.Instance.CurrentSlot.examStudiedAtDorm = true;
                        mgr.StartPhotoShopBubbleShooter();
                        waitFrames = 6;
                        step = 706;
                        break;
                    }
                    case 706:
                    {
                        var pm = mgr.GetComponent<FinalExamPhotoBubbleMinigame>();
                        if (pm != null)
                        {
                            pm.SnapStateForTest("win", 0, 10000);
                            pm.ShowResultForTest(true);
                        }
                        waitFrames = 4;
                        step = 707;
                        break;
                    }
                    case 707:
                    {
                        Capture("verify_new_04_photo_victory_card.png");
                        Assert(GameObject.Find("FinalExamModalOverlay") != null, "Photo Shop Victory Result Card rendered");
                        waitFrames = 4;
                        step = 708;
                        break;
                    }
                    case 708:
                    {
                        DestroyCanvas("FinalExamPhotoBubbleCanvas");
                        GameSession.Instance.CurrentSlot.examStageCompleted = 3;
                        mgr.StartPackingForHome();
                        waitFrames = 6;
                        step = 709;
                        break;
                    }
                    case 709:
                    {
                        var pk = mgr.GetComponent<FinalExamPackingMinigame>();
                        if (pk != null)
                        {
                            pk.SnapStateForTest(new Vector2(0.30f, 0.30f), -1, 4, true);
                            pk.ShowResultForTest();
                        }
                        waitFrames = 4;
                        step = 710;
                        break;
                    }
                    case 710:
                    {
                        Capture("verify_new_05_packing_victory_card.png");
                        waitFrames = 4;
                        step = 711;
                        break;
                    }
                    case 711:
                    {
                        DestroyCanvas("FinalExamPackingCanvas");
                        Finish();
                        break;
                    }
                    case 800:
                    {
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Scene_DormStreet");
                        waitFrames = 20;
                        step = 801;
                        break;
                    }
                    case 801:
                    {
                        var slot = GameSession.Instance.CurrentSlot;
                        Assert(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Scene_DormStreet", "Scene_DormStreet loaded cleanly");
                        GameEventManager.RaiseFinalExamStateChanged();
                        var desk = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.DormStreet.DormDeskInteractable>();
                        Assert(desk != null, "DormDeskInteractable present in Scene_DormStreet");
                        // Open & refresh Phone + PhoneJobsAppUI
                        var phone = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Chapter1.PhoneOverlayUI>(FindObjectsInactive.Include);
                        if (phone != null) { phone.Open(); phone.Close(); }
                        waitFrames = 10;
                        step = 802;
                        break;
                    }
                    case 802:
                    {
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Scene_Campus");
                        waitFrames = 20;
                        step = 803;
                        break;
                    }
                    case 803:
                    {
                        Assert(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Scene_Campus", "Scene_Campus loaded cleanly");
                        GameEventManager.RaiseFinalExamStateChanged();
                        var phone = UnityEngine.Object.FindAnyObjectByType<HocKyDauTien.Game.Chapter1.PhoneOverlayUI>(FindObjectsInactive.Include);
                        if (phone != null) { phone.Open(); phone.Close(); }
                        // Exercise all 5 Final Exam minigames (open -> dismiss intro -> tick -> close cleanly!)
                        mgr = FinalExamManager.EnsureInstance();
                        mgr.StartNightStudy();
                        mgr.GetComponent<FinalExamStudyNightMinigame>()?.DismissIntroForTest();
                        waitFrames = 8;
                        step = 804;
                        break;
                    }
                    case 804:
                    {
                        DestroyCanvas("FinalExamStudyNightCanvas");
                        GameSession.Instance.CurrentSlot.examStudiedAtDorm = true;
                        mgr.StartPhotoShopBubbleShooter();
                        mgr.GetComponent<FinalExamPhotoBubbleMinigame>()?.DismissIntroForTest();
                        waitFrames = 8;
                        step = 805;
                        break;
                    }
                    case 805:
                    {
                        DestroyCanvas("FinalExamPhotoBubbleCanvas");
                        GameSession.Instance.CurrentSlot.examStageCompleted = 0;
                        GameSession.Instance.CurrentSlot.lastExamAttemptDay = 0;
                        mgr.TryStartNextClassroomExam();
                        mgr.GetComponent<FinalExamStage1Minigame>()?.DismissIntroForTest();
                        waitFrames = 8;
                        step = 806;
                        break;
                    }
                    case 806:
                    {
                        DestroyCanvas("FinalExamStage1Canvas");
                        GameSession.Instance.CurrentSlot.examStageCompleted = 1;
                        GameSession.Instance.CurrentSlot.lastExamAttemptDay = 0;
                        mgr.TryStartNextClassroomExam();
                        mgr.GetComponent<FinalExamStage2Minigame>()?.DismissIntroForTest();
                        waitFrames = 8;
                        step = 807;
                        break;
                    }
                    case 807:
                    {
                        DestroyCanvas("FinalExamStage2Canvas");
                        GameSession.Instance.CurrentSlot.examStageCompleted = 3;
                        mgr.StartPackingForHome();
                        mgr.GetComponent<FinalExamPackingMinigame>()?.DismissIntroForTest();
                        waitFrames = 8;
                        step = 808;
                        break;
                    }
                    case 808:
                    {
                        DestroyCanvas("FinalExamPackingCanvas");
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Scene_HometownStation");
                        waitFrames = 20;
                        step = 809;
                        break;
                    }
                    case 809:
                    {
                        Assert(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Scene_HometownStation", "Scene_HometownStation loaded cleanly");
                        UnityEngine.SceneManagement.SceneManager.LoadScene("CharacterCreate");
                        waitFrames = 15;
                        step = 810;
                        break;
                    }
                    case 810:
                    {
                        Assert(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "CharacterCreate", "CharacterCreate loaded cleanly");
                        UnityEngine.SceneManagement.SceneManager.LoadScene("Chapter1_FirstDay");
                        waitFrames = 15;
                        step = 811;
                        break;
                    }
                    case 811:
                    {
                        Assert(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Chapter1_FirstDay", "Chapter1_FirstDay loaded cleanly");
                        Assert(capturedErrors.Count == 0, $"ZERO runtime Errors/Exceptions across ALL 6 scenes & 5 Final Exam minigames (found={capturedErrors.Count})");
                        if (capturedErrors.Count > 0)
                        {
                            foreach (var err in capturedErrors)
                                Debug.Log("[HEALTH_AUDIT_FOUND] " + err);
                        }
                        if (logHooked) { Application.logMessageReceived -= OnUnityLog; logHooked = false; }
                        Finish();
                        break;
                    }
                    case 999:
                        break;
                    case 13:
                    {
                        DestroyCanvas("FinalExamPackingCanvas");
                        Finish();
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                failed++;
                log.Add("  [EXCEPTION] " + ex);
                Finish();
            }
        }

        static void Capture(string fileName)
        {
            Directory.CreateDirectory(OutDir);
            string fullPath = Path.Combine(OutDir, fileName);
            ScreenCapture.CaptureScreenshot(fullPath);
            Debug.Log("[FinalExamVerifier] Captured: " + fullPath);
        }

        static void DestroyCanvas(string canvasName)
        {
            var go = GameObject.Find(canvasName);
            if (go != null) UnityEngine.Object.Destroy(go);
            InputContextManager.ResetToExploration();
        }

        static void Finish()
        {
            SessionState.SetBool(ActiveKey, false);
            bool exitBatch = SessionState.GetBool(BatchKey, false);

            Debug.Log($"=== FinalExamVerifier DONE: {passed} passed, {failed} failed ===\n" + string.Join("\n", log));
            EditorApplication.isPlaying = false;

            if (exitBatch)
                EditorApplication.Exit(failed > 0 ? 1 : 0);
        }
    }

    /// <summary>
    /// Plays through FinalExamStudyNightMinigame live (Space taps -> Coffee -> Space taps -> Tea -> Space taps -> 100%)
    /// and captures every rendered frame cleanly at end-of-frame for MP4 encoding.
    /// </summary>
    public sealed class StudyNightVideoRecorderRunner : MonoBehaviour
    {
        public void Begin(FinalExamStudyNightMinigame minigame, string framesDir, Action<bool> onDone)
        {
            StartCoroutine(RecordRoutine(minigame, framesDir, onDone));
        }

        System.Collections.IEnumerator RecordRoutine(FinalExamStudyNightMinigame mg, string framesDir, Action<bool> onDone)
        {
            yield return null;
            yield return null;

            int frameIdx = 0;
            bool coffeeUsed = false;
            bool teaUsed = false;
            int tapCooldown = 0;

            void CaptureFrame()
            {
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (tex != null)
                {
                    byte[] png = tex.EncodeToPNG();
                    UnityEngine.Object.Destroy(tex);
                    File.WriteAllBytes(Path.Combine(framesDir, $"frame_{frameIdx:D4}.png"), png);
                    frameIdx++;
                }
            }

            // Phase 1: 10 frames showing initial typing pose (both hands on keyboard, NO teacup!)
            for (int i = 0; i < 10 && mg != null && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                CaptureFrame();
            }

            // Phase 2: Play through naturally to 100% Thuộc bài (Space taps -> Coffee -> Space taps -> Tea -> Space taps -> 100%)
            int safety = 0;
            while (mg != null && mg.IsRunning && safety < 260)
            {
                safety++;

                // Drink Iced Coffee when alertness drops below 52% (or at >= 28% progress)
                if (!coffeeUsed && (mg.Alertness <= 52f || mg.Progress >= 28f))
                {
                    coffeeUsed = true;
                    mg.SimulateCoffeeForTest();
                    for (int k = 0; k < 16 && mg != null && mg.IsRunning; k++)
                    {
                        yield return new WaitForEndOfFrame();
                        CaptureFrame();
                    }
                    continue;
                }

                // Drink Hot Tea when alertness drops below 50% after coffee (or at >= 60% progress)
                if (coffeeUsed && !teaUsed && (mg.Alertness <= 50f || mg.Progress >= 60f))
                {
                    teaUsed = true;
                    mg.SimulateTeaForTest();
                    for (int k = 0; k < 16 && mg != null && mg.IsRunning; k++)
                    {
                        yield return new WaitForEndOfFrame();
                        CaptureFrame();
                    }
                    continue;
                }

                // Safety second sip of coffee/tea if alertness gets low near finish
                if (coffeeUsed && teaUsed && mg.Alertness <= 36f)
                {
                    mg.SimulateCoffeeForTest();
                    for (int k = 0; k < 12 && mg != null && mg.IsRunning; k++)
                    {
                        yield return new WaitForEndOfFrame();
                        CaptureFrame();
                    }
                    continue;
                }

                // Human-paced [SPACE] study taps every 2 frames so progress climbs smoothly to 100%
                if (tapCooldown <= 0)
                {
                    mg.SimulateStudyTapForTest();
                    tapCooldown = 1;
                }
                else
                {
                    tapCooldown--;
                }

                yield return new WaitForEndOfFrame();
                CaptureFrame();
            }

            // Capture 8 final frames after reaching 100%
            for (int i = 0; i < 8; i++)
            {
                yield return new WaitForEndOfFrame();
                CaptureFrame();
            }

            Debug.Log($"[StudyNightVideoRecorder] Captured {frameIdx} frames to {framesDir} (finalProgress={mg?.Progress:F1}%)");
            onDone?.Invoke(frameIdx >= 60 && coffeeUsed && teaUsed && mg != null && mg.Progress >= 99.5f);
        }
    }

    /// <summary>
    /// Sequentially plays and records 3 real Unity Play Mode videos:
    /// 1) Tiệm Photocopy Thời Đại (Bubble Shooter: aim -> real popping shots -> Win holding blue Document book)
    /// 2) Chặng 1 Phòng Thi Lý Thuyết (Hold Space tra AI -> Proctor Warning/Looking hide phone -> 100% pass)
    /// 3) Chặng 2 Truyền Phao Cứu Bạn (Hold Space pass +1 Phao -> Proctor Patrol hide -> [C] Ho chiến thuật -> 6/6 pass)
    /// </summary>
    public sealed class ExamThreeVideosRecorderRunner : MonoBehaviour
    {
        public void Begin(FinalExamManager mgr, Action<bool> onDone)
        {
            StartCoroutine(RunAllThree(mgr, onDone));
        }

        void SaveFrame(string dir, ref int idx)
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.Destroy(tex);
                File.WriteAllBytes(Path.Combine(dir, $"frame_{idx:D4}.png"), png);
                idx++;
            }
        }

        System.Collections.IEnumerator RunAllThree(FinalExamManager mgr, Action<bool> onDone)
        {
            bool ok1 = false, ok2 = false, ok3 = false;

            // === VIDEO 1: TIỆM PHOTO BUBBLE SHOOTER ===
            yield return RecordPhotoShop(mgr, "/tmp/video_frames_photo", r => ok1 = r);
            yield return null;
            yield return null;

            // === VIDEO 2: CHẶNG 1 — THI LÝ THUYẾT ===
            yield return RecordStage1(mgr, "/tmp/video_frames_stage1", r => ok2 = r);
            yield return null;
            yield return null;

            // === VIDEO 3: CHẶNG 2 — TRUYỀN PHAO CỨU BẠN ===
            yield return RecordStage2(mgr, "/tmp/video_frames_stage2", r => ok3 = r);

            Debug.Log($"[ExamThreeVideosRecorder] DONE ok1={ok1}, ok2={ok2}, ok3={ok3}");
            onDone?.Invoke(ok1 && ok2 && ok3);
        }

        System.Collections.IEnumerator RecordPhotoShop(FinalExamManager mgr, string dir, Action<bool> cb)
        {
            mgr.StartPhotoShopBubbleShooter();
            var mg = mgr.GetComponent<FinalExamPhotoBubbleMinigame>();
            yield return null;
            yield return null;

            int idx = 0;
            float curAngle = 90f;
            mg.SetAimAngleForTest(curAngle);

            // 10 frames intro sweep
            for (int i = 0; i < 10 && mg.IsRunning; i++)
            {
                curAngle = Mathf.Lerp(90f, 65f, i / 9f);
                mg.SetAimAngleForTest(curAngle);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Fire 5 real aimed cluster shots!
            for (int shot = 0; shot < 5 && mg.IsRunning && !mg.IsEndLock; shot++)
            {
                float targetAngle = shot % 2 == 0 ? 74f : 108f;
                int color = shot % 5;
                if (mg.TryFindGoodShotForTest(out float foundAng, out int foundCol))
                {
                    targetAngle = foundAng;
                    color = foundCol;
                }
                mg.SetCurrentColorForTest(color);

                // Smoothly rotate barrel toward targetAngle over 10 frames
                float startAng = curAngle;
                for (int s = 0; s < 10 && mg.IsRunning && !mg.IsEndLock; s++)
                {
                    curAngle = Mathf.Lerp(startAng, targetAngle, (s + 1) / 10f);
                    mg.SetAimAngleForTest(curAngle);
                    yield return new WaitForEndOfFrame();
                    SaveFrame(dir, ref idx);
                }

                // Fire!
                mg.FireForTest();
                int waitFly = 0;
                while (mg.IsRunning && !mg.IsEndLock && (mg.IsFlying || waitFly < 10) && waitFly < 24)
                {
                    waitFly++;
                    yield return new WaitForEndOfFrame();
                    SaveFrame(dir, ref idx);
                }

                // After 4th shot, top up score cleanly on 5th pop so video showcases the joyous Win celebration holding the blue book!
                if (shot == 3 && mg.Score < 9200)
                    mg.AddBonusScoreForTest(9200 - mg.Score);
            }

            // Guarantee Win state if 5 shots scored slightly under 10000
            if (mg.IsRunning && !mg.IsEndLock)
                mg.AddBonusScoreForTest(Mathf.Max(800, 10000 - mg.Score));

            // Capture 22 frames of joyous Win animation holding blue TÀI LIỆU book!
            for (int i = 0; i < 22 && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            var c = GameObject.Find("FinalExamPhotoBubbleCanvas");
            if (c != null) UnityEngine.Object.Destroy(c);
            InputContextManager.ResetToExploration();
            Debug.Log($"[ExamThreeVideosRecorder] PhotoShop frames={idx}, score={mg.Score}");
            cb?.Invoke(idx >= 80);
        }

        System.Collections.IEnumerator RecordStage1(FinalExamManager mgr, string dir, Action<bool> cb)
        {
            var slot = GameSession.Instance.CurrentSlot;
            slot.examStageCompleted = 0;
            slot.lastExamAttemptDay = 0;
            mgr.TryStartNextClassroomExam();
            var mg = mgr.GetComponent<FinalExamStage1Minigame>();
            yield return null;
            yield return null;

            // Boost AI fill rate slightly for snappy ~9s video demo (still 100% real Update logic!)
            mg.SetAiSpeedMultForTest(2.4f);
            mg.ForceProctorPhaseForTest(0); // WritingBack (Safe)
            int idx = 0;

            // 8 frames idle writing
            mg.SetTestHoldSpace(false);
            for (int i = 0; i < 8 && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Hold [SPACE] tra AI while proctor writes back (~28 frames -> ~40% progress)
            mg.SetTestHoldSpace(true);
            for (int i = 0; i < 28 && mg.IsRunning; i++)
            {
                if (!mg.IsProctorSafe) mg.SetTestHoldSpace(false);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Proctor Warning [!] -> player immediately hides phone!
            mg.ForceProctorPhaseForTest(1); // Warning
            mg.SetTestHoldSpace(false);
            for (int i = 0; i < 12 && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Proctor Looking down at class -> player stays safe pretending to write!
            mg.ForceProctorPhaseForTest(2); // Looking
            mg.SetTestHoldSpace(false);
            for (int i = 0; i < 18 && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Proctor turns back to chalkboard -> player resumes tra AI all the way to 100%!
            mg.ForceProctorPhaseForTest(0);
            mg.SetTestHoldSpace(true);
            int guard = 0;
            while (mg.IsRunning && guard < 90)
            {
                guard++;
                if (!mg.IsProctorSafe) mg.ForceProctorPhaseForTest(0);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            mg.SetTestHoldSpace(false);
            var c = GameObject.Find("FinalExamStage1Canvas");
            if (c != null) UnityEngine.Object.Destroy(c);
            InputContextManager.ResetToExploration();
            Debug.Log($"[ExamThreeVideosRecorder] Stage1 frames={idx}, finalProg={mg.Progress:F1}%");
            cb?.Invoke(idx >= 70 && mg.Progress >= 99f);
        }

        System.Collections.IEnumerator RecordStage2(FinalExamManager mgr, string dir, Action<bool> cb)
        {
            var slot = GameSession.Instance.CurrentSlot;
            slot.examStageCompleted = 1;
            slot.lastExamAttemptDay = 0;
            slot.friendlyPoints = 30;
            mgr.TryStartNextClassroomExam();
            var mg = mgr.GetComponent<FinalExamStage2Minigame>();
            yield return null;
            yield return null;

            mg.SetPassSpeedMultForTest(2.5f);
            mg.ForceProctorPhaseForTest(0); // WritingSafe
            int idx = 0;

            // 8 frames idle (both students sitting neatly with arms tucked on wooden desks!)
            mg.SetTestHoldPass(false);
            for (int i = 0; i < 8 && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Hold [SPACE] to pass first 2 cheat sheets (0/6 -> 2/6, seeing flying paper + pie dial + "+1 Phao"!)
            mg.SetTestHoldPass(true);
            int guard = 0;
            while (mg.IsRunning && mg.PassesDone < 2 && guard < 60)
            {
                guard++;
                if (!mg.IsProctorSafe) mg.ForceProctorPhaseForTest(0);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Proctor warns & starts patrolling -> player immediately tucks arms back on desk!
            mg.SetTestHoldPass(false);
            mg.ForceProctorPhaseForTest(1); // TurningWarn
            for (int i = 0; i < 10 && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            mg.ForceProctorPhaseForTest(2); // PatrollingDanger
            for (int i = 0; i < 16 && mg.IsRunning; i++)
            {
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            // Player triggers [C] Tactical Cough -> Proctor distracted & turns back to board -> pass remaining to 6/6!
            mg.TriggerCoughForTest();
            mg.SetTestHoldPass(true);
            guard = 0;
            while (mg.IsRunning && guard < 120)
            {
                guard++;
                if (!mg.IsProctorSafe) mg.ForceProctorPhaseForTest(0);
                yield return new WaitForEndOfFrame();
                SaveFrame(dir, ref idx);
            }

            mg.SetTestHoldPass(false);
            var c = GameObject.Find("FinalExamStage2Canvas");
            if (c != null) UnityEngine.Object.Destroy(c);
            InputContextManager.ResetToExploration();
            Debug.Log($"[ExamThreeVideosRecorder] Stage2 frames={idx}, passes={mg.PassesDone}");
            cb?.Invoke(idx >= 80 && mg.PassesDone >= 6);
        }
    }
}
