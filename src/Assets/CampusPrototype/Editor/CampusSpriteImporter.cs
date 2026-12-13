using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Prototype.Editor
{
    /// <summary>
    /// Enforces the 32-bit Hi-Bit Pixel Art TextureImporter rules (Point filter, Uncompressed,
    /// No Mipmaps, unified 48 PPU, bottom-center / foot pivot) across Assets/CampusPrototype/Art/.
    /// </summary>
    public sealed class CampusSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/CampusPrototype/Art/")) return;

            var importer = (TextureImporter)assetImporter;
            bool isTile = assetPath.StartsWith("Assets/CampusPrototype/Art/Tiles/");
            bool isStudentFrame = assetPath.StartsWith("Assets/CampusPrototype/Art/Student/");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48f;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.isReadable = true;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (isStudentFrame)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 4f / 80f);
            }
            else
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            }
            importer.SetTextureSettings(settings);
        }
    }
}
