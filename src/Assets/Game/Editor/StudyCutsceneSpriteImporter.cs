using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Ensures all 32-bit Hi-Bit cutscene sprites under Assets/Game/Resources/FinalExam/
    /// always import cleanly with Point filtering, Uncompressed RGBA32, NPOT None, and PPU=48.
    /// </summary>
    public sealed class StudyCutsceneSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;
            string norm = assetPath.Replace('\\', '/');
            if (!norm.StartsWith("Assets/Game/Resources/FinalExam/")) return;

            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = norm.Contains("/PackingM2/") ? 96f : 48f;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
        }
    }
}
