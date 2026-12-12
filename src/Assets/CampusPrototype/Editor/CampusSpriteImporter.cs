using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Prototype.Editor
{
    public sealed class CampusSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/CampusPrototype/Art/")) return;
            var importer = (TextureImporter)assetImporter;
            bool isTile = assetPath.StartsWith("Assets/CampusPrototype/Art/Tiles/");
            bool isFullSeamless = isTile && assetPath.Contains("/tile-");
            bool isSeamlessCell = isTile && (assetPath.Contains("/co-") || assetPath.Contains("/betong-"));
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = isSeamlessCell ? 255 : (isTile ? 256 : 100);
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = isFullSeamless ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.isReadable = true;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)(isTile ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
