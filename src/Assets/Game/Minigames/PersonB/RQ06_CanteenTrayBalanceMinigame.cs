using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-06: Bưng khay cơm Căn-tin (Top-down delivery).
    /// Carry rice trays from the Canteen counter to exact highlighted customer tables within 40 seconds
    /// while dodging 3 patrolling student NPCs across the aisles.
    /// </summary>
    public sealed class RQ06_CanteenTrayBalanceMinigame : MinigameBase
    {
        const float DurationSeconds = 40f;
        const float PlayerSpeed = 240f;
        const float HitRadius = 46f;
        const float DeliverRadius = 74f;
        const int RequiredDeliveries = 2;
        const int MaxHits = 3;

        sealed class TableSlot
        {
            public int index;
            public string label;
            public Vector2 pos;
            public Image highlightRing;
            public Image badgeBg;
            public TextMeshProUGUI tagTxt;
            public UiLayeredCharacterAvatar customerAvatar;
        }

        sealed class MovingNpc
        {
            public UiLayeredCharacterAvatar avatar;
            public RectTransform rt;
            public Vector2 pointA;
            public Vector2 pointB;
            public Vector2 pos;
            public float speed;
            public bool toB;
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        UiLayeredCharacterAvatar playerAvatar;
        UiLayeredCharacterAvatar cookAvatar;
        RectTransform playerRt;
        Image heldTrayImage;
        Image counterTrayImage;
        RectTransform counterTrayRt;
        Image counterHighlightRing;
        Image feedbackPillBg;

        TextMeshProUGUI timerText;
        TextMeshProUGUI orderText;
        TextMeshProUGUI hitsText;
        TextMeshProUGUI feedbackText;

        readonly List<TableSlot> tables = new List<TableSlot>(4);
        readonly List<MovingNpc> movingNpcs = new List<MovingNpc>(3);

        static readonly Vector2 CounterSpot = new Vector2(-118f, -66f);
        static readonly Vector2 PlayerStartSpot = new Vector2(-38f, -66f);
        static readonly Vector2 CounterTraySurfacePos = new Vector2(-164f, -38f);
        static readonly Vector2[] TablePositions =
        {
            new Vector2(128f, -14f),
            new Vector2(316f, -14f),
            new Vector2(128f, -154f),
            new Vector2(316f, -154f)
        };

        Vector2 playerPos;
        int activeTargetTable;
        int deliveriesCompleted;
        int bumpHits;
        bool carryingTray;
        float remainingTime;
        float invulnTimer;
        bool playing;
        bool waitingResult;

        public float CurrentAngleDegrees => carryingTray ? Mathf.Sin(Time.unscaledTime * 8f) * 6f : 0f;
        public int DeliveredOrders => deliveriesCompleted;
        public int BumpHits => bumpHits;
        public bool HasVisiblePeople
        {
            get
            {
                if (playerAvatar == null || cookAvatar == null || tables.Count < 4 || movingNpcs.Count < 3) return false;
                if (appearanceCatalog != null && (!playerAvatar.HasValidSprites || !cookAvatar.HasValidSprites)) return false;
                return true;
            }
        }

        static Sprite LoadCanteenBackdropSprite()
        {
            var sp = Resources.Load<Sprite>("Minigames/Canteen/canteen-stage-bg");
            if (sp != null) return sp;
            var tex = Resources.Load<Texture2D>("Minigames/Canteen/canteen-stage-bg");
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
        }

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite riceTraySp,
            CharacterAppearanceCatalog catalog = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;

            Sprite canteenBgSp = LoadCanteenBackdropSprite();

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ06_CanteenTrayBalance",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                canteenBgSp, new Vector2(880f, 495f));
            if (shell.StageBackground != null)
            {
                shell.StageBackground.color = canteenBgSp != null ? Color.white : new Color(0.84f, 0.77f, 0.65f, 1f);
                shell.StageBackground.preserveAspect = false;
            }
            shell.SetHeader("Q6 · BƯNG KHAY CƠM CĂN-TIN TỚI ĐÚNG BÀN KHÁCH",
                "Dùng [WASD / Mũi tên] bưng cơm từ quầy tới bàn phát sáng, né sinh viên đi lại (đủ 2 lượt trước 40s)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Top sleek dark-wood HUD strip
            var topStrip = UiFactory.CreatePanel("CanteenHeaderStrip", stage, new Color(0.18f, 0.12f, 0.08f, 0.90f), null, false);
            topStrip.rectTransform.anchorMin = new Vector2(0f, 0.90f);
            topStrip.rectTransform.anchorMax = Vector2.one;
            topStrip.rectTransform.offsetMin = Vector2.zero;
            topStrip.rectTransform.offsetMax = Vector2.zero;

            var topLine = UiFactory.CreatePanel("HudLine", topStrip.transform, new Color(0.84f, 0.64f, 0.30f, 0.65f), null, false);
            topLine.rectTransform.anchorMin = new Vector2(0f, 0f);
            topLine.rectTransform.anchorMax = new Vector2(1f, 0.05f);
            topLine.rectTransform.offsetMin = Vector2.zero;
            topLine.rectTransform.offsetMax = Vector2.zero;

            timerText = UiFactory.CreateText("TimerText", topStrip.transform, "Còn 40.0s",
                displayBold, 14.5f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            timerText.rectTransform.anchorMin = new Vector2(0.025f, 0f);
            timerText.rectTransform.anchorMax = new Vector2(0.24f, 1f);
            timerText.rectTransform.offsetMin = Vector2.zero;
            timerText.rectTransform.offsetMax = Vector2.zero;

            orderText = UiFactory.CreateText("OrderText", topStrip.transform, "Đơn 1/2: Giao tới Bàn 1",
                bodyBold, 14f, new Color(0.56f, 0.98f, 0.68f, 1f), TextAlignmentOptions.Center);
            orderText.rectTransform.anchorMin = new Vector2(0.24f, 0f);
            orderText.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            orderText.rectTransform.offsetMin = Vector2.zero;
            orderText.rectTransform.offsetMax = Vector2.zero;

            hitsText = UiFactory.CreateText("HitsText", topStrip.transform, "Va chạm: 0/3",
                bodyBold, 13.5f, Color.white, TextAlignmentOptions.MidlineRight);
            hitsText.rectTransform.anchorMin = new Vector2(0.76f, 0f);
            hitsText.rectTransform.anchorMax = new Vector2(0.975f, 1f);
            hitsText.rectTransform.offsetMin = Vector2.zero;
            hitsText.rectTransform.offsetMax = Vector2.zero;

            // Left Service Counter Staff & Pickup Zone Marker (aligned over illustrated curved counter)
            cookAvatar = UiLayeredCharacterAvatar.Create(stage, "CanteenCookAvatar", new Vector2(68f, 76f));
            var cRt = cookAvatar.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(-262f, -22f);

            counterHighlightRing = UiFactory.CreatePanel("CounterPickupRing", stage, new Color(1f, 0.84f, 0.24f, 0f), roundedSp, false);
            counterHighlightRing.rectTransform.anchorMin = counterHighlightRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            counterHighlightRing.rectTransform.anchoredPosition = CounterSpot;
            counterHighlightRing.rectTransform.sizeDelta = new Vector2(96f, 52f);

            // Waiting rice tray resting right on the curved canteen counter top until the player walks up to pick it up
            counterTrayImage = new GameObject("CounterWaitingTray", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            counterTrayImage.transform.SetParent(stage, false);
            counterTrayImage.sprite = riceTraySp;
            counterTrayImage.preserveAspect = true;
            counterTrayImage.raycastTarget = false;
            counterTrayImage.color = riceTraySp != null ? Color.white : new Color(0.95f, 0.78f, 0.36f, 1f);
            counterTrayRt = counterTrayImage.rectTransform;
            counterTrayRt.anchorMin = counterTrayRt.anchorMax = new Vector2(0.5f, 0.5f);
            counterTrayRt.anchoredPosition = CounterTraySurfacePos;
            counterTrayRt.sizeDelta = new Vector2(58f, 42f);

            var counterBadge = UiFactory.CreatePanel("CounterBadge", stage, new Color(0.24f, 0.14f, 0.08f, 0.86f), roundedSp, false);
            counterBadge.rectTransform.anchorMin = counterBadge.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            counterBadge.rectTransform.anchoredPosition = new Vector2(-208f, -72f);
            counterBadge.rectTransform.sizeDelta = new Vector2(118f, 24f);

            var counterLbl = UiFactory.CreateText("CounterLbl", counterBadge.transform, "QUẦY NHẬN CƠM",
                bodyBold, 11f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(counterLbl.rectTransform, 4f, 1f, 4f, 1f);

            // 4 Customer Tables aligned over the 4 illustrated wooden/sage-green tables on the right half
            tables.Clear();
            string[] customerNames = { "Minh", "Hoa", "Khoa", "Trang" };
            for (int i = 0; i < 4; i++)
            {
                Vector2 tPos = TablePositions[i];

                var ring = UiFactory.CreatePanel($"TableHighlight_{i}", stage, new Color(0.28f, 0.88f, 0.44f, 0f), roundedSp, false);
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ring.rectTransform.anchoredPosition = tPos + new Vector2(0f, -4f);
                ring.rectTransform.sizeDelta = new Vector2(158f, 96f);

                var custAv = UiLayeredCharacterAvatar.Create(stage, $"CustomerAvatar_{i}", new Vector2(60f, 68f));
                var custRt = custAv.GetComponent<RectTransform>();
                custRt.anchorMin = custRt.anchorMax = new Vector2(0.5f, 0.5f);
                custRt.anchoredPosition = tPos + new Vector2(-18f, 2f);

                var badgeBg = UiFactory.CreatePanel($"TableBadge_{i}", stage, new Color(0.22f, 0.14f, 0.08f, 0.84f), roundedSp, false);
                badgeBg.rectTransform.anchorMin = badgeBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                badgeBg.rectTransform.anchoredPosition = tPos + new Vector2(4f, 64f);
                badgeBg.rectTransform.sizeDelta = new Vector2(106f, 24f);

                var lbl = UiFactory.CreateText("TblTag", badgeBg.transform, $"Bàn {i + 1} · {customerNames[i]}",
                    bodyBold, 11.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(lbl.rectTransform, 4f, 1f, 4f, 1f);

                tables.Add(new TableSlot
                {
                    index = i,
                    label = $"Bàn {i + 1} ({customerNames[i]})",
                    pos = tPos,
                    highlightRing = ring,
                    badgeBg = badgeBg,
                    tagTxt = lbl,
                    customerAvatar = custAv
                });
            }

            // 3 Moving Patrolling Canteen NPCs along the open cream tiled aisles (well clear of start & counter)
            movingNpcs.Clear();
            CreateMovingNpc("CanteenNpcA", new Vector2(18f, -172f), new Vector2(18f, 16f), 112f);
            CreateMovingNpc("CanteenNpcB", new Vector2(222f, 18f), new Vector2(222f, -175f), 124f);
            CreateMovingNpc("CanteenNpcC", new Vector2(260f, -84f), new Vector2(40f, -84f), 130f);

            // Movable Player Avatar (uses player's chosen character profile!) + Visible Carried Rice Tray
            playerAvatar = UiLayeredCharacterAvatar.Create(stage, "DeliveryPlayerAvatar", new Vector2(74f, 84f));
            playerRt = playerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.anchoredPosition = PlayerStartSpot;

            heldTrayImage = new GameObject("CarriedRiceTray", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            heldTrayImage.transform.SetParent(playerRt, false);
            heldTrayImage.sprite = riceTraySp;
            heldTrayImage.preserveAspect = true;
            heldTrayImage.color = riceTraySp != null ? Color.white : new Color(0.95f, 0.78f, 0.36f, 1f);
            heldTrayImage.rectTransform.anchorMin = heldTrayImage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            heldTrayImage.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            heldTrayImage.rectTransform.sizeDelta = new Vector2(54f, 38f);

            feedbackPillBg = UiFactory.CreatePanel("DeliveryFeedbackPill", stage, new Color(0.14f, 0.10f, 0.07f, 0.80f), roundedSp, false);
            feedbackPillBg.rectTransform.anchorMin = new Vector2(0.16f, 0.015f);
            feedbackPillBg.rectTransform.anchorMax = new Vector2(0.84f, 0.085f);
            feedbackPillBg.rectTransform.offsetMin = Vector2.zero;
            feedbackPillBg.rectTransform.offsetMax = Vector2.zero;
            feedbackPillBg.gameObject.SetActive(false);

            feedbackText = UiFactory.CreateText("DeliveryFeedback", feedbackPillBg.transform, "",
                bodyBold, 13f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(feedbackText.rectTransform, 10f, 2f, 10f, 2f);
        }

        void CreateMovingNpc(string name, Vector2 ptA, Vector2 ptB, float speed)
        {
            var av = UiLayeredCharacterAvatar.Create(shell.StageViewport, name, new Vector2(68f, 76f));
            var rt = av.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = ptA;

            movingNpcs.Add(new MovingNpc
            {
                avatar = av,
                rt = rt,
                pointA = ptA,
                pointB = ptB,
                pos = ptA,
                speed = speed,
                toB = true
            });
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            deliveriesCompleted = RequiredDeliveries;
            carryingTray = false;
            FinishMinigame(won: true);
            shell?.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SyncCanteenPeople();

            playerPos = PlayerStartSpot;
            if (playerRt != null) playerRt.anchoredPosition = playerPos;
            deliveriesCompleted = 0;
            bumpHits = 0;
            carryingTray = false;
            remainingTime = DurationSeconds;
            invulnTimer = 0f;
            activeTargetTable = Random.Range(0, tables.Count);
            playing = false;
            waitingResult = false;
            if (feedbackText != null)
                feedbackText.text = $"Lại Quầy nhận phần cơm đang chờ để bưng tới {tables[activeTargetTable].label}!";
            RefreshDeliveryUi();

            shell.ShowIntro(
                "BƯNG KHAY CƠM CĂN-TIN KHTN",
                "• Dùng <b>[WASD / Phím mũi tên]</b> lại <b>Quầy Căn-tin</b> lấy phần cơm đang đặt trên quầy rồi bưng tới đúng <b>Bàn khách phát sáng</b>.\n" +
                "• Giao xong bàn 1, quay lại quầy lấy phần cơm thứ 2. Né 3 bạn sinh viên đang đi lại kẻo đổ cơm!\n" +
                "• Giao đủ <b>2 đơn trong 40s</b> nhận <b>+70 Xu</b> & <b>+20 Thể lực</b> (không va lần nào thưởng thêm +15 Xu).",
                BeginPlay);
        }

        void SyncCanteenPeople()
        {
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            playerAvatar?.SetFacing(2, false, 0);

            cookAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Cô Căn-tin",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_BOB,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN_WHITE
            }, appearanceCatalog);
            cookAvatar?.SetFacing(2, false, 0);

            string[] outfits = { GameIds.OUTFIT_KHTN, GameIds.OUTFIT_RED_POLO, GameIds.OUTFIT_FIT_CNTT, GameIds.OUTFIT_BIO_POLO };
            for (int i = 0; i < tables.Count; i++)
            {
                tables[i].customerAvatar?.ApplyProfile(new PlayerProfile
                {
                    playerName = tables[i].label,
                    gender = i % 2 == 1 ? GenderId.Female : GenderId.Male,
                    hairId = i % 2 == 1 ? GameIds.HAIR_FEMALE_LONG : GameIds.HAIR_MALE_SOFT,
                    eyeId = i == 2 ? GameIds.EYE_GLASSES : GameIds.EYE_ROUND,
                    skinId = i % 2 == 0 ? GameIds.SKIN_LIGHT : GameIds.SKIN_TAN,
                    outfitId = outfits[i % outfits.Length]
                }, appearanceCatalog);
                tables[i].customerAvatar?.SetFacing(0, false, 0);
                tables[i].customerAvatar?.SetSeated(true);
            }

            for (int i = 0; i < movingNpcs.Count; i++)
            {
                var n = movingNpcs[i];
                n.pos = n.pointA;
                n.toB = true;
                n.rt.anchoredPosition = n.pos;
                n.avatar?.ApplyProfile(new PlayerProfile
                {
                    playerName = $"Npc_{i}",
                    gender = i == 1 ? GenderId.Female : GenderId.Male,
                    hairId = i == 1 ? GameIds.HAIR_FEMALE_BOB : GameIds.HAIR_MALE_BUZZ,
                    eyeId = GameIds.EYE_ROUND,
                    skinId = i == 2 ? GameIds.SKIN_TAN : GameIds.SKIN_LIGHT,
                    outfitId = outfits[(i + 1) % outfits.Length]
                }, appearanceCatalog);
            }
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
            RefreshDeliveryUi();
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }
            if (!playing || waitingResult) return;

            float dt = Time.unscaledDeltaTime;
            remainingTime = Mathf.Max(0f, remainingTime - dt);
            if (invulnTimer > 0f) invulnTimer = Mathf.Max(0f, invulnTimer - dt);

            // Player WASD / Arrows movement
            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                playerPos += move * PlayerSpeed * dt;
                playerPos.x = Mathf.Clamp(playerPos.x, -340f, 395f);
                playerPos.y = Mathf.Clamp(playerPos.y, -195f, 45f);
                if (playerRt != null) playerRt.anchoredPosition = playerPos;

                if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                    playerAvatar?.SetFacing(2, move.x < 0f, playerAvatar.CurrentFacing);
                else
                    playerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false, 0);
                playerAvatar?.TickWalk(dt, 9.5f);
            }
            else
            {
                playerAvatar?.ResetIdle();
            }

            // Patrol 3 Canteen NPCs & test collision
            for (int i = 0; i < movingNpcs.Count; i++)
            {
                var npc = movingNpcs[i];
                Vector2 target = npc.toB ? npc.pointB : npc.pointA;
                Vector2 delta = target - npc.pos;
                if (delta.magnitude <= 6f)
                {
                    npc.toB = !npc.toB;
                }
                else
                {
                    npc.pos = Vector2.MoveTowards(npc.pos, target, npc.speed * dt);
                    npc.rt.anchoredPosition = npc.pos;
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        npc.avatar?.SetFacing(2, delta.x < 0f, 0);
                    else
                        npc.avatar?.SetFacing(delta.y > 0f ? 1 : 0, false, 0);
                    npc.avatar?.TickWalk(dt, 8.5f);
                }

                if (invulnTimer <= 0f && Vector2.Distance(playerPos, npc.pos) <= HitRadius)
                {
                    invulnTimer = 1.0f;
                    bumpHits++;
                    Vector2 push = (playerPos - npc.pos).normalized;
                    if (push.sqrMagnitude < 0.01f) push = Vector2.left;
                    playerPos += push * 26f;
                    playerPos.x = Mathf.Clamp(playerPos.x, -340f, 395f);
                    playerPos.y = Mathf.Clamp(playerPos.y, -195f, 45f);
                    if (playerRt != null) playerRt.anchoredPosition = playerPos;

                    shell.TriggerShake(8f, 0.22f);
                    npc.avatar?.ShowSpeechTag("Á xin lỗi!", uiBodyBold, new Color(0.68f, 0.24f, 0.16f, 0.92f), 1.2f);
                    if (feedbackText != null)
                        feedbackText.text = $"Va trúng bạn đi qua! ({bumpHits}/{MaxHits} lần — cẩn thận đổ khay!)";

                    if (bumpHits >= MaxHits)
                    {
                        FinishMinigame(won: false);
                        return;
                    }
                }
            }

            // Counter pickup & Table dropoff
            if (!carryingTray && Vector2.Distance(playerPos, CounterSpot) <= DeliverRadius)
            {
                carryingTray = true;
                if (feedbackText != null)
                    feedbackText.text = $"Đã nhận khay mới! Bưng tới {tables[activeTargetTable].label}.";
            }
            else if (carryingTray && Vector2.Distance(playerPos, tables[activeTargetTable].pos) <= DeliverRadius)
            {
                carryingTray = false;
                deliveriesCompleted++;
                tables[activeTargetTable].customerAvatar?.ShowSpeechTag("Cảm ơn bồ!", uiBodyBold, new Color(0.16f, 0.50f, 0.28f, 0.94f), 1.5f);

                if (deliveriesCompleted >= RequiredDeliveries)
                {
                    FinishMinigame(won: true);
                    return;
                }

                activeTargetTable = (activeTargetTable + Random.Range(1, tables.Count)) % tables.Count;
                if (feedbackText != null)
                    feedbackText.text = $"Xong đơn 1! Quay lại Quầy Căn-tin nhận khay giao {tables[activeTargetTable].label}!";
            }

            RefreshDeliveryUi();
            if (remainingTime <= 0f)
                FinishMinigame(won: false);
        }

        void RefreshDeliveryUi()
        {
            if (heldTrayImage != null)
            {
                heldTrayImage.gameObject.SetActive(carryingTray);
                heldTrayImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, CurrentAngleDegrees);
            }

            if (counterTrayImage != null)
            {
                bool showOnCounter = !carryingTray && deliveriesCompleted < RequiredDeliveries;
                counterTrayImage.gameObject.SetActive(showOnCounter);
                if (showOnCounter && counterTrayRt != null)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 5f) * 2.5f;
                    counterTrayRt.anchoredPosition = CounterTraySurfacePos + new Vector2(0f, bob);
                }
            }

            if (timerText != null)
                timerText.text = $"Còn {remainingTime:0.0}s";
            if (orderText != null)
            {
                orderText.text = carryingTray
                    ? $"Đơn {deliveriesCompleted + 1}/{RequiredDeliveries}: Bưng tới {tables[activeTargetTable].label}"
                    : $"Đơn {deliveriesCompleted + 1}/{RequiredDeliveries}: Lại Quầy lấy phần cơm cho {tables[activeTargetTable].label}!";
            }
            if (hitsText != null)
                hitsText.text = $"Va chạm: {bumpHits}/{MaxHits}";

            for (int i = 0; i < tables.Count; i++)
            {
                bool isTarget = carryingTray && i == activeTargetTable;
                tables[i].highlightRing.color = isTarget
                    ? new Color(0.28f, 0.88f, 0.44f, 0.34f + 0.14f * Mathf.Sin(Time.unscaledTime * 6f))
                    : new Color(0.28f, 0.88f, 0.44f, 0f);
                if (tables[i].badgeBg != null)
                {
                    tables[i].badgeBg.color = isTarget
                        ? new Color(0.14f, 0.48f, 0.24f, 0.96f)
                        : new Color(0.22f, 0.14f, 0.08f, 0.80f);
                }
            }

            if (counterHighlightRing != null)
            {
                counterHighlightRing.color = !carryingTray
                    ? new Color(1f, 0.82f, 0.24f, 0.34f + 0.16f * Mathf.Sin(Time.unscaledTime * 6f))
                    : new Color(1f, 0.82f, 0.24f, 0f);
            }

            if (feedbackPillBg != null && feedbackText != null)
                feedbackPillBg.gameObject.SetActive(!string.IsNullOrEmpty(feedbackText.text));
        }

        void FinishMinigame(bool won)
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;

            if (won)
            {
                int bonusCoins = bumpHits == 0 ? 15 : 0;
                string rank = bumpHits == 0 ? "RANK S" : (bumpHits == 1 ? "RANK A" : "RANK B");
                Color col = bumpHits == 0 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId,
                    $"Giao xong {RequiredDeliveries} khay cơm đúng bàn (va chạm {bumpHits}/{MaxHits})!",
                    bonusCoins: bonusCoins);
                shell.ShowResult(rank, col, "GIAO KHAY CƠM THÀNH CÔNG!",
                    $"Đủ <b>{RequiredDeliveries} đơn</b> với <b>{bumpHits} lần va chạm</b>, còn <b>{remainingTime:0.1}s</b>.\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardStamina} Thể lực</b>" +
                    (bonusCoins > 0 ? " + <b>15 Xu khéo léo</b>" : ""),
                    () => CompleteMinigame(result));
            }
            else
            {
                string reason = bumpHits >= MaxHits ? "Đụng trúng đám đông làm đổ cơm mất rồi!" : "Hết giờ giao cơm căn-tin!";
                var result = MinigameResult.Failure(q.questId, reason);
                shell.ShowResult("ĐỔ KHAY!", new Color(0.58f, 0.24f, 0.20f, 1f), "CHƯA GIAO XONG KHAY CƠM!",
                    $"{reason}\nCanh nhịp đi qua hành lang rồi giao lại nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            if (shell != null) shell.HideAll();
        }
    }
}
