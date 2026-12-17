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
    /// RQ-12: Xếp xe bãi giữ xe KHTN (Procedural irregular polygon packing puzzle).
    /// Each run generates a random connected 20-cell irregular parking lot inside the 6x6 grid
    /// together with 8 randomly sized vehicles guaranteed to tile it cleanly.
    /// Vehicles are displayed visually (proportional top-down vehicle + cell grid) instead of text dimensions.
    /// </summary>
    public sealed class RQ12_ParkingLotPuzzleMinigame : MinigameBase
    {
        const int GridSize = 6;
        const float CellPx = 58f;
        const int TotalValidCells = 20;
        const int PieceCount = 8;

        // Every partition has exactly 8 pieces whose total area equals 20 cells.
        static readonly (int w, int h)[][] VehiclePartitions =
        {
            new[] { (2, 2), (3, 1), (3, 1), (2, 1), (2, 1), (2, 1), (2, 1), (2, 1) },
            new[] { (2, 2), (2, 2), (3, 1), (2, 1), (2, 1), (2, 1), (2, 1), (1, 1) },
            new[] { (3, 1), (3, 1), (3, 1), (3, 1), (2, 1), (2, 1), (2, 1), (2, 1) },
            new[] { (2, 2), (3, 1), (3, 1), (3, 1), (2, 1), (2, 1), (2, 1), (1, 1) },
            new[] { (2, 2), (2, 2), (2, 2), (2, 1), (2, 1), (2, 1), (1, 1), (1, 1) },
            new[] { (4, 1), (3, 1), (3, 1), (2, 1), (2, 1), (2, 1), (2, 1), (2, 1) },
            new[] { (2, 2), (4, 1), (3, 1), (2, 1), (2, 1), (2, 1), (2, 1), (1, 1) }
        };

        static readonly Color[] PiecePalette =
        {
            new Color(0.88f, 0.42f, 0.24f, 1f),
            new Color(0.24f, 0.56f, 0.86f, 1f),
            new Color(0.26f, 0.72f, 0.48f, 1f),
            new Color(0.92f, 0.70f, 0.20f, 1f),
            new Color(0.62f, 0.42f, 0.84f, 1f),
            new Color(0.22f, 0.70f, 0.74f, 1f),
            new Color(0.84f, 0.36f, 0.62f, 1f),
            new Color(0.46f, 0.66f, 0.28f, 1f)
        };

        static readonly string[] Names2x2 = { "Xe Mini", "Ô tô Con", "Xe Hatchback" };
        static readonly string[] Names4x1 = { "Xe Tải Dài", "Xe Khách Nhỏ" };
        static readonly string[] Names3x1 = { "Xe 7 Chỗ", "Xe Bán Tải", "Xe Van", "Xe Tải Nhỏ" };
        static readonly string[] Names2x1 = { "Xe SH", "Xe Wave", "Xe Lead", "Xe Vision", "Xe Tay Ga", "Xe Máy Điện" };
        static readonly string[] Names1x1 = { "Xe Đạp Điện", "Xe Đạp" };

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
            public int solW;
            public int solH;
            public int placedCol = -1;
            public int placedRow = -1;
            public bool placed;
            public Color tint;

            public Button dockBtn;
            public Image dockBg;
            public TextMeshProUGUI dockIdTxt;
            public RectTransform dockVisualRoot;
            public Button boardBtn;
            public Image boardBg;
            public RectTransform boardRect;
            public RectTransform boardVisualRoot;
            public TextMeshProUGUI boardTagTxt;
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        UiLayeredCharacterAvatar playerAvatar;
        UiLayeredCharacterAvatar guardAvatar;
        TMP_FontAsset uiBodyBold;
        Sprite motorbikeSprite;
        Sprite roundedSprite;

        RectTransform gridRootRect;
        readonly Image[,] cellImages = new Image[GridSize, GridSize];
        readonly Button[,] cellButtons = new Button[GridSize, GridSize];
        readonly TextMeshProUGUI[,] cellWallTexts = new TextMeshProUGUI[GridSize, GridSize];
        readonly int[,] lotMask = new int[GridSize, GridSize];
        readonly int[,] occupancy = new int[GridSize, GridSize];

        TextMeshProUGUI fillStatusText;
        TextMeshProUGUI selectedInfoText;
        TextMeshProUGUI feedbackText;
        Button rotateButton;
        Button resetButton;

        // Live placement hover ghost + held-vehicle visual preview
        RectTransform hoverGhostRect;
        Image hoverGhostBg;
        RectTransform hoverGhostVisualRoot;
        TextMeshProUGUI hoverGhostLabel;
        RectTransform heldPreviewRoot;
        int hoverCol = -1;
        int hoverRow = -1;

        readonly List<VehiclePiece> pieces = new List<VehiclePiece>(PieceCount);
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
            motorbikeSprite = motorbikeSp;
            roundedSprite = roundedSp;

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
                    var cellImg = UiFactory.CreatePanel($"Cell_{c}_{r}", gridRootRect,
                        new Color(0.42f, 0.45f, 0.48f, 1f), null, true);
                    cellImg.rectTransform.anchorMin = cellImg.rectTransform.anchorMax = cellImg.rectTransform.pivot = new Vector2(0f, 1f);
                    cellImg.rectTransform.anchoredPosition = new Vector2(c * CellPx + 2f, -r * CellPx - 2f);
                    cellImg.rectTransform.sizeDelta = new Vector2(CellPx - 4f, CellPx - 4f);

                    int capCol = c;
                    int capRow = r;
                    var cellBtn = cellImg.gameObject.AddComponent<Button>();
                    cellBtn.targetGraphic = cellImg;
                    cellBtn.onClick.AddListener(() => TryPlaceSelectedAt(capCol, capRow));

                    var trig = cellImg.gameObject.AddComponent<EventTrigger>();
                    var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
                    enterEntry.callback.AddListener(_ =>
                    {
                        if (lotMask[capRow, capCol] == 1)
                            SetHoverCell(capCol, capRow);
                    });
                    trig.triggers.Add(enterEntry);

                    var wallTxt = UiFactory.CreateText("X", cellImg.transform, ".", bodyBold, 14f,
                        new Color(0.32f, 0.42f, 0.34f, 0.55f), TextAlignmentOptions.Center);
                    UiFactory.StretchFill(wallTxt.rectTransform);
                    wallTxt.gameObject.SetActive(false);

                    cellImages[r, c] = cellImg;
                    cellButtons[r, c] = cellBtn;
                    cellWallTexts[r, c] = wallTxt;
                }
            }

            // Right Controls, Dock & Supporting Avatars
            var infoCard = UiFactory.CreatePanel("VehicleDockCard", stage, Color.white, sectionBoxSp, false, 1.3f);
            infoCard.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            infoCard.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            infoCard.rectTransform.offsetMin = new Vector2(400f, 0f);
            infoCard.rectTransform.offsetMax = new Vector2(-18f, 0f);

            fillStatusText = UiFactory.CreateText("FillStatus", infoCard.transform, "Đã xếp: 0/20 ô · Lượt đặt: 0",
                displayBold, 16.5f, UiTheme.WoodBrown, TextAlignmentOptions.Left, FontStyles.Bold);
            fillStatusText.rectTransform.anchorMin = new Vector2(0.04f, 0.91f);
            fillStatusText.rectTransform.anchorMax = new Vector2(0.96f, 0.98f);
            fillStatusText.rectTransform.offsetMin = Vector2.zero;
            fillStatusText.rectTransform.offsetMax = Vector2.zero;

            selectedInfoText = UiFactory.CreateText("SelectedInfo", infoCard.transform, "",
                bodyBold, 13f, UiTheme.NavyKhtn, TextAlignmentOptions.MidlineLeft);
            selectedInfoText.rectTransform.anchorMin = new Vector2(0.04f, 0.70f);
            selectedInfoText.rectTransform.anchorMax = new Vector2(0.54f, 0.90f);
            selectedInfoText.rectTransform.offsetMin = Vector2.zero;
            selectedInfoText.rectTransform.offsetMax = Vector2.zero;

            // Large live visual vehicle preview box showing exact held vehicle & current rotation
            var heldBox = UiFactory.CreatePanel("HeldShapePreviewBox", infoCard.transform, new Color(0.90f, 0.86f, 0.76f, 1f), roundedSp, false);
            heldBox.rectTransform.anchorMin = new Vector2(0.56f, 0.70f);
            heldBox.rectTransform.anchorMax = new Vector2(0.96f, 0.905f);
            heldBox.rectTransform.offsetMin = Vector2.zero;
            heldBox.rectTransform.offsetMax = Vector2.zero;

            heldPreviewRoot = UiFactory.CreateRect("HeldVehicleVisual", heldBox.transform);
            UiFactory.StretchFill(heldPreviewRoot, 4f, 4f, 4f, 4f);

            // 8 Vehicle Dock Buttons (2x4 Grid — all shown large & horizontal for instant clarity)
            var dockGo = new GameObject("VehiclesDockGrid", typeof(RectTransform), typeof(GridLayoutGroup));
            dockGo.transform.SetParent(infoCard.transform, false);
            var dRt = dockGo.GetComponent<RectTransform>();
            dRt.anchorMin = new Vector2(0.04f, 0.285f);
            dRt.anchorMax = new Vector2(0.96f, 0.685f);
            dRt.offsetMin = Vector2.zero;
            dRt.offsetMax = Vector2.zero;

            var grid = dockGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(204f, 42f);
            grid.spacing = new Vector2(8f, 4f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            CreateVehicleSlots(dockGo.transform, roundedSp, bodyBold);
            BuildHoverGhost(roundedSp, bodyBold);

            // Rotate & Reset Buttons + Player/Guard Avatars on bottom strip
            rotateButton = UiFactory.CreateCozyButton("BtnRotateVehicle", infoCard.transform, "Xoay xe [R]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13.5f, 1.3f, true);
            var rRt = rotateButton.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.04f, 0.165f);
            rRt.anchorMax = new Vector2(0.49f, 0.268f);
            rRt.offsetMin = Vector2.zero;
            rRt.offsetMax = Vector2.zero;
            rotateButton.onClick.AddListener(RotateSelected);

            resetButton = UiFactory.CreateCozyButton("BtnResetLot", infoCard.transform, "Xếp lại tất cả",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13.5f, 1.3f, true);
            var rsRt = resetButton.GetComponent<RectTransform>();
            rsRt.anchorMin = new Vector2(0.51f, 0.165f);
            rsRt.anchorMax = new Vector2(0.96f, 0.268f);
            rsRt.offsetMin = Vector2.zero;
            rsRt.offsetMax = Vector2.zero;
            resetButton.onClick.AddListener(ResetAllPlacements);

            playerAvatar = UiLayeredCharacterAvatar.Create(infoCard.transform, "ParkingPlayerAvatar", new Vector2(56f, 64f));
            var pRt = playerAvatar.GetComponent<RectTransform>();
            pRt.anchorMin = pRt.anchorMax = new Vector2(0.10f, 0.01f);
            pRt.anchoredPosition = Vector2.zero;

            guardAvatar = UiLayeredCharacterAvatar.Create(infoCard.transform, "ParkingGuardAvatar", new Vector2(56f, 64f));
            var gRt = guardAvatar.GetComponent<RectTransform>();
            gRt.anchorMin = gRt.anchorMax = new Vector2(0.90f, 0.01f);
            gRt.anchoredPosition = Vector2.zero;

            feedbackText = UiFactory.CreateText("ParkingFeedback", infoCard.transform,
                "Rê chuột lên ô xám để xem trước vị trí đặt xe!",
                bodyBold, 12f, UiTheme.InkPrimary, TextAlignmentOptions.Center);
            feedbackText.rectTransform.anchorMin = new Vector2(0.20f, 0.015f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.80f, 0.155f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;

            GenerateRandomPuzzle();
        }

        void BuildHoverGhost(Sprite roundedSp, TMP_FontAsset font)
        {
            hoverGhostBg = UiFactory.CreatePanel("HoverPlacementGhost", gridRootRect, new Color(0.22f, 0.85f, 0.44f, 0.50f), roundedSp, false);
            hoverGhostRect = hoverGhostBg.rectTransform;
            hoverGhostRect.anchorMin = hoverGhostRect.anchorMax = hoverGhostRect.pivot = new Vector2(0f, 1f);

            var outline = hoverGhostBg.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1f, 0.94f, 0.45f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            hoverGhostVisualRoot = UiFactory.CreateRect("GhostVehicleVisual", hoverGhostBg.transform);
            UiFactory.StretchFill(hoverGhostVisualRoot, 2f, 2f, 2f, 2f);

            hoverGhostLabel = UiFactory.CreateText("GhostLbl", hoverGhostBg.transform, "", font, 13f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(hoverGhostLabel.rectTransform);
            hoverGhostBg.gameObject.SetActive(false);
        }

        void CreateVehicleSlots(Transform dockParent, Sprite roundedSp, TMP_FontAsset font)
        {
            pieces.Clear();
            for (int i = 0; i < PieceCount; i++)
            {
                int id = i + 1;
                var dockBg = UiFactory.CreatePanel($"DockPiece_{id}", dockParent, new Color(0.95f, 0.91f, 0.83f, 1f), roundedSp, true);
                var dockBtn = dockBg.gameObject.AddComponent<Button>();
                dockBtn.targetGraphic = dockBg;

                var dockIdTxt = UiFactory.CreateText("IdLbl", dockBg.transform, $"#{id}", font, 11.5f, UiTheme.InkPrimary, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
                dockIdTxt.rectTransform.anchorMin = new Vector2(0.04f, 0f);
                dockIdTxt.rectTransform.anchorMax = new Vector2(0.26f, 1f);
                dockIdTxt.rectTransform.offsetMin = Vector2.zero;
                dockIdTxt.rectTransform.offsetMax = Vector2.zero;

                var dockVisualRoot = UiFactory.CreateRect("DockVehicleVisual", dockBg.transform);
                dockVisualRoot.anchorMin = new Vector2(0.24f, 0.05f);
                dockVisualRoot.anchorMax = new Vector2(0.97f, 0.95f);
                dockVisualRoot.offsetMin = Vector2.zero;
                dockVisualRoot.offsetMax = Vector2.zero;

                // Board visual piece (active only while placed on grid)
                var boardImg = UiFactory.CreatePanel($"PlacedVehicle_{id}", gridRootRect, PiecePalette[i % PiecePalette.Length], roundedSp, true);
                var boardBtn = boardImg.gameObject.AddComponent<Button>();
                boardBtn.targetGraphic = boardImg;
                var bRt = boardImg.rectTransform;
                bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(0f, 1f);

                var boardVisualRoot = UiFactory.CreateRect("BoardVehicleVisual", boardImg.transform);
                UiFactory.StretchFill(boardVisualRoot, 2f, 2f, 2f, 2f);

                var bTag = UiFactory.CreateText("Tag", boardImg.transform, $"#{id}", font, 11.5f, Color.white, TextAlignmentOptions.BottomRight, FontStyles.Bold);
                UiFactory.StretchFill(bTag.rectTransform, 4f, 3f, 5f, 3f);

                var piece = new VehiclePiece
                {
                    id = id,
                    label = $"Xe #{id}",
                    tint = PiecePalette[i % PiecePalette.Length],
                    dockBtn = dockBtn,
                    dockBg = dockBg,
                    dockIdTxt = dockIdTxt,
                    dockVisualRoot = dockVisualRoot,
                    boardBtn = boardBtn,
                    boardBg = boardImg,
                    boardRect = bRt,
                    boardVisualRoot = boardVisualRoot,
                    boardTagTxt = bTag
                };

                int capturedIdx = i;
                dockBtn.onClick.AddListener(() => SelectDockPiece(capturedIdx));
                boardBtn.onClick.AddListener(() => PickupPlacedPiece(capturedIdx));
                boardImg.gameObject.SetActive(false);
                pieces.Add(piece);
            }
        }

        struct GenPlacement
        {
            public int col, row, w, h;
        }

        void GenerateRandomPuzzle()
        {
            int[,] tempMask = new int[GridSize, GridSize];
            var placements = new List<GenPlacement>(PieceCount);
            bool success = false;

            for (int attempt = 0; attempt < 24 && !success; attempt++)
            {
                System.Array.Clear(tempMask, 0, tempMask.Length);
                placements.Clear();

                var part = VehiclePartitions[Random.Range(0, VehiclePartitions.Length)];
                var dims = new List<(int w, int h)>(part);
                // Place largest areas first with random tie-breaking for smooth organic packing
                dims.Sort((a, b) =>
                {
                    int cmp = (b.w * b.h).CompareTo(a.w * a.h);
                    return cmp != 0 ? cmp : Random.Range(-1, 2);
                });

                bool ok = true;
                for (int i = 0; i < dims.Count; i++)
                {
                    int dw = dims[i].w;
                    int dh = dims[i].h;
                    var candidates = new List<(GenPlacement p, int score)>();

                    int orientations = dw == dh ? 1 : 2;
                    for (int o = 0; o < orientations; o++)
                    {
                        int w = o == 0 ? dw : dh;
                        int h = o == 0 ? dh : dw;

                        for (int r = 0; r <= GridSize - h; r++)
                        {
                            for (int c = 0; c <= GridSize - w; c++)
                            {
                                if (!IsEmptyRegion(tempMask, c, r, w, h)) continue;

                                if (i == 0)
                                {
                                    // Prefer starting near the interior so the irregular lot grows naturally
                                    float cx = c + w * 0.5f - GridSize * 0.5f;
                                    float cy = r + h * 0.5f - GridSize * 0.5f;
                                    int centerScore = Mathf.RoundToInt(20f - (cx * cx + cy * cy) * 2f);
                                    candidates.Add((new GenPlacement { col = c, row = r, w = w, h = h }, centerScore));
                                }
                                else
                                {
                                    int sharedEdges = CountSharedEdges(tempMask, c, r, w, h);
                                    if (sharedEdges <= 0) continue;
                                    // Reward compact adjacency while keeping plenty of random variety
                                    candidates.Add((new GenPlacement { col = c, row = r, w = w, h = h }, sharedEdges * 3 + Random.Range(0, 4)));
                                }
                            }
                        }
                    }

                    if (candidates.Count == 0)
                    {
                        ok = false;
                        break;
                    }

                    candidates.Sort((a, b) => b.score.CompareTo(a.score));
                    int topPool = Mathf.Min(candidates.Count, i == 0 ? 6 : 5);
                    var chosen = candidates[Random.Range(0, topPool)].p;
                    placements.Add(chosen);

                    for (int r = chosen.row; r < chosen.row + chosen.h; r++)
                        for (int c = chosen.col; c < chosen.col + chosen.w; c++)
                            tempMask[r, c] = 1;
                }

                if (ok && placements.Count == PieceCount)
                    success = true;
            }

            if (!success)
            {
                // Guaranteed fallback irregular lot (exact 20 cells, 8 pieces)
                System.Array.Clear(tempMask, 0, tempMask.Length);
                placements.Clear();
                placements.Add(new GenPlacement { col = 1, row = 1, w = 2, h = 2 });
                placements.Add(new GenPlacement { col = 3, row = 0, w = 1, h = 3 });
                placements.Add(new GenPlacement { col = 4, row = 0, w = 1, h = 3 });
                placements.Add(new GenPlacement { col = 0, row = 4, w = 1, h = 2 });
                placements.Add(new GenPlacement { col = 1, row = 3, w = 2, h = 1 });
                placements.Add(new GenPlacement { col = 1, row = 4, w = 2, h = 1 });
                placements.Add(new GenPlacement { col = 3, row = 3, w = 1, h = 2 });
                placements.Add(new GenPlacement { col = 4, row = 3, w = 1, h = 2 });
                for (int i = 0; i < placements.Count; i++)
                {
                    var pl = placements[i];
                    for (int r = pl.row; r < pl.row + pl.h; r++)
                        for (int c = pl.col; c < pl.col + pl.w; c++)
                            tempMask[r, c] = 1;
                }
            }

            // Copy generated mask
            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    lotMask[r, c] = tempMask[r, c];

            // Shuffle piece display order & colors
            for (int i = placements.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (placements[i], placements[j]) = (placements[j], placements[i]);
            }

            var colorOrder = new List<Color>(PiecePalette);
            for (int i = colorOrder.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (colorOrder[i], colorOrder[j]) = (colorOrder[j], colorOrder[i]);
            }

            int idx2x2 = 0, idx4x1 = 0, idx3x1 = 0, idx2x1 = 0, idx1x1 = 0;
            for (int i = 0; i < PieceCount; i++)
            {
                var p = pieces[i];
                var pl = placements[i];
                p.solCol = pl.col;
                p.solRow = pl.row;
                p.solW = pl.w;
                p.solH = pl.h;

                // Randomize initial orientation so player rotates with [R] when needed
                bool flip = pl.w != pl.h && Random.value < 0.5f;
                p.baseW = flip ? pl.h : pl.w;
                p.baseH = flip ? pl.w : pl.h;
                p.curW = p.baseW;
                p.curH = p.baseH;
                p.tint = colorOrder[i % colorOrder.Count];
                p.label = PickVehicleName(pl.w, pl.h, ref idx2x2, ref idx4x1, ref idx3x1, ref idx2x1, ref idx1x1);

                if (p.boardBg != null) p.boardBg.color = p.tint;
            }

            ApplyLotMaskToBoard();
        }

        static string PickVehicleName(int w, int h, ref int i22, ref int i41, ref int i31, ref int i21, ref int i11)
        {
            int area = w * h;
            if (w == 2 && h == 2) return Names2x2[(i22++) % Names2x2.Length];
            if (area == 4) return Names4x1[(i41++) % Names4x1.Length];
            if (area == 3) return Names3x1[(i31++) % Names3x1.Length];
            if (area == 2) return Names2x1[(i21++) % Names2x1.Length];
            return Names1x1[(i11++) % Names1x1.Length];
        }

        static bool IsEmptyRegion(int[,] mask, int col, int row, int w, int h)
        {
            if (col < 0 || row < 0 || col + w > GridSize || row + h > GridSize) return false;
            for (int r = row; r < row + h; r++)
                for (int c = col; c < col + w; c++)
                    if (mask[r, c] != 0) return false;
            return true;
        }

        static int CountSharedEdges(int[,] mask, int col, int row, int w, int h)
        {
            int shared = 0;
            for (int c = col; c < col + w; c++)
            {
                if (row > 0 && mask[row - 1, c] == 1) shared++;
                if (row + h < GridSize && mask[row + h, c] == 1) shared++;
            }
            for (int r = row; r < row + h; r++)
            {
                if (col > 0 && mask[r, col - 1] == 1) shared++;
                if (col + w < GridSize && mask[r, col + w] == 1) shared++;
            }
            return shared;
        }

        void ApplyLotMaskToBoard()
        {
            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    bool valid = lotMask[r, c] == 1;
                    if (cellImages[r, c] != null)
                    {
                        cellImages[r, c].color = valid
                            ? new Color(0.42f, 0.45f, 0.48f, 1f)
                            : new Color(0.16f, 0.24f, 0.17f, 0.72f);
                        cellImages[r, c].raycastTarget = valid;
                    }
                    if (cellButtons[r, c] != null)
                        cellButtons[r, c].interactable = valid;
                    if (cellWallTexts[r, c] != null)
                        cellWallTexts[r, c].gameObject.SetActive(!valid);
                }
            }
        }

        /// <summary>
        /// Renders a proportional top-down vehicle visual inside <paramref name="container"/> so the player
        /// reads the exact cell size &amp; orientation directly from the vehicle graphic without dimension text.
        /// </summary>
        void RenderVehicleVisual(RectTransform container, int w, int h, Color tint, float maxWidth, float maxHeight, bool isGhost = false)
        {
            if (container == null) return;
            for (int i = container.childCount - 1; i >= 0; i--)
                Destroy(container.GetChild(i).gameObject);

            float unit = Mathf.Min(maxWidth / Mathf.Max(1, w), maxHeight / Mathf.Max(1, h));
            float totalW = unit * w;
            float totalH = unit * h;

            var bodyRoot = UiFactory.CreateRect("VehicleBodyRoot", container);
            bodyRoot.anchorMin = bodyRoot.anchorMax = bodyRoot.pivot = new Vector2(0.5f, 0.5f);
            bodyRoot.anchoredPosition = Vector2.zero;
            bodyRoot.sizeDelta = new Vector2(totalW, totalH);

            // 1. Crisp square per-cell tiles so players immediately read 1x1, 2x1, 3x1, 4x1, or 2x2 footprint
            float pad = Mathf.Clamp(unit * 0.06f, 1f, 2f);
            Color cellBorderCol = isGhost
                ? new Color(1f, 1f, 1f, 0.55f)
                : new Color(0.14f, 0.16f, 0.20f, 0.55f);
            Color cellTint = isGhost
                ? new Color(1f, 1f, 1f, 0.26f)
                : new Color(tint.r * 0.78f, tint.g * 0.78f, tint.b * 0.78f, 0.94f);

            for (int r = 0; r < h; r++)
            {
                for (int c = 0; c < w; c++)
                {
                    var border = UiFactory.CreatePanel($"Seg_{c}_{r}", bodyRoot, cellBorderCol, null, false);
                    var rt = border.rectTransform;
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                    rt.anchoredPosition = new Vector2(c * unit + pad * 0.5f, -r * unit - pad * 0.5f);
                    rt.sizeDelta = new Vector2(Mathf.Max(5f, unit - pad), Mathf.Max(5f, unit - pad));

                    var fill = UiFactory.CreatePanel("Fill", border.transform, cellTint, null, false);
                    UiFactory.StretchFill(fill.rectTransform, 1f, 1f, 1f, 1f);
                }
            }

            // 2. Top-down vehicle silhouette fitted cleanly inside the footprint
            int area = w * h;
            bool horizontal = w > h;
            float alpha = isGhost ? 0.85f : 1f;

            if (area <= 2 && motorbikeSprite != null)
            {
                // Motorbike / Scooter sprite rotated along the longer axis
                var bikeGo = new GameObject("MotorbikeSprite", typeof(RectTransform), typeof(Image));
                bikeGo.transform.SetParent(bodyRoot, false);
                var bikeImg = bikeGo.GetComponent<Image>();
                bikeImg.sprite = motorbikeSprite;
                bikeImg.preserveAspect = true;
                bikeImg.raycastTarget = false;
                bikeImg.color = isGhost ? new Color(1f, 1f, 1f, 0.85f) : Color.white;

                var bRt = bikeImg.rectTransform;
                bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(0.5f, 0.5f);
                bRt.anchoredPosition = Vector2.zero;
                float longSide = Mathf.Max(totalW, totalH) * 0.92f;
                float shortSide = Mathf.Min(totalW, totalH) * 0.86f;
                bRt.sizeDelta = new Vector2(shortSide, longSide);
                bRt.localEulerAngles = horizontal ? new Vector3(0f, 0f, -90f) : Vector3.zero;
            }
            else
            {
                // Top-down car / van / truck chassis (2x2 mini-car, 3x1 van/truck, 4x1 long truck/bus)
                var chassis = UiFactory.CreatePanel("Chassis", bodyRoot,
                    new Color(tint.r, tint.g, tint.b, alpha), roundedSprite, false);
                UiFactory.StretchFill(chassis.rectTransform, totalW * 0.08f, totalH * 0.08f, totalW * 0.08f, totalH * 0.08f);

                // Dark wheels at corners
                Color wheelCol = new Color(0.12f, 0.13f, 0.15f, alpha);
                float wheelW = horizontal ? totalW * 0.15f : totalW * 0.14f;
                float wheelH = horizontal ? totalH * 0.14f : totalH * 0.15f;
                SpawnWheel(bodyRoot, new Vector2(0.20f, 0.07f), new Vector2(wheelW, wheelH), wheelCol);
                SpawnWheel(bodyRoot, new Vector2(0.80f, 0.07f), new Vector2(wheelW, wheelH), wheelCol);
                SpawnWheel(bodyRoot, new Vector2(0.20f, 0.93f), new Vector2(wheelW, wheelH), wheelCol);
                SpawnWheel(bodyRoot, new Vector2(0.80f, 0.93f), new Vector2(wheelW, wheelH), wheelCol);

                // Roof + front windshield + rear window
                var roof = UiFactory.CreatePanel("Roof", chassis.transform,
                    new Color(Mathf.Min(1f, tint.r + 0.16f), Mathf.Min(1f, tint.g + 0.16f), Mathf.Min(1f, tint.b + 0.16f), alpha),
                    roundedSprite, false);
                var windshield = UiFactory.CreatePanel("Windshield", chassis.transform,
                    new Color(0.68f, 0.88f, 0.98f, 0.92f * alpha), null, false);
                var headlightA = UiFactory.CreatePanel("HeadA", chassis.transform, new Color(1f, 0.95f, 0.62f, alpha), null, false);
                var headlightB = UiFactory.CreatePanel("HeadB", chassis.transform, new Color(1f, 0.95f, 0.62f, alpha), null, false);

                if (horizontal)
                {
                    roof.rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
                    roof.rectTransform.anchorMax = new Vector2(0.68f, 0.84f);
                    roof.rectTransform.offsetMin = roof.rectTransform.offsetMax = Vector2.zero;

                    windshield.rectTransform.anchorMin = new Vector2(0.68f, 0.16f);
                    windshield.rectTransform.anchorMax = new Vector2(0.86f, 0.84f);
                    windshield.rectTransform.offsetMin = windshield.rectTransform.offsetMax = Vector2.zero;

                    headlightA.rectTransform.anchorMin = new Vector2(0.92f, 0.14f);
                    headlightA.rectTransform.anchorMax = new Vector2(0.99f, 0.34f);
                    headlightA.rectTransform.offsetMin = headlightA.rectTransform.offsetMax = Vector2.zero;

                    headlightB.rectTransform.anchorMin = new Vector2(0.92f, 0.66f);
                    headlightB.rectTransform.anchorMax = new Vector2(0.99f, 0.86f);
                    headlightB.rectTransform.offsetMin = headlightB.rectTransform.offsetMax = Vector2.zero;
                }
                else
                {
                    roof.rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
                    roof.rectTransform.anchorMax = new Vector2(0.84f, 0.68f);
                    roof.rectTransform.offsetMin = roof.rectTransform.offsetMax = Vector2.zero;

                    windshield.rectTransform.anchorMin = new Vector2(0.16f, 0.68f);
                    windshield.rectTransform.anchorMax = new Vector2(0.84f, 0.86f);
                    windshield.rectTransform.offsetMin = windshield.rectTransform.offsetMax = Vector2.zero;

                    headlightA.rectTransform.anchorMin = new Vector2(0.14f, 0.92f);
                    headlightA.rectTransform.anchorMax = new Vector2(0.34f, 0.99f);
                    headlightA.rectTransform.offsetMin = headlightA.rectTransform.offsetMax = Vector2.zero;

                    headlightB.rectTransform.anchorMin = new Vector2(0.66f, 0.92f);
                    headlightB.rectTransform.anchorMax = new Vector2(0.86f, 0.99f);
                    headlightB.rectTransform.offsetMin = headlightB.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        static void SpawnWheel(Transform parent, Vector2 anchor, Vector2 size, Color col)
        {
            var img = UiFactory.CreatePanel("Wheel", parent, col, null, false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = anchor;
            img.rectTransform.anchoredPosition = Vector2.zero;
            img.rectTransform.sizeDelta = size;
        }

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
            GenerateRandomPuzzle();
            ResetAllPlacements();

            shell.ShowIntro(
                "XẾP KÍN BÃI GIỮ XE ĐA GIÁC KHTN",
                "- Mỗi lượt tạo ngẫu nhiên <b>hình bãi xe 20 ô</b> và <b>8 chiếc xe</b> có kích cỡ vừa khít.\n" +
                "- Nhìn hình xe để ước lượng số ô, rê chuột xem bóng đặt trước, bấm <b>[R] xoay ngang/dọc</b> rồi click để xếp kín <b>20/20 ô</b>!\n" +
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

            float ghostW = Mathf.Max(1, clampW) * CellPx - 4f;
            float ghostH = Mathf.Max(1, clampH) * CellPx - 4f;
            hoverGhostBg.gameObject.SetActive(true);
            hoverGhostRect.SetAsLastSibling();
            hoverGhostRect.anchoredPosition = new Vector2(hoverCol * CellPx + 2f, -hoverRow * CellPx - 2f);
            hoverGhostRect.sizeDelta = new Vector2(ghostW, ghostH);
            hoverGhostBg.color = fits
                ? new Color(0.20f, 0.84f, 0.44f, 0.48f)
                : new Color(0.92f, 0.24f, 0.22f, 0.56f);

            RenderVehicleVisual(hoverGhostVisualRoot, Mathf.Max(1, clampW), Mathf.Max(1, clampH), p.tint, ghostW - 4f, ghostH - 4f, isGhost: true);
            if (hoverGhostLabel != null)
                hoverGhostLabel.text = fits ? "" : "VƯỚNG!";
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
            if (p.placed)
            {
                // Rotate a placed vehicle in-place if it fits; otherwise pick it up rotated so the player can re-place it
                int prevCol = p.placedCol;
                int prevRow = p.placedRow;
                ClearPieceOccupancy(p);
                (p.curW, p.curH) = (p.curH, p.curW);
                if (CanPlace(prevCol, prevRow, p.curW, p.curH))
                {
                    PlacePiece(p, prevCol, prevRow);
                }
                else
                {
                    p.placed = false;
                    p.placedCol = -1;
                    p.placedRow = -1;
                    p.boardRect.gameObject.SetActive(false);
                }
                RefreshParkingUi();
                return;
            }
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
                    feedbackText.text = $"Không đặt {p.label} ở đây được! Thử bấm [R] xoay xe.";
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
                    if (lotMask[r, c] == 0 || occupancy[r, c] != 0)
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

            float bw = p.curW * CellPx - 6f;
            float bh = p.curH * CellPx - 6f;
            p.boardRect.gameObject.SetActive(true);
            p.boardRect.anchoredPosition = new Vector2(col * CellPx + 3f, -row * CellPx - 3f);
            p.boardRect.sizeDelta = new Vector2(bw, bh);
            RenderVehicleVisual(p.boardVisualRoot, p.curW, p.curH, p.tint, bw - 4f, bh - 4f);
            if (p.boardTagTxt != null)
                p.boardTagTxt.transform.SetAsLastSibling();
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
                p.curW = p.solW;
                p.curH = p.solH;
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
                    if (lotMask[r, c] == 1 && occupancy[r, c] != 0) filled++;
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
                        ? $"Đang chọn: <b>#{sel.id} {sel.label}</b>\nĐã đặt — [R] xoay / Click nhấc"
                        : $"Đang giữ: <b>#{sel.id} {sel.label}</b>\nBấm <b>[R]</b> để xoay ngang/dọc";
                }
                RenderVehicleVisual(heldPreviewRoot, sel.curW, sel.curH, sel.tint, 166f, 82f);
            }

            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                bool isSel = i == selectedPieceIdx;
                p.dockBg.color = p.placed
                    ? new Color(0.78f, 0.94f, 0.82f, 1f)
                    : (isSel ? new Color(1f, 0.90f, 0.56f, 1f) : new Color(0.95f, 0.91f, 0.83f, 1f));
                p.dockIdTxt.text = p.placed
                    ? $"[OK] #{p.id}"
                    : (isSel ? $"> #{p.id}" : $"#{p.id}");
                // Always display dock vehicles large & horizontal so every piece is super easy to read
                int dispW = Mathf.Max(p.curW, p.curH);
                int dispH = Mathf.Min(p.curW, p.curH);
                RenderVehicleVisual(p.dockVisualRoot, dispW, dispH, p.tint, 144f, 36f);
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
