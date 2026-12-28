using System.Collections.Generic;
using HocKyDauTien.Game.BusTerminal;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Hometown;
using HocKyDauTien.Game.Journal;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.Transport;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Builds Assets/Game/Scenes/Scene_BusTerminal.unity (Bến xe Miền Đông)
    /// as a bustling horizontal 2D outdoor bus yard matching Scene_DormStreet's walkable strip feel:
    /// - Dual panoramic 32-bit Hi-Bit backdrops: 5:00 AM Early Dawn (Arrival) vs Golden Sunset (DepartureHome)
    /// - Weathered concrete/asphalt bus yard floor with yellow bay markings, crosswalks & directional arrows
    /// - Iconic blue corrugated-roof central ticket & dispatch kiosk ("BẾN XE MIỀN ĐÔNG")
    /// - Row of parked colorful sleeper coaches (Green, Red FUTA Gate 03, White-Red) + 2 moving background coaches
    /// - 8 bustling 160x160 ambient student/passenger NPCs + bánh mì cart + yard floodlights + warm lamp glow halos
    /// - Pre-Tet DepartureHome decor: yellow hoa mai pots, red lanterns, Vy & Anh Tuấn farewell NPCs
    /// - Auto-sizing 9-slice Xanh SM pickup & 2D parallax cutscene + Reverse Coastal Sleeper Coach Cutscene.
    /// </summary>
    public static class BusTerminalSceneBuilder
    {
        public const string BusTerminalScenePath = "Assets/Game/Scenes/Scene_BusTerminal.unity";
        const string BusArt = "Assets/Game/Art/BusTerminal/";
        const string DormArt = "Assets/Game/Art/DormStreet/";

        [MenuItem("Học Kỳ Đầu Tiên/07 - Build BusTerminal Scene")]
        public static void BuildBusTerminalScene()
        {
            GameBootstrapTools.EnsureFolder("Assets/Game/Scenes");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            EnsureBusTerminalImportSettings();
            XanhSmSystemBuilder.EnsureImportSettings();

            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath) == null ||
                AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) == null)
            {
                GameBootstrapTools.SetupUguiAndVietnameseFont();
            }

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            if (catalog == null)
            {
                CharacterCreateSceneBuilder.BuildAll();
                catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            }

            var memCatalog = AssetDatabase.LoadAssetAtPath<MemoryCatalog>(ExplorationUiBuilder.MemoryCatalogPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Scene_BusTerminal";
            Physics2D.gravity = Vector2.zero;

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;

            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");
            var thinWoodSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Resources/UI/ThinWoodPanel.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodModalFramePath);
            var modalFrameSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodModalFramePath);
            var sectionBoxSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SectionGroupBoxPath);
            var woodBtnSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodButtonNormalPath);
            var woodSelSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodButtonSelectedPath);
            var greenBtnSp = Chapter1SceneBuilder.LoadSprite(UiTheme.GreenButtonPrimaryPath);
            var slotSelSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SlotTileSelectedPath);
            var phoneIconSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/UI/Common/Sprites/CozyWood/PhoneIcon.png");
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            var whiteSquareSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);

            var quad = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Generated/Ch1UnitQuad.asset")
                ?? Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Unlit/Texture")
                ?? Shader.Find("Sprites/Default");

            var dawnBackdropSp = AssetDatabase.LoadAssetAtPath<Sprite>(BusArt + "yard-backdrop-dawn-5am.png");
            var sunsetBackdropSp = AssetDatabase.LoadAssetAtPath<Sprite>(BusArt + "yard-backdrop-sunset.png");
            var glowHaloSp = AssetDatabase.LoadAssetAtPath<Sprite>(BusArt + "glow-halo-warm.png") ?? shadowSprite;

            var bxDown = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "box-carry-down.png");
            var bxUp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "box-carry-up.png");
            var bxSide = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "box-carry-side.png");
            var bpDown = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "backpack-down.png");
            var bpUp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "backpack-up.png");
            var bpSide = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "backpack-side.png");

            // ===== 1. CAMERA & AUDIO LISTENER =====
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(4f, 0.7f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.23f, 0.38f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<PixelSnapCamera2D>();

            // ===== 2. PLAYER =====
            var playerVisual = CharacterCreateSceneBuilder.CreateLayeredCharacter("Player", new Vector3(11.6f, -0.55f, 0f), 1.15f, shadowSprite);
            var explorer = playerVisual.gameObject.AddComponent<PlayerExplorer>();
            explorer.Configure(playerVisual, catalog);
            explorer.SurvivalModeEnabled = false;
            explorer.gameObject.AddComponent<WorldClickInteractor>().Configure(explorer, cam);
            var rb = playerVisual.GetComponent<Rigidbody2D>() ?? playerVisual.gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var pCol = playerVisual.gameObject.AddComponent<CircleCollider2D>();
            pCol.radius = 0.28f;
            pCol.offset = new Vector2(0f, 0.28f);
            var detector = playerVisual.gameObject.AddComponent<InteractionDetector>();

            // ===== 3. HORIZONTAL 2D BUS YARD WORLD: BẾN XE MIỀN ĐÔNG =====
            var worldRoot = new GameObject("Zone_BusTerminalWorld").transform;

            // Upper sky backing (never exposes raw clear color even at extreme pan!)
            var skyGo = new GameObject("Terminal_SkyBackdrop");
            skyGo.transform.SetParent(worldRoot, false);
            skyGo.transform.position = new Vector3(0f, 8.2f, 0f);
            skyGo.transform.localScale = new Vector3(76f, 14f, 1f);
            var skySr = skyGo.AddComponent<SpriteRenderer>();
            skySr.sprite = whiteSquareSp;
            skySr.color = new Color(0.16f, 0.23f, 0.38f, 1f);
            skySr.sortingOrder = -9600;

            // 3 seamless horizontal panoramic bus-yard panels (1024x402 @ 48 PPU = 21.333u wide each, covering [-32, +32])
            const float backdropSpan = 1024f / 48f; // 21.3333u
            var backdropSrs = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++)
            {
                float bx = (i - 1) * backdropSpan;
                var bgGo = new GameObject($"Yard_Panorama_{i}");
                bgGo.transform.SetParent(worldRoot, false);
                bgGo.transform.position = new Vector3(bx, 1.98f, 0f);
                var bgSr = bgGo.AddComponent<SpriteRenderer>();
                bgSr.sprite = dawnBackdropSp;
                bgSr.sortingOrder = -9500;
                backdropSrs[i] = bgSr;
            }

            // Soft 5:00 AM / Sunset horizon mist strip blending background yard curb into foreground concrete
            var mistGo = new GameObject("Yard_HorizonMist");
            mistGo.transform.SetParent(worldRoot, false);
            mistGo.transform.position = new Vector3(0f, 2.35f, 0f);
            mistGo.transform.localScale = new Vector3(72f, 1.9f, 1f);
            var mistSr = mistGo.AddComponent<SpriteRenderer>();
            mistSr.sprite = whiteSquareSp;
            mistSr.color = new Color(0.76f, 0.86f, 0.98f, 0.16f);
            mistSr.sortingOrder = -8480;

            // Full-scene atmospheric grading tint (Cool 5AM pre-dawn vs Warm Golden Sunset)
            var atmoGo = new GameObject("Terminal_AtmosphereTint");
            atmoGo.transform.SetParent(worldRoot, false);
            atmoGo.transform.position = new Vector3(0f, 0f, 0f);
            atmoGo.transform.localScale = new Vector3(76f, 32f, 1f);
            var atmoSr = atmoGo.AddComponent<SpriteRenderer>();
            atmoSr.sprite = whiteSquareSp;
            atmoSr.color = new Color(0.12f, 0.22f, 0.46f, 0.28f);
            atmoSr.sortingOrder = 18000;

            // Bus Yard Concrete/Asphalt Floor + Curb + Xanh SM Driveway Asphalt
            Chapter1SceneBuilder.PlaceTiled(worldRoot, "Yard_ConcreteFloor", new Vector2(0f, -0.52f), new Vector2(64f, 5.20f),
                BusArt + "tile-bus-yard-asphalt.png", new Vector2(24f, 1.95f), Color.white, -8900, quad, tiledShader);
            Chapter1SceneBuilder.PlaceTiled(worldRoot, "Yard_ConcreteCurb", new Vector2(0f, -3.15f), new Vector2(64f, 0.42f),
                DormArt + "tile-curb-concrete-vn.png", new Vector2(22f, 1f), Color.white, -8750, quad, tiledShader);
            Chapter1SceneBuilder.PlaceTiled(worldRoot, "Yard_PickupDriveway", new Vector2(0f, -6.30f), new Vector2(64f, 6.00f),
                DormArt + "tile-asphalt-dark-vn.png", new Vector2(32f, 3.0f), Color.white, -8950, quad, tiledShader);

            // Road lane dashes along bottom driveway
            for (float dx = -28f; dx <= 28f; dx += 4.2f)
            {
                Chapter1SceneBuilder.PlaceSolidQuad(worldRoot, $"DrivewayDash_{dx:0}", new Vector2(dx, -6.05f), new Vector2(2.0f, 0.16f),
                    new Color(0.95f, 0.92f, 0.80f, 0.82f), -8700, quad);
            }

            // Authentic bus yard yellow floor stripes, parking bay boxes & directional arrows
            Color yellowMark = new Color(0.94f, 0.78f, 0.22f, 0.72f);
            Color softCrosswalk = new Color(0.92f, 0.90f, 0.84f, 0.45f);
            float[] bayDividerXs = { -19.2f, -10.4f, -6.8f, +0.4f, +7.6f, +16.0f, +24.4f };
            foreach (float bdx in bayDividerXs)
            {
                Chapter1SceneBuilder.PlaceSolidQuad(worldRoot, $"YardBayLine_{bdx:0.#}", new Vector2(bdx, 0.72f), new Vector2(0.14f, 2.55f),
                    yellowMark, -8740, quad);
            }
            // Horizontal yellow pedestrian safety line separating coach bays from walking yard lane
            for (float yx = -24f; yx <= 24f; yx += 2.8f)
            {
                Chapter1SceneBuilder.PlaceSolidQuad(worldRoot, $"YardSafeLine_{yx:0.#}", new Vector2(yx, -0.58f), new Vector2(1.85f, 0.10f),
                    yellowMark, -8740, quad);
            }
            // Zebra crosswalk stripes between blue-roof kiosk & Xanh SM pickup zone
            for (float zx = -11.4f; zx <= -7.8f; zx += 0.72f)
            {
                Chapter1SceneBuilder.PlaceSolidQuad(worldRoot, $"Crosswalk_{zx:0.##}", new Vector2(zx, -2.18f), new Vector2(0.38f, 1.35f),
                    softCrosswalk, -8735, quad);
            }

            // Painted Parking Bay outlines: Cổng 01 (Green), Cổng 03 (Red FUTA Hero), and Cyan Xanh SM Pickup Zone on driveway
            BuildPaintedRoadBay(worldRoot, "BayOutline_01_Green", -14.8f, 1.05f, 7.6f, 2.05f, yellowMark, quad);
            BuildPaintedRoadBay(worldRoot, "BayOutline_03_HeroRed", 11.8f, 0.92f, 8.2f, 2.25f, new Color(0.98f, 0.80f, 0.18f, 0.88f), quad);
            BuildPaintedRoadBay(worldRoot, "XanhSmPickupBay", -9.6f, -4.12f, 5.2f, 1.50f, new Color(0.08f, 0.88f, 0.86f, 0.82f), quad);

            // Dynamic Yard Floor Bay Numbers (rendered flat on ground)
            CreateGroundMarking(worldRoot, "BayMark_01", "CỔNG 01", new Vector3(-14.8f, 0.15f, 0f), displayBold, yellowMark);
            CreateGroundMarking(worldRoot, "BayMark_03", "CỔNG 03", new Vector3(11.8f, -0.05f, 0f), displayBold, yellowMark);
            CreateGroundMarking(worldRoot, "BayMark_ArrowL", "◄ XE KHÁCH VÀO BẾN", new Vector3(-14.8f, -1.60f, 0f), bodyBold, new Color(0.94f, 0.82f, 0.30f, 0.62f));
            CreateGroundMarking(worldRoot, "BayMark_ArrowR", "RA ĐÓN XANH SM ◄", new Vector3(-2.4f, -2.35f, 0f), bodyBold, new Color(0.32f, 0.96f, 0.92f, 0.72f));

            // ===== 3B. MID-DISTANCE MOVING BACKGROUND SLEEPER COACHES (Tấp nập cập bãi / rời bãi) =====
            var movingGreenRig = BuildYardCoachVariant(worldRoot, "YardMovingCoach_Green", BusArt + "coach-green-body.png",
                new Vector3(-18.0f, 1.92f, 0f), 0.92f, hasCollider: false, facingEast: true, doorsOpen: false, shadowSprite, fixedOrder: -6800);
            var movingWhiteRig = BuildYardCoachVariant(worldRoot, "YardMovingCoach_WhiteRed", BusArt + "coach-white-red-body.png",
                new Vector3(16.0f, 1.92f, 0f), 0.92f, hasCollider: false, facingEast: false, doorsOpen: false, shadowSprite, fixedOrder: -6600);
            var movingCoaches = new[]
            {
                new HometownStationController.PassingCoachSpec
                {
                    rig = movingGreenRig, speed = 2.15f, goingEast = true, baseScale = 0.92f, wrapMinX = -32f, wrapMaxX = 32f
                },
                new HometownStationController.PassingCoachSpec
                {
                    rig = movingWhiteRig, speed = 2.45f, goingEast = false, baseScale = 0.92f, wrapMinX = -32f, wrapMaxX = 32f
                }
            };

            // ===== 3C. CENTRAL BLUE-ROOF BUS YARD TICKET & DISPATCH KIOSK + COLORED COACH ROW =====
            var lampGlows = new List<SpriteRenderer>();

            // Iconic Blue Corrugated-Roof Central Kiosk ("BẾN XE MIỀN ĐÔNG")
            var ticketKioskGo = PlaceModularSprite(worldRoot, "Yard_BlueRoofKiosk", BusArt + "yard-kiosk-blue-roof.png",
                new Vector3(-3.2f, 1.15f, 0f), 1.05f, 0, true, new Vector2(5.4f, 1.05f));
            var ticketInteract = ticketKioskGo.AddComponent<BusTerminalTicketInteractable>();

            // Crisp Vietnamese TMP banner seated dead-center inside the dark-navy signboard band!
            var kioskSignGo = new GameObject("KioskSignTitle");
            kioskSignGo.transform.SetParent(ticketKioskGo.transform, false);
            kioskSignGo.transform.localPosition = new Vector3(0f, 2.27f, -0.02f);
            var kioskSignTmp = kioskSignGo.AddComponent<TextMeshPro>();
            if (displayBold != null) kioskSignTmp.font = displayBold;
            kioskSignTmp.text = "BẾN XE MIỀN ĐÔNG · QUẦY VÉ";
            kioskSignTmp.fontSize = 2.45f;
            kioskSignTmp.enableAutoSizing = true;
            kioskSignTmp.fontSizeMin = 1.6f;
            kioskSignTmp.fontSizeMax = 2.6f;
            kioskSignTmp.alignment = TextAlignmentOptions.Center;
            kioskSignTmp.color = new Color(1.0f, 0.94f, 0.72f, 1f);
            kioskSignTmp.outlineWidth = 0.16f;
            kioskSignTmp.outlineColor = new Color(0.06f, 0.10f, 0.22f, 1f);
            kioskSignTmp.rectTransform.sizeDelta = new Vector2(3.65f, 0.42f);
            kioskSignTmp.sortingOrder = Mathf.RoundToInt(-1.15f * 100f) + 6;

            var ticketBeaconGo = CreateWorldBeacon(ticketKioskGo.transform, "Beacon_Ticket", "QUẦY SOÁT VÉ [E]",
                new Vector3(0f, 4.55f, 0f), displayBold, new Color(1.0f, 0.86f, 0.28f, 1f));

            // Warm interior fluorescent lamp glows at Kiosk window + eave lamps
            lampGlows.Add(CreateGlowHalo(worldRoot, "Glow_KioskCounter", new Vector3(-3.2f, 2.75f, 0f), new Vector2(3.8f, 1.4f), glowHaloSp));
            lampGlows.Add(CreateGlowHalo(worldRoot, "Glow_KioskEaveL", new Vector3(-5.95f, 3.65f, 0f), new Vector2(1.5f, 1.2f), glowHaloSp));
            lampGlows.Add(CreateGlowHalo(worldRoot, "Glow_KioskEaveR", new Vector3(-0.45f, 3.65f, 0f), new Vector2(1.5f, 1.2f), glowHaloSp));

            // LED Departure/Arrival Schedule Board mounted cleanly on a dark-steel yard frame post right beside Kiosk
            Chapter1SceneBuilder.PlaceSolidQuad(worldRoot, "Yard_LedStandPostL", new Vector2(3.15f, 2.40f), new Vector2(0.14f, 2.65f),
                new Color(0.22f, 0.24f, 0.28f, 1f), -122, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(worldRoot, "Yard_LedStandPostR", new Vector2(4.75f, 2.40f), new Vector2(0.14f, 2.65f),
                new Color(0.22f, 0.24f, 0.28f, 1f), -122, quad);
            var ledGo = PlaceModularSprite(worldRoot, "Yard_LedBoard", BusArt + "terminal-led-board.png", new Vector3(3.95f, 2.55f, 0f), 1.22f, -118, false, new Vector2(1.8f, 0.5f));
            var ledTxtGo = new GameObject("LedDynamicText");
            ledTxtGo.transform.SetParent(ledGo.transform, false);
            ledTxtGo.transform.localPosition = new Vector3(0f, 0.54f, 0f);
            var ledTmp = ledTxtGo.AddComponent<TextMeshPro>();
            if (bodyBold != null) ledTmp.font = bodyBold;
            ledTmp.text = "05:10 · CHUYẾN ĐẾN · TP.HCM";
            ledTmp.fontSize = 1.30f;
            ledTmp.enableAutoSizing = true;
            ledTmp.fontSizeMin = 0.80f;
            ledTmp.fontSizeMax = 1.35f;
            ledTmp.alignment = TextAlignmentOptions.Center;
            ledTmp.color = new Color(0.98f, 0.88f, 0.34f, 1f);
            ledTmp.rectTransform.sizeDelta = new Vector2(1.76f, 0.72f);
            ledTmp.sortingOrder = -114;

            // Parked Sleeper Coach Row lining the Bus Yard Bays
            var parkedGreenCoach = BuildYardCoachVariant(worldRoot, "ParkedCoach_Bay01_Green", BusArt + "coach-green-body.png",
                new Vector3(-14.8f, 1.25f, 0f), 1.32f, hasCollider: true, facingEast: true, doorsOpen: false, shadowSprite);
            if (parkedGreenCoach.headlightGlow != null && parkedGreenCoach.headlightGlow.TryGetComponent(out SpriteRenderer ghSr))
                lampGlows.Add(ghSr);

            var parkedCoach = HometownStationSceneBuilder.BuildAnimatedRedCoach(
                worldRoot, "BusTerminal_RedCoach_Gate03",
                new Vector3(11.8f, 1.08f, 0f), 1.42f,
                hasCollider: true, facingEast: true, doorsOpen: true, Color.white, shadowSprite);
            if (parkedCoach.headlightGlow != null && parkedCoach.headlightGlow.TryGetComponent(out SpriteRenderer rhSr))
                lampGlows.Add(rhSr);

            var parkedWhiteCoach = BuildYardCoachVariant(worldRoot, "ParkedCoach_Bay04_WhiteRed", BusArt + "coach-white-red-body.png",
                new Vector3(19.6f, 1.25f, 0f), 1.32f, hasCollider: true, facingEast: false, doorsOpen: false, shadowSprite);
            if (parkedWhiteCoach.headlightGlow != null && parkedWhiteCoach.headlightGlow.TryGetComponent(out SpriteRenderer whSr))
                lampGlows.Add(whSr);

            // Bus Yard Props: Bánh Mì cart, Inox Waiting Bench, Gate 03 Arch, Trash Bin, Xanh SM Signpost, Safety Cones, Yard Lamps
            PlaceModularSprite(worldRoot, "Yard_BanhMiCart", BusArt + "prop-banhmi-cart.png", new Vector3(-8.4f, 1.08f, 0f), 0.98f, 0, true, new Vector2(1.8f, 0.80f));
            PlaceModularSprite(worldRoot, "Yard_WaitingBench", BusArt + "prop-bench-inox.png", new Vector3(1.55f, 1.10f, 0f), 0.92f, 0, true, new Vector2(2.6f, 0.50f));
            PlaceModularSprite(worldRoot, "Yard_GateArch_03", BusArt + "prop-gate-arch-03.png", new Vector3(6.85f, 1.08f, 0f), 0.98f, 0, true, new Vector2(2.0f, 0.50f));
            Chapter1SceneBuilder.PlaceCampusProp(worldRoot, "Yard_TrashBin", DormArt + "dorm-trash-bin.png", new Vector3(-6.2f, 1.05f, 0f), 0.78f, true, new Vector2(0.55f, 0.4f), new Vector2(0f, 0.25f));

            // Xanh SM Pickup Zone signpost & cones along the yard curb edge
            PlaceModularSprite(worldRoot, "Signpost_XanhSM", BusArt + "prop-xanhsm-signpost.png", new Vector3(-12.4f, -2.72f, 0f), 0.94f, 0, true, new Vector2(0.60f, 0.40f));
            float[] coneXs = { -14.2f, -6.4f, 5.4f, 16.5f };
            foreach (float cx in coneXs)
                PlaceModularSprite(worldRoot, $"SafetyCone_{cx:0.#}", BusArt + "prop-safety-cone.png", new Vector3(cx, -2.74f, 0f), 0.80f, 0, true, new Vector2(0.45f, 0.35f));

            // Tall yard floodlight poles + glowing warm yellow light halos (above AtmosphereTint sortingOrder!)
            float[] lampXs = { -19.2f, -9.8f, 4.8f, 16.8f };
            foreach (float lx in lampXs)
            {
                Chapter1SceneBuilder.PlaceCampusProp(worldRoot, $"YardFloodLamp_{lx:0.#}", DormArt + "dorm-streetlamp.png",
                    new Vector3(lx, 1.48f, 0f), 1.08f, true, new Vector2(0.35f, 0.25f), new Vector2(0f, 0.2f));
                lampGlows.Add(CreateGlowHalo(worldRoot, $"LampHalo_{lx:0.#}", new Vector3(lx + 0.12f, 4.55f, 0f), new Vector2(2.8f, 2.0f), glowHaloSp));
            }

            // ===== 3D. 8 BUSTLING AMBIENT 160x160 STUDENT & PASSENGER NPCs =====
            SpawnBustlingYardNpcs(worldRoot, catalog, shadowSprite, bpDown, bpUp, bpSide, bxDown, bxUp, bxSide);

            // ===== 4. ARRIVAL-ONLY CLUSTER (5:00 AM Dawn — Mom's Styrofoam Box beside Gate 03 Coach) =====
            var arrivalCluster = new GameObject("Cluster_ArrivalMorning");
            arrivalCluster.transform.SetParent(worldRoot, false);
            var arrBoxGo = Chapter1SceneBuilder.PlaceCampusProp(arrivalCluster.transform, "Arrival_StyrofoamBox", DormArt + "prop-styrofoam-box.png",
                new Vector3(9.8f, 0.05f, 0f), 1.08f, true, new Vector2(0.95f, 0.55f), new Vector2(0f, 0.3f));
            var arrBoxInteract = arrBoxGo.AddComponent<BusTerminalLuggageInteractable>();
            var arrBoxBeacon = CreateWorldBeacon(arrBoxGo.transform, "Beacon_ArrivalBox", "LẤY THÙNG XỐP [E]", new Vector3(0f, 1.55f, 0f), displayBold, new Color(1.0f, 0.84f, 0.25f, 1f));

            // ===== 5. DEPARTURE-HOME CLUSTER (Golden Sunset Pre-Tet — Hoa Mai, Lanterns, Vy & Tuấn, Gate 03 Boarding) =====
            var departureCluster = new GameObject("Cluster_DepartureTet");
            departureCluster.transform.SetParent(worldRoot, false);

            float[] maiXs = { -6.9f, 0.45f, 5.65f };
            foreach (float mx in maiXs)
                PlaceModularSprite(departureCluster.transform, $"TetHoaMai_{mx:0.#}", BusArt + "prop-tet-apricot-pot.png", new Vector3(mx, 1.15f, 0f), 0.86f, 0, true, new Vector2(0.85f, 0.50f));

            // Hang red lanterns cleanly flanking the kiosk outer edges & Gate 03 (never obscuring "BẾN XE MIỀN ĐÔNG" fascia!)
            float[] lanternXs = { -8.6f, 6.9f };
            foreach (float lx in lanternXs)
                PlaceModularSprite(departureCluster.transform, $"TetLanterns_{lx:0.#}", BusArt + "prop-tet-lantern-string.png", new Vector3(lx, 3.65f, 0f), 0.90f, 400, false);

            // Vy & Anh Tuấn standing warmly near Kiosk & Gate 03 for optional farewell
            SpawnFarewellNpc(departureCluster.transform, "NPC_Farewell_Vy", "Vy", new Vector3(2.2f, -0.35f, 0f),
                "Assets/Game/Art/NPC/Vy/down-0.png", shadowSprite, out var vyInteract);
            SpawnFarewellNpc(departureCluster.transform, "NPC_Farewell_Tuan", "Anh Tuấn", new Vector3(4.0f, -0.35f, 0f),
                "Assets/Game/Art/NPC/Tuan/down-0.png", shadowSprite, out var tuanInteract);

            // Gate 03 Coach Boarding Zone right in front of the open yellow coach door
            var boardZone = new GameObject("Trigger_BoardCoachGate03");
            boardZone.transform.SetParent(departureCluster.transform, false);
            boardZone.transform.position = new Vector3(12.6f, 0.25f, 0f);
            var bCol = boardZone.AddComponent<BoxCollider2D>();
            bCol.isTrigger = true;
            bCol.size = new Vector2(2.8f, 2.1f);
            var boardInteract = boardZone.AddComponent<BusTerminalCoachBoardInteractable>();
            var coachBeacon = CreateWorldBeacon(boardZone.transform, "Beacon_BoardCoach", "LÊN XE VỀ QUÊ [E]", new Vector3(0f, 2.65f, 0f), displayBold, new Color(0.45f, 0.96f, 0.55f, 1f));

            // Walkable Yard Boundaries (horizontal strip y in [-2.85, +0.95], x in [-19.5, +17.5])
            Chapter1SceneBuilder.CreateBoundaryBox(worldRoot, "TermBoundNorth", new Vector2(0f, 1.25f), new Vector2(56f, 0.5f));
            Chapter1SceneBuilder.CreateBoundaryBox(worldRoot, "TermBoundSouth", new Vector2(0f, -3.10f), new Vector2(56f, 0.5f));
            Chapter1SceneBuilder.CreateBoundaryBox(worldRoot, "TermBoundWest", new Vector2(-19.8f, -0.8f), new Vector2(0.8f, 8f));
            Chapter1SceneBuilder.CreateBoundaryBox(worldRoot, "TermBoundEast", new Vector2(17.8f, -0.8f), new Vector2(0.8f, 8f));

            // ===== 6. HUD CANVAS + PHONE OVERLAY + XANH SM PICKUP & CUTSCENE =====
            var canvas = UiFactory.CreateRootCanvas("BusTerminalHudCanvas", out _);
            canvas.sortingOrder = 30000;

            var phoneUi = Chapter1SceneBuilder.BuildPhoneOverlay(canvas.transform, memCatalog,
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, slotSelSp,
                woodBtnSp, woodSelSp, greenBtnSp, phoneIconSp);

            // Top-left Cozy Wood Objective Card with ContentSizeFitter so multi-line text NEVER clips!
            var objCard = UiFactory.CreatePanel("TerminalObjectiveCard", canvas.transform, new Color(1f, 1f, 1f, 0.95f), thinWoodSp, false, 3.2f);
            objCard.rectTransform.anchorMin = objCard.rectTransform.anchorMax = new Vector2(0f, 1f);
            objCard.rectTransform.pivot = new Vector2(0f, 1f);
            objCard.rectTransform.anchoredPosition = new Vector2(20f, -18f);
            objCard.rectTransform.sizeDelta = new Vector2(560f, 108f);
            var objVlg = objCard.gameObject.AddComponent<VerticalLayoutGroup>();
            objVlg.padding = new RectOffset(22, 22, 14, 16);
            objVlg.spacing = 6f;
            objVlg.childControlWidth = true;
            objVlg.childControlHeight = true;
            objVlg.childForceExpandWidth = true;
            objVlg.childForceExpandHeight = false;
            var objFitter = objCard.gameObject.AddComponent<ContentSizeFitter>();
            objFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            objFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var objTitle = UiFactory.CreateText("ObjTitle", objCard.transform, "BẾN XE MIỀN ĐÔNG", displayBold, 15f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var objTitleLe = objTitle.gameObject.AddComponent<LayoutElement>();
            objTitleLe.minHeight = 22f;
            var objDetail = UiFactory.CreateText("ObjDetail", objCard.transform, "", bodyFont, 13.2f, new Color(0.96f, 0.94f, 0.88f, 1f), TextAlignmentOptions.TopLeft);
            var objDetailLe = objDetail.gameObject.AddComponent<LayoutElement>();
            objDetailLe.minHeight = 28f;

            // Bottom-center Interaction Prompt Banner (ThinWoodPanel at 3.2x!)
            var promptRoot = UiFactory.CreatePanel("TerminalPromptBanner", canvas.transform, new Color(1f, 1f, 1f, 0.95f), thinWoodSp, false, 3.2f);
            promptRoot.rectTransform.anchorMin = promptRoot.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            promptRoot.rectTransform.pivot = new Vector2(0.5f, 0f);
            promptRoot.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            promptRoot.rectTransform.sizeDelta = new Vector2(460f, 52f);
            var promptTxt = UiFactory.CreateText("PromptText", promptRoot.transform, "", displayBold, 15.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(promptTxt.rectTransform, 18f, 8f, 18f, 8f);
            promptRoot.gameObject.SetActive(false);

            detector.Configure(explorer, promptRoot.gameObject, promptTxt, 2.4f);

            // Toast Banner
            var toastRoot = UiFactory.CreatePanel("TerminalToast", canvas.transform, new Color(0.08f, 0.14f, 0.16f, 0.92f), roundedSp, false);
            toastRoot.rectTransform.anchorMin = toastRoot.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            toastRoot.rectTransform.pivot = new Vector2(0.5f, 1f);
            toastRoot.rectTransform.anchoredPosition = new Vector2(0f, -138f);
            toastRoot.rectTransform.sizeDelta = new Vector2(680f, 44f);
            var toastTxt = UiFactory.CreateText("ToastText", toastRoot.transform, "", bodyBold, 14f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(toastTxt.rectTransform, 14f, 4f, 14f, 4f);
            toastRoot.gameObject.SetActive(false);

            // Cozy Wood Dialogue Modal for Quầy Vé + Vy & Tuấn
            var dlgRoot = UiFactory.CreatePanel("TerminalDialogueModal", canvas.transform, new Color(0.05f, 0.04f, 0.03f, 0.35f), null, true);
            UiFactory.StretchFill(dlgRoot.rectTransform);
            var dlgBox = UiFactory.CreatePanel("DlgBox", dlgRoot.transform, new Color(1f, 1f, 1f, 0.95f), thinWoodSp, true, 3.2f);
            dlgBox.rectTransform.anchorMin = dlgBox.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            dlgBox.rectTransform.pivot = new Vector2(0.5f, 0f);
            dlgBox.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            dlgBox.rectTransform.sizeDelta = new Vector2(880f, 196f);
            var dlgPort = UiFactory.CreatePanel("DlgPortrait", dlgBox.transform, Color.white, null, false);
            dlgPort.preserveAspect = true;
            dlgPort.rectTransform.anchorMin = dlgPort.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            dlgPort.rectTransform.pivot = new Vector2(0f, 0.5f);
            dlgPort.rectTransform.anchoredPosition = new Vector2(24f, 0f);
            dlgPort.rectTransform.sizeDelta = new Vector2(142f, 142f);
            var dlgSpk = UiFactory.CreateText("DlgSpeaker", dlgBox.transform, "", displayBold, 20f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            dlgSpk.rectTransform.anchorMin = new Vector2(0f, 1f);
            dlgSpk.rectTransform.anchorMax = new Vector2(1f, 1f);
            dlgSpk.rectTransform.pivot = new Vector2(0f, 1f);
            dlgSpk.rectTransform.anchoredPosition = new Vector2(186f, -20f);
            dlgSpk.rectTransform.sizeDelta = new Vector2(-214f, 32f);
            var dlgBody = UiFactory.CreateText("DlgBody", dlgBox.transform, "", bodyFont, 17f, new Color(0.97f, 0.94f, 0.88f, 1f), TextAlignmentOptions.TopLeft);
            dlgBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            dlgBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            dlgBody.rectTransform.offsetMin = new Vector2(186f, 56f);
            dlgBody.rectTransform.offsetMax = new Vector2(-26f, -56f);
            var dlgNextBtn = UiFactory.CreateCozyButton("BtnDlgNext", dlgBox.transform, "Tiếp tục [E / Space]", displayBold, greenBtnSp, UiTheme.InkOnDark, out var dlgNextLbl, 15.5f, 1.4f, true);
            var dnRt = dlgNextBtn.GetComponent<RectTransform>();
            dnRt.anchorMin = dnRt.anchorMax = new Vector2(1f, 0f);
            dnRt.pivot = new Vector2(1f, 0f);
            dnRt.anchoredPosition = new Vector2(-24f, 16f);
            dnRt.sizeDelta = new Vector2(204f, 40f);
            dlgRoot.gameObject.SetActive(false);

            // Reusable Xanh SM Pickup & Auto-Sizing 9-Slice Cutscene (Left -> Right: -26.5 -> -9.6!)
            var xanhSmCtrl = XanhSmSystemBuilder.AttachXanhSmSystem(
                worldRoot, canvas.transform, cam, explorer, phoneUi, catalog,
                displayBold, bodyFont, bodyBold, shadowSprite,
                XanhSmRideMode.BusTerminalToDorm, GameIds.SCENE_DORM_STREET,
                zoneMinX: -16.5f, zoneMaxX: -4.2f, zoneMinY: -3.2f, zoneMaxY: 1.4f,
                spawnX: -26.5f, stopX: -9.6f, roadY: -4.15f,
                bubblePrompt: "Đông quá! Mở điện thoại [P]\nđặt Xanh SM về trọ thôi!");

            // ===== 7. REVERSE COASTAL SLEEPER COACH STAGE + HUD + GOI 1 COMPLETION MODAL =====
            HometownStationSceneBuilder.BuildCoastalCutsceneStage(
                shadowSprite, whiteSquareSp, bodyBold,
                out var revStage, out var revLayers, out var revTwi, out var revOcean,
                out var ow0, out var ow1, out var revHead, out var revDusk, out _,
                out var revThRoot, out var revThBg, out var revThTmp);
            Vector3 revCenter = new Vector3(420f, 0f, 0f);
            revStage.transform.position = revCenter;

            var revHud = UiFactory.CreatePanel("ReverseCoachHud", canvas.transform, new Color(0f, 0f, 0f, 0f), null, false);
            UiFactory.StretchFill(revHud.rectTransform);
            var revTop = UiFactory.CreatePanel("RevTopBar", revHud.transform, new Color(1f, 1f, 1f, 0.95f), thinWoodSp, false, 3.2f);
            revTop.rectTransform.anchorMin = revTop.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            revTop.rectTransform.pivot = new Vector2(0.5f, 1f);
            revTop.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            revTop.rectTransform.sizeDelta = new Vector2(760f, 76f);
            var revRouteTxt = UiFactory.CreateText("RevRoute", revTop.transform, "QL1A VEN BIỂN · TP.HCM → QUÊ NHÀ", displayBold, 16.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            revRouteTxt.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            revRouteTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            revRouteTxt.rectTransform.offsetMin = new Vector2(16f, 0f);
            revRouteTxt.rectTransform.offsetMax = new Vector2(-16f, -6f);
            var revTimerTxt = UiFactory.CreateText("RevTimer", revTop.transform, "Đang về quê đón Tết...", bodyBold, 12.5f, new Color(0.95f, 0.92f, 0.85f, 1f), TextAlignmentOptions.Center);
            revTimerTxt.rectTransform.anchorMin = new Vector2(0f, 0.16f);
            revTimerTxt.rectTransform.anchorMax = new Vector2(1f, 0.50f);
            var revBarBg = UiFactory.CreatePanel("RevBarBg", revTop.transform, new Color(0.12f, 0.08f, 0.05f, 0.85f), roundedSp, false);
            revBarBg.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            revBarBg.rectTransform.anchorMax = new Vector2(0.92f, 0f);
            revBarBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            revBarBg.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            revBarBg.rectTransform.sizeDelta = new Vector2(0f, 7f);
            var revFill = UiFactory.CreatePanel("RevBarFill", revBarBg.transform, UiTheme.BannerGold, roundedSp, false);
            revFill.type = Image.Type.Filled;
            revFill.fillMethod = Image.FillMethod.Horizontal;
            revFill.fillAmount = 0f;
            UiFactory.StretchFill(revFill.rectTransform);
            var revSkipBtn = UiFactory.CreateCozyButton("BtnSkipReverseCoach", revHud.transform, "Bỏ qua [Space]", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 15f, 1.4f, true);
            var rsRt = revSkipBtn.GetComponent<RectTransform>();
            rsRt.anchorMin = rsRt.anchorMax = new Vector2(1f, 1f);
            rsRt.pivot = new Vector2(1f, 1f);
            rsRt.anchoredPosition = new Vector2(-24f, -24f);
            rsRt.sizeDelta = new Vector2(174f, 44f);
            revHud.gameObject.SetActive(false);

            var fadeImg = UiFactory.CreatePanel("TerminalFadeCurtain", canvas.transform, new Color(0.04f, 0.04f, 0.06f, 0f), null, false);
            UiFactory.StretchFill(fadeImg.rectTransform);
            fadeImg.raycastTarget = false;
            fadeImg.gameObject.SetActive(false);

            // Goi 1 Soft Completion Modal
            var compDim = UiFactory.CreatePanel("Goi1CompletionModal", canvas.transform, new Color(0.04f, 0.03f, 0.02f, 0.62f), null, true);
            UiFactory.StretchFill(compDim.rectTransform);
            var compBox = UiFactory.CreatePanel("CompletionBox", compDim.transform, new Color(1f, 1f, 1f, 0.96f), thinWoodSp, true, 3.2f);
            compBox.rectTransform.anchorMin = compBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            compBox.rectTransform.sizeDelta = new Vector2(680f, 340f);
            var compTitle = UiFactory.CreateText("CompTitle", compBox.transform, "CHUYẾN XE VỀ QUÊ ĐÃ KHỞI HÀNH", displayBold, 22f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            compTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            compTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            compTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            compTitle.rectTransform.anchoredPosition = new Vector2(0f, -28f);
            compTitle.rectTransform.sizeDelta = new Vector2(-48f, 38f);
            var compBody = UiFactory.CreateText("CompBody", compBox.transform, "", bodyFont, 16f, new Color(0.97f, 0.94f, 0.88f, 1f), TextAlignmentOptions.Center);
            compBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            compBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            compBody.rectTransform.offsetMin = new Vector2(36f, 92f);
            compBody.rectTransform.offsetMax = new Vector2(-36f, -76f);

            var btnRow = UiFactory.CreateRect("CompButtons", compBox.transform);
            btnRow.anchorMin = new Vector2(0.5f, 0f);
            btnRow.anchorMax = new Vector2(0.5f, 0f);
            btnRow.pivot = new Vector2(0.5f, 0f);
            btnRow.anchoredPosition = new Vector2(0f, 26f);
            btnRow.sizeDelta = new Vector2(560f, 48f);
            var hlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 22f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            var btnMenu = UiFactory.CreateCozyButton("BtnReturnMainMenu", btnRow, "Về Menu chính", displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 16f, 1.4f, true);
            var btnDorm = UiFactory.CreateCozyButton("BtnBackDormFree", btnRow, "Quay lại Xóm trọ", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 16f, 1.4f, true);
            compDim.gameObject.SetActive(false);

            // ===== 8. WIRE CONTROLLER =====
            var ctrlGo = new GameObject("BusTerminalController");
            var ctrl = ctrlGo.AddComponent<BusTerminalController>();
            arrBoxInteract.Configure(ctrl);
            ticketInteract.Configure(ctrl);
            boardInteract.Configure(ctrl);
            vyInteract.Configure(ctrl, GameIds.NPC_01, "Vy");
            tuanInteract.Configure(ctrl, GameIds.NPC_02, "Anh Tuấn");

            ctrl.WireReferences(
                cam, explorer, detector, phoneUi, xanhSmCtrl,
                skySr, atmoSr,
                backdropSrs, dawnBackdropSp, sunsetBackdropSp, mistSr, lampGlows.ToArray(),
                movingCoaches,
                arrivalCluster, departureCluster, arrBoxGo, arrBoxBeacon, ticketBeaconGo, coachBeacon,
                ledTmp,
                bxDown, bxUp, bxSide, bpDown, bpUp, bpSide,
                parkedCoach,
                objTitle, objDetail, promptRoot.gameObject, promptTxt, toastRoot.gameObject, toastTxt,
                dlgRoot.gameObject, dlgPort,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Vy/portrait.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Tuan/portrait.png"),
                dlgSpk, dlgBody, dlgNextBtn, dlgNextLbl,
                revStage, new Vector3(revCenter.x, revCenter.y, -10f), revLayers, revTwi, revOcean, ow0, ow1,
                revHead, revDusk, revThRoot, revThBg, revThTmp,
                revHud.gameObject, revRouteTxt, revTimerTxt, revFill, revSkipBtn, fadeImg,
                compDim.gameObject, compTitle, compBody, btnMenu, btnDorm,
                AssetDatabase.LoadAssetAtPath<Sprite>(BusArt + "coach-red-clean-body.png"));

            EditorSceneManager.SaveScene(scene, BusTerminalScenePath);
            MainMenuSceneBuilder.RegisterAllBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("BUS_TERMINAL_SCENE_BUILD_OK: " + BusTerminalScenePath);
        }

        public static void EnsureBusTerminalImportSettings()
        {
            ConfigureTiledTexture(BusArt + "tile-terminal-granite.png");
            ConfigureTiledTexture(BusArt + "tile-bus-yard-asphalt.png");

            XanhSmSystemBuilder.ConfigureSprite(BusArt + "yard-backdrop-dawn-5am.png", 48f, new Vector2(0.5f, 0f));
            XanhSmSystemBuilder.ConfigureSprite(BusArt + "yard-backdrop-sunset.png", 48f, new Vector2(0.5f, 0f));
            XanhSmSystemBuilder.ConfigureSprite(BusArt + "yard-kiosk-blue-roof.png", 48f, new Vector2(0.5f, 0f));
            XanhSmSystemBuilder.ConfigureSprite(BusArt + "coach-green-body.png", 48f, new Vector2(0.5f, 0f));
            XanhSmSystemBuilder.ConfigureSprite(BusArt + "coach-white-red-body.png", 48f, new Vector2(0.5f, 0f));
            XanhSmSystemBuilder.ConfigureSprite(BusArt + "coach-red-clean-body.png", 48f, new Vector2(0.5f, 0f));
            XanhSmSystemBuilder.ConfigureSprite(BusArt + "glow-halo-warm.png", 48f, new Vector2(0.5f, 0.5f));

            string[] bottomPivotSprites =
            {
                "terminal-center-facade.png",
                "terminal-canopy-bay.png",
                "terminal-pillar.png",
                "terminal-ticket-booth.png",
                "terminal-led-board.png",
                "prop-bench-inox.png",
                "prop-xanhsm-signpost.png",
                "prop-gate-arch-03.png",
                "prop-banhmi-cart.png",
                "prop-safety-cone.png",
                "prop-tet-apricot-pot.png",
                "prop-tet-lantern-string.png"
            };
            foreach (var name in bottomPivotSprites)
                XanhSmSystemBuilder.ConfigureSprite(BusArt + name, 48f, new Vector2(0.5f, 0f));
        }

        static void ConfigureTiledTexture(string assetPath)
        {
            var tileImp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (tileImp == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
                tileImp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (tileImp == null) return;
            }
            tileImp.textureType = TextureImporterType.Sprite;
            tileImp.spriteImportMode = SpriteImportMode.Single;
            tileImp.spritePixelsPerUnit = 48f;
            tileImp.wrapMode = TextureWrapMode.Repeat;
            tileImp.filterMode = FilterMode.Point;
            tileImp.mipmapEnabled = false;
            tileImp.textureCompression = TextureImporterCompression.Uncompressed;
            tileImp.alphaIsTransparency = true;
            var st = tileImp.GetPlatformTextureSettings("Standalone");
            st.overridden = true;
            st.format = TextureImporterFormat.RGBA32;
            st.textureCompression = TextureImporterCompression.Uncompressed;
            tileImp.SetPlatformTextureSettings(st);
            tileImp.SaveAndReimport();
        }

        static HometownStationController.CoachRigRefs BuildYardCoachVariant(
            Transform parent, string name, string bodyPath, Vector3 pos, float scale,
            bool hasCollider, bool facingEast, bool doorsOpen, Sprite ovalSprite, int fixedOrder = 0)
        {
            var rig = HometownStationSceneBuilder.BuildAnimatedRedCoach(
                parent, name, pos, scale, hasCollider, facingEast, doorsOpen, Color.white, ovalSprite);
            var variantBody = AssetDatabase.LoadAssetAtPath<Sprite>(bodyPath);
            if (rig.bodyRenderer != null && variantBody != null)
                rig.bodyRenderer.sprite = variantBody;

            if (fixedOrder != 0)
            {
                if (rig.root != null)
                {
                    var shTr = rig.root.Find("CoachChassisShadow");
                    if (shTr != null && shTr.TryGetComponent(out SpriteRenderer shSr)) shSr.sortingOrder = fixedOrder - 1;
                }
                if (rig.bodyRenderer != null) rig.bodyRenderer.sortingOrder = fixedOrder;
                if (rig.headlightGlow != null && rig.headlightGlow.TryGetComponent(out SpriteRenderer hSr)) hSr.sortingOrder = fixedOrder + 1;
                if (rig.rearWheelRenderer != null) rig.rearWheelRenderer.sortingOrder = fixedOrder + 2;
                if (rig.frontWheelRenderer != null) rig.frontWheelRenderer.sortingOrder = fixedOrder + 2;
                if (rig.doorRenderer != null) rig.doorRenderer.sortingOrder = fixedOrder + 3;
                if (rig.boardingGlow != null && rig.boardingGlow.TryGetComponent(out SpriteRenderer bSr)) bSr.sortingOrder = fixedOrder + 4;
                if (rig.turnSignalGlow != null && rig.turnSignalGlow.TryGetComponent(out SpriteRenderer sSr)) sSr.sortingOrder = fixedOrder + 5;
                if (rig.brakeLightGlow != null && rig.brakeLightGlow.TryGetComponent(out SpriteRenderer brkSr)) brkSr.sortingOrder = fixedOrder + 5;
            }
            return rig;
        }

        static void SpawnBustlingYardNpcs(
            Transform worldRoot, CharacterAppearanceCatalog catalog, Sprite shadowSprite,
            Sprite bpD, Sprite bpU, Sprite bpS, Sprite bxD, Sprite bxU, Sprite bxS)
        {
            var specs = new[]
            {
                // 6 bustling walking student/passenger NPCs across the bus yard
                (name: "YardNpc_Walker1", pos: new Vector3(-11.2f, 0.42f, 0f), g: GenderId.Female, hair: GameIds.HAIR_FEMALE_LONG, outf: GameIds.OUTFIT_KHTN_WHITE, bp: true, bx: true, stat: false, minX: -15.6f, maxX: -6.4f, spd: 1.45f, right: true, pause: 1.1f, face: 2),
                (name: "YardNpc_Walker2", pos: new Vector3(4.5f, 0.08f, 0f), g: GenderId.Male, hair: GameIds.HAIR_MALE_BUZZ, outf: GameIds.OUTFIT_FIT_CNTT, bp: true, bx: false, stat: false, minX: -0.6f, maxX: 9.8f, spd: 1.72f, right: false, pause: 0.9f, face: 2),
                (name: "YardNpc_Walker3", pos: new Vector3(-5.0f, -0.82f, 0f), g: GenderId.Male, hair: GameIds.HAIR_MALE_SOFT, outf: GameIds.OUTFIT_JACKET, bp: true, bx: true, stat: false, minX: -15.8f, maxX: 3.2f, spd: 1.55f, right: true, pause: 1.3f, face: 2),
                (name: "YardNpc_Walker4", pos: new Vector3(1.5f, -1.42f, 0f), g: GenderId.Female, hair: GameIds.HAIR_FEMALE_BOB, outf: GameIds.OUTFIT_RED_POLO, bp: true, bx: false, stat: false, minX: -6.5f, maxX: 13.5f, spd: 1.62f, right: false, pause: 1.2f, face: 2),
                (name: "YardNpc_Walker5", pos: new Vector3(6.8f, 0.52f, 0f), g: GenderId.Male, hair: GameIds.HAIR_MALE_BUZZ, outf: GameIds.OUTFIT_BIO_POLO, bp: true, bx: false, stat: false, minX: 0.8f, maxX: 10.6f, spd: 1.38f, right: true, pause: 1.5f, face: 2),
                (name: "YardNpc_Walker6", pos: new Vector3(-8.2f, -2.05f, 0f), g: GenderId.Female, hair: GameIds.HAIR_FEMALE_LONG, outf: GameIds.OUTFIT_KHTN, bp: true, bx: true, stat: false, minX: -14.2f, maxX: -2.8f, spd: 1.48f, right: false, pause: 1.0f, face: 2),
                // 2 stationary travelers at Bánh Mì cart & Kiosk counter
                (name: "YardNpc_BanhMiBuyer", pos: new Vector3(-9.7f, 0.45f, 0f), g: GenderId.Male, hair: GameIds.HAIR_MALE_SOFT, outf: GameIds.OUTFIT_RED_POLO, bp: true, bx: false, stat: true, minX: -9.7f, maxX: -9.7f, spd: 0f, right: true, pause: 0f, face: 1),
                (name: "YardNpc_TicketQueue", pos: new Vector3(-1.45f, 0.35f, 0f), g: GenderId.Female, hair: GameIds.HAIR_FEMALE_BOB, outf: GameIds.OUTFIT_FIT_CNTT, bp: true, bx: false, stat: true, minX: -1.45f, maxX: -1.45f, spd: 0f, right: false, pause: 0f, face: 1)
            };

            foreach (var s in specs)
            {
                var vis = CharacterCreateSceneBuilder.CreateLayeredCharacter(s.name, s.pos, 1.15f, shadowSprite);
                vis.transform.SetParent(worldRoot, true);
                var prof = new PlayerProfile
                {
                    playerName = s.name,
                    gender = s.g,
                    hairId = s.hair,
                    eyeId = GameIds.EYE_ROUND,
                    skinId = GameIds.SKIN_LIGHT,
                    outfitId = s.outf,
                    hometown = HometownId.BinhDinh
                };
                var walker = vis.gameObject.AddComponent<BusTerminalAmbientWalker>();
                walker.Configure(vis, catalog, prof, bpD, bpU, bpS, bxD, bxU, bxS,
                    s.bp, s.bx, s.stat, s.minX, s.maxX, s.spd, s.right, s.pause, s.face);
            }
        }

        static GameObject PlaceModularSprite(Transform parent, string name, string assetPath, Vector3 pos, float scale,
            int fixedSortingOrder, bool ySort, Vector2? colliderSize = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            sr.sortingOrder = ySort ? Mathf.RoundToInt(-pos.y * 100f) : fixedSortingOrder;
            if (colliderSize.HasValue && colliderSize.Value.sqrMagnitude > 0.001f)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = colliderSize.Value;
                col.offset = new Vector2(0f, colliderSize.Value.y * 0.5f);
            }
            return go;
        }

        static GameObject SpawnFarewellNpc(Transform parent, string name, string label, Vector3 pos,
            string spritePath, Sprite shadowSprite, out BusTerminalFarewellNpcInteractable interact)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

            if (shadowSprite != null)
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(go.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                sh.transform.localScale = new Vector3(0.85f, 0.35f, 1f);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(0.05f, 0.05f, 0.08f, 0.45f);
                shSr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) - 2;
            }

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.4f, 1.6f);
            col.offset = new Vector2(0f, 0.7f);

            interact = go.AddComponent<BusTerminalFarewellNpcInteractable>();
            return go;
        }

        static GameObject CreateWorldBeacon(Transform parent, string name, string text, Vector3 localPos, TMP_FontAsset font, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 2.65f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.24f;
            tmp.outlineColor = new Color(0.08f, 0.06f, 0.04f, 1f);
            tmp.sortingOrder = 21000;
            return go;
        }

        static void CreateGroundMarking(Transform parent, string name, string text, Vector3 pos, TMP_FontAsset font, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 2.25f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.sortingOrder = -8715;
        }

        static SpriteRenderer CreateGlowHalo(Transform parent, string name, Vector3 pos, Vector2 scale, Sprite ovalSp)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ovalSp;
            sr.color = new Color(1.0f, 0.90f, 0.56f, 0.62f);
            sr.sortingOrder = 18500; // Above AtmosphereTint (18000) so warm yard lamps illuminate the scene!
            return sr;
        }

        static void BuildPaintedRoadBay(Transform parent, string name, float cx, float cy, float w, float h, Color col, Mesh quad)
        {
            const float t = 0.12f;
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Top", new Vector2(cx, cy + h * 0.5f), new Vector2(w, t), col, -8710, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Bot", new Vector2(cx, cy - h * 0.5f), new Vector2(w, t), col, -8710, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Left", new Vector2(cx - w * 0.5f, cy), new Vector2(t, h), col, -8710, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Right", new Vector2(cx + w * 0.5f, cy), new Vector2(t, h), col, -8710, quad);
        }
    }
}
