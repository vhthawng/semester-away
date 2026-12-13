using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Prototype.Editor
{
    [InitializeOnLoad]
    public static class CampusPrototypeVerifier
    {
        const string ActiveKey = "CampusVerify_Active";
        const string OutDirKey = "CampusVerify_OutDir";
        const string BatchKey = "CampusVerify_Batch";

        static int stepIndex;
        static double stepStartTime;
        static double timeoutAt;
        static Vector2 savedPosA;
        static float distNorth;
        static string northRunSprite;
        static readonly List<string> Failures = new List<string>();
        static readonly List<string> Passes = new List<string>();

        static CampusPlayer player;
        static CampusCamera cam;
        static Camera mainCamera;

        static CampusPrototypeVerifier()
        {
            EditorApplication.update += OnEditorUpdate;
        }

        [MenuItem("Campus Prototype/02 - Verify Play Mode")]
        public static void RunFromMenu()
        {
            StartVerification(Path.Combine(Path.GetTempPath(), "CampusPrototypeVerify"), false);
        }

        public static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("CAMPUS_VERIFY_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Path.GetTempPath(), "CampusPrototypeVerify");
            StartVerification(outDir, Application.isBatchMode);
        }

        static void StartVerification(string outDir, bool exitWhenDone)
        {
            Directory.CreateDirectory(outDir);
            EditorSceneManager.OpenScene(CampusSceneBuilder.ScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(OutDirKey, outDir);
            SessionState.SetBool(BatchKey, exitWhenDone);
            stepIndex = 0;
            Failures.Clear();
            Passes.Clear();
            EditorApplication.isPlaying = true;
        }

        static void OnEditorUpdate()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;

            if (stepIndex == 0)
            {
                timeoutAt = EditorApplication.timeSinceStartup + 60.0;
                player = UnityEngine.Object.FindAnyObjectByType<CampusPlayer>();
                cam = UnityEngine.Object.FindAnyObjectByType<CampusCamera>();
                mainCamera = cam != null ? cam.GetComponent<Camera>() : Camera.main;
                if (player == null || cam == null || mainCamera == null)
                {
                    Fail("Missing CampusPlayer or CampusCamera in scene.");
                    Finish();
                    return;
                }
                VerifySceneContents();
                cam.SetOverview(false);
                stepStartTime = EditorApplication.timeSinceStartup;
                stepIndex = 1;
                return;
            }

            if (EditorApplication.timeSinceStartup > timeoutAt)
            {
                Fail("Verification timed out at step " + stepIndex);
                Finish();
                return;
            }

            double elapsed = EditorApplication.timeSinceStartup - stepStartTime;

            switch (stepIndex)
            {
                case 1:
                    if (elapsed < 0.25) return;
                    Capture("01-follow-start.png", 1440, 900);
                    Assert(!cam.overview, "Camera starts in follow mode (overview=false)");
                    cam.SetOverview(true);
                    Advance(2);
                    break;

                case 2:
                    if (elapsed < 0.15) return;
                    Assert(cam.IsOverviewZoomedOut, "Overview mode zooms out");
                    Capture("02-overview.png", 1440, 900);
                    cam.SetOverview(false);
                    player.ResetToEntrance();
                    savedPosA = player.transform.position;
                    player.SetTestInput(Vector2.up);
                    Advance(3);
                    break;

                case 3:
                    if (elapsed < 0.45) return;
                    Vector2 posAfterNorth = player.transform.position;
                    distNorth = Vector2.Distance(savedPosA, posAfterNorth);
                    Assert(posAfterNorth.y - savedPosA.y > 1.2f && Mathf.Abs(posAfterNorth.x - savedPosA.x) < 0.05f,
                        $"Straight North movement ok (dy={posAfterNorth.y - savedPosA.y:F2}, dx={posAfterNorth.x - savedPosA.x:F3})");
                    northRunSprite = player.characterRenderer != null && player.characterRenderer.sprite != null ? player.characterRenderer.sprite.name : "";
                    Assert(player.CurrentFacing == CampusPlayer.Facing.Up && northRunSprite.StartsWith("student-up-"),
                        $"North run turns back (facing={player.CurrentFacing}, sprite={northRunSprite})");
                    player.Teleport(new Vector2(10.6f, -15.5f));
                    savedPosA = player.transform.position;
                    player.SetTestInput(new Vector2(1, 1));
                    Advance(4);
                    break;

                case 4:
                    if (elapsed < 0.45) return;
                    Vector2 posAfterDiag = player.transform.position;
                    float distDiag = Vector2.Distance(savedPosA, posAfterDiag);
                    float ratio = distNorth > 0.01f ? distDiag / distNorth : 0f;
                    Assert(ratio > 0.85f && ratio < 1.15f,
                        $"Diagonal speed normalized (diag={distDiag:F2}, straight={distNorth:F2}, ratio={ratio:F2})");
                    player.SetTestInput(Vector2.left);
                    Advance(5);
                    break;

                case 5:
                    if (elapsed < 0.25) return;
                    string sideSprite = player.characterRenderer != null && player.characterRenderer.sprite != null ? player.characterRenderer.sprite.name : "";
                    Assert(player.CurrentFacing == CampusPlayer.Facing.Left && player.characterRenderer.flipX && sideSprite.StartsWith("student-side-"),
                        $"West run uses flipped side animation (facing={player.CurrentFacing}, flipX={player.characterRenderer.flipX}, sprite={sideSprite})");
                    player.SetTestInput(Vector2.zero);
                    Advance(6);
                    break;

                case 6:
                    if (elapsed < 0.15) return;
                    savedPosA = player.transform.position;
                    Advance(7);
                    break;

                case 7:
                    if (elapsed < 0.30) return;
                    float drift = Vector2.Distance(savedPosA, player.transform.position);
                    float rot = Mathf.Abs(player.GetComponent<Rigidbody2D>().rotation);
                    Assert(drift < 0.005f && rot < 0.01f, $"Stopped cleanly (drift={drift:F4}, rot={rot:F3})");
                    // Test Tree trunk collision: Cau canh at (21.2f, 4.0f)
                    player.Teleport(new Vector2(21.2f, 3.1f));
                    player.SetTestInput(Vector2.up);
                    Advance(8);
                    break;

                case 8:
                    if (elapsed < 0.55) return;
                    float yAtTrunk = player.transform.position.y;
                    Assert(yAtTrunk < 4.1f, $"Blocked by tree trunk (y={yAtTrunk:F2} < 4.10)");
                    player.SetTestInput(Vector2.right);
                    Advance(9);
                    break;

                case 9:
                    if (elapsed < 0.45) return;
                    player.SetTestInput(Vector2.up);
                    Advance(10);
                    break;

                case 10:
                    if (elapsed < 0.55) return;
                    float yPastTrunk = player.transform.position.y;
                    Assert(yPastTrunk > 4.6f, $"Walked around tree trunk cleanly (y={yPastTrunk:F2} > 4.60)");
                    // Test canopy fade + Y sorting behind tree "Hoa do tay nam" at (7.6f, -2.4f)
                    player.SetTestInput(Vector2.zero);
                    player.Teleport(new Vector2(7.6f, -1.1f));
                    cam.Snap();
                    Advance(11);
                    break;

                case 11:
                    if (elapsed < 0.55) return;
                    var treeObj = GameObject.Find("Hoa do tay nam");
                    var treeSr = treeObj != null ? treeObj.GetComponentInChildren<SpriteRenderer>() : null;
                    Assert(treeSr != null && treeSr.color.a < 0.55f,
                        $"Tree canopy faded behind tree (alpha={(treeSr != null ? treeSr.color.a : -1f):F2})");
                    Assert(treeSr != null && player.characterRenderer.sortingOrder < treeSr.sortingOrder,
                        $"Y-sorting places player behind tree (player={player.characterRenderer.sortingOrder}, tree={(treeSr != null ? treeSr.sortingOrder : 0)})");
                    Capture("03-canopy-fade.png", 1440, 900);
                    // Test Pond collision: Ho trung tam center ~(24.8, 1.6), bottom edge ~ -0.9
                    player.Teleport(new Vector2(24.8f, -2.2f));
                    player.SetTestInput(Vector2.up);
                    cam.Snap();
                    Advance(12);
                    break;

                case 12:
                    if (elapsed < 0.65) return;
                    float yAtPond = player.transform.position.y;
                    Assert(yAtPond < -0.5f, $"Blocked by pond collider (y={yAtPond:F2} < -0.50)");
                    player.SetTestInput(Vector2.zero);
                    cam.Snap();
                    Capture("04-pond-bench.png", 1440, 900);
                    // Test Bench collision: GheTay at (15.2f, 0.2f)
                    player.Teleport(new Vector2(15.2f, -0.6f));
                    player.SetTestInput(Vector2.up);
                    Advance(13);
                    break;

                case 13:
                    if (elapsed < 0.50) return;
                    float yAtBench = player.transform.position.y;
                    Assert(yAtBench < 0.15f, $"Blocked by bench collider (y={yAtBench:F2} < 0.15)");
                    // Test Building collision: Toa E at (4.0f, 0.0f)
                    player.Teleport(new Vector2(4.0f, -1.1f));
                    player.SetTestInput(Vector2.up);
                    cam.Snap();
                    Advance(14);
                    break;

                case 14:
                    if (elapsed < 0.60) return;
                    float yAtBuilding = player.transform.position.y;
                    Assert(yAtBuilding < 0.2f, $"Blocked by building collider (y={yAtBuilding:F2} < 0.20)");
                    player.SetTestInput(Vector2.zero);
                    cam.Snap();
                    Capture("05-buildings.png", 1440, 900);
                    // Test World boundary collision: east wall at x=51.5 (size 1 => x=51.0)
                    player.Teleport(new Vector2(49.5f, 0.0f));
                    player.SetTestInput(Vector2.right);
                    Advance(15);
                    break;

                case 15:
                    if (elapsed < 0.55) return;
                    float xAtWall = player.transform.position.x;
                    Assert(xAtWall < 51.05f, $"Blocked by world boundary (x={xAtWall:F2} < 51.05)");
                    player.SetPaused(true);
                    savedPosA = player.transform.position;
                    player.SetTestInput(Vector2.left);
                    Advance(16);
                    break;

                case 16:
                    if (elapsed < 0.35) return;
                    float pauseMove = Vector2.Distance(savedPosA, player.transform.position);
                    Assert(player.Paused && pauseMove < 0.005f, $"Paused prevents movement (dist={pauseMove:F4})");
                    player.SetTestInput(null);
                    player.ResetToEntrance();
                    float distToSpawn = Vector2.Distance(player.transform.position, player.spawn);
                    Assert(!player.Paused && distToSpawn < 0.05f, $"Reset returns to entrance and unpauses (dist={distToSpawn:F4})");
                    bool before = cam.overview;
                    cam.ToggleOverview();
                    Assert(cam.overview != before, "Camera ToggleOverview switches view mode");
                    cam.SetOverview(false);
                    Finish();
                    break;
            }
        }

        static void VerifySceneContents()
        {
            string[] required = { "Sinh vien", "Toa A", "Toa B", "Toa C", "Toa D", "Toa E", "Toa F", "Toa G", "Cau noi B-C", "Cau noi C-D", "Cau noi D-E", "Can tin", "Toa B4.2", "Nha The Duc", "Nha dieu hanh", "Ho trung tam", "San vuon dieu", "Tham co We Love HCMUS", "We Love HCMUS", "Tram barie bai xe 1", "Tram barie bai xe 2", "Cong truong", "Bang hieu", "GheTay", "GheDong", "Hoa do tay nam" };
            foreach (var name in required)
                Assert(GameObject.Find(name) != null, "Scene contains " + name);
            int spriteCount = UnityEngine.Object.FindObjectsByType<SpriteRenderer>().Length;
            Assert(spriteCount >= 40, "Scene has individual sprites (" + spriteCount + ")");
        }

        static void Capture(string fileName, int width, int height)
        {
            string outDir = SessionState.GetString(OutDirKey, Path.GetTempPath());
            string fullPath = Path.Combine(outDir, fileName);
            var rt = new RenderTexture(width, height, 24);
            var prevTarget = mainCamera.targetTexture;
            var prevActive = RenderTexture.active;
            try
            {
                mainCamera.targetTexture = rt;
                mainCamera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("CAMPUS_CAPTURE: " + fullPath);
            }
            finally
            {
                mainCamera.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        static void Advance(int nextStep)
        {
            stepIndex = nextStep;
            stepStartTime = EditorApplication.timeSinceStartup;
        }

        static void Assert(bool condition, string message)
        {
            if (condition) Passes.Add(message);
            else Failures.Add(message);
        }

        static void Fail(string message) => Failures.Add(message);

        static void Finish()
        {
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            SessionState.SetBool(ActiveKey, false);
            if (player != null) player.SetTestInput(null);
            Debug.Log($"CAMPUS_VERIFY_SUMMARY: passed={Passes.Count} failed={Failures.Count}");
            foreach (var p in Passes) Debug.Log("  [PASS] " + p);
            foreach (var f in Failures) Debug.LogError("  [FAIL] " + f);
            EditorApplication.isPlaying = false;
            if (exitBatch)
                EditorApplication.Exit(Failures.Count == 0 ? 0 : 1);
        }
    }
}
