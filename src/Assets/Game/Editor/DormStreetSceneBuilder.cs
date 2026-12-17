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

            // Push Objective Banner neatly below the Survival Stats panel so NOTHING overlaps!
            var objCard = canvas.transform.Find("ObjectiveCard") as RectTransform;
            if (objCard != null)
            {
                objCard.anchoredPosition = new Vector2(20f, -270f);
                objCard.sizeDelta = new Vector2(336f, 112f);
            }

            // Attach A2 Survival HUD + DayCycle Lighting + Overthinking VFX!
            SurvivalHudBuilder.BuildSurvivalOverlayKit(canvas, explorer, cam, out var survivalHud, out _, out _);

            ExplorationUiBuilder.BuildExplorationUiKit(canvas, explorer, out var memCatalog, out var journalBtn, out var journalUi,
                out var dialogueRunner, out var detector, -348f);
            hudComponent.Wire(catalog, hudComponent.StudentTitleText, hudComponent.StudentDetailText,
                null, Chapter1SceneBuilder.FindChildButton(canvas.transform, "BtnSaveAndMenu"), objDetailTxt, journalBtn, journalUi);

            var bottomHint = UiFactory.CreatePanel("BottomControlsBar", canvas.transform, Color.white, woodBtnNormalSp, false, 1.6f);
            bottomHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            bottomHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            bottomHint.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomHint.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            bottomHint.rectTransform.sizeDelta = new Vector2(780f, 40f);
            var bhTxt = UiFactory.CreateText("HintText", bottomHint.transform,
                "WASD (8 hướng) · Shift: Chạy nhanh · E / Click: Tương tác · P: Điện thoại · Tab: Sổ · Esc: Tạm dừng",
                bodyBold, 12.5f, UiTheme.InkOnWood, TextAlignmentOptions.Center);
            UiFactory.StretchFill(bhTxt.rectTransform, 14f, 4f, 14f, 4f);

            var phoneUi = Chapter1SceneBuilder.BuildPhoneOverlay(canvas.transform, memCatalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, slotSelectedSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, phoneIconSp);
            var pauseMapUi = Chapter1SceneBuilder.BuildPauseAndMapOverlay(canvas.transform, displayFont, displayBold, bodyBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, slotSelectedSp, woodBtnNormalSp, greenBtnSp);
            pauseHudBtn.onClick.AddListener(pauseMapUi.OpenPause);

            // Build A3 Cozy Wood Modals: Sleep, VinBus 08, Fridge & Kitchen & unified Location Hub Modal
            BuildSleepModal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, greenBtnSp, out var sleepRoot, out var sleepInfo, out var napBtn, out var morningBtn, out var closeSleepBtn);
            BuildBus08Modal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, out var busRoot, out var busInfo, out var campusBtn, out var campusLbl, out var q7Btn, out var closeBusBtn);
            BuildFridgeModal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, greenBtnSp, out var fridgeRoot, out var fridgeInfo, out var fridgeEatBtn, out var closeFridgeBtn);
            BuildKitchenModal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, out var kitchenRoot, out var kitchenInfo, out var kitchenCookHomeBtn, out var kitchenCookNoodleBtn, out var closeKitchenBtn);

            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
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
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-phin-top.png"));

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

            // Background greenery / upper lawn
            Chapter1SceneBuilder.PlaceTiled(root, "Dorm_GrassTop", new Vector2(0f, 5.2f), new Vector2(64f, 11.5f),
                "Assets/CampusPrototype/Art/Tiles/tile-co-32bit.png", new Vector2(64f, 11.5f), Color.white, -9000, quad, tiledShader);
            // HCMC Terrazzo sidewalk + curb
            Chapter1SceneBuilder.PlaceSolidQuad(root, "Dorm_SidewalkCurbNorth", new Vector2(0f, 1.45f), new Vector2(64f, 0.25f),
                new Color(0.56f, 0.52f, 0.46f, 1f), -8900, quad);
            Chapter1SceneBuilder.PlaceTiled(root, "Dorm_SidewalkHcmc", new Vector2(0f, -0.8f), new Vector2(64f, 4.3f),
                DormArt + "tile-sidewalk-hcmc-32bit.png", new Vector2(64f, 4.3f), Color.white, -8800, quad, tiledShader);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "Dorm_SidewalkCurbSouth", new Vector2(0f, -3.05f), new Vector2(64f, 0.30f),
                new Color(0.52f, 0.50f, 0.48f, 1f), -8750, quad);
            // Asphalt road + dashed lane markings
            Chapter1SceneBuilder.PlaceTiled(root, "Dorm_AsphaltRoad", new Vector2(0f, -6.2f), new Vector2(64f, 6.2f),
                "Assets/CampusPrototype/Art/Tiles/tile-betong-32bit.png", new Vector2(64f, 6.2f), new Color(0.68f, 0.70f, 0.73f, 1f), -8950, quad, tiledShader);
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

            // 2. TWO HORIZONTAL BUS SHELTERS ON SIDEWALK + TWO HORIZONTAL ELECTRIC VINBUS ON ASPHALT ROAD!
            var shelter1 = Chapter1SceneBuilder.PlaceCampusProp(root, "BusShelter_08_West", DormArt + "bus-shelter-hcmc.png",
                new Vector3(-13.8f, 0.85f, 0f), 1.32f, true, new Vector2(3.8f, 1.15f), new Vector2(0f, 0.75f));
            shelter1.AddComponent<BusStop08Interactable>().Configure(ctrl);
            shelter1.AddComponent<WorldQuestBeacon>().Configure(
                new[] { GameIds.RQ_07 }, new Vector3(0f, 2.05f, -0.05f), displayBold, beaconDiscSp);

            var shelter2 = Chapter1SceneBuilder.PlaceCampusProp(root, "BusShelter_08_East", DormArt + "bus-shelter-hcmc.png",
                new Vector3(-5.8f, 0.85f, 0f), 1.32f, true, new Vector2(3.8f, 1.15f), new Vector2(0f, 0.75f));
            shelter2.AddComponent<BusStop08Interactable>().Configure(ctrl);
            CreateWorldLabel(root, "Label_Bus08", "TRẠM VINBUS ĐIỆN 08 → KHTN", displayBold, new Vector3(-9.8f, 4.15f, 0f));

            // Yellow painted BUS STOP bay box markings on the asphalt lane in front of both shelters!
            BuildBusStopRoadBay(root, "BusBay_West", -13.8f, -4.15f, 6.4f, 1.85f, quad);
            BuildBusStopRoadBay(root, "BusBay_East", -5.8f, -4.15f, 6.4f, 1.85f, quad);

            // 2 Modular Animated Electric VinBus vehicles (carved wheel-well chassis + 2 spinning 5-spoke wheels + sliding open door + headlights/brake/turn lights!)
            BuildAnimatedVinBus(root, "VinBus_Electric_1", new Vector3(-13.8f, -4.85f, 0f), 1.48f,
                hasCollider: true, isPatrolBus: false, stopX: -13.8f, shadowSprite);
            BuildAnimatedVinBus(root, "VinBus_Electric_2", new Vector3(-18.5f, -6.45f, 0f), 1.48f,
                hasCollider: false, isPatrolBus: true, stopX: -5.8f, shadowSprite);

            // 3. HORIZONTAL SAIGON DRINK CART + 2-TAB HUB (RQ-10 + VISUAL DRINK SHOP)
            var drinkCart = Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonDrinkCart_Horiz", DormArt + "saigon-drink-cart.png",
                new Vector3(3.6f, 0.95f, 0f), 1.25f, true, new Vector2(2.6f, 1.05f), new Vector2(0f, 0.65f));
            var drinkBeacon = drinkCart.AddComponent<WorldQuestBeacon>();
            drinkBeacon.Configure(new[] { GameIds.RQ_10 }, new Vector3(0f, 1.95f, -0.05f), displayBold, beaconDiscSp);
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
            CreateWorldLabel(root, "Label_DrinkKiosk", "QUÁN NƯỚC VỈA HÈ", displayBold, new Vector3(3.6f, 4.25f, 0f));

            // Separate table + stool props placed cleanly on both sides of the drink cart
            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeTable_Left", DormArt + "saigon-cafe-table.png",
                new Vector3(0.6f, 0.15f, 0f), 1.12f, true, new Vector2(1.4f, 0.75f), new Vector2(0f, 0.4f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "SaigonCafeTable_Right", DormArt + "saigon-cafe-table.png",
                new Vector3(6.6f, 0.15f, 0f), 1.12f, true, new Vector2(1.4f, 0.75f), new Vector2(0f, 0.4f));

            // 4. DÃY PHÒNG TRỌ THỦ ĐỨC 2 TẦNG (East: x = +16.8)
            Chapter1SceneBuilder.PlaceCampusProp(root, "DormBuilding_ThuDuc", DormArt + "dorm-building-hcmc.png",
                new Vector3(16.8f, 1.25f, 0f), 1.50f, true, new Vector2(5.2f, 2.2f), new Vector2(0f, 1.6f));
            CreateWorldLabel(root, "Label_DormBuilding", "DÃY PHÒNG TRỌ P.204", displayBold, new Vector3(16.8f, 7.95f, 0f));

            // Welcome doormat & clickable trigger portal into Personal Dorm Room P.204
            Chapter1SceneBuilder.PlaceSolidQuad(root, "DormExt_EntranceMat", new Vector2(16.5f, 1.22f), new Vector2(2.0f, 0.55f),
                new Color(0.76f, 0.50f, 0.24f, 0.92f), -8680, quad);
            var dormDoor = new GameObject("Portal_EnterDormP204");
            dormDoor.transform.SetParent(root, false);
            dormDoor.transform.position = new Vector3(16.5f, 1.15f, 0f);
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
                new Vector3(13.2f, 0.45f, 0f), "Assets/Game/Art/NPC/Landlady", shadowSprite);
            landladyNpc.transform.SetParent(root, true);

            // Trash Bin & Streetlamp at dorm alley (target for Q8!)
            Chapter1SceneBuilder.PlaceCampusProp(root, "TrashBinAndLamp_Alley", DormArt + "trash-bin-lamp-hcmc.png",
                new Vector3(22.0f, 0.45f, 0f), 1.15f, true, new Vector2(1.1f, 0.7f), new Vector2(0f, 0.35f));

            // Street trees (genuine 32-bit campus trees) & night lamp glow halos
            float[] treeXs = { -13.5f, -1.8f, 9.6f, 24.5f };
            foreach (float tx in treeXs)
            {
                Chapter1SceneBuilder.PlaceCampusProp(root, $"StreetTree_{tx:0}", "Assets/CampusPrototype/Art/cay-tan-rong-v1.png",
                    new Vector3(tx, 2.6f, 0f), 1.15f, true, new Vector2(0.8f, 0.55f), new Vector2(0f, 0.25f));
            }

            // Warm golden night lamp halos (automatically toggled on during Night shift)
            float[] glowXs = { -14.2f, -3.2f, 8.8f, 22.0f };
            foreach (float gx in glowXs)
                nightGlows.Add(CreateNightGlowHalo(root, $"NightLampGlow_{gx:0}", new Vector3(gx, 1.8f, 0f), 4.4f, shadowSprite));

            // Walkable street boundaries
            Chapter1SceneBuilder.CreateBoundaryBox(root, "StreetBoundNorth", new Vector2(0f, 2.2f), new Vector2(60f, 0.6f));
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
            var card = UiFactory.CreatePanel("SleepCard", dim.transform, Color.white, modalFrameSp, false, 1.3f);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(640f, 380f);

            var title = UiFactory.CreateText("Title", card.transform, "GIƯỜNG NGỦ P.204 — NGHỈ NGƠI & LƯU GAME",
                displayBold, 20f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f); title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f); title.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            title.rectTransform.sizeDelta = new Vector2(-48f, 34f);

            var inner = UiFactory.CreatePanel("Inner", card.transform, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(inner.rectTransform, 42f, 36f, 42f, 76f);
            var vlg = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 16, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;

            infoText = UiFactory.CreateText("Info", inner.transform, "", bodyFont, 15f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            infoText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            napBtn = UiFactory.CreateCozyButton("BtnNapShift", inner.transform, "Chợp mắt sang Ca sau (+50 Thể lực, +15 Tinh thần)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 15f, 1.4f, true);
            napBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            morningBtn = UiFactory.CreateCozyButton("BtnSleepMorning", inner.transform, "Ngủ qua đêm tới Sáng 06:00 (100% Thể lực, +40 Tinh thần)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 15f, 1.4f, true);
            morningBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            closeBtn = UiFactory.CreateCozyButton("BtnCloseSleep", inner.transform, "Để sau (Esc)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14.5f, 1.4f, true);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;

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
            var card = UiFactory.CreatePanel("BusCard", dim.transform, Color.white, modalFrameSp, false, 1.3f);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(660f, 385f);

            var title = UiFactory.CreateText("Title", card.transform, "TRẠM XE BUÝT ĐIỆN VINBUS 08",
                displayBold, 21f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f); title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f); title.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            title.rectTransform.sizeDelta = new Vector2(-48f, 34f);

            var inner = UiFactory.CreatePanel("Inner", card.transform, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(inner.rectTransform, 42f, 36f, 42f, 76f);
            var vlg = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 16, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;

            infoText = UiFactory.CreateText("Info", inner.transform, "", bodyFont, 15f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            infoText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            campusBtn = UiFactory.CreateCozyButton("BtnRideCampus", inner.transform, "Lên VinBus 08 sang KHTN CS2",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out campusLbl, 15.5f, 1.4f, true);
            campusBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            q7Btn = UiFactory.CreateCozyButton("BtnStartQ7", inner.transform, "Minigame Q7: Đón xe buýt giờ chót (+90 Xu · Mở Fast-Travel)",
                bodyBold, woodSelSp, UiTheme.InkPrimary, out _, 15f, 1.4f, true);
            q7Btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            closeBtn = UiFactory.CreateCozyButton("BtnCloseBus", inner.transform, "Đóng (Esc)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14.5f, 1.4f, true);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;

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
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite woodSelSp, Sprite greenBtnSp,
            out GameObject modalRoot, out TextMeshProUGUI infoText,
            out Button cookHomeBtn, out Button cookNoodleBtn, out Button closeBtn)
        {
            BuildHomeUtilityModal("KitchenModalOverlay", "KHU BẾP MINI P.204 — NẤU ĂN TẠI NHÀ",
                canvasRoot, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                "Nấu bữa cơm quê nóng hổi (1 phần tủ lạnh → +65 TL, +45 TT)", "BtnKitchenCookHome",
                "Nấu mì trứng nhanh (10 Xu → +35 Thể lực, +15 Tinh thần)", "BtnKitchenCookNoodle", "BtnCloseKitchen",
                out modalRoot, out infoText, out cookHomeBtn, out cookNoodleBtn, out closeBtn, woodSelSp);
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
            var card = UiFactory.CreatePanel("Card", dim.transform, Color.white, modalFrameSp, false, 1.3f);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(660f, string.IsNullOrEmpty(secondaryLabel) ? 350f : 395f);

            var title = UiFactory.CreateText("Title", card.transform, heading,
                displayBold, 20f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 1f); title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f); title.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            title.rectTransform.sizeDelta = new Vector2(-48f, 34f);

            var inner = UiFactory.CreatePanel("Inner", card.transform, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(inner.rectTransform, 42f, 34f, 42f, 76f);
            var vlg = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 16, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true; vlg.childControlHeight = true; vlg.childForceExpandHeight = false;

            infoText = UiFactory.CreateText("Info", inner.transform, "", bodyFont, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            infoText.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            primaryBtn = UiFactory.CreateCozyButton(primaryObjName, inner.transform, primaryLabel,
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 14.5f, 1.4f, true);
            primaryBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            secondaryBtn = null;
            if (!string.IsNullOrEmpty(secondaryLabel) && !string.IsNullOrEmpty(secondaryObjName))
            {
                secondaryBtn = UiFactory.CreateCozyButton(secondaryObjName, inner.transform, secondaryLabel,
                    bodyBold, secondarySprite ?? woodBtnSp, secondarySprite != null ? UiTheme.InkPrimary : UiTheme.InkOnWood, out _, 14.5f, 1.4f, true);
                secondaryBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            }

            closeBtn = UiFactory.CreateCozyButton(closeObjName, inner.transform, "Đóng (Esc)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14.5f, 1.4f, true);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;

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
    }
}
