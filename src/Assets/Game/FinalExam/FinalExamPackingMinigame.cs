using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Quests;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Màn 2 Tuần lễ Thi Cuối Kỳ — Minigame Gấp đồ vào Vali về quê chạy trực tiếp trong Phòng trọ thật P.204:
    /// - Không dùng ảnh nền phòng giả: điều khiển nhân vật thật (WASD / Mũi tên / Click sàn) ngay trong Zone_Interior_DormRoomP204.
    /// - 8 sprite 32-bit Hi-Bit sắc nét chuẩn PPU=96 (Vali 4 trạng thái 0/4 -> 4/4 -> đóng khóa, hoạt ảnh quỳ xếp đồ,
    ///   ấn nắp kéo khóa, reo mừng nắm cần kéo Vali và hiệu ứng sao lấp lánh pixel).
    /// - Giao diện đồng bộ 100% chuẩn UiModalKit + ThinWoodPanel + Bubble Chat nổi theo nhân vật.
    /// </summary>
    public sealed class FinalExamPackingMinigame : MonoBehaviour
    {
        public static bool IsPackingActive { get; private set; }

        const string ResPrefix = "FinalExam/PackingM2/";

        static readonly string[] ItemNames =
        {
            "Quần áo gấp gọn",
            "Laptop & Cục sạc",
            "Sách vở & Sổ Kỷ niệm",
            "Quà Tết Sài Gòn cho Ba Mẹ"
        };

        static readonly string[] ItemShortNames =
        {
            "Quần áo",
            "Laptop",
            "Sách vở",
            "Quà Ba Mẹ"
        };

        static readonly string[] ItemCarryThoughts =
        {
            "Gấp gọn đống áo quần đồng phục KHTN mang về nhà giặt luôn!",
            "Đem cả laptop với cục sạc về, lỡ qua Tết còn ôn bài nữa.",
            "Cuốn sổ lưu hết bao nhiêu kỷ niệm Học kỳ 1 ở KHTN!",
            "Bánh kẹo Sài Gòn mua biếu Ba Mẹ ăn Tết — mang ra Vali thôi!"
        };

        // Real P.204 world coordinates (Zone_Interior_DormRoomP204, cx = 120f)
        static readonly Vector3 RoomCamCenter = new Vector3(120.0f, -0.15f, -10f);
        static readonly Vector3 ValiWorldPos = new Vector3(120.00f, -1.25f, 0f);
        static readonly Vector3 StartPlayerPos = new Vector3(119.90f, -2.85f, 0f);

        static readonly Vector3[] ItemWorldPositions =
        {
            new Vector3(116.55f,  0.15f, 0f), // 0: Quần áo cạnh giường gỗ
            new Vector3(121.65f,  0.95f, 0f), // 1: Laptop & sạc cạnh bàn học
            new Vector3(118.25f,  0.75f, 0f), // 2: Sách vở & Sổ Kỷ niệm cạnh balo
            new Vector3(124.25f, -0.45f, 0f), // 3: Quà Tết Sài Gòn trước tủ lạnh
        };

        const float WalkMinX = 114.6f;
        const float WalkMaxX = 124.9f;
        const float WalkMinY = -3.45f;
        const float WalkMaxY = 1.45f;
        const float MoveSpeed = 4.6f;

        enum PackingPhase
        {
            Playing = 0,
            FoldingSingleItem = 1,
            ZippingVali = 2,
            Celebrating = 3,
            WinModal = 4
        }

        // Loaded PPU=96 sprites
        readonly Sprite[] valiStateSprites = new Sprite[4];
        readonly Sprite[] actionSprites = new Sprite[3];
        readonly Sprite[] itemSprites = new Sprite[4];
        Sprite sparkleVfxSprite;

        // Live scene references saved for spotless restore
        PlayerExplorer livePlayer;
        Rigidbody2D livePlayerRb;
        readonly List<SpriteRenderer> livePlayerRenderers = new List<SpriteRenderer>();
        bool prevPlayerEnabled;
        bool prevBodySimulated;
        Vector3 prevPlayerPos;

        Camera liveCamera;
        Vector3 prevCamPos;
        float prevCamOrthoSize;
        GameObject dormRoomLabelObj;
        readonly List<WorldQuestBeacon> pausedBeacons = new List<WorldQuestBeacon>();
        readonly List<GameObject> hiddenBeaconVisuals = new List<GameObject>();

        // World rig (100% destroyed on close)
        GameObject worldRigRoot;
        SpriteRenderer valiSr;
        SpriteRenderer valiShadowSr;
        SpriteRenderer actionSr;
        SpriteRenderer sparkleSr;
        SpriteRenderer carriedItemSr;
        readonly SpriteRenderer[] roomItemSrs = new SpriteRenderer[4];
        readonly SpriteRenderer[] roomItemRings = new SpriteRenderer[4];
        Texture2D radialDiscTex;

        // UI (100% UiModalKit + ThinWoodPanel!)
        Canvas canvas;
        RectTransform canvasRect;
        Image progressFill;
        TextMeshProUGUI progressCountText;
        readonly Image[] checkChipBgs = new Image[4];
        UiModalKit.SpeechBubbleView speechBubble;
        GameObject introModalRoot;
        GameObject winModalRoot;

        // Runtime state
        readonly bool[] packed = new bool[4];
        PackingPhase phase = PackingPhase.Playing;
        Vector3 playerPos;
        Vector3? clickMoveTarget;
        int carriedItemIdx = -1;
        int lastPackedIdx = -1;
        int facing; // 0=down, 1=up, 2=side
        bool flipX;
        float walkAnimTimer;
        float phaseTimer;
        float sparkleTimer;
        bool valiLidSnappedShut;
        int launchedFrame = -1;
        int modalShownFrame = -1;
        bool running;
        Action<bool> onComplete;

        public bool IsRunning => running;
        bool UseMasterPlayer => livePlayer != null && livePlayer.Visual != null && livePlayer.Visual.IsMasterSheetActive;

        public void Launch(Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            IsPackingActive = true;
            phase = PackingPhase.Playing;
            carriedItemIdx = -1;
            lastPackedIdx = -1;
            clickMoveTarget = null;
            facing = 1;
            flipX = false;
            walkAnimTimer = 0f;
            phaseTimer = 0f;
            sparkleTimer = 0f;
            valiLidSnappedShut = false;
            launchedFrame = Time.frameCount;
            for (int i = 0; i < 4; i++) packed[i] = false;

            InputContextManager.SetContext(InputContext.MinigameUI);
            LoadPackingSprites();
            CaptureLiveSceneAndBuildRig();
            BuildUi();
            RefreshVisuals();
            UpdateCameraFraming(instant: true, dt: 0f);
            ShowIntroModal();
        }

        public void DismissIntroForTest()
        {
            if (introModalRoot != null) introModalRoot.SetActive(false);
        }

        public void ShowResultForTest() => ShowWinModal();

        public void SnapStateForTest(Vector2 normPos, int carryIdx, int packedCount, bool showClosedCelebration = false)
        {
            DismissIntroForTest();
            carriedItemIdx = carryIdx;
            for (int i = 0; i < 4; i++) packed[i] = i < packedCount;
            if (showClosedCelebration)
            {
                carriedItemIdx = -1;
                valiLidSnappedShut = true;
                phase = PackingPhase.Celebrating;
                phaseTimer = 0f;
            }
            RefreshVisuals();
        }

        void LoadPackingSprites()
        {
            for (int i = 0; i < 4; i++)
            {
                valiStateSprites[i] = LoadSharpSprite($"{ResPrefix}vali-state-{i}", new Vector2(0.50f, 0.12f), 96f);
                itemSprites[i] = LoadSharpSprite($"{ResPrefix}pack_item_{i}", new Vector2(0.50f, 0.15f), 88f)
                    ?? FinalExamAssets.PackingV2Item(i);
            }

            actionSprites[0] = LoadSharpSprite($"{ResPrefix}pack-action-0", new Vector2(0.50f, 0.10f), 96f);
            actionSprites[1] = LoadSharpSprite($"{ResPrefix}pack-action-1", new Vector2(0.50f, 0.10f), 96f);
            actionSprites[2] = LoadSharpSprite($"{ResPrefix}pack-action-2", new Vector2(0.50f, 0.08f), 96f);
            sparkleVfxSprite = LoadSharpSprite($"{ResPrefix}pack-sparkle-vfx", new Vector2(0.50f, 0.50f), 96f);
        }

        static Sprite LoadSharpSprite(string resourcePath, Vector2 pivot, float ppu)
        {
            Texture2D tex = null;
            var sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null && sp.texture != null) tex = sp.texture;
            else tex = Resources.Load<Texture2D>(resourcePath);

            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), pivot, ppu);
        }

        void CaptureLiveSceneAndBuildRig()
        {
            CleanupWorldRig();

            livePlayer = FindAnyObjectByType<PlayerExplorer>();
            liveCamera = Camera.main;

            livePlayerRenderers.Clear();
            if (livePlayer != null)
            {
                prevPlayerPos = livePlayer.transform.position;
                prevPlayerEnabled = livePlayer.enabled;
                livePlayerRb = livePlayer.GetComponent<Rigidbody2D>();
                if (livePlayerRb != null)
                {
                    prevBodySimulated = livePlayerRb.simulated;
                    livePlayerRb.linearVelocity = Vector2.zero;
                    livePlayerRb.simulated = false;
                }
                livePlayer.enabled = false;
                if (livePlayer.Visual != null)
                {
                    livePlayer.Visual.EnableProtagonistMasterMode(true);
                    livePlayer.Visual.ClearAction();
                    livePlayer.Visual.SetCarryPoseOverride(false);
                }
                livePlayer.GetComponentsInChildren(true, livePlayerRenderers);
            }

            playerPos = StartPlayerPos;
            if (livePlayer != null) livePlayer.transform.position = playerPos;

            if (liveCamera != null)
            {
                prevCamPos = liveCamera.transform.position;
                prevCamOrthoSize = liveCamera.orthographicSize;
            }

            dormRoomLabelObj = GameObject.Find("Label_DormRoom");
            if (dormRoomLabelObj != null) dormRoomLabelObj.SetActive(false);

            // Pause ONLY WorldQuestBeacon components & hide YellowQuestBeacon visual children (NEVER hide furniture!)
            pausedBeacons.Clear();
            hiddenBeaconVisuals.Clear();
            var beacons = FindObjectsByType<WorldQuestBeacon>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < beacons.Length; i++)
            {
                var b = beacons[i];
                if (b == null) continue;
                if (b.enabled) { b.enabled = false; pausedBeacons.Add(b); }
                for (int c = 0; c < b.transform.childCount; c++)
                {
                    var child = b.transform.GetChild(c).gameObject;
                    if (child.name == "YellowQuestBeacon" && child.activeSelf)
                    {
                        child.SetActive(false);
                        hiddenBeaconVisuals.Add(child);
                    }
                }
            }
            var allTr = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < allTr.Length; i++)
            {
                if (allTr[i] != null && allTr[i].name == "YellowQuestBeacon" && allTr[i].gameObject.activeSelf)
                {
                    allTr[i].gameObject.SetActive(false);
                    if (!hiddenBeaconVisuals.Contains(allTr[i].gameObject))
                        hiddenBeaconVisuals.Add(allTr[i].gameObject);
                }
            }

            radialDiscTex = BuildSoftDiscTexture(64);
            var discSp = Sprite.Create(radialDiscTex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64f);

            worldRigRoot = new GameObject("PackingM2WorldRig");

            // 1. Center Open Vali + ground shadow
            valiShadowSr = CreateWorldSprite("ValiShadow", discSp, ValiWorldPos + new Vector3(0f, 0.10f, 0f),
                new Vector3(2.35f, 0.95f, 1f), new Color(0.08f, 0.05f, 0.03f, 0.34f), -4410);
            valiSr = CreateWorldSprite("OpenVali", valiStateSprites[0], ValiWorldPos,
                Vector3.one, Color.white, Mathf.RoundToInt(-ValiWorldPos.y * 100f));

            // 2. Action overlay sprite (kneeling fold / zipping lid / joyful homecoming celebration)
            actionSr = CreateWorldSprite("PackingActionActor", actionSprites[0], ValiWorldPos + new Vector3(-0.08f, -0.05f, 0f),
                Vector3.one, Color.white, Mathf.RoundToInt(-ValiWorldPos.y * 100f) + 25);
            actionSr.enabled = false;

            // 3. Golden pixel sparkle VFX burst
            sparkleSr = CreateWorldSprite("PackingSparkleVfx", sparkleVfxSprite, ValiWorldPos + new Vector3(0f, 0.85f, 0f),
                Vector3.one, Color.white, Mathf.RoundToInt(-ValiWorldPos.y * 100f) + 40);
            sparkleSr.enabled = false;

            // 4. Carried item sprite held cleanly in front of player's chest (never floating over head!)
            carriedItemSr = CreateWorldSprite("CarriedItemChest", null, playerPos,
                new Vector3(0.76f, 0.76f, 1f), Color.white, 300);
            carriedItemSr.enabled = false;

            // 5. Four collectible items placed logically around real P.204
            for (int i = 0; i < 4; i++)
            {
                Vector3 pos = ItemWorldPositions[i];
                roomItemRings[i] = CreateWorldSprite($"ItemRing_{i}", discSp, pos + new Vector3(0f, 0.04f, 0f),
                    new Vector3(1.18f, 0.56f, 1f), new Color(1f, 0.84f, 0.32f, 0.42f), -4400);
                roomItemSrs[i] = CreateWorldSprite($"CollectItem_{i}", itemSprites[i], pos,
                    new Vector3(0.92f, 0.92f, 1f), Color.white, Mathf.RoundToInt(-pos.y * 100f));
            }
        }

        SpriteRenderer CreateWorldSprite(string name, Sprite sp, Vector3 pos, Vector3 scale, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(worldRigRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        static Texture2D BuildSoftDiscTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            float half = (size - 1) * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.Pow(1f - d, 1.8f);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, false);
            return tex;
        }

        void SetLivePlayerVisible(bool visible)
        {
            for (int i = 0; i < livePlayerRenderers.Count; i++)
            {
                var sr = livePlayerRenderers[i];
                if (sr != null) sr.enabled = visible && sr.sprite != null;
            }
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);

            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamPackingCanvas", 31800);
            canvasRect = canvas.GetComponent<RectTransform>();

            // Top-Left Progress Pill (ThinWoodPanel @ ppu 3.0f — identical to Cutscene HUD!)
            var headerPanel = UiFactory.CreatePanel("PackingHeaderPill", canvas.transform, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.0f);
            var hRt = headerPanel.rectTransform;
            hRt.anchorMin = hRt.anchorMax = hRt.pivot = new Vector2(0f, 1f);
            hRt.anchoredPosition = new Vector2(20f, -16f);
            hRt.sizeDelta = new Vector2(410f, 58f);

            var titleTxt = UiFactory.CreateText("Title", hRt, "GẤP ĐỒ VÀO VALI VỀ QUÊ", font,
                14.5f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.38f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.92f);
            titleTxt.rectTransform.offsetMin = new Vector2(18f, 0f);
            titleTxt.rectTransform.offsetMax = new Vector2(0f, -4f);
            titleTxt.textWrappingMode = TextWrappingModes.NoWrap;

            progressCountText = UiFactory.CreateText("CountTxt", hRt, "0 / 4", font,
                14.5f, UiTheme.BannerGold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            progressCountText.rectTransform.anchorMin = new Vector2(0.72f, 0.38f);
            progressCountText.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            progressCountText.rectTransform.offsetMin = Vector2.zero;
            progressCountText.rectTransform.offsetMax = new Vector2(-18f, -4f);
            progressCountText.textWrappingMode = TextWrappingModes.NoWrap;

            var track = UiFactory.CreatePanel("ProgressTrack", hRt, new Color(0.06f, 0.04f, 0.02f, 0.72f), null, false);
            track.rectTransform.anchorMin = new Vector2(0f, 0f);
            track.rectTransform.anchorMax = new Vector2(1f, 0f);
            track.rectTransform.pivot = new Vector2(0.5f, 0f);
            track.rectTransform.offsetMin = new Vector2(18f, 12f);
            track.rectTransform.offsetMax = new Vector2(-18f, 18f);

            progressFill = UiFactory.CreatePanel("ProgressFill", track.transform, UiDesignTokens.PrimaryButtonTint, null, false);
            progressFill.rectTransform.anchorMin = Vector2.zero;
            progressFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            progressFill.rectTransform.offsetMin = Vector2.zero;
            progressFill.rectTransform.offsetMax = Vector2.zero;

            // Top-Right Checklist Strip (4 compact ThinWoodPanel chips + Exit button)
            var rightStrip = UiFactory.CreateRect("RightChecklistStrip", canvas.transform);
            rightStrip.anchorMin = rightStrip.anchorMax = rightStrip.pivot = new Vector2(1f, 1f);
            rightStrip.anchoredPosition = new Vector2(-20f, -18f);
            rightStrip.sizeDelta = new Vector2(650f, 48f);

            var hlg = rightStrip.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleRight;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            for (int i = 0; i < 4; i++)
            {
                var chip = UiFactory.CreatePanel($"Chip_{i}", rightStrip, Color.white, UiDesignTokens.ThinWoodPanel, false, 3.6f);
                var chipLe = chip.gameObject.AddComponent<LayoutElement>();
                chipLe.preferredWidth = 128f;
                chipLe.preferredHeight = 44f;
                checkChipBgs[i] = chip;

                var ic = FinalExamAssets.CreateImage("Icon", chip.transform, itemSprites[i], Color.white);
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                ic.rectTransform.anchorMin = new Vector2(0f, 0.14f);
                ic.rectTransform.anchorMax = new Vector2(0.30f, 0.86f);
                ic.rectTransform.offsetMin = new Vector2(8f, 0f);
                ic.rectTransform.offsetMax = Vector2.zero;

                var lbl = UiFactory.CreateText("Lbl", chip.transform, ItemShortNames[i], font,
                    12.5f, UiTheme.TextLight, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                lbl.rectTransform.anchorMin = new Vector2(0.32f, 0.08f);
                lbl.rectTransform.anchorMax = new Vector2(1f, 0.92f);
                lbl.rectTransform.offsetMin = new Vector2(2f, 0f);
                lbl.rectTransform.offsetMax = new Vector2(-8f, 0f);
                lbl.textWrappingMode = TextWrappingModes.NoWrap;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 10f;
                lbl.fontSizeMax = 12.5f;
            }

            UiModalKit.CreateActionButton(rightStrip, "ExitBtn", "Thoát [ESC]", font,
                primary: false, onClick: () => Close(false), preferredHeight: 44f, preferredWidth: 112f, maxFontSize: 13f);

            // Live RPG Bubble Chat floating cleanly above player's head!
            speechBubble = UiModalKit.CreateSpeechBubble(canvas.transform, font, maxTextWidth: 340f);

            // Intro Modal (100% UiModalKit!)
            var introModal = UiModalKit.CreateStandardModal(
                canvas.transform,
                "PackingIntroModal",
                "PHÒNG TRỌ P.204 · GẤP ĐỒ VÀO VALI VỀ QUÊ",
                new Vector2(660f, 340f),
                font, font, withDimBackdrop: true, onClose: () => Close(false));
            introModalRoot = introModal.overlayRoot;

            UiModalKit.AddInfoRow(introModal.bodyRoot, "DI CHUYỂN",
                "Dùng [WASD / Mũi tên] hoặc [Click sàn] để đi lại trực tiếp trong Phòng P.204.",
                font, font, highlightCard: false);
            UiModalKit.AddInfoRow(introModal.bodyRoot, "THAO TÁC",
                "Lại gần 4 món đồ (Quần áo · Laptop · Sách vở · Quà Ba Mẹ) bấm [E] hoặc [SPACE] để ôm lên.",
                font, font, highlightCard: false);
            UiModalKit.AddInfoRow(introModal.bodyRoot, "MỤC TIÊU",
                "Mang lại chiếc Vali mở giữa phòng bấm [E / SPACE] để gấp gọn đủ 4/4 món và khóa Vali về quê!",
                font, font, highlightCard: true);

            UiModalKit.CreateActionButton(introModal.footerRoot, "StartPackingBtn", "BẮT ĐẦU GẤP ĐỒ  [Space]", font,
                primary: true, onClick: DismissIntro, preferredHeight: 44f, preferredWidth: 280f, maxFontSize: 15f);
            introModalRoot.SetActive(false);

            // Victory Modal (100% UiModalKit!)
            var winModal = UiModalKit.CreateStandardModal(
                canvas.transform,
                "PackingWinModal",
                "HOÀN TẤT · VALI ĐÃ SẴN SÀNG VỀ QUÊ!",
                new Vector2(660f, 340f),
                font, font, withDimBackdrop: true, onClose: null);
            winModalRoot = winModal.overlayRoot;

            UiModalKit.AddInfoRow(winModal.bodyRoot, "HÀNH LÝ",
                "Đã gấp gọn đủ 4/4 món: Quần áo · Laptop & Sạc · Sách vở & Sổ Kỷ niệm · Quà Tết Ba Mẹ.",
                font, font, highlightCard: true);
            UiModalKit.AddInfoRow(winModal.bodyRoot, "HỌC KỲ 1",
                "Chúc mừng bạn đã hoàn thành trọn vẹn Học kỳ Đầu Tiên tại KHTN Cơ sở 2!",
                font, font, highlightCard: false);
            UiModalKit.AddInfoRow(winModal.bodyRoot, "TIẾP THEO",
                "Ra khỏi phòng trọ, mở Điện thoại [P] đặt Xanh SM ra Bến xe Miền Đông về quê đoàn tụ!",
                font, font, highlightCard: false);

            UiModalKit.CreateActionButton(winModal.footerRoot, "FinishPackingBtn", "HOÀN TẤT & RA ĐẶT XE  [Space]", font,
                primary: true, onClick: () => Close(true), preferredHeight: 44f, preferredWidth: 320f, maxFontSize: 15f);
            winModalRoot.SetActive(false);
        }

        void ShowIntroModal()
        {
            modalShownFrame = Time.frameCount;
            if (introModalRoot != null)
            {
                introModalRoot.transform.SetAsLastSibling();
                introModalRoot.SetActive(true);
            }
            speechBubble?.SetVisible(false);
        }

        void DismissIntro()
        {
            if (introModalRoot != null) introModalRoot.SetActive(false);
        }

        void ShowWinModal()
        {
            phase = PackingPhase.WinModal;
            modalShownFrame = Time.frameCount;
            speechBubble?.SetVisible(false);
            if (winModalRoot != null)
            {
                winModalRoot.transform.SetAsLastSibling();
                winModalRoot.SetActive(true);
            }
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null) { running = false; IsPackingActive = false; return; }

            float dt = Time.unscaledDeltaTime;

            // Handle Intro Modal keys
            if (introModalRoot != null && introModalRoot.activeSelf)
            {
                if (Time.frameCount != modalShownFrame)
                {
                    if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E))
                        DismissIntro();
                    else if (Input.GetKeyDown(KeyCode.Escape))
                        Close(false);
                }
                return;
            }

            // Handle Win Modal keys
            if (phase == PackingPhase.WinModal)
            {
                if (Time.frameCount != modalShownFrame &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape)))
                {
                    Close(true);
                }
                return;
            }

            if (Time.frameCount != launchedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                Close(false);
                return;
            }

            // Animate sparkle burst whenever active
            UpdateSparkleVfx(dt);

            // Handle non-interactive animation phases
            if (phase == PackingPhase.FoldingSingleItem)
            {
                phaseTimer -= dt;
                if (UseMasterPlayer)
                    livePlayer.Visual.TickActionAnimation(dt);
                UpdateCameraFraming(instant: false, dt: dt);
                UpdateBubbleForPhase(dt);
                if (phaseTimer <= 0f)
                {
                    phase = PackingPhase.Playing;
                    if (livePlayer != null && livePlayer.Visual != null)
                        livePlayer.Visual.ClearAction();
                    RefreshVisuals();
                }
                return;
            }

            if (phase == PackingPhase.ZippingVali)
            {
                phaseTimer -= dt;
                if (UseMasterPlayer)
                {
                    livePlayer.Visual.TickActionAnimation(dt);
                    if (!valiLidSnappedShut && phaseTimer <= 0.65f)
                    {
                        valiLidSnappedShut = true;
                        if (valiSr != null && valiStateSprites[3] != null)
                            valiSr.sprite = valiStateSprites[3];
                        TriggerSparkleBurst(0.95f);
                    }
                    if (valiSr != null)
                    {
                        float squash = valiLidSnappedShut
                            ? 1f + Mathf.Clamp01(phaseTimer / 0.65f) * 0.06f
                            : 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * 14f)) * 0.03f;
                        valiSr.transform.localScale = new Vector3(squash, 2f - squash, 1f);
                    }
                }
                else if (actionSr != null)
                {
                    float bounce = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 12f)) * 0.05f;
                    actionSr.transform.position = ValiWorldPos + new Vector3(0.05f, -0.05f + bounce, 0f);
                }
                UpdateCameraFraming(instant: false, dt: dt);
                UpdateBubbleForPhase(dt);
                if (phaseTimer <= 0f)
                {
                    if (valiSr != null) valiSr.transform.localScale = Vector3.one;
                    phase = PackingPhase.Celebrating;
                    phaseTimer = 2.05f;
                    TriggerSparkleBurst(2.05f);
                    RefreshVisuals();
                }
                return;
            }

            if (phase == PackingPhase.Celebrating)
            {
                phaseTimer -= dt;
                if (UseMasterPlayer)
                {
                    livePlayer.Visual.TickActionAnimation(dt);
                }
                else if (actionSr != null)
                {
                    float cheerHop = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7.5f)) * 0.08f;
                    actionSr.transform.position = ValiWorldPos + new Vector3(0f, -0.04f + cheerHop, 0f);
                }
                UpdateCameraFraming(instant: false, dt: dt);
                UpdateBubbleForPhase(dt);
                if (phaseTimer <= 0f)
                    ShowWinModal();
                return;
            }

            // ==================== PLAYING PHASE (Free Walk + Pick Up + Drop Into Vali) ====================
            AnimateRoomItems(dt);

            // Handle Click-to-Walk on real P.204 floor (ignoring UI clicks!)
            if (Input.GetMouseButtonDown(0) && liveCamera != null &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()))
            {
                Vector3 wp = liveCamera.ScreenToWorldPoint(Input.mousePosition);
                wp.z = 0f;
                clickMoveTarget = ClampWalkable(wp);
            }

            Vector2 input = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;

            Vector2 moveDir = Vector2.zero;
            bool arrivedClick = false;
            if (input.sqrMagnitude > 0.01f)
            {
                clickMoveTarget = null;
                moveDir = input.normalized;
            }
            else if (clickMoveTarget.HasValue)
            {
                Vector3 delta = clickMoveTarget.Value - playerPos;
                delta.z = 0f;
                if (delta.magnitude > 0.16f)
                {
                    moveDir = new Vector2(delta.x, delta.y).normalized;
                }
                else
                {
                    clickMoveTarget = null;
                    arrivedClick = true;
                }
            }

            if (moveDir.sqrMagnitude > 0.001f)
            {
                playerPos = ClampWalkable(playerPos + new Vector3(moveDir.x, moveDir.y, 0f) * (MoveSpeed * dt));
                if (Mathf.Abs(moveDir.x) > Mathf.Abs(moveDir.y))
                {
                    facing = 2;
                    flipX = moveDir.x < 0f;
                }
                else
                {
                    facing = moveDir.y > 0f ? 1 : 0;
                    flipX = false;
                }
                walkAnimTimer += dt * 7.8f;
            }
            else
            {
                walkAnimTimer = 0f;
            }

            SyncLivePlayerVisual();
            UpdateCameraFraming(instant: false, dt: dt);

            int nearItem = FindNearestUnpackedItem(1.45f);
            bool nearVali = Vector2.Distance(playerPos, ValiWorldPos) <= 1.75f;

            bool interactPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            if (interactPressed || arrivedClick)
            {
                if (carriedItemIdx < 0 && nearItem >= 0)
                {
                    PickUpItem(nearItem);
                }
                else if (carriedItemIdx >= 0 && nearVali)
                {
                    PackCarriedItemIntoVali();
                    return;
                }
            }

            UpdateBubbleForPlaying(nearItem, nearVali, dt);
        }

        void AnimateRoomItems(float dt)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 3.8f) * 0.06f;
            float pulse = 0.34f + Mathf.Sin(Time.unscaledTime * 4.2f) * 0.12f;
            for (int i = 0; i < 4; i++)
            {
                if (roomItemSrs[i] != null && roomItemSrs[i].enabled)
                    roomItemSrs[i].transform.position = ItemWorldPositions[i] + new Vector3(0f, bob, 0f);
                if (roomItemRings[i] != null && roomItemRings[i].enabled)
                    roomItemRings[i].color = new Color(1f, 0.84f, 0.32f, pulse);
            }
        }

        void SyncLivePlayerVisual()
        {
            if (livePlayer == null) return;
            livePlayer.transform.position = playerPos;
            int frame = walkAnimTimer > 0f ? Mathf.FloorToInt(walkAnimTimer) % 4 : 0;
            int baseOrder = Mathf.RoundToInt(-playerPos.y * 100f);

            if (livePlayer.Visual != null)
            {
                livePlayer.Visual.SetCarryPoseOverride(phase == PackingPhase.Playing && carriedItemIdx >= 0);
                livePlayer.Visual.SetPose(facing, flipX, frame);
                livePlayer.Visual.SetBaseSortingOrder(baseOrder);
            }

            // Hold carried item cleanly in front of the player's chest (never hovering on top of head!)
            if (carriedItemSr != null)
            {
                bool showCarry = phase == PackingPhase.Playing && carriedItemIdx >= 0;
                carriedItemSr.enabled = showCarry;
                if (showCarry)
                {
                    Vector3 offset = facing == 2
                        ? new Vector3(flipX ? -0.34f : 0.34f, 0.56f, 0f)
                        : (facing == 1 ? new Vector3(0f, 0.62f, 0f) : new Vector3(0f, 0.50f, 0f));
                    carriedItemSr.transform.position = playerPos + offset;
                    carriedItemSr.sortingOrder = facing == 1 ? baseOrder - 4 : baseOrder + 6;
                }
            }
        }

        void UpdateCameraFraming(bool instant, float dt)
        {
            if (liveCamera == null) return;

            bool closeUp = phase == PackingPhase.FoldingSingleItem
                || phase == PackingPhase.ZippingVali
                || phase == PackingPhase.Celebrating;

            Vector3 desiredPos = closeUp
                ? new Vector3(ValiWorldPos.x, ValiWorldPos.y + 0.55f, -10f)
                : new Vector3(
                    Mathf.Lerp(RoomCamCenter.x, Mathf.Clamp(playerPos.x, 118.8f, 121.2f), 0.35f),
                    Mathf.Lerp(RoomCamCenter.y, Mathf.Clamp(playerPos.y, -1.0f, 0.6f), 0.30f),
                    -10f);
            float desiredOrtho = closeUp ? 4.15f : 5.05f;

            if (instant)
            {
                liveCamera.transform.position = desiredPos;
                liveCamera.orthographicSize = desiredOrtho;
            }
            else
            {
                float k = Mathf.Clamp01(dt * 5.5f);
                liveCamera.transform.position = Vector3.Lerp(liveCamera.transform.position, desiredPos, k);
                liveCamera.orthographicSize = Mathf.Lerp(liveCamera.orthographicSize, desiredOrtho, k);
            }
        }

        void UpdateBubbleForPlaying(int nearItem, bool nearVali, float dt)
        {
            if (speechBubble == null) return;

            string msg = "";
            if (carriedItemIdx < 0)
            {
                if (nearItem >= 0)
                    msg = $"[E] Nhặt {ItemNames[nearItem]}!";
                else
                    msg = $"Còn {4 - CountPacked()} món đồ quanh phòng — đi nhặt bỏ vào Vali thôi!";
            }
            else
            {
                if (nearVali)
                    msg = $"[E] Quỳ xuống gấp {ItemShortNames[carriedItemIdx]} vào Vali!";
                else
                    msg = ItemCarryThoughts[carriedItemIdx];
            }

            speechBubble.SetText(msg);
            speechBubble.TrackWorldPoint(playerPos + new Vector3(0f, 1.65f, 0f), liveCamera, canvasRect);
            speechBubble.FadeStep(dt);
        }

        void UpdateBubbleForPhase(float dt)
        {
            if (speechBubble == null) return;
            string msg = "";
            if (phase == PackingPhase.FoldingSingleItem && lastPackedIdx >= 0)
                msg = $"Xếp gọn {ItemShortNames[lastPackedIdx]} vào Vali! ({CountPacked()}/4)";
            else if (phase == PackingPhase.ZippingVali)
                msg = "Ấn nắp xuống… kéo khóa Vali cái rẹt!!";
            else if (phase == PackingPhase.Celebrating)
                msg = "XONG 4/4 RỒI!! Vali sẵn sàng — về quê ăn Tết thôi!!";

            speechBubble.SetText(msg);
            Vector3 anchor = UseMasterPlayer && livePlayer != null
                ? livePlayer.transform.position + new Vector3(0.32f, 1.78f, 0f)
                : ValiWorldPos + new Vector3(0f, 1.85f, 0f);
            speechBubble.TrackWorldPoint(anchor, liveCamera, canvasRect);
            speechBubble.FadeStep(dt);
        }

        void TriggerSparkleBurst(float duration)
        {
            sparkleTimer = duration;
            if (sparkleSr != null)
            {
                sparkleSr.enabled = true;
                sparkleSr.transform.position = ValiWorldPos + new Vector3(0f, 0.90f, 0f);
                sparkleSr.transform.localScale = Vector3.one * 0.45f;
                sparkleSr.color = Color.white;
            }
        }

        void UpdateSparkleVfx(float dt)
        {
            if (sparkleSr == null || sparkleTimer <= 0f) return;
            sparkleTimer -= dt;
            if (sparkleTimer <= 0f)
            {
                sparkleSr.enabled = false;
                return;
            }
            float pulse = 0.95f + Mathf.Sin(Time.unscaledTime * 11f) * 0.12f;
            sparkleSr.transform.localScale = Vector3.Lerp(sparkleSr.transform.localScale, Vector3.one * pulse, dt * 8f);
            sparkleSr.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 3.5f) * 8f);
            float alpha = Mathf.Clamp01(sparkleTimer * 2.5f);
            sparkleSr.color = new Color(1f, 1f, 1f, alpha);
        }

        int FindNearestUnpackedItem(float maxDist)
        {
            int best = -1;
            float bestD = maxDist;
            for (int i = 0; i < 4; i++)
            {
                if (packed[i] || i == carriedItemIdx) continue;
                float d = Vector2.Distance(playerPos, ItemWorldPositions[i]);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        void PickUpItem(int idx)
        {
            carriedItemIdx = idx;
            clickMoveTarget = null;
            RefreshVisuals();
        }

        void PackCarriedItemIntoVali()
        {
            if (carriedItemIdx < 0) return;
            int idx = carriedItemIdx;
            packed[idx] = true;
            lastPackedIdx = idx;
            carriedItemIdx = -1;
            clickMoveTarget = null;

            int count = CountPacked();
            if (count >= 4)
            {
                // Grand finale: press bulging lid & zip shut -> victory cheer + sparkle burst!
                valiLidSnappedShut = false;
                phase = PackingPhase.ZippingVali;
                phaseTimer = 1.45f;
                TriggerSparkleBurst(0.75f);
                GameEventManager.RaiseSystemToast("Gấp đồ vào Vali hoàn tất! Sẵn sàng ra Bến xe Miền Đông về quê đoàn tụ!", ToastSeverity.Positive);
            }
            else
            {
                // Quick joyful kneeling fold animation + sparkle pop!
                phase = PackingPhase.FoldingSingleItem;
                phaseTimer = 0.95f;
                TriggerSparkleBurst(0.90f);
            }

            RefreshVisuals();
        }

        void RefreshVisuals()
        {
            int count = CountPacked();
            if (progressFill != null) progressFill.rectTransform.anchorMax = new Vector2(count / 4f, 1f);
            if (progressCountText != null) progressCountText.text = $"{count} / 4";

            for (int i = 0; i < 4; i++)
            {
                bool onFloor = !packed[i] && i != carriedItemIdx;
                if (roomItemSrs[i] != null) roomItemSrs[i].enabled = onFloor;
                if (roomItemRings[i] != null) roomItemRings[i].enabled = onFloor;

                if (checkChipBgs[i] != null)
                {
                    if (packed[i])
                        checkChipBgs[i].color = new Color(0.76f, 0.98f, 0.78f, 1f);
                    else if (i == carriedItemIdx)
                        checkChipBgs[i].color = UiDesignTokens.PrimaryButtonTint;
                    else
                        checkChipBgs[i].color = Color.white;
                }
            }

            if (carriedItemSr != null && carriedItemIdx >= 0)
                carriedItemSr.sprite = itemSprites[carriedItemIdx];

            // Drive the unified 32-bit Master Spritesheet protagonist directly beside the 4-state suitcase
            // (supports BOTH Male Buzzcut & Female Short Bob natively with 4-frame KneelPack & CelebrateCheer!).
            if (UseMasterPlayer)
            {
                if (actionSr != null) actionSr.enabled = false;

                if (valiSr != null)
                {
                    valiSr.enabled = true;
                    valiSr.transform.localScale = Vector3.one;
                    int stateIdx = (phase == PackingPhase.Celebrating || phase == PackingPhase.WinModal
                        || (phase == PackingPhase.ZippingVali && valiLidSnappedShut))
                        ? 3
                        : (count == 0 ? 0 : (count <= 2 ? 1 : 2));
                    if (valiStateSprites[stateIdx] != null) valiSr.sprite = valiStateSprites[stateIdx];
                }

                if (phase == PackingPhase.Playing)
                {
                    livePlayer.Visual.ClearAction();
                    SyncLivePlayerVisual();
                }
                else
                {
                    livePlayer.Visual.SetCarryPoseOverride(false);
                    if (carriedItemSr != null) carriedItemSr.enabled = false;

                    int actorOrder = Mathf.RoundToInt(-ValiWorldPos.y * 100f) + 12;
                    if (phase == PackingPhase.FoldingSingleItem)
                    {
                        livePlayer.transform.position = ValiWorldPos + new Vector3(-0.96f, -0.06f, 0f);
                        livePlayer.Visual.PlayAction(CharacterActionState.KneelPack, overrideFacing: 2, overrideFlipX: false, loop: true, customFps: 5.5f);
                        livePlayer.Visual.SetBaseSortingOrder(actorOrder);
                    }
                    else if (phase == PackingPhase.ZippingVali)
                    {
                        livePlayer.transform.position = ValiWorldPos + new Vector3(-0.92f, -0.06f, 0f);
                        livePlayer.Visual.PlayAction(CharacterActionState.KneelPack, overrideFacing: 2, overrideFlipX: false, loop: true, customFps: 7.2f);
                        livePlayer.Visual.SetBaseSortingOrder(actorOrder);
                    }
                    else // Celebrating or WinModal
                    {
                        livePlayer.transform.position = ValiWorldPos + new Vector3(-0.95f, -0.02f, 0f);
                        livePlayer.Visual.PlayAction(CharacterActionState.CelebrateCheer, overrideFacing: 0, overrideFlipX: false, loop: true, customFps: 6.4f);
                        livePlayer.Visual.SetBaseSortingOrder(actorOrder);
                    }
                }
                SetLivePlayerVisible(true);
                return;
            }

            // Legacy fallback when Master Sheet is unavailable
            bool showAction = phase == PackingPhase.FoldingSingleItem
                || phase == PackingPhase.ZippingVali
                || phase == PackingPhase.Celebrating
                || phase == PackingPhase.WinModal;

            SetLivePlayerVisible(!showAction);
            if (valiSr != null)
            {
                valiSr.enabled = !showAction;
                int stateIdx = count == 0 ? 0 : (count <= 2 ? 1 : 2);
                if (valiStateSprites[stateIdx] != null) valiSr.sprite = valiStateSprites[stateIdx];
            }

            if (actionSr != null)
            {
                actionSr.enabled = showAction;
                if (showAction)
                {
                    int actIdx = phase == PackingPhase.FoldingSingleItem ? 0
                        : (phase == PackingPhase.ZippingVali ? 1 : 2);
                    if (actionSprites[actIdx] != null) actionSr.sprite = actionSprites[actIdx];
                    actionSr.transform.position = ValiWorldPos + new Vector3(0f, -0.05f, 0f);
                }
            }

            if (!showAction) SyncLivePlayerVisual();
        }

        static Vector3 ClampWalkable(Vector3 p)
        {
            return new Vector3(
                Mathf.Clamp(p.x, WalkMinX, WalkMaxX),
                Mathf.Clamp(p.y, WalkMinY, WalkMaxY),
                0f);
        }

        int CountPacked()
        {
            int c = 0;
            for (int i = 0; i < 4; i++) if (packed[i]) c++;
            return c;
        }

        void Close(bool won)
        {
            running = false;
            IsPackingActive = false;
            RestoreLiveScene();
            CleanupWorldRig();

            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }

            InputContextManager.ResetToExploration();
            var cb = onComplete;
            onComplete = null;
            cb?.Invoke(won);
        }

        void RestoreLiveScene()
        {
            if (dormRoomLabelObj != null) dormRoomLabelObj.SetActive(true);
            SetLivePlayerVisible(true);

            if (livePlayer != null)
            {
                livePlayer.transform.position = prevPlayerPos;
                if (livePlayer.Visual != null)
                {
                    livePlayer.Visual.ClearAction();
                    livePlayer.Visual.SetCarryPoseOverride(false);
                    livePlayer.Visual.SetPose(0, false, 0);
                    livePlayer.Visual.SetBaseSortingOrder(Mathf.RoundToInt(-livePlayer.transform.position.y * 100f));
                }
                SetLivePlayerVisible(true);
                if (livePlayerRb != null)
                {
                    livePlayerRb.linearVelocity = Vector2.zero;
                    livePlayerRb.simulated = prevBodySimulated;
                }
                livePlayer.enabled = prevPlayerEnabled;
            }

            if (liveCamera != null)
            {
                liveCamera.orthographicSize = prevCamOrthoSize;
                liveCamera.transform.position = prevCamPos;
            }

            for (int i = 0; i < hiddenBeaconVisuals.Count; i++)
                if (hiddenBeaconVisuals[i] != null) hiddenBeaconVisuals[i].SetActive(true);
            hiddenBeaconVisuals.Clear();

            for (int i = 0; i < pausedBeacons.Count; i++)
            {
                if (pausedBeacons[i] != null)
                {
                    pausedBeacons[i].enabled = true;
                    pausedBeacons[i].RefreshVisibility();
                }
            }
            pausedBeacons.Clear();
        }

        void CleanupWorldRig()
        {
            if (worldRigRoot != null)
            {
                Destroy(worldRigRoot);
                worldRigRoot = null;
            }
            if (radialDiscTex != null)
            {
                Destroy(radialDiscTex);
                radialDiscTex = null;
            }
            valiSr = null;
            valiShadowSr = null;
            actionSr = null;
            sparkleSr = null;
            carriedItemSr = null;
            for (int i = 0; i < 4; i++)
            {
                roomItemSrs[i] = null;
                roomItemRings[i] = null;
            }
        }

        void OnDestroy()
        {
            if (running)
            {
                IsPackingActive = false;
                RestoreLiveScene();
            }
            CleanupWorldRig();
            if (canvas != null)
            {
                Destroy(canvas.gameObject);
                canvas = null;
            }
        }
    }
}
