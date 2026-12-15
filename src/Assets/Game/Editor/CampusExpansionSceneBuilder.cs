using System.IO;
using HocKyDauTien.Game.Campus;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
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
    /// Builds Scene_Campus.unity (Member B2) by cloning the full Đông Hòa KHTN CS2 campus
    /// + 3-floor Tòa B + B204 from Chapter1_FirstDay, layering A1/A2 Survival HUD &amp; VFX,
    /// Student ID desk, VinBus 08 return stop, Canteen hot-food recovery counter,
    /// PersonAMinigameHub (RQ-01..04), and RepeatableQuestInteractables (RQ-01..06, RQ-09, RQ-12).
    /// </summary>
    public static class CampusExpansionSceneBuilder
    {
        public const string CampusScenePath = "Assets/Game/Scenes/Scene_Campus.unity";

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
            CharacterCreateSceneBuilder.ReimportFolder("Assets/Game/Art/Survival");
            RepeatableQuestAssetGenerator.GenerateOrUpdateAll();

            var scene = EditorSceneManager.OpenScene(Chapter1SceneBuilder.Chapter1ScenePath, OpenSceneMode.Single);

            var cam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            var explorer = Object.FindAnyObjectByType<PlayerExplorer>();
            var canvasObj = GameObject.Find("Chapter1HudCanvas");
            var canvas = canvasObj != null ? canvasObj.GetComponent<Canvas>() : Object.FindAnyObjectByType<Canvas>();
            var minimapHud = Object.FindAnyObjectByType<CampusMinimapHud>();
            var detector = explorer != null ? explorer.GetComponent<InteractionDetector>() : Object.FindAnyObjectByType<InteractionDetector>();

            if (explorer != null)
                explorer.SurvivalModeEnabled = true;

            // Reflow top-left / bottom HUD anchors so SurvivalStatsPanel never overlaps Chapter 1 cards
            var studentCard = canvas.transform.Find("StudentCard") as RectTransform;
            if (studentCard != null)
            {
                studentCard.anchoredPosition = new Vector2(20f, -18f);
                studentCard.sizeDelta = new Vector2(360f, 70f);
                var detailTmp = studentCard.Find("StudentDetail")?.GetComponent<TextMeshProUGUI>();
                if (detailTmp != null) detailTmp.fontSize = 11.2f;
            }

            var objCard = canvas.transform.Find("ObjectiveCard") as RectTransform;
            if (objCard != null)
            {
                objCard.anchoredPosition = new Vector2(20f, -264f);
                objCard.sizeDelta = new Vector2(336f, 94f);
            }

            var memToast = canvas.transform.Find("MemoryToast") as RectTransform;
            if (memToast != null)
                memToast.anchoredPosition = new Vector2(-22f, -134f);

            var bottomBar = canvas.transform.Find("BottomControlsBar") as RectTransform;
            if (bottomBar != null)
            {
                bottomBar.anchoredPosition = new Vector2(40f, 16f);
                bottomBar.sizeDelta = new Vector2(660f, 40f);
                var hintTxt = bottomBar.Find("HintText")?.GetComponent<TextMeshProUGUI>();
                if (hintTxt != null)
                {
                    hintTxt.text = "WASD (8 hướng) · Shift: Chạy nhanh · E: Tương tác · P: Điện thoại · Tab: Sổ · Esc: Tạm dừng";
                    hintTxt.fontSize = 12f;
                }
            }

            // Layer Survival HUD + DayCycle Lighting + Overthinking VFX
            SurvivalHudBuilder.BuildSurvivalOverlayKit(canvas, explorer, cam, out var survivalHud, out _, out _);

            var catalog = AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(CharacterCreateSceneBuilder.CatalogPath);
            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;

            var modalFrameSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodModalFramePath);
            var sectionBoxSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SectionGroupBoxPath);
            var woodBtnNormalSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonSelectedPath);
            var greenBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.GreenButtonPrimaryPath);
            var roundedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.RoundedSpritePath);
            var shadowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Tiles/shadow-oval-32bit.png");

            BuildCanteenModal(canvas.transform, displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, greenBtnSp,
                out var canteenRoot, out var canteenInfo, out var banhMiBtn, out var comSuonBtn, out var comboBtn, out var closeCanteenBtn);

            BuildBusReturnModal(canvas.transform, displayBold, bodyFont, modalFrameSp, sectionBoxSp,
                woodBtnNormalSp, greenBtnSp,
                out var busRoot, out var busInfo, out var boardBusBtn, out var boardBusLbl, out var closeBusBtn);

            var sysGo = new GameObject("CampusExpansionSystems");
            var ctrl = sysGo.AddComponent<CampusExpansionController>();
            var mgHub = WirePersonAMinigameHub(sysGo, canvas, catalog, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp, shadowSprite);
            WirePersonBMinigameHub(sysGo, canvas, displayBold, bodyFont, bodyBold,
                modalFrameSp, sectionBoxSp, woodBtnNormalSp, greenBtnSp, roundedSp);

            ctrl.WireReferences(
                explorer, survivalHud, minimapHud, mgHub, detector,
                canteenRoot, canteenInfo, banhMiBtn, comSuonBtn, comboBtn, closeCanteenBtn,
                busRoot, busInfo, boardBusBtn, boardBusLbl, closeBusBtn);

            BuildCampusExpansionInteractables(ctrl, catalog, bodyBold, shadowSprite);

            if (detector != null)
                detector.RefreshRegistry();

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
                AssetDatabase.LoadAssetAtPath<Sprite>(MgArt + "q8-trash-bag.png"));
            return mgHub;
        }

        static PersonBMinigameHub WirePersonBMinigameHub(
            GameObject host, Canvas canvas,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnNormalSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            const string MgArt = "Assets/Game/Art/Minigames/";
            const string Ch2Art = "Assets/Game/Art/Chapter2/";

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
                });
            return hub;
        }

        static void BuildCampusExpansionInteractables(
            CampusExpansionController ctrl,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset labelFont,
            Sprite shadowSprite)
        {
            var root = new GameObject("Zone_DongHoa_CampusExpansion").transform;
            const string CampusArt = "Assets/Game/Art/Campus/";
            const string Ch2Art = "Assets/Game/Art/Chapter2/";
            const string DormArt = "Assets/Game/Art/DormStreet/";

            // 1. Main Gate: Student ID Card Desk & VinBus 08 Return Stop
            var idDeskGo = SpawnStationVisual("Campus_StudentIdDesk", CampusArt + "student-id-desk.png",
                new Vector3(13.2f, -17.2f, 0f), 1.75f, true, root);
            AddWorldLabel(idDeskGo.transform, "Bàn Thẻ SV", labelFont, new Vector3(0f, 1.55f, 0f));
            idDeskGo.AddComponent<StudentIdDeskInteractable>().Configure(ctrl);

            var busStopGo = SpawnStationVisual("Campus_VinBus08Stop", DormArt + "bus-shelter-hcmc.png",
                new Vector3(6.8f, -17.2f, 0f), 3.4f, true, root);
            AddWorldLabel(busStopGo.transform, "VinBus 08", labelFont, new Vector3(0f, 2.05f, 0f));
            busStopGo.AddComponent<CampusBus08Interactable>().Configure(ctrl);

            SpawnStationVisual("Campus_VinBus08_Vehicle", DormArt + "vinbus-08-hcmc.png",
                new Vector3(6.2f, -22.4f, 0f), 4.0f, false, root);

            // 2. Canteen: Hot-Food Recovery Counter & RQ-06 Tray Balance
            var canteenCounterGo = SpawnStationVisual("Campus_CanteenFoodCounter", CampusArt + "canteen-food-counter.png",
                new Vector3(-4.2f, 9.6f, 0f), 2.15f, true, root);
            AddWorldLabel(canteenCounterGo.transform, "Quầy Cơm Căn-tin", labelFont, new Vector3(0f, 2.05f, 0f));
            canteenCounterGo.AddComponent<CanteenFoodCounterInteractable>().Configure(ctrl);

            SpawnQuestStation("Quest_RQ06_CanteenTray", GameIds.RQ_06, Ch2Art + "club-table-khtn.png",
                new Vector3(-10.2f, 9.6f, 0f), 1.45f, 1.35f, labelFont, root);

            // 3. Library / Building B4.2: RQ-01 Study & RQ-04 Course Registration
            SpawnQuestStation("Quest_RQ01_LibraryStudy", GameIds.RQ_01, "Assets/Game/Art/Chapter1/desk-row-khtn.png",
                new Vector3(4.0f, 10.6f, 0f), 1.6f, 1.25f, labelFont, root);

            SpawnQuestStation("Quest_RQ04_CourseReg", GameIds.RQ_04, CampusArt + "registration-kiosk.png",
                new Vector3(6.8f, 10.6f, 0f), 1.15f, 1.80f, labelFont, root);

            // 4. Building B & B204: RQ-03 Lecture QTE (inside B204) & RQ-05 Repeatable Room Search (Courtyard B-C)
            SpawnQuestStation("Quest_RQ03_LectureQte", GameIds.RQ_03, null,
                new Vector3(246.4f, 2.55f, 0f), 1.0f, 0.9f, labelFont, root, addCollider: false);

            SpawnQuestStation("Quest_RQ05_FindRoom", GameIds.RQ_05, Ch2Art + "club-board-khtn.png",
                new Vector3(-24.8f, -2.5f, 0f), 1.35f, 1.55f, labelFont, root);

            // 5. Central Pond: RQ-02 Park Exercise
            SpawnQuestStation("Quest_RQ02_ParkExercise", GameIds.RQ_02, CampusArt + "park-jogging-sign.png",
                new Vector3(20.6f, -1.4f, 0f), 0.85f, 1.85f, labelFont, root);

            // 6. Parking Lot 1: RQ-12 Motorbike Rush Hour Puzzle
            SpawnQuestStation("Quest_RQ12_ParkingLot", GameIds.RQ_12, Ch2Art + "club-board-khtn.png",
                new Vector3(-16.0f, -19.2f, 0f), 1.35f, 1.35f, labelFont, root);

            // 7. Vườn Điều Courtyard: RQ-09 Make New Friends + 2 Student Props
            SpawnQuestStation("Quest_RQ09_MakeFriends", GameIds.RQ_09, Ch2Art + "club-table-khtn.png",
                new Vector3(16.8f, 1.6f, 0f), 1.4f, 1.05f, labelFont, root);

            SpawnBackgroundStudent("BgStudent_Bookworm", new Vector3(15.6f, 2.5f, 0f),
                GenderId.Male, GameIds.HAIR_MALE_SOFT, GameIds.EYE_GLASSES, GameIds.SKIN_LIGHT, GameIds.OUTFIT_FIT_CNTT,
                catalog, shadowSprite, root);
            SpawnBackgroundStudent("BgStudent_Gamer", new Vector3(18.0f, 2.5f, 0f),
                GenderId.Female, GameIds.HAIR_FEMALE_BOB, GameIds.EYE_ROUND, GameIds.SKIN_TAN, GameIds.OUTFIT_BIO_POLO,
                catalog, shadowSprite, root);
        }

        static void SpawnQuestStation(
            string goName, string questId, string spritePath, Vector3 pos,
            float targetWidth, float labelOffsetY, TMP_FontAsset font, Transform parent, bool addCollider = true)
        {
            var go = string.IsNullOrEmpty(spritePath)
                ? new GameObject(goName)
                : SpawnStationVisual(goName, spritePath, pos, targetWidth, addCollider, parent);

            if (string.IsNullOrEmpty(spritePath))
            {
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
            }

            var label = AddWorldLabel(go.transform, questId, font, new Vector3(0f, labelOffsetY, 0f));
            var asset = Resources.Load<RepeatableQuestDataSO>("Quests/" + questId);
            var rq = go.AddComponent<RepeatableQuestInteractable>();
            rq.Configure(questId, asset, label);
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

        static void BuildCanteenModal(
            Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            out GameObject root, out TextMeshProUGUI infoTxt,
            out Button banhMiBtn, out Button comSuonBtn, out Button comboBtn, out Button closeBtn)
        {
            var dim = UiFactory.CreatePanel("CampusCanteenModal", canvasRoot, new Color(0.08f, 0.06f, 0.04f, 0.62f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            root = dim.gameObject;

            var box = UiFactory.CreatePanel("CanteenBox", dim.transform, Color.white, modalFrameSp, true, 1.15f);
            box.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(680f, 440f);

            var banner = UiFactory.CreateText("Banner", box.transform, "QUẦY CƠM CĂN-TIN KHTN",
                displayBold, 22f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            banner.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            banner.rectTransform.sizeDelta = new Vector2(420f, 34f);

            var inner = UiFactory.CreatePanel("Inner", box.transform, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(inner.rectTransform, 44f, 40f, 44f, 96f);
            var vlg = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 18, 18);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            infoTxt = UiFactory.CreateText("CanteenInfo", inner.transform, "", bodyFont, 15f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            infoTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;

            banhMiBtn = UiFactory.CreateCozyButton("BtnMealBanhMi", inner.transform, "Bánh mì trứng — 15 Xu (+25 Thể lực)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 15.5f, 1.5f, true);
            banhMiBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            comSuonBtn = UiFactory.CreateCozyButton("BtnMealComSuon", inner.transform, "Cơm tấm sườn trứng — 30 Xu (+55 Thể lực)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 15.5f, 1.5f, true);
            comSuonBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            comboBtn = UiFactory.CreateCozyButton("BtnMealCombo", inner.transform, "Combo Cơm + Trà đá — 45 Xu (+80 Thể lực, +15 Tinh thần)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 15.5f, 1.5f, true);
            comboBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;

            closeBtn = UiFactory.CreateCozyButton("BtnCloseCanteen", inner.transform, "Đóng (Esc)",
                displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 15.5f, 1.5f, true);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

            root.SetActive(false);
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

            var box = UiFactory.CreatePanel("BusBox", dim.transform, Color.white, modalFrameSp, true, 1.15f);
            box.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(640f, 360f);

            var banner = UiFactory.CreateText("Banner", box.transform, "TRẠM XE BUÝT TUYẾN 08",
                displayBold, 22f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            banner.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            banner.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            banner.rectTransform.sizeDelta = new Vector2(420f, 34f);

            var inner = UiFactory.CreatePanel("Inner", box.transform, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(inner.rectTransform, 44f, 40f, 44f, 96f);
            var vlg = inner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 18, 18);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            infoTxt = UiFactory.CreateText("BusInfo", inner.transform, "", bodyFont, 15f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            infoTxt.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            boardBtn = UiFactory.CreateCozyButton("BtnBoardBus", inner.transform, "Lên VinBus 08 về Xóm trọ",
                displayBold, greenBtnSp, UiTheme.InkOnDark, out boardLbl, 16f, 1.5f, true);
            boardBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            closeBtn = UiFactory.CreateCozyButton("BtnCloseBus", inner.transform, "Ở lại trường (Esc)",
                displayBold, woodBtnSp, UiTheme.InkOnWood, out _, 15.5f, 1.5f, true);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

            root.SetActive(false);
        }
    }
}
