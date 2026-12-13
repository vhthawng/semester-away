using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Dialogue;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Journal;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Editor
{
    /// <summary>
    /// Builds MemoryCatalog.asset (9 P0 memories + NPC-01 Vy & NPC-02 Tuan) and attaches the full
    /// Cozy Wood Exploration HUD (Interaction prompt, DialogueRunner, MemoryJournalUI, MemoryToastUI)
    /// plus world NPCs and campus notice board to any exploration scene (starting with GamePlayground).
    /// </summary>
    public static class ExplorationUiBuilder
    {
        public const string MemoryCatalogPath = "Assets/Game/Journal/MemoryCatalog.asset";
        public const string DialogueFramePath = "Assets/Game/UI/Common/Sprites/CozyWood/DialogueBoxFrame.png";

        public static MemoryCatalog BuildOrLoadMemoryCatalog()
        {
            ConfigureNpcAndMemoryImporters();

            var catalog = AssetDatabase.LoadAssetAtPath<MemoryCatalog>(MemoryCatalogPath);
            if (catalog == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MemoryCatalogPath));
                catalog = ScriptableObject.CreateInstance<MemoryCatalog>();
                AssetDatabase.CreateAsset(catalog, MemoryCatalogPath);
            }

            catalog.memories = new List<MemoryDefinition>
            {
                CreateMem(GameIds.MEM_01, "Cửa lớp ngày đầu", MemoryCategory.Study, true,
                    "Tìm đúng phòng giảng đường đầu tiên trong Chương 1.",
                    "Tiếng trống trường vừa dứt, cánh cửa phòng B204 mở ra với dòng phấn trắng \"Chào lớp mới\". Cảm giác hồi hộp ngày đầu bỗng hóa thành háo hức."),
                CreateMem(GameIds.MEM_02, "Ngày đầu có bạn", MemoryCategory.Friends, true,
                    "Trò chuyện làm quen với Vy tại sân trường.",
                    "Giữa sân trường KHTN rộng thênh thang, nụ cười thân thiện của Vy giúp mình không còn thấy lạc lõng trong buổi sáng nhập học đầu tiên."),
                CreateMem(GameIds.MEM_03, "Ly nước buổi sinh hoạt", MemoryCategory.Food, true,
                    "Pha và mang ly nước cho Vy ở khu sinh hoạt CLB (Chương 2).",
                    "Ly trà mát lạnh pha vội ở quầy CLB, ngồi cạnh nhau nghe kể chuyện học kỳ giữa buổi trưa nắng Thủ Đức."),
                CreateMem(GameIds.MEM_04, "Bữa cơm căng tin", MemoryCategory.Food, true,
                    "Ghé căng tin hoặc trò chuyện cùng anh Tuấn (nội dung tùy chọn).",
                    "Khay cơm nóng hổi và tiếng cười nói rôm rả giờ nghỉ trưa — hương vị quen thuộc nhất của đời sinh viên KHTN Cơ sở 2."),
                CreateMem(GameIds.MEM_05, "Cuốn sách thư viện", MemoryCategory.Study, true,
                    "Tìm và mang đúng cuốn sách giúp anh Tuấn ở Thư viện (Chương 3).",
                    "Giữa dãy kệ gỗ thơm mùi giấy, mẩu giấy nhớ nhỏ của khóa trước kẹp trong trang sách khiến buổi ôn bài trở nên gần gũi lạ thường."),
                CreateMem(GameIds.MEM_06, "Góc ôn bài cùng anh khóa trên", MemoryCategory.Friends, true,
                    "Nán lại trò chuyện thêm với anh Tuấn sau khi giao sách ở Chương 3.",
                    "Những lời khuyên mộc mạc của anh Tuấn về cách vượt qua môn đại cương giúp mình tự tin hơn rất nhiều trước mùa thi."),
                CreateMem(GameIds.MEM_07, "Buổi chạy dự án nhóm", MemoryCategory.Friends, true,
                    "Hoàn thành buổi thuyết trình dự án nhóm ở Chương 4.",
                    "Cả nhóm ngồi chụm đầu chỉnh từng trang slide đến chiều muộn. Khi bài thuyết trình khép lại trong tiếng vỗ tay, ai cũng thở phào nhẹ nhõm."),
                CreateMem(GameIds.MEM_08, "Nơi cũ, cảm giác mới", MemoryCategory.Exploration, true,
                    "Dạo lại góc sân trường quen thuộc vào cuối học kỳ (tùy chọn Chương 4).",
                    "Vẫn hàng cây và mặt hồ ngày đầu bỡ ngỡ, nhưng nay mọi lối đi đều đã trở nên thân thuộc như ngôi nhà thứ hai."),
                CreateMem(GameIds.MEM_09, "Chuyến về quê cuối kỳ", MemoryCategory.Exploration, false,
                    "Hoàn thành học kỳ và đặt chân về khu chợ quê ở Chương 5.",
                    "Ánh nắng chiều quê nhà và không khí chợ Tết rộn ràng đón mình trở về — mang theo cả một học kỳ đầu tiên đầy ắp kỷ niệm để kể cho gia đình nghe.")
            };

            catalog.npcs = new List<NpcProfileDefinition>
            {
                new NpcProfileDefinition
                {
                    npcId = GameIds.NPC_01,
                    displayName = "Vy",
                    roleTitle = "Bạn cùng lớp · Polo Trắng KHTN",
                    portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Vy/portrait.png"),
                    level0Desc = "Cô bạn đeo kính gọng nhỏ học cùng lớp đầu tiên. Rất dễ gần và hay giúp bạn mới tìm đường.",
                    level1Desc = "Đã quen biết và hay rủ nhau đi học chung, giữ chỗ trên giảng đường B204.",
                    level2Desc = "Người bạn thân thiết suốt học kỳ đầu — luôn sẵn sàng sẻ chia từ buổi sinh hoạt CLB đến dự án nhóm."
                },
                new NpcProfileDefinition
                {
                    npcId = GameIds.NPC_02,
                    displayName = "Anh Tuấn",
                    roleTitle = "Khóa trên · FIT CNTT (CLB & Căng tin)",
                    portrait = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Game/Art/NPC/Tuan/portrait.png"),
                    level0Desc = "Anh sinh viên năm ba năng nổ bên khoa CNTT, thường trực hỗ trợ tân sinh viên quanh căng tin và CLB.",
                    level1Desc = "Hay chia sẻ mẹo học đại cương, địa điểm ăn ngon và tài liệu thư viện cho đàn em.",
                    level2Desc = "Người anh khóa trên đáng tin cậy — luôn động viên và hỗ trợ hết mình mỗi khi gặp việc khó."
                }
            };

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        static MemoryDefinition CreateMem(string id, string title, MemoryCategory cat, bool semester, string hint, string reflection)
        {
            return new MemoryDefinition
            {
                memoryId = id,
                title = title,
                category = cat,
                isSemesterMemory = semester,
                lockedHint = hint,
                reflectionText = reflection,
                illustration = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Game/Art/Memories/{id}.png")
            };
        }

        static void ConfigureNpcAndMemoryImporters()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Configure DialogueBoxFrame 9-slice
            if (File.Exists(DialogueFramePath))
            {
                var imp = AssetImporter.GetAtPath(DialogueFramePath) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.Sprite;
                    imp.spriteImportMode = SpriteImportMode.Single;
                    imp.spritePixelsPerUnit = 100f;
                    imp.spriteBorder = new Vector4(72f, 52f, 72f, 52f);
                    imp.filterMode = FilterMode.Bilinear;
                    imp.mipmapEnabled = false;
                    imp.textureCompression = TextureImporterCompression.Uncompressed;
                    imp.SaveAndReimport();
                }
            }

            // Configure NPC sprites (384x384 sheets with foot pivot, portraits with center pivot)
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Game/Art/NPC", "Assets/Game/Art/Memories" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool isNpcWalkFrame = path.Contains("/Art/NPC/") && !path.EndsWith("portrait.png");
                bool changed = imp.textureType != TextureImporterType.Sprite
                    || imp.spriteImportMode != SpriteImportMode.Single
                    || imp.mipmapEnabled;

                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.mipmapEnabled = false;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = TextureImporterCompression.Uncompressed;

                if (isNpcWalkFrame)
                {
                    imp.spritePixelsPerUnit = 128f;
                    var settings = new TextureImporterSettings();
                    imp.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = new Vector2(0.5f, 12f / 384f);
                    imp.SetTextureSettings(settings);
                    changed = true;
                }
                else
                {
                    imp.spritePixelsPerUnit = 100f;
                }

                if (changed) imp.SaveAndReimport();
            }
        }

        public static void PopulatePlaygroundExploration(
            Canvas hudCanvas, PlayerExplorer explorer, Sprite shadowSprite,
            out Button journalHudButton, out MemoryJournalUI journalUi)
        {
            var catalog = BuildOrLoadMemoryCatalog();

            var displayFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayFontPath);
            var displayBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.DisplayBoldPath) ?? displayFont;
            var bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontAssetPath) ?? displayBold;
            var bodyFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiTheme.FontBoldPath) ?? bodyFont;
            if (displayFont == null) displayFont = bodyFontBold;

            var modalFrameSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodModalFramePath);
            var dialogueFrameSp = AssetDatabase.LoadAssetAtPath<Sprite>(DialogueFramePath);
            var sectionBoxSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SectionGroupBoxPath);
            var slotNormalSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SlotTileNormalPath);
            var slotSelectedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.SlotTileSelectedPath);
            var woodBtnNormalSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonNormalPath);
            var woodBtnSelectedSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodButtonSelectedPath);
            var greenBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.GreenButtonPrimaryPath);
            var nameplateSp = AssetDatabase.LoadAssetAtPath<Sprite>(UiTheme.WoodNameplateRibbonPath);

            // 1. Spawn World Interactables: NPC-01 Vy, NPC-02 Tuan, Campus Notice Board
            SpawnNpc("NPC_Vy", GameIds.NPC_01, "Vy", "Trò chuyện với Vy", "Content/Dialogues/npc01_vy_intro",
                new Vector3(-2.1f, 0.8f, 0f), "Assets/Game/Art/NPC/Vy", shadowSprite);

            SpawnNpc("NPC_Tuan", GameIds.NPC_02, "Anh Tuấn", "Trò chuyện với anh Tuấn", "Content/Dialogues/npc02_tuan_intro",
                new Vector3(2.2f, 0.8f, 0f), "Assets/Game/Art/NPC/Tuan", shadowSprite);

            SpawnNoticeBoard(new Vector3(0f, 2.7f, 0f), shadowSprite);

            // 2. HUD Button: Sổ Kỷ niệm (Tab) placed cleanly next to Lưu & Về Menu
            journalHudButton = UiFactory.CreateCozyButton("BtnOpenJournal", hudCanvas.transform, "Sổ (Tab)", displayBold, woodBtnSelectedSp, UiTheme.InkPrimary, out _, 17f, 1.6f, true);
            var jBtnRt = journalHudButton.GetComponent<RectTransform>();
            jBtnRt.anchorMin = new Vector2(1f, 1f);
            jBtnRt.anchorMax = new Vector2(1f, 1f);
            jBtnRt.pivot = new Vector2(1f, 1f);
            jBtnRt.anchoredPosition = new Vector2(-436f, -22f);
            jBtnRt.sizeDelta = new Vector2(128f, 48f);

            // 3. Floating [E] Interaction Prompt Pill above bottom hint bar
            var promptPanel = UiFactory.CreatePanel("InteractionPrompt", hudCanvas.transform, Color.white, greenBtnSp, false, 1.5f);
            promptPanel.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            promptPanel.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            promptPanel.rectTransform.pivot = new Vector2(0.5f, 0f);
            promptPanel.rectTransform.anchoredPosition = new Vector2(0f, 76f);
            promptPanel.rectTransform.sizeDelta = new Vector2(360f, 46f);
            var promptTxt = UiFactory.CreateText("PromptText", promptPanel.transform, "[E]  Trò chuyện với Vy", displayBold, 18f, UiTheme.InkOnDark, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(promptTxt.rectTransform, 16f, 4f, 16f, 4f);
            promptPanel.gameObject.SetActive(false);

            var detector = explorer.gameObject.AddComponent<InteractionDetector>();
            detector.Configure(explorer, promptPanel.gameObject, promptTxt, 1.85f);

            // 4. Non-blocking Memory Toast (top-right below HUD buttons)
            var toastUi = BuildMemoryToast(hudCanvas.transform, displayBold, bodyFontBold, sectionBoxSp, slotSelectedSp);

            // 5. Cozy Wood Dialogue Overlay
            BuildDialogueOverlay(hudCanvas.transform, catalog, toastUi, displayBold, bodyFont, bodyFontBold,
                dialogueFrameSp ?? sectionBoxSp, slotNormalSp, woodBtnNormalSp, nameplateSp);

            // 6. Cozy Wood Memory Journal Modal (Tab)
            journalUi = BuildJournalModal(hudCanvas.transform, catalog, displayFont, displayBold, bodyFont, bodyFontBold,
                modalFrameSp, sectionBoxSp, slotNormalSp, slotSelectedSp, woodBtnNormalSp, woodBtnSelectedSp, greenBtnSp);
        }

        static void SpawnNpc(string goName, string npcId, string displayName, string prompt, string dialogueRes,
            Vector3 pos, string spriteFolder, Sprite shadowSprite)
        {
            var go = new GameObject(goName);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.68f;

            if (shadowSprite != null)
            {
                var sh = new GameObject("Shadow");
                sh.transform.SetParent(go.transform, false);
                sh.transform.localPosition = new Vector3(0f, -0.04f, 0f);
                sh.transform.localScale = new Vector3(1.1f, 0.55f, 1f);
                var shSr = sh.AddComponent<SpriteRenderer>();
                shSr.sprite = shadowSprite;
                shSr.color = new Color(0f, 0f, 0f, 0.34f);
                shSr.sortingOrder = -5000;
            }

            var visualGo = new GameObject("Sprite");
            visualGo.transform.SetParent(go.transform, false);
            var sr = visualGo.AddComponent<SpriteRenderer>();

            var down = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteFolder}/down-0.png");
            var up = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteFolder}/up-0.png");
            var side = AssetDatabase.LoadAssetAtPath<Sprite>($"{spriteFolder}/side-0.png");
            sr.sprite = down;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.35f;
            col.offset = new Vector2(0f, 0.32f);

            var npc = go.AddComponent<NpcInteractable>();
            npc.Configure(npcId, displayName, prompt, dialogueRes, sr, down, up, side);
        }

        static void SpawnNoticeBoard(Vector3 pos, Sprite shadowSprite)
        {
            var go = new GameObject("CampusNoticeBoard");
            go.transform.position = pos;

            var signSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/CampusPrototype/Art/Environment/bang-hieu-truong-v1.png");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = signSprite;
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) * 10;
            go.transform.localScale = Vector3.one * 0.42f;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.6f, 0.9f);
            col.offset = new Vector2(0f, 0.45f);

            var sign = go.AddComponent<SignInteractable>();
            sign.Configure("SIGN_SCHEDULE", "Xem bảng lịch học", "Content/Dialogues/campus_notice_board");
        }

        static MemoryToastUI BuildMemoryToast(Transform canvasRoot, TMP_FontAsset displayBold, TMP_FontAsset bodyFontBold,
            Sprite panelSprite, Sprite frameSprite)
        {
            var toastPanel = UiFactory.CreatePanel("MemoryToast", canvasRoot, Color.white, panelSprite, true, 1.3f);
            toastPanel.rectTransform.anchorMin = new Vector2(1f, 1f);
            toastPanel.rectTransform.anchorMax = new Vector2(1f, 1f);
            toastPanel.rectTransform.pivot = new Vector2(1f, 1f);
            toastPanel.rectTransform.anchoredPosition = new Vector2(-22f, -84f);
            toastPanel.rectTransform.sizeDelta = new Vector2(360f, 78f);

            var btn = toastPanel.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;

            var hlg = toastPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 10, 10);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var thumbBox = UiFactory.CreatePanel("ThumbBox", toastPanel.transform, Color.white, frameSprite, false, 1.5f);
            var thumbLe = thumbBox.gameObject.AddComponent<LayoutElement>();
            thumbLe.preferredWidth = 56f;
            thumbLe.preferredHeight = 56f;
            var thumbImg = UiFactory.CreateRect("ThumbImg", thumbBox.transform).gameObject.AddComponent<Image>();
            UiFactory.StretchFill(thumbImg.rectTransform, 6f, 6f, 6f, 6f);
            thumbImg.preserveAspect = true;
            thumbImg.raycastTarget = false;

            var txtCol = UiFactory.CreateRect("TextCol", toastPanel.transform);
            txtCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var vlg = txtCol.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;

            var titleTxt = UiFactory.CreateText("ToastTitle", txtCol, "Kỷ niệm mới!", displayBold, 16f, UiTheme.WoodBrown, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            var subTxt = UiFactory.CreateText("ToastSub", txtCol, "Nhấn Tab để xem Sổ", bodyFontBold, 12.5f, UiTheme.InkSecondary, TextAlignmentOptions.MidlineLeft);

            var toastUi = canvasRoot.gameObject.AddComponent<MemoryToastUI>();
            toastUi.WireReferences(toastPanel.gameObject, thumbImg, titleTxt, subTxt, btn);
            toastPanel.gameObject.SetActive(false);
            return toastUi;
        }

        static DialogueRunner BuildDialogueOverlay(Transform canvasRoot, MemoryCatalog catalog, MemoryToastUI toast,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyFontBold,
            Sprite dialogueBoxSp, Sprite portraitFrameSp, Sprite choiceBtnSp, Sprite nameplateSp)
        {
            var root = UiFactory.CreateRect("DialogueOverlayRoot", canvasRoot);
            UiFactory.StretchFill(root);

            // Invisible click-to-advance catcher covering screen (below choices)
            var catcherImg = root.gameObject.AddComponent<Image>();
            catcherImg.color = new Color(0f, 0f, 0f, 0.14f);
            catcherImg.raycastTarget = true;
            var advanceBtn = root.gameObject.AddComponent<Button>();
            advanceBtn.transition = Selectable.Transition.None;

            // Cozy Wood Horizontal Dialogue Box at bottom center
            var box = UiFactory.CreatePanel("DialogueBox", root, Color.white, dialogueBoxSp, true, 1.0f);
            box.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            box.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            box.rectTransform.pivot = new Vector2(0.5f, 0f);
            box.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            box.rectTransform.sizeDelta = new Vector2(1040f, 224f);

            var boxHlg = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            boxHlg.padding = new RectOffset(40, 40, 32, 34);
            boxHlg.spacing = 22f;
            boxHlg.childAlignment = TextAnchor.MiddleLeft;
            boxHlg.childControlWidth = true;
            boxHlg.childControlHeight = true;
            boxHlg.childForceExpandWidth = false;

            // Portrait frame on left
            var portFrame = UiFactory.CreatePanel("PortraitFrame", box.transform, Color.white, portraitFrameSp, false, 1.4f);
            var portLe = portFrame.gameObject.AddComponent<LayoutElement>();
            portLe.preferredWidth = 148f;
            portLe.preferredHeight = 148f;
            var portImg = UiFactory.CreateRect("PortraitImage", portFrame.transform).gameObject.AddComponent<Image>();
            UiFactory.StretchFill(portImg.rectTransform, 10f, 8f, 10f, 8f);
            portImg.preserveAspect = true;
            portImg.raycastTarget = false;

            // Right text column
            var textCol = UiFactory.CreateRect("DialogueTextColumn", box.transform);
            textCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var textVlg = textCol.gameObject.AddComponent<VerticalLayoutGroup>();
            textVlg.spacing = 8f;
            textVlg.childControlWidth = true;
            textVlg.childControlHeight = true;
            textVlg.childForceExpandHeight = false;

            var nameRow = UiFactory.CreateRect("SpeakerNameRow", textCol);
            var nameRowLe = nameRow.gameObject.AddComponent<LayoutElement>();
            nameRowLe.preferredHeight = 38f;
            nameRowLe.flexibleHeight = 0f;
            var nameRowHlg = nameRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            nameRowHlg.childControlWidth = true;
            nameRowHlg.childControlHeight = true;
            nameRowHlg.childForceExpandWidth = false;
            var nameRibbon = UiFactory.CreatePanel("SpeakerNameplate", nameRow, Color.white, choiceBtnSp, false, 1.5f);
            nameRibbon.gameObject.AddComponent<LayoutElement>().preferredWidth = 320f;
            var speakerTxt = UiFactory.CreateText("SpeakerName", nameRibbon.transform, "Vy (Bạn cùng lớp)", displayBold, 17.5f, UiTheme.InkOnWood, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(speakerTxt.rectTransform, 14f, 2f, 14f, 2f);

            var bodyTxt = UiFactory.CreateText("DialogueBodyText", textCol, "", bodyFontBold, 17.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            bodyTxt.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var hintTxt = UiFactory.CreateText("ContinueHint", textCol, "Enter / Click để tiếp tục ▸", bodyFontBold, 12.5f, UiTheme.InkSecondary, TextAlignmentOptions.MidlineRight);
            var hintLe = hintTxt.gameObject.AddComponent<LayoutElement>();
            hintLe.preferredHeight = 20f;
            hintLe.flexibleHeight = 0f;

            // Choice Buttons stack floating cleanly ABOVE the dialogue box on the right
            var choicesRoot = UiFactory.CreateRect("DialogueChoices", root);
            choicesRoot.anchorMin = new Vector2(0.5f, 0f);
            choicesRoot.anchorMax = new Vector2(0.5f, 0f);
            choicesRoot.pivot = new Vector2(0.5f, 0f);
            choicesRoot.anchoredPosition = new Vector2(88f, 260f);
            choicesRoot.sizeDelta = new Vector2(840f, 184f);
            var chVlg = choicesRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            chVlg.spacing = 10f;
            chVlg.childAlignment = TextAnchor.LowerCenter;
            chVlg.childControlWidth = true;
            chVlg.childControlHeight = true;
            chVlg.childForceExpandHeight = false;

            var choiceBtns = new Button[3];
            var choiceLbls = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                var btn = UiFactory.CreateCozyButton($"ChoiceBtn_{i}", choicesRoot, $"Lựa chọn {i + 1}", bodyFontBold, choiceBtnSp, UiTheme.InkOnWood, out var lbl, 16f, 1.5f, true);
                lbl.alignment = TextAlignmentOptions.MidlineLeft;
                UiFactory.StretchFill(lbl.rectTransform, 24f, 6f, 24f, 6f);
                btn.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
                choiceBtns[i] = btn;
                choiceLbls[i] = lbl;
            }
            choicesRoot.gameObject.SetActive(false);

            var runner = canvasRoot.gameObject.AddComponent<DialogueRunner>();
            runner.WireReferences(catalog, toast, root.gameObject, portImg, portFrame.gameObject,
                speakerTxt, bodyTxt, hintTxt, advanceBtn, choicesRoot.gameObject, choiceBtns, choiceLbls);
            root.gameObject.SetActive(false);
            return runner;
        }

        static MemoryJournalUI BuildJournalModal(Transform canvasRoot, MemoryCatalog catalog,
            TMP_FontAsset displayFont, TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyFontBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite slotNormalSp, Sprite slotSelectedSp,
            Sprite woodBtnNormalSp, Sprite woodBtnSelectedSp, Sprite greenBtnSp)
        {
            var dim = UiFactory.CreatePanel("MemoryJournalModal", canvasRoot, new Color(0.08f, 0.06f, 0.04f, 0.60f), null, true);
            UiFactory.StretchFill(dim.rectTransform);

            // Cozy Wood Modal Frame
            var modalRt = UiFactory.CreateRect("JournalWoodModal", dim.transform);
            modalRt.anchorMin = new Vector2(0.5f, 0.5f);
            modalRt.anchorMax = new Vector2(0.5f, 0.5f);
            modalRt.pivot = new Vector2(0.5f, 0.5f);
            modalRt.sizeDelta = new Vector2(1140f, 750f);
            var modalImg = modalRt.gameObject.AddComponent<Image>();
            modalImg.sprite = modalFrameSp;
            modalImg.preserveAspect = true;
            modalImg.raycastTarget = true;

            var titleTxt = UiFactory.CreateText("JournalBannerTitle", modalRt, "SỔ KỶ NIỆM",
                displayFont, 34f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleTxt.rectTransform.anchoredPosition = new Vector2(0f, -72f);
            titleTxt.rectTransform.sizeDelta = new Vector2(460f, 50f);

            var bodyRt = UiFactory.CreateRect("JournalBody", modalRt);
            UiFactory.StretchFill(bodyRt, 66f, 52f, 66f, 188f);

            // Top Tab Bar pinned cleanly to top of JournalBody (fixed 46px height!)
            var topRow = UiFactory.CreateRect("JournalTopBar", bodyRt);
            topRow.anchorMin = new Vector2(0f, 1f);
            topRow.anchorMax = new Vector2(1f, 1f);
            topRow.pivot = new Vector2(0.5f, 1f);
            topRow.anchoredPosition = Vector2.zero;
            topRow.sizeDelta = new Vector2(0f, 46f);
            var topHlg = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 10f;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;

            var tabMemBtn = UiFactory.CreateCozyButton("TabMemories", topRow, "Kỷ niệm (9)", displayBold, woodBtnSelectedSp, UiTheme.InkPrimary, out _, 18f, 1.5f, true);
            tabMemBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 164f;

            var tabFrBtn = UiFactory.CreateCozyButton("TabFriends", topRow, "Bạn bè (2)", displayBold, woodBtnNormalSp, UiTheme.InkOnWood, out _, 18f, 1.5f, true);
            tabFrBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 152f;

            var progTxt = UiFactory.CreateText("JournalProgress", topRow, "Ô 1 · Đã mở 0/9 Kỷ niệm", bodyFontBold, 14f, UiTheme.InkSecondary, TextAlignmentOptions.MidlineRight);
            progTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var closeBtn = UiFactory.CreateCozyButton("BtnCloseJournal", topRow, "Đóng (Tab)", displayBold, greenBtnSp, UiTheme.InkOnDark, out _, 17f, 1.5f, true);
            closeBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 148f;

            // Content Area stretches cleanly below topRow (top inset 58px)
            var contentArea = UiFactory.CreateRect("JournalContent", bodyRt);
            UiFactory.StretchFill(contentArea, 0f, 0f, 0f, 58f);

            // === TAB 1: MEMORIES (3x3 Grid on Left + Detail Card on Right) ===
            var memPanel = UiFactory.CreateRect("MemoriesTabPanel", contentArea);
            UiFactory.StretchFill(memPanel);
            var memHlg = memPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            memHlg.spacing = 16f;
            memHlg.childControlWidth = true;
            memHlg.childControlHeight = true;
            memHlg.childForceExpandWidth = false;

            var gridBox = UiFactory.CreatePanel("MemoryGridPanel", memPanel, Color.white, sectionBoxSp, false, 1.3f);
            gridBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1.32f;
            var gridLayout = gridBox.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.padding = new RectOffset(14, 14, 14, 14);
            gridLayout.spacing = new Vector2(8f, 8f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            gridLayout.cellSize = new Vector2(170f, 134f);

            var memCards = new MemoryJournalUI.MemoryCardRefs[9];
            for (int i = 0; i < 9; i++)
            {
                string id = $"MEM-0{i + 1}";
                var cardImg = UiFactory.CreatePanel($"MemCard_{id}", gridBox.transform, Color.white, slotNormalSp, true, 1.5f);
                var btn = cardImg.gameObject.AddComponent<Button>();
                var vlg = cardImg.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(8, 8, 8, 8);
                vlg.spacing = 3f;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandHeight = false;

                var thumbWrap = UiFactory.CreateRect("ThumbWrap", cardImg.transform);
                thumbWrap.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
                var thumbImg = UiFactory.CreateRect("Thumb", thumbWrap).gameObject.AddComponent<Image>();
                UiFactory.StretchFill(thumbImg.rectTransform, 6f, 2f, 6f, 2f);
                thumbImg.preserveAspect = true;
                thumbImg.raycastTarget = false;

                var lockedRoot = UiFactory.CreateRect("LockedMark", thumbWrap).gameObject;
                UiFactory.StretchFill(lockedRoot.GetComponent<RectTransform>());
                UiFactory.CreateText("QMark", lockedRoot.transform, "???", displayBold, 28f, new Color(0.55f, 0.43f, 0.29f, 0.72f), TextAlignmentOptions.Center, FontStyles.Bold);

                var cardTitle = UiFactory.CreateText("Title", cardImg.transform, "???", bodyFontBold, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
                cardTitle.enableAutoSizing = true;
                cardTitle.fontSizeMin = 10f;
                cardTitle.fontSizeMax = 12.5f;
                cardTitle.textWrappingMode = TextWrappingModes.NoWrap;
                cardTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

                var cardCat = UiFactory.CreateText("Category", cardImg.transform, "", bodyFont, 11f, UiTheme.InkSecondary, TextAlignmentOptions.Center);
                cardCat.gameObject.AddComponent<LayoutElement>().preferredHeight = 16f;

                // Small "Mới" badge in top-right corner
                var newBadge = UiFactory.CreatePanel("NewBadge", cardImg.transform, UiTheme.ForestDeep, null, false);
                newBadge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                newBadge.rectTransform.anchorMin = new Vector2(1f, 1f);
                newBadge.rectTransform.anchorMax = new Vector2(1f, 1f);
                newBadge.rectTransform.pivot = new Vector2(1f, 1f);
                newBadge.rectTransform.anchoredPosition = new Vector2(-6f, -6f);
                newBadge.rectTransform.sizeDelta = new Vector2(44f, 20f);
                var newTxt = UiFactory.CreateText("NewTxt", newBadge.transform, "Mới", bodyFontBold, 11f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(newTxt.rectTransform);
                newBadge.gameObject.SetActive(false);

                memCards[i] = new MemoryJournalUI.MemoryCardRefs
                {
                    memoryId = id,
                    button = btn,
                    bgImage = cardImg,
                    thumbImage = thumbImg,
                    lockedIconRoot = lockedRoot,
                    titleText = cardTitle,
                    categoryText = cardCat,
                    newBadgeRoot = newBadge.gameObject
                };
            }

            // Right Detail Panel
            var detailBox = UiFactory.CreatePanel("MemoryDetailPanel", memPanel, Color.white, sectionBoxSp, false, 1.3f);
            detailBox.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var detVlg = detailBox.gameObject.AddComponent<VerticalLayoutGroup>();
            detVlg.padding = new RectOffset(20, 20, 18, 18);
            detVlg.spacing = 10f;
            detVlg.childControlWidth = true;
            detVlg.childControlHeight = true;
            detVlg.childForceExpandHeight = false;

            var detFrame = UiFactory.CreatePanel("DetailPhotoFrame", detailBox.transform, Color.white, slotNormalSp, false, 1.5f);
            detFrame.gameObject.AddComponent<LayoutElement>().preferredHeight = 190f;
            var detImg = UiFactory.CreateRect("DetailPhoto", detFrame.transform).gameObject.AddComponent<Image>();
            UiFactory.StretchFill(detImg.rectTransform, 14f, 12f, 14f, 12f);
            detImg.preserveAspect = true;
            detImg.raycastTarget = false;

            var detLocked = UiFactory.CreateRect("DetailLocked", detFrame.transform).gameObject;
            UiFactory.StretchFill(detLocked.GetComponent<RectTransform>());
            UiFactory.CreateText("DetQ", detLocked.transform, "???", displayBold, 46f, new Color(0.55f, 0.43f, 0.29f, 0.65f), TextAlignmentOptions.Center, FontStyles.Bold);

            var detTitle = UiFactory.CreateText("DetailTitle", detailBox.transform, "Cửa lớp ngày đầu", displayBold, 22f, UiTheme.WoodBrown, TextAlignmentOptions.Center, FontStyles.Bold);
            detTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;

            var detCat = UiFactory.CreateText("DetailCat", detailBox.transform, "MEM-01 · Học tập", bodyFontBold, 13f, UiTheme.NavyKhtn, TextAlignmentOptions.Center);
            detCat.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

            var detBody = UiFactory.CreateText("DetailBody", detailBox.transform, "", bodyFont, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            detBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            // === TAB 2: FRIENDS (2 NPC Cards side-by-side: Vy & Tuan) ===
            var friendsPanel = UiFactory.CreateRect("FriendsTabPanel", contentArea);
            UiFactory.StretchFill(friendsPanel);
            var frHlg = friendsPanel.gameObject.AddComponent<HorizontalLayoutGroup>();
            frHlg.spacing = 20f;
            frHlg.childControlWidth = true;
            frHlg.childControlHeight = true;
            frHlg.childForceExpandWidth = true;
            frHlg.childForceExpandHeight = true;

            var npcCards = new MemoryJournalUI.NpcCardRefs[2];
            string[] npcIds = { GameIds.NPC_01, GameIds.NPC_02 };
            for (int i = 0; i < 2; i++)
            {
                var card = UiFactory.CreatePanel($"NpcCard_{npcIds[i]}", friendsPanel, Color.white, sectionBoxSp, false, 1.3f);
                var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(24, 24, 20, 20);
                vlg.spacing = 10f;
                vlg.childAlignment = TextAnchor.UpperCenter;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandHeight = false;

                var pFrame = UiFactory.CreatePanel("NpcPortraitFrame", card.transform, Color.white, slotSelectedSp, false, 1.5f);
                var pLe = pFrame.gameObject.AddComponent<LayoutElement>();
                pLe.preferredHeight = 186f;
                var pImg = UiFactory.CreateRect("NpcPortrait", pFrame.transform).gameObject.AddComponent<Image>();
                UiFactory.StretchFill(pImg.rectTransform, 14f, 10f, 14f, 10f);
                pImg.preserveAspect = true;
                pImg.raycastTarget = false;

                var nName = UiFactory.CreateText("NpcName", card.transform, "Vy", displayBold, 26f, UiTheme.WoodBrown, TextAlignmentOptions.Center, FontStyles.Bold);
                nName.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;

                var nRole = UiFactory.CreateText("NpcRole", card.transform, "Bạn cùng lớp", bodyFontBold, 14f, UiTheme.InkSecondary, TextAlignmentOptions.Center);
                nRole.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

                var nRel = UiFactory.CreateText("NpcRelation", card.transform, "Mức thân: Mới quen (0/2)", displayBold, 17f, UiTheme.ForestDeep, TextAlignmentOptions.Center, FontStyles.Bold);
                nRel.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;

                var nDesc = UiFactory.CreateText("NpcDesc", card.transform, "", bodyFont, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.Top);
                nDesc.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

                npcCards[i] = new MemoryJournalUI.NpcCardRefs
                {
                    npcId = npcIds[i],
                    portraitImage = pImg,
                    nameText = nName,
                    roleText = nRole,
                    relationBadgeText = nRel,
                    descriptionText = nDesc
                };
            }
            friendsPanel.gameObject.SetActive(false);

            var journal = canvasRoot.gameObject.AddComponent<MemoryJournalUI>();
            journal.WireReferences(catalog, woodBtnNormalSp, woodBtnSelectedSp, slotNormalSp, slotSelectedSp,
                dim.gameObject, tabMemBtn, tabMemBtn.GetComponent<Image>(), tabFrBtn, tabFrBtn.GetComponent<Image>(), closeBtn, progTxt,
                memPanel.gameObject, memCards, detImg, detLocked, detTitle, detCat, detBody,
                friendsPanel.gameObject, npcCards);
            dim.gameObject.SetActive(false);
            return journal;
        }
    }
}
