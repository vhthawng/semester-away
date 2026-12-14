using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Chapter2;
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
    /// Builds Chapter2_Integration.unity: Full 32-bit Đông Hòa HCMUS Campus with a clearly marked
    /// AREA-06 entrance landmark (wooden standee + welcome mat + floating sign, separated from Anh Tuấn)
    /// + lively cozy AREA-06 Club Cafe interior (bar counter, 3 bar stools, menu chalkboard, 3 tables,
    /// warm rug, bunting fairy lights, acoustic guitar corner, boardgame shelf, potted plants, Vy + Khoa + Thảo)
    /// + upgraded MG-04 (5 ingredients x 2 drinks + interactive Stir button) + world held-cup sprite on player.
    /// </summary>
    public static class Chapter2SceneBuilder
    {
        public const string Chapter2ScenePath = "Assets/Game/Scenes/Chapter2_Integration.unity";
        const string Ch2ArtRoot = "Assets/Game/Art/Chapter2/";

        [MenuItem("Học Kỳ Đầu Tiên/04 - Build Chapter 2 Scene")]
        public static void BuildChapter2Scene()
        {
            GameBootstrapTools.EnsureFolder("Assets/Game/Scenes");
            GameBootstrapTools.EnsureFolder("Assets/Game/Generated");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/NPC");
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Chapter2");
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
            scene.name = "Chapter2_Integration";
            Physics2D.gravity = Vector2.zero;

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayFont == null) displayFont = bodyFontBold;

            var modalFrameSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodModalFramePath);
            var sectionBoxSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SectionGroupBoxPath);
            var woodBtnNormalSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = Chapter1SceneBuilder.LoadSprite(UiTheme.WoodButtonSelectedPath);
            var greenBtnSp = Chapter1SceneBuilder.LoadSprite(UiTheme.GreenButtonPrimaryPath);
            var slotNormalSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SlotTileNormalPath);
            var slotSelectedSp = Chapter1SceneBuilder.LoadSprite(UiTheme.SlotTileSelectedPath);
            var phoneIconSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/UI/Common/Sprites/CozyWood/PhoneIcon.png");
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");

            // ===== 1. CAMERA & PLAYER =====
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-16.8f, 8.2f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.0f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.28f, 0.43f, 0.25f, 1f);

            var playerVisual = CharacterCreateSceneBuilder.CreateLayeredCharacter("Player", new Vector3(-16.8f, 8.2f, 0f), 1.15f, shadowSprite);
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
            var canvas = UiFactory.CreateRootCanvas("Chapter2HudCanvas", out _);
            canvas.sortingOrder = 30000;

            Chapter1SceneBuilder.BuildStudentAndObjectiveHud(canvas.transform, catalog, displayBold, bodyFontBold,
                woodBtnNormalSp, greenBtnSp, sectionBoxSp,
                out var hudComponent, out var objTitleTxt, out var objDetailTxt, out var pauseHudBtn);

            ExplorationUiBuilder.BuildExplorationUiKit(canvas, explorer, out var memCatalog, out var journalBtn, out var journalUi,
                out var dialogueRunner, out var detector, -348f);
            hudComponent.Wire(catalog, hudComponent.StudentTitleText, hudComponent.StudentDetailText,
                null, Chapter1SceneBuilder.FindChildButton(canvas.transform, "BtnSaveAndMenu"), objDetailTxt, journalBtn, journalUi);

            var toastTransform = canvas.transform.Find("MemoryToast") as RectTransform;
            if (toastTransform != null)
                toastTransform.anchoredPosition = new Vector2(-172f, -80f);

            var bottomHint = UiFactory.CreatePanel("BottomControlsBar", canvas.transform, Color.white, woodBtnNormalSp, false, 1.6f);
            bottomHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            bottomHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            bottomHint.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomHint.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            bottomHint.rectTransform.sizeDelta = new Vector2(680f, 42f);
            var bhTxt = UiFactory.CreateText("HintText", bottomHint.transform,
                "WASD: Di chuyển · E: Tương tác · P: Điện thoại · Tab: Sổ · Esc: Tạm dừng",
                bodyFontBold, 13f, UiTheme.InkOnWood, TextAlignmentOptions.Center);
            UiFactory.StretchFill(bhTxt.rectTransform, 14f, 4f, 14f, 4f);

            var cupDoneSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-peach-tea-ice.png");
            var heldCupSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-held-world.png");
            var carryBadge = BuildCarryingDrinkBadge(canvas.transform, bodyFontBold, woodBtnSelectedSp, cupDoneSp, out var carryBadgeTxt);
            var statusBanner = Chapter1SceneBuilder.BuildMg03FeedbackBanner(canvas.transform, bodyFontBold, woodBtnSelectedSp, out var statusBannerTxt);
            statusBanner.name = "Chapter2TransientStatus";

            // ===== 3. CHAPTER 2 SYSTEMS & OVERLAYS =====
            var ch2Go = new GameObject("Chapter2Systems");
            var ch2Ctrl = ch2Go.AddComponent<Chapter2Controller>();

            var phoneUi = Chapter1SceneBuilder.BuildPhoneOverlay(canvas.transform, memCatalog, displayBold, bodyFont, bodyFontBold,
                modalFrameSp, sectionBoxSp, slotSelectedSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp, phoneIconSp);
            Chapter1SceneBuilder.BuildCornerMinimapHud(canvas.transform, bodyFontBold, sectionBoxSp, explorer, null);

            var hintCtrl = Chapter1SceneBuilder.BuildMinigameHintOverlay(canvas.transform, displayBold, bodyFont,
                woodBtnSelectedSp, greenBtnSp, modalFrameSp, sectionBoxSp);
            var mg04Ui = BuildDrinkMixMinigameOverlay(canvas.transform, displayBold, bodyFont, bodyFontBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, slotSelectedSp, woodBtnNormalSp, greenBtnSp, hintCtrl);

            var hintModal = canvas.transform.Find("MinigameHintModal");
            if (hintModal != null) hintModal.SetAsLastSibling();
            var hintBtn = canvas.transform.Find("BtnMg03Hint");
            if (hintBtn != null) hintBtn.SetAsLastSibling();

            Chapter1SceneBuilder.BuildChapterGateModal(canvas.transform, displayBold, bodyFont, woodBtnNormalSp, greenBtnSp, modalFrameSp, sectionBoxSp,
                out var gateRoot, out var gateTitle, out var gateBody, out var gateStayBtn, out var gateStayLbl, out var gateProceedBtn);
            var pauseMapUi = Chapter1SceneBuilder.BuildPauseAndMapOverlay(canvas.transform, displayFont, displayBold, bodyFontBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, slotSelectedSp, woodBtnNormalSp, greenBtnSp);
            pauseHudBtn.onClick.AddListener(pauseMapUi.OpenPause);

            // ===== 4. BUILD WORLD ZONES =====
            var quad = Chapter1SceneBuilder.SaveOrUpdateAsset(new Mesh
            {
                name = "Ch2UnitQuad",
                vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            }, "Assets/Game/Generated/Ch2UnitQuad.asset");
            var tiledShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/CampusPrototype/Runtime/CampusTiledGround.shader")
                ?? Shader.Find("Hidden/HocKyDauTien/CampusTiledGround");

            BuildCampusZone(explorer.transform, quad, tiledShader, displayBold, shadowSprite, ch2Ctrl, out var npcTuan);
            BuildClubCafeArea06Zone(quad, tiledShader, displayBold, shadowSprite, ch2Ctrl, mg04Ui, out var npcVy, out var drinkTraceObj);

            ch2Ctrl.WireReferences(
                explorer, cam, npcVy, npcTuan, dialogueRunner, mg04Ui, phoneUi, pauseMapUi,
                drinkTraceObj, objTitleTxt, objDetailTxt,
                carryBadge, carryBadgeTxt, statusBanner, statusBannerTxt,
                gateRoot, gateTitle, gateBody, gateStayBtn, gateStayLbl, gateProceedBtn);
            ch2Ctrl.SetHeldDrinkWorldSprite(heldCupSp);

            detector.RefreshRegistry();

            EditorSceneManager.SaveScene(scene, Chapter2ScenePath);
            MainMenuSceneBuilder.RegisterAllBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("CHAPTER2_SCENE_BUILD_OK: " + Chapter2ScenePath);
        }

        // ==================== ZONE A: FULL ĐÔNG HÒA CAMPUS ====================

        static void BuildCampusZone(Transform playerTransform, Mesh quad, Shader tiledShader, TMP_FontAsset displayBold, Sprite shadowSprite,
            Chapter2Controller ch2Ctrl, out NpcInteractable npcTuan)
        {
            HocKyDauTien.Prototype.Editor.CampusSceneBuilder.PopulateDongHoaCampusWorld(playerTransform);

            var root = new GameObject("Zone_DongHoa_Chapter2Interactables").transform;

            // NPC-02 Anh Tuấn at Căn-tin
            npcTuan = ExplorationUiBuilder.SpawnNpc("NPC_Tuan_Canteen", GameIds.NPC_02, "Anh Tuấn",
                "Trò chuyện với anh Tuấn (Căn-tin)", "Content/Dialogues/npc02_tuan_intro",
                new Vector3(-7.5f, 9.6f, 0f), "Assets/Game/Art/NPC/Tuan", shadowSprite);
            npcTuan.transform.SetParent(root, true);

            // Real 32-bit Hi-Bit Club House & Cafe Exterior Building right to the LEFT of Căn-tin!
            Vector3 buildingPos = new Vector3(-16.8f, 10.6f, 0f);
            // Matching brick patio + curb trim under & in front of the Club House
            Chapter1SceneBuilder.PlaceSolidQuad(root, "ClubHouse_PatioCurb", new Vector2(-16.8f, 11.2f), new Vector2(8.8f, 6.2f),
                new Color(0.54f, 0.46f, 0.39f, 1f), -8999, quad);
            Chapter1SceneBuilder.PlaceTiled(root, "ClubHouse_PatioBrick", new Vector2(-16.8f, 11.2f), new Vector2(8.4f, 5.8f),
                "Assets/CampusPrototype/Art/Tiles/tile-gach-32bit.png", new Vector2(8.4f, 5.8f),
                new Color(0.91f, 0.78f, 0.67f, 1f), -8998, quad, tiledShader);

            if (shadowSprite != null)
            {
                var sh = new GameObject("ClubHouse_Shadow");
                sh.transform.SetParent(root, false);
                sh.transform.position = buildingPos + new Vector3(0f, 0.15f, 0f);
                sh.transform.localScale = new Vector3(7.4f, 1.35f, 1f);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(0f, 0f, 0f, 0.26f);
                shSr.sortingOrder = Mathf.RoundToInt(-buildingPos.y * 100f) - 20;
            }
            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubHouse_Exterior_Area06", Ch2ArtRoot + "club-house-exterior.png",
                buildingPos, 1.48f, true, new Vector2(4.4f, 1.85f), new Vector2(0f, 1.45f));

            var signGo = new GameObject("Area06_EntranceSign");
            signGo.transform.SetParent(root, false);
            signGo.transform.position = buildingPos + new Vector3(0f, 5.55f, 0f);
            var signTxt = signGo.AddComponent<TextMeshPro>();
            signTxt.font = displayBold;
            signTxt.text = "QUÁN NƯỚC & CLB (AREA-06)";
            signTxt.fontSize = 3.0f;
            signTxt.alignment = TextAlignmentOptions.Center;
            signTxt.color = new Color(1f, 0.95f, 0.72f, 1f);
            signTxt.outlineWidth = 0.22f;
            signTxt.outlineColor = new Color(0.18f, 0.11f, 0.06f, 1f);
            signTxt.sortingOrder = 5000;

            var toArea06 = new GameObject("Portal_To_ClubCafe_Area06");
            toArea06.transform.SetParent(root, false);
            toArea06.transform.position = buildingPos + new Vector3(0f, -0.15f, 0f);
            toArea06.AddComponent<Chapter2PortalInteractable>().Configure(
                "PORTAL_TO_AREA06",
                "[E] Vào Quán nước & Khu sinh hoạt CLB (AREA-06)",
                Chapter2Zone.ClubCafeArea06, ch2Ctrl);

            // Gate Ch.2 -> Ch.3 near main entrance boulevard
            var gateObj = new GameObject("ChapterGate_Ch2ToCh3");
            gateObj.transform.SetParent(root, false);
            gateObj.transform.position = new Vector3(10.6f, -18.5f, 0f);
            gateObj.AddComponent<Chapter2GateInteractable>().Configure(ch2Ctrl);
        }

        // ==================== ZONE B: GENUINE 32-BIT AREA-06 CLUB CAFE INTERIOR ====================

        static void BuildClubCafeArea06Zone(Mesh quad, Shader tiledShader, TMP_FontAsset displayBold, Sprite shadowSprite,
            Chapter2Controller ch2Ctrl, DrinkMixMinigameUI mg04Ui, out NpcInteractable npcVy, out GameObject drinkTraceObj)
        {
            const float cx = 120f;
            var root = new GameObject("Zone_ClubCafe_Area06").transform;

            // Dark cozy interior surround
            Chapter1SceneBuilder.PlaceSolidQuad(root, "Ch2_ClubDarkSurround", new Vector2(cx, 0f), new Vector2(46f, 28f),
                new Color(0.14f, 0.11f, 0.09f, 1f), -5100, quad);
            // Warm wood-plank cafe floor
            Chapter1SceneBuilder.PlaceTiled(root, "Ch2_ClubFloor", new Vector2(cx, -0.4f), new Vector2(16.5f, 9.6f),
                Ch2ArtRoot + "tile-floor-club-32bit.png", new Vector2(16.5f, 9.6f), Color.white, -4500, quad, tiledShader);
            // Cream + wainscoting north wall
            Chapter1SceneBuilder.PlaceTiled(root, "Ch2_ClubNorthWall", new Vector2(cx, 4.8f), new Vector2(16.5f, 2.5f),
                Ch2ArtRoot + "tile-wall-club-32bit.png", new Vector2(16.5f, 1.0f), Color.white, -4300, quad, tiledShader);
            Chapter1SceneBuilder.PlaceSolidQuad(root, "Ch2_ClubTrimTop", new Vector2(cx, 6.15f), new Vector2(17.2f, 0.35f),
                new Color(0.32f, 0.21f, 0.14f, 1f), -4200, quad);

            // 3 genuine 32-bit sunlit windows across north wall
            float[] winXs = { cx - 5.8f, cx, cx + 5.8f };
            for (int i = 0; i < winXs.Length; i++)
            {
                var win = Chapter1SceneBuilder.PlaceCampusProp(root, "CafeWindow_" + i, "Assets/Game/Art/Chapter1/window-curtain-khtn.png",
                    new Vector3(winXs[i], 4.05f, 0f), 1.05f, false, Vector2.zero, Vector2.zero);
                win.GetComponent<SpriteRenderer>().sortingOrder = -4100;
            }

            // Genuine 32-bit Chalkboard Menu / Club Schedule on left-center north wall (interactive)
            var chalkMenu = Chapter1SceneBuilder.PlaceCampusProp(root, "ClubChalkboardMenu", "Assets/Game/Art/Chapter1/chalkboard-khtn.png",
                new Vector3(cx - 2.9f, 3.65f, 0f), 0.72f, false, Vector2.zero, Vector2.zero);
            var chalkSr = chalkMenu.GetComponent<SpriteRenderer>();
            chalkSr.sortingOrder = -4050;
            chalkMenu.AddComponent<NpcInteractable>().Configure("PROP_CLUB_MENU", "Bảng Thực Đơn & Lịch CLB",
                "[E] Xem Bảng Thực đơn & Lịch CLB", "Content/Dialogues/ch2_club_board",
                chalkSr, chalkSr.sprite, chalkSr.sprite, chalkSr.sprite);

            // Genuine 32-bit Club Cork Bulletin Board on right-center north wall (interactive)
            var board = Chapter1SceneBuilder.PlaceCampusProp(root, "ClubBulletinBoard", Ch2ArtRoot + "club-board-khtn.png",
                new Vector3(cx + 2.9f, 3.65f, 0f), 1.20f, false, Vector2.zero, Vector2.zero);
            var boardSr = board.GetComponent<SpriteRenderer>();
            boardSr.sortingOrder = -4050;
            board.AddComponent<NpcInteractable>().Configure("BOARD_CLUB_AREA06", "Bảng thông báo CLB",
                "[E] Xem Bảng thông báo CLB", "Content/Dialogues/ch2_club_bookshelf",
                boardSr, boardSr.sprite, boardSr.sprite, boardSr.sprite);

            // Genuine 32-bit Drink Counter on the left (MG-04 trigger)
            var counter = Chapter1SceneBuilder.PlaceCampusProp(root, "DrinkCounter_Area06", Ch2ArtRoot + "drink-counter-khtn.png",
                new Vector3(cx - 4.6f, 1.15f, 0f), 1.45f, true, new Vector2(2.2f, 0.85f), new Vector2(0f, 0.45f));
            counter.AddComponent<DrinkCounterInteractable>().Configure(ch2Ctrl, mg04Ui);

            // Genuine 32-bit Club Tables (Main table for Vy + 2 lively student group tables)
            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubActivityTable_Main", Ch2ArtRoot + "club-table-khtn.png",
                new Vector3(cx + 2.4f, 1.05f, 0f), 1.32f, true, new Vector2(1.8f, 0.85f), new Vector2(0f, 0.40f));

            drinkTraceObj = Chapter1SceneBuilder.PlaceCampusProp(root, "ClubFlyerDrinkTrace", Ch2ArtRoot + "club-flyer-drink-trace.png",
                new Vector3(cx + 2.4f, 1.70f, 0f), 0.92f, false, Vector2.zero, Vector2.zero);
            drinkTraceObj.GetComponent<SpriteRenderer>().sortingOrder = Mathf.RoundToInt(-(1.05f) * 100f) + 25;
            drinkTraceObj.SetActive(false);

            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubLoungeTable_Left", Ch2ArtRoot + "club-table-khtn.png",
                new Vector3(cx - 4.5f, -2.45f, 0f), 1.25f, true, new Vector2(1.7f, 0.80f), new Vector2(0f, 0.38f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubLoungeTable_Right", Ch2ArtRoot + "club-table-khtn.png",
                new Vector3(cx + 4.4f, -2.45f, 0f), 1.25f, true, new Vector2(1.7f, 0.80f), new Vector2(0f, 0.38f));

            // Genuine 32-bit indoor greenery in corners (using real converted campus foliage)
            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubFoliage_NW", "Assets/CampusPrototype/Art/bui-cay-tron-v1.png",
                new Vector3(cx - 7.3f, 2.75f, 0f), 0.95f, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubFoliage_NE", "Assets/CampusPrototype/Art/bui-cay-tron-v1.png",
                new Vector3(cx + 7.3f, 2.75f, 0f), 0.95f, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubFoliage_SW", "Assets/CampusPrototype/Art/bui-cay-tron-v1.png",
                new Vector3(cx - 7.3f, -4.15f, 0f), 0.90f, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            Chapter1SceneBuilder.PlaceCampusProp(root, "ClubFoliage_SE", "Assets/CampusPrototype/Art/bui-cay-tron-v1.png",
                new Vector3(cx + 7.3f, -4.15f, 0f), 0.90f, true, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));

            // 3 VISIBLE Genuine 32-bit Hi-Bit Student NPCs (Vy, Khoa, Thảo)
            npcVy = ExplorationUiBuilder.SpawnNpc("NPC_Vy_ClubArea06", GameIds.NPC_01, "Vy",
                "Trò chuyện với Vy (Khu sinh hoạt CLB)", "Content/Dialogues/ch2_vy_q06_request",
                new Vector3(cx + 0.85f, 1.90f, 0f), "Assets/Game/Art/NPC/Vy", shadowSprite);
            npcVy.transform.SetParent(root, true);

            var npcKhoa = ExplorationUiBuilder.SpawnNpc("NPC_Club_Khoa", "NPC-CLB-KHOA", "Khoa (CLB)",
                "Trò chuyện với Khoa (Ban Âm nhạc CLB)", "Content/Dialogues/ch2_club_member_khoa",
                new Vector3(cx + 5.7f, -1.75f, 0f), "Assets/Game/Art/NPC/ClubKhoa", shadowSprite);
            npcKhoa.transform.SetParent(root, true);

            var npcThao = ExplorationUiBuilder.SpawnNpc("NPC_Club_Thao", "NPC-CLB-THAO", "Thảo (CLB)",
                "Trò chuyện với Thảo (Ban Truyền thông CLB)", "Content/Dialogues/ch2_club_member_thao",
                new Vector3(cx - 2.85f, -1.85f, 0f), "Assets/Game/Art/NPC/ClubThao", shadowSprite);
            npcThao.transform.SetParent(root, true);

            // Room header sign
            var titleGo = new GameObject("Area06_Label");
            titleGo.transform.SetParent(root, false);
            titleGo.transform.position = new Vector3(cx, 5.75f, 0f);
            var titleTxt = titleGo.AddComponent<TextMeshPro>();
            titleTxt.font = displayBold;
            titleTxt.text = "QUÁN NƯỚC & KHU SINH HOẠT CLB KHTN (AREA-06)";
            titleTxt.fontSize = 3.1f;
            titleTxt.alignment = TextAlignmentOptions.Center;
            titleTxt.color = new Color(0.98f, 0.94f, 0.84f, 1f);
            titleTxt.sortingOrder = -3900;

            // Exit portal back to Đông Hòa campus
            var exitDoor = new GameObject("Portal_Exit_ClubCafe");
            exitDoor.transform.SetParent(root, false);
            exitDoor.transform.position = new Vector3(cx, -4.45f, 0f);
            exitDoor.AddComponent<Chapter2PortalInteractable>().Configure(
                "PORTAL_EXIT_AREA06",
                "[E] Ra lại khuôn viên trường Đông Hòa",
                Chapter2Zone.CampusArea02, ch2Ctrl);

            Chapter1SceneBuilder.PlaceSolidQuad(root, "Ch2_ExitThreshold", new Vector2(cx, -4.65f), new Vector2(2.6f, 0.55f),
                new Color(0.46f, 0.30f, 0.19f, 1f), -4450, quad);

            // Room boundary colliders
            Chapter1SceneBuilder.CreateBoundaryBox(root, "ClubWallNorth", new Vector2(cx, 3.55f), new Vector2(17.2f, 0.6f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "ClubWallSouth", new Vector2(cx, -5.35f), new Vector2(17.2f, 0.6f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "ClubWallWest", new Vector2(cx - 8.35f, -0.4f), new Vector2(0.6f, 10.5f));
            Chapter1SceneBuilder.CreateBoundaryBox(root, "ClubWallEast", new Vector2(cx + 8.35f, -0.4f), new Vector2(0.6f, 10.5f));
        }

        // ==================== MG-04 (5 INGREDIENTS x 2 DRINKS + STIR) & CARRYING HUD ====================

        static GameObject BuildCarryingDrinkBadge(Transform canvasRoot, TMP_FontAsset bodyBold, Sprite bgSp, Sprite cupSp,
            out TextMeshProUGUI badgeText)
        {
            var badge = UiFactory.CreatePanel("CarryingDrinkBadge", canvasRoot, Color.white, bgSp, false, 1.5f);
            badge.rectTransform.anchorMin = new Vector2(0f, 1f);
            badge.rectTransform.anchorMax = new Vector2(0f, 1f);
            badge.rectTransform.pivot = new Vector2(0f, 1f);
            badge.rectTransform.anchoredPosition = new Vector2(22f, -206f);
            badge.rectTransform.sizeDelta = new Vector2(360f, 48f);

            var iconGo = new GameObject("CupIcon", typeof(RectTransform), typeof(Image));
            iconGo.transform.SetParent(badge.transform, false);
            var iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0f, 0.5f);
            iconRt.anchoredPosition = new Vector2(12f, 0f);
            iconRt.sizeDelta = new Vector2(34f, 34f);
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = cupSp;
            iconImg.preserveAspect = true;

            badgeText = UiFactory.CreateText("Label", badge.transform, "Đang cầm: Khay Trà đào đá (Giao cho Vy)",
                bodyBold, 14f, UiTheme.InkOnWood, TextAlignmentOptions.MidlineLeft);
            UiFactory.StretchFill(badgeText.rectTransform, 52f, 4f, 12f, 4f);

            badge.gameObject.SetActive(false);
            return badge.gameObject;
        }

        static DrinkMixMinigameUI BuildDrinkMixMinigameOverlay(
            Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite slotNormalSp, Sprite slotSelectedSp,
            Sprite woodBtnNormalSp, Sprite greenBtnSp, MinigameHintController hintCtrl)
        {
            var cupEmptySp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-empty.png");
            var cupPeachSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-peach-tea.png");
            var cupPeachSlicesSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-peach-slices.png");
            var cupPeachDoneSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-peach-tea-ice.png");
            var cupMilkSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-milk-tea.png");
            var cupMilkDoneSp = AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "cup-milk-tea-ice.png");

            var ingIcons = new[]
            {
                AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "ing-peach-tea.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "ing-fresh-milk.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "ing-ice-cubes.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "ing-peach-slices.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(Ch2ArtRoot + "ing-mint-leaf.png")
            };

            var overlay = UiFactory.CreatePanel("DrinkMixMinigameModal", canvasRoot, new Color(0.08f, 0.06f, 0.05f, 0.65f), null, true);
            UiFactory.StretchFill(overlay.rectTransform);

            var card = UiFactory.CreatePanel("Card", overlay.transform, Color.white, modalFrameSp, false, 1.3f);
            card.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(880f, 600f);

            var titleTxt = UiFactory.CreateText("Title", card.transform, "Quầy Pha Nước CLB — Đơn 1/2 (cho Vy): Trà đào đá",
                displayBold, 22f, UiTheme.InkOnWood, TextAlignmentOptions.Center);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            titleTxt.rectTransform.sizeDelta = new Vector2(-48f, 34f);

            var progressTxt = UiFactory.CreateText("ProgressText", card.transform, "Tiến độ: Ly 1 / 2",
                bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            progressTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            progressTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            progressTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            progressTxt.rectTransform.anchoredPosition = new Vector2(0f, -50f);
            progressTxt.rectTransform.sizeDelta = new Vector2(-48f, 22f);

            // 4-step Order Ticket Panel (Icons + Text)
            var ticketBox = UiFactory.CreatePanel("OrderTicketBox", card.transform, Color.white, sectionBoxSp, false, 1.3f);
            ticketBox.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            ticketBox.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            ticketBox.rectTransform.pivot = new Vector2(0.5f, 1f);
            ticketBox.rectTransform.anchoredPosition = new Vector2(0f, -76f);
            ticketBox.rectTransform.sizeDelta = new Vector2(800f, 70f);
            var ticketHlg = ticketBox.gameObject.AddComponent<HorizontalLayoutGroup>();
            ticketHlg.padding = new RectOffset(14, 14, 10, 10);
            ticketHlg.spacing = 10f;
            ticketHlg.childControlWidth = true;
            ticketHlg.childControlHeight = true;
            ticketHlg.childForceExpandWidth = true;

            var sTxts = new TextMeshProUGUI[4];
            var sBadges = new Image[4];
            var sIcons = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                sBadges[i] = BuildTicketStep(ticketBox.transform, "Step" + (i + 1), ingIcons[i], $"{i + 1}. Bước {i + 1}",
                    bodyBold, out sTxts[i], out sIcons[i]);
            }

            // Center Cup Stage + Interactive Stir Button
            var cupStage = UiFactory.CreatePanel("CupStage", card.transform, Color.white, sectionBoxSp, false, 1.3f);
            cupStage.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            cupStage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            cupStage.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            cupStage.rectTransform.anchoredPosition = new Vector2(-80f, 44f);
            cupStage.rectTransform.sizeDelta = new Vector2(210f, 166f);

            var cupGo = new GameObject("CupImage", typeof(RectTransform), typeof(Image));
            cupGo.transform.SetParent(cupStage.transform, false);
            var cupRt = cupGo.GetComponent<RectTransform>();
            cupRt.anchorMin = new Vector2(0.5f, 0.5f);
            cupRt.anchorMax = new Vector2(0.5f, 0.5f);
            cupRt.sizeDelta = new Vector2(128f, 138f);
            var cupImg = cupGo.GetComponent<Image>();
            cupImg.sprite = cupEmptySp;
            cupImg.preserveAspect = true;

            var stirBtn = UiFactory.CreateCozyButton("BtnStirCup", card.transform, "Khuấy đều (0/3)",
                displayBold, greenBtnSp, UiTheme.InkOnDark, out var stirLbl, 18f, 1.4f, true);
            var stirRt = stirBtn.GetComponent<RectTransform>();
            stirRt.anchorMin = new Vector2(0.5f, 0.5f);
            stirRt.anchorMax = new Vector2(0.5f, 0.5f);
            stirRt.pivot = new Vector2(0.5f, 0.5f);
            stirRt.anchoredPosition = new Vector2(165f, 44f);
            stirRt.sizeDelta = new Vector2(220f, 64f);
            stirBtn.gameObject.SetActive(false);

            // Feedback Banner
            var fbBox = UiFactory.CreatePanel("FeedbackBox", card.transform, Color.white, sectionBoxSp, false, 1.3f);
            fbBox.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            fbBox.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            fbBox.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            fbBox.rectTransform.anchoredPosition = new Vector2(0f, -66f);
            fbBox.rectTransform.sizeDelta = new Vector2(800f, 46f);
            var fbTxt = UiFactory.CreateText("FeedbackText", fbBox.transform,
                "Chọn nguyên liệu theo đúng thứ tự trên phiếu!",
                bodyFont, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            UiFactory.StretchFill(fbTxt.rectTransform, 14f, 4f, 14f, 4f);

            // 5 Ingredient Buttons Row
            var ingButtons = new Button[5];
            var ingHighlights = new Image[5];
            var ingNames = new[] { "Trà đào", "Sữa tươi", "Đá viên", "Lát đào", "Bạc hà" };

            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * 160f;
                var hl = UiFactory.CreatePanel("Highlight_" + i, card.transform, new Color(0.76f, 0.65f, 0.50f, 0.50f), slotSelectedSp, false, 1.3f);
                hl.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                hl.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                hl.rectTransform.pivot = new Vector2(0.5f, 0f);
                hl.rectTransform.anchoredPosition = new Vector2(x, 78f);
                hl.rectTransform.sizeDelta = new Vector2(148f, 124f);
                ingHighlights[i] = hl;

                var btn = UiFactory.CreateCozyButton("BtnIng_" + i, hl.transform, "", bodyBold,
                    slotNormalSp, UiTheme.InkPrimary, out _, 14f, 1.3f, false);
                UiFactory.StretchFill(btn.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);
                ingButtons[i] = btn;

                var icGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                icGo.transform.SetParent(btn.transform, false);
                var icRt = icGo.GetComponent<RectTransform>();
                icRt.anchorMin = new Vector2(0.5f, 1f);
                icRt.anchorMax = new Vector2(0.5f, 1f);
                icRt.pivot = new Vector2(0.5f, 1f);
                icRt.anchoredPosition = new Vector2(0f, -10f);
                icRt.sizeDelta = new Vector2(64f, 64f);
                var icImg = icGo.GetComponent<Image>();
                icImg.sprite = ingIcons[i];
                icImg.preserveAspect = true;

                var lbl = UiFactory.CreateText("Name", btn.transform, ingNames[i],
                    bodyBold, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
                lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
                lbl.rectTransform.anchorMax = new Vector2(1f, 0f);
                lbl.rectTransform.pivot = new Vector2(0.5f, 0f);
                lbl.rectTransform.anchoredPosition = new Vector2(0f, 8f);
                lbl.rectTransform.sizeDelta = new Vector2(-8f, 24f);
            }

            // Bottom Controls
            var keyHint = UiFactory.CreateText("KeyHint", card.transform,
                "Chuột hoặc A/D + E/Enter chọn nguyên liệu · Space/Click để Khuấy · Không đếm ngược",
                bodyFont, 13f, UiTheme.InkOnWood, TextAlignmentOptions.MidlineLeft);
            keyHint.rectTransform.anchorMin = new Vector2(0f, 0f);
            keyHint.rectTransform.anchorMax = new Vector2(0f, 0f);
            keyHint.rectTransform.pivot = new Vector2(0f, 0f);
            keyHint.rectTransform.anchoredPosition = new Vector2(40f, 24f);
            keyHint.rectTransform.sizeDelta = new Vector2(560f, 34f);

            var leaveBtn = UiFactory.CreateCozyButton("BtnLeaveMg04", card.transform, "Rời quầy (Esc)",
                bodyBold, woodBtnNormalSp, UiTheme.InkOnWood, out _, 15f, 1.4f, true);
            var leaveRt = leaveBtn.GetComponent<RectTransform>();
            leaveRt.anchorMin = new Vector2(1f, 0f);
            leaveRt.anchorMax = new Vector2(1f, 0f);
            leaveRt.pivot = new Vector2(1f, 0f);
            leaveRt.anchoredPosition = new Vector2(-40f, 20f);
            leaveRt.sizeDelta = new Vector2(180f, 44f);

            var mg04 = canvasRoot.gameObject.AddComponent<DrinkMixMinigameUI>();
            mg04.WireReferences(
                overlay.gameObject, titleTxt, progressTxt, sTxts, sBadges, sIcons,
                cupImg, cupEmptySp, cupPeachSp, cupPeachSlicesSp, cupPeachDoneSp, cupMilkSp, cupMilkDoneSp,
                ingIcons, fbTxt, stirBtn, stirLbl, ingButtons, ingHighlights, leaveBtn, hintCtrl);
            overlay.gameObject.SetActive(false);
            return mg04;
        }

        static Image BuildTicketStep(Transform parent, string name, Sprite iconSp, string label,
            TMP_FontAsset font, out TextMeshProUGUI textComp, out Image iconImg)
        {
            var box = UiFactory.CreatePanel(name, parent, new Color(0.84f, 0.68f, 0.44f, 1f), null, false);

            var icGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icGo.transform.SetParent(box.transform, false);
            var icRt = icGo.GetComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0f, 0.5f);
            icRt.anchorMax = new Vector2(0f, 0.5f);
            icRt.pivot = new Vector2(0f, 0.5f);
            icRt.anchoredPosition = new Vector2(8f, 0f);
            icRt.sizeDelta = new Vector2(36f, 36f);
            iconImg = icGo.GetComponent<Image>();
            iconImg.sprite = iconSp;
            iconImg.preserveAspect = true;

            textComp = UiFactory.CreateText("Label", box.transform, label, font, 14f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft);
            UiFactory.StretchFill(textComp.rectTransform, 48f, 4f, 8f, 4f);
            return box;
        }
    }
}
