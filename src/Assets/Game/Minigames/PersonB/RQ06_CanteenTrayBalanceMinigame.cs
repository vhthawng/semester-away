using System.Collections.Generic;
using HocKyDauTien.Game.Character;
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
    /// RQ-06: Bưng món Căn-tin (Full-bleed 32-bit Modular Canteen + Layered Dish Assembly).
    /// Press [E] at the service counter to assemble 5 randomized canteen dishes layer-by-layer,
    /// carry compact handheld trays around tables while dodging 3 students, and press [E] at the
    /// marked customer's table to deliver within 95 seconds.
    /// </summary>
    public sealed class RQ06_CanteenTrayBalanceMinigame : MinigameBase
    {
        const float DurationSeconds = 95f;
        const float PlayerSpeed = 310f;
        const float PlayerRadius = 24f;
        const float HitRadius = 50f;
        const float PickupRadius = 114f;
        const float DeliverRadius = 128f;
        const int RequiredDeliveries = 5;
        const int MaxHits = 3;

        enum BaseDishKind { Com, Pho, BunBo }

        enum IngredientKind
        {
            Suon = 0,
            Trung = 1,
            DoChua = 2,
            Canh = 3,
            ThitBo = 4,
            BanhPho = 5,
            HanhNgo = 6,
            Quay = 7
        }

        struct IngredientSpec
        {
            public IngredientKind kind;
            public string label;
            public string resPath;
            public Vector2 comOffset;
            public Vector2 comSize;
            public Vector2 bowlOffset;
            public Vector2 bowlSize;
        }

        struct CanteenRecipe
        {
            public string dishName;
            public BaseDishKind baseKind;
            public IngredientKind[] required;
        }

        sealed class TableSlot
        {
            public int index;
            public Vector2 pos;
            public Rect solidBox;
            public RectTransform yGroup;
            public RectTransform chairRt;
            public Image tableImg;
            public Image highlightRing;
            public RectTransform targetMarkerRt;
            public Image targetMarkerIcon;
            public UiLayeredCharacterAvatar customerAvatar;
            public Image servedDishImg;
        }

        sealed class MovingNpc
        {
            public UiLayeredCharacterAvatar avatar;
            public RectTransform rt;
            public Vector2 pointA;
            public Vector2 pointB;
            public Vector2 pos;
            public float speed;
            public bool toB;
        }

        static readonly IngredientSpec[] IngredientSpecs =
        {
            new IngredientSpec { kind = IngredientKind.Suon,    label = "Sườn nướng",  resPath = "Minigames/Canteen/ing-suon",    comOffset = new Vector2(-50f, 28f),  comSize = new Vector2(52f, 44f), bowlOffset = new Vector2(-58f, 22f), bowlSize = new Vector2(54f, 42f) },
            new IngredientSpec { kind = IngredientKind.Trung,   label = "Trứng ốp la", resPath = "Minigames/Canteen/ing-trung",   comOffset = new Vector2(0f, 28f),    comSize = new Vector2(50f, 42f), bowlOffset = new Vector2(46f, 28f),  bowlSize = new Vector2(50f, 38f) },
            new IngredientSpec { kind = IngredientKind.DoChua,  label = "Đồ chua",     resPath = "Minigames/Canteen/ing-dochua",  comOffset = new Vector2(50f, 28f),   comSize = new Vector2(50f, 42f), bowlOffset = new Vector2(64f, -20f), bowlSize = new Vector2(50f, 38f) },
            new IngredientSpec { kind = IngredientKind.Canh,    label = "Canh rau",    resPath = "Minigames/Canteen/ing-canh",    comOffset = new Vector2(110f, 12f),  comSize = new Vector2(62f, 52f), bowlOffset = new Vector2(-110f, 8f), bowlSize = new Vector2(60f, 50f) },
            new IngredientSpec { kind = IngredientKind.ThitBo,  label = "Thịt bò tái", resPath = "Minigames/Canteen/ing-thitbo",  comOffset = new Vector2(-38f, -14f), comSize = new Vector2(58f, 40f), bowlOffset = new Vector2(-12f, 24f), bowlSize = new Vector2(78f, 56f) },
            new IngredientSpec { kind = IngredientKind.BanhPho, label = "Bánh phở/Bún",resPath = "Minigames/Canteen/ing-banhpho", comOffset = new Vector2(0f, -14f),   comSize = new Vector2(60f, 42f), bowlOffset = new Vector2(0f, 14f),   bowlSize = new Vector2(98f, 72f) },
            new IngredientSpec { kind = IngredientKind.HanhNgo, label = "Hành ngò",    resPath = "Minigames/Canteen/ing-hanhngo", comOffset = new Vector2(40f, -14f),  comSize = new Vector2(50f, 36f), bowlOffset = new Vector2(18f, 14f),  bowlSize = new Vector2(68f, 50f) },
            new IngredientSpec { kind = IngredientKind.Quay,    label = "Quẩy & Chanh",resPath = "Minigames/Canteen/ing-quay",    comOffset = new Vector2(-110f, -4f), comSize = new Vector2(64f, 50f), bowlOffset = new Vector2(102f, -26f), bowlSize = new Vector2(82f, 68f) },
        };

        static readonly CanteenRecipe[] Recipes =
        {
            new CanteenRecipe
            {
                dishName = "Cơm sườn trứng canh",
                baseKind = BaseDishKind.Com,
                required = new[] { IngredientKind.Suon, IngredientKind.Trung, IngredientKind.DoChua, IngredientKind.Canh }
            },
            new CanteenRecipe
            {
                dishName = "Cơm sườn đồ chua",
                baseKind = BaseDishKind.Com,
                required = new[] { IngredientKind.Suon, IngredientKind.DoChua }
            },
            new CanteenRecipe
            {
                dishName = "Cơm trứng ốp la canh rau",
                baseKind = BaseDishKind.Com,
                required = new[] { IngredientKind.Trung, IngredientKind.DoChua, IngredientKind.Canh }
            },
            new CanteenRecipe
            {
                dishName = "Phở bò tái quẩy",
                baseKind = BaseDishKind.Pho,
                required = new[] { IngredientKind.BanhPho, IngredientKind.ThitBo, IngredientKind.HanhNgo, IngredientKind.Quay }
            },
            new CanteenRecipe
            {
                dishName = "Phở bò (không hành)",
                baseKind = BaseDishKind.Pho,
                required = new[] { IngredientKind.BanhPho, IngredientKind.ThitBo }
            },
            new CanteenRecipe
            {
                dishName = "Bún bò Huế đầy đủ",
                baseKind = BaseDishKind.BunBo,
                required = new[] { IngredientKind.BanhPho, IngredientKind.ThitBo, IngredientKind.HanhNgo, IngredientKind.Quay }
            },
            new CanteenRecipe
            {
                dishName = "Bún bò chanh ớt (không hành)",
                baseKind = BaseDishKind.BunBo,
                required = new[] { IngredientKind.BanhPho, IngredientKind.ThitBo, IngredientKind.Quay }
            }
        };

        MinigameStageShell shell;
        CharacterAppearanceCatalog appearanceCatalog;
        TMP_FontAsset uiDisplayBold;
        TMP_FontAsset uiBodyBold;
        Sprite slotNormalSp;
        Sprite slotSelectedSp;

        // Modular sprites & textures
        Texture2D floorTex;
        Texture2D wallTex;
        Sprite counterSp;
        Sprite tableSp;
        Sprite chairSp;
        Sprite menuBoardSp;
        Sprite plantSp;
        Sprite[] dishBaseSprites = new Sprite[3];
        Sprite[] heldDishSprites = new Sprite[3];
        Sprite[] ingredientSprites = new Sprite[8];

        // Room actors & Y-sorted layer
        RectTransform actorsLayer;
        RectTransform counterRt;
        RectTransform cookRt;
        UiLayeredCharacterAvatar cookAvatar;
        UiLayeredCharacterAvatar playerAvatar;
        RectTransform playerRt;
        Image counterHighlightRing;
        Image counterDishImg;
        RectTransform counterDishRt;

        // Compact symbolic handheld dish sprite carried in front of waist/chest
        Image heldDishImg;
        RectTransform heldDishRt;

        // Floating [E] interaction prompt (only opens/delivers on pressing E or clicking!)
        GameObject interactPromptRoot;
        RectTransform interactPromptRt;
        TextMeshProUGUI interactPromptText;

        // Minimal corner HUD pills (no full-width header bar!)
        TextMeshProUGUI timerText;
        TextMeshProUGUI orderText;
        TextMeshProUGUI hitsText;

        // Layered Dish Assembly UI
        GameObject assemblyRoot;
        TextMeshProUGUI asmDishTitleText;
        TextMeshProUGUI asmStatusText;
        Image asmPreviewBaseImg;
        Image[] asmPreviewLayers = new Image[8];
        Button[] asmIngredientBtns = new Button[8];
        Image[] asmIngredientSlotImgs = new Image[8];
        TextMeshProUGUI[] asmIngredientStateTxts = new TextMeshProUGUI[8];
        Image[] asmReqChipBgs = new Image[4];
        TextMeshProUGUI[] asmReqChipTxts = new TextMeshProUGUI[4];

        readonly List<TableSlot> tables = new List<TableSlot>(4);
        readonly List<MovingNpc> movingNpcs = new List<MovingNpc>(3);
        readonly List<RectTransform> ySortBuffer = new List<RectTransform>(14);

        // Full-bleed 1120x700 (16:10) room layout -> x: -560..560, y: -350..350
        static readonly Vector2 StageLogicalSize = new Vector2(1120f, 700f);
        static readonly Vector2 CounterSpritePos = new Vector2(-355f, -96f);
        static readonly Vector2 CounterSpriteSize = new Vector2(284f, 158f);
        static readonly Rect CounterSolidBox = new Rect(-502f, -98f, 292f, 250f);
        static readonly Vector2 CounterSpot = new Vector2(-285f, -112f);
        static readonly Vector2 PlayerStartSpot = new Vector2(-150f, -150f);
        static readonly Vector2[] TablePositions =
        {
            new Vector2(130f, -18f),
            new Vector2(418f, -18f),
            new Vector2(130f, -290f),
            new Vector2(418f, -290f)
        };
        static readonly Vector2 TableSize = new Vector2(168f, 114f);
        static readonly Vector2 ChairSize = new Vector2(48f, 96f);

        Vector2 playerPos;
        int activeTargetTable;
        CanteenRecipe activeRecipe;
        string lastRecipeKey = "";
        System.Random orderRng;
        readonly bool[] selectedIngredients = new bool[8];
        int deliveriesCompleted;
        int bumpHits;
        bool carryingTray;
        bool isAssembling;
        float remainingTime;
        float invulnTimer;
        bool playing;
        bool waitingResult;

        public float CurrentAngleDegrees => carryingTray ? Mathf.Sin(Time.unscaledTime * 8f) * 5f : 0f;
        public int DeliveredOrders => deliveriesCompleted;
        public int BumpHits => bumpHits;
        public bool IsAssemblyOpen => assemblyRoot != null && assemblyRoot.activeSelf;
        public bool HasVisiblePeople
        {
            get
            {
                if (playerAvatar == null || cookAvatar == null || tables.Count < 4 || movingNpcs.Count < 3) return false;
                if (appearanceCatalog != null && (!playerAvatar.HasValidSprites || !cookAvatar.HasValidSprites)) return false;
                return true;
            }
        }

        void LoadCanteenModularSprites(Sprite riceTrayFallback)
        {
            floorTex = Resources.Load<Texture2D>("Minigames/Canteen/tile-floor");
            wallTex = Resources.Load<Texture2D>("Minigames/Canteen/tile-wall");
            counterSp = Resources.Load<Sprite>("Minigames/Canteen/prop-counter");
            tableSp = Resources.Load<Sprite>("Minigames/Canteen/prop-table");
            chairSp = Resources.Load<Sprite>("Minigames/Canteen/prop-chair");
            menuBoardSp = Resources.Load<Sprite>("Minigames/Canteen/prop-menu-board");
            plantSp = Resources.Load<Sprite>("Minigames/Canteen/prop-plant");

            dishBaseSprites[(int)BaseDishKind.Com] = Resources.Load<Sprite>("Minigames/Canteen/dish-com-base") ?? riceTrayFallback;
            dishBaseSprites[(int)BaseDishKind.Pho] = Resources.Load<Sprite>("Minigames/Canteen/dish-pho-base") ?? riceTrayFallback;
            dishBaseSprites[(int)BaseDishKind.BunBo] = Resources.Load<Sprite>("Minigames/Canteen/dish-bunbo-base") ?? riceTrayFallback;

            heldDishSprites[(int)BaseDishKind.Com] = Resources.Load<Sprite>("Minigames/Canteen/held-com") ?? dishBaseSprites[(int)BaseDishKind.Com];
            heldDishSprites[(int)BaseDishKind.Pho] = Resources.Load<Sprite>("Minigames/Canteen/held-pho") ?? dishBaseSprites[(int)BaseDishKind.Pho];
            heldDishSprites[(int)BaseDishKind.BunBo] = Resources.Load<Sprite>("Minigames/Canteen/held-bunbo") ?? dishBaseSprites[(int)BaseDishKind.BunBo];

            for (int i = 0; i < IngredientSpecs.Length; i++)
                ingredientSprites[i] = Resources.Load<Sprite>(IngredientSpecs[i].resPath);
        }

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite riceTraySp,
            CharacterAppearanceCatalog catalog = null,
            Sprite slotNormal = null, Sprite slotSelected = null)
        {
            appearanceCatalog = catalog;
            uiDisplayBold = displayBold;
            uiBodyBold = bodyBold;
            slotNormalSp = slotNormal ?? sectionBoxSp;
            slotSelectedSp = slotSelected ?? greenBtnSp ?? woodBtnSp;

            LoadCanteenModularSprites(riceTraySp);

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ06_CanteenTrayBalance",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, StageLogicalSize);
            shell.SetFullBleedMode(true);
            if (shell.StageBackground != null)
                shell.StageBackground.color = new Color(0.86f, 0.80f, 0.68f, 1f);
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;
            BuildTiledCanteenBackdrop(stage);
            BuildWorldActors(stage, roundedSp);
            BuildMinimalHudOverlay(stage, displayBold, bodyBold, woodBtnSp, roundedSp);
            BuildAssemblyOverlay(stage, displayBold, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp, roundedSp);
        }

        void BuildTiledCanteenBackdrop(RectTransform stage)
        {
            var floorRaw = MinigameHallwayKit.CreateTiledRaw("CanteenFloorTiles", stage,
                floorTex, Color.white, 112f, 112f, stretchY: false);
            floorRaw.rectTransform.anchorMin = new Vector2(0f, 0f);
            floorRaw.rectTransform.anchorMax = new Vector2(1f, 0.73f);
            floorRaw.rectTransform.offsetMin = Vector2.zero;
            floorRaw.rectTransform.offsetMax = Vector2.zero;
            if (floorTex == null) floorRaw.color = new Color(0.92f, 0.86f, 0.75f, 1f);

            var wallRaw = MinigameHallwayKit.CreateTiledRaw("CanteenWallTiles", stage,
                wallTex, Color.white, 200f, 200f, stretchY: true);
            wallRaw.rectTransform.anchorMin = new Vector2(0f, 0.715f);
            wallRaw.rectTransform.anchorMax = Vector2.one;
            wallRaw.rectTransform.offsetMin = Vector2.zero;
            wallRaw.rectTransform.offsetMax = Vector2.zero;
            if (wallTex == null) wallRaw.color = new Color(0.88f, 0.82f, 0.70f, 1f);

            var baseboard = UiFactory.CreatePanel("CanteenWallBaseboard", stage, new Color(0.32f, 0.21f, 0.13f, 0.95f), null, false);
            baseboard.rectTransform.anchorMin = new Vector2(0f, 0.712f);
            baseboard.rectTransform.anchorMax = new Vector2(1f, 0.728f);
            baseboard.rectTransform.offsetMin = Vector2.zero;
            baseboard.rectTransform.offsetMax = Vector2.zero;

            CreateBottomCenterSprite(stage, "CanteenMenuBoard", menuBoardSp, new Vector2(-46f, 152f), new Vector2(76f, 98f));
            CreateBottomCenterSprite(stage, "CanteenPlantLeft", plantSp, new Vector2(-512f, 148f), new Vector2(64f, 78f));
            CreateBottomCenterSprite(stage, "CanteenPlantRight", plantSp, new Vector2(512f, 148f), new Vector2(64f, 78f));
        }

        void BuildWorldActors(RectTransform stage, Sprite roundedSp)
        {
            var layerGo = new GameObject("CanteenActorsYSort", typeof(RectTransform));
            layerGo.transform.SetParent(stage, false);
            actorsLayer = layerGo.GetComponent<RectTransform>();
            UiFactory.StretchFill(actorsLayer);

            // Soft floor marker in front of counter
            counterHighlightRing = UiFactory.CreatePanel("CounterPickupRing", stage, new Color(1f, 0.84f, 0.24f, 0f), roundedSp, false);
            counterHighlightRing.rectTransform.anchorMin = counterHighlightRing.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            counterHighlightRing.rectTransform.anchoredPosition = CounterSpot;
            counterHighlightRing.rectTransform.sizeDelta = new Vector2(180f, 52f);
            counterHighlightRing.transform.SetSiblingIndex(actorsLayer.GetSiblingIndex());

            // Cook avatar behind the lower right serving side of the counter so head & torso stay clearly visible
            cookAvatar = UiLayeredCharacterAvatar.Create(actorsLayer, "CanteenCookAvatar", new Vector2(96f, 108f));
            cookRt = cookAvatar.GetComponent<RectTransform>();
            cookRt.anchorMin = cookRt.anchorMax = new Vector2(0.5f, 0.5f);
            cookRt.pivot = new Vector2(0.5f, 0f);
            cookRt.anchoredPosition = new Vector2(-258f, 16f);

            // Service counter sprite (clickable when player is nearby)
            var counterImg = CreateBottomCenterSprite(actorsLayer, "CounterSprite", counterSp, CounterSpritePos, CounterSpriteSize);
            counterImg.raycastTarget = true;
            var counterBtn = counterImg.gameObject.AddComponent<Button>();
            counterBtn.transition = Selectable.Transition.None;
            counterBtn.onClick.AddListener(TryInteractCounter);
            counterRt = counterImg.rectTransform;

            // Waiting dish preview resting on counter right edge
            counterDishImg = new GameObject("CounterWaitingDish", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            counterDishImg.transform.SetParent(counterRt, false);
            counterDishImg.preserveAspect = true;
            counterDishImg.raycastTarget = false;
            counterDishRt = counterDishImg.rectTransform;
            counterDishRt.anchorMin = counterDishRt.anchorMax = new Vector2(0.5f, 0f);
            counterDishRt.anchoredPosition = new Vector2(84f, 86f);
            counterDishRt.sizeDelta = new Vector2(56f, 44f);

            // 4 Minimalist Modular Tables (NO name/number plates; customer head clearly visible above tabletop!)
            tables.Clear();
            for (int i = 0; i < 4; i++)
            {
                Vector2 tPos = TablePositions[i];

                var ring = UiFactory.CreatePanel($"TableHighlight_{i}", stage, new Color(0.28f, 0.88f, 0.44f, 0f), roundedSp, false);
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                ring.rectTransform.anchoredPosition = tPos + new Vector2(0f, 34f);
                ring.rectTransform.sizeDelta = new Vector2(196f, 134f);
                ring.transform.SetSiblingIndex(actorsLayer.GetSiblingIndex());

                // Chair + Seated Customer positioned high enough behind table that head, face & shoulders sit clearly above tabletop
                var chairImg = CreateBottomCenterSprite(actorsLayer, $"TableChair_{i}", chairSp, tPos + new Vector2(0f, 64f), ChairSize);
                var custAv = UiLayeredCharacterAvatar.Create(actorsLayer, $"CustomerAvatar_{i}", new Vector2(96f, 108f));
                var custRt = custAv.GetComponent<RectTransform>();
                custRt.anchorMin = custRt.anchorMax = new Vector2(0.5f, 0.5f);
                custRt.pivot = new Vector2(0.5f, 0f);
                custRt.anchoredPosition = tPos + new Vector2(0f, 62f);

                // Table sprite (clickable when player is nearby carrying dish)
                var tblImg = CreateBottomCenterSprite(actorsLayer, $"TableProp_{i}", tableSp, tPos, TableSize);
                tblImg.raycastTarget = true;
                int tableIdx = i;
                var tblBtn = tblImg.gameObject.AddComponent<Button>();
                tblBtn.transition = Selectable.Transition.None;
                tblBtn.onClick.AddListener(() => TryInteractTable(tableIdx));
                var tblRt = tblImg.rectTransform;

                // Compact served dish sprite placed on tabletop once delivered
                var servedImg = CreateDishLayerImage("ServedDishSprite", tblRt, new Vector2(-42f, 80f), new Vector2(56f, 42f));
                servedImg.rectTransform.anchorMin = servedImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                servedImg.gameObject.SetActive(false);

                // Minimal floating target order marker above the requesting customer (no table name or number!)
                var markerBg = UiFactory.CreatePanel($"TargetOrderMarker_{i}", stage, new Color(0.14f, 0.50f, 0.24f, 0.94f), roundedSp, false);
                var markerRt = markerBg.rectTransform;
                markerRt.anchorMin = markerRt.anchorMax = new Vector2(0.5f, 0.5f);
                markerRt.anchoredPosition = tPos + new Vector2(0f, 184f);
                markerRt.sizeDelta = new Vector2(54f, 44f);
                var markerIcon = CreateDishLayerImage("DishIcon", markerRt, Vector2.zero, new Vector2(40f, 32f));
                markerBg.gameObject.SetActive(false);

                tables.Add(new TableSlot
                {
                    index = i,
                    pos = tPos,
                    solidBox = new Rect(tPos.x - TableSize.x * 0.5f, tPos.y - 4f, TableSize.x, 76f),
                    yGroup = tblRt,
                    chairRt = chairImg.rectTransform,
                    tableImg = tblImg,
                    highlightRing = ring,
                    targetMarkerRt = markerRt,
                    targetMarkerIcon = markerIcon,
                    customerAvatar = custAv,
                    servedDishImg = servedImg
                });
            }

            // 3 Patrolling Students (outdoor scale) along wide clear floor aisles
            movingNpcs.Clear();
            CreateMovingNpc("CanteenNpcA", new Vector2(-82f, -280f), new Vector2(-82f, 52f), 148f);
            CreateMovingNpc("CanteenNpcB", new Vector2(274f, 56f), new Vector2(274f, -290f), 158f);
            CreateMovingNpc("CanteenNpcC", new Vector2(504f, -68f), new Vector2(-36f, -68f), 166f);

            // Movable Player Avatar (outdoor scale) + Compact Symbolic Held Dish at chest/waist height
            playerAvatar = UiLayeredCharacterAvatar.Create(actorsLayer, "DeliveryPlayerAvatar", new Vector2(104f, 116f));
            playerRt = playerAvatar.GetComponent<RectTransform>();
            playerRt.anchorMin = playerRt.anchorMax = new Vector2(0.5f, 0.5f);
            playerRt.pivot = new Vector2(0.5f, 0f);
            playerRt.anchoredPosition = PlayerStartSpot;

            heldDishImg = new GameObject("CarriedSymbolicDish", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            heldDishImg.transform.SetParent(playerRt, false);
            heldDishImg.preserveAspect = true;
            heldDishImg.raycastTarget = false;
            heldDishRt = heldDishImg.rectTransform;
            heldDishRt.anchorMin = heldDishRt.anchorMax = new Vector2(0.5f, 0f);
            heldDishRt.anchoredPosition = new Vector2(0f, 34f);
            heldDishRt.sizeDelta = new Vector2(58f, 44f);
            heldDishImg.gameObject.SetActive(false);

            // Floating [E] interaction prompt pill
            var promptBg = UiFactory.CreatePanel("InteractPromptPill", stage, new Color(0.14f, 0.10f, 0.06f, 0.92f), roundedSp, false);
            interactPromptRt = promptBg.rectTransform;
            interactPromptRt.anchorMin = interactPromptRt.anchorMax = new Vector2(0.5f, 0.5f);
            interactPromptRt.sizeDelta = new Vector2(146f, 32f);
            interactPromptText = UiFactory.CreateText("PromptText", interactPromptRt, "[E] Soạn món",
                uiBodyBold, 13f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(interactPromptText.rectTransform, 6f, 2f, 6f, 2f);
            interactPromptRoot = promptBg.gameObject;
            interactPromptRoot.SetActive(false);
        }

        void BuildMinimalHudOverlay(RectTransform stage, TMP_FontAsset displayBold, TMP_FontAsset bodyBold, Sprite woodBtnSp, Sprite roundedSp)
        {
            // Top-left timer pill
            var timerPill = UiFactory.CreatePanel("TimerPill", stage, new Color(0.14f, 0.09f, 0.06f, 0.86f), roundedSp, false);
            timerPill.rectTransform.anchorMin = timerPill.rectTransform.anchorMax = timerPill.rectTransform.pivot = new Vector2(0f, 1f);
            timerPill.rectTransform.anchoredPosition = new Vector2(18f, -14f);
            timerPill.rectTransform.sizeDelta = new Vector2(132f, 36f);
            timerText = UiFactory.CreateText("TimerText", timerPill.transform, "95.0s",
                displayBold, 16f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(timerText.rectTransform, 6f, 2f, 6f, 2f);

            // Top-center concise order pill
            var orderPill = UiFactory.CreatePanel("OrderPill", stage, new Color(0.14f, 0.09f, 0.06f, 0.86f), roundedSp, false);
            orderPill.rectTransform.anchorMin = orderPill.rectTransform.anchorMax = orderPill.rectTransform.pivot = new Vector2(0.5f, 1f);
            orderPill.rectTransform.anchoredPosition = new Vector2(-24f, -14f);
            orderPill.rectTransform.sizeDelta = new Vector2(390f, 36f);
            orderText = UiFactory.CreateText("OrderText", orderPill.transform, "Đơn 1/5",
                bodyBold, 14.5f, new Color(0.62f, 0.98f, 0.72f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(orderText.rectTransform, 10f, 2f, 10f, 2f);

            // Top-right bump counter pill
            var hitsPill = UiFactory.CreatePanel("HitsPill", stage, new Color(0.14f, 0.09f, 0.06f, 0.86f), roundedSp, false);
            hitsPill.rectTransform.anchorMin = hitsPill.rectTransform.anchorMax = hitsPill.rectTransform.pivot = new Vector2(1f, 1f);
            hitsPill.rectTransform.anchoredPosition = new Vector2(-150f, -14f);
            hitsPill.rectTransform.sizeDelta = new Vector2(136f, 36f);
            hitsText = UiFactory.CreateText("HitsText", hitsPill.transform, "Va chạm: 0/3",
                bodyBold, 14f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(hitsText.rectTransform, 6f, 2f, 6f, 2f);

            // Top-right compact exit button
            var exitBtn = UiFactory.CreateCozyButton("BtnExitCanteen", stage, "Thoát (Esc)",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.3f, true);
            var exitRt = exitBtn.GetComponent<RectTransform>();
            exitRt.anchorMin = exitRt.anchorMax = exitRt.pivot = new Vector2(1f, 1f);
            exitRt.anchoredPosition = new Vector2(-18f, -14f);
            exitRt.sizeDelta = new Vector2(120f, 36f);
            exitBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CancelMinigame();
            });
        }

        void BuildAssemblyOverlay(RectTransform stage, TMP_FontAsset displayBold, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp, Sprite roundedSp)
        {
            var dim = UiFactory.CreatePanel("AssemblyOverlay", stage, new Color(0.08f, 0.05f, 0.03f, 0.72f), null, true);
            UiFactory.StretchFill(dim.rectTransform);
            assemblyRoot = dim.gameObject;

            var card = UiFactory.CreatePanel("AssemblyCard", dim.transform, Color.white, modalFrameSp ?? sectionBoxSp, false);
            card.type = (modalFrameSp ?? sectionBoxSp) != null ? Image.Type.Sliced : Image.Type.Simple;
            if (card.sprite == null) card.color = new Color(0.94f, 0.89f, 0.78f, 1f);
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = card.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            card.rectTransform.sizeDelta = new Vector2(880f, 496f);

            // Top Order Box: crisp dish title + visual ingredient status chips (NO "BÀN X (TÊN) GỌI:")
            var hdrBox = UiFactory.CreatePanel("OrderTicketBox", card.transform, new Color(0.24f, 0.15f, 0.09f, 0.94f), roundedSp, false);
            hdrBox.rectTransform.anchorMin = new Vector2(0.04f, 0.77f);
            hdrBox.rectTransform.anchorMax = new Vector2(0.96f, 0.93f);
            hdrBox.rectTransform.offsetMin = hdrBox.rectTransform.offsetMax = Vector2.zero;

            asmDishTitleText = UiFactory.CreateText("DishTitle", hdrBox.transform, "PHỞ BÒ TÁI QUẨY",
                displayBold, 18f, UiTheme.BannerGold, TextAlignmentOptions.Left, FontStyles.Bold);
            asmDishTitleText.rectTransform.anchorMin = new Vector2(0.03f, 0.50f);
            asmDishTitleText.rectTransform.anchorMax = new Vector2(0.84f, 0.96f);
            asmDishTitleText.rectTransform.offsetMin = asmDishTitleText.rectTransform.offsetMax = Vector2.zero;

            // 4 visual pill chips showing required ingredients & turning green with ✓ when picked!
            for (int c = 0; c < 4; c++)
            {
                float x0 = 0.03f + c * 0.205f;
                var chipBg = UiFactory.CreatePanel($"ReqChip_{c}", hdrBox.transform, new Color(0.36f, 0.25f, 0.16f, 0.92f), roundedSp, false);
                chipBg.rectTransform.anchorMin = new Vector2(x0, 0.10f);
                chipBg.rectTransform.anchorMax = new Vector2(x0 + 0.195f, 0.46f);
                chipBg.rectTransform.offsetMin = chipBg.rectTransform.offsetMax = Vector2.zero;
                var chipTxt = UiFactory.CreateText("ChipTxt", chipBg.transform, "",
                    bodyBold, 11.5f, new Color(0.96f, 0.92f, 0.84f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                UiFactory.StretchFill(chipTxt.rectTransform, 6f, 1f, 6f, 1f);
                asmReqChipBgs[c] = chipBg;
                asmReqChipTxts[c] = chipTxt;
            }

            var closeAsmBtn = UiFactory.CreateCozyButton("BtnCloseAsm", hdrBox.transform, "Đóng",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 12.5f, 1.2f, true);
            closeAsmBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.86f, 0.24f);
            closeAsmBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.98f, 0.86f);
            closeAsmBtn.GetComponent<RectTransform>().offsetMin = closeAsmBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            closeAsmBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                CloseAssemblyPanel();
            });

            // Left: Live Layered Dish Preview Stage
            var previewBox = UiFactory.CreatePanel("DishPreviewBox", card.transform, Color.white, sectionBoxSp, false);
            previewBox.type = sectionBoxSp != null ? Image.Type.Sliced : Image.Type.Simple;
            if (previewBox.sprite == null) previewBox.color = new Color(0.84f, 0.76f, 0.62f, 1f);
            previewBox.rectTransform.anchorMin = new Vector2(0.04f, 0.21f);
            previewBox.rectTransform.anchorMax = new Vector2(0.41f, 0.74f);
            previewBox.rectTransform.offsetMin = previewBox.rectTransform.offsetMax = Vector2.zero;

            var previewTitle = UiFactory.CreateText("PreviewLabel", previewBox.transform, "PHẦN ĂN ĐANG GHÉP",
                bodyBold, 12.5f, UiTheme.BannerGold, TextAlignmentOptions.Center, FontStyles.Bold);
            previewTitle.rectTransform.anchorMin = new Vector2(0.05f, 0.84f);
            previewTitle.rectTransform.anchorMax = new Vector2(0.95f, 0.96f);
            previewTitle.rectTransform.offsetMin = previewTitle.rectTransform.offsetMax = Vector2.zero;

            var dishStageGo = new GameObject("DishLayerRoot", typeof(RectTransform));
            dishStageGo.transform.SetParent(previewBox.transform, false);
            var dishStageRt = dishStageGo.GetComponent<RectTransform>();
            dishStageRt.anchorMin = dishStageRt.anchorMax = new Vector2(0.5f, 0.45f);
            dishStageRt.sizeDelta = new Vector2(260f, 190f);

            asmPreviewBaseImg = CreateDishLayerImage("AsmBase", dishStageRt, Vector2.zero, new Vector2(194f, 158f));
            for (int i = 0; i < 8; i++)
            {
                asmPreviewLayers[i] = CreateDishLayerImage($"AsmIng_{i}", dishStageRt, Vector2.zero, new Vector2(68f, 52f));
                asmPreviewLayers[i].sprite = ingredientSprites[i];
                asmPreviewLayers[i].gameObject.SetActive(false);
            }

            // Right: 2x4 Ingredient Toggle Grid
            var gridBg = UiFactory.CreatePanel("IngredientGridBox", card.transform, Color.white, sectionBoxSp, false);
            gridBg.type = sectionBoxSp != null ? Image.Type.Sliced : Image.Type.Simple;
            if (gridBg.sprite == null) gridBg.color = new Color(0.84f, 0.76f, 0.62f, 1f);
            gridBg.rectTransform.anchorMin = new Vector2(0.43f, 0.21f);
            gridBg.rectTransform.anchorMax = new Vector2(0.96f, 0.74f);
            gridBg.rectTransform.offsetMin = gridBg.rectTransform.offsetMax = Vector2.zero;

            for (int i = 0; i < 8; i++)
            {
                int row = i / 4;
                int col = i % 4;
                float x0 = 0.03f + col * 0.238f;
                float y1 = 0.94f - row * 0.46f;
                float y0 = y1 - 0.42f;

                var btnGo = new GameObject($"IngSlot_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(gridBg.transform, false);
                var rt = btnGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(x0, y0);
                rt.anchorMax = new Vector2(x0 + 0.222f, y1);
                rt.offsetMin = rt.offsetMax = Vector2.zero;

                var bg = btnGo.GetComponent<Image>();
                bg.sprite = slotNormalSp;
                bg.type = slotNormalSp != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = Color.white;

                var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(rt, false);
                icon.sprite = ingredientSprites[i];
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = ingredientSprites[i] != null ? Color.white : new Color(0.85f, 0.75f, 0.55f, 1f);
                icon.rectTransform.anchorMin = new Vector2(0.14f, 0.34f);
                icon.rectTransform.anchorMax = new Vector2(0.86f, 0.92f);
                icon.rectTransform.offsetMin = icon.rectTransform.offsetMax = Vector2.zero;

                var lbl = UiFactory.CreateText("Name", rt, IngredientSpecs[i].label,
                    bodyBold, 11f, UiTheme.InkPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                lbl.rectTransform.anchorMin = new Vector2(0.04f, 0.16f);
                lbl.rectTransform.anchorMax = new Vector2(0.96f, 0.36f);
                lbl.rectTransform.offsetMin = lbl.rectTransform.offsetMax = Vector2.zero;

                var stateTxt = UiFactory.CreateText("State", rt, "+ Thêm",
                    bodyBold, 10f, new Color(0.32f, 0.24f, 0.16f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
                stateTxt.rectTransform.anchorMin = new Vector2(0.06f, 0.02f);
                stateTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.18f);
                stateTxt.rectTransform.offsetMin = stateTxt.rectTransform.offsetMax = Vector2.zero;

                int idx = i;
                var btn = btnGo.GetComponent<Button>();
                btn.targetGraphic = bg;
                btn.onClick.AddListener(() => ToggleIngredient(idx));

                asmIngredientBtns[i] = btn;
                asmIngredientSlotImgs[i] = bg;
                asmIngredientStateTxts[i] = stateTxt;
            }

            // Bottom Action & Readable Status Row
            asmStatusText = UiFactory.CreateText("AsmStatus", card.transform, "Chọn nguyên liệu để xếp vào món; bấm lần nữa để bỏ ra.",
                bodyBold, 13f, UiTheme.BannerGold, TextAlignmentOptions.Left, FontStyles.Bold);
            asmStatusText.rectTransform.anchorMin = new Vector2(0.045f, 0.06f);
            asmStatusText.rectTransform.anchorMax = new Vector2(0.55f, 0.18f);
            asmStatusText.rectTransform.offsetMin = asmStatusText.rectTransform.offsetMax = Vector2.zero;

            var clearBtn = UiFactory.CreateCozyButton("BtnClearIngs", card.transform, "Bỏ hết",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.4f, true);
            clearBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.56f, 0.065f);
            clearBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.71f, 0.175f);
            clearBtn.GetComponent<RectTransform>().offsetMin = clearBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            clearBtn.onClick.AddListener(() =>
            {
                MinigameAudioController.EnsureInstance()?.PlayClick();
                ClearSelectedIngredients();
                RefreshAssemblyUi();
            });

            var serveBtn = UiFactory.CreateCozyButton("BtnConfirmDish", card.transform, "Bưng ra bàn! (Space)",
                bodyBold, greenBtnSp ?? woodBtnSp, Color.white, out _, 13.5f, 1.5f, true);
            serveBtn.GetComponent<RectTransform>().anchorMin = new Vector2(0.73f, 0.065f);
            serveBtn.GetComponent<RectTransform>().anchorMax = new Vector2(0.955f, 0.175f);
            serveBtn.GetComponent<RectTransform>().offsetMin = serveBtn.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            serveBtn.onClick.AddListener(ConfirmDishAssembly);

            assemblyRoot.SetActive(false);
        }

        static Image CreateBottomCenterSprite(Transform parent, string name, Sprite sprite, Vector2 anchoredPos, Vector2 size)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = sprite != null ? Color.white : new Color(0.75f, 0.65f, 0.50f, 1f);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
            return img;
        }

        static Image CreateDishLayerImage(string name, RectTransform parent, Vector2 offset, Vector2 size)
        {
            var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false);
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = size;
            return img;
        }

        void CreateMovingNpc(string name, Vector2 ptA, Vector2 ptB, float speed)
        {
            var av = UiLayeredCharacterAvatar.Create(actorsLayer, name, new Vector2(96f, 108f));
            var rt = av.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = ptA;

            movingNpcs.Add(new MovingNpc
            {
                avatar = av,
                rt = rt,
                pointA = ptA,
                pointB = ptB,
                pos = ptA,
                speed = speed,
                toB = true
            });
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            CloseAssemblyPanel();
            deliveriesCompleted = RequiredDeliveries;
            carryingTray = false;
            FinishMinigame(won: true);
            shell?.ConfirmResultForTesting();
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            orderRng = new System.Random(System.Guid.NewGuid().GetHashCode());
            SyncCanteenPeople();

            playerPos = PlayerStartSpot;
            if (playerRt != null) playerRt.anchoredPosition = playerPos;
            deliveriesCompleted = 0;
            bumpHits = 0;
            carryingTray = false;
            isAssembling = false;
            remainingTime = DurationSeconds;
            invulnTimer = 0f;
            activeTargetTable = orderRng.Next(0, tables.Count);
            lastRecipeKey = "";
            PickNextRecipe();
            ClearSelectedIngredients();
            ResetServedDishesOnTables();
            CloseAssemblyPanel();

            playing = false;
            waitingResult = false;
            ApplyYSort();
            RefreshDeliveryUi();

            shell.ShowIntro(
                "PHỤC VỤ CĂN-TIN (5 ĐƠN)",
                "1. Lại Quầy bấm <b>[E]</b> ghép đúng món khách gọi\n" +
                "2. Bưng món né sinh viên, tới bàn có dấu bấm <b>[E]</b> để giao\n" +
                "3. Đủ <b>5 đơn</b> trong <b>95s</b> → <b>+70 Xu</b> & <b>+20 Thể lực</b>",
                BeginPlay);
        }

        void PickNextRecipe()
        {
            if (orderRng == null) orderRng = new System.Random(System.Guid.NewGuid().GetHashCode());
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var candidate = GenerateProceduralRecipe();
                string key = candidate.baseKind + ":" + candidate.dishName;
                if (key != lastRecipeKey)
                {
                    lastRecipeKey = key;
                    activeRecipe = candidate;
                    return;
                }
            }
            activeRecipe = GenerateProceduralRecipe();
        }

        CanteenRecipe GenerateProceduralRecipe()
        {
            var baseKind = (BaseDishKind)orderRng.Next(0, 3);
            var req = new List<IngredientKind>(4);
            string name;

            if (baseKind == BaseDishKind.Com)
            {
                int mainRoll = orderRng.Next(0, 3);
                if (mainRoll == 0) req.Add(IngredientKind.Suon);
                else if (mainRoll == 1) req.Add(IngredientKind.Trung);
                else { req.Add(IngredientKind.Suon); req.Add(IngredientKind.Trung); }

                bool addDoChua = orderRng.Next(0, 2) == 1;
                bool addCanh = orderRng.Next(0, 2) == 1;
                if (!addDoChua && !addCanh && req.Count == 1)
                {
                    if (orderRng.Next(0, 2) == 0) addDoChua = true; else addCanh = true;
                }
                if (addDoChua) req.Add(IngredientKind.DoChua);
                if (addCanh) req.Add(IngredientKind.Canh);

                if (req.Count == 4) name = "Cơm sườn trứng đầy đủ";
                else
                {
                    var parts = new List<string>(4);
                    if (req.Contains(IngredientKind.Suon)) parts.Add("sườn");
                    if (req.Contains(IngredientKind.Trung)) parts.Add("trứng");
                    if (req.Contains(IngredientKind.DoChua)) parts.Add("đồ chua");
                    if (req.Contains(IngredientKind.Canh)) parts.Add("canh rau");
                    name = "Cơm " + string.Join(" ", parts);
                }
            }
            else if (baseKind == BaseDishKind.Pho)
            {
                req.Add(IngredientKind.BanhPho);
                req.Add(IngredientKind.ThitBo);
                bool addHanh = orderRng.Next(0, 2) == 1;
                bool addQuay = orderRng.Next(0, 2) == 1;
                if (addHanh) req.Add(IngredientKind.HanhNgo);
                if (addQuay) req.Add(IngredientKind.Quay);

                if (addHanh && addQuay) name = "Phở bò tái đầy đủ";
                else if (addHanh) name = "Phở bò tái hành ngò";
                else if (addQuay) name = "Phở bò quẩy (không hành)";
                else name = "Phở bò tái (không hành)";
            }
            else
            {
                req.Add(IngredientKind.BanhPho);
                req.Add(IngredientKind.ThitBo);
                bool addHanh = orderRng.Next(0, 2) == 1;
                bool addQuay = orderRng.Next(0, 2) == 1;
                bool addSuon = !addQuay && orderRng.Next(0, 3) == 0;
                if (addHanh) req.Add(IngredientKind.HanhNgo);
                if (addQuay) req.Add(IngredientKind.Quay);
                if (addSuon) req.Add(IngredientKind.Suon);

                if (addHanh && addQuay) name = "Bún bò Huế đầy đủ";
                else if (addSuon && addHanh) name = "Bún bò sườn hành ngò";
                else if (addSuon) name = "Bún bò sườn (không hành)";
                else if (addQuay) name = "Bún bò quẩy (không hành)";
                else if (addHanh) name = "Bún bò tái hành ngò";
                else name = "Bún bò tái (không hành)";
            }

            return new CanteenRecipe { dishName = name, baseKind = baseKind, required = req.ToArray() };
        }

        PlayerProfile CreateRandomStudentProfile(string label)
        {
            if (orderRng == null) orderRng = new System.Random(System.Guid.NewGuid().GetHashCode());
            string[] outfits =
            {
                GameIds.OUTFIT_KHTN, GameIds.OUTFIT_KHTN_WHITE, GameIds.OUTFIT_FIT_CNTT,
                GameIds.OUTFIT_BIO_POLO, GameIds.OUTFIT_RED_POLO, GameIds.OUTFIT_JACKET
            };
            bool isFemale = orderRng.Next(0, 2) == 1;
            return new PlayerProfile
            {
                playerName = label,
                gender = isFemale ? GenderId.Female : GenderId.Male,
                hairId = isFemale
                    ? (orderRng.Next(0, 2) == 0 ? GameIds.HAIR_FEMALE_BOB : GameIds.HAIR_FEMALE_LONG)
                    : (orderRng.Next(0, 2) == 0 ? GameIds.HAIR_MALE_BUZZ : GameIds.HAIR_MALE_SOFT),
                eyeId = orderRng.Next(0, 3) == 0 ? GameIds.EYE_GLASSES : GameIds.EYE_ROUND,
                skinId = orderRng.Next(0, 2) == 0 ? GameIds.SKIN_LIGHT : GameIds.SKIN_TAN,
                outfitId = outfits[orderRng.Next(0, outfits.Length)]
            };
        }

        void ClearSelectedIngredients()
        {
            for (int i = 0; i < selectedIngredients.Length; i++)
                selectedIngredients[i] = false;
        }

        void ResetServedDishesOnTables()
        {
            for (int i = 0; i < tables.Count; i++)
            {
                if (tables[i].servedDishImg != null)
                    tables[i].servedDishImg.gameObject.SetActive(false);
            }
        }

        void SyncCanteenPeople()
        {
            playerAvatar?.ApplyPlayerOrDefaultProfile(appearanceCatalog);
            playerAvatar?.SetFacing(2, false, 0);

            cookAvatar?.ApplyProfile(new PlayerProfile
            {
                playerName = "Cô Căn-tin",
                gender = GenderId.Female,
                hairId = GameIds.HAIR_FEMALE_BOB,
                eyeId = GameIds.EYE_ROUND,
                skinId = GameIds.SKIN_TAN,
                outfitId = GameIds.OUTFIT_KHTN_WHITE
            }, appearanceCatalog);
            cookAvatar?.SetFacing(0, false, 0);

            for (int i = 0; i < tables.Count; i++)
            {
                tables[i].customerAvatar?.ApplyProfile(CreateRandomStudentProfile($"Khach_{i}"), appearanceCatalog);
                tables[i].customerAvatar?.SetFacing(0, false, 0);
                tables[i].customerAvatar?.SetSeated(true);
            }

            for (int i = 0; i < movingNpcs.Count; i++)
            {
                var n = movingNpcs[i];
                float startT = orderRng != null ? (float)orderRng.NextDouble() * 0.7f : 0f;
                n.pos = Vector2.Lerp(n.pointA, n.pointB, startT);
                n.toB = orderRng == null || orderRng.Next(0, 2) == 0;
                n.rt.anchoredPosition = n.pos;
                n.avatar?.ApplyProfile(CreateRandomStudentProfile($"Npc_{i}"), appearanceCatalog);
            }
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
            RefreshDeliveryUi();
        }

        void TryInteractCounter()
        {
            if (!playing || waitingResult || isAssembling || carryingTray) return;
            if (Vector2.Distance(playerPos, CounterSpot) <= PickupRadius)
                OpenAssemblyPanel();
        }

        void TryInteractTable(int tableIdx)
        {
            if (!playing || waitingResult || isAssembling || !carryingTray || tableIdx != activeTargetTable) return;
            var t = tables[activeTargetTable];
            Vector2 tableCenter = new Vector2(t.pos.x, t.pos.y + 44f);
            if (Vector2.Distance(playerPos, tableCenter) <= DeliverRadius)
                DeliverCurrentOrder();
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (isAssembling) CloseAssemblyPanel();
                else CancelMinigame();
                return;
            }
            if (!playing || waitingResult) return;

            float dt = Time.unscaledDeltaTime;
            remainingTime = Mathf.Max(0f, remainingTime - dt);
            if (invulnTimer > 0f) invulnTimer = Mathf.Max(0f, invulnTimer - dt);

            if (isAssembling)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                    ConfirmDishAssembly();
                if (remainingTime <= 0f)
                {
                    CloseAssemblyPanel();
                    FinishMinigame(won: false);
                    return;
                }
                RefreshDeliveryUi();
                return;
            }

            // Player WASD / Arrows movement with smooth furniture collision sliding
            Vector2 move = Vector2.zero;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;

            if (move.sqrMagnitude > 0.01f)
            {
                move.Normalize();
                playerPos += move * PlayerSpeed * dt;
                playerPos = ResolveRoomAndFurnitureBounds(playerPos);
                if (playerRt != null) playerRt.anchoredPosition = playerPos;

                if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
                    playerAvatar?.SetFacing(2, move.x < 0f, playerAvatar.CurrentFacing);
                else
                    playerAvatar?.SetFacing(move.y > 0f ? 1 : 0, false, 0);
                playerAvatar?.TickWalk(dt, 9.5f);
            }
            else
            {
                playerAvatar?.ResetIdle();
            }

            // Patrol 3 Canteen NPCs & test collision
            for (int i = 0; i < movingNpcs.Count; i++)
            {
                var npc = movingNpcs[i];
                Vector2 target = npc.toB ? npc.pointB : npc.pointA;
                Vector2 delta = target - npc.pos;
                if (delta.magnitude <= 6f)
                {
                    npc.toB = !npc.toB;
                }
                else
                {
                    npc.pos = Vector2.MoveTowards(npc.pos, target, npc.speed * dt);
                    npc.rt.anchoredPosition = npc.pos;
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        npc.avatar?.SetFacing(2, delta.x < 0f, 0);
                    else
                        npc.avatar?.SetFacing(delta.y > 0f ? 1 : 0, false, 0);
                    npc.avatar?.TickWalk(dt, 8.5f);
                }

                if (invulnTimer <= 0f && Vector2.Distance(playerPos, npc.pos) <= HitRadius)
                {
                    invulnTimer = 1.0f;
                    bumpHits++;
                    Vector2 push = (playerPos - npc.pos).normalized;
                    if (push.sqrMagnitude < 0.01f) push = Vector2.left;
                    playerPos = ResolveRoomAndFurnitureBounds(playerPos + push * 30f);
                    if (playerRt != null) playerRt.anchoredPosition = playerPos;

                    shell.TriggerShake(8f, 0.22f);
                    npc.avatar?.ShowSpeechTag("Á xin lỗi!", uiBodyBold, new Color(0.75f, 0.18f, 0.14f, 1f), 1.3f);

                    if (bumpHits >= MaxHits)
                    {
                        FinishMinigame(won: false);
                        return;
                    }
                }
            }

            // Explicit [E] interaction only — never auto-open counter or auto-deliver on touch!
            bool nearCounter = !carryingTray && Vector2.Distance(playerPos, CounterSpot) <= PickupRadius;
            var targetTbl = tables[activeTargetTable];
            Vector2 targetCenter = new Vector2(targetTbl.pos.x, targetTbl.pos.y + 44f);
            bool nearTargetTable = carryingTray && Vector2.Distance(playerPos, targetCenter) <= DeliverRadius;

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (nearCounter) OpenAssemblyPanel();
                else if (nearTargetTable) DeliverCurrentOrder();
            }

            UpdateInteractPrompt(nearCounter, nearTargetTable, targetTbl.pos);
            ApplyYSort();
            RefreshDeliveryUi();
            if (remainingTime <= 0f)
                FinishMinigame(won: false);
        }

        void UpdateInteractPrompt(bool nearCounter, bool nearTargetTable, Vector2 targetTblPos)
        {
            if (interactPromptRoot == null) return;
            if (nearCounter && !isAssembling)
            {
                interactPromptRoot.SetActive(true);
                interactPromptText.text = "[E] Soạn món";
                interactPromptRt.anchoredPosition = new Vector2(CounterSpritePos.x + 20f, CounterSpritePos.y + CounterSpriteSize.y + 16f);
            }
            else if (nearTargetTable && !isAssembling)
            {
                interactPromptRoot.SetActive(true);
                interactPromptText.text = "[E] Giao món";
                interactPromptRt.anchoredPosition = targetTblPos + new Vector2(0f, 140f);
            }
            else
            {
                interactPromptRoot.SetActive(false);
            }
        }

        Vector2 ResolveRoomAndFurnitureBounds(Vector2 pos)
        {
            pos = PushOutOfRect(pos, PlayerRadius, CounterSolidBox);
            for (int i = 0; i < tables.Count; i++)
                pos = PushOutOfRect(pos, PlayerRadius, tables[i].solidBox);

            pos = PushOutOfRect(pos, PlayerRadius, CounterSolidBox);
            for (int i = 0; i < tables.Count; i++)
                pos = PushOutOfRect(pos, PlayerRadius, tables[i].solidBox);

            pos.x = Mathf.Clamp(pos.x, -514f, 514f);
            pos.y = Mathf.Clamp(pos.y, -320f, 108f);
            return pos;
        }

        static Vector2 PushOutOfRect(Vector2 p, float r, Rect box)
        {
            float left = box.xMin - r;
            float right = box.xMax + r;
            float bottom = box.yMin - r;
            float top = box.yMax + r;
            if (p.x <= left || p.x >= right || p.y <= bottom || p.y >= top)
                return p;

            float dl = p.x - left;
            float dr = right - p.x;
            float db = p.y - bottom;
            float dt = top - p.y;
            float min = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(db, dt));

            if (min == dl) p.x = left;
            else if (min == dr) p.x = right;
            else if (min == db) p.y = bottom;
            else p.y = top;
            return p;
        }

        void ApplyYSort()
        {
            if (actorsLayer == null) return;
            ySortBuffer.Clear();
            if (cookRt != null) ySortBuffer.Add(cookRt);
            if (counterRt != null) ySortBuffer.Add(counterRt);
            if (playerRt != null) ySortBuffer.Add(playerRt);
            for (int i = 0; i < tables.Count; i++)
            {
                if (tables[i].chairRt != null) ySortBuffer.Add(tables[i].chairRt);
                if (tables[i].customerAvatar != null) ySortBuffer.Add(tables[i].customerAvatar.GetComponent<RectTransform>());
                if (tables[i].yGroup != null) ySortBuffer.Add(tables[i].yGroup);
            }
            for (int i = 0; i < movingNpcs.Count; i++)
            {
                if (movingNpcs[i].rt != null) ySortBuffer.Add(movingNpcs[i].rt);
            }

            ySortBuffer.Sort((a, b) =>
            {
                int cmp = b.anchoredPosition.y.CompareTo(a.anchoredPosition.y);
                return cmp != 0 ? cmp : string.Compare(a.name, b.name, System.StringComparison.Ordinal);
            });
            for (int i = 0; i < ySortBuffer.Count; i++)
                ySortBuffer[i].SetSiblingIndex(i);
        }

        void OpenAssemblyPanel()
        {
            if (assemblyRoot == null) return;
            isAssembling = true;
            if (interactPromptRoot != null) interactPromptRoot.SetActive(false);
            ClearSelectedIngredients();
            playerAvatar?.ResetIdle();
            if (asmStatusText != null)
            {
                asmStatusText.color = UiTheme.BannerGold;
                asmStatusText.text = "Chọn các nguyên liệu bên phải để xếp lên món; bấm lần nữa để bỏ ra.";
            }
            assemblyRoot.SetActive(true);
            RefreshAssemblyUi();
            MinigameAudioController.EnsureInstance()?.PlayClick();
        }

        void CloseAssemblyPanel()
        {
            isAssembling = false;
            if (assemblyRoot != null) assemblyRoot.SetActive(false);
        }

        void ToggleIngredient(int idx)
        {
            if (idx < 0 || idx >= selectedIngredients.Length) return;
            selectedIngredients[idx] = !selectedIngredients[idx];
            MinigameAudioController.EnsureInstance()?.PlayClick();
            RefreshAssemblyUi();
        }

        void RefreshAssemblyUi()
        {
            var baseSp = dishBaseSprites[(int)activeRecipe.baseKind];
            if (asmPreviewBaseImg != null)
            {
                asmPreviewBaseImg.sprite = baseSp;
                asmPreviewBaseImg.enabled = baseSp != null;
            }

            if (asmDishTitleText != null)
                asmDishTitleText.text = activeRecipe.dishName.ToUpperInvariant();

            // Update visual ingredient requirement chips
            for (int c = 0; c < asmReqChipBgs.Length; c++)
            {
                bool used = c < activeRecipe.required.Length;
                asmReqChipBgs[c].gameObject.SetActive(used);
                if (!used) continue;
                int specIdx = (int)activeRecipe.required[c];
                bool picked = selectedIngredients[specIdx];
                asmReqChipBgs[c].color = picked
                    ? new Color(0.16f, 0.54f, 0.26f, 0.98f)
                    : new Color(0.36f, 0.24f, 0.15f, 0.92f);
                asmReqChipTxts[c].text = picked
                    ? $"✓ {IngredientSpecs[specIdx].label}"
                    : IngredientSpecs[specIdx].label;
                asmReqChipTxts[c].color = picked ? Color.white : new Color(0.95f, 0.90f, 0.80f, 1f);
            }

            bool isCom = activeRecipe.baseKind == BaseDishKind.Com;
            for (int i = 0; i < 8; i++)
            {
                bool on = selectedIngredients[i];
                if (asmPreviewLayers[i] != null)
                {
                    var rt = asmPreviewLayers[i].rectTransform;
                    rt.anchoredPosition = isCom ? IngredientSpecs[i].comOffset : IngredientSpecs[i].bowlOffset;
                    rt.sizeDelta = isCom ? IngredientSpecs[i].comSize : IngredientSpecs[i].bowlSize;
                    asmPreviewLayers[i].gameObject.SetActive(on && ingredientSprites[i] != null);
                }
                if (asmIngredientSlotImgs[i] != null)
                {
                    asmIngredientSlotImgs[i].sprite = on ? slotSelectedSp : slotNormalSp;
                    asmIngredientSlotImgs[i].color = on
                        ? new Color(0.76f, 0.98f, 0.72f, 1f)
                        : Color.white;
                }
                if (asmIngredientStateTxts[i] != null)
                {
                    asmIngredientStateTxts[i].text = on ? "✓ ĐÃ CHỌN" : "+ Thêm";
                    asmIngredientStateTxts[i].color = on ? new Color(0.08f, 0.42f, 0.14f, 1f) : new Color(0.34f, 0.25f, 0.16f, 1f);
                }
            }
        }

        void ConfirmDishAssembly()
        {
            if (EvaluateAssembly(out string errorMsg))
            {
                CloseAssemblyPanel();
                carryingTray = true;
                if (heldDishImg != null)
                    heldDishImg.sprite = heldDishSprites[(int)activeRecipe.baseKind];
                MinigameAudioController.EnsureInstance()?.PlaySuccess();
                RefreshDeliveryUi();
            }
            else if (asmStatusText != null)
            {
                asmStatusText.color = UiTheme.TextError;
                asmStatusText.text = errorMsg;
                shell?.TriggerShake(4f, 0.14f);
            }
        }

        bool EvaluateAssembly(out string errorMsg)
        {
            bool[] reqMask = new bool[8];
            for (int i = 0; i < activeRecipe.required.Length; i++)
                reqMask[(int)activeRecipe.required[i]] = true;

            var missing = new List<string>();
            var extra = new List<string>();
            for (int i = 0; i < 8; i++)
            {
                if (reqMask[i] && !selectedIngredients[i]) missing.Add(IngredientSpecs[i].label);
                else if (!reqMask[i] && selectedIngredients[i]) extra.Add(IngredientSpecs[i].label);
            }

            if (missing.Count == 0 && extra.Count == 0)
            {
                errorMsg = "";
                return true;
            }

            var chunks = new List<string>(2);
            if (missing.Count > 0) chunks.Add("Thiếu: " + string.Join(", ", missing));
            if (extra.Count > 0) chunks.Add("Thừa (bấm bỏ): " + string.Join(", ", extra));
            errorMsg = string.Join(" · ", chunks);
            return false;
        }

        void DeliverCurrentOrder()
        {
            carryingTray = false;
            deliveriesCompleted++;
            var target = tables[activeTargetTable];
            if (target.servedDishImg != null)
            {
                target.servedDishImg.sprite = heldDishSprites[(int)activeRecipe.baseKind];
                target.servedDishImg.gameObject.SetActive(true);
            }
            target.customerAvatar?.ShowSpeechTag("Cảm ơn bồ, ngon quá!", uiBodyBold, new Color(0.16f, 0.50f, 0.28f, 0.94f), 1.5f);
            MinigameAudioController.EnsureInstance()?.PlaySuccess();

            if (deliveriesCompleted >= RequiredDeliveries)
            {
                FinishMinigame(won: true);
                return;
            }

            activeTargetTable = (activeTargetTable + (orderRng != null ? orderRng.Next(1, tables.Count) : 1)) % tables.Count;
            PickNextRecipe();
            ClearSelectedIngredients();
        }

        void RefreshDeliveryUi()
        {
            if (heldDishImg != null)
            {
                heldDishImg.gameObject.SetActive(carryingTray);
                if (carryingTray)
                {
                    heldDishImg.sprite = heldDishSprites[(int)activeRecipe.baseKind];
                    heldDishRt.localRotation = Quaternion.Euler(0f, 0f, CurrentAngleDegrees);
                }
            }

            if (counterDishImg != null)
            {
                bool showOnCounter = !carryingTray && deliveriesCompleted < RequiredDeliveries;
                counterDishImg.gameObject.SetActive(showOnCounter);
                if (showOnCounter)
                {
                    counterDishImg.sprite = heldDishSprites[(int)activeRecipe.baseKind];
                    if (counterDishRt != null)
                    {
                        float bob = Mathf.Sin(Time.unscaledTime * 5f) * 2.5f;
                        counterDishRt.anchoredPosition = new Vector2(84f, 86f + bob);
                    }
                }
            }

            if (timerText != null)
                timerText.text = $"{remainingTime:0.0}s";
            if (orderText != null)
            {
                orderText.text = carryingTray
                    ? $"Đơn {deliveriesCompleted + 1}/{RequiredDeliveries}: Bưng {activeRecipe.dishName}"
                    : $"Đơn {deliveriesCompleted + 1}/{RequiredDeliveries}: {activeRecipe.dishName}";
            }
            if (hitsText != null)
                hitsText.text = $"Va chạm: {bumpHits}/{MaxHits}";

            float pulse = Mathf.Sin(Time.unscaledTime * 6f);
            for (int i = 0; i < tables.Count; i++)
            {
                bool isTarget = i == activeTargetTable && deliveriesCompleted < RequiredDeliveries;
                tables[i].highlightRing.color = carryingTray && isTarget
                    ? new Color(0.28f, 0.88f, 0.44f, 0.34f + 0.14f * pulse)
                    : new Color(0.28f, 0.88f, 0.44f, 0f);

                if (tables[i].targetMarkerRt != null)
                {
                    bool showMarker = isTarget && !isAssembling;
                    tables[i].targetMarkerRt.gameObject.SetActive(showMarker);
                    if (showMarker)
                    {
                        tables[i].targetMarkerIcon.sprite = heldDishSprites[(int)activeRecipe.baseKind];
                        tables[i].targetMarkerRt.anchoredPosition = tables[i].pos + new Vector2(0f, 184f + pulse * 4f);
                    }
                }
            }

            if (counterHighlightRing != null)
            {
                counterHighlightRing.color = !carryingTray && !isAssembling
                    ? new Color(1f, 0.82f, 0.24f, 0.32f + 0.14f * pulse)
                    : new Color(1f, 0.82f, 0.24f, 0f);
            }
        }

        void FinishMinigame(bool won)
        {
            playing = false;
            waitingResult = true;
            CloseAssemblyPanel();
            if (interactPromptRoot != null) interactPromptRoot.SetActive(false);
            var q = ActiveQuest;

            if (won)
            {
                int bonusCoins = bumpHits == 0 ? 15 : 0;
                string rank = bumpHits == 0 ? "RANK S" : (bumpHits == 1 ? "RANK A" : "RANK B");
                Color col = bumpHits == 0 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId,
                    $"Ghép đúng & giao đủ {RequiredDeliveries} phần ăn Căn-tin (va chạm {bumpHits}/{MaxHits})!",
                    bonusCoins: bonusCoins);
                shell.ShowResult(rank, col, "HOÀN THÀNH CA PHỤC VỤ!",
                    $"Giao đủ <b>{RequiredDeliveries} đơn</b> · Va chạm <b>{bumpHits}/{MaxHits}</b> · Còn <b>{remainingTime:0.1}s</b>\n" +
                    $"Thưởng: <b>+{q.rewardCoins} Xu</b> · <b>+{q.rewardStamina} Thể lực</b>" +
                    (bonusCoins > 0 ? " + <b>15 Xu khéo léo</b>" : ""),
                    () => CompleteMinigame(result));
            }
            else
            {
                string reason = bumpHits >= MaxHits ? "Va trúng đám đông làm đổ đồ ăn mất rồi!" : "Hết giờ ca phục vụ Căn-tin!";
                var result = MinigameResult.Failure(q.questId, reason);
                shell.ShowResult("ĐỔ MÓN!", new Color(0.58f, 0.24f, 0.20f, 1f), "CHƯA GIAO ĐỦ 5 PHẦN ĂN!",
                    $"{reason}\nCanh đường đi quanh bàn & ghép nhanh món ở Quầy nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            CloseAssemblyPanel();
            if (interactPromptRoot != null) interactPromptRoot.SetActive(false);
            if (shell != null) shell.HideAll();
        }
    }
}
