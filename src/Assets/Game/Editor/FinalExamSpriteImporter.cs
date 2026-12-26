using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Enforces 32-bit Hi-Bit Pixel Art import settings (Point filter, Uncompressed, PPU 48)
    /// for all sprites under Assets/Game/Art/FinalExam/.
    /// </summary>
    public sealed class FinalExamSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Game/Art/FinalExam/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;

            if (assetPath.StartsWith("Assets/Game/Art/FinalExam/PixelUI/") && !assetPath.EndsWith("px-bar-fill.png"))
            {
                importer.spriteBorder = new Vector4(4f, 4f, 4f, 4f);
            }
        }
    }
}
