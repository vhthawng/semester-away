using System.Collections.Generic;
using HocKyDauTien.Game.Character;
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
    /// RQ-01: Học bài Thư viện (First-person Laptop Code &amp; Concept Typing).
    /// Displays the cozy 32-bit library desk, open laptop IDE monitor, 5-row labeled QWERTY keyboard,
    /// and a glowing active keycap highlight as the player types.
    /// </summary>
    public sealed class RQ01_LibraryStudyMinigame : MinigameBase
    {
        const int TotalRounds = 3;
        const float RoundTimeSeconds = 26f;
        const int PenaltyPerError = 5;
        const int PassingAvgScore = 60;
        const float KeyFlashDuration = 0.16f;

        static readonly string[] Snippets =
        {
            "int sum(int a, int b) { return a + b; }",
            "for (int i = 0; i < n; i++) total += i;",
            "vector<int> arr = {1, 2, 3, 5, 8};",
            "public static void main(String[] args)",
            "System.out.println(\"HCMUS KHTN\");",
            "if (ptr != nullptr) delete ptr;",
            "class Node { int data; Node* next; };",
            "while (left <= right) mid = (left + right) / 2;",
            "Stack LIFO, Queue FIFO, Tree O(log n)",
            "TCP bat tay 3 buoc truyen tin cay",
            "Ham de quy can co dieu kien dung",
            "Da hinh OOP cho phep override phuong thuc"
        };

        MinigameStageShell shell;

        TextMeshProUGUI roundChipText;
        TextMeshProUGUI timerChipText;
        TextMeshProUGUI scoreChipText;
        TextMeshProUGUI targetDisplayText;
        TextMeshProUGUI statusFeedbackText;
        TMP_InputField typingInput;
        Button submitButton;
        Image timerBarFill;

        // First-person keyboard highlight over the 5-row QWERTY keyboard
        Image keyHighlightImg;
        RectTransform keyHighlightRt;

        float keyFlashTimer;
        string lastObservedTyped = "";

        readonly int[] selectedSnippetIndices = new int[TotalRounds];
        readonly int[] roundScores = new int[TotalRounds];
        bool playing;
        bool waitingResult;
        int currentRound;
        int currentRoundScore;
        float roundTimeLeft;
        float feedbackTimer;
        int lastSubmitFrame = -1;
        MinigameResult pendingResult;

        public string ActiveSnippetText =>
            (selectedSnippetIndices != null && currentRound >= 0 && currentRound < TotalRounds)
                ? Snippets[selectedSnippetIndices[currentRound]]
                : "";

        public int CurrentScore => currentRoundScore;

        public bool HasKeyboardReady =>
            keyHighlightImg != null && typingInput != null && typingInput.gameObject.activeInHierarchy;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite stageBgSp, Sprite rulerSp, Sprite pointerSp, Sprite roundedSp,
            CharacterAppearanceCatalog catalog = null, Sprite shadowSp = null,
            Sprite handLeftSp = null, Sprite handRightSp = null,
            Sprite handSleeveLeftSp = null, Sprite handSleeveRightSp = null)
        {
            // Optional catalog/hand sprites remain accepted for scene builder & hub compatibility.
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ01_LibraryStudy",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                stageBgSp, new Vector2(880f, 495f));
            shell.SetHeader("Q1 · HỌC BÀI THƯ VIỆN KHTN — GÕ CODE TRÊN LAPTOP",
                "Gõ chính xác đoạn code C++/Java hoặc khái niệm vào laptop trước khi hết giờ (sai/thiếu chữ -5 điểm/lỗi)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            if (shell.StageBackground != null)
            {
                shell.StageBackground.color = Color.white;
                shell.StageBackground.preserveAspect = false;
            }

            // 1. IDE interface framed flush inside the 32-bit laptop screen bezel (x=98..342, y=18..142 on 440x248)
            var laptopFrame = UiFactory.CreatePanel("LibraryLaptopFrame", stage, new Color(0.09f, 0.12f, 0.16f, 0.96f), null, false);
            laptopFrame.rectTransform.anchorMin = new Vector2(0.223f, 0.427f);
            laptopFrame.rectTransform.anchorMax = new Vector2(0.777f, 0.927f);
            laptopFrame.rectTransform.offsetMin = Vector2.zero;
            laptopFrame.rectTransform.offsetMax = Vector2.zero;

            var topBar = UiFactory.CreatePanel("LaptopHeaderBar", laptopFrame.transform, new Color(0.13f, 0.29f, 0.27f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.855f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            roundChipText = UiFactory.CreateText("RoundChip", topBar.transform, "bai_tap.java · Bài 1/3",
                bodyBold, 12.5f, new Color(0.94f, 0.98f, 0.94f, 1f), TextAlignmentOptions.MidlineLeft);
            roundChipText.rectTransform.anchorMin = new Vector2(0.025f, 0f);
            roundChipText.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            roundChipText.rectTransform.offsetMin = Vector2.zero;
            roundChipText.rectTransform.offsetMax = Vector2.zero;

            timerChipText = UiFactory.CreateText("TimerChip", topBar.transform, "Còn 26.0s",
                displayBold, 13.5f, new Color(0.55f, 0.96f, 0.68f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            timerChipText.rectTransform.anchorMin = new Vector2(0.44f, 0f);
            timerChipText.rectTransform.anchorMax = new Vector2(0.70f, 1f);
            timerChipText.rectTransform.offsetMin = Vector2.zero;
            timerChipText.rectTransform.offsetMax = Vector2.zero;

            scoreChipText = UiFactory.CreateText("ScoreChip", topBar.transform, "Điểm: 100/100",
                bodyBold, 12.5f, UiTheme.BannerGold, TextAlignmentOptions.MidlineRight);
            scoreChipText.rectTransform.anchorMin = new Vector2(0.70f, 0f);
            scoreChipText.rectTransform.anchorMax = new Vector2(0.975f, 1f);
            scoreChipText.rectTransform.offsetMin = Vector2.zero;
            scoreChipText.rectTransform.offsetMax = Vector2.zero;

            var timerTrack = UiFactory.CreatePanel("TimerTrack", laptopFrame.transform, new Color(0.07f, 0.09f, 0.13f, 1f), null, false);
            timerTrack.rectTransform.anchorMin = new Vector2(0f, 0.825f);
            timerTrack.rectTransform.anchorMax = new Vector2(1f, 0.855f);
            timerTrack.rectTransform.offsetMin = Vector2.zero;
            timerTrack.rectTransform.offsetMax = Vector2.zero;

            timerBarFill = UiFactory.CreatePanel("TimerFill", timerTrack.transform, new Color(0.34f, 0.84f, 0.48f, 1f), null, false);
            timerBarFill.rectTransform.anchorMin = Vector2.zero;
            timerBarFill.rectTransform.anchorMax = Vector2.one;
            timerBarFill.rectTransform.offsetMin = Vector2.zero;
            timerBarFill.rectTransform.offsetMax = Vector2.zero;

            var codeBox = UiFactory.CreatePanel("TargetCodeBox", laptopFrame.transform, new Color(0.07f, 0.09f, 0.12f, 1f), roundedSp, false);
            codeBox.rectTransform.anchorMin = new Vector2(0.035f, 0.45f);
            codeBox.rectTransform.anchorMax = new Vector2(0.965f, 0.79f);
            codeBox.rectTransform.offsetMin = Vector2.zero;
            codeBox.rectTransform.offsetMax = Vector2.zero;

            var codeLabel = UiFactory.CreateText("CodeHint", codeBox.transform, "// Gõ chính xác dòng bên dưới vào khung nhập:",
                bodyFont, 11.5f, new Color(0.50f, 0.67f, 0.75f, 1f), TextAlignmentOptions.TopLeft);
            codeLabel.rectTransform.anchorMin = new Vector2(0.03f, 0.72f);
            codeLabel.rectTransform.anchorMax = new Vector2(0.97f, 0.94f);
            codeLabel.rectTransform.offsetMin = Vector2.zero;
            codeLabel.rectTransform.offsetMax = Vector2.zero;

            targetDisplayText = UiFactory.CreateText("TargetSnippetText", codeBox.transform, "",
                bodyBold, 16f, Color.white, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            targetDisplayText.richText = true;
            targetDisplayText.rectTransform.anchorMin = new Vector2(0.03f, 0.06f);
            targetDisplayText.rectTransform.anchorMax = new Vector2(0.97f, 0.72f);
            targetDisplayText.rectTransform.offsetMin = Vector2.zero;
            targetDisplayText.rectTransform.offsetMax = Vector2.zero;

            typingInput = UiFactory.CreateCozyInputField("TypingInput", laptopFrame.transform,
                "Bấm vào đây để gõ code...", bodyBold, roundedSp, 96);
            var inBg = typingInput.GetComponent<Image>();
            if (inBg != null) inBg.color = new Color(0.97f, 0.94f, 0.86f, 1f);
            var inRt = typingInput.GetComponent<RectTransform>();
            inRt.anchorMin = new Vector2(0.035f, 0.22f);
            inRt.anchorMax = new Vector2(0.965f, 0.41f);
            inRt.offsetMin = Vector2.zero;
            inRt.offsetMax = Vector2.zero;
            typingInput.onValueChanged.AddListener(_ => OnTypedValueChanged());
            typingInput.onSubmit.AddListener(_ => HandleSubmitRound());

            statusFeedbackText = UiFactory.CreateText("FeedbackText", laptopFrame.transform,
                "Mẹo: Gõ đúng hết dòng tự nộp bài!", bodyBold, 11.5f, new Color(0.72f, 0.82f, 0.92f, 1f), TextAlignmentOptions.MidlineLeft);
            statusFeedbackText.rectTransform.anchorMin = new Vector2(0.035f, 0.04f);
            statusFeedbackText.rectTransform.anchorMax = new Vector2(0.58f, 0.19f);
            statusFeedbackText.rectTransform.offsetMin = Vector2.zero;
            statusFeedbackText.rectTransform.offsetMax = Vector2.zero;

            submitButton = UiFactory.CreateCozyButton("BtnSubmitCode", laptopFrame.transform, "NỘP BÀI [ENTER]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 12.5f, 1.4f, true);
            var subRt = submitButton.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.61f, 0.04f);
            subRt.anchorMax = new Vector2(0.965f, 0.195f);
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = Vector2.zero;
            submitButton.onClick.AddListener(HandleSubmitRound);

            // 2. Active keycap flash highlight rendered behind keycap labels
            keyHighlightImg = UiFactory.CreatePanel("ActiveKeyHighlight", stage, new Color(0.28f, 0.92f, 0.48f, 0f), null, false);
            keyHighlightRt = keyHighlightImg.rectTransform;
            keyHighlightRt.anchorMin = keyHighlightRt.anchorMax = new Vector2(0.5f, 0.5f);
            keyHighlightRt.anchoredPosition = KeyGridToStagePos(2, 3, 11);
            keyHighlightRt.sizeDelta = new Vector2(36f, 15f);

            // 3. Crisp QWERTY keycap labels layered cleanly across the 5-row keyboard
            BuildKeyboardKeyLabels(stage, bodyBold);
        }

        static void BuildKeyboardKeyLabels(RectTransform stage, TMP_FontAsset font)
        {
            var layer = new GameObject("KeyboardKeyLabels", typeof(RectTransform));
            layer.transform.SetParent(stage, false);
            UiFactory.StretchFill(layer.GetComponent<RectTransform>());

            string[] row0 = { "`", "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "BS" };
            string[] row1 = { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P", "[" };
            string[] row2 = { "A", "S", "D", "F", "G", "H", "J", "K", "L", ";", "ENT" };
            string[] row3 = { "Z", "X", "C", "V", "B", "N", "M", ",", ".", "/", "'" };

            for (int c = 0; c < row0.Length; c++)
                SpawnKeyLabel(layer.transform, font, row0[c], KeyGridToStagePos(0, c, row0.Length), row0[c].Length > 1 ? 8.2f : 9.8f, 36f);
            for (int c = 0; c < row1.Length; c++)
                SpawnKeyLabel(layer.transform, font, row1[c], KeyGridToStagePos(1, c, row1.Length), 9.8f, 38f);
            for (int c = 0; c < row2.Length; c++)
                SpawnKeyLabel(layer.transform, font, row2[c], KeyGridToStagePos(2, c, row2.Length), row2[c].Length > 1 ? 8.2f : 9.8f, 38f);
            for (int c = 0; c < row3.Length; c++)
                SpawnKeyLabel(layer.transform, font, row3[c], KeyGridToStagePos(3, c, row3.Length), 9.8f, 40f);

            // Row 4: Left Ctrl/Alt, Center Spacebar, Right Alt/Fn
            float[] botFracs = { 0.07f, 0.205f, 0.50f, 0.795f, 0.93f };
            string[] botLabels = { "CTRL", "ALT", "SPACE", "ALT", "FN" };
            float[] botWidths = { 54f, 48f, 180f, 48f, 54f };
            for (int i = 0; i < botLabels.Length; i++)
            {
                Vector2 pos = BottomRowFracToStagePos(botFracs[i]);
                SpawnKeyLabel(layer.transform, font, botLabels[i], pos, botLabels[i] == "SPACE" ? 9.5f : 7.8f, botWidths[i]);
            }
        }

        static void SpawnKeyLabel(Transform parent, TMP_FontAsset font, string label, Vector2 stagePos, float fontSize, float boxWidth)
        {
            var txt = UiFactory.CreateText("Key_" + label, parent, label, font, fontSize,
                new Color(0.88f, 0.92f, 0.96f, 0.95f), TextAlignmentOptions.Center, FontStyles.Bold);
            txt.raycastTarget = false;
            txt.rectTransform.anchorMin = txt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            txt.rectTransform.anchoredPosition = stagePos;
            txt.rectTransform.sizeDelta = new Vector2(boxWidth, 16f);
        }

        static Vector2 BottomRowFracToStagePos(float frac)
        {
            const float t0 = 4f / 5f;
            float yMid440 = 158f + 4f * 9f + 3.5f;
            float lx0 = 106f - t0 * 18f;
            float rx0 = 334f + t0 * 18f;
            float xMid440 = lx0 + frac * (rx0 - lx0);
            return new Vector2((xMid440 - 220f) * 2.0f, (124f - yMid440) * (495f / 248f));
        }

        public void PrepareShowcaseForTesting(char sampleKey = 'D')
        {
            if (!IsRunning) return;
            if (shell != null && shell.IsIntroVisible) BeginPlay();
            if (typingInput != null)
            {
                typingInput.SetTextWithoutNotify(sampleKey.ToString());
                lastObservedTyped = sampleKey.ToString();
            }
            TriggerKeyForCharacter(sampleKey, isCorrect: true);
            RefreshTypingVisuals();
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            for (int i = 0; i < TotalRounds; i++) roundScores[i] = 92;
            currentRound = TotalRounds;
            currentRoundScore = 92;
            FinishTypingSession();
            shell?.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            PickDistinctSnippets();

            playing = false;
            waitingResult = false;
            currentRound = 0;
            currentRoundScore = 100;
            feedbackTimer = 0f;
            lastObservedTyped = "";
            keyFlashTimer = 0f;
            if (keyHighlightImg != null) keyHighlightImg.color = new Color(1f, 1f, 1f, 0f);

            for (int i = 0; i < TotalRounds; i++) roundScores[i] = 0;
            if (statusFeedbackText != null)
            {
                statusFeedbackText.text = "Mẹo: Gõ đúng hết dòng tự nộp bài!";
                statusFeedbackText.color = new Color(0.72f, 0.82f, 0.92f, 1f);
            }

            PrepareRound(0);

            shell.ShowIntro(
                "HỌC BÀI THƯ VIỆN — GÕ CODE TRÊN LAPTOP",
                "Ngồi vào bàn tự học Thư viện hoàn thành <b>3 bài gõ code C++/Java & khái niệm</b>!\n" +
                "- Mỗi bài có <b>26 giây</b>. Gõ sai hoặc thiếu ký tự bị trừ <b>5 điểm/lỗi</b>.\n" +
                "- Điểm trung bình từ <b>60/100</b> trở lên qua bài (+80 Xu, +25 Kiến thức; đạt >= 85 thưởng thêm +5 Kiến thức).",
                BeginPlay);
        }

        void PickDistinctSnippets()
        {
            var pool = new List<int>(Snippets.Length);
            for (int i = 0; i < Snippets.Length; i++) pool.Add(i);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int swap = Random.Range(0, i + 1);
                (pool[i], pool[swap]) = (pool[swap], pool[i]);
            }
            for (int r = 0; r < TotalRounds; r++)
                selectedSnippetIndices[r] = pool[r % pool.Count];
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            PrepareRound(0);
            FocusInputField();
        }

        void PrepareRound(int roundIdx)
        {
            currentRound = Mathf.Clamp(roundIdx, 0, TotalRounds - 1);
            roundTimeLeft = RoundTimeSeconds;
            currentRoundScore = 100;
            lastObservedTyped = "";
            if (typingInput != null)
                typingInput.SetTextWithoutNotify("");
            RefreshTypingVisuals();
        }

        void FocusInputField()
        {
            if (typingInput == null) return;
            typingInput.Select();
            typingInput.ActivateInputField();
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
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= dt;
                if (feedbackTimer <= 0f && statusFeedbackText != null)
                {
                    statusFeedbackText.text = "Mẹo: Gõ đúng hết dòng tự nộp bài!";
                    statusFeedbackText.color = new Color(0.72f, 0.82f, 0.92f, 1f);
                }
            }

            UpdateKeyHighlightAnimation(dt);

            if (!playing || waitingResult) return;

            roundTimeLeft = Mathf.Max(0f, roundTimeLeft - dt);
            RefreshTimerUi();

            if (Input.GetKeyDown(KeyCode.Backspace))
                TriggerSpecificKeyPress(row: 0, col: 11, colsInRow: 12, isSpace: false, isCorrect: true);

            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                TriggerSpecificKeyPress(row: 2, col: 10, colsInRow: 11, isSpace: false, isCorrect: true);
                HandleSubmitRound();
                return;
            }

            if (roundTimeLeft <= 0f)
                HandleSubmitRound();
        }

        void UpdateKeyHighlightAnimation(float dt)
        {
            if (keyFlashTimer > 0f)
            {
                keyFlashTimer = Mathf.Max(0f, keyFlashTimer - dt);
                if (keyHighlightImg != null)
                {
                    Color c = keyHighlightImg.color;
                    c.a = Mathf.Clamp01(keyFlashTimer / KeyFlashDuration) * 0.80f;
                    keyHighlightImg.color = c;
                }
            }
        }

        void OnTypedValueChanged()
        {
            if (!playing || waitingResult) return;

            string target = ActiveSnippetText;
            string typed = typingInput != null ? typingInput.text : "";

            if (typed.Length > lastObservedTyped.Length)
            {
                char ch = typed[typed.Length - 1];
                int idx = typed.Length - 1;
                bool match = idx < target.Length && target[idx] == ch;
                TriggerKeyForCharacter(ch, match);
            }
            else if (typed.Length < lastObservedTyped.Length)
            {
                TriggerSpecificKeyPress(row: 0, col: 11, colsInRow: 12, isSpace: false, isCorrect: true);
            }
            lastObservedTyped = typed;

            RefreshTypingVisuals();

            if (!string.IsNullOrEmpty(target) && typed == target)
                HandleSubmitRound();
        }

        void TriggerKeyForCharacter(char ch, bool isCorrect)
        {
            if (!TryMapCharToQwertyKey(ch, out int row, out int col, out int colsInRow, out bool isSpace))
                return;
            TriggerSpecificKeyPress(row, col, colsInRow, isSpace, isCorrect);
        }

        void TriggerSpecificKeyPress(int row, int col, int colsInRow, bool isSpace, bool isCorrect)
        {
            Vector2 keyPos = isSpace
                ? KeyGridToStagePos(4, 5, 11)
                : KeyGridToStagePos(row, col, colsInRow);

            if (keyHighlightRt != null && keyHighlightImg != null)
            {
                keyHighlightRt.anchoredPosition = keyPos;
                keyHighlightRt.sizeDelta = isSpace ? new Vector2(180f, 15f) : new Vector2(36f, 15f);
                keyHighlightImg.color = isCorrect
                    ? new Color(0.28f, 0.92f, 0.48f, 0.82f)
                    : new Color(1f, 0.42f, 0.38f, 0.82f);
                keyFlashTimer = KeyFlashDuration;
            }
        }

        // Exact pixel-matched mapping onto q1-library-stage.png's 5-row perspective keyboard (440x248 -> 880x495)
        static Vector2 KeyGridToStagePos(int row, int col, int colsInRow)
        {
            float t0 = row / 5f;
            float yMid440 = 158f + row * 9f + 3.5f;
            float lx0 = 106f - t0 * 18f;
            float rx0 = 334f + t0 * 18f;
            float xMid440 = row == 4
                ? 220f
                : lx0 + (col + 0.5f) * (rx0 - lx0) / Mathf.Max(1, colsInRow);

            float sx = (xMid440 - 220f) * 2.0f;
            float sy = (124f - yMid440) * (495f / 248f);
            return new Vector2(sx, sy);
        }

        static bool TryMapCharToQwertyKey(char ch, out int row, out int col, out int colsInRow, out bool isSpace)
        {
            if (ch == ' ')
            {
                row = 4; col = 5; colsInRow = 11; isSpace = true;
                return true;
            }

            isSpace = false;
            char lower = char.ToLowerInvariant(ch);

            // Row 0: Number row (12 cols)
            string row0 = "`1234567890=";
            string row0Shift = "~!@#$%^&*()+";
            int idx0 = row0.IndexOf(lower);
            if (idx0 < 0) idx0 = row0Shift.IndexOf(ch);
            if (idx0 < 0 && (ch == '-' || ch == '_')) idx0 = 11;
            if (idx0 >= 0)
            {
                row = 0; col = idx0; colsInRow = 12;
                return true;
            }

            // Row 1: Top alpha row (11 cols)
            string row1 = "qwertyuiop[";
            string row1Shift = "QWERTYUIOP{";
            int idx1 = row1.IndexOf(lower);
            if (idx1 < 0) idx1 = row1Shift.IndexOf(ch);
            if (idx1 < 0 && (ch == ']' || ch == '}')) idx1 = 10;
            if (idx1 >= 0)
            {
                row = 1; col = idx1; colsInRow = 11;
                return true;
            }

            // Row 2: Home alpha row (11 cols)
            string row2 = "asdfghjkl;'";
            string row2Shift = "ASDFGHJKL:\"";
            int idx2 = row2.IndexOf(lower);
            if (idx2 < 0) idx2 = row2Shift.IndexOf(ch);
            if (idx2 >= 0)
            {
                row = 2; col = idx2; colsInRow = 11;
                return true;
            }

            // Row 3: Bottom alpha row (11 cols)
            string row3 = "zxcvbnm,./\\";
            string row3Shift = "ZXCVBNM<>?|";
            int idx3 = row3.IndexOf(lower);
            if (idx3 < 0) idx3 = row3Shift.IndexOf(ch);
            if (idx3 >= 0)
            {
                row = 3; col = idx3; colsInRow = 11;
                return true;
            }

            row = 2; col = 6; colsInRow = 11;
            return true;
        }

        void HandleSubmitRound()
        {
            if (!playing || waitingResult) return;
            if (Time.frameCount == lastSubmitFrame) return;
            lastSubmitFrame = Time.frameCount;

            EvaluateRoundScore();
            roundScores[currentRound] = currentRoundScore;

            if (currentRoundScore >= 85)
                ShowFeedback($"Xuất sắc! Đạt {currentRoundScore}/100 điểm.", new Color(0.42f, 0.96f, 0.56f, 1f));
            else if (currentRoundScore >= 60)
                ShowFeedback($"Tạm ổn: {currentRoundScore}/100 điểm.", new Color(1f, 0.88f, 0.36f, 1f));
            else
            {
                shell.TriggerShake(6f, 0.18f);
                ShowFeedback($"Hơi nhiều lỗi ({currentRoundScore}/100 điểm)!", new Color(1f, 0.46f, 0.42f, 1f));
            }

            if (currentRound + 1 >= TotalRounds)
            {
                FinishTypingSession();
            }
            else
            {
                PrepareRound(currentRound + 1);
                FocusInputField();
            }
        }

        void EvaluateRoundScore()
        {
            string target = ActiveSnippetText;
            string typed = typingInput != null ? typingInput.text : "";
            int errors = 0;

            int minLen = Mathf.Min(target.Length, typed.Length);
            for (int i = 0; i < minLen; i++)
            {
                if (typed[i] != target[i])
                    errors++;
            }
            errors += Mathf.Abs(target.Length - typed.Length);
            currentRoundScore = Mathf.Clamp(100 - errors * PenaltyPerError, 0, 100);
        }

        void RefreshTypingVisuals()
        {
            string target = ActiveSnippetText;
            string typed = typingInput != null ? typingInput.text : "";

            int liveErrors = Mathf.Max(0, typed.Length - target.Length);
            int minLen = Mathf.Min(target.Length, typed.Length);
            for (int i = 0; i < minLen; i++)
            {
                if (typed[i] != target[i]) liveErrors++;
            }
            currentRoundScore = Mathf.Clamp(100 - liveErrors * PenaltyPerError, 0, 100);

            string fileLabel = (target.Contains("class") || target.Contains("System") || target.Contains("main"))
                ? "bai_tap.java"
                : (target.Contains(";") ? "cau_truc.cpp" : "ly_thuyet.txt");

            if (roundChipText != null)
                roundChipText.text = $"{fileLabel} · Bài {currentRound + 1}/{TotalRounds}";
            if (scoreChipText != null)
                scoreChipText.text = $"Điểm: {currentRoundScore}/100";

            if (targetDisplayText != null)
            {
                var sb = new System.Text.StringBuilder(target.Length * 20);
                for (int i = 0; i < target.Length; i++)
                {
                    string safeChar = EscapeRichChar(target[i]);
                    if (i < typed.Length)
                    {
                        bool match = typed[i] == target[i];
                        sb.Append(match ? "<color=#5CE67A>" : "<color=#FF5C5C><u>");
                        sb.Append(safeChar);
                        sb.Append(match ? "</color>" : "</u></color>");
                    }
                    else if (i == typed.Length)
                    {
                        sb.Append("<color=#FFD84A><b>");
                        sb.Append(safeChar);
                        sb.Append("</b></color>");
                    }
                    else
                    {
                        sb.Append("<color=#D2DCE8>");
                        sb.Append(safeChar);
                        sb.Append("</color>");
                    }
                }
                targetDisplayText.text = sb.ToString();
            }

            RefreshTimerUi();
        }

        static string EscapeRichChar(char c)
        {
            if (c == '<') return "<noparse><</noparse>";
            if (c == '>') return "<noparse>></noparse>";
            return c.ToString();
        }

        void RefreshTimerUi()
        {
            float ratio = Mathf.Clamp01(roundTimeLeft / RoundTimeSeconds);
            if (timerChipText != null)
            {
                timerChipText.text = $"Còn {roundTimeLeft:0.0}s";
                timerChipText.color = roundTimeLeft < 6f
                    ? new Color(1f, 0.45f, 0.42f, 1f)
                    : new Color(0.55f, 0.96f, 0.68f, 1f);
            }
            if (timerBarFill != null)
            {
                timerBarFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
                timerBarFill.color = roundTimeLeft < 6f
                    ? new Color(0.92f, 0.34f, 0.28f, 1f)
                    : new Color(0.34f, 0.84f, 0.48f, 1f);
            }
        }

        void ShowFeedback(string text, Color col)
        {
            if (statusFeedbackText == null) return;
            statusFeedbackText.text = text;
            statusFeedbackText.color = col;
            feedbackTimer = 2.0f;
        }

        void FinishTypingSession()
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;
            int total = 0;
            for (int i = 0; i < TotalRounds; i++) total += roundScores[i];
            int avg = Mathf.RoundToInt(total / (float)TotalRounds);
            bool won = avg >= PassingAvgScore;
            int bonusKnow = (won && avg >= 85) ? 5 : 0;

            if (won)
            {
                string rank = avg >= 90 ? "RANK S" : (avg >= 75 ? "RANK A" : "RANK B");
                Color rCol = avg >= 90 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Hoàn thành Học bài Thư viện: 3 bài gõ code (Điểm TB {avg}/100)!",
                    bonusKnowledge: bonusKnow);

                shell.ShowResult(rank, rCol, "HOÀN THÀNH HỌC BÀI THƯ VIỆN!",
                    $"Đã hoàn thành <b>3/3</b> bài · Điểm trung bình: <b>{avg}/100</b> (Vòng 1: {roundScores[0]} · Vòng 2: {roundScores[1]} · Vòng 3: {roundScores[2]})\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardKnowledge + bonusKnow} Kiến thức</b>" +
                    (bonusKnow > 0 ? " (gồm +5 bonus chính xác >= 85!)" : ""),
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, $"Điểm gõ code mới đạt {avg}/100 (cần >= {PassingAvgScore}).");
                shell.ShowResult("CHƯA ĐẠT", new Color(0.56f, 0.30f, 0.24f, 1f), "GÕ CODE CHƯA ĐẠT YÊU CẦU!",
                    $"Điểm trung bình: <b>{avg}/100</b> — cần tối thiểu <b>{PassingAvgScore}/100</b>.\nHãy gõ chính xác hơn trước khi hết giờ nhé!",
                    () => CompleteMinigame(pendingResult));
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
