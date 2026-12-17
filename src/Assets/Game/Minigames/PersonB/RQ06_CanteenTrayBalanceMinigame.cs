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

        TextMeshProUGUI timerText;
        TextMeshProUGUI orderText;
        TextMeshProUGUI hitsText;
        TextMeshProUGUI feedbackText;

        readonly List<TableSlot> tables = new List<TableSlot>(4);
        readonly List<MovingNpc> movingNpcs = new List<MovingNpc>(3);

        static readonly Vector2 CounterSpot = new Vector2(-280f, -15f);
        static readonly Vector2[] TablePositions =
        {
            new Vector2(130f, 105f),
            new Vector2(320f, 105f),
            new Vector2(130f, -120f),
            new Vector2(320f, -120f)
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

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite riceTraySp,
            CharacterAppearanceCatalog catalog = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ06_CanteenTrayBalance",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.84f, 0.77f, 0.65f, 1f);
            shell.SetHeader("Q6 · BƯNG KHAY CƠM CĂN-TIN TỚI ĐÚNG BÀN KHÁCH",
                "Dùng [WASD / Mũi tên] bưng cơm từ quầy tới bàn phát sáng, né sinh viên đi lại (đủ 2 lượt trước 40s)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Tiled canteen floor bands
            var topStrip = UiFactory.CreatePanel("CanteenHeaderStrip", stage, new Color(0.18f, 0.13f, 0.09f, 0.92f), null, false);
            topStrip.rectTransform.anchorMin = new Vector2(0f, 0.88f);
            topStrip.rectTransform.anchorMax = Vector2.one;
            topStrip.rectTransform.offsetMin = Vector2.zero;
            topStrip.rectTransform.offsetMax = Vector2.zero;

            timerText = UiFactory.CreateText("TimerText", topStrip.transform, "Còn 40.0s",
                displayBold, 15f, UiTheme.BannerGold, TextAlignmentOptions.Left, FontStyles.Bold);
            timerText.rectTransform.anchorMin = new Vector2(0.02f, 0f);
            timerText.rectTransform.anchorMax = new Vector2(0.22f, 1f);
            timerText.rectTransform.offsetMin = Vector2.zero;
            timerText.rectTransform.offsetMax = Vector2.zero;

            orderText = UiFactory.CreateText("OrderText", topStrip.transform, "Đơn 1/2: Giao tới Bàn 1",
                bodyBold, 14.5f, new Color(0.56f, 0.98f, 0.68f, 1f), TextAlignmentOptions.Center);
            orderText.rectTransform.anchorMin = new Vector2(0.22f, 0f);
            orderText.rectTransform.anchorMax = new Vector2(0.76f, 1f);
            orderText.rectTransform.offsetMin = Vector2.zero;
            orderText.rectTransform.offsetMax = Vector2.zero;

            hitsText = UiFactory.CreateText("HitsText", topStrip.transform, "Va chạm: 0/3",
                bodyBold, 14f, Color.white, TextAlignmentOptions.Right);
            hitsText.rectTransform.anchorMin = new Vector2(0.77f, 0f);
            hitsText.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            hitsText.rectTransform.offsetMin = Vector2.zero;
            hitsText.rectTransform.offsetMax = Vector2.zero;

            // Left Service Counter & NPC Cook
            var counterBg = UiFactory.CreatePanel("CanteenCounter", stage, new Color(0.56f, 0.35f, 0.20f, 1f), roundedSp, false);
            counterBg.rectTransform.anchorMin = counterBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            counterBg.rectTransform.anchoredPosition = new Vector2(-360f, -15f);
            counterBg.rectTransform.sizeDelta = new Vector2(88f, 240f);

            var counterLbl = UiFactory.CreateText("CounterLbl", counterBg.transform, "QUẦY\nNHẬN\nCƠM",
                displayBold, 13.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(counterLbl.rectTransform, 4f, 4f, 4f, 4f);

            cookAvatar = UiLayeredCharacterAvatar.Create(stage, "CanteenCookAvatar", new Vector2(68f, 76f));
            var cRt = cookAvatar.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = new Vector2(-395f, -35f);

            // 4 Customer Tables on the right half
            tables.Clear();
            string[] customerNames = { "Minh", "Hoa", "Khoa", "Trang" };
            for (int i = 0; i < 4; i++)
            {
                Vector2 tPos = TablePositions[i];
                var ring = UiFactory.CreatePanel($"TableHighlight_{i}", stage, new Color(0.24f, 0.80f, 0.42f, 0f), roundedSp, false);
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ring.rectTransform.anchoredPosition = tPos;
                ring.rectTransform.sizeDelta = new Vector2(138f, 108f);

                var tableImg = UiFactory.CreatePanel($"TableWood_{i}", stage, new Color(0.49f, 0.31f, 0.17f, 1f), roundedSp, false);
                tableImg.rectTransform.anchorMin = tableImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tableImg.rectTransform.anchoredPosition = tPos;
                tableImg.rectTransform.sizeDelta = new Vector2(106f, 52f);

                var lbl = UiFactory.CreateText("TblTag", tableImg.transform, $"Bàn {i + 1} · {customerNames[i]}",
                    bodyBold, 12.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
                UiFactory.StretchFill(lbl.rectTransform, 4f, 2f, 4f, 2f);

                var custAv = UiLayeredCharacterAvatar.Create(stage, $"CustomerAvatar_{i}", new Vector2(60f, 68f));
                var custRt = custAv.GetComponent<RectTransform>();
                custRt.anchorMin = custRt.anchorMax = new Vector2(0.5f, 0.5f);
                custRt.anchoredPosition = tPos + new Vector2(0f, 16f);

                tables.Add(new TableSlot
                {
                    index = i,
                    label = $"Bàn {i + 1} ({customerNames[i]})",
                    pos = tPos,
                    highlightRing = ring,
                    tagTxt = lbl,
                    customerAvatar = custAv
                });
            }

            // 3 Moving Patrolling Canteen NPCs in aisles
            movingNpcs.Clear();
            CreateMovingNpc("CanteenNpcA", new Vector2(-120f, -165f), new Vector2(-120f, 125f), 115f);
            CreateMovingNpc("CanteenNpcB", new Vector2(10f, 125f), new Vector2(10f, -165f), 130f);
            CreateMovingNpc("CanteenNpcC", new Vector2(-190f, -10f), new Vector2(235f, -10f), 135f);

            // Movable Player Avatar + Visible Carried Rice Tray!
            playerAvatar = UiLayeredCharacterAvatar.Create(stage, "DeliveryPlayerAvatar", new Vector2(74f, 84f));
            playerRt = playerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.anchoredPosition = CounterSpot;

            heldTrayImage = new GameObject("CarriedRiceTray", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            heldTrayImage.transform.SetParent(playerRt, false);
            heldTrayImage.sprite = riceTraySp;
            heldTrayImage.preserveAspect = true;
            heldTrayImage.color = riceTraySp != null ? Color.white : new Color(0.95f, 0.78f, 0.36f, 1f);
            heldTrayImage.rectTransform.anchorMin = heldTrayImage.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            heldTrayImage.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            heldTrayImage.rectTransform.sizeDelta = new Vector2(54f, 38f);

            feedbackText = UiFactory.CreateText("DeliveryFeedback", stage, "",
                bodyBold, 14f, UiTheme.WoodBrown, TextAlignmentOptions.Center);
            feedbackText.rectTransform.anchorMin = new Vector2(0.15f, 0.01f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.85f, 0.08f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;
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

            playerPos = CounterSpot;
            if (playerRt != null) playerRt.anchoredPosition = playerPos;
            deliveriesCompleted = 0;
            bumpHits = 0;
            carryingTray = true;
            remainingTime = DurationSeconds;
            invulnTimer = 0f;
            activeTargetTable = Random.Range(0, tables.Count);
            playing = false;
            waitingResult = false;
            RefreshDeliveryUi();

            shell.ShowIntro(
                "BƯNG KHAY CƠM CĂN-TIN KHTN",
                "• Dùng <b>[WASD / Phím mũi tên]</b> bưng khay cơm từ <b>Quầy Căn-tin</b> giao tới đúng <b>Bàn khách phát sáng</b>.\n" +
                "• Giao xong bàn 1, quay lại quầy lấy khay thứ 2. Né 3 bạn sinh viên đang đi lại kẻo đổ cơm!\n" +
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
                playerPos.x = Mathf.Clamp(playerPos.x, -305f, 395f);
                playerPos.y = Mathf.Clamp(playerPos.y, -190f, 130f);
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
                    playerPos.x = Mathf.Clamp(playerPos.x, -305f, 395f);
                    playerPos.y = Mathf.Clamp(playerPos.y, -190f, 130f);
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

            if (timerText != null)
                timerText.text = $"Còn {remainingTime:0.0}s";
            if (orderText != null)
            {
                orderText.text = carryingTray
                    ? $"Đơn {deliveriesCompleted + 1}/{RequiredDeliveries}: Bưng tới {tables[activeTargetTable].label}"
                    : $"Đơn {deliveriesCompleted + 1}/{RequiredDeliveries}: Về Quầy lấy khay cơm!";
            }
            if (hitsText != null)
                hitsText.text = $"Va chạm: {bumpHits}/{MaxHits}";

            for (int i = 0; i < tables.Count; i++)
            {
                bool isTarget = carryingTray && i == activeTargetTable;
                tables[i].highlightRing.color = isTarget
                    ? new Color(0.24f, 0.86f, 0.42f, 0.36f + 0.14f * Mathf.Sin(Time.unscaledTime * 6f))
                    : new Color(0.24f, 0.80f, 0.42f, 0f);
            }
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
