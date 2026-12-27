using System;
using System.IO;
using Object = UnityEngine.Object;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Library;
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
    /// Builds Scene_Campus.unity (Member B2) by cloning the full Đông Hòa KHTN CS2 campus
    /// + 3-floor Tòa B + B204 from Chapter1_FirstDay, layering A1/A2 Survival HUD &amp; VFX,
    /// Student ID desk, VinBus 08 return stop, Canteen hot-food recovery counter,
    /// PersonAMinigameHub (RQ-01..04), and RepeatableQuestInteractables (RQ-01..06, RQ-09, RQ-12).
    /// </summary>
    public static class CampusExpansionSceneBuilder
    {
        public const string CampusScenePath = "Assets/Game/Scenes/Scene_Campus.unity";

        // Base Y of the VinBus 08 shelter on the south sidewalk (road spans y ≈ -22.2..-19.8).
        public const float CampusBusStopSouthY = -24.0f;

        [MenuItem("Học Kỳ Đầu Tiên/09 - Build Scene_Campus (Member B2)")]
        public static void BuildCampusSceneFromMenu() => BuildCampusScene();

        public static void BuildCampusSceneBatch()
        {
            BuildCampusScene();
            if (Application.isBatchMode)
                EditorApplication.Exit(File.Exists(CampusScenePath) ? 0 : 1);
        }

        public static void BuildCampusScene()
        {
            if (!File.Exists(Chapter1SceneBuilder.Chapter1ScenePath))
                Chapter1SceneBuilder.BuildChapter1Scene();

            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/DormStreet");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Minigames");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Chapter2");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Campus");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Campus/EasterEggs");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Campus/Vehicles");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Survival");
            RepeatableQuestAssetGenerator.GenerateOrUpdateAll();

            var scene = EditorSceneManager.OpenScene(Chapter1SceneBuilder.Chapter1ScenePath, OpenSceneMode.Single);

            var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            var explorer = Object.FindAnyObjectByType<PlayerExplorer>();
            var chapter1 = Object.FindAnyObjectByType<Chapter1Controller>();
            var canvasObj = GameObject.Find("Chapter1HudCanvas");
            var canvas = canvasObj != null ? canvasObj.GetComponent<Canvas>() : Object.FindAnyObjectByType<Canvas>();
            var minimapHud = Object.FindAnyObjectByType<CampusMinimapHud>();
            var detector = explorer != null ? explorer.GetComponent<InteractionDetector>() : Object.FindAnyObjectByType<InteractionDetector>();

            if (explorer != null)
            {
                explorer.SurvivalModeEnabled = true;
                explorer.gameObject.AddComponent<WorldClickInteractor>().Configure(explorer, cam);
            }

            // Layer Survival HUD + DayCycle Lighting + Overthinking VFX
            SurvivalHudBuilder.BuildSurvivalOverlayKit(canvas, explorer, cam, out var survivalHud, out _, out _);
            ExplorationHudLayout.Apply(canvas, hasMinimap: minimapHud != null);

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            CharacterCreateSceneBuilder.RefreshRidingSpritesOnCatalog(catalog);
            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;

            var modalFrameSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodModalFramePath);
            var sectionBoxSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SectionGroupBoxPath);
            var woodBtnNormalSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonSelectedPath);
            var greenBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.GreenButtonPrimaryPath);
            var slotNormalSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SlotTileNormalPath);
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");

            var beaconDiscSp = DormStreetSceneBuilder.EnsureQuestBeaconDiscSprite();
            var hubModal = LocationHubModalUI.Create(
                canvas.transform, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp,
                roundedSp, DormStreetSceneBuilder.LoadAllQuestThumbnails());

            BuildBusReturnModal(canvas.transform, displayBold, bodyFont, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, greenBtnSp,
                out var busRoot, out var busInfo, out var boardBusBtn, out var boardBusLbl, out var closeBusBtn);

            var sysGo = new GameObject("CampusExpansionSystems");
            var ctrl = sysGo.AddComponent<CampusExpansionController>();
            if (explorer == null)
                sysGo.AddComponent<WorldClickInteractor>().Configure(null, cam);

            var mgHub = WirePersonAMinigameHub(sysGo, canvas, catalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp, shadowSprite);
            WirePersonBMinigameHub(sysGo, canvas, catalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp);

            ctrl.WireReferences(
                explorer, survivalHud, minimapHud, mgHub, detector,
                null, null, null, null, null, null,
                busRoot, busInfo, boardBusBtn, boardBusLbl, closeBusBtn);

            if (cam != null && cam.GetComponent<AudioListener>() == null)
                cam.gameObject.AddComponent<AudioListener>();

            OpenMainGatePassage();
            PatchCampusMapVisuals();
            EnsureGymTextureImportSettings();
            var zoneRoot = BuildCampusExpansionInteractables(ctrl, chapter1, catalog, bodyBold, shadowSprite, hubModal, beaconDiscSp);
            BuildAmbientTrafficAndEasterEggs(sysGo, explorer, catalog, bodyBold, bodyFont, modalFrameSp, woodBtnNormalSp, shadowSprite, zoneRoot);
            GachaSceneSetupTools.EnsureCampusMachineInActiveScene();

            if (detector != null)
                detector.RefreshRegistry();

            StoryOnboardingBuilder.AttachCampus(chapter1, ctrl, minimapHud, explorer, cam, displayBold);

            EditorSceneManager.SaveScene(scene, CampusScenePath);
            MainMenuSceneBuilder.RegisterAllBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("CAMPUS_EXPANSION_SCENE_BUILD_OK: " + CampusScenePath);
        }

        static PersonAMinigameHub WirePersonAMinigameHub(
            GameObject host, Canvas canvas, CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnNormalSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite shadowSprite)
        {
            const string MgArt = "Assets/Game/Art/Minigames/";
            const string DormArt = "Assets/Game/Art/DormStreet/";

            var mgHub = host.AddComponent<PersonAMinigameHub>();
            mgHub.WireReferences(
                null, canvas, catalog,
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
            return mgHub;
        }

        static PersonBMinigameHub WirePersonBMinigameHub(
            GameObject host, Canvas canvas, CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnNormalSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            const string MgArt = "Assets/Game/Art/Minigames/";
            const string Ch2Art = "Assets/Game/Art/Chapter2/";
            const string DormArt = "Assets/Game/Art/DormStreet/";

            var hub = host.AddComponent<PersonBMinigameHub>();
            hub.WireReferences(
                canvas, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp,
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q6-rice-tray.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q10-iced-tea.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-coffee-phin.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q12-motorbike-topdown.png"),
                new[]
                {
                    AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q11-coffee-phin.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "ing-fresh-milk.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "ing-ice-cubes.png"),
                    AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "ing-peach-tea.png"),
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
                slotNormal: AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SlotTileNormalPath),
                slotSelected: AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SlotTileSelectedPath),
                thinkingBubble: AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Campus/Vehicles/thinking-bubble-32bit.png"),
                arrowUp: AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-up.png"),
                arrowDown: AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-down.png"),
                arrowLeft: AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-left.png"),
                arrowRight: AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q3-arrow-right.png"));
            return hub;
        }

        static Transform BuildCampusExpansionInteractables(
            CampusExpansionController ctrl,
            Chapter1Controller chapter1,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset labelFont,
            Sprite shadowSprite,
            LocationHubModalUI hubModal,
            Sprite beaconDiscSp)
        {
            var root = new GameObject("Zone_DongHoa_CampusExpansion").transform;
            const string DormArt = "Assets/Game/Art/DormStreet/";
            const string Ch2Art = "Assets/Game/Art/Chapter2/";
            const string CampusArt = "Assets/Game/Art/Campus/";
            const string MgArt = "Assets/Game/Art/Minigames/";

            // 1. Tòa Nhà Điều Hành (Thẻ SV trigger-only) & VinBus 08 Outside Gate in front of ĐHKHTN Sign
            var idDeskGo = new GameObject("Campus_StudentIdDesk");
            idDeskGo.transform.SetParent(root, false);
            idDeskGo.transform.position = new Vector3(28.5f, -18.4f, 0f);
            var idCol = idDeskGo.AddComponent<BoxCollider2D>();
            idCol.isTrigger = true;
            idCol.size = new Vector2(5.2f, 2.2f);
            AddWorldLabel(idDeskGo.transform, "Tòa Điều Hành · Thẻ SV", labelFont, new Vector3(0f, 1.85f, 0f));
            idDeskGo.AddComponent<StudentIdDeskInteractable>().Configure(ctrl);

            // VinBus 08 stop sits on the far (south) sidewalk across the road, its open side facing the
            // campus, so the camera sees the back of the shelter. The bus waits in the lane between the
            // stop and the gate, keeping the original horizontal spacing to the shelter.
            var busStopGo = SpawnStationVisual("Campus_VinBus08Stop", CampusArt + "bus-shelter-hcmc-back.png",
                new Vector3(0.2f, CampusBusStopSouthY, 0f), 3.4f, false, root);
            var busStopCol = busStopGo.AddComponent<BoxCollider2D>();
            busStopCol.isTrigger = true;
            busStopCol.size = new Vector2(3.6f, 2.6f);
            AddWorldLabel(busStopGo.transform, "VinBus 08", labelFont, new Vector3(0f, 2.05f, 0f));
            busStopGo.AddComponent<CampusBus08Interactable>().Configure(ctrl);

            SpawnStationVisual("Campus_VinBus08_Vehicle", DormArt + "vinbus-08-hcmc.png",
                new Vector3(4.4f, -21.65f, 0f), 4.0f, false, root);

            // 2. Canteen Hub: Unified RQ-06 Quest + Visual Food/Drink Shop with yellow "!" beacon
            var canteenShopItems = new[]
            {
                new LocationShopItemSpec
                {
                    itemId = "CANTEEN_PEACHTEA",
                    itemName = "Trà đào mát lạnh",
                    effectSummary = "+25 Thể lực · +5 Tinh thần",
                    priceCoins = 15,
                    restoreStamina = 25f,
                    restoreSanity = 5f,
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "cup-peach-tea-ice.png")
                },
                new LocationShopItemSpec
                {
                    itemId = "CANTEEN_COMSUON",
                    itemName = "Cơm tấm sườn trứng",
                    effectSummary = "+55 Thể lực · No bụng học bài",
                    priceCoins = 30,
                    restoreStamina = 55f,
                    restoreSanity = 0f,
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q6-rice-tray.png")
                },
                new LocationShopItemSpec
                {
                    itemId = "CANTEEN_COMBO",
                    itemName = "Combo Cơm + Trà sữa",
                    effectSummary = "+80 Thể lực · +15 Tinh thần",
                    priceCoins = 45,
                    restoreStamina = 80f,
                    restoreSanity = 15f,
                    icon = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2Art + "cup-milk-tea-ice.png")
                }
            };
            var canteenGo = SpawnQuestHub(
                "Campus_CanteenFoodCounter", "HUB_CAMPUS_CANTEEN",
                "Căn-tin Đại Học KHTN", "Nhận việc bưng khay cơm (RQ-06) hoặc chọn món ăn hồi phục Thể lực",
                new[] { GameIds.RQ_06 }, canteenShopItems,
                null, new Vector3(-7.5f, 10.9f, 0f), 1.0f,
                "Căn-tin KHTN", labelFont, hubModal, beaconDiscSp, root, addCollider: false);
            var canteenCol = canteenGo.AddComponent<BoxCollider2D>();
            canteenCol.isTrigger = true;
            canteenCol.size = new Vector2(5.2f, 2.2f);

            // 3. Thư viện KHTN (Tòa C): Cổng bước thẳng vào Nội thất Thư viện (RQ-01 tương tác kệ sách Dewey + RQ-04 góc máy tính ĐKTC)
            Vector3 libraryEntrancePos = new Vector3(-19.0f, -0.3f, 0f);
            var libraryGo = new GameObject("Portal_To_Library");
            libraryGo.transform.SetParent(root, false);
            libraryGo.transform.position = libraryEntrancePos;
            libraryGo.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_TO_LIBRARY", "Vào Thư Viện KHTN — Tòa C (E / Click)",
                Chapter1Zone.LibraryInterior, new Vector3(412.2f, -4.45f, 0f), chapter1);
            var libCol = libraryGo.AddComponent<BoxCollider2D>();
            libCol.isTrigger = true;
            libCol.size = new Vector2(4.4f, 2.2f);
            var libBeacon = libraryGo.AddComponent<WorldQuestBeacon>();
            libBeacon.Configure(new[] { GameIds.RQ_01, GameIds.RQ_04 }, new Vector3(0f, 1.95f, -0.05f), labelFont, beaconDiscSp);
            AddWorldLabel(libraryGo.transform, "Thư viện · Tòa C", labelFont, new Vector3(0f, 1.35f, 0f));

            BuildLibraryInteriorZone(chapter1, catalog, labelFont, shadowSprite, beaconDiscSp, libraryEntrancePos, root);

            // 4. B204 chỉ dành cho cốt truyện. Buổi học theo lịch (RQ-03) bắt đầu ở cửa từng tòa.
            // Outdoor building entrances for Tòa A, B, C, D, E, F, G so students walk to the exact scheduled building
            SpawnBuildingLectureEntrance("Quest_Building_ToaA", "PORTAL_TOA_A",
                "Tòa A", "Toa A", new Vector3(-42.0f, -0.3f, 0f), labelFont, root);
            SpawnBuildingLectureEntrance("Quest_Building_ToaB", "PORTAL_TOA_B",
                "Tòa B", "Toa B", new Vector3(-30.5f, -0.3f, 0f), labelFont, root);
            SpawnBuildingLectureEntrance("Quest_Building_ToaC", "PORTAL_TOA_C",
                "Tòa C", "Toa C", new Vector3(-16.5f, -0.3f, 0f), labelFont, root);
            SpawnBuildingLectureEntrance("Quest_Building_ToaD", "PORTAL_TOA_D",
                "Tòa D", "Toa D", new Vector3(-7.5f, -0.3f, 0f), labelFont, root);
            SpawnBuildingLectureEntrance("Quest_Building_ToaE", "PORTAL_TOA_E",
                "Tòa E", "Toa E", new Vector3(4.0f, -0.3f, 0f), labelFont, root);
            SpawnBuildingLectureEntrance("Quest_Building_ToaF", "PORTAL_TOA_F",
                "Tòa F", "Toa F", new Vector3(29.8f, -0.3f, 0f), labelFont, root);
            SpawnBuildingLectureEntrance("Quest_Building_ToaG", "PORTAL_TOA_G",
                "Tòa G", "Toa G", new Vector3(39.6f, -0.3f, 0f), labelFont, root);

            BuildAcademicCorridorZone(chapter1, catalog, labelFont, shadowSprite, root);

            // Nhà Thể Dục KHTN — Cổng vào Khu Nội Thất Thể Thao (Penalty RQ-13 · Bóng Rổ RQ-14 · Aerobic RQ-15)
            var nhaTheDuc = GameObject.Find("Nha The Duc");
            Vector3 gymEntrancePos = nhaTheDuc != null
                ? new Vector3(nhaTheDuc.transform.position.x, 10.2f, 0f)
                : new Vector3(24.8f, 10.2f, 0f);
            var gymGo = new GameObject("Portal_To_Gymnasium");
            gymGo.transform.SetParent(root, false);
            gymGo.transform.position = gymEntrancePos;
            gymGo.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_TO_GYMNASIUM", "Vào Nhà Thể Dục KHTN (E / Click)",
                Chapter1Zone.GymnasiumInterior, new Vector3(340f, -4.3f, 0f), chapter1);
            var gymCol = gymGo.AddComponent<BoxCollider2D>();
            gymCol.isTrigger = true;
            gymCol.size = new Vector2(4.2f, 2.2f);
            var gymBeacon = gymGo.AddComponent<WorldQuestBeacon>();
            gymBeacon.Configure(new[] { GameIds.RQ_13, GameIds.RQ_14, GameIds.RQ_15 }, new Vector3(0f, 1.95f, -0.05f), labelFont, beaconDiscSp);
            AddWorldLabel(gymGo.transform, "Nhà Thể Dục KHTN", labelFont, new Vector3(0f, 1.35f, 0f));

            BuildGymnasiumInteriorZone(chapter1, catalog, labelFont, shadowSprite, beaconDiscSp, gymEntrancePos, root);

            var findRoomGo = SpawnQuestHub(
                "Quest_RQ05_FindRoom", "HUB_CAMPUS_FIND_CLASSROOM",
                "Dãy Tòa B – C", "Thử thách tìm đúng phòng học trong khuôn viên",
                new[] { GameIds.RQ_05 }, Array.Empty<LocationShopItemSpec>(),
                null, new Vector3(-27.8f, -0.4f, 0f), 1.0f,
                "Tìm phòng · Tòa B–C", labelFont, hubModal, beaconDiscSp, root, addCollider: false);
            var findRoomCol = findRoomGo.AddComponent<BoxCollider2D>();
            findRoomCol.isTrigger = true;
            findRoomCol.size = new Vector2(3.8f, 2.0f);

            // 5. Central Pond: RQ-02 Park Exercise
            SpawnQuestHub(
                "Quest_RQ02_ParkExercise", "HUB_CAMPUS_POND",
                "Hồ Sinh Thái Trung Tâm", "Chạy bộ quanh hồ tăng Thể lực tối đa vĩnh viễn và kiếm Xu",
                new[] { GameIds.RQ_02 }, Array.Empty<LocationShopItemSpec>(),
                CampusArt + "park-jogging-sign.png", new Vector3(20.6f, -1.4f, 0f), 0.90f,
                "Hồ trung tâm", labelFont, hubModal, beaconDiscSp, root);

            // 6. Parking Lot 1: RQ-12 Motorbike Rush Hour Puzzle (trigger-only + yellow '!' beacon, no board prop)
            var parkingGo = SpawnQuestHub(
                "Quest_RQ12_ParkingLot", "HUB_CAMPUS_PARKING",
                "Bãi Giữ Xe Sinh Viên", "Xếp lại xe máy giờ tan tầm đang kẹt cứng",
                new[] { GameIds.RQ_12 }, Array.Empty<LocationShopItemSpec>(),
                null, new Vector3(-16.0f, -18.3f, 0f), 1.0f,
                "Bãi giữ xe", labelFont, hubModal, beaconDiscSp, root, addCollider: false);
            var parkCol = parkingGo.AddComponent<BoxCollider2D>();
            parkCol.isTrigger = true;
            parkCol.size = new Vector2(3.6f, 2.2f);

            // 7. Vườn Điều Courtyard: RQ-09 Make New Friends + 2 Student Props
            SpawnQuestHub(
                "Quest_RQ09_MakeFriends", "HUB_CAMPUS_VUON_DIEU",
                "Sân Vườn Điều", "Làm quen bạn mới mở rộng quan hệ sinh viên",
                new[] { GameIds.RQ_09 }, Array.Empty<LocationShopItemSpec>(),
                Ch2Art + "club-table-khtn.png", new Vector3(16.8f, 1.6f, 0f), 1.4f,
                "Sân Vườn Điều", labelFont, hubModal, beaconDiscSp, root);

            SpawnBackgroundStudent("BgStudent_Bookworm", new Vector3(15.6f, 2.5f, 0f),
                GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_FIT_CNTT,
                catalog, shadowSprite, root);
            SpawnBackgroundStudent("BgStudent_Gamer", new Vector3(18.0f, 2.5f, 0f),
                GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_BIO_POLO,
                catalog, shadowSprite, root);
            return root;
        }

        static void OpenMainGatePassage()
        {
            var gateGo = GameObject.Find("Cong truong");
            if (gateGo != null)
            {
                var existing = gateGo.GetComponents<BoxCollider2D>();
                for (int i = 0; i < existing.Length; i++)
                    Object.DestroyImmediate(existing[i]);

                var leftPost = gateGo.AddComponent<BoxCollider2D>();
                leftPost.offset = new Vector2(-4.0f, 0.25f);
                leftPost.size = new Vector2(3.8f, 0.5f);

                var rightPost = gateGo.AddComponent<BoxCollider2D>();
                rightPost.offset = new Vector2(4.0f, 0.25f);
                rightPost.size = new Vector2(3.8f, 0.5f);
            }

            var boundsGroup = GameObject.Find("05 - Ranh gioi");
            if (boundsGroup != null)
            {
                for (int i = 0; i < boundsGroup.transform.childCount; i++)
                {
                    var child = boundsGroup.transform.GetChild(i);
                    if (child.position.y < -22.0f)
                        child.position = new Vector3(child.position.x, -24.5f, child.position.z);
                }
            }
        }

        static void PatchCampusMapVisuals()
        {
            // 1b. Open tight fences & barrier colliders near VinBus 08 / Parking Lot 1 corner so player never gets snagged
            void ClearFenceBlocking(string goName)
            {
                var go = GameObject.Find(goName);
                if (go == null) return;
                var cols = go.GetComponents<Collider2D>();
                for (int i = 0; i < cols.Length; i++)
                    Object.DestroyImmediate(cols[i]);
            }
            ClearFenceBlocking("Rao bai xe 1 Nam Dong");
            ClearFenceBlocking("Rao bai xe 1 Dong");
            var signGo = GameObject.Find("Bang hieu");
            if (signGo != null)
                signGo.transform.position = new Vector3(1.6f, -19.90f, 0f);

            // 2. Extend Duong noi E - Bai xe eastwards so it meets Duong nhua cong - cuoi B4.2 (x=10.6) cleanly with zero grass gap
            void ExtendRoadStrip(string goName, Vector2 newPos, Vector2 newScale, bool scaleTexture)
            {
                var go = GameObject.Find(goName);
                if (go == null) return;
                go.transform.position = new Vector3(newPos.x, newPos.y, go.transform.position.z);
                go.transform.localScale = new Vector3(newScale.x, newScale.y, 1f);
                if (scaleTexture)
                {
                    var mr = go.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null)
                    {
                        var matCopy = new Material(mr.sharedMaterial)
                        {
                            name = $"CampusExp_{goName}",
                            mainTextureScale = newScale
                        };
                        var savedMat = Chapter1SceneBuilder.SaveOrUpdateAsset(matCopy, $"Assets/Game/Generated/CampusExp_{goName}.mat");
                        mr.sharedMaterial = savedMat;
                    }
                }
            }

            ExtendRoadStrip("Duong noi E - Bai xe", new Vector2(-13.8f, -10.8f), new Vector2(52.4f, 4.4f), true);

            // 3. Pave extra brick plaza across the western academic courtyard (Tòa A - B - C - D) down to Duong noi E - Bai xe
            var sanAndLoiDi = GameObject.Find("01 - San va loi di");
            var groundParent = sanAndLoiDi != null ? sanAndLoiDi.transform : null;
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround");
            var quad = Chapter1SceneBuilder.SaveOrUpdateAsset(new Mesh
            {
                name = "CampusExpansionQuad",
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            }, "Assets/Game/Generated/CampusExpansionQuad.asset");

            Chapter1SceneBuilder.PlaceTiled(groundParent, "CampusExp_WestBrickPlaza", new Vector2(-24.5f, -5.6f), new Vector2(44.6f, 6.0f),
                "Assets/CampusPrototype/Art/Tiles/tile-gach-32bit.png", new Vector2(44.6f, 5.8f), new Color(0.95f, 0.90f, 0.80f, 1f),
                -9002, quad, tiledShader);

            // Bó vỉa và chi tiết cỏ tính lại theo mặt lát đã nới.
            if (groundParent != null) HocKyDauTien.Prototype.Editor.CampusSceneBuilder.FinishGround(groundParent);

            // 4. Align covered walkway canopies so their curved legs sit nearly flush with the brick paths underneath
            var maiVomB42 = GameObject.Find("Mai vom B4.2");
            if (maiVomB42 != null)
            {
                maiVomB42.transform.position = new Vector3(4.0f, 8.85f, maiVomB42.transform.position.z);
                maiVomB42.transform.localScale = new Vector3(0.68f, 0.92f, 1f);
            }

            string[] horizCanopies = { "Mai vom Tay 1", "Mai vom Tay 2", "Mai vom Dong 1", "Mai vom Dong 2", "Mai vom Dong 3", "Mai vom Dong 4" };
            for (int i = 0; i < horizCanopies.Length; i++)
            {
                var cGo = GameObject.Find(horizCanopies[i]);
                if (cGo == null) continue;
                cGo.transform.position = new Vector3(cGo.transform.position.x, -6.58f, cGo.transform.position.z);
                cGo.transform.localScale = new Vector3(1f, 1.02f, 1f);
            }
        }

        static void BuildAmbientTrafficAndEasterEggs(
            GameObject sysGo,
            PlayerExplorer explorer,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset labelFont,
            TMP_FontAsset bodyFont,
            Sprite modalFrameSp,
            Sprite woodBtnNormalSp,
            Sprite shadowSprite,
            Transform parentRoot)
        {
            const string MgArt = "Assets/Game/Art/Minigames/";
            const string VehicleArt = "Assets/Game/Art/Campus/Vehicles/";
            const string EasterArt = "Assets/Game/Art/Campus/EasterEggs/";

            var trafficRoot = new GameObject("AmbientTrafficRoot").transform;
            trafficRoot.SetParent(parentRoot, false);

            var motoSideBack = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "moto-bike-side-back.png");
            var motoSideFront = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "moto-bike-side-front.png");
            var motoUp = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "moto-bike-up.png");
            var motoDownFront = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "moto-bike-down-front.png");
            var motoParkedSide = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "moto-parked-side.png");
            var helmetSide = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "helmet-side.png");
            var helmetUp = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "helmet-up.png");
            var helmetDown = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "helmet-down.png");
            var thoughtBubbleSp = AssetDatabase.LoadAssetAtPath<Sprite>(VehicleArt + "thinking-bubble-32bit.png");

            var motoSprite = motoParkedSide != null
                ? motoParkedSide
                : AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q12-motorbike-topdown.png");
            float motoScale = motoParkedSide != null ? 1.05f : 0.7f;

            // 6 dynamic commuter agents (4 to Bãi giữ xe 1 SW + 2 up Main Spine to Bãi giữ xe 2 NE!)
            // Every path strictly uses real gates & open lanes (never crosses parking fences or median planters!)
            var commuters = new[]
            {
                // 1. SW Parking Lot 1 -> around east fence (x=-4.5) -> north boulevard (y=-9.4) -> Tòa C / Library
                BuildCommuter(
                    "Commuter_ToaC", GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN,
                    new[] { new Vector3(-38f, -21.0f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(-16.0f, -15.7f, 0f) },
                    new Vector3(-28.5f, -15.7f, 0f),
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -18.5f, 0f), new Vector3(-4.5f, -18.5f, 0f), new Vector3(-4.5f, -12.1f, 0f), new Vector3(-19.0f, -12.1f, 0f), new Vector3(-19.0f, -6.5f, 0f), new Vector3(-19.0f, -1.3f, 0f) },
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(38f, -21.0f, 0f) },
                    0.3f, 7.5f, motoSprite, motoScale, catalog, shadowSprite, trafficRoot),
                // 2. SW Parking Lot 1 -> Tòa D veranda
                BuildCommuter(
                    "Commuter_ToaD", GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_FIT_CNTT,
                    new[] { new Vector3(38f, -21.0f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(-16.0f, -15.7f, 0f) },
                    new Vector3(-23.0f, -15.7f, 0f),
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -18.5f, 0f), new Vector3(-4.5f, -18.5f, 0f), new Vector3(-4.5f, -6.5f, 0f), new Vector3(-7.5f, -6.5f, 0f), new Vector3(-7.5f, -1.3f, 0f) },
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(-38f, -21.0f, 0f) },
                    2.4f, 8.0f, motoSprite, motoScale, catalog, shadowSprite, trafficRoot),
                // 3. SW Parking Lot 1 -> under D-E bridge (x=-1.75) -> Căn-tin patio
                BuildCommuter(
                    "Commuter_Canteen", GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_BIO_POLO,
                    new[] { new Vector3(-38f, -21.0f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(-16.0f, -15.7f, 0f) },
                    new Vector3(-11.0f, -15.7f, 0f),
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -18.5f, 0f), new Vector3(-4.5f, -18.5f, 0f), new Vector3(-4.5f, -6.5f, 0f), new Vector3(-1.75f, -6.5f, 0f), new Vector3(-1.75f, 6.2f, 0f), new Vector3(-7.5f, 6.2f, 0f), new Vector3(-7.5f, 10.2f, 0f) },
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(38f, -21.0f, 0f) },
                    4.8f, 7.5f, motoSprite, motoScale, catalog, shadowSprite, trafficRoot),
                // 4. SW Parking Lot 1 -> Tòa B veranda
                BuildCommuter(
                    "Commuter_ToaB", GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN_WHITE,
                    new[] { new Vector3(38f, -21.0f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(-16.0f, -15.7f, 0f) },
                    new Vector3(-33.5f, -15.7f, 0f),
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -18.5f, 0f), new Vector3(-4.5f, -18.5f, 0f), new Vector3(-4.5f, -12.1f, 0f), new Vector3(-25.0f, -12.1f, 0f), new Vector3(-25.0f, -5.8f, 0f), new Vector3(-27.8f, -1.0f, 0f) },
                    new[] { new Vector3(-16.0f, -15.7f, 0f), new Vector3(-16.0f, -21.0f, 0f), new Vector3(-38f, -21.0f, 0f) },
                    7.2f, 8.0f, motoSprite, motoScale, catalog, shadowSprite, trafficRoot),
                // 5. Main Gate -> UP Main Spine Road (x=10.6) -> NE Parking Lot 2 -> Nhà Thể Dục (Gym)!
                BuildCommuter(
                    "Commuter_Parking2_Gym", GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_JACKET,
                    new[] { new Vector3(38f, -21.0f, 0f), new Vector3(10.6f, -21.0f, 0f), new Vector3(10.6f, 22.8f, 0f), new Vector3(19.5f, 22.8f, 0f) },
                    new Vector3(24.5f, 22.8f, 0f),
                    new[] { new Vector3(18.0f, 22.8f, 0f), new Vector3(10.6f, 22.8f, 0f), new Vector3(10.6f, 7.6f, 0f), new Vector3(24.8f, 7.6f, 0f), new Vector3(24.8f, 10.2f, 0f) },
                    new[] { new Vector3(19.5f, 22.8f, 0f), new Vector3(10.6f, 22.8f, 0f), new Vector3(10.6f, -21.0f, 0f), new Vector3(-38f, -21.0f, 0f) },
                    1.2f, 7.5f, motoSprite, motoScale, catalog, shadowSprite, trafficRoot),
                // 6. Main Gate -> UP Main Spine Road (x=10.6) -> NE Parking Lot 2 -> Tòa B4.2!
                BuildCommuter(
                    "Commuter_Parking2_B42", GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_RED_POLO,
                    new[] { new Vector3(-38f, -21.0f, 0f), new Vector3(10.6f, -21.0f, 0f), new Vector3(10.6f, 22.8f, 0f), new Vector3(19.5f, 22.8f, 0f) },
                    new Vector3(30.5f, 22.8f, 0f),
                    new[] { new Vector3(18.0f, 22.8f, 0f), new Vector3(10.6f, 22.8f, 0f), new Vector3(10.6f, 10.8f, 0f), new Vector3(4.0f, 10.8f, 0f) },
                    new[] { new Vector3(19.5f, 22.8f, 0f), new Vector3(10.6f, 22.8f, 0f), new Vector3(10.6f, -21.0f, 0f), new Vector3(38f, -21.0f, 0f) },
                    5.6f, 8.0f, motoSprite, motoScale, catalog, shadowSprite, trafficRoot)
            };

            // 20 evenly distributed strolling student pedestrians covering ALL 8 zones of the 102x54 KHTN CS2 campus!
            // Half have startDelay <= 0.6f so they are ALREADY walking across every region the instant the player enters!
            var pedestrians = new[]
            {
                // --- ZONE 1: FAR WEST (Tòa A & Tòa B) ---
                BuildPedestrian(
                    "Ped_ToaAToB", GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN,
                    new[] { new Vector3(-43.5f, -1.3f, 0f), new Vector3(-35.5f, -1.3f, 0f), new Vector3(-35.5f, -5.8f, 0f), new Vector3(-25.0f, -5.8f, 0f), new Vector3(-25.0f, -1.3f, 0f) },
                    0.2f, 4.5f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_WestBackyardLoop", GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_GLASSES, GameIds.SKIN_TAN, GameIds.OUTFIT_FIT_CNTT,
                    new[] { new Vector3(-42.5f, -9.4f, 0f), new Vector3(-42.5f, -5.8f, 0f), new Vector3(-36.5f, -5.8f, 0f), new Vector3(-36.5f, 5.8f, 0f), new Vector3(-24.75f, 5.8f, 0f) },
                    0.4f, 5.0f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_NorthBehindAToC", GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_BIO_POLO,
                    new[] { new Vector3(-41.0f, 5.8f, 0f), new Vector3(-29.0f, 5.8f, 0f), new Vector3(-19.0f, 5.8f, 0f), new Vector3(-13.25f, 5.8f, 0f) },
                    1.2f, 5.0f, catalog, shadowSprite, trafficRoot),

                // --- ZONE 2: MID-WEST (Tòa C, Tòa D, Cầu nối, Mái vòm Tây) ---
                BuildPedestrian(
                    "Ped_LibraryToToaD", GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN_WHITE,
                    new[] { new Vector3(-24.75f, -1.3f, 0f), new Vector3(-19.0f, -1.3f, 0f), new Vector3(-7.5f, -1.3f, 0f), new Vector3(4.0f, -1.3f, 0f) },
                    0.3f, 4.5f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_WestCoveredWalkway", GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_JACKET,
                    new[] { new Vector3(-24.5f, -6.5f, 0f), new Vector3(-16.0f, -6.5f, 0f), new Vector3(-6.5f, -6.5f, 0f), new Vector3(10.6f, -6.5f, 0f) },
                    0.5f, 4.8f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_UnderBridgeCToCanteen", GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_RED_POLO,
                    new[] { new Vector3(-13.25f, -1.3f, 0f), new Vector3(-13.25f, 6.2f, 0f), new Vector3(-7.5f, 6.2f, 0f), new Vector3(-7.5f, 10.2f, 0f) },
                    1.6f, 5.0f, catalog, shadowSprite, trafficRoot),

                // --- ZONE 3: NORTH-CENTER (Căn-tin, Hành lang E-B4.2, Tòa B4.2) ---
                BuildPedestrian(
                    "Ped_CanteenToB42", GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_FIT_CNTT,
                    new[] { new Vector3(-10.5f, 10.2f, 0f), new Vector3(-7.5f, 10.2f, 0f), new Vector3(4.0f, 10.8f, 0f), new Vector3(10.6f, 10.8f, 0f) },
                    0.2f, 4.5f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_ToaEToB42Corridor", GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN,
                    new[] { new Vector3(4.0f, 4.2f, 0f), new Vector3(4.0f, 8.6f, 0f), new Vector3(4.0f, 11.2f, 0f), new Vector3(-1.8f, 10.8f, 0f) },
                    0.5f, 4.8f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_NorthBackyardDToSpine", GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_KHTN_WHITE,
                    new[] { new Vector3(-18.0f, 6.2f, 0f), new Vector3(-7.5f, 6.2f, 0f), new Vector3(4.0f, 6.2f, 0f), new Vector3(10.6f, 6.2f, 0f) },
                    2.0f, 5.2f, catalog, shadowSprite, trafficRoot),

                // --- ZONE 4: NORTH-EAST (Nhà Thể Dục, Khu Bắc Hồ, Đường Bãi xe 2) ---
                BuildPedestrian(
                    "Ped_GymPatioWalk", GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_BIO_POLO,
                    new[] { new Vector3(16.5f, 10.2f, 0f), new Vector3(24.8f, 10.2f, 0f), new Vector3(33.5f, 10.2f, 0f), new Vector3(33.5f, 6.8f, 0f) },
                    0.3f, 4.5f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_SpineToGymPath", GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_GLASSES, GameIds.SKIN_TAN, GameIds.OUTFIT_RED_POLO,
                    new[] { new Vector3(10.6f, 16.5f, 0f), new Vector3(10.6f, 7.6f, 0f), new Vector3(24.8f, 7.6f, 0f), new Vector3(24.8f, 10.2f, 0f) },
                    0.6f, 5.0f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_NorthSpineToParking2", GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_JACKET,
                    new[] { new Vector3(10.6f, 11.5f, 0f), new Vector3(10.6f, 22.8f, 0f), new Vector3(17.2f, 22.8f, 0f) },
                    1.5f, 5.0f, catalog, shadowSprite, trafficRoot),

                // --- ZONE 5: CENTER-EAST (Sân Vườn Điều & Lối dạo quanh Hồ Sinh Thái) ---
                BuildPedestrian(
                    "Ped_PondNorthAndWest", GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN,
                    new[] { new Vector3(11.6f, 6.8f, 0f), new Vector3(20.4f, 6.8f, 0f), new Vector3(29.8f, 6.8f, 0f), new Vector3(29.8f, -2.2f, 0f) },
                    0.2f, 4.5f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_PondSouthStroll", GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN_WHITE,
                    new[] { new Vector3(11.6f, -4.0f, 0f), new Vector3(20.6f, -4.0f, 0f), new Vector3(29.6f, -4.0f, 0f), new Vector3(29.6f, 4.5f, 0f) },
                    0.5f, 5.0f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_VuonDieuCenter", GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_FIT_CNTT,
                    new[] { new Vector3(11.4f, 1.6f, 0f), new Vector3(13.6f, 1.6f, 0f), new Vector3(16.8f, 1.6f, 0f), new Vector3(16.8f, 3.8f, 0f) },
                    1.8f, 5.0f, catalog, shadowSprite, trafficRoot),

                // --- ZONE 6: FAR EAST (Tòa F, Tòa G, Mái vòm Đông) ---
                BuildPedestrian(
                    "Ped_ToaFToGVeranda", GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_RED_POLO,
                    new[] { new Vector3(29.8f, -1.3f, 0f), new Vector3(36.0f, -1.3f, 0f), new Vector3(46.0f, -1.3f, 0f), new Vector3(46.0f, -6.5f, 0f) },
                    0.3f, 4.5f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_EastCoveredWalkway", GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_BIO_POLO,
                    new[] { new Vector3(11.6f, -6.5f, 0f), new Vector3(24.5f, -6.5f, 0f), new Vector3(37.5f, -6.5f, 0f), new Vector3(45.5f, -6.5f, 0f) },
                    0.4f, 4.8f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_FarEastNorthLoop", GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_JACKET,
                    new[] { new Vector3(39.6f, -1.3f, 0f), new Vector3(39.6f, 5.8f, 0f), new Vector3(34.0f, 9.2f, 0f), new Vector3(24.8f, 9.2f, 0f) },
                    1.4f, 5.0f, catalog, shadowSprite, trafficRoot),

                // --- ZONE 7 & 8: SOUTH-EAST (Tòa Điều Hành) & WEST BOULEVARD ---
                BuildPedestrian(
                    "Ped_SpineToAdmin", GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN,
                    new[] { new Vector3(11.0f, -14.5f, 0f), new Vector3(11.0f, -19.2f, 0f), new Vector3(28.5f, -19.2f, 0f), new Vector3(28.5f, -11.8f, 0f) },
                    0.4f, 4.8f, catalog, shadowSprite, trafficRoot),
                BuildPedestrian(
                    "Ped_BoulevardNorthLane", GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_KHTN_WHITE,
                    new[] { new Vector3(-37.0f, -9.4f, 0f), new Vector3(-20.0f, -9.4f, 0f), new Vector3(-4.0f, -9.4f, 0f), new Vector3(10.6f, -9.4f, 0f) },
                    0.5f, 4.8f, catalog, shadowSprite, trafficRoot)
            };

            var trafficCtrl = sysGo.AddComponent<CampusAmbientTrafficController>();
            trafficCtrl.ConfigureAgents(commuters, pedestrians);
            trafficCtrl.ConfigureVisualAssets(
                catalog,
                motoSideBack, motoSideFront, motoUp, motoDownFront, motoParkedSide,
                helmetSide, helmetUp, helmetDown,
                thoughtBubbleSp, labelFont);

            // Aura Farming rainy-day walker (Parking Lot 1 end-to-end)
            var auraVisual = CharacterCreateSceneBuilder.CreateLayeredCharacter(
                "Student_AuraFarming", new Vector3(-36.5f, -15.7f, 0f), 1.12f, shadowSprite);
            auraVisual.transform.SetParent(parentRoot, true);
            if (catalog != null)
            {
                auraVisual.ApplyProfile(new PlayerProfile
                {
                    playerName = "AuraFarming",
                    gender = GenderId.Male,
                    hairId = GameIds.HAIR_MALE_BUZZ,
                    eyeId = GameIds.EYE_GLASSES,
                    skinId = GameIds.SKIN_TAN,
                    outfitId = GameIds.OUTFIT_FIT_CNTT
                }, catalog);
                auraVisual.SetPose(2, false, 0);
            }
            auraVisual.gameObject.SetActive(false);

            var weatherCtrl = sysGo.AddComponent<CampusWeatherAndEasterEggsController>();
            weatherCtrl.Configure(
                explorer,
                auraVisual,
                labelFont,
                shadowSprite,
                AssetDatabase.LoadAssetAtPath<Sprite>(EasterArt + "easter-mu-student.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(EasterArt + "easter-t1-faker-wheelchair.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(EasterArt + "easter-ronaldo-student.png"));
            weatherCtrl.ConfigureDialogueUi(bodyFont, modalFrameSp, woodBtnNormalSp);

            var muFrames = new Sprite[4];
            var t1Frames = new Sprite[4];
            var ronaldoFrames = new Sprite[4];
            for (int f = 0; f < 4; f++)
            {
                muFrames[f] = AssetDatabase.LoadAssetAtPath<Sprite>($"{EasterArt}easter-mu-walk-{f}.png");
                t1Frames[f] = AssetDatabase.LoadAssetAtPath<Sprite>($"{EasterArt}easter-t1-walk-{f}.png");
                ronaldoFrames[f] = AssetDatabase.LoadAssetAtPath<Sprite>($"{EasterArt}easter-ronaldo-walk-{f}.png");
            }
            weatherCtrl.ConfigureWalkFrames(muFrames, t1Frames, ronaldoFrames);

            // Special NPC near Canteen: Phùng Thanh Độ (Độ Mixi) lookalike selling khô gà
            var doMixiPos = new Vector3(-2.4f, 10.6f, 0f);
            var doMixiVisual = CharacterCreateSceneBuilder.CreateLayeredCharacter(
                "NPC_DoMixi_KhoGa", doMixiPos, 1.14f, shadowSprite);
            doMixiVisual.transform.SetParent(parentRoot, true);
            if (catalog != null)
            {
                doMixiVisual.ApplyProfile(new PlayerProfile
                {
                    playerName = "Anh Độ",
                    gender = GenderId.Male,
                    hairId = GameIds.HAIR_MALE_BUZZ,
                    eyeId = GameIds.EYE_GLASSES,
                    skinId = GameIds.SKIN_TAN,
                    outfitId = GameIds.OUTFIT_JACKET
                }, catalog);
                doMixiVisual.SetPose(0, false, 0);
                doMixiVisual.SetBaseSortingOrder(Mathf.RoundToInt(-doMixiPos.y * 100f));
            }
            var doMixiCol = doMixiVisual.gameObject.AddComponent<BoxCollider2D>();
            doMixiCol.isTrigger = true;
            doMixiCol.size = new Vector2(1.8f, 2.0f);
            doMixiVisual.gameObject.AddComponent<CampusSpecialNpcInteractable>().Configure(
                "NPC_DOMIXI_KHOGA",
                "Anh Độ (Bán Khô Gà)",
                "Nói chuyện với anh bán khô gà (E)",
                new[]
                {
                    "Hế lô các bạn sinh viên KHTN nhé! Làm bịch khô gà lá chanh ăn lấy sức chạy deadline không em ơi?",
                    "Anh em hay bảo nhìn anh giống Độ Mixi — Tộc trưởng livestream vừa mặn mà lại thương anh em sinh viên tụi mình lắm đấy!"
                },
                weatherCtrl);
            AddWorldLabel(doMixiVisual.transform, "Anh Độ · Khô Gà", labelFont, new Vector3(0f, 1.78f, 0f));

            SpawnStationVisual("Prop_DoMixi_KhoGaStall", "Assets/Game/Art/Campus/canteen-food-counter.png",
                new Vector3(-2.4f, 10.05f, 0f), 1.35f, false, parentRoot);
        }

        static CampusAmbientTrafficController.CommuterAgent BuildCommuter(
            string id,
            GenderId gender, string hairId, string eyeId, string skinId, string outfitId,
            Vector3[] approachPath,
            Vector3 parkSpot,
            Vector3[] walkToBuildingPath,
            Vector3[] exitPath,
            float startDelay,
            float stayDuration,
            Sprite motoSprite,
            float motoScale,
            CharacterAppearanceCatalog catalog,
            Sprite shadowSprite,
            Transform parent)
        {
            var motoGo = new GameObject(id + "_Bike");
            motoGo.transform.SetParent(parent, false);
            motoGo.transform.localScale = new Vector3(motoScale, motoScale, 1f);
            var motoSr = motoGo.AddComponent<SpriteRenderer>();
            motoSr.sprite = motoSprite;

            var frontShieldGo = new GameObject("BikeFrontShield");
            frontShieldGo.transform.SetParent(motoGo.transform, false);
            var motoFrontSr = frontShieldGo.AddComponent<SpriteRenderer>();
            frontShieldGo.SetActive(false);

            if (shadowSprite != null)
            {
                var bikeSh = new GameObject("BikeShadow");
                bikeSh.transform.SetParent(motoGo.transform, false);
                bikeSh.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                bikeSh.transform.localScale = new Vector3(1.55f, 0.55f, 1f);
                var shSr = bikeSh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(0.06f, 0.07f, 0.09f, 0.45f);
                shSr.sortingOrder = -8400;
            }
            motoGo.SetActive(false);

            var visual = CharacterCreateSceneBuilder.CreateLayeredCharacter(id, parkSpot, 1.12f, shadowSprite);
            visual.transform.SetParent(parent, true);
            if (catalog != null)
            {
                visual.ApplyProfile(new PlayerProfile
                {
                    playerName = id,
                    gender = gender,
                    hairId = hairId,
                    eyeId = eyeId,
                    skinId = skinId,
                    outfitId = outfitId
                }, catalog);
                visual.SetPose(0, false, 0);
            }
            visual.gameObject.SetActive(false);

            return new CampusAmbientTrafficController.CommuterAgent
            {
                label = id,
                studentVisual = visual,
                motorbikeGo = motoGo,
                motorbikeSr = motoSr,
                motorbikeFrontSr = motoFrontSr,
                bikeApproachPath = approachPath,
                parkSpot = parkSpot,
                walkToBuildingPath = walkToBuildingPath,
                bikeExitPath = exitPath,
                startDelay = startDelay,
                stayDuration = stayDuration
            };
        }

        static CampusAmbientTrafficController.PedestrianAgent BuildPedestrian(
            string id,
            GenderId gender, string hairId, string eyeId, string skinId, string outfitId,
            Vector3[] outboundPath,
            float startDelay,
            float stayDuration,
            CharacterAppearanceCatalog catalog,
            Sprite shadowSprite,
            Transform parent)
        {
            var visual = CharacterCreateSceneBuilder.CreateLayeredCharacter(id, outboundPath[0], 1.12f, shadowSprite);
            visual.transform.SetParent(parent, true);
            if (catalog != null)
            {
                visual.ApplyProfile(new PlayerProfile
                {
                    playerName = id,
                    gender = gender,
                    hairId = hairId,
                    eyeId = eyeId,
                    skinId = skinId,
                    outfitId = outfitId
                }, catalog);
                visual.SetPose(0, false, 0);
            }
            visual.gameObject.SetActive(false);

            return new CampusAmbientTrafficController.PedestrianAgent
            {
                label = id,
                studentVisual = visual,
                outboundPath = outboundPath,
                startDelay = startDelay,
                stayDuration = stayDuration
            };
        }

        static GameObject SpawnQuestHub(
            string goName,
            string hubId,
            string locationTitle,
            string locationSubtitle,
            string[] questIds,
            LocationShopItemSpec[] shopItems,
            string spritePath,
            Vector3 pos,
            float targetWidth,
            string worldLabel,
            TMP_FontAsset font,
            LocationHubModalUI hubModal,
            Sprite beaconDiscSp,
            Transform parent,
            bool addCollider = true)
        {
            var go = string.IsNullOrEmpty(spritePath)
                ? new GameObject(goName)
                : SpawnStationVisual(goName, spritePath, pos, targetWidth, addCollider, parent);

            if (string.IsNullOrEmpty(spritePath))
            {
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
            }

            var sr = go.GetComponent<SpriteRenderer>();
            float sy = Mathf.Abs(go.transform.localScale.y) > 0.001f ? go.transform.localScale.y : 1f;
            float spriteTopWorld = (sr != null && sr.sprite != null) ? sr.sprite.bounds.max.y * sy : 0.9f;

            var beacon = go.AddComponent<WorldQuestBeacon>();
            beacon.Configure(questIds, new Vector3(0f, (spriteTopWorld + 0.55f) / sy, -0.05f), font, beaconDiscSp);

            go.AddComponent<LocationHubInteractable>().Configure(
                hubId, locationTitle, locationSubtitle, questIds, shopItems, hubModal, beacon);

            AddWorldLabel(go.transform, worldLabel, font, new Vector3(0f, spriteTopWorld + 1.25f, 0f));
            return go;
        }

        static GameObject SpawnStationVisual(
            string name, string spritePath, Vector3 pos, float targetWidth, bool addCollider, Transform parent)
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
                float scale = targetWidth / sp.bounds.size.x;
                go.transform.localScale = new Vector3(scale, scale, 1f);
            }

            if (addCollider && sp != null)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(sp.bounds.size.x * 0.85f, sp.bounds.size.y * 0.45f);
                col.offset = new Vector2(0f, sp.bounds.min.y + sp.bounds.size.y * 0.25f);
            }

            return go;
        }

        static TextMeshPro AddWorldLabel(Transform parent, string text, TMP_FontAsset font, Vector3 localOffset)
        {
            var lblGo = new GameObject("WorldStatusLabel");
            lblGo.transform.SetParent(parent, false);
            lblGo.transform.position = parent.position + localOffset;
            float invX = Mathf.Abs(parent.localScale.x) > 0.001f ? 1f / parent.localScale.x : 1f;
            float invY = Mathf.Abs(parent.localScale.y) > 0.001f ? 1f / parent.localScale.y : 1f;
            lblGo.transform.localScale = new Vector3(invX, invY, 1f);

            var tmp = lblGo.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 3.0f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.99f, 0.97f, 0.91f, 1f);
            tmp.outlineWidth = 0.36f;
            tmp.outlineColor = new Color(0.12f, 0.08f, 0.04f, 1f);
            tmp.sortingOrder = 25000;
            tmp.rectTransform.sizeDelta = new Vector2(5.2f, 1.4f);
            return tmp;
        }

        static void SpawnBackgroundStudent(
            string name, Vector3 pos,
            GenderId gender, string hairId, string eyeId, string skinId, string outfitId,
            CharacterAppearanceCatalog catalog, Sprite shadowSprite, Transform parent)
        {
            var visual = CharacterCreateSceneBuilder.CreateLayeredCharacter(name, pos, 1.12f, shadowSprite);
            visual.transform.SetParent(parent, true);
            if (catalog != null)
            {
                visual.ApplyProfile(new PlayerProfile
                {
                    playerName = name,
                    gender = gender,
                    hairId = hairId,
                    eyeId = eyeId,
                    skinId = skinId,
                    outfitId = outfitId
                }, catalog);
                visual.SetPose(0, false, 0);
                visual.SetBaseSortingOrder(Mathf.RoundToInt(-pos.y * 100f));
            }
        }

        static void BuildBusReturnModal(
            Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            out GameObject root, out TextMeshProUGUI infoTxt,
            out Button boardBtn, out TextMeshProUGUI boardLbl, out Button closeBtn)
        {
            var dim = UiFactory.CreatePanel("CampusBus08Modal", canvasRoot, new Color(0.08f, 0.06f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            root = dim.gameObject;

            var inner = CozyFrameBuilder.Modal(dim.transform, "BusBox", "Trạm VinBus 08", 560f, displayBold, bodyFont, out infoTxt);
            boardBtn = CozyFrameBuilder.Choice(inner, "BtnBoardBus", "Về xóm trọ", displayBold, true, out boardLbl);
            closeBtn = CozyFrameBuilder.Close(inner, "BtnCloseBus", displayBold);

            root.SetActive(false);
        }

        internal static void EnsureGymTextureImportSettings()
        {
            const string friendsDir = "Assets/Game/Resources/Minigames/Friends";
            if (Directory.Exists(friendsDir))
            {
                foreach (string file in Directory.GetFiles(friendsDir, "caro-*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool isTile = assetPath.EndsWith("caro-stone-tile.png");
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                    if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    TextureWrapMode desiredWrap = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    if (imp.wrapMode != desiredWrap) { imp.wrapMode = desiredWrap; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
            }

            const string gymDir = "Assets/Game/Resources/Minigames/Gym";
            if (!Directory.Exists(gymDir)) return;
            foreach (string file in Directory.GetFiles(gymDir, "*.png"))
            {
                string assetPath = file.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;
                bool isTile = assetPath.EndsWith("gym-floor-blue.png")
                    || assetPath.EndsWith("gym-floor-teal.png")
                    || assetPath.EndsWith("gym-wall-section.png");
                bool isTeacher = assetPath.Contains("teacher-");
                bool changed = false;
                if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                if (Mathf.Abs(imp.spritePixelsPerUnit - 48f) > 0.1f) { imp.spritePixelsPerUnit = 48f; changed = true; }
                TextureWrapMode desiredWrap = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (imp.wrapMode != desiredWrap) { imp.wrapMode = desiredWrap; changed = true; }
                if (isTeacher)
                {
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 4f / 80f);
                    imp.SetTextureSettings(settings);
                    changed = true;
                }
                if (changed) imp.SaveAndReimport();
            }

            const string libDir = "Assets/Game/Resources/Library";
            if (Directory.Exists(libDir))
            {
                foreach (string file in Directory.GetFiles(libDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool isTile = assetPath.EndsWith("lib-tile-floor.png")
                        || assetPath.EndsWith("lib-wall-section.png");
                    bool isBottomPivotProp = !isTile
                        && !assetPath.EndsWith("lib-held-book.png")
                        && !assetPath.EndsWith("lib-flag-bunting.png");
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                    if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (Mathf.Abs(imp.spritePixelsPerUnit - 48f) > 0.1f) { imp.spritePixelsPerUnit = 48f; changed = true; }
                    TextureWrapMode desiredWrap = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    if (imp.wrapMode != desiredWrap) { imp.wrapMode = desiredWrap; changed = true; }
                    if (isBottomPivotProp)
                    {
                        var settings = new TextureImporterSettings();
                        imp.ReadTextureSettings(settings);
                        Vector2 desiredPivot = assetPath.EndsWith("lib-npc-librarian.png")
                            ? new Vector2(0.5f, 2f / 84f)
                            : new Vector2(0.5f, 0f);
                        if (settings.spriteAlignment != (int)SpriteAlignment.Custom || (settings.spritePivot - desiredPivot).sqrMagnitude > 0.0001f)
                        {
                            settings.spriteAlignment = (int)SpriteAlignment.Custom;
                            settings.spritePivot = desiredPivot;
                            imp.SetTextureSettings(settings);
                            changed = true;
                        }
                    }
                    if (changed) imp.SaveAndReimport();
                }
            }

            const string badmintonDir = "Assets/Game/Resources/Minigames/Badminton";
            if (Directory.Exists(badmintonDir))
            {
                foreach (string file in Directory.GetFiles(badmintonDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool isTile = assetPath.EndsWith("park-court-tile.png");
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                    if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
                    if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                    if (Mathf.Abs(imp.spritePixelsPerUnit - 48f) > 0.1f) { imp.spritePixelsPerUnit = 48f; changed = true; }
                    TextureWrapMode desiredWrap = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                    if (imp.wrapMode != desiredWrap) { imp.wrapMode = desiredWrap; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
            }

            const string classroomDir = "Assets/Game/Resources/Minigames/Classroom";
            if (Directory.Exists(classroomDir))
            {
                foreach (string file in Directory.GetFiles(classroomDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    string fileName = Path.GetFileName(assetPath);
                    if (!fileName.StartsWith("decor-") && !fileName.StartsWith("seated-back-"))
                        continue;
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                    if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
                    if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                    if (Mathf.Abs(imp.spritePixelsPerUnit - 48f) > 0.1f) { imp.spritePixelsPerUnit = 48f; changed = true; }
                    if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
            }

            const string cafeDir = "Assets/Game/Resources/Minigames/SidewalkCafe";
            if (Directory.Exists(cafeDir))
            {
                foreach (string file in Directory.GetFiles(cafeDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool isBackdrop = assetPath.EndsWith("cafe-backdrop.png") || assetPath.EndsWith("cafe-backdrop-day.png");
                    bool isPropOrChar = !isBackdrop;
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                    if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
                    FilterMode desiredFilter = isBackdrop ? FilterMode.Bilinear : FilterMode.Point;
                    if (imp.filterMode != desiredFilter) { imp.filterMode = desiredFilter; changed = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                    if (Mathf.Abs(imp.spritePixelsPerUnit - 48f) > 0.1f) { imp.spritePixelsPerUnit = 48f; changed = true; }
                    if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
                    if (isPropOrChar)
                    {
                        var settings = new TextureImporterSettings();
                        imp.ReadTextureSettings(settings);
                        Vector2 desiredPivot = new Vector2(0.5f, 0f);
                        if (settings.spriteAlignment != (int)SpriteAlignment.Custom || (settings.spritePivot - desiredPivot).sqrMagnitude > 0.0001f)
                        {
                            settings.spriteAlignment = (int)SpriteAlignment.Custom;
                            settings.spritePivot = desiredPivot;
                            imp.SetTextureSettings(settings);
                            changed = true;
                        }
                    }
                    else
                    {
                        var settings = new TextureImporterSettings();
                        imp.ReadTextureSettings(settings);
                        if (settings.spriteAlignment != (int)SpriteAlignment.Center)
                        {
                            settings.spriteAlignment = (int)SpriteAlignment.Center;
                            imp.SetTextureSettings(settings);
                            changed = true;
                        }
                    }
                    if (changed) imp.SaveAndReimport();
                }
            }

            const string parkingDir = "Assets/Game/Resources/Minigames/Parking";
            if (Directory.Exists(parkingDir))
            {
                foreach (string file in Directory.GetFiles(parkingDir, "*.png"))
                {
                    string assetPath = file.Replace('\\', '/');
                    var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (imp == null) continue;
                    bool changed = false;
                    if (imp.textureType != TextureImporterType.Sprite) { imp.textureType = TextureImporterType.Sprite; changed = true; }
                    if (imp.spriteImportMode != SpriteImportMode.Single) { imp.spriteImportMode = SpriteImportMode.Single; changed = true; }
                    if (imp.filterMode != FilterMode.Point) { imp.filterMode = FilterMode.Point; changed = true; }
                    if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                    if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                    if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                    if (Mathf.Abs(imp.spritePixelsPerUnit - 48f) > 0.1f) { imp.spritePixelsPerUnit = 48f; changed = true; }
                    if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
                    if (changed) imp.SaveAndReimport();
                }
            }
        }

        static void BuildGymnasiumInteriorZone(
            Chapter1Controller chapter1,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset labelFont,
            Sprite shadowSprite,
            Sprite beaconDiscSp,
            Vector3 exteriorReturnPos,
            Transform parentRoot)
        {
            const float cx = 340f;
            const string GymRes = "Assets/Game/Resources/Minigames/Gym/";
            var root = new GameObject("Zone_Gymnasium_Interior").transform;
            root.SetParent(parentRoot, false);

            var quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            // MUST use CampusTiledGround.shader (same URP 2D tiled shader as Chapter1SceneBuilder!) so walls & floors render crisply!
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround")
                ?? Shader.Find("Sprites/Default");
            var colorShader = Shader.Find("Sprites/Default") ?? tiledShader;

            // 1. Spacious 34x16 Gymnasium Hall: Outer slate frame + Tiled Teal Safety Border + Tiled Glossy Blue Court Floor
            SpawnGymQuad(root, "GymOuterFrame", new Vector2(cx, 1.5f), new Vector2(38.0f, 20.0f),
                new Color(0.09f, 0.15f, 0.22f, 1f), -9300, quadMesh, colorShader);
            SpawnGymTiledQuad(root, "GymTealBorder", new Vector2(cx, -0.3f), new Vector2(34.0f, 13.6f),
                GymRes + "gym-floor-teal.png", new Vector2(14f, 6f), -9150, quadMesh, tiledShader);
            SpawnGymTiledQuad(root, "GymBlueFloor", new Vector2(cx, -0.3f), new Vector2(30.8f, 11.4f),
                GymRes + "gym-floor-blue.png", new Vector2(12f, 4.8f), -9000, quadMesh, tiledShader);

            // 2. Crisp white court lines (outer court boundary, 3-zone dividers, futsal penalty box, basketball key)
            Color lineCol = new Color(0.97f, 0.99f, 1f, 0.92f);
            SpawnGymQuad(root, "Line_Top", new Vector2(cx, 5.25f), new Vector2(30.6f, 0.11f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_Bottom", new Vector2(cx, -5.85f), new Vector2(30.6f, 0.11f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_Left", new Vector2(cx - 15.25f, -0.3f), new Vector2(0.11f, 11.2f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_Right", new Vector2(cx + 15.25f, -0.3f), new Vector2(0.11f, 11.2f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_Div1", new Vector2(cx - 5.2f, -0.3f), new Vector2(0.10f, 11.1f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_Div2", new Vector2(cx + 5.2f, -0.3f), new Vector2(0.10f, 11.1f), lineCol, -8920, quadMesh, colorShader);
            // Futsal box (left)
            SpawnGymQuad(root, "Line_FutsalBoxBot", new Vector2(cx - 10.6f, 1.3f), new Vector2(6.8f, 0.10f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_FutsalBoxL", new Vector2(cx - 14.0f, 3.25f), new Vector2(0.10f, 4.0f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_FutsalBoxR", new Vector2(cx - 7.2f, 3.25f), new Vector2(0.10f, 4.0f), lineCol, -8920, quadMesh, colorShader);
            // Basketball key (right)
            SpawnGymQuad(root, "Line_BBKeyBot", new Vector2(cx + 10.6f, 1.0f), new Vector2(5.8f, 0.10f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_BBKeyL", new Vector2(cx + 7.7f, 3.1f), new Vector2(0.10f, 4.3f), lineCol, -8920, quadMesh, colorShader);
            SpawnGymQuad(root, "Line_BBKeyR", new Vector2(cx + 13.5f, 3.1f), new Vector2(0.10f, 4.3f), lineCol, -8920, quadMesh, colorShader);

            // 3. North Wall Strip using CampusTiledGround.shader (HCMUS blue wainscot + pale icy wall + sunlit clerestory windows)
            SpawnGymTiledQuad(root, "GymNorthWall", new Vector2(cx, 8.2f), new Vector2(34.0f, 4.6f),
                GymRes + "gym-wall-section.png", new Vector2(3.0f, 1f), -8500, quadMesh, tiledShader);

            // 4. Wall-mounted props & floor equipment across all 3 zones
            var scoreProp = SpawnStationVisual("GymProp_Scoreboard", GymRes + "prop-scoreboard.png",
                new Vector3(cx, 7.65f, 0f), 2.8f, false, root);
            if (scoreProp != null && scoreProp.TryGetComponent<SpriteRenderer>(out var sbSr)) sbSr.sortingOrder = -8350;

            var mirrorProp = SpawnStationVisual("GymProp_AerobicMirror", GymRes + "prop-mirror.png",
                new Vector3(cx, 6.25f, 0f), 4.4f, false, root);
            if (mirrorProp != null && mirrorProp.TryGetComponent<SpriteRenderer>(out var mirSr)) mirSr.sortingOrder = -8340;

            // Left zone (Futsal)
            SpawnStationVisual("GymProp_FutsalGoal", GymRes + "prop-futsal-goal.png",
                new Vector3(cx - 10.6f, 4.95f, 0f), 4.6f, true, root);
            SpawnStationVisual("GymProp_ConesCooler", GymRes + "prop-cones-cooler.png",
                new Vector3(cx - 14.3f, 2.3f, 0f), 2.1f, true, root);
            SpawnStationVisual("GymProp_BenchLeft", GymRes + "prop-bench.png",
                new Vector3(cx - 13.4f, -3.5f, 0f), 3.2f, true, root);

            // Center zone (Aerobic)
            SpawnStationVisual("GymProp_SpeakerLeft", GymRes + "prop-speaker-mats.png",
                new Vector3(cx - 3.3f, 4.85f, 0f), 2.3f, true, root);
            SpawnStationVisual("GymProp_SpeakerRight", GymRes + "prop-speaker-mats.png",
                new Vector3(cx + 3.3f, 4.85f, 0f), 2.3f, true, root);

            // Right zone (Basketball)
            var hoopProp = SpawnStationVisual("GymProp_BasketballHoop", GymRes + "prop-basketball-hoop.png",
                new Vector3(cx + 10.6f, 6.15f, 0f), 3.4f, false, root);
            if (hoopProp != null && hoopProp.TryGetComponent<SpriteRenderer>(out var hSr)) hSr.sortingOrder = -8300;
            SpawnStationVisual("GymProp_BallCage", GymRes + "prop-ball-cage.png",
                new Vector3(cx + 14.3f, 3.2f, 0f), 2.3f, true, root);
            SpawnStationVisual("GymProp_BenchRight", GymRes + "prop-bench.png",
                new Vector3(cx + 13.4f, -3.5f, 0f), 3.2f, true, root);

            // 5. Three Custom-Art PE Teacher NPCs (NOT recycled student avatars!)
            SpawnCustomGymTeacher("GymTeacher_Futsal", "PORTAL_GYM_PENALTY",
                "Thầy Hùng — Đá Penalty", "Thầy Hùng · Penalty", GameIds.RQ_13,
                GymRes + "teacher-futsal.png", new Vector3(cx - 10.6f, 1.85f, 0f),
                labelFont, shadowSprite, beaconDiscSp, root);

            SpawnCustomGymTeacher("GymTeacher_Aerobic", "PORTAL_GYM_AEROBIC",
                "Cô Mai — Nhảy Aerobic", "Cô Mai · Aerobic", GameIds.RQ_15,
                GymRes + "teacher-aerobic.png", new Vector3(cx, 2.75f, 0f),
                labelFont, shadowSprite, beaconDiscSp, root);

            SpawnCustomGymTeacher("GymTeacher_Basketball", "PORTAL_GYM_BASKETBALL",
                "Thầy Tuấn — Ném Bóng Rổ", "Thầy Tuấn · Bóng Rổ", GameIds.RQ_14,
                GymRes + "teacher-basketball.png", new Vector3(cx + 10.6f, 1.85f, 0f),
                labelFont, shadowSprite, beaconDiscSp, root);

            // 6. Animated students exercising / patrolling inside the gymnasium (no frozen statues!)
            SpawnGymActiveStudent("GymStudent_Aerobic1", new Vector3(cx - 2.6f, 0.7f, 0f),
                GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN,
                GymAmbientStudentActivity.ActivityMode.AerobicWarmup, Vector3.zero, 1.5f, 0.0f, catalog, shadowSprite, root);
            SpawnGymActiveStudent("GymStudent_Aerobic2", new Vector3(cx + 2.6f, 0.7f, 0f),
                GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_FIT_CNTT,
                GymAmbientStudentActivity.ActivityMode.AerobicWarmup, Vector3.zero, 1.5f, 0.0f, catalog, shadowSprite, root);
            SpawnGymActiveStudent("GymStudent_Aerobic3", new Vector3(cx - 3.6f, -1.3f, 0f),
                GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_RED_POLO,
                GymAmbientStudentActivity.ActivityMode.AerobicWarmup, Vector3.zero, 1.5f, 0.0f, catalog, shadowSprite, root);
            SpawnGymActiveStudent("GymStudent_Aerobic4", new Vector3(cx - 1.3f, -1.3f, 0f),
                GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_BIO_POLO,
                GymAmbientStudentActivity.ActivityMode.AerobicWarmup, Vector3.zero, 1.5f, 0.0f, catalog, shadowSprite, root);
            SpawnGymActiveStudent("GymStudent_Aerobic5", new Vector3(cx + 1.3f, -1.3f, 0f),
                GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_KHTN_WHITE,
                GymAmbientStudentActivity.ActivityMode.AerobicWarmup, Vector3.zero, 1.5f, 0.0f, catalog, shadowSprite, root);
            SpawnGymActiveStudent("GymStudent_Aerobic6", new Vector3(cx + 3.6f, -1.3f, 0f),
                GenderId.Female, GameIds.HAIR_FEMALE_LONG, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_JACKET,
                GymAmbientStudentActivity.ActivityMode.AerobicWarmup, Vector3.zero, 1.5f, 0.0f, catalog, shadowSprite, root);

            SpawnGymActiveStudent("GymStudent_FutsalWatch", new Vector3(cx - 13.8f, -2.4f, 0f),
                GenderId.Male, GameIds.HAIR_MALE_BUZZ, GameIds.EYE_ROUND, GameIds.SKIN_LIGHT, GameIds.OUTFIT_RED_POLO,
                GymAmbientStudentActivity.ActivityMode.SidelinePatrol, new Vector3(0f, 3.6f, 0f), 1.75f, 0.4f, catalog, shadowSprite, root);
            SpawnGymActiveStudent("GymStudent_BBWatch", new Vector3(cx + 13.8f, -2.4f, 0f),
                GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_BIO_POLO,
                GymAmbientStudentActivity.ActivityMode.SidelinePatrol, new Vector3(0f, 3.8f, 0f), 1.65f, 1.1f, catalog, shadowSprite, root);

            // 7. South Exit Door back to Scene_Campus exterior
            var exitGo = new GameObject("Portal_Gym_Exit");
            exitGo.transform.SetParent(root, false);
            exitGo.transform.position = new Vector3(cx, -5.85f, 0f);
            var matMarker = new GameObject("ExitFloorMarker");
            matMarker.transform.SetParent(exitGo.transform, false);
            var mSr = matMarker.AddComponent<SpriteRenderer>();
            mSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            mSr.color = new Color(0.95f, 0.78f, 0.36f, 0.92f);
            mSr.sortingOrder = -8800;
            exitGo.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_GYM_EXIT", "Ra sân trường KHTN (E / Click)",
                Chapter1Zone.CourtyardArea01,
                new Vector3(exteriorReturnPos.x, exteriorReturnPos.y - 1.2f, 0f), chapter1);
            var exitCol = exitGo.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = new Vector2(4.0f, 1.5f);
            AddWorldLabel(exitGo.transform, "Lối ra sân trường", labelFont, new Vector3(0f, 0.85f, 0f));

            // 8. Solid room boundaries (matches spacious 34x16 hall)
            CreateGymBoundary(root, "Gym_North", new Vector2(cx, 6.05f), new Vector2(36f, 1.0f));
            CreateGymBoundary(root, "Gym_South", new Vector2(cx, -6.85f), new Vector2(36f, 1.0f));
            CreateGymBoundary(root, "Gym_West", new Vector2(cx - 16.5f, 0f), new Vector2(1.0f, 16f));
            CreateGymBoundary(root, "Gym_East", new Vector2(cx + 16.5f, 0f), new Vector2(1.0f, 16f));
        }

        static void SpawnGymActiveStudent(
            string name, Vector3 pos,
            GenderId gender, string hairId, string eyeId, string skinId, string outfitId,
            GymAmbientStudentActivity.ActivityMode mode, Vector3 patrolDelta, float speed, float phase,
            CharacterAppearanceCatalog catalog, Sprite shadowSprite, Transform parent)
        {
            var visual = CharacterCreateSceneBuilder.CreateLayeredCharacter(name, pos, 1.15f, shadowSprite);
            visual.transform.SetParent(parent, true);
            if (catalog != null)
            {
                visual.ApplyProfile(new PlayerProfile
                {
                    playerName = name,
                    gender = gender,
                    hairId = hairId,
                    eyeId = eyeId,
                    skinId = skinId,
                    outfitId = outfitId
                }, catalog);
                visual.SetPose(0, false, 0);
                visual.SetBaseSortingOrder(Mathf.RoundToInt(-pos.y * 100f));
            }
            var act = visual.gameObject.AddComponent<GymAmbientStudentActivity>();
            act.Configure(mode, pos, patrolDelta, speed, phase);
        }

        static void SpawnCustomGymTeacher(
            string goName, string portalId, string promptTitle, string shortLabel, string questId,
            string teacherSpritePath, Vector3 pos,
            TMP_FontAsset labelFont, Sprite shadowSprite, Sprite beaconDiscSp, Transform parent)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.16f, 1.16f, 1f);

            if (shadowSprite != null)
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(go.transform, false);
                sh.transform.localPosition = new Vector3(0f, 0.04f, 0f);
                sh.transform.localScale = new Vector3(0.85f, 0.65f, 1f);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(0f, 0f, 0f, 0.34f);
                shSr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) - 5;
            }

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(teacherSpritePath);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);

            var portal = go.AddComponent<GymPenaltyPortal>();
            portal.Configure(portalId, promptTitle, questId);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.6f, 2.2f);

            var beacon = go.AddComponent<WorldQuestBeacon>();
            beacon.Configure(new[] { questId }, new Vector3(0f, 2.15f, -0.05f), labelFont, beaconDiscSp);
            AddWorldLabel(go.transform, shortLabel, labelFont, new Vector3(0f, 1.75f, 0f));
        }

        static void SpawnGymQuad(Transform parent, string name, Vector2 pos, Vector2 size, Color col, int sortingOrder, Mesh quad, Shader shader)
        {
            Chapter1SceneBuilder.PlaceSolidQuad(parent, $"Gym_{name}", pos, size, col, sortingOrder, quad);
        }

        static void SpawnGymTiledQuad(Transform parent, string name, Vector2 pos, Vector2 size, string texPath, Vector2 tiling, int sortingOrder, Mesh quad, Shader shader)
        {
            Chapter1SceneBuilder.PlaceTiled(parent, $"Gym_{name}", pos, size, texPath, tiling, Color.white, sortingOrder, quad, shader);
        }

        static void CreateGymBoundary(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        static void SpawnBuildingLectureEntrance(
            string goName,
            string portalId,
            string shortLabel,
            string buildingGoName,
            Vector3 fallbackPos,
            TMP_FontAsset labelFont,
            Transform parent)
        {
            Vector3 pos = fallbackPos;
            var bldgGo = GameObject.Find(buildingGoName);
            if (bldgGo != null)
                pos = new Vector3(bldgGo.transform.position.x + (buildingGoName == "Toa C" ? 2.5f : 0f), fallbackPos.y, 0f);

            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var portal = go.AddComponent<CampusBuildingLecturePortal>();
            portal.Configure(portalId, shortLabel);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3.6f, 2.0f);
            AddWorldLabel(go.transform, shortLabel, labelFont, new Vector3(0f, 1.35f, 0f));
        }

        // ==================== ZONE: SHARED WORLD-SPACE ACADEMIC CORRIDOR (1:1 TWIN OF TÒA B) ====================
        static void BuildAcademicCorridorZone(
            Chapter1Controller chapter1,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset labelFont,
            Sprite shadowSprite,
            Transform parentRoot)
        {
            const float cx = AcademicCorridorController.CorridorCenterX;
            const string Ch1Art = "Assets/Game/Art/Chapter1/";
            var rootGo = new GameObject("Zone_AcademicCorridor");
            rootGo.transform.SetParent(parentRoot, false);
            var root = rootGo.transform;

            var quadMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Game/Generated/Ch1UnitQuad.asset")
                ?? Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround")
                ?? Shader.Find("Sprites/Default");

            // 1. Exact same sunlit campus greenery + courtyard vista outside south balcony as Building B
            Chapter1SceneBuilder.PlaceTiled(root, "Acad_OutsideGrass", new Vector2(cx, -6.2f), new Vector2(36f, 8.5f),
                "Assets/Game/Art/Ground/grass.png", new Vector2(6f, 1.5f), new Color(0.82f, 0.90f, 0.78f, 1f), -9800, quadMesh, tiledShader);
            Chapter1SceneBuilder.PlaceTiled(root, "Acad_OutsideWalk", new Vector2(cx, -4.6f), new Vector2(36f, 2.4f),
                "Assets/CampusPrototype/Art/Tiles/tile-gach-32bit.png", new Vector2(24f, 2f), new Color(0.88f, 0.86f, 0.80f, 1f), -9750, quadMesh, tiledShader);
            var treeSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/cay-tan-rong-v1.png");
            foreach (float tx in new[] { cx - 10f, cx - 2f, cx + 6f, cx + 12f })
            {
                var tGo = new GameObject("Acad_VistaTree");
                tGo.transform.SetParent(root, false);
                tGo.transform.position = new Vector3(tx, -6.4f, 0f);
                tGo.transform.localScale = Vector3.one * 1.3f;
                var tSr = tGo.AddComponent<SpriteRenderer>();
                tSr.sprite = treeSp;
                tSr.color = new Color(0.86f, 0.92f, 0.84f, 0.92f);
                tSr.sortingOrder = -9600;
            }

            // 2. Exact same 26-unit warm cream corridor floor, maroon-baseboard north wall, roof trim & south railing
            Chapter1SceneBuilder.PlaceTiled(root, "Acad_Floor", new Vector2(cx + 1f, 0f), new Vector2(26f, 5.4f),
                Ch1Art + "tile-floor-classroom-32bit.png", new Vector2(13f, 2.7f), Color.white, -9000, quadMesh, tiledShader);
            Chapter1SceneBuilder.PlaceTiled(root, "Acad_WallNorth", new Vector2(cx + 1f, 3.65f), new Vector2(26f, 2.2f),
                Ch1Art + "tile-wall-classroom-32bit.png", new Vector2(13f, 1f), Color.white, -8500, quadMesh, tiledShader);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "Acad_RoofTrim", new Vector2(cx + 1f, 5.6f), new Vector2(36f, 2.2f),
                new Color(0.24f, 0.21f, 0.19f, 1f), -8480, quadMesh);
            Chapter1SceneBuilder.PlaceTiled(root, "Acad_BalconyRailing", new Vector2(cx + 1f, -2.85f), new Vector2(26f, 1.15f),
                Ch1Art + "corridor-railing-32bit.png", new Vector2(16f, 1f), Color.white, 300, quadMesh, tiledShader);

            // 3. Wall-imprinted floor sign ("TẦNG 1 · TÒA E") matching Building B's exact placement & style
            var signTxtGo = new GameObject("FloorLabel");
            signTxtGo.transform.SetParent(root, false);
            signTxtGo.transform.position = new Vector3(cx - 8.2f, 3.85f, -0.04f);
            var signTmp = signTxtGo.AddComponent<TextMeshPro>();
            if (labelFont != null) signTmp.font = labelFont;
            signTmp.text = "TẦNG 1 · TÒA E";
            signTmp.fontSize = 2.4f;
            signTmp.color = Color.white;
            signTmp.alignment = TextAlignmentOptions.Center;
            signTmp.fontStyle = FontStyles.Bold;
            signTmp.rectTransform.sizeDelta = new Vector2(3.8f, 0.8f);
            var signMr = signTmp.GetComponent<MeshRenderer>();
            if (signMr != null) signMr.sortingOrder = -8185;

            // 4. Wooden Exit Mat on the West end (exact twin of Building B Floor 1 ExitMat)
            var exitGo = new GameObject("Portal_AcademicCorridor_Exit");
            exitGo.transform.SetParent(root, false);
            exitGo.transform.position = new Vector3(cx - 9.8f, 0.0f, 0f);
            var matGo = new GameObject("ExitMat");
            matGo.transform.SetParent(exitGo.transform, false);
            var mSr = matGo.AddComponent<SpriteRenderer>();
            mSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            mSr.color = new Color(0.76f, 0.52f, 0.31f, 0.92f);
            mSr.sortingOrder = -8800;
            var exitCol = exitGo.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = new Vector2(2.0f, 1.4f);
            var exitInteract = exitGo.AddComponent<AcademicCorridorExitInteractable>();

            // 5. Four Classroom Doors along North Wall (exact same offsets & scale 1.48f as Building B!)
            float[] offsets = { -4.6f, -0.2f, 4.2f, 8.6f };
            var doorSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch1Art + "door-classroom-khtn.png");
            var doorInteractables = new AcademicCorridorDoorInteractable[4];
            for (int i = 0; i < 4; i++)
            {
                string defaultCode = $"E10{i + 1}";
                var dGo = new GameObject($"AcademicDoor_{i}");
                dGo.transform.SetParent(root, false);
                dGo.transform.position = new Vector3(cx + offsets[i], 2.25f, 0f);
                dGo.transform.localScale = Vector3.one * 1.48f;

                var dSr = dGo.AddComponent<SpriteRenderer>();
                dSr.sprite = doorSp;
                dSr.sortingOrder = -8200;

                var txtGo = new GameObject("RoomCodeText");
                txtGo.transform.SetParent(dGo.transform, false);
                txtGo.transform.localPosition = new Vector3(0f, 1.68f, -0.02f);
                var tmp = txtGo.AddComponent<TextMeshPro>();
                if (labelFont != null) tmp.font = labelFont;
                tmp.text = defaultCode;
                tmp.fontSize = 1.15f;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
                tmp.rectTransform.sizeDelta = new Vector2(1.2f, 0.3f);
                var mr = tmp.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = -8190;

                var dCol = dGo.AddComponent<BoxCollider2D>();
                dCol.isTrigger = true;
                dCol.size = new Vector2(1.5f, 1.6f);
                dCol.offset = new Vector2(0f, 0.45f);

                var doorComp = dGo.AddComponent<AcademicCorridorDoorInteractable>();
                doorComp.Configure($"ACAD_DOOR_{i}", tmp);
                doorInteractables[i] = doorComp;
            }

            // 6. Corridor Boundary Colliders (exact match to Building B)
            void AddBound(string name, Vector2 pos, Vector2 size)
            {
                var b = new GameObject(name);
                b.transform.SetParent(root, false);
                b.transform.position = pos;
                b.AddComponent<BoxCollider2D>().size = size;
            }
            AddBound("Acad_North", new Vector2(cx + 1f, 2.75f), new Vector2(28f, 1f));
            AddBound("Acad_South", new Vector2(cx + 1f, -2.55f), new Vector2(28f, 1f));
            AddBound("Acad_West", new Vector2(cx - 11.8f, 0f), new Vector2(1f, 8f));
            AddBound("Acad_East", new Vector2(cx + 13.6f, 0f), new Vector2(1f, 8f));

            // 7. Three World-Space Student NPCs at exact 1.15f scale (identical to player, spaced cleanly along 26u corridor)
            var npcRoots = new Transform[3];
            var npcVisuals = new LayeredCharacterVisual[3];
            Vector3[] npcStarts =
            {
                new Vector3(cx - 4.4f, -1.35f, 0f),
                new Vector3(cx + 2.1f, -0.35f, 0f),
                new Vector3(cx + 8.0f, -1.55f, 0f)
            };
            for (int i = 0; i < 3; i++)
            {
                var vis = CharacterCreateSceneBuilder.CreateLayeredCharacter($"AcadCorridorNpc_{i}", npcStarts[i], 1.15f, shadowSprite);
                vis.transform.SetParent(root, true);
                vis.SetBaseSortingOrder(Mathf.RoundToInt(-npcStarts[i].y * 100f) * 10);
                npcRoots[i] = vis.transform;
                npcVisuals[i] = vis;
            }

            var ctrl = rootGo.AddComponent<AcademicCorridorController>();
            ctrl.Configure(chapter1, catalog, signTmp, exitInteract, doorInteractables, npcRoots, npcVisuals);
        }

        static void BuildLibraryInteriorZone(
            Chapter1Controller chapter1,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset labelFont,
            Sprite shadowSprite,
            Sprite beaconDiscSp,
            Vector3 exteriorReturnPos,
            Transform parentRoot)
        {
            const float cx = 400f;
            const string LibRes = "Assets/Game/Resources/Library/";
            var rootGo = new GameObject("Zone_Library_Interior");
            var root = rootGo.transform;
            root.SetParent(parentRoot, false);

            var quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround")
                ?? Shader.Find("Sprites/Default");

            var shelfSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-bookshelf.png");
            var tableSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-study-table.png");
            var chairFrontSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-chair-front.png");
            var chairBackSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-chair-back.png");
            var counterSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-counter-desk.png");
            var librarianSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-npc-librarian.png");
            var laptopSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-laptop-open.png");
            var pcSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-pc-station.png");
            var bookSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-held-book.png");
            var buntingSp = AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-flag-bunting.png");
            var bubbleSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/Campus/Vehicles/thinking-bubble-32bit.png");
            var seatedSps = new[]
            {
                AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-seated-0.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-seated-1.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-seated-2.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(LibRes + "lib-seated-3.png")
            };

            // 1. Bright KHTN Library Hall (32x13.6 tiled sage-gray floor + sunlit louvered-window north wall)
            Chapter1SceneBuilder.PlaceSolidQuad(root, "Lib_OuterFrame", new Vector2(cx, 1.5f), new Vector2(36.0f, 19.6f),
                new Color(0.12f, 0.16f, 0.21f, 1f), -9300, quadMesh);
            Chapter1SceneBuilder.PlaceTiled(root, "Lib_CeramicFloor", new Vector2(cx, -0.3f), new Vector2(32.0f, 13.6f),
                LibRes + "lib-tile-floor.png", new Vector2(8.0f, 3.4f), Color.white, -9000, quadMesh, tiledShader);
            Chapter1SceneBuilder.PlaceTiled(root, "Lib_NorthWall", new Vector2(cx, 8.2f), new Vector2(32.0f, 4.6f),
                LibRes + "lib-wall-section.png", new Vector2(3.0f, 1.0f), Color.white, -8500, quadMesh, tiledShader);

            if (buntingSp != null)
            {
                float[] flagXs = { cx - 10.6f, cx, cx + 10.6f };
                for (int i = 0; i < flagXs.Length; i++)
                {
                    var fg = new GameObject($"Lib_FlagBunting_{i}");
                    fg.transform.SetParent(root, false);
                    fg.transform.position = new Vector3(flagXs[i], 9.92f, 0f);
                    fg.transform.localScale = new Vector3(1.50f, 1.50f, 1f);
                    var fSr = fg.AddComponent<SpriteRenderer>();
                    fSr.sprite = buntingSp;
                    fSr.sortingOrder = -8320;
                }
            }

            var libCtrl = rootGo.AddComponent<LibraryInteriorController>();

            // =========================================================================
            // EXACT USER LAYOUT DIAGRAM:
            //   LEFT        : Vùng kệ sách (6 kệ Dewey, 3 hàng x 2 cột dọc mép trái)
            //   CENTER      : Vùng bàn học cho sinh viên (2x2 cụm bàn trắng ghế xanh thẳng 0°)
            //   TOP-RIGHT   : Vùng máy tính bàn (2 trạm PC thẳng 0° cho RQ-04)
            //   MID-RIGHT   : Quầy Thủ thư (ngay cạnh cửa ra vào!)
            //   BOT-RIGHT   : Cửa ra vào (sân Tòa C)
            // =========================================================================

            // 2. LEFT ZONE: 6 Steel Dewey Bookshelves (3 rows x 2 columns along the left side)
            var shelfSpecs = new (Vector3 pos, string code, string label, int topicIdx)[]
            {
                (new Vector3(cx - 13.4f, 3.15f, 0f),  "004 - 006", "Kệ 004 - 006 (Lập trình)", 0),
                (new Vector3(cx - 9.4f,  3.15f, 0f),  "005 - 007", "Kệ 005 - 007 (CTDL)", 1),
                (new Vector3(cx - 13.4f, -0.75f, 0f), "515 - 536", "Kệ 515 - 536 (Giải tích)", 2),
                (new Vector3(cx - 9.4f,  -0.75f, 0f), "537 - 571", "Kệ 537 - 571 (Mạng & OS)", 3),
                (new Vector3(cx - 13.4f, -4.65f, 0f), "571 - 658", "Kệ 571 - 658 (OOP & SQL)", 4),
                (new Vector3(cx - 9.4f,  -4.65f, 0f), "TRUYỆN",    "Kệ TRUYỆN", -1)
            };

            for (int i = 0; i < shelfSpecs.Length; i++)
            {
                var sp = shelfSpecs[i];
                int sort = Mathf.RoundToInt(-sp.pos.y * 100f);
                var shelfGo = SpawnLibrarySprite(root, $"Lib_Bookshelf_{i}", shelfSp, sp.pos, 0.94f, sort);
                var sCol = shelfGo.AddComponent<BoxCollider2D>();
                sCol.size = new Vector2(2.10f, 0.85f);
                sCol.offset = new Vector2(0f, 0.48f);

                // Crisp readable Dewey plate across top fascia
                var pTxtGo = new GameObject("DeweyCode");
                pTxtGo.transform.SetParent(shelfGo.transform, false);
                pTxtGo.transform.localPosition = new Vector3(0f, 2.48f, -0.02f);
                var pTmp = pTxtGo.AddComponent<TextMeshPro>();
                if (labelFont != null) pTmp.font = labelFont;
                pTmp.text = sp.code;
                pTmp.fontSize = 2.65f;
                pTmp.fontStyle = FontStyles.Bold;
                pTmp.alignment = TextAlignmentOptions.Center;
                pTmp.color = new Color(0.10f, 0.22f, 0.42f, 1f);
                pTmp.outlineWidth = 0.24f;
                pTmp.outlineColor = new Color32(246, 250, 255, 255);
                pTmp.sortingOrder = sort + 15;

                // Trigger covers both the shelf face (direct mouse click) AND floor directly in front (E interact)
                var trigGo = new GameObject($"Station_Bookshelf_{i}");
                trigGo.transform.SetParent(root, false);
                trigGo.transform.position = new Vector3(sp.pos.x, sp.pos.y + 0.55f, 0f);
                var marker = CreateLibraryTargetMarker(trigGo.transform, new Vector3(0f, 2.75f, -0.05f), labelFont, "SÁCH", beaconDiscSp);
                var station = trigGo.AddComponent<LibraryInteractableStation>();
                station.Configure($"LIB_SHELF_{i}", sp.label, LibraryStationKind.Bookshelf, sp.topicIdx, libCtrl, marker);
                var tCol = trigGo.AddComponent<BoxCollider2D>();
                tCol.isTrigger = true;
                tCol.size = new Vector2(2.6f, 3.1f);
                libCtrl.RegisterStation(station);
            }

            // 3. CENTER ZONE: 2x2 White Study Tables with Strictly Orthogonal Blue Chairs & Real Seated Students!
            SpawnOccupiedLibraryTable(root, "Lib_OccupiedTable_TopLeft", new Vector3(cx - 2.6f, 2.55f, 0f),
                tableSp, chairFrontSp, chairBackSp, laptopSp, seatedSps[0], seatedSps[1], 0.0f);

            SpawnOccupiedLibraryTable(root, "Lib_OccupiedTable_TopRight", new Vector3(cx + 3.0f, 2.55f, 0f),
                tableSp, chairFrontSp, chairBackSp, laptopSp, seatedSps[2], seatedSps[3], 1.2f);

            SpawnEmptyStudyLaptopTable(root, "Lib_EmptyStudyTable_1", "LIB_STUDY_TABLE_1",
                new Vector3(cx - 2.6f, -2.35f, 0f), tableSp, chairFrontSp, chairBackSp, laptopSp,
                labelFont, beaconDiscSp, libCtrl);

            SpawnEmptyStudyLaptopTable(root, "Lib_EmptyStudyTable_2", "LIB_STUDY_TABLE_2",
                new Vector3(cx + 3.0f, -2.35f, 0f), tableSp, chairFrontSp, chairBackSp, laptopSp,
                labelFont, beaconDiscSp, libCtrl);

            // 4. TOP-RIGHT ZONE: Vùng Máy Tính Bàn (2 Strictly Orthogonal 0-degree Desktop PCs -> RQ-04)
            float[] pcXs = { cx + 9.4f, cx + 13.0f };
            for (int i = 0; i < pcXs.Length; i++)
            {
                Vector3 tPos = new Vector3(pcXs[i], 3.15f, 0f);
                int tSort = Mathf.RoundToInt(-tPos.y * 100f);
                var deskGo = SpawnLibrarySprite(root, $"Lib_PcTable_{i}", tableSp, tPos, 1.00f, tSort);
                var dCol = deskGo.AddComponent<BoxCollider2D>();
                dCol.size = new Vector2(2.6f, 0.95f);
                dCol.offset = new Vector2(0f, 0.62f);

                // Flat straight-on PC monitor + keyboard + mouse resting squarely on the white tabletop!
                SpawnLibrarySprite(root, $"Lib_PcStation_{i}", pcSp, new Vector3(pcXs[i], 3.92f, 0f), 1.00f, tSort + 12);
                // Straight-on back-facing royal-blue chair tucked neatly in front of the PC desk
                SpawnLibrarySprite(root, $"Lib_PcChair_{i}", chairBackSp, new Vector3(pcXs[i], 2.58f, 0f), 0.94f, tSort + 22);
            }
            var pcTriggerGo = new GameObject("Station_Library_CourseRegPC");
            pcTriggerGo.transform.SetParent(root, false);
            pcTriggerGo.transform.position = new Vector3(cx + 11.2f, 2.85f, 0f);
            var pcStation = pcTriggerGo.AddComponent<LibraryInteractableStation>();
            pcStation.Configure("LIB_PC_DKTC", "Máy tính ĐKTC", LibraryStationKind.CourseRegPc, -1, libCtrl, null);
            var pcTrigCol = pcTriggerGo.AddComponent<BoxCollider2D>();
            pcTrigCol.isTrigger = true;
            pcTrigCol.size = new Vector2(7.6f, 4.0f);
            pcTrigCol.offset = new Vector2(0f, 0.55f);
            var pcBeacon = pcTriggerGo.AddComponent<WorldQuestBeacon>();
            pcBeacon.Configure(new[] { GameIds.RQ_04 }, new Vector3(0f, 3.15f, -0.05f), labelFont, beaconDiscSp);
            AddLibraryWorldLabel(pcTriggerGo.transform, "Máy tính ĐKTC · RQ-04", labelFont, new Vector3(0f, 2.55f, 0f));
            libCtrl.RegisterStation(pcStation);

            // 5. MID-RIGHT ZONE (right above the entrance door!): Quầy Thủ Thư + Cô Thủ Thư
            Vector3 counterPos = new Vector3(cx + 11.4f, -1.65f, 0f);
            int cSort = Mathf.RoundToInt(-counterPos.y * 100f);
            var counterGo = SpawnLibrarySprite(root, "Lib_CounterDesk", counterSp, counterPos, 1.02f, cSort);
            var counterCol = counterGo.AddComponent<BoxCollider2D>();
            counterCol.size = new Vector2(3.15f, 0.80f);
            counterCol.offset = new Vector2(0f, 0.48f);

            Vector3 librarianPos = new Vector3(cx + 11.4f, -0.92f, 0f);
            var librarianGo = SpawnLibrarySprite(root, "Lib_NPC_Librarian", librarianSp, librarianPos, 1.08f, cSort - 35);
            AddLibraryWorldLabel(librarianGo.transform, "Cô Thủ Thư", labelFont, new Vector3(0f, 1.92f, 0f));

            // Generous trigger covering BOTH Cô Thủ Thư's head/body (direct click!) AND the front of the counter (E key!)
            var counterTrigger = new GameObject("Station_LibrarianCounter");
            counterTrigger.transform.SetParent(root, false);
            counterTrigger.transform.position = new Vector3(cx + 11.4f, -0.75f, 0f);
            var counterMarker = CreateLibraryTargetMarker(counterTrigger.transform, new Vector3(0f, 3.05f, -0.05f), labelFont, "!", beaconDiscSp);
            var counterStation = counterTrigger.AddComponent<LibraryInteractableStation>();
            counterStation.Configure("LIB_COUNTER", "Quầy Thủ Thư", LibraryStationKind.LibrarianCounter, -1, libCtrl, counterMarker);
            var counterTrigCol = counterTrigger.AddComponent<BoxCollider2D>();
            counterTrigCol.isTrigger = true;
            counterTrigCol.size = new Vector2(4.4f, 4.6f);
            libCtrl.RegisterStation(counterStation);

            libCtrl.Configure(chapter1, librarianGo.transform, bubbleSp, bookSp, labelFont);

            // 6. BOTTOM-RIGHT ZONE: Cửa ra vào (sân Tòa C)
            var exitGo = new GameObject("Portal_Library_Exit");
            exitGo.transform.SetParent(root, false);
            exitGo.transform.position = new Vector3(cx + 12.2f, -5.85f, 0f);
            var matMarker = new GameObject("ExitFloorMarker");
            matMarker.transform.SetParent(exitGo.transform, false);
            var mSr = matMarker.AddComponent<SpriteRenderer>();
            mSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            mSr.color = new Color(0.95f, 0.78f, 0.36f, 0.92f);
            mSr.sortingOrder = -8800;
            exitGo.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_LIBRARY_EXIT", "Ra sân Tòa C (E / Click)",
                Chapter1Zone.CourtyardArea01,
                new Vector3(exteriorReturnPos.x, exteriorReturnPos.y - 1.2f, 0f), chapter1);
            var exitCol = exitGo.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = new Vector2(4.0f, 1.6f);
            AddLibraryWorldLabel(exitGo.transform, "Cửa ra sân Tòa C", labelFont, new Vector3(0f, 0.85f, 0f));

            // 7. Solid perimeter walls matching 32x13.6 hall
            CreateGymBoundary(root, "Lib_North", new Vector2(cx, 6.05f), new Vector2(34f, 1.0f));
            CreateGymBoundary(root, "Lib_South", new Vector2(cx, -6.75f), new Vector2(34f, 1.0f));
            CreateGymBoundary(root, "Lib_West", new Vector2(cx - 15.8f, 0f), new Vector2(1.0f, 15f));
            CreateGymBoundary(root, "Lib_East", new Vector2(cx + 15.8f, 0f), new Vector2(1.0f, 15f));
        }

        static void AddLibraryWorldLabel(Transform parent, string text, TMP_FontAsset font, Vector3 localPos)
        {
            var go = new GameObject("Label_" + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 3.1f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.10f, 0.16f, 0.28f, 1f);
            tmp.outlineWidth = 0.26f;
            tmp.outlineColor = new Color32(246, 250, 255, 240);
            tmp.sortingOrder = 8900;
        }

        static GameObject SpawnLibrarySprite(Transform parent, string name, Sprite sp, Vector3 pos, float scale, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        static GameObject CreateLibraryTargetMarker(Transform parent, Vector3 localOffset, TMP_FontAsset font, string label, Sprite discSp)
        {
            var go = new GameObject("TargetMarker");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localOffset;
            if (discSp != null)
            {
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = discSp;
                sr.color = new Color(1f, 0.86f, 0.24f, 0.96f);
                sr.sortingOrder = 9100;
                go.transform.localScale = new Vector3(label.Length > 2 ? 1.55f : 0.95f, 0.95f, 1f);
            }
            var tGo = new GameObject("Txt");
            tGo.transform.SetParent(go.transform, false);
            tGo.transform.localScale = new Vector3(label.Length > 2 ? (1f / 1.55f) : 1f, 1f, 1f);
            var tmp = tGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = label;
            tmp.fontSize = label.Length > 2 ? 2.5f : 4.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.18f, 0.10f, 0.04f, 1f);
            tmp.sortingOrder = 9105;
            go.SetActive(false);
            return go;
        }

        static void SpawnOccupiedLibraryTable(
            Transform parent, string name, Vector3 pos,
            Sprite tableSp, Sprite chairFrontSp, Sprite chairBackSp, Sprite laptopSp,
            Sprite seatedLeftSp, Sprite seatedRightSp, float phase)
        {
            int tSort = Mathf.RoundToInt(-pos.y * 100f);
            var tableGo = SpawnLibrarySprite(parent, name, tableSp, pos, 1.12f, tSort);
            var col = tableGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.85f, 1.00f);
            col.offset = new Vector2(0f, 0.62f);

            // Strictly orthogonal layering:
            //   Back Blue Chair (tSort - 25) < White Table (tSort) < Seated Student elbows on table (tSort + 6) < Open Laptop (tSort + 14) < Front Blue Chair (tSort + 22)
            float[] seatXs = { -0.76f, 0.76f };
            Sprite[] seatedPair = { seatedLeftSp, seatedRightSp };
            for (int i = 0; i < 2; i++)
            {
                SpawnLibrarySprite(parent, $"{name}_ChairBack_{i}", chairFrontSp,
                    new Vector3(pos.x + seatXs[i], pos.y + 0.62f, 0f), 0.96f, tSort - 25);

                var stGo = SpawnLibrarySprite(parent, $"{name}_SeatedStudent_{i}", seatedPair[i],
                    new Vector3(pos.x + seatXs[i], pos.y + 1.12f, 0f), 1.04f, tSort + 6);
                stGo.AddComponent<LibrarySeatedStudentIdle>().Configure(phase + i * 1.1f);

                // Open straight laptop tucked slightly to the side/front of each seated student so face stays 100% clear
                SpawnLibrarySprite(parent, $"{name}_Laptop_{i}", laptopSp,
                    new Vector3(pos.x + seatXs[i] * 0.90f, pos.y + 0.86f, 0f), 0.72f, tSort + 14);
            }
            SpawnLibrarySprite(parent, $"{name}_ChairFront", chairBackSp,
                new Vector3(pos.x + 0.72f, pos.y - 0.36f, 0f), 0.94f, tSort + 22);
        }

        static void SpawnEmptyStudyLaptopTable(
            Transform parent, string name, string stationId, Vector3 pos,
            Sprite tableSp, Sprite chairFrontSp, Sprite chairBackSp, Sprite laptopSp,
            TMP_FontAsset labelFont, Sprite beaconDiscSp, LibraryInteriorController libCtrl)
        {
            int tSort = Mathf.RoundToInt(-pos.y * 100f);
            var tableGo = SpawnLibrarySprite(parent, name, tableSp, pos, 1.12f, tSort);
            var col = tableGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.85f, 1.00f);
            col.offset = new Vector2(0f, 0.62f);

            SpawnLibrarySprite(parent, $"{name}_ChairBackL", chairFrontSp, new Vector3(pos.x - 0.72f, pos.y + 0.62f, 0f), 0.96f, tSort - 25);
            SpawnLibrarySprite(parent, $"{name}_ChairBackR", chairFrontSp, new Vector3(pos.x + 0.72f, pos.y + 0.62f, 0f), 0.96f, tSort - 25);
            SpawnLibrarySprite(parent, $"{name}_Laptop", laptopSp, new Vector3(pos.x - 0.25f, pos.y + 0.95f, 0f), 0.86f, tSort + 12);
            SpawnLibrarySprite(parent, $"{name}_ChairFront", chairBackSp, new Vector3(pos.x - 0.25f, pos.y - 0.36f, 0f), 0.94f, tSort + 22);

            var trigGo = new GameObject($"Station_{name}");
            trigGo.transform.SetParent(parent, false);
            trigGo.transform.position = new Vector3(pos.x, pos.y + 0.55f, 0f);
            var marker = CreateLibraryTargetMarker(trigGo.transform, new Vector3(0f, 2.05f, -0.05f), labelFont, "HỌC", beaconDiscSp);
            var station = trigGo.AddComponent<LibraryInteractableStation>();
            station.Configure(stationId, "Bàn tự học trống", LibraryStationKind.StudyLaptopTable, -1, libCtrl, marker);
            var tCol = trigGo.AddComponent<BoxCollider2D>();
            tCol.isTrigger = true;
            tCol.size = new Vector2(3.8f, 3.0f);
            AddLibraryWorldLabel(trigGo.transform, "Bàn tự học trống", labelFont, new Vector3(0f, 1.50f, 0f));
            libCtrl.RegisterStation(station);
        }

        public static void CaptureLibraryScreenshotsBatch()
        {
            var scene = EditorSceneManager.OpenScene(CampusScenePath, OpenSceneMode.Single);
            var cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null) { Debug.LogError("NO_CAMERA_FOR_LIB_SHOTS"); return; }

            // Hide screen-space UI canvases temporarily so world shots show pure library interior
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (var c in canvases) c.enabled = false;

            string outDir = @"C:\Users\Admin\.gemini\antigravity\brain\8cffa89e-64e0-4a87-a9ec-fd17cbe2f243\scratch";
            Directory.CreateDirectory(outDir);

            // Shot 1: Wide Library Interior overview (all 5 regions matching diagram)
            cam.backgroundColor = new Color(0.12f, 0.16f, 0.21f, 1f);
            cam.orthographicSize = 9.5f;
            cam.transform.position = new Vector3(400f, 0.8f, -10f);
            RenderCameraToPng(cam, 1440, 900, Path.Combine(outDir, "verify_lib_overview.png"));

            // Shot 2: Close-up Center Study Tables (seated students + straight laptops + empty study table)
            cam.orthographicSize = 4.6f;
            cam.transform.position = new Vector3(400.2f, 0.4f, -10f);
            RenderCameraToPng(cam, 1440, 900, Path.Combine(outDir, "verify_lib_tables.png"));

            // Shot 3: Close-up Right Side (Top-Right straight PCs + Mid-Right Cô Thủ Thư + Bot-Right Exit)
            cam.orthographicSize = 5.6f;
            cam.transform.position = new Vector3(410.5f, 0.2f, -10f);
            // Also spawn a sample centered speech bubble above Cô Thủ Thư to verify exact text centering!
            var libCtrl = Object.FindAnyObjectByType<LibraryInteriorController>();
            var counterSt = GameObject.Find("Station_LibrarianCounter")?.GetComponent<LibraryInteractableStation>();
            var explorer = Object.FindAnyObjectByType<PlayerExplorer>();
            if (libCtrl != null && counterSt != null && explorer != null)
            {
                libCtrl.HandleStationInteract(counterSt, explorer);
                var tmps = libCtrl.GetComponentsInChildren<TextMeshPro>(true);
                foreach (var t in tmps) t.ForceMeshUpdate(true, true);
            }
            RenderCameraToPng(cam, 1440, 900, Path.Combine(outDir, "verify_lib_right_bubble.png"));

            Debug.Log("VERIFY_LIB_SCREENSHOTS_OK");
        }

        public static void CaptureRq02AndRq05ScreenshotsBatch()
        {
            var scene = EditorSceneManager.OpenScene(CampusScenePath, OpenSceneMode.Single);
            EnsureGymTextureImportSettings();
            var cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null) { Debug.LogError("NO_CAMERA_FOR_RQ02_RQ05_SHOTS"); return; }

            var personBHub = Object.FindAnyObjectByType<PersonBMinigameHub>();
            var personAHub = Object.FindAnyObjectByType<PersonAMinigameHub>();
            if (personBHub == null || personAHub == null)
            {
                Debug.LogError("MISSING_MINIGAME_HUBS_IN_SCENE_CAMPUS");
                return;
            }

            // IMPORTANT: resolve RQ-05 first so PersonBMinigameHub initializes UiLayeredCharacterAvatar.DefaultBubbleSprite
            var rq05 = personBHub.ResolveMinigame(GameIds.RQ_05) as RQ05_FindClassroomMazeMinigame;
            var rq02 = personAHub.ResolveMinigame(GameIds.RQ_02) as RQ02_ParkExerciseMinigame;
            if (rq02 == null || rq05 == null)
            {
                Debug.LogError("FAILED_TO_RESOLVE_RQ02_OR_RQ05");
                return;
            }

            var hudCanvas = personAHub.GetComponentInParent<Canvas>();
            if (hudCanvas == null)
            {
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (c.GetComponentInChildren<MinigameStageShell>(true) != null)
                    {
                        hudCanvas = c;
                        break;
                    }
                }
            }
            if (hudCanvas == null) { Debug.LogError("NO_HUD_CANVAS_FOR_MINIGAMES"); return; }

            hudCanvas.enabled = true;
            hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            hudCanvas.worldCamera = cam;
            hudCanvas.planeDistance = 1f;

            string outDir = @"C:\Users\Admin\.gemini\antigravity\brain\8cffa89e-64e0-4a87-a9ec-fd17cbe2f243\scratch";
            Directory.CreateDirectory(outDir);

            void SyncAndRender(string fileName)
            {
                Canvas.ForceUpdateCanvases();
                foreach (var fitter in hudCanvas.GetComponentsInChildren<HocKyDauTien.Game.Minigames.Common.HallwayTiledFitter>(true))
                    fitter.SendMessage("Sync", SendMessageOptions.DontRequireReceiver);
                foreach (var sh in hudCanvas.GetComponentsInChildren<MinigameStageShell>(true))
                    sh.SendMessage("FitCardToViewport", true, SendMessageOptions.DontRequireReceiver);
                Canvas.ForceUpdateCanvases();
                foreach (var t in hudCanvas.GetComponentsInChildren<TextMeshProUGUI>(true))
                    t.ForceMeshUpdate(true, true);
                RenderCameraToPng(cam, 1440, 900, Path.Combine(outDir, fileName));
            }

            // 1. RQ-02 Badminton Stage (Mid Jump Smash + Populated Court + Center Bubbles)
            rq02.StartMinigame(RepeatableQuestCatalog.GetQuest(GameIds.RQ_02), _ => { });
            rq02.PrepareShowcaseForTesting();
            SyncAndRender("verify_rq02_badminton.png");
            rq02.CancelMinigame();

            // 2. RQ-05 Hallway (Noticeboard, Plants, 6 Doors, Nearest Door Bubble)
            rq05.StartMinigame(RepeatableQuestCatalog.GetQuest(GameIds.RQ_05), _ => { });
            rq05.PrepareHallwayShowcaseForTesting();
            SyncAndRender("verify_rq05_hallway.png");

            // 3. RQ-05 Smartphone Reference Photo Overlay [F]
            rq05.TogglePhoto(true);
            SyncAndRender("verify_rq05_phone.png");

            // 4. RQ-05 Classroom Interior (Wall Clock, Real Seated Sprites, Classmate Speech Bubble)
            rq05.PrepareClassroomShowcaseForTesting();
            SyncAndRender("verify_rq05_classroom.png");
            rq05.CancelMinigame();

            Debug.Log("VERIFY_RQ02_RQ05_SCREENSHOTS_OK");
        }

        public static void CaptureRq10AndRq12ScreenshotsBatch()
        {
            string outDir = @"C:\Users\Admin\.gemini\antigravity\brain\8cffa89e-64e0-4a87-a9ec-fd17cbe2f243\scratch";
            Directory.CreateDirectory(outDir);

            // Part A: Scene_Campus -> PersonBMinigameHub RQ-10 Cutscene & RQ-12 Rush Hour
            EditorSceneManager.OpenScene(CampusScenePath, OpenSceneMode.Single);
            EnsureGymTextureImportSettings();
            var cam = Object.FindAnyObjectByType<Camera>();
            var personBHub = Object.FindAnyObjectByType<PersonBMinigameHub>();
            if (cam == null || personBHub == null)
            {
                Debug.LogError("MISSING_CAM_OR_HUB_FOR_RQ10_RQ12_SHOTS");
                return;
            }

            // Force DefaultBubbleSprite initialization first
            var rq10 = personBHub.ResolveMinigame(GameIds.RQ_10) as RQ10_StreetIcedTeaMinigame;
            var rq12 = personBHub.ResolveMinigame(GameIds.RQ_12) as RQ12_ParkingLotPuzzleMinigame;
            var hudCanvas = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)[0];
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c.GetComponentInChildren<MinigameStageShell>(true) != null)
                {
                    hudCanvas = c;
                    break;
                }
            }
            hudCanvas.enabled = true;
            hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            hudCanvas.worldCamera = cam;
            hudCanvas.planeDistance = 1f;

            void SyncAndRender(string fileName)
            {
                Canvas.ForceUpdateCanvases();
                foreach (var sh in hudCanvas.GetComponentsInChildren<MinigameStageShell>(true))
                    sh.SendMessage("FitCardToViewport", true, SendMessageOptions.DontRequireReceiver);
                Canvas.ForceUpdateCanvases();
                foreach (var t in hudCanvas.GetComponentsInChildren<TextMeshProUGUI>(true))
                    t.ForceMeshUpdate(true, true);
                RenderCameraToPng(cam, 1440, 900, Path.Combine(outDir, fileName));
            }

            rq10.StartMinigame(RepeatableQuestCatalog.GetQuest(GameIds.RQ_10), _ => { });
            rq10.PrepareShowcaseForTesting(forceNight: false);
            SyncAndRender("verify_rq10_cutscene.png");
            rq10.PrepareShowcaseForTesting(forceNight: true);
            SyncAndRender("verify_rq10_cutscene_night.png");
            rq10.CancelMinigame();

            rq12.StartMinigame(RepeatableQuestCatalog.GetQuest(GameIds.RQ_12), _ => { });
            rq12.PrepareShowcaseForTesting();
            SyncAndRender("verify_rq12_parking.png");
            rq12.CancelMinigame();

            // Part B: Scene_DormStreet -> Upgraded Sidewalk Drink Stall Corner
            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_DormStreet.unity", OpenSceneMode.Single);
            var dormCam = Object.FindAnyObjectByType<Camera>();
            if (dormCam != null)
            {
                foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                    c.enabled = false;
                dormCam.orthographicSize = 4.6f;
                dormCam.transform.position = new Vector3(3.6f, 1.15f, -10f);
                RenderCameraToPng(dormCam, 1440, 900, Path.Combine(outDir, "verify_dorm_drink_corner.png"));
            }

            Debug.Log("VERIFY_RQ10_RQ12_SCREENSHOTS_OK");
        }

        public static void CaptureCampusTreeAuditScreenshotsBatch()
        {
            HocKyDauTien.Game.Editor.CanteenAndFoliageSpriteImporter.ReimportAllFoliageTrees();
            string outDir = @"C:\Users\Admin\.gemini\antigravity\brain\8cffa89e-64e0-4a87-a9ec-fd17cbe2f243\scratch";
            Directory.CreateDirectory(outDir);

            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_Campus.unity", OpenSceneMode.Single);

            // Simulate AmbientFoliage PlayMode frame-0 swap so screenshots verify true runtime pivots & Y-sorting
            string[] prefixes = { "cay-hoa-do", "cay-tan-rong", "cay-than-cao", "cay-cau-canh", "bui-cay-tron" };
            var frame0 = new System.Collections.Generic.Dictionary<string, Sprite>();
            foreach (var pre in prefixes)
            {
                var sp = Resources.Load<Sprite>($"Foliage/Trees/{pre}-0");
                frame0[pre] = sp;
                if (sp != null)
                    Debug.Log($"PIVOT_CHECK: {pre} pivot={sp.pivot} rect={sp.rect}");
            }
            foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
            {
                if (sr.sprite == null) continue;
                foreach (var pre in prefixes)
                {
                    if (sr.sprite.name.StartsWith(pre) && frame0.TryGetValue(pre, out var sp) && sp != null)
                    {
                        sr.sprite = sp;
                        break;
                    }
                }
            }

            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                c.enabled = false;

            var cam = Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                cam.orthographic = true;

                void Shot(string file, float x, float y, float ortho)
                {
                    cam.orthographicSize = ortho;
                    cam.transform.position = new Vector3(x, y, -10f);
                    RenderCameraToPng(cam, 1440, 900, Path.Combine(outDir, file));
                }

                Shot("verify_campus_gate_flowerbed.png", 15.0f, -14.0f, 8.5f);
                Shot("verify_campus_median_road.png", -15.5f, -10.5f, 6.2f);
                Shot("verify_campus_pond_vuondieu.png", 21.5f, 1.5f, 8.2f);
                Shot("verify_campus_overview.png", 2.0f, -1.0f, 26.0f);
            }

            Debug.Log("VERIFY_CAMPUS_TREES_OK");
        }

        public static void CaptureDormStreetAuditScreenshotsBatch()
        {
            string outDir = @"C:\Users\Admin\.gemini\antigravity\brain\8cffa89e-64e0-4a87-a9ec-fd17cbe2f243\scratch";
            Directory.CreateDirectory(outDir);

            EditorSceneManager.OpenScene("Assets/Game/Scenes/Scene_DormStreet.unity", OpenSceneMode.Single);
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                c.enabled = false;

            var dormCam = Object.FindAnyObjectByType<Camera>();
            if (dormCam != null)
            {
                dormCam.orthographic = true;

                void Shot(string file, float x, float y, float ortho)
                {
                    dormCam.orthographicSize = ortho;
                    dormCam.transform.position = new Vector3(x, y, -10f);
                    RenderCameraToPng(dormCam, 1440, 900, Path.Combine(outDir, file));
                }

                Shot("verify_dorm_west_bus.png", -10.0f, 1.2f, 5.4f);
                Shot("verify_dorm_drink_corner.png", 3.8f, 1.2f, 5.4f);
                Shot("verify_dorm_east_p204.png", 16.8f, 1.2f, 5.4f);
                Shot("verify_dorm_full_street.png", 0.0f, 0.5f, 12.5f);
            }

            Debug.Log("VERIFY_DORM_STREET_OK");
        }

        static void RenderCameraToPng(Camera cam, int w, int h, string path)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }

    /// <summary>
    /// Đảm bảo các sprite vũ đạo Aerobic và nội thất Thư viện mới thêm vào Resources
    /// luôn tự động import ở chuẩn Sprite · Point · Uncompressed (48 PPU) ngay lần đầu mở Unity.
    /// </summary>
    sealed class GymDanceTexturePostprocessor : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool isGymDance = assetPath.StartsWith("Assets/Game/Resources/Minigames/Gym/dance-") && assetPath.EndsWith(".png");
            bool isLibrary = assetPath.StartsWith("Assets/Game/Resources/Library/") && assetPath.EndsWith(".png");
            bool isBadminton = assetPath.StartsWith("Assets/Game/Resources/Minigames/Badminton/") && assetPath.EndsWith(".png");
            bool isClassroomDecor = (assetPath.StartsWith("Assets/Game/Resources/Minigames/Classroom/decor-")
                || assetPath.StartsWith("Assets/Game/Resources/Minigames/Classroom/seated-back-")) && assetPath.EndsWith(".png");
            bool isCafe = assetPath.StartsWith("Assets/Game/Resources/Minigames/SidewalkCafe/") && assetPath.EndsWith(".png");
            bool isParking = assetPath.StartsWith("Assets/Game/Resources/Minigames/Parking/") && assetPath.EndsWith(".png");
            if (!isGymDance && !isLibrary && !isBadminton && !isClassroomDecor && !isCafe && !isParking)
                return;
            var imp = assetImporter as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.spritePixelsPerUnit = 48f;
            if (isBadminton)
            {
                imp.wrapMode = assetPath.EndsWith("park-court-tile.png") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            }
            if (isCafe)
            {
                bool isCafeBg = assetPath.EndsWith("cafe-backdrop.png") || assetPath.EndsWith("cafe-backdrop-day.png");
                if (isCafeBg)
                {
                    imp.filterMode = FilterMode.Bilinear;
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    imp.SetTextureSettings(settings);
                }
                else
                {
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 0f);
                    imp.SetTextureSettings(settings);
                }
            }
            if (isParking)
            {
                imp.wrapMode = TextureWrapMode.Clamp;
            }
            if (isLibrary)
            {
                bool isTile = assetPath.EndsWith("lib-tile-floor.png") || assetPath.EndsWith("lib-wall-section.png");
                imp.wrapMode = isTile ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                if (!isTile && !assetPath.EndsWith("lib-held-book.png") && !assetPath.EndsWith("lib-flag-bunting.png"))
                {
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = assetPath.EndsWith("lib-npc-librarian.png")
                        ? new Vector2(0.5f, 2f / 84f)
                        : new Vector2(0.5f, 0f);
                    imp.SetTextureSettings(settings);
                }
            }
        }
    }
}
