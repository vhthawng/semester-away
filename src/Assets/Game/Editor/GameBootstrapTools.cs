using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace HocKyDauTien.Game.Editor
{
    public static class GameBootstrapTools
    {
        public static void SetupUguiAndVietnameseFont()
        {
            EnsureFolder("Assets/Game/UI/Common/Fonts");
            EnsureFolder("Assets/Game/UI/Common/Sprites");
            EnsureFolder("Assets/Game/UI/Common/Sprites/CozyWood");

            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
            {
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            CreateRoundedPanelSprite("Assets/Game/UI/Common/Sprites/UiRoundedPanel.png", 64, 14);
            BuildVietnameseFontAsset("Assets/Game/UI/Common/Fonts/BeVietnamPro-Regular.ttf", "Assets/Game/UI/Common/Fonts/VietnameseFont.asset");
            BuildVietnameseFontAsset("Assets/Game/UI/Common/Fonts/BeVietnamPro-Bold.ttf", "Assets/Game/UI/Common/Fonts/VietnameseFontBold.asset");

            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Assets/Game/UI/Common/Fonts/Baloo2-ExtraBold.ttf")))
                BuildVietnameseFontAsset("Assets/Game/UI/Common/Fonts/Baloo2-ExtraBold.ttf", "Assets/Game/UI/Common/Fonts/CozyDisplayFont.asset");
            if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), "Assets/Game/UI/Common/Fonts/Baloo2-Bold.ttf")))
                BuildVietnameseFontAsset("Assets/Game/UI/Common/Fonts/Baloo2-Bold.ttf", "Assets/Game/UI/Common/Fonts/CozyDisplayBold.asset");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("GAME_BOOTSTRAP_UGUI_OK");
        }

        public static void BuildVietnameseFontAsset(string ttfAssetPath, string assetPath)
        {
            AssetDatabase.ImportAsset(ttfAssetPath, ImportAssetOptions.ForceSynchronousImport);
            var sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfAssetPath);
            if (sourceFont == null)
                throw new InvalidOperationException("Missing TTF font at: " + ttfAssetPath);

            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(assetPath);

            var fontAsset = TMP_FontAsset.CreateFontAsset(sourceFont, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024);
            if (fontAsset == null)
                throw new InvalidOperationException("Failed to create TMP_FontAsset from: " + ttfAssetPath);

            fontAsset.name = Path.GetFileNameWithoutExtension(assetPath);
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            const string vnSample =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,;:!?-_()[]/'\"·—–…+♂♀\n" +
                "ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚĂĐĨŨƠàáâãèéêìíòóôõùúăđĩũơ" +
                "ƯĂẠẢẤẦẨẪẬẮẰẲẴẶẸẺẼỀỀỂưăạảấầẩẫậắằẳẵặẹẻẽềềể" +
                "ỄỆỈỊỌỎỐỒỔỖỘỚỜỞỠỢỤỦỨỪễệỉịọỏốồổỗộớờởỡợụủứừ" +
                "ỬỮỰỲỴÝỶỸửữựỳỵỷỹ";
            fontAsset.TryAddCharacters(vnSample, out _);

            AssetDatabase.CreateAsset(fontAsset, assetPath);
            if (fontAsset.material != null)
            {
                fontAsset.material.name = fontAsset.name + " Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }
            if (fontAsset.atlasTextures != null)
            {
                for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
                {
                    if (fontAsset.atlasTextures[i] != null)
                    {
                        fontAsset.atlasTextures[i].name = $"{fontAsset.name} Atlas {i}";
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[i], fontAsset);
                    }
                }
            }
            EditorUtility.SetDirty(fontAsset);
        }

        static void CreateRoundedPanelSprite(string assetPath, int size, int radius)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.spriteBorder = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
    }
}
