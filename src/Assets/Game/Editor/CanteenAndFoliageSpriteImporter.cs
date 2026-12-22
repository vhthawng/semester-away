using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Enforces 32-bit Hi-Bit Pixel Art import rules (Point filter, Uncompressed, No Mipmaps,
    /// 48 PPU) across animated tree/bush foliage sprites and modular Canteen minigame sprites.
    /// </summary>
    public sealed class CanteenAndFoliageSpriteImporter : AssetPostprocessor
    {
        const string TreesPrefix = "Assets/Game/Resources/Foliage/Trees/";
        const string CanteenPrefix = "Assets/Game/Resources/Minigames/Canteen/";

        void OnPreprocessTexture()
        {
            bool isTree = assetPath.StartsWith(TreesPrefix);
            bool isCanteen = assetPath.StartsWith(CanteenPrefix);
            if (!isTree && !isCanteen) return;

            var importer = (TextureImporter)assetImporter;
            bool isTile = isCanteen && (assetPath.EndsWith("/tile-floor.png") || assetPath.EndsWith("/tile-wall.png"));

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)(isTree ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            importer.SetTextureSettings(settings);
        }
    }
}
