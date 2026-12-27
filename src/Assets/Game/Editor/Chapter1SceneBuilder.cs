using System;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Builds Chapter1_FirstDay.unity: Full 32-bit Đông Hòa HCMUS Campus + 3-floor Tòa B Corridors
    /// (B101-104 / B201-204 / B301-304) + upgraded Giảng đường B204 (Lecturer, Vy, 4 desk columns,
    /// podium, AC, projector screen) + Smartphone HUD (Mom messages & Schedule) + live Corner Minimap.
    /// </summary>
    public static class Chapter1SceneBuilder
    {
        public const string Chapter1ScenePath = "Assets/Game/Scenes/Chapter1_FirstDay.unity";
        const string Ch1ArtRoot = "Assets/Game/Art/Chapter1/";

        [MenuItem("Học Kỳ Đầu Tiên/03 - Build Chapter 1 Scene")]
        public static void BuildChapter1Scene()
        {
            GameBootstrapTools.EnsureFolder("Assets/Game/Scenes");
            GameBootstrapTools.EnsureFolder("Assets/Game/Generated");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/NPC");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Chapter1");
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
            scene.name = "Chapter1_FirstDay";
            Physics2D.gravity = Vector2.zero;

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayFont == null) displayFont = bodyFontBold;

            var modalFrameSp = LoadSprite(UiTheme.WoodModalFramePath);
            var sectionBoxSp = LoadSprite(UiTheme.SectionGroupBoxPath);
            var woodBtnNormalSp = LoadSprite(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = LoadSprite(UiTheme.WoodButtonSelectedPath);
            var greenBtnSp = LoadSprite(UiTheme.GreenButtonPrimaryPath);
            var slotNormalSp = LoadSprite(UiTheme.SlotTileNormalPath);
            var slotSelectedSp = LoadSprite(UiTheme.SlotTileSelectedPath);
            var phoneIconSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/UI/Common/Sprites/CozyWood/PhoneIcon.png");
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");

            // ===== 1. CAMERA & PLAYER =====
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(10.6f, -15.5f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.0f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.87f, 0.90f, 0.83f, 1f);
            camGo.AddComponent<HocKyDauTien.Game.Exploration.PixelSnapCamera2D>();

            var playerVisual = CharacterCreateSceneBuilder.CreateLayeredCharacter("Player", new Vector3(10.6f, -15.5f, 0f), 1.15f, shadowSprite);
            var explorer = playerVisual.gameObject.AddComponent<PlayerExplorer>();
            explorer.Configure(playerVisual, catalog);
            var body = playerVisual.GetComponent<Rigidbody2D>() ?? playerVisual.gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var pCol = playerVisual.gameObject.AddComponent<CircleCollider2D>();
            pCol.radius = 0.28f;
            pCol.offset = new Vector2(0f, 0.28f);

            // ===== 2. HUD CANVAS & BASE EXPLORATION KIT =====
            var canvas = UiFactory.CreateRootCanvas("Chapter1HudCanvas", out _);
            canvas.sortingOrder = 30000;

            BuildStudentAndObjectiveHud(canvas.transform, catalog, displayBold, bodyFontBold,
                woodBtnNormalSp, greenBtnSp, sectionBoxSp,
                out var hudComponent, out var objTitleTxt, out var objDetailTxt, out var pauseHudBtn);

            ExplorationUiBuilder.BuildExplorationUiKit(canvas, explorer, out var memCatalog, out var journalBtn, out var journalUi,
                out var dialogueRunner, out var detector, -348f);
            hudComponent.Wire(catalog, hudComponent.StudentTitleText, hudComponent.StudentDetailText,
                null, FindChildButton(canvas.transform, "BtnSaveAndMenu"), objDetailTxt, journalBtn, journalUi);

            // ===== 3. CHAPTER 1 SYSTEMS & OVERLAYS (PHONE, MINIMAP, MG-03 HINT, GATE, PAUSE/MAP) =====
            var ch1Go = new GameObject("Chapter1Systems");
            var ch1Ctrl = ch1Go.AddComponent<Chapter1Controller>();
            var mg03 = ch1Go.AddComponent<RoomSearchMinigame>();

            var phoneUi = BuildPhoneOverlay(canvas.transform, memCatalog, displayBold, bodyFont, bodyFontBold,
                modalFrameSp, sectionBoxSp, slotSelectedSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, phoneIconSp);
            BuildCornerMinimapHud(canvas.transform, bodyFontBold, sectionBoxSp, explorer, ch1Ctrl);

            var hintCtrl = BuildMinigameHintOverlay(canvas.transform, displayBold, bodyFont,
                woodBtnSelectedSp, greenBtnSp, modalFrameSp, sectionBoxSp);
            var mg03Banner = BuildMg03FeedbackBanner(canvas.transform, bodyFontBold, woodBtnSelectedSp, out var mg03BannerTxt);
            var pauseMapUi = BuildPauseAndMapOverlay(canvas.transform, displayFont, displayBold, bodyFontBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, slotSelectedSp, woodBtnNormalSp, greenBtnSp);
            UnityEditor.Events.UnityEventTools.AddPersistentListener(pauseHudBtn.onClick, pauseMapUi.OpenPause);

            mg03.WireReferences(ch1Ctrl, hintCtrl, mg03Banner, mg03BannerTxt);
            ExplorationHudLayout.Apply(canvas, hasMinimap: true);

            // ===== 4. BUILD WORLD ZONES =====
            var quad = SaveOrUpdateAsset(new Mesh
            {
                name = "Ch1UnitQuad",
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            }, "Assets/Game/Generated/Ch1UnitQuad.asset");
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround");

            BuildFullDongHoaCampusZone(explorer.transform, shadowSprite, ch1Ctrl, out var npcVy);
            BuildThreeFloorCorridors(quad, tiledShader, displayBold, bodyFontBold, mg03, ch1Ctrl);
            BuildClassroomB204Zone(quad, tiledShader, displayBold, shadowSprite, ch1Ctrl, out var chalkTraceObj);
            BuildCivicHallZone(quad, tiledShader, displayBold, ch1Ctrl);

            ch1Ctrl.WireReferences(
                explorer, cam, npcVy, dialogueRunner, mg03, phoneUi, pauseMapUi, chalkTraceObj,
                objTitleTxt, objDetailTxt);

            detector.RefreshRegistry();

            EditorSceneManager.SaveScene(scene, Chapter1ScenePath);
            MainMenuSceneBuilder.RegisterAllBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("CHAPTER1_SCENE_BUILD_OK: " + Chapter1ScenePath);
        }

        // ==================== ZONE A: FULL ĐÔNG HÒA CAMPUS ====================

        static void BuildFullDongHoaCampusZone(Transform playerTransform, Sprite shadowSprite, Chapter1Controller ch1Ctrl,
            out NpcInteractable npcVy)
        {
            HocKyDauTien.Prototype.Editor.CampusSceneBuilder.PopulateDongHoaCampusWorld(playerTransform);

            var root = new GameObject("Zone_DongHoa_Chapter1Interactables").transform;

            // NPC-01 Vy (Bạn cùng lớp — Q-02) standing along sunny main entrance boulevard
            npcVy = ExplorationUiBuilder.SpawnNpc("NPC_Vy", GameIds.NPC_01, "Vy", "Trò chuyện với Vy (Q-02)",
                "Content/Dialogues/npc01_vy_intro", new Vector3(13.0f, -12.6f, 0f), "Assets/Game/Art/NPC/Vy", shadowSprite);
            npcVy.transform.SetParent(root, true);

            // NPC-02 Anh Tuấn (FIT CNTT) placed in front of Căn-tin (AREA-05)
            var npcTuan = ExplorationUiBuilder.SpawnNpc("NPC_Tuan", GameIds.NPC_02, "Anh Tuấn", "Trò chuyện với anh Tuấn (Căn-tin)",
                "Content/Dialogues/npc02_tuan_intro", new Vector3(-7.5f, 9.6f, 0f), "Assets/Game/Art/NPC/Tuan", shadowSprite);
            npcTuan.transform.SetParent(root, true);

            // Portal into Tòa B Ground Floor (Floor 1) right at Tòa B steps behind We Love HCMUS
            var hallPortal = new GameObject("Portal_To_CorridorAREA03");
            hallPortal.transform.SetParent(root, false);
            hallPortal.transform.position = new Vector3(-30.5f, -0.6f, 0f);
            hallPortal.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_TO_AREA03", "Vào Tòa B — Tầng 1 (AREA-03)", Chapter1Zone.CorridorFloor1,
                new Vector3(111.8f, 0.0f, 0f), ch1Ctrl);
        }

        // ==================== ZONE B: 3-FLOOR TÒA B CORRIDORS (MG-03) ====================

        static void BuildThreeFloorCorridors(Mesh quad, Shader tiledShader, TMP_FontAsset displayBold, TMP_FontAsset boldFont,
            RoomSearchMinigame mg03, Chapter1Controller ch1Ctrl)
        {
            var whiteTex = Texture2D.whiteTexture;
            var badgeBgSp = Sprite.Create(whiteTex, new Rect(0, 0, whiteTex.width, whiteTex.height), new Vector2(0.5f, 0.5f), 4f);
            SaveOrUpdateAsset(badgeBgSp, "Assets/Game/Generated/Ch1SolidSquareSprite.asset");

            BuildSingleCorridorFloor(1, 120f, new[] { "B101", "B102", "B103", "B104" }, quad, tiledShader, displayBold, boldFont, mg03, ch1Ctrl);
            BuildSingleCorridorFloor(2, 160f, new[] { "B201", "B202", "B203", "B204" }, quad, tiledShader, displayBold, boldFont, mg03, ch1Ctrl);
            BuildSingleCorridorFloor(3, 200f, new[] { "B301", "B302", "B303", "B304" }, quad, tiledShader, displayBold, boldFont, mg03, ch1Ctrl);
        }

        static void BuildSingleCorridorFloor(int floorNum, float centerX, string[] rooms,
            Mesh quad, Shader tiledShader, TMP_FontAsset displayBold, TMP_FontAsset boldFont,
            RoomSearchMinigame mg03, Chapter1Controller ch1Ctrl)
        {
            var root = new GameObject($"Zone_ToaB_Floor{floorNum}").transform;

            // Sunlit campus greenery + courtyard vista outside south balcony (no flat green void!)
            PlaceTiled(root, $"F{floorNum}_OutsideGrass", new Vector2(centerX, -6.2f), new Vector2(36f, 8.5f),
                "Assets/Game/Art/Ground/grass.png", new Vector2(6f, 1.5f), new Color(0.82f, 0.90f, 0.78f, 1f), -9800, quad, tiledShader);
            PlaceTiled(root, $"F{floorNum}_OutsideWalk", new Vector2(centerX, -4.6f), new Vector2(36f, 2.4f),
                "Assets/CampusPrototype/Art/Tiles/tile-gach-32bit.png", new Vector2(24f, 2f), new Color(0.88f, 0.86f, 0.80f, 1f), -9750, quad, tiledShader);
            foreach (float tx in new[] { centerX - 10f, centerX - 2f, centerX + 6f, centerX + 12f })
            {
                var tree = PlaceCampusProp(root, $"F{floorNum}_VistaTree", "Assets/CampusPrototype/Art/cay-tan-rong-v1.png",
                    new Vector3(tx, -6.4f, 0f), 1.3f, false, Vector2.zero, Vector2.zero);
                var tSr = tree.GetComponent<SpriteRenderer>();
                tSr.color = new Color(0.86f, 0.92f, 0.84f, 0.92f);
                tSr.sortingOrder = -9600;
            }

            // Interior Warm Cream Corridor Floor & Maroon-Baseboard North Wall
            PlaceTiled(root, $"F{floorNum}_Floor", new Vector2(centerX + 1f, 0f), new Vector2(26f, 5.4f),
                Ch1ArtRoot + "tile-floor-classroom-32bit.png", new Vector2(13f, 2.7f), Color.white, -9000, quad, tiledShader);
            PlaceTiled(root, $"F{floorNum}_WallNorth", new Vector2(centerX + 1f, 3.65f), new Vector2(26f, 2.2f),
                Ch1ArtRoot + "tile-wall-classroom-32bit.png", new Vector2(13f, 1f), Color.white, -8500, quad, tiledShader);
            PlaceSolidQuad(root, $"F{floorNum}_RoofTrim", new Vector2(centerX + 1f, 5.6f), new Vector2(36f, 2.2f),
                new Color(0.24f, 0.21f, 0.19f, 1f), -8480, quad);

            // Balcony Railing along South Edge (replacing the old useless pillars!)
            PlaceTiled(root, $"F{floorNum}_BalconyRailing", new Vector2(centerX + 1f, -2.85f), new Vector2(26f, 1.15f),
                Ch1ArtRoot + "corridor-railing-32bit.png", new Vector2(16f, 1f), Color.white, 300, quad, tiledShader);

            // Clean Wall Floor Sign ("TẦNG 1 — TÒA B")
            var signGo = new GameObject($"FloorSign_F{floorNum}");
            signGo.transform.SetParent(root, false);
            signGo.transform.position = new Vector3(centerX - 8.2f, 3.85f, -0.02f);
            var signBg = signGo.AddComponent<SpriteRenderer>();
            signBg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Generated/Ch1SolidSquareSprite.asset");
            signBg.color = new Color(0.11f, 0.23f, 0.41f, 1f);
            signBg.sortingOrder = -8195;
            signGo.transform.localScale = new Vector3(3.1f, 0.72f, 1f);

            var signTxtGo = new GameObject("FloorLabel");
            signTxtGo.transform.SetParent(root, false);
            signTxtGo.transform.position = new Vector3(centerX - 8.2f, 3.85f, -0.04f);
            var signTmp = signTxtGo.AddComponent<TextMeshPro>();
            signTmp.font = displayBold;
            signTmp.text = $"TẦNG {floorNum} · TÒA B";
            signTmp.fontSize = 2.4f;
            signTmp.color = Color.white;
            signTmp.alignment = TextAlignmentOptions.Center;
            signTmp.fontStyle = FontStyles.Bold;
            signTmp.rectTransform.sizeDelta = new Vector2(3.4f, 0.8f);
            var signMr = signTmp.GetComponent<MeshRenderer>();
            if (signMr != null) signMr.sortingOrder = -8185;

            // West Portal: Floor 1 exits to Campus Tòa B; Floors 2 & 3 go Stairs Down
            if (floorNum == 1)
            {
                var exitPortal = new GameObject("Portal_BackTo_AREA01");
                exitPortal.transform.SetParent(root, false);
                exitPortal.transform.position = new Vector3(centerX - 9.8f, 0.0f, 0f);
                var mat = new GameObject("ExitMat");
                mat.transform.SetParent(exitPortal.transform, false);
                var mSr = mat.AddComponent<SpriteRenderer>();
                mSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
                mSr.color = new Color(0.76f, 0.52f, 0.31f, 0.92f);
                mSr.sortingOrder = -8800;
                exitPortal.AddComponent<AreaPortalInteractable>().Configure(
                    "PORTAL_TO_AREA01", "Ra sân trường Tòa B (Khuôn viên)", Chapter1Zone.CourtyardArea01,
                    new Vector3(-30.5f, -1.6f, 0f), ch1Ctrl);
            }
            else
            {
                var downGo = PlaceCampusProp(root, $"StairsDown_F{floorNum}", Ch1ArtRoot + "stairs-down-khtn.png",
                    new Vector3(centerX - 10.2f, 0.5f, 0f), 1.35f, false, Vector2.zero, Vector2.zero);
                downGo.GetComponent<SpriteRenderer>().sortingOrder = -8180;
                Chapter1Zone prevZone = floorNum == 2 ? Chapter1Zone.CorridorFloor1 : Chapter1Zone.CorridorFloor2;
                float prevCenterX = floorNum == 2 ? 120f : 160f;
                downGo.AddComponent<AreaPortalInteractable>().Configure(
                    $"STAIRS_DOWN_F{floorNum}", $"Xuống cầu thang Tầng {floorNum - 1}", prevZone,
                    new Vector3(prevCenterX + 10.0f, 0.0f, 0f), ch1Ctrl);
            }

            // East Portal: Floors 1 & 2 have Stairs Up to next floor
            if (floorNum < 3)
            {
                var upGo = PlaceCampusProp(root, $"StairsUp_F{floorNum}", Ch1ArtRoot + "stairs-up-khtn.png",
                    new Vector3(centerX + 11.8f, 0.5f, 0f), 1.35f, false, Vector2.zero, Vector2.zero);
                upGo.GetComponent<SpriteRenderer>().sortingOrder = -8180;
                Chapter1Zone nextZone = floorNum == 1 ? Chapter1Zone.CorridorFloor2 : Chapter1Zone.CorridorFloor3;
                float nextCenterX = floorNum == 1 ? 160f : 200f;
                upGo.AddComponent<AreaPortalInteractable>().Configure(
                    $"STAIRS_UP_F{floorNum}", $"Lên cầu thang Tầng {floorNum + 1}", nextZone,
                    new Vector3(nextCenterX - 8.2f, 0.0f, 0f), ch1Ctrl);
            }

            // 4 Classroom Doors along North Wall
            float[] offsets = { -4.6f, -0.2f, 4.2f, 8.6f };
            var doorSp = LoadSprite(Ch1ArtRoot + "door-classroom-khtn.png");

            for (int i = 0; i < rooms.Length; i++)
            {
                string code = rooms[i];
                var dGo = new GameObject($"ClassroomDoor_{code}");
                dGo.transform.SetParent(root, false);
                dGo.transform.position = new Vector3(centerX + offsets[i], 2.25f, 0f);
                dGo.transform.localScale = Vector3.one * 1.48f;

                var dSr = dGo.AddComponent<SpriteRenderer>();
                dSr.sprite = doorSp;
                dSr.sortingOrder = -8200;

                var plaqueBgGo = new GameObject("PlaqueTint");
                plaqueBgGo.transform.SetParent(dGo.transform, false);
                plaqueBgGo.transform.localPosition = new Vector3(0f, 1.68f, 0f);
                plaqueBgGo.transform.localScale = new Vector3(0.46f, 0.12f, 1f);
                var pBgSr = plaqueBgGo.AddComponent<SpriteRenderer>();
                pBgSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Generated/Ch1SolidSquareSprite.asset");
                pBgSr.color = new Color(0f, 0f, 0f, 0f);
                pBgSr.sortingOrder = -8195;

                var txtGo = new GameObject("RoomCodeText");
                txtGo.transform.SetParent(dGo.transform, false);
                txtGo.transform.localPosition = new Vector3(0f, 1.68f, -0.02f);
                var tmp = txtGo.AddComponent<TextMeshPro>();
                tmp.font = boldFont;
                tmp.text = code;
                tmp.fontSize = 1.15f;
                tmp.color = Color.white;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.fontStyle = FontStyles.Bold;
                tmp.rectTransform.sizeDelta = new Vector2(1.2f, 0.3f);
                var mr = tmp.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = -8190;

                var wrongMarkGo = new GameObject("WrongAttemptBadge");
                wrongMarkGo.transform.SetParent(dGo.transform, false);
                wrongMarkGo.transform.localPosition = new Vector3(0.32f, 1.68f, -0.03f);
                var wTmp = wrongMarkGo.AddComponent<TextMeshPro>();
                wTmp.font = boldFont;
                wTmp.text = "!";
                wTmp.fontSize = 1.25f;
                wTmp.color = new Color(1f, 0.88f, 0.45f, 1f);
                wTmp.alignment = TextAlignmentOptions.Center;
                wTmp.fontStyle = FontStyles.Bold;
                var wMr = wTmp.GetComponent<MeshRenderer>();
                if (wMr != null) wMr.sortingOrder = -8188;
                wrongMarkGo.SetActive(false);

                dGo.AddComponent<ClassroomDoorInteractable>().Configure(code, code == "B204", tmp, pBgSr, wrongMarkGo, mg03);
            }

            // Corridor Bounds
            CreateBoundaryBox(root, $"F{floorNum}_North", new Vector2(centerX + 1f, 2.75f), new Vector2(28f, 1f));
            CreateBoundaryBox(root, $"F{floorNum}_South", new Vector2(centerX + 1f, -2.55f), new Vector2(28f, 1f));
            CreateBoundaryBox(root, $"F{floorNum}_West", new Vector2(centerX - 11.8f, 0f), new Vector2(1f, 8f));
            CreateBoundaryBox(root, $"F{floorNum}_East", new Vector2(centerX + 13.6f, 0f), new Vector2(1f, 8f));
        }

        // ==================== ZONE C: UPGRADED GIẢNG ĐƯỜNG B204 (x = 245) ====================

        static void BuildClassroomB204Zone(Mesh quad, Shader tiledShader, TMP_FontAsset displayBold,
            Sprite shadowSprite, Chapter1Controller ch1Ctrl, out GameObject chalkTraceObject)
        {
            const float cx = 245f;
            var root = new GameObject("Zone_AREA03_B204").transform;

            // Cozy Dark Plaster Architectural Frame around Classroom (eliminates green void)
            PlaceSolidQuad(root, "ClassroomOuterFrame", new Vector2(cx, 0.3f), new Vector2(21.0f, 14.4f),
                new Color(0.24f, 0.20f, 0.17f, 1f), -9200, quad);

            PlaceTiled(root, "ClassroomFloor", new Vector2(cx, -0.4f), new Vector2(19.0f, 10.6f),
                Ch1ArtRoot + "tile-floor-classroom-32bit.png", new Vector2(9.5f, 5.3f), Color.white, -9000, quad, tiledShader);
            PlaceTiled(root, "ClassroomWallNorth", new Vector2(cx, 5.35f), new Vector2(19.0f, 2.3f),
                Ch1ArtRoot + "tile-wall-classroom-32bit.png", new Vector2(9.5f, 1f), Color.white, -8500, quad, tiledShader);

            // 4 Teal-Blue Curtained Windows flanking chalkboard
            foreach (float wx in new[] { cx - 7.6f, cx - 5.2f, cx + 5.2f, cx + 7.6f })
            {
                var win = PlaceCampusProp(root, "Window", Ch1ArtRoot + "window-curtain-khtn.png",
                    new Vector3(wx, 3.65f, 0f), 1.38f, false, Vector2.zero, Vector2.zero);
                win.GetComponent<SpriteRenderer>().sortingOrder = -8350;
            }

            // AC Unit (top-left of chalkboard) & Pulled-Down Projector Screen (top-right of chalkboard)
            var ac = PlaceCampusProp(root, "WallACUnit", Ch1ArtRoot + "ac-unit-khtn.png",
                new Vector3(cx - 3.3f, 5.55f, 0f), 1.25f, false, Vector2.zero, Vector2.zero);
            ac.GetComponent<SpriteRenderer>().sortingOrder = -8270;

            var proj = PlaceCampusProp(root, "ProjectorScreen", Ch1ArtRoot + "projector-screen-khtn.png",
                new Vector3(cx + 2.4f, 5.15f, 0f), 1.35f, false, Vector2.zero, Vector2.zero);
            proj.GetComponent<SpriteRenderer>().sortingOrder = -8270;

            // Green Chalkboard + Dynamic Environmental Trace "Chào lớp mới!"
            var boardGo = PlaceCampusProp(root, "Chalkboard", Ch1ArtRoot + "chalkboard-khtn.png",
                new Vector3(cx, 3.35f, 0f), 1.55f, true, new Vector2(5.2f, 0.7f), new Vector2(0f, 0.4f));
            boardGo.GetComponent<SpriteRenderer>().sortingOrder = -8300;

            chalkTraceObject = new GameObject("ChalkTrace_ChaoLopMoi");
            chalkTraceObject.transform.SetParent(boardGo.transform, false);
            chalkTraceObject.transform.localPosition = new Vector3(0f, 0.78f, -0.02f);
            var chalkTmp = chalkTraceObject.AddComponent<TextMeshPro>();
            chalkTmp.font = displayBold;
            chalkTmp.text = "Chào lớp mới!";
            chalkTmp.fontSize = 2.4f;
            chalkTmp.color = new Color(0.96f, 0.95f, 0.88f, 0.95f);
            chalkTmp.alignment = TextAlignmentOptions.Center;
            chalkTmp.fontStyle = FontStyles.Bold;
            chalkTmp.rectTransform.sizeDelta = new Vector2(3.6f, 0.8f);
            var chalkMr = chalkTmp.GetComponent<MeshRenderer>();
            if (chalkMr != null) chalkMr.sortingOrder = -8260;
            chalkTraceObject.SetActive(false);

            // Raised Wooden Podium in front of Chalkboard
            var podium = PlaceCampusProp(root, "LecturePodium", Ch1ArtRoot + "podium-wood-khtn.png",
                new Vector3(cx, 2.35f, 0f), 2.1f, false, Vector2.zero, Vector2.zero);
            podium.GetComponent<SpriteRenderer>().sortingOrder = -8400;

            // Thầy Giảng Viên standing on the podium next to chalkboard!
            var lecGo = new GameObject("NPC_Lecturer");
            lecGo.transform.SetParent(root, false);
            lecGo.transform.position = new Vector3(cx - 1.4f, 2.55f, 0f);
            lecGo.transform.localScale = Vector3.one * 1.15f;
            if (shadowSprite != null)
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(lecGo.transform, false);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.sortingOrder = -8390;
            }
            var lecSpr = new GameObject("Sprite");
            lecSpr.transform.SetParent(lecGo.transform, false);
            var lecSr = lecSpr.AddComponent<SpriteRenderer>();
            lecSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Lecturer/down-0.png");
            lecSr.sortingOrder = Mathf.RoundToInt(-2.55f * 100f);
            var lecCol = lecGo.AddComponent<CircleCollider2D>();
            lecCol.radius = 0.35f; lecCol.offset = new Vector2(0f, 0.32f);
            lecGo.AddComponent<SignInteractable>().Configure(
                "NPC_LECTURER_B204", "Hỏi bài Thầy Giảng Viên", "Content/Dialogues/ch1_lecturer_talk");

            // Bạn Vy sitting at the front-right student desk in B204!
            var vyClass = new GameObject("NPC_Vy_InClass");
            vyClass.transform.SetParent(root, false);
            vyClass.transform.position = new Vector3(cx + 2.6f, 0.95f, 0f);
            vyClass.transform.localScale = Vector3.one * 1.08f;
            var vySpr = new GameObject("Sprite");
            vySpr.transform.SetParent(vyClass.transform, false);
            var vySr = vySpr.AddComponent<SpriteRenderer>();
            vySr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Vy/down-0.png");
            vySr.sortingOrder = Mathf.RoundToInt(-0.95f * 100f) - 2; // Seated tucked neatly behind desk front
            vyClass.AddComponent<SignInteractable>().Configure(
                "NPC_VY_B204", "Nói chuyện với Vy trong lớp", "Content/Dialogues/ch1_vy_after_both");

            // 4 Columns x 3 Rows = 12 KHTN Wooden-Steel Student Desks (adding 2 extra columns as requested!)
            float[] colXs = { cx - 6.6f, cx - 2.9f, cx + 2.9f, cx + 6.6f };
            float[] rowYs = { 0.75f, -1.25f, -3.25f };
            for (int r = 0; r < rowYs.Length; r++)
            {
                for (int c = 0; c < colXs.Length; c++)
                {
                    PlaceCampusProp(root, $"Desk_R{r + 1}_C{c + 1}", Ch1ArtRoot + "desk-row-khtn.png",
                        new Vector3(colXs[c], rowYs[r], 0f), 1.25f, true, new Vector2(2.15f, 0.8f), new Vector2(0f, 0.4f));
                }
            }

            // Classroom Exit Door back to Floor 2 Corridor outside B204
            var backPortal = new GameObject("Portal_B204_To_Corridor");
            backPortal.transform.SetParent(root, false);
            backPortal.transform.position = new Vector3(cx, -5.05f, 0f);
            var matMarker = new GameObject("ExitFloorMarker");
            matMarker.transform.SetParent(backPortal.transform, false);
            var mSr = matMarker.AddComponent<SpriteRenderer>();
            mSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            mSr.color = new Color(0.76f, 0.52f, 0.31f, 0.9f);
            mSr.sortingOrder = -8800;
            backPortal.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_B204_EXIT", "Ra lại hành lang Tầng 2 (Tòa B)", Chapter1Zone.CorridorFloor2,
                new Vector3(168.6f, 0.6f, 0f), ch1Ctrl);

            // Classroom Bounds
            CreateBoundaryBox(root, "Class_North", new Vector2(cx, 3.85f), new Vector2(20f, 1f));
            CreateBoundaryBox(root, "Class_South", new Vector2(cx, -5.85f), new Vector2(20f, 1f));
            CreateBoundaryBox(root, "Class_West", new Vector2(cx - 9.7f, 0f), new Vector2(1f, 12f));
            CreateBoundaryBox(root, "Class_East", new Vector2(cx + 9.7f, 0f), new Vector2(1f, 12f));
        }

        // ==================== ZONE D: TÒA F — PHÒNG SINH HOẠT CÔNG DÂN ====================

        static void BuildCivicHallZone(Mesh quad, Shader tiledShader, TMP_FontAsset displayBold, Chapter1Controller ch1Ctrl)
        {
            const float cx = 290f;
            var root = new GameObject("Zone_ToaF_CivicHall").transform;

            var door = new GameObject("Portal_To_ToaF");
            door.transform.SetParent(root, false);
            door.transform.position = new Vector3(34.5f, -0.6f, 0f);
            door.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_TO_TOAF", "Vào Tòa F — Phòng sinh hoạt công dân", Chapter1Zone.CivicHallToaF,
                new Vector3(cx, -3.2f, 0f), ch1Ctrl);

            PlaceSolidQuad(root, "HallOuterFrame", new Vector2(cx, 0.3f), new Vector2(21.0f, 14.4f),
                new Color(0.24f, 0.20f, 0.17f, 1f), -9200, quad);
            PlaceTiled(root, "HallFloor", new Vector2(cx, -0.4f), new Vector2(19.0f, 10.6f),
                Ch1ArtRoot + "tile-floor-classroom-32bit.png", new Vector2(9.5f, 5.3f), Color.white, -9000, quad, tiledShader);
            PlaceTiled(root, "HallWallNorth", new Vector2(cx, 5.35f), new Vector2(19.0f, 2.3f),
                Ch1ArtRoot + "tile-wall-classroom-32bit.png", new Vector2(9.5f, 1f), Color.white, -8500, quad, tiledShader);

            foreach (float wx in new[] { cx - 7.6f, cx - 5.2f, cx + 5.2f, cx + 7.6f })
            {
                var win = PlaceCampusProp(root, "Window", Ch1ArtRoot + "window-curtain-khtn.png",
                    new Vector3(wx, 3.65f, 0f), 1.38f, false, Vector2.zero, Vector2.zero);
                win.GetComponent<SpriteRenderer>().sortingOrder = -8350;
            }

            var proj = PlaceCampusProp(root, "ProjectorScreen", Ch1ArtRoot + "projector-screen-khtn.png",
                new Vector3(cx + 2.4f, 5.15f, 0f), 1.35f, false, Vector2.zero, Vector2.zero);
            proj.GetComponent<SpriteRenderer>().sortingOrder = -8270;

            var board = PlaceCampusProp(root, "Chalkboard", Ch1ArtRoot + "chalkboard-khtn.png",
                new Vector3(cx, 3.35f, 0f), 1.55f, true, new Vector2(5.2f, 0.7f), new Vector2(0f, 0.4f));
            board.GetComponent<SpriteRenderer>().sortingOrder = -8300;
            var title = new GameObject("BoardTitle");
            title.transform.SetParent(board.transform, false);
            title.transform.localPosition = new Vector3(0f, 0.78f, -0.02f);
            var tmp = title.AddComponent<TextMeshPro>();
            tmp.font = displayBold;
            tmp.text = "Sinh hoạt công dân";
            tmp.fontSize = 2.2f;
            tmp.color = new Color(0.96f, 0.95f, 0.88f, 0.95f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(4.2f, 0.8f);
            var mr = tmp.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = -8260;

            var podium = PlaceCampusProp(root, "LecturePodium", Ch1ArtRoot + "podium-wood-khtn.png",
                new Vector3(cx, 2.35f, 0f), 2.1f, false, Vector2.zero, Vector2.zero);
            podium.GetComponent<SpriteRenderer>().sortingOrder = -8400;

            float[] colXs = { cx - 6.6f, cx - 2.9f, cx + 2.9f, cx + 6.6f };
            float[] rowYs = { 0.75f, -1.25f, -3.25f };
            for (int r = 0; r < rowYs.Length; r++)
                for (int c = 0; c < colXs.Length; c++)
                    PlaceCampusProp(root, $"HallDesk_R{r + 1}_C{c + 1}", Ch1ArtRoot + "desk-row-khtn.png",
                        new Vector3(colXs[c], rowYs[r], 0f), 1.25f, true, new Vector2(2.15f, 0.8f), new Vector2(0f, 0.4f));

            var exit = new GameObject("Portal_ToaF_Exit");
            exit.transform.SetParent(root, false);
            exit.transform.position = new Vector3(cx, -5.05f, 0f);
            var mat = new GameObject("ExitFloorMarker");
            mat.transform.SetParent(exit.transform, false);
            var matSr = mat.AddComponent<SpriteRenderer>();
            matSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            matSr.color = new Color(0.76f, 0.52f, 0.31f, 0.9f);
            matSr.sortingOrder = -8800;
            exit.AddComponent<AreaPortalInteractable>().Configure(
                "PORTAL_TOAF_EXIT", "Ra sân trường (Tòa F)", Chapter1Zone.CourtyardArea01,
                new Vector3(34.5f, -1.4f, 0f), ch1Ctrl);

            CreateBoundaryBox(root, "Hall_North", new Vector2(cx, 3.85f), new Vector2(20f, 1f));
            CreateBoundaryBox(root, "Hall_South", new Vector2(cx, -5.85f), new Vector2(20f, 1f));
            CreateBoundaryBox(root, "Hall_West", new Vector2(cx - 9.7f, 0f), new Vector2(1f, 12f));
            CreateBoundaryBox(root, "Hall_East", new Vector2(cx + 9.7f, 0f), new Vector2(1f, 12f));
        }

        // ==================== UI BUILDERS (PHONE, MINIMAP, HUD, GATE, PAUSE) ====================

        internal static PhoneOverlayUI BuildPhoneOverlay(Transform canvasRoot, Journal.MemoryCatalog memCatalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite slotSelectedSp,
            Sprite woodBtnSp, Sprite woodSelSp, Sprite greenBtnSp, Sprite phoneIconSp)
        {
            // Smartphone UI (change refactor-hud-phone-jobs): portrait phone, home screen and three apps.
            return SmartphoneUiBuilder.Build(canvasRoot, memCatalog, displayBold, bodyFont, bodyBold);
        }

        internal static CampusMinimapHud BuildCornerMinimapHud(Transform canvasRoot, TMP_FontAsset bodyBold, Sprite frameSp,
            PlayerExplorer explorer, Chapter1Controller ch1Ctrl)
        {
            var minimapImp = AssetImporter.GetAtPath(UiTheme.DongHoaMinimapPath) as TextureImporter;
            if (minimapImp != null)
            {
                bool reimport = minimapImp.textureType != TextureImporterType.Sprite
                    || minimapImp.spriteImportMode != SpriteImportMode.Single
                    || minimapImp.mipmapEnabled
                    || minimapImp.textureCompression != TextureImporterCompression.Uncompressed;
                if (reimport)
                {
                    minimapImp.textureType = TextureImporterType.Sprite;
                    minimapImp.spriteImportMode = SpriteImportMode.Single;
                    minimapImp.spritePixelsPerUnit = 100f;
                    minimapImp.mipmapEnabled = false;
                    minimapImp.filterMode = FilterMode.Bilinear;
                    minimapImp.textureCompression = TextureImporterCompression.Uncompressed;
                    minimapImp.alphaIsTransparency = true;
                    minimapImp.SaveAndReimport();
                }
            }

            var circle = HudIconAssets.Load(HudIconAssets.Circle);
            var root = UiFactory.CreatePanel("CampusMinimapHud", canvasRoot, new Color(0.93f, 0.73f, 0.27f, 1f), circle, false);
            ExplorationHudLayout.SetCorner(root.rectTransform, Vector2.one,
                new Vector2(-ExplorationHudLayout.EdgeMargin, -ExplorationHudLayout.EdgeMargin), ExplorationHudLayout.MinimapSize);

            // Round viewport: the diagram scrolls inside this mask with the player at its centre.
            var viewport = UiFactory.CreatePanel("Viewport", root.transform, new Color(0.67f, 0.78f, 0.58f, 1f), circle, false);
            UiFactory.StretchFill(viewport.rectTransform, 5f, 5f, 5f, 5f);
            viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = true;

            // Official Đông Hòa diagram sprite mapped 1:1 to CampusWorldRect [-50..52] x [-24..30]
            var minimapSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.DongHoaMinimapPath);
            var mapArea = UiFactory.CreatePanel("MapArea", viewport.transform,
                minimapSp != null ? Color.white : new Color(0.67f, 0.78f, 0.58f, 1f), minimapSp, false);
            mapArea.preserveAspect = false;
            mapArea.rectTransform.anchorMin = mapArea.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            mapArea.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            mapArea.rectTransform.sizeDelta = new Vector2(440f, 233f);

            // Building name under the circle, shown only while the player is inside one.
            var captionRounded = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            var caption = UiFactory.CreatePanel("Caption", root.transform, new Color(0.14f, 0.11f, 0.10f, 0.86f), captionRounded, false);
            caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            caption.rectTransform.pivot = new Vector2(0.5f, 1f);
            caption.rectTransform.anchoredPosition = new Vector2(0f, -4f);
            caption.rectTransform.sizeDelta = new Vector2(186f, ExplorationHudLayout.CaptionHeight);
            var title = UiFactory.CreateText("MinimapTitle", caption.transform, "", bodyBold, 11.5f, new Color(0.98f, 0.94f, 0.86f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(title.rectTransform, 6f, 0f, 6f, 0f);
            caption.gameObject.SetActive(false);

            var rounded = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            UnityEngine.UI.Image CreateRingMarker(string markerName, Color innerColor)
            {
                var ring = UiFactory.CreatePanel(markerName, mapArea.transform, Color.white, rounded, false);
                ring.rectTransform.sizeDelta = new Vector2(14f, 14f);
                var core = UiFactory.CreatePanel("Inner", ring.transform, innerColor, rounded, false);
                UiFactory.StretchFill(core.rectTransform, 2.5f, 2.5f, 2.5f, 2.5f);
                return ring;
            }

            var targetDot = CreateRingMarker("TargetDot", new Color(0.95f, 0.72f, 0.12f, 1f));
            var playerDot = CreateRingMarker("PlayerDot", new Color(0.92f, 0.18f, 0.16f, 1f));

            var hud = canvasRoot.gameObject.AddComponent<CampusMinimapHud>();
            hud.WireReferences(root.gameObject, mapArea.rectTransform, playerDot.rectTransform, targetDot.rectTransform, title, explorer, ch1Ctrl);
            return hud;
        }

        internal static void BuildStudentAndObjectiveHud(Transform canvasRoot, CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFontBold, Sprite woodBtnSp, Sprite greenCardSp, Sprite sectionBoxSp,
            out CharacterPlaygroundHud hud, out TextMeshProUGUI objTitle, out TextMeshProUGUI objDetail, out Button pauseBtn)
        {
            var hudCard = UiFactory.CreatePanel("StudentCard", canvasRoot, Color.white, greenCardSp, false, 1.4f);
            hudCard.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudCard.rectTransform.anchorMax = new Vector2(0f, 1f);
            hudCard.rectTransform.pivot = new Vector2(0f, 1f);
            hudCard.rectTransform.anchoredPosition = new Vector2(20f, -18f);
            hudCard.rectTransform.sizeDelta = new Vector2(436f, 80f);

            var hudVlg = hudCard.gameObject.AddComponent<VerticalLayoutGroup>();
            hudVlg.padding = new RectOffset(22, 22, 10, 10);
            hudVlg.spacing = 2f;
            hudVlg.childControlWidth = true;
            hudVlg.childControlHeight = true;

            var nameTxt = UiFactory.CreateText("StudentName", hudCard.transform, "Tân sinh viên", displayBold, 22.5f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var detailTxt = UiFactory.CreateText("StudentDetail", hudCard.transform, "Ô 1 · Chương 1", bodyFontBold, 13f, UiTheme.InkOnDark, TextAlignmentOptions.MidlineLeft);

            var objCard = UiFactory.CreatePanel("ObjectiveCard", canvasRoot, Color.white, sectionBoxSp, false, 1.3f);
            objCard.rectTransform.anchorMin = new Vector2(0f, 1f);
            objCard.rectTransform.anchorMax = new Vector2(0f, 1f);
            objCard.rectTransform.pivot = new Vector2(0f, 1f);
            objCard.rectTransform.anchoredPosition = new Vector2(20f, -104f);
            objCard.rectTransform.sizeDelta = new Vector2(436f, 82f);

            var objVlg = objCard.gameObject.AddComponent<VerticalLayoutGroup>();
            objVlg.padding = new RectOffset(16, 16, 9, 9);
            objVlg.spacing = 2f;
            objVlg.childControlWidth = true;
            objVlg.childControlHeight = true;

            objTitle = UiFactory.CreateText("ObjectiveTitle", objCard.transform, "Mục tiêu · Học kỳ 1", displayBold, 14.5f, UiTheme.WoodBrown, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            objTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;
            objDetail = UiFactory.CreateText("ObjectiveDetail", objCard.transform, "", bodyFontBold, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            objDetail.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var menuBtn = UiFactory.CreateCozyButton("BtnSaveAndMenu", canvasRoot, "Lưu & Về Menu", displayBold, greenCardSp, UiTheme.InkOnDark, out _, 16.5f, 1.6f, true);
            var menuRt = menuBtn.GetComponent<RectTransform>();
            menuRt.anchorMin = new Vector2(1f, 1f);
            menuRt.anchorMax = new Vector2(1f, 1f);
            menuRt.pivot = new Vector2(1f, 1f);
            menuRt.anchoredPosition = new Vector2(-22f, -22f);
            menuRt.sizeDelta = new Vector2(174f, 48f);

            pauseBtn = UiFactory.CreateCozyButton("BtnPauseMenu", canvasRoot, "Bản đồ (Esc)", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 16.5f, 1.6f, true);
            var pauseRt = pauseBtn.GetComponent<RectTransform>();
            pauseRt.anchorMin = new Vector2(1f, 1f);
            pauseRt.anchorMax = new Vector2(1f, 1f);
            pauseRt.pivot = new Vector2(1f, 1f);
            pauseRt.anchoredPosition = new Vector2(-206f, -22f);
            pauseRt.sizeDelta = new Vector2(132f, 48f);

            hud = canvasRoot.gameObject.AddComponent<CharacterPlaygroundHud>();
            hud.Wire(catalog, nameTxt, detailTxt, null, menuBtn, objDetail, null, null);
        }

        internal static MinigameHintController BuildMinigameHintOverlay(Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont,
            Sprite woodSelSp, Sprite greenBtnSp, Sprite modalFrameSp, Sprite sectionBoxSp)
        {
            var hintHudBtn = UiFactory.CreateCozyButton("BtnMg03Hint", canvasRoot, "Gợi ý", displayBold, woodSelSp, UiTheme.InkPrimary, out _, 17f, 1.6f, true);
            var hRt = hintHudBtn.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(1f, 1f);
            hRt.anchorMax = new Vector2(1f, 1f);
            hRt.pivot = new Vector2(1f, 1f);
            hRt.anchoredPosition = new Vector2(-22f, -80f);
            hRt.sizeDelta = new Vector2(136f, 46f);

            var dim = UiFactory.CreatePanel("MinigameHintModal", canvasRoot, new Color(0.08f, 0.06f, 0.04f, 0.55f), null, true);
            UiFactory.StretchFill(dim.rectTransform);

            var box = UiFactory.CreatePanel("HintModalBox", dim.transform, Color.white, modalFrameSp, true, 1.15f);
            box.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(680f, 380f);

            var banner = UiFactory.CreateText("HintBanner", box.transform, "GỢI Ý MINIGAME", displayBold, 23f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            banner.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            banner.rectTransform.sizeDelta = new Vector2(360f, 36f);

            var inner = UiFactory.CreatePanel("HintInner", box.transform, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(inner.rectTransform, 44f, 40f, 44f, 102f);
            var vlg = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 18, 18);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var titleTxt = UiFactory.CreateText("HintTitle", inner.transform, "Gợi ý MG-03", displayBold, 19f, UiTheme.WoodBrown, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            var bodyTxt = UiFactory.CreateText("HintBody", inner.transform, "", bodyFont, 15.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            bodyTxt.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var closeBtn = UiFactory.CreateCozyButton("BtnCloseHint", inner.transform, "Đóng Gợi ý (Esc)", displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 16.5f, 1.5f, true);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            var ctrl = canvasRoot.gameObject.AddComponent<MinigameHintController>();
            ctrl.WireReferences(hintHudBtn, dim.gameObject, titleTxt, bodyTxt, closeBtn);
            dim.gameObject.SetActive(false);
            hintHudBtn.gameObject.SetActive(false);
            return ctrl;
        }

        internal static GameObject BuildMg03FeedbackBanner(Transform canvasRoot, TMP_FontAsset bodyBold, Sprite bgSp, out TextMeshProUGUI labelTxt)
        {
            var panel = UiFactory.CreatePanel("Mg03FeedbackBanner", canvasRoot, Color.white, bgSp, false, 1.5f);
            panel.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            panel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            panel.rectTransform.pivot = new Vector2(0.5f, 0f);
            panel.rectTransform.anchoredPosition = new Vector2(0f, 132f);
            panel.rectTransform.sizeDelta = new Vector2(760f, 54f);
            labelTxt = UiFactory.CreateText("FeedbackText", panel.transform, "", bodyBold, 15f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            UiFactory.StretchFill(labelTxt.rectTransform, 18f, 6f, 18f, 6f);
            panel.gameObject.SetActive(false);
            return panel.gameObject;
        }

        internal static PauseAndMapOverlayUI BuildPauseAndMapOverlay(Transform canvasRoot,
            TMP_FontAsset displayFont, TMP_FontAsset displayBold, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite slotNormalSp, Sprite slotSelectedSp,
            Sprite woodBtnSp, Sprite greenBtnSp)
        {
            var pDim = UiFactory.CreatePanel("PauseModal", canvasRoot, new Color(0.08f, 0.06f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(pDim.rectTransform);
            var pBox = UiFactory.CreatePanel("PauseFrame", pDim.transform, Color.white, modalFrameSp, true, 1.15f);
            pBox.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            pBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            pBox.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            pBox.rectTransform.sizeDelta = new Vector2(520f, 440f);

            var pBanner = UiFactory.CreateText("PauseBanner", pBox.transform, "TẠM DỪNG", displayFont, 26f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            pBanner.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            pBanner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            pBanner.rectTransform.pivot = new Vector2(0.5f, 1f);
            pBanner.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            pBanner.rectTransform.sizeDelta = new Vector2(320f, 36f);

            var pInner = UiFactory.CreateRect("PauseButtons", pBox.transform);
            UiFactory.StretchFill(pInner, 54f, 44f, 54f, 114f);
            var pVlg = pInner.gameObject.AddComponent<VerticalLayoutGroup>();
            pVlg.spacing = 14f;
            pVlg.childControlWidth = true;
            pVlg.childControlHeight = true;
            pVlg.childForceExpandHeight = true;

            var resumeBtn = UiFactory.CreateCozyButton("BtnPauseResume", pInner, "Tiếp tục chơi", displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 18f, 1.5f, true);
            var openMapBtn = UiFactory.CreateCozyButton("BtnPauseOpenMap", pInner, "Bản đồ trường", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 18f, 1.5f, true);
            var controlsBtn = UiFactory.CreateCozyButton("BtnPauseControls", pInner, "Phím điều khiển", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 18f, 1.5f, true);
            var saveMenuBtn = UiFactory.CreateCozyButton("BtnPauseSaveMenu", pInner, "Lưu & Về Menu chính", displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 18f, 1.5f, true);
            var controlsRoot = BuildControlsModal(canvasRoot, displayFont, displayBold, bodyBold, modalFrameSp, sectionBoxSp, greenBtnSp, out var closeControlsBtn);

            var mDim = UiFactory.CreatePanel("CampusMapModal", canvasRoot, new Color(0.08f, 0.06f, 0.04f, 0.65f), null, true);
            UiFactory.StretchFill(mDim.rectTransform);
            var mBox = UiFactory.CreatePanel("CampusMapFrame", mDim.transform, Color.white, modalFrameSp, true, 1.0f);
            mBox.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            mBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            mBox.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            mBox.rectTransform.sizeDelta = new Vector2(980f, 672f);

            var mBanner = UiFactory.CreateText("MapBanner", mBox.transform, "BẢN ĐỒ TRƯỜNG (THEO KHU)", displayFont, 26f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            mBanner.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            mBanner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            mBanner.rectTransform.pivot = new Vector2(0.5f, 1f);
            mBanner.rectTransform.anchoredPosition = new Vector2(0f, -60f);
            mBanner.rectTransform.sizeDelta = new Vector2(540f, 40f);

            var mBody = UiFactory.CreateRect("MapBody", mBox.transform);
            UiFactory.StretchFill(mBody, 60f, 48f, 60f, 186f);
            var mVlg = mBody.gameObject.AddComponent<VerticalLayoutGroup>();
            mVlg.spacing = 10f;
            mVlg.childControlWidth = true;
            mVlg.childControlHeight = true;
            mVlg.childForceExpandHeight = false;

            var statusBox = UiFactory.CreatePanel("MapStatusBox", mBody, Color.white, sectionBoxSp, false, 1.3f);
            statusBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
            var sVlg = statusBox.gameObject.AddComponent<VerticalLayoutGroup>();
            sVlg.padding = new RectOffset(18, 18, 10, 10);
            sVlg.spacing = 4f;
            sVlg.childControlWidth = true;
            sVlg.childControlHeight = true;
            var curTxt = UiFactory.CreateText("CurrentZoneTxt", statusBox.transform, "", bodyBold, 15f, UiTheme.WoodBrown, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var targetTxt = UiFactory.CreateText("TargetZoneTxt", statusBox.transform, "", bodyBold, 14f, UiTheme.ForestDeep, TextAlignmentOptions.MidlineLeft);

            var grid = UiFactory.CreateRect("ZonesGrid", mBody);
            grid.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var glg = grid.gameObject.AddComponent<GridLayoutGroup>();
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.spacing = new Vector2(14f, 14f);
            glg.cellSize = new Vector2(276f, 128f);

            string[] areaIds = { GameIds.AREA_01, GameIds.AREA_02, GameIds.AREA_03, GameIds.AREA_04, GameIds.AREA_05 };
            string[] areaTitles =
            {
                "AREA-01\nCổng & Sân trước",
                "AREA-02\nSân / Hành lang giữa",
                "AREA-03\nGiảng đường (Tòa B)",
                "AREA-04\nThư viện",
                "AREA-05\nCăn-tin"
            };
            var nodes = new PauseAndMapOverlayUI.ZoneMapNodeRefs[areaIds.Length];
            for (int i = 0; i < areaIds.Length; i++)
            {
                var card = UiFactory.CreatePanel($"Zone_{areaIds[i]}", grid, Color.white, slotNormalSp, false, 1.5f);
                var cVlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                cVlg.padding = new RectOffset(14, 14, 14, 12);
                cVlg.spacing = 6f;
                cVlg.childAlignment = TextAnchor.MiddleCenter;
                cVlg.childControlWidth = true;
                cVlg.childControlHeight = true;

                UiFactory.CreateText("Title", card.transform, areaTitles[i], displayBold, 16.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                var b = UiFactory.CreateText("Badge", card.transform, "Khuôn viên KHTN", bodyBold, 12.5f, UiTheme.ForestDeep, TextAlignmentOptions.Center);
                nodes[i] = new PauseAndMapOverlayUI.ZoneMapNodeRefs { areaId = areaIds[i], panelBg = card, badgeText = b };
            }

            var closeRow = UiFactory.CreateRect("CloseRow", mBody);
            closeRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            var closeMapBtn = UiFactory.CreateCozyButton("BtnCloseMap", closeRow, "Đóng Bản đồ (về Tạm dừng)", displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 17f, 1.5f, true);
            UiFactory.StretchFill(closeMapBtn.GetComponent<RectTransform>(), 240f, 0f, 240f, 0f);

            BuildPauseAudioPanel(pDim.transform, displayBold, bodyBold);

            var ctrl = canvasRoot.gameObject.AddComponent<PauseAndMapOverlayUI>();
            ctrl.WireReferences(pDim.gameObject, resumeBtn, openMapBtn, saveMenuBtn,
                mDim.gameObject, closeMapBtn, curTxt, targetTxt, nodes, slotNormalSp, slotSelectedSp);
            ctrl.WireControls(controlsBtn, controlsRoot, closeControlsBtn);
            pDim.gameObject.SetActive(false);
            mDim.gameObject.SetActive(false);
            controlsRoot.SetActive(false);
            return ctrl;
        }

        /// <summary>Volume sliders in the lower right corner of the pause screen.</summary>
        static void BuildPauseAudioPanel(Transform pauseRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyBold)
        {
            var thinSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.ThinPanelPath);
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);

            var panel = UiFactory.CreatePanel("PauseAudioPanel", pauseRoot, Color.white, thinSp, true, 2f);
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-24f, 24f);
            rt.sizeDelta = new Vector2(470f, 190f);
            var vlg = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(24, 24, 18, 18);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var title = UiFactory.CreateText("Title", panel.transform, "Âm lượng", displayBold, 19f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            title.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            MainMenuSceneBuilder.CreateVolumeRow(panel.transform, "MasterRow", "Tổng", bodyBold, roundedSp, out var master, out var masterTxt);
            MainMenuSceneBuilder.CreateVolumeRow(panel.transform, "MusicRow", "Nhạc nền", bodyBold, roundedSp, out var music, out var musicTxt);
            MainMenuSceneBuilder.CreateVolumeRow(panel.transform, "SfxRow", "Hiệu ứng", bodyBold, roundedSp, out var sfx, out var sfxTxt);
            foreach (Transform row in panel.transform)
            {
                var label = row.Find("Label");
                if (label == null) continue;
                label.GetComponent<LayoutElement>().preferredWidth = 100f;
                label.GetComponent<TextMeshProUGUI>().color = UiTheme.TextLight;
                row.Find("ValueText").GetComponent<TextMeshProUGUI>().color = UiTheme.TextLight;
            }

            panel.gameObject.AddComponent<Audio.PauseAudioSliders>().Wire(master, masterTxt, music, musicTxt, sfx, sfxTxt);
        }

        /// <summary>Key list shown from the pause menu (replaces the old bottom controls bar).</summary>
        internal const string ControlsListText =
            "<b>WASD / Phím mũi tên</b>   Di chuyển 8 hướng\n" +
            "<b>Shift</b> (giữ)   Chạy nhanh (tốn Thể lực)\n" +
            "<b>E</b> hoặc <b>Click chuột</b>   Tương tác, nói chuyện\n" +
            "<b>P</b>   Mở / đóng Điện thoại\n" +
            "<b>Tab</b>   Mở / đóng Sổ Kỷ niệm\n" +
            "<b>Esc</b>   Tạm dừng · đóng bảng đang mở";

        static GameObject BuildControlsModal(Transform canvasRoot, TMP_FontAsset displayFont, TMP_FontAsset displayBold,
            TMP_FontAsset bodyBold, Sprite modalFrameSp, Sprite sectionBoxSp, Sprite greenBtnSp, out Button closeBtn)
        {
            var dim = UiFactory.CreatePanel("ControlsModal", canvasRoot, new Color(0.08f, 0.06f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            var box = UiFactory.CreatePanel("ControlsFrame", dim.transform, Color.white, modalFrameSp, true, 1.15f);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(620f, 440f);

            var banner = UiFactory.CreateText("ControlsBanner", box.transform, "PHÍM ĐIỀU KHIỂN", displayFont, 24f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            banner.rectTransform.sizeDelta = new Vector2(380f, 36f);

            var inner = UiFactory.CreatePanel("ControlsInner", box.transform, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(inner.rectTransform, 44f, 96f, 44f, 100f);
            var list = UiFactory.CreateText("ControlsList", inner.transform, ControlsListText, bodyBold, 15.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            UiFactory.StretchFill(list.rectTransform, 22f, 14f, 22f, 16f);
            list.lineSpacing = 10f;

            closeBtn = UiFactory.CreateCozyButton("BtnCloseControls", box.transform, "Đóng (về Tạm dừng)", displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 17f, 1.5f, true);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0f);
            cRt.pivot = new Vector2(0.5f, 0f);
            cRt.anchoredPosition = new Vector2(0f, 38f);
            cRt.sizeDelta = new Vector2(280f, 46f);
            return dim.gameObject;
        }

        // ==================== WORLD HELPERS ====================

        internal static Button FindChildButton(Transform root, string name)
        {
            foreach (var b in root.GetComponentsInChildren<Button>(true))
                if (b.name == name) return b;
            return null;
        }

        internal static GameObject PlaceCampusProp(Transform parent, string name, string spritePath, Vector3 pos,
            float scale, bool addCollider, Vector2 colSize, Vector2 colOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
            if (addCollider)
            {
                var box = go.AddComponent<BoxCollider2D>();
                box.size = colSize;
                box.offset = colOffset;
            }
            return go;
        }

        internal static void CreateBoundaryBox(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
        }

        internal static void PlaceTiled(Transform parent, string name, Vector2 center, Vector2 size, string texPath,
            Vector2 tiling, Color tint, int order, Mesh quad, Shader tiledShader)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var rawMat = tiledShader != null && tex != null
                ? new Material(tiledShader) { mainTexture = tex, mainTextureScale = tiling, color = tint }
                : new Material(Shader.Find("Sprites/Default")) { color = tint };
            rawMat.name = $"Ch1_{name}";
            var mat = SaveOrUpdateAsset(rawMat, $"Assets/Game/Generated/Ch1_{name}.mat");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
        }

        internal static void PlaceSolidQuad(Transform parent, string name, Vector2 center, Vector2 size, Color tint, int order, Mesh quad)
        {
            var rawMat = new Material(Shader.Find("Sprites/Default")) { name = $"Ch1_{name}", color = tint };
            var mat = SaveOrUpdateAsset(rawMat, $"Assets/Game/Generated/Ch1_{name}.mat");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
        }

        internal static T SaveOrUpdateAsset<T>(T asset, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(asset, path); return asset; }
            EditorUtility.CopySerialized(asset, existing);
            UnityEngine.Object.DestroyImmediate(asset);
            return existing;
        }

        internal static Sprite LoadSprite(string path)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) throw new InvalidOperationException("Missing sprite: " + path);
            return sp;
        }
    }
}
