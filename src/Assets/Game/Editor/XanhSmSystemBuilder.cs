using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Transport;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Shared Editor builder for the reusable 2-way Xanh SM pickup + Anh Tý dialogue + 2D Parallax Cutscene system.
    /// Used in BOTH Scene_BusTerminal (Arrival: Left->Right) and Scene_DormStreet (Departure: Right->Left).
    /// </summary>
    public static class XanhSmSystemBuilder
    {
        public const string XanhArt = "Assets/Game/Art/XanhSM/";
        public const string CutsceneArt = XanhArt + "Cutscene/";

        public static void EnsureImportSettings()
        {
            ConfigureSprite(XanhArt + "xanhsm-bike-side-back.png", 48f, new Vector2(0.5f, 0f));
            ConfigureSprite(XanhArt + "xanhsm-bike-side-front.png", 48f, new Vector2(0.5f, 0f));
            ConfigureSprite(XanhArt + "driver-ride-side-0.png", 96f, new Vector2(0.5f, 6f / 160f));
            ConfigureSprite(XanhArt + "driver-ride-side-1.png", 96f, new Vector2(0.5f, 6f / 160f));
            ConfigureSprite(XanhArt + "driver-portrait-grin.png", 96f, new Vector2(0.5f, 0.5f));
            ConfigureSprite(XanhArt + "driver-portrait-whistle.png", 96f, new Vector2(0.5f, 0.5f));
            ConfigureSlicedSprite(XanhArt + "speech-bubble-9slice.png", 48f, new Vector2(0.5f, 0.5f), new Vector4(10f, 10f, 10f, 10f));
            ConfigureSprite(XanhArt + "speech-bubble-tail.png", 48f, new Vector2(0.5f, 0f));

            ConfigureSprite(CutsceneArt + "bg-saigon-skyline-morning.png", 48f, new Vector2(0.5f, 0.5f));
            ConfigureSprite(CutsceneArt + "bg-saigon-skyline-sunset.png", 48f, new Vector2(0.5f, 0.5f));
            ConfigureSprite(CutsceneArt + "mid-thuduc-street-morning.png", 48f, new Vector2(0.5f, 0.5f));
            ConfigureSprite(CutsceneArt + "mid-thuduc-street-sunset.png", 48f, new Vector2(0.5f, 0.5f));
            ConfigureSprite(CutsceneArt + "road-saigon-morning.png", 48f, new Vector2(0.5f, 0.5f));
            ConfigureSprite(CutsceneArt + "road-saigon-sunset.png", 48f, new Vector2(0.5f, 0.5f));
        }

        public static void ConfigureSprite(string assetPath, float ppu, Vector2 pivot)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) return;
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            imp.SetTextureSettings(settings);
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 2048;

            var standalone = imp.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.format = TextureImporterFormat.RGBA32;
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            standalone.maxTextureSize = 2048;
            imp.SetPlatformTextureSettings(standalone);

            imp.SaveAndReimport();
        }

        public static void ConfigureSlicedSprite(string assetPath, float ppu, Vector2 pivot, Vector4 border)
        {
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) return;
            }

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(settings);
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 2048;

            var standalone = imp.GetPlatformTextureSettings("Standalone");
            standalone.overridden = true;
            standalone.format = TextureImporterFormat.RGBA32;
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            standalone.maxTextureSize = 2048;
            imp.SetPlatformTextureSettings(standalone);

            imp.SaveAndReimport();
        }

        public static XanhSmPickupController AttachXanhSmSystem(
            Transform worldParent,
            Transform hudCanvas,
            Camera mainCamera,
            PlayerExplorer player,
            PhoneOverlayUI phoneOverlay,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold,
            TMP_FontAsset bodyFont,
            TMP_FontAsset bodyBold,
            Sprite shadowSprite,
            XanhSmRideMode mode,
            string targetSceneName,
            float zoneMinX, float zoneMaxX, float zoneMinY, float zoneMaxY,
            float spawnX, float stopX, float roadY,
            string bubblePrompt)
        {
            EnsureImportSettings();

            var bikeBackSp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "xanhsm-bike-side-back.png");
            var bikeFrontSp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "xanhsm-bike-side-front.png");
            var drv0Sp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "driver-ride-side-0.png");
            var drv1Sp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "driver-ride-side-1.png");
            var grinSp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "driver-portrait-grin.png");
            var whistleSp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "driver-portrait-whistle.png");
            var bubble9Sp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "speech-bubble-9slice.png");
            var bubbleTailSp = AssetDatabase.LoadAssetAtPath<Sprite>(XanhArt + "speech-bubble-tail.png");
            var thinWoodSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Resources/UI/ThinWoodPanel.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodModalFramePath);
            var woodBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            var greenBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.GreenButtonPrimaryPath);
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            var boxSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/prop-styrofoam-box.png");
            var valiSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/FinalExam/PackingV2/pack_vali_closed.png");

            // ===== 1. AUTO-SIZING 9-SLICE THINKING BUBBLE ABOVE PLAYER =====
            var playerBubbleAuto = BuildAutoSizeBubble(
                worldParent, "XanhSm_PlayerThinkingBubble",
                bubble9Sp, bubbleTailSp, bodyBold,
                baseSortingOrder: 22000, maxTextWidth: 4.1f, fontSize: 2.10f,
                textColor: new Color(0.18f, 0.11f, 0.06f, 1f),
                initialText: bubblePrompt);
            var bubbleGo = playerBubbleAuto.gameObject;
            var bTmp = playerBubbleAuto.TextMesh;
            bubbleGo.SetActive(false);

            // ===== 2. AUTHENTIC 2-LAYER XANH SM VINFAST SCOOTER + NATIVE 160x160 ANH TÝ RIG IN WORLD =====
            // Uses exact CampusAmbientTrafficController back+front scooter layering so Anh Tý sits INSIDE the scooter!
            int rigBaseOrder = Mathf.RoundToInt(-roadY * 100f);
            var rigGo = new GameObject("XanhSm_DriverRig");
            rigGo.transform.SetParent(worldParent, false);
            rigGo.transform.position = new Vector3(spawnX, roadY, 0f);
            rigGo.transform.localScale = new Vector3(1.16f, 1.16f, 1f);

            var interactCol = rigGo.AddComponent<BoxCollider2D>();
            interactCol.isTrigger = true;
            interactCol.size = new Vector2(3.2f, 3.0f);
            interactCol.offset = new Vector2(0f, 1.2f);

            if (shadowSprite != null)
            {
                var sh = new GameObject("BikeShadow");
                sh.transform.SetParent(rigGo.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                sh.transform.localScale = new Vector3(2.35f, 0.56f, 1f);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(0.03f, 0.05f, 0.07f, 0.56f);
                shSr.sortingOrder = rigBaseOrder - 2;
            }

            var chassisGo = new GameObject("ChassisRoot");
            chassisGo.transform.SetParent(rigGo.transform, false);

            // Scooter BACK layer (behind rider)
            var bodyBackGo = new GameObject("ScooterBackLayer");
            bodyBackGo.transform.SetParent(chassisGo.transform, false);
            var bodyBackSr = bodyBackGo.AddComponent<SpriteRenderer>();
            bodyBackSr.sprite = bikeBackSp;
            bodyBackSr.sortingOrder = rigBaseOrder;

            // Native 160x160 Anh Tý seated INSIDE the scooter (exact CampusAmbientTrafficController seat offset!)
            var drvGo = new GameObject("Driver_AnhTy");
            drvGo.transform.SetParent(chassisGo.transform, false);
            drvGo.transform.localPosition = new Vector3(-0.22f, 0.13f, 0f);
            drvGo.transform.localScale = Vector3.one;
            var drvSr = drvGo.AddComponent<SpriteRenderer>();
            drvSr.sprite = drv0Sp;
            drvSr.sortingOrder = rigBaseOrder + 3;

            // Scooter FRONT leg shield & handlebar layer (renders IN FRONT OF rider's knees & hands!)
            var bodyFrontGo = new GameObject("ScooterFrontLayer");
            bodyFrontGo.transform.SetParent(chassisGo.transform, false);
            var bodyFrontSr = bodyFrontGo.AddComponent<SpriteRenderer>();
            bodyFrontSr.sprite = bikeFrontSp;
            bodyFrontSr.sortingOrder = rigBaseOrder + 6;

            GameObject signalGo = null;
            if (shadowSprite != null)
            {
                signalGo = new GameObject("TurnSignalGlow");
                signalGo.transform.SetParent(chassisGo.transform, false);
                signalGo.transform.localPosition = new Vector3(0.84f, 0.96f, 0f);
                signalGo.transform.localScale = new Vector3(0.42f, 0.42f, 1f);
                var sigSr = signalGo.AddComponent<SpriteRenderer>();
                sigSr.sprite = shadowSprite;
                sigSr.color = new Color(1.0f, 0.72f, 0.14f, 0.85f);
                sigSr.sortingOrder = rigBaseOrder + 8;
                signalGo.SetActive(false);
            }

            // Arrival Beacon above Anh Tý when stopped & ready (zero missing glyphs!)
            var beaconGo = new GameObject("XanhSm_ReadyBeacon");
            beaconGo.transform.SetParent(rigGo.transform, false);
            beaconGo.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            var beaconTmp = beaconGo.AddComponent<TextMeshPro>();
            if (displayBold != null) beaconTmp.font = displayBold;
            beaconTmp.text = "ANH TÝ XANH SM [E]";
            beaconTmp.fontSize = 2.4f;
            beaconTmp.alignment = TextAlignmentOptions.Center;
            beaconTmp.color = new Color(0.18f, 0.98f, 0.94f, 1f);
            beaconTmp.outlineWidth = 0.24f;
            beaconTmp.outlineColor = new Color(0.04f, 0.14f, 0.16f, 1f);
            beaconTmp.sortingOrder = rigBaseOrder + 20;
            beaconGo.SetActive(false);

            var drvInteract = rigGo.AddComponent<XanhSmDriverInteractable>();
            rigGo.SetActive(false);

            // ===== 3. COZY WOOD 2-EXPRESSION DIALOGUE MODAL (ThinWoodPanel at 3.2x crisp 9-slice!) =====
            var dlgRoot = UiFactory.CreatePanel("XanhSmDialogueModal", hudCanvas, new Color(0.05f, 0.04f, 0.03f, 0.35f), null, true);
            UiFactory.StretchFill(dlgRoot.rectTransform);

            var dlgBox = UiFactory.CreatePanel("DialogueBox", dlgRoot.transform, new Color(1f, 1f, 1f, 0.95f), thinWoodSp, true, 3.2f);
            dlgBox.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            dlgBox.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            dlgBox.rectTransform.pivot = new Vector2(0.5f, 0f);
            dlgBox.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            dlgBox.rectTransform.sizeDelta = new Vector2(920f, 208f);

            var portFrame = UiFactory.CreatePanel("PortraitFrame", dlgBox.transform, new Color(0.06f, 0.18f, 0.20f, 0.88f), roundedSp, false);
            portFrame.rectTransform.anchorMin = portFrame.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            portFrame.rectTransform.pivot = new Vector2(0f, 0.5f);
            portFrame.rectTransform.anchoredPosition = new Vector2(28f, 0f);
            portFrame.rectTransform.sizeDelta = new Vector2(148f, 148f);

            var portImg = UiFactory.CreatePanel("PortraitImg", portFrame.transform, Color.white, null, false);
            portImg.sprite = grinSp;
            portImg.preserveAspect = true;
            UiFactory.StretchFill(portImg.rectTransform, 6f, 6f, 6f, 6f);

            var spkTxt = UiFactory.CreateText("SpeakerName", dlgBox.transform, "Anh Tý - Xanh SM", displayBold, 20f, new Color(0.32f, 0.96f, 0.94f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            spkTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            spkTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            spkTxt.rectTransform.pivot = new Vector2(0f, 1f);
            spkTxt.rectTransform.anchoredPosition = new Vector2(196f, -24f);
            spkTxt.rectTransform.sizeDelta = new Vector2(-230f, 30f);

            var bodyTxt = UiFactory.CreateText("DialogueBody", dlgBox.transform, "", bodyFont, 17f, new Color(0.97f, 0.94f, 0.88f, 1f), TextAlignmentOptions.TopLeft);
            bodyTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
            bodyTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            bodyTxt.rectTransform.offsetMin = new Vector2(196f, 62f);
            bodyTxt.rectTransform.offsetMax = new Vector2(-30f, -60f);

            var nextBtn = UiFactory.CreateCozyButton("BtnXanhSmNext", dlgBox.transform, "Tiếp tục [E / Space]", displayBold, greenBtnSp ?? woodBtnSp, UiTheme.InkOnDark, out var nextLbl, 15f, 1.4f, true);
            var nRt = nextBtn.GetComponent<RectTransform>();
            nRt.anchorMin = nRt.anchorMax = new Vector2(1f, 0f);
            nRt.pivot = new Vector2(1f, 0f);
            nRt.anchoredPosition = new Vector2(-28f, 20f);
            nRt.sizeDelta = new Vector2(214f, 40f);
            dlgRoot.gameObject.SetActive(false);

            // ===== 4. 2D PARALLAX CUTSCENE STAGE & HUD =====
            var cutscenePlayer = BuildCutsceneStageAndHud(
                worldParent, hudCanvas, mainCamera, catalog,
                displayBold, bodyFont, bodyBold, shadowSprite,
                bikeBackSp, bikeFrontSp, drv0Sp, drv1Sp, boxSp, valiSp, bubble9Sp, bubbleTailSp, thinWoodSp, woodBtnSp, roundedSp);

            // ===== 5. WIRE XANH SM PICKUP CONTROLLER =====
            var ctrlGo = new GameObject("XanhSmPickupController");
            ctrlGo.transform.SetParent(worldParent, false);
            var ctrl = ctrlGo.AddComponent<XanhSmPickupController>();
            drvInteract.Configure(ctrl, "XANHSM_DRIVER_ANHTY", "Lên xe Xanh SM của Anh Tý [E]");
            ctrl.WireReferences(
                mode, targetSceneName,
                zoneMinX, zoneMaxX, zoneMinY, zoneMaxY,
                spawnX, stopX, roadY,
                player, phoneOverlay, cutscenePlayer,
                bubbleGo.transform, bTmp, playerBubbleAuto, bubblePrompt,
                rigGo.transform, chassisGo.transform, null, null,
                drvSr, drv0Sp, drv1Sp, signalGo, beaconGo, drvInteract,
                dlgRoot.gameObject, portImg, grinSp, whistleSp, spkTxt, bodyTxt, nextBtn, nextLbl);

            return ctrl;
        }

        static XanhSmCutscenePlayer BuildCutsceneStageAndHud(
            Transform worldParent, Transform hudCanvas, Camera mainCamera, CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite shadowSprite,
            Sprite bikeBackSp, Sprite bikeFrontSp, Sprite drv0Sp, Sprite drv1Sp,
            Sprite boxSp, Sprite valiSp, Sprite bubble9Sp, Sprite bubbleTailSp, Sprite thinWoodSp, Sprite woodBtnSp, Sprite roundedSp)
        {
            var skyM = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneArt + "bg-saigon-skyline-morning.png");
            var midM = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneArt + "mid-thuduc-street-morning.png");
            var roadM = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneArt + "road-saigon-morning.png");
            var skyS = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneArt + "bg-saigon-skyline-sunset.png");
            var midS = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneArt + "mid-thuduc-street-sunset.png");
            var roadS = AssetDatabase.LoadAssetAtPath<Sprite>(CutsceneArt + "road-saigon-sunset.png");

            var stageGo = new GameObject("Zone_XanhSmCutsceneStage");
            stageGo.transform.SetParent(worldParent, false);
            stageGo.transform.position = XanhSmCutscenePlayer.StageOrigin;
            var st = stageGo.transform;

            // Layer 1: Sky & Skyline (1024x224 @ 48 PPU = 21.333u x 4.667u -> scale 1.25 = 26.667u x 5.833u)
            const float skyScale = 1.28f;
            float skyW = (1024f / 48f) * skyScale;
            CreateParallaxPair(st, "Cut_Sky", skyM, 2.75f, skyScale, skyW, -300, out var skyA, out var skyB, out var skySrA, out var skySrB);

            // Layer 2: Midground Thu Duc Shophouses & Trees (1024x256 @ 48 PPU = 21.333u x 5.333u -> scale 1.25 = 26.667u x 6.667u)
            const float midScale = 1.25f;
            float midW = (1024f / 48f) * midScale;
            CreateParallaxPair(st, "Cut_Mid", midM, -0.35f, midScale, midW, -200, out var midA, out var midB, out var midSrA, out var midSrB);

            // Layer 3: Fast Asphalt Road (512x128 @ 48 PPU = 10.667u -> scale 1.92 = 20.48u wide so both edges always fill 16:9!)
            const float roadScale = 1.92f;
            float roadW = (512f / 48f) * roadScale;
            CreateParallaxPair(st, "Cut_Road", roadM, -4.15f, roadScale, roadW, -100, out var roadA, out var roadB, out var roadSrA, out var roadSrB);

            // Hero Authentic 2-Layer Xanh SM Scooter + Native Anh Tý + Live 160x160 Player Passenger Rig
            var heroGo = new GameObject("Cut_HeroScooterRig");
            heroGo.transform.SetParent(st, false);
            heroGo.transform.localPosition = new Vector3(0.0f, -4.45f, 0f);
            heroGo.transform.localScale = new Vector3(1.52f, 1.52f, 1f);

            if (shadowSprite != null)
            {
                var sh = new GameObject("HeroShadow");
                sh.transform.SetParent(heroGo.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                sh.transform.localScale = new Vector3(2.45f, 0.56f, 1f);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(0.03f, 0.04f, 0.06f, 0.56f);
                shSr.sortingOrder = 490;
            }

            var chassis = new GameObject("HeroChassis");
            chassis.transform.SetParent(heroGo.transform, false);

            var bodyBackGo = new GameObject("HeroScooterBack");
            bodyBackGo.transform.SetParent(chassis.transform, false);
            var bodyBackSr = bodyBackGo.AddComponent<SpriteRenderer>();
            bodyBackSr.sprite = bikeBackSp;
            bodyBackSr.sortingOrder = 500;

            // Live Player Passenger sitting naturally on rear saddle right behind Anh Tý (exact same 160x160 scale!)
            var passengerVis = CharacterCreateSceneBuilder.CreateLayeredCharacter("HeroPassenger_Player", Vector3.zero, 0.96f, null);
            passengerVis.transform.SetParent(chassis.transform, false);
            passengerVis.transform.localPosition = new Vector3(-0.62f, 0.22f, 0f);
            passengerVis.SetPose(2, false, 0);
            passengerVis.SetRidingMotorbike(true, 0);
            passengerVis.SetBaseSortingOrder(506);

            // Native 160x160 Anh Tý driving in front gripping handlebars
            var drvGo = new GameObject("HeroDriver_AnhTy");
            drvGo.transform.SetParent(chassis.transform, false);
            drvGo.transform.localPosition = new Vector3(-0.18f, 0.14f, 0f);
            drvGo.transform.localScale = Vector3.one;
            var drvSr = drvGo.AddComponent<SpriteRenderer>();
            drvSr.sprite = drv0Sp;
            drvSr.sortingOrder = 514;

            // Scooter FRONT leg shield & handlebar layer (renders IN FRONT OF Anh Tý's knees!)
            var bodyFrontGo = new GameObject("HeroScooterFront");
            bodyFrontGo.transform.SetParent(chassis.transform, false);
            var bodyFrontSr = bodyFrontGo.AddComponent<SpriteRenderer>();
            bodyFrontSr.sprite = bikeFrontSp;
            bodyFrontSr.sortingOrder = 520;

            // Luggage prop 1: Mom's Styrofoam box strapped neatly on rear rack behind player (Morning Arrival)
            var boxObj = new GameObject("HeroLuggage_StyrofoamBox");
            boxObj.transform.SetParent(chassis.transform, false);
            boxObj.transform.localPosition = new Vector3(-1.02f, 0.72f, 0f);
            boxObj.transform.localScale = new Vector3(0.46f, 0.46f, 1f);
            var boxSr = boxObj.AddComponent<SpriteRenderer>();
            boxSr.sprite = boxSp;
            boxSr.sortingOrder = 522;

            // Luggage prop 2: Closed Suitcase strapped neatly on rear rack (Evening Departure)
            var valiObj = new GameObject("HeroLuggage_Suitcase");
            valiObj.transform.SetParent(chassis.transform, false);
            valiObj.transform.localPosition = new Vector3(-1.05f, 0.85f, 0f);
            valiObj.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
            var valiSr = valiObj.AddComponent<SpriteRenderer>();
            valiSr.sprite = valiSp;
            valiSr.sortingOrder = 518;
            valiObj.SetActive(false);

            // Auto-sizing 9-slice speech bubble placed directly on unflipped stageRoot above the riders (never distorted!)
            var cutBubbleAuto = BuildAutoSizeBubble(
                st, "Cut_RideBubble",
                bubble9Sp, bubbleTailSp, bodyBold,
                baseSortingOrder: 700, maxTextWidth: 6.2f, fontSize: 2.15f,
                textColor: new Color(0.16f, 0.11f, 0.07f, 1f),
                initialText: "Anh Tý: \"Lên xe thôi!\"");
            var bubbleGo = cutBubbleAuto.gameObject;
            bubbleGo.transform.localPosition = new Vector3(0f, -0.78f, 0f);
            var bubbleBg = cutBubbleAuto.BackgroundRenderer;
            var bTmp = cutBubbleAuto.TextMesh;

            // ===== CUTSCENE HUD OVERLAY (ThinWoodPanel at crisp 3.2x 9-slice!) =====
            var hudGo = UiFactory.CreatePanel("XanhSmCutsceneHud", hudCanvas, new Color(0f, 0f, 0f, 0f), null, false);
            UiFactory.StretchFill(hudGo.rectTransform);

            var topBar = UiFactory.CreatePanel("CutsceneTopBanner", hudGo.transform, new Color(1f, 1f, 1f, 0.94f), thinWoodSp, false, 3.2f);
            topBar.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            topBar.rectTransform.sizeDelta = new Vector2(740f, 84f);

            var routeTxt = UiFactory.CreateText("RouteTitle", topBar.transform, "XANH SM BIKE", displayBold, 16f, new Color(0.32f, 0.96f, 0.94f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            routeTxt.rectTransform.anchorMin = new Vector2(0f, 0.50f);
            routeTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            routeTxt.rectTransform.offsetMin = new Vector2(24f, 0f);
            routeTxt.rectTransform.offsetMax = new Vector2(-24f, -12f);

            var timerTxt = UiFactory.CreateText("TimerText", topBar.transform, "Đang di chuyển...", bodyBold, 12.5f, new Color(0.95f, 0.92f, 0.85f, 1f), TextAlignmentOptions.Center);
            timerTxt.rectTransform.anchorMin = new Vector2(0f, 0.22f);
            timerTxt.rectTransform.anchorMax = new Vector2(1f, 0.52f);
            timerTxt.rectTransform.offsetMin = new Vector2(24f, 0f);
            timerTxt.rectTransform.offsetMax = new Vector2(-24f, 0f);

            var barBg = UiFactory.CreatePanel("ProgressBg", topBar.transform, new Color(0.10f, 0.14f, 0.16f, 0.85f), roundedSp, false);
            barBg.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            barBg.rectTransform.anchorMax = new Vector2(0.92f, 0f);
            barBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            barBg.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            barBg.rectTransform.sizeDelta = new Vector2(0f, 7f);

            var fillImg = UiFactory.CreatePanel("ProgressFill", barBg.transform, new Color(0.10f, 0.88f, 0.86f, 1f), roundedSp, false);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillAmount = 0f;
            UiFactory.StretchFill(fillImg.rectTransform);

            var skipBtn = UiFactory.CreateCozyButton("BtnSkipXanhSm", hudGo.transform, "Bỏ qua [Space]", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 15f, 1.4f, true);
            var sRt = skipBtn.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(1f, 1f);
            sRt.anchoredPosition = new Vector2(-24f, -24f);
            sRt.sizeDelta = new Vector2(174f, 44f);
            hudGo.gameObject.SetActive(false);

            // Fade curtain
            var fadeImg = UiFactory.CreatePanel("XanhSmFadeCurtain", hudCanvas, new Color(0.04f, 0.04f, 0.06f, 0f), null, false);
            UiFactory.StretchFill(fadeImg.rectTransform);
            fadeImg.raycastTarget = false;
            fadeImg.gameObject.SetActive(false);

            stageGo.SetActive(false);

            // Place XanhSmCutscenePlayer on its own always-active holder so activating stageGo never re-runs Awake()!
            var holderGo = new GameObject("XanhSmCutsceneController");
            holderGo.transform.SetParent(worldParent, false);
            var playerComp = holderGo.AddComponent<XanhSmCutscenePlayer>();
            playerComp.WireReferences(
                stageGo, mainCamera,
                skyA, skyB, skySrA, skySrB, skyW,
                midA, midB, midSrA, midSrB, midW,
                roadA, roadB, roadSrA, roadSrB, roadW,
                skyM, midM, roadM,
                skyS, midS, roadS,
                heroGo.transform, chassis.transform, null, null,
                drvSr, drv0Sp, drv1Sp,
                passengerVis, catalog,
                boxObj, valiObj,
                bubbleGo.transform, bubbleBg, bTmp, cutBubbleAuto,
                hudGo.gameObject, routeTxt, timerTxt, fillImg, skipBtn, fadeImg);

            return playerComp;
        }

        static AutoSizeSpeechBubble2D BuildAutoSizeBubble(
            Transform parent, string name,
            Sprite bubble9Sp, Sprite tailSp, TMP_FontAsset font,
            int baseSortingOrder, float maxTextWidth, float fontSize,
            Color textColor, string initialText)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one;

            var bgGo = new GameObject("BubbleBg");
            bgGo.transform.SetParent(root.transform, false);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = bubble9Sp;
            bgSr.drawMode = SpriteDrawMode.Sliced;
            bgSr.size = new Vector2(3.0f, 1.0f);
            bgSr.sortingOrder = baseSortingOrder;

            var tailGo = new GameObject("BubbleTail");
            tailGo.transform.SetParent(root.transform, false);
            var tailSr = tailGo.AddComponent<SpriteRenderer>();
            tailSr.sprite = tailSp;
            tailSr.sortingOrder = baseSortingOrder + 1;

            var txtGo = new GameObject("BubbleText");
            txtGo.transform.SetParent(root.transform, false);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.fontSize = fontSize;
            tmp.enableAutoSizing = false;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = textColor;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.sortingOrder = baseSortingOrder + 2;

            var auto = root.AddComponent<AutoSizeSpeechBubble2D>();
            auto.Configure(bgSr, tailGo.transform, tailSr, tmp, maxTextWidth, textColor);
            if (!string.IsNullOrEmpty(initialText))
                auto.SetText(initialText);

            return auto;
        }

        static void CreateParallaxPair(
            Transform parent, string name, Sprite sp, float localY, float scale, float tileWidth, int sortingOrder,
            out Transform tA, out Transform tB, out SpriteRenderer srA, out SpriteRenderer srB)
        {
            var goA = new GameObject(name + "_A");
            goA.transform.SetParent(parent, false);
            goA.transform.localPosition = new Vector3(0f, localY, 0f);
            goA.transform.localScale = new Vector3(scale, scale, 1f);
            srA = goA.AddComponent<SpriteRenderer>();
            srA.sprite = sp;
            srA.sortingOrder = sortingOrder;
            tA = goA.transform;

            var goB = new GameObject(name + "_B");
            goB.transform.SetParent(parent, false);
            goB.transform.localPosition = new Vector3(tileWidth, localY, 0f);
            goB.transform.localScale = new Vector3(scale, scale, 1f);
            srB = goB.AddComponent<SpriteRenderer>();
            srB.sprite = sp;
            srB.sortingOrder = sortingOrder;
            tB = goB.transform;
        }
    }
}
