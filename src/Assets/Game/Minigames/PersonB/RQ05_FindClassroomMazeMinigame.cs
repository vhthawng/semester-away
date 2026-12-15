using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Pooling;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-05: Tìm phòng học lặp lại (Physics &amp; Movement).
    /// Navigate through the Building A-B-C maze within 60 seconds while dodging pooled
    /// oncoming students (collision triggers pushback and screen shake).
    /// </summary>
    public sealed class RQ05_FindClassroomMazeMinigame : MinigameBase
    {
        const int Cols = 13;
        const int Rows = 9;
        const float TimeLimitSeconds = 60f;
        const float CellSize = 44f;

        // 1 = Wall, 0 = Walkable corridor. Guaranteed solvable from (1,1) to (11,7).
        static readonly int[,] MazeGrid =
        {
            { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 },
            { 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1 },
            { 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1 },
            { 1, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 1 },
            { 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 0, 1 },
            { 1, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1 },
            { 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1 },
            { 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1 },
            { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 }
        };

        sealed class CrowdWalker
        {
            public Image visual;
            public Vector2 pos;
            public Vector2 pointA;
            public Vector2 pointB;
            public float speed;
            public bool goingToB = true;
        }

        MinigameStageShell shell;
        RectTransform mazeBoardRect;
        RectTransform playerTokenRect;
        TextMeshProUGUI timerText;
        TextMeshProUGUI bumpText;
        GenericObjectPool<Image> studentPool;
        readonly List<CrowdWalker> walkers = new List<CrowdWalker>();

        Vector2 playerGridPos; // continuous cell-space (col, row)
        Vector2 startGridPos = new Vector2(1f, 1f);
        Vector2 goalGridPos = new Vector2(11f, 7f);
        float remainingTime;
        float invulnTimer;
        int bumpCount;
        bool playing;
        bool waitingResult;
        Vector2 virtualDpadInput;

        public float RemainingTime => remainingTime;
        public int BumpCount => bumpCount;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ05_FindClassroomMaze",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.19f, 0.22f, 0.20f, 1f);
            shell.SetHeader("Q5 · TÌM PHÒNG HỌC DÃY A-B-C", "Dùng [WASD] hoặc Mũi tên chạy tới cửa B204 trong 60s · Né dòng sinh viên ngược chiều");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Top HUD chips
            var timerPill = UiFactory.CreatePanel("TimerPill", stage, new Color(0.14f, 0.11f, 0.08f, 0.88f), roundedSp, false);
            timerPill.rectTransform.anchorMin = timerPill.rectTransform.anchorMax = timerPill.rectTransform.pivot = new Vector2(0f, 1f);
            timerPill.rectTransform.anchoredPosition = new Vector2(18f, -14f);
            timerPill.rectTransform.sizeDelta = new Vector2(190f, 34f);
            timerText = UiFactory.CreateText("TimerText", timerPill.transform, "Còn 60.0s", bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(timerText.rectTransform, 8f, 2f, 8f, 2f);

            var bumpPill = UiFactory.CreatePanel("BumpPill", stage, new Color(0.14f, 0.11f, 0.08f, 0.88f), roundedSp, false);
            bumpPill.rectTransform.anchorMin = bumpPill.rectTransform.anchorMax = bumpPill.rectTransform.pivot = new Vector2(1f, 1f);
            bumpPill.rectTransform.anchoredPosition = new Vector2(-18f, -14f);
            bumpPill.rectTransform.sizeDelta = new Vector2(220f, 34f);
            bumpText = UiFactory.CreateText("BumpText", bumpPill.transform, "Va chạm: 0 · Tới cửa xanh", bodyBold, 13.5f, new Color(0.84f, 0.96f, 0.80f, 1f), TextAlignmentOptions.Center);
            UiFactory.StretchFill(bumpText.rectTransform, 8f, 2f, 8f, 2f);

            // Centered Maze Board
            var boardImg = UiFactory.CreatePanel("MazeBoard", stage, new Color(0.89f, 0.84f, 0.72f, 1f), roundedSp, false);
            mazeBoardRect = boardImg.rectTransform;
            mazeBoardRect.anchorMin = mazeBoardRect.anchorMax = mazeBoardRect.pivot = new Vector2(0.5f, 0.5f);
            mazeBoardRect.anchoredPosition = new Vector2(0f, -14f);
            mazeBoardRect.sizeDelta = new Vector2(Cols * CellSize, Rows * CellSize);

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    bool isWall = MazeGrid[r, c] == 1;
                    bool isGoal = c == (int)goalGridPos.x && r == (int)goalGridPos.y;
                    Color tileCol = isWall
                        ? new Color(0.32f, 0.25f, 0.20f, 1f)
                        : (isGoal ? new Color(0.24f, 0.74f, 0.40f, 1f) : new Color(0.94f, 0.90f, 0.80f, 1f));

                    var cell = UiFactory.CreatePanel($"Cell_{c}_{r}", mazeBoardRect, tileCol, isWall ? roundedSp : null, false);
                    cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = cell.rectTransform.pivot = new Vector2(0f, 1f);
                    cell.rectTransform.anchoredPosition = new Vector2(c * CellSize + 1f, -r * CellSize - 1f);
                    cell.rectTransform.sizeDelta = new Vector2(CellSize - 2f, CellSize - 2f);

                    if (isGoal)
                    {
                        var gTxt = UiFactory.CreateText("GoalLbl", cell.transform, "B204", bodyBold, 11.5f, Color.white, TextAlignmentOptions.Center);
                        UiFactory.StretchFill(gTxt.rectTransform);
                    }
                }
            }

            // Pooled oncoming students container
            var crowdHost = new GameObject("CrowdPoolRoot", typeof(RectTransform));
            crowdHost.transform.SetParent(mazeBoardRect, false);
            UiFactory.StretchFill(crowdHost.GetComponent<RectTransform>());

            studentPool = new GenericObjectPool<Image>(() =>
            {
                var img = UiFactory.CreatePanel("StudentWalker", crowdHost.transform, new Color(0.88f, 0.34f, 0.26f, 1f), roundedSp, false);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0f, 1f);
                img.rectTransform.sizeDelta = new Vector2(26f, 26f);
                var lbl = UiFactory.CreateText("Tag", img.transform, "SV", bodyBold, 9.5f, Color.white, TextAlignmentOptions.Center);
                UiFactory.StretchFill(lbl.rectTransform);
                return img;
            }, crowdHost.transform, prewarmCount: 4);

            // Player token
            var pImg = UiFactory.CreatePanel("PlayerMazeToken", mazeBoardRect, new Color(0.16f, 0.48f, 0.88f, 1f), roundedSp, false);
            playerTokenRect = pImg.rectTransform;
            playerTokenRect.anchorMin = playerTokenRect.anchorMax = playerTokenRect.pivot = new Vector2(0f, 1f);
            playerTokenRect.sizeDelta = new Vector2(28f, 28f);
            var pLbl = UiFactory.CreateText("Me", pImg.transform, "TÔI", bodyBold, 9f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(pLbl.rectTransform);

            // Compact on-screen arrows for mouse/touch accessibility
            BuildArrowButtons(stage, bodyBold, woodBtnSp);
        }

        void BuildArrowButtons(Transform stage, TMP_FontAsset bodyBold, Sprite woodBtnSp)
        {
            void MakeBtn(string name, string glyph, Vector2 pos, Vector2 dir)
            {
                var btn = UiFactory.CreateCozyButton(name, stage, glyph, bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 14f, 1.3f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = new Vector2(36f, 36f);
                btn.onClick.AddListener(() => StepManual(dir * 0.65f));
            }

            MakeBtn("BtnUp", "▲", new Vector2(-62f, 54f), new Vector2(0f, -1f));
            MakeBtn("BtnDown", "▼", new Vector2(-62f, 14f), new Vector2(0f, 1f));
            MakeBtn("BtnLeft", "◀", new Vector2(-102f, 14f), new Vector2(-1f, 0f));
            MakeBtn("BtnRight", "▶", new Vector2(-22f, 14f), new Vector2(1f, 0f));
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            ResetRoundState();
            shell.ShowIntro(
                "TÌM PHÒNG HỌC DÃY A-B-C",
                "Chuông vào lớp còn 60 giây!\nDi chuyển qua hành lang tránh các bạn sinh viên đi ngược chiều (va chạm sẽ bị đẩy lùi) để đến cửa xanh B204.",
                BeginPlay);
        }

        void ResetRoundState()
        {
            playing = false;
            waitingResult = false;
            remainingTime = TimeLimitSeconds;
            invulnTimer = 0f;
            bumpCount = 0;
            playerGridPos = startGridPos;
            ClearWalkers();
            UpdateTokenVisual(playerTokenRect, playerGridPos);
            RefreshHud();
        }

        void BeginPlay()
        {
            shell.HideIntro();
            SpawnCrowdWalkers();
            playing = true;
            waitingResult = false;
        }

        void SpawnCrowdWalkers()
        {
            ClearWalkers();
            AddWalker(new Vector2(5f, 1f), new Vector2(7f, 1f), 2.1f);
            AddWalker(new Vector2(3f, 3f), new Vector2(5f, 3f), 2.2f);
            AddWalker(new Vector2(5f, 5f), new Vector2(11f, 5f), 2.9f);
            AddWalker(new Vector2(1f, 7f), new Vector2(7f, 7f), 2.7f);
        }

        void AddWalker(Vector2 a, Vector2 b, float speed)
        {
            var img = studentPool.Get();
            if (img == null) return;
            var w = new CrowdWalker { visual = img, pos = a, pointA = a, pointB = b, speed = speed, goingToB = true };
            walkers.Add(w);
            UpdateTokenVisual(img.rectTransform, w.pos);
        }

        void ClearWalkers()
        {
            walkers.Clear();
            studentPool?.ReleaseAll();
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
            if (invulnTimer > 0f) invulnTimer -= dt;

            // Movement: WASD / Arrows (note grid row increases downward, so +Up decreases row)
            float ix = Input.GetAxisRaw("Horizontal");
            float iy = Input.GetAxisRaw("Vertical");
            Vector2 move = new Vector2(ix, -iy) + virtualDpadInput;
            virtualDpadInput = Vector2.zero;

            if (move.sqrMagnitude > 0.01f)
            {
                move = Vector2.ClampMagnitude(move, 1f);
                StepPlayer(move * (4.4f * dt));
            }

            TickWalkers(dt);
            RefreshHud();

            if (Vector2.Distance(playerGridPos, goalGridPos) <= 0.55f)
            {
                FinishRound(won: true);
                return;
            }

            if (remainingTime <= 0f)
                FinishRound(won: false);
        }

        public void StepManual(Vector2 deltaGrid)
        {
            if (!playing || waitingResult) return;
            StepPlayer(deltaGrid);
            if (Vector2.Distance(playerGridPos, goalGridPos) <= 0.55f)
                FinishRound(won: true);
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            playerGridPos = goalGridPos;
            UpdateTokenVisual(playerTokenRect, playerGridPos);
            FinishRound(won: true);
        }

        void StepPlayer(Vector2 delta)
        {
            Vector2 nextX = new Vector2(playerGridPos.x + delta.x, playerGridPos.y);
            if (CanStandAt(nextX)) playerGridPos.x = nextX.x;

            Vector2 nextY = new Vector2(playerGridPos.x, playerGridPos.y + delta.y);
            if (CanStandAt(nextY)) playerGridPos.y = nextY.y;

            UpdateTokenVisual(playerTokenRect, playerGridPos);
        }

        static bool CanStandAt(Vector2 gridPos)
        {
            const float radius = 0.28f;
            int minC = Mathf.FloorToInt(gridPos.x - radius + 0.5f);
            int maxC = Mathf.FloorToInt(gridPos.x + radius + 0.5f);
            int minR = Mathf.FloorToInt(gridPos.y - radius + 0.5f);
            int maxR = Mathf.FloorToInt(gridPos.y + radius + 0.5f);

            for (int r = minR; r <= maxR; r++)
            {
                for (int c = minC; c <= maxC; c++)
                {
                    if (r < 0 || r >= Rows || c < 0 || c >= Cols || MazeGrid[r, c] == 1)
                        return false;
                }
            }
            return true;
        }

        void TickWalkers(float dt)
        {
            for (int i = 0; i < walkers.Count; i++)
            {
                var w = walkers[i];
                Vector2 target = w.goingToB ? w.pointB : w.pointA;
                Vector2 toTarget = target - w.pos;
                float step = w.speed * dt;
                if (toTarget.magnitude <= step)
                {
                    w.pos = target;
                    w.goingToB = !w.goingToB;
                }
                else
                {
                    w.pos += toTarget.normalized * step;
                }
                UpdateTokenVisual(w.visual.rectTransform, w.pos);

                if (invulnTimer <= 0f && Vector2.Distance(playerGridPos, w.pos) < 0.62f)
                {
                    bumpCount++;
                    invulnTimer = 0.55f;
                    Vector2 pushDir = (playerGridPos - w.pos).sqrMagnitude > 0.01f
                        ? (playerGridPos - w.pos).normalized
                        : new Vector2(-1f, 0f);
                    StepPlayer(pushDir * 0.85f);
                    shell.TriggerShake(7f, 0.2f);
                }
            }
        }

        static void UpdateTokenVisual(RectTransform rt, Vector2 gridPos)
        {
            if (rt == null) return;
            float px = (gridPos.x + 0.5f) * CellSize - rt.sizeDelta.x * 0.5f;
            float py = -((gridPos.y + 0.5f) * CellSize - rt.sizeDelta.y * 0.5f);
            rt.anchoredPosition = new Vector2(px, py);
        }

        void RefreshHud()
        {
            if (timerText != null)
            {
                timerText.text = $"Còn {remainingTime:0.0}s";
                timerText.color = remainingTime < 12f ? new Color(1f, 0.45f, 0.40f, 1f) : UiTheme.BannerGold;
            }
            if (bumpText != null)
                bumpText.text = $"Va chạm: {bumpCount} · Tới cửa B204";
        }

        void FinishRound(bool won)
        {
            playing = false;
            waitingResult = true;
            ClearWalkers();
            var q = ActiveQuest;

            if (won)
            {
                int bonus = (remainingTime >= 35f && bumpCount <= 1) ? 10 : 0;
                string rank = bonus > 0 ? "RANK S" : (bumpCount <= 2 ? "RANK A" : "RANK B");
                Color col = bonus > 0 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId,
                    $"Đến phòng B204 kịp giờ (còn {remainingTime:0.0}s)!",
                    bonusCoins: bonus);

                shell.ShowResult(rank, col, "VÀO LỚP KỊP GIỜ!",
                    $"Thời gian còn: <b>{remainingTime:0.0}s</b> · Va chạm: {bumpCount}\n" +
                    $"Thưởng: <b>+{q.rewardCoins + bonus} Xu</b>" + (bonus > 0 ? " (gồm +10 Xu nhanh nhẹn!)" : ""),
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, "Hết 60 giây mà chưa kịp tìm thấy phòng học!");
                shell.ShowResult("TRỄ GIỜ", new Color(0.58f, 0.24f, 0.20f, 1f), "ĐÓNG CỬA PHÒNG HỌC!",
                    "Hết 60 giây mất rồi! Thử lại tuyến đường khác ngắn hơn nhé.",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            ClearWalkers();
            if (shell != null) shell.HideAll();
        }
    }
}
