using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Hometown;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Builds Scene_HometownStation.unity (Prologue):
    /// Hometown Petrolimex highway station (Bình Định / Quảng Ngãi), passing intercity coaches
    /// on Quốc lộ 1A, Mom farewell dialogue, boarding the sleeper coach, and the 5-minute
    /// skippable highway coach ride with Rumba Bolero audio transitioning to Scene_DormStreet.
    /// </summary>
    public static class HometownStationSceneBuilder
    {
        public const string HometownStationScenePath = "Assets/Game/Scenes/Scene_HometownStation.unity";
        const string HometownArt = "Assets/Game/Art/Hometown/";
        const string CoastalArt = "Assets/Game/Art/Hometown/CoastalCutscene/";
        static readonly Vector3 CoastalStageCenter = new Vector3(220f, 0f, 0f);

        [MenuItem("Học Kỳ Đầu Tiên/07b - Build Scene_HometownStation (Prologue)")]
        public static void BuildHometownStationFromMenu() => BuildHometownStationScene();

        public static void BuildHometownStationSceneBatch()
        {
            BuildHometownStationScene();
            if (Application.isBatchMode)
                EditorApplication.Exit(System.IO.File.Exists(HometownStationScenePath) ? 0 : 1);
        }

        public static void BuildHometownStationScene()
        {
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Hometown");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Hometown/CoastalCutscene");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/DormStreet");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/NPC/Me");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/UI/Common/Sprites/CozyWood");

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

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Scene_HometownStation";
            Physics2D.gravity = Vector2.zero;

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayFont == null) displayFont = bodyBold;

            var modalFrameSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodModalFramePath);
            var sectionBoxSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SectionGroupBoxPath);
            var woodBtnNormalSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodButtonNormalPath);
            var greenBtnSp = Chapter1SceneBuilder.LoadSprite(UiTheme.GreenButtonPrimaryPath);
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");
            var beaconDiscSp = DormStreetSceneBuilder.EnsureQuestBeaconDiscSprite();

            // 1. Camera (+ AudioListener for Coach Bolero playback)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, -0.8f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.9f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.32f, 0.44f, 0.28f, 1f);
            camGo.AddComponent<AudioListener>();

            // 2. Looping Highway Chunks (3 chunks x 64u = 192u endless highway)
            var quad = Chapter1SceneBuilder.SaveOrUpdateAsset(new Mesh
            {
                name = "HometownUnitQuad",
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            }, "Assets/Game/Generated/HometownUnitQuad.asset");
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround");

            var chunkTransforms = BuildLoopingHighwayChunks(quad, tiledShader);

            // 3. Static Hometown Station Landmarks (Petrolimex + Apron + Mom + Styrofoam Box + Parked Coach)
            var stationRoot = new GameObject("Zone_HometownStation").transform;
            var ctrlGo = new GameObject("HometownStationController");
            var ctrl = ctrlGo.AddComponent<HometownStationController>();

            // Sidewalk apron sits strictly NORTH of the road curb (y = -2.00 to +3.10) — never overlaps asphalt road!
            Chapter1SceneBuilder.PlaceTiled(stationRoot, "Hometown_StationApron", new Vector2(0f, 0.55f), new Vector2(30f, 5.1f),
                "Assets/Game/Art/DormStreet/tile-sidewalk-hcmc-32bit.png", new Vector2(30f, 5.1f), Color.white, -8780, quad, tiledShader);

            // Petrolimex Gas Station building on left side of yard
            var gasGo = SpawnSpriteByWidth(stationRoot, "PetrolimexStation", HometownArt + "petrolimex-station.png",
                new Vector3(-7.0f, 1.95f, 0f), 10.6f, true, new Vector2(9.6f, 2.2f), new Vector2(0f, 1.25f));
            var signTmp = CreateWorldLabel(gasGo.transform, "CÂY XĂNG PETROLIMEX\nBÌNH ĐỊNH", displayBold, new Vector3(0f, 7.15f, -0.05f), 4.0f);

            // Mom NPC + Styrofoam Specialty Box placed well to the left of the parked coach (only Mom has a world name label!)
            var momGo = SpawnSpriteByWidth(stationRoot, "NPC_Mom_Hometown", HometownArt + "mom-hometown.png",
                new Vector3(-1.8f, 0.20f, 0f), 0.92f, true, new Vector2(0.8f, 0.55f), new Vector2(0f, 0.35f));
            AddShadowChild(momGo.transform, shadowSprite, new Vector3(1.05f, 1f, 1f), Mathf.RoundToInt(-0.20f * 100f) - 1);
            CreateWorldLabel(momGo.transform, "Mẹ", displayBold, new Vector3(0f, 2.05f, 0f), 3.2f);
            momGo.AddComponent<HometownMomInteractable>().Configure(ctrl);

            var momBeaconGo = new GameObject("MomBeacon");
            momBeaconGo.transform.SetParent(momGo.transform, false);
            var momBeacon = momBeaconGo.AddComponent<WorldQuestBeacon>();
            momBeacon.ConfigureAlwaysVisible(new Vector3(0f, 2.55f, -0.05f), displayBold, beaconDiscSp);

            var boxGo = SpawnSpriteByWidth(stationRoot, "Prop_MomStyrofoamBox", "Assets/Game/Art/DormStreet/prop-styrofoam-box.png",
                new Vector3(-0.25f, -0.05f, 0f), 1.05f, true, new Vector2(1.0f, 0.65f), new Vector2(0f, 0.32f));
            boxGo.AddComponent<HometownStyrofoamBoxInteractable>().Configure(ctrl);

            var boxBeaconGo = new GameObject("BoxBeacon");
            boxBeaconGo.transform.SetParent(boxGo.transform, false);
            var boxBeacon = boxBeaconGo.AddComponent<WorldQuestBeacon>();
            boxBeacon.ConfigureAlwaysVisible(new Vector3(0f, 1.35f, -0.05f), displayBold, beaconDiscSp);

            // Parked Red Sleeper Coach parked cleanly ON THE ASPHALT ROAD SHOULDER far to the right of Mom (y = -3.65, below curb y = -2.0!)
            var departureCoachRig = BuildAnimatedRedCoach(
                stationRoot, "SleeperCoach_Departure", new Vector3(9.4f, -3.65f, 0f), 1.48f,
                hasCollider: true, facingEast: true, doorsOpen: true, Color.white, shadowSprite);

            // Clean boarding trigger zone right along the curb & open yellow coach door (no noisy world text!)
            var boardingZoneGo = new GameObject("CoachBoardingZone");
            boardingZoneGo.transform.SetParent(stationRoot, false);
            boardingZoneGo.transform.position = new Vector3(8.65f, -2.05f, 0f);
            var boardingTrigger = boardingZoneGo.AddComponent<BoxCollider2D>();
            boardingTrigger.isTrigger = true;
            boardingTrigger.size = new Vector2(4.2f, 2.4f);
            boardingZoneGo.AddComponent<HometownCoachInteractable>().Configure(ctrl, boardingZoneGo.transform);

            // Coach body also clickable, anchored right at the boarding zone!
            departureCoachRig.root.gameObject.AddComponent<HometownCoachInteractable>().Configure(ctrl, boardingZoneGo.transform);

            var boardingPadGo = new GameObject("BoardingPadGlow");
            boardingPadGo.transform.SetParent(boardingZoneGo.transform, false);
            boardingPadGo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            boardingPadGo.transform.localScale = new Vector3(2.8f, 1.0f, 1f);
            var boardingPadSr = boardingPadGo.AddComponent<SpriteRenderer>();
            boardingPadSr.sprite = shadowSprite != null ? shadowSprite : roundedSp;
            boardingPadSr.color = new Color(0.95f, 0.80f, 0.32f, 0.30f);
            boardingPadSr.sortingOrder = -8500;

            TextMeshPro boardingZoneLabel = null;

            var coachBeaconGo = new GameObject("CoachBeacon");
            coachBeaconGo.transform.SetParent(departureCoachRig.root, false);
            var coachBeacon = coachBeaconGo.AddComponent<WorldQuestBeacon>();
            coachBeacon.ConfigureAlwaysVisible(new Vector3(-0.35f, 2.85f, -0.05f), displayBold, beaconDiscSp);
            coachBeacon.gameObject.SetActive(false);

            // World boundaries around station yard & coach shoulder
            var boundsGo = new GameObject("StationBounds");
            Chapter1SceneBuilder.CreateBoundaryBox(boundsGo.transform, "BoundNorth", new Vector2(0f, 3.2f), new Vector2(44f, 0.8f));
            Chapter1SceneBuilder.CreateBoundaryBox(boundsGo.transform, "BoundSouth", new Vector2(0f, -4.15f), new Vector2(44f, 0.8f));
            Chapter1SceneBuilder.CreateBoundaryBox(boundsGo.transform, "BoundWest", new Vector2(-14.5f, -0.5f), new Vector2(0.8f, 10f));
            Chapter1SceneBuilder.CreateBoundaryBox(boundsGo.transform, "BoundEast", new Vector2(14.8f, -0.5f), new Vector2(0.8f, 10f));

            // 4. Passing Intercity Coaches along Quốc lộ 1A (both directions, cleanly south of parked coach)
            var passingSpecs = BuildPassingCoaches(stationRoot, shadowSprite);

            // 5. Player Explorer (spawns left near Petrolimex, walks to Mom -> picks up box -> walks right to Coach!)
            var playerVisual = CharacterCreateSceneBuilder.CreateLayeredCharacter("Player", new Vector3(-4.8f, -0.55f, 0f), 1.15f, shadowSprite);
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

            // 6. Cozy Wood HUD & Modals
            var canvas = UiFactory.CreateRootCanvas("HometownHudCanvas", out _);
            canvas.sortingOrder = 30000;

            BuildHometownUi(
                canvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp,
                out var stHudRoot, out var objTitle, out var objDetail, out var stHint,
                out var pBannerRoot, out var pBannerTxt,
                out var tBannerRoot, out var tBannerTxt,
                out var dlgRoot, out var dlgPortrait, out var dlgSpeaker, out var dlgBody, out var dlgNextBtn, out var dlgNextLbl,
                out var rideRoot, out var rideRoute, out var rideTimer, out var rideMusic, out var rideFill, out var skipBtn, out var muteBtn, out var muteLbl,
                out var storyCaptionGroup, out var storyCaptionText, out var fadeCurtainImg);

            // 7. Dedicated 28s Coastal Highway 32-bit Parallax Cutscene Stage
            BuildCoastalCutsceneStage(
                shadowSprite, roundedSp, bodyBold,
                out var coastalStageRoot,
                out var coastalParallaxLayers,
                out var twilightSkyRenderers,
                out var oceanWaveRenderers,
                out var oceanWave0,
                out var oceanWave1,
                out var headlightConeSr,
                out var duskOverlaySr,
                out var coastalOncomingCoach,
                out var coachThoughtRoot,
                out var coachThoughtBgSr,
                out var coachThoughtTmp);

            var detector = playerVisual.gameObject.AddComponent<InteractionDetector>();
            detector.Configure(explorer, pBannerRoot, pBannerTxt, 3.4f);

            var musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Game/Resources/Audio/Hometown/coach_bolero.ogg");
            var boxDownSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/box-carry-down.png");
            var boxUpSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/box-carry-up.png");
            var boxSideSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/DormStreet/box-carry-side.png");

            ctrl.WireReferences(
                explorer, detector, cam, departureCoachRig,
                momGo.transform, boxGo, momBeacon, coachBeacon, signTmp,
                chunkTransforms, passingSpecs,
                stHudRoot, objTitle, objDetail, stHint,
                pBannerRoot, pBannerTxt, tBannerRoot, tBannerTxt,
                dlgRoot, dlgPortrait, dlgSpeaker, dlgBody, dlgNextBtn, dlgNextLbl,
                rideRoot, rideRoute, rideTimer, rideMusic, rideFill, skipBtn, muteBtn, muteLbl,
                musicClip);

            ctrl.WireBoxAndBoardingReferences(
                boxBeacon, boardingZoneGo, boardingPadSr, boardingZoneLabel,
                boxDownSp, boxUpSp, boxSideSp);

            ctrl.WireCoastalCutsceneReferences(
                coastalStageRoot,
                new Vector3(CoastalStageCenter.x, CoastalStageCenter.y, -10f),
                coastalParallaxLayers,
                twilightSkyRenderers,
                oceanWaveRenderers,
                oceanWave0,
                oceanWave1,
                headlightConeSr,
                duskOverlaySr,
                coastalOncomingCoach,
                coachThoughtRoot,
                coachThoughtBgSr,
                coachThoughtTmp,
                storyCaptionGroup,
                storyCaptionText,
                fadeCurtainImg);

            detector.RefreshRegistry();

            StoryOnboardingBuilder.AttachHometown(ctrl, explorer, cam, displayBold);

            EditorSceneManager.SaveScene(scene, HometownStationScenePath);
            MainMenuSceneBuilder.RegisterAllBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("HOMETOWN_STATION_SCENE_BUILD_OK: " + HometownStationScenePath);
        }

        static Transform[] BuildLoopingHighwayChunks(Mesh quad, Shader tiledShader)
        {
            var chunksRoot = new GameObject("HighwayLoopRoot").transform;
            var list = new List<Transform>();
            string[] treeSprites =
            {
                "Assets/CampusPrototype/Art/cay-tan-rong-v1.png",
                "Assets/CampusPrototype/Art/cay-hoa-do-v1.png",
                "Assets/CampusPrototype/Art/cay-than-cao-v1.png",
                "Assets/CampusPrototype/Art/bui-cay-tron-v1.png"
            };

            for (int i = 0; i < 3; i++)
            {
                float cx = (i - 1) * 64f;
                var chunk = new GameObject($"HighwayChunk_{i}").transform;
                chunk.SetParent(chunksRoot, false);
                chunk.position = new Vector3(cx, 0f, 0f);

                // Lush countryside grass north & south of Quốc lộ 1A
                Chapter1SceneBuilder.PlaceTiled(chunk, $"Hometown_GrassN_{i}", new Vector2(0f, 4.6f), new Vector2(64f, 12.2f),
                    "Assets/CampusPrototype/Art/Tiles/tile-co-32bit.png", new Vector2(64f, 12.2f), Color.white, -9000, quad, tiledShader);
                Chapter1SceneBuilder.PlaceTiled(chunk, $"Hometown_GrassS_{i}", new Vector2(0f, -13.0f), new Vector2(64f, 6.6f),
                    "Assets/CampusPrototype/Art/Tiles/tile-co-32bit.png", new Vector2(64f, 6.6f), Color.white, -9000, quad, tiledShader);

                // Roadside gravel shoulders + wide asphalt Quốc lộ 1A (top edge strictly at y = -2.0 matching Station Apron!)
                Chapter1SceneBuilder.PlaceSolidQuad(chunk, $"Hometown_CurbN_{i}", new Vector2(0f, -2.0f), new Vector2(64f, 0.30f),
                    new Color(0.68f, 0.64f, 0.56f, 1f), -8760, quad);
                Chapter1SceneBuilder.PlaceTiled(chunk, $"Hometown_Road_{i}", new Vector2(0f, -5.85f), new Vector2(64f, 7.6f),
                    "Assets/CampusPrototype/Art/Tiles/tile-betong-32bit.png", new Vector2(64f, 7.6f), new Color(0.64f, 0.66f, 0.70f, 1f), -8950, quad, tiledShader);
                Chapter1SceneBuilder.PlaceSolidQuad(chunk, $"Hometown_CurbS_{i}", new Vector2(0f, -9.75f), new Vector2(64f, 0.35f),
                    new Color(0.55f, 0.53f, 0.50f, 1f), -8900, quad);

                // Highway yellow center divider dashes (cleanly below parked coach shoulder)
                for (float dx = -30f; dx <= 30f; dx += 4.2f)
                {
                    Chapter1SceneBuilder.PlaceSolidQuad(chunk, $"Hometown_Dash_{i}_{dx:0}", new Vector2(dx, -6.25f), new Vector2(2.1f, 0.16f),
                        new Color(0.98f, 0.82f, 0.22f, 0.92f), -8750, quad);
                }

                // Roadside trees placed cleanly outside station apron center
                float[] treeXs = { -26f, -18f, -11f, 13f, 20f, 28f };
                for (int t = 0; t < treeXs.Length; t++)
                {
                    float tx = treeXs[t];
                    string sp = treeSprites[(i + t) % treeSprites.Length];
                    float width = sp.Contains("bui-cay") ? 1.8f : 3.2f;
                    // North roadside tree (skip station yard around world x in [-11..+12] only on chunk 1)
                    if (!(i == 1 && tx > -12f && tx < 13f))
                        SpawnSpriteByWidth(chunk, $"TreeN_{i}_{t}", sp, new Vector3(tx, 3.2f + (t % 2) * 1.4f, 0f), width, false, Vector2.zero, Vector2.zero);

                    // South roadside trees along entire highway
                    SpawnSpriteByWidth(chunk, $"TreeS_{i}_{t}", sp, new Vector3(tx - 1.5f, -10.8f - (t % 2) * 0.9f, 0f), width, false, Vector2.zero, Vector2.zero);
                }

                list.Add(chunk);
            }

            return list.ToArray();
        }

        static HometownStationController.PassingCoachSpec[] BuildPassingCoaches(Transform root, Sprite shadowSprite)
        {
            var specs = new List<HometownStationController.PassingCoachSpec>();
            var configs = new[]
            {
                ("HighwayCoach_West_Red1", -24f, -5.35f, 9.0f, false, Color.white),
                ("HighwayCoach_West_Red2", 28f, -5.35f, 11.2f, false, new Color(1.0f, 0.90f, 0.86f, 1f)),
                ("HighwayCoach_East_Red1", -40f, -8.05f, 9.6f, true, new Color(0.96f, 0.86f, 0.86f, 1f)),
                ("HighwayCoach_East_Red2", 22f, -8.05f, 8.6f, true, Color.white)
            };

            foreach (var cfg in configs)
            {
                var rig = BuildAnimatedRedCoach(
                    root, cfg.Item1, new Vector3(cfg.Item2, cfg.Item3, 0f), 1.42f,
                    hasCollider: false, facingEast: cfg.Item5, doorsOpen: false, cfg.Item6, shadowSprite);

                specs.Add(new HometownStationController.PassingCoachSpec
                {
                    rig = rig,
                    speed = cfg.Item4,
                    goingEast = cfg.Item5,
                    baseScale = 1.42f,
                    wrapMinX = -56f,
                    wrapMaxX = 56f
                });
            }

            return specs.ToArray();
        }

        static HometownStationController.CoachRigRefs BuildAnimatedRedCoach(
            Transform parent, string name, Vector3 worldPos, float scale,
            bool hasCollider, bool facingEast, bool doorsOpen, Color bodyTint, Sprite ovalSprite)
        {
            const string DormArt = "Assets/Game/Art/DormStreet/";
            var bodySp = AssetDatabase.LoadAssetAtPath<Sprite>(HometownArt + "coach-red-body.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-body.png");
            var wheelSp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-wheel.png");
            var doorOpenSp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-door-open.png");

            int baseOrder = Mathf.RoundToInt(-worldPos.y * 100f);

            var coachGo = new GameObject(name);
            coachGo.transform.SetParent(parent, false);
            coachGo.transform.position = worldPos;
            coachGo.transform.localScale = new Vector3(facingEast ? scale : -scale, scale, 1f);

            if (hasCollider)
            {
                var col = coachGo.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.7f, 0.85f);
                col.offset = new Vector2(0f, 0.48f);
            }

            if (ovalSprite != null)
            {
                var chassisSh = new GameObject("CoachChassisShadow");
                chassisSh.transform.SetParent(coachGo.transform, false);
                chassisSh.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                chassisSh.transform.localScale = new Vector3(5.15f, 0.85f, 1f);
                var shSr = chassisSh.AddComponent<SpriteRenderer>();
                shSr.sprite = ovalSprite;
                shSr.color = new Color(0.03f, 0.04f, 0.06f, 0.58f);
                shSr.sortingOrder = baseOrder - 1;
            }

            var chassisGo = new GameObject("ChassisBody");
            chassisGo.transform.SetParent(coachGo.transform, false);
            var bodySr = chassisGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = bodySp;
            bodySr.color = bodyTint;
            bodySr.sortingOrder = baseOrder;

            Transform rearWh = null, frontWh = null;
            SpriteRenderer rearWhSr = null, frontWhSr = null;
            if (wheelSp != null)
            {
                var rwGo = new GameObject("Wheel_Rear");
                rwGo.transform.SetParent(coachGo.transform, false);
                rwGo.transform.localPosition = new Vector3(-1.335f, 0.337f, 0f);
                rearWhSr = rwGo.AddComponent<SpriteRenderer>();
                rearWhSr.sprite = wheelSp;
                rearWhSr.sortingOrder = baseOrder + 2;
                rearWh = rwGo.transform;

                var fwGo = new GameObject("Wheel_Front");
                fwGo.transform.SetParent(coachGo.transform, false);
                fwGo.transform.localPosition = new Vector3(1.448f, 0.337f, 0f);
                frontWhSr = fwGo.AddComponent<SpriteRenderer>();
                frontWhSr.sprite = wheelSp;
                frontWhSr.sortingOrder = baseOrder + 2;
                frontWh = fwGo.transform;
            }

            GameObject openDoorGo = null;
            SpriteRenderer doorSr = null;
            if (doorOpenSp != null)
            {
                openDoorGo = new GameObject("OpenDoorOverlay");
                openDoorGo.transform.SetParent(chassisGo.transform, false);
                openDoorGo.transform.localPosition = new Vector3(0.656f, 0.292f, 0f);
                doorSr = openDoorGo.AddComponent<SpriteRenderer>();
                doorSr.sprite = doorOpenSp;
                doorSr.sortingOrder = baseOrder + 3;
                openDoorGo.SetActive(doorsOpen);
            }

            GameObject headGo = null;
            if (ovalSprite != null)
            {
                headGo = new GameObject("HeadlightGlow");
                headGo.transform.SetParent(chassisGo.transform, false);
                headGo.transform.localPosition = new Vector3(2.32f, 0.36f, 0f);
                headGo.transform.localScale = new Vector3(2.0f, 0.72f, 1f);
                var headSr = headGo.AddComponent<SpriteRenderer>();
                headSr.sprite = ovalSprite;
                headSr.color = new Color(1.0f, 0.96f, 0.72f, 0.36f);
                headSr.sortingOrder = baseOrder + 1;
            }

            GameObject boardGo = null;
            if (ovalSprite != null)
            {
                boardGo = new GameObject("BoardingGlow");
                boardGo.transform.SetParent(chassisGo.transform, false);
                boardGo.transform.localPosition = new Vector3(0.656f, 1.42f, 0f);
                boardGo.transform.localScale = new Vector3(0.88f, 0.30f, 1f);
                var boardSr = boardGo.AddComponent<SpriteRenderer>();
                boardSr.sprite = ovalSprite;
                boardSr.color = new Color(1.0f, 0.72f, 0.22f, 0.48f);
                boardSr.sortingOrder = baseOrder + 4;
                boardGo.SetActive(doorsOpen);
            }

            GameObject signalGo = null;
            if (ovalSprite != null)
            {
                signalGo = new GameObject("TurnSignalGlow");
                signalGo.transform.SetParent(chassisGo.transform, false);
                signalGo.transform.localPosition = new Vector3(2.15f, 0.46f, 0f);
                signalGo.transform.localScale = new Vector3(0.48f, 0.32f, 1f);
                var sigSr = signalGo.AddComponent<SpriteRenderer>();
                sigSr.sprite = ovalSprite;
                sigSr.color = new Color(1.0f, 0.62f, 0.10f, 0.80f);
                sigSr.sortingOrder = baseOrder + 5;
                signalGo.SetActive(false);
            }

            GameObject brakeGo = null;
            if (ovalSprite != null)
            {
                brakeGo = new GameObject("BrakeLightGlow");
                brakeGo.transform.SetParent(chassisGo.transform, false);
                brakeGo.transform.localPosition = new Vector3(-2.385f, 0.78f, 0f);
                brakeGo.transform.localScale = new Vector3(0.42f, 0.56f, 1f);
                var brkSr = brakeGo.AddComponent<SpriteRenderer>();
                brkSr.sprite = ovalSprite;
                brkSr.color = new Color(1.0f, 0.18f, 0.14f, 0.72f);
                brkSr.sortingOrder = baseOrder + 5;
                brakeGo.SetActive(doorsOpen);
            }

            return new HometownStationController.CoachRigRefs
            {
                root = coachGo.transform,
                chassisRoot = chassisGo.transform,
                bodyRenderer = bodySr,
                rearWheel = rearWh,
                frontWheel = frontWh,
                openDoorOverlay = openDoorGo,
                headlightGlow = headGo,
                boardingGlow = boardGo,
                turnSignalGlow = signalGo,
                brakeLightGlow = brakeGo,
                doorRenderer = doorSr,
                rearWheelRenderer = rearWhSr,
                frontWheelRenderer = frontWhSr
            };
        }

        static void BuildCoastalCutsceneStage(
            Sprite shadowSprite,
            Sprite solidTintSprite,
            TMP_FontAsset thoughtFont,
            out GameObject stageRoot,
            out HometownStationController.ParallaxStripRig[] parallaxLayers,
            out SpriteRenderer[] twilightSkyRenderers,
            out SpriteRenderer[] oceanWaveRenderers,
            out Sprite oceanWave0,
            out Sprite oceanWave1,
            out SpriteRenderer headlightConeSr,
            out SpriteRenderer duskOverlaySr,
            out HometownStationController.CoachRigRefs oncomingCoach,
            out Transform coachThoughtRoot,
            out SpriteRenderer coachThoughtBgSr,
            out TextMeshPro coachThoughtTmp)
        {
            const float LayerScale = 1.6f; // 768px / 48 PPU * 1.6 = 25.6u tile width (2 tiles = 51.2u seamless!)
            const float TileWidth = 25.6f;

            stageRoot = new GameObject("Zone_CoastalCutscene");
            stageRoot.transform.position = CoastalStageCenter;
            var stageRootTr = stageRoot.transform;

            var skySunsetSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-sky-sunset.png");
            var skyTwilightSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-sky-twilight.png");
            var mountainsSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-mountains.png");
            oceanWave0 = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-ocean-0.png");
            oceanWave1 = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-ocean-1.png");
            var palmsGuardrailSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-palms-guardrail.png");
            var highwayRoadSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-highway-road.png");
            var headlightConeSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coastal-headlight-cone.png");

            HometownStationController.ParallaxStripRig CreateStrip(
                string layerName, Sprite sprite, float localY, int sortingOrder, float scrollSpeed,
                Color initialColor, out SpriteRenderer srA, out SpriteRenderer srB)
            {
                var holder = new GameObject(layerName).transform;
                holder.SetParent(stageRootTr, false);

                var goA = new GameObject(layerName + "_A");
                goA.transform.SetParent(holder, false);
                goA.transform.localPosition = new Vector3(0f, localY, 0f);
                goA.transform.localScale = new Vector3(LayerScale, LayerScale, 1f);
                srA = goA.AddComponent<SpriteRenderer>();
                srA.sprite = sprite;
                srA.color = initialColor;
                srA.sortingOrder = sortingOrder;

                var goB = new GameObject(layerName + "_B");
                goB.transform.SetParent(holder, false);
                goB.transform.localPosition = new Vector3(TileWidth, localY, 0f);
                goB.transform.localScale = new Vector3(LayerScale, LayerScale, 1f);
                srB = goB.AddComponent<SpriteRenderer>();
                srB.sprite = sprite;
                srB.color = initialColor;
                srB.sortingOrder = sortingOrder;

                return new HometownStationController.ParallaxStripRig
                {
                    tileA = goA.transform,
                    tileB = goB.transform,
                    tileWidth = TileWidth,
                    scrollSpeed = scrollSpeed
                };
            }

            var stripSkySunset = CreateStrip("Coastal_SkySunset", skySunsetSp, -0.70f, -2000, 0.25f, Color.white, out _, out _);
            var stripSkyTwilight = CreateStrip("Coastal_SkyTwilight", skyTwilightSp, -0.70f, -1990, 0.25f, new Color(1f, 1f, 1f, 0f), out var twiA, out var twiB);
            var stripMountains = CreateStrip("Coastal_Mountains", mountainsSp, 0.55f, -1800, 1.15f, Color.white, out _, out _);
            var stripOcean = CreateStrip("Coastal_Ocean", oceanWave0, -2.05f, -1600, 2.75f, Color.white, out var ocA, out var ocB);
            var stripPalms = CreateStrip("Coastal_PalmsGuardrail", palmsGuardrailSp, -2.18f, -1400, 7.8f, Color.white, out _, out _);
            var stripRoad = CreateStrip("Coastal_HighwayRoad", highwayRoadSp, -6.05f, -1200, 12.5f, Color.white, out _, out _);

            parallaxLayers = new[]
            {
                stripSkySunset, stripSkyTwilight, stripMountains, stripOcean, stripPalms, stripRoad
            };
            twilightSkyRenderers = new[] { twiA, twiB };
            oceanWaveRenderers = new[] { ocA, ocB };

            // Warm golden headlight cone ahead of the red sleeper coach
            var coneGo = new GameObject("Coastal_HeadlightCone");
            coneGo.transform.SetParent(stageRoot.transform, false);
            coneGo.transform.localPosition = new Vector3(6.0f, -4.90f, 0f);
            coneGo.transform.localScale = new Vector3(1.75f, 1.45f, 1f);
            headlightConeSr = coneGo.AddComponent<SpriteRenderer>();
            headlightConeSr.sprite = headlightConeSp;
            headlightConeSr.color = new Color(1f, 0.96f, 0.80f, 0.25f);
            headlightConeSr.sortingOrder = 505;

            // Subtle twilight blue-indigo atmospheric tint across the coastal stage as night falls
            var duskGo = new GameObject("Coastal_DuskTintOverlay");
            duskGo.transform.SetParent(stageRoot.transform, false);
            duskGo.transform.localPosition = new Vector3(0f, 0f, 0f);
            duskGo.transform.localScale = new Vector3(40f, 20f, 1f);
            duskOverlaySr = duskGo.AddComponent<SpriteRenderer>();
            duskOverlaySr.sprite = solidTintSprite;
            duskOverlaySr.color = new Color(0.08f, 0.11f, 0.26f, 0f);
            duskOverlaySr.sortingOrder = 900;

            // Occasional oncoming coach strictly on upper westbound lane (behind our coach, never overlaps!)
            oncomingCoach = BuildAnimatedRedCoach(
                stageRoot.transform, "Coastal_OncomingCoach",
                new Vector3(CoastalStageCenter.x + 17.5f, -2.55f, 0f), 1.28f,
                hasCollider: false, facingEast: false, doorsOpen: false,
                new Color(0.95f, 0.88f, 0.86f, 1f), shadowSprite);
            oncomingCoach.root.gameObject.SetActive(false);

            // 32-bit Thinking Cloud floating right above the red sleeper coach (player's eyes stay on coach & sea!)
            var bubbleSp = AssetDatabase.LoadAssetAtPath<Sprite>(CoastalArt + "coach-thinking-bubble.png");
            var thoughtGo = new GameObject("Coastal_CoachThinkingBubble");
            thoughtGo.transform.SetParent(stageRootTr, false);
            thoughtGo.transform.localPosition = new Vector3(-1.45f, -0.95f, 0f);
            thoughtGo.transform.localScale = new Vector3(1.62f, 1.62f, 1f);
            coachThoughtRoot = thoughtGo.transform;

            coachThoughtBgSr = thoughtGo.AddComponent<SpriteRenderer>();
            coachThoughtBgSr.sprite = bubbleSp;
            coachThoughtBgSr.color = new Color(1f, 1f, 1f, 0f);
            coachThoughtBgSr.sortingOrder = 1200;

            var txtGo = new GameObject("ThoughtText");
            txtGo.transform.SetParent(thoughtGo.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            coachThoughtTmp = txtGo.AddComponent<TextMeshPro>();
            if (thoughtFont != null) coachThoughtTmp.font = thoughtFont;
            coachThoughtTmp.fontSize = 2.55f;
            coachThoughtTmp.fontStyle = FontStyles.Italic;
            coachThoughtTmp.alignment = TextAlignmentOptions.Center;
            coachThoughtTmp.color = new Color(0.20f, 0.12f, 0.07f, 0f);
            coachThoughtTmp.textWrappingMode = TextWrappingModes.Normal;
            coachThoughtTmp.rectTransform.sizeDelta = new Vector2(4.65f, 1.05f);
            coachThoughtTmp.sortingOrder = 1210;

            stageRoot.SetActive(false);
        }

        static void BuildHometownUi(
            Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp,
            out GameObject stationHudRoot, out TextMeshProUGUI objTitle, out TextMeshProUGUI objDetail, out TextMeshProUGUI stationHint,
            out GameObject promptBannerRoot, out TextMeshProUGUI promptBannerText,
            out GameObject toastBannerRoot, out TextMeshProUGUI toastBannerText,
            out GameObject dlgRoot, out Image dlgPortrait, out TextMeshProUGUI dlgSpeaker, out TextMeshProUGUI dlgBody, out Button dlgNextBtn, out TextMeshProUGUI dlgNextLbl,
            out GameObject rideRoot, out TextMeshProUGUI rideRoute, out TextMeshProUGUI rideTimer, out TextMeshProUGUI rideMusic, out Image rideFill, out Button skipBtn, out Button muteBtn, out TextMeshProUGUI muteLbl,
            out CanvasGroup storyCaptionGroup, out TextMeshProUGUI storyCaptionText, out Image fadeCurtainImg)
        {
            // Station HUD Group
            var stGo = new GameObject("StationHudGroup");
            stGo.transform.SetParent(canvasRoot, false);
            var stRt = stGo.AddComponent<RectTransform>();
            UiFactory.StretchFill(stRt);
            stationHudRoot = stGo;

            var objCard = UiFactory.CreatePanel("ObjectiveCard", stGo.transform, Color.white, sectionBoxSp, false, 1.25f);
            objCard.rectTransform.anchorMin = objCard.rectTransform.anchorMax = objCard.rectTransform.pivot = new Vector2(0f, 1f);
            objCard.rectTransform.anchoredPosition = new Vector2(20f, -20f);
            objCard.rectTransform.sizeDelta = new Vector2(360f, 128f);

            objTitle = UiFactory.CreateText("ObjTitle", objCard.transform, "Mở đầu · Quê nhà",
                displayBold, 16.5f, UiTheme.WoodBrown, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            objTitle.rectTransform.anchorMin = new Vector2(0f, 1f); objTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            objTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            objTitle.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            objTitle.rectTransform.sizeDelta = new Vector2(-28f, 26f);

            objDetail = UiFactory.CreateText("ObjDetail", objCard.transform, "",
                bodyFont, 14f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(objDetail.rectTransform, 16f, 12f, 16f, 40f);

            var bottomHint = UiFactory.CreatePanel("BottomControlsBar", stGo.transform, Color.white, woodBtnSp, false, 1.6f);
            bottomHint.rectTransform.anchorMin = bottomHint.rectTransform.anchorMax = bottomHint.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomHint.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            bottomHint.rectTransform.sizeDelta = new Vector2(640f, 40f);
            stationHint = UiFactory.CreateText("HintText", bottomHint.transform,
                "WASD / Mũi tên: Di chuyển · Shift: Chạy nhanh · E / Click: Nói chuyện / Lên xe",
                bodyBold, 13f, UiTheme.InkOnWood, TextAlignmentOptions.Center);
            UiFactory.StretchFill(stationHint.rectTransform, 14f, 4f, 14f, 4f);

            // Interaction prompt banner
            var promptPanel = UiFactory.CreatePanel("InteractPrompt", canvasRoot, Color.white, greenBtnSp, false, 1.4f);
            promptPanel.rectTransform.anchorMin = promptPanel.rectTransform.anchorMax = promptPanel.rectTransform.pivot = new Vector2(0.5f, 0f);
            promptPanel.rectTransform.anchoredPosition = new Vector2(0f, 68f);
            promptPanel.rectTransform.sizeDelta = new Vector2(540f, 42f);
            promptBannerText = UiFactory.CreateText("PromptText", promptPanel.transform, "",
                bodyBold, 14.5f, UiTheme.InkOnDark, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(promptBannerText.rectTransform, 16f, 4f, 16f, 4f);
            promptBannerRoot = promptPanel.gameObject;
            promptBannerRoot.SetActive(false);

            // Toast notification banner
            var toastPanel = UiFactory.CreatePanel("ToastBanner", canvasRoot, Color.white, sectionBoxSp, false, 1.25f);
            toastPanel.rectTransform.anchorMin = toastPanel.rectTransform.anchorMax = toastPanel.rectTransform.pivot = new Vector2(0.5f, 1f);
            toastPanel.rectTransform.anchoredPosition = new Vector2(0f, -20f);
            toastPanel.rectTransform.sizeDelta = new Vector2(660f, 48f);
            toastBannerText = UiFactory.CreateText("ToastText", toastPanel.transform, "",
                bodyBold, 14f, UiTheme.WoodBrown, TextAlignmentOptions.Center);
            UiFactory.StretchFill(toastBannerText.rectTransform, 18f, 6f, 18f, 6f);
            toastBannerRoot = toastPanel.gameObject;
            toastBannerRoot.SetActive(false);

            // Mom Farewell Dialogue Modal (Cozy Wood)
            var dim = UiFactory.CreatePanel("MomDialogueModal", canvasRoot, new Color(0.06f, 0.05f, 0.04f, 0.56f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var thinSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.ThinPanelPath);
            var box = UiFactory.CreatePanel("DialogueBox", dim.transform, Color.white, thinSp, false, 1.7f);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = box.rectTransform.pivot = new Vector2(0.5f, 0f);
            box.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            box.rectTransform.sizeDelta = new Vector2(780f, 235f);

            var portraitFrame = UiFactory.CreatePanel("PortraitFrame", box.transform, Color.white, thinSp, false, 2.2f);
            portraitFrame.rectTransform.anchorMin = portraitFrame.rectTransform.anchorMax = portraitFrame.rectTransform.pivot = new Vector2(0f, 0.5f);
            portraitFrame.rectTransform.anchoredPosition = new Vector2(36f, 0f);
            portraitFrame.rectTransform.sizeDelta = new Vector2(138f, 150f);
            var portRt = UiFactory.CreateRect("PortraitImg", portraitFrame.transform);
            UiFactory.StretchFill(portRt, 10f, 10f, 10f, 10f);
            dlgPortrait = portRt.gameObject.AddComponent<Image>();
            dlgPortrait.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Me/portrait.png");
            dlgPortrait.preserveAspect = true;

            dlgSpeaker = UiFactory.CreateText("Speaker", box.transform, "Mẹ",
                displayBold, 20f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            dlgSpeaker.rectTransform.anchorMin = dlgSpeaker.rectTransform.anchorMax = dlgSpeaker.rectTransform.pivot = new Vector2(0f, 1f);
            dlgSpeaker.rectTransform.anchoredPosition = new Vector2(194f, -24f);
            dlgSpeaker.rectTransform.sizeDelta = new Vector2(360f, 30f);

            var innerDlg = UiFactory.CreatePanel("BodyBox", box.transform, Color.clear);
            innerDlg.rectTransform.anchorMin = new Vector2(0f, 0f); innerDlg.rectTransform.anchorMax = new Vector2(1f, 1f);
            innerDlg.rectTransform.offsetMin = new Vector2(192f, 64f);
            innerDlg.rectTransform.offsetMax = new Vector2(-36f, -58f);
            dlgBody = UiFactory.CreateText("BodyText", innerDlg.transform, "", bodyFont, 16.5f, UiTheme.TextLight, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(dlgBody.rectTransform, 14f, 10f, 14f, 10f);

            dlgNextBtn = UiFactory.CreateCozyButton("BtnNextDialogue", box.transform, "Tiếp tục (E / Space)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out dlgNextLbl, 15f, 1.4f, true);
            var dlgNextRt = (RectTransform)dlgNextBtn.transform;
            dlgNextRt.anchorMin = dlgNextRt.anchorMax = dlgNextRt.pivot = new Vector2(1f, 0f);
            dlgNextRt.anchoredPosition = new Vector2(-38f, 20f);
            dlgNextRt.sizeDelta = new Vector2(248f, 38f);

            dlgRoot = dim.gameObject;
            dlgRoot.SetActive(false);

            // Coach Ride Cinematic Coastal Cutscene HUD (sleek letterbox + fading narration caption + compact bottom bar)
            var rGo = new GameObject("CoachRideHud");
            rGo.transform.SetParent(canvasRoot, false);
            var rRt = rGo.AddComponent<RectTransform>();
            UiFactory.StretchFill(rRt);
            rideRoot = rGo;

            // Subtle cinematic top & bottom letterbox strips
            var topLetterbox = UiFactory.CreatePanel("TopLetterbox", rGo.transform, new Color(0.04f, 0.04f, 0.07f, 0.84f), null, false);
            topLetterbox.rectTransform.anchorMin = new Vector2(0f, 1f); topLetterbox.rectTransform.anchorMax = new Vector2(1f, 1f);
            topLetterbox.rectTransform.pivot = new Vector2(0.5f, 1f);
            topLetterbox.rectTransform.anchoredPosition = Vector2.zero;
            topLetterbox.rectTransform.sizeDelta = new Vector2(0f, 52f);

            rideRoute = UiFactory.CreateText("RideRoute", topLetterbox.transform, "QL1A VEN BIỂN · BÌNH ĐỊNH → TP.HCM",
                displayBold, 15.5f, new Color(1.0f, 0.88f, 0.56f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            rideRoute.rectTransform.anchorMin = new Vector2(0f, 0f); rideRoute.rectTransform.anchorMax = new Vector2(0.6f, 1f);
            rideRoute.rectTransform.offsetMin = new Vector2(28f, 0f); rideRoute.rectTransform.offsetMax = Vector2.zero;

            rideTimer = UiFactory.CreateText("RideTimer", topLetterbox.transform, "Đang vào TP.HCM · Còn 00:28",
                bodyBold, 14.5f, new Color(0.95f, 0.93f, 0.88f, 1f), TextAlignmentOptions.MidlineRight);
            rideTimer.rectTransform.anchorMin = new Vector2(0.55f, 0f); rideTimer.rectTransform.anchorMax = new Vector2(1f, 1f);
            rideTimer.rectTransform.offsetMin = Vector2.zero; rideTimer.rectTransform.offsetMax = new Vector2(-28f, 0f);

            // Thin sunset-gold journey progress bar right underneath top letterbox
            var barBg = UiFactory.CreatePanel("ProgressBg", rGo.transform, new Color(0.08f, 0.07f, 0.12f, 0.72f), roundedSp, false, 1f);
            barBg.rectTransform.anchorMin = new Vector2(0f, 1f); barBg.rectTransform.anchorMax = new Vector2(1f, 1f);
            barBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            barBg.rectTransform.anchoredPosition = new Vector2(0f, -52f);
            barBg.rectTransform.sizeDelta = new Vector2(0f, 5f);

            var barFillRt = UiFactory.CreateRect("ProgressFill", barBg.transform);
            UiFactory.StretchFill(barFillRt, 0f, 0f, 0f, 0f);
            rideFill = barFillRt.gameObject.AddComponent<Image>();
            rideFill.sprite = roundedSp;
            rideFill.type = Image.Type.Filled;
            rideFill.fillMethod = Image.FillMethod.Horizontal;
            rideFill.color = new Color(0.98f, 0.64f, 0.22f, 1f);
            rideFill.fillAmount = 0f;

            // Narration now lives in the world-space Thinking Bubble right above the sleeper coach (keep sky clear!)
            storyCaptionGroup = null;
            storyCaptionText = null;

            // Sleek bottom cinema bar (music + mute + skip)
            var bottomLetterbox = UiFactory.CreatePanel("BottomLetterbox", rGo.transform, new Color(0.04f, 0.04f, 0.07f, 0.86f), null, false);
            bottomLetterbox.rectTransform.anchorMin = new Vector2(0f, 0f); bottomLetterbox.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomLetterbox.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomLetterbox.rectTransform.anchoredPosition = Vector2.zero;
            bottomLetterbox.rectTransform.sizeDelta = new Vector2(0f, 64f);

            var hlg = bottomLetterbox.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(28, 28, 10, 10);
            hlg.spacing = 14f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true; hlg.childControlHeight = true; hlg.childForceExpandWidth = false;

            rideMusic = UiFactory.CreateText("MusicStatus", bottomLetterbox.transform, "♪ Đang phát: Nhạc Xe Khách Rumba Bolero",
                bodyBold, 14f, new Color(0.94f, 0.90f, 0.82f, 1f), TextAlignmentOptions.MidlineLeft);
            rideMusic.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            muteBtn = UiFactory.CreateCozyButton("BtnMuteCoachMusic", bottomLetterbox.transform, "Tắt tiếng nhạc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out muteLbl, 13.5f, 1.4f, true);
            muteBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 160f;

            skipBtn = UiFactory.CreateCozyButton("BtnSkipCoachRide", bottomLetterbox.transform, "Bỏ qua → Tới Xóm trọ (Space)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 14f, 1.4f, true);
            skipBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 264f;

            rGo.SetActive(false);

            // Full-screen smooth fade transition curtain (top-most layer on canvas)
            fadeCurtainImg = UiFactory.CreatePanel("CinemaFadeCurtain", canvasRoot, new Color(0.03f, 0.04f, 0.08f, 0f), null, false);
            UiFactory.StretchFill(fadeCurtainImg.rectTransform);
            fadeCurtainImg.raycastTarget = false;
            fadeCurtainImg.gameObject.SetActive(false);
        }

        static GameObject SpawnSpriteByWidth(
            Transform parent, string name, string spritePath, Vector3 pos,
            float targetWidth, bool addCollider, Vector2 colSize, Vector2 colOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sprite = sp;
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            if (sp != null && sp.bounds.size.x > 0.01f)
            {
                float s = targetWidth / sp.bounds.size.x;
                go.transform.localScale = new Vector3(s, s, 1f);
            }

            if (addCollider)
            {
                var box = go.AddComponent<BoxCollider2D>();
                float invX = Mathf.Abs(go.transform.localScale.x) > 0.001f ? 1f / go.transform.localScale.x : 1f;
                float invY = Mathf.Abs(go.transform.localScale.y) > 0.001f ? 1f / go.transform.localScale.y : 1f;
                box.size = new Vector2(colSize.x * invX, colSize.y * invY);
                box.offset = new Vector2(colOffset.x * invX, colOffset.y * invY);
            }

            return go;
        }

        static void AddShadowChild(Transform parent, Sprite shadowSprite, Vector3 worldScale, int sortingOrder)
        {
            if (shadowSprite == null) return;
            var sh = new GameObject("Shadow");
            sh.transform.SetParent(parent, false);
            sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            float invX = Mathf.Abs(parent.localScale.x) > 0.001f ? 1f / parent.localScale.x : 1f;
            float invY = Mathf.Abs(parent.localScale.y) > 0.001f ? 1f / parent.localScale.y : 1f;
            sh.transform.localScale = new Vector3(worldScale.x * invX, worldScale.y * invY, 1f);
            var sr = sh.AddComponent<SpriteRenderer>();
            sr.sprite = shadowSprite;
            sr.sortingOrder = sortingOrder;
        }

        static TextMeshPro CreateWorldLabel(Transform parent, string text, TMP_FontAsset font, Vector3 worldOffset, float fontSize)
        {
            var lblGo = new GameObject("WorldStatusLabel");
            lblGo.transform.SetParent(parent, false);
            lblGo.transform.position = parent.position + worldOffset;
            float invX = Mathf.Abs(parent.localScale.x) > 0.001f ? 1f / parent.localScale.x : 1f;
            float invY = Mathf.Abs(parent.localScale.y) > 0.001f ? 1f / parent.localScale.y : 1f;
            lblGo.transform.localScale = new Vector3(invX, invY, 1f);

            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.99f, 0.97f, 0.91f, 1f);
            tmp.outlineWidth = 0.36f;
            tmp.outlineColor = new Color(0.10f, 0.08f, 0.05f, 1f);
            tmp.sortingOrder = 25000;
            tmp.rectTransform.sizeDelta = new Vector2(7.6f, 2.0f);
            return tmp;
        }
    }
}
