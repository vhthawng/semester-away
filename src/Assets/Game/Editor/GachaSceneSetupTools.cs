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
            existing.tanSkin = LoadDirSet($"{folder}/tan", "");
            existing.ridingLightSkin = LoadDirSet($"{folder}/light", "ride-");
            existing.ridingTanSkin = LoadDirSet($"{folder}/tan", "ride-");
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

        static void PlaceMachineInScene(string scenePath, string goName, Vector3 pos, float scale)
        {
            if (!File.Exists(scenePath))
            {
                Debug.LogWarning($"[GachaSceneSetupTools] Scene not found: {scenePath}");
                return;
            }
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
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

            if (scenePath == DormScenePath)
            {
                var tree10 = GameObject.Find("StreetTree_10");
                if (tree10 != null)
                {
                    Object.DestroyImmediate(tree10);
                    Debug.Log("[GachaSceneSetupTools] Removed overlapping StreetTree_10 in DormStreet.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[GachaSceneSetupTools] Placed {goName} at {pos} in {scenePath}");
        }
    }
}
