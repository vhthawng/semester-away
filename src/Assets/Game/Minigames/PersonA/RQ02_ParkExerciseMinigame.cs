using System;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Save;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-02: Đánh cầu lông Công viên (Hồ Sinh Thái) — 1v1 góc nhìn ngang 0°.
    /// Khai thác sprite cầu lông 4 tư thế khớp ngoại hình nhân vật người chơi + 2 đối thủ ngẫu nhiên
    /// (Nữ sinh KHTN · Chú tập thể dục) cùng vật lý cầu lông (lực cản không khí + đập cầu trên không).
    /// Chạm 5 điểm để thắng (+q.rewardCoins Xu &amp; +q.rewardMaxStaminaBonus Thể lực tối đa vĩnh viễn).
    /// </summary>
    public sealed class RQ02_ParkExerciseMinigame : MinigameBase
    {
        const int PointsToWin = 5;
        const float StageW = 1120f;
        const float StageH = 700f;
        const float FloorY = -238f;
        const float NetTopY = -132f;

        const float PlayerMinX = -465f;
        const float PlayerMaxX = -76f;
        const float OppMinX = 76f;
        const float OppMaxX = 465f;

        const float PlayerMoveSpeed = 385f;
        const float OppMoveSpeed = 310f;
        const float JumpInitialVel = 545f;
        const float PlayerGravity = 1580f;
        const float ShuttleGravity = 430f;

        enum MatchState
        {
            Idle,
            Intro,
            PlayerServe,
            OppServe,
            Rally,
            PointPause,
            Result
        }

        enum OpponentKind
        {
            Girl = 0,
            Uncle = 1
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;

        RectTransform stageRoot;
        RectTransform netRt;
        RectTransform playerRt;
        RectTransform oppRt;
        RectTransform playerShadowRt;
        RectTransform oppShadowRt;
        RectTransform shuttleRt;

        Image playerImg;
        Image oppImg;
        Image shuttleImg;
        Image swingFlashImg;
        RectTransform swingFlashRt;

        // Character & Prop sprites
        readonly Sprite[][] playerPoseSets = new Sprite[4][]; // 0=male, 1=mbuzz, 2=female, 3=fbob
        readonly Sprite[][] oppPoseSets = new Sprite[2][];    // 0=girl, 1=uncle

        GameObject playerBubbleGo;
        TextMeshProUGUI playerBubbleTxt;
        float playerBubbleTimer;

        GameObject oppBubbleGo;
        TextMeshProUGUI oppBubbleTxt;
        float oppBubbleTimer;

        // Minimal HUD
        TextMeshProUGUI scoreTitleText;
        TextMeshProUGUI centerCalloutText;
        TextMeshProUGUI servePromptText;
        GameObject servePromptRoot;
        readonly Image[] playerDotImgs = new Image[PointsToWin];
        readonly Image[] oppDotImgs = new Image[PointsToWin];

        Button clearBtn;
        Button smashBtn;

        // Active session state
        MatchState matchState = MatchState.Idle;
        int playerVariantIndex;
        OpponentKind activeOppKind = OpponentKind.Girl;
        int playerScore;
        int oppScore;
        bool waitingResult;
        MinigameResult pendingResult;

        // Entities
        float playerX = -285f;
        float playerJumpY;
        float playerVelY;
        float playerRunTimer;
        int playerSwingPose; // 0 ready, 1 run, 2 clear, 3 smash
        float playerSwingTimer;
        bool swingRequestedSmash;
        bool shotHitThisSwing;

        float oppX = 285f;
        float oppJumpY;
        float oppVelY;
        float oppSwingTimer;
        float oppReactDelay;
        float oppDesiredX = 285f;
        bool oppMissPlanned;

        float shuttleX;
        float shuttleY;
        float shuttleVx;
        float shuttleVy;
        float shuttleDragX = 0.65f;
        bool shuttleLastHitByPlayer;
        bool shuttleIsSmash;
        bool shuttlePassedNet;

        float stateTimer;
        float calloutTimer;
        float flashTimer;

        public void BuildStage(
            Transform canvasRoot,
            CharacterAppearanceCatalog catalog,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite parkBgSp, Sprite ringSp, Sprite roundedSp, Sprite shadowSp)
        {
            appearanceCatalog = catalog;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ02_ParkExercise",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(StageW, StageH));
            shell.SetFullBleedMode(true);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            var rootGo = new GameObject("BadmintonStageRoot", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            stageRoot = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(stageRoot);

            LoadArtAssets();

            // 1. Lakeside Park Backdrop (exact 2:1 aspect band occupying top ~78%)
            var backdropSp = Resources.Load<Sprite>("Minigames/Badminton/park-badminton-backdrop") ?? parkBgSp;
            var backdropImg = UiFactory.CreatePanel("ParkBackdrop", stageRoot, Color.white, backdropSp, false);
            backdropImg.type = Image.Type.Simple;
            backdropImg.preserveAspect = false;
            backdropImg.rectTransform.anchorMin = new Vector2(0f, 0.22f);
            backdropImg.rectTransform.anchorMax = new Vector2(1f, 1.00f);
            backdropImg.rectTransform.offsetMin = Vector2.zero;
            backdropImg.rectTransform.offsetMax = Vector2.zero;

            // 2. Repeating Sage-Green Court Tile along bottom ~38.5% (concrete curb joins grass cleanly)
            var courtTex = Resources.Load<Texture2D>("Minigames/Badminton/park-court-tile");
            if (courtTex != null)
            {
                var courtRaw = MinigameHallwayKit.CreateTiledRaw(
                    "CourtFloorTile", stageRoot, courtTex, Color.white, 512f, 268f, stretchY: true);
                courtRaw.rectTransform.anchorMin = new Vector2(0f, 0f);
                courtRaw.rectTransform.anchorMax = new Vector2(1f, 0.385f);
                courtRaw.rectTransform.offsetMin = Vector2.zero;
                courtRaw.rectTransform.offsetMax = Vector2.zero;
            }
            else
            {
                var fallbackCourt = UiFactory.CreatePanel("CourtFloorFallback", stageRoot, new Color(0.32f, 0.50f, 0.41f, 1f), null, false);
                fallbackCourt.rectTransform.anchorMin = Vector2.zero;
                fallbackCourt.rectTransform.anchorMax = new Vector2(1f, 0.385f);
            }

            // 3. Sideline Props along top court curb (depth-sorted behind players)
            var bagSp = Resources.Load<Sprite>("Minigames/Badminton/prop-bag-tube");
            if (bagSp != null)
            {
                var bagImg = UiFactory.CreatePanel("SidelineBagTube", stageRoot, Color.white, bagSp, false);
                bagImg.preserveAspect = true;
                var bRt = bagImg.rectTransform;
                bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0.5f);
                bRt.pivot = new Vector2(0.5f, 0f);
                bRt.anchoredPosition = new Vector2(-455f, -122f);
                bRt.sizeDelta = new Vector2(106f, 74f);
            }

            var benchSp = Resources.Load<Sprite>("Minigames/Badminton/prop-bench");
            if (benchSp != null)
            {
                var benchImg = UiFactory.CreatePanel("SidelineBench", stageRoot, Color.white, benchSp, false);
                benchImg.preserveAspect = true;
                var bRt = benchImg.rectTransform;
                bRt.anchorMin = bRt.anchorMax = new Vector2(0.5f, 0.5f);
                bRt.pivot = new Vector2(0.5f, 0f);
                bRt.anchoredPosition = new Vector2(435f, -126f);
                bRt.sizeDelta = new Vector2(154f, 116f);
            }

            // 4. Center Badminton Net (post aligned at x = 0, behind characters so players near net aren't occluded)
            var netSp = Resources.Load<Sprite>("Minigames/Badminton/prop-net");
            var netImg = UiFactory.CreatePanel("CenterNet", stageRoot, netSp != null ? Color.white : new Color(0.85f, 0.88f, 0.92f, 0.9f), netSp, false);
            netImg.preserveAspect = true;
            netRt = netImg.rectTransform;
            netRt.anchorMin = netRt.anchorMax = new Vector2(0.5f, 0.5f);
            netRt.pivot = new Vector2(0.13f, 0f);
            netRt.anchoredPosition = new Vector2(0f, FloorY - 4f);
            netRt.sizeDelta = new Vector2(126f, 116f);

            // 5. Ground Contact Shadows
            playerShadowRt = CreateGroundShadow("PlayerShadow", shadowSp, -285f);
            oppShadowRt = CreateGroundShadow("OpponentShadow", shadowSp, 285f);

            // 6. Player & Opponent Sprites (168x168 crisp 1:1 frames, anchored at feet on FloorY)
            playerImg = CreateFighterSprite("PlayerBadminton", out playerRt, new Vector2(-285f, FloorY));
            oppImg = CreateFighterSprite("OpponentBadminton", out oppRt, new Vector2(285f, FloorY));

            // Swing Impact Ring Flash (subtle golden ring around racket strike)
            swingFlashImg = UiFactory.CreatePanel("SwingFlash", stageRoot, new Color(1f, 0.90f, 0.36f, 0f), ringSp, false);
            swingFlashRt = swingFlashImg.rectTransform;
            swingFlashRt.anchorMin = swingFlashRt.anchorMax = new Vector2(0.5f, 0.5f);
            swingFlashRt.sizeDelta = new Vector2(88f, 88f);

            // 7. Badminton Shuttlecock (drawn above players so flight arc is always crisp)
            var shuttleSp = Resources.Load<Sprite>("Minigames/Badminton/prop-shuttle");
            shuttleImg = UiFactory.CreatePanel("Shuttlecock", stageRoot, shuttleSp != null ? Color.white : new Color(1f, 0.98f, 0.90f, 1f), shuttleSp, false);
            shuttleImg.preserveAspect = true;
            shuttleRt = shuttleImg.rectTransform;
            shuttleRt.anchorMin = shuttleRt.anchorMax = new Vector2(0.5f, 0.5f);
            shuttleRt.pivot = new Vector2(0.5f, 0.5f);
            shuttleRt.sizeDelta = new Vector2(44f, 36f);

            // 8. Centered Pixel Speech Bubbles
            CreateSpeechBubble(playerRt, "PlayerBubble", out playerBubbleGo, out playerBubbleTxt);
            CreateSpeechBubble(oppRt, "OppBubble", out oppBubbleGo, out oppBubbleTxt);

            // 9. Minimal HUD: Top Scoreboard Pill, Top-Right Esc Button, Center Callout, Bottom Action Buttons
            BuildMinimalHud(displayBold, bodyBold, woodBtnSp, greenBtnSp, roundedSp);
        }

        void LoadArtAssets()
        {
            string[] pNames = { "player-male", "player-mbuzz", "player-female", "player-fbob" };
            for (int v = 0; v < 4; v++)
            {
                playerPoseSets[v] = new Sprite[4];
                for (int p = 0; p < 4; p++)
                    playerPoseSets[v][p] = Resources.Load<Sprite>($"Minigames/Badminton/{pNames[v]}-{p}");
            }

            string[] oNames = { "opp-girl", "opp-uncle" };
            for (int v = 0; v < 2; v++)
            {
                oppPoseSets[v] = new Sprite[2];
                for (int p = 0; p < 2; p++)
                    oppPoseSets[v][p] = Resources.Load<Sprite>($"Minigames/Badminton/{oNames[v]}-{p}");
            }
        }

        RectTransform CreateGroundShadow(string name, Sprite shadowSp, float x)
        {
            var shImg = UiFactory.CreatePanel(name, stageRoot, new Color(0.06f, 0.12f, 0.09f, 0.44f), shadowSp, false);
            var rt = shImg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, FloorY + 4f);
            rt.sizeDelta = new Vector2(98f, 24f);
            return rt;
        }

        Image CreateFighterSprite(string name, out RectTransform rt, Vector2 pos)
        {
            var img = UiFactory.CreatePanel(name, stageRoot, Color.white, null, false);
            img.preserveAspect = true;
            rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(168f, 168f);
            return img;
        }

        static void CreateSpeechBubble(RectTransform host, string name, out GameObject rootGo, out TextMeshProUGUI txt)
        {
            var img = UiFactory.CreatePanel(name, host, Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite, false);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1.00f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, -6f);
            rt.sizeDelta = new Vector2(164f, 52f);

            txt = UiFactory.CreateText("BubbleText", img.transform, "",
                null, 13f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            txt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            txt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            txt.rectTransform.offsetMin = Vector2.zero;
            txt.rectTransform.offsetMax = Vector2.zero;
            txt.enableAutoSizing = true;
            txt.fontSizeMin = 10.5f;
            txt.fontSizeMax = 13.5f;

            rootGo = img.gameObject;
            rootGo.SetActive(false);
        }

        void BuildMinimalHud(TMP_FontAsset displayBold, TMP_FontAsset bodyBold,
            Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            // Top Center Score Pill
            var scorePill = UiFactory.CreatePanel("ScorePill", stageRoot, new Color(0.08f, 0.14f, 0.16f, 0.86f), roundedSp, false);
            var spRt = scorePill.rectTransform;
            spRt.anchorMin = spRt.anchorMax = spRt.pivot = new Vector2(0.5f, 1f);
            spRt.anchoredPosition = new Vector2(0f, -12f);
            spRt.sizeDelta = new Vector2(360f, 52f);

            scoreTitleText = UiFactory.CreateText("ScoreText", scorePill.transform, "BẠN  0  :  0  ĐỐI THỦ",
                displayBold, 16.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            scoreTitleText.rectTransform.anchorMin = new Vector2(0.04f, 0.42f);
            scoreTitleText.rectTransform.anchorMax = new Vector2(0.96f, 0.96f);
            scoreTitleText.rectTransform.offsetMin = Vector2.zero;
            scoreTitleText.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < PointsToWin; i++)
            {
                float px = 0.44f - (PointsToWin - 1 - i) * 0.068f;
                var pd = UiFactory.CreatePanel($"PDot_{i}", scorePill.transform, new Color(0.26f, 0.36f, 0.34f, 0.85f), roundedSp, false);
                pd.rectTransform.anchorMin = pd.rectTransform.anchorMax = new Vector2(px, 0.24f);
                pd.rectTransform.sizeDelta = new Vector2(14f, 10f);
                playerDotImgs[i] = pd;

                float ox = 0.56f + i * 0.068f;
                var od = UiFactory.CreatePanel($"ODot_{i}", scorePill.transform, new Color(0.26f, 0.36f, 0.34f, 0.85f), roundedSp, false);
                od.rectTransform.anchorMin = od.rectTransform.anchorMax = new Vector2(ox, 0.24f);
                od.rectTransform.sizeDelta = new Vector2(14f, 10f);
                oppDotImgs[i] = od;
            }

            // Top-Right plain Esc button (no extra glyph box)
            var escBtn = UiFactory.CreateCozyButton("BtnEsc", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.3f, true);
            var escRt = escBtn.GetComponent<RectTransform>();
            escRt.anchorMin = escRt.anchorMax = escRt.pivot = new Vector2(1f, 1f);
            escRt.anchoredPosition = new Vector2(-12f, -12f);
            escRt.sizeDelta = new Vector2(62f, 32f);
            escBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });

            // Center rally callout
            centerCalloutText = UiFactory.CreateText("CenterCallout", stageRoot, "",
                displayBold, 28f, new Color(1f, 0.80f, 0.14f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            centerCalloutText.rectTransform.anchorMin = centerCalloutText.rectTransform.anchorMax = new Vector2(0.5f, 0.72f);
            centerCalloutText.rectTransform.sizeDelta = new Vector2(460f, 52f);
            var calloutOut = centerCalloutText.gameObject.AddComponent<Outline>();
            calloutOut.effectColor = new Color(0.06f, 0.10f, 0.14f, 0.96f);
            calloutOut.effectDistance = new Vector2(2f, -2f);
            var sh = centerCalloutText.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.06f, 0.10f, 0.14f, 0.90f);
            sh.effectDistance = new Vector2(2f, -3f);

            // Serve prompt pill
            var spImg = UiFactory.CreatePanel("ServePromptPill", stageRoot, new Color(0.08f, 0.14f, 0.16f, 0.80f), roundedSp, false);
            servePromptRoot = spImg.gameObject;
            spImg.rectTransform.anchorMin = spImg.rectTransform.anchorMax = new Vector2(0.5f, 0.56f);
            spImg.rectTransform.sizeDelta = new Vector2(260f, 32f);
            servePromptText = UiFactory.CreateText("ServePromptTxt", spImg.transform, "[J] Giao cầu · [Space] Nhảy đập",
                bodyBold, 13f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(servePromptText.rectTransform, 8f, 2f, 8f, 2f);
            servePromptRoot.SetActive(false);

            // Bottom subtle compact controls bar (allows both mouse and keyboard play without clutter)
            var movePill = UiFactory.CreatePanel("MoveHintPill", stageRoot, new Color(0.08f, 0.14f, 0.16f, 0.76f), roundedSp, false);
            movePill.rectTransform.anchorMin = movePill.rectTransform.anchorMax = movePill.rectTransform.pivot = new Vector2(0f, 0f);
            movePill.rectTransform.anchoredPosition = new Vector2(14f, 12f);
            movePill.rectTransform.sizeDelta = new Vector2(174f, 36f);
            var mvTxt = UiFactory.CreateText("MoveTxt", movePill.transform, "[A / D] Di chuyển",
                bodyBold, 13f, new Color(0.88f, 0.96f, 0.90f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(mvTxt.rectTransform, 6f, 2f, 6f, 2f);

            clearBtn = UiFactory.CreateCozyButton("BtnClearShot", stageRoot, "[J] Đánh cầu",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13.5f, 1.3f, true);
            var cRt = clearBtn.GetComponent<RectTransform>();
            cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(1f, 0f);
            cRt.anchoredPosition = new Vector2(-192f, 12f);
            cRt.sizeDelta = new Vector2(142f, 38f);
            clearBtn.onClick.AddListener(() => TriggerPlayerSwing(isSmash: false));

            smashBtn = UiFactory.CreateCozyButton("BtnSmashShot", stageRoot, "[Space] Đập cầu!",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13.5f, 1.3f, true);
            var sRt = smashBtn.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(1f, 0f);
            sRt.anchoredPosition = new Vector2(-14f, 12f);
            sRt.sizeDelta = new Vector2(168f, 38f);
            smashBtn.onClick.AddListener(() => TriggerPlayerSwing(isSmash: true));

            // Keep fonts attached cleanly on speech bubbles
            playerBubbleTxt.font = bodyBold;
            oppBubbleTxt.font = bodyBold;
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
            playerVariantIndex = ResolvePlayerVariantIndex();
            activeOppKind = (OpponentKind)UnityEngine.Random.Range(0, 2);

            playerScore = 0;
            oppScore = 0;
            waitingResult = false;
            playerX = -285f;
            playerJumpY = 0f;
            playerVelY = 0f;
            playerSwingPose = 0;
            playerSwingTimer = 0f;

            oppX = 285f;
            oppJumpY = 0f;
            oppVelY = 0f;
            oppSwingTimer = 0f;

            calloutTimer = 0f;
            if (centerCalloutText != null) centerCalloutText.text = "";
            HideBubbles();
            RefreshScoreHud();
            SetupServe(playerServes: true);
            ApplyFighterTransforms();

            matchState = MatchState.Intro;
            string oppName = activeOppKind == OpponentKind.Girl ? "Nữ sinh KHTN" : "Chú tập thể dục";
            shell.ShowIntro(
                "CẦU LÔNG HỒ SINH THÁI · 1V1",
                $"• Đối thủ hôm nay: <b>{oppName}</b>\n" +
                "• <b>[A / D]</b> di chuyển · <b>[J / Click trái]</b> đánh bổng · <b>[Space / K]</b> nhảy đập\n" +
                "• Chạm <b>5 điểm</b> trước để thắng",
                BeginMatch);
        }

        void BeginMatch()
        {
            shell?.HideIntro();
            SetupServe(playerServes: true);
            matchState = MatchState.PlayerServe;
            ShowOppBubble("Đánh chạm 5 nhé!", 1.8f);
        }

        /// <summary>Hàm phục vụ verifier / chụp ảnh Unity nhanh đúng trạng thái giữa pha đập cầu.</summary>
        public void PrepareShowcaseForTesting()
        {
            if (!IsRunning) return;
            shell?.HideIntro();
            playerScore = 3;
            oppScore = 2;
            playerX = -195f;
            playerJumpY = 48f;
            playerVelY = 60f;
            playerSwingPose = 3;
            playerSwingTimer = 0.25f;

            oppX = 250f;
            oppJumpY = 0f;
            oppSwingTimer = 0f;

            shuttleX = 28f;
            shuttleY = -58f;
            shuttleVx = 420f;
            shuttleVy = -70f;
            shuttleIsSmash = true;
            shuttleLastHitByPlayer = true;

            matchState = MatchState.Rally;
            if (servePromptRoot != null) servePromptRoot.SetActive(false);
            if (centerCalloutText != null)
            {
                centerCalloutText.text = "ĐẬP CẦU!";
                centerCalloutText.color = new Color(1f, 0.80f, 0.14f, 1f);
                calloutTimer = 2.0f;
            }
            if (shuttleRt != null)
            {
                float deg = Mathf.Atan2(shuttleVy, shuttleVx) * Mathf.Rad2Deg + 180f;
                shuttleRt.localRotation = Quaternion.Euler(0f, 0f, deg);
            }
            ShowPlayerBubble("Đỡ này!", 2.5f);
            ShowOppBubble("Cẩn thận quá!", 2.5f);
            RefreshScoreHud();
            ApplyFighterTransforms();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            playerScore = PointsToWin;
            oppScore = 2;
            RefreshScoreHud();
            FinishMatch();
            shell?.ConfirmResultForTesting();
        }

        void SetupServe(bool playerServes)
        {
            playerJumpY = 0f;
            playerVelY = 0f;
            playerSwingPose = 0;
            playerSwingTimer = 0f;
            oppJumpY = 0f;
            oppVelY = 0f;
            oppSwingTimer = 0f;
            shotHitThisSwing = false;
            shuttleIsSmash = false;
            shuttlePassedNet = false;

            if (playerServes)
            {
                playerX = -295f;
                oppX = 295f;
                oppDesiredX = oppX;
                shuttleX = playerX + 62f;
                shuttleY = FloorY + 78f;
                shuttleVx = 0f;
                shuttleVy = 0f;
                matchState = MatchState.PlayerServe;
                if (servePromptRoot != null) servePromptRoot.SetActive(true);
            }
            else
            {
                playerX = -285f;
                oppX = 315f;
                oppDesiredX = oppX;
                shuttleX = oppX - 62f;
                shuttleY = FloorY + 78f;
                shuttleVx = 0f;
                shuttleVy = 0f;
                stateTimer = 0.72f;
                matchState = MatchState.OppServe;
                if (servePromptRoot != null) servePromptRoot.SetActive(false);
            }
            ApplyFighterTransforms();
        }

        void Update()
        {
            if (!IsRunning || waitingResult) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            float dt = Mathf.Min(0.035f, Time.unscaledDeltaTime);
            TickTransientTimers(dt);

            if (matchState == MatchState.Intro)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    BeginMatch();
                return;
            }

            UpdatePlayerControl(dt);
            UpdateOpponentAi(dt);

            if (matchState == MatchState.PlayerServe)
            {
                shuttleX = playerX + 60f;
                shuttleY = FloorY + 78f + Mathf.Sin(Time.unscaledTime * 4.5f) * 5f;
                shuttleVx = 0f;
                shuttleVy = 0f;
                if (shuttleRt != null) shuttleRt.localRotation = Quaternion.Euler(0f, 0f, -150f);
            }
            else if (matchState == MatchState.OppServe)
            {
                shuttleX = oppX - 60f;
                shuttleY = FloorY + 78f + Mathf.Sin(Time.unscaledTime * 4.5f) * 4f;
                if (shuttleRt != null) shuttleRt.localRotation = Quaternion.Euler(0f, 0f, -20f);
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    PerformOpponentShot(isServe: true);
                    matchState = MatchState.Rally;
                }
            }
            else if (matchState == MatchState.Rally)
            {
                StepShuttlePhysics(dt);
                CheckPlayerHitConnection();
                CheckOpponentHitConnection();
            }
            else if (matchState == MatchState.PointPause)
            {
                stateTimer -= dt;
                if (stateTimer <= 0f)
                {
                    if (playerScore >= PointsToWin || oppScore >= PointsToWin)
                        FinishMatch();
                    else
                        SetupServe(playerServes: shuttleLastHitByPlayer);
                }
            }

            ApplyFighterTransforms();
        }

        void TickTransientTimers(float dt)
        {
            if (calloutTimer > 0f)
            {
                calloutTimer -= dt;
                if (calloutTimer <= 0f && centerCalloutText != null)
                    centerCalloutText.text = "";
            }
            if (playerBubbleTimer > 0f)
            {
                playerBubbleTimer -= dt;
                if (playerBubbleTimer <= 0f && playerBubbleGo != null)
                    playerBubbleGo.SetActive(false);
            }
            if (oppBubbleTimer > 0f)
            {
                oppBubbleTimer -= dt;
                if (oppBubbleTimer <= 0f && oppBubbleGo != null)
                    oppBubbleGo.SetActive(false);
            }
            if (flashTimer > 0f)
            {
                flashTimer -= dt;
                if (swingFlashImg != null)
                {
                    float t = Mathf.Clamp01(flashTimer / 0.20f);
                    swingFlashImg.color = new Color(1f, 0.90f, 0.36f, t * 0.78f);
                    if (swingFlashRt != null)
                    {
                        float s = Mathf.Lerp(1.35f, 0.70f, t);
                        swingFlashRt.localScale = new Vector3(s, s, 1f);
                    }
                }
            }
            else if (swingFlashImg != null)
            {
                swingFlashImg.color = new Color(1f, 0.90f, 0.36f, 0f);
            }
        }

        void UpdatePlayerControl(float dt)
        {
            float moveInput = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveInput -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveInput += 1f;

            if (matchState == MatchState.PlayerServe || matchState == MatchState.Rally || matchState == MatchState.OppServe)
            {
                playerX = Mathf.Clamp(playerX + moveInput * PlayerMoveSpeed * dt, PlayerMinX, PlayerMaxX);
            }

            if (playerJumpY > 0f || playerVelY > 0f)
            {
                playerVelY -= PlayerGravity * dt;
                playerJumpY += playerVelY * dt;
                if (playerJumpY <= 0f)
                {
                    playerJumpY = 0f;
                    playerVelY = 0f;
                }
            }

            if (playerSwingTimer > 0f)
                playerSwingTimer -= dt;

            bool pressClear = Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow);
            bool pressSmash = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.X);

            if (!pressClear && !pressSmash && Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    pressClear = true;
            }
            if (!pressSmash && Input.GetMouseButtonDown(1))
                pressSmash = true;

            if (pressSmash)
                TriggerPlayerSwing(isSmash: true);
            else if (pressClear)
                TriggerPlayerSwing(isSmash: false);

            // Resolve visible character sprite frame (0=Ready, 1=Run, 2=Clear, 3=JumpSmash)
            if (playerJumpY > 4f)
            {
                playerSwingPose = 3;
            }
            else if (playerSwingTimer > 0f)
            {
                playerSwingPose = swingRequestedSmash ? 3 : 2;
            }
            else if (Mathf.Abs(moveInput) > 0.1f && matchState != MatchState.PointPause)
            {
                playerRunTimer += dt;
                playerSwingPose = ((int)(playerRunTimer / 0.105f) % 2 == 0) ? 1 : 0;
            }
            else
            {
                playerSwingPose = 0;
            }
        }

        void TriggerPlayerSwing(bool isSmash)
        {
            if (matchState == MatchState.PointPause || matchState == MatchState.Result || matchState == MatchState.Intro)
                return;

            if (matchState == MatchState.PlayerServe)
            {
                if (servePromptRoot != null) servePromptRoot.SetActive(false);
                if (isSmash && playerJumpY <= 2f)
                    playerVelY = JumpInitialVel * 0.72f;
                swingRequestedSmash = isSmash;
                playerSwingTimer = 0.28f;
                shotHitThisSwing = true;
                FirePlayerShot(isServe: true, asSmash: false);
                matchState = MatchState.Rally;
                return;
            }

            if (matchState != MatchState.Rally) return;

            swingRequestedSmash = isSmash;
            playerSwingTimer = isSmash ? 0.34f : 0.25f;
            shotHitThisSwing = false;

            if (isSmash && playerJumpY <= 4f)
                playerVelY = JumpInitialVel;

            CheckPlayerHitConnection();
        }

        void CheckPlayerHitConnection()
        {
            if (matchState != MatchState.Rally || playerSwingTimer <= 0f || shotHitThisSwing)
                return;

            if (shuttleLastHitByPlayer && shuttleX < -10f)
                return; // already hit forward; wait for return

            float strikeOriginX = playerX + 44f;
            float strikeOriginY = FloorY + playerJumpY + 86f;
            float dx = shuttleX - strikeOriginX;
            float dy = shuttleY - strikeOriginY;

            if (Mathf.Abs(dx) <= 108f && Mathf.Abs(dy) <= 102f)
            {
                shotHitThisSwing = true;
                bool useSmash = swingRequestedSmash && (playerJumpY > 14f || shuttleY >= FloorY + 68f);
                FirePlayerShot(isServe: false, asSmash: useSmash);
            }
        }

        void FirePlayerShot(bool isServe, bool asSmash)
        {
            shuttleLastHitByPlayer = true;
            shuttlePassedNet = false;
            shuttleIsSmash = asSmash;

            float holdDir = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) holdDir = -1f;
            else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) holdDir = 1f;

            float landingX;
            float flightT;
            if (asSmash)
            {
                landingX = UnityEngine.Random.Range(235f, 395f);
                flightT = UnityEngine.Random.Range(0.56f, 0.68f);
                shuttleDragX = 0.42f;
                SpawnFlash(new Vector2(playerX + 52f, FloorY + playerJumpY + 102f));
                ShowCallout("ĐẬP CẦU!", new Color(1f, 0.86f, 0.26f, 1f), 0.72f);
                MinigameAudioController.EnsureInstance()?.PlayAlertWhistle();
            }
            else if (isServe)
            {
                landingX = UnityEngine.Random.Range(250f, 360f);
                flightT = 1.25f;
                shuttleDragX = 0.65f;
                MinigameAudioController.EnsureInstance()?.PlayPop();
            }
            else
            {
                // Holding forward [D] pushes a snappy drop shot; default/back hits a deep clear
                landingX = holdDir > 0.1f
                    ? UnityEngine.Random.Range(145f, 230f)
                    : UnityEngine.Random.Range(295f, 435f);
                flightT = holdDir > 0.1f ? 0.96f : 1.32f;
                shuttleDragX = 0.68f;
                SpawnFlash(new Vector2(playerX + 48f, FloorY + playerJumpY + 86f));
                MinigameAudioController.EnsureInstance()?.PlayPop();
            }

            SolveBallisticVelocity(shuttleX, shuttleY, landingX, FloorY + 12f, flightT, shuttleDragX, out shuttleVx, out shuttleVy);
            PlanOpponentReturn();
        }

        void PlanOpponentReturn()
        {
            oppReactDelay = shuttleIsSmash ? 0.16f : 0.10f;
            float landingGuess = EstimateLandingX();
            oppDesiredX = Mathf.Clamp(landingGuess + UnityEngine.Random.Range(-18f, 18f), OppMinX, OppMaxX);

            float travelDist = Mathf.Abs(oppDesiredX - oppX);
            if (shuttleIsSmash)
                oppMissPlanned = (travelDist > 125f) || UnityEngine.Random.value < 0.34f;
            else
                oppMissPlanned = travelDist > 265f && UnityEngine.Random.value < 0.18f;
        }

        float EstimateLandingX()
        {
            float sx = shuttleX;
            float sy = shuttleY;
            float vx = shuttleVx;
            float vy = shuttleVy;
            const float step = 0.03f;
            for (int i = 0; i < 90; i++)
            {
                vx *= Mathf.Exp(-shuttleDragX * step);
                vy = vy * Mathf.Exp(-0.68f * step) - ShuttleGravity * step;
                sx += vx * step;
                sy += vy * step;
                if (sy <= FloorY + 58f) break;
            }
            return sx;
        }

        void UpdateOpponentAi(float dt)
        {
            if (oppJumpY > 0f || oppVelY > 0f)
            {
                oppVelY -= PlayerGravity * dt;
                oppJumpY += oppVelY * dt;
                if (oppJumpY <= 0f) { oppJumpY = 0f; oppVelY = 0f; }
            }
            if (oppSwingTimer > 0f) oppSwingTimer -= dt;

            if (matchState != MatchState.Rally) return;

            if (oppReactDelay > 0f)
            {
                oppReactDelay -= dt;
                return;
            }

            float target = (shuttleLastHitByPlayer && shuttleVx > 0f) ? oppDesiredX : 280f;
            if (oppMissPlanned && shuttleLastHitByPlayer)
                target = oppX < target ? target - 115f : target + 115f; // slightly out of reach

            target = Mathf.Clamp(target, OppMinX, OppMaxX);
            float delta = target - oppX;
            if (Mathf.Abs(delta) > 4f)
            {
                float step = Mathf.Sign(delta) * Mathf.Min(Mathf.Abs(delta), OppMoveSpeed * dt);
                oppX = Mathf.Clamp(oppX + step, OppMinX, OppMaxX);
            }
        }

        void CheckOpponentHitConnection()
        {
            if (!shuttleLastHitByPlayer || shuttleVx <= 0f) return;
            if (oppMissPlanned) return;

            float dx = shuttleX - (oppX - 42f);
            float dy = shuttleY - (FloorY + oppJumpY + 86f);
            if (Mathf.Abs(dx) <= 92f && Mathf.Abs(dy) <= 92f && shuttleX >= OppMinX - 24f)
            {
                PerformOpponentShot(isServe: false);
            }
        }

        void PerformOpponentShot(bool isServe)
        {
            shuttleLastHitByPlayer = false;
            shuttlePassedNet = false;
            shuttleIsSmash = !isServe && shuttleY >= FloorY + 95f && UnityEngine.Random.value < 0.25f;
            oppSwingTimer = 0.28f;
            if (shuttleIsSmash && oppJumpY <= 2f)
                oppVelY = JumpInitialVel * 0.6f;

            float landingX;
            float flightT;
            if (isServe)
            {
                landingX = UnityEngine.Random.Range(-340f, -210f);
                flightT = 1.32f;
                shuttleDragX = 0.66f;
                ShowOppBubble("Giao cầu đây!", 1.2f);
            }
            else if (shuttleIsSmash)
            {
                landingX = UnityEngine.Random.Range(-360f, -195f);
                flightT = 0.78f;
                shuttleDragX = 0.48f;
                ShowOppBubble("Chịu nổi không!", 1.1f);
            }
            else
            {
                bool dropShot = UnityEngine.Random.value < 0.30f;
                landingX = dropShot
                    ? UnityEngine.Random.Range(-190f, -120f)
                    : UnityEngine.Random.Range(-415f, -255f);
                flightT = dropShot ? 1.05f : 1.38f;
                shuttleDragX = 0.68f;
            }

            SpawnFlash(new Vector2(oppX - 48f, FloorY + oppJumpY + 90f));
            MinigameAudioController.EnsureInstance()?.PlayClick();
            SolveBallisticVelocity(shuttleX, shuttleY, landingX, FloorY + 12f, flightT, shuttleDragX, out shuttleVx, out shuttleVy);
        }

        static void SolveBallisticVelocity(
            float x0, float y0, float xTarget, float yTarget, float duration, float dragX,
            out float vx0, out float vy0)
        {
            // Horizontal displacement under exp(-dragX * t)
            float decay = 1f - Mathf.Exp(-dragX * duration);
            float effX = decay > 0.001f ? (decay / dragX) : duration;
            vx0 = (xTarget - x0) / effX;

            // Initial vertical solve using simplified gravity integral
            vy0 = (yTarget - y0 + 0.5f * ShuttleGravity * duration * duration) / duration;

            // Guarantee trajectory crosses x = 0 comfortably ABOVE net top tape!
            if (Mathf.Abs(vx0) > 1f)
            {
                float netFrac = (0f - x0) / (xTarget - x0);
                if (netFrac > 0.02f && netFrac < 0.98f)
                {
                    float tNet = duration * netFrac;
                    float yNet = y0 + vy0 * tNet - 0.5f * ShuttleGravity * tNet * tNet;
                    float minSafeY = NetTopY + 26f;
                    if (yNet < minSafeY)
                        vy0 += (minSafeY - yNet) / Mathf.Max(0.12f, tNet);
                }
            }
        }

        void StepShuttlePhysics(float dt)
        {
            float prevX = shuttleX;
            shuttleVx *= Mathf.Exp(-shuttleDragX * dt);
            shuttleVy = shuttleVy * Mathf.Exp(-0.55f * dt) - ShuttleGravity * dt;

            shuttleX += shuttleVx * dt;
            shuttleY += shuttleVy * dt;

            if (shuttleRt != null)
            {
                float deg = Mathf.Atan2(shuttleVy, shuttleVx) * Mathf.Rad2Deg + 180f;
                shuttleRt.localRotation = Quaternion.Euler(0f, 0f, deg);
            }

            // Center net intersection check
            if (!shuttlePassedNet && ((prevX < 0f && shuttleX >= 0f) || (prevX > 0f && shuttleX <= 0f)))
            {
                if (shuttleY < NetTopY - 4f)
                {
                    ScorePoint(playerGetsPoint: !shuttleLastHitByPlayer, reason: "Vướng lưới!");
                    return;
                }
                shuttlePassedNet = true;
            }

            // Court floor landing check
            if (shuttleY <= FloorY + 12f)
            {
                shuttleY = FloorY + 12f;
                bool inBoundsPlayerSide = shuttleX < 0f && shuttleX >= -510f;
                bool inBoundsOppSide = shuttleX >= 0f && shuttleX <= 510f;

                if (inBoundsPlayerSide)
                    ScorePoint(playerGetsPoint: false, reason: "Đối thủ ghi điểm!");
                else if (inBoundsOppSide)
                    ScorePoint(playerGetsPoint: true, reason: "Ăn điểm!");
                else
                    ScorePoint(playerGetsPoint: !shuttleLastHitByPlayer, reason: "Cầu ra ngoài!");
            }
        }

        void ScorePoint(bool playerGetsPoint, string reason)
        {
            matchState = MatchState.PointPause;
            stateTimer = 1.05f;
            if (servePromptRoot != null) servePromptRoot.SetActive(false);

            if (playerGetsPoint)
            {
                playerScore++;
                ShowCallout(reason, new Color(0.38f, 0.96f, 0.56f, 1f), 0.95f);
                ShowPlayerBubble(shuttleIsSmash ? "Đập cháy sân!" : "Tuyệt!", 1.15f);
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
            }
            else
            {
                oppScore++;
                ShowCallout(reason, new Color(1f, 0.52f, 0.44f, 1f), 0.95f);
                ShowOppBubble("Một điểm nữa!", 1.15f);
                MinigameAudioController.EnsureInstance()?.PlayFail();
            }

            RefreshScoreHud();
        }

        void FinishMatch()
        {
            matchState = MatchState.Result;
            waitingResult = true;
            if (servePromptRoot != null) servePromptRoot.SetActive(false);

            var q = ActiveQuest;
            bool won = playerScore >= PointsToWin;
            if (won)
            {
                pendingResult = MinigameResult.Success(q.questId,
                    $"Thắng cầu lông Công viên ({playerScore}-{oppScore})! +{q.rewardCoins} Xu & +{q.rewardMaxStaminaBonus:0} Max Thể lực!");

                string rank = oppScore <= 2 ? "RANK S" : "RANK A";
                Color col = oppScore <= 2 ? new Color(0.92f, 0.62f, 0.12f, 1f) : new Color(0.18f, 0.60f, 0.28f, 1f);
                shell.ShowResult(rank, col, "THẮNG ĐẸP TẠI HỒ SINH THÁI!",
                    $"Tỉ số: <b>{playerScore} - {oppScore}</b>\nThưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardMaxStaminaBonus:0} Max Thể lực</b>",
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId,
                    $"Thua cầu lông Công viên ({playerScore}-{oppScore}) — rèn thêm nhé!");
                shell.ShowResult("THUA", new Color(0.58f, 0.26f, 0.24f, 1f), "HẾT SET ĐẤU!",
                    $"Tỉ số chung cuộc: <b>{playerScore} - {oppScore}</b>\nCần chạm <b>5 điểm</b> để nhận thưởng Max Thể lực.",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void ApplyFighterTransforms()
        {
            if (playerRt != null)
                playerRt.anchoredPosition = new Vector2(playerX, FloorY + playerJumpY);
            if (playerImg != null && playerPoseSets[playerVariantIndex] != null)
            {
                var sp = playerPoseSets[playerVariantIndex][Mathf.Clamp(playerSwingPose, 0, 3)];
                if (sp != null) playerImg.sprite = sp;
            }
            if (playerShadowRt != null)
            {
                float shrink = Mathf.Clamp(1f - playerJumpY / 160f, 0.55f, 1f);
                playerShadowRt.anchoredPosition = new Vector2(playerX, FloorY + 4f);
                playerShadowRt.localScale = new Vector3(shrink, shrink, 1f);
            }

            if (oppRt != null)
                oppRt.anchoredPosition = new Vector2(oppX, FloorY + oppJumpY);
            if (oppImg != null && oppPoseSets[(int)activeOppKind] != null)
            {
                int oPose = (oppSwingTimer > 0f || oppJumpY > 4f) ? 1 : 0;
                var sp = oppPoseSets[(int)activeOppKind][oPose];
                if (sp != null) oppImg.sprite = sp;
            }
            if (oppShadowRt != null)
            {
                float shrink = Mathf.Clamp(1f - oppJumpY / 160f, 0.55f, 1f);
                oppShadowRt.anchoredPosition = new Vector2(oppX, FloorY + 4f);
                oppShadowRt.localScale = new Vector3(shrink, shrink, 1f);
            }

            if (shuttleRt != null)
                shuttleRt.anchoredPosition = new Vector2(shuttleX, shuttleY);
        }

        void RefreshScoreHud()
        {
            string oppLabel = activeOppKind == OpponentKind.Girl ? "NỮ SINH" : "CHÚ BÁC";
            if (scoreTitleText != null)
                scoreTitleText.text = $"BẠN  {playerScore}  :  {oppScore}  {oppLabel}";

            for (int i = 0; i < PointsToWin; i++)
            {
                if (playerDotImgs[i] != null)
                    playerDotImgs[i].color = i < playerScore
                        ? new Color(0.28f, 0.88f, 0.48f, 1f)
                        : new Color(0.26f, 0.36f, 0.34f, 0.80f);
                if (oppDotImgs[i] != null)
                    oppDotImgs[i].color = i < oppScore
                        ? new Color(0.96f, 0.42f, 0.34f, 1f)
                        : new Color(0.26f, 0.36f, 0.34f, 0.80f);
            }
        }

        void SpawnFlash(Vector2 stagePos)
        {
            flashTimer = 0.20f;
            if (swingFlashRt != null)
                swingFlashRt.anchoredPosition = stagePos;
        }

        void ShowCallout(string text, Color color, float duration)
        {
            calloutTimer = duration;
            if (centerCalloutText != null)
            {
                centerCalloutText.text = text;
                centerCalloutText.color = color;
            }
        }

        void ShowPlayerBubble(string msg, float duration)
        {
            playerBubbleTimer = duration;
            if (playerBubbleTxt != null) playerBubbleTxt.text = msg;
            if (playerBubbleGo != null) playerBubbleGo.SetActive(true);
        }

        void ShowOppBubble(string msg, float duration)
        {
            oppBubbleTimer = duration;
            if (oppBubbleTxt != null) oppBubbleTxt.text = msg;
            if (oppBubbleGo != null) oppBubbleGo.SetActive(true);
        }

        void HideBubbles()
        {
            playerBubbleTimer = 0f;
            oppBubbleTimer = 0f;
            if (playerBubbleGo != null) playerBubbleGo.SetActive(false);
            if (oppBubbleGo != null) oppBubbleGo.SetActive(false);
        }

        protected override void OnMinigameCleanup()
        {
            matchState = MatchState.Idle;
            waitingResult = false;
            HideBubbles();
            if (servePromptRoot != null) servePromptRoot.SetActive(false);
            if (shell != null) shell.HideAll();
        }
    }
}
