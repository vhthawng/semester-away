using System.IO;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Quests;
using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Generates or refreshes the 12 canonical RepeatableQuestDataSO assets under Resources/Quests/RQ-01..RQ-12.
    /// </summary>
    public static class RepeatableQuestAssetGenerator
    {
        const string QuestsAssetDir = "Assets/Game/Resources/Quests";

        [MenuItem("Học Kỳ Đầu Tiên/07 - Generate 12 Repeatable Quest Assets (B1)")]
        public static void GenerateFromMenu()
        {
            int count = GenerateOrUpdateAll();
            Debug.Log($"[B1] Generated/updated {count} RepeatableQuestDataSO assets in {QuestsAssetDir}.");
        }

        public static void GenerateAllAssets()
        {
            int count = GenerateOrUpdateAll();
            Debug.Log($"[B1] Generated/updated {count} RepeatableQuestDataSO assets in {QuestsAssetDir}.");
            if (Application.isBatchMode)
                EditorApplication.Exit(count == RepeatableQuestCatalog.AllQuestIds.Length ? 0 : 1);
        }

        public static int GenerateOrUpdateAll()
        {
            EnsureFolder("Assets/Game/Resources");
            EnsureFolder(QuestsAssetDir);

            int count = 0;
            for (int i = 0; i < RepeatableQuestCatalog.AllQuestIds.Length; i++)
            {
                string questId = RepeatableQuestCatalog.AllQuestIds[i];
                string assetPath = $"{QuestsAssetDir}/{questId}.asset";

                var asset = AssetDatabase.LoadAssetAtPath<RepeatableQuestDataSO>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<RepeatableQuestDataSO>();
                    RepeatableQuestCatalog.PopulateCanonicalSpec(asset, questId);
                    AssetDatabase.CreateAsset(asset, assetPath);
                }
                else
                {
                    RepeatableQuestCatalog.PopulateCanonicalSpec(asset, questId);
                    EditorUtility.SetDirty(asset);
                }
                count++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            RepeatableQuestCatalog.ClearCache();
            return count;
        }

        static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;
            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace('\\', '/');
            string folderName = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
            {
                if (!AssetDatabase.IsValidFolder(parent))
                    EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
