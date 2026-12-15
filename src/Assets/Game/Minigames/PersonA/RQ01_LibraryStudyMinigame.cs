using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-01: Học bài Thư viện (Timing & Focus).
    /// Illustrated top-down library desk stage: warm lamp light reacts to drowsiness (3 yawns = sleep),
    /// open 2-page notebook progressively fills with KHTN study notes across 5 tightening rounds,
    /// wooden ruler gauge with golden mechanical needle and Perfect combo bonus.
    /// </summary>
    public sealed class RQ01_LibraryStudyMinigame : MinigameBase
    {
        const int TotalRounds = 5;
        const int MaxYawns = 3;

        static readonly string[] StudyTopics =
        {
            "1. Giới hạn & Đạo hàm\n   lim (sin x / x) = 1",
            "2. Tích phân xác định\n   ∫ f'(t)dt = f(b) - f(a)",
            "3. Ma trận & Định thức\n   det(AB) = det(A)·det(B)",
            "4. Cấu trúc dữ liệu\n   Stack, Queue & Tree O(log n)",
            "5. Tư duy Thuật toán\n   Quy hoạch động & Tham lam"
        };

        MinigameStageShell shell;
        Image drowsyOverlay;
        Image lampFlashOverlay;
        TextMeshProUGUI[] topicLines;
        TextMeshProUGUI statusChipText;
        TextMeshProUGUI yawnChipText;
        TextMeshProUGUI feedbackPopupText;
        TextMeshProUGUI zzzFloatText;

        RectTransform rulerTrackRect;
        RectTransform goodZoneRect;
        RectTransform perfectZoneRect;
        RectTransform pointerRect;
        Button strikeButton;

        bool playing;
        bool waitingResult;
        int currentRound;
        int yawns;
        int perfectCount;
        int combo;
        float needlePhase;
        float needleSpeed;
        float goodHalfWidth;
        float perfectHalfWidth;
        float feedbackTimer;
        float lampFlashAlpha;
        float zzzTimer;
        MinigameResult pendingResult;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite stageBgSp, Sprite rulerSp, Sprite pointerSp, Sprite roundedSp)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ01_LibraryStudy",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                stageBgSp, new Vector2(880f, 495f));
            shell.SetHeader("Q1 · HỌC BÀI THƯ VIỆN KHTN", "Bấm [Space] hoặc Click đúng vùng Xanh / Vàng trên thước gỗ · 5 vòng ghi chép");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Warm lamp brightness flash (pulses gold on Perfect!)
            lampFlashOverlay = UiFactory.CreatePanel("LampWarmFlash", stage, new Color(1f, 0.90f, 0.50f, 0f), null, false);
            UiFactory.StretchFill(lampFlashOverlay.rectTransform);

            // Progressive drowsiness vignette (darkens desk with each yawn!)
            drowsyOverlay = UiFactory.CreatePanel("DrowsyDarkOverlay", stage, new Color(0.05f, 0.06f, 0.14f, 0f), null, false);
            UiFactory.StretchFill(drowsyOverlay.rectTransform);

            // Live study notes written directly onto the open 2-page notebook in q1-library-stage.png!
            // Left page: anchors (0.285..0.485, 0.30..0.72), Right page: (0.518..0.718, 0.30..0.72)
            topicLines = new TextMeshProUGUI[TotalRounds];
            for (int i = 0; i < TotalRounds; i++)
            {
                bool leftPage = i < 3;
                int row = leftPage ? i : (i - 3);
                float xMin = leftPage ? 0.295f : 0.525f;
                float xMax = leftPage ? 0.482f : 0.710f;
                float yTop = 0.705f - row * 0.135f;
                float yBot = yTop - 0.125f;

                var txt = UiFactory.CreateText($"NotebookTopic_{i}", stage, "",
                    bodyBold, 12.5f, new Color(0.24f, 0.18f, 0.14f, 1f), TextAlignmentOptions.TopLeft);
                txt.rectTransform.anchorMin = new Vector2(xMin, yBot);
                txt.rectTransform.anchorMax = new Vector2(xMax, yTop);
                txt.rectTransform.offsetMin = Vector2.zero;
                txt.rectTransform.offsetMax = Vector2.zero;
                topicLines[i] = txt;
            }

            // Compact top-left & top-right diegetic badges inside stage
            var topLeftPill = UiFactory.CreatePanel("RoundPill", stage, new Color(0.18f, 0.12f, 0.08f, 0.84f), roundedSp, false);
            topLeftPill.rectTransform.anchorMin = topLeftPill.rectTransform.anchorMax = topLeftPill.rectTransform.pivot = new Vector2(0f, 1f);
            topLeftPill.rectTransform.anchoredPosition = new Vector2(16f, -14f);
            topLeftPill.rectTransform.sizeDelta = new Vector2(210f, 34f);
            statusChipText = UiFactory.CreateText("RoundText", topLeftPill.transform, "Vòng 1/5 · Combo 0",
                bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(statusChipText.rectTransform, 8f, 2f, 8f, 2f);

            var topRightPill = UiFactory.CreatePanel("YawnPill", stage, new Color(0.18f, 0.12f, 0.08f, 0.84f), roundedSp, false);
            topRightPill.rectTransform.anchorMin = topRightPill.rectTransform.anchorMax = topRightPill.rectTransform.pivot = new Vector2(1f, 1f);
            topRightPill.rectTransform.anchoredPosition = new Vector2(-16f, -14f);
            topRightPill.rectTransform.sizeDelta = new Vector2(220f, 34f);
            yawnChipText = UiFactory.CreateText("YawnText", topRightPill.transform, "Tỉnh táo: ● ● ●",
                bodyBold, 14f, new Color(0.76f, 0.96f, 0.72f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(yawnChipText.rectTransform, 8f, 2f, 8f, 2f);

            // Floating feedback ("PERFECT! ★", "GOOD!", "NGÁP! Zzz...") right above notebook
            feedbackPopupText = UiFactory.CreateText("FeedbackPopup", stage, "",
                displayBold, 28f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            feedbackPopupText.rectTransform.anchorMin = new Vector2(0.25f, 0.74f);
            feedbackPopupText.rectTransform.anchorMax = new Vector2(0.75f, 0.89f);
            feedbackPopupText.rectTransform.offsetMin = Vector2.zero;
            feedbackPopupText.rectTransform.offsetMax = Vector2.zero;
            var fbShadow = feedbackPopupText.gameObject.AddComponent<Shadow>();
            fbShadow.effectColor = new Color(0.15f, 0.09f, 0.04f, 0.92f);
            fbShadow.effectDistance = new Vector2(2f, -2f);

            // Floating Zzz bubble drifting from the desk lamp on yawn
            zzzFloatText = UiFactory.CreateText("ZzzBubble", stage, "Zzz...",
                displayBold, 26f, new Color(0.74f, 0.82f, 1f, 0f), TextAlignmentOptions.Center, FontStyles.Bold);
            zzzFloatText.rectTransform.anchorMin = zzzFloatText.rectTransform.anchorMax = new Vector2(0.18f, 0.62f);
            zzzFloatText.rectTransform.sizeDelta = new Vector2(120f, 40f);

            // Wooden Ruler Timing Gauge anchored cleanly on the bottom uncluttered desk strip!
            var rulerImg = UiFactory.CreatePanel("WoodenRulerBar", stage, Color.white, rulerSp, false);
            rulerImg.type = Image.Type.Simple;
            rulerImg.rectTransform.anchorMin = rulerImg.rectTransform.anchorMax = rulerImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            rulerImg.rectTransform.anchoredPosition = new Vector2(0f, 64f);
            rulerImg.rectTransform.sizeDelta = new Vector2(640f, 42f);
            rulerTrackRect = rulerImg.rectTransform;

            // Green Good Zone inside ruler
            var goodImg = UiFactory.CreatePanel("GoodZone", rulerTrackRect, new Color(0.24f, 0.76f, 0.38f, 0.86f), roundedSp, false);
            goodZoneRect = goodImg.rectTransform;
            goodZoneRect.anchorMin = goodZoneRect.anchorMax = goodZoneRect.pivot = new Vector2(0.5f, 0.5f);
            goodZoneRect.sizeDelta = new Vector2(170f, 30f);

            // Golden Perfect Core inside Good Zone
            var perfImg = UiFactory.CreatePanel("PerfectZone", rulerTrackRect, new Color(0.99f, 0.82f, 0.22f, 0.96f), roundedSp, false);
            perfectZoneRect = perfImg.rectTransform;
            perfectZoneRect.anchorMin = perfectZoneRect.anchorMax = perfectZoneRect.pivot = new Vector2(0.5f, 0.5f);
            perfectZoneRect.sizeDelta = new Vector2(56f, 32f);

            // Golden mechanical needle pointer sliding across ruler
            var ptrImg = UiFactory.CreatePanel("NeedlePointer", rulerTrackRect, Color.white, pointerSp, false);
            ptrImg.type = Image.Type.Simple;
            pointerRect = ptrImg.rectTransform;
            pointerRect.anchorMin = pointerRect.anchorMax = pointerRect.pivot = new Vector2(0.5f, 0.5f);
            pointerRect.sizeDelta = new Vector2(28f, 52f);

            // Tactile "GHI CHÉP NGAY [SPACE]" button underneath ruler
            strikeButton = UiFactory.CreateCozyButton("BtnFocusStrike", stage, "CHỐT GHI CHÉP! [SPACE / CLICK]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 15f, 1.4f, true);
            var sbRt = strikeButton.GetComponent<RectTransform>();
            sbRt.anchorMin = sbRt.anchorMax = sbRt.pivot = new Vector2(0.5f, 0f);
            sbRt.anchoredPosition = new Vector2(0f, 12f);
            sbRt.sizeDelta = new Vector2(310f, 40f);
            strikeButton.onClick.AddListener(HandleStrikeInput);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            playing = false;
            waitingResult = false;
            currentRound = 0;
            yawns = 0;
            perfectCount = 0;
            combo = 0;
            feedbackTimer = 0f;
            lampFlashAlpha = 0f;
            zzzTimer = 0f;
            feedbackPopupText.text = "";
            RefreshNotebookVisuals();
            RefreshDrowsyVisuals();
            SetupRoundDifficulty(0);

            shell.ShowIntro(
                "HỌC BÀI THƯ VIỆN KHTN",
                "Hoàn thành <b>5 vòng ghi chép</b> trên vở mở trước khi buồn ngủ!\n" +
                "• Bấm <b>Space</b> hoặc Click lúc kim thước gỗ chạm vùng <b>Xanh (Good)</b> hoặc <b>Vàng (Perfect)</b>.\n" +
                "• Hụt <b>3 lần Ngáp</b> sẽ ngủ gục! Đạt ≥ 3 Perfect nhận thưởng thêm <b>+5 Kiến thức</b>.",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            SetupRoundDifficulty(0);
        }

        void SetupRoundDifficulty(int roundIdx)
        {
            // Each round narrows the target zone & slightly raises speed
            goodHalfWidth = Mathf.Lerp(0.165f, 0.088f, roundIdx / (float)(TotalRounds - 1));
            perfectHalfWidth = goodHalfWidth * 0.34f;
            needleSpeed = 0.88f + roundIdx * 0.22f;
            needlePhase = Random.Range(0f, 0.35f);

            float trackW = rulerTrackRect != null ? rulerTrackRect.rect.width : 640f;
            if (trackW < 100f) trackW = 640f;
            goodZoneRect.sizeDelta = new Vector2(goodHalfWidth * 2f * trackW, 30f);
            perfectZoneRect.sizeDelta = new Vector2(perfectHalfWidth * 2f * trackW, 32f);
            RefreshStatusHud();
        }

        void Update()
        {
            if (!IsRunning) return;

            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            // Visual timers
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= Time.unscaledDeltaTime;
                if (feedbackTimer <= 0f && feedbackPopupText != null) feedbackPopupText.text = "";
            }
            if (lampFlashAlpha > 0f && lampFlashOverlay != null)
            {
                lampFlashAlpha = Mathf.Max(0f, lampFlashAlpha - Time.unscaledDeltaTime * 2.2f);
                lampFlashOverlay.color = new Color(1f, 0.90f, 0.50f, lampFlashAlpha);
            }
            if (zzzTimer > 0f && zzzFloatText != null)
            {
                zzzTimer -= Time.unscaledDeltaTime;
                float t = 1f - Mathf.Clamp01(zzzTimer / 1.1f);
                zzzFloatText.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(t * 7f) * 14f, t * 52f);
                zzzFloatText.color = new Color(0.76f, 0.84f, 1f, 1f - t);
            }

            if (!playing || waitingResult) return;

            needlePhase += Time.unscaledDeltaTime * needleSpeed;
            float normX = Mathf.PingPong(needlePhase, 1f); // 0..1 across ruler
            float trackW = rulerTrackRect != null && rulerTrackRect.rect.width > 100f ? rulerTrackRect.rect.width : 640f;
            pointerRect.anchoredPosition = new Vector2((normX - 0.5f) * (trackW - 28f), 0f);

            if (Input.GetKeyDown(KeyCode.Space))
                HandleStrikeInput();
        }

        void HandleStrikeInput()
        {
            if (!playing || waitingResult) return;

            float normX = Mathf.PingPong(needlePhase, 1f);
            float distFromCenter = Mathf.Abs(normX - 0.5f);

            if (distFromCenter <= perfectHalfWidth)
            {
                perfectCount++;
                combo++;
                lampFlashAlpha = 0.26f;
                ShowPopup($"PERFECT! ★ (Combo x{combo})", new Color(1f, 0.88f, 0.25f, 1f));
                AdvanceRound();
            }
            else if (distFromCenter <= goodHalfWidth)
            {
                combo++;
                ShowPopup("GOOD! Ghi chép gọn gàng", new Color(0.46f, 0.96f, 0.52f, 1f));
                AdvanceRound();
            }
            else
            {
                yawns++;
                combo = 0;
                zzzTimer = 1.1f;
                shell.TriggerShake(7f, 0.2f);
                ShowPopup($"NGÁP! ({yawns}/{MaxYawns}) Chú ý tỉnh táo!", new Color(1f, 0.45f, 0.40f, 1f));
                RefreshDrowsyVisuals();
                RefreshStatusHud();

                if (yawns >= MaxYawns)
                    FinishMinigame(won: false);
            }
        }

        void AdvanceRound()
        {
            currentRound++;
            RefreshNotebookVisuals();
            if (currentRound >= TotalRounds)
            {
                FinishMinigame(won: true);
                return;
            }
            SetupRoundDifficulty(currentRound);
        }

        void FinishMinigame(bool won)
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;
            int bonusKnow = (won && perfectCount >= 3) ? 5 : 0;

            if (won)
            {
                string rank = perfectCount >= 4 ? "RANK S" : (perfectCount >= 2 ? "RANK A" : "RANK B");
                Color rCol = perfectCount >= 4 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Hoàn thành 5 vòng học thư viện ({perfectCount} Perfect)!",
                    bonusKnowledge: bonusKnow);

                shell.ShowResult(rank, rCol, "GHI CHÉP HOÀN TẤT!",
                    $"Đạt <b>{perfectCount}/{TotalRounds}</b> cú Perfect · Ngáp {yawns}/{MaxYawns}\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardKnowledge + bonusKnow} Kiến thức</b>" +
                    (bonusKnow > 0 ? " (gồm +5 bonus Perfect!)" : ""),
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, "Ngủ gục mất trên bàn thư viện sau 3 lần ngáp!");
                shell.ShowResult("Zzz...", new Color(0.54f, 0.30f, 0.24f, 1f), "NGỦ GỤC TẠI BÀN!",
                    "Bạn ngáp đủ 3 lần nên gục xuống quyển vở mất rồi.\nNghỉ ngơi chút rồi thử lại nhé (không bị tính hồi chiêu)!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void RefreshNotebookVisuals()
        {
            if (topicLines == null) return;
            for (int i = 0; i < topicLines.Length; i++)
            {
                if (i < currentRound)
                    topicLines[i].text = $"<color=#1D6B37>✓ {StudyTopics[i]}</color>";
                else if (i == currentRound)
                    topicLines[i].text = $"<color=#8C5319>▸ {StudyTopics[i]}</color>";
                else
                    topicLines[i].text = "<color=#B5A894>— — — — — — —</color>";
            }
        }

        void RefreshDrowsyVisuals()
        {
            if (drowsyOverlay != null)
                drowsyOverlay.color = new Color(0.05f, 0.06f, 0.14f, yawns * 0.16f);

            if (yawnChipText != null)
            {
                int awake = Mathf.Max(0, MaxYawns - yawns);
                string dots = "";
                for (int i = 0; i < MaxYawns; i++) dots += (i < awake ? "● " : "○ ");
                yawnChipText.text = $"Tỉnh táo: {dots.TrimEnd()}";
                yawnChipText.color = awake <= 1
                    ? new Color(1f, 0.50f, 0.42f, 1f)
                    : new Color(0.76f, 0.96f, 0.72f, 1f);
            }
        }

        void RefreshStatusHud()
        {
            if (statusChipText != null)
                statusChipText.text = $"Vòng {Mathf.Min(currentRound + 1, TotalRounds)}/{TotalRounds} · Combo {combo}";
        }

        void ShowPopup(string text, Color col)
        {
            if (feedbackPopupText == null) return;
            feedbackPopupText.text = text;
            feedbackPopupText.color = col;
            feedbackTimer = 0.85f;
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            if (shell != null) shell.HideAll();
        }
    }
}
