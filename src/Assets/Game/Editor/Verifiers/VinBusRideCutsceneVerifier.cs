using System;
using System.Collections.Generic;
using System.Globalization;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Play Mode verifier for the VinBus 08 ride cutscene through Làng Đại học and the re-oriented
    /// campus bus stop: ~7 s duration, landmark order per direction, skip, input context hand-back,
    /// single completion callback, and stop/bus placement on Scene_Campus.
    /// </summary>
    [InitializeOnLoad]
    public static class VinBusRideCutsceneVerifier
    {
        const string ActiveKey = "HKDT_VinBusRideVerify_Active";
        const string BatchKey = "HKDT_VinBusRideVerify_Batch";
        const string SceneInfoKey = "HKDT_VinBusRideVerify_SceneInfo";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static VinBusRideCutsceneVerifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/15 - Verify VinBus Ride Cutscene & Campus Stop (Play Mode)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run() => StartVerify(true);

        static void StartVerify(bool exitBatch)
        {
            SessionState.SetString(SceneInfoKey, ReadCampusStopLayout());
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, exitBatch);
            ticksWaited = 0;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        // "stopX;stopY;stopSprite;busX;busY" read from the built scene in edit mode.
        static string ReadCampusStopLayout()
        {
            const string scenePath = "Assets/Game/Scenes/Scene_Campus.unity";
            if (!System.IO.File.Exists(scenePath)) return "";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var stop = GameObject.Find("Campus_VinBus08Stop");
            var bus = GameObject.Find("Campus_VinBus08_Vehicle");
            if (stop == null || bus == null) return "";
            var sr = stop.GetComponent<SpriteRenderer>();
            string spriteName = sr != null && sr.sprite != null ? sr.sprite.name : "";
            return string.Join(";",
                stop.transform.position.x.ToString(CultureInfo.InvariantCulture),
                stop.transform.position.y.ToString(CultureInfo.InvariantCulture),
                spriteName,
                bus.transform.position.x.ToString(CultureInfo.InvariantCulture),
                bus.transform.position.y.ToString(CultureInfo.InvariantCulture));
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
            InputContextManager.ResetToExploration();

            // 1. Campus stop layout: shelter across the road (south sidewalk), back sprite facing campus,
            //    bus in the lane between the stop and the gate, horizontal spacing unchanged (4.2 units).
            var info = SessionState.GetString(SceneInfoKey, "").Split(';');
            Assert(info.Length == 5, "Scene_Campus contains Campus_VinBus08Stop and Campus_VinBus08_Vehicle");
            if (info.Length == 5)
            {
                float stopX = float.Parse(info[0], CultureInfo.InvariantCulture);
                float stopY = float.Parse(info[1], CultureInfo.InvariantCulture);
                float busX = float.Parse(info[3], CultureInfo.InvariantCulture);
                float busY = float.Parse(info[4], CultureInfo.InvariantCulture);
                Assert(stopY < -22.2f, $"Bus stop sits on the south sidewalk across the road (y={stopY:0.00})");
                Assert(info[2].Contains("back"), $"Bus stop uses the back-facing shelter sprite ({info[2]})");
                Assert(busY > stopY && busY < -20f, $"VinBus waits in the lane between the stop and the gate (y={busY:0.00})");
                Assert(Mathf.Abs((busX - stopX) - 4.2f) < 0.05f, $"Bus-to-stop horizontal spacing kept at 4.2 (got {busX - stopX:0.00})");
            }

            var art = VinBusRideArtSet.Load();
            Assert(art != null && art.IsComplete, "VinBusRideArt set loads from Resources with every sprite assigned");

            // 2. Dorm -> campus: full ride ends after ~7 s and calls back exactly once.
            int goCalls = 0;
            bool started = VinBusRideCutscene.Play(VinBusRideDirection.DormToCampus, null, () =>
            {
                goCalls++;
            });
            var go = VinBusRideCutscene.Active;
            Assert(started && go != null && VinBusRideCutscene.IsPlaying, "Dorm -> campus ride starts");
            Assert(InputContextManager.Current == InputContext.Cutscene, "Ride locks player input (InputContext.Cutscene)");
            Assert(!VinBusRideCutscene.Play(VinBusRideDirection.DormToCampus, null, () => goCalls += 100),
                "A second ride cannot start while one is playing");

            if (go != null)
            {
                var caps = go.LandmarkCaptions;
                Assert(caps.Count == 4
                    && caps[0] == "Nhà Văn hóa Sinh viên"
                    && caps[1].Contains("Nhân văn")
                    && caps[2].Contains("Bách khoa")
                    && caps[3].Contains("Công nghệ Thông tin"),
                    "Going to school passes Nhà Văn hóa SV -> ĐH Nhân văn -> ĐH Bách khoa -> ĐH CNTT (UIT)");
                Assert(go.DestinationCaption.Contains("KHTN"), "Going to school ends at the KHTN gate");

                go.AdvanceForTesting(6.5f);
                Assert(goCalls == 0, "Ride is still playing at 6.5 s");
                go.AdvanceForTesting(0.7f);
            }
            Assert(goCalls == 1, $"Ride finishes once at ~7 s (callbacks={goCalls})");
            Assert(InputContextManager.Current == InputContext.Exploration && !VinBusRideCutscene.IsPlaying,
                "Input returns to Exploration after the ride");

            // 3. Campus -> dorm: reversed landmark order, dorm destination, skippable.
            int backCalls = 0;
            VinBusRideCutscene.Play(VinBusRideDirection.CampusToDorm, null, () =>
            {
                backCalls++;
            });
            var back = VinBusRideCutscene.Active;
            if (back != null)
            {
                var caps = back.LandmarkCaptions;
                Assert(caps.Count == 4 && caps[0].Contains("Công nghệ Thông tin") && caps[3] == "Nhà Văn hóa Sinh viên",
                    "Going home passes the landmarks in reverse (UIT -> Bách khoa -> Nhân văn -> Nhà Văn hóa SV)");
                Assert(back.DestinationCaption.Contains("Xóm trọ"), "Going home ends at the boarding-house row");

                back.AdvanceForTesting(1.0f);
                back.Skip();
                float skippedAt = back.Elapsed;
                back.AdvanceForTesting(0.4f);
                Assert(backCalls == 1 && skippedAt < 1.2f, $"Skip ends the ride early with one callback (callbacks={backCalls})");
            }
            else
            {
                Assert(false, "Campus -> dorm ride starts");
            }
            Assert(InputContextManager.Current == InputContext.Exploration, "Input returns to Exploration after skipping");
            Assert(Mathf.Approximately(VinBusRideCutscene.DurationSeconds, 7f), "Ride length is 7 seconds");
        }

        static void Finish()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SessionState.SetBool(ActiveKey, false);
            InputContextManager.ResetToExploration();

            Debug.Log($"VINBUS_RIDE_VERIFY_SUMMARY: passed={passed} failed={failed}");
            foreach (var line in log) Debug.Log(line);

            EditorApplication.isPlaying = false;
            int exitCode = failed == 0 ? 0 : 1;
            if (exitBatch)
                EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }
    }
}
