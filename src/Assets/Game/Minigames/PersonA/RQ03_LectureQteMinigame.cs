using System.Collections.Generic;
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
    /// RQ-03: Nghe giảng trên lớp (4-Lane Rhythm QTE with KHTN Chalkboard + Lecturer Stage).
    /// Top half shows the real KHTN green chalkboard & HCMUS lecturer sprite with calculus formulas
    /// chalked progressively as notes are hit; bottom half runs a 4-lane rhythm highway (← ↓ ↑ → / WASD)
    /// backed by LightweightUiPool&lt;Image&gt;. Reach >= 75% notebook fill across 20 notes to pass!
    /// </summary>
    public sealed class RQ03_LectureQteMinigame : MinigameBase
    {
        const int TotalNotes = 20;
        const float PassFillThreshold = 75f;
        const float SpawnTopY = 232f;
        const float HitZoneY = 44f;
        const float NoteSpeed = 195f;
        const float PerfectWindowPx = 22f;
        const float GoodWindowPx = 44f;

        static readonly string[] ChalkFormulas =
        {
            "f'(x) = lim [f(x+h) - f(x)] / h",
            "∫ u·dv = u·v - ∫ v·du",
            "∑ (1 / n²) = π² / 6  (Hội tụ)",
            "det(A - λI) = 0  (Trị riêng)",
            "O(n log n) — Chia để trị KHTN"
        };

        sealed class ActiveNote
        {
            public int lane;
            public float y;
            public Image visual;
        }

        MinigameStageShell shell;
        LightweightUiPool<Image> notePool;
        readonly List<ActiveNote> activeNotes = new List<ActiveNote>(16);

        Sprite[] arrowSprites;
        RectTransform laneContainer;
        Image[] laneFlashImages;
        RectTransform[] hitPadRects;
        float[] laneFlashTimers = new float[4];

        TextMeshProUGUI chalkFormulaText;
        TextMeshProUGUI comboText;
        TextMeshProUGUI fillPercentText;
        Image fillBarImage;
        TextMeshProUGUI noteCounterText;
        TextMeshProUGUI judgePopupText;

        bool playing;
        bool waitingResult;
        int notesSpawned;
        int notesResolved;
        int perfectCount;
        int goodCount;
        int combo;
        int maxCombo;
        float notebookFill; // 0..100
        float spawnTimer;
        float judgeTimer;
        MinigameResult pendingResult;

        static readonly float[] LaneXs = { -150f, -50f, 50f, 150f };

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite chalkboardSp, Sprite lecturerSp, Sprite[] laneArrowSprites, Sprite hitPadSp, Sprite roundedSp)
        {
            arrowSprites = laneArrowSprites;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ03_LectureQTE",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.SetHeader("Q3 · NGHE GIẢNG LỚP B204 — GHI CHÉP QTE 4 LÀN", "Bấm [← ↓ ↑ →] hoặc [A S W D] khi nốt mũi tên trượt vào ô đích phát sáng");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Classroom warm cream wall upper backdrop + wooden lecture desk lower half
            var wallBg = UiFactory.CreatePanel("ClassroomWallBg", stage, new Color(0.92f, 0.87f, 0.77f, 1f), null, false);
            UiFactory.StretchFill(wallBg.rectTransform);

            // Top Half: Genuine KHTN Chalkboard + HCMUS Lecturer Sprite!
            var boardBg = UiFactory.CreatePanel("KhtnChalkboard", stage,
                chalkboardSp != null ? Color.white : new Color(0.11f, 0.30f, 0.21f, 1f), chalkboardSp, false);
            boardBg.rectTransform.anchorMin = new Vector2(0.04f, 0.56f);
            boardBg.rectTransform.anchorMax = new Vector2(0.76f, 0.96f);
            boardBg.rectTransform.offsetMin = Vector2.zero;
            boardBg.rectTransform.offsetMax = Vector2.zero;

            var boardHeader = UiFactory.CreateText("BoardHeader", boardBg.transform, "BÀI GIẢNG GIẢI TÍCH 1B · PHÒNG B204",
                displayBold, 14f, new Color(0.98f, 0.94f, 0.72f, 0.92f), TextAlignmentOptions.TopLeft, FontStyles.Bold);
            boardHeader.rectTransform.anchorMin = new Vector2(0f, 1f);
            boardHeader.rectTransform.anchorMax = new Vector2(1f, 1f);
            boardHeader.rectTransform.pivot = new Vector2(0f, 1f);
            boardHeader.rectTransform.anchoredPosition = new Vector2(22f, -14f);
            boardHeader.rectTransform.sizeDelta = new Vector2(-44f, 24f);

            chalkFormulaText = UiFactory.CreateText("ChalkFormulas", boardBg.transform, "",
                bodyBold, 14f, new Color(0.96f, 0.98f, 0.95f, 0.96f), TextAlignmentOptions.TopLeft);
            chalkFormulaText.rectTransform.anchorMin = new Vector2(0f, 0f);
            chalkFormulaText.rectTransform.anchorMax = new Vector2(1f, 1f);
            chalkFormulaText.rectTransform.offsetMin = new Vector2(24f, 14f);
            chalkFormulaText.rectTransform.offsetMax = new Vector2(-24f, -42f);

            // Real 32-bit HCMUS Lecturer Sprite standing beside the chalkboard!
            if (lecturerSp != null)
            {
                var lectImg = UiFactory.CreatePanel("HcmusLecturer", stage, Color.white, lecturerSp, false);
                lectImg.preserveAspect = true;
                lectImg.rectTransform.anchorMin = new Vector2(0.77f, 0.54f);
                lectImg.rectTransform.anchorMax = new Vector2(0.96f, 0.97f);
                lectImg.rectTransform.offsetMin = Vector2.zero;
                lectImg.rectTransform.offsetMax = Vector2.zero;
            }

            // Bottom Half: Wooden lecture desk & 4-Lane Rhythm Highway!
            var deskBg = UiFactory.CreatePanel("DeskSurface", stage, new Color(0.32f, 0.21f, 0.13f, 1f), null, false);
            deskBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            deskBg.rectTransform.anchorMax = new Vector2(1f, 0.54f);
            deskBg.rectTransform.offsetMin = Vector2.zero;
            deskBg.rectTransform.offsetMax = Vector2.zero;

            // Central 4-lane rhythm highway deck
            var deck = UiFactory.CreatePanel("RhythmHighwayDeck", stage, new Color(0.14f, 0.17f, 0.20f, 0.96f), roundedSp, false);
            deck.rectTransform.anchorMin = deck.rectTransform.anchorMax = deck.rectTransform.pivot = new Vector2(0.42f, 0f);
            deck.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            deck.rectTransform.sizeDelta = new Vector2(436f, 256f);
            laneContainer = deck.rectTransform;

            // Lane dividers, flash strips, hit-zone receptor pads & key labels
            laneFlashImages = new Image[4];
            hitPadRects = new RectTransform[4];
            string[] laneKeys = { "← / A", "↓ / S", "↑ / W", "→ / D" };
            Color[] laneTints =
            {
                new Color(0.95f, 0.48f, 0.26f, 0f),
                new Color(0.30f, 0.62f, 0.95f, 0f),
                new Color(0.32f, 0.78f, 0.46f, 0f),
                new Color(0.95f, 0.74f, 0.24f, 0f)
            };

            // Horizontal golden Hit Zone guide line
            var hitLine = UiFactory.CreatePanel("HitZoneLine", laneContainer, new Color(1f, 0.88f, 0.36f, 0.45f), null, false);
            hitLine.rectTransform.anchorMin = hitLine.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hitLine.rectTransform.anchoredPosition = new Vector2(0f, HitZoneY);
            hitLine.rectTransform.sizeDelta = new Vector2(416f, 4f);

            for (int i = 0; i < 4; i++)
            {
                var flash = UiFactory.CreatePanel($"LaneFlash_{i}", laneContainer, laneTints[i], null, false);
                flash.rectTransform.anchorMin = flash.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                flash.rectTransform.pivot = new Vector2(0.5f, 0f);
                flash.rectTransform.anchoredPosition = new Vector2(LaneXs[i], 6f);
                flash.rectTransform.sizeDelta = new Vector2(92f, 244f);
                laneFlashImages[i] = flash;

                var pad = UiFactory.CreatePanel($"HitPad_{i}", laneContainer, Color.white, hitPadSp, false);
                pad.type = Image.Type.Simple;
                pad.rectTransform.anchorMin = pad.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                pad.rectTransform.anchoredPosition = new Vector2(LaneXs[i], HitZoneY);
                pad.rectTransform.sizeDelta = new Vector2(56f, 56f);
                hitPadRects[i] = pad.rectTransform;

                var kTxt = UiFactory.CreateText($"LaneKey_{i}", laneContainer, laneKeys[i],
                    bodyBold, 12.5f, new Color(0.94f, 0.90f, 0.78f, 1f), TextAlignmentOptions.Center);
                kTxt.rectTransform.anchorMin = kTxt.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                kTxt.rectTransform.anchoredPosition = new Vector2(LaneXs[i], 10f);
                kTxt.rectTransform.sizeDelta = new Vector2(90f, 20f);
            }

            // Right Side: Notebook Fill Gauge + Combo Counter + Note Progress!
            var rightBox = UiFactory.CreatePanel("NotebookGaugeCard", stage, Color.white, sectionBoxSp, false, 1.3f);
            rightBox.rectTransform.anchorMin = rightBox.rectTransform.anchorMax = rightBox.rectTransform.pivot = new Vector2(1f, 0f);
            rightBox.rectTransform.anchoredPosition = new Vector2(-18f, 14f);
            rightBox.rectTransform.sizeDelta = new Vector2(238f, 246f);

            var gTitle = UiFactory.CreateText("GTitle", rightBox.transform, "VỞ GHI CHÉP",
                displayBold, 16f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            gTitle.rectTransform.anchorMin = new Vector2(0f, 1f); gTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            gTitle.rectTransform.pivot = new Vector2(0.5f, 1f); gTitle.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            gTitle.rectTransform.sizeDelta = new Vector2(-16f, 26f);

            fillPercentText = UiFactory.CreateText("FillPct", rightBox.transform, "0% (Đạt ≥ 75%)",
                bodyBold, 14.5f, new Color(0.18f, 0.48f, 0.28f, 1f), TextAlignmentOptions.Center);
            fillPercentText.rectTransform.anchorMin = new Vector2(0f, 1f); fillPercentText.rectTransform.anchorMax = new Vector2(1f, 1f);
            fillPercentText.rectTransform.pivot = new Vector2(0.5f, 1f); fillPercentText.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            fillPercentText.rectTransform.sizeDelta = new Vector2(-16f, 24f);

            var barBg = UiFactory.CreatePanel("FillBarBg", rightBox.transform, new Color(0.24f, 0.18f, 0.14f, 0.86f), roundedSp, false);
            barBg.rectTransform.anchorMin = barBg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            barBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            barBg.rectTransform.anchoredPosition = new Vector2(0f, -74f);
            barBg.rectTransform.sizeDelta = new Vector2(198f, 22f);

            fillBarImage = UiFactory.CreatePanel("FillBar", barBg.transform, new Color(0.26f, 0.78f, 0.44f, 1f), roundedSp, false);
            fillBarImage.rectTransform.anchorMin = new Vector2(0f, 0f);
            fillBarImage.rectTransform.anchorMax = new Vector2(0f, 1f);
            fillBarImage.rectTransform.offsetMin = new Vector2(2f, 2f);
            fillBarImage.rectTransform.offsetMax = new Vector2(-2f, -2f);

            // 75% pass line marker
            var passMark = UiFactory.CreatePanel("PassLine75", barBg.transform, new Color(1f, 0.88f, 0.25f, 1f), null, false);
            passMark.rectTransform.anchorMin = new Vector2(0.75f, 0f);
            passMark.rectTransform.anchorMax = new Vector2(0.75f, 1f);
            passMark.rectTransform.sizeDelta = new Vector2(3f, 6f);

            comboText = UiFactory.CreateText("Combo", rightBox.transform, "COMBO x0",
                displayBold, 24f, new Color(0.78f, 0.46f, 0.08f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            comboText.rectTransform.anchorMin = new Vector2(0f, 0f); comboText.rectTransform.anchorMax = new Vector2(1f, 0f);
            comboText.rectTransform.pivot = new Vector2(0.5f, 0f); comboText.rectTransform.anchoredPosition = new Vector2(0f, 66f);
            comboText.rectTransform.sizeDelta = new Vector2(-16f, 38f);

            noteCounterText = UiFactory.CreateText("NoteCount", rightBox.transform, "Nốt: 0 / 20",
                bodyBold, 14f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            noteCounterText.rectTransform.anchorMin = new Vector2(0f, 0f); noteCounterText.rectTransform.anchorMax = new Vector2(1f, 0f);
            noteCounterText.rectTransform.pivot = new Vector2(0.5f, 0f); noteCounterText.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            noteCounterText.rectTransform.sizeDelta = new Vector2(-16f, 24f);

            // Center Judgement Popup floating above highway
            judgePopupText = UiFactory.CreateText("JudgePopup", laneContainer, "",
                displayBold, 24f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            judgePopupText.rectTransform.anchorMin = judgePopupText.rectTransform.anchorMax = new Vector2(0.5f, 0.62f);
            judgePopupText.rectTransform.sizeDelta = new Vector2(280f, 38f);
            var jpShadow = judgePopupText.gameObject.AddComponent<Shadow>();
            jpShadow.effectColor = new Color(0.10f, 0.08f, 0.06f, 0.92f);
            jpShadow.effectDistance = new Vector2(2f, -2f);

            // Prewarm Zero-GC LightweightUiPool for sliding arrow note gems!
            notePool = new LightweightUiPool<Image>(laneContainer, parent =>
            {
                var go = new GameObject("PooledArrowNote", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(48f, 48f);
                var img = go.GetComponent<Image>();
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
                return img;
            }, prewarmCount: 16);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            ClearActiveNotes();
            playing = false;
            waitingResult = false;
            notesSpawned = 0;
            notesResolved = 0;
            perfectCount = 0;
            goodCount = 0;
            combo = 0;
            maxCombo = 0;
            notebookFill = 0f;
            spawnTimer = 0.45f;
            judgeTimer = 0f;
            judgePopupText.text = "";
            RefreshStatsAndChalkboard();

            shell.ShowIntro(
                "NGHE GIẢNG LỚP B204 — QTE 4 LÀN",
                "Thầy đang giảng bài Giải tích trên bảng xanh!\n" +
                "• Gõ đúng phím <b>[← ↓ ↑ →]</b> hoặc <b>[A S W D]</b> khi nốt mũi tên trượt vào ô đích phát sáng.\n" +
                "• Chép đạt <b>≥ 75% vở</b> sau 20 nốt nhận <b>+80 Xu, +30 Kiến thức</b> (Combo ≥ 10 thưởng thêm <b>+10 Kiến thức</b>)!",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            spawnTimer = 0.25f;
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

            // Animate lane flashes & hit pad spring-back
            for (int i = 0; i < 4; i++)
            {
                if (laneFlashTimers[i] > 0f)
                {
                    laneFlashTimers[i] = Mathf.Max(0f, laneFlashTimers[i] - dt * 4f);
                    var c = laneFlashImages[i].color;
                    c.a = laneFlashTimers[i] * 0.42f;
                    laneFlashImages[i].color = c;
                    hitPadRects[i].localScale = Vector3.one * (1f + laneFlashTimers[i] * 0.18f);
                }
            }
            if (judgeTimer > 0f)
            {
                judgeTimer -= dt;
                if (judgeTimer <= 0f) judgePopupText.text = "";
            }

            if (!playing || waitingResult) return;

            // Spawn notes steadily until 20 notes spawned
            if (notesSpawned < TotalNotes)
            {
                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    SpawnNote(Random.Range(0, 4));
                    notesSpawned++;
                    // Slightly faster cadence in second half
                    spawnTimer = notesSpawned > 10 ? 0.48f : 0.58f;
                }
            }

            // Read 4-lane key presses (Arrow keys or WASD)
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) TryHitLane(0);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) TryHitLane(1);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) TryHitLane(2);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) TryHitLane(3);

            // Move active pooled notes downward & detect misses
            for (int i = activeNotes.Count - 1; i >= 0; i--)
            {
                var n = activeNotes[i];
                n.y -= NoteSpeed * dt;
                n.visual.rectTransform.anchoredPosition = new Vector2(LaneXs[n.lane], n.y);

                if (n.y < HitZoneY - GoodWindowPx - 14f)
                {
                    notePool.Return(n.visual);
                    activeNotes.RemoveAt(i);
                    notesResolved++;
                    combo = 0;
                    ShowJudge("MISS!", new Color(1f, 0.42f, 0.38f, 1f));
                    RefreshStatsAndChalkboard();
                }
            }

            if (notesSpawned >= TotalNotes && activeNotes.Count == 0)
                FinishMinigame();
        }

        void SpawnNote(int lane)
        {
            var img = notePool.Rent();
            if (img == null) return;
            if (arrowSprites != null && lane < arrowSprites.Length)
                img.sprite = arrowSprites[lane];
            img.rectTransform.anchoredPosition = new Vector2(LaneXs[lane], SpawnTopY);
            img.transform.SetAsLastSibling();
            if (judgePopupText != null) judgePopupText.transform.SetAsLastSibling();

            activeNotes.Add(new ActiveNote { lane = lane, y = SpawnTopY, visual = img });
        }

        void TryHitLane(int lane)
        {
            laneFlashTimers[lane] = 1f;

            // Find closest note in this lane within hit window
            int bestIdx = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < activeNotes.Count; i++)
            {
                if (activeNotes[i].lane != lane) continue;
                float d = Mathf.Abs(activeNotes[i].y - HitZoneY);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }

            if (bestIdx < 0 || bestDist > GoodWindowPx + 10f)
            {
                combo = 0;
                ShowJudge("LỆCH NHỊP!", new Color(1f, 0.56f, 0.34f, 1f));
                RefreshStatsAndChalkboard();
                return;
            }

            var hitNote = activeNotes[bestIdx];
            notePool.Return(hitNote.visual);
            activeNotes.RemoveAt(bestIdx);
            notesResolved++;

            if (bestDist <= PerfectWindowPx)
            {
                perfectCount++;
                combo++;
                maxCombo = Mathf.Max(maxCombo, combo);
                notebookFill = Mathf.Min(100f, notebookFill + 6.2f);
                ShowJudge($"PERFECT! ★ x{combo}", new Color(1f, 0.90f, 0.24f, 1f));
            }
            else
            {
                goodCount++;
                combo++;
                maxCombo = Mathf.Max(maxCombo, combo);
                notebookFill = Mathf.Min(100f, notebookFill + 4.6f);
                ShowJudge($"GOOD! x{combo}", new Color(0.46f, 0.98f, 0.54f, 1f));
            }

            RefreshStatsAndChalkboard();
        }

        void FinishMinigame()
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;
            bool won = notebookFill >= PassFillThreshold;
            int bonusKnow = (won && maxCombo >= 10) ? 10 : 0;

            if (won)
            {
                string rank = maxCombo >= 15 ? "RANK S" : (notebookFill >= 90f ? "RANK A" : "RANK B");
                Color rCol = maxCombo >= 15 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Chép bài lớp B204 đạt {notebookFill:0}% (Max Combo x{maxCombo})!",
                    bonusKnowledge: bonusKnow);

                shell.ShowResult(rank, rCol, "CHÉP BÀI ĐẦY ĐỦ!",
                    $"Độ đầy vở: <b>{notebookFill:0}%</b> · Perfect: <b>{perfectCount}</b> · Max Combo: <b>x{maxCombo}</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardKnowledge + bonusKnow} Kiến thức</b>" +
                    (bonusKnow > 0 ? " (gồm +10 bonus Combo ≥10!)" : ""),
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, $"Chép bài mới được {notebookFill:0}% (cần ≥ 75%).");
                shell.ShowResult("CHƯA ĐẠT", new Color(0.56f, 0.30f, 0.24f, 1f), "CHÉP CHƯA KỊP BÀI!",
                    $"Độ đầy vở: <b>{notebookFill:0}%</b> — cần đạt tối thiểu <b>75%</b>.\nTập trung nghe thầy giảng lại nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void RefreshStatsAndChalkboard()
        {
            if (fillPercentText != null)
                fillPercentText.text = $"{notebookFill:0}% (Đạt ≥ 75%)";
            if (fillBarImage != null)
                fillBarImage.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(notebookFill / 100f), 1f);
            if (comboText != null)
                comboText.text = $"COMBO x{combo}";
            if (noteCounterText != null)
                noteCounterText.text = $"Nốt: {notesResolved} / {TotalNotes}";

            if (chalkFormulaText != null)
            {
                int unlockedLines = Mathf.Clamp(Mathf.FloorToInt(notebookFill / 20f) + (notesResolved > 0 ? 1 : 0), 0, ChalkFormulas.Length);
                string txt = "";
                for (int i = 0; i < unlockedLines; i++)
                    txt += "• " + ChalkFormulas[i] + "\n";
                if (unlockedLines == 0)
                    txt = "<color=#B5D4BE><i>(Sẵn sàng gõ nốt để chép công thức thầy viết lên bảng...)</i></color>";
                chalkFormulaText.text = txt.TrimEnd();
            }
        }

        void ShowJudge(string msg, Color col)
        {
            if (judgePopupText == null) return;
            judgePopupText.text = msg;
            judgePopupText.color = col;
            judgeTimer = 0.45f;
        }

        void ClearActiveNotes()
        {
            for (int i = 0; i < activeNotes.Count; i++)
                notePool?.Return(activeNotes[i].visual);
            activeNotes.Clear();
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            ClearActiveNotes();
            if (shell != null) shell.HideAll();
        }
    }
}
