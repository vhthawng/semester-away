using System.Collections.Generic;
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
    /// RQ-12: Xếp xe bãi giữ xe (Management &amp; Puzzle).
    /// Klotski / Rush Hour 6x6 grid puzzle using q12-motorbike-topdown.png:
    /// select motorbikes and slide along their orientation axis to free the player's bike (row 2 -> exit).
    /// </summary>
    public sealed class RQ12_ParkingLotPuzzleMinigame : MinigameBase
    {
        const int GridSize = 6;
        const float CellPx = 60f;

        sealed class VehicleState
        {
            public int id;
            public bool isPlayer;
            public bool horizontal;
            public int length;
            public int col;
            public int row;
            public Color tint;
            public RectTransform rect;
            public Outline outline;
        }

        MinigameStageShell shell;
        RectTransform gridRootRect;
        TextMeshProUGUI moveCountText;
        TextMeshProUGUI selectedInfoText;

        readonly List<VehicleState> vehicles = new List<VehicleState>();
        readonly int[,] occupancy = new int[GridSize, GridSize];
        Sprite bikeSprite;
        Sprite roundedSprite;
        TMP_FontAsset uiFont;
        int selectedVehicleId;
        int moveCount;
        bool playing;
        bool waitingResult;

        public int MoveCount => moveCount;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite motorbikeSp)
        {
            bikeSprite = motorbikeSp;
            roundedSprite = roundedSp;
            uiFont = bodyBold;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ12_ParkingPuzzle",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.20f, 0.21f, 0.23f, 1f);
            shell.SetHeader("Q12 · XẾP XE BÃI GIỮ XE KHTN", "Click chọn xe (hoặc [Tab]) rồi trượt bằng [WASD / Mũi tên] mở lối thoát bên phải cho xe Đỏ-Vàng!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Left 6x6 Grid Board
            var boardBg = UiFactory.CreatePanel("ParkingGridBoard", stage, new Color(0.30f, 0.32f, 0.34f, 1f), roundedSp, false);
            gridRootRect = boardBg.rectTransform;
            gridRootRect.anchorMin = gridRootRect.anchorMax = gridRootRect.pivot = new Vector2(0f, 0.5f);
            gridRootRect.anchoredPosition = new Vector2(36f, 0f);
            gridRootRect.sizeDelta = new Vector2(GridSize * CellPx, GridSize * CellPx);

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    bool exitRow = r == 2;
                    Color tileCol = exitRow
                        ? new Color(0.42f, 0.44f, 0.40f, 1f)
                        : new Color(0.36f, 0.38f, 0.40f, 1f);
                    var cell = UiFactory.CreatePanel($"Cell_{c}_{r}", gridRootRect, tileCol, null, false);
                    cell.rectTransform.anchorMin = cell.rectTransform.anchorMax = cell.rectTransform.pivot = new Vector2(0f, 1f);
                    cell.rectTransform.anchoredPosition = new Vector2(c * CellPx + 2f, -r * CellPx - 2f);
                    cell.rectTransform.sizeDelta = new Vector2(CellPx - 4f, CellPx - 4f);
                }
            }

            // Right-side Exit Marker on Row 2
            var exitBadge = UiFactory.CreatePanel("ExitGateBadge", gridRootRect, new Color(0.22f, 0.74f, 0.38f, 1f), roundedSp, false);
            exitBadge.rectTransform.anchorMin = exitBadge.rectTransform.anchorMax = exitBadge.rectTransform.pivot = new Vector2(1f, 1f);
            exitBadge.rectTransform.anchoredPosition = new Vector2(44f, -2 * CellPx - 6f);
            exitBadge.rectTransform.sizeDelta = new Vector2(40f, CellPx - 12f);
            var exTxt = UiFactory.CreateText("ExitLbl", exitBadge.transform, "RA\n▶", bodyBold, 11f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(exTxt.rectTransform);

            // Right Controls & Info Card
            var infoCard = UiFactory.CreatePanel("ControlsCard", stage, Color.white, sectionBoxSp, false, 1.3f);
            infoCard.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            infoCard.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            infoCard.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            infoCard.rectTransform.offsetMin = new Vector2(460f, -185f);
            infoCard.rectTransform.offsetMax = new Vector2(-24f, 185f);

            moveCountText = UiFactory.CreateText("MoveCount", infoCard.transform, "Số nước đi: 0", displayBold, 20f, UiTheme.WoodBrown, TextAlignmentOptions.TopLeft);
            moveCountText.rectTransform.anchorMin = new Vector2(0f, 1f);
            moveCountText.rectTransform.anchorMax = new Vector2(1f, 1f);
            moveCountText.rectTransform.pivot = new Vector2(0.5f, 1f);
            moveCountText.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            moveCountText.rectTransform.sizeDelta = new Vector2(-36f, 30f);

            selectedInfoText = UiFactory.CreateText("SelectedInfo", infoCard.transform, "", bodyFont, 14.5f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            selectedInfoText.rectTransform.anchorMin = new Vector2(0f, 0.52f);
            selectedInfoText.rectTransform.anchorMax = new Vector2(1f, 0.86f);
            selectedInfoText.rectTransform.offsetMin = new Vector2(18f, 0f);
            selectedInfoText.rectTransform.offsetMax = new Vector2(-18f, 0f);

            void MakeMoveBtn(string name, string text, Vector2 pos, int dc, int dr)
            {
                var btn = UiFactory.CreateCozyButton(name, infoCard.transform, text, bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 15f, 1.4f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = pos;
                rt.sizeDelta = new Vector2(54f, 44f);
                btn.onClick.AddListener(() => TryMoveSelected(dc, dr));
            }

            MakeMoveBtn("BtnSlideUp", "▲", new Vector2(0f, 134f), 0, -1);
            MakeMoveBtn("BtnSlideDown", "▼", new Vector2(0f, 82f), 0, 1);
            MakeMoveBtn("BtnSlideLeft", "◀", new Vector2(-62f, 82f), -1, 0);
            MakeMoveBtn("BtnSlideRight", "▶", new Vector2(62f, 82f), 1, 0);

            var resetBtn = UiFactory.CreateCozyButton("BtnResetPuzzle", infoCard.transform, "Xếp lại từ đầu", bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 14.5f, 1.4f, true);
            var rRt = resetBtn.GetComponent<RectTransform>();
            rRt.anchorMin = rRt.anchorMax = rRt.pivot = new Vector2(0.5f, 0f);
            rRt.anchoredPosition = new Vector2(0f, 20f);
            rRt.sizeDelta = new Vector2(210f, 42f);
            resetBtn.onClick.AddListener(ResetBoard);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            playing = false;
            waitingResult = false;
            ResetBoard();

            shell.ShowIntro(
                "XẾP XE BÃI GIỮ XE",
                "Giờ tan tầm bãi xe KHTN chật cứng!\nChọn từng xe máy và trượt theo trục ngang/dọc mở đường cho <b>Xe Của Bạn (Đỏ-Vàng)</b> thoát ra cổng bên phải.",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
        }

        void ResetBoard()
        {
            for (int i = 0; i < vehicles.Count; i++)
            {
                if (vehicles[i].rect != null) Destroy(vehicles[i].rect.gameObject);
            }
            vehicles.Clear();
            moveCount = 0;

            // Guaranteed solvable 6x6 Rush Hour layout
            AddVehicle(0, true, true, 2, 1, 2, new Color(0.95f, 0.78f, 0.22f, 1f));   // Player bike (row 2 -> exit col 4)
            AddVehicle(1, false, false, 3, 3, 1, new Color(0.36f, 0.74f, 0.96f, 1f)); // Vertical blocker
            AddVehicle(2, false, true, 2, 2, 4, new Color(0.76f, 0.92f, 0.68f, 1f));
            AddVehicle(3, false, false, 2, 5, 2, new Color(0.96f, 0.68f, 0.66f, 1f)); // Exit gate blocker
            AddVehicle(4, false, true, 2, 4, 4, new Color(0.84f, 0.76f, 0.96f, 1f));
            AddVehicle(5, false, true, 2, 4, 0, new Color(0.96f, 0.84f, 0.64f, 1f));
            AddVehicle(6, false, false, 2, 1, 0, new Color(0.72f, 0.84f, 0.94f, 1f));

            SelectVehicle(0);
            RebuildOccupancy();
            RefreshInfoUi();
        }

        void AddVehicle(int id, bool isPlayer, bool horizontal, int length, int col, int row, Color tint)
        {
            var v = new VehicleState
            {
                id = id,
                isPlayer = isPlayer,
                horizontal = horizontal,
                length = length,
                col = col,
                row = row,
                tint = tint
            };

            var card = UiFactory.CreatePanel($"Bike_{id}", gridRootRect, tint, roundedSprite, true);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0f, 1f);
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.onClick.AddListener(() => SelectVehicle(id));

            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = isPlayer ? new Color(0.85f, 0.16f, 0.12f, 1f) : new Color(0.15f, 0.12f, 0.10f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            var spriteGo = new GameObject("MotorbikeArt", typeof(RectTransform), typeof(Image));
            spriteGo.transform.SetParent(card.transform, false);
            var img = spriteGo.GetComponent<Image>();
            img.sprite = bikeSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = Color.white;
            var sRt = spriteGo.GetComponent<RectTransform>();
            sRt.anchorMin = sRt.anchorMax = sRt.pivot = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(54f, length * CellPx - 12f);
            sRt.localRotation = horizontal ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity;

            if (isPlayer)
            {
                var tag = UiFactory.CreateText("Tag", card.transform, "XE TÔI", uiFont, 10.5f, new Color(0.52f, 0.08f, 0.06f, 1f), TextAlignmentOptions.Bottom);
                UiFactory.StretchFill(tag.rectTransform, 4f, 3f, 4f, 4f);
            }

            v.rect = card.rectTransform;
            v.outline = outline;
            vehicles.Add(v);
            PositionVehicleRect(v);
        }

        void PositionVehicleRect(VehicleState v)
        {
            if (v.rect == null) return;
            float w = v.horizontal ? (v.length * CellPx - 6f) : (CellPx - 6f);
            float h = v.horizontal ? (CellPx - 6f) : (v.length * CellPx - 6f);
            v.rect.anchoredPosition = new Vector2(v.col * CellPx + 3f, -v.row * CellPx - 3f);
            v.rect.sizeDelta = new Vector2(w, h);
        }

        void SelectVehicle(int id)
        {
            selectedVehicleId = id;
            for (int i = 0; i < vehicles.Count; i++)
            {
                var v = vehicles[i];
                if (v.outline == null) continue;
                bool sel = v.id == selectedVehicleId;
                v.outline.effectColor = sel
                    ? new Color(1f, 0.88f, 0.22f, 1f)
                    : (v.isPlayer ? new Color(0.85f, 0.16f, 0.12f, 1f) : new Color(0.15f, 0.12f, 0.10f, 0.85f));
                v.outline.effectDistance = sel ? new Vector2(3.5f, -3.5f) : new Vector2(2f, -2f);
            }
            RefreshInfoUi();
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

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                SelectVehicle((selectedVehicleId + 1) % vehicles.Count);
                return;
            }

            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) TryMoveSelected(-1, 0);
            else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) TryMoveSelected(1, 0);
            else if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) TryMoveSelected(0, -1);
            else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) TryMoveSelected(0, 1);
        }

        public bool TryMoveVehicle(int vehicleId, int deltaCol, int deltaRow)
        {
            SelectVehicle(vehicleId);
            return TryMoveSelected(deltaCol, deltaRow);
        }

        public bool TryMoveSelected(int deltaCol, int deltaRow)
        {
            if (!playing || waitingResult) return false;
            var v = vehicles.Find(x => x.id == selectedVehicleId);
            if (v == null) return false;

            if (v.horizontal && deltaRow != 0) return false;
            if (!v.horizontal && deltaCol != 0) return false;

            int nextCol = v.col + deltaCol;
            int nextRow = v.row + deltaRow;
            if (!CanPlace(v, nextCol, nextRow))
            {
                shell.TriggerShake(3.5f, 0.12f);
                return false;
            }

            v.col = nextCol;
            v.row = nextRow;
            moveCount++;
            RebuildOccupancy();
            PositionVehicleRect(v);
            RefreshInfoUi();

            // Win condition: Player bike reaches col 4 on row 2 (right exit)
            if (v.isPlayer && v.col >= GridSize - v.length)
                FinishMinigame();

            return true;
        }

        public void SolveForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            // Canonical 11 single-step moves solving Board 1
            TryMoveVehicle(2, -1, 0);
            TryMoveVehicle(2, -1, 0);
            TryMoveVehicle(1, 0, 1);
            TryMoveVehicle(1, 0, 1);
            TryMoveVehicle(5, -1, 0);
            TryMoveVehicle(5, -1, 0);
            TryMoveVehicle(3, 0, -1);
            TryMoveVehicle(3, 0, -1);
            TryMoveVehicle(0, 1, 0);
            TryMoveVehicle(0, 1, 0);
            TryMoveVehicle(0, 1, 0);
        }

        void RebuildOccupancy()
        {
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    occupancy[r, c] = -1;

            for (int i = 0; i < vehicles.Count; i++)
            {
                var v = vehicles[i];
                for (int k = 0; k < v.length; k++)
                {
                    int c = v.horizontal ? v.col + k : v.col;
                    int r = v.horizontal ? v.row : v.row + k;
                    if (c >= 0 && c < GridSize && r >= 0 && r < GridSize)
                        occupancy[r, c] = v.id;
                }
            }
        }

        bool CanPlace(VehicleState v, int targetCol, int targetRow)
        {
            for (int k = 0; k < v.length; k++)
            {
                int c = v.horizontal ? targetCol + k : targetCol;
                int r = v.horizontal ? targetRow : targetRow + k;
                if (c < 0 || c >= GridSize || r < 0 || r >= GridSize)
                    return false;
                int occ = occupancy[r, c];
                if (occ != -1 && occ != v.id)
                    return false;
            }
            return true;
        }

        void RefreshInfoUi()
        {
            if (moveCountText != null) moveCountText.text = $"Số nước đi: {moveCount}";
            if (selectedInfoText != null)
            {
                var v = vehicles.Find(x => x.id == selectedVehicleId);
                if (v == null) return;
                string name = v.isPlayer ? "Xe Của Bạn (Đỏ-Vàng)" : $"Xe máy #{v.id}";
                string axis = v.horizontal ? "Trượt Ngang (◀ / ▶)" : "Trượt Dọc (▲ / ▼)";
                selectedInfoText.text = $"Đang chọn: <b>{name}</b>\nHướng trượt: <b>{axis}</b>\n\nMục tiêu: Đưa Xe Của Bạn chạm cổng xanh bên phải hàng 3.";
            }
        }

        void FinishMinigame()
        {
            playing = false;
            waitingResult = true;
            var q = ActiveQuest;
            int bonus = moveCount <= 14 ? 10 : 0;
            string rank = moveCount <= 12 ? "RANK S" : (moveCount <= 18 ? "RANK A" : "RANK B");
            Color col = moveCount <= 12 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
            var result = MinigameResult.Success(q.questId,
                $"Mở lối bãi giữ xe trong {moveCount} bước!",
                bonusCoins: bonus);

            shell.ShowResult(rank, col, "THOÁT KHỎI BÃI GIỮ XE!",
                $"Hoàn thành sau <b>{moveCount}</b> nước di chuyển.\n" +
                $"Thưởng: <b>+{q.rewardCoins + bonus} Xu</b>" + (bonus > 0 ? " (gồm +10 Xu xếp xe khéo léo!)" : ""),
                () => CompleteMinigame(result));
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            if (shell != null) shell.HideAll();
        }
    }
}
