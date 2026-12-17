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
    /// RQ-08: Dọn phòng &amp; Đổ rác Ban công (2D Parabolic Physics Throw + Alley Wind).
    /// Side cross-section from the 2nd-floor Saigon dorm balcony down to an open green urban trash cart:
    /// - Adjust launch angle (15°–75° via W/S or Up/Down) &amp; hold Space / Hold button to charge throw power
    /// - Live dotted parabolic arc preview (first 60% of trajectory) + dynamic alley wind ribbon/arrow
    /// - Throw 5 tied trash bags; land >= 3/5 inside the open cart to win +60 Xu &amp; +30 Sanity!
    ///   (Playable even while Overthinking so players always have a cozy recovery route!)
    /// </summary>
    public sealed class RQ08_TrashThrowMinigame : MinigameBase
    {
        const int TotalBags = 5;
        const int RequiredHits = 3;
        const float Gravity = 560f;
        const float MinAngle = 15f;
        const float MaxAngle = 75f;
        const float MinSpeed = 300f;
        const float MaxSpeed = 690f;
        const int PreviewDotCount = 12;

        // Stage coordinate space: 880x495, origin at bottom-left of StageViewport!
        static readonly Vector2 BalconyThrowOrigin = new Vector2(288f, 286f);
        const float AlleyGroundY = 58f;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;

        // Player's actual 32-bit character standing on the 2nd-floor balcony
        Image throwerOutfitImg;
        Image throwerHairImg;
        Image throwerEyesImg;

        // Open green urban trash cart in the alley below + attendant NPC
        RectTransform cartRect;
        UiLayeredCharacterAvatar trashCollectorAvatar;
        float cartCenterX;
        float cartPunchTimer;

        // Flying spinning trash bag
        RectTransform bagRect;
        Image bagImg;
        Vector2 bagPos;
        Vector2 bagVel;
        bool bagInFlight;

        // Dotted trajectory preview (first 60% of arc)
        RectTransform[] previewDots;

        // Wind visual ribbons drifting across the golden-hour sky
        RectTransform[] windStreaks;
        float windAccelX; // px/s^2 (-160 .. +160)

        // HUD & Controls
        TextMeshProUGUI bagProgressText;
        TextMeshProUGUI windText;
        TextMeshProUGUI anglePowerText;
        Image powerBarFill;
        TextMeshProUGUI feedbackText;
        Button throwHoldButton;
        bool holdButtonDown;

        bool playing;
        bool waitingResult;
        int bagsThrown;
        int bagsScored;
        float aimAngle; // degrees
        bool chargingPower;
        float powerPingPong;
        float currentPower; // 0..1
        float feedbackTimer;
        MinigameResult pendingResult;

        public void BuildStage(
            Transform canvasRoot,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite balconyBgSp, Sprite cartSp, Sprite bagSp, Sprite roundedSp, Sprite shadowSp)
        {
            appearanceCatalog = catalog;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ08_TrashThrow",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                balconyBgSp, new Vector2(880f, 495f));
            shell.SetHeader("Q8 · DỌN PHÒNG & ĐỔ RÁC BAN CÔNG P.204", "[W/S] hoặc [↑/↓] chỉnh góc (15°–75°) · Giữ & Thả [Space] để ném 5 túi rác vượt gió vào xe rác!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // 1. Drifting wind ribbons across the sky so wind direction & strength are immediately readable
            windStreaks = new RectTransform[4];
            for (int i = 0; i < windStreaks.Length; i++)
            {
                var st = UiFactory.CreatePanel($"WindRibbon_{i}", stage, new Color(1f, 0.96f, 0.84f, 0.42f), roundedSp, false);
                st.rectTransform.anchorMin = st.rectTransform.anchorMax = Vector2.zero;
                st.rectTransform.sizeDelta = new Vector2(68f + i * 14f, 4f);
                st.rectTransform.anchoredPosition = new Vector2(360f + i * 120f, 340f + (i % 2) * 52f);
                windStreaks[i] = st.rectTransform;
            }

            // 2. Player's ACTUAL 32-bit character standing on the 2nd-floor balcony railing!
            var pGo = new GameObject("BalconyThrower", typeof(RectTransform));
            pGo.transform.SetParent(stage, false);
            var pRt = pGo.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = Vector2.zero;
            pRt.pivot = new Vector2(0.5f, 0f);
            pRt.anchoredPosition = new Vector2(242f, 218f);
            pRt.sizeDelta = new Vector2(82f, 92f);
            throwerOutfitImg = CreateLayerImg("Outfit", pRt);
            throwerHairImg = CreateLayerImg("Hair", pRt);
            throwerEyesImg = CreateLayerImg("Eyes", pRt);

            // 3. Open green urban trash cart on the concrete alley road below-right!
            var cartGo = new GameObject("AlleyTrashCart", typeof(RectTransform));
            cartGo.transform.SetParent(stage, false);
            cartRect = cartGo.GetComponent<RectTransform>();
            cartRect.anchorMin = cartRect.anchorMax = Vector2.zero;
            cartRect.pivot = new Vector2(0.5f, 0f);
            cartRect.anchoredPosition = new Vector2(675f, AlleyGroundY - 12f);
            cartRect.sizeDelta = new Vector2(106f, 126f);

            var cartSh = UiFactory.CreatePanel("CartShadow", cartRect, new Color(0.08f, 0.06f, 0.04f, 0.42f), shadowSp, false);
            cartSh.rectTransform.anchorMin = cartSh.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            cartSh.rectTransform.anchoredPosition = new Vector2(0f, 6f);
            cartSh.rectTransform.sizeDelta = new Vector2(108f, 24f);

            var cartVisual = UiFactory.CreatePanel("CartSprite", cartRect, Color.white, cartSp, false);
            cartVisual.preserveAspect = true;
            UiFactory.StretchFill(cartVisual.rectTransform);

            trashCollectorAvatar = UiLayeredCharacterAvatar.Create(cartRect, "TrashCollectorNpc", new Vector2(68f, 78f), shadowSp);
            var tcRt = trashCollectorAvatar.GetComponent<RectTransform>();
            tcRt.anchorMin = tcRt.anchorMax = new Vector2(0.5f, 0f);
            tcRt.anchoredPosition = new Vector2(72f, 2f);

            // 4. Dotted Parabolic Trajectory Preview (12 glowing dots for first 60% of flight!)
            previewDots = new RectTransform[PreviewDotCount];
            for (int i = 0; i < PreviewDotCount; i++)
            {
                float alpha = Mathf.Lerp(0.95f, 0.28f, i / (float)(PreviewDotCount - 1));
                float sz = Mathf.Lerp(11f, 6f, i / (float)(PreviewDotCount - 1));
                var dot = UiFactory.CreatePanel($"ArcDot_{i}", stage, new Color(1f, 0.96f, 0.72f, alpha), roundedSp, false);
                dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = Vector2.zero;
                dot.rectTransform.sizeDelta = new Vector2(sz, sz);
                previewDots[i] = dot.rectTransform;
            }

            // 5. Tied White Trash Bag projectile
            bagImg = UiFactory.CreatePanel("TrashBagProjectile", stage, Color.white, bagSp, false);
            bagImg.preserveAspect = true;
            bagRect = bagImg.rectTransform;
            bagRect.anchorMin = bagRect.anchorMax = Vector2.zero;
            bagRect.sizeDelta = new Vector2(44f, 48f);
            bagRect.anchoredPosition = BalconyThrowOrigin;

            // 6. Top HUD Chips: Bags Scored + Dynamic Alley Wind Gauge
            var scorePill = UiFactory.CreatePanel("ScorePill", stage, new Color(0.18f, 0.13f, 0.09f, 0.86f), roundedSp, false);
            scorePill.rectTransform.anchorMin = scorePill.rectTransform.anchorMax = scorePill.rectTransform.pivot = new Vector2(0f, 1f);
            scorePill.rectTransform.anchoredPosition = new Vector2(16f, -14f);
            scorePill.rectTransform.sizeDelta = new Vector2(226f, 34f);
            bagProgressText = UiFactory.CreateText("ScoreTxt", scorePill.transform, "Túi 1/5 · Vào rổ: 0 (Cần 3)",
                bodyBold, 13.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(bagProgressText.rectTransform, 6f, 2f, 6f, 2f);

            var windPill = UiFactory.CreatePanel("WindPill", stage, new Color(0.14f, 0.22f, 0.30f, 0.88f), roundedSp, false);
            windPill.rectTransform.anchorMin = windPill.rectTransform.anchorMax = windPill.rectTransform.pivot = new Vector2(1f, 1f);
            windPill.rectTransform.anchoredPosition = new Vector2(-16f, -14f);
            windPill.rectTransform.sizeDelta = new Vector2(266f, 34f);
            windText = UiFactory.CreateText("WindTxt", windPill.transform, "Gió hẻm: → Thuận nhẹ",
                bodyBold, 13.5f, new Color(0.76f, 0.94f, 1f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(windText.rectTransform, 8f, 2f, 8f, 2f);

            // 7. Bottom-Left Compact Throw Controls Panel (Angle + Power Bar + Hold-to-Throw button)
            var ctrlPanel = UiFactory.CreatePanel("ThrowControlBox", stage, new Color(0.16f, 0.12f, 0.08f, 0.88f), roundedSp, false);
            ctrlPanel.rectTransform.anchorMin = ctrlPanel.rectTransform.anchorMax = ctrlPanel.rectTransform.pivot = Vector2.zero;
            ctrlPanel.rectTransform.anchoredPosition = new Vector2(14f, 12f);
            ctrlPanel.rectTransform.sizeDelta = new Vector2(318f, 94f);

            anglePowerText = UiFactory.CreateText("AnglePowerTxt", ctrlPanel.transform, "Góc: 42°  ·  Lực: 50%",
                bodyBold, 13.5f, new Color(1f, 0.95f, 0.82f, 1f), TextAlignmentOptions.Left);
            anglePowerText.rectTransform.anchorMin = new Vector2(0.04f, 0.68f);
            anglePowerText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            anglePowerText.rectTransform.offsetMin = Vector2.zero;
            anglePowerText.rectTransform.offsetMax = Vector2.zero;

            var pwrBg = UiFactory.CreatePanel("PowerBg", ctrlPanel.transform, new Color(0.08f, 0.06f, 0.05f, 1f), roundedSp, false);
            pwrBg.rectTransform.anchorMin = new Vector2(0.04f, 0.44f);
            pwrBg.rectTransform.anchorMax = new Vector2(0.96f, 0.66f);
            pwrBg.rectTransform.offsetMin = Vector2.zero;
            pwrBg.rectTransform.offsetMax = Vector2.zero;

            powerBarFill = UiFactory.CreatePanel("PowerFill", pwrBg.transform, new Color(0.98f, 0.72f, 0.22f, 1f), roundedSp, false);
            powerBarFill.rectTransform.anchorMin = Vector2.zero;
            powerBarFill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            powerBarFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            powerBarFill.rectTransform.offsetMax = new Vector2(-2f, -2f);

            throwHoldButton = UiFactory.CreateCozyButton("BtnHoldThrow", ctrlPanel.transform, "GIỮ & THẢ ĐỂ NÉM! [SPACE]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13f, 1.3f, true);
            var thRt = throwHoldButton.GetComponent<RectTransform>();
            thRt.anchorMin = new Vector2(0.04f, 0.06f);
            thRt.anchorMax = new Vector2(0.96f, 0.39f);
            thRt.offsetMin = Vector2.zero;
            thRt.offsetMax = Vector2.zero;

            // Pointer Down / Up event trigger so players can charge with mouse too!
            var trigger = throwHoldButton.gameObject.AddComponent<EventTrigger>();
            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(_ => { holdButtonDown = true; BeginCharge(); });
            trigger.triggers.Add(downEntry);
            var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => { if (holdButtonDown) { holdButtonDown = false; ReleaseThrow(); } });
            trigger.triggers.Add(upEntry);

            // Center Feedback Popup ("VÀO RỔ! ★" / "TRƯỢT!")
            feedbackText = UiFactory.CreateText("ThrowFeedback", stage, "",
                displayBold, 28f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            feedbackText.rectTransform.anchorMin = feedbackText.rectTransform.anchorMax = new Vector2(0.58f, 0.72f);
            feedbackText.rectTransform.sizeDelta = new Vector2(360f, 46f);
            var fShadow = feedbackText.gameObject.AddComponent<Shadow>();
            fShadow.effectColor = new Color(0.12f, 0.08f, 0.04f, 0.92f);
            fShadow.effectDistance = new Vector2(2f, -2f);
        }

        static Image CreateLayerImg(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            UiFactory.StretchFill(go.GetComponent<RectTransform>());
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        void SyncThrowerSprites()
        {
            if (appearanceCatalog == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            var prof = slot != null ? slot.profile : new PlayerProfile
            {
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN
            };
            var skin = appearanceCatalog.FindSkin(prof.skinId);
            bool isTan = skin != null && skin.isTan;
            var outfit = appearanceCatalog.FindOutfit(prof.outfitId);
            var hair = appearanceCatalog.FindHair(prof.hairId, prof.gender);
            var eye = appearanceCatalog.FindEye(prof.eyeId);

            var outSide = outfit != null ? outfit.GetForSkin(isTan)?.side : null;
            var hairSide = hair != null ? hair.GetForSkin(isTan)?.side : null;
            var eyeSide = eye != null ? eye.overlay?.side : null;

            if (throwerOutfitImg != null && outSide != null && outSide.Length > 0) throwerOutfitImg.sprite = outSide[0];
            if (throwerHairImg != null && hairSide != null && hairSide.Length > 0) throwerHairImg.sprite = hairSide[0];
            if (throwerEyesImg != null && eyeSide != null && eyeSide.Length > 0)
            {
                throwerEyesImg.sprite = eyeSide[0];
                throwerEyesImg.enabled = eyeSide[0] != null;
            }

            trashCollectorAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Chú Vệ Sinh",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_BIO_POLO
            }, appearanceCatalog);
            trashCollectorAvatar?.SetFacing(2, true, 0);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SyncThrowerSprites();
            playing = false;
            waitingResult = false;
            bagsThrown = 0;
            bagsScored = 0;
            aimAngle = 42f;
            chargingPower = false;
            holdButtonDown = false;
            currentPower = 0.55f;
            powerPingPong = 0.55f;
            bagInFlight = false;
            feedbackTimer = 0f;
            feedbackText.text = "";
            PrepareNextThrow(randomizeCart: false);

            shell.ShowIntro(
                "DỌN PHÒNG & ĐỔ RÁC BAN CÔNG P.204",
                "Đứng từ ban công tầng 2 ném <b>5 túi rác</b> gọn gàng vào xe rác xanh dưới hẻm!\n" +
                "• Bấm <b>[W / S]</b> hoặc <b>[↑ / ↓]</b> chỉnh góc ném (15°–75°).\n" +
                "• <b>Giữ [Space]</b> (hoặc giữ nút Xanh) nạp lực rồi <b>Thả ra</b> để ném — nhớ canh theo <b>Gió hẻm</b>!\n" +
                "• Trúng <b>≥ 3/5 túi</b> nhận <b>+60 Xu</b> và <b>+30 Hồi Tinh thần</b> (giải tỏa Overthinking!).",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            PrepareNextThrow(randomizeCart: false);
        }

        void PrepareNextThrow(bool randomizeCart)
        {
            bagInFlight = false;
            chargingPower = false;
            holdButtonDown = false;
            bagPos = BalconyThrowOrigin;
            bagRect.anchoredPosition = bagPos;
            bagRect.localRotation = Quaternion.identity;
            bagRect.gameObject.SetActive(true);

            // Place cart at a crisp readable position along the right alley
            cartCenterX = randomizeCart ? Random.Range(575f, 775f) : 675f;
            cartRect.anchoredPosition = new Vector2(cartCenterX, AlleyGroundY - 12f);

            // Roll fresh alley wind vector (-140..+140 px/s^2)
            windAccelX = Random.Range(-135f, 135f);
            if (Mathf.Abs(windAccelX) < 25f) windAccelX = 0f;

            RefreshHudAndPreview();
        }

        void BeginCharge()
        {
            if (!playing || waitingResult || bagInFlight || chargingPower) return;
            chargingPower = true;
            powerPingPong = 0.15f;
            currentPower = 0.15f;
        }

        void ReleaseThrow()
        {
            if (!playing || waitingResult || bagInFlight || !chargingPower) return;
            chargingPower = false;

            float rad = aimAngle * Mathf.Deg2Rad;
            float speed = Mathf.Lerp(MinSpeed, MaxSpeed, currentPower);
            bagPos = BalconyThrowOrigin;
            bagVel = new Vector2(Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed);
            bagInFlight = true;
            SetPreviewVisible(false);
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

            // Animate drifting sky wind ribbons
            float streakSpeed = Mathf.Abs(windAccelX) < 10f ? 20f : windAccelX * 1.45f;
            for (int i = 0; i < windStreaks.Length; i++)
            {
                var p = windStreaks[i].anchoredPosition;
                p.x += streakSpeed * dt;
                if (p.x > 920f) p.x = 300f;
                else if (p.x < 300f) p.x = 920f;
                windStreaks[i].anchoredPosition = p;
            }

            if (cartPunchTimer > 0f)
            {
                cartPunchTimer = Mathf.Max(0f, cartPunchTimer - dt * 4f);
                float s = 1f + Mathf.Sin(cartPunchTimer * Mathf.PI) * 0.14f;
                cartRect.localScale = new Vector3(s, 1f / Mathf.Sqrt(s), 1f);
            }
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= dt;
                if (feedbackTimer <= 0f) feedbackText.text = "";
            }

            if (!playing || waitingResult) return;

            if (!bagInFlight)
            {
                // Adjust launch angle with W/S or Up/Down
                float angleInput = 0f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) angleInput += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) angleInput -= 1f;
                if (!Mathf.Approximately(angleInput, 0f))
                    aimAngle = Mathf.Clamp(aimAngle + angleInput * 54f * dt, MinAngle, MaxAngle);

                // Keyboard hold & release Space to charge power
                if (Input.GetKeyDown(KeyCode.Space))
                    BeginCharge();
                if (chargingPower)
                {
                    powerPingPong += dt * 1.15f;
                    currentPower = Mathf.PingPong(powerPingPong, 1f);
                }
                if (Input.GetKeyUp(KeyCode.Space) && chargingPower)
                    ReleaseThrow();

                RefreshHudAndPreview();
            }
            else
            {
                // 2D Projectile Physics step (Gravity + Horizontal Alley Wind!)
                bagVel.x += windAccelX * dt;
                bagVel.y -= Gravity * dt;
                bagPos += bagVel * dt;
                bagRect.anchoredPosition = bagPos;
                bagRect.Rotate(0f, 0f, -380f * dt);

                // Check scoring into open cart mouth (cart mouth spans X: cartCenterX ± 46, Y: AlleyGroundY+42..AlleyGroundY+98 while falling)
                bool falling = bagVel.y < 0f;
                bool inMouthX = Mathf.Abs(bagPos.x - cartCenterX) <= 46f;
                bool inMouthY = bagPos.y >= AlleyGroundY + 34f && bagPos.y <= AlleyGroundY + 96f;

                if (falling && inMouthX && inMouthY)
                {
                    ResolveBagOutcome(scored: true);
                    return;
                }

                // Missed if hits alley concrete or flies past screen bounds
                if (bagPos.y <= AlleyGroundY || bagPos.x > 920f || bagPos.x < 0f)
                {
                    ResolveBagOutcome(scored: false);
                }
            }
        }

        void ResolveBagOutcome(bool scored)
        {
            bagInFlight = false;
            bagsThrown++;

            if (scored)
            {
                bagsScored++;
                cartPunchTimer = 1f;
                bagRect.gameObject.SetActive(false);
                ShowFeedback($"VÀO RỔ! ★ ({bagsScored}/{TotalBags})", new Color(0.46f, 0.98f, 0.54f, 1f));
            }
            else
            {
                shell.TriggerShake(6f, 0.18f);
                ShowFeedback("TRƯỢT RỒI! Canh lại hướng gió nhé!", new Color(1f, 0.46f, 0.38f, 1f));
            }

            if (bagsThrown >= TotalBags)
            {
                FinishTrashGame();
                return;
            }

            PrepareNextThrow(randomizeCart: true);
        }

        void FinishTrashGame()
        {
            playing = false;
            waitingResult = true;
            SetPreviewVisible(false);
            var q = ActiveQuest;
            bool won = bagsScored >= RequiredHits;

            if (won)
            {
                string rank = bagsScored == TotalBags ? "RANK S" : (bagsScored == 4 ? "RANK A" : "RANK B");
                Color rCol = bagsScored == TotalBags ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Dọn phòng & đổ rác chuẩn xác {bagsScored}/{TotalBags} túi! Đầu óc nhẹ nhõm hẳn.");

                shell.ShowResult(rank, rCol, "PHÒNG TRỌ SẠCH BÓNG!",
                    $"Ném trúng xe rác: <b>{bagsScored}/{TotalBags} túi</b>!\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardSanity:0} Hồi Tinh thần!</b>",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, $"Mới ném trúng {bagsScored}/{TotalBags} túi rác (cần ≥ {RequiredHits}).");
                shell.ShowResult("CHƯA ĐẠT", new Color(0.56f, 0.30f, 0.24f, 1f), "RÁC VƯƠNG VÃI NGOÀI HẺM!",
                    $"Trúng <b>{bagsScored}/{TotalBags}</b> túi (cần tối thiểu <b>{RequiredHits}</b>).\nCanh kỹ hướng gió hẻm rồi thử lại nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void RefreshHudAndPreview()
        {
            if (bagProgressText != null)
                bagProgressText.text = $"Túi {Mathf.Min(bagsThrown + 1, TotalBags)}/{TotalBags} · Vào rổ: {bagsScored} (Cần {RequiredHits})";

            if (windText != null)
            {
                if (Mathf.Abs(windAccelX) < 10f)
                {
                    windText.text = "Gió hẻm: ● Lặng gió (0 m/s)";
                    windText.color = new Color(0.82f, 0.96f, 0.84f, 1f);
                }
                else if (windAccelX > 0f)
                {
                    float mps = windAccelX / 25f;
                    windText.text = $"Gió hẻm: → Thuận +{mps:0.1} m/s";
                    windText.color = new Color(0.68f, 0.94f, 1f, 1f);
                }
                else
                {
                    float mps = -windAccelX / 25f;
                    windText.text = $"Gió hẻm: ← Ngược -{mps:0.1} m/s";
                    windText.color = new Color(1f, 0.80f, 0.56f, 1f);
                }
            }

            if (anglePowerText != null)
                anglePowerText.text = $"Góc ném: {aimAngle:0}°   ·   Lực: {currentPower * 100f:0}%";
            if (powerBarFill != null)
            {
                powerBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(currentPower), 1f);
                powerBarFill.color = Color.Lerp(new Color(0.32f, 0.84f, 0.44f, 1f), new Color(0.96f, 0.38f, 0.22f, 1f), currentPower);
            }

            // Compute & display first 60% of parabolic arc preview
            SetPreviewVisible(true);
            float rad = aimAngle * Mathf.Deg2Rad;
            float speed = Mathf.Lerp(MinSpeed, MaxSpeed, currentPower);
            Vector2 v0 = new Vector2(Mathf.Cos(rad) * speed, Mathf.Sin(rad) * speed);
            // Estimate total flight time down to alley level, then render 60% of it
            float totalEstTime = (v0.y + Mathf.Sqrt(Mathf.Max(1f, v0.y * v0.y + 2f * Gravity * (BalconyThrowOrigin.y - AlleyGroundY)))) / Gravity;
            float previewSpan = totalEstTime * 0.60f;

            for (int i = 0; i < previewDots.Length; i++)
            {
                float t = ((i + 1) / (float)previewDots.Length) * previewSpan;
                // Show slight wind cue (50% wind influence in preview so player still reads wind gauge!)
                float px = BalconyThrowOrigin.x + v0.x * t + 0.25f * windAccelX * t * t;
                float py = BalconyThrowOrigin.y + v0.y * t - 0.5f * Gravity * t * t;
                previewDots[i].anchoredPosition = new Vector2(px, py);
                previewDots[i].gameObject.SetActive(py >= AlleyGroundY && px < 870f);
            }
        }

        void SetPreviewVisible(bool visible)
        {
            if (previewDots == null) return;
            for (int i = 0; i < previewDots.Length; i++)
                if (previewDots[i] != null) previewDots[i].gameObject.SetActive(visible);
        }

        void ShowFeedback(string msg, Color col)
        {
            if (feedbackText == null) return;
            feedbackText.text = msg;
            feedbackText.color = col;
            feedbackTimer = 1.0f;
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            bagInFlight = false;
            chargingPower = false;
            holdButtonDown = false;
            SetPreviewVisible(false);
            if (shell != null) shell.HideAll();
        }
    }
}
