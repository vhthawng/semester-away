using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace HocKyDauTien.Game.Editor
{
    public static class CharacterCreateSceneBuilder
    {
        public const string CatalogPath = "Assets/Game/Character/CharacterAppearanceCatalog.asset";
        public const string PreviewRtPath = "Assets/Game/UI/CharacterCreate/CharacterPreviewRT.renderTexture";
        public const string CharacterCreateScenePath = "Assets/Game/Scenes/CharacterCreate.unity";
        public const string PlaygroundScenePath = "Assets/Game/Scenes/GamePlayground.unity";
        const string CharArtRoot = "Assets/Game/Art/Character";
        const string CozyUiRoot = "Assets/Game/UI/Common/Sprites/CozyWood";

        [MenuItem("Học Kỳ Đầu Tiên/01 - Build Character Catalog & Scenes")]
        public static void BuildAll()
        {
            GameBootstrapTools.EnsureFolder("Assets/Game/Character");
            GameBootstrapTools.EnsureFolder("Assets/Game/Scenes");
            GameBootstrapTools.EnsureFolder("Assets/Game/UI/CharacterCreate");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            ReimportFolder(CharArtRoot);
            ReimportFolder(CozyUiRoot);
            ReimportFolder("Assets/Game/Art/NPC");
            ReimportFolder("Assets/Game/Art/Memories");

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath) == null ||
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) == null)
            {
                GameBootstrapTools.SetupUguiAndVietnameseFont();
            }

            var catalog = BuildAppearanceCatalog();
            var previewRt = EnsurePreviewRenderTexture();
            BuildCharacterCreateScene(catalog, previewRt);
            BuildPlaygroundScene(catalog);
            RegisterBuildScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("CHARACTER_CREATE_BUILD_OK: cozyWood catalog outfits=" + catalog.outfits.Count + " hairs=" + catalog.hairs.Count);
        }

        public static void ReimportFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
        }

        static CharacterAppearanceCatalog BuildAppearanceCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CharacterAppearanceCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.skins = new List<SkinOption>
            {
                new SkinOption
                {
                    id = GameIds.SKIN_LIGHT,
                    displayName = "Sáng ấm",
                    icon = LoadRequiredSprite($"{CharArtRoot}/Icons/skin_light.png"),
                    swatchColor = new Color(0.97f, 0.82f, 0.69f, 1f),
                    isTan = false
                },
                new SkinOption
                {
                    id = GameIds.SKIN_TAN,
                    displayName = "Ngăm",
                    icon = LoadRequiredSprite($"{CharArtRoot}/Icons/skin_tan.png"),
                    swatchColor = new Color(0.83f, 0.59f, 0.41f, 1f),
                    isTan = true
                }
            };

            catalog.hairs = new List<HairOption>
            {
                LoadHair(GameIds.HAIR_MALE_BUZZ, "Đầu đinh", GenderId.Male),
                LoadHair(GameIds.HAIR_MALE_SOFT, "Mái mềm", GenderId.Male),
                LoadHair(GameIds.HAIR_FEMALE_BOB, "Tóc bob", GenderId.Female),
                LoadHair(GameIds.HAIR_FEMALE_LONG, "Tóc dài", GenderId.Female)
            };

            catalog.eyes = new List<EyeOption>
            {
                new EyeOption
                {
                    id = GameIds.EYE_ROUND,
                    displayName = "Mắt tròn",
                    icon = LoadRequiredSprite($"{CharArtRoot}/Icons/eye_round.png"),
                    overlay = new DirectionSpriteSet()
                },
                new EyeOption
                {
                    id = GameIds.EYE_GLASSES,
                    displayName = "Đeo kính",
                    icon = LoadRequiredSprite($"{CharArtRoot}/Icons/eye_glasses.png"),
                    overlay = LoadDirSet($"{CharArtRoot}/Eyes/eye_glasses")
                }
            };

            catalog.outfits = new List<OutfitOption>
            {
                LoadOutfit(GameIds.OUTFIT_KHTN, "Polo KHTN", "Đồng phục ĐHQG – KHTN"),
                LoadOutfit(GameIds.OUTFIT_KHTN_WHITE, "Polo Trắng", "Polo trắng tay xanh KHTN"),
                LoadOutfit(GameIds.OUTFIT_FIT_CNTT, "FIT CNTT", "Áo Khoa CNTT fit@hcmus"),
                LoadOutfit(GameIds.OUTFIT_RED_POLO, "Polo Đỏ", "Áo đồng phục đỏ HSV"),
                LoadOutfit(GameIds.OUTFIT_BIO_POLO, "Sinh học", "Áo Khoa Sinh học – CNSH"),
                LoadOutfit(GameIds.OUTFIT_JACKET, "Khoác xanh", "Áo khoác sinh viên")
            };

            catalog.binhDinhIcon = LoadRequiredSprite($"{CharArtRoot}/Icons/hometown_binh_dinh.png");
            catalog.quangNgaiIcon = LoadRequiredSprite($"{CharArtRoot}/Icons/hometown_quang_ngai.png");

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        static HairOption LoadHair(string id, string displayName, GenderId gender) => new HairOption
        {
            id = id,
            displayName = displayName,
            gender = gender,
            icon = LoadRequiredSprite($"{CharArtRoot}/Hairs/{id}/icon.png"),
            lightSkin = LoadDirSet($"{CharArtRoot}/Hairs/{id}/light"),
            tanSkin = LoadDirSet($"{CharArtRoot}/Hairs/{id}/tan")
        };

        static OutfitOption LoadOutfit(string id, string displayName, string subtitle) => new OutfitOption
        {
            id = id,
            displayName = displayName,
            subtitle = subtitle,
            icon = LoadRequiredSprite($"{CharArtRoot}/Outfits/{id}/icon.png"),
            lightSkin = LoadDirSet($"{CharArtRoot}/Outfits/{id}/light"),
            tanSkin = LoadDirSet($"{CharArtRoot}/Outfits/{id}/tan"),
            ridingLightSkin = LoadRidingDirSet($"{CharArtRoot}/Outfits/{id}/light"),
            ridingTanSkin = LoadRidingDirSet($"{CharArtRoot}/Outfits/{id}/tan")
        };

        public static void RefreshRidingSpritesOnCatalog(CharacterAppearanceCatalog catalog)
        {
            if (catalog == null || catalog.outfits == null) return;
            foreach (var outfit in catalog.outfits)
            {
                if (outfit == null || string.IsNullOrEmpty(outfit.id)) continue;
                outfit.ridingLightSkin = LoadRidingDirSet($"{CharArtRoot}/Outfits/{outfit.id}/light");
                outfit.ridingTanSkin = LoadRidingDirSet($"{CharArtRoot}/Outfits/{outfit.id}/tan");
            }
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
        }

        static DirectionSpriteSet LoadRidingDirSet(string folder)
        {
            var set = new DirectionSpriteSet();
            for (int i = 0; i < 4; i++)
            {
                int f = i % 2;
                set.down[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/ride-down-{f}.png");
                set.up[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/ride-up-{f}.png");
                set.side[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/ride-side-{f}.png");
            }
            return set;
        }

        static DirectionSpriteSet LoadDirSet(string folder)
        {
            var set = new DirectionSpriteSet();
            for (int i = 0; i < 4; i++)
            {
                set.down[i] = LoadRequiredSprite($"{folder}/down-{i}.png");
                set.up[i] = LoadRequiredSprite($"{folder}/up-{i}.png");
                set.side[i] = LoadRequiredSprite($"{folder}/side-{i}.png");
            }
            return set;
        }

        static Sprite LoadRequiredSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Missing sprite: " + path);
            return sprite;
        }

        static RenderTexture EnsurePreviewRenderTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(PreviewRtPath);
            if (existing != null) AssetDatabase.DeleteAsset(PreviewRtPath);

            var rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
            {
                name = "CharacterPreviewRT",
                antiAliasing = 1,
                filterMode = FilterMode.Point
            };
            AssetDatabase.CreateAsset(rt, PreviewRtPath);
            return rt;
        }

        public static LayeredCharacterVisual CreateLayeredCharacter(string name, Vector3 position, float visualScale, Sprite shadowSprite)
        {
            var root = new GameObject(name);
            root.transform.position = position;

            var layersRoot = new GameObject("Layers").transform;
            layersRoot.SetParent(root.transform, false);
            layersRoot.localScale = Vector3.one * visualScale;

            SpriteRenderer MakeLayer(string layerName, int order)
            {
                var go = new GameObject(layerName);
                go.transform.SetParent(layersRoot, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = order;
                return sr;
            }

            var outfitSr = MakeLayer("OutfitLayer", 10);
            var hairSr = MakeLayer("HairLayer", 11);
            var eyesSr = MakeLayer("EyesLayer", 12);

            if (shadowSprite != null)
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(root.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                sh.transform.localScale = new Vector3(1.05f, 1.0f, 1f);
                var sr = sh.AddComponent<SpriteRenderer>();
                sr.sprite = shadowSprite;
                sr.sortingOrder = 1;
            }

            var visual = root.AddComponent<LayeredCharacterVisual>();
            visual.ConfigureRenderers(layersRoot, outfitSr, hairSr, eyesSr);
            return visual;
        }

        static void BuildCharacterCreateScene(CharacterAppearanceCatalog catalog, RenderTexture previewRt)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "CharacterCreate";
            Physics2D.gravity = Vector2.zero;

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayFont == null) displayFont = bodyFontBold;
            if (displayBold == null) displayBold = bodyFontBold;

            var backdropSp = LoadRequiredSprite(UiTheme.CampusBackdropPath);
            var modalFrameSp = LoadRequiredSprite(UiTheme.WoodModalFramePath);
            var archedShowcaseSp = LoadRequiredSprite(UiTheme.ArchedShowcasePath);
            var sectionBoxSp = LoadRequiredSprite(UiTheme.SectionGroupBoxPath);
            var inputFrameSp = LoadRequiredSprite(UiTheme.WoodInputFramePath);
            var woodBtnNormalSp = LoadRequiredSprite(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = LoadRequiredSprite(UiTheme.WoodButtonSelectedPath);
            var greenBtnPrimarySp = LoadRequiredSprite(UiTheme.GreenButtonPrimaryPath);
            var nameplateSp = LoadRequiredSprite(UiTheme.WoodNameplateRibbonPath);
            var slotNormalSp = LoadRequiredSprite(UiTheme.SlotTileNormalPath);
            var slotSelectedSp = LoadRequiredSprite(UiTheme.SlotTileSelectedPath);
            var arrowLeftSp = LoadRequiredSprite(UiTheme.WoodArrowLeftPath);
            var arrowRightSp = LoadRequiredSprite(UiTheme.WoodArrowRightPath);
            var footprintsSp = LoadRequiredSprite(UiTheme.WoodWalkFootprintsPath);
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");

            // Main Camera
            var mainCamGo = new GameObject("Main Camera");
            mainCamGo.tag = "MainCamera";
            var mainCam = mainCamGo.AddComponent<Camera>();
            mainCam.orthographic = true;
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = new Color(0.24f, 0.28f, 0.22f, 1f);
            mainCam.cullingMask = 0;

            // Live 2D Preview Stage rendered into RenderTexture
            var stageRoot = new GameObject("PreviewStage");
            stageRoot.transform.position = new Vector3(120f, 0f, 0f);

            var previewCamGo = new GameObject("PreviewCamera");
            previewCamGo.transform.SetParent(stageRoot.transform, false);
            previewCamGo.transform.localPosition = new Vector3(0f, 0.80f, -10f);
            var previewCam = previewCamGo.AddComponent<Camera>();
            previewCam.orthographic = true;
            previewCam.orthographicSize = 0.90f;
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            previewCam.targetTexture = previewRt;

            var previewVisual = CreateLayeredCharacter("PreviewCharacter", stageRoot.transform.position, 1.0f, shadowSprite);
            previewVisual.transform.SetParent(stageRoot.transform, true);
            previewVisual.ApplyProfile(new PlayerProfile(), catalog);

            // Root Canvas
            var canvas = UiFactory.CreateRootCanvas("CharacterCreateCanvas", out _);
            canvas.sortingOrder = 30000;

            // 1. Full-bleed Sunlit Hand-Painted KHTN Campus Overview Backdrop (cover aspect)
            var campusBg = UiFactory.CreateRect("CampusOverviewBackdrop", canvas.transform);
            UiFactory.StretchFill(campusBg);
            var campusBgImg = campusBg.gameObject.AddComponent<UnityEngine.UI.Image>();
            campusBgImg.sprite = backdropSp;
            campusBgImg.preserveAspect = false;
            campusBgImg.raycastTarget = false;
            var bgFitter = campusBg.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            bgFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = 1344f / 756f;

            // Subtle warm atmospheric vignette behind Modal so wooden frame pops!
            var dimmer = UiFactory.CreatePanel("ModalWarmDimmer", canvas.transform, UiTheme.ModalBackdropTint, null, true);
            UiFactory.StretchFill(dimmer.rectTransform);

            // 2. Centered Cozy Wood Modal Window (exact aspect ratio 986:644 -> 1160x758)
            var modalRt = UiFactory.CreateRect("CozyWoodModal", dimmer.transform);
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.sizeDelta = new Vector2(1160f, 758f);
            modalRt.anchoredPosition = new Vector2(0f, -8f);
            var modalImg = modalRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            modalImg.sprite = modalFrameSp;
            modalImg.preserveAspect = true;
            modalImg.raycastTarget = false;

            // Header Title centered right inside the sculpted Forest-Green Ribbon!
            var bannerTitle = UiFactory.CreateText("BannerTitle", modalRt, "TẠO NHÂN VẬT TÂN SINH VIÊN",
                displayFont, 30f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            bannerTitle.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            bannerTitle.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            bannerTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            bannerTitle.rectTransform.anchoredPosition = new Vector2(0f, -72f);
            bannerTitle.rectTransform.sizeDelta = new Vector2(540f, 52f);
            var bannerShadow = bannerTitle.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            bannerShadow.effectColor = new Color(0.08f, 0.22f, 0.13f, 0.85f);
            bannerShadow.effectDistance = new Vector2(0f, -2.5f);

            // Modal Inner Workspace (cleanly inside the ivory parchment & below the green ribbon tails)
            var bodyRt = UiFactory.CreateRect("ModalContent", modalRt);
            UiFactory.StretchFill(bodyRt, 66f, 56f, 66f, 162f);
            var bodyHlg = bodyRt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            bodyHlg.spacing = 24f;
            bodyHlg.childControlWidth = true;
            bodyHlg.childControlHeight = true;
            bodyHlg.childForceExpandWidth = false;
            bodyHlg.childForceExpandHeight = true;

            // ===== LEFT COLUMN: ARCHED CAMPUS DIORAMA + WOOD CONTROLS + NAMEPLATE =====
            var leftCol = UiFactory.CreateRect("PreviewColumn", bodyRt);
            var leftLe = leftCol.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            leftLe.minWidth = 318f;
            leftLe.preferredWidth = 324f;
            leftLe.flexibleWidth = 0f;

            // Arched wooden showcase window
            var archRt = UiFactory.CreateRect("ArchedCampusShowcase", leftCol);
            archRt.anchorMin = new Vector2(0.5f, 1f);
            archRt.anchorMax = new Vector2(0.5f, 1f);
            archRt.pivot = new Vector2(0.5f, 1f);
            archRt.anchoredPosition = new Vector2(0f, -4f);
            archRt.sizeDelta = new Vector2(318f, 418f);
            var archImg = archRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            archImg.sprite = archedShowcaseSp;
            archImg.preserveAspect = true;
            archImg.raycastTarget = false;

            // Live 2D character RenderTexture standing right inside the sunlit arch!
            var rawRt = UiFactory.CreateRect("CharacterRender", archRt);
            rawRt.anchorMin = new Vector2(0.5f, 0f);
            rawRt.anchorMax = new Vector2(0.5f, 0f);
            rawRt.pivot = new Vector2(0.5f, 0f);
            rawRt.anchoredPosition = new Vector2(0f, 34f);
            rawRt.sizeDelta = new Vector2(310f, 310f);
            var rawImg = rawRt.gameObject.AddComponent<UnityEngine.UI.RawImage>();
            rawImg.texture = previewRt;
            rawImg.raycastTarget = false;

            // 3 Chunky Circular Wooden Buttons overlapping bottom edge of the arch (< | Walk | >)
            var controlsBar = UiFactory.CreateRect("ArchControls", leftCol);
            controlsBar.anchorMin = new Vector2(0.5f, 1f);
            controlsBar.anchorMax = new Vector2(0.5f, 1f);
            controlsBar.pivot = new Vector2(0.5f, 0.5f);
            controlsBar.anchoredPosition = new Vector2(0f, -418f);
            controlsBar.sizeDelta = new Vector2(204f, 58f);
            var ctrlHlg = controlsBar.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            ctrlHlg.spacing = 14f;
            ctrlHlg.childAlignment = TextAnchor.MiddleCenter;
            ctrlHlg.childControlWidth = false;
            ctrlHlg.childControlHeight = false;

            var rotLeftBtn = UiFactory.CreateCozyRoundButton("BtnRotateLeft", controlsBar, arrowLeftSp, 52f);
            var walkBtn = UiFactory.CreateCozyRoundButton("BtnToggleWalk", controlsBar, footprintsSp, 58f);
            var rotRightBtn = UiFactory.CreateCozyRoundButton("BtnRotateRight", controlsBar, arrowRightSp, 52f);

            // Carved Wooden Nameplate Ribbon below the arch
            var plateRt = UiFactory.CreateRect("WoodenNameplate", leftCol);
            plateRt.anchorMin = new Vector2(0.5f, 0f);
            plateRt.anchorMax = new Vector2(0.5f, 0f);
            plateRt.pivot = new Vector2(0.5f, 0f);
            plateRt.anchoredPosition = new Vector2(0f, 14f);
            plateRt.sizeDelta = new Vector2(324f, 82f);
            var plateImg = plateRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            plateImg.sprite = nameplateSp;
            plateImg.preserveAspect = true;
            plateImg.raycastTarget = false;

            var previewName = UiFactory.CreateText("PreviewName", plateRt, "Tân sinh viên", displayBold, 17.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            previewName.enableAutoSizing = true;
            previewName.fontSizeMin = 12.5f;
            previewName.fontSizeMax = 17.5f;
            previewName.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.StretchFill(previewName.rectTransform, 58f, 18f, 58f, 16f);

            var previewMeta = UiFactory.CreateText("PreviewMeta", leftCol, "Nam  ·  Quê: Bình Định", bodyFontBold, 13.5f, UiTheme.InkSecondary, TextAlignmentOptions.Center);
            previewMeta.rectTransform.anchorMin = new Vector2(0f, 0f);
            previewMeta.rectTransform.anchorMax = new Vector2(1f, 0f);
            previewMeta.rectTransform.pivot = new Vector2(0.5f, 0f);
            previewMeta.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            previewMeta.rectTransform.sizeDelta = new Vector2(0f, 22f);

            // ===== RIGHT COLUMN: COZY VISUAL CUSTOMIZATION GROUPS =====
            var rightCol = UiFactory.CreateRect("FormColumn", bodyRt);
            rightCol.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            var rightVlg = rightCol.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            rightVlg.spacing = 8f;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandHeight = false;

            // Row 1: Name Input Bar + Nam / Nữ Wooden Toggle Pills
            var rowTop = UiFactory.CreateRect("NameGenderRow", rightCol);
            rowTop.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 52f;
            var rowTopHlg = rowTop.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            rowTopHlg.spacing = 12f;
            rowTopHlg.childControlWidth = true;
            rowTopHlg.childControlHeight = true;
            rowTopHlg.childForceExpandWidth = false;

            var nameField = UiFactory.CreateCozyInputField("NameInput", rowTop, "Nhập tên tân sinh viên...", bodyFontBold, inputFrameSp, PlayerProfile.MaxNameLength);
            nameField.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1.85f;

            var maleBtn = UiFactory.CreateCozyButton("BtnMale", rowTop, "♂ Nam", displayBold, woodBtnSelectedSp, UiTheme.WoodBrown, out var maleLbl, 20f, 1.8f, false);
            maleBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 112f;

            var femaleBtn = UiFactory.CreateCozyButton("BtnFemale", rowTop, "♀ Nữ", displayBold, woodBtnNormalSp, UiTheme.InkOnWood, out var femaleLbl, 20f, 1.8f, true);
            femaleBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 112f;

            var nameErr = UiFactory.CreateText("NameError", rightCol, "", bodyFontBold, 12.5f, UiTheme.ErrorText, TextAlignmentOptions.MidlineLeft);
            nameErr.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 16f;
            nameErr.gameObject.SetActive(false);

            // Row 2: Kiểu tóc + Đôi mắt + Màu da (3 side-by-side Cozy Section Boxes across full width)
            var rowHES = CreateHorizontalRow(rightCol, "HairEyeSkinRow", 122f, 10f);
            var hairRow = CreateCozyGroupSection(rowHES, "HairGroup", "Kiểu tóc", displayBold, sectionBoxSp, 1.04f, 80f, 6f);
            var eyeRow = CreateCozyGroupSection(rowHES, "EyeGroup", "Đôi mắt", displayBold, sectionBoxSp, 1.00f, 80f, 6f);
            var skinRow = CreateCozyGroupSection(rowHES, "SkinGroup", "Màu da", displayBold, sectionBoxSp, 0.96f, 80f, 6f);

            // Row 3: Full-width Trang phục (shows all 6 HCMUS uniforms clearly side by side!)
            var outfitRow = CreateCozyGroupSection(rightCol, "OutfitGroup", "Trang phục (đồng phục KHTN & các khoa)", displayBold, sectionBoxSp, 1f, 84f, 7f);

            // Row 4: Quê hương (Full-width Cozy Section Box with 2 Illustrated Postcard Slots)
            var homeRow = CreateCozyGroupSection(rightCol, "HometownGroup", "Quê hương lượt chơi (chọn 1 trong 2)", displayBold, sectionBoxSp, 1f, 92f);
            var bdBtn = CreateCozyHometownCard(homeRow, "CardBinhDinh", "Bình Định",
                "Chợ Tết Quy Nhơn rực mai vàng, bánh ít lá gai và đường quê nắng gió biển.",
                catalog.binhDinhIcon, displayBold, bodyFont, slotSelectedSp, out var bdBg, out var bdTitle);
            var qnBtn = CreateCozyHometownCard(homeRow, "CardQuangNgai", "Quảng Ngãi",
                "Sông Trà hiền hòa, buổi chiều chợ quê ấm áp cùng hương mạch nha đoàn tụ.",
                catalog.quangNgaiIcon, displayBold, bodyFont, slotNormalSp, out var qnBg, out var qnTitle);

            var spacer = UiFactory.CreateRect("Spacer", rightCol);
            spacer.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;

            // Row 5: Footer Sculpted Wood & Green CTA Buttons
            var footerRow = UiFactory.CreateRect("FooterActions", rightCol);
            footerRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 56f;
            var footerHlg = footerRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            footerHlg.spacing = 12f;
            footerHlg.childAlignment = TextAnchor.MiddleRight;
            footerHlg.childControlWidth = true;
            footerHlg.childControlHeight = true;
            footerHlg.childForceExpandWidth = false;

            var statusTxt = UiFactory.CreateText("StatusNotice", footerRow, "", bodyFont, 13f, UiTheme.InkSecondary, TextAlignmentOptions.MidlineLeft);
            statusTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            var cancelBtn = UiFactory.CreateCozyButton("BtnCancel", footerRow, "Quay lại", displayBold, woodBtnNormalSp, UiTheme.InkOnWood, out _, 20f, 1.6f, true);
            cancelBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 148f;

            var confirmBtn = UiFactory.CreateCozyButton("BtnConfirm", footerRow, "Bắt đầu học kỳ", displayFont, greenBtnPrimarySp, UiTheme.InkOnDark, out var confirmLbl, 22f, 1.6f, true);
            confirmBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 228f;

            // Wire Controller
            var controller = canvas.gameObject.AddComponent<CharacterCreateController>();
            controller.WireReferences(
                catalog, previewVisual, displayFont, bodyFont, bodyFontBold,
                woodBtnNormalSp, woodBtnSelectedSp, greenBtnPrimarySp, slotNormalSp, slotSelectedSp,
                nameField, nameErr, previewName, previewMeta,
                rotLeftBtn, rotRightBtn, walkBtn, walkBtn.GetComponent<UnityEngine.UI.Image>(),
                maleBtn, maleBtn.GetComponent<UnityEngine.UI.Image>(), maleLbl,
                femaleBtn, femaleBtn.GetComponent<UnityEngine.UI.Image>(), femaleLbl,
                hairRow, eyeRow, skinRow, outfitRow,
                bdBtn, bdBg, bdTitle,
                qnBtn, qnBg, qnTitle,
                cancelBtn, confirmBtn, confirmBtn.GetComponent<UnityEngine.UI.Image>(), confirmLbl,
                statusTxt);

            EditorSceneManager.SaveScene(scene, CharacterCreateScenePath);
        }

        static void BuildPlaygroundScene(CharacterAppearanceCatalog catalog)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "GamePlayground";
            Physics2D.gravity = Vector2.zero;

            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath);
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayBold == null) displayBold = bodyFontBold;

            var woodBtnSp = LoadRequiredSprite(UiTheme.WoodButtonNormalPath);
            var greenCardSp = LoadRequiredSprite(UiTheme.GreenButtonPrimaryPath);
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");

            // Sunny 32-bit Hi-Bit campus courtyard using seamless 48x48 Pixel Art ground tiles
            BuildPlaygroundGround();

            // Spawn Layered 32-bit Hi-Bit Player
            var playerVisual = CreateLayeredCharacter("Player", new Vector3(0f, -1f, 0f), 1.15f, shadowSprite);
            var explorer = playerVisual.gameObject.AddComponent<PlayerExplorer>();
            explorer.Configure(playerVisual, catalog);
            var body = playerVisual.GetComponent<Rigidbody2D>();
            if (body == null) body = playerVisual.gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = playerVisual.gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.28f;
            col.offset = new Vector2(0f, 0.28f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.75f, 0.84f, 0.72f, 1f);

            // Cozy Wood HUD matching Mẫu 2
            var canvas = UiFactory.CreateRootCanvas("PlaygroundHudCanvas", out _);
            canvas.sortingOrder = 30000;

            var hudCard = UiFactory.CreatePanel("StudentCard", canvas.transform, Color.white, greenCardSp, false, 1.4f);
            hudCard.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudCard.rectTransform.anchorMax = new Vector2(0f, 1f);
            hudCard.rectTransform.pivot = new Vector2(0f, 1f);
            hudCard.rectTransform.anchoredPosition = new Vector2(22f, -22f);
            hudCard.rectTransform.sizeDelta = new Vector2(450f, 84f);

            var hudVlg = hudCard.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            hudVlg.padding = new RectOffset(24, 24, 12, 12);
            hudVlg.spacing = 2f;
            hudVlg.childControlWidth = true;
            hudVlg.childControlHeight = true;

            var nameTxt = UiFactory.CreateText("StudentName", hudCard.transform, "Tân sinh viên", displayBold, 24f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var detailTxt = UiFactory.CreateText("StudentDetail", hudCard.transform, "Nam  ·  Polo KHTN  ·  Quê: Bình Định", bodyFontBold, 13.5f, UiTheme.InkOnDark, TextAlignmentOptions.MidlineLeft);

            var backBtn = UiFactory.CreateCozyButton("BtnBackToCreate", canvas.transform, "← Tạo nhân vật khác", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 17f, 1.6f, true);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(1f, 1f);
            backRt.anchorMax = new Vector2(1f, 1f);
            backRt.pivot = new Vector2(1f, 1f);
            backRt.anchoredPosition = new Vector2(-22f, -22f);
            backRt.sizeDelta = new Vector2(214f, 48f);

            var menuBtn = UiFactory.CreateCozyButton("BtnSaveAndMenu", canvas.transform, "Lưu & Về Menu", displayBold, greenCardSp, UiTheme.InkOnDark, out _, 17f, 1.6f, true);
            var menuRt = menuBtn.GetComponent<RectTransform>();
            menuRt.anchorMin = new Vector2(1f, 1f);
            menuRt.anchorMax = new Vector2(1f, 1f);
            menuRt.pivot = new Vector2(1f, 1f);
            menuRt.anchoredPosition = new Vector2(-248f, -22f);
            menuRt.sizeDelta = new Vector2(176f, 48f);

            var hintBar = UiFactory.CreatePanel("HintBar", canvas.transform, Color.white, woodBtnSp, false, 1.6f);
            hintBar.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            hintBar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hintBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            hintBar.rectTransform.anchoredPosition = new Vector2(0f, 20f);
            hintBar.rectTransform.sizeDelta = new Vector2(640f, 46f);
            var hintTxt = UiFactory.CreateText("HintText", hintBar.transform, "WASD: Di chuyển  ·  E: Trò chuyện / Xem bảng  ·  Tab: Sổ Kỷ niệm", bodyFontBold, 14f, UiTheme.InkOnWood, TextAlignmentOptions.Center);
            UiFactory.StretchFill(hintTxt.rectTransform, 14f, 4f, 14f, 4f);

            ExplorationUiBuilder.PopulatePlaygroundExploration(canvas, explorer, shadowSprite, out var journalBtn, out var journalUi);

            var hud = canvas.gameObject.AddComponent<CharacterPlaygroundHud>();
            hud.Wire(catalog, nameTxt, detailTxt, backBtn, menuBtn, hintTxt, journalBtn, journalUi);

            EditorSceneManager.SaveScene(scene, PlaygroundScenePath);
        }

        static void BuildPlaygroundGround()
        {
            GameBootstrapTools.EnsureFolder("Assets/Game/Generated");
            var groundRoot = new GameObject("PlaygroundGround").transform;

            T SaveOrUpdateAsset<T>(T asset, string path) where T : UnityEngine.Object
            {
                var existing = AssetDatabase.LoadAssetAtPath<T>(path);
                if (existing == null) { AssetDatabase.CreateAsset(asset, path); return asset; }
                EditorUtility.CopySerialized(asset, existing);
                UnityEngine.Object.DestroyImmediate(asset);
                return existing;
            }

            var quad = SaveOrUpdateAsset(new Mesh
            {
                name = "PlaygroundUnitQuad",
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            }, "Assets/Game/Generated/PlaygroundUnitQuad.asset");

            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround");

            void PlaceTiled(string name, Vector2 center, Vector2 size, string tileFile, Color tint, int order)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/CampusPrototype/Art/Tiles/{tileFile}.png");
                var rawMat = tiledShader != null && tex != null
                    ? new Material(tiledShader) { mainTexture = tex, mainTextureScale = size, color = tint }
                    : new Material(Shader.Find("Sprites/Default")) { color = tint };
                rawMat.name = $"Playground_{name}";
                var mat = SaveOrUpdateAsset(rawMat, $"Assets/Game/Generated/Playground_{name}.mat");
                var go = new GameObject(name);
                go.transform.SetParent(groundRoot, false);
                go.transform.position = center;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.sortingOrder = order;
            }

            void PlaceTrim(string name, Vector2 center, Vector2 size, Color tint, int order)
            {
                var rawMat = new Material(Shader.Find("Sprites/Default")) { name = $"Playground_{name}", color = tint };
                var mat = SaveOrUpdateAsset(rawMat, $"Assets/Game/Generated/Playground_{name}.mat");
                var go = new GameObject(name);
                go.transform.SetParent(groundRoot, false);
                go.transform.position = center;
                go.transform.localScale = new Vector3(size.x, size.y, 1f);
                go.AddComponent<MeshFilter>().sharedMesh = quad;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.sortingOrder = order;
            }

            PlaceTiled("GrassField", Vector2.zero, new Vector2(36f, 24f), "tile-co-32bit", Color.white, -10000);
            PlaceTrim("RoadCurb", new Vector2(0f, -5.0f), new Vector2(36f, 3.35f), new Color(0.65f, 0.64f, 0.61f, 1f), -9005);
            PlaceTiled("ConcreteRoad", new Vector2(0f, -5.0f), new Vector2(36f, 2.8f), "tile-betong-32bit", new Color(0.94f, 0.93f, 0.90f, 1f), -9000);
            PlaceTrim("CourtyardCurb", new Vector2(0f, 1.0f), new Vector2(9.4f, 9.4f), new Color(0.48f, 0.51f, 0.49f, 1f), -8995);
            PlaceTiled("BrickCourtyard", new Vector2(0f, 1.0f), new Vector2(9.0f, 9.0f), "tile-gach-32bit", new Color(0.98f, 0.95f, 0.89f, 1f), -8990);
        }

        static RectTransform CreateHorizontalRow(Transform parent, string name, float preferredHeight, float spacing)
        {
            var rt = UiFactory.CreateRect(name, parent);
            var le = rt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.preferredHeight = preferredHeight;
            var hlg = rt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            return rt;
        }

        static RectTransform CreateCozyGroupSection(Transform parent, string name, string title, TMP_FontAsset titleFont,
            Sprite groupBoxSprite, float flexWidth, float cardsHeight, float cardSpacing = 10f)
        {
            var box = UiFactory.CreatePanel(name, parent, Color.white, groupBoxSprite, false, 1.3f);
            var boxLe = box.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            boxLe.flexibleWidth = flexWidth;
            boxLe.preferredHeight = cardsHeight + 40f;

            var vlg = box.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 8, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var lbl = UiFactory.CreateText("GroupTitle", box.transform, title, titleFont, 16.5f, UiTheme.WoodBrown, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 22f;

            var row = UiFactory.CreateRect("CardsRow", box.transform);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = cardsHeight;
            var hlg = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = cardSpacing;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return row;
        }

        static UnityEngine.UI.Button CreateCozyHometownCard(Transform parent, string name, string title, string desc,
            Sprite postcardSprite, TMP_FontAsset titleFont, TMP_FontAsset bodyFont, Sprite slotSprite,
            out UnityEngine.UI.Image bg, out TextMeshProUGUI titleTxt)
        {
            bg = UiFactory.CreatePanel(name, parent, Color.white, slotSprite, true, 1.85f);
            var btn = bg.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bg;

            var hlg = bg.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 20, 14, 10);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var picRt = UiFactory.CreateRect("Postcard", bg.transform);
            picRt.sizeDelta = new Vector2(60f, 60f);
            var picLe = picRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            picLe.minWidth = 60f;
            picLe.preferredWidth = 60f;
            picLe.preferredHeight = 60f;
            picLe.flexibleWidth = 0f;
            var picImg = picRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            picImg.sprite = postcardSprite;
            picImg.preserveAspect = true;
            picImg.raycastTarget = false;

            var textCol = UiFactory.CreateRect("TextCol", bg.transform);
            textCol.sizeDelta = new Vector2(0f, 64f);
            var textLe = textCol.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            textLe.flexibleWidth = 1f;
            textLe.preferredHeight = 64f;
            var vlg = textCol.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.spacing = 2f;
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            titleTxt = UiFactory.CreateText("Title", textCol, title, titleFont, 16.5f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 20f;

            var descTxt = UiFactory.CreateText("Desc", textCol, desc, bodyFont, 11.5f, UiTheme.InkSecondary, TextAlignmentOptions.TopLeft);
            descTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;
            return btn;
        }

        static void RegisterBuildScenes()
        {
            MainMenuSceneBuilder.RegisterAllBuildScenes();
        }
    }
}
