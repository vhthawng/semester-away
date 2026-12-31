using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Renders the ACTUAL player character currently controlled by the user (matching PlayerProfile:
    /// gender, skin, hair, eyes, and equipped outfit/Gacha outfit) inside any Canvas UI minigame!
    /// </summary>
    public sealed class LayeredPlayerUiVisual : MonoBehaviour
    {
        Image outfitImg;
        Image hairImg;
        Image eyesImg;
        RectTransform clipMaskRt;
        RectMask2D clipMask;
        RectTransform layersHolderRt;
        CharacterAppearanceCatalog catalog;
        OutfitOption activeOutfit;
        HairOption activeHair;
        EyeOption activeEye;
        bool isTanSkin;

        public RectTransform Rect => (RectTransform)transform;

        public static LayeredPlayerUiVisual Create(Transform parent, string name, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            var vis = go.AddComponent<LayeredPlayerUiVisual>();

            var maskGo = new GameObject("SeatClipMask");
            maskGo.transform.SetParent(go.transform, false);
            vis.clipMaskRt = maskGo.AddComponent<RectTransform>();
            FinalExamAssets.Stretch(vis.clipMaskRt);
            vis.clipMask = maskGo.AddComponent<RectMask2D>();
            vis.clipMask.enabled = false;

            var holderGo = new GameObject("Layers");
            holderGo.transform.SetParent(maskGo.transform, false);
            vis.layersHolderRt = holderGo.AddComponent<RectTransform>();
            FinalExamAssets.Stretch(vis.layersHolderRt);

            vis.outfitImg = CreateLayerImage("Outfit", holderGo.transform);
            vis.hairImg = CreateLayerImage("Hair", holderGo.transform);
            vis.eyesImg = CreateLayerImage("Eyes", holderGo.transform);
            vis.BindCurrentPlayerProfile();
            vis.SetPose(0, false, 0);
            return vis;
        }

        /// <summary>
        /// Tucks the lower standing legs cleanly behind the wooden bench so the player looks genuinely
        /// SEATED on the bench at the exact same height as the 11 rear-facing classmates!
        /// </summary>
        public void SetSeatedOnBench(bool seated)
        {
            if (clipMask == null || clipMaskRt == null || layersHolderRt == null) return;
            clipMask.enabled = seated;
            if (seated)
            {
                // Clip off the lower 28% (standing shins/feet) while keeping head, shoulders, jersey #7, and seated hips!
                clipMaskRt.anchorMin = new Vector2(0f, 0.28f);
                clipMaskRt.anchorMax = new Vector2(1f, 1f);
                clipMaskRt.offsetMin = Vector2.zero;
                clipMaskRt.offsetMax = Vector2.zero;
                // Compensate inner layers rect so sprite doesn't squash inside cropped mask
                layersHolderRt.anchorMin = new Vector2(0f, -0.39f);
                layersHolderRt.anchorMax = new Vector2(1f, 1f);
                layersHolderRt.offsetMin = Vector2.zero;
                layersHolderRt.offsetMax = Vector2.zero;
            }
            else
            {
                FinalExamAssets.Stretch(clipMaskRt);
                FinalExamAssets.Stretch(layersHolderRt);
            }
        }

        static Image CreateLayerImage(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            FinalExamAssets.Stretch(img.rectTransform);
            return img;
        }

        public void BindCurrentPlayerProfile()
        {
            catalog = FinalExamAssets.LoadAppearanceCatalog();
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            PlayerProfile profile = slot != null && slot.profile != null
                ? slot.profile
                : new PlayerProfile();

            if (catalog == null) return;
            var skin = catalog.FindSkin(profile.skinId);
            isTanSkin = skin != null && skin.isTan;
            activeHair = catalog.FindHair(profile.hairId, profile.gender);

            // Always honor currently equipped outfit (e.g., Gacha MU / T1 / CR7 / M10 jersey) first!
            string effectiveOutfitId = (slot != null && !string.IsNullOrEmpty(slot.equippedOutfitId))
                ? slot.equippedOutfitId
                : profile.outfitId;
            activeOutfit = catalog.FindOutfit(effectiveOutfitId) ?? catalog.FindOutfit(profile.outfitId);
            activeEye = catalog.FindEye(profile.eyeId);
        }

        void OnEnable()
        {
            HocKyDauTien.Game.Core.Gacha.EquipmentEffectResolver.OnOutfitEquipped += HandleOutfitChanged;
        }

        void OnDisable()
        {
            HocKyDauTien.Game.Core.Gacha.EquipmentEffectResolver.OnOutfitEquipped -= HandleOutfitChanged;
        }

        void HandleOutfitChanged(string newOutfitId)
        {
            BindCurrentPlayerProfile();
            SetPose(lastFacing, lastFlipX, lastFrame);
        }

        int lastFacing;
        bool lastFlipX;
        int lastFrame;

        /// <summary>facing: 0 = down, 1 = up, 2 = side.</summary>
        public void SetPose(int facing, bool flipX, int frameIndex)
        {
            lastFacing = facing;
            lastFlipX = flipX;
            lastFrame = frameIndex;
            int f = ((frameIndex % 4) + 4) % 4;
            int dir = Mathf.Clamp(facing, 0, 2);

            if (activeOutfit != null)
            {
                var sp = activeOutfit.GetForSkin(isTanSkin)?.GetFrame(dir, f);
                outfitImg.sprite = sp;
                outfitImg.enabled = sp != null;
            }
            if (activeHair != null)
            {
                var sp = activeHair.GetForSkin(isTanSkin)?.GetFrame(dir, f);
                hairImg.sprite = sp;
                hairImg.enabled = sp != null;
            }
            if (activeEye != null && activeEye.overlay != null)
            {
                var sp = activeEye.overlay.GetFrame(dir, f);
                eyesImg.sprite = sp;
                eyesImg.enabled = sp != null;
            }
            else
            {
                eyesImg.enabled = false;
            }

            Vector3 sc = Rect.localScale;
            sc.x = Mathf.Abs(sc.x) * (flipX ? -1f : 1f);
            Rect.localScale = sc;
        }
    }

    /// <summary>
    /// Loads real in-game art assets (Chapter1 classroom, DormStreet room, NPCs, CharacterAppearanceCatalog, Cozy UI)
    /// plus clean extracted FinalExam props/sprites.
    /// </summary>
    public static class FinalExamAssets
    {
        static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        static CharacterAppearanceCatalog cachedCatalog;

        public static CharacterAppearanceCatalog LoadAppearanceCatalog()
        {
            if (cachedCatalog != null) return cachedCatalog;
            var live = Object.FindAnyObjectByType<LayeredCharacterVisual>();
            if (live != null && live.Catalog != null) { cachedCatalog = live.Catalog; return cachedCatalog; }
#if UNITY_EDITOR
            cachedCatalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterAppearanceCatalog>(
                "Assets/Game/Character/CharacterAppearanceCatalog.asset");
#endif
            return cachedCatalog;
        }

        public static Sprite LoadAssetSprite(string assetRelativePath)
        {
            if (SpriteCache.TryGetValue(assetRelativePath, out var cached) && cached != null)
                return cached;

            Sprite sp = null;
#if UNITY_EDITOR
            sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetRelativePath);
            if (sp == null)
            {
                var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(assetRelativePath);
                if (tex != null)
                {
                    tex.filterMode = FilterMode.Point;
                    sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 48f);
                }
            }
#endif
            if (sp != null) SpriteCache[assetRelativePath] = sp;
            return sp;
        }

        const string FE = "Assets/Game/Art/FinalExam/";
        const string FES = "Assets/Game/Art/FinalExam/Sprites/";
        const string CH1 = "Assets/Game/Art/Chapter1/";
        const string DORM = "Assets/Game/Art/DormStreet/";
        const string MG = "Assets/Game/Art/Minigames/";
        const string NPC = "Assets/Game/Art/NPC/";
        const string UI = "Assets/Game/Art/Gacha/UI/";

        // --- V4 Full-Bleed Stage 1 (Front 1-Point) & Stage 2 (Wide 3/4) Assets ---
        const string ISOV4 = "Assets/Game/Art/FinalExam/IsoExamV4/";
        public static Sprite S1V4StageActive => LoadAssetSprite(ISOV4 + "s1_v4_stage_active.png");
        public static Sprite S1V4StageIdle => LoadAssetSprite(ISOV4 + "s1_v4_stage_idle.png");
        public static Sprite S1V4PhoneInset => LoadAssetSprite(ISOV4 + "s1_v4_phone_inset.png");
        public static Sprite S2V4StageActive => LoadAssetSprite(ISOV4 + "s2_v4_stage_active.png");
        public static Sprite S2V4StageIdle => LoadAssetSprite(ISOV4 + "s2_v4_stage_idle.png");
        public static Sprite S2V4PassInset => LoadAssetSprite(ISOV4 + "s2_v4_pass_inset.png");

        /// <summary>
        /// Creates a full-bleed steel-blue framed exam container matching the 1016x450 classroom viewports
        /// of Stage 1 (front perspective) and Stage 2 (3/4 wide classroom).
        /// </summary>
        public static RectTransform BuildFullBleedExamFrame(
            Transform canvasRoot,
            Sprite stageSprite,
            out Image stageBgImage,
            out RectTransform topHudRt,
            out RectTransform bottomHudRt)
        {
            var dim = CreateImage("Backdrop", canvasRoot, null, new Color(0.19f, 0.12f, 0.07f, 1f));
            Stretch(dim.rectTransform);

            var outerFrame = CreatePixelSlicedImage("OuterBorder", canvasRoot, PxFrameGoldNavy, Color.white, 0.55f);
            var outerFrameRt = outerFrame.rectTransform;
            outerFrameRt.anchorMin = new Vector2(0.010f, 0.015f);
            outerFrameRt.anchorMax = new Vector2(0.990f, 0.985f);
            outerFrameRt.offsetMin = Vector2.zero;
            outerFrameRt.offsetMax = Vector2.zero;

            var innerPanel = CreateImage("InnerPanel", outerFrameRt, null, new Color(0.25f, 0.16f, 0.10f, 1f));
            Stretch(innerPanel.rectTransform, 6f);

            var topGo = new GameObject("TopHud");
            topGo.transform.SetParent(innerPanel.transform, false);
            topHudRt = topGo.AddComponent<RectTransform>();
            topHudRt.anchorMin = new Vector2(0f, 0.895f);
            topHudRt.anchorMax = new Vector2(1f, 1f);
            topHudRt.offsetMin = Vector2.zero;
            topHudRt.offsetMax = Vector2.zero;

            var topLine = CreateImage("TopDivider", innerPanel.transform, null, new Color(0.95f, 0.78f, 0.36f, 0.92f));
            topLine.rectTransform.anchorMin = new Vector2(0f, 0.891f);
            topLine.rectTransform.anchorMax = new Vector2(1f, 0.895f);
            topLine.rectTransform.offsetMin = Vector2.zero;
            topLine.rectTransform.offsetMax = Vector2.zero;

            var viewBox = CreateImage("ViewportBox", innerPanel.transform, null, new Color(0.20f, 0.13f, 0.08f, 1f));
            viewBox.rectTransform.anchorMin = new Vector2(0f, 0.077f);
            viewBox.rectTransform.anchorMax = new Vector2(1f, 0.891f);
            viewBox.rectTransform.offsetMin = Vector2.zero;
            viewBox.rectTransform.offsetMax = Vector2.zero;
            viewBox.gameObject.AddComponent<RectMask2D>();

            var stageGo = new GameObject("ClassroomStageV4");
            stageGo.transform.SetParent(viewBox.transform, false);
            var stageRt = stageGo.AddComponent<RectTransform>();
            Stretch(stageRt);

            stageBgImage = stageGo.AddComponent<Image>();
            stageBgImage.sprite = stageSprite;
            stageBgImage.color = Color.white;
            stageBgImage.preserveAspect = false;
            stageBgImage.raycastTarget = false;

            var botLine = CreateImage("BottomDivider", innerPanel.transform, null, new Color(0.95f, 0.78f, 0.36f, 0.92f));
            botLine.rectTransform.anchorMin = new Vector2(0f, 0.073f);
            botLine.rectTransform.anchorMax = new Vector2(1f, 0.077f);
            botLine.rectTransform.offsetMin = Vector2.zero;
            botLine.rectTransform.offsetMax = Vector2.zero;

            var botGo = new GameObject("BottomHud");
            botGo.transform.SetParent(innerPanel.transform, false);
            bottomHudRt = botGo.AddComponent<RectTransform>();
            bottomHudRt.anchorMin = new Vector2(0f, 0f);
            bottomHudRt.anchorMax = new Vector2(1f, 0.073f);
            bottomHudRt.offsetMin = Vector2.zero;
            bottomHudRt.offsetMax = Vector2.zero;

            return stageRt;
        }

        // --- Isometric Exam Stage 1 & Stage 2 Assets (32-bit Hi-Bit Pixel Art) ---
        const string ISO = "Assets/Game/Art/FinalExam/IsoExam/";
        public static Sprite IsoS1RoomStage => LoadAssetSprite(ISO + "s1_room_stage.png");
        public static Sprite IsoS2RoomStage => LoadAssetSprite(ISO + "s2_room_stage.png");
        public static Sprite IsoS1PhoneInset => LoadAssetSprite(ISO + "s1_phone_inset.png");
        public static Sprite IsoS2PassInset => LoadAssetSprite(ISO + "s2_pass_inset.png");

        public static Sprite IsoS1Proctor(int idx) => LoadAssetSprite($"{ISO}s1_proctor_{Mathf.Clamp(idx, 0, 3)}.png");
        public static Sprite IsoS1StudentDesk(int idx) => LoadAssetSprite($"{ISO}s1_student_desk_{Mathf.Clamp(idx, 0, 3)}.png");
        public static Sprite IsoS1StudentOnly(int idx) => LoadAssetSprite($"{ISO}s1_student_only_{Mathf.Clamp(idx, 0, 3)}.png");

        public static Sprite IsoS2Pass(int idx) => LoadAssetSprite($"{ISO}s2_pass_{Mathf.Clamp(idx, 0, 3)}.png");
        public static Sprite IsoS2Recv(int idx) =>
            idx == 1 ? (LoadAssetSprite(ISO + "s2_recv_1_clean.png") ?? LoadAssetSprite(ISO + "s2_recv_1.png"))
                     : LoadAssetSprite($"{ISO}s2_recv_{Mathf.Clamp(idx, 0, 3)}.png");
        public static Sprite IsoS2Pair(int idx) => LoadAssetSprite($"{ISO}s2_pair_{Mathf.Clamp(idx, 0, 3)}.png");
        public static Sprite IsoS2Item(int idx) => LoadAssetSprite($"{ISO}s2_item_{Mathf.Clamp(idx, 0, 4)}.png");
        public static Sprite IsoS2Proctor(int idx) => LoadAssetSprite($"{ISO}s2_proctor_{Mathf.Clamp(idx, 0, 3)}.png");
        public static Sprite IsoUiCircleWhite => LoadAssetSprite(ISO + "ui_circle_white.png");
        public static Sprite IsoUiDialBg => LoadAssetSprite(ISO + "ui_dial_bg.png");
        public static Sprite IsoUiRectWhite => LoadAssetSprite(ISO + "ui_rect_white.png");

        /// <summary>
        /// Exact Unity UI normalized coordinates (0..1 left->right, 0..1 bottom->top) of the 16 isometric desks
        /// inside the 944x417 isometric classroom viewport (4 rows front-to-back x 4 columns left-to-right).
        /// </summary>
        public static readonly Vector2[] IsoDeskAnchors =
        {
            // Row 0 (front row closest to chalkboard)
            new Vector2(0.182f, 0.470f), new Vector2(0.316f, 0.609f), new Vector2(0.449f, 0.748f), new Vector2(0.583f, 0.887f),
            // Row 1
            new Vector2(0.242f, 0.391f), new Vector2(0.375f, 0.530f), new Vector2(0.508f, 0.669f), new Vector2(0.642f, 0.808f),
            // Row 2
            new Vector2(0.301f, 0.312f), new Vector2(0.434f, 0.451f), new Vector2(0.568f, 0.590f), new Vector2(0.701f, 0.729f),
            // Row 3 (back row) — index 12 = bottom-left (Stage 2 hero), index 13 = mid-bottom (Stage 1 hero)
            new Vector2(0.360f, 0.233f), new Vector2(0.494f, 0.372f), new Vector2(0.627f, 0.511f), new Vector2(0.761f, 0.650f),
        };

        /// <summary>Proctor stage standing anchor in front of chalkboard (944x417 viewport).</summary>
        public static readonly Vector2 IsoProctorBoardAnchor = new Vector2(0.316f, 0.858f);

        /// <summary>
        /// Creates a steel-blue framed isometric exam container matching reference Image 1 &amp; Image 4,
        /// returning the inner exact-aspect 944x417 stage RectTransform so every normalized anchor aligns to the pixel.
        /// </summary>
        public static RectTransform BuildIsoExamFrame(
            Transform canvasRoot,
            Sprite stageSprite,
            out RectTransform outerFrameRt,
            out RectTransform topHudRt,
            out RectTransform bottomHudRt)
        {
            var dim = CreateImage("Backdrop", canvasRoot, null, new Color(0.082f, 0.141f, 0.212f, 0.98f));
            Stretch(dim.rectTransform);

            // Outer steel-blue border panel
            var borderImg = CreateImage("OuterBorder", canvasRoot, null, new Color(0.34f, 0.48f, 0.62f, 0.95f));
            outerFrameRt = borderImg.rectTransform;
            outerFrameRt.anchorMin = new Vector2(0.032f, 0.035f);
            outerFrameRt.anchorMax = new Vector2(0.968f, 0.965f);
            outerFrameRt.offsetMin = Vector2.zero;
            outerFrameRt.offsetMax = Vector2.zero;

            var innerPanel = CreateImage("InnerPanel", outerFrameRt, null, new Color(0.102f, 0.169f, 0.231f, 1f));
            Stretch(innerPanel.rectTransform, 2f);

            // Top HUD region
            var topGo = new GameObject("TopHud");
            topGo.transform.SetParent(innerPanel.transform, false);
            topHudRt = topGo.AddComponent<RectTransform>();
            topHudRt.anchorMin = new Vector2(0f, 0.865f);
            topHudRt.anchorMax = new Vector2(1f, 1f);
            topHudRt.offsetMin = Vector2.zero;
            topHudRt.offsetMax = Vector2.zero;

            // Thin horizontal steel divider under Top HUD
            var topLine = CreateImage("TopDivider", innerPanel.transform, null, new Color(0.34f, 0.48f, 0.62f, 0.90f));
            topLine.rectTransform.anchorMin = new Vector2(0f, 0.862f);
            topLine.rectTransform.anchorMax = new Vector2(1f, 0.865f);
            topLine.rectTransform.offsetMin = Vector2.zero;
            topLine.rectTransform.offsetMax = Vector2.zero;

            // Middle viewport box (dark navy #1A2B3B matching stage corners)
            var viewBox = CreateImage("ViewportBox", innerPanel.transform, null, new Color(0.102f, 0.169f, 0.231f, 1f));
            viewBox.rectTransform.anchorMin = new Vector2(0f, 0.098f);
            viewBox.rectTransform.anchorMax = new Vector2(1f, 0.862f);
            viewBox.rectTransform.offsetMin = Vector2.zero;
            viewBox.rectTransform.offsetMax = Vector2.zero;
            viewBox.gameObject.AddComponent<RectMask2D>();

            // Exact-aspect stage container (944 / 417 = 2.2638) so sprite anchors align to the exact pixel!
            var stageGo = new GameObject("IsoRoomStage");
            stageGo.transform.SetParent(viewBox.transform, false);
            var stageRt = stageGo.AddComponent<RectTransform>();
            Stretch(stageRt);
            var arf = stageGo.AddComponent<AspectRatioFitter>();
            arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            arf.aspectRatio = 944f / 417f;

            var stageImg = stageGo.AddComponent<Image>();
            stageImg.sprite = stageSprite;
            stageImg.color = Color.white;
            stageImg.preserveAspect = false;
            stageImg.raycastTarget = false;

            // Thin horizontal steel divider above Bottom HUD
            var botLine = CreateImage("BottomDivider", innerPanel.transform, null, new Color(0.34f, 0.48f, 0.62f, 0.90f));
            botLine.rectTransform.anchorMin = new Vector2(0f, 0.095f);
            botLine.rectTransform.anchorMax = new Vector2(1f, 0.098f);
            botLine.rectTransform.offsetMin = Vector2.zero;
            botLine.rectTransform.offsetMax = Vector2.zero;

            // Bottom HUD region
            var botGo = new GameObject("BottomHud");
            botGo.transform.SetParent(innerPanel.transform, false);
            bottomHudRt = botGo.AddComponent<RectTransform>();
            bottomHudRt.anchorMin = new Vector2(0f, 0f);
            bottomHudRt.anchorMax = new Vector2(1f, 0.095f);
            bottomHudRt.offsetMin = Vector2.zero;
            bottomHudRt.offsetMax = Vector2.zero;

            return stageRt;
        }

        // --- Proctor & Exam Props ---
        public static Sprite ProctorBack0 => LoadAssetSprite(FES + "proctor-back-0.png");
        public static Sprite ProctorBack1 => LoadAssetSprite(FES + "proctor-back-1.png");
        public static Sprite ProctorSide0 => LoadAssetSprite(FES + "proctor-side-0.png");
        public static Sprite ProctorSide1 => LoadAssetSprite(FES + "proctor-side-1.png");
        public static Sprite ProctorFront => LoadAssetSprite(NPC + "Lecturer/down-0.png");

        public static Sprite PropPhoneUnderDesk => LoadAssetSprite(FES + "exam-phone-ai.png");
        public static Sprite PropCheatSheet => LoadAssetSprite(FES + "exam-cheat-sheet.png");
        public static Sprite PropStampSuspended => LoadAssetSprite(FES + "exam-stamp-suspended.png");
        public static Sprite PropAlertExclaim => LoadAssetSprite(FES + "exam-alert-icon.png");
        public static Sprite PropCoughBubble => LoadAssetSprite(FES + "exam-cough-bubble.png");
        public static Sprite VisionConeSoft => LoadAssetSprite(FES + "exam-vision-cone.png");

        // --- Photo Shop Bubble Shooter V3 (Detached Cannon Base + Rotating Vertical Barrel + Detached Character) ---
        const string PV2 = "Assets/Game/Art/FinalExam/PhotoV2/";
        const string PV3 = "Assets/Game/Art/FinalExam/PhotoV3/";
        public static Sprite PhotoShopStage => LoadAssetSprite(PV2 + "photo-stage-clean.png");
        public static Sprite PhotoShopExterior => LoadAssetSprite(PV2 + "photo-shop-building-exterior.png");
        public static Sprite PhotoCannonBase => LoadAssetSprite(PV3 + "cannon-base.png");
        public static Sprite PhotoCannonBarrel => LoadAssetSprite(PV3 + "cannon-barrel.png");
        public static Sprite PhotoCharFrame(string state, int idx) => LoadAssetSprite($"{PV3}char_{state}_{idx}.png");
        public static Sprite BubbleOrb(int idx) => LoadAssetSprite(FES + $"photo-orb-{Mathf.Clamp(idx, 0, 4)}.png");
        public static Sprite StudyDocumentSprite => LoadAssetSprite(FES + "photo-reward-doc.png");
        public static Sprite ScoreStarSprite => LoadAssetSprite(FES + "photo-score-star.png");

        // --- Packing V2 (32-bit Pixel Art Dorm P.204 + Open Vali + 4 Pickup Items + Closed Vali) ---
        const string PK2 = "Assets/Game/Art/FinalExam/PackingV2/";
        public static Sprite PackingV2RoomStage => LoadAssetSprite(PK2 + "packing_room_stage.png");
        public static Sprite PackingV2RoomStageClosed => LoadAssetSprite(PK2 + "packing_room_stage_closed.png");
        public static Sprite PackingV2Item(int idx) => LoadAssetSprite($"{PK2}pack_item_{Mathf.Clamp(idx, 0, 3)}.png");
        public static Sprite PackingV2ValiClosed => LoadAssetSprite(PK2 + "pack_vali_closed.png");

        // --- Shared 9-Slice 32-bit Hi-Bit Pixel UI Kit ---
        const string PXUI = "Assets/Game/Art/FinalExam/PixelUI/";
        public static Sprite PxFrameGoldNavy => LoadAssetSprite(PXUI + "px-frame-gold-navy.png");
        public static Sprite PxBarFrame => LoadAssetSprite(PXUI + "px-bar-frame.png");
        public static Sprite PxPillNavy => LoadAssetSprite(PXUI + "px-pill-navy.png");
        public static Sprite PxPillGreen => LoadAssetSprite(PXUI + "px-pill-green.png");
        public static Sprite PxPillGold => LoadAssetSprite(PXUI + "px-pill-gold.png");
        public static Sprite PxBtnGold => LoadAssetSprite(PXUI + "px-btn-gold.png");
        public static Sprite PxBtnBlue => LoadAssetSprite(PXUI + "px-btn-blue.png");
        public static Sprite PxBarFill => LoadAssetSprite(PXUI + "px-bar-fill.png");

        // --- Packing (Legacy fallback) ---
        public static Sprite PackingBoxOpen => LoadAssetSprite(FES + "packing-box-open.png");
        public static Sprite PackingItem(int idx) => LoadAssetSprite(FES + $"packing-item-{Mathf.Clamp(idx, 0, 3)}.png");

        // --- Real In-Game Dorm Room Assets (DormStreet & Minigames) ---
        public static Sprite DormDeskLaptop => LoadAssetSprite(DORM + "dorm-desk-laptop.png");
        public static Sprite DormBedLamp => LoadAssetSprite(DORM + "dorm-bed-lamp.png");
        public static Sprite DormSenkoFan => LoadAssetSprite(DORM + "dorm-senko-fan.png");
        public static Sprite DormMiniFridge => LoadAssetSprite(DORM + "dorm-mini-fridge.png");
        public static Sprite DormBalconyDoor => LoadAssetSprite(DORM + "dorm-balcony-door.png");
        public static Sprite CoffeeCupInGame => LoadAssetSprite("Assets/Game/Art/Chapter2/cup-milk-tea-ice.png");
        public static Sprite TeaCupInGame => LoadAssetSprite("Assets/Game/Art/Chapter2/cup-peach-tea.png");
        public static Sprite TeaKettleInGame => LoadAssetSprite(MG + "q11-kettle-pour.png");
        public static Sprite DormStudyChair => LoadAssetSprite(FES + "dorm-study-chair.png");
        public static Sprite LaptopScreenGlow => LoadAssetSprite(FES + "laptop-screen-glow.png");

        // --- Real In-Game Classroom Assets (Chapter1) ---
        public static Sprite TileClassroomFloor => LoadAssetSprite(CH1 + "tile-floor-classroom-32bit.png");
        public static Sprite TileClassroomWall => LoadAssetSprite(CH1 + "tile-wall-classroom-32bit.png");
        public static Sprite Chalkboard => LoadAssetSprite(CH1 + "chalkboard-khtn.png");
        public static Sprite PodiumWood => LoadAssetSprite(CH1 + "podium-wood-khtn.png");
        public static Sprite DeskRow => LoadAssetSprite(CH1 + "desk-row-khtn.png");
        public static Sprite WindowCurtain => LoadAssetSprite(CH1 + "window-curtain-khtn.png");
        public static Sprite AcUnit => LoadAssetSprite(CH1 + "ac-unit-khtn.png");
        public static Sprite ClassroomDoor => LoadAssetSprite(CH1 + "door-classroom-khtn.png");

        const string SNPC = "Assets/Game/Art/FinalExam/SeatedNpcs/";
        const string REAR = "Assets/Game/Art/FinalExam/SeatedRearDesks/";
        public static Sprite RearSeatedDeskNpc(int idx) =>
            LoadAssetSprite($"{REAR}rear_desk_npc_{((idx % 9) + 9) % 9}.png");
        public static Sprite SeatedNpcFrame(int npcIdx, int frameIdx) =>
            LoadAssetSprite($"{SNPC}npc{((npcIdx % 5) + 5) % 5}_{((frameIdx % 4) + 4) % 4}.png");
        public static Sprite PlayerPointerArrow => LoadAssetSprite(SNPC + "player-arrow-down.png");

        public static Sprite ClassmateVy => LoadAssetSprite(NPC + "Vy/up-0.png");
        public static Sprite ClassmateTuan => LoadAssetSprite(NPC + "Tuan/up-0.png");
        public static Sprite ClassmateKhoa => LoadAssetSprite(NPC + "ClubKhoa/up-0.png");
        public static Sprite ClassmateThao => LoadAssetSprite(NPC + "ClubThao/up-0.png");

        // --- Real Cozy UI Sprites ---
        public static Sprite IconKnowledge => LoadAssetSprite("Assets/Game/Art/Survival/Icons/icon-knowledge.png");
        public static Sprite UiWindowFrame => LoadAssetSprite(UI + "ui-window-frame.png");

        // --- Night Study V2 (15-frame action sprites x 5 outfit variants + Cozy Gold-Trim UI) ---
        const string NS2 = "Assets/Game/Art/FinalExam/NightStudyV2/";
        const string FUI = "Assets/Game/Art/FinalExam/UI/";

        public static Sprite NightDormBgClean => LoadAssetSprite(NS2 + "dorm-night-bg-empty.png");
        public static Sprite HdrTitleBanner => LoadAssetSprite(FUI + "hdr-title-banner.png");
        public static Sprite HdrBarAlertFrame => LoadAssetSprite(FUI + "hdr-bar-alert-frame.png");
        public static Sprite HdrBarProgFrame => LoadAssetSprite(FUI + "hdr-bar-prog-frame.png");
        public static Sprite DockBtnStudy => LoadAssetSprite(FUI + "dock-btn-study.png");
        public static Sprite DockBtnCoffee => LoadAssetSprite(FUI + "dock-btn-coffee.png");
        public static Sprite DockBtnTea => LoadAssetSprite(FUI + "dock-btn-tea.png");
        public static Sprite DockBtnExit => LoadAssetSprite(FUI + "dock-btn-exit.png");
        public static Sprite CozyBarFrame => LoadAssetSprite(FUI + "cozy-bar-frame.png");
        public static Sprite CozyBtnStudy => LoadAssetSprite(FUI + "cozy-btn-study.png");
        public static Sprite CozyBtnCoffee => LoadAssetSprite(FUI + "cozy-btn-coffee.png");
        public static Sprite CozyBtnTea => LoadAssetSprite(FUI + "cozy-btn-tea.png");
        public static Sprite CozyBtnExit => LoadAssetSprite(FUI + "cozy-btn-exit.png");
        public static Sprite CozyPipOn => LoadAssetSprite(FUI + "cozy-pip-on.png");
        public static Sprite CozyPipOff => LoadAssetSprite(FUI + "cozy-pip-off.png");

        public static string GetCurrentOutfitVariantFolder()
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            string id = slot != null && !string.IsNullOrEmpty(slot.equippedOutfitId)
                ? slot.equippedOutfitId
                : (slot != null && slot.profile != null ? slot.profile.outfitId : "");

            return id switch
            {
                GameIds.ITEM_OUTFIT_MU => "mu",
                GameIds.ITEM_OUTFIT_T1 => "t1",
                GameIds.ITEM_OUTFIT_CR7 => "cr7",
                GameIds.ITEM_OUTFIT_M10 => "m10",
                _ => "default"
            };
        }

        const string NS3 = "Assets/Game/Art/FinalExam/NightStudyV3/";

        public static Sprite LoadNightStudyStraightScene(string actionName, bool isDaytime = false)
        {
            string folder = GetCurrentOutfitVariantFolder();
            if (isDaytime)
            {
                return LoadAssetSprite($"{NS3}{folder}/{actionName}_day.png")
                       ?? LoadAssetSprite($"{NS3}default/{actionName}_day.png")
                       ?? LoadAssetSprite($"{NS3}{folder}/{actionName}.png");
            }
            return LoadAssetSprite($"{NS3}{folder}/{actionName}.png")
                   ?? LoadAssetSprite($"{NS3}default/{actionName}.png");
        }

        public static Sprite LoadNightStudyActionFrame(string actionName, int frameIdx)
        {
            string folder = GetCurrentOutfitVariantFolder();
            int f = Mathf.Clamp(frameIdx, 0, 4);
            return LoadAssetSprite($"{NS2}{folder}/{actionName}_{f}.png")
                   ?? LoadAssetSprite($"{NS2}default/{actionName}_{f}.png");
        }
        public static Sprite UiBtnBlue => LoadAssetSprite(UI + "ui-btn-blue.png");
        public static Sprite UiBtnGold => LoadAssetSprite(UI + "ui-btn-gold.png");
        public static Sprite UiBtnRedeem => LoadAssetSprite(UI + "ui-btn-redeem.png");

        // --- Night Minigame 1: Exam Paper Heist (Nano Banana 32-bit Hi-Bit Pixel Art) ---
        const string NH = "Assets/Game/Art/FinalExam/NightHeist/";
        public static Sprite HeistTJunctionBg => LoadAssetSprite(NH + "heist_tjunction_bg.png");
        public static Sprite HeistS1Bg => LoadAssetSprite(NH + "heist_s1_bg.png");
        public static Sprite HeistS2Bg => LoadAssetSprite(NH + "heist_s2_bg.png");

        public static Sprite HeistHudClock => LoadAssetSprite(NH + "icon_hud_clock.png");
        public static Sprite HeistHudKeyOn => LoadAssetSprite(NH + "icon_hud_key_on.png");
        public static Sprite HeistHudKeyOff => LoadAssetSprite(NH + "icon_hud_key_off.png");
        public static Sprite HeistHudGuard => LoadAssetSprite(NH + "icon_hud_guard.png");

        public static Sprite HeistLockBrassClean => LoadAssetSprite(NH + "lock_brass_clean.png");
        public static Sprite HeistLockSteelClean => LoadAssetSprite(NH + "lock_steel_clean.png");
        public static Sprite HeistLockIronClean => LoadAssetSprite(NH + "lock_iron_clean.png");
        public static Sprite HeistLockBrassScratched => LoadAssetSprite(NH + "lock_brass_scratched.png");
        public static Sprite HeistLockSteelRibbon => LoadAssetSprite(NH + "lock_steel_ribbon.png");
        public static Sprite HeistLockIronCobweb => LoadAssetSprite(NH + "lock_iron_cobweb.png");
        public static Sprite HeistLockOpenSparkle => LoadAssetSprite(NH + "lock_open_sparkle.png");
        public static Sprite HeistLockJammedSparks => LoadAssetSprite(NH + "lock_jammed_sparks.png");

        public static Sprite HeistIconKey => LoadAssetSprite(NH + "icon_master_key.png");
        public static Sprite HeistIconLogbook => LoadAssetSprite(NH + "icon_guard_logbook.png");
        public static Sprite HeistIconMagnifier => LoadAssetSprite(NH + "icon_magnifying_glass.png");
        public static Sprite HeistIconEnvelope => LoadAssetSprite(NH + "icon_exam_envelope.png");

        public static Sprite HeistCoverPlant => LoadAssetSprite(NH + "cover_plant.png");
        public static Sprite HeistCoverCabinet => LoadAssetSprite(NH + "cover_cabinet.png");
        public static Sprite HeistCoverPillar => LoadAssetSprite(NH + "cover_pillar.png");
        public static Sprite HeistCoverDesk => LoadAssetSprite(NH + "cover_desk.png");
        public static Sprite HeistCoverCart => LoadAssetSprite(NH + "cover_janitor_cart.png");
        public static Sprite HeistCoverPlantHiding => LoadAssetSprite(NH + "cover_plant_hiding.png");
        public static Sprite HeistCoverCabinetHiding => LoadAssetSprite(NH + "cover_cabinet_hiding.png");
        public static Sprite HeistCoverPillarHiding => LoadAssetSprite(NH + "cover_pillar_hiding.png");
        public static Sprite HeistCoverDeskHiding => LoadAssetSprite(NH + "cover_desk_hiding.png");
        public static Sprite HeistCoverCartHiding => LoadAssetSprite(NH + "cover_janitor_cart_hiding.png");
        public static Sprite HeistPropExamFolder => LoadAssetSprite(NH + "prop_exam_folder.png");

        public static Sprite HeistGuardDown(int f) => LoadAssetSprite($"{NH}guard_down_{Mathf.Abs(f) % 2}.png");
        public static Sprite HeistGuardUp(int f) => LoadAssetSprite($"{NH}guard_up_{Mathf.Abs(f) % 2}.png");
        public static Sprite HeistGuardRight(int f) => LoadAssetSprite($"{NH}guard_right_{Mathf.Abs(f) % 2}.png");
        public static Sprite HeistGuardSuspicious => LoadAssetSprite(NH + "guard_suspicious.png");
        public static Sprite HeistGuardCaught => LoadAssetSprite(NH + "guard_caught.png");
        public static Sprite HeistGuideArrowSprite => Resources.Load<Sprite>("UI/guide-arrow") ?? LoadAssetSprite("Assets/Game/Resources/UI/guide-arrow.png");

        static Sprite heistRadialGlowSprite;
        public static Sprite HeistRadialGlowSprite
        {
            get
            {
                if (heistRadialGlowSprite != null) return heistRadialGlowSprite;
                const int S = 64;
                var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
                float c = (S - 1) * 0.5f;
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                        float a = Mathf.Clamp01(1f - d);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                }
                tex.Apply();
                heistRadialGlowSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 48f);
                return heistRadialGlowSprite;
            }
        }

        static Sprite heistOvalShadowSprite;
        public static Sprite HeistOvalShadowSprite
        {
            get
            {
                if (heistOvalShadowSprite != null) return heistOvalShadowSprite;
                const int W = 48, H = 18;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                float cx = (W - 1) * 0.5f, cy = (H - 1) * 0.5f;
                float rx = W * 0.46f, ry = H * 0.44f;
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        float dx = (x - cx) / rx;
                        float dy = (y - cy) / ry;
                        float d2 = dx * dx + dy * dy;
                        tex.SetPixel(x, y, d2 <= 1f ? new Color(0.02f, 0.04f, 0.12f, d2 < 0.65f ? 0.52f : 0.30f) : Color.clear);
                    }
                }
                tex.Apply();
                heistOvalShadowSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 48f);
                return heistOvalShadowSprite;
            }
        }

        static Sprite heistConeSprite;
        /// <summary>
        /// Crisp right-pointing translucent flashlight cone sprite (pivot at apex on left-center (0, 0.5))
        /// so rotating the RectTransform smoothly sweeps the guard's beam across the floor.
        /// </summary>
        public static Sprite HeistFlashlightConeSprite
        {
            get
            {
                if (heistConeSprite != null) return heistConeSprite;
                const int W = 192, H = 160;
                var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                float halfH = H * 0.5f;
                for (int y = 0; y < H; y++)
                {
                    float dy = (y + 0.5f - halfH) / halfH; // -1..1
                    for (int x = 0; x < W; x++)
                    {
                        float tx = (x + 0.5f) / W; // 0..1 along cone length
                        float maxSlope = Mathf.Lerp(0.10f, 0.96f, tx);
                        float absY = Mathf.Abs(dy);
                        if (absY > maxSlope || tx < 0.02f)
                        {
                            tex.SetPixel(x, y, Color.clear);
                            continue;
                        }
                        float radialFade = Mathf.Clamp01(1f - tx * 0.88f);
                        float edgeSoft = Mathf.Clamp01((maxSlope - absY) / Mathf.Max(0.06f, maxSlope * 0.28f));
                        float alpha = radialFade * edgeSoft * 0.58f;
                        // Subtle bright beam rim along edges for instant stealth readability
                        float rim = absY > maxSlope * 0.82f ? 0.16f * radialFade : 0f;
                        tex.SetPixel(x, y, new Color(1f, 0.96f, 0.72f, Mathf.Clamp01(alpha + rim)));
                    }
                }
                tex.Apply();
                heistConeSprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0f, 0.5f), 48f);
                return heistConeSprite;
            }
        }

        public struct ClassroomDeskSeat
        {
            public int deskIndex; // 0..N-1 (row-major, top to bottom)
            public int row;
            public int col;
            public int npcVariant;
            public Vector2 seatAnchorNorm;
            public Vector2 seatAnchoredPos;
            public Vector2 deskAnchoredPos;
            public Button seatButton;
            public Image classmateImg;
            public Image markerBg;
        }

        /// <summary>
        /// Builds a real KHTN classroom matching reference Image 1:
        /// 12 desks (4 rows x 3 cols), each desk has 1 student seated squarely in the CENTER of the bench
        /// using the real 5x4 seated NPC sprite set (not standing beside the desk!).
        /// </summary>
        public static RectTransform BuildRealClassroomStage(
            Transform parent,
            int rows,
            int cols,
            out ClassroomDeskSeat[] desks,
            System.Action<int> onDeskClicked)
        {
            var roomGo = new GameObject("RealClassroomRoom");
            roomGo.transform.SetParent(parent, false);
            var roomRt = roomGo.AddComponent<RectTransform>();
            roomRt.anchorMin = new Vector2(0.04f, 0.11f);
            roomRt.anchorMax = new Vector2(0.96f, 0.855f);
            roomRt.offsetMin = Vector2.zero;
            roomRt.offsetMax = Vector2.zero;
            roomGo.AddComponent<RectMask2D>();

            var floor = CreateImage("ClassroomFloor", roomRt, TileClassroomFloor, Color.white);
            floor.preserveAspect = false;
            floor.type = Image.Type.Tiled;
            floor.pixelsPerUnitMultiplier = 0.65f;
            Stretch(floor.rectTransform);

            var wall = CreateImage("ClassroomWall", roomRt, TileClassroomWall, Color.white);
            wall.preserveAspect = false;
            wall.type = Image.Type.Tiled;
            wall.pixelsPerUnitMultiplier = 0.72f;
            wall.rectTransform.anchorMin = new Vector2(0f, 0.80f);
            wall.rectTransform.anchorMax = new Vector2(1f, 1f);
            wall.rectTransform.offsetMin = Vector2.zero;
            wall.rectTransform.offsetMax = Vector2.zero;

            PlaceArt(roomRt, "WindowLeft", WindowCurtain, new Vector2(0.04f, 0.82f), new Vector2(0.14f, 0.99f));
            PlaceArt(roomRt, "WindowRight", WindowCurtain, new Vector2(0.86f, 0.82f), new Vector2(0.96f, 0.99f));
            PlaceArt(roomRt, "ACUnit", AcUnit, new Vector2(0.16f, 0.89f), new Vector2(0.25f, 0.99f));
            PlaceArt(roomRt, "Door", ClassroomDoor, new Vector2(0.75f, 0.80f), new Vector2(0.83f, 0.99f));
            PlaceArt(roomRt, "Chalkboard", Chalkboard, new Vector2(0.32f, 0.81f), new Vector2(0.68f, 0.99f));
            PlaceArt(roomRt, "Podium", PodiumWood, new Vector2(0.57f, 0.70f), new Vector2(0.68f, 0.81f));

            const float roomW = 1324f;
            const float roomH = 670f;

            desks = new ClassroomDeskSeat[rows * cols];

            float topY = 0.61f;
            float bottomY = 0.12f;
            float leftX = cols == 3 ? 0.28f : 0.30f;
            float rightX = cols == 3 ? 0.72f : 0.70f;

            for (int r = 0; r < rows; r++)
            {
                float yNorm = rows == 1 ? 0.35f : Mathf.Lerp(topY, bottomY, (float)r / (rows - 1));
                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    float xNorm = cols == 1 ? 0.5f : Mathf.Lerp(leftX, rightX, (float)c / (cols - 1));
                    float deskW = 0.145f;
                    float deskH = 0.115f;

                    // Rear-facing Desk + Seated Student sprite (100% straight back-view matching Reference Image 1!)
                    // When this desk becomes the player's desk, Stage1/Stage2 swaps it to empty DeskRow and places player on bench!
                    int npcVar = idx % 9;
                    var npcDeskImg = PlaceArt(roomRt, $"Desk_{idx}", RearSeatedDeskNpc(npcVar) ?? DeskRow,
                        new Vector2(xNorm - deskW * 0.5f, yNorm - deskH * 0.42f),
                        new Vector2(xNorm + deskW * 0.5f, yNorm + deskH * 0.68f));

                    // Subtle compact desk badge (#1..#12)
                    var badgeBg = CreateImage($"DeskBadge_{idx}", roomRt, null, new Color(0.10f, 0.14f, 0.22f, 0.78f));
                    badgeBg.rectTransform.anchorMin = new Vector2(xNorm - deskW * 0.52f, yNorm + deskH * 0.32f);
                    badgeBg.rectTransform.anchorMax = new Vector2(xNorm - deskW * 0.28f, yNorm + deskH * 0.62f);
                    badgeBg.rectTransform.offsetMin = Vector2.zero;
                    badgeBg.rectTransform.offsetMax = Vector2.zero;
                    badgeBg.raycastTarget = false;
                    var badgeTxt = CreateText("Num", badgeBg.transform, $"#{idx + 1}", 11f, new Color(1f, 0.94f, 0.66f), TextAlignmentOptions.Center, FontStyles.Bold);
                    Stretch(badgeTxt.rectTransform);

                    desks[idx] = new ClassroomDeskSeat
                    {
                        deskIndex = idx,
                        row = r,
                        col = c,
                        npcVariant = npcVar,
                        seatAnchorNorm = new Vector2(xNorm, yNorm + 0.022f),
                        deskAnchoredPos = new Vector2((xNorm - 0.5f) * roomW, (yNorm - 0.5f) * roomH),
                        seatAnchoredPos = new Vector2((xNorm - 0.5f) * roomW, (yNorm + 0.022f - 0.5f) * roomH),
                        seatButton = null,
                        classmateImg = npcDeskImg,
                        markerBg = badgeBg
                    };
                }
            }

            return roomRt;
        }

        public static void ApplyPlayerSeatToDesks(ClassroomDeskSeat[] desks, int playerDeskIdx)
        {
            if (desks == null) return;
            for (int i = 0; i < desks.Length; i++)
            {
                if (desks[i].classmateImg == null) continue;
                desks[i].classmateImg.enabled = true;
                desks[i].classmateImg.sprite = (i == playerDeskIdx)
                    ? DeskRow
                    : (RearSeatedDeskNpc(desks[i].npcVariant) ?? DeskRow);
            }
        }

        public static void AnimateSeatedClassroomNpcs(ClassroomDeskSeat[] desks, int playerDeskIdx, float timeSec)
        {
            // Keep 100% straight rear-facing seated posture matching Reference Image 1 (no side-angled swap!)
        }

        /// <summary>
        /// Builds the actual in-game Dorm Room P.204 backdrop using DormStreet sprites (floor, wall, window, bed, fan, study desk).
        /// </summary>
        public static RectTransform BuildRealDormRoomStage(Transform parent, bool nightLighting)
        {
            var roomGo = new GameObject("RealDormRoom");
            roomGo.transform.SetParent(parent, false);
            var roomRt = roomGo.AddComponent<RectTransform>();
            roomRt.anchorMin = new Vector2(0.05f, 0.11f);
            roomRt.anchorMax = new Vector2(0.95f, 0.855f);
            roomRt.offsetMin = Vector2.zero;
            roomRt.offsetMax = Vector2.zero;
            roomGo.AddComponent<RectMask2D>();

            Color tint = nightLighting ? new Color(0.58f, 0.62f, 0.78f, 1f) : Color.white;

            var floor = CreateImage("DormFloor", roomRt, TileClassroomFloor, tint);
            floor.preserveAspect = false;
            floor.type = Image.Type.Tiled;
            floor.pixelsPerUnitMultiplier = 0.6f;
            Stretch(floor.rectTransform);

            var wall = CreateImage("DormWall", roomRt, TileClassroomWall, tint);
            wall.preserveAspect = false;
            wall.type = Image.Type.Tiled;
            wall.pixelsPerUnitMultiplier = 0.7f;
            wall.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            wall.rectTransform.anchorMax = new Vector2(1f, 1f);
            wall.rectTransform.offsetMin = Vector2.zero;
            wall.rectTransform.offsetMax = Vector2.zero;

            // Real P.204 dorm furniture sprites
            PlaceArt(roomRt, "BalconyDoor", DormBalconyDoor, new Vector2(0.06f, 0.72f), new Vector2(0.20f, 0.99f), tint);
            PlaceArt(roomRt, "Window", WindowCurtain, new Vector2(0.42f, 0.76f), new Vector2(0.58f, 0.98f), tint);
            PlaceArt(roomRt, "MiniFridge", DormMiniFridge, new Vector2(0.22f, 0.56f), new Vector2(0.32f, 0.79f), tint);
            PlaceArt(roomRt, "BedLamp", DormBedLamp, new Vector2(0.70f, 0.44f), new Vector2(0.95f, 0.84f), tint);
            PlaceArt(roomRt, "SenkoFan", DormSenkoFan, new Vector2(0.60f, 0.55f), new Vector2(0.70f, 0.76f), tint);

            return roomRt;
        }

        public static Image PlaceArt(Transform parent, string name, Sprite sp, Vector2 anchorMin, Vector2 anchorMax, Color? tint = null)
        {
            var img = CreateImage(name, parent, sp, tint ?? Color.white);
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.rectTransform.anchorMin = anchorMin;
            img.rectTransform.anchorMax = anchorMax;
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
            return img;
        }

        public static Canvas CreateOverlayCanvas(string name, int sortOrder = 31800)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = Mathf.Max(sortOrder, 31800);
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 900f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            go.AddComponent<ExclusiveMinigameCanvasGuard>().Begin(canvas);
            if (UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            return canvas;
        }

        /// <summary>
        /// Automatically hides ALL other active UI canvases while a Final Exam minigame is open
        /// so ONLY the minigame screen is visible, and cleanly restores them when destroyed.
        /// </summary>
        sealed class ExclusiveMinigameCanvasGuard : MonoBehaviour
        {
            readonly List<Canvas> hiddenCanvases = new List<Canvas>();
            Canvas ownerCanvas;

            public void Begin(Canvas owner)
            {
                ownerCanvas = owner;
                hiddenCanvases.Clear();
                HideOthers();
            }

            void LateUpdate()
            {
                // Also catch any transient HUD/cutscene canvas enabled a frame after launch
                HideOthers();
            }

            void HideOthers()
            {
                var all = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                for (int i = 0; i < all.Length; i++)
                {
                    var c = all[i];
                    if (c == null || c == ownerCanvas || !c.enabled) continue;
                    if (c.gameObject.name.StartsWith("FinalExam")) continue;
                    c.enabled = false;
                    if (!hiddenCanvases.Contains(c))
                        hiddenCanvases.Add(c);
                }
            }

            void OnDestroy()
            {
                for (int i = 0; i < hiddenCanvases.Count; i++)
                {
                    if (hiddenCanvases[i] != null)
                        hiddenCanvases[i].enabled = true;
                }
                hiddenCanvases.Clear();
            }
        }

        public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = sprite != null;
            return img;
        }

        public static Image CreatePixelSlicedImage(string name, Transform parent, Sprite sprite, Color color, float ppuMult = 0.25f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = false;
            if (sprite != null && sprite.border != Vector4.zero)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = ppuMult;
            }
            return img;
        }

        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button CreateCozyButton(string name, Transform parent, string label, Sprite bgSprite, Color tint,
            Color textColor, UnityEngine.Events.UnityAction onClick, float fontSize = 18f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = bgSprite != null ? bgSprite : (PxBtnBlue ?? UiBtnBlue);
            img.type = Image.Type.Sliced;
            if (img.sprite != null && img.sprite.rect.width <= 32f)
                img.pixelsPerUnitMultiplier = 0.65f;
            img.color = tint;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(() =>
            {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick?.Invoke();
            });
            var txt = CreateText("Label", go.transform, label, fontSize, textColor, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(txt.rectTransform, 6f);
            return btn;
        }

        public static Button CreateButton(string name, Transform parent, string label, Color bgColor, Color textColor,
            UnityEngine.Events.UnityAction onClick, float fontSize = 20f)
        {
            return CreateCozyButton(name, parent, label, UiBtnBlue, Color.white, textColor, onClick, fontSize);
        }

        public static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }
    }

    /// <summary>
    /// Cozy warm-wood &amp; cream parchment Intro / Victory / Defeat modal overlay matching Canteen &amp; Gym's
    /// MinigameStageShell style. Pauses gameplay cleanly until the player clicks or presses Space / Enter.
    /// </summary>
    public sealed class FinalExamModalOverlay : MonoBehaviour
    {
        GameObject rootGo;
        Image badgeBg;
        TextMeshProUGUI badgeText;
        TextMeshProUGUI titleText;
        TextMeshProUGUI bodyText;
        Image actionBtnImg;
        TextMeshProUGUI actionBtnText;
        System.Action onAction;
        int shownFrame = -1;

        public bool IsVisible => rootGo != null && rootGo.activeSelf;

        public static FinalExamModalOverlay Create(Transform canvasRoot)
        {
            var dim = FinalExamAssets.CreateImage("FinalExamModalOverlay", canvasRoot, null, new Color(0.10f, 0.06f, 0.03f, 0.72f));
            FinalExamAssets.Stretch(dim.rectTransform);
            var modal = dim.gameObject.AddComponent<FinalExamModalOverlay>();
            modal.rootGo = dim.gameObject;

            var cardFrame = FinalExamAssets.CreatePixelSlicedImage("ModalFrame", dim.transform, FinalExamAssets.PxFrameGoldNavy, Color.white, 0.55f);
            cardFrame.rectTransform.anchorMin = cardFrame.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            cardFrame.rectTransform.sizeDelta = new Vector2(680f, 385f);

            var parchment = FinalExamAssets.CreateImage("ParchmentBg", cardFrame.transform, null, new Color(0.98f, 0.94f, 0.85f, 1f));
            FinalExamAssets.Stretch(parchment.rectTransform, 10f);

            // Top badge ribbon (e.g. HƯỚNG DẪN / HOÀN THÀNH ✓ / THẤT BẠI)
            modal.badgeBg = FinalExamAssets.CreatePixelSlicedImage("BadgePill", parchment.transform, FinalExamAssets.PxPillGreen, Color.white, 0.65f);
            modal.badgeBg.rectTransform.anchorMin = new Vector2(0.24f, 0.80f);
            modal.badgeBg.rectTransform.anchorMax = new Vector2(0.76f, 0.94f);
            modal.badgeBg.rectTransform.offsetMin = Vector2.zero;
            modal.badgeBg.rectTransform.offsetMax = Vector2.zero;

            modal.badgeText = FinalExamAssets.CreateText("BadgeTxt", modal.badgeBg.transform, "HƯỚNG DẪN", 16f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(modal.badgeText.rectTransform, 4f);

            modal.titleText = FinalExamAssets.CreateText("Title", parchment.transform, "", 23f, new Color(0.24f, 0.13f, 0.06f), TextAlignmentOptions.Center, FontStyles.Bold);
            modal.titleText.rectTransform.anchorMin = new Vector2(0.05f, 0.65f);
            modal.titleText.rectTransform.anchorMax = new Vector2(0.95f, 0.79f);
            modal.titleText.rectTransform.offsetMin = Vector2.zero;
            modal.titleText.rectTransform.offsetMax = Vector2.zero;

            var divider = FinalExamAssets.CreateImage("Divider", parchment.transform, null, new Color(0.76f, 0.62f, 0.40f, 0.70f));
            divider.rectTransform.anchorMin = new Vector2(0.08f, 0.635f);
            divider.rectTransform.anchorMax = new Vector2(0.92f, 0.645f);
            divider.rectTransform.offsetMin = Vector2.zero;
            divider.rectTransform.offsetMax = Vector2.zero;

            modal.bodyText = FinalExamAssets.CreateText("Body", parchment.transform, "", 16.5f, new Color(0.20f, 0.13f, 0.08f), TextAlignmentOptions.Center, FontStyles.Normal);
            modal.bodyText.lineSpacing = 8f;
            modal.bodyText.rectTransform.anchorMin = new Vector2(0.06f, 0.22f);
            modal.bodyText.rectTransform.anchorMax = new Vector2(0.94f, 0.62f);
            modal.bodyText.rectTransform.offsetMin = Vector2.zero;
            modal.bodyText.rectTransform.offsetMax = Vector2.zero;

            var btn = FinalExamAssets.CreateCozyButton("ActionBtn", parchment.transform, "BẮT ĐẦU NGAY (Space / Click)",
                FinalExamAssets.PxPillGreen, Color.white, Color.white, modal.TriggerAction, 17f);
            modal.actionBtnImg = btn.GetComponent<Image>();
            modal.actionBtnText = btn.GetComponentInChildren<TextMeshProUGUI>();
            var btnRt = btn.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.20f, 0.05f);
            btnRt.anchorMax = new Vector2(0.80f, 0.19f);
            btnRt.offsetMin = Vector2.zero;
            btnRt.offsetMax = Vector2.zero;

            modal.rootGo.SetActive(false);
            return modal;
        }

        public void ShowIntro(string title, string body, System.Action onStart)
        {
            Show("HƯỚNG DẪN CHƠI", FinalExamAssets.PxPillGold, new Color(0.22f, 0.12f, 0.03f),
                title, body, "BẮT ĐẦU NGAY (Space / Click)", FinalExamAssets.PxPillGreen, Color.white, onStart);
        }

        public void ShowResult(bool won, string badge, string headline, string details, System.Action onContinue)
        {
            Show(
                badge,
                won ? FinalExamAssets.PxPillGreen : FinalExamAssets.PxPillNavy,
                Color.white,
                headline,
                details,
                won ? "NHẬN KẾT QUẢ & TIẾP TỤC (Space)" : "ĐÓNG & THỬ LẠI SAU (Space)",
                won ? FinalExamAssets.PxPillGreen : FinalExamAssets.PxBtnGold,
                won ? Color.white : new Color(0.22f, 0.12f, 0.03f),
                onContinue);
        }

        void Show(string badge, Sprite badgeSp, Color badgeTxtCol, string title, string body, string btnLabel, Sprite btnSp, Color btnTxtCol, System.Action callback)
        {
            onAction = callback;
            shownFrame = Time.frameCount;
            if (badgeBg != null && badgeSp != null) badgeBg.sprite = badgeSp;
            if (badgeText != null) { badgeText.text = badge; badgeText.color = badgeTxtCol; }
            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (actionBtnImg != null && btnSp != null) actionBtnImg.sprite = btnSp;
            if (actionBtnText != null) { actionBtnText.text = btnLabel; actionBtnText.color = btnTxtCol; }
            rootGo.transform.SetAsLastSibling();
            rootGo.SetActive(true);
        }

        public void Hide()
        {
            onAction = null;
            if (rootGo != null) rootGo.SetActive(false);
        }

        void TriggerAction()
        {
            var cb = onAction;
            Hide();
            cb?.Invoke();
        }

        void Update()
        {
            if (!IsVisible || Time.frameCount == shownFrame) return;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                TriggerAction();
        }
    }
}
