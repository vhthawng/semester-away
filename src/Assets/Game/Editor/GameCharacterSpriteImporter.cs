using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    public sealed class GameCharacterSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;

            if (assetPath.StartsWith("Assets/Game/Art/Character/"))
            {
                bool isIcon = assetPath.EndsWith("/icon.png") || assetPath.Contains("/Icons/");
                ConfigureSprite(importer, 100f, isIcon ? SpriteAlignment.Center : SpriteAlignment.BottomCenter, Vector4.zero);
                return;
            }

            if (assetPath.StartsWith("Assets/Game/UI/Common/Sprites/CozyWood/"))
            {
                Vector4 border = Vector4.zero;
                if (assetPath.EndsWith("SectionGroupBox.png")) border = new Vector4(28f, 28f, 28f, 28f);
                else if (assetPath.EndsWith("WoodInputFrame.png")) border = new Vector4(26f, 22f, 26f, 22f);
                else if (assetPath.EndsWith("WoodButtonNormal.png")) border = new Vector4(44f, 30f, 44f, 30f);
                else if (assetPath.EndsWith("WoodButtonSelected.png") || assetPath.EndsWith("GreenButtonPrimary.png")) border = new Vector4(52f, 34f, 52f, 34f);
                else if (assetPath.EndsWith("SlotTileNormal.png")) border = new Vector4(36f, 36f, 36f, 36f);
                else if (assetPath.EndsWith("SlotTileSelected.png")) border = new Vector4(36f, 36f, 58f, 58f);

                ConfigureSprite(importer, 100f, SpriteAlignment.Center, border);
            }
        }

        static void ConfigureSprite(TextureImporter importer, float ppu, SpriteAlignment alignment, Vector4 border)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.isReadable = false;
            importer.spriteBorder = border;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)alignment;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
