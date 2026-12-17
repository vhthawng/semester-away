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
    /// RQ-10: Trà đá vỉa hè (Animated seated banter + Urban Patrol chase escape).
    /// Renders an illustrated 32-bit Saigon street with real VinBus 08 shelter/bus,
    /// sidewalk drink cart &amp; table, dorm entrance, seated student stool animation, and animated patrol chasers.
    /// </summary>
    public sealed class RQ10_StreetIcedTeaMinigame : MinigameBase
    {
        struct TeaRound
        {
            public string friendLine;
            public string[] cards;
            public int trendIndex;
        }

        static readonly TeaRound[] Rounds =
        {
            new TeaRound
            {
                friendLine = "\"Ê mới đầu kỳ mà bài tập dồn dập quá trời, bồ nói câu gì xốc tinh thần coi!\"",
                cards = new[]
                {
                    "\"Qua môn 5.0 là nhẹ đầu rồi, tối cày xong đi làm ly trà tắc xả hơi!\"",
                    "\"Chắc tụi mình đọc thuộc lòng 200 trang nội quy ký túc xá quá.\"",
                    "\"Nghe đồn tối nay Thủ Đức có tuyết rơi đó bồ.\""
                },
                trendIndex = 0
            },
            new TeaRound
            {
                friendLine = "\"Ê coi chừng đầu hẻm hay có xe Trật tự đô thị chạy tuần đó nha, lỡ hú còi là tính sao?\"",
                cards = new[]
                {
                    "\"Ngồi im uống tiếp cho hết ly luôn sợ gì.\"",
                    "\"Đứng dậy lẹ rồi chạy thẳng ra trạm VinBus 08 hoặc chui vô Phòng trọ P.204!\"",
                    "\"Hỏi mấy chú coi chừng nào có chuyến xe về quê.\""
                },
                trendIndex = 1
            }
        };

        const float PlayerRunSpeed = 275f;
        const float PatrolChaseSpeed = 148f;
        const float CatchRadius = 38f;
        const float EscapeThresholdX = 310f;

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;

        UiLayeredCharacterAvatar playerAvatar;
        UiLayeredCharacterAvatar friendAvatar;
        UiLayeredCharacterAvatar patrolOfficerA;
        UiLayeredCharacterAvatar patrolOfficerB;
        RectTransform playerRt;
        RectTransform patrolARt;
        RectTransform patrolBRt;

        GameObject banterPanel;
        TextMeshProUGUI promptText;
        Button[] cardButtons = new Button[3];
        TextMeshProUGUI[] cardLabels = new TextMeshProUGUI[3];

        GameObject chaseHudBar;
        TextMeshProUGUI statusText;
        TextMeshProUGUI chaseHintText;
        Button standUpButton;

        enum Phase { Intro, BanterSeated, PatrolChase, Result }
        Phase phase;

        Vector2 playerPos;
        Vector2 patrolAPos;
        Vector2 patrolBPos;
        int roundIdx;
        int trendHits;
        bool playerSeated;
        bool patrolActive;
        bool waitingResult;

        static readonly Vector2 TableSeatPos = new Vector2(-34f, -18f);

        public bool IsPatrolAlertActive => patrolActive;
        public bool IsPlayerSeated => playerSeated;
        public bool HasVisiblePeople =>
            playerAvatar != null && friendAvatar != null && patrolOfficerA != null && patrolOfficerB != null
            && (appearanceCatalog == null
                || (playerAvatar.HasValidSprites && friendAvatar.HasValidSprites && patrolOfficerA.HasValidSprites));

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite icedTeaSp,
            CharacterAppearanceCatalog catalog = null,
            Sprite busShelterSp = null, Sprite busVehicleSp = null, Sprite drinkCartSp = null,
            Sprite cafeTableSp = null, Sprite dormBuildingSp = null, Sprite sidewalkTileSp = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ10_StreetIcedTea",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.22f, 0.25f, 0.28f, 1f);
            shell.SetHeader("Q10 · TRÀ ĐÁ VỈA HÈ & TRỐN TRẬT TỰ ĐÔ THỊ",
                "Ngồi ghế uống trà đá nói chuyện -> Khi còi hú hãy đứng dậy chạy ra [VinBus 08] hoặc [Phòng trọ P.204]!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Road stripes on bottom asphalt + tiled Saigon sidewalk across center!
            var roadLine = UiFactory.CreatePanel("RoadCenterLine", stage, new Color(0.92f, 0.84f, 0.42f, 0.55f), null, false);
            roadLine.rectTransform.anchorMin = new Vector2(0.02f, 0.07f);
            roadLine.rectTransform.anchorMax = new Vector2(0.98f, 0.085f);
            roadLine.rectTransform.offsetMin = Vector2.zero;
            roadLine.rectTransform.offsetMax = Vector2.zero;

            var curb = UiFactory.CreatePanel("SidewalkCurb", stage, new Color(0.54f, 0.52f, 0.48f, 1f), null, false);
            curb.rectTransform.anchorMin = new Vector2(0f, 0.14f);
            curb.rectTransform.anchorMax = new Vector2(1f, 0.86f);
            curb.rectTransform.offsetMin = Vector2.zero;
            curb.rectTransform.offsetMax = Vector2.zero;

            var sidewalk = UiFactory.CreatePanel("SidewalkFloor", stage,
                sidewalkTileSp != null ? new Color(0.92f, 0.88f, 0.80f, 1f) : new Color(0.76f, 0.72f, 0.64f, 1f),
                sidewalkTileSp, false);
            if (sidewalkTileSp != null) sidewalk.type = Image.Type.Tiled;
            sidewalk.rectTransform.anchorMin = new Vector2(0f, 0.17f);
            sidewalk.rectTransform.anchorMax = new Vector2(1f, 0.83f);
            sidewalk.rectTransform.offsetMin = Vector2.zero;
            sidewalk.rectTransform.offsetMax = Vector2.zero;

            var sPill = UiFactory.CreatePanel("StatusPill", stage, new Color(0.14f, 0.10f, 0.08f, 0.90f), roundedSp, false);
            sPill.rectTransform.anchorMin = sPill.rectTransform.anchorMax = sPill.rectTransform.pivot = new Vector2(0.5f, 1f);
            sPill.rectTransform.anchoredPosition = new Vector2(0f, -10f);
            sPill.rectTransform.sizeDelta = new Vector2(560f, 32f);
            statusText = UiFactory.CreateText("StatusText", sPill.transform, "Pha 1/2 · Ngồi chém gió quán trà đá",
                bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(statusText.rectTransform, 8f, 2f, 8f, 2f);

            // Left Escape: Real 32-bit VinBus 08 Shelter + Electric Bus
            var busZone = UiFactory.CreatePanel("VinBus08EscapeZone", stage, new Color(0.14f, 0.56f, 0.32f, 0.34f), roundedSp, false);
            busZone.rectTransform.anchorMin = busZone.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            busZone.rectTransform.anchoredPosition = new Vector2(-362f, -6f);
            busZone.rectTransform.sizeDelta = new Vector2(138f, 210f);

            if (busShelterSp != null)
            {
                var shImg = UiFactory.CreatePanel("BusShelterArt", busZone.transform, Color.white, busShelterSp, false);
                shImg.preserveAspect = true;
                shImg.rectTransform.anchorMin = shImg.rectTransform.anchorMax = new Vector2(0.5f, 0.64f);
                shImg.rectTransform.sizeDelta = new Vector2(118f, 88f);
            }
            if (busVehicleSp != null)
            {
                var busImg = UiFactory.CreatePanel("VinBusArt", busZone.transform, Color.white, busVehicleSp, false);
                busImg.preserveAspect = true;
                busImg.rectTransform.anchorMin = busImg.rectTransform.anchorMax = new Vector2(0.5f, 0.24f);
                busImg.rectTransform.sizeDelta = new Vector2(128f, 64f);
            }

            var busBadge = UiFactory.CreatePanel("BusEscapeBadge", busZone.transform, new Color(0.12f, 0.44f, 0.24f, 0.92f), roundedSp, false);
            busBadge.rectTransform.anchorMin = busBadge.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            busBadge.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            busBadge.rectTransform.sizeDelta = new Vector2(134f, 44f);
            var busLbl = UiFactory.CreateText("BusEscapeLbl", busBadge.transform, "TRẠM VINBUS 08\n(<- Chạy tới trốn)",
                bodyBold, 11.5f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(busLbl.rectTransform, 4f, 2f, 4f, 2f);

            // Right Escape: Real 32-bit HCMC Dormitory Building P.204
            var dormZone = UiFactory.CreatePanel("DormP204EscapeZone", stage, new Color(0.56f, 0.34f, 0.16f, 0.36f), roundedSp, false);
            dormZone.rectTransform.anchorMin = dormZone.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dormZone.rectTransform.anchoredPosition = new Vector2(362f, -6f);
            dormZone.rectTransform.sizeDelta = new Vector2(138f, 210f);

            if (dormBuildingSp != null)
            {
                var dormArt = UiFactory.CreatePanel("DormBuildingArt", dormZone.transform, Color.white, dormBuildingSp, false);
                dormArt.preserveAspect = true;
                dormArt.rectTransform.anchorMin = dormArt.rectTransform.anchorMax = new Vector2(0.5f, 0.44f);
                dormArt.rectTransform.sizeDelta = new Vector2(134f, 152f);
            }

            var dormBadge = UiFactory.CreatePanel("DormEscapeBadge", dormZone.transform, new Color(0.45f, 0.25f, 0.10f, 0.94f), roundedSp, false);
            dormBadge.rectTransform.anchorMin = dormBadge.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            dormBadge.rectTransform.anchoredPosition = new Vector2(0f, 12f);
            dormBadge.rectTransform.sizeDelta = new Vector2(134f, 44f);
            var dormLbl = UiFactory.CreateText("DormEscapeLbl", dormBadge.transform, "PHÒNG TRỌ P.204\n(Chạy vào trốn ->)",
                bodyBold, 11.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(dormLbl.rectTransform, 4f, 2f, 4f, 2f);

            // Center Quán Trà Đá Vỉa Hè: Drink Cart + Plastic Stools + Cafe Table + Iced Tea
            if (drinkCartSp != null)
            {
                var cartImg = UiFactory.CreatePanel("DrinkCartArt", stage, Color.white, drinkCartSp, false);
                cartImg.preserveAspect = true;
                cartImg.rectTransform.anchorMin = cartImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                cartImg.rectTransform.anchoredPosition = new Vector2(-115f, 46f);
                cartImg.rectTransform.sizeDelta = new Vector2(96f, 96f);
            }

            var leftStool = UiFactory.CreatePanel("StoolLeft", stage, new Color(0.84f, 0.22f, 0.20f, 1f), roundedSp, false);
            leftStool.rectTransform.anchorMin = leftStool.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            leftStool.rectTransform.anchoredPosition = TableSeatPos + new Vector2(-4f, 4f);
            leftStool.rectTransform.sizeDelta = new Vector2(32f, 22f);

            var rightStool = UiFactory.CreatePanel("StoolRight", stage, new Color(0.22f, 0.48f, 0.84f, 1f), roundedSp, false);
            rightStool.rectTransform.anchorMin = rightStool.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rightStool.rectTransform.anchoredPosition = new Vector2(58f, -18f);
            rightStool.rectTransform.sizeDelta = new Vector2(32f, 22f);

            if (cafeTableSp != null)
            {
                var tableArt = UiFactory.CreatePanel("SaigonCafeTableArt", stage, Color.white, cafeTableSp, false);
                tableArt.preserveAspect = true;
                tableArt.rectTransform.anchorMin = tableArt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                tableArt.rectTransform.anchoredPosition = new Vector2(12f, -2f);
                tableArt.rectTransform.sizeDelta = new Vector2(68f, 54f);
            }
            else
            {
                var teaTable = UiFactory.CreatePanel("TeaTableBlue", stage, new Color(0.22f, 0.52f, 0.84f, 1f), roundedSp, false);
                teaTable.rectTransform.anchorMin = teaTable.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                teaTable.rectTransform.anchoredPosition = new Vector2(12f, -2f);
                teaTable.rectTransform.sizeDelta = new Vector2(74f, 44f);
            }

            if (icedTeaSp != null)
            {
                var cup = UiFactory.CreatePanel("TeaCupProp", stage, Color.white, icedTeaSp, false);
                cup.preserveAspect = true;
                cup.rectTransform.anchorMin = cup.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                cup.rectTransform.anchoredPosition = new Vector2(12f, 10f);
                cup.rectTransform.sizeDelta = new Vector2(30f, 30f);
            }

            // Friend & Player avatars (start seated on plastic stools!)
            friendAvatar = UiLayeredCharacterAvatar.Create(stage, "TeaFriendAvatar", new Vector2(68f, 76f));
            var fRt = friendAvatar.GetComponent<RectTransform>();
            fRt.anchorMin = fRt.anchorMax = new Vector2(0.5f, 0.5f);
            fRt.anchoredPosition = new Vector2(58f, -38f);

            playerAvatar = UiLayeredCharacterAvatar.Create(stage, "TeaPlayerAvatar", new Vector2(74f, 82f));
            playerRt = playerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.anchoredPosition = TableSeatPos;

            // 2 Animated Urban Patrol Chasers
            patrolOfficerA = UiLayeredCharacterAvatar.Create(stage, "UrbanPatrolA", new Vector2(74f, 82f));
            patrolARt = patrolOfficerA.GetComponent<RectTransform>();
            patrolARt.anchorMin = patrolARt.anchorMax = new Vector2(0.5f, 0.5f);

            patrolOfficerB = UiLayeredCharacterAvatar.Create(stage, "UrbanPatrolB", new Vector2(74f, 82f));
            patrolBRt = patrolOfficerB.GetComponent<RectTransform>();
            patrolBRt.anchorMin = patrolBRt.anchorMax = new Vector2(0.5f, 0.5f);

            // Bottom Banter Card Overlay (Phase 1)
            banterPanel = new GameObject("BanterCardPanel", typeof(RectTransform));
            banterPanel.transform.SetParent(stage, false);
            var bpRt = banterPanel.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0.16f, 0.02f);
            bpRt.anchorMax = new Vector2(0.84f, 0.36f);
            bpRt.offsetMin = Vector2.zero;
            bpRt.offsetMax = Vector2.zero;

            var banterBg = UiFactory.CreatePanel("BanterBox", bpRt, Color.white, sectionBoxSp, false, 1.3f);
            UiFactory.StretchFill(banterBg.rectTransform);

            promptText = UiFactory.CreateText("PromptText", banterBg.transform, "", bodyFont, 13.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            promptText.rectTransform.anchorMin = new Vector2(0.03f, 0.70f);
            promptText.rectTransform.anchorMax = new Vector2(0.97f, 0.94f);
            promptText.rectTransform.offsetMin = Vector2.zero;
            promptText.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btn = UiFactory.CreateCozyButton($"BtnTeaCard_{i}", banterBg.transform, "",
                    bodyBold, woodBtnSp, UiTheme.InkOnWood, out var lbl, 12.5f, 1.3f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.03f, 0.48f - i * 0.22f);
                rt.anchorMax = new Vector2(0.97f, 0.67f - i * 0.22f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                btn.onClick.AddListener(() => SelectCard(idx));
                cardButtons[i] = btn;
                cardLabels[i] = lbl;
            }

            // Bottom Chase Action Bar (Phase 2)
            chaseHudBar = UiFactory.CreatePanel("ChaseHudBar", stage, new Color(0.55f, 0.14f, 0.12f, 0.94f), roundedSp, false).gameObject;
            var chRt = chaseHudBar.GetComponent<RectTransform>();
            chRt.anchorMin = new Vector2(0.06f, 0.02f);
            chRt.anchorMax = new Vector2(0.94f, 0.14f);
            chRt.offsetMin = Vector2.zero;
            chRt.offsetMax = Vector2.zero;

            chaseHintText = UiFactory.CreateText("ChaseHint", chaseHudBar.transform,
                "[CÒI] TRẬT TỰ ĐÔ THỊ ĐANG LAO TỚI! Bấm [Space] đứng dậy rồi chạy bằng [WASD] ra Bus 08 / Phòng trọ!",
                bodyBold, 13f, Color.white, TextAlignmentOptions.Left);
            chaseHintText.rectTransform.anchorMin = new Vector2(0.02f, 0f);
            chaseHintText.rectTransform.anchorMax = new Vector2(0.72f, 1f);
            chaseHintText.rectTransform.offsetMin = Vector2.zero;
            chaseHintText.rectTransform.offsetMax = Vector2.zero;

            standUpButton = UiFactory.CreateCozyButton("BtnStandUpEscape", chaseHudBar.transform, "ĐỨNG DẬY CHẠY! [SPACE]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13f, 1.3f, true);
            var suRt = standUpButton.GetComponent<RectTransform>();
            suRt.anchorMin = new Vector2(0.73f, 0.12f);
            suRt.anchorMax = new Vector2(0.98f, 0.88f);
            suRt.offsetMin = Vector2.zero;
            suRt.offsetMax = Vector2.zero;
            standUpButton.onClick.AddListener(StandUpFromStool);

            chaseHudBar.SetActive(false);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SyncTeaPeople();

            roundIdx = 0;
            trendHits = 0;
            playerSeated = true;
            patrolActive = false;
            waitingResult = false;
            phase = Phase.Intro;

            playerPos = TableSeatPos;
            if (playerRt != null) playerRt.anchoredPosition = playerPos;
            playerAvatar?.SetSeated(true);
            playerAvatar?.SetFacing(2, false, 0);

            patrolOfficerA?.gameObject.SetActive(false);
            patrolOfficerB?.gameObject.SetActive(false);

            if (banterPanel != null) banterPanel.SetActive(true);
            if (chaseHudBar != null) chaseHudBar.SetActive(false);
            BindRound(0);

            shell.ShowIntro(
                "TRÀ ĐÁ VỈA HÈ — NÉ TRẬT TỰ ĐÔ THỊ",
                "- Ngồi ghế nhựa chém gió 2 lượt cùng bạn trọ để xả stress.\n" +
                "- Khi <b>Trật tự đô thị</b> chạy tới: lập tức bấm <b>[Space]</b> đứng dậy khỏi ghế rồi dùng <b>[WASD / Mũi tên]</b> chạy ra <b>VinBus 08</b> hoặc về <b>Phòng trọ P.204</b>!\n" +
                "- Trốn thoát nhận <b>+90 Xu</b> & <b>+50 Tinh thần</b>!",
                BeginPlay);
        }

        void SyncTeaPeople()
        {
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            friendAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Hùng",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN
            }, appearanceCatalog);
            friendAvatar?.SetFacing(2, true, 0);
            friendAvatar?.SetSeated(true);

            var patrolProf = new PlayerProfile
            {
                playerName = "Trật tự đô thị",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN_WHITE
            };
            patrolOfficerA?.ApplyProfile(patrolProf, appearanceCatalog);
            patrolOfficerB?.ApplyProfile(patrolProf, appearanceCatalog);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            phase = Phase.BanterSeated;
            waitingResult = false;
            BindRound(0);
        }

        public void SelectCard(int cardIndex)
        {
            if (phase != Phase.BanterSeated || waitingResult || roundIdx >= Rounds.Length) return;
            var r = Rounds[roundIdx];
            if (cardIndex == r.trendIndex)
            {
                trendHits++;
                friendAvatar?.ShowSpeechTag("Quá chuẩn luôn!", uiBodyBold, new Color(0.16f, 0.48f, 0.28f, 0.92f), 1.2f);
            }
            roundIdx++;
            if (roundIdx >= Rounds.Length)
                StartPatrolChasePhase();
            else
                BindRound(roundIdx);
        }

        void StartPatrolChasePhase()
        {
            phase = Phase.PatrolChase;
            patrolActive = true;
            playerSeated = true;
            playerAvatar?.SetSeated(true);

            if (banterPanel != null) banterPanel.SetActive(false);
            if (chaseHudBar != null) chaseHudBar.SetActive(true);
            if (standUpButton != null) standUpButton.gameObject.SetActive(true);

            patrolAPos = new Vector2(-190f, 145f);
            patrolBPos = new Vector2(190f, 145f);
            if (patrolOfficerA != null)
            {
                patrolOfficerA.gameObject.SetActive(true);
                patrolARt.anchoredPosition = patrolAPos;
                patrolOfficerA.ShowSpeechTag("Đứng lại kiểm tra!", uiBodyBold, new Color(0.75f, 0.16f, 0.14f, 0.95f), 2.5f);
            }
            if (patrolOfficerB != null)
            {
                patrolOfficerB.gameObject.SetActive(true);
                patrolBRt.anchoredPosition = patrolBPos;
            }
            if (statusText != null) statusText.text = "[CÒI!] ĐỨNG DẬY CHẠY RA VINBUS 08 HOẶC PHÒNG TRỌ!";
            shell.TriggerShake(7f, 0.22f);
        }

        public void StandUpFromStool()
        {
            if (phase != Phase.PatrolChase || !playerSeated) return;
            playerSeated = false;
            playerAvatar?.SetSeated(false);
            friendAvatar?.ShowSpeechTag("Chạy lẹ bồ ơi!", uiBodyBold, new Color(0.76f, 0.36f, 0.12f, 0.92f), 1.5f);
            if (standUpButton != null) standUpButton.gameObject.SetActive(false);
            if (chaseHintText != null)
                chaseHintText.text = "[OK] Đã đứng dậy! Dùng [WASD / Mũi tên] chạy sang TRÁI (VinBus 08) hoặc PHẢI (P.204)!";
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }
            if (waitingResult) return;

            float dt = Time.unscaledDeltaTime;

            if (phase == Phase.BanterSeated)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) SelectCard(0);
                else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectCard(1);
                else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectCard(2);
                return;
            }

            if (phase != Phase.PatrolChase) return;

            if (playerSeated && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A)
                || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D)
                || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)))
            {
                StandUpFromStool();
            }

            if (!playerSeated)
            {
                Vector2 move = Vector2.zero;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

                if (move.sqrMagnitude > 0.01f)
                {
                    move.Normalize();
                    playerPos += move * PlayerRunSpeed * dt;
                    playerPos.x = Mathf.Clamp(playerPos.x, -385f, 385f);
                    playerPos.y = Mathf.Clamp(playerPos.y, -155f, 130f);
                    if (playerRt != null) playerRt.anchoredPosition = playerPos;

                    if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                        playerAvatar?.SetFacing(2, move.x < 0f, 0);
                    else
                        playerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false, 0);
                    playerAvatar?.TickWalk(dt, 11f);
                }
                else
                {
                    playerAvatar?.ResetIdle();
                }

                if (playerPos.x <= -EscapeThresholdX)
                {
                    FinishMinigame(won: true, escapedByBus: true);
                    return;
                }
                if (playerPos.x >= EscapeThresholdX)
                {
                    FinishMinigame(won: true, escapedByBus: false);
                    return;
                }
            }

            if (StepPatrolChaser(patrolOfficerA, patrolARt, ref patrolAPos, dt)
                || StepPatrolChaser(patrolOfficerB, patrolBRt, ref patrolBPos, dt))
            {
                FinishMinigame(won: false, escapedByBus: false);
            }
        }

        bool StepPatrolChaser(UiLayeredCharacterAvatar officer, RectTransform rt, ref Vector2 pos, float dt)
        {
            if (officer == null || !officer.gameObject.activeSelf) return false;
            Vector2 delta = playerPos - pos;
            if (delta.magnitude <= CatchRadius) return true;

            pos = Vector2.MoveTowards(pos, playerPos, PatrolChaseSpeed * dt);
            if (rt != null) rt.anchoredPosition = pos;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                officer.SetFacing(2, delta.x < 0f, 0);
            else
                officer.SetFacing(delta.y > 0f ? 1 : 0, false, 0);
            officer.TickWalk(dt, 14f);
            return false;
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            playerSeated = false;
            patrolActive = false;
            playerAvatar?.SetSeated(false);
            playerPos = new Vector2(-EscapeThresholdX - 20f, -20f);
            if (playerRt != null) playerRt.anchoredPosition = playerPos;
            FinishMinigame(won: true, escapedByBus: true);
            shell?.ConfirmResultForTesting();
        }

        void BindRound(int idx)
        {
            var r = Rounds[idx];
            if (statusText != null) statusText.text = $"Pha 1/2 · Chém gió trà đá (Lượt {idx + 1}/{Rounds.Length})";
            if (promptText != null) promptText.text = r.friendLine;
            for (int i = 0; i < 3; i++)
            {
                if (cardLabels[i] != null) cardLabels[i].text = $"[{i + 1}] {r.cards[i]}";
            }
        }

        void FinishMinigame(bool won, bool escapedByBus)
        {
            phase = Phase.Result;
            waitingResult = true;
            patrolActive = false;
            var q = ActiveQuest;

            if (won)
            {
                string route = escapedByBus ? "lên kịp VinBus 08" : "chạy thẳng vào Phòng trọ P.204";
                var result = MinigameResult.Success(q.questId, $"Trốn trật tự đô thị thành công ({route})! +90 Xu, +50 Tinh thần!");
                shell.ShowResult("RANK S", new Color(0.86f, 0.52f, 0.06f, 1f), "THOÁT KHỎI TRẬT TỰ ĐÔ THỊ!",
                    $"Bạn đứng dậy nhanh và {route} an toàn!\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardSanity:0} Tinh thần</b>!",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, "Bị đội Trật tự đô thị giữ lại lập biên bản nhắc nhở!");
                shell.ShowResult("BỊ BẮT!", new Color(0.58f, 0.24f, 0.20f, 1f), "CHẠY KHÔNG KỊP RỒI!",
                    "Hãy bấm [Space] đứng dậy ngay khi nghe còi và chạy thẳng ra VinBus 08 hoặc Phòng trọ nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            patrolActive = false;
            waitingResult = false;
            if (shell != null) shell.HideAll();
        }
    }
}
