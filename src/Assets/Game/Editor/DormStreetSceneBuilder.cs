using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.DormStreet;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Minigames.PersonB;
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
    /// Builds Scene_DormStreet.unity (Person A - A3):
    /// Authentic Ho Chi Minh City / Thu Duc student street (Bến xe Miền Đông, VinBus 08 electric bus & shelter,
    /// casual Saigon student drink kiosk, 2-story boarding house with Cô Chủ Trọ, trash bin & MVP practice board)
    /// + cozy Personal Dorm Room P.204 (gạch bông floor, bed Save Point, study desk with black laptop & hometown box,
    /// Senko grey-cream fan, mini fridge against right wall facing bed, balcony Q8 door, phin coffee corner Q11)
    /// + complete A1/A2 Survival HUD, DayCycleLightingOverlay, and OverthinkingEffectUI.
    /// </summary>
    public static class DormStreetSceneBuilder
    {
        public const string DormStreetScenePath = "Assets/Game/Scenes/Scene_DormStreet.unity";
        const string DormArt = "Assets/Game/Art/DormStreet/";

        [MenuItem("Học Kỳ Đầu Tiên/05 - Build DormStreet Scene (Person A)")]
        public static void BuildDormStreetScene()
        {
            GameBootstrapTools.EnsureFolder("Assets/Game/Scenes");
            GameBootstrapTools.EnsureFolder("Assets/Game/Generated");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/DormStreet");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Minigames");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/NPC/Landlady");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Survival");
            CampusExpansionSceneBuilder.EnsureGymTextureImportSettings();
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/UI/Common/Sprites/CozyWood");
            RepeatableQuestAssetGenerator.GenerateOrUpdateAll();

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
            scene.name = "Scene_DormStreet";
            Physics2D.gravity = Vector2.zero;

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayFont == null) displayFont = bodyBold;

            var modalFrameSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodModalFramePath);
            var sectionBoxSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SectionGroupBoxPath);
            var woodBtnNormalSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodButtonSelectedPath);
            var greenBtnSp = Chapter1SceneBuilder.LoadSprite(UiTheme.GreenButtonPrimaryPath);
            var slotNormalSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SlotTileNormalPath);
            var slotSelectedSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SlotTileSelectedPath);
            var phoneIconSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/UI/Common/Sprites/CozyWood/PhoneIcon.png");
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");

            // ===== 1. CAMERA & PLAYER (8-DIR FSM WITH SURVIVAL ENABLED) =====
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-16.5f, -1.0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.28f, 0.36f, 0.28f, 1f);
            camGo.AddComponent<HocKyDauTien.Game.Exploration.PixelSnapCamera2D>();

            var playerVisual = CharacterCreateSceneBuilder.CreateLayeredCharacter("Player", new Vector3(-18.5f, -1.6f, 0f), 1.15f, shadowSprite);
            var explorer = playerVisual.gameObject.AddComponent<PlayerExplorer>();
            explorer.Configure(playerVisual, catalog);
            explorer.SurvivalModeEnabled = true;
            explorer.gameObject.AddComponent<WorldClickInteractor>().Configure(explorer, cam);
            var body = playerVisual.GetComponent<Rigidbody2D>() ?? playerVisual.gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var pCol = playerVisual.gameObject.AddComponent<CircleCollider2D>();
            pCol.radius = 0.28f;
            pCol.offset = new Vector2(0f, 0.28f);

            // ===== 2. SURVIVAL CORE MANAGERS =====
            var coreGo = new GameObject("SurvivalCoreManagers");
            coreGo.AddComponent<PlayerStatsManager>();
            coreGo.AddComponent<DayCycleManager>();

            // ===== 3. HUD CANVAS, SURVIVAL HUD, EXPLORATION KIT & MODALS =====
            var canvas = UiFactory.CreateRootCanvas("DormStreetHudCanvas", out _);
            canvas.sortingOrder = 30000;

            // Base Student Card & Pause/Menu top-right buttons
            Chapter1SceneBuilder.BuildStudentAndObjectiveHud(canvas.transform, catalog, displayBold, bodyBold,
                woodBtnNormalSp, greenBtnSp, sectionBoxSp,
                out var hudComponent, out var objTitleTxt, out var objDetailTxt, out var pauseHudBtn);

            // Attach A2 Survival HUD + DayCycle Lighting + Overthinking VFX!
            SurvivalHudBuilder.BuildSurvivalOverlayKit(canvas, explorer, cam, out var survivalHud, out _, out _);

            ExplorationUiBuilder.BuildExplorationUiKit(canvas, explorer, out var memCatalog, out var journalBtn, out var journalUi,
                out var dialogueRunner, out var detector, -348f);
            hudComponent.Wire(catalog, hudComponent.StudentTitleText, hudComponent.StudentDetailText,
                null, Chapter1SceneBuilder.FindChildButton(canvas.transform, "BtnSaveAndMenu"), objDetailTxt, journalBtn, journalUi);

            var phoneUi = Chapter1SceneBuilder.BuildPhoneOverlay(canvas.transform, memCatalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, slotSelectedSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, phoneIconSp);
            var pauseMapUi = Chapter1SceneBuilder.BuildPauseAndMapOverlay(canvas.transform, displayFont, displayBold, bodyBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, slotSelectedSp, woodBtnNormalSp, greenBtnSp);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseHudBtn.onClick, pauseMapUi.OpenPause);
            ExplorationHudLayout.Apply(canvas, hasMinimap: false);

            // Build A3 Cozy Wood Modals: Sleep, VinBus 08, Fridge & Kitchen & unified Location Hub Modal
            BuildSleepModal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, greenBtnSp, out var sleepRoot, out var sleepInfo, out var napBtn, out var morningBtn, out var closeSleepBtn);
            BuildBus08Modal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, out var busRoot, out var busInfo, out var campusBtn, out var campusLbl, out var q7Btn, out var closeBusBtn);
            BuildFridgeModal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, greenBtnSp, out var fridgeRoot, out var fridgeInfo, out var fridgeEatBtn, out var closeFridgeBtn);
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            BuildKitchenModal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                slotNormalSp, slotSelectedSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, roundedSp,
                out var kitchenRoot, out var kitchenInfo, out var kitchenCookHomeBtn, out var kitchenCookNoodleBtn, out var closeKitchenBtn);

            var beaconDiscSp = EnsureQuestBeaconDiscSprite();
            var hubModal = LocationHubModalUI.Create(
                canvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp,
                roundedSp, LoadAllQuestThumbnails());

            var ctrlGo = new GameObject("DormStreetController");
            var ctrl = ctrlGo.AddComponent<DormStreetController>();

            // ===== 4. BUILD WORLD ZONES (EXTERIOR HCMC STREET + INTERIOR DORM P.204) =====
            var quad = Chapter1SceneBuilder.SaveOrUpdateAsset(new Mesh
            {
                name = "DormUnitQuad",
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            }, "Assets/Game/Generated/DormUnitQuad.asset");
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround");

            var nightGlows = new List<GameObject>();
            BuildExteriorHcmcStreet(quad, tiledShader, displayBold, shadowSprite, ctrl, nightGlows, hubModal, beaconDiscSp,
                out var landladyNpc, out var groundBackpackObj, out var groundBoxObj);
            BuildInteriorDormRoomP204(quad, tiledShader, displayBold, shadowSprite, ctrl, nightGlows, hubModal, beaconDiscSp,
                out var roomPlacedBoxObj, out var deskStoredBackpackObj);

            var bpDown = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "backpack-down.png");
            var bpUp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "backpack-up.png");
            var bpSide = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "backpack-side.png");
            var boxDown = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "box-carry-down.png");
            var boxUp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "box-carry-up.png");
            var boxSide = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "box-carry-side.png");
            ctrl.WireLuggageVisuals(groundBackpackObj, groundBoxObj, roomPlacedBoxObj,
                bpDown, bpUp, bpSide, boxDown, boxUp, boxSide);

            ctrl.WireReferences(
                explorer, cam, dialogueRunner, phoneUi, survivalHud, landladyNpc, nightGlows.ToArray(),
                objTitleTxt, objDetailTxt,
                sleepRoot, sleepInfo, napBtn, morningBtn, closeSleepBtn,
                busRoot, busInfo, campusBtn, campusLbl, q7Btn, closeBusBtn,
                null, null, null, null);

            ctrl.WireHomeUtilityReferences(
                deskStoredBackpackObj,
                fridgeRoot, fridgeInfo, fridgeEatBtn, closeFridgeBtn,
                kitchenRoot, kitchenInfo, kitchenCookHomeBtn, kitchenCookNoodleBtn, closeKitchenBtn);

            // ===== 5. WIRE PERSON A & PERSON B MINIGAME HUBS =====
            const string MgArt = "Assets/Game/Art/Minigames/";
            const string Ch2Art = "Assets/Game/Art/Chapter2/";
            var hubGo = new GameObject("PersonAMinigameHub");
            var mgHub = hubGo.AddComponent<PersonAMinigameHub>();
            mgHub.WireReferences(
                ctrl, canvas, catalog,
                displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp, shadowSprite,
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-library-stage.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-ruler-bar.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-pointer.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q2-park-stage.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q2-rhythm-ring.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Chapter1/chalkboard-khtn.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Lecturer/portrait.png"),
                new[]
                {
                    AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-left.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-down.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-up.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-right.png")
                },
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-hit-pad.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q4-laptop-stage.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q4-f5-keycap.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-body.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-wheel.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q7-barricade.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q7-puddle.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q8-balcony-stage.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q8-trash-cart.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q8-trash-bag.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-hand-left.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-hand-right.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-hand-sleeve-left.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-hand-sleeve-right.png"));

            string q10StreetPath = MgArt + "q10-street-backdrop.png";
            string q10KumquatPath = MgArt + "q10-kumquat-tea.png";
            string q10SunflowerPath = MgArt + "q10-sunflower-seeds.png";
            EnsureDormHiBitUiSpriteImport(q10StreetPath);
            EnsureDormHiBitUiSpriteImport(q10KumquatPath);
            EnsureDormHiBitUiSpriteImport(q10SunflowerPath);

            var hubBGo = new GameObject("PersonBMinigameHub");
            var mgHubB = hubBGo.AddComponent<PersonBMinigameHub>();
            mgHubB.WireReferences(
                canvas, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp,
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q6-rice-tray.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q10-iced-tea.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-coffee-phin.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q12-motorbike-topdown.png"),
                new[]
                {
                    AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "ing-peach-tea.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "ing-fresh-milk.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "ing-ice-cubes.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "ing-mint-leaf.png")
                },
                catalog,
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "bus-shelter-hcmc.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-08-hcmc.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "saigon-drink-cart.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "saigon-cafe-table.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "dorm-building-hcmc.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "tile-sidewalk-hcmc-32bit.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-coffee-stage.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-coffee-bag.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-ice-bucket.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-milk-can.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-kettle-pour.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-glass-cup.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-phin-top.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(q10StreetPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(q10KumquatPath),
                AssetDatabase.LoadAssetAtPath<Sprite>(q10SunflowerPath),
                slotNormalSp,
                slotSelectedSp,
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Campus/Vehicles/thinking-bubble-32bit.png"));

            GachaSceneSetupTools.EnsureDormMachineInActiveScene();

            // Attach reusable Xanh SM pickup & sunset cutscene for Homecoming (Right -> Left in front of Dorm P.204!)
            var dormWorldRoot = GameObject.Find("Zone_Exterior_HcmcDormStreet")?.transform;
            var xanhSmDormCtrl = XanhSmSystemBuilder.AttachXanhSmSystem(
                dormWorldRoot != null ? dormWorldRoot : canvas.transform.parent,
                canvas.transform, cam, explorer, phoneUi, catalog,
                displayBold, bodyFont, bodyBold, shadowSprite,
                XanhSmRideMode.DormToBusTerminal, GameIds.SCENE_BUS_TERMINAL,
                zoneMinX: 11.5f, zoneMaxX: 21.5f, zoneMinY: -3.2f, zoneMaxY: 2.2f,
                spawnX: 26.5f, stopX: 16.2f, roadY: -4.35f,
                bubblePrompt: "Xong vali rồi! Mở điện thoại [P]\nđặt Xanh SM ra Bến xe thôi!");
            // Note: eligibility dynamically checked in XanhSmPickupController via slot.isReadyToGoHome

            detector.RefreshRegistry();

            StoryOnboardingBuilder.AttachDormStreet(ctrl, phoneUi, explorer, cam, displayBold);

            EditorSceneManager.SaveScene(scene, DormStreetScenePath);
            MainMenuSceneBuilder.RegisterAllBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("DORM_STREET_SCENE_BUILD_OK: " + DormStreetScenePath);
        }

        // ==================== ZONE A: EXTERIOR HCMC / THU DUC DORM STREET ====================

        static void BuildExteriorHcmcStreet(Mesh quad, Shader tiledShader, TMP_FontAsset displayBold,
            Sprite shadowSprite, DormStreetController ctrl, List<GameObject> nightGlows,
            LocationHubModalUI hubModal, Sprite beaconDiscSp,
            out NpcInteractable landladyNpc, out GameObject groundBackpackObj, out GameObject groundBoxObj)
        {
            var root = new GameObject("Zone_Exterior_HcmcDormStreet").transform;

            // Background lush dimmed tree backdrop behind rooftop skyline (no harsh bare lawn strip)
            Chapter1SceneBuilder.PlaceTiled(root, "Dorm_GrassTop", new Vector2(0f, 6.4f), new Vector2(64f, 9.6f),
                "Assets/Game/Art/Ground/grass.png", new Vector2(16f, 2.4f), new Color(0.76f, 0.85f, 0.74f, 1f), -9000, quad, tiledShader);
            // Authentic Vietnamese Red Terrazzo Sidewalk flush to shophouses + Concrete Curb Trim + Dark Urban Asphalt Road
            Chapter1SceneBuilder.PlaceTiled(root, "Dorm_SidewalkHcmc", new Vector2(0f, -0.45f), new Vector2(64f, 5.1f),
                DormArt + "tile-sidewalk-red-vn.png", new Vector2(32f, 2.55f), Color.white, -8800, quad, tiledShader);
            Chapter1SceneBuilder.PlaceTiled(root, "Dorm_SidewalkCurbSouth", new Vector2(0f, -3.04f), new Vector2(64f, 0.44f),
                DormArt + "tile-curb-concrete-vn.png", new Vector2(22f, 1f), Color.white, -8750, quad, tiledShader);
            // Dark charcoal Vietnamese urban asphalt + clean lane markings
            Chapter1SceneBuilder.PlaceTiled(root, "Dorm_AsphaltRoad", new Vector2(0f, -6.28f), new Vector2(64f, 6.2f),
                DormArt + "tile-asphalt-dark-vn.png", new Vector2(32f, 3.1f), Color.white, -8950, quad, tiledShader);
            for (float dx = -26f; dx <= 26f; dx += 4.2f)
            {
                Chapter1SceneBuilder.PlaceSolidQuad(root, $"Dorm_RoadDash_{dx:0}", new Vector2(dx, -6.1f), new Vector2(2.0f, 0.16f),
                    new Color(0.95f, 0.92f, 0.80f, 0.85f), -8700, quad);
            }

            // 1. TWO SEPARATE LUGGAGE PROPS NEAR SPAWN (Balo + Thùng xốp — Bến xe Miền Đông removed per user request)
            groundBackpackObj = Chapter1SceneBuilder.PlaceCampusProp(root, "Prop_StudentBackpack", DormArt + "prop-student-backpack.png",
                new Vector3(-19.8f, -0.45f, 0f), 1.0f, true, new Vector2(0.8f, 0.55f), new Vector2(0f, 0.3f));
            groundBackpackObj.AddComponent<PickupBackpackInteractable>().Configure(ctrl);

            groundBoxObj = Chapter1SceneBuilder.PlaceCampusProp(root, "Prop_StyrofoamBox", DormArt + "prop-styrofoam-box.png",
                new Vector3(-17.4f, -0.45f, 0f), 1.0f, true, new Vector2(0.9f, 0.55f), new Vector2(0f, 0.3f));
            groundBoxObj.AddComponent<PickupStyrofoamBoxInteractable>().Configure(ctrl);

            // West Shophouse Row (Photocopy / Tap Hoa / Residential House) flush behind the two Bus Shelters
            EnsureDormShophouseImporter(DormArt + "dorm-shophouse-west.png");
            Chapter1SceneBuilder.PlaceCampusProp(root, "DormShophouseWest", DormArt + "dorm-shophouse-west.png",
                new Vector3(-10.0f, 1.80f, 0f), 1.42f, true, new Vector2(10.8f, 1.4f), new Vector2(0f, 0.9f));

            // 2. TWO HORIZONTAL BUS SHELTERS ON SIDEWALK + TWO HORIZONTAL ELECTRIC VINBUS ON ASPHALT ROAD!
            var shelter1 = Chapter1SceneBuilder.PlaceCampusProp(root, "BusShelter_08_West", DormArt + "bus-shelter-hcmc.png",
                new Vector3(-13.8f, 0.72f, 0f), 1.32f, true, new Vector2(3.8f, 1.15f), new Vector2(0f, 0.75f));
            shelter1.AddComponent<BusStop08Interactable>().Configure(ctrl);
            shelter1.AddComponent<WorldQuestBeacon>().Configure(
                new[] { GameIds.RQ_07 }, new Vector3(0f, 2.05f, -0.05f), displayBold, beaconDiscSp);

            var shelter2 = Chapter1SceneBuilder.PlaceCampusProp(root, "BusShelter_08_East", DormArt + "bus-shelter-hcmc.png",
                new Vector3(-5.8f, 0.72f, 0f), 1.32f, true, new Vector2(3.8f, 1.15f), new Vector2(0f, 0.75f));
            shelter2.AddComponent<BusStop08Interactable>().Configure(ctrl);
            CreateWorldLabel(root, "Label_Bus08", "TRẠM VINBUS ĐIỆN 08 → KHTN", displayBold, new Vector3(-9.8f, 8.65f, 0f));

            // Yellow painted BUS STOP bay box markings on the asphalt lane in front of both shelters!
            BuildBusStopRoadBay(root, "BusBay_West", -13.8f, -4.15f, 6.4f, 1.85f, quad);
            BuildBusStopRoadBay(root, "BusBay_East", -5.8f, -4.15f, 6.4f, 1.85f, quad);

            // 2 Modular Animated Electric VinBus vehicles (carved wheel-well chassis + 2 spinning 5-spoke wheels + sliding open door + headlights/brake/turn lights!)
            BuildAnimatedVinBus(root, "VinBus_Electric_1", new Vector3(-13.8f, -4.85f, 0f), 1.48f,
                hasCollider: true, isPatrolBus: false, stopX: -13.8f, shadowSprite);
            BuildAnimatedVinBus(root, "VinBus_Electric_2", new Vector3(-18.5f, -6.45f, 0f), 1.48f,
                hasCollider: false, isPatrolBus: true, stopX: -5.8f, shadowSprite);

            // 3. COZY SAIGON DRINK STALL CORNER + 2-TAB HUB (RQ-10 Cutscene + Shop, preserving HUB_DORM_DRINK_STALL & beacons)
            const string CafeArt = "Assets/Game/Resources/Minigames/SidewalkCafe/";
            // Authentic 3-shophouse Saigon street facade directly behind the sidewalk drink corner (matches RQ-10 cutscene backdrop!)
            EnsureDormShophouseImporter(DormArt + "dorm-shophouse-row.png");
            Chapter1SceneBuilder.PlaceCampusProp(root, "DormShophouseRow", DormArt + "dorm-shophouse-row.png",
                new Vector3(3.8f, 1.80f, 0f), 1.42f, true, new Vector2(10.8f, 1.4f), new Vector2(0f, 0.9f));

            var drinkCart = Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonDrinkCart_Horiz", CafeArt + "cafe-cart.png",
                new Vector3(3.6f, 0.85f, 0f), 0.86f, true, new Vector2(2.75f, 1.15f), new Vector2(0f, 0.60f));
            var drinkBeacon = drinkCart.AddComponent<WorldQuestBeacon>();
            drinkBeacon.Configure(new[] { GameIds.RQ_10 }, new Vector3(0f, 3.60f, -0.05f), displayBold, beaconDiscSp);
            drinkCart.AddComponent<LocationHubInteractable>().Configure(
                "HUB_DORM_DRINK_STALL",
                "Quán Nước Vỉa Hè",
                "Ngồi hóng gió uống trà đá hồi Tinh thần hoặc nhận việc phụ quán",
                new[] { GameIds.RQ_10 },
                new[]
                {
                    new LocationShopItemSpec
                    {
                        itemId = "ITEM_TRADA",
                        itemName = "Trà đá vỉa hè",
                        effectSummary = "+25 Tinh thần · Giải nhiệt tức thì",
                        priceCoins = 10,
                        restoreStamina = 0f,
                        restoreSanity = 25f,
                        icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q10-iced-tea.png")
                    },
                    new LocationShopItemSpec
                    {
                        itemId = "ITEM_CAPHESUA",
                        itemName = "Cà phê sữa đá",
                        effectSummary = "+20 Thể lực · +20 Tinh thần",
                        priceCoins = 15,
                        restoreStamina = 20f,
                        restoreSanity = 20f,
                        icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Minigames/q11-coffee-phin.png")
                    },
                    new LocationShopItemSpec
                    {
                        itemId = "ITEM_TRASUA",
                        itemName = "Trà sữa trân châu",
                        effectSummary = "+35 Thể lực · +30 Tinh thần",
                        priceCoins = 25,
                        restoreStamina = 35f,
                        restoreSanity = 30f,
                        icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Chapter2/cup-milk-tea-ice.png")
                    }
                },
                hubModal, drinkBeacon);
            CreateWorldLabel(root, "Label_DrinkKiosk", "QUÁN NƯỚC VỈA HÈ", displayBold, new Vector3(3.8f, 8.65f, 0f));

            // Cozy sidewalk cafe props: friendly stall owner + 2 low plastic tables with 4 red stools + bamboo Edison light stands
            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeOwner", CafeArt + "cafe-owner.png",
                new Vector3(5.35f, 0.78f, 0f), 0.74f, false, Vector2.zero, Vector2.zero);

            var standL = Chapter1SceneBuilder.PlaceCampusProp(root, "CafeStringLight_Left", DormArt + "dorm-stringlight-stand.png",
                new Vector3(0.45f, 1.48f, 0f), 0.78f, false, Vector2.zero, Vector2.zero);
            var standR = Chapter1SceneBuilder.PlaceCampusProp(root, "CafeStringLight_Right", DormArt + "dorm-stringlight-stand.png",
                new Vector3(7.15f, 1.48f, 0f), 0.78f, false, Vector2.zero, Vector2.zero);
            var standRSr = standR.GetComponentInChildren<SpriteRenderer>();
            if (standRSr != null) standRSr.flipX = true;
            nightGlows.Add(CreateNightGlowHalo(root, "CafeStandGlow_L", new Vector3(1.1f, 3.0f, 0f), 3.4f, shadowSprite));
            nightGlows.Add(CreateNightGlowHalo(root, "CafeStandGlow_R", new Vector3(6.5f, 3.0f, 0f), 3.4f, shadowSprite));

            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeTable_Left", CafeArt + "cafe-table.png",
                new Vector3(1.15f, -0.45f, 0f), 0.60f, true, new Vector2(1.45f, 0.80f), new Vector2(0f, 0.45f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeStool_L1", CafeArt + "cafe-stool.png",
                new Vector3(0.05f, -0.35f, 0f), 0.56f, false, Vector2.zero, Vector2.zero);
            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeStool_L2", CafeArt + "cafe-stool.png",
                new Vector3(2.25f, -0.35f, 0f), 0.56f, false, Vector2.zero, Vector2.zero);

            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeTable_Right", CafeArt + "cafe-table.png",
                new Vector3(6.35f, -0.45f, 0f), 0.60f, true, new Vector2(1.45f, 0.80f), new Vector2(0f, 0.45f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeStool_R1", CafeArt + "cafe-stool.png",
                new Vector3(5.25f, -0.35f, 0f), 0.56f, false, Vector2.zero, Vector2.zero);
            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeStool_R2", CafeArt + "cafe-stool.png",
                new Vector3(7.45f, -0.35f, 0f), 0.56f, false, Vector2.zero, Vector2.zero);

            nightGlows.Add(CreateNightGlowHalo(root, "DrinkCornerLampGlow", new Vector3(3.6f, 2.0f, 0f), 4.2f, shadowSprite));

            // 4. DÃY PHÒNG TRỌ THỦ ĐỨC 2 TẦNG (East: x = +16.8, flush on red terrazzo sidewalk)
            Chapter1SceneBuilder.PlaceCampusProp(root, "DormBuilding_ThuDuc", DormArt + "dorm-building-hcmc.png",
                new Vector3(16.8f, 1.75f, 0f), 1.50f, true, new Vector2(5.2f, 2.2f), new Vector2(0f, 1.6f));
            CreateWorldLabel(root, "Label_DormBuilding", "DÃY PHÒNG TRỌ P.204", displayBold, new Vector3(16.8f, 8.65f, 0f));

            // Welcome doormat & clickable trigger portal into Personal Dorm Room P.204
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormExt_EntranceMat", new Vector2(16.5f, 1.72f), new Vector2(2.0f, 0.55f),
                new Color(0.76f, 0.50f, 0.24f, 0.92f), -8680, quad);
            var dormDoor = new GameObject("Portal_EnterDormP204");
            dormDoor.transform.SetParent(root, false);
            dormDoor.transform.position = new Vector3(16.5f, 1.65f, 0f);
            var doorCol = dormDoor.AddComponent<BoxCollider2D>();
            doorCol.isTrigger = true;
            doorCol.size = new Vector2(2.4f, 2.4f);
            doorCol.offset = new Vector2(0f, 0.45f);
            dormDoor.AddComponent<DormDoorPortalInteractable>().Configure(
                "PORTAL_ENTER_DORM", "Vào Phòng Trọ Cá Nhân P.204",
                DormStreetZone.DormRoomInterior, needsUnlock: true, ctrl);

            // NPC Cô Chủ Trọ standing warmly by the dorm entrance
            landladyNpc = ExplorationUiBuilder.SpawnNpc("NPC_Landlady", "NPC-LANDLADY", "Cô Chủ Trọ",
                "Trò chuyện với Cô Chủ Trọ", "Content/Dialogues/dorm_landlady_unlock",
                new Vector3(13.2f, 0.55f, 0f), "Assets/Game/Art/NPC/Landlady", shadowSprite);
            landladyNpc.transform.SetParent(root, true);

            // Trash Bin & Streetlamp at dorm alley (target for Q8!)
            Chapter1SceneBuilder.PlaceCampusProp(root, "TrashBinAndLamp_Alley", DormArt + "trash-bin-lamp-hcmc.png",
                new Vector3(22.0f, 0.45f, 0f), 1.15f, true, new Vector2(1.1f, 0.7f), new Vector2(0f, 0.35f));

            // 5. SIDEWALK TREE PITS + STREET TREES + SAIGON URBAN PROPS
            float[] treeXs = { -22.8f, -16.8f, -3.05f, 10.6f, 23.8f };
            foreach (float tx in treeXs)
            {
                var pitGo = Chapter1SceneBuilder.PlaceCampusProp(root, $"DormTreePit_{tx:0.#}", DormArt + "dorm-tree-pit.png",
                    new Vector3(tx, 0.72f, 0f), 0.92f, false, Vector2.zero, Vector2.zero);
                var pitSr = pitGo.GetComponentInChildren<SpriteRenderer>();
                if (pitSr != null) pitSr.sortingOrder = -8720;

                Chapter1SceneBuilder.PlaceCampusProp(root, $"StreetTree_{tx:0.#}", "Assets/CampusPrototype/Art/cay-tan-rong-v1.png",
                    new Vector3(tx, 1.38f, 0f), 0.80f, true, new Vector2(0.75f, 0.50f), new Vector2(0f, 0.25f));
            }

            // Parked classic white Honda Cub scooters along the sidewalk (1 by Tap Hoa, 1 by Dorm entrance)
            Chapter1SceneBuilder.PlaceCampusProp(root, "ParkedCub_West", DormArt + "dorm-parked-cub.png",
                new Vector3(-9.8f, 1.05f, 0f), 0.85f, true, new Vector2(1.5f, 0.5f), new Vector2(0f, 0.4f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "ParkedCub_East", DormArt + "dorm-parked-cub.png",
                new Vector3(19.6f, 1.05f, 0f), 0.85f, true, new Vector2(1.5f, 0.5f), new Vector2(0f, 0.4f));

            // Green Saigon public trash bin near east bus shelter
            Chapter1SceneBuilder.PlaceCampusProp(root, "SidewalkTrashBin_Mid", DormArt + "dorm-trash-bin.png",
                new Vector3(-1.9f, 0.95f, 0f), 0.78f, true, new Vector2(0.6f, 0.4f), new Vector2(0f, 0.25f));

            // Tall Saigon concrete streetlamps along the southern curb + warm night halos (avoid double-lamp at 22.0)
            float[] lampXs = { -21.5f, -3.05f, 10.6f, 25.0f };
            foreach (float lx in lampXs)
            {
                Chapter1SceneBuilder.PlaceCampusProp(root, $"DormStreetlamp_{lx:0.#}", DormArt + "dorm-streetlamp.png",
                    new Vector3(lx, -2.75f, 0f), 0.95f, true, new Vector2(0.35f, 0.25f), new Vector2(0f, 0.2f));
                nightGlows.Add(CreateNightGlowHalo(root, $"NightLampGlow_{lx:0.#}", new Vector3(lx + 0.65f, 0.65f, 0f), 4.4f, shadowSprite));
            }

            // Striped sidewalk bollards framing the concrete curb
            float[] bollardXs = { -17.8f, -1.9f, 13.8f, 19.4f };
            foreach (float bx in bollardXs)
            {
                Chapter1SceneBuilder.PlaceCampusProp(root, $"CurbBollard_{bx:0.#}", DormArt + "dorm-bollard.png",
                    new Vector3(bx, -2.72f, 0f), 0.72f, true, new Vector2(0.28f, 0.25f), new Vector2(0f, 0.15f));
            }

            // Walkable street boundaries
            Chapter1SceneBuilder.CreateBoundaryBox(root, "StreetBoundNorth", new Vector2(0f, 2.35f), new Vector2(60f, 0.6f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "StreetBoundSouth", new Vector2(0f, -3.5f), new Vector2(60f, 0.6f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "StreetBoundWest", new Vector2(-26.5f, -0.5f), new Vector2(0.8f, 10f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "StreetBoundEast", new Vector2(26.5f, -0.5f), new Vector2(0.8f, 10f));
        }

        // ==================== ZONE B: PERSONAL DORM ROOM P.204 (INTERIOR) ====================

        static void BuildInteriorDormRoomP204(Mesh quad, Shader tiledShader, TMP_FontAsset displayBold,
            Sprite shadowSprite, DormStreetController ctrl, List<GameObject> nightGlows,
            LocationHubModalUI hubModal, Sprite beaconDiscSp,
            out GameObject roomPlacedBoxObj, out GameObject deskStoredBackpackObj)
        {
            const float cx = 120f;
            var root = new GameObject("Zone_Interior_DormRoomP204").transform;

            // Dark indoor border surround (zero empty green void)
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_DarkSurround", new Vector2(cx, 0f), new Vector2(40f, 26f),
                new Color(0.11f, 0.085f, 0.068f, 1f), -5100, quad);
            // Authentic Vietnamese Gạch Bông ceramic tile floor (warm darkened vintage tone)
            Chapter1SceneBuilder.PlaceTiled(root, "DormInt_GachBongFloor", new Vector2(cx, -0.4f), new Vector2(13.5f, 8.2f),
                DormArt + "tile-dorm-gachbong-32bit.png", new Vector2(13.5f, 8.2f), Color.white, -4500, quad, tiledShader);
            // Soft ambient wall-cast shadows onto floor edges (North, West, East) for genuine RPG room depth
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_NorthFloorShadow", new Vector2(cx, 3.45f), new Vector2(13.5f, 0.52f),
                new Color(0.14f, 0.09f, 0.06f, 0.30f), -4480, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_WestFloorShadow", new Vector2(cx - 6.55f, -0.4f), new Vector2(0.42f, 8.2f),
                new Color(0.14f, 0.09f, 0.06f, 0.24f), -4480, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_EastFloorShadow", new Vector2(cx + 6.55f, -0.4f), new Vector2(0.42f, 8.2f),
                new Color(0.14f, 0.09f, 0.06f, 0.24f), -4480, quad);

            // Architectural 4-wall framing matching approved mockup
            // North cream + wooden wainscoting wall
            Chapter1SceneBuilder.PlaceTiled(root, "DormInt_NorthWall", new Vector2(cx, 4.1f), new Vector2(13.5f, 2.4f),
                "Assets/Game/Art/Chapter2/tile-wall-club-32bit.png", new Vector2(13.5f, 1.0f), new Color(0.95f, 0.91f, 0.85f, 1f), -4300, quad, tiledShader);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_NorthBaseboard", new Vector2(cx, 3.68f), new Vector2(13.5f, 0.14f),
                new Color(0.36f, 0.24f, 0.15f, 1f), -4260, quad);
            // Top, Left, Right, and South dark wood wall caps
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_TrimTop", new Vector2(cx, 5.45f), new Vector2(14.5f, 0.40f),
                new Color(0.28f, 0.18f, 0.12f, 1f), -4200, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_LeftWallTrim", new Vector2(cx - 7.00f, 0.45f), new Vector2(0.50f, 10.3f),
                new Color(0.30f, 0.20f, 0.13f, 1f), -4200, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_RightWallTrim", new Vector2(cx + 7.00f, 0.45f), new Vector2(0.50f, 10.3f),
                new Color(0.30f, 0.20f, 0.13f, 1f), -4200, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_SouthWallLeft", new Vector2(cx - 4.15f, -4.65f), new Vector2(6.2f, 0.45f),
                new Color(0.28f, 0.18f, 0.12f, 1f), -4200, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_SouthWallRight", new Vector2(cx + 4.15f, -4.65f), new Vector2(6.2f, 0.45f),
                new Color(0.28f, 0.18f, 0.12f, 1f), -4200, quad);

            // 1. Bed & Bedside Lamp (Left — strictly orthogonal front view, Save Point + Sleep Modal)
            var bed = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_Bed_SavePoint", DormArt + "dorm-bed-lamp.png",
                new Vector3(cx - 4.75f, 0.65f, 0f), 1.18f, true, new Vector2(2.6f, 1.8f), new Vector2(0f, 1.0f));
            bed.AddComponent<DormBedInteractable>().Configure(ctrl);
            AttachPropContactShadow(bed.transform, shadowSprite, new Vector3(0.05f, 0.14f, 0f), new Vector3(2.55f, 0.88f, 1f), -4420);

            // Warm night bedside glow
            nightGlows.Add(CreateNightGlowHalo(root, "DormBedNightGlow", new Vector3(cx - 5.65f, 2.05f, 0f), 3.6f, shadowSprite));

            // 2. Senko Grey-Cream Electric Fan standing cleanly between Bed and Study Desk!
            var fan = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_SenkoFan", DormArt + "dorm-senko-fan.png",
                new Vector3(cx - 2.40f, 2.05f, 0f), 0.96f, true, new Vector2(0.7f, 0.55f), new Vector2(0f, 0.3f));
            AttachPropContactShadow(fan.transform, shadowSprite, new Vector3(0f, 0.08f, 0f), new Vector3(0.95f, 0.38f, 1f), -4420);

            // 3. Study Desk with Open Black Laptop + Stored Backpack spot + Hometown Food Box drop spot
            var desk = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_StudyDesk_BlackLaptop", DormArt + "dorm-desk-laptop.png",
                new Vector3(cx - 0.10f, 1.80f, 0f), 1.18f, true, new Vector2(2.15f, 1.0f), new Vector2(0f, 0.55f));
            AttachPropContactShadow(desk.transform, shadowSprite, new Vector3(0f, 0.10f, 0f), new Vector3(2.30f, 0.62f, 1f), -4420);
            desk.AddComponent<DormDeskInteractable>().Configure(ctrl);

            deskStoredBackpackObj = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_StoredBackpack", DormArt + "prop-student-backpack.png",
                new Vector3(cx - 1.38f, 1.55f, 0f), 0.85f, false, Vector2.zero, Vector2.zero);
            AttachPropContactShadow(deskStoredBackpackObj.transform, shadowSprite, new Vector3(0f, 0.05f, 0f), new Vector3(0.75f, 0.30f, 1f), -4420);
            deskStoredBackpackObj.SetActive(false);

            roomPlacedBoxObj = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_HometownStyrofoamBox", DormArt + "prop-styrofoam-box.png",
                new Vector3(cx + 1.85f, 1.95f, 0f), 0.92f, true, new Vector2(0.95f, 0.55f), new Vector2(0f, 0.3f));
            AttachPropContactShadow(roomPlacedBoxObj.transform, shadowSprite, new Vector3(0f, 0.08f, 0f), new Vector3(1.05f, 0.42f, 1f), -4420);
            roomPlacedBoxObj.SetActive(false);

            var dropBoxSpot = new GameObject("Trigger_PlaceBoxInDorm");
            dropBoxSpot.transform.SetParent(root, false);
            dropBoxSpot.transform.position = new Vector3(cx + 1.85f, 1.45f, 0f);
            var dropCol = dropBoxSpot.AddComponent<BoxCollider2D>();
            dropCol.isTrigger = true;
            dropCol.size = new Vector2(1.6f, 1.2f);
            dropBoxSpot.AddComponent<PlaceBoxInDormInteractable>().Configure(ctrl);

            // 4. Strictly Orthogonal Sliding Glass Balcony Door with Tied Trash Bag (flush on North Wall Top-Right -> Q8!)
            var balcony = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_BalconyDoor_Q8", DormArt + "dorm-balcony-door.png",
                new Vector3(cx + 4.45f, 2.75f, 0f), 0.98f, false, Vector2.zero, Vector2.zero);
            balcony.GetComponent<SpriteRenderer>().sortingOrder = -4050;
            var balconyTrigger = new GameObject("Trigger_Balcony_Q8");
            balconyTrigger.transform.SetParent(root, false);
            balconyTrigger.transform.position = new Vector3(cx + 4.45f, 2.25f, 0f);
            var balCol = balconyTrigger.AddComponent<BoxCollider2D>();
            balCol.isTrigger = true;
            balCol.size = new Vector2(1.8f, 1.5f);
            balCol.offset = new Vector2(0f, 0.25f);
            balconyTrigger.AddComponent<BalconyTrashInteractable>().Configure(ctrl);
            balconyTrigger.AddComponent<WorldQuestBeacon>().Configure(
                new[] { GameIds.RQ_08 }, new Vector3(0f, 1.45f, -0.05f), displayBold, beaconDiscSp);

            // 5. Mini Student Fridge flush against the RIGHT WALL facing the bed! (stores hometown food box + cold snacks)
            var fridge = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_MiniFridge_RightWall", DormArt + "dorm-mini-fridge.png",
                new Vector3(cx + 5.80f, -0.15f, 0f), 1.12f, true, new Vector2(1.1f, 0.95f), new Vector2(0f, 0.55f));
            AttachPropContactShadow(fridge.transform, shadowSprite, new Vector3(-0.06f, 0.10f, 0f), new Vector3(1.32f, 0.52f, 1f), -4420);
            fridge.AddComponent<DormFridgeInteractable>().Configure(ctrl);

            // 5b. Mini Kitchen Counter (Khu bếp mini P.204) in South-West corner
            EnsureDormHiBitSpriteImport(DormArt + "dorm-kitchen-corner.png");
            var kitchen = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_KitchenCorner", DormArt + "dorm-kitchen-corner.png",
                new Vector3(cx - 5.45f, -2.85f, 0f), 1.15f, true, new Vector2(1.55f, 0.95f), new Vector2(0f, 0.48f));
            AttachPropContactShadow(kitchen.transform, shadowSprite, new Vector3(0f, 0.08f, 0f), new Vector3(1.65f, 0.50f, 1f), -4420);
            kitchen.AddComponent<DormKitchenInteractable>().Configure(ctrl);

            // 6. Mini Coffee Corner below Fridge on right wall (Q11 Hub!)
            var coffee = Chapter1SceneBuilder.PlaceCampusProp(root, "Dorm_CoffeeCorner_Q11", DormArt + "dorm-coffee-corner.png",
                new Vector3(cx + 5.65f, -2.90f, 0f), 1.10f, true, new Vector2(1.15f, 0.85f), new Vector2(0f, 0.45f));
            AttachPropContactShadow(coffee.transform, shadowSprite, new Vector3(0f, 0.08f, 0f), new Vector3(1.28f, 0.48f, 1f), -4420);
            var coffeeBeacon = coffee.AddComponent<WorldQuestBeacon>();
            coffeeBeacon.Configure(new[] { GameIds.RQ_11 }, new Vector3(0f, 1.35f, -0.05f), displayBold, beaconDiscSp);
            coffee.AddComponent<LocationHubInteractable>().Configure(
                "HUB_DORM_COFFEE_CORNER",
                "Góc Pha Chế Cà Phê Trọ",
                "Nhận đơn pha chế đồ uống giao cho bạn cùng khu trọ kiếm thêm Xu",
                new[] { GameIds.RQ_11 },
                Array.Empty<LocationShopItemSpec>(),
                hubModal, coffeeBeacon);

            CreateWorldLabel(root, "Label_DormRoom", "PHÒNG TRỌ CÁ NHÂN P.204", displayBold, new Vector3(cx, 5.10f, 0f));

            // Exit door back to Exterior Dorm Street
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormInt_ExitMat", new Vector2(cx, -4.15f), new Vector2(2.4f, 0.6f),
                new Color(0.54f, 0.34f, 0.22f, 1f), -4450, quad);
            var exitDoor = new GameObject("Portal_ExitDormP204");
            exitDoor.transform.SetParent(root, false);
            exitDoor.transform.position = new Vector3(cx, -3.95f, 0f);
            var exitCol = exitDoor.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = new Vector2(2.4f, 1.4f);
            exitDoor.AddComponent<DormDoorPortalInteractable>().Configure(
                "PORTAL_EXIT_DORM", "Ra lại Xóm Trọ",
                DormStreetZone.ExteriorStreet, needsUnlock: false, ctrl);

            // Interior room boundaries
            Chapter1SceneBuilder.CreateBoundaryBox(root, "DormWallNorth", new Vector2(cx, 2.95f), new Vector2(14.2f, 0.6f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "DormWallSouth", new Vector2(cx, -4.65f), new Vector2(14.2f, 0.6f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "DormWallWest", new Vector2(cx - 6.85f, -0.4f), new Vector2(0.6f, 9.0f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "DormWallEast", new Vector2(cx + 6.85f, -0.4f), new Vector2(0.6f, 9.0f));
        }

        // ==================== COZY WOOD MODALS (SLEEP, VINBUS 08, PRACTICE BOARD) ====================

        static void BuildSleepModal(Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            out GameObject modalRoot, out TextMeshProUGUI infoText, out Button napBtn, out Button morningBtn, out Button closeBtn)
        {
            var dim = UiFactory.CreatePanel("SleepModalOverlay", canvasRoot, new Color(0.06f, 0.05f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var inner = CozyFrameBuilder.Modal(dim.transform, "SleepCard", "Nghỉ ngơi", 560f, displayBold, bodyFont, out infoText);
            napBtn = CozyFrameBuilder.Choice(inner, "BtnNapShift", "Chợp mắt · +50 Thể lực, +15 Tinh thần", bodyBold, false, out _);
            morningBtn = CozyFrameBuilder.Choice(inner, "BtnSleepMorning", "Ngủ tới sáng · Hồi đầy, +40 Tinh thần", bodyBold, true, out _);
            closeBtn = CozyFrameBuilder.Close(inner, "BtnCloseSleep", bodyBold);

            modalRoot = dim.gameObject;
            modalRoot.SetActive(false);
        }

        static void BuildBus08Modal(Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite woodSelSp, Sprite greenBtnSp,
            out GameObject modalRoot, out TextMeshProUGUI infoText, out Button campusBtn, out TextMeshProUGUI campusLbl,
            out Button q7Btn, out Button closeBtn)
        {
            var dim = UiFactory.CreatePanel("Bus08ModalOverlay", canvasRoot, new Color(0.06f, 0.05f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var inner = CozyFrameBuilder.Modal(dim.transform, "BusCard", "Trạm VinBus 08", 560f, displayBold, bodyFont, out infoText);
            campusBtn = CozyFrameBuilder.Choice(inner, "BtnRideCampus", "Sang trường KHTN", bodyBold, true, out campusLbl);
            q7Btn = CozyFrameBuilder.Choice(inner, "BtnStartQ7", "Đón chuyến chót · +90 Xu", bodyBold, false, out _);
            closeBtn = CozyFrameBuilder.Close(inner, "BtnCloseBus", bodyBold);

            modalRoot = dim.gameObject;
            modalRoot.SetActive(false);
        }

        static void BuildFridgeModal(Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            out GameObject modalRoot, out TextMeshProUGUI infoText, out Button eatColdBtn, out Button closeBtn)
        {
            BuildHomeUtilityModal("FridgeModalOverlay", "TỦ LẠNH MINI P.204 — ĐỒ ĂN QUÊ NHÀ",
                canvasRoot, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                "Ăn ngay 1 phần đồ quê (+25 Thể lực, +20 Tinh thần)", "BtnFridgeEatCold",
                null, null, "BtnCloseFridge",
                out modalRoot, out infoText, out eatColdBtn, out _, out closeBtn);
        }

        static void BuildKitchenModal(Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite slotNormalSp, Sprite slotSelectedSp,
            Sprite woodBtnSp, Sprite woodSelSp, Sprite greenBtnSp, Sprite roundedSp,
            out GameObject modalRoot, out TextMeshProUGUI infoText,
            out Button cookHomeBtn, out Button cookNoodleBtn, out Button closeBtn)
        {
            infoText = null;

            string homeMealPath = DormArt + "kitchen-home-meal.png";
            string noodleEggPath = DormArt + "kitchen-noodle-egg.png";
            string stoveStagePath = DormArt + "kitchen-stove-stage.png";
            EnsureDormHiBitUiSpriteImport(homeMealPath);
            EnsureDormHiBitUiSpriteImport(noodleEggPath);
            EnsureDormHiBitUiSpriteImport(stoveStagePath);

            var homeMealSp = AssetDatabase.LoadAssetAtPath<Sprite>(homeMealPath);
            var noodleEggSp = AssetDatabase.LoadAssetAtPath<Sprite>(noodleEggPath);
            var stoveStageSp = AssetDatabase.LoadAssetAtPath<Sprite>(stoveStagePath);
            var fridgeIconSp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "dorm-mini-fridge.png");
            var boxIconSp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "prop-styrofoam-box.png");
            var coinIconSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Survival/Icons/icon-coin.png");
            var stamIconSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Survival/Icons/icon-stamina.png");
            var sanIconSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Survival/Icons/icon-sanity.png");

            var dim = UiFactory.CreatePanel("KitchenModalOverlay", canvasRoot, new Color(0.06f, 0.05f, 0.04f, 0.66f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var ui = dim.gameObject.AddComponent<DormKitchenModalUI>();

            var card = UiFactory.CreatePanel("Card", dim.transform, Color.white, modalFrameSp, false, 1.25f);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(860f, 560f);

            var title = UiFactory.CreateText("Title", card.transform, "KHU BẾP MINI P.204 — NẤU ĂN TẠI NHÀ",
                displayBold, 18f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            title.enableAutoSizing = true;
            title.fontSizeMin = 14f;
            title.fontSizeMax = 18.5f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            title.rectTransform.sizeDelta = new Vector2(-390f, 34f);

            closeBtn = UiFactory.CreateCozyButton("BtnCloseKitchen", card.transform, "Đóng (Esc)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14f, 1.4f, true);
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = closeRt.anchorMax = closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-30f, -26f);
            closeRt.sizeDelta = new Vector2(124f, 38f);

            var body = UiFactory.CreateRect("KitchenBody", card.transform);
            UiFactory.StretchFill(body, 36f, 22f, 36f, 144f);

            // 1. Top Resource Pills & Live Stat Preview Bars (54px)
            var topStrip = UiFactory.CreateRect("TopHudStrip", body);
            topStrip.anchorMin = new Vector2(0f, 1f);
            topStrip.anchorMax = new Vector2(1f, 1f);
            topStrip.pivot = new Vector2(0.5f, 1f);
            topStrip.anchoredPosition = Vector2.zero;
            topStrip.sizeDelta = new Vector2(0f, 54f);

            CreateKitchenResourcePill(topStrip, "FridgePill", sectionBoxSp, fridgeIconSp,
                "Tủ lạnh: 5 phần", bodyBold, 0f, 152f, out var fridgeCountText);
            CreateKitchenResourcePill(topStrip, "CoinPill", sectionBoxSp, coinIconSp,
                "115 Xu", bodyBold, 162f, 118f, out var coinsCountText);

            BuildKitchenStatBar(topStrip, "StaminaPreviewBar", stamIconSp, new Color(0.24f, 0.76f, 0.44f, 1f),
                new Color(0.56f, 0.92f, 0.56f, 0.95f), roundedSp, bodyBold, 294f, 240f,
                out var stamFill, out var stamPreview, out var stamValText, out var stamGainBadge);
            BuildKitchenStatBar(topStrip, "SanityPreviewBar", sanIconSp, new Color(0.32f, 0.60f, 0.90f, 1f),
                new Color(0.62f, 0.84f, 0.98f, 0.95f), roundedSp, bodyBold, 548f, 240f,
                out var sanFill, out var sanPreview, out var sanValText, out var sanGainBadge);

            // 2. Main Split Content (348px)
            var split = UiFactory.CreateRect("SplitColumns", body);
            UiFactory.StretchFill(split, 0f, 0f, 0f, 62f);

            // LEFT PANEL: Menu Recipe Cards (width 348px)
            var leftPanel = UiFactory.CreatePanel("MenuColumn", split, Color.white, sectionBoxSp, false, 1.3f);
            leftPanel.rectTransform.anchorMin = new Vector2(0f, 0f);
            leftPanel.rectTransform.anchorMax = new Vector2(0f, 1f);
            leftPanel.rectTransform.pivot = new Vector2(0f, 0.5f);
            leftPanel.rectTransform.anchoredPosition = Vector2.zero;
            leftPanel.rectTransform.sizeDelta = new Vector2(348f, 0f);

            var leftVlg = leftPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            leftVlg.padding = new RectOffset(14, 14, 12, 12);
            leftVlg.spacing = 10f;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;
            leftVlg.childForceExpandHeight = false;

            var menuHeading = UiFactory.CreateText("MenuHeading", leftPanel.transform, "THỰC ĐƠN",
                displayBold, 16f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            menuHeading.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            var homeCardBtn = CreateKitchenRecipeCard(
                "CardRecipeHomeMeal", leftPanel.transform, slotSelectedSp, homeMealSp,
                "Cơm quê nhà", "1 phần tủ lạnh", "+65 TL", "+45 TT",
                displayBold, bodyFont, bodyBold, roundedSp,
                out var homeCardBg, out var homeCostText);

            var noodleCardBtn = CreateKitchenRecipeCard(
                "CardRecipeNoodle", leftPanel.transform, slotNormalSp, noodleEggSp,
                "Mì trứng nhanh", "10 Xu", "+35 TL", "+15 TT",
                displayBold, bodyFont, bodyBold, roundedSp,
                out var noodleCardBg, out var noodleCostText);

            // RIGHT PANEL: Interactive Mini Stove Station (width 426px)
            var rightPanel = UiFactory.CreatePanel("StoveStationColumn", split, Color.white, sectionBoxSp, false, 1.3f);
            rightPanel.rectTransform.anchorMin = new Vector2(1f, 0f);
            rightPanel.rectTransform.anchorMax = new Vector2(1f, 1f);
            rightPanel.rectTransform.pivot = new Vector2(1f, 0.5f);
            rightPanel.rectTransform.anchoredPosition = Vector2.zero;
            rightPanel.rectTransform.sizeDelta = new Vector2(426f, 0f);

            var rightVlg = rightPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            rightVlg.padding = new RectOffset(14, 14, 12, 12);
            rightVlg.spacing = 8f;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandHeight = false;

            // 2a. Diorama Frame (158px)
            var dioramaBorder = UiFactory.CreatePanel("StoveDioramaFrame", rightPanel.transform, new Color(0.42f, 0.25f, 0.13f, 1f), roundedSp, false);
            dioramaBorder.gameObject.AddComponent<LayoutElement>().preferredHeight = 158f;

            var dioramaInner = UiFactory.CreateRect("StoveDioramaInner", dioramaBorder.transform);
            UiFactory.StretchFill(dioramaInner, 5f, 5f, 5f, 5f);
            dioramaInner.gameObject.AddComponent<RectMask2D>();

            var stoveStageImg = UiFactory.CreatePanel("StoveStageArt", dioramaInner, Color.white, stoveStageSp, false);
            UiFactory.StretchFill(stoveStageImg.rectTransform);
            stoveStageImg.type = Image.Type.Simple;
            stoveStageImg.preserveAspect = false;

            var flameGlow = UiFactory.CreatePanel("FlameGlow", stoveStageImg.transform, new Color(1f, 0.62f, 0.18f, 0.26f), roundedSp, false);
            flameGlow.rectTransform.anchorMin = flameGlow.rectTransform.anchorMax = flameGlow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            flameGlow.rectTransform.anchoredPosition = new Vector2(-10f, -26f);
            flameGlow.rectTransform.sizeDelta = new Vector2(90f, 22f);

            var steamRts = new RectTransform[3];
            var steamImgs = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var puff = UiFactory.CreatePanel($"SteamPuff_{i}", stoveStageImg.transform, new Color(1f, 0.99f, 0.94f, 0.28f), roundedSp, false);
                puff.rectTransform.anchorMin = puff.rectTransform.anchorMax = puff.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                puff.rectTransform.anchoredPosition = new Vector2((i - 1) * 14f - 8f, 22f + i * 10f);
                puff.rectTransform.sizeDelta = new Vector2(16f, 10f);
                steamRts[i] = puff.rectTransform;
                steamImgs[i] = puff;
            }

            var stoveTapGo = UiFactory.CreatePanel("BtnStovePotInteract", dioramaInner, new Color(1f, 1f, 1f, 0f), null, true);
            UiFactory.StretchFill(stoveTapGo.rectTransform);
            var stovePotBtn = stoveTapGo.gameObject.AddComponent<Button>();
            stovePotBtn.targetGraphic = stoveTapGo;

            // 2b. Interactive Ingredient & Stir Slots Row (52px)
            var slotsRow = UiFactory.CreateRect("IngredientSlotsRow", rightPanel.transform);
            slotsRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            var slotsHlg = slotsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            slotsHlg.spacing = 10f;
            slotsHlg.childControlWidth = true;
            slotsHlg.childControlHeight = true;
            slotsHlg.childForceExpandWidth = true;
            slotsHlg.childForceExpandHeight = true;

            var stageBg = UiFactory.CreatePanel("BtnStageIngredient", slotsRow, Color.white, slotNormalSp, true, 1.5f);
            stageBg.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.2f;
            var stageBtn = stageBg.gameObject.AddComponent<Button>();
            stageBtn.targetGraphic = stageBg;

            var stageIconRt = UiFactory.CreateRect("IngredientIcon", stageBg.transform);
            stageIconRt.anchorMin = stageIconRt.anchorMax = stageIconRt.pivot = new Vector2(0f, 0.5f);
            stageIconRt.anchoredPosition = new Vector2(10f, 0f);
            stageIconRt.sizeDelta = new Vector2(32f, 32f);
            var stageIcon = stageIconRt.gameObject.AddComponent<Image>();
            stageIcon.sprite = boxIconSp;
            stageIcon.preserveAspect = true;
            stageIcon.raycastTarget = false;

            var stageTxt = UiFactory.CreateText("IngredientLabel", stageBg.transform, "Đồ quê: 1/1",
                bodyBold, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            stageTxt.textWrappingMode = TextWrappingModes.NoWrap;
            stageTxt.enableAutoSizing = true;
            stageTxt.fontSizeMin = 10.5f;
            stageTxt.fontSizeMax = 12.5f;
            UiFactory.StretchFill(stageTxt.rectTransform, 44f, 4f, 38f, 4f);

            var readyBadge = UiFactory.CreatePanel("ReadyCheckBadge", stageBg.transform, new Color(0.20f, 0.65f, 0.34f, 1f), roundedSp, false);
            readyBadge.rectTransform.anchorMin = readyBadge.rectTransform.anchorMax = readyBadge.rectTransform.pivot = new Vector2(1f, 0.5f);
            readyBadge.rectTransform.anchoredPosition = new Vector2(-8f, 0f);
            readyBadge.rectTransform.sizeDelta = new Vector2(26f, 20f);
            var readyTxt = UiFactory.CreateText("Check", readyBadge.transform, "OK", bodyBold, 10.5f, UiTheme.InkOnDark, TextAlignmentOptions.Center, FontStyles.Bold);
            readyTxt.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.StretchFill(readyTxt.rectTransform);
            readyBadge.gameObject.SetActive(false);

            var stirBtn = UiFactory.CreateCozyButton("BtnStirPot", slotsRow, "Bỏ vào & Khuấy",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out var stirLbl, 13f, 1.4f, true);
            stirBtn.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0.85f;

            // 2c. Simmering Progress Bar (26px)
            var simmerTrack = UiFactory.CreatePanel("SimmerBarTrack", rightPanel.transform, new Color(0.45f, 0.28f, 0.14f, 0.92f), roundedSp, false);
            simmerTrack.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            var simmerFill = UiFactory.CreatePanel("SimmerFill", simmerTrack.transform, new Color(0.95f, 0.68f, 0.22f, 1f), roundedSp, false);
            simmerFill.rectTransform.anchorMin = Vector2.zero;
            simmerFill.rectTransform.anchorMax = new Vector2(0.25f, 1f);
            simmerFill.rectTransform.offsetMin = Vector2.zero;
            simmerFill.rectTransform.offsetMax = Vector2.zero;

            var simmerTxt = UiFactory.CreateText("SimmerStatus", simmerTrack.transform, "Sẵn sàng nấu!",
                bodyBold, 12f, UiTheme.InkOnDark, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(simmerTxt.rectTransform, 8f, 2f, 8f, 2f);
            var simmerShadow = simmerTxt.gameObject.AddComponent<Shadow>();
            simmerShadow.effectColor = new Color(0.16f, 0.08f, 0.03f, 0.75f);
            simmerShadow.effectDistance = new Vector2(0f, -1f);

            // 2d. Primary Cook Action Row (44px) — keeps BtnKitchenCookHome & BtnKitchenCookNoodle cleanly wired!
            var cookActionRow = UiFactory.CreateRect("CookActionRow", rightPanel.transform);
            cookActionRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            cookHomeBtn = UiFactory.CreateCozyButton("BtnKitchenCookHome", cookActionRow, "BẬT BẾP NẤU NGAY!",
                displayBold, greenBtnSp, UiTheme.InkOnDark, out var cookHomeLbl, 16f, 1.4f, true);
            UiFactory.StretchFill(cookHomeBtn.GetComponent<RectTransform>());

            cookNoodleBtn = UiFactory.CreateCozyButton("BtnKitchenCookNoodle", cookActionRow, "BẬT BẾP NẤU NGAY!",
                displayBold, greenBtnSp, UiTheme.InkOnDark, out var cookNoodleLbl, 16f, 1.4f, true);
            UiFactory.StretchFill(cookNoodleBtn.GetComponent<RectTransform>());
            cookNoodleBtn.gameObject.SetActive(false);

            ui.WireReferences(
                fridgeCountText, coinsCountText,
                stamFill.rectTransform, stamPreview.rectTransform, stamValText, stamGainBadge,
                sanFill.rectTransform, sanPreview.rectTransform, sanValText, sanGainBadge,
                homeCardBtn, homeCardBg, homeCostText,
                noodleCardBtn, noodleCardBg, noodleCostText,
                stovePotBtn, stoveStageImg.rectTransform, flameGlow, steamRts, steamImgs,
                stageBtn, stageIcon, stageTxt, readyBadge.gameObject,
                stirBtn, stirLbl,
                simmerFill.rectTransform, simmerTxt,
                cookHomeBtn, cookHomeLbl, cookNoodleBtn, cookNoodleLbl,
                slotNormalSp, slotSelectedSp,
                boxIconSp ?? fridgeIconSp, coinIconSp);

            modalRoot = dim.gameObject;
            modalRoot.SetActive(false);
        }

        static RectTransform CreateKitchenResourcePill(
            Transform parent, string name, Sprite boxSp, Sprite iconSp, string initialText,
            TMP_FontAsset font, float xOffset, float width, out TextMeshProUGUI label)
        {
            var pill = UiFactory.CreatePanel(name, parent, Color.white, boxSp, false, 1.4f);
            pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = pill.rectTransform.pivot = new Vector2(0f, 0.5f);
            pill.rectTransform.anchoredPosition = new Vector2(xOffset, 0f);
            pill.rectTransform.sizeDelta = new Vector2(width, 42f);

            var iconRt = UiFactory.CreateRect("Icon", pill.transform);
            iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(9f, 0f);
            iconRt.sizeDelta = new Vector2(22f, 22f);
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = iconSp;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            label = UiFactory.CreateText("Label", pill.transform, initialText, font, 13f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft);
            UiFactory.StretchFill(label.rectTransform, 36f, 4f, 8f, 4f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return pill.rectTransform;
        }

        static void BuildKitchenStatBar(
            Transform parent, string name, Sprite iconSp, Color fillColor, Color previewColor,
            Sprite roundedSp, TMP_FontAsset font, float xOffset, float width,
            out Image fillImg, out Image previewImg, out TextMeshProUGUI valueTxt, out TextMeshProUGUI gainBadgeTxt)
        {
            var row = UiFactory.CreateRect(name, parent);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 0.5f);
            row.anchoredPosition = new Vector2(xOffset, 0f);
            row.sizeDelta = new Vector2(width, 46f);

            var iconRt = UiFactory.CreateRect("Icon", row);
            iconRt.anchorMin = iconRt.anchorMax = iconRt.pivot = new Vector2(0f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -2f);
            iconRt.sizeDelta = new Vector2(20f, 20f);
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.sprite = iconSp;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            valueTxt = UiFactory.CreateText("Value", row, "100/100", font, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            valueTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            valueTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            valueTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            valueTxt.rectTransform.anchoredPosition = new Vector2(0f, -1f);
            valueTxt.rectTransform.sizeDelta = new Vector2(0f, 22f);
            valueTxt.rectTransform.offsetMin = new Vector2(26f, valueTxt.rectTransform.offsetMin.y);
            valueTxt.rectTransform.offsetMax = new Vector2(-46f, valueTxt.rectTransform.offsetMax.y);
            valueTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var badgeBg = UiFactory.CreatePanel("GainBadge", row, new Color(fillColor.r, fillColor.g, fillColor.b, 0.22f), roundedSp, false);
            badgeBg.rectTransform.anchorMin = badgeBg.rectTransform.anchorMax = badgeBg.rectTransform.pivot = new Vector2(1f, 1f);
            badgeBg.rectTransform.anchoredPosition = new Vector2(0f, -2f);
            badgeBg.rectTransform.sizeDelta = new Vector2(44f, 20f);
            gainBadgeTxt = UiFactory.CreateText("GainText", badgeBg.transform, "+65", font, 11.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(gainBadgeTxt.rectTransform);

            var track = UiFactory.CreatePanel("Track", row, new Color(0.32f, 0.20f, 0.10f, 0.24f), roundedSp, false);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            track.rectTransform.sizeDelta = new Vector2(0f, 13f);

            previewImg = UiFactory.CreatePanel("PreviewFill", track.transform, previewColor, roundedSp, false);
            fillImg = UiFactory.CreatePanel("Fill", track.transform, fillColor, roundedSp, false);
            UiFactory.StretchFill(fillImg.rectTransform);
        }

        static Button CreateKitchenRecipeCard(
            string name, Transform parent, Sprite bgSprite, Sprite dishSprite,
            string titleStr, string costStr, string stamStr, string sanStr,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold, Sprite roundedSp,
            out Image bgImg, out TextMeshProUGUI costTxt)
        {
            bgImg = UiFactory.CreatePanel(name, parent, Color.white, bgSprite, true, 1.45f);
            bgImg.gameObject.AddComponent<LayoutElement>().preferredHeight = 126f;
            var btn = bgImg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImg;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.03f, 1.01f, 0.96f, 1f);
            colors.pressedColor = new Color(0.92f, 0.88f, 0.80f, 1f);
            colors.selectedColor = Color.white;
            btn.colors = colors;

            var iconBox = UiFactory.CreatePanel("DishFrame", bgImg.transform, new Color(1f, 0.98f, 0.92f, 0.72f), roundedSp, false);
            iconBox.rectTransform.anchorMin = iconBox.rectTransform.anchorMax = iconBox.rectTransform.pivot = new Vector2(0f, 0.5f);
            iconBox.rectTransform.anchoredPosition = new Vector2(12f, 0f);
            iconBox.rectTransform.sizeDelta = new Vector2(84f, 84f);

            var dishRt = UiFactory.CreateRect("DishIcon", iconBox.transform);
            UiFactory.StretchFill(dishRt, 6f, 6f, 6f, 6f);
            var dishImg = dishRt.gameObject.AddComponent<Image>();
            dishImg.sprite = dishSprite;
            dishImg.preserveAspect = true;
            dishImg.raycastTarget = false;

            var info = UiFactory.CreateRect("InfoCol", bgImg.transform);
            UiFactory.StretchFill(info, 108f, 14f, 12f, 14f);

            var title = UiFactory.CreateText("Title", info, titleStr, displayBold, 16.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = Vector2.zero;
            title.rectTransform.sizeDelta = new Vector2(0f, 24f);

            costTxt = UiFactory.CreateText("Cost", info, costStr, bodyFont, 13f, UiTheme.InkSecondary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            costTxt.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            costTxt.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            costTxt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            costTxt.rectTransform.anchoredPosition = new Vector2(0f, 4f);
            costTxt.rectTransform.sizeDelta = new Vector2(0f, 22f);

            var stamPill = UiFactory.CreatePanel("StamBadge", info, new Color(0.24f, 0.72f, 0.42f, 0.22f), roundedSp, false);
            stamPill.rectTransform.anchorMin = stamPill.rectTransform.anchorMax = stamPill.rectTransform.pivot = new Vector2(0f, 0f);
            stamPill.rectTransform.anchoredPosition = Vector2.zero;
            stamPill.rectTransform.sizeDelta = new Vector2(82f, 24f);
            var stamLbl = UiFactory.CreateText("Lbl", stamPill.transform, stamStr, bodyBold, 12f, UiTheme.ForestDeep, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(stamLbl.rectTransform);

            var sanPill = UiFactory.CreatePanel("SanBadge", info, new Color(0.32f, 0.58f, 0.88f, 0.22f), roundedSp, false);
            sanPill.rectTransform.anchorMin = sanPill.rectTransform.anchorMax = sanPill.rectTransform.pivot = new Vector2(0f, 0f);
            sanPill.rectTransform.anchoredPosition = new Vector2(90f, 0f);
            sanPill.rectTransform.sizeDelta = new Vector2(82f, 24f);
            var sanLbl = UiFactory.CreateText("Lbl", sanPill.transform, sanStr, bodyBold, 12f, UiTheme.NavyKhtn, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(sanLbl.rectTransform);

            return btn;
        }

        static void EnsureDormHiBitUiSpriteImport(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SaveAndReimport();
        }

        static void BuildHomeUtilityModal(
            string rootName, string heading,
            Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            string primaryLabel, string primaryObjName,
            string secondaryLabel, string secondaryObjName, string closeObjName,
            out GameObject modalRoot, out TextMeshProUGUI infoText,
            out Button primaryBtn, out Button secondaryBtn, out Button closeBtn, Sprite secondarySprite = null)
        {
            var dim = UiFactory.CreatePanel(rootName, canvasRoot, new Color(0.06f, 0.05f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var inner = CozyFrameBuilder.Modal(dim.transform, "Card", heading, 560f, displayBold, bodyFont, out infoText);
            primaryBtn = CozyFrameBuilder.Choice(inner, primaryObjName, primaryLabel, bodyBold, true, out _);
            secondaryBtn = null;
            if (!string.IsNullOrEmpty(secondaryLabel) && !string.IsNullOrEmpty(secondaryObjName))
                secondaryBtn = CozyFrameBuilder.Choice(inner, secondaryObjName, secondaryLabel, bodyBold, false, out _);
            closeBtn = CozyFrameBuilder.Close(inner, closeObjName, bodyBold);

            modalRoot = dim.gameObject;
            modalRoot.SetActive(false);
        }

        static void EnsureDormHiBitSpriteImport(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 48f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePivot = new Vector2(0.5f, 0f);
            importer.SaveAndReimport();
        }

        internal static Sprite EnsureQuestBeaconDiscSprite()
        {
            const string DiscPath = "Assets/Game/Generated/quest-beacon-disc.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(DiscPath);
            if (existing != null) return existing;

            const int Size = 48;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            float center = (Size - 1) * 0.5f;
            float radiusSq = 21.5f * 21.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    bool inside = (dx * dx + dy * dy) <= radiusSq;
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            string absDiscPath = Path.Combine(Application.dataPath, "Game/Generated/quest-beacon-disc.png");
            Directory.CreateDirectory(Path.GetDirectoryName(absDiscPath) ?? "");
            File.WriteAllBytes(absDiscPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(DiscPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(DiscPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 48f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(DiscPath);
        }

        internal static QuestThumbnailBinding[] LoadAllQuestThumbnails()
        {
            const string MgArt = "Assets/Game/Art/Minigames/";
            return new[]
            {
                new QuestThumbnailBinding { questId = GameIds.RQ_01, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q1-library-stage.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_02, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q2-park-stage.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_03, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Chapter1/chalkboard-khtn.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_04, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q4-laptop-stage.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_05, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Chapter1/door-classroom-khtn.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_06, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q6-rice-tray.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_07, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-body.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_08, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q8-balcony-stage.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_09, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Vy/portrait.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_10, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q10-iced-tea.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_11, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-coffee-phin.png") },
                new QuestThumbnailBinding { questId = GameIds.RQ_12, thumbnail = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q12-motorbike-topdown.png") },
            };
        }

        static void CreateWorldLabel(Transform parent, string name, string text, TMP_FontAsset font, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 2.85f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.96f, 0.78f, 1f);
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color(0.16f, 0.11f, 0.07f, 1f);
            tmp.sortingOrder = 5000;
        }

        static GameObject CreateNightGlowHalo(Transform parent, string name, Vector3 pos, float scale, Sprite ovalSprite)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ovalSprite;
            sr.color = new Color(1.0f, 0.86f, 0.42f, 0.32f);
            sr.sortingOrder = 4500;
            go.SetActive(false);
            return go;
        }

        static void AttachPropContactShadow(Transform propTransform, Sprite ovalSprite, Vector3 localPos, Vector3 localScale, int sortingOrder)
        {
            if (ovalSprite == null || propTransform == null) return;
            var sh = new GameObject("ContactShadow");
            sh.transform.SetParent(propTransform, false);
            sh.transform.localPosition = localPos;
            sh.transform.localScale = localScale;
            var sr = sh.AddComponent<SpriteRenderer>();
            sr.sprite = ovalSprite;
            sr.color = new Color(0.10f, 0.07f, 0.05f, 0.34f);
            sr.sortingOrder = sortingOrder;
        }

        static void BuildBusStopRoadBay(Transform parent, string name, float centerX, float centerY, float w, float h, Mesh quad)
        {
            var col = new Color(0.96f, 0.80f, 0.24f, 0.78f);
            float t = 0.11f;
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Top", new Vector2(centerX, centerY + h * 0.5f), new Vector2(w, t), col, -8710, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Bot", new Vector2(centerX, centerY - h * 0.5f), new Vector2(w, t), col, -8710, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Left", new Vector2(centerX - w * 0.5f, centerY), new Vector2(t, h), col, -8710, quad);
            Chapter1SceneBuilder.PlaceSolidQuad(parent, name + "_Right", new Vector2(centerX + w * 0.5f, centerY), new Vector2(t, h), col, -8710, quad);
        }

        static void BuildAnimatedVinBus(Transform parent, string name, Vector3 worldPos, float scale,
            bool hasCollider, bool isPatrolBus, float stopX, Sprite ovalSprite)
        {
            var bodySp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-body.png")
                ?? AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-08-hcmc.png");
            var wheelSp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-wheel.png");
            var doorOpenSp = AssetDatabase.LoadAssetAtPath<Sprite>(DormArt + "vinbus-door-open.png");

            int baseOrder = Mathf.RoundToInt(-worldPos.y * 100f);

            var busGo = new GameObject(name);
            busGo.transform.SetParent(parent, false);
            busGo.transform.position = worldPos;
            busGo.transform.localScale = Vector3.one * scale;

            if (hasCollider)
            {
                var col = busGo.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.6f, 1.25f);
                col.offset = new Vector2(0f, 0.72f);
            }

            // 1. Ground chassis contact shadow planted on asphalt beneath wheels
            if (ovalSprite != null)
            {
                var chassisSh = new GameObject("BusChassisShadow");
                chassisSh.transform.SetParent(busGo.transform, false);
                chassisSh.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                chassisSh.transform.localScale = new Vector3(4.85f, 0.85f, 1f);
                var shSr = chassisSh.AddComponent<SpriteRenderer>();
                shSr.sprite = ovalSprite;
                shSr.color = new Color(0.03f, 0.04f, 0.06f, 0.62f);
                shSr.sortingOrder = -8600;
            }

            // 2. Chassis root (suspends & pitches independently from wheels!)
            var chassisGo = new GameObject("ChassisBody");
            chassisGo.transform.SetParent(busGo.transform, false);
            var bodySr = chassisGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = bodySp;
            bodySr.sortingOrder = baseOrder;

            // 3. Separate rotating Rear & Front 5-spoke wheels anchored to road axles (exact pixel centers: (59,95) & (162,95) on 237x112)
            Transform rearWh = null, frontWh = null;
            if (wheelSp != null)
            {
                var rwGo = new GameObject("Wheel_Rear");
                rwGo.transform.SetParent(busGo.transform, false);
                rwGo.transform.localPosition = new Vector3(-1.240f, 0.354f, 0f);
                var rwSr = rwGo.AddComponent<SpriteRenderer>();
                rwSr.sprite = wheelSp;
                rwSr.sortingOrder = baseOrder + 2;
                rearWh = rwGo.transform;

                var fwGo = new GameObject("Wheel_Front");
                fwGo.transform.SetParent(busGo.transform, false);
                fwGo.transform.localPosition = new Vector3(0.906f, 0.354f, 0f);
                var fwSr = fwGo.AddComponent<SpriteRenderer>();
                fwSr.sprite = wheelSp;
                fwSr.sortingOrder = baseOrder + 2;
                frontWh = fwGo.transform;
            }

            // 4. Sliding center double-door overlay (opens smoothly with warm cabin interior when boarding!)
            GameObject openDoorGo = null;
            if (doorOpenSp != null)
            {
                openDoorGo = new GameObject("OpenDoorOverlay");
                openDoorGo.transform.SetParent(chassisGo.transform, false);
                openDoorGo.transform.localPosition = new Vector3(-0.396f, 0.292f, 0f);
                var doorSr = openDoorGo.AddComponent<SpriteRenderer>();
                doorSr.sprite = doorOpenSp;
                doorSr.sortingOrder = baseOrder + 3;
                openDoorGo.SetActive(!isPatrolBus);
            }

            // 5. Headlight beam projecting forward onto asphalt
            GameObject headGo = null;
            if (ovalSprite != null)
            {
                headGo = new GameObject("HeadlightGlow");
                headGo.transform.SetParent(chassisGo.transform, false);
                headGo.transform.localPosition = new Vector3(2.85f, 0.36f, 0f);
                headGo.transform.localScale = new Vector3(2.0f, 0.72f, 1f);
                var headSr = headGo.AddComponent<SpriteRenderer>();
                headSr.sprite = ovalSprite;
                headSr.color = new Color(1.0f, 0.96f, 0.72f, 0.34f);
                headSr.sortingOrder = -8550;
            }

            // 6. Green electric boarding LED indicator above center door
            GameObject boardGo = null;
            if (ovalSprite != null)
            {
                boardGo = new GameObject("BoardingGlow");
                boardGo.transform.SetParent(chassisGo.transform, false);
                boardGo.transform.localPosition = new Vector3(-0.12f, 1.42f, 0f);
                boardGo.transform.localScale = new Vector3(0.88f, 0.30f, 1f);
                var boardSr = boardGo.AddComponent<SpriteRenderer>();
                boardSr.sprite = ovalSprite;
                boardSr.color = new Color(0.45f, 0.98f, 0.32f, 0.42f);
                boardSr.sortingOrder = baseOrder + 4;
            }

            // 7. Front-right amber turn signal indicator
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

            // 8. Rear crimson brake light glow when decelerating / stopped at shelter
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
                brakeGo.SetActive(!isPatrolBus);
            }

            var live = busGo.AddComponent<VinBusLiveBehavior>();
            live.Configure(isPatrolBus, stopX, headGo, boardGo, signalGo, brakeGo, openDoorGo, rearWh, frontWh, chassisGo.transform);
        }

        static void EnsureDormShophouseImporter(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 48f)) { importer.spritePixelsPerUnit = 48f; dirty = true; }
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)SpriteAlignment.BottomCenter || Vector2.Distance(settings.spritePivot, new Vector2(0.5f, 0f)) > 0.001f)
            {
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
                importer.SetTextureSettings(settings);
                dirty = true;
            }
            if (dirty) importer.SaveAndReimport();
        }
    }
}
