using System.Collections.Generic;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-12: Xếp xe bãi giữ xe KHTN (Irregular polygon packing puzzle with live ghost preview).
    /// Features a 20-cell irregular L-protruded parking lot map on a 6x6 grid with 8 differently sized
    /// vehicles that show a live hover footprint preview, rotate with [R], and pack flush.
    /// </summary>
    public sealed class RQ12_ParkingLotPuzzleMinigame : MinigameBase
    {
        const int GridSize = 6;
        const float CellPx = 58f;
        const int TotalValidCells = 20;

        static readonly int[,] LotMask =
        {
            { 0, 0, 0, 1, 1, 0 },
            { 0, 1, 1, 1, 1, 0 },
            { 0, 1, 1, 1, 1, 0 },
            { 0, 1, 1, 1, 1, 0 },
            { 1, 1, 1, 1, 1, 0 },
            { 1, 0, 0, 0, 0, 0 }
        };

        sealed class VehiclePiece
        {
            public int id;
            public string label;
            public int baseW;
            public int baseH;
            public int curW;
            public int curH;
            public int solCol;
            public int solRow;
            public int placedCol = -1;
            public int placedRow = -1;
            public bool placed;
            public Color tint;

            public Button dockBtn;
            public Image dockBg;
            public TextMeshProUGUI dockTxt;
            public Button boardBtn;
            public RectTransform boardRect;
            public RectTransform boardIconRect;
            public TextMeshProUGUI boardTagTxt;
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        UiLayeredCharacterAvatar playerAvatar;
        UiLayeredCharacterAvatar guardAvatar;
        TMP_FontAsset uiBodyBold;

        RectTransform gridRootRect;
        TextMeshProUGUI fillStatusText;
        TextMeshProUGUI selectedInfoText;
        TextMeshProUGUI feedbackText;
        Button rotateButton;
        Button resetButton;

        // Live placement hover ghost + held-shape mini preview
        RectTransform hoverGhostRect;
        Image hoverGhostBg;
        RectTransform hoverGhostIconRect;
        TextMeshProUGUI hoverGhostLabel;
        RectTransform heldPreviewShapeRect;
        Image heldPreviewShapeImg;
        int hoverCol = -1;
        int hoverRow = -1;

        readonly int[,] occupancy = new int[GridSize, GridSize];
        readonly List<VehiclePiece> pieces = new List<VehiclePiece>(8);
        int selectedPieceIdx;
        int moveCount;
        bool playing;
        bool waitingResult;

        public int MoveCount => moveCount;
        public int OccupiedCellsCount { get; private set; }
        public bool HasVisiblePeople =>
            playerAvatar != null && guardAvatar != null
            && (appearanceCatalog == null || (playerAvatar.HasValidSprites && guardAvatar.HasValidSprites));

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite motorbikeSp,
            CharacterAppearanceCatalog catalog = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ12_ParkingPuzzle",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.20f, 0.22f, 0.24f, 1f);
            shell.SetHeader("Q12 · XẾP KÍN BÃI GIỮ XE ĐA GIÁC KHTN",
                "Rê chuột xem bóng xe đặt trước -> bấm [R] xoay chiều -> Click ô để đặt (Click xe đã đặt để nhấc lại)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Left Irregular 6x6 Parking Grid
            var boardBg = UiFactory.CreatePanel("IrregularParkingBoard", stage, new Color(0.14f, 0.16f, 0.19f, 1f), roundedSp, true);
            gridRootRect = boardBg.rectTransform;
            gridRootRect.anchorMin = gridRootRect.anchorMax = gridRootRect.pivot = new Vector2(0f, 0.5f);
            gridRootRect.anchoredPosition = new Vector2(28f, 6f);
            gridRootRect.sizeDelta = new Vector2(GridSize * CellPx, GridSize * CellPx);

            var boardExitTrig = boardBg.gameObject.AddComponent<EventTrigger>();
            var boardExitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            boardExitEntry.callback.AddListener(_ => ClearHover());
            boardExitTrig.triggers.Add(boardExitEntry);

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    bool valid = LotMask[r, c] == 1;
                    var cellImg = UiFactory.CreatePanel($"Cell_{c}_{r}", gridRootRect,
                        valid ? new Color(0.42f, 0.45f, 0.48f, 1f) : new Color(0.16f, 0.24f, 0.17f, 0.72f),
                        null, valid);
                    cellImg.rectTransform.anchorMin = cellImg.rectTransform.anchorMax = cellImg.rectTransform.pivot = new Vector2(0f, 1f);
                    cellImg.rectTransform.anchoredPosition = new Vector2(c * CellPx + 2f, -r * CellPx - 2f);
                    cellImg.rectTransform.sizeDelta = new Vector2(CellPx - 4f, CellPx - 4f);

                    if (valid)
                    {
                        int capCol = c;
                        int capRow = r;
                        var cellBtn = cellImg.gameObject.AddComponent<Button>();
                        cellBtn.targetGraphic = cellImg;
                        cellBtn.onClick.AddListener(() => TryPlaceSelectedAt(capCol, capRow));

                        var trig = cellImg.gameObject.AddComponent<EventTrigger>();
                        var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                        enterEntry.callback.AddListener(_ => SetHoverCell(capCol, capRow));
                        trig.triggers.Add(enterEntry);
                    }
                    else
                    {
                        var wallTxt = UiFactory.CreateText("X", cellImg.transform, ".", bodyBold, 14f,
                            new Color(0.32f, 0.42f, 0.34f, 0.55f), TextAlignmentOptions.Center);
                        UiFactory.StretchFill(wallTxt.rectTransform);
                    }
                }
            }

            // Right Controls, Dock & Supporting Avatars
            var infoCard = UiFactory.CreatePanel("VehicleDockCard", stage, Color.white, sectionBoxSp, false, 1.3f);
            infoCard.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            infoCard.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            infoCard.rectTransform.offsetMin = new Vector2(400f, 0f);
            infoCard.rectTransform.offsetMax = new Vector2(-18f, 0f);

            fillStatusText = UiFactory.CreateText("FillStatus", infoCard.transform, "Đã xếp: 0 / 20 ô · Lượt đặt: 0",
                displayBold, 17f, UiTheme.WoodBrown, TextAlignmentOptions.Left, FontStyles.Bold);
            fillStatusText.rectTransform.anchorMin = new Vector2(0.04f, 0.88f);
            fillStatusText.rectTransform.anchorMax = new Vector2(0.96f, 0.97f);
            fillStatusText.rectTransform.offsetMin = Vector2.zero;
            fillStatusText.rectTransform.offsetMax = Vector2.zero;

            selectedInfoText = UiFactory.CreateText("SelectedInfo", infoCard.transform, "",
                bodyBold, 13f, UiTheme.NavyKhtn, TextAlignmentOptions.Left);
            selectedInfoText.rectTransform.anchorMin = new Vector2(0.04f, 0.78f);
            selectedInfoText.rectTransform.anchorMax = new Vector2(0.74f, 0.88f);
            selectedInfoText.rectTransform.offsetMin = Vector2.zero;
            selectedInfoText.rectTransform.offsetMax = Vector2.zero;

            // Live mini shape preview box showing the exact held vehicle dimensions (curW x curH)
            var heldBox = UiFactory.CreatePanel("HeldShapePreviewBox", infoCard.transform, new Color(0.90f, 0.86f, 0.76f, 1f), roundedSp, false);
            heldBox.rectTransform.anchorMin = new Vector2(0.75f, 0.78f);
            heldBox.rectTransform.anchorMax = new Vector2(0.96f, 0.89f);
            heldBox.rectTransform.offsetMin = Vector2.zero;
            heldBox.rectTransform.offsetMax = Vector2.zero;

            heldPreviewShapeImg = UiFactory.CreatePanel("HeldShape", heldBox.transform, new Color(0.88f, 0.42f, 0.24f, 1f), roundedSp, false);
            heldPreviewShapeRect = heldPreviewShapeImg.rectTransform;
            heldPreviewShapeRect.anchorMin = heldPreviewShapeRect.anchorMax = new Vector2(0.5f, 0.5f);
            heldPreviewShapeRect.anchoredPosition = Vector2.zero;
            heldPreviewShapeRect.sizeDelta = new Vector2(36f, 24f);

            // 8 Vehicle Dock Buttons (2x4 Grid)
            var dockGo = new GameObject("VehiclesDockGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            dockGo.transform.SetParent(infoCard.transform, false);
            var dRt = dockGo.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.04f, 0.34f);
            dRt.anchorMax = new Vector2(0.96f, 0.77f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;

            var grid = dockGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(204f, 42f);
            grid.spacing = new Vector2(8f, 6f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            CreateVehicleDefs(dockGo.transform, motorbikeSp, roundedSp, bodyBold);
            BuildHoverGhost(motorbikeSp, roundedSp, bodyBold);

            // Rotate & Reset Buttons + Player/Guard Avatars on bottom strip
            rotateButton = UiFactory.CreateCozyButton("BtnRotateVehicle", infoCard.transform, "Xoay xe [R]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13.5f, 1.3f, true);
            var rRt = rotateButton.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.04f, 0.21f);
            rRt.anchorMax = new Vector2(0.49f, 0.32f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;
            rotateButton.onClick.AddListener(RotateSelected);

            resetButton = UiFactory.CreateCozyButton("BtnResetLot", infoCard.transform, "Xếp lại tất cả",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13.5f, 1.3f, true);
            var rsRt = resetButton.GetComponent<RectTransform>();
            rsRt.anchorMin = new Vector2(0.51f, 0.21f);
            rsRt.anchorMax = new Vector2(0.96f, 0.32f);
            rsRt.offsetMin = Vector2.zero;
            rsRt.offsetMax = Vector2.zero;
            resetButton.onClick.AddListener(ResetAllPlacements);

            playerAvatar = UiLayeredCharacterAvatar.Create(infoCard.transform, "ParkingPlayerAvatar", new Vector2(62f, 70f));
            var pRt = playerAvatar.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.11f, 0.02f);
            pRt.anchoredPosition = Vector2.zero;

            guardAvatar = UiLayeredCharacterAvatar.Create(infoCard.transform, "ParkingGuardAvatar", new Vector2(62f, 70f));
            var gRt = guardAvatar.GetComponent<RectTransform>();
            gRt.anchorMin = gRt.anchorMax = new Vector2(0.89f, 0.02f);
            gRt.anchoredPosition = Vector2.zero;

            feedbackText = UiFactory.CreateText("ParkingFeedback", infoCard.transform,
                "Rê chuột lên ô xám để xem trước vị trí đặt xe!",
                bodyBold, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            feedbackText.rectTransform.anchorMin = new Vector2(0.22f, 0.03f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.78f, 0.19f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;
        }

        void BuildHoverGhost(Sprite motorbikeSp, Sprite roundedSp, TMP_FontAsset font)
        {
            hoverGhostBg = UiFactory.CreatePanel("HoverPlacementGhost", gridRootRect, new Color(0.22f, 0.85f, 0.44f, 0.56f), roundedSp, false);
            hoverGhostRect = hoverGhostBg.rectTransform;
            hoverGhostRect.anchorMin = hoverGhostRect.anchorMax = hoverGhostRect.pivot = new Vector2(0f, 1f);

            var outline = hoverGhostBg.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.94f, 0.45f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            if (motorbikeSp != null)
            {
                var iconImg = new GameObject("GhostBikeIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                iconImg.transform.SetParent(hoverGhostBg.transform, false);
                iconImg.sprite = motorbikeSp;
                iconImg.preserveAspect = true;
                iconImg.color = new Color(1f, 1f, 1f, 0.85f);
                iconImg.raycastTarget = false;
                hoverGhostIconRect = iconImg.rectTransform;
                UiFactory.StretchFill(hoverGhostIconRect, 6f, 6f, 6f, 6f);
            }

            hoverGhostLabel = UiFactory.CreateText("GhostLbl", hoverGhostBg.transform, "", font, 12.5f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(hoverGhostLabel.rectTransform);
            hoverGhostBg.gameObject.SetActive(false);
        }

        void CreateVehicleDefs(Transform dockParent, Sprite motorbikeSp, Sprite roundedSp, TMP_FontAsset font)
        {
            pieces.Clear();
            var specs = new[]
            {
                (id: 1, name: "Xe Mini 2x2", w: 2, h: 2, sc: 1, sr: 1, col: new Color(0.88f, 0.42f, 0.24f, 1f)),
                (id: 2, name: "Xe 7 Chỗ 1x3", w: 3, h: 1, sc: 3, sr: 0, col: new Color(0.24f, 0.56f, 0.86f, 1f)),
                (id: 3, name: "Xe Tải 1x3", w: 3, h: 1, sc: 4, sr: 0, col: new Color(0.26f, 0.72f, 0.48f, 1f)),
                (id: 4, name: "Xe SH 1x2", w: 2, h: 1, sc: 0, sr: 4, col: new Color(0.92f, 0.72f, 0.22f, 1f)),
                (id: 5, name: "Xe Wave 2x1", w: 2, h: 1, sc: 1, sr: 3, col: new Color(0.62f, 0.42f, 0.84f, 1f)),
                (id: 6, name: "Xe Điện 2x1", w: 1, h: 2, sc: 1, sr: 4, col: new Color(0.22f, 0.72f, 0.74f, 1f)),
                (id: 7, name: "Xe Lead 1x2", w: 2, h: 1, sc: 3, sr: 3, col: new Color(0.84f, 0.36f, 0.62f, 1f)),
                (id: 8, name: "Xe Vision 1x2", w: 2, h: 1, sc: 4, sr: 3, col: new Color(0.46f, 0.66f, 0.28f, 1f))
            };

            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                var dockBg = UiFactory.CreatePanel($"DockPiece_{sp.id}", dockParent, new Color(0.95f, 0.91f, 0.83f, 1f), roundedSp, true);
                var dockBtn = dockBg.gameObject.AddComponent<Button>();
                dockBtn.targetGraphic = dockBg;

                var dockTxt = UiFactory.CreateText("Lbl", dockBg.transform, sp.name, font, 12.5f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
                UiFactory.StretchFill(dockTxt.rectTransform, 6f, 2f, 6f, 2f);

                // Board visual piece (active only while placed on grid)
                var boardImg = UiFactory.CreatePanel($"PlacedVehicle_{sp.id}", gridRootRect, sp.col, roundedSp, true);
                var boardBtn = boardImg.gameObject.AddComponent<Button>();
                boardBtn.targetGraphic = boardImg;
                var bRt = boardImg.rectTransform;
                bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(0f, 1f);

                RectTransform iconRt = null;
                if (motorbikeSp != null)
                {
                    var spriteIcon = new GameObject("BikeIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    spriteIcon.transform.SetParent(boardImg.transform, false);
                    spriteIcon.sprite = motorbikeSp;
                    spriteIcon.preserveAspect = true;
                    spriteIcon.raycastTarget = false;
                    iconRt = spriteIcon.rectTransform;
                    UiFactory.StretchFill(iconRt, 4f, 4f, 4f, 4f);
                }

                var bTag = UiFactory.CreateText("Tag", boardImg.transform, $"#{sp.id}", font, 12.5f, Color.white, TextAlignmentOptions.BottomRight, FontStyles.Bold);
                UiFactory.StretchFill(bTag.rectTransform, 4f, 4f, 6f, 4f);

                var piece = new VehiclePiece
                {
                    id = sp.id,
                    label = sp.name,
                    baseW = sp.w,
                    baseH = sp.h,
                    curW = sp.w,
                    curH = sp.h,
                    solCol = sp.sc,
                    solRow = sp.sr,
                    tint = sp.col,
                    dockBtn = dockBtn,
                    dockBg = dockBg,
                    dockTxt = dockTxt,
                    boardBtn = boardBtn,
                    boardRect = bRt,
                    boardIconRect = iconRt,
                    boardTagTxt = bTag
                };

                int capturedIdx = i;
                dockBtn.onClick.AddListener(() => SelectDockPiece(capturedIdx));
                boardBtn.onClick.AddListener(() => PickupPlacedPiece(capturedIdx));
                boardImg.gameObject.SetActive(false);
                pieces.Add(piece);
            }
        }

        static readonly (int w, int h)[] VerifiedOrientations =
        {
            (2, 2), (1, 3), (1, 3), (1, 2),
            (2, 1), (2, 1), (1, 2), (1, 2)
        };

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            playerAvatar?.SetFacing(2, false, 0);
            guardAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Bác Bảo vệ",
                gender = GenderId.Male,
                hairId = GameIds.HAIR_MALE_BUZZ,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN
            }, appearanceCatalog);
            guardAvatar?.SetFacing(2, true, 0);

            playing = false;
            waitingResult = false;
            hoverCol = -1;
            hoverRow = -1;
            ResetAllPlacements();

            shell.ShowIntro(
                "XẾP KÍN BÃI GIỮ XE ĐA GIÁC KHTN",
                "- Bãi giữ xe có hình chữ nhật lồi thêm 2 góc (<b>tổng 20 ô</b>).\n" +
                "- Rê chuột lên bãi để xem bóng đặt trước, bấm <b>[R] xoay ngang/dọc</b> rồi click để xếp kín <b>20/20 ô</b>!\n" +
                "- Hoàn thành nhận <b>+85 Xu</b> (dưới 12 lượt đặt thưởng thêm +15 Xu)!",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
            RefreshParkingUi();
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

            if (Input.GetKeyDown(KeyCode.R))
                RotateSelected();
            else if (Input.GetKeyDown(KeyCode.Tab))
                SelectDockPiece((selectedPieceIdx + 1) % pieces.Count);
        }

        void SetHoverCell(int col, int row)
        {
            hoverCol = col;
            hoverRow = row;
            UpdateHoverGhost();
        }

        void ClearHover()
        {
            hoverCol = -1;
            hoverRow = -1;
            UpdateHoverGhost();
        }

        void UpdateHoverGhost()
        {
            if (hoverGhostBg == null) return;
            if (!playing || waitingResult || hoverCol < 0 || hoverRow < 0
                || selectedPieceIdx < 0 || selectedPieceIdx >= pieces.Count
                || pieces[selectedPieceIdx].placed)
            {
                hoverGhostBg.gameObject.SetActive(false);
                return;
            }

            var p = pieces[selectedPieceIdx];
            int clampW = Mathf.Min(p.curW, GridSize - hoverCol);
            int clampH = Mathf.Min(p.curH, GridSize - hoverRow);
            bool fits = CanPlace(hoverCol, hoverRow, p.curW, p.curH);

            hoverGhostBg.gameObject.SetActive(true);
            hoverGhostRect.SetAsLastSibling();
            hoverGhostRect.anchoredPosition = new Vector2(hoverCol * CellPx + 2f, -hoverRow * CellPx - 2f);
            hoverGhostRect.sizeDelta = new Vector2(Mathf.Max(1, clampW) * CellPx - 4f, Mathf.Max(1, clampH) * CellPx - 4f);
            hoverGhostBg.color = fits
                ? new Color(0.20f, 0.84f, 0.44f, 0.56f)
                : new Color(0.92f, 0.24f, 0.22f, 0.56f);

            if (hoverGhostIconRect != null)
                hoverGhostIconRect.localEulerAngles = p.curW > p.curH ? new Vector3(0f, 0f, -90f) : Vector3.zero;
            if (hoverGhostLabel != null)
                hoverGhostLabel.text = fits ? $"#{p.id} ({p.curW}x{p.curH})" : "VƯỚNG!";
        }

        void SelectDockPiece(int index)
        {
            if (index < 0 || index >= pieces.Count) return;
            selectedPieceIdx = index;
            RefreshParkingUi();
        }

        void PickupPlacedPiece(int index)
        {
            if (!playing || waitingResult || index < 0 || index >= pieces.Count) return;
            var p = pieces[index];
            if (p.placed)
            {
                ClearPieceOccupancy(p);
                p.placed = false;
                p.placedCol = -1;
                p.placedRow = -1;
                p.boardRect.gameObject.SetActive(false);
            }
            selectedPieceIdx = index;
            RefreshParkingUi();
        }

        void RotateSelected()
        {
            if (!playing || waitingResult || selectedPieceIdx < 0 || selectedPieceIdx >= pieces.Count) return;
            var p = pieces[selectedPieceIdx];
            if (p.placed) return;
            (p.curW, p.curH) = (p.curH, p.curW);
            RefreshParkingUi();
        }

        public void TryPlaceSelectedAt(int startCol, int startRow)
        {
            if (!playing || waitingResult || selectedPieceIdx < 0 || selectedPieceIdx >= pieces.Count) return;
            var p = pieces[selectedPieceIdx];
            if (p.placed)
            {
                PickupPlacedPiece(selectedPieceIdx);
                return;
            }

            if (!CanPlace(startCol, startRow, p.curW, p.curH))
            {
                shell.TriggerShake(5f, 0.16f);
                if (feedbackText != null)
                {
                    feedbackText.text = $"Không đặt {p.label} ({p.curW}x{p.curH}) ở đây được! Thử bấm [R] xoay xe.";
                    feedbackText.color = UiTheme.ErrorText;
                }
                return;
            }

            PlacePiece(p, startCol, startRow);
            moveCount++;

            for (int step = 1; step <= pieces.Count; step++)
            {
                int cand = (selectedPieceIdx + step) % pieces.Count;
                if (!pieces[cand].placed)
                {
                    selectedPieceIdx = cand;
                    break;
                }
            }

            RefreshParkingUi();
            if (OccupiedCellsCount >= TotalValidCells)
                FinishPuzzle();
        }

        bool CanPlace(int startCol, int startRow, int w, int h)
        {
            if (startCol < 0 || startRow < 0 || startCol + w > GridSize || startRow + h > GridSize)
                return false;
            for (int r = startRow; r < startRow + h; r++)
            {
                for (int c = startCol; c < startCol + w; c++)
                {
                    if (LotMask[r, c] == 0 || occupancy[r, c] != 0)
                        return false;
                }
            }
            return true;
        }

        void PlacePiece(VehiclePiece p, int col, int row)
        {
            p.placed = true;
            p.placedCol = col;
            p.placedRow = row;
            for (int r = row; r < row + p.curH; r++)
            {
                for (int c = col; c < col + p.curW; c++)
                    occupancy[r, c] = p.id;
            }
            p.boardRect.gameObject.SetActive(true);
            p.boardRect.anchoredPosition = new Vector2(col * CellPx + 3f, -row * CellPx - 3f);
            p.boardRect.sizeDelta = new Vector2(p.curW * CellPx - 6f, p.curH * CellPx - 6f);
            if (p.boardIconRect != null)
                p.boardIconRect.localEulerAngles = p.curW > p.curH ? new Vector3(0f, 0f, -90f) : Vector3.zero;
        }

        void ClearPieceOccupancy(VehiclePiece p)
        {
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (occupancy[r, c] == p.id) occupancy[r, c] = 0;
                }
            }
        }

        void ResetAllPlacements()
        {
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++) occupancy[r, c] = 0;
            }
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                p.placed = false;
                p.placedCol = -1;
                p.placedRow = -1;
                p.curW = p.baseW;
                p.curH = p.baseH;
                if (p.boardRect != null) p.boardRect.gameObject.SetActive(false);
            }
            moveCount = 0;
            selectedPieceIdx = 0;
            RefreshParkingUi();
        }

        public void SolveForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            ResetAllPlacements();

            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                p.curW = VerifiedOrientations[i].w;
                p.curH = VerifiedOrientations[i].h;
                selectedPieceIdx = i;
                TryPlaceSelectedAt(p.solCol, p.solRow);
            }
            shell?.ConfirmResultForTesting();
        }

        void RefreshParkingUi()
        {
            int filled = 0;
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    if (LotMask[r, c] == 1 && occupancy[r, c] != 0) filled++;
                }
            }
            OccupiedCellsCount = filled;

            if (fillStatusText != null)
                fillStatusText.text = $"Đã xếp: {filled}/{TotalValidCells} ô · Lượt đặt: {moveCount}";

            if (selectedPieceIdx >= 0 && selectedPieceIdx < pieces.Count)
            {
                var sel = pieces[selectedPieceIdx];
                if (selectedInfoText != null)
                {
                    selectedInfoText.text = sel.placed
                        ? $"Đang chọn: <b>#{sel.id} {sel.label}</b> (Đã đặt — Click để nhấc)"
                        : $"Đang giữ: <b>#{sel.id} {sel.label}</b> (Cỡ: <b>{sel.curW}x{sel.curH}</b>)";
                }
                if (heldPreviewShapeRect != null && heldPreviewShapeImg != null)
                {
                    heldPreviewShapeImg.color = sel.tint;
                    heldPreviewShapeRect.sizeDelta = new Vector2(sel.curW * 13f, sel.curH * 11f);
                }
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                bool isSel = i == selectedPieceIdx;
                p.dockBg.color = p.placed
                    ? new Color(0.78f, 0.94f, 0.82f, 1f)
                    : (isSel ? new Color(1f, 0.90f, 0.56f, 1f) : new Color(0.95f, 0.91f, 0.83f, 1f));
                p.dockTxt.text = p.placed
                    ? $"[OK] #{p.id} {p.label}"
                    : (isSel ? $"-> #{p.id} [{p.curW}x{p.curH}]" : $"#{p.id} [{p.curW}x{p.curH}]");
            }

            UpdateHoverGhost();
        }

        void FinishPuzzle()
        {
            playing = false;
            waitingResult = true;
            hoverCol = -1;
            hoverRow = -1;
            UpdateHoverGhost();
            var q = ActiveQuest;
            int bonusCoins = moveCount <= 12 ? 15 : 0;
            guardAvatar?.ShowSpeechTag("Xếp đẹp lắm con!", uiBodyBold, new Color(0.16f, 0.48f, 0.28f, 0.94f), 2.5f);

            var result = MinigameResult.Success(q.questId, $"Xếp khít bãi giữ xe 20/20 ô sau {moveCount} lượt!", bonusCoins: bonusCoins);
            shell.ShowResult(bonusCoins > 0 ? "RANK S" : "RANK A", new Color(0.86f, 0.52f, 0.06f, 1f), "XẾP KÍN BÃI XE ĐA GIÁC!",
                $"Hoàn tất lấp đầy <b>20/20 ô</b> bãi xe KHTN sau <b>{moveCount}</b> lượt đặt.\n" +
                $"Thưởng: <b>+{q.rewardCoins} Xu</b>" + (bonusCoins > 0 ? $" + <b>{bonusCoins} Xu khéo tay</b>" : ""),
                () => CompleteMinigame(result));
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            hoverCol = -1;
            hoverRow = -1;
            UpdateHoverGhost();
            if (shell != null) shell.HideAll();
        }
    }
}
