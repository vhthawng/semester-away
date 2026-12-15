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
    /// RQ-10: Trà đá vỉa hè (Management &amp; Puzzle).
    /// Pick trending student dialogue cards across 4 rounds while reacting to urban patrol
    /// siren alerts (Space / Dodge button within 2.5s) to recover Sanity (+90 Xu, +50 Sanity).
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
                friendLine = "\"Ê mới tuần đầu mà deadline môn đại cương dí tới nơi rồi, nói gì cho tụi nó xả stress đi!\"",
                cards = new[]
                {
                    "Thẻ Trend: \"Qua môn 5.0 là hạnh phúc, 10 điểm là truyền thuyết!\"",
                    "Thẻ Cũ: \"Hãy đọc thuộc lòng 200 trang nội quy ký túc xá ngay.\"",
                    "Thẻ Lệch: \"Trời hôm nay có vẻ sắp có bão tuyết ở Thủ Đức.\""
                },
                trendIndex = 0
            },
            new TeaRound
            {
                friendLine = "\"Quán trà đá vỉa hè xóm trọ có món gì mà sinh viên ngồi hoài không chán vậy ta?\"",
                cards = new[]
                {
                    "Thẻ Lệch: \"Bò bít tết sốt rượu vang 5 sao.\"",
                    "Thẻ Trend: \"Ly trà tắc 10k + đĩa hướng dương cắn nguyên buổi tối!\"",
                    "Thẻ Cũ: \"Nước lọc đun sôi để nguội trong bình thủy tinh.\""
                },
                trendIndex = 1
            },
            new TeaRound
            {
                friendLine = "\"Nghe nói kỳ này săn được vé xe Tết sớm thì đỡ cảnh chen chúc ngoài bến xe lắm!\"",
                cards = new[]
                {
                    "Thẻ Cũ: \"Tết này ở lại phòng trọ đếm gạch cho vui.\"",
                    "Thẻ Lệch: \"Mua máy bay riêng bay thẳng từ làng đại học.\"",
                    "Thẻ Trend: \"Rủ cả nhóm canh vé sớm còn mang thùng đặc sản về quê!\""
                },
                trendIndex = 2
            },
            new TeaRound
            {
                friendLine = "\"Đang chill mà lỡ nghe tiếng còi tuần tra trật tự đô thị từ đầu hẻm thì sao?!\"",
                cards = new[]
                {
                    "Thẻ Trend: \"Xếp ghế gọn trong 3 nốt nhạc rồi tấp vô lề cực mượt!\"",
                    "Thẻ Lệch: \"Ngồi im chờ bị thu luôn ly trà đá.\"",
                    "Thẻ Cũ: \"Hỏi chú dân phòng xem Wi-Fi ở đây mật khẩu là gì.\""
                },
                trendIndex = 0
            }
        };

        const float PatrolWindowSeconds = 2.6f;

        MinigameStageShell shell;
        TextMeshProUGUI statusText;
        TextMeshProUGUI promptText;
        TextMeshProUGUI feedbackText;
        GameObject patrolAlertOverlay;
        TextMeshProUGUI patrolTimerText;
        Button dodgeButton;
        Button[] cardButtons = new Button[3];
        TextMeshProUGUI[] cardLabels = new TextMeshProUGUI[3];

        int roundIdx;
        int trendHits;
        int patrolCaught;
        bool patrolActive;
        float patrolCountdown;
        float nextPatrolTimer;
        bool playing;
        bool waitingResult;

        public bool IsPatrolAlertActive => patrolActive;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite icedTeaSp)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ10_StreetIcedTea",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.18f, 0.22f, 0.24f, 1f);
            shell.SetHeader("Q10 · TRÀ ĐÁ VỈA HÈ", "Chọn thẻ bài bắt trend · Bấm [Space] ngay khi nghe còi tuần tra trật tự đô thị!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            var sPill = UiFactory.CreatePanel("StatusPill", stage, new Color(0.14f, 0.10f, 0.08f, 0.88f), roundedSp, false);
            sPill.rectTransform.anchorMin = sPill.rectTransform.anchorMax = sPill.rectTransform.pivot = new Vector2(0f, 1f);
            sPill.rectTransform.anchoredPosition = new Vector2(18f, -14f);
            sPill.rectTransform.sizeDelta = new Vector2(360f, 34f);
            statusText = UiFactory.CreateText("StatusText", sPill.transform, "Lượt 1/4 · Trend: 0 · Bị nhắc: 0/2", bodyBold, 13.5f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(statusText.rectTransform, 8f, 2f, 8f, 2f);

            // Left illustrated iced-tea prop
            var propCard = UiFactory.CreatePanel("IcedTeaFrame", stage, Color.white, sectionBoxSp, false, 1.3f);
            propCard.rectTransform.anchorMin = propCard.rectTransform.anchorMax = propCard.rectTransform.pivot = new Vector2(0f, 0.5f);
            propCard.rectTransform.anchoredPosition = new Vector2(20f, 14f);
            propCard.rectTransform.sizeDelta = new Vector2(190f, 200f);

            var teaImg = new GameObject("IcedTeaSprite", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            teaImg.transform.SetParent(propCard.transform, false);
            teaImg.sprite = icedTeaSp;
            teaImg.preserveAspect = true;
            teaImg.color = Color.white;
            UiFactory.StretchFill(teaImg.rectTransform, 18f, 18f, 18f, 18f);

            // Right dialogue box
            var promptBox = UiFactory.CreatePanel("PromptBox", stage, Color.white, sectionBoxSp, false, 1.3f);
            promptBox.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            promptBox.rectTransform.anchorMax = new Vector2(1f, 0.86f);
            promptBox.rectTransform.offsetMin = new Vector2(226f, 0f);
            promptBox.rectTransform.offsetMax = new Vector2(-20f, 0f);

            promptText = UiFactory.CreateText("Prompt", promptBox.transform, "", bodyFont, 16f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft);
            UiFactory.StretchFill(promptText.rectTransform, 20f, 12f, 20f, 12f);

            // 3 Dialogue Cards
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var btn = UiFactory.CreateCozyButton($"TeaCard_{i}", stage, $"[{i + 1}] ...",
                    bodyBold, woodBtnSp, UiTheme.InkOnWood, out var lbl, 14f, 1.4f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.03f, 0f);
                rt.anchorMax = new Vector2(0.97f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 134f - i * 54f);
                rt.sizeDelta = new Vector2(0f, 46f);
                btn.onClick.AddListener(() => SelectCard(idx));
                cardButtons[i] = btn;
                cardLabels[i] = lbl;
            }

            feedbackText = UiFactory.CreateText("Feedback", stage, "", bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            feedbackText.rectTransform.anchorMin = new Vector2(0.26f, 0.42f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.97f, 0.50f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;

            // Flashing Patrol Alert Overlay
            patrolAlertOverlay = UiFactory.CreatePanel("PatrolAlertOverlay", stage, new Color(0.66f, 0.12f, 0.12f, 0.90f), null, true).gameObject;
            UiFactory.StretchFill(patrolAlertOverlay.GetComponent<RectTransform>());
            var alertBox = UiFactory.CreatePanel("AlertBox", patrolAlertOverlay.transform, Color.white, sectionBoxSp, false, 1.3f);
            alertBox.rectTransform.anchorMin = alertBox.rectTransform.anchorMax = alertBox.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            alertBox.rectTransform.sizeDelta = new Vector2(480f, 210f);

            var alertTitle = UiFactory.CreateText("AlertTitle", alertBox.transform, "CÒI HÚ TUẦN TRA TRẬT TỰ!",
                displayBold, 22f, new Color(0.74f, 0.14f, 0.12f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            alertTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            alertTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            alertTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            alertTitle.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            alertTitle.rectTransform.sizeDelta = new Vector2(-24f, 32f);

            patrolTimerText = UiFactory.CreateText("PatrolTimer", alertBox.transform, "Bấm [Space] thu ghế né ngay! (2.6s)",
                bodyBold, 15.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            patrolTimerText.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            patrolTimerText.rectTransform.anchorMax = new Vector2(1f, 0.72f);
            patrolTimerText.rectTransform.offsetMin = new Vector2(18f, 0f);
            patrolTimerText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            dodgeButton = UiFactory.CreateCozyButton("BtnDodgePatrol", alertBox.transform, "THU DỌN & NÉ NGAY! (Space)",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 15f, 1.4f, true);
            var dRt = dodgeButton.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = dRt.pivot = new Vector2(0.5f, 0f);
            dRt.anchoredPosition = new Vector2(0f, 20f);
            dRt.sizeDelta = new Vector2(290f, 46f);
            dodgeButton.onClick.AddListener(DodgePatrol);
            patrolAlertOverlay.SetActive(false);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            roundIdx = 0;
            trendHits = 0;
            patrolCaught = 0;
            patrolActive = false;
            nextPatrolTimer = 4.2f;
            playing = false;
            waitingResult = false;
            if (patrolAlertOverlay != null) patrolAlertOverlay.SetActive(false);
            if (feedbackText != null) feedbackText.text = "";
            BindRound(0);

            shell.ShowIntro(
                "TRÀ ĐÁ VỈA HÈ CÙNG BẠN BÈ",
                "Chọn các thẻ bài đối đáp bắt trend để xả stress (hồi +50 Tinh thần)!\nKhi nghe <b>CÒI HÚ TUẦN TRA</b>, bấm ngay <b>[Space]</b> hoặc nút Né để không bị hốt ghế.",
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

            float dt = Time.unscaledDeltaTime;

            if (patrolActive)
            {
                patrolCountdown -= dt;
                if (patrolTimerText != null)
                    patrolTimerText.text = $"Bấm [Space] thu ghế né ngay! ({Mathf.Max(0f, patrolCountdown):0.0}s)";

                if (Input.GetKeyDown(KeyCode.Space))
                {
                    DodgePatrol();
                    return;
                }

                if (patrolCountdown <= 0f)
                {
                    patrolActive = false;
                    if (patrolAlertOverlay != null) patrolAlertOverlay.SetActive(false);
                    patrolCaught++;
                    shell.TriggerShake(9f, 0.25f);
                    RefreshStatus();
                    if (feedbackText != null)
                    {
                        feedbackText.text = "Chậm tay rồi! Bị nhắc nhở lập biên bản!";
                        feedbackText.color = new Color(1f, 0.45f, 0.40f, 1f);
                    }
                    if (patrolCaught >= 2)
                        FinishMinigame(won: false);
                }
                return;
            }

            nextPatrolTimer -= dt;
            if (nextPatrolTimer <= 0f)
            {
                TriggerPatrolAlert();
                nextPatrolTimer = 6.5f;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectCard(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectCard(1);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectCard(2);
        }

        public void TriggerPatrolAlert()
        {
            if (!playing || waitingResult || patrolActive) return;
            patrolActive = true;
            patrolCountdown = PatrolWindowSeconds;
            if (patrolAlertOverlay != null)
            {
                patrolAlertOverlay.transform.SetAsLastSibling();
                patrolAlertOverlay.SetActive(true);
            }
            shell.TriggerShake(6f, 0.2f);
        }

        public void DodgePatrol()
        {
            if (!patrolActive) return;
            patrolActive = false;
            if (patrolAlertOverlay != null) patrolAlertOverlay.SetActive(false);
            if (feedbackText != null)
            {
                feedbackText.text = "Thu dọn gọn gàng — né tuần tra thành công!";
                feedbackText.color = new Color(0.55f, 0.96f, 0.60f, 1f);
            }
        }

        public void SelectCard(int idx)
        {
            if (!playing || waitingResult || patrolActive || roundIdx >= Rounds.Length) return;

            var r = Rounds[roundIdx];
            if (idx == r.trendIndex)
            {
                trendHits++;
                if (feedbackText != null)
                {
                    feedbackText.text = "Quá bắt trend! Cả nhóm cười rôm rả!";
                    feedbackText.color = new Color(0.55f, 0.96f, 0.60f, 1f);
                }
            }
            else
            {
                shell.TriggerShake(4f, 0.14f);
                if (feedbackText != null)
                {
                    feedbackText.text = "Câu đó hơi lạc quẻ xíu...";
                    feedbackText.color = new Color(1f, 0.72f, 0.36f, 1f);
                }
            }

            roundIdx++;
            if (roundIdx >= Rounds.Length)
                FinishMinigame(won: trendHits >= 2 && patrolCaught < 2);
            else
                BindRound(roundIdx);
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            TriggerPatrolAlert();
            DodgePatrol();
            while (roundIdx < Rounds.Length && playing)
                SelectCard(Rounds[roundIdx].trendIndex);
        }

        void BindRound(int idx)
        {
            var r = Rounds[idx];
            if (promptText != null) promptText.text = r.friendLine;
            for (int i = 0; i < 3; i++)
            {
                if (cardLabels[i] != null) cardLabels[i].text = $"[{i + 1}] {r.cards[i]}";
            }
            RefreshStatus();
        }

        void RefreshStatus()
        {
            if (statusText != null)
                statusText.text = $"Lượt {Mathf.Min(roundIdx + 1, Rounds.Length)}/{Rounds.Length} · Trend: {trendHits} · Bị nhắc: {patrolCaught}/2";
        }

        void FinishMinigame(bool won)
        {
            playing = false;
            waitingResult = true;
            patrolActive = false;
            if (patrolAlertOverlay != null) patrolAlertOverlay.SetActive(false);

            var q = ActiveQuest;
            if (won)
            {
                int bonus = (trendHits == 4 && patrolCaught == 0) ? 10 : 0;
                string rank = bonus > 0 ? "RANK S" : (trendHits >= 3 ? "RANK A" : "RANK B");
                Color col = bonus > 0 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId,
                    $"Buổi trà đá cực vui ({trendHits}/4 bắt trend)!",
                    bonusCoins: bonus);

                shell.ShowResult(rank, col, "ĐẦU ÓC NHẸ NHÕM!",
                    $"Bắt trend: <b>{trendHits}/{Rounds.Length}</b> · Bị nhắc: {patrolCaught}/2\n" +
                    $"Thưởng: <b>+{q.rewardCoins + bonus} Xu</b> · <b>+{Mathf.RoundToInt(q.rewardSanity)} Tinh thần</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, "Giải tán vội vì bị tuần tra nhắc hoặc lệch chủ đề!");
                shell.ShowResult("TAN HỘI", new Color(0.58f, 0.24f, 0.20f, 1f), "PHẢI DỌN QUÁN SỚM!",
                    "Hôm nay chưa chill trọn vẹn rồi. Thử lại lượt khác nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            patrolActive = false;
            if (patrolAlertOverlay != null) patrolAlertOverlay.SetActive(false);
            if (shell != null) shell.HideAll();
        }
    }
}
