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
    /// RQ-09: Làm quen bạn mới (Management &amp; Puzzle).
    /// 3-round branching dialogue reading student personality tags (Mọt sách, Game thủ, Hướng nội)
    /// and choosing matching conversation openers. >= 2/3 matches win (+60 Xu, +10 Friendly).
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
        }

        static readonly FriendEncounter[] Encounters =
        {
            new FriendEncounter
            {
                studentName = "Minh Triết · K25 Toán-Tin",
                archetypeTag = "Hệ: Mọt Sách",
                observationCue = "Bạn ấy đang ôm chồng giáo trình Giải tích 1, đeo kính tròn và ghi chú công thức rất chăm chú.",
                choices = new[]
                {
                    "\"Chào bạn! Mình thấy bạn đọc Giải tích 1, tụi mình lập nhóm ôn chung ở Thư viện B4.2 nha?\"",
                    "\"Ê tối nay đi bắn rank Valorant xuyên đêm không bạn ơi?\"",
                    "\"Chào, chỗ này ồn quá ha, nói nhỏ xíu kẻo mọi người nghe thấy.\""
                },
                bestChoiceIndex = 0
            },
            new FriendEncounter
            {
                studentName = "Gia Bảo · K25 CNTT",
                archetypeTag = "Hệ: Game Thủ",
                observationCue = "Áo hoodie tuyển thủ Esport, tai nghe chụp cổ, đang hào hứng xem lại highlight giải đấu trên điện thoại.",
                choices = new[]
                {
                    "\"Cho mình mượn vở chép lại 50 định lý đại cương được không?\"",
                    "\"Trận chung kết tối qua pha lật kèo đỉnh thật! Bạn hay leo rank chung với bạn bè không?\"",
                    "\"Mình không thích nói chuyện nhiều đâu, ngồi cạnh im lặng thôi nhé.\""
                },
                bestChoiceIndex = 1
            },
            new FriendEncounter
            {
                studentName = "Thảo My · K25 Sinh Học",
                archetypeTag = "Hệ: Hướng Nội",
                observationCue = "Ngồi lặng lẽ ở góc ghế đá Vườn Điều dưới tán cây, hơi rụt rè khi nhìn xung quanh sân trường đông đúc.",
                choices = new[]
                {
                    "\"Ồn ào lên đi bạn! Ra giữa sân hét to cho quen bạn mới nào!\"",
                    "\"Tối nay tham gia CLB 200 người nhảy flashmob với mình ngay nhé!\"",
                    "\"Chào bạn, mới nhập học cũng hơi ngợp xíu ha? Ngồi đây mát lắm, mình làm quen nhẹ nhàng nhé.\""
                },
                bestChoiceIndex = 2
            }
        };

        MinigameStageShell shell;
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

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ09_MakeFriends",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.20f, 0.25f, 0.20f, 1f);
            shell.SetHeader("Q9 · LÀM QUEN BẠN MỚI VƯỜN ĐIỀU", "Đọc biểu cảm & Tag sở thích của 3 bạn sinh viên · Chọn câu mở đầu phù hợp (đúng ≥ 2/3)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            var rPill = UiFactory.CreatePanel("RoundPill", stage, new Color(0.14f, 0.10f, 0.08f, 0.88f), roundedSp, false);
            rPill.rectTransform.anchorMin = rPill.rectTransform.anchorMax = rPill.rectTransform.pivot = new Vector2(0f, 1f);
            rPill.rectTransform.anchoredPosition = new Vector2(20f, -14f);
            rPill.rectTransform.sizeDelta = new Vector2(210f, 34f);
            roundBadgeText = UiFactory.CreateText("RoundTxt", rPill.transform, "Lượt 1/3 · Khớp: 0", bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(roundBadgeText.rectTransform, 8f, 2f, 8f, 2f);

            var tPill = UiFactory.CreatePanel("TagPill", stage, new Color(0.16f, 0.42f, 0.62f, 0.92f), roundedSp, false);
            tPill.rectTransform.anchorMin = tPill.rectTransform.anchorMax = tPill.rectTransform.pivot = new Vector2(1f, 1f);
            tPill.rectTransform.anchoredPosition = new Vector2(-20f, -14f);
            tPill.rectTransform.sizeDelta = new Vector2(210f, 34f);
            tagBadgeText = UiFactory.CreateText("TagTxt", tPill.transform, "Hệ: Mọt Sách", bodyBold, 14f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(tagBadgeText.rectTransform, 8f, 2f, 8f, 2f);

            var cardBox = UiFactory.CreatePanel("EncounterBox", stage, Color.white, sectionBoxSp, false, 1.3f);
            cardBox.rectTransform.anchorMin = new Vector2(0.05f, 0.50f);
            cardBox.rectTransform.anchorMax = new Vector2(0.95f, 0.86f);
            cardBox.rectTransform.offsetMin = Vector2.zero;
            cardBox.rectTransform.offsetMax = Vector2.zero;

            studentTitleText = UiFactory.CreateText("StudentTitle", cardBox.transform, "", displayBold, 19f, UiTheme.WoodBrown, TextAlignmentOptions.TopLeft);
            studentTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            studentTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            studentTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            studentTitleText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            studentTitleText.rectTransform.sizeDelta = new Vector2(-40f, 30f);

            observationText = UiFactory.CreateText("ObsText", cardBox.transform, "", bodyFont, 15.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            observationText.rectTransform.anchorMin = Vector2.zero;
            observationText.rectTransform.anchorMax = Vector2.one;
            observationText.rectTransform.offsetMin = new Vector2(22f, 14f);
            observationText.rectTransform.offsetMax = new Vector2(-22f, -48f);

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
            feedbackText.rectTransform.anchorMin = new Vector2(0.1f, 0.42f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.9f, 0.49f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            currentRound = 0;
            matchCount = 0;
            playing = false;
            waitingResult = false;
            if (feedbackText != null) feedbackText.text = "";
            BindRound(0);

            shell.ShowIntro(
                "LÀM QUEN BẠN MỚI",
                "Quan sát biểu cảm & Tag tính cách của 3 bạn tân sinh viên ở Vườn Điều.\nChọn câu mở đầu hợp gu nhất để ghi điểm cộng hưởng cảm xúc!",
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
                if (feedbackText != null)
                {
                    feedbackText.text = "Cộng hưởng tuyệt vời! (+1 Điểm kết bạn)";
                    feedbackText.color = new Color(0.50f, 0.96f, 0.56f, 1f);
                }
            }
            else
            {
                shell.TriggerShake(4.5f, 0.15f);
                if (feedbackText != null)
                {
                    feedbackText.text = "Hơi lệch gu xíu rồi — bạn ấy chỉ cười gượng!";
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
        }

        void BindRound(int idx)
        {
            var enc = Encounters[idx];
            if (roundBadgeText != null) roundBadgeText.text = $"Lượt {idx + 1}/{Encounters.Length} · Khớp: {matchCount}";
            if (tagBadgeText != null) tagBadgeText.text = enc.archetypeTag;
            if (studentTitleText != null) studentTitleText.text = enc.studentName;
            if (observationText != null) observationText.text = enc.observationCue;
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
                var result = MinigameResult.Success(q.questId, $"Kết bạn thành công ({matchCount}/3 hợp gu)!");
                shell.ShowResult(rank, col, "THÊM BẠN MỚI CÙNG KHOA!",
                    $"Bạn bắt chuyện đúng gu <b>{matchCount}/{Encounters.Length}</b> lượt.\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardFriendlyPoints} Điểm Thân Thiện</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, $"Chỉ khớp {matchCount}/3 lượt làm quen.");
                shell.ShowResult("HƠI NGƯỢNG", new Color(0.58f, 0.24f, 0.20f, 1f), "CHƯA BẮT NHỊP ĐƯỢC!",
                    $"Bạn mới hợp gu {matchCount}/{Encounters.Length} lượt.\nĐọc kỹ biểu cảm và tag sở thích ở lần sau nhé!",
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
