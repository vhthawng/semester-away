using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Minigame Tiệm Photo KHTN — Bubble Shooter (phiên bản hoàn chỉnh dùng 21 frame điều khiển pháo:
    /// Idle, Aiming, Shooting, Reloading, Win ăn mừng cầm tài liệu, Lose tiếc nuối + nền Tiệm Photo nguyên bản).
    /// </summary>
    public sealed class FinalExamPhotoBubbleMinigame : MonoBehaviour
    {
        const int Cols = 9;
        const int MaxRows = 11;
        const float CellSize = 44f;
        const int TargetScore = 10000;
        const float ContinuousDescentSpeed = 3.8f; // Bóng trượt xuống mượt liên tục, không giật hình!
        const float AutoFireSeconds = 9.0f;        // Tự động bắn nếu người chơi chờ quá lâu

        Canvas canvas;
        FinalExamModalOverlay modal;
        RectTransform boardRt;
        RectTransform bubblesParentRt;
        Image ceilingBarImg;
        Image dangerLineImg;
        Image cannonBaseImg;
        Image cannonBarrelImg;
        Image charImg;
        Image currentOrbImg;
        Image nextOrbImg;
        readonly List<Image> aimDots = new List<Image>();
        TextMeshProUGUI scoreText;

        static readonly Vector2 CannonPivotInBoard = new Vector2(-6f, 22f);
        const float BarrelMuzzleLen = 72f;

        readonly int[,] grid = new int[MaxRows, Cols];
        readonly Image[,] cellImages = new Image[MaxRows, Cols];

        Image flyingOrbImg;
        Vector2 flyingPos;
        Vector2 flyingVel;
        int flyingColor = -1;

        int currentColor;
        int nextColor;
        int score;
        int comboStreak;
        int rowParityOffset;       // Giữ nguyên độ lệch chẵn/lẻ khi thêm hàng mới để bóng KHÔNG bị giật ngang hay đổi hình!
        float ceilingSlidePx;      // Tích lũy độ trượt mượt xuống dần (0 -> RowHeight rồi đẩy thêm hàng mới!)
        float idleShotTimer;
        float aimAngleDeg = 72f;

        string animState = "idle"; // idle, aim, shoot, reload, win, lose
        float animTimer;
        bool running;
        bool testAimOverride;
        bool endLock;
        float endTimer;
        bool endWon;
        Action<bool> onComplete;

        public void Launch(Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            score = 0;
            comboStreak = 0;
            rowParityOffset = 0;
            ceilingSlidePx = 0f;
            idleShotTimer = AutoFireSeconds;
            aimAngleDeg = 72f;
            flyingColor = -1;
            animState = "aim";
            animTimer = 0f;
            endLock = false;
            running = true;

            InputContextManager.SetContext(InputContext.MinigameUI);
            BuildUi();
            InitBoard();
            modal.ShowIntro(
                "TIỆM PHOTOCOPY THỜI ĐẠI — BẮN BÓNG SĂN TÀI LIỆU",
                "• Di chuột hoặc nhấn <b>[A / D]</b> để ngắm pháo, bấm <b>[SPACE]</b> hoặc <b>Click</b> để bắn bóng.\n" +
                "• Ghép từ <b>3 bóng cùng màu</b> để làm nổ (+150đ/bóng) và cắt rụng bóng treo (+250đ/bóng).\n" +
                "• Nổ liên tiếp tạo <b>Combo x2.0</b>! Đạt <b>10.000 điểm</b> nhận <b>+1 Bản Tài Liệu</b> hỗ trợ Chặng 1 & 2.\n" +
                "• Đừng để bóng trượt chạm vạch đỏ phía dưới!",
                null);
        }

        void SetCharSprite(Sprite sp)
        {
            if (charImg == null || sp == null) return;
            charImg.sprite = sp;
            // Crisp native scale for full-clarity 47x76 PhotoV3 character sprites (matching Canteen & Gym clarity!)
            const float charPixelScale = 1.72f;
            charImg.rectTransform.sizeDelta = sp.rect.size * charPixelScale;
        }

        public bool IsRunning => running;
        public bool IsEndLock => endLock;
        public bool IsFlying => flyingColor >= 0;
        public int Score => score;

        public void SetAimAngleForTest(float deg)
        {
            testAimOverride = true;
            aimAngleDeg = Mathf.Clamp(deg, 24f, 156f);
            UpdateCannonAndAimVisuals();
        }

        public void SetCurrentColorForTest(int color)
        {
            currentColor = Mathf.Clamp(color, 0, 4);
            RefreshBoardVisuals();
        }

        public void FireForTest()
        {
            if (running && !endLock && flyingColor < 0) FireOrb();
        }

        public void AddBonusScoreForTest(int delta)
        {
            score += delta;
            RefreshBoardVisuals();
            if (score >= TargetScore && !endLock)
            {
                endLock = true;
                endWon = true;
                endTimer = 2.4f;
                animState = "win";
                animTimer = 0f;
            }
        }

        public bool TryFindGoodShotForTest(out float angleDeg, out int matchColor)
        {
            angleDeg = 90f;
            matchColor = currentColor;
            if (boardRt == null) return false;
            Vector2 origin = new Vector2(CannonPivotInBoard.x, -boardRt.rect.height + CannonPivotInBoard.y);
            for (int r = MaxRows - 2; r >= 0; r--)
            {
                int rowCols = (r % 2 == 1) ? Cols - 1 : Cols;
                for (int c = 0; c < rowCols; c++)
                {
                    int col = grid[r, c];
                    if (col < 0) continue;
                    if (r + 1 < MaxRows && grid[r + 1, Mathf.Min(c, Cols - 2)] >= 0) continue;
                    bool hasPair = (c > 0 && grid[r, c - 1] == col) || (c + 1 < rowCols && grid[r, c + 1] == col)
                                   || (r > 0 && grid[r - 1, Mathf.Min(c, Cols - 2)] == col);
                    if (!hasPair) continue;
                    Vector2 target = CellToBoardPos(r, c);
                    Vector2 d = target - origin;
                    float deg = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (deg >= 32f && deg <= 148f)
                    {
                        angleDeg = deg;
                        matchColor = col;
                        return true;
                    }
                }
            }
            return false;
        }

        public void DismissIntroForTest() => modal?.Hide();
        public void ShowResultForTest(bool won) => OpenResultCard(won);

        public void SnapStateForTest(string state, int frameIdx, int demoScore)
        {
            modal?.Hide();
            animState = state;
            score = demoScore;
            SetCharSprite(FinalExamAssets.PhotoCharFrame(state, frameIdx));
            if (state == "win") { endLock = true; endWon = true; endTimer = 99f; }
            RefreshBoardVisuals();
            UpdateCannonAndAimVisuals();
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamPhotoBubbleCanvas", 1450);

            var dim = FinalExamAssets.CreateImage("Dim", canvas.transform, null, new Color(0.18f, 0.11f, 0.07f, 1f));
            FinalExamAssets.Stretch(dim.rectTransform);

            // Exact Tiệm Photo KHTN stage backdrop (includes top hanging title, hanging wooden scoreboard, "TIẾP THEO" crate, "TÀI LIỆU MÔN HỌC" book, bottom instructions & exit button art!)
            var stage = FinalExamAssets.CreateImage("PhotoStage", canvas.transform, FinalExamAssets.PhotoShopStage, Color.white);
            stage.preserveAspect = false;
            SetAnchors(stage.rectTransform, 0.04f, 0.02f, 0.96f, 0.98f);
            var stageRt = stage.rectTransform;

            // Chalkboard playfield container aligned directly over the chalkboard interior
            var boardGo = new GameObject("ChalkboardPlayfield");
            boardGo.transform.SetParent(stageRt, false);
            boardRt = boardGo.AddComponent<RectTransform>();
            SetAnchors(boardRt, 0.362f, 0.205f, 0.665f, 0.870f);
            // Separate masked container ONLY for descending bubbles & ceiling bar so character's feet are NEVER clipped!
            var maskGo = new GameObject("BubbleGridMask");
            maskGo.transform.SetParent(boardRt, false);
            var maskRt = maskGo.AddComponent<RectTransform>();
            FinalExamAssets.Stretch(maskRt);
            maskGo.AddComponent<RectMask2D>();
            bubblesParentRt = maskRt;

            // Descending metal ceiling pusher bar (slides down continuously while waiting to shoot!)
            ceilingBarImg = FinalExamAssets.CreateImage("CeilingPusher", bubblesParentRt, FinalExamAssets.CozyBarFrame, new Color(0.75f, 0.78f, 0.86f, 0.95f));
            ceilingBarImg.type = Image.Type.Sliced;
            ceilingBarImg.rectTransform.anchorMin = new Vector2(0f, 1f);
            ceilingBarImg.rectTransform.anchorMax = new Vector2(1f, 1f);
            ceilingBarImg.rectTransform.pivot = new Vector2(0.5f, 1f);
            ceilingBarImg.rectTransform.sizeDelta = new Vector2(0f, 14f);
            ceilingBarImg.rectTransform.anchoredPosition = Vector2.zero;
            ceilingBarImg.raycastTarget = false;

            // Subtle dashed danger line above cannon
            dangerLineImg = FinalExamAssets.CreateImage("DangerLine", boardRt, null, new Color(0.95f, 0.30f, 0.24f, 0.45f));
            dangerLineImg.rectTransform.anchorMin = new Vector2(0.02f, 0f);
            dangerLineImg.rectTransform.anchorMax = new Vector2(0.98f, 0f);
            dangerLineImg.rectTransform.anchoredPosition = new Vector2(0f, 124f);
            dangerLineImg.rectTransform.sizeDelta = new Vector2(0f, 2f);
            dangerLineImg.raycastTarget = false;

            // Glowing dotted aim line (like reference!)
            aimDots.Clear();
            for (int i = 0; i < 10; i++)
            {
                var dot = FinalExamAssets.CreateImage($"AimDot_{i}", boardRt, FinalExamAssets.CozyPipOn, new Color(1f, 0.92f, 0.65f, 0.88f));
                dot.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                dot.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                float sz = Mathf.Lerp(10f, 5f, i / 9f);
                dot.rectTransform.sizeDelta = new Vector2(sz, sz);
                dot.raycastTarget = false;
                aimDots.Add(dot);
            }

            // 1. Rotating vertical Cannon Barrel (compact & crisp, pivoted right at trunnion pins!)
            cannonBarrelImg = FinalExamAssets.CreateImage("CannonBarrel", boardRt, FinalExamAssets.PhotoCannonBarrel, Color.white);
            cannonBarrelImg.preserveAspect = true;
            cannonBarrelImg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            cannonBarrelImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            cannonBarrelImg.rectTransform.pivot = new Vector2(0.5f, 0.28f);
            cannonBarrelImg.rectTransform.sizeDelta = new Vector2(54f, 110f);
            cannonBarrelImg.rectTransform.anchoredPosition = CannonPivotInBoard;
            cannonBarrelImg.raycastTarget = false;

            // 2. Stationary Wooden Cannon Base drawn cleanly over the barrel trunnions
            cannonBaseImg = FinalExamAssets.CreateImage("CannonBase", boardRt, FinalExamAssets.PhotoCannonBase, Color.white);
            cannonBaseImg.preserveAspect = true;
            cannonBaseImg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            cannonBaseImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            cannonBaseImg.rectTransform.pivot = new Vector2(0.5f, 0.42f);
            cannonBaseImg.rectTransform.sizeDelta = new Vector2(88f, 82f);
            cannonBaseImg.rectTransform.anchoredPosition = CannonPivotInBoard + new Vector2(0f, -18f);
            cannonBaseImg.raycastTarget = false;

            // 3. Detached Character standing compact & sharp right next to the cannon on the left!
            charImg = FinalExamAssets.CreateImage("ShooterCharacter", boardRt, FinalExamAssets.PhotoCharFrame("idle", 0), Color.white);
            charImg.preserveAspect = true;
            charImg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            charImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            charImg.rectTransform.pivot = new Vector2(0.5f, 0f);
            charImg.rectTransform.anchoredPosition = CannonPivotInBoard + new Vector2(-60f, -64f);
            charImg.raycastTarget = false;
            SetCharSprite(FinalExamAssets.PhotoCharFrame("idle", 0));

            // Current bubble loaded right at the rotated barrel muzzle
            currentOrbImg = FinalExamAssets.CreateImage("CurrentOrb", boardRt, FinalExamAssets.BubbleOrb(4), Color.white);
            currentOrbImg.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            currentOrbImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            currentOrbImg.rectTransform.sizeDelta = new Vector2(CellSize, CellSize);

            // Next bubble resting directly on top of the wooden "TIẾP THEO" crate!
            nextOrbImg = FinalExamAssets.CreateImage("NextOrb", stageRt, FinalExamAssets.BubbleOrb(3), Color.white);
            nextOrbImg.rectTransform.anchorMin = new Vector2(0.585f, 0.238f);
            nextOrbImg.rectTransform.anchorMax = new Vector2(0.585f, 0.238f);
            nextOrbImg.rectTransform.sizeDelta = new Vector2(38f, 38f);

            // Live score & combo counter aligned directly inside the hanging wooden scoreboard!
            scoreText = FinalExamAssets.CreateText("ScoreTxt", stageRt,
                $"ĐIỂM: 0 / {TargetScore:N0}\nCombo: x1.0",
                15f, new Color(1f, 0.96f, 0.84f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(scoreText.rectTransform, 0.760f, 0.732f, 0.878f, 0.835f);

            // Transparent clickable hitbox right over the drawn "THOÁT [ESC]" button at bottom-right!
            var exitHitGo = new GameObject("ExitHitbox");
            exitHitGo.transform.SetParent(stageRt, false);
            var exitImg = exitHitGo.AddComponent<Image>();
            exitImg.color = new Color(0f, 0f, 0f, 0f);
            SetAnchors(exitHitGo.GetComponent<RectTransform>(), 0.862f, 0.015f, 0.985f, 0.088f);
            var exitBtn = exitHitGo.AddComponent<Button>();
            exitBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            exitBtn.onClick.AddListener(() => Close(false));

            modal = FinalExamModalOverlay.Create(canvas.transform);
        }

        void InitBoard()
        {
            for (int r = 0; r < MaxRows; r++)
            {
                int rowCols = (r % 2 == 1) ? Cols - 1 : Cols;
                for (int c = 0; c < Cols; c++)
                {
                    grid[r, c] = (r < 5 && c < rowCols) ? UnityEngine.Random.Range(0, 5) : -1;
                    var img = FinalExamAssets.CreateImage($"Cell_{r}_{c}", bubblesParentRt, null, Color.white);
                    img.rectTransform.anchorMin = new Vector2(0.5f, 1f);
                    img.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                    img.rectTransform.sizeDelta = new Vector2(CellSize - 1f, CellSize - 1f);
                    img.rectTransform.anchoredPosition = CellToBoardPos(r, c);
                    img.raycastTarget = false;
                    cellImages[r, c] = img;
                }
            }
            currentColor = 4; // Purple initial orb matching reference!
            nextColor = 3;    // Green next orb on crate!
            RefreshBoardVisuals();
            UpdateCannonAndAimVisuals();
        }

        bool IsRowOdd(int r) => ((r + rowParityOffset) & 1) == 1;
        int RowColCount(int r) => IsRowOdd(r) ? Cols - 1 : Cols;

        Vector2 CellToBoardPos(int r, int c)
        {
            // Fill chalkboard cleanly edge-to-edge while preserving EXACT X position when rows shift down!
            float rowHeight = CellSize * 0.87f;
            int rowCols = RowColCount(r);
            float startX = -((rowCols - 1) * CellSize) * 0.5f;
            float x = startX + c * CellSize;
            float y = -14f - (CellSize * 0.5f) - r * rowHeight - ceilingSlidePx;
            return new Vector2(x, y);
        }

        Vector2 GetMuzzlePosInBottomSpace()
        {
            float rad = aimAngleDeg * Mathf.Deg2Rad;
            return CannonPivotInBoard + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * BarrelMuzzleLen;
        }

        void UpdateCannonAndAimVisuals()
        {
            float rad = aimAngleDeg * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

            if (cannonBarrelImg != null)
                cannonBarrelImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, aimAngleDeg - 90f);

            Vector2 muzzle = GetMuzzlePosInBottomSpace();
            if (currentOrbImg != null)
                currentOrbImg.rectTransform.anchoredPosition = muzzle + dir * 24f;

            for (int i = 0; i < aimDots.Count; i++)
                aimDots[i].rectTransform.anchoredPosition = muzzle + dir * (48f + 22f * i);
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null || boardRt == null) { running = false; return; }
            if (modal != null && modal.IsVisible) return;
            float dt = Time.unscaledDeltaTime;

            if (endLock)
            {
                animTimer += dt;
                int f = Mathf.FloorToInt(animTimer * 4f) % 3;
                SetCharSprite(FinalExamAssets.PhotoCharFrame(endWon ? "win" : "lose", f));
                endTimer -= dt;
                if (endTimer <= 0f) OpenResultCard(endWon);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape)) { Close(false); return; }

            float h = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(h) > 0.05f)
            {
                aimAngleDeg = Mathf.Clamp(aimAngleDeg - h * 95f * dt, 24f, 156f);
                UpdateCannonAndAimVisuals();
            }
            else if (!testAimOverride && RectTransformUtility.ScreenPointToLocalPointInRectangle(boardRt, Input.mousePosition, null, out var localPt))
            {
                Vector2 origin = new Vector2(CannonPivotInBoard.x, -boardRt.rect.height * 0.5f + CannonPivotInBoard.y);
                Vector2 dir = localPt - origin;
                if (dir.y > 12f)
                {
                    aimAngleDeg = Mathf.Clamp(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 24f, 156f);
                    UpdateCannonAndAimVisuals();
                }
            }

            // Animate detached character (idle/aim loop or shoot recoil)
            animTimer += dt;
            if (animState == "shoot")
            {
                int sf = Mathf.Clamp(Mathf.FloorToInt(animTimer * 10f), 0, 2);
                SetCharSprite(FinalExamAssets.PhotoCharFrame("shoot", sf));
                if (animTimer > 0.34f) { animState = "idle"; animTimer = 0f; }
            }
            else
            {
                int idf = Mathf.FloorToInt(animTimer * 4f) % 4;
                SetCharSprite(FinalExamAssets.PhotoCharFrame("idle", idf));
            }

            // Continuous ceiling descent while waiting to shoot (scales smoothly from 1.0x up to 2.15x toward 10,000 pts!)
            float rowHeight = CellSize * 0.87f;
            float speedScale = 1f + Mathf.Clamp01((float)score / TargetScore) * 1.15f;
            ceilingSlidePx += ContinuousDescentSpeed * speedScale * dt;
            if (ceilingSlidePx >= rowHeight)
            {
                ceilingSlidePx -= rowHeight;
                PushCeilingDown();
                if (CheckDangerLineOverflow()) return;
            }
            UpdateSlidingRowPositions();

            // Auto-fire countdown if player waits too long without shooting
            if (flyingColor < 0)
            {
                idleShotTimer -= dt;
                if (idleShotTimer <= 0f)
                {
                    FireOrb();
                }
                else if (Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
                {
                    FireOrb();
                }
            }

            if (flyingColor >= 0)
                StepFlyingOrb(dt);
        }

        void FireOrb()
        {
            idleShotTimer = AutoFireSeconds;
            flyingColor = currentColor;
            currentColor = nextColor;
            nextColor = UnityEngine.Random.Range(0, 5);
            animState = "shoot";
            animTimer = 0f;
            RefreshBoardVisuals();

            float rad = aimAngleDeg * Mathf.Deg2Rad;
            Vector2 muzzle = GetMuzzlePosInBottomSpace();
            flyingPos = new Vector2(muzzle.x, -boardRt.rect.height + muzzle.y);
            flyingVel = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 740f;

            if (flyingOrbImg != null) Destroy(flyingOrbImg.gameObject);
            flyingOrbImg = FinalExamAssets.CreateImage("FlyingOrb", boardRt, FinalExamAssets.BubbleOrb(flyingColor), Color.white);
            flyingOrbImg.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            flyingOrbImg.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            flyingOrbImg.rectTransform.sizeDelta = new Vector2(CellSize - 2f, CellSize - 2f);
            flyingOrbImg.rectTransform.anchoredPosition = flyingPos;
        }

        void StepFlyingOrb(float dt)
        {
            flyingPos += flyingVel * dt;
            float halfW = boardRt.rect.width * 0.5f - CellSize * 0.5f;
            if (flyingPos.x < -halfW) { flyingPos.x = -halfW; flyingVel.x = -flyingVel.x; }
            if (flyingPos.x > halfW) { flyingPos.x = halfW; flyingVel.x = -flyingVel.x; }

            if (flyingOrbImg != null)
                flyingOrbImg.rectTransform.anchoredPosition = flyingPos;

            bool hit = flyingPos.y >= -14f - (CellSize * 0.5f) - ceilingSlidePx;
            if (!hit)
            {
                for (int r = 0; r < MaxRows && !hit; r++)
                    for (int c = 0; c < Cols && !hit; c++)
                        if (grid[r, c] >= 0 && Vector2.Distance(flyingPos, CellToBoardPos(r, c)) < CellSize * 0.84f)
                            hit = true;
            }
            if (hit) SnapFlyingOrb();
        }

        void SnapFlyingOrb()
        {
            int bestR = 0, bestC = 0;
            float bestDist = float.MaxValue;
            for (int r = 0; r < MaxRows; r++)
            {
                int rowCols = RowColCount(r);
                for (int c = 0; c < rowCols; c++)
                {
                    if (grid[r, c] >= 0) continue;
                    float d = Vector2.Distance(flyingPos, CellToBoardPos(r, c));
                    if (d < bestDist) { bestDist = d; bestR = r; bestC = c; }
                }
            }

            grid[bestR, bestC] = flyingColor;
            int placedColor = flyingColor;
            flyingColor = -1;
            if (flyingOrbImg != null) Destroy(flyingOrbImg.gameObject);

            var cluster = CollectSameColor(bestR, bestC, placedColor);
            if (cluster.Count >= 3)
            {
                foreach (var (rr, cc) in cluster) grid[rr, cc] = -1;
                int dropped = DropFloatingBubbles();
                comboStreak++;
                float comboMult = 1f + Mathf.Min(comboStreak - 1, 5) * 0.20f; // Combo liên tiếp tối đa x2.0
                int gained = Mathf.RoundToInt((cluster.Count * 150 + dropped * 250) * comboMult);
                score += gained;
            }
            else
            {
                comboStreak = 0;
            }

            RefreshBoardVisuals();

            if (score >= TargetScore)
            {
                endLock = true; endWon = true; endTimer = 1.15f; animTimer = 0f;
                GameEventManager.RaiseSystemToast("Bắn bóng xuất sắc! Nhận được 1 bản Tài liệu hỗ trợ thi cuối kỳ!", ToastSeverity.Positive);
                return;
            }

            if (CheckDangerLineOverflow()) return;
        }

        void OpenResultCard(bool won)
        {
            endTimer = 999f;
            if (won)
            {
                modal.ShowResult(
                    true,
                    "HOÀN THÀNH · +1 TÀI LIỆU!",
                    "SĂN TÀI LIỆU THÀNH CÔNG!",
                    $"• Điểm đạt được: <b>{score:N0} / {TargetScore:N0}</b>\n" +
                    "• Phần thưởng: <b>+1 Bản Tài Liệu ôn thi</b> (tự động tăng tốc +30% tra AI / truyền phao ở Chặng 1 & 2 Tòa B).\n" +
                    "• Hãy mang tài liệu đến <b>Tòa B</b> để bước vào phòng thi!",
                    () => Close(true));
            }
            else
            {
                modal.ShowResult(
                    false,
                    "CHƯA ĐẠT MỐC ĐIỂM",
                    "BÓNG ĐÃ CHẠM VẠCH ĐỎ!",
                    $"• Điểm hiện tại: <b>{score:N0} / {TargetScore:N0}</b>\n" +
                    "• Đừng lo! Bạn có thể chơi lại tại <b>Tiệm Photocopy Thời Đại</b> bất cứ lúc nào để gom đủ tài liệu.",
                    () => Close(false));
            }
        }

        void UpdateSlidingRowPositions()
        {
            if (ceilingBarImg != null)
                ceilingBarImg.rectTransform.anchoredPosition = new Vector2(0f, -ceilingSlidePx);
            for (int r = 0; r < MaxRows; r++)
                for (int c = 0; c < Cols; c++)
                    if (cellImages[r, c] != null)
                        cellImages[r, c].rectTransform.anchoredPosition = CellToBoardPos(r, c);
        }

        bool CheckDangerLineOverflow()
        {
            float dangerY = -(boardRt.rect.height - 156f);
            for (int r = 0; r < MaxRows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (grid[r, c] >= 0 && CellToBoardPos(r, c).y - CellSize * 0.45f <= dangerY)
                    {
                        endLock = true; endWon = false; endTimer = 1.8f; animTimer = 0f;
                        GameEventManager.RaiseSystemToast("Bóng đã tụt chạm vạch đỏ! Bạn có thể thử lại ở Tiệm Photo bất cứ lúc nào.", ToastSeverity.Warning);
                        return true;
                    }
                }
            }
            return false;
        }

        List<(int, int)> CollectSameColor(int startR, int startC, int color)
        {
            var res = new List<(int, int)>();
            var visited = new bool[MaxRows, Cols];
            var q = new Queue<(int, int)>();
            q.Enqueue((startR, startC));
            visited[startR, startC] = true;
            while (q.Count > 0)
            {
                var (r, c) = q.Dequeue();
                res.Add((r, c));
                foreach (var (nr, nc) in Neighbors(r, c))
                {
                    if (!visited[nr, nc] && grid[nr, nc] == color)
                    {
                        visited[nr, nc] = true;
                        q.Enqueue((nr, nc));
                    }
                }
            }
            return res;
        }

        int DropFloatingBubbles()
        {
            var anchored = new bool[MaxRows, Cols];
            var q = new Queue<(int, int)>();
            for (int c = 0; c < Cols; c++)
                if (grid[0, c] >= 0) { anchored[0, c] = true; q.Enqueue((0, c)); }
            while (q.Count > 0)
            {
                var (r, c) = q.Dequeue();
                foreach (var (nr, nc) in Neighbors(r, c))
                    if (!anchored[nr, nc] && grid[nr, nc] >= 0) { anchored[nr, nc] = true; q.Enqueue((nr, nc)); }
            }
            int dropped = 0;
            for (int r = 0; r < MaxRows; r++)
                for (int c = 0; c < Cols; c++)
                    if (grid[r, c] >= 0 && !anchored[r, c]) { grid[r, c] = -1; dropped++; }
            return dropped;
        }

        void PushCeilingDown()
        {
            // Flip parity so every existing row keeps its exact X coordinate (ZERO screen jerk or shape morph!)
            rowParityOffset ^= 1;
            for (int r = MaxRows - 1; r >= 1; r--)
                for (int c = 0; c < Cols; c++)
                    grid[r, c] = grid[r - 1, c];
            int topCols = RowColCount(0);
            for (int c = 0; c < Cols; c++)
                grid[0, c] = c < topCols ? UnityEngine.Random.Range(0, 5) : -1;
            RefreshBoardVisuals();
        }

        IEnumerable<(int, int)> Neighbors(int r, int c)
        {
            bool odd = IsRowOdd(r);
            int[] dr = { -1, -1, 0, 0, 1, 1 };
            int[] dc = odd ? new[] { 0, 1, -1, 1, 0, 1 } : new[] { -1, 0, -1, 1, -1, 0 };
            for (int i = 0; i < 6; i++)
            {
                int nr = r + dr[i], nc = c + dc[i];
                if (nr >= 0 && nr < MaxRows && nc >= 0 && nc < RowColCount(nr)) yield return (nr, nc);
            }
        }

        void RefreshBoardVisuals()
        {
            for (int r = 0; r < MaxRows; r++)
            {
                int rowCols = RowColCount(r);
                for (int c = 0; c < Cols; c++)
                {
                    var img = cellImages[r, c];
                    if (c < rowCols && grid[r, c] >= 0)
                    {
                        img.enabled = true;
                        img.sprite = FinalExamAssets.BubbleOrb(grid[r, c]);
                        img.rectTransform.anchoredPosition = CellToBoardPos(r, c);
                    }
                    else img.enabled = false;
                }
            }
            if (currentOrbImg != null) currentOrbImg.sprite = FinalExamAssets.BubbleOrb(currentColor);
            if (nextOrbImg != null) nextOrbImg.sprite = FinalExamAssets.BubbleOrb(nextColor);
            if (scoreText != null)
            {
                float mult = 1f + Mathf.Min(Mathf.Max(0, comboStreak - 1), 5) * 0.20f;
                scoreText.text = $"ĐIỂM: {score:N0} / {TargetScore:N0}\nCombo: x{mult:F1}";
            }
        }

        void Close(bool won)
        {
            running = false;
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            InputContextManager.ResetToExploration();
            onComplete?.Invoke(won);
        }

        static void SetAnchors(RectTransform rt, float minX, float minY, float maxX, float maxY)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
