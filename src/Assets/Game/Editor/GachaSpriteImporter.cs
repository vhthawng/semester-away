using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Enforces 32-bit Hi-Bit Pixel Art import settings (Point, Uncompressed, no mipmaps, PPU 48)
    /// for all sprites under Assets/Game/Art/Gacha/.
    /// </summary>
    public sealed class GachaSpriteImporter : AssetPostprocessor
    {
        const string GachaArtRoot = "Assets/Game/Art/Gacha/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(GachaArtRoot)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            bool isSmooth = assetPath.StartsWith(GachaArtRoot + "VFX/")
                || assetPath.StartsWith(GachaArtRoot + "Showcase/");
            importer.filterMode = isSmooth ? FilterMode.Bilinear : FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = 48f;
            importer.alphaIsTransparency = true;

            var standalone = importer.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = 2048;
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            standalone.format = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(standalone);

            if (assetPath.Contains("gacha-vending-machine"))
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 0.04f);
                importer.SetTextureSettings(settings);
            }
            else if (assetPath.StartsWith(GachaArtRoot + "Lanyards/"))
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 4f / 80f);
                importer.SetTextureSettings(settings);
            }
        }

        [MenuItem("Học Kỳ Đầu Tiên/Gacha/Reimport Gacha Sprites (32-bit Hi-Bit)")]
        public static void ReimportAllGachaSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { GachaArtRoot.TrimEnd('/') });
            int count = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                count++;
            }
            Debug.Log($"[GachaSpriteImporter] Reimported {count} Gacha textures with Point/Uncompressed/PPU=48.");
        }
    }
}
