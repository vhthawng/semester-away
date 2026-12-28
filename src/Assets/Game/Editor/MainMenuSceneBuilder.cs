using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor
{
    public static class MainMenuSceneBuilder
    {
        public const string MainMenuScenePath = "Assets/Game/Scenes/MainMenu.unity";

        [MenuItem("Học Kỳ Đầu Tiên/03 - Build Main Menu & Save Slots Scene")]
        public static void BuildMainMenuScene()
        {
            GameBootstrapTools.EnsureFolder("Assets/Game/Scenes");
            GameBootstrapTools.EnsureFolder("Assets/Game/UI/MainMenu");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            if (catalog == null)
            {
                CharacterCreateSceneBuilder.BuildAll();
                catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            }

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayFont == null) displayFont = bodyFontBold;
            if (displayBold == null) displayBold = bodyFontBold;

            var backdropSp = LoadSprite(UiTheme.TitleBackgroundPath);
            var riderSp = LoadSprite(UiTheme.TitleRiderPath);
            var thinSp = LoadSprite(UiTheme.ThinPanelPath);
            var modalFrameSp = LoadSprite(UiTheme.WoodModalFramePath);
            var sectionBoxSp = LoadSprite(UiTheme.SectionGroupBoxPath);
            var slotNormalSp = LoadSprite(UiTheme.SlotTileNormalPath);
            var slotSelectedSp = LoadSprite(UiTheme.SlotTileSelectedPath);
            var woodBtnNormalSp = LoadSprite(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = LoadSprite(UiTheme.WoodButtonSelectedPath);
            var greenBtnPrimarySp = LoadSprite(UiTheme.GreenButtonPrimaryPath);
            var roundedSp = LoadSprite(UiTheme.RoundedSpritePath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "MainMenu";
            Physics2D.gravity = Vector2.zero;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.24f, 0.28f, 0.22f, 1f);
            cam.cullingMask = 0;

            var canvas = UiFactory.CreateRootCanvas("MainMenuCanvas", out _);
            canvas.sortingOrder = 30000;

            // 1. Sunlit KHTN Campus Overview Backdrop (same cozy world as CharacterCreate!)
            var campusBg = UiFactory.CreateRect("CampusOverviewBackdrop", canvas.transform);
            UiFactory.StretchFill(campusBg);
            var campusBgImg = campusBg.gameObject.AddComponent<UnityEngine.UI.Image>();
            campusBgImg.sprite = backdropSp;
            campusBgImg.preserveAspect = false;
            campusBgImg.raycastTarget = false;
            var bgFitter = campusBg.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            bgFitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = 1672f / 941f;

            var dimmer = UiFactory.CreatePanel("MenuWarmDimmer", canvas.transform, new Color(0.05f, 0.05f, 0.08f, 0.30f), null, true);
            UiFactory.StretchFill(dimmer.rectTransform);

            // 2. Centered Cozy Wood Modal Window (1160x758)
            var modalRt = UiFactory.CreateRect("MainMenuModal", dimmer.transform);
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.sizeDelta = new Vector2(1160f, 758f);
            modalRt.anchoredPosition = new Vector2(0f, -6f);
            var modalImg = modalRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            modalImg.sprite = thinSp;
            modalImg.type = UnityEngine.UI.Image.Type.Sliced;
            modalImg.pixelsPerUnitMultiplier = 1.5f;
            modalImg.raycastTarget = false;

            // Sculpted Green Header Ribbon Title
            var titleTxt = UiFactory.CreateText("MenuBannerTitle", modalRt, "FRESHMAN SURVIVAL",
                displayFont, 36f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchoredPosition = new Vector2(0f, -36f);
            titleTxt.rectTransform.sizeDelta = new Vector2(540f, 52f);
            var titleShadow = titleTxt.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            titleShadow.effectColor = new Color(0.08f, 0.22f, 0.13f, 0.85f);
            titleShadow.effectDistance = new Vector2(0f, -2.5f);

            // Inner Workspace
            var bodyRt = UiFactory.CreateRect("MenuBody", modalRt);
            UiFactory.StretchFill(bodyRt, 48f, 36f, 48f, 108f);
            var bodyVlg = bodyRt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            bodyVlg.spacing = 10f;
            bodyVlg.childControlWidth = true;
            bodyVlg.childControlHeight = true;
            bodyVlg.childForceExpandHeight = false;

            var subtitle = UiFactory.CreateText("MenuSubtitle", bodyRt,
                "Chọn 1 trong 3 ô lưu độc lập để tiếp tục hoặc bắt đầu lượt mới tại KHTN Cơ sở 2",
                bodyFontBold, 14f, UiTheme.TextMuted, TextAlignmentOptions.Center);
            subtitle.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 22f;

            // 3 Independent Save Slot Cards Row
            var slotsRow = UiFactory.CreateRect("SaveSlotsRow", bodyRt);
            var slotsLe = slotsRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            slotsLe.flexibleHeight = 1f;
            slotsLe.minHeight = 368f;
            var slotsHlg = slotsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            slotsHlg.spacing = 18f;
            slotsHlg.childControlWidth = true;
            slotsHlg.childControlHeight = true;
            slotsHlg.childForceExpandWidth = true;
            slotsHlg.childForceExpandHeight = true;

            var cardRefs = new MainMenuController.SlotCardRefs[3];
            for (int i = 0; i < 3; i++)
            {
                cardRefs[i] = BuildSlotCard(slotsRow, i + 1, displayBold, bodyFont, bodyFontBold,
                    thinSp, slotNormalSp, greenBtnPrimarySp, woodBtnNormalSp);
            }

            // Bottom Utility Bar (Status on left + Settings / Credits / Quit on right)
            var bottomBar = UiFactory.CreateRect("BottomUtilityBar", bodyRt);
            bottomBar.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 54f;
            var bottomHlg = bottomBar.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            bottomHlg.spacing = 12f;
            bottomHlg.childAlignment = TextAnchor.MiddleRight;
            bottomHlg.childControlWidth = true;
            bottomHlg.childControlHeight = true;
            bottomHlg.childForceExpandWidth = false;

            var statusTxt = UiFactory.CreateText("StatusBanner", bottomBar,
                "3 ô lưu cục bộ độc lập — không cần mạng hay tài khoản.",
                bodyFontBold, 13.5f, UiTheme.TextMuted, TextAlignmentOptions.MidlineLeft);
            statusTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            var settingsBtn = UiFactory.CreateCozyButton("BtnSettings", bottomBar, "Cài đặt", displayBold, woodBtnNormalSp, UiTheme.InkOnWood, out _, 19f, 1.6f, true);
            settingsBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 136f;

            var creditsBtn = UiFactory.CreateCozyButton("BtnCredits", bottomBar, "Thông tin nhóm", displayBold, woodBtnNormalSp, UiTheme.InkOnWood, out _, 19f, 1.6f, true);
            creditsBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 186f;

            var quitBtn = UiFactory.CreateCozyButton("BtnQuit", bottomBar, "Thoát", displayBold, woodBtnNormalSp, UiTheme.InkOnWood, out _, 19f, 1.6f, true);
            quitBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 118f;

            var title = BuildTitleScreen(canvas.transform, backdropSp, riderSp, displayFont, displayBold,
                greenBtnPrimarySp, woodBtnNormalSp, out var startBtn, out var titleSettingsBtn, out var titleQuitBtn);

            // ===== OVERLAY 1: OVERWRITE CONFIRMATION MODAL =====
            var ovRoot = BuildOverlayModal(canvas.transform, "OverwriteConfirmModal", "XÁC NHẬN THAY THẾ Ô LƯU",
                640f, 340f, displayFont, thinSp, out var ovBody);
            var ovMsg = UiFactory.CreateText("OverwriteMessage", ovBody, "", bodyFontBold, 15.5f, UiTheme.TextLight, TextAlignmentOptions.Center);
            ovMsg.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;

            var ovBtnRow = UiFactory.CreateRect("OverwriteButtons", ovBody);
            ovBtnRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 54f;
            var ovHlg = ovBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            ovHlg.spacing = 16f;
            ovHlg.childAlignment = TextAnchor.MiddleCenter;
            ovHlg.childControlWidth = true;
            ovHlg.childControlHeight = true;
            ovHlg.childForceExpandWidth = false;

            var ovCancelBtn = UiFactory.CreateCozyButton("BtnOverwriteCancel", ovBtnRow, "Hủy (Giữ lượt cũ)", displayBold, greenBtnPrimarySp, UiTheme.InkOnDark, out _, 19f, 1.6f, true);
            ovCancelBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 224f;

            var ovConfirmBtn = UiFactory.CreateCozyButton("BtnOverwriteConfirm", ovBtnRow, "Tiếp tục tạo mới", displayBold, woodBtnNormalSp, UiTheme.InkOnWood, out _, 19f, 1.6f, true);
            ovConfirmBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 204f;
            ovRoot.SetActive(false);

            // ===== OVERLAY 2: SETTINGS MODAL (3 AUDIO CHANNELS) =====
            var setRoot = BuildOverlayModal(canvas.transform, "SettingsModal", "CÀI ĐẶT ÂM LƯỢNG",
                620f, 380f, displayFont, thinSp, out var setBody);

            CreateVolumeRow(setBody, "MasterRow", "Âm lượng tổng", bodyFontBold, roundedSp, out var masterSlider, out var masterVal);
            CreateVolumeRow(setBody, "MusicRow", "Âm lượng nhạc nền", bodyFontBold, roundedSp, out var musicSlider, out var musicVal);
            CreateVolumeRow(setBody, "SfxRow", "Hiệu ứng & môi trường", bodyFontBold, roundedSp, out var sfxSlider, out var sfxVal);

            var setHint = UiFactory.CreateText("SettingsHint", setBody, "Cài đặt được lưu tự động và giữ nguyên sau khi đóng/mở game.",
                bodyFont, 13f, UiTheme.TextMuted, TextAlignmentOptions.Center);
            setHint.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 24f;

            var setCloseRow = UiFactory.CreateRect("SettingsCloseRow", setBody);
            setCloseRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 52f;
            var setCloseHlg = setCloseRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            setCloseHlg.childAlignment = TextAnchor.MiddleCenter;
            setCloseHlg.childControlWidth = true;
            setCloseHlg.childControlHeight = true;
            setCloseHlg.childForceExpandWidth = false;
            var setCloseBtn = UiFactory.CreateCozyButton("BtnSettingsClose", setCloseRow, "Đóng", displayBold, greenBtnPrimarySp, UiTheme.InkOnDark, out _, 20f, 1.6f, true);
            setCloseBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 170f;
            setRoot.SetActive(false);

            // ===== OVERLAY 3: CREDITS / TEAM INFO MODAL =====
            var credRoot = BuildOverlayModal(canvas.transform, "CreditsModal", "THÔNG TIN NHÓM THỰC HIỆN",
                600f, 330f, displayFont, thinSp, out var credBody);
            var credText = UiFactory.CreateText("CreditsText", credBody,
                "FRESHMAN SURVIVAL\n\n" +
                "Đồ án Phát triển Game — Nhóm 13\n" +
                "Trường Đại học Khoa học Tự nhiên, ĐHQG-HCM (Cơ sở 2)\n" +
                "Thể loại: 2D Top-Down Đời thường · Chơi đơn ngoại tuyến trên PC Windows",
                bodyFontBold, 15f, UiTheme.TextLight, TextAlignmentOptions.Center);
            credText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;

            var credCloseRow = UiFactory.CreateRect("CreditsCloseRow", credBody);
            credCloseRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 50f;
            var credCloseHlg = credCloseRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            credCloseHlg.childAlignment = TextAnchor.MiddleCenter;
            credCloseHlg.childControlWidth = true;
            credCloseHlg.childControlHeight = true;
            credCloseHlg.childForceExpandWidth = false;
            var credCloseBtn = UiFactory.CreateCozyButton("BtnCreditsClose", credCloseRow, "Đóng", displayBold, greenBtnPrimarySp, UiTheme.InkOnDark, out _, 20f, 1.6f, true);
            credCloseBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 160f;
            credRoot.SetActive(false);

            // Wire Controller
            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            controller.WireReferences(
                catalog, sectionBoxSp, slotSelectedSp, greenBtnPrimarySp, woodBtnNormalSp, woodBtnSelectedSp,
                cardRefs, statusTxt, settingsBtn, creditsBtn, quitBtn,
                ovRoot, ovMsg, ovCancelBtn, ovConfirmBtn,
                setRoot, masterSlider, masterVal, musicSlider, musicVal, sfxSlider, sfxVal, setCloseBtn,
                credRoot, credCloseBtn);
            controller.WireTitle(title, startBtn, titleSettingsBtn, titleQuitBtn);

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
            RegisterAllBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("MAIN_MENU_BUILD_OK: " + MainMenuScenePath);
        }

        static GameObject BuildTitleScreen(Transform canvasRoot, Sprite backdrop, Sprite rider,
            TMP_FontAsset titleFont, TMP_FontAsset buttonFont, Sprite startSprite, Sprite smallSprite,
            out UnityEngine.UI.Button startButton, out UnityEngine.UI.Button settingsButton, out UnityEngine.UI.Button quitButton)
        {
            var root = UiFactory.CreateRect("TitleScreen", canvasRoot);
            UiFactory.StretchFill(root);

            var bg = UiFactory.CreatePanel("TitleBackground", root, Color.white, backdrop, true);
            var fitter = bg.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fitter.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 1672f / 941f;

            var riderImg = UiFactory.CreatePanel("TitleRider", root, Color.white, rider);
            SetAnchors(riderImg.rectTransform, 0.42f, 0.01f, 0.94f, 0.82f);
            riderImg.preserveAspect = true;
            riderImg.gameObject.AddComponent<UiBob>();

            var logoRt = UiFactory.CreateRect("TitleLogo", root);
            SetAnchors(logoRt, 0.03f, 0.55f, 0.52f, 0.95f);
            logoRt.localRotation = Quaternion.Euler(0f, 0f, 4f);
            var outline = GetTitleMaterial(titleFont);
            CreateLogoLine(logoRt, "LogoTop", "FRESHMAN", titleFont, outline, new Color(1f, 0.83f, 0.20f), 0.48f, 1f);
            CreateLogoLine(logoRt, "LogoBottom", "SURVIVAL", titleFont, outline, new Color(1f, 0.55f, 0.16f), 0f, 0.52f);

            startButton = UiFactory.CreateCozyButton("BtnStart", root, "BẮT ĐẦU", titleFont, startSprite, UiTheme.InkOnDark, out _, 40f, 1f, true);
            var startRt = (RectTransform)startButton.transform;
            SetAnchors(startRt, 0.12f, 0.10f, 0.34f, 0.20f);

            settingsButton = UiFactory.CreateCozyButton("BtnTitleSettings", root, "Cài đặt", buttonFont, smallSprite, UiTheme.InkOnWood, out _, 18f, 1.6f, true);
            PinTopRight((RectTransform)settingsButton.transform, -146f);
            quitButton = UiFactory.CreateCozyButton("BtnTitleQuit", root, "Thoát", buttonFont, smallSprite, UiTheme.InkOnWood, out _, 18f, 1.6f, true);
            PinTopRight((RectTransform)quitButton.transform, -20f);

            return root.gameObject;
        }

        static void SetAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void PinTopRight(RectTransform rt, float x)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(x, -20f);
            rt.sizeDelta = new Vector2(116f, 46f);
        }

        static void CreateLogoLine(RectTransform parent, string name, string text, TMP_FontAsset font, Material material,
            Color color, float minY, float maxY)
        {
            var label = UiFactory.CreateText(name, parent, text, font, 96f, color, TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(label.rectTransform, 0f, minY, 1f, maxY);
            label.enableAutoSizing = true;
            label.fontSizeMin = 40f;
            label.fontSizeMax = 130f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            if (material != null) label.fontSharedMaterial = material;
        }

        /// <summary>Outlined copy of the display font material, saved as an asset so the scene can reference it.</summary>
        static Material GetTitleMaterial(TMP_FontAsset font)
        {
            const string path = "Assets/Game/UI/MainMenu/TitleLogo.mat";
            if (font == null || font.material == null) return null;
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material) { name = "TitleLogo" };
                AssetDatabase.CreateAsset(material, path);
            }
            material.mainTexture = font.material.mainTexture;
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor("_OutlineColor", new Color(0.26f, 0.12f, 0.04f, 1f));
            material.SetFloat("_OutlineWidth", 0.24f);
            material.SetFloat("_FaceDilate", 0.18f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static MainMenuController.SlotCardRefs BuildSlotCard(Transform parent, int slotIndex,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyFontBold,
            Sprite cardBgSprite, Sprite innerSlotSprite, Sprite greenBtnSprite, Sprite woodBtnSprite)
        {
            var cardImg = UiFactory.CreatePanel($"SaveSlotCard_{slotIndex}", parent, Color.white, cardBgSprite, false, 2.2f);
            var vlg = cardImg.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 22, 16, 16);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            // Header row: Ô LƯU X + Status badge
            var headRow = UiFactory.CreateRect("HeaderRow", cardImg.transform);
            headRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 28f;
            var headHlg = headRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            headHlg.childControlWidth = true;
            headHlg.childControlHeight = true;

            var headerTxt = UiFactory.CreateText("SlotTitle", headRow, $"Ô LƯU {slotIndex}", displayBold, 21f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            headerTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;

            var badgeTxt = UiFactory.CreateText("StatusBadge", headRow, "Ô TRỐNG", bodyFontBold, 12.5f, UiTheme.TextMuted, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            badgeTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 128f;

            // Visual Preview Showcase Box (Hometown Postcard + Outfit Icon OR Empty/Error emblem)
            var visualBox = UiFactory.CreatePanel("VisualPreviewBox", cardImg.transform, Color.white, innerSlotSprite, false, 1.6f);
            visualBox.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 112f;

            var visualRow = UiFactory.CreateRect("IconsRow", visualBox.transform);
            UiFactory.StretchFill(visualRow, 14f, 12f, 14f, 12f);
            var visualHlg = visualRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            visualHlg.spacing = 14f;
            visualHlg.childAlignment = TextAnchor.MiddleCenter;
            visualHlg.childControlWidth = false;
            visualHlg.childControlHeight = false;

            var townImgRt = UiFactory.CreateRect("HometownEmblem", visualRow);
            townImgRt.sizeDelta = new Vector2(80f, 80f);
            var townImg = townImgRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            townImg.preserveAspect = true;
            townImg.raycastTarget = false;
            townImgRt.gameObject.SetActive(false);

            var outfitImgRt = UiFactory.CreateRect("OutfitIcon", visualRow);
            outfitImgRt.sizeDelta = new Vector2(78f, 78f);
            var outfitImg = outfitImgRt.gameObject.AddComponent<UnityEngine.UI.Image>();
            outfitImg.preserveAspect = true;
            outfitImg.raycastTarget = false;
            outfitImgRt.gameObject.SetActive(false);

            var emptyRoot = UiFactory.CreateRect("EmptyEmblem", visualBox.transform).gameObject;
            UiFactory.StretchFill(emptyRoot.GetComponent<RectTransform>(), 12f, 10f, 12f, 10f);
            UiFactory.CreateText("EmptyPlus", emptyRoot.transform, "+", displayBold, 44f, new Color(0.55f, 0.42f, 0.28f, 0.55f), TextAlignmentOptions.Center, FontStyles.Bold);

            var errRoot = UiFactory.CreateRect("CorruptedEmblem", visualBox.transform).gameObject;
            UiFactory.StretchFill(errRoot.GetComponent<RectTransform>(), 12f, 10f, 12f, 10f);
            UiFactory.CreateText("ErrBang", errRoot.transform, "!", displayBold, 44f, UiTheme.ErrorText, TextAlignmentOptions.Center, FontStyles.Bold);
            errRoot.SetActive(false);

            // Text Info
            var nameTxt = UiFactory.CreateText("PlayerName", cardImg.transform, "Chưa có lượt chơi", displayBold, 22f, UiTheme.TextLight, TextAlignmentOptions.Center, FontStyles.Bold);
            nameTxt.enableAutoSizing = true;
            nameTxt.fontSizeMin = 15f;
            nameTxt.fontSizeMax = 22f;
            nameTxt.textWrappingMode = TextWrappingModes.NoWrap;
            nameTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 30f;

            var metaTxt = UiFactory.CreateText("MetaLine", cardImg.transform, "Sẵn sàng bắt đầu học kỳ mới", bodyFontBold, 13.5f, UiTheme.TextMuted, TextAlignmentOptions.Center);
            metaTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 22f;

            var detailTxt = UiFactory.CreateText("DetailLine", cardImg.transform, "Mỗi ô lưu độc lập một nhân vật,\nmột quê và tiến độ riêng.", bodyFont, 12.5f, UiTheme.TextMuted, TextAlignmentOptions.Center);
            detailTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;

            // Buttons (Continue + New Game)
            var contBtn = UiFactory.CreateCozyButton($"BtnContinue_{slotIndex}", cardImg.transform, "Tiếp tục", displayBold, greenBtnSprite, UiTheme.InkOnDark, out var contLbl, 19f, 1.6f, true);
            contBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 46f;

            var newBtn = UiFactory.CreateCozyButton($"BtnNewGame_{slotIndex}", cardImg.transform, "Chơi mới", displayBold, woodBtnSprite, UiTheme.InkOnWood, out var newLbl, 18f, 1.6f, true);
            newBtn.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 44f;

            return new MainMenuController.SlotCardRefs
            {
                slotIndex = slotIndex,
                cardBg = cardImg,
                headerText = headerTxt,
                statusBadgeText = badgeTxt,
                hometownImage = townImg,
                outfitImage = outfitImg,
                emptyIconRoot = emptyRoot,
                corruptedIconRoot = errRoot,
                playerNameText = nameTxt,
                metaLineText = metaTxt,
                detailLineText = detailTxt,
                continueButton = contBtn,
                continueBg = contBtn.GetComponent<UnityEngine.UI.Image>(),
                continueLabel = contLbl,
                newGameButton = newBtn,
                newGameBg = newBtn.GetComponent<UnityEngine.UI.Image>(),
                newGameLabel = newLbl
            };
        }

        static GameObject BuildOverlayModal(Transform parent, string name, string title, float width, float height,
            TMP_FontAsset titleFont, Sprite panelSprite, out RectTransform bodyRoot)
        {
            var dim = UiFactory.CreatePanel(name, parent, new Color(0.08f, 0.06f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(dim.rectTransform);

            var panel = UiFactory.CreatePanel("DialogPanel", dim.transform, Color.white, panelSprite, false, 1.7f);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            panel.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            panel.rectTransform.sizeDelta = new Vector2(width, height);

            var vlg = panel.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 24, 24);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var titleTxt = UiFactory.CreateText("DialogTitle", panel.transform, title, titleFont, 24f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            titleTxt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 36f;

            bodyRoot = UiFactory.CreateRect("DialogBody", panel.transform);
            bodyRoot.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleHeight = 1f;
            var bodyVlg = bodyRoot.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            bodyVlg.spacing = 14f;
            bodyVlg.childControlWidth = true;
            bodyVlg.childControlHeight = true;
            bodyVlg.childForceExpandHeight = false;

            return dim.gameObject;
        }

        internal static void CreateVolumeRow(Transform parent, string name, string label, TMP_FontAsset font, Sprite roundedSprite,
            out UnityEngine.UI.Slider slider, out TextMeshProUGUI valueText)
        {
            var row = UiFactory.CreateRect(name, parent);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 42f;
            var hlg = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var lbl = UiFactory.CreateText("Label", row, label, font, 15f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 236f;

            // uGUI Slider
            var sliderRt = UiFactory.CreateRect("Slider", row);
            sliderRt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1f;
            slider = sliderRt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.85f;

            var bg = UiFactory.CreatePanel("Background", sliderRt, new Color(0.80f, 0.72f, 0.58f, 1f), roundedSprite, false);
            bg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            bg.rectTransform.offsetMin = Vector2.zero;
            bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = UiFactory.CreateRect("FillArea", sliderRt);
            fillArea.anchorMin = new Vector2(0f, 0.35f);
            fillArea.anchorMax = new Vector2(1f, 0.65f);
            fillArea.offsetMin = new Vector2(4f, 0f);
            fillArea.offsetMax = new Vector2(-4f, 0f);

            var fill = UiFactory.CreatePanel("Fill", fillArea, UiTheme.ForestMid, roundedSprite, false);
            UiFactory.StretchFill(fill.rectTransform);
            slider.fillRect = fill.rectTransform;

            var handleArea = UiFactory.CreateRect("HandleSlideArea", sliderRt);
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.offsetMin = new Vector2(12f, -12f);
            handleArea.offsetMax = new Vector2(-12f, 12f);

            var handle = UiFactory.CreatePanel("Handle", handleArea, UiTheme.AccentGold, roundedSprite, true);
            handle.rectTransform.sizeDelta = new Vector2(24f, 0f);
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;

            valueText = UiFactory.CreateText("ValueText", row, "85%", font, 15f, UiTheme.BannerGold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            valueText.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredWidth = 54f;
        }

        static Sprite LoadSprite(string path)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) throw new InvalidOperationException("Missing sprite: " + path);
            return sp;
        }

        public static void RegisterAllBuildScenes()
        {
            var list = new List<EditorBuildSettingsScene>();
            void AddIfExists(string path)
            {
                if (System.IO.File.Exists(path))
                    list.Add(new EditorBuildSettingsScene(path, true));
            }
            AddIfExists(MainMenuScenePath);
            AddIfExists(CharacterCreateSceneBuilder.CharacterCreateScenePath);
            AddIfExists(CharacterCreateSceneBuilder.PlaygroundScenePath);
            AddIfExists(HometownStationSceneBuilder.HometownStationScenePath);
            AddIfExists(BusTerminalSceneBuilder.BusTerminalScenePath);
            AddIfExists(DormStreetSceneBuilder.DormStreetScenePath);
            AddIfExists(CampusExpansionSceneBuilder.CampusScenePath);
            AddIfExists(Chapter1SceneBuilder.Chapter1ScenePath);
            AddIfExists("Assets/Scenes/CampusPrototype.unity");
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
