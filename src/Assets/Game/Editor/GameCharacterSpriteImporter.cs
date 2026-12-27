using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Enforces the unified 32-bit Hi-Bit Pixel Art TextureImporter rules across all
    /// Assets/Game/ characters, NPCs, memories, and Cozy Wood UI sprites (Point filter,
    /// Uncompressed, No Mipmaps, unified 48 PPU for world sprites and 33.333f PPU for UI 9-slice).
    /// </summary>
    public sealed class GameCharacterSpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;

            if (assetPath.StartsWith("Assets/Game/Art/Character/"))
            {
                bool isIcon = assetPath.EndsWith("/icon.png") || assetPath.Contains("/Icons/");
                if (isIcon)
                {
                    ConfigureSprite(importer, 96f, SpriteAlignment.Center, Vector2.zero, Vector4.zero);
                }
                else
                {
                    ConfigureSprite(importer, 96f, SpriteAlignment.Custom, new Vector2(0.5f, 6f / 160f), Vector4.zero);
                }
                return;
            }

            if (assetPath.StartsWith("Assets/Game/Art/NPC/"))
            {
                bool isPortrait = assetPath.EndsWith("portrait.png");
                if (isPortrait)
                {
                    ConfigureSprite(importer, 96f, SpriteAlignment.Center, Vector2.zero, Vector4.zero);
                }
                else
                {
                    ConfigureSprite(importer, 96f, SpriteAlignment.Custom, new Vector2(0.5f, 6f / 160f), Vector4.zero);
                }
                return;
            }

            if (assetPath.StartsWith("Assets/Game/Art/Memories/")
                || assetPath.StartsWith("Assets/Game/Art/Survival/")
                || assetPath.StartsWith("Assets/Game/Art/Minigames/"))
            {
                ConfigureSprite(importer, 48f, SpriteAlignment.Center, Vector2.zero, Vector4.zero);
                return;
            }

            if (assetPath.StartsWith("Assets/Game/Art/Chapter1/")
                || assetPath.StartsWith("Assets/Game/Art/Chapter2/")
                || assetPath.StartsWith("Assets/Game/Art/DormStreet/")
                || assetPath.StartsWith("Assets/Game/Art/Campus/")
                || assetPath.StartsWith("Assets/Game/Art/Hometown/"))
            {
                bool isTile = assetPath.Contains("/tile-") || assetPath.Contains("railing-32bit");
                bool isUiIcon = assetPath.Contains("/cup-") || assetPath.Contains("/ing-") || assetPath.Contains("vinbus-wheel");
                if (isTile)
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Point;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.maxTextureSize = 2048;
                }
                else if (isUiIcon)
                {
                    ConfigureSprite(importer, 48f, SpriteAlignment.Center, Vector2.zero, Vector4.zero);
                }
                else
                {
                    ConfigureSprite(importer, 48f, SpriteAlignment.Custom, new Vector2(0.5f, 0f), Vector4.zero);
                }
                return;
            }

            // VinBus 08 ride cutscene layers (Làng Đại học): loaded at runtime via Resources.
            if (assetPath.StartsWith("Assets/Game/Resources/Cutscenes/VinBusRide/"))
            {
                ConfigureSprite(importer, 48f, SpriteAlignment.Custom, new Vector2(0.5f, 0f), Vector4.zero);
                return;
            }

            // Tranh màn tiêu đề (nét hoạt hình) và nền tạo nhân vật: co giãn mượt.
            if (assetPath.StartsWith("Assets/Game/Art/MainMenu/"))
            {
                ConfigureSprite(importer, 100f, SpriteAlignment.Center, Vector2.zero, Vector4.zero);
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                return;
            }

            if (assetPath.EndsWith("Resources/UI/ThinWoodPanel.png"))
            {
                ConfigureSprite(importer, 100f, SpriteAlignment.Center, Vector2.zero, new Vector4(46f, 46f, 46f, 46f));
                importer.filterMode = FilterMode.Bilinear;
                return;
            }

            if (assetPath == "Assets/Game/Resources/UI/guide-arrow.png")
            {
                ConfigureSprite(importer, 100f, SpriteAlignment.Center, Vector2.zero, Vector4.zero);
                importer.filterMode = FilterMode.Bilinear;
                return;
            }

            if (assetPath.StartsWith("Assets/Game/Resources/Foliage/") && !assetPath.StartsWith("Assets/Game/Resources/Foliage/Trees/"))
            {
                ConfigureSprite(importer, 48f, SpriteAlignment.Center, Vector2.zero, Vector4.zero);
                return;
            }

            if (assetPath.StartsWith("Assets/Game/UI/Common/Sprites/CozyWood/"))
            {
                Vector4 border = Vector4.zero;
                if (assetPath.EndsWith("DialogueBoxFrame.png")) border = new Vector4(26f, 20f, 26f, 20f);
                else if (assetPath.EndsWith("SectionGroupBox.png")) border = new Vector4(10f, 10f, 10f, 10f);
                else if (assetPath.EndsWith("WoodInputFrame.png")) border = new Vector4(8f, 5f, 8f, 5f);
                else if (assetPath.EndsWith("WoodButtonNormal.png")
                    || assetPath.EndsWith("WoodButtonSelected.png")
                    || assetPath.EndsWith("GreenButtonPrimary.png"))
                    border = new Vector4(14f, 7f, 14f, 7f);
                else if (assetPath.EndsWith("SlotTileNormal.png")) border = new Vector4(10f, 10f, 10f, 10f);
                else if (assetPath.EndsWith("SlotTileSelected.png")) border = new Vector4(10f, 10f, 16f, 16f);

                ConfigureSprite(importer, 33.3333f, SpriteAlignment.Center, Vector2.zero, border);
            }
        }

        // Nhạc nền dài được đọc dần từ đĩa thay vì nạp cả bài vào bộ nhớ.
        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Game/Resources/Audio/Music/")) return;
            var audio = (AudioImporter)assetImporter;
            var settings = audio.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            audio.defaultSampleSettings = settings;
        }

        static void ConfigureSprite(TextureImporter importer, float ppu, SpriteAlignment alignment, Vector2 customPivot, Vector4 border)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.isReadable = false;
            importer.spriteBorder = border;

            var standalone = importer.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.maxTextureSize = 2048;
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            standalone.format = TextureImporterFormat.RGBA32;
            importer.SetPlatformTextureSettings(standalone);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)alignment;
            if (alignment == SpriteAlignment.Custom)
                settings.spritePivot = customPivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
