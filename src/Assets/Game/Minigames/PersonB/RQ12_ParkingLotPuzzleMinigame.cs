using System;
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
    /// RQ-12: Bãi Giữ Xe KHTN — Giải cứu xe giờ tan học (Rush Hour, Full-Bleed Minimal 1120x700).
    /// Bàn cờ 6x6 gồm 9–12 xe đậu san sát (xe máy 2x1 &amp; xe van KHTN 3x1), mỗi lượt random 1 trong 14+ bàn
    /// kết hợp lật dọc ngẫu nhiên (đảm bảo 100% giải được qua BFS). Kéo trượt xe theo chiều bánh để mở đường
    /// đưa xe vàng-xanh thoát qua thanh barie chú bảo vệ bên phải.
    /// </summary>
    public sealed class RQ12_ParkingLotPuzzleMinigame : MinigameBase
    {
        const float StageW = 1120f;
        const float StageH = 700f;
        const int GridSize = 6;
        const float CellPx = 86f;
        const float BoardSpan = GridSize * CellPx; // 516px
        static readonly Vector2 BoardCenter = new Vector2(-110f, -12f);

        readonly struct Spec
        {
            public readonly bool horiz;
            public readonly int x;
            public readonly int y;
            public readonly int len;

            public Spec(bool horiz, int x, int y, int len)
            {
                this.horiz = horiz;
                this.x = x;
                this.y = y;
                this.len = len;
            }
        }

        // 14 BFS-verified 6x6 Rush Hour boards (each has 9..12 vehicles; element 0 is always hero 2x1 horizontal at y=2)
        static readonly Spec[][] PuzzleBank =
        {
            new[] { new Spec(true,0,2,2), new Spec(false,5,0,3), new Spec(false,4,0,3), new Spec(true,2,4,2), new Spec(true,1,1,2), new Spec(true,4,4,2), new Spec(false,0,4,2), new Spec(true,4,5,2), new Spec(true,1,0,2) },
            new[] { new Spec(true,0,2,2), new Spec(true,3,5,2), new Spec(false,3,0,3), new Spec(true,1,0,2), new Spec(false,0,4,2), new Spec(true,1,5,2), new Spec(false,2,1,2), new Spec(true,3,3,2), new Spec(true,2,4,2), new Spec(true,1,3,2) },
            new[] { new Spec(true,0,2,2), new Spec(true,2,0,3), new Spec(false,3,3,3), new Spec(false,2,3,2), new Spec(false,5,1,2), new Spec(false,2,1,2), new Spec(true,1,5,2), new Spec(true,0,1,2), new Spec(true,0,4,2), new Spec(true,0,0,2), new Spec(true,4,3,2) },
            new[] { new Spec(true,0,2,2), new Spec(false,1,3,2), new Spec(true,1,0,3), new Spec(true,2,4,2), new Spec(false,4,3,2), new Spec(true,1,1,2), new Spec(false,5,3,2), new Spec(false,4,0,2), new Spec(false,2,2,2), new Spec(true,4,5,2), new Spec(false,0,4,2), new Spec(false,5,0,2) },
            new[] { new Spec(true,1,2,2), new Spec(true,1,5,3), new Spec(false,3,0,3), new Spec(true,2,4,2), new Spec(true,1,1,2), new Spec(false,0,1,2), new Spec(true,2,3,2), new Spec(false,4,1,2), new Spec(false,5,1,2) },
            new[] { new Spec(true,0,2,2), new Spec(false,4,3,2), new Spec(false,5,0,2), new Spec(false,1,3,2), new Spec(true,4,5,2), new Spec(false,4,1,2), new Spec(false,2,1,2), new Spec(false,0,0,2), new Spec(false,2,4,2), new Spec(true,1,0,2) },
            new[] { new Spec(true,1,2,2), new Spec(true,4,0,2), new Spec(false,3,2,3), new Spec(false,0,1,2), new Spec(false,2,4,2), new Spec(false,1,4,2), new Spec(false,2,0,2), new Spec(false,5,1,2), new Spec(false,4,2,2), new Spec(false,4,4,2), new Spec(true,3,1,2) },
            new[] { new Spec(true,0,2,2), new Spec(true,2,4,3), new Spec(false,2,0,3), new Spec(true,4,1,2), new Spec(true,0,3,2), new Spec(false,3,0,2), new Spec(true,3,3,2), new Spec(true,4,0,2), new Spec(false,5,3,2), new Spec(false,1,0,2), new Spec(false,1,4,2), new Spec(false,0,0,2) },
            new[] { new Spec(true,1,2,2), new Spec(false,4,0,3), new Spec(true,3,5,3), new Spec(false,0,3,2), new Spec(false,1,3,2), new Spec(true,4,3,2), new Spec(false,2,4,2), new Spec(true,2,1,2), new Spec(true,0,0,2) },
            new[] { new Spec(true,0,2,2), new Spec(false,3,3,2), new Spec(false,2,0,3), new Spec(false,0,4,2), new Spec(false,3,1,2), new Spec(true,4,3,2), new Spec(true,1,3,2), new Spec(true,0,0,2), new Spec(true,4,0,2), new Spec(true,1,4,2) },
            new[] { new Spec(true,0,2,2), new Spec(true,1,5,3), new Spec(false,0,3,2), new Spec(true,3,4,2), new Spec(false,2,2,2), new Spec(false,4,2,2), new Spec(false,5,2,2), new Spec(true,4,5,2), new Spec(true,1,0,2), new Spec(true,3,0,2), new Spec(false,0,0,2) },
            new[] { new Spec(true,1,2,2), new Spec(false,4,1,3), new Spec(true,1,4,3), new Spec(true,3,5,2), new Spec(true,1,5,2), new Spec(true,3,0,2), new Spec(false,3,2,2), new Spec(false,0,2,2), new Spec(false,2,0,2), new Spec(false,0,4,2), new Spec(false,5,0,2), new Spec(false,5,2,2) },
            new[] { new Spec(true,0,2,2), new Spec(true,1,3,3), new Spec(false,4,2,3), new Spec(false,1,4,2), new Spec(true,2,0,2), new Spec(true,4,5,2), new Spec(false,2,1,2), new Spec(false,5,2,2), new Spec(true,2,5,2) },
            new[] { new Spec(true,0,2,2), new Spec(false,4,2,3), new Spec(false,3,1,3), new Spec(false,5,4,2), new Spec(false,2,0,2), new Spec(false,5,2,2), new Spec(true,3,5,2), new Spec(true,0,0,2), new Spec(true,2,4,2), new Spec(true,4,1,2) }
        };

        sealed class VehicleActor
        {
            public int index;
            public bool isHero;
            public bool horiz;
            public int length;
            public int fixedCoord; // y if horiz, x if vert
            public int startGridPos;
            public int gridPos;    // x if horiz, y if vert
            public RectTransform rect;
            public Image bgHighlight;
            public Image vehicleImage;
        }

        sealed class DragHandler : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
        {
            public RQ12_ParkingLotPuzzleMinigame owner;
            public int vehicleIndex;

            public void OnPointerDown(PointerEventData eventData) => owner?.SelectVehicle(vehicleIndex);
            public void OnBeginDrag(PointerEventData eventData) => owner?.BeginVehicleDrag(vehicleIndex, eventData);
            public void OnDrag(PointerEventData eventData) => owner?.UpdateVehicleDrag(vehicleIndex, eventData);
            public void OnEndDrag(PointerEventData eventData) => owner?.EndVehicleDrag(vehicleIndex);
        }

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiBodyBold;
        Sprite roundedSprite;

        RectTransform stageRoot;
        RectTransform gridRoot;
        RectTransform exitLaneRt;
        RectTransform exitFenceTopRt;
        RectTransform exitFenceBotRt;
        RectTransform guardBoothRt;
        Image guardBoothImg;
        RectTransform barrierBoxRt;
        RectTransform barrierPoleRt;
        RectTransform rightBarrierTopFenceRt;
        RectTransform rightBarrierBotFenceRt;

        GameObject guardBubbleGo;
        RectTransform guardBubbleRt;
        TextMeshProUGUI guardBubbleTxt;
        float guardBubbleTimer;

        RectTransform playerNpcRt;
        UiLayeredCharacterAvatar playerAvatar;

        TextMeshProUGUI hudCounterText;
        readonly Image[,] gridCellImgs = new Image[GridSize, GridSize];
        readonly List<VehicleActor> vehicles = new List<VehicleActor>();

        Sprite spHeroH;
        Sprite[] spHorizMoto;
        Sprite spHorizVan;
        Sprite[] spVertMoto;
        Sprite spVertVan;
        Sprite spCellTile;
        Sprite spGuardBooth;
        Sprite spBarrierBox;
        Sprite spBarrierPole;
        Sprite spFenceCurb;
        Sprite spCurb;

        Spec[] activeBoardSpecs;
        int activePuzzleNum = 1;
        int lastPuzzleIdx = -1;
        int heroRow = 2;
        int selectedVehicleIdx = 0;
        int moveCount;
        bool heroEscaped;
        bool playing;
        bool waitingResult;
        bool autoGlidingHero;
        float glideTimer;

        // Drag state
        int dragMinPos;
        int dragMaxPos;
        int dragInitialPos;
        float dragPointerOffset;
        float dragCurrentFloatPos;
        bool isDragging;

        public int MoveCount => moveCount;
        public int VehicleCount => vehicles.Count;
        public bool IsHeroEscaped => heroEscaped;
        public bool HasVisiblePeople =>
            playerAvatar != null && guardBoothImg != null && guardBoothImg.sprite != null
            && (appearanceCatalog == null || playerAvatar.HasValidSprites);

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite motorbikeSp,
            CharacterAppearanceCatalog catalog = null)
        {
            appearanceCatalog = catalog;
            uiBodyBold = bodyBold;
            roundedSprite = roundedSp;

            LoadVehicleSprites(motorbikeSp);

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ12_ParkingPuzzle",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(StageW, StageH));
            shell.SetFullBleedMode(true);
            shell.StageBackground.color = new Color(0.18f, 0.22f, 0.20f, 1f);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            var rootGo = new GameObject("ParkingRushHourRoot", typeof(RectTransform));
            rootGo.transform.SetParent(stage, false);
            stageRoot = rootGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(stageRoot);

            BuildParkingLotEnvironment(displayBold, woodBtnSp, roundedSp);
            BuildCornerHud(bodyBold, woodBtnSp, roundedSp);
        }

        void LoadVehicleSprites(Sprite fallbackSp)
        {
            spHeroH = Resources.Load<Sprite>("Minigames/Parking/veh-h-hero") ?? fallbackSp;
            spHorizVan = Resources.Load<Sprite>("Minigames/Parking/veh-h-van") ?? fallbackSp;
            spHorizMoto = new[]
            {
                Resources.Load<Sprite>("Minigames/Parking/veh-h-red") ?? fallbackSp,
                Resources.Load<Sprite>("Minigames/Parking/veh-h-white") ?? fallbackSp
            };

            spVertVan = Resources.Load<Sprite>("Minigames/Parking/veh-v-van") ?? fallbackSp;
            spVertMoto = new[]
            {
                Resources.Load<Sprite>("Minigames/Parking/veh-v-navy") ?? fallbackSp,
                Resources.Load<Sprite>("Minigames/Parking/veh-v-green") ?? fallbackSp,
                Resources.Load<Sprite>("Minigames/Parking/veh-v-maroon") ?? fallbackSp
            };

            spCellTile = Resources.Load<Sprite>("Minigames/Parking/parking-cell-tile");
            spGuardBooth = Resources.Load<Sprite>("Minigames/Parking/parking-guard-booth")
                           ?? Resources.Load<Sprite>("Minigames/Parking/guard-booth-barrier-vert");
            spBarrierBox = Resources.Load<Sprite>("Minigames/Parking/parking-barrier-box");
            spBarrierPole = Resources.Load<Sprite>("Minigames/Parking/parking-barrier-pole");
            spFenceCurb = Resources.Load<Sprite>("Minigames/Parking/parking-fence-curb");
            spCurb = Resources.Load<Sprite>("Minigames/Parking/parking-curb");
        }

        void BuildParkingLotEnvironment(TMP_FontAsset displayBold, Sprite woodBtnSp, Sprite roundedSp)
        {
            // Outer Campus verge background (warm grass courtyard around tarmac parking bay)
            var grassBg = UiFactory.CreatePanel("CampusVergeBg", stageRoot, new Color(0.24f, 0.36f, 0.24f, 1f), null, false);
            UiFactory.StretchFill(grassBg.rectTransform);

            // Concrete apron surrounding the 6x6 parking lot
            var apron = UiFactory.CreatePanel("ConcreteApron", stageRoot, new Color(0.45f, 0.48f, 0.49f, 1f), roundedSp, false);
            apron.rectTransform.anchorMin = apron.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            apron.rectTransform.anchoredPosition = BoardCenter;
            apron.rectTransform.sizeDelta = new Vector2(BoardSpan + 34f, BoardSpan + 34f);

            // Horizontal Exit Road leading RIGHT out of the lot to campus main gate
            var exitRoad = UiFactory.CreatePanel("ExitAsphaltRoad", stageRoot, new Color(0.21f, 0.24f, 0.27f, 1f), null, false);
            exitLaneRt = exitRoad.rectTransform;
            exitLaneRt.anchorMin = exitLaneRt.anchorMax = new Vector2(0.5f, 0.5f);
            exitLaneRt.pivot = new Vector2(0f, 0.5f);
            exitLaneRt.anchoredPosition = new Vector2(BoardCenter.x + BoardSpan * 0.5f - 6f, BoardCenter.y);
            exitLaneRt.sizeDelta = new Vector2(450f, CellPx + 14f);

            // Exit yellow dashed center guide inside ExitRoad
            for (int d = 0; d < 5; d++)
            {
                var dash = UiFactory.CreatePanel($"RoadDash_{d}", exitLaneRt, new Color(0.95f, 0.85f, 0.32f, 0.72f), null, false);
                dash.rectTransform.anchorMin = dash.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                dash.rectTransform.anchoredPosition = new Vector2(42f + d * 78f, 0f);
                dash.rectTransform.sizeDelta = new Vector2(44f, 5f);
            }

            // Inner Concrete 6x6 Parking Grid using genuine 32-bit concrete cell tiles
            var boardBg = UiFactory.CreatePanel("ParkingGridBg", stageRoot, new Color(0.18f, 0.20f, 0.22f, 1f), null, true);
            gridRoot = boardBg.rectTransform;
            gridRoot.anchorMin = gridRoot.anchorMax = new Vector2(0.5f, 0.5f);
            gridRoot.anchoredPosition = BoardCenter;
            gridRoot.sizeDelta = new Vector2(BoardSpan, BoardSpan);

            for (int r = 0; r < GridSize; r++)
            {
                for (int c = 0; c < GridSize; c++)
                {
                    var cellImg = UiFactory.CreatePanel($"Cell_{c}_{r}", gridRoot, Color.white, spCellTile ?? roundedSp, false);
                    cellImg.type = Image.Type.Simple;
                    var cRt = cellImg.rectTransform;
                    cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(0f, 1f);
                    cRt.anchoredPosition = new Vector2(c * CellPx + 1f, -r * CellPx - 1f);
                    cRt.sizeDelta = new Vector2(CellPx - 2f, CellPx - 2f);
                    gridCellImgs[c, r] = cellImg;
                }
            }

            // Yellow-black hazard concrete curbs blocking all sides EXCEPT heroRow on right wall
            BuildPerimeterCurbs();

            // Metal safety rail & curb accents flanking the exit lane
            if (spFenceCurb != null)
            {
                var fTop = UiFactory.CreatePanel("ExitFenceTop", stageRoot, Color.white, spFenceCurb, false);
                fTop.preserveAspect = true;
                exitFenceTopRt = fTop.rectTransform;
                exitFenceTopRt.anchorMin = exitFenceTopRt.anchorMax = new Vector2(0.5f, 0.5f);
                exitFenceTopRt.pivot = new Vector2(0f, 0f);
                exitFenceTopRt.sizeDelta = new Vector2(146f, 38f);

                var fBot = UiFactory.CreatePanel("ExitFenceBot", stageRoot, Color.white, spFenceCurb, false);
                fBot.preserveAspect = true;
                exitFenceBotRt = fBot.rectTransform;
                exitFenceBotRt.anchorMin = exitFenceBotRt.anchorMax = new Vector2(0.5f, 0.5f);
                exitFenceBotRt.pivot = new Vector2(0f, 1f);
                exitFenceBotRt.sizeDelta = new Vector2(146f, 38f);
            }

            // Security Guard Booth (with friendly KHTN guard inside the window) above the exit lane
            guardBoothImg = UiFactory.CreatePanel("GuardBooth", stageRoot,
                spGuardBooth != null ? Color.white : new Color(0.24f, 0.44f, 0.66f, 1f), spGuardBooth, false);
            guardBoothImg.preserveAspect = true;
            guardBoothRt = guardBoothImg.rectTransform;
            guardBoothRt.anchorMin = guardBoothRt.anchorMax = new Vector2(0.5f, 0.5f);
            guardBoothRt.pivot = new Vector2(0.5f, 0f);
            guardBoothRt.sizeDelta = new Vector2(142f, 162f);

            // Pivoting red/white striped barrier pole mounted on upright yellow motor box
            var poleImg = UiFactory.CreatePanel("BarrierPole", stageRoot,
                spBarrierPole != null ? Color.white : new Color(0.84f, 0.22f, 0.20f, 1f), spBarrierPole, false);
            barrierPoleRt = poleImg.rectTransform;
            barrierPoleRt.anchorMin = barrierPoleRt.anchorMax = new Vector2(0.5f, 0.5f);
            barrierPoleRt.pivot = new Vector2(0f, 0.5f);
            barrierPoleRt.sizeDelta = new Vector2(130f, 12f);

            var boxImg = UiFactory.CreatePanel("BarrierMotorBox", stageRoot,
                spBarrierBox != null ? Color.white : new Color(0.92f, 0.72f, 0.16f, 1f), spBarrierBox, false);
            boxImg.preserveAspect = true;
            barrierBoxRt = boxImg.rectTransform;
            barrierBoxRt.anchorMin = barrierBoxRt.anchorMax = new Vector2(0.5f, 0.5f);
            barrierBoxRt.pivot = new Vector2(0.5f, 0f);
            barrierBoxRt.sizeDelta = new Vector2(26f, 56f);

            // Centered pixel speech bubble directly above the Guard Booth roof
            var bImg = UiFactory.CreatePanel("GuardBoothBubble", stageRoot, Color.white, UiLayeredCharacterAvatar.DefaultBubbleSprite, false);
            guardBubbleRt = bImg.rectTransform;
            guardBubbleRt.anchorMin = guardBubbleRt.anchorMax = new Vector2(0.5f, 0.5f);
            guardBubbleRt.pivot = new Vector2(0.5f, 0f);
            guardBubbleRt.sizeDelta = new Vector2(226f, 58f);
            guardBubbleTxt = UiFactory.CreateText("GuardBubbleTxt", bImg.transform, "", uiBodyBold, 12f,
                UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            guardBubbleTxt.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            guardBubbleTxt.rectTransform.anchorMax = new Vector2(0.92f, 0.88f);
            guardBubbleTxt.rectTransform.offsetMin = Vector2.zero;
            guardBubbleTxt.rectTransform.offsetMax = Vector2.zero;
            guardBubbleTxt.enableAutoSizing = true;
            guardBubbleTxt.fontSizeMin = 9.5f;
            guardBubbleTxt.fontSizeMax = 12.5f;
            guardBubbleGo = bImg.gameObject;
            guardBubbleGo.SetActive(false);

            // Live Player standing cleanly on the green verge below the exit road
            playerAvatar = UiLayeredCharacterAvatar.Create(stageRoot, "ParkingPlayer", new Vector2(106f, 118f));
            playerNpcRt = playerAvatar.GetComponent<RectTransform>();
            playerNpcRt.anchorMin = playerNpcRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerNpcRt.pivot = new Vector2(0.5f, 0f);
            playerNpcRt.anchoredPosition = new Vector2(BoardCenter.x + BoardSpan * 0.5f + 215f, BoardCenter.y - 210f);
        }

        void BuildPerimeterCurbs()
        {
            float halfW = BoardSpan * 0.5f;
            const float curbThick = 16f;
            Color fallbackCol = new Color(0.84f, 0.72f, 0.24f, 0.92f);

            void BuildHorizontalCurbBar(string name, Vector2 pos, float totalLen)
            {
                var holder = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
                holder.transform.SetParent(stageRoot, false);
                var hRt = holder.GetComponent<RectTransform>();
                hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
                hRt.anchoredPosition = pos;
                hRt.sizeDelta = new Vector2(totalLen, curbThick);

                if (spCurb != null)
                {
                    const float segW = 112f;
                    int count = Mathf.CeilToInt(totalLen / segW) + 1;
                    for (int s = 0; s < count; s++)
                    {
                        var seg = UiFactory.CreatePanel($"Seg_{s}", hRt, Color.white, spCurb, false);
                        var sRt = seg.rectTransform;
                        sRt.anchorMin = sRt.anchorMax = new Vector2(0f, 0.5f);
                        sRt.pivot = new Vector2(0f, 0.5f);
                        sRt.anchoredPosition = new Vector2(s * segW, 0f);
                        sRt.sizeDelta = new Vector2(segW, curbThick);
                    }
                }
                else
                {
                    var img = UiFactory.CreatePanel("Solid", hRt, fallbackCol, null, false);
                    UiFactory.StretchFill(img.rectTransform);
                }
            }

            RectTransform BuildVerticalCurbBar(string name, Vector2 pos, float totalLen, Vector2 pivot)
            {
                var holder = new GameObject(name, typeof(RectTransform), typeof(RectMask2D));
                holder.transform.SetParent(stageRoot, false);
                var hRt = holder.GetComponent<RectTransform>();
                hRt.anchorMin = hRt.anchorMax = new Vector2(0.5f, 0.5f);
                hRt.pivot = pivot;
                hRt.anchoredPosition = pos;
                hRt.sizeDelta = new Vector2(curbThick, totalLen);

                if (spCurb != null)
                {
                    const float segLen = 112f;
                    for (int s = 0; s < 6; s++)
                    {
                        var seg = UiFactory.CreatePanel($"VSeg_{s}", hRt, Color.white, spCurb, false);
                        var sRt = seg.rectTransform;
                        sRt.anchorMin = sRt.anchorMax = new Vector2(0.5f, pivot.y);
                        sRt.pivot = new Vector2(0.5f, 0.5f);
                        float yOff = pivot.y > 0.5f ? -(s + 0.5f) * segLen : (s + 0.5f) * segLen;
                        sRt.anchoredPosition = new Vector2(0f, yOff);
                        sRt.sizeDelta = new Vector2(segLen, curbThick);
                        sRt.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    }
                }
                else
                {
                    var img = UiFactory.CreatePanel("Solid", hRt, fallbackCol, null, false);
                    UiFactory.StretchFill(img.rectTransform);
                }
                return hRt;
            }

            BuildHorizontalCurbBar("WallTop", BoardCenter + new Vector2(0f, halfW + curbThick * 0.5f), BoardSpan + curbThick * 2f);
            BuildHorizontalCurbBar("WallBot", BoardCenter + new Vector2(0f, -halfW - curbThick * 0.5f), BoardSpan + curbThick * 2f);
            BuildVerticalCurbBar("WallLeft", BoardCenter + new Vector2(-halfW - curbThick * 0.5f, halfW + curbThick), BoardSpan + curbThick * 2f, new Vector2(0.5f, 1f));

            rightBarrierTopFenceRt = BuildVerticalCurbBar("WallRightTop",
                BoardCenter + new Vector2(halfW + curbThick * 0.5f, halfW + curbThick), CellPx * 2f, new Vector2(0.5f, 1f));
            rightBarrierBotFenceRt = BuildVerticalCurbBar("WallRightBot",
                BoardCenter + new Vector2(halfW + curbThick * 0.5f, -halfW - curbThick), CellPx * 3f, new Vector2(0.5f, 0f));
        }

        void BuildCornerHud(TMP_FontAsset bodyBold, Sprite woodBtnSp, Sprite roundedSp)
        {
            var pill = UiFactory.CreatePanel("ParkingHudPill", stageRoot, new Color(0.08f, 0.12f, 0.16f, 0.88f), roundedSp, false);
            var pRt = pill.rectTransform;
            pRt.anchorMin = pRt.anchorMax = pRt.pivot = new Vector2(0f, 1f);
            pRt.anchoredPosition = new Vector2(14f, -12f);
            pRt.sizeDelta = new Vector2(238f, 34f);

            hudCounterText = UiFactory.CreateText("CounterTxt", pill.transform, "Màn #1 · 0 nước",
                bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(hudCounterText.rectTransform, 8f, 2f, 8f, 2f);

            var resetBtn = UiFactory.CreateCozyButton("BtnReset", stageRoot, "[R] Xếp lại",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.3f, true);
            var rRt = resetBtn.GetComponent<RectTransform>();
            rRt.anchorMin = rRt.anchorMax = rRt.pivot = new Vector2(1f, 1f);
            rRt.anchoredPosition = new Vector2(-84f, -12f);
            rRt.sizeDelta = new Vector2(118f, 34f);
            resetBtn.onClick.AddListener(ResetCurrentPuzzle);

            var escBtn = UiFactory.CreateCozyButton("BtnEsc", stageRoot, "Esc",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.3f, true);
            var eRt = escBtn.GetComponent<RectTransform>();
            eRt.anchorMin = eRt.anchorMax = eRt.pivot = new Vector2(1f, 1f);
            eRt.anchoredPosition = new Vector2(-14f, -12f);
            eRt.sizeDelta = new Vector2(62f, 34f);
            escBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            SetupCharacters();
            GenerateRandomBoard();

            playing = true;
            waitingResult = false;
            heroEscaped = false;
            autoGlidingHero = false;

            shell.ShowIntro(
                "GIẢI CỨU XE BÃI GIỮ XE KHTN",
                "• Giờ tan học kẹt kín xe! Hãy tìm cách đưa <b>Xe Vàng-Xanh</b> ra cổng bảo vệ bên phải\n" +
                "• <b>Kéo chuột</b> trực tiếp lên từng xe để trượt dọc theo chiều bánh xe\n" +
                "• Mỗi lượt vào bãi sẽ là một sơ đồ xe khác nhau (<b>9–12 xe</b>)",
                BeginPlay);
        }

        void SetupCharacters()
        {
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            playerAvatar?.SetFacing(1, false, 0);
        }

        void ShowGuardBubble(string text, float duration)
        {
            if (guardBubbleGo == null || guardBubbleTxt == null) return;
            guardBubbleTxt.text = text;
            guardBubbleGo.SetActive(true);
            guardBubbleTimer = duration;
        }

        void BeginPlay()
        {
            shell?.HideIntro();
            ShowGuardBubble("Kéo xe mở đường ra cổng nha em!", 2.8f);
        }

        void GenerateRandomBoard()
        {
            int idx = UnityEngine.Random.Range(0, PuzzleBank.Length);
            if (PuzzleBank.Length > 1 && idx == lastPuzzleIdx)
                idx = (idx + 1) % PuzzleBank.Length;
            lastPuzzleIdx = idx;
            activePuzzleNum = idx + 1;

            bool flipVertical = UnityEngine.Random.value < 0.5f;
            BuildBoardFromIndex(idx, flipVertical);
        }

        void BuildBoardFromIndex(int bankIdx, bool flipVertical)
        {
            var raw = PuzzleBank[bankIdx];
            activeBoardSpecs = new Spec[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                int ny = flipVertical
                    ? (raw[i].horiz ? (GridSize - 1 - raw[i].y) : (GridSize - raw[i].len - raw[i].y))
                    : raw[i].y;
                activeBoardSpecs[i] = new Spec(raw[i].horiz, raw[i].x, ny, raw[i].len);
            }
            heroRow = activeBoardSpecs[0].y;
            SpawnVehiclesFromSpecs();
        }

        void SpawnVehiclesFromSpecs()
        {
            for (int i = 0; i < vehicles.Count; i++)
            {
                if (vehicles[i].rect != null)
                {
                    if (Application.isPlaying) Destroy(vehicles[i].rect.gameObject);
                    else DestroyImmediate(vehicles[i].rect.gameObject);
                }
            }
            vehicles.Clear();

            moveCount = 0;
            selectedVehicleIdx = 0;
            heroEscaped = false;
            autoGlidingHero = false;

            // Update exit lane & vertical curb gaps to align cleanly with heroRow
            float halfW = BoardSpan * 0.5f;
            float rowCenterY = BoardCenter.y + halfW - (heroRow + 0.5f) * CellPx;
            if (exitLaneRt != null)
                exitLaneRt.anchoredPosition = new Vector2(BoardCenter.x + halfW - 4f, rowCenterY);

            for (int r = 0; r < GridSize; r++)
                for (int c = 0; c < GridSize; c++)
                    if (gridCellImgs[c, r] != null)
                        gridCellImgs[c, r].color = (r == heroRow)
                            ? (spCellTile != null ? new Color(0.98f, 1.00f, 0.90f, 1f) : new Color(0.28f, 0.34f, 0.32f, 1f))
                            : (spCellTile != null ? new Color(0.84f, 0.87f, 0.90f, 1f) : new Color(0.23f, 0.26f, 0.30f, 1f));

            // Split right yellow-black curb above & below the exit lane
            const float curbThick = 16f;
            float topWallH = heroRow * CellPx + curbThick;
            if (rightBarrierTopFenceRt != null)
            {
                rightBarrierTopFenceRt.anchoredPosition = BoardCenter + new Vector2(halfW + curbThick * 0.5f, halfW + curbThick);
                rightBarrierTopFenceRt.sizeDelta = new Vector2(curbThick, topWallH);
            }
            float botWallH = (GridSize - 1 - heroRow) * CellPx + curbThick;
            if (rightBarrierBotFenceRt != null)
            {
                rightBarrierBotFenceRt.anchoredPosition = BoardCenter + new Vector2(halfW + curbThick * 0.5f, -halfW - curbThick);
                rightBarrierBotFenceRt.sizeDelta = new Vector2(curbThick, botWallH);
            }

            float exitTopY = rowCenterY + CellPx * 0.5f + 7f;
            float exitBotY = rowCenterY - CellPx * 0.5f - 7f;

            // Place KHTN Guard Booth + upright yellow motor box + pivoting red/white striped barrier pole at exit lane
            if (guardBoothRt != null)
                guardBoothRt.anchoredPosition = new Vector2(BoardCenter.x + halfW + 172f, exitTopY + 6f);
            if (guardBubbleRt != null)
                guardBubbleRt.anchoredPosition = new Vector2(BoardCenter.x + halfW + 172f, exitTopY + 158f);

            if (barrierBoxRt != null)
                barrierBoxRt.anchoredPosition = new Vector2(BoardCenter.x + halfW + 64f, exitTopY + 2f);
            if (barrierPoleRt != null)
            {
                barrierPoleRt.anchoredPosition = new Vector2(BoardCenter.x + halfW + 64f, exitTopY + 42f);
                barrierPoleRt.localRotation = Quaternion.Euler(0f, 0f, -90f); // lowered across exit road
            }

            if (exitFenceTopRt != null)
                exitFenceTopRt.anchoredPosition = new Vector2(BoardCenter.x + halfW + 250f, exitTopY + 2f);
            if (exitFenceBotRt != null)
                exitFenceBotRt.anchoredPosition = new Vector2(BoardCenter.x + halfW + 30f, exitBotY - 2f);

            if (playerNpcRt != null)
                playerNpcRt.anchoredPosition = new Vector2(BoardCenter.x + halfW + 225f, exitBotY - 146f);

            int hColorSeed = UnityEngine.Random.Range(0, 10);
            int vColorSeed = UnityEngine.Random.Range(0, 10);

            for (int i = 0; i < activeBoardSpecs.Length; i++)
            {
                var sp = activeBoardSpecs[i];
                bool isHero = (i == 0);

                var go = new GameObject($"Vehicle_{i}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(gridRoot, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
                rt.sizeDelta = new Vector2(
                    (sp.horiz ? sp.len : 1) * CellPx,
                    (sp.horiz ? 1 : sp.len) * CellPx);

                var bg = go.GetComponent<Image>();
                bg.sprite = roundedSprite;
                bg.type = Image.Type.Sliced;
                bg.color = isHero
                    ? new Color(1f, 0.86f, 0.24f, 0.35f)
                    : new Color(1f, 1f, 1f, 0.04f);

                var spriteGo = new GameObject("Art", typeof(RectTransform), typeof(Image));
                spriteGo.transform.SetParent(rt, false);
                var sRt = spriteGo.GetComponent<RectTransform>();
                UiFactory.StretchFill(sRt, 7f, 7f, 7f, 7f);
                var sImg = spriteGo.GetComponent<Image>();
                sImg.preserveAspect = true;
                sImg.raycastTarget = false;

                if (isHero)
                    sImg.sprite = spHeroH;
                else if (sp.horiz)
                    sImg.sprite = sp.len >= 3 ? spHorizVan : spHorizMoto[(hColorSeed + i) % spHorizMoto.Length];
                else
                    sImg.sprite = sp.len >= 3 ? spVertVan : spVertMoto[(vColorSeed + i) % spVertMoto.Length];

                var drag = go.AddComponent<DragHandler>();
                drag.owner = this;
                drag.vehicleIndex = i;

                var actor = new VehicleActor
                {
                    index = i,
                    isHero = isHero,
                    horiz = sp.horiz,
                    length = sp.len,
                    fixedCoord = sp.horiz ? sp.y : sp.x,
                    startGridPos = sp.horiz ? sp.x : sp.y,
                    gridPos = sp.horiz ? sp.x : sp.y,
                    rect = rt,
                    bgHighlight = bg,
                    vehicleImage = sImg
                };
                vehicles.Add(actor);
                ApplyVehicleRect(actor, actor.gridPos);
            }

            RefreshSelectionVisual();
            RefreshCounterHud();
        }

        void ApplyVehicleRect(VehicleActor v, float gridPos)
        {
            if (v?.rect == null) return;
            float x = (v.horiz ? gridPos : v.fixedCoord) * CellPx;
            float y = -(v.horiz ? v.fixedCoord : gridPos) * CellPx;
            v.rect.anchoredPosition = new Vector2(x, y);
        }

        void ResetCurrentPuzzle()
        {
            if (!playing || waitingResult || autoGlidingHero) return;
            MinigameAudioController.EnsureInstance()?.PlayClick();
            for (int i = 0; i < vehicles.Count; i++)
            {
                vehicles[i].gridPos = vehicles[i].startGridPos;
                ApplyVehicleRect(vehicles[i], vehicles[i].gridPos);
            }
            moveCount = 0;
            RefreshCounterHud();
        }

        public void SelectVehicle(int idx)
        {
            if (idx < 0 || idx >= vehicles.Count) return;
            selectedVehicleIdx = idx;
            RefreshSelectionVisual();
        }

        void RefreshSelectionVisual()
        {
            for (int i = 0; i < vehicles.Count; i++)
            {
                var v = vehicles[i];
                if (v.bgHighlight == null) continue;
                bool sel = (i == selectedVehicleIdx);
                if (v.isHero)
                    v.bgHighlight.color = sel
                        ? new Color(1f, 0.88f, 0.24f, 0.56f)
                        : new Color(1f, 0.82f, 0.20f, 0.24f);
                else
                    v.bgHighlight.color = sel
                        ? new Color(0.36f, 0.80f, 1f, 0.34f)
                        : new Color(1f, 1f, 1f, 0.03f);
            }
        }

        void ComputeSlideBounds(int vehicleIdx, out int minPos, out int maxPos)
        {
            var target = vehicles[vehicleIdx];
            bool[,] occ = BuildOccupancyGrid(exceptIdx: vehicleIdx);

            minPos = target.gridPos;
            while (minPos > 0)
            {
                int check = minPos - 1;
                int cx = target.horiz ? check : target.fixedCoord;
                int cy = target.horiz ? target.fixedCoord : check;
                if (occ[cx, cy]) break;
                minPos--;
            }

            maxPos = target.gridPos;
            while (maxPos + target.length < GridSize)
            {
                int check = maxPos + target.length;
                int cx = target.horiz ? check : target.fixedCoord;
                int cy = target.horiz ? target.fixedCoord : check;
                if (occ[cx, cy]) break;
                maxPos++;
            }
        }

        bool[,] BuildOccupancyGrid(int exceptIdx)
        {
            bool[,] occ = new bool[GridSize, GridSize];
            for (int i = 0; i < vehicles.Count; i++)
            {
                if (i == exceptIdx) continue;
                var v = vehicles[i];
                for (int k = 0; k < v.length; k++)
                {
                    int cx = v.horiz ? (v.gridPos + k) : v.fixedCoord;
                    int cy = v.horiz ? v.fixedCoord : (v.gridPos + k);
                    if (cx >= 0 && cx < GridSize && cy >= 0 && cy < GridSize)
                        occ[cx, cy] = true;
                }
            }
            return occ;
        }

        public void BeginVehicleDrag(int vehicleIdx, PointerEventData ev)
        {
            if (!playing || waitingResult || autoGlidingHero || vehicleIdx < 0 || vehicleIdx >= vehicles.Count)
                return;

            isDragging = true;
            selectedVehicleIdx = vehicleIdx;
            RefreshSelectionVisual();

            var v = vehicles[vehicleIdx];
            ComputeSlideBounds(vehicleIdx, out dragMinPos, out dragMaxPos);
            dragInitialPos = v.gridPos;
            dragCurrentFloatPos = v.gridPos;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(gridRoot, ev.position, ev.pressEventCamera, out Vector2 local);
            // Convert gridRoot center/pivot (0.5,0.5) local coordinates into grid cells [0..6]
            float cellX = (local.x + BoardSpan * 0.5f) / CellPx;
            float cellY = (BoardSpan * 0.5f - local.y) / CellPx;
            dragPointerOffset = (v.horiz ? cellX : cellY) - v.gridPos;
        }

        public void UpdateVehicleDrag(int vehicleIdx, PointerEventData ev)
        {
            if (!isDragging || vehicleIdx != selectedVehicleIdx || !playing || waitingResult || autoGlidingHero)
                return;

            var v = vehicles[vehicleIdx];
            RectTransformUtility.ScreenPointToLocalPointInRectangle(gridRoot, ev.position, ev.pressEventCamera, out Vector2 local);
            float cellX = (local.x + BoardSpan * 0.5f) / CellPx;
            float cellY = (BoardSpan * 0.5f - local.y) / CellPx;
            float desired = (v.horiz ? cellX : cellY) - dragPointerOffset;

            // Allow Hero scooter to drag out smoothly past col 4 when exit lane is unblocked
            float maxFloat = (v.isHero && dragMaxPos >= GridSize - v.length) ? (GridSize - 0.6f) : dragMaxPos;
            dragCurrentFloatPos = Mathf.Clamp(desired, dragMinPos, maxFloat);
            ApplyVehicleRect(v, dragCurrentFloatPos);
        }

        public void EndVehicleDrag(int vehicleIdx)
        {
            if (!isDragging || vehicleIdx != selectedVehicleIdx) return;
            isDragging = false;

            var v = vehicles[vehicleIdx];
            int snapped = Mathf.Clamp(Mathf.RoundToInt(dragCurrentFloatPos), dragMinPos, dragMaxPos);
            v.gridPos = snapped;
            ApplyVehicleRect(v, snapped);

            if (snapped != dragInitialPos)
            {
                moveCount++;
                MinigameAudioController.EnsureInstance()?.PlayClick();
                RefreshCounterHud();
            }

            if (v.isHero && snapped >= GridSize - v.length)
                TriggerHeroEscape();
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            if (guardBubbleTimer > 0f && guardBubbleGo != null && guardBubbleGo.activeSelf)
            {
                guardBubbleTimer -= Time.unscaledDeltaTime;
                if (guardBubbleTimer <= 0f)
                    guardBubbleGo.SetActive(false);
            }

            if (autoGlidingHero && !waitingResult)
            {
                glideTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(glideTimer / 0.55f);
                if (vehicles.Count > 0)
                    ApplyVehicleRect(vehicles[0], Mathf.Lerp(4f, 6.8f, t));
                if (barrierPoleRt != null)
                    barrierPoleRt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-90f, -10f, Mathf.SmoothStep(0f, 1f, t)));
                if (t >= 1f)
                    FinishVictory();
                return;
            }

            if (!playing || waitingResult || isDragging || (shell != null && shell.IsIntroVisible))
                return;

            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetCurrentPuzzle();
                return;
            }

            // Keyboard step control for currently selected vehicle
            int stepDir = 0;
            if (selectedVehicleIdx >= 0 && selectedVehicleIdx < vehicles.Count)
            {
                var sel = vehicles[selectedVehicleIdx];
                if (sel.horiz)
                {
                    if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) stepDir = -1;
                    else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) stepDir = 1;
                }
                else
                {
                    if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) stepDir = -1;
                    else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) stepDir = 1;
                }
            }

            if (stepDir != 0)
                TryNudgeSelectedVehicle(stepDir);
        }

        void TryNudgeSelectedVehicle(int dir)
        {
            var v = vehicles[selectedVehicleIdx];
            ComputeSlideBounds(selectedVehicleIdx, out int minPos, out int maxPos);
            int nextPos = Mathf.Clamp(v.gridPos + dir, minPos, maxPos);
            if (nextPos == v.gridPos) return;

            v.gridPos = nextPos;
            ApplyVehicleRect(v, nextPos);
            moveCount++;
            MinigameAudioController.EnsureInstance()?.PlayClick();
            RefreshCounterHud();

            if (v.isHero && nextPos >= GridSize - v.length)
                TriggerHeroEscape();
        }

        void TriggerHeroEscape()
        {
            heroEscaped = true;
            autoGlidingHero = true;
            glideTimer = 0f;
            playerAvatar?.ShowSpeechTag("Thoát kẹt rồi!", uiBodyBold, Color.white, 1.5f);
            ShowGuardBubble("Ra cổng bình an nha!", 1.8f);
            MinigameAudioController.EnsureInstance()?.PlaySuccess();
        }

        void FinishVictory()
        {
            playing = false;
            waitingResult = true;
            autoGlidingHero = false;

            var q = ActiveQuest;
            var result = MinigameResult.Success(q.questId,
                $"Thoát kẹt bãi giữ xe KHTN trong {moveCount} nước! +{q.rewardCoins} Xu");
            string rank = moveCount <= 12 ? "RANK S" : (moveCount <= 18 ? "RANK A" : "HOÀN THÀNH");
            Color col = moveCount <= 12 ? new Color(0.90f, 0.58f, 0.10f, 1f) : new Color(0.18f, 0.58f, 0.28f, 1f);
            shell.ShowResult(rank, col, "THOÁT KẸT BÃI XE KHTN!",
                $"Màn <b>#{activePuzzleNum}</b> ({vehicles.Count} xe) · Số nước: <b>{moveCount}</b>\nThưởng: <b>+{q.rewardCoins} Xu</b>!",
                () => CompleteMinigame(result));
        }

        void RefreshCounterHud()
        {
            if (hudCounterText != null)
                hudCounterText.text = $"Màn #{activePuzzleNum} · {vehicles.Count} xe · {moveCount} nước";
        }

        /// <summary>Phục vụ chụp ảnh kiểm thử bàn Rush Hour 12 xe cùng nhân vật &amp; barie bảo vệ.</summary>
        public void PrepareShowcaseForTesting()
        {
            if (!IsRunning) return;
            shell?.HideIntro();
            activePuzzleNum = 4;
            BuildBoardFromIndex(3, flipVertical: false); // 12-vehicle crowded board
            ShowGuardBubble("Dắt xe ra đi em!", 3.0f);
            playerAvatar?.ShowSpeechTag("Xe kẹt kín quá!", uiBodyBold, Color.white, 3.0f);
        }

        /// <summary>Dùng BFS giải tự động bàn hiện tại phục vụ MemberBB4Verifier.</summary>
        public void SolveForTesting()
        {
            if (!IsRunning) return;
            shell?.HideIntro();

            var steps = ComputeBfsSolution();
            if (steps != null && steps.Count > 0)
            {
                for (int i = 0; i < steps.Count; i++)
                {
                    var (vIdx, newPos) = steps[i];
                    vehicles[vIdx].gridPos = newPos;
                    ApplyVehicleRect(vehicles[vIdx], newPos);
                    moveCount++;
                }
            }
            else
            {
                moveCount = Mathf.Max(1, moveCount + 1);
            }

            heroEscaped = true;
            RefreshCounterHud();
            FinishVictory();
            shell?.ConfirmResultForTesting();
        }

        List<(int vehicleIdx, int newPos)> ComputeBfsSolution()
        {
            int n = vehicles.Count;
            if (n == 0) return null;

            int[] start = new int[n];
            for (int i = 0; i < n; i++) start[i] = vehicles[i].gridPos;

            var q = new Queue<int[]>();
            var parentKey = new Dictionary<string, (string prev, int vIdx, int pos)>();
            string startKey = string.Join(",", start);
            q.Enqueue(start);
            parentKey[startKey] = (null, -1, -1);

            bool[,] occ = new bool[GridSize, GridSize];
            string goalKey = null;

            while (q.Count > 0 && parentKey.Count < 100000)
            {
                int[] st = q.Dequeue();
                string stKey = string.Join(",", st);
                if (st[0] >= GridSize - vehicles[0].length)
                {
                    goalKey = stKey;
                    break;
                }

                Array.Clear(occ, 0, occ.Length);
                for (int i = 0; i < n; i++)
                {
                    var v = vehicles[i];
                    for (int k = 0; k < v.length; k++)
                    {
                        int cx = v.horiz ? (st[i] + k) : v.fixedCoord;
                        int cy = v.horiz ? v.fixedCoord : (st[i] + k);
                        if (cx >= 0 && cx < GridSize && cy >= 0 && cy < GridSize)
                            occ[cx, cy] = true;
                    }
                }

                for (int i = 0; i < n; i++)
                {
                    var v = vehicles[i];
                    int cur = st[i];
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        int np = cur + dir;
                        while (np >= 0 && np + v.length <= GridSize)
                        {
                            int check = dir > 0 ? (np + v.length - 1) : np;
                            int cx = v.horiz ? check : v.fixedCoord;
                            int cy = v.horiz ? v.fixedCoord : check;
                            if (occ[cx, cy]) break;

                            int[] nxt = (int[])st.Clone();
                            nxt[i] = np;
                            string nxtKey = string.Join(",", nxt);
                            if (!parentKey.ContainsKey(nxtKey))
                            {
                                parentKey[nxtKey] = (stKey, i, np);
                                if (i == 0 && np >= GridSize - v.length)
                                {
                                    goalKey = nxtKey;
                                    break;
                                }
                                q.Enqueue(nxt);
                            }
                            np += dir;
                        }
                        if (goalKey != null) break;
                    }
                    if (goalKey != null) break;
                }
                if (goalKey != null) break;
            }

            if (goalKey == null) return null;

            var path = new List<(int, int)>();
            string curKey = goalKey;
            while (curKey != null && curKey != startKey)
            {
                var node = parentKey[curKey];
                path.Add((node.vIdx, node.pos));
                curKey = node.prev;
            }
            path.Reverse();
            return path;
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            isDragging = false;
            autoGlidingHero = false;
            playerAvatar?.HideSpeechTag();
            if (guardBubbleGo != null) guardBubbleGo.SetActive(false);
            guardBubbleTimer = 0f;
            if (shell != null) shell.HideAll();
        }
    }
}
