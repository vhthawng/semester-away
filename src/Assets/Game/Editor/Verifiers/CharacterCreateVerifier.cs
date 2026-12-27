using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    [InitializeOnLoad]
    public static class CharacterCreateVerifier
    {
        const string ActiveKey = "CharCreateVerify_Active";
        const string OutDirKey = "CharCreateVerify_OutDir";
        const string BatchKey = "CharCreateVerify_Batch";

        static int stepIndex;
        static double stepStart;
        static double timeoutAt;
        static readonly List<string> Passes = new List<string>();
        static readonly List<string> Failures = new List<string>();

        static CharacterCreateVerifier()
        {
            EditorApplication.update += OnUpdate;
        }

        [MenuItem("Học Kỳ Đầu Tiên/02 - Verify Character Creation (Play Mode)")]
        public static void RunFromMenu()
        {
            StartVerify(Path.Combine(Path.GetTempPath(), "CharCreateVerify"), false);
        }

        public static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("CHAR_VERIFY_OUT");
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Path.GetTempPath(), "CharCreateVerify");
            StartVerify(outDir, Application.isBatchMode);
        }

        static void StartVerify(string outDir, bool exitBatch)
        {
            Directory.CreateDirectory(outDir);
            EditorSceneManager.OpenScene(CharacterCreateSceneBuilder.CharacterCreateScenePath, OpenSceneMode.Single);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetString(OutDirKey, outDir);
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
                case 1: // Verify scene setup, EventSystem, layout sizes, empty name blocked
                    if (elapsed < 0.25) return;
                    var ctrl = UnityEngine.Object.FindAnyObjectByType<CharacterCreateController>();
                    Assert(ctrl != null, "CharacterCreateController found in scene");
                    if (ctrl == null) { Finish(); return; }

                    var systems = UnityEngine.Object.FindObjectsByType<EventSystem>();
                    Assert(systems.Length == 1 && systems[0].GetComponent<StandaloneInputModule>() != null,
                        $"Exactly 1 EventSystem with StandaloneInputModule (count={systems.Length})");

                    Canvas.ForceUpdateCanvases();
                    var confirmRt = ctrl.ConfirmButton.GetComponent<RectTransform>();
                    Assert(confirmRt.rect.width > 100f && confirmRt.rect.height > 30f,
                        $"Confirm button laid out properly ({confirmRt.rect.width:F0}x{confirmRt.rect.height:F0})");
                    Assert(ctrl.OutfitCardCount == 6 && ctrl.HairCardCount >= 2,
                        $"Visual cozy slot cards generated (hair={ctrl.HairCardCount}, outfit={ctrl.OutfitCardCount}, eye={ctrl.EyeCardCount}, skin={ctrl.SkinCardCount})");
                    Assert(ctrl.AllVisualIconsAssigned(), "All visual option cards (hair/outfit) display non-null illustrated icons");

                    // Empty name must disable Confirm
                    ctrl.SetNameValue("   ");
                    Assert(!ctrl.ConfirmButton.interactable && !ctrl.ClickConfirm(), "Whitespace-only name blocks confirmation");

                    // Test Cancel preserves existing slot
                    var existing = SaveSlotData.CreateNew(1, new PlayerProfile { playerName = "Lượt Cũ", hometown = HometownId.QuangNgai });
                    GameSession.Instance.BeginNewCharacterFlow(1, existing, "", "GamePlayground");
                    ctrl.SetNameValue("Tên Nháp Mới");
                    ctrl.SelectHometown(HometownId.BinhDinh);
                    ctrl.ClickCancel();
                    Assert(GameSession.Instance.CurrentSlot != null && GameSession.Instance.CurrentSlot.profile.playerName == "Lượt Cũ"
                           && GameSession.Instance.CurrentSlot.profile.hometown == HometownId.QuangNgai,
                        "Cancel preserves previous slot name & hometown intact");

                    // Setup Combination 1: Male + Buzz + KHTN Polo + Binh Dinh (also checks legacy SKIN_TAN/EYE_GLASSES fallback)
                    GameSession.Instance.BeginNewCharacterFlow(1, null, "", "GamePlayground");
                    ctrl.SetNameValue("Nguyễn Minh Khôi");
                    ctrl.SelectGender(GenderId.Male);
                    ctrl.SelectHair(GameIds.HAIR_MALE_BUZZ);
                    ctrl.SelectEye(GameIds.EYE_GLASSES);
                    ctrl.SelectSkin(GameIds.SKIN_TAN);
                    ctrl.SelectOutfit(GameIds.OUTFIT_KHTN);
                    ctrl.ToggleHometown();
                    bool switched = ctrl.Draft.hometown != HometownId.BinhDinh;
                    ctrl.ToggleHometown();
                    Assert(switched != (ctrl.Draft.hometown != HometownId.BinhDinh), "The hometown arrows switch between the two provinces");
                    ctrl.SelectHometown(HometownId.BinhDinh);
                    ctrl.SetPreviewDirection(0, false);
                    ctrl.SetPreviewWalking(false);
                    Advance(2);
                    break;

                case 2: // Verify sprites non-null and capture Male + Binh Dinh screen
                    if (elapsed < 0.15) return;
                    var ctrl2 = UnityEngine.Object.FindAnyObjectByType<CharacterCreateController>();
                    Assert(ctrl2.PreviewAvatar != null
                        && ctrl2.PreviewAvatar.OutfitImage != null && ctrl2.PreviewAvatar.OutfitImage.sprite != null
                        && ctrl2.PreviewAvatar.HairImage != null && ctrl2.PreviewAvatar.HairImage.sprite != null,
                        "Direct UI preview avatar renders layered sprites cleanly (including legacy tan/glasses fallback)");
                    CaptureScreen("01-create-male-binhdinh-1440x900.png", 1440, 900);

                    // Test ALL Gender x Hair x Eye x Skin x Outfit combinations have valid sprites
                    int combosTested = 0;
                    bool allValid = true;
                    foreach (GenderId g in new[] { GenderId.Male, GenderId.Female })
                    {
                        ctrl2.SelectGender(g);
                        foreach (var h in ctrl2.Catalog.GetHairsForGender(g))
                        {
                            ctrl2.SelectHair(h.id);
                            foreach (var s in ctrl2.Catalog.skins)
                            {
                                ctrl2.SelectSkin(s.id);
                                foreach (var o in ctrl2.Catalog.outfits)
                                {
                                    if (o == null || string.IsNullOrEmpty(o.id) || o.id.StartsWith("ITEM_OUTFIT_", StringComparison.OrdinalIgnoreCase))
                                        continue;
                                    ctrl2.SelectOutfit(o.id);
                                    foreach (var e in ctrl2.Catalog.eyes)
                                    {
                                        ctrl2.SelectEye(e.id);
                                        foreach (int dir in new[] { 0, 1, 2 })
                                        {
                                            ctrl2.SetPreviewDirection(dir, false);
                                            if (ctrl2.PreviewAvatar == null
                                                || ctrl2.PreviewAvatar.OutfitImage == null || ctrl2.PreviewAvatar.OutfitImage.sprite == null
                                                || ctrl2.PreviewAvatar.HairImage == null || ctrl2.PreviewAvatar.HairImage.sprite == null)
                                                allValid = false;
                                        }
                                        combosTested++;
                                    }
                                }
                            }
                        }
                    }
                    Assert(allValid && combosTested == 24, $"All 24 combinations (2 genders x 2 hairs x 1 eye x 1 skin x 6 outfits) valid (tested={combosTested})");

                    // Setup Combination 2: Female + Long Ponytail + Glasses + Light + FIT CNTT Uniform + Quang Ngai
                    ctrl2.SetNameValue("Trần Ngọc Thảo");
                    ctrl2.SelectGender(GenderId.Female);
                    ctrl2.SelectHair(GameIds.HAIR_FEMALE_LONG);
                    ctrl2.SelectEye(GameIds.EYE_GLASSES);
                    ctrl2.SelectSkin(GameIds.SKIN_LIGHT);
                    ctrl2.SelectOutfit(GameIds.OUTFIT_FIT_CNTT);
                    ctrl2.SelectHometown(HometownId.QuangNgai);
                    ctrl2.SetPreviewDirection(0, false);
                    ctrl2.SetPreviewWalking(false);
                    Advance(3);
                    break;

                case 3: // Capture Female + Quang Ngai side profile, then confirm into GamePlayground!
                    if (elapsed < 0.15) return;
                    var ctrl3 = UnityEngine.Object.FindAnyObjectByType<CharacterCreateController>();
                    CaptureScreen("02-create-female-quangngai-side.png", 1280, 720);
                    CaptureScreen("03-create-female-1920x1080.png", 1920, 1080);

                    // Confirm with Male Binh Dinh + Red HSV Polo so we test new uniform in Playground too
                    ctrl3.SetNameValue("Nguyễn Minh Khôi");
                    ctrl3.SelectGender(GenderId.Male);
                    ctrl3.SelectHair(GameIds.HAIR_MALE_SOFT);
                    ctrl3.SelectEye(GameIds.EYE_GLASSES);
                    ctrl3.SelectSkin(GameIds.SKIN_LIGHT);
                    ctrl3.SelectOutfit(GameIds.OUTFIT_RED_POLO);
                    ctrl3.SelectHometown(HometownId.BinhDinh);
                    bool confirmed = ctrl3.ClickConfirm();
                    Assert(confirmed, "Confirm succeeds with valid Vietnamese name and loads GamePlayground");
                    Advance(4);
                    break;

                case 4: // Verify GamePlayground loaded with exact created character profile
                    if (SceneManager.GetActiveScene().name != "GamePlayground")
                    {
                        if (elapsed > 10.0) { Failures.Add("GamePlayground did not load"); Finish(); }
                        return;
                    }
                    if (elapsed < 0.35) return;
                    var slot = GameSession.Instance.CurrentSlot;
                    Assert(slot != null && slot.profile.playerName == "Nguyễn Minh Khôi" && slot.profile.hometown == HometownId.BinhDinh && slot.profile.outfitId == GameIds.OUTFIT_RED_POLO,
                        "GameSession holds committed profile (Nguyễn Minh Khôi, Bình Định, Polo Đỏ)");
                    var explorer = UnityEngine.Object.FindAnyObjectByType<PlayerExplorer>();
                    var hud = UnityEngine.Object.FindAnyObjectByType<CharacterPlaygroundHud>();
                    Assert(explorer != null && explorer.Visual.OutfitRenderer.sprite != null && explorer.Visual.HairRenderer.sprite != null,
                        "Playground PlayerExplorer renders created layered character");
                    Assert(hud != null && hud.StudentTitleText.text == "Nguyễn Minh Khôi" && hud.StudentDetailText.text.Contains("Bình Định"),
                        $"Playground HUD shows created name & hometown ({hud?.StudentTitleText?.text} | {hud?.StudentDetailText?.text})");
                    CaptureScreen("04-playground-created-character.png", 1440, 900);
                    Finish();
                    break;
            }
        }

        static void CaptureScreen(string fileName, int width, int height)
        {
            string outDir = SessionState.GetString(OutDirKey, Path.GetTempPath());
            string fullPath = Path.Combine(outDir, fileName);

            // Switch Overlay canvas briefly to ScreenSpaceCamera so headless RenderTexture captures BOTH world + uGUI!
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
                // PreviewStage is at x=200 (far out of Main Camera view); capture live campus overview + modal canvas!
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
                // Ensure PreviewCamera updates RenderTexture first if present
                foreach (var c in UnityEngine.Object.FindObjectsByType<Camera>())
                    if (c != cam && c.targetTexture != null) c.Render();

                Canvas.ForceUpdateCanvases();
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(fullPath, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                Debug.Log("CHAR_CAPTURE: " + fullPath);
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
            SessionState.SetBool(ActiveKey, false);
            Debug.Log($"CHAR_VERIFY_SUMMARY: passed={Passes.Count} failed={Failures.Count}");
            foreach (var p in Passes) Debug.Log("  [PASS] " + p);
            foreach (var f in Failures) Debug.LogError("  [FAIL] " + f);
            EditorApplication.isPlaying = false;
            if (exitBatch)
                EditorApplication.Exit(Failures.Count == 0 ? 0 : 1);
        }
    }
}
