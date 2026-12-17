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
    /// RQ-09: Làm quen bạn mới (Natural HCMUS student dialogue).
    /// Features player &amp; student NPC avatars facing each other with natural Vietnamese dialogue
    /// matched to Mọt sách, Game thủ, and Hướng nội personalities.
    /// </summary>
    public sealed class RQ09_MakeFriendsDialogueMinigame : MinigameBase
    {
        struct FriendEncounter
        {
            public string studentName;
            public string archetypeTag;
            public string observationCue;
            public string[] choices;
            public int bestChoiceIndex;
            public GenderId gender;
            public string hairId;
            public string eyeId;
            public string skinId;
            public string outfitId;
        }

        static readonly FriendEncounter[] Encounters =
        {
            new FriendEncounter
            {
                studentName = "Minh Triết · K25 Toán-Tin",
                archetypeTag = "Gu: Hay cày sách",
                observationCue = "Bồ ấy đang ôm cuốn Giải tích 1 dày cộp, vừa đi vừa lẩm nhẩm công thức tính giới hạn, cặp kính tròn hơi trễ xuống.",
                choices = new[]
                {
                    "\"Ê bồ ơi, cũng đang ôn Giải tích 1 hả? Lát rảnh ghé thư viện ôn chung cho đỡ ngán không?\"",
                    "\"Tối nay làm vài trận Liên Quân leo rank Tinh Anh tới sáng không bồ?\"",
                    "\"Ủa nhìn mặt căng thẳng dữ vậy, bộ mới bị trừ điểm chuyên cần hả?\""
                },
                bestChoiceIndex = 0,
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_SOFT,
                eyeId = GameIds.EYE_GLASSES,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_KHTN
            },
            new FriendEncounter
            {
                studentName = "Gia Bảo · K25 CNTT",
                archetypeTag = "Gu: Mê game & Esport",
                observationCue = "Khoác áo khoác xanh, tai nghe quàng cổ, đang vừa hút hộp sữa vừa coi lại pha highlight T1 trên điện thoại.",
                choices = new[]
                {
                    "\"Cho mình mượn vở chép bù mấy trăm trang triết học tuần trước với.\"",
                    "\"Ê cũng coi T1 đánh hả bồ? Pha cuối hôm qua cháy ghê, tối rảnh làm vài ván giải stress không!\"",
                    "\"Ngồi cạnh mà đeo tai nghe miết sao bắt chuyện được đây trời.\""
                },
                bestChoiceIndex = 1,
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_FIT_CNTT
            },
            new FriendEncounter
            {
                studentName = "Thảo My · K25 Sinh Học",
                archetypeTag = "Gu: Hơi hướng nội",
                observationCue = "Ngồi thu mình ở góc ghế đá Vườn Điều dưới bóng cây, cầm chai nước suối nhìn sân trường đông đúc có vẻ hơi ngại.",
                choices = new[]
                {
                    "\"Đứng dậy hô to lên cho cả sân để ý làm quen lẹ luôn đi bạn ơi!\"",
                    "\"Tối nay ra giữa sảnh nhảy chung với câu lạc bộ 200 người cho sung liền nha!\"",
                    "\"Chào bồ, mới vô trường thấy đông hơi ngợp ha? Chỗ này mát nè, ngồi nghỉ chút cho đỡ mệt nha.\""
                },
                bestChoiceIndex = 2,
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_BOB,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_LIGHT,
                outfitId = GameIds.OUTFIT_BIO_POLO
            }
        };

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        UiLayeredCharacterAvatar playerAvatar;
        UiLayeredCharacterAvatar targetStudentAvatar;
        TMP_FontAsset uiBodyBold;

        TextMeshProUGUI roundBadgeText;
        TextMeshProUGUI tagBadgeText;
        TextMeshProUGUI studentTitleText;
        TextMeshProUGUI observationText;
        TextMeshProUGUI feedbackText;
        Button[] choiceButtons = new Button[3];
        TextMeshProUGUI[] choiceLabels = new TextMeshProUGUI[3];

        int currentRound;
        int matchCount;
        bool playing;
        bool waitingResult;

        public bool HasVisiblePeople =>
            playerAvatar != null && targetStudentAvatar != null
            && (appearanceCatalog == null || (playerAvatar.HasValidSprites && targetStudentAvatar.HasValidSprites));

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp,
            CharacterAppearanceCatalog catalog = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ09_MakeFriends",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.20f, 0.25f, 0.20f, 1f);
            shell.SetHeader("Q9 · LÀM QUEN BẠN MỚI VƯỜN ĐIỀU", "Nhìn nét mặt, đồ mang theo của 3 bạn mới để chọn câu bắt chuyện tự nhiên nhất (≥ 2/3)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            var rPill = UiFactory.CreatePanel("RoundPill", stage, new Color(0.14f, 0.10f, 0.08f, 0.88f), roundedSp, false);
            rPill.rectTransform.anchorMin = rPill.rectTransform.anchorMax = rPill.rectTransform.pivot = new Vector2(0f, 1f);
            rPill.rectTransform.anchoredPosition = new Vector2(20f, -14f);
            rPill.rectTransform.sizeDelta = new Vector2(210f, 34f);
            roundBadgeText = UiFactory.CreateText("RoundTxt", rPill.transform, "Lượt 1/3 · Hợp rơ: 0", bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(roundBadgeText.rectTransform, 8f, 2f, 8f, 2f);

            var tPill = UiFactory.CreatePanel("TagPill", stage, new Color(0.16f, 0.42f, 0.62f, 0.92f), roundedSp, false);
            tPill.rectTransform.anchorMin = tPill.rectTransform.anchorMax = tPill.rectTransform.pivot = new Vector2(1f, 1f);
            tPill.rectTransform.anchoredPosition = new Vector2(-20f, -14f);
            tPill.rectTransform.sizeDelta = new Vector2(210f, 34f);
            tagBadgeText = UiFactory.CreateText("TagTxt", tPill.transform, "Gu: Hay cày sách", bodyBold, 14f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(tagBadgeText.rectTransform, 8f, 2f, 8f, 2f);

            // Player Avatar (left facing right) & Student Avatar (right facing left)
            playerAvatar = UiLayeredCharacterAvatar.Create(stage, "MakeFriendsPlayerAvatar", new Vector2(110f, 124f));
            var pRt = playerAvatar.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.095f, 0.49f);
            pRt.anchoredPosition = Vector2.zero;

            targetStudentAvatar = UiLayeredCharacterAvatar.Create(stage, "MakeFriendsNpcAvatar", new Vector2(110f, 124f));
            var nRt = targetStudentAvatar.GetComponent<RectTransform>();
            nRt.anchorMin = nRt.anchorMax = new Vector2(0.905f, 0.49f);
            nRt.anchoredPosition = Vector2.zero;

            var cardBox = UiFactory.CreatePanel("EncounterBox", stage, Color.white, sectionBoxSp, false, 1.3f);
            cardBox.rectTransform.anchorMin = new Vector2(0.18f, 0.50f);
            cardBox.rectTransform.anchorMax = new Vector2(0.82f, 0.87f);
            cardBox.rectTransform.offsetMin = Vector2.zero;
            cardBox.rectTransform.offsetMax = Vector2.zero;

            studentTitleText = UiFactory.CreateText("StudentTitle", cardBox.transform, "", displayBold, 18.5f, UiTheme.WoodBrown, TextAlignmentOptions.TopLeft);
            studentTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            studentTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            studentTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            studentTitleText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            studentTitleText.rectTransform.sizeDelta = new Vector2(-36f, 28f);

            observationText = UiFactory.CreateText("ObsText", cardBox.transform, "", bodyFont, 15f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            observationText.rectTransform.anchorMin = Vector2.zero;
            observationText.rectTransform.anchorMax = Vector2.one;
            observationText.rectTransform.offsetMin = new Vector2(20f, 14f);
            observationText.rectTransform.offsetMax = new Vector2(-20f, -46f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btn = UiFactory.CreateCozyButton($"BtnChoice_{i}", stage, $"[{i + 1}] ...",
                    bodyBold, woodBtnSp, UiTheme.InkOnWood, out var lbl, 14f, 1.4f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.05f, 0f);
                rt.anchorMax = new Vector2(0.95f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 144f - i * 58f);
                rt.sizeDelta = new Vector2(0f, 50f);
                btn.onClick.AddListener(() => SelectChoice(idx));
                choiceButtons[i] = btn;
                choiceLabels[i] = lbl;
            }

            feedbackText = UiFactory.CreateText("Feedback", stage, "", bodyBold, 14.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            feedbackText.rectTransform.anchorMin = new Vector2(0.15f, 0.42f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.85f, 0.49f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            playerAvatar?.SetFacing(2, false, 0);

            currentRound = 0;
            matchCount = 0;
            playing = false;
            waitingResult = false;
            if (feedbackText != null) feedbackText.text = "";
            BindRound(0);

            shell.ShowIntro(
                "LÀM QUEN BẠN MỚI VƯỜN ĐIỀU",
                "Đọc nhanh tình huống của 3 bạn tân sinh viên ở sân Vườn Điều.\nChọn câu bắt chuyện tự nhiên, hợp tính bạn ấy nhất!",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
            BindRound(0);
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

            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectChoice(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectChoice(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectChoice(2);
        }

        public void SelectChoice(int choiceIndex)
        {
            if (!playing || waitingResult || currentRound >= Encounters.Length) return;

            var enc = Encounters[currentRound];
            bool hit = choiceIndex == enc.bestChoiceIndex;
            if (hit)
            {
                matchCount++;
                targetStudentAvatar?.ShowSpeechTag("Hợp rơ quá nè!", uiBodyBold, new Color(0.16f, 0.48f, 0.28f, 0.92f), 1.4f);
                if (feedbackText != null)
                {
                    feedbackText.text = "Bắt chuyện rất tự nhiên! Bồ ấy vui vẻ cười ngay (+1)";
                    feedbackText.color = new Color(0.50f, 0.96f, 0.56f, 1f);
                }
            }
            else
            {
                shell.TriggerShake(4.5f, 0.15f);
                targetStudentAvatar?.ShowSpeechTag("Ờ... chắc vậy.", uiBodyBold, new Color(0.62f, 0.26f, 0.18f, 0.92f), 1.4f);
                if (feedbackText != null)
                {
                    feedbackText.text = "Hơi trớt quớt xíu — bồ ấy chỉ gật đầu cho qua chuyện!";
                    feedbackText.color = new Color(1f, 0.62f, 0.42f, 1f);
                }
            }

            currentRound++;
            if (currentRound >= Encounters.Length)
                FinishMinigame();
            else
                BindRound(currentRound);
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            while (currentRound < Encounters.Length && playing)
                SelectChoice(Encounters[currentRound].bestChoiceIndex);
            shell?.ConfirmResultForTesting();
        }

        void BindRound(int idx)
        {
            var enc = Encounters[idx];
            if (roundBadgeText != null) roundBadgeText.text = $"Lượt {idx + 1}/{Encounters.Length} · Hợp rơ: {matchCount}";
            if (tagBadgeText != null) tagBadgeText.text = enc.archetypeTag;
            if (studentTitleText != null) studentTitleText.text = enc.studentName;
            if (observationText != null) observationText.text = enc.observationCue;

            if (targetStudentAvatar != null)
            {
                targetStudentAvatar.ApplyProfile(new PlayerProfile
                {
                    playerName = enc.studentName,
                    gender = enc.gender,
                    hairId = enc.hairId,
                    eyeId = enc.eyeId,
                    skinId = enc.skinId,
                    outfitId = enc.outfitId
                }, appearanceCatalog);
                targetStudentAvatar.SetFacing(2, true, 0);
            }

            for (int i = 0; i < 3; i++)
            {
                if (choiceLabels[i] != null) choiceLabels[i].text = $"[{i + 1}] {enc.choices[i]}";
            }
        }

        void FinishMinigame()
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;
            bool won = matchCount >= 2;

            if (won)
            {
                string rank = matchCount == 3 ? "RANK S" : "RANK A";
                Color col = matchCount == 3 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId, $"Kết bạn thành công ({matchCount}/3 hợp rơ)!");
                shell.ShowResult(rank, col, "THÊM BẠN MỚI CÙNG TRƯỜNG!",
                    $"Bạn bắt chuyện hợp gu được <b>{matchCount}/{Encounters.Length}</b> bạn mới.\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardFriendlyPoints} Điểm Thân Thiện</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, $"Chỉ hợp gu {matchCount}/3 lượt bắt chuyện.");
                shell.ShowResult("HƠI NGƯỢNG", new Color(0.58f, 0.24f, 0.20f, 1f), "CHƯA BẮT NHỊP ĐƯỢC!",
                    $"Bạn mới hợp rơ {matchCount}/{Encounters.Length} lượt.\nĐể ý kỹ hoàn cảnh của bạn đối diện hơn ở lần sau nhé!",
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
