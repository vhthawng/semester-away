using System.IO;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Installs the 2 Magic Vending Machines (Campus left of Tòa Điều Hành & DormStreet
    /// between Quán Nước Vỉa Hè and Cô chủ trọ) and registers the 4 Gacha legendary outfits
    /// (MU, T1, CR7, M10) into CharacterAppearanceCatalog so equipping visually updates the player.
    /// </summary>
    public static class GachaSceneSetupTools
    {
        const string VendingSpritePath = "Assets/Game/Art/Gacha/gacha-vending-machine-32bit.png";
        const string CatalogPath = "Assets/Game/Data/CharacterAppearanceCatalog.asset";
        const string CampusScenePath = "Assets/Game/Scenes/Scene_Campus.unity";
        const string OldCampusScenePath = "Assets/Game/Scenes/Chapter1_FirstDay.unity";
        const string DormScenePath = "Assets/Game/Scenes/Scene_DormStreet.unity";

        static readonly Vector3 CampusMachinePos = new Vector3(21.1f, -19.8f, 0f);
        static readonly Vector3 DormMachinePos = new Vector3(-18.2f, 0.85f, 0f);

        [MenuItem("Học Kỳ Đầu Tiên/Gacha/Install Vending Machines & Outfits")]
        public static void InstallAll()
        {
            GachaSpriteImporter.ReimportAllGachaSprites();
            RegisterGachaOutfitsInCatalog();
            RemoveMachineFromScene(OldCampusScenePath, "GachaVendingMachine_Campus");
            PlaceMachineInScene(CampusScenePath, "GachaVendingMachine_Campus", CampusMachinePos, 1.35f);
            PlaceMachineInScene(DormScenePath, "GachaVendingMachine_Dorm", DormMachinePos, 1.35f);
            AssetDatabase.SaveAssets();
            Debug.Log("[GachaSceneSetupTools] Installed 2 Vending Machines and registered 4 Gacha outfits.");
        }

        public static void RegisterGachaOutfitsInCatalog()
        {
            string[] guids = AssetDatabase.FindAssets("t:CharacterAppearanceCatalog");
            if (guids.Length == 0)
            {
                Debug.LogWarning("[GachaSceneSetupTools] CharacterAppearanceCatalog asset not found.");
                return;
            }
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(path);
            if (catalog == null) return;

            AddOrUpdateOutfit(catalog, GameIds.ITEM_OUTFIT_MU, "Áo MU — Quỷ Đỏ", "Epic · Gacha");
            AddOrUpdateOutfit(catalog, GameIds.ITEM_OUTFIT_T1, "Áo T1 — Esport", "Legendary · Gacha");
            AddOrUpdateOutfit(catalog, GameIds.ITEM_OUTFIT_CR7, "Áo Ronaldo CR7", "Legendary · Gacha");
            AddOrUpdateOutfit(catalog, GameIds.ITEM_OUTFIT_M10, "Áo Messi M10", "Legendary · Gacha");

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GachaSceneSetupTools] Updated catalog: {path} (total outfits: {catalog.outfits.Count})");
        }

        static void AddOrUpdateOutfit(CharacterAppearanceCatalog catalog, string outfitId, string displayName, string subtitle)
        {
            string folder = $"Assets/Game/Art/Character/Outfits/{outfitId}";
            if (!Directory.Exists(folder)) return;

            CharacterCreateSceneBuilder.ReimportFolder(folder);

            var existing = catalog.outfits.Find(o => o != null && o.id == outfitId);
            if (existing == null)
            {
                existing = new OutfitOption { id = outfitId };
                catalog.outfits.Add(existing);
            }
            existing.displayName = displayName;
            existing.subtitle = subtitle;
            existing.icon = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/icon.png");
            existing.lightSkin = LoadDirSet($"{folder}/light", "");
            existing.tanSkin = existing.lightSkin;
            existing.ridingLightSkin = LoadDirSet($"{folder}/light", "ride-");
            existing.ridingTanSkin = existing.ridingLightSkin;
        }

        static DirectionSpriteSet LoadDirSet(string dir, string prefix)
        {
            int maxFrames = string.IsNullOrEmpty(prefix) ? 4 : 2;
            return new DirectionSpriteSet
            {
                down = LoadFrames(dir, $"{prefix}down-", maxFrames),
                up = LoadFrames(dir, $"{prefix}up-", maxFrames),
                side = LoadFrames(dir, $"{prefix}side-", maxFrames)
            };
        }

        static Sprite[] LoadFrames(string dir, string stem, int count)
        {
            var arr = new Sprite[count];
            for (int i = 0; i < count; i++)
                arr[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{dir}/{stem}{i}.png");
            return arr;
        }

        static void RemoveMachineFromScene(string scenePath, string goName)
        {
            if (!File.Exists(scenePath)) return;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var old = GameObject.Find(goName);
            if (old != null)
            {
                Object.DestroyImmediate(old);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[GachaSceneSetupTools] Removed misplaced {goName} from {scenePath}");
            }
        }

        public static void EnsureCampusMachineInActiveScene()
        {
            GachaSpriteImporter.ReimportAllGachaSprites();
            PlaceMachineObject("GachaVendingMachine_Campus", CampusMachinePos, 1.35f, removeDormTree10: false);
        }

        public static void EnsureDormMachineInActiveScene()
        {
            GachaSpriteImporter.ReimportAllGachaSprites();
            PlaceMachineObject("GachaVendingMachine_Dorm", DormMachinePos, 1.35f, removeDormTree10: true);
        }

        static void PlaceMachineInScene(string scenePath, string goName, Vector3 pos, float scale)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[GachaSceneSetupTools] Scene not found: {scenePath}");
                return;
            }
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            PlaceMachineObject(goName, pos, scale, removeDormTree10: scenePath == DormScenePath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[GachaSceneSetupTools] Placed {goName} at {pos} in {scenePath}");
        }

        static void PlaceMachineObject(string goName, Vector3 pos, float scale, bool removeDormTree10)
        {
            var old = GameObject.Find(goName);
            if (old != null) Object.DestroyImmediate(old);

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(VendingSpritePath);
            var go = new GameObject(goName);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) * 10;

            var solidCol = go.AddComponent<BoxCollider2D>();
            solidCol.isTrigger = false;
            solidCol.size = new Vector2(1.05f, 0.55f);
            solidCol.offset = new Vector2(0f, 0.28f);

            var triggerCol = go.AddComponent<BoxCollider2D>();
            triggerCol.isTrigger = true;
            triggerCol.size = new Vector2(2.4f, 2.0f);
            triggerCol.offset = new Vector2(0f, 0.6f);

            var interact = go.AddComponent<GachaVendingMachineInteractable>();
            interact.interactableId = goName;
            interact.promptLabel = "E · Shop đồ";

            var lblGo = new GameObject("Label");
            lblGo.transform.SetParent(go.transform, false);
            lblGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.text = "SHOP ĐỒ";
            tmp.fontSize = 2.4f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.90f, 0.42f, 1f);
            tmp.sortingOrder = 5500;

            if (removeDormTree10)
            {
                var tree10 = GameObject.Find("StreetTree_10");
                if (tree10 != null)
                {
                    Object.DestroyImmediate(tree10);
                    Debug.Log("[GachaSceneSetupTools] Removed overlapping StreetTree_10 in DormStreet.");
                }
            }
        }

        public static void VerifyLibraryAndGachaBatch()
        {
            int passed = 0, failed = 0;
            void Check(bool ok, string msg)
            {
                if (ok) { passed++; Debug.Log("  [PASS] " + msg); }
                else { failed++; Debug.LogError("  [FAIL] " + msg); }
            }

            try
            {
                // 1. Verify Catalog has 6 starter + 4 gacha = 10 outfits
                string[] guids = AssetDatabase.FindAssets("t:CharacterAppearanceCatalog");
                var catalog = guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
                Check(catalog != null && catalog.outfits.Count >= 10,
                    $"CharacterAppearanceCatalog preserves starter + 4 Gacha outfits (count={catalog?.outfits?.Count ?? 0})");

                // 2. Verify Scene_DormStreet has GachaVendingMachine_Dorm
                EditorSceneManager.OpenScene(DormScenePath, OpenSceneMode.Single);
                var dormMachine = GameObject.Find("GachaVendingMachine_Dorm");
                Check(dormMachine != null && dormMachine.GetComponent<GachaVendingMachineInteractable>() != null,
                    "Scene_DormStreet has GachaVendingMachine_Dorm with GachaVendingMachineInteractable");

                // 3. Verify Scene_Campus has GachaVendingMachine_Campus + Station_Library_CourseRegPC + InteractionDetector detection from 3 spots
                EditorSceneManager.OpenScene(CampusScenePath, OpenSceneMode.Single);
                var campusMachine = GameObject.Find("GachaVendingMachine_Campus");
                Check(campusMachine != null && campusMachine.GetComponent<GachaVendingMachineInteractable>() != null,
                    "Scene_Campus has GachaVendingMachine_Campus with GachaVendingMachineInteractable");

                var pcGo = GameObject.Find("Station_Library_CourseRegPC");
                var pcSt = pcGo != null ? pcGo.GetComponent<HocKyDauTien.Game.Library.LibraryInteractableStation>() : null;
                var pcCol = pcGo != null ? pcGo.GetComponent<BoxCollider2D>() : null;
                Check(pcSt != null && pcSt.Kind == HocKyDauTien.Game.Library.LibraryStationKind.CourseRegPc && pcCol != null,
                    "Scene_Campus Station_Library_CourseRegPC has valid LibraryInteractableStation (CourseRegPc) and trigger collider");

                var detector = Object.FindAnyObjectByType<HocKyDauTien.Game.Exploration.InteractionDetector>();
                if (detector != null && pcGo != null && pcCol != null && pcSt != null)
                {
                    Physics2D.SyncTransforms();
                    float cx = pcGo.transform.position.x - 11.2f;
                    Vector2[] testSpots =
                    {
                        new Vector2(cx + 9.4f, 2.2f),   // Front of left PC desk
                        new Vector2(cx + 11.2f, 2.6f),  // Center aisle between desks
                        new Vector2(cx + 13.0f, 2.2f)   // Front of right PC desk
                    };
                    string[] labels = { "left PC desk", "center aisle", "right PC desk" };
                    float radius = detector.InteractionRadius;
                    for (int i = 0; i < testSpots.Length; i++)
                    {
                        Vector2 closest = pcCol.ClosestPoint(testSpots[i]);
                        float dist = Vector2.Distance(testSpots[i], closest);
                        Check(pcSt.CanInteract && dist <= radius,
                            $"LIB_PC_DKTC trigger reachable from {labels[i]} (dist={dist:F2} <= {radius:F2})");
                    }
                }
                else
                {
                    Check(false, "InteractionDetector / Station_Library_CourseRegPC present in Scene_Campus");
                }

                // 4. Verify World-Space Academic Corridor (1:1 twin of Building B) exists with controller, 4 doors, exit mat
                var acadZone = GameObject.Find("Zone_AcademicCorridor");
                var acadCtrl = acadZone != null ? acadZone.GetComponent<AcademicCorridorController>() : null;
                var acadDoors = acadZone != null ? acadZone.GetComponentsInChildren<AcademicCorridorDoorInteractable>(true) : null;
                var acadExit = acadZone != null ? acadZone.GetComponentInChildren<AcademicCorridorExitInteractable>(true) : null;
                Check(acadCtrl != null && acadDoors != null && acadDoors.Length == 4 && acadExit != null,
                    $"Scene_Campus has Zone_AcademicCorridor (1:1 Building B twin) with 4 doors & exit mat (doors={acadDoors?.Length ?? 0})");

                // Capture clean preview shot of Zone_AcademicCorridor in Scene_Campus
                string shotDir = System.Environment.GetEnvironmentVariable("ACAD_SHOT_OUT");
                if (!string.IsNullOrEmpty(shotDir) && acadZone != null)
                {
                    Directory.CreateDirectory(shotDir);
                    var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
                    if (cam != null)
                    {
                        var prevPos = cam.transform.position;
                        var prevOrtho = cam.orthographicSize;
                        var prevBg = cam.backgroundColor;
                        var rt = new RenderTexture(1440, 900, 24);
                        var prevTarget = cam.targetTexture;
                        var prevActive = RenderTexture.active;
                        try
                        {
                            cam.transform.position = new Vector3(AcademicCorridorController.CorridorCenterX + 1.0f, 0.35f, -10f);
                            cam.orthographicSize = 5.4f;
                            cam.backgroundColor = new Color(0.62f, 0.74f, 0.56f, 1f);
                            cam.targetTexture = rt;
                            cam.Render();
                            RenderTexture.active = rt;
                            var tex = new Texture2D(1440, 900, TextureFormat.RGB24, false);
                            tex.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0);
                            tex.Apply();
                            string outPath = Path.Combine(shotDir, "academic-corridor-worldspace-1440x900.png");
                            File.WriteAllBytes(outPath, tex.EncodeToPNG());
                            Object.DestroyImmediate(tex);
                            Debug.Log("ACAD_CORRIDOR_SHOT: " + outPath);
                        }
                        finally
                        {
                            cam.targetTexture = prevTarget;
                            cam.transform.position = prevPos;
                            cam.orthographicSize = prevOrtho;
                            cam.backgroundColor = prevBg;
                            RenderTexture.active = prevActive;
                            rt.Release();
                            Object.DestroyImmediate(rt);
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                failed++;
                Debug.LogError("  [FAIL] Exception: " + ex);
            }

            Debug.Log($"GACHA_LIBRARY_VERIFY_SUMMARY: passed={passed} failed={failed}");
            if (Application.isBatchMode) EditorApplication.Exit(failed == 0 ? 0 : 1);
        }
    }
}
