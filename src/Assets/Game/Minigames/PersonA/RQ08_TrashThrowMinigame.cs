using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-08: Dọn phòng &amp; Đổ rác Ban công P.204 ("Xạ Thủ Ban Công P.204" — 1120x700 Full-Bleed Minimal UI).
    /// Cross-section sunset view from 2nd-floor Saigon dorm balcony overlooking the red-terrazzo Thủ Đức alley:
    /// - 4 variant-matched thrower pose sprites (Ready/Windup/Release/Cheer) standing genuinely BEHIND the foreground railing
    /// - Dual controls: Mouse Drag-and-Release slingshot aim OR [W/S] angle + hold/release [Space] power
    /// - Real alley wind (drifting leaves + wind compass), sloped 1st-floor blue awning BANK SHOT ×2,
    ///   upright trash cart backboard lid, and rolling cart with Chú Vệ Sinh in final throws
    /// - Complete >= 3/6 throws to win +60 Xu &amp; +30 Sanity (playable even while Overthinking!).
    /// </summary>
    public sealed class RQ08_TrashThrowMinigame : MinigameBase
    {
        const int TotalBags = 6;
        const int RequiredHits = 3;
        const float StageW = 1120f;
        const float StageH = 700f;

        const float Gravity = 640f;
        const float MinAngle = 15f;
        const float MaxAngle = 78f;
        const float MinSpeed = 340f;
        const float MaxSpeed = 780f;
        const int PreviewDotCount = 12;

        // Pixel-calibrated anchors inside 1120x700 balcony-alley-bg
        static readonly Vector2 BalconyThrowOrigin = new Vector2(272f, 466f);
        static readonly Vector2 AwningPtA = new Vector2(355f, 342f);
        static readonly Vector2 AwningPtB = new Vector2(504f, 294f);
        static readonly Vector2 AwningNormal = new Vector2(0.305f, 0.952f);
        const float AlleyGroundY = 58f;
        const float CartBaseY = 54f;
        const float CartPatrolMinX = 590f;
        const float CartPatrolMaxX = 910f;

        enum ThrowerPose { Ready = 0, Windup = 1, Release = 2, Cheer = 3 }

        static readonly string[] HitLines =
        {
            "Vào gọn ơ luôn con!",
            "Chuẩn không cần chỉnh!",
            "Cú ném đỉnh dữ vậy!",
            "Sạch sẽ góc hẻm luôn!"
        };
        static readonly string[] BankHitLines =
        {
            "Bật mái tôn vào rổ! Đỉnh cao!",
            "Bank shot nghệ như cao thủ!"
        };
        static readonly string[] MissLines =
        {
            "Canh lại luồng gió kìa con!",
            "Suýt trúng nón chú rồi đó!",
            "Hơi quá lực chút xíu rồi!",
            "Gió hẻm thổi dạt mất rồi!"
        };

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        Sprite roundedSpriteCache;

        // 4 character variants x 4 poses (Ready, Windup, Release, Cheer)
        readonly Sprite[,] playerPoses = new Sprite[4, 4];
        Sprite bagSpriteCache;

        // Stage Actors & Props
        RectTransform stageRoot;
        RectTransform throwerRect;
        Image throwerImg;
        Image railingFgImg;
        readonly Image[] balconyReserveBags = new Image[TotalBags];

        RectTransform cartRect;
        RectTransform workerRect;
        Image workerImg;
        GameObject workerBubbleGo;
        RectTransform workerBubbleRt;
        Image workerBubbleBg;
        TextMeshProUGUI workerBubbleTxt;
        float workerBubbleTimer;

        RectTransform bagRect;
        Image bagImg;
        Vector2 bagPos;
        Vector2 bagVel;
        bool bagInFlight;
        bool bouncedOffAwning;
        bool bouncedOffLid;

        RectTransform impactRingRt;
        Image impactRingImg;
        float impactRingTimer;

        // Parabolic preview + drifting wind leaves
        RectTransform[] previewDots;
        RectTransform[] windLeaves;
        float[] leafBaseY;
        float[] leafPhases;
        float windAccelX;

        // Minimal HUD & Compact Diegetic Aim Indicator
        readonly Image[] bagStatusDots = new Image[TotalBags];
        TextMeshProUGUI scoreComboText;
        TextMeshProUGUI windCompassText;
        RectTransform windPillBgRt;
        Image windPillBg;

        GameObject miniAimGroup;
        TextMeshProUGUI miniAimText;
        Image miniPowerFill;
        TextMeshProUGUI calloutText;
        float calloutTimer;
        float calloutPopTimer;

        // Slingshot Drag State
        bool draggingAim;
        Vector2 dragStartLocal;
        float lastDragDistance;

        // Gameplay State
        bool playing;
        bool waitingResult;
        int activeVariantIndex;
        int bagsThrown;
        int bagsScored;
        int totalScore;
        int comboStreak;
        readonly int[] bagOutcomes = new int[TotalBags]; // 0=pending, 1=hit, -1=miss

        float aimAngle = 44f;
        bool chargingPower;
        float powerPingPong = 0.55f;
        float currentPower = 0.58f;

        float cartCenterX = 720f;
        int cartPatrolDir = 1;
        bool cartPatrolActive;
        float cartPunchTimer;

        float poseOverrideTimer;
        ThrowerPose poseOverride = ThrowerPose.Ready;
        float betweenThrowsTimer;
        bool finishQueued;
        float finishDelayTimer;
        MinigameResult pendingResult;

        public void BuildStage(
            Transform canvasRoot,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite balconyBgSp, Sprite cartSp, Sprite bagSp, Sprite roundedSp, Sprite shadowSp)
        {
            appearanceCatalog = catalog;
            roundedSpriteCache = roundedSp;

            Sprite bgSp = Resources.Load<Sprite>("Minigames/BalconyTrash/balcony-alley-bg") ?? balconyBgSp;
            Sprite railSp = Resources.Load<Sprite>("Minigames/BalconyTrash/balcony-railing-fg");
            Sprite newCartSp = Resources.Load<Sprite>("Minigames/BalconyTrash/alley-trash-cart") ?? cartSp;
            bagSpriteCache = Resources.Load<Sprite>("Minigames/BalconyTrash/trash-bag") ?? bagSp;
            Sprite workerSp = Resources.Load<Sprite>("Minigames/BalconyTrash/sanitation-worker");
            Sprite leafSp = Resources.Load<Sprite>("Foliage/leaf") ?? roundedSp;

            LoadThrowerPoseSprites();

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ08_TrashThrow",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                bgSp, new Vector2(StageW, StageH));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            stageRoot = shell.StageViewport;
            if (shell.StageBackground != null)
            {
                shell.StageBackground.color = Color.white;
                shell.StageBackground.preserveAspect = false;
            }

            // 1. Drifting Pixel Leaves showing alley wind direction & speed diegetically
            windLeaves = new RectTransform[8];
            leafBaseY = new float[8];
            leafPhases = new float[8];
            for (int i = 0; i < windLeaves.Length; i++)
            {
                var leaf = UiFactory.CreatePanel($"WindLeaf_{i}", stageRoot,
                    new Color(0.95f, 0.88f, 0.62f, 0.78f), leafSp, false);
                leaf.preserveAspect = true;
                var lRt = leaf.rectTransform;
                lRt.anchorMin = lRt.anchorMax = Vector2.zero;
                lRt.sizeDelta = new Vector2(18f, 18f);
                leafBaseY[i] = 270f + (i % 4) * 85f;
                leafPhases[i] = i * 1.15f;
                lRt.anchoredPosition = new Vector2(360f + i * 95f, leafBaseY[i]);
                windLeaves[i] = lRt;
            }

            // 2. Reserve trash bag pile on the balcony floor behind the player
            for (int i = 0; i < TotalBags; i++)
            {
                var rb = UiFactory.CreatePanel($"ReserveBag_{i}", stageRoot, Color.white, bagSpriteCache, false);
                rb.preserveAspect = true;
                rb.rectTransform.anchorMin = rb.rectTransform.anchorMax = Vector2.zero;
                rb.rectTransform.pivot = new Vector2(0.5f, 0f);
                rb.rectTransform.anchoredPosition = new Vector2(138f + (i % 3) * 18f, 378f + (i / 3) * 14f);
                rb.rectTransform.sizeDelta = new Vector2(30f, 34f);
                balconyReserveBags[i] = rb;
            }

            // 3. Player Thrower on 2nd-floor balcony (placed BEHIND BalconyRailingFg!)
            var throwerImgComp = UiFactory.CreatePanel("BalconyThrower", stageRoot, Color.white, playerPoses[0, 0], false);
            throwerImgComp.preserveAspect = true;
            throwerImg = throwerImgComp;
            throwerRect = throwerImgComp.rectTransform;
            throwerRect.anchorMin = throwerRect.anchorMax = Vector2.zero;
            throwerRect.pivot = new Vector2(0.5f, 0f);
            throwerRect.anchoredPosition = new Vector2(236f, 376f);
            throwerRect.sizeDelta = new Vector2(158f, 158f);

            // 4. Foreground Balcony Railing in front of the player character
            if (railSp != null)
            {
                railingFgImg = UiFactory.CreatePanel("BalconyRailingFg", stageRoot, Color.white, railSp, false);
                railingFgImg.preserveAspect = false;
                var rRt = railingFgImg.rectTransform;
                rRt.anchorMin = rRt.anchorMax = Vector2.zero;
                rRt.pivot = new Vector2(0.5f, 0f);
                rRt.anchoredPosition = new Vector2(240f, 362f);
                rRt.sizeDelta = new Vector2(266f, 152f);
            }

            // 5. Open Green Trash Cart + Chú Vệ Sinh standing beside it on the red-tile alley sidewalk
            var cartGo = new GameObject("AlleyTrashCart", typeof(RectTransform));
            cartGo.transform.SetParent(stageRoot, false);
            cartRect = cartGo.GetComponent<RectTransform>();
            cartRect.anchorMin = cartRect.anchorMax = Vector2.zero;
            cartRect.pivot = new Vector2(0.5f, 0f);
            cartRect.anchoredPosition = new Vector2(cartCenterX, CartBaseY);
            cartRect.sizeDelta = new Vector2(154f, 188f);

            var cartSh = UiFactory.CreatePanel("CartShadow", cartRect, new Color(0.06f, 0.05f, 0.04f, 0.42f), shadowSp, false);
            cartSh.rectTransform.anchorMin = cartSh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            cartSh.rectTransform.anchoredPosition = new Vector2(-4f, 4f);
            cartSh.rectTransform.sizeDelta = new Vector2(138f, 24f);

            var cartVisual = UiFactory.CreatePanel("CartSprite", cartRect, Color.white, newCartSp, false);
            cartVisual.preserveAspect = true;
            UiFactory.StretchFill(cartVisual.rectTransform);

            var wSh = UiFactory.CreatePanel("WorkerShadow", cartRect, new Color(0.06f, 0.05f, 0.04f, 0.36f), shadowSp, false);
            wSh.rectTransform.anchorMin = wSh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            wSh.rectTransform.anchoredPosition = new Vector2(102f, 4f);
            wSh.rectTransform.sizeDelta = new Vector2(62f, 16f);

            workerImg = UiFactory.CreatePanel("SanitationWorker", cartRect, Color.white, workerSp, false);
            workerImg.preserveAspect = true;
            workerRect = workerImg.rectTransform;
            workerRect.anchorMin = workerRect.anchorMax = new Vector2(0.5f, 0f);
            workerRect.pivot = new Vector2(0.5f, 0f);
            workerRect.anchoredPosition = new Vector2(102f, 2f);
            workerRect.sizeDelta = new Vector2(74f, 152f);

            // 6. Impact Burst Ring (awning bounce / swish spark)
            impactRingImg = UiFactory.CreatePanel("ImpactRing", stageRoot, new Color(1f, 0.88f, 0.35f, 0f), roundedSp, false);
            impactRingRt = impactRingImg.rectTransform;
            impactRingRt.anchorMin = impactRingRt.anchorMax = Vector2.zero;
            impactRingRt.sizeDelta = new Vector2(36f, 36f);

            // 7. Parabolic Trajectory Preview Dots
            previewDots = new RectTransform[PreviewDotCount];
            for (int i = 0; i < PreviewDotCount; i++)
            {
                float alpha = Mathf.Lerp(0.98f, 0.58f, i / (float)(PreviewDotCount - 1));
                float sz = Mathf.Lerp(12f, 7.5f, i / (float)(PreviewDotCount - 1));
                var dot = UiFactory.CreatePanel($"ArcDot_{i}", stageRoot, new Color(1f, 0.96f, 0.72f, alpha), roundedSp, false);
                var dotOutline = dot.gameObject.AddComponent<Outline>();
                dotOutline.effectColor = new Color(0.08f, 0.06f, 0.04f, 0.88f);
                dotOutline.effectDistance = new Vector2(1.4f, -1.4f);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero;
                dot.rectTransform.sizeDelta = new Vector2(sz, sz);
                previewDots[i] = dot.rectTransform;
            }

            // 8. Tied White Trash Bag Projectile
            bagImg = UiFactory.CreatePanel("TrashBagProjectile", stageRoot, Color.white, bagSpriteCache, false);
            bagImg.preserveAspect = true;
            bagRect = bagImg.rectTransform;
            bagRect.anchorMin = bagRect.anchorMax = Vector2.zero;
            bagRect.sizeDelta = new Vector2(46f, 52f);
            bagRect.anchoredPosition = BalconyThrowOrigin;

            // 9. Diegetic Aim & Power Strip tucked neatly on the balcony slab edge (zero alley obstruction!)
            var aimPill = UiFactory.CreatePanel("MiniAimBadge", stageRoot, new Color(0.14f, 0.11f, 0.08f, 0.82f), roundedSp, false);
            miniAimGroup = aimPill.gameObject;
            aimPill.rectTransform.anchorMin = aimPill.rectTransform.anchorMax = Vector2.zero;
            aimPill.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            aimPill.rectTransform.anchoredPosition = new Vector2(238f, 344f);
            aimPill.rectTransform.sizeDelta = new Vector2(168f, 26f);

            miniAimText = UiFactory.CreateText("AimTxt", aimPill.transform, "44° · 58%",
                bodyBold, 11.5f, new Color(1f, 0.95f, 0.80f, 1f), TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            miniAimText.rectTransform.anchorMin = new Vector2(0.06f, 0f);
            miniAimText.rectTransform.anchorMax = new Vector2(0.54f, 1f);
            miniAimText.rectTransform.offsetMin = Vector2.zero;
            miniAimText.rectTransform.offsetMax = Vector2.zero;

            var pwrBg = UiFactory.CreatePanel("PwrTrack", aimPill.transform, new Color(0.05f, 0.04f, 0.04f, 1f), roundedSp, false);
            pwrBg.rectTransform.anchorMin = new Vector2(0.55f, 0.25f);
            pwrBg.rectTransform.anchorMax = new Vector2(0.95f, 0.75f);
            pwrBg.rectTransform.offsetMin = Vector2.zero;
            pwrBg.rectTransform.offsetMax = Vector2.zero;

            miniPowerFill = UiFactory.CreatePanel("PwrFill", pwrBg.transform, new Color(0.36f, 0.86f, 0.44f, 1f), roundedSp, false);
            miniPowerFill.rectTransform.anchorMin = Vector2.zero;
            miniPowerFill.rectTransform.anchorMax = new Vector2(0.58f, 1f);
            miniPowerFill.rectTransform.offsetMin = new Vector2(1.5f, 1.5f);
            miniPowerFill.rectTransform.offsetMax = new Vector2(-1.5f, -1.5f);

            // 10. Centered Pixel Speech Bubble above Chú Vệ Sinh
            workerBubbleBg = UiFactory.CreatePanel("WorkerBubble", stageRoot, Color.white,
                UiLayeredCharacterAvatar.DefaultBubbleSprite ?? roundedSp, false);
            workerBubbleGo = workerBubbleBg.gameObject;
            workerBubbleRt = workerBubbleBg.rectTransform;
            workerBubbleRt.anchorMin = workerBubbleRt.anchorMax = Vector2.zero;
            workerBubbleRt.pivot = new Vector2(0.5f, 0f);
            workerBubbleRt.sizeDelta = new Vector2(264f, 62f);

            workerBubbleTxt = UiFactory.CreateText("BubbleTxt", workerBubbleBg.transform, "",
                bodyBold, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            workerBubbleTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            workerBubbleTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            workerBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            workerBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            workerBubbleTxt.enableAutoSizing = true;
            workerBubbleTxt.fontSizeMin = 10f;
            workerBubbleTxt.fontSizeMax = 13f;
            workerBubbleGo.SetActive(false);

            // 11. Transparent Full-Stage Slingshot Drag Catcher (sits UNDER corner HUD & Esc button)
            var dragGo = UiFactory.CreatePanel("SlingshotDragCatcher", stageRoot, new Color(1f, 1f, 1f, 0f), null, true);
            UiFactory.StretchFill(dragGo.rectTransform);
            var trig = dragGo.gameObject.AddComponent<EventTrigger>();
            AddPointerEntry(trig, EventTriggerType.PointerDown, OnStagePointerDown);
            AddPointerEntry(trig, EventTriggerType.Drag, OnStagePointerDrag);
            AddPointerEntry(trig, EventTriggerType.PointerUp, OnStagePointerUp);

            // 12. Minimal Top Corner HUD Chips + Plain Esc Button
            BuildMinimalHud(displayBold, bodyBold, woodBtnSp, roundedSp);
        }

        void BuildMinimalHud(TMP_FontAsset displayBold, TMP_FontAsset bodyBold, Sprite woodBtnSp, Sprite roundedSp)
        {
            // Top-Left: 6 bag progress dots + score/combo chip
            var scorePill = UiFactory.CreatePanel("ScorePill", stageRoot, new Color(0.14f, 0.11f, 0.08f, 0.84f), roundedSp, false);
            scorePill.rectTransform.anchorMin = scorePill.rectTransform.anchorMax = scorePill.rectTransform.pivot = new Vector2(0f, 1f);
            scorePill.rectTransform.anchoredPosition = new Vector2(14f, -12f);
            scorePill.rectTransform.sizeDelta = new Vector2(280f, 38f);

            for (int i = 0; i < TotalBags; i++)
            {
                var d = UiFactory.CreatePanel($"BagDot_{i}", scorePill.transform, new Color(0.35f, 0.32f, 0.28f, 0.90f), roundedSp, false);
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = new Vector2(0.06f + i * 0.070f, 0.50f);
                d.rectTransform.sizeDelta = new Vector2(14f, 14f);
                bagStatusDots[i] = d;
            }

            scoreComboText = UiFactory.CreateText("ScoreComboTxt", scorePill.transform, "0/3 · 0đ",
                bodyBold, 13.5f, UiTheme.BannerGold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            scoreComboText.textWrappingMode = TextWrappingModes.NoWrap;
            scoreComboText.enableAutoSizing = true;
            scoreComboText.fontSizeMin = 10.5f;
            scoreComboText.fontSizeMax = 13.5f;
            scoreComboText.rectTransform.anchorMin = new Vector2(0.48f, 0f);
            scoreComboText.rectTransform.anchorMax = new Vector2(0.96f, 1f);
            scoreComboText.rectTransform.offsetMin = Vector2.zero;
            scoreComboText.rectTransform.offsetMax = Vector2.zero;

            // Top-Right: Compact Wind Compass + Plain Esc Button
            windPillBg = UiFactory.CreatePanel("WindPill", stageRoot, new Color(0.12f, 0.20f, 0.28f, 0.86f), roundedSp, false);
            windPillBgRt = windPillBg.rectTransform;
            windPillBgRt.anchorMin = windPillBgRt.anchorMax = windPillBgRt.pivot = new Vector2(1f, 1f);
            windPillBgRt.anchoredPosition = new Vector2(-86f, -12f);
            windPillBgRt.sizeDelta = new Vector2(148f, 38f);

            windCompassText = UiFactory.CreateText("WindTxt", windPillBg.transform, "Gió → 2.0",
                bodyBold, 13f, new Color(0.76f, 0.95f, 1f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(windCompassText.rectTransform, 6f, 2f, 6f, 2f);

            var escBtn = UiFactory.CreateCozyButton("BtnEsc", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.2f, true);
            var escRt = escBtn.GetComponent<RectTransform>();
            escRt.anchorMin = escRt.anchorMax = escRt.pivot = new Vector2(1f, 1f);
            escRt.anchoredPosition = new Vector2(-12f, -12f);
            escRt.sizeDelta = new Vector2(64f, 38f);
            escBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });

            // Center Floating Callout ("SWISH! +25" / "BANK SHOT ×2! +50")
            calloutText = UiFactory.CreateText("CenterCallout", stageRoot, "",
                displayBold, 30f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            calloutText.rectTransform.anchorMin = calloutText.rectTransform.anchorMax = new Vector2(0.56f, 0.72f);
            calloutText.rectTransform.sizeDelta = new Vector2(440f, 54f);
            var outl = calloutText.gameObject.AddComponent<Outline>();
            outl.effectColor = new Color(0.08f, 0.06f, 0.04f, 0.96f);
            outl.effectDistance = new Vector2(2f, -2f);
            var sh = calloutText.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.05f, 0.04f, 0.90f);
            sh.effectDistance = new Vector2(2f, -3f);
        }

        static void AddPointerEntry(EventTrigger trig, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> cb)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(cb);
            trig.triggers.Add(entry);
        }

        void LoadThrowerPoseSprites()
        {
            string[] poseNames = { "ready", "windup", "release", "cheer" };
            for (int v = 0; v < 4; v++)
            {
                for (int p = 0; p < 4; p++)
                    playerPoses[v, p] = Resources.Load<Sprite>($"Minigames/BalconyTrash/thrower-{v}-{poseNames[p]}");
            }
        }

        int ResolvePlayerVariantIndex()
        {
            var profile = GameSession.HasInstance ? GameSession.Instance.CurrentSlot?.profile : null;
            if (profile == null) return 0;
            if (profile.gender == GenderId.Female)
                return profile.hairId == GameIds.HAIR_FEMALE_BOB ? 3 : 2;
            return profile.hairId == GameIds.HAIR_MALE_BUZZ ? 1 : 0;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            activeVariantIndex = ResolvePlayerVariantIndex();
            if (workerBubbleBg != null && UiLayeredCharacterAvatar.DefaultBubbleSprite != null)
                workerBubbleBg.sprite = UiLayeredCharacterAvatar.DefaultBubbleSprite;

            playing = false;
            waitingResult = false;
            finishQueued = false;
            bagsThrown = 0;
            bagsScored = 0;
            totalScore = 0;
            comboStreak = 0;
            aimAngle = 44f;
            currentPower = 0.58f;
            powerPingPong = 0.58f;
            chargingPower = false;
            draggingAim = false;
            bagInFlight = false;
            poseOverrideTimer = 0f;
            betweenThrowsTimer = 0f;
            calloutTimer = 0f;
            workerBubbleTimer = 0f;
            impactRingTimer = 0f;
            if (calloutText != null) calloutText.text = "";
            if (workerBubbleGo != null) workerBubbleGo.SetActive(false);

            for (int i = 0; i < TotalBags; i++) bagOutcomes[i] = 0;
            PrepareNextThrow(resetPosition: true);

            shell.ShowIntro(
                "XẠ THỦ BAN CÔNG P.204",
                "• <b>Kéo thả chuột</b> (hoặc <b>[W/S]</b> + giữ thả <b>[Space]</b>) ném gọn <b>6 túi rác</b> vào xe dưới hẻm\n" +
                "• Canh theo <b>lá bay &amp; gió hẻm</b> · Thử bật <b>mái tôn xanh</b> hoặc <b>nắp xe</b> ăn điểm ×2!\n" +
                "• Trúng <b>≥ 3/6 túi</b> nhận <b>+60 Xu</b> và <b>+30 Hồi Tinh thần</b> (chơi được cả khi Overthinking)",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            PrepareNextThrow(resetPosition: false);
            ShowWorkerBubble("Sẵn sàng rồi nè, quăng qua đi con!", 2.4f);
        }

        /// <summary>Hàm phục vụ verifier / chụp ảnh Unity đúng trạng thái giữa pha ngắm ném.</summary>
        public void PrepareShowcaseForTesting()
        {
            if (!IsRunning) return;
            shell?.HideIntro();
            playing = true;
            waitingResult = false;
            bagsThrown = 2;
            bagsScored = 2;
            totalScore = 60;
            comboStreak = 2;
            bagOutcomes[0] = 1;
            bagOutcomes[1] = 1;
            bagInFlight = false;
            betweenThrowsTimer = 0f;
            cartPatrolActive = false;
            cartCenterX = 740f;
            if (cartRect != null) cartRect.anchoredPosition = new Vector2(cartCenterX, CartBaseY);
            windAccelX = -45f;
            aimAngle = 40f;
            currentPower = 0.54f;
            chargingPower = true;
            ApplyThrowerPose(ThrowerPose.Windup);
            ShowWorkerBubble("Canh lá bay, bật mái tôn!", 4f);
            RefreshHudAndPreview();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            shell?.HideIntro();
            bagsThrown = TotalBags;
            bagsScored = TotalBags;
            totalScore = 155;
            FinishTrashGame();
            shell?.ConfirmResultForTesting();
        }

        void PrepareNextThrow(bool resetPosition)
        {
            bagInFlight = false;
            bouncedOffAwning = false;
            bouncedOffLid = false;
            chargingPower = false;
            draggingAim = false;
            bagPos = BalconyThrowOrigin;
            if (bagRect != null)
            {
                bagRect.anchoredPosition = bagPos;
                bagRect.localRotation = Quaternion.identity;
                bagRect.gameObject.SetActive(false); // Bag is held by Thrower Ready/Windup sprite until released!
            }

            // Stage progression across 6 throws
            cartPatrolActive = !resetPosition && bagsThrown >= 4;
            if (resetPosition)
            {
                cartCenterX = 710f;
                windAccelX = 35f;
            }
            else if (bagsThrown < 2)
            {
                cartCenterX = bagsThrown == 0 ? 700f : 770f;
                windAccelX = Random.Range(-55f, 55f);
            }
            else if (bagsThrown < 4)
            {
                cartCenterX = Random.Range(610f, 885f);
                windAccelX = Random.Range(-150f, 150f);
                if (Mathf.Abs(windAccelX) < 40f) windAccelX = windAccelX >= 0f ? 65f : -65f;
            }
            else
            {
                cartCenterX = Random.Range(CartPatrolMinX + 40f, CartPatrolMaxX - 40f);
                cartPatrolDir = Random.value > 0.5f ? 1 : -1;
                windAccelX = Random.Range(-135f, 135f);
                if (bagsThrown == 4)
                    ShowWorkerBubble("Chú đẩy xe đi đây, canh đón đầu nha!", 2.5f);
            }

            if (cartRect != null) cartRect.anchoredPosition = new Vector2(cartCenterX, CartBaseY);
            ApplyThrowerPose(ThrowerPose.Ready);
            RefreshHudAndPreview();
        }

        void OnStagePointerDown(BaseEventData data)
        {
            if (!playing || waitingResult || bagInFlight || betweenThrowsTimer > 0f || finishQueued) return;
            var pe = data as PointerEventData;
            if (pe == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRoot, pe.position, pe.pressEventCamera, out var lp))
            {
                draggingAim = true;
                dragStartLocal = lp;
                lastDragDistance = 0f;
                MinigameAudioController.EnsureInstance()?.PlayClick();
            }
        }

        void OnStagePointerDrag(BaseEventData data)
        {
            if (!draggingAim || !playing || waitingResult || bagInFlight) return;
            var pe = data as PointerEventData;
            if (pe == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(stageRoot, pe.position, pe.pressEventCamera, out var lp))
            {
                Vector2 raw = lp - dragStartLocal;
                lastDragDistance = raw.magnitude;
                if (lastDragDistance < 8f) return;

                // Natural hybrid drag: pull-back (left/down) OR direct forward aim (right/up)
                Vector2 aimVec = raw.x < -6f ? -raw : raw;
                float clampedX = Mathf.Max(12f, aimVec.x);
                aimAngle = Mathf.Clamp(Mathf.Atan2(aimVec.y, clampedX) * Mathf.Rad2Deg, MinAngle, MaxAngle);
                currentPower = Mathf.Clamp(lastDragDistance / 215f, 0.18f, 1.0f);
                RefreshHudAndPreview();
            }
        }

        void OnStagePointerUp(BaseEventData data)
        {
            if (!draggingAim) return;
            draggingAim = false;
            if (lastDragDistance >= 16f && playing && !waitingResult && !bagInFlight && betweenThrowsTimer <= 0f)
                ReleaseThrow();
        }

        void BeginCharge()
        {
            if (!playing || waitingResult || bagInFlight || betweenThrowsTimer > 0f || finishQueued || chargingPower) return;
            chargingPower = true;
            powerPingPong = Mathf.Clamp01(currentPower);
        }

        void ReleaseThrow()
        {
            if (!playing || waitingResult || bagInFlight || betweenThrowsTimer > 0f || finishQueued) return;
            chargingPower = false;
            draggingAim = false;

            float rad = aimAngle * Mathf.Deg2Rad;
            float speed = Mathf.Lerp(MinSpeed, MaxSpeed, currentPower);
            bagPos = BalconyThrowOrigin;
            bagVel = new Vector2(Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed);
            bouncedOffAwning = false;
            bouncedOffLid = false;
            bagInFlight = true;

            if (bagRect != null)
            {
                bagRect.anchoredPosition = bagPos;
                bagRect.localRotation = Quaternion.identity;
                bagRect.gameObject.SetActive(true);
            }

            if (bagsThrown < balconyReserveBags.Length && balconyReserveBags[bagsThrown] != null)
                balconyReserveBags[bagsThrown].enabled = false;

            SetPreviewVisible(false);
            TriggerPoseOverride(ThrowerPose.Release, 0.50f);
            MinigameAudioController.EnsureInstance()?.PlayPop();
        }

        void TriggerPoseOverride(ThrowerPose pose, float duration)
        {
            poseOverride = pose;
            poseOverrideTimer = duration;
            ApplyThrowerPose(pose);
        }

        void ApplyThrowerPose(ThrowerPose pose)
        {
            if (throwerImg == null) return;
            Sprite sp = playerPoses[activeVariantIndex, (int)pose] ?? playerPoses[0, (int)pose];
            if (sp != null) throwerImg.sprite = sp;
        }

        void Update()
        {
            if (!IsRunning) return;

            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            // Animate drifting alley leaves
            UpdateWindLeaves(dt);

            if (cartPunchTimer > 0f && cartRect != null)
            {
                cartPunchTimer = Mathf.Max(0f, cartPunchTimer - dt * 4f);
                float s = 1f + Mathf.Sin(cartPunchTimer * Mathf.PI) * 0.14f;
                cartRect.localScale = new Vector3(s, 1f / Mathf.Sqrt(s), 1f);
            }

            if (impactRingTimer > 0f && impactRingImg != null && impactRingRt != null)
            {
                impactRingTimer = Mathf.Max(0f, impactRingTimer - dt * 2.8f);
                float p = 1f - impactRingTimer;
                impactRingRt.localScale = Vector3.one * (0.7f + p * 1.4f);
                impactRingImg.color = new Color(1f, 0.88f, 0.36f, impactRingTimer * 0.85f);
            }

            if (calloutTimer > 0f && calloutText != null)
            {
                calloutTimer -= dt;
                if (calloutPopTimer > 0f)
                {
                    calloutPopTimer = Mathf.Max(0f, calloutPopTimer - dt * 5f);
                    float sc = 1f + Mathf.Sin(calloutPopTimer * Mathf.PI) * 0.18f;
                    calloutText.rectTransform.localScale = new Vector3(sc, sc, 1f);
                }
                if (calloutTimer <= 0f) calloutText.text = "";
            }

            if (workerBubbleTimer > 0f && workerBubbleGo != null)
            {
                workerBubbleTimer -= dt;
                if (workerBubbleTimer <= 0f) workerBubbleGo.SetActive(false);
            }

            if (poseOverrideTimer > 0f)
            {
                poseOverrideTimer = Mathf.Max(0f, poseOverrideTimer - dt);
                if (poseOverrideTimer <= 0f && !bagInFlight)
                    ApplyThrowerPose((chargingPower || draggingAim) ? ThrowerPose.Windup : ThrowerPose.Ready);
            }

            if (!playing || waitingResult) return;

            // Patrol trash cart cleanly in throws 5–6
            if (cartPatrolActive)
            {
                float speed = bagsThrown >= 5 ? 122f : 95f;
                cartCenterX += cartPatrolDir * speed * dt;
                if (cartCenterX >= CartPatrolMaxX) { cartCenterX = CartPatrolMaxX; cartPatrolDir = -1; }
                else if (cartCenterX <= CartPatrolMinX) { cartCenterX = CartPatrolMinX; cartPatrolDir = 1; }
                if (cartRect != null) cartRect.anchoredPosition = new Vector2(cartCenterX, CartBaseY);
                if (workerRect != null)
                {
                    float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)) * 3.5f;
                    workerRect.anchoredPosition = new Vector2(102f, 2f + bob);
                }
            }
            else if (workerRect != null)
            {
                workerRect.anchoredPosition = new Vector2(102f, 2f);
            }

            SyncWorkerBubbleAnchor();

            if (finishQueued)
            {
                finishDelayTimer -= dt;
                if (finishDelayTimer <= 0f)
                {
                    finishQueued = false;
                    FinishTrashGame();
                }
                return;
            }

            if (betweenThrowsTimer > 0f)
            {
                betweenThrowsTimer -= dt;
                if (betweenThrowsTimer <= 0f)
                    PrepareNextThrow(resetPosition: false);
                return;
            }

            if (!bagInFlight)
            {
                float angleInput = 0f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) angleInput += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) angleInput -= 1f;
                if (!Mathf.Approximately(angleInput, 0f))
                    aimAngle = Mathf.Clamp(aimAngle + angleInput * 56f * dt, MinAngle, MaxAngle);

                if (Input.GetKeyDown(KeyCode.Space))
                    BeginCharge();
                if (chargingPower)
                {
                    powerPingPong += dt * 1.15f;
                    currentPower = 0.16f + Mathf.PingPong(powerPingPong, 1f) * 0.84f;
                }
                if (Input.GetKeyUp(KeyCode.Space) && chargingPower)
                {
                    ReleaseThrow();
                    return;
                }

                if (poseOverrideTimer <= 0f)
                    ApplyThrowerPose((chargingPower || draggingAim) ? ThrowerPose.Windup : ThrowerPose.Ready);

                RefreshHudAndPreview();
            }
            else
            {
                StepProjectilePhysics(dt);
            }
        }

        void UpdateWindLeaves(float dt)
        {
            if (windLeaves == null) return;
            float baseVx = Mathf.Abs(windAccelX) < 12f ? 28f : windAccelX * 1.85f;
            float t = Time.unscaledTime;
            for (int i = 0; i < windLeaves.Length; i++)
            {
                if (windLeaves[i] == null) continue;
                var p = windLeaves[i].anchoredPosition;
                p.x += baseVx * (0.85f + 0.12f * (i % 3)) * dt;
                if (p.x > 1150f) p.x = 340f;
                else if (p.x < 330f) p.x = 1140f;
                p.y = leafBaseY[i] + Mathf.Sin(t * 2.4f + leafPhases[i]) * 12f;
                windLeaves[i].anchoredPosition = p;
                windLeaves[i].localRotation = Quaternion.Euler(0f, 0f, -windAccelX * 0.16f + Mathf.Sin(t * 3f + i) * 18f);
            }
        }

        void StepProjectilePhysics(float dt)
        {
            const int subSteps = 2;
            float subDt = dt / subSteps;

            for (int s = 0; s < subSteps; s++)
            {
                bagVel.x += windAccelX * subDt;
                bagVel.y -= Gravity * subDt;
                bagPos += bagVel * subDt;

                // 1. Check sloped 1st-floor blue awning bounce (Bank Shot!)
                if (bagVel.y < 0f && !bouncedOffAwning)
                {
                    Vector2 ab = AwningPtB - AwningPtA;
                    float sqr = Vector2.Dot(ab, ab);
                    float t = Mathf.Clamp01(Vector2.Dot(bagPos - AwningPtA, ab) / Mathf.Max(1f, sqr));
                    if (t >= 0.06f)
                    {
                        Vector2 closest = AwningPtA + ab * t;
                        if (Vector2.Distance(bagPos, closest) <= 18f && bagPos.y >= closest.y - 6f)
                        {
                            float dotN = Vector2.Dot(bagVel, AwningNormal);
                            if (dotN < 0f)
                            {
                                bagVel = (bagVel - 2f * dotN * AwningNormal) * 0.78f;
                                bagVel.y = Mathf.Max(bagVel.y, 165f);
                                bagVel.x = Mathf.Max(bagVel.x, 125f);
                                bagPos = closest + AwningNormal * 19f;
                                bouncedOffAwning = true;
                                TriggerImpactVisual(closest);
                                shell.TriggerShake(3.5f, 0.10f);
                                MinigameAudioController.EnsureInstance()?.PlayClink();
                                ShowCallout("BẬT MÁI TÔN! ×2", new Color(0.54f, 0.92f, 1f, 1f));
                            }
                        }
                    }
                }

                // 2. Check upright green cart lid backboard
                if (bagVel.x > 0f && !bouncedOffLid)
                {
                    bool hitLidX = bagPos.x >= cartCenterX + 36f && bagPos.x <= cartCenterX + 68f;
                    bool hitLidY = bagPos.y >= CartBaseY + 114f && bagPos.y <= CartBaseY + 188f;
                    if (hitLidX && hitLidY)
                    {
                        bagPos.x = cartCenterX + 35f;
                        bagVel.x = -Mathf.Abs(bagVel.x) * 0.44f;
                        bagVel.y = Mathf.Max(bagVel.y * 0.40f, 35f);
                        bouncedOffLid = true;
                        cartPunchTimer = 0.55f;
                        TriggerImpactVisual(bagPos);
                        MinigameAudioController.EnsureInstance()?.PlayPop();
                    }
                }

                // 3. Check open cart mouth score
                bool falling = bagVel.y < 0f;
                bool inMouthX = bagPos.x >= cartCenterX - 58f && bagPos.x <= cartCenterX + 36f;
                bool inMouthY = bagPos.y >= CartBaseY + 58f && bagPos.y <= CartBaseY + 120f;
                if (falling && inMouthX && inMouthY)
                {
                    ResolveBagOutcome(scored: true);
                    return;
                }

                // 4. Alley miss bounds
                if (bagPos.y <= AlleyGroundY || bagPos.x > StageW + 40f || bagPos.x < -40f)
                {
                    ResolveBagOutcome(scored: false);
                    return;
                }
            }

            if (bagRect != null)
            {
                bagRect.anchoredPosition = bagPos;
                bagRect.Rotate(0f, 0f, -380f * dt);
            }
        }

        void TriggerImpactVisual(Vector2 pos)
        {
            if (impactRingRt == null || impactRingImg == null) return;
            impactRingRt.anchoredPosition = pos;
            impactRingTimer = 1f;
        }

        void ResolveBagOutcome(bool scored)
        {
            bagInFlight = false;
            int idx = Mathf.Clamp(bagsThrown, 0, TotalBags - 1);
            bagsThrown++;

            if (scored)
            {
                bagsScored++;
                comboStreak++;
                bagOutcomes[idx] = 1;
                cartPunchTimer = 1f;
                if (bagRect != null) bagRect.gameObject.SetActive(false);

                int pts = bouncedOffAwning ? 50 : (bouncedOffLid ? 35 : 25);
                if (comboStreak > 1) pts += (comboStreak - 1) * 10;
                totalScore += pts;

                TriggerImpactVisual(new Vector2(cartCenterX - 10f, CartBaseY + 114f));
                TriggerPoseOverride(ThrowerPose.Cheer, 0.90f);
                MinigameAudioController.EnsureInstance()?.PlaySuccess();

                string label = bouncedOffAwning
                    ? $"BANK SHOT ×2! +{pts}"
                    : (bouncedOffLid
                        ? $"BẬT NẮP! +{pts}"
                        : (comboStreak >= 2 ? $"COMBO ×{comboStreak}! +{pts}" : $"SWISH! +{pts}"));
                Color col = bouncedOffAwning
                    ? new Color(0.50f, 0.94f, 1f, 1f)
                    : new Color(0.46f, 0.98f, 0.54f, 1f);
                ShowCallout(label, col);

                string line = bouncedOffAwning
                    ? BankHitLines[Random.Range(0, BankHitLines.Length)]
                    : HitLines[Random.Range(0, HitLines.Length)];
                ShowWorkerBubble(line, 1.8f);
            }
            else
            {
                comboStreak = 0;
                bagOutcomes[idx] = -1;
                if (bagRect != null) bagRect.gameObject.SetActive(false);
                shell.TriggerShake(5f, 0.16f);
                MinigameAudioController.EnsureInstance()?.PlayFail();
                ShowCallout("TRƯỢT RỒI!", new Color(1f, 0.48f, 0.38f, 1f));
                ShowWorkerBubble(MissLines[Random.Range(0, MissLines.Length)], 1.8f);
            }

            RefreshHudAndPreview();
            SetPreviewVisible(false);

            if (bagsThrown >= TotalBags)
            {
                finishQueued = true;
                finishDelayTimer = 0.65f;
                return;
            }

            betweenThrowsTimer = 0.55f;
        }

        void FinishTrashGame()
        {
            playing = false;
            waitingResult = true;
            SetPreviewVisible(false);
            if (miniAimGroup != null) miniAimGroup.SetActive(false);

            var q = ActiveQuest;
            bool won = bagsScored >= RequiredHits;

            if (won)
            {
                string rank = (bagsScored >= 5 || totalScore >= 130)
                    ? "RANK S"
                    : ((bagsScored >= 4 || totalScore >= 85) ? "RANK A" : "RANK B");
                Color rCol = rank == "RANK S"
                    ? new Color(0.86f, 0.52f, 0.06f, 1f)
                    : new Color(0.18f, 0.56f, 0.30f, 1f);
                int bonusCoins = rank == "RANK S" ? 30 : (rank == "RANK A" ? 15 : 0);

                pendingResult = MinigameResult.Success(q.questId,
                    $"Xạ Thủ Ban Công P.204: vào {bagsScored}/{TotalBags} túi ({totalScore} điểm)!",
                    bonusCoins: bonusCoins);

                shell.ShowResult(rank, rCol, "BAN CÔNG SẠCH BÓNG · ĐỈNH XẠ THỦ!",
                    $"Trúng xe rác: <b>{bagsScored}/{TotalBags} túi</b> · Điểm kỹ thuật: <b>{totalScore}</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b> · <b>+{q.rewardSanity:0} Hồi Tinh thần!</b>",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, $"Mới ném trúng {bagsScored}/{TotalBags} túi rác (cần ≥ {RequiredHits}).");
                shell.ShowResult("CHƯA ĐẠT", new Color(0.56f, 0.30f, 0.24f, 1f), "RÁC VƯƠNG VÃI NGOÀI HẺM!",
                    $"Trúng <b>{bagsScored}/{TotalBags}</b> túi (cần tối thiểu <b>{RequiredHits}</b>).\nCanh theo hướng lá bay và mái tôn rồi ném lại nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void RefreshHudAndPreview()
        {
            for (int i = 0; i < TotalBags; i++)
            {
                if (bagStatusDots[i] == null) continue;
                bagStatusDots[i].color = bagOutcomes[i] > 0
                    ? new Color(0.32f, 0.90f, 0.44f, 1f)
                    : (bagOutcomes[i] < 0
                        ? new Color(0.88f, 0.34f, 0.30f, 1f)
                        : (i == bagsThrown ? new Color(1f, 0.86f, 0.36f, 1f) : new Color(0.34f, 0.32f, 0.28f, 0.85f)));
            }

            if (scoreComboText != null)
                scoreComboText.text = comboStreak >= 2
                    ? $"{bagsScored}/{RequiredHits} · ×{comboStreak} · {totalScore}đ"
                    : $"{bagsScored}/{RequiredHits} · {totalScore}đ";

            if (windCompassText != null)
            {
                if (Mathf.Abs(windAccelX) < 12f)
                {
                    windCompassText.text = "Gió: Lặng";
                    windCompassText.color = new Color(0.84f, 0.96f, 0.86f, 1f);
                }
                else if (windAccelX > 0f)
                {
                    windCompassText.text = $"Gió → {windAccelX / 25f:0.0}";
                    windCompassText.color = new Color(0.66f, 0.95f, 1f, 1f);
                }
                else
                {
                    windCompassText.text = $"Gió ← {-windAccelX / 25f:0.0}";
                    windCompassText.color = new Color(1f, 0.82f, 0.56f, 1f);
                }
            }

            if (miniAimGroup != null)
                miniAimGroup.SetActive(playing && !bagInFlight && betweenThrowsTimer <= 0f && !finishQueued);

            if (miniAimText != null)
                miniAimText.text = $"{aimAngle:0}° · {currentPower * 100f:0}%";
            if (miniPowerFill != null)
            {
                miniPowerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(currentPower), 1f);
                miniPowerFill.color = Color.Lerp(new Color(0.32f, 0.86f, 0.44f, 1f), new Color(0.98f, 0.40f, 0.22f, 1f), currentPower);
            }

            if (!playing || bagInFlight || betweenThrowsTimer > 0f || finishQueued)
            {
                SetPreviewVisible(false);
                return;
            }

            SetPreviewVisible(true);
            float rad = aimAngle * Mathf.Deg2Rad;
            float speed = Mathf.Lerp(MinSpeed, MaxSpeed, currentPower);
            Vector2 v0 = new Vector2(Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed);
            float totalEstTime = (v0.y + Mathf.Sqrt(Mathf.Max(1f, v0.y * v0.y + 2f * Gravity * (BalconyThrowOrigin.y - AlleyGroundY)))) / Gravity;
            float previewSpan = totalEstTime * 0.55f;

            for (int i = 0; i < previewDots.Length; i++)
            {
                float t = ((i + 1) / (float)previewDots.Length) * previewSpan;
                float px = BalconyThrowOrigin.x + v0.x * t + 0.25f * windAccelX * t * t;
                float py = BalconyThrowOrigin.y + v0.y * t - 0.5f * Gravity * t * t;
                previewDots[i].anchoredPosition = new Vector2(px, py);
                previewDots[i].gameObject.SetActive(py >= AlleyGroundY && px < StageW - 20f);
            }
        }

        void SetPreviewVisible(bool visible)
        {
            if (previewDots == null) return;
            for (int i = 0; i < previewDots.Length; i++)
                if (previewDots[i] != null) previewDots[i].gameObject.SetActive(visible);
        }

        void ShowCallout(string msg, Color col)
        {
            if (calloutText == null) return;
            calloutText.text = msg;
            calloutText.color = col;
            calloutTimer = 1.15f;
            calloutPopTimer = 1f;
        }

        void ShowWorkerBubble(string msg, float duration)
        {
            if (workerBubbleGo == null || workerBubbleTxt == null) return;
            workerBubbleTxt.text = msg;
            workerBubbleTimer = duration;
            workerBubbleGo.SetActive(true);
            SyncWorkerBubbleAnchor();
        }

        void SyncWorkerBubbleAnchor()
        {
            if (workerBubbleRt == null || !workerBubbleGo.activeSelf) return;
            float bx = Mathf.Clamp(cartCenterX + 94f, 460f, StageW - 138f);
            workerBubbleRt.anchoredPosition = new Vector2(bx, CartBaseY + 170f);
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            finishQueued = false;
            bagInFlight = false;
            chargingPower = false;
            draggingAim = false;
            SetPreviewVisible(false);
            if (workerBubbleGo != null) workerBubbleGo.SetActive(false);
            for (int i = 0; i < balconyReserveBags.Length; i++)
                if (balconyReserveBags[i] != null) balconyReserveBags[i].enabled = true;
            if (shell != null) shell.HideAll();
        }
    }
}
