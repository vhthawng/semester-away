using UnityEditor;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Enforces 32-bit Hi-Bit Pixel Art import rules (Point filter, Uncompressed, No Mipmaps,
    /// 48 PPU) across animated tree/bush foliage sprites and modular Canteen, CourseReg &amp; BalconyTrash minigame sprites.
    /// </summary>
    public sealed class CanteenAndFoliageSpriteImporter : AssetPostprocessor
    {
        const string TreesPrefix = "Assets/Game/Resources/Foliage/Trees/";
        const string CanteenPrefix = "Assets/Game/Resources/Minigames/Canteen/";
        const string CourseRegPrefix = "Assets/Game/Resources/Minigames/CourseReg/";
        const string BalconyTrashPrefix = "Assets/Game/Resources/Minigames/BalconyTrash/";
        const string BusChasePrefix = "Assets/Game/Resources/Minigames/BusChase/";
        const string LecturePrefix = "Assets/Game/Resources/Minigames/Lecture/";

        void OnPreprocessTexture()
        {
            bool isTree = assetPath.StartsWith(TreesPrefix);
            bool isCanteen = assetPath.StartsWith(CanteenPrefix);
            bool isCourseReg = assetPath.StartsWith(CourseRegPrefix);
            bool isBalcony = assetPath.StartsWith(BalconyTrashPrefix);
            bool isBusChase = assetPath.StartsWith(BusChasePrefix);
            bool isLecture = assetPath.StartsWith(LecturePrefix);
            if (!isTree && !isCanteen && !isCourseReg && !isBalcony && !isBusChase && !isLecture) return;

            var importer = (TextureImporter)assetImporter;
            bool isTile = (isCanteen && (assetPath.EndsWith("/tile-floor.png") || assetPath.EndsWith("/tile-wall.png")))
                || (isLecture && (assetPath.EndsWith("/vista-courtyard-tile.png") || assetPath.EndsWith("/vista-grass.png")));
            bool isSmoothBackdrop = (isBalcony && assetPath.EndsWith("/balcony-alley-bg.png"))
                || (isBusChase && (assetPath.EndsWith("/road-horizon-bg.png") || assetPath.EndsWith("/sky-horizon-bg.png")))
                || (isLecture && assetPath.EndsWith("/chalkboard-closeup-bg.png"));
            bool isRepeatTile = isLecture && (assetPath.EndsWith("/vista-courtyard-tile.png") || assetPath.EndsWith("/vista-grass.png"));

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48f;
            importer.alphaIsTransparency = !(isSmoothBackdrop || isRepeatTile);
            importer.mipmapEnabled = false;
            importer.filterMode = isSmoothBackdrop ? FilterMode.Bilinear : FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)(isTree ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            importer.SetTextureSettings(settings);
        }

        /// <summary>
        /// Ensures every animated tree/bush sprite under Resources/Foliage/Trees/ uses BottomCenter pivot
        /// matching CampusPrototype/Art/cay-*-v1.png so PlayMode AmbientFoliage swapping never shifts trunks downward.
        /// </summary>
        public static void ReimportAllFoliageTrees()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Game/Resources/Foliage/Trees" });
            int updated = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool needsFix = importer.textureType != TextureImporterType.Sprite
                    || importer.spriteImportMode != SpriteImportMode.Single
                    || !Mathf.Approximately(importer.spritePixelsPerUnit, 48f)
                    || importer.filterMode != FilterMode.Point
                    || importer.textureCompression != TextureImporterCompression.Uncompressed
                    || settings.spriteAlignment != (int)SpriteAlignment.BottomCenter;

                if (needsFix)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = 48f;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                    updated++;
                }
            }
            if (updated > 0)
                Debug.Log($"[CanteenAndFoliageSpriteImporter] Reimported {updated} animated tree/bush sprites to BottomCenter pivot.");
        }
    }
}
