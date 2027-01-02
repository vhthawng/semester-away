using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Enforces crisp 32-bit Hi-Bit import settings for the unified protagonist Master Spritesheets
    /// under Assets/Game/Resources/Character/Master/ (Point filter, Uncompressed RGBA32, NPOT None,
    /// MipMap Off, maxTextureSize=2048, PPU=96).
    /// </summary>
    public sealed class MasterCharacterSheetImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string norm = assetPath.Replace('\\', '/');
            if (!norm.StartsWith("Assets/Game/Resources/Character/Master/")) return;

            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 96f;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 2048;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;

            var standalone = imp.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = 2048;
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            standalone.format = TextureImporterFormat.RGBA32;
            imp.SetPlatformTextureSettings(standalone);
        }
    }
}
