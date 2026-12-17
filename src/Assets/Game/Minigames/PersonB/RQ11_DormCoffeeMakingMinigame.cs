using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-11: Pha chế cà phê trọ (First-person symmetrical dorm countertop POV).
    /// Five centered props sit cleanly on the wooden counter without floating arms or portrait frames:
    /// Gói cà phê [1], Đá viên [2], Ly + Phin (center), Sữa đặc [3], Ấm nước [Space].
    /// Selecting any ingredient automatically glides that item over the cup to pour/drop in.
    /// </summary>
    public sealed class RQ11_DormCoffeeMakingMinigame : MinigameBase
    {
        public const int CoffeeCostCoins = 15;
        public const float CoffeeStamina = 30f;
        public const float CoffeeSanity = 0f;

        public const int MilkCostCoins = 10;
        public const float MilkStamina = 15f;
        public const float MilkSanity = 15f;

        public const int IceCostCoins = 5;
        public const float IceStamina = 0f;
        public const float IceSanity = 20f;

        public const int MinRequiredCoins = CoffeeCostCoins;
        public const int IngredientCostCoins = CoffeeCostCoins + MilkCostCoins + IceCostCoins;

        const float TableBaselineY = -108f;
        const float TagTopY = -116f;
        const float PropGlideDuration = 0.68f;
        const float BrewDuration = 1.35f;
        const float MaxCoffeeFillHeight = 88f;

        enum AnimKind
        {
            None = 0,
            Coffee = 1,
            Ice = 2,
            Milk = 3
        }

        MinigameStageShell shell;
        TMP_FontAsset uiBodyBold;

        // Top HUD strip
        TextMeshProUGUI hudCostText;
        TextMeshProUGUI hudEffectText;

        // Props + resting positions
        RectTransform propsLayerRt;
        RectTransform coffeePropRt;
        RectTransform icePropRt;
        RectTransform milkPropRt;
        RectTransform kettlePropRt;

        Vector2 coffeeHomePos;
        Vector2 iceHomePos;
        Vector2 milkHomePos;
        Vector2 kettleHomePos;

        // Bottom cream tags (visual highlight stays cleanly inside bottom tags)
        Image coffeeTagImg;
        Image iceTagImg;
        Image milkTagImg;
        Image cupTagImg;
        Image kettleTagImg;
        TextMeshProUGUI coffeeTagTitle;
        TextMeshProUGUI iceTagTitle;
        TextMeshProUGUI milkTagTitle;
        TextMeshProUGUI cupLabelTitle;
        TextMeshProUGUI cupLabelSub;

        // Center Phin + Glass layers
        GameObject phinCoffeeGrounds;
        GameObject cupMilkLayer;
        GameObject cupIceGroup;
        RectTransform cupCoffeeFillRt;
        RectTransform coffeeDripRt;
        GameObject waterStreamObj;
        Image ingredientPourFxImg;
        RectTransform ingredientPourFxRt;

        // Bottom control strip
        TextMeshProUGUI cupFeedbackText;
        Button coffeeButton;
        Button iceButton;
        Button milkButton;
        Button kettleButton;
        Button resetMixButton;
        Button brewDrinkButton;
        TextMeshProUGUI brewDrinkLabel;

        // State
        bool selectedCoffee;
        bool selectedMilk;
        bool selectedIce;
        bool visualCoffeeShown;
        bool visualMilkShown;
        bool visualIceShown;

        AnimKind activeAnim = AnimKind.None;
        float propAnimTimer;
        bool propMidRevealDone;

        bool isBrewing;
        float brewTimer;
        bool playing;
        bool waitingResult;

        public bool SelectedCoffee => selectedCoffee;
        public bool SelectedMilk => selectedMilk;
        public bool SelectedIce => selectedIce;
        public int TotalCostCoins =>
            (selectedCoffee ? CoffeeCostCoins : 0)
            + (selectedMilk ? MilkCostCoins : 0)
            + (selectedIce ? IceCostCoins : 0);
        public float TotalStaminaGain =>
            (selectedCoffee ? CoffeeStamina : 0f)
            + (selectedMilk ? MilkStamina : 0f)
            + (selectedIce ? IceStamina : 0f);
        public float TotalSanityGain =>
            (selectedCoffee ? CoffeeSanity : 0f)
            + (selectedMilk ? MilkSanity : 0f)
            + (selectedIce ? IceSanity : 0f);

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite coffeePhinSp, Sprite[] ingredientIcons,
            CharacterAppearanceCatalog catalog = null,
            Sprite stageBgSp = null, Sprite coffeeBagSp = null, Sprite iceBucketSp = null,
            Sprite milkCanSp = null, Sprite kettleSp = null,
            Sprite glassCupSp = null, Sprite phinTopSp = null)
        {
            uiBodyBold = bodyBold;

            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ11_DormCoffeeMaking",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.12f, 0.25f, 0.22f, 1f);
            shell.SetHeader("Q11 · PHA CHẾ CÀ PHÊ GÓC BẾP TRỌ",
                "Chọn Gói cà phê (-15 Xu) + Đá viên (-5 Xu) / Sữa đặc (-10 Xu) — vật sẽ tự bay vào ly rồi rót nước uống!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // 1. Full-stage first-person dorm countertop backdrop
            if (stageBgSp != null)
            {
                var bgImg = new GameObject("CoffeeStageBg", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                bgImg.transform.SetParent(stage, false);
                bgImg.sprite = stageBgSp;
                bgImg.preserveAspect = false;
                bgImg.raycastTarget = false;
                UiFactory.StretchFill(bgImg.rectTransform, 0f, 0f, 0f, 0f);
            }
            else
            {
                var wallFallback = UiFactory.CreatePanel("WallFallback", stage, new Color(0.12f, 0.29f, 0.27f, 1f), null, false);
                wallFallback.rectTransform.anchorMin = new Vector2(0f, 0.50f);
                wallFallback.rectTransform.anchorMax = Vector2.one;
                wallFallback.rectTransform.offsetMin = Vector2.zero;
                wallFallback.rectTransform.offsetMax = Vector2.zero;

                var deskFallback = UiFactory.CreatePanel("DeskFallback", stage, new Color(0.55f, 0.36f, 0.20f, 1f), null, false);
                deskFallback.rectTransform.anchorMin = Vector2.zero;
                deskFallback.rectTransform.anchorMax = new Vector2(1f, 0.52f);
                deskFallback.rectTransform.offsetMin = Vector2.zero;
                deskFallback.rectTransform.offsetMax = Vector2.zero;
            }

            // 2. Top Cozy Status Strip
            var topBar = UiFactory.CreatePanel("TopHudStrip", stage, new Color(0.14f, 0.09f, 0.06f, 0.90f), roundedSp, false);
            topBar.rectTransform.anchorMin = new Vector2(0.02f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(0.98f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            topBar.rectTransform.sizeDelta = new Vector2(0f, 38f);

            hudCostText = UiFactory.CreateText("HudCostText", topBar.transform, "Xu hiện có: -- · Chi phí pha: -0 Xu",
                bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.MidlineLeft);
            hudCostText.rectTransform.anchorMin = new Vector2(0f, 0f);
            hudCostText.rectTransform.anchorMax = new Vector2(0.52f, 1f);
            hudCostText.rectTransform.offsetMin = new Vector2(14f, 2f);
            hudCostText.rectTransform.offsetMax = new Vector2(-6f, -2f);

            hudEffectText = UiFactory.CreateText("HudEffectText", topBar.transform, "Hồi phục: +0 Thể lực · +0 Tinh thần",
                bodyBold, 14f, new Color(0.62f, 0.96f, 0.68f, 1f), TextAlignmentOptions.MidlineRight);
            hudEffectText.rectTransform.anchorMin = new Vector2(0.48f, 0f);
            hudEffectText.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudEffectText.rectTransform.offsetMin = new Vector2(6f, 2f);
            hudEffectText.rectTransform.offsetMax = new Vector2(-14f, -2f);

            // Dedicated layer keeping flying props behind Top/Bottom HUD bars
            var propsLayer = new GameObject("CountertopPropsLayer", typeof(RectTransform));
            propsLayer.transform.SetParent(stage, false);
            propsLayerRt = propsLayer.GetComponent<RectTransform>();
            UiFactory.StretchFill(propsLayerRt, 0f, 0f, 0f, 0f);

            // 3. Soft oval shadows & symmetrical cream label tags across all 5 slots
            BuildSlotShadowAndTag(propsLayerRt, "SlotCoffee", -332f, 92f, 146f, sectionBoxSp,
                "Gói cà phê [1]", $"-{CoffeeCostCoins} Xu · +{CoffeeStamina:0} TL",
                ToggleCoffee, out coffeeTagImg, out coffeeTagTitle, out _);

            BuildSlotShadowAndTag(propsLayerRt, "SlotIce", -172f, 90f, 140f, sectionBoxSp,
                "Đá viên [2]", $"-{IceCostCoins} Xu · +{IceSanity:0} TT",
                ToggleIce, out iceTagImg, out iceTagTitle, out _);

            BuildSlotShadowAndTag(propsLayerRt, "SlotCup", 0f, 94f, 172f, sectionBoxSp,
                "Ly thủy tinh trống", "Bấm [1] Gói cà phê trước",
                null, out cupTagImg, out cupLabelTitle, out cupLabelSub);

            BuildSlotShadowAndTag(propsLayerRt, "SlotMilk", 172f, 84f, 148f, sectionBoxSp,
                "Sữa đặc [3]", $"-{MilkCostCoins} Xu · +{MilkStamina:0}TL +{MilkSanity:0}TT",
                ToggleMilk, out milkTagImg, out milkTagTitle, out _);

            BuildSlotShadowAndTag(propsLayerRt, "SlotKettle", 332f, 96f, 144f, sectionBoxSp,
                "Ấm nước [Space]", "Bấm để rót & uống",
                BrewAndDrink, out kettleTagImg, out _, out _);

            // 4. Centerpiece: Ribbed Glass + Aluminum Phin + Live liquid layers (x = 0)
            BuildCenterPhinAndGlass(propsLayerRt, glassCupSp, phinTopSp, coffeePhinSp, sectionBoxSp, roundedSp);

            // 5. Animated pour FX stream/particles positioned cleanly above center Phin/Glass
            var pourFx = UiFactory.CreatePanel("IngredientPourFx", propsLayerRt, Color.white, roundedSp, false);
            pourFx.rectTransform.anchorMin = pourFx.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            pourFx.rectTransform.anchoredPosition = new Vector2(0f, 64f);
            pourFx.rectTransform.sizeDelta = new Vector2(12f, 44f);
            ingredientPourFxImg = pourFx;
            ingredientPourFxRt = pourFx.rectTransform;
            ingredientPourFxImg.gameObject.SetActive(false);

            // 6. Four movable props sitting cleanly on TableBaselineY (NO green squares, NO arms)
            Sprite bagSprite = coffeeBagSp != null ? coffeeBagSp : (ingredientIcons != null && ingredientIcons.Length > 0 ? ingredientIcons[0] : null);
            Sprite milkSprite = milkCanSp != null ? milkCanSp : (ingredientIcons != null && ingredientIcons.Length > 1 ? ingredientIcons[1] : null);
            Sprite iceSprite = iceBucketSp != null ? iceBucketSp : (ingredientIcons != null && ingredientIcons.Length > 2 ? ingredientIcons[2] : null);

            coffeeHomePos = new Vector2(-332f, TableBaselineY + 56f);
            iceHomePos = new Vector2(-172f, TableBaselineY + 48f);
            milkHomePos = new Vector2(172f, TableBaselineY + 53f);
            kettleHomePos = new Vector2(332f, TableBaselineY + 48f);

            coffeeButton = BuildMovableProp(propsLayerRt, "PropCoffeeBag", coffeeHomePos, new Vector2(96f, 112f),
                bagSprite, new Color(0.58f, 0.39f, 0.24f, 1f), ToggleCoffee, out coffeePropRt);

            iceButton = BuildMovableProp(propsLayerRt, "PropIceBucket", iceHomePos, new Vector2(96f, 96f),
                iceSprite, new Color(0.68f, 0.85f, 0.94f, 1f), ToggleIce, out icePropRt);

            milkButton = BuildMovableProp(propsLayerRt, "PropMilkCan", milkHomePos, new Vector2(86f, 106f),
                milkSprite, new Color(0.24f, 0.48f, 0.78f, 1f), ToggleMilk, out milkPropRt);

            BuildPouringKettleProp(propsLayerRt, kettleSp, roundedSp);

            // 7. Bottom Control Strip
            var bottomBar = UiFactory.CreatePanel("BottomActionBar", stage, new Color(0.14f, 0.09f, 0.06f, 0.92f), roundedSp, false);
            bottomBar.rectTransform.anchorMin = new Vector2(0.02f, 0f);
            bottomBar.rectTransform.anchorMax = new Vector2(0.98f, 0f);
            bottomBar.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomBar.rectTransform.anchoredPosition = new Vector2(0f, 10f);
            bottomBar.rectTransform.sizeDelta = new Vector2(0f, 50f);

            cupFeedbackText = UiFactory.CreateText("CupFeedback", bottomBar.transform,
                "Chọn món [1][2][3] (tự bay vào ly) -> bấm Ấm nước [Space]!",
                bodyBold, 12.8f, new Color(0.98f, 0.92f, 0.78f, 1f), TextAlignmentOptions.MidlineLeft);
            cupFeedbackText.rectTransform.anchorMin = new Vector2(0f, 0f);
            cupFeedbackText.rectTransform.anchorMax = new Vector2(0.55f, 1f);
            cupFeedbackText.rectTransform.offsetMin = new Vector2(14f, 2f);
            cupFeedbackText.rectTransform.offsetMax = new Vector2(-6f, -2f);

            resetMixButton = UiFactory.CreateCozyButton("BtnResetMix", bottomBar.transform, "Chọn lại",
                bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13f, 1.35f, true);
            var rmRt = resetMixButton.GetComponent<RectTransform>();
            rmRt.anchorMin = new Vector2(0.56f, 0.12f);
            rmRt.anchorMax = new Vector2(0.685f, 0.88f);
            rmRt.offsetMin = Vector2.zero;
            rmRt.offsetMax = Vector2.zero;
            resetMixButton.onClick.AddListener(ResetSelections);

            brewDrinkButton = UiFactory.CreateCozyButton("BtnBrewDrink", bottomBar.transform, "RÓT NƯỚC & UỐNG [Space]",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out brewDrinkLabel, 12.5f, 1.35f, true);
            var bdRt = brewDrinkButton.GetComponent<RectTransform>();
            bdRt.anchorMin = new Vector2(0.695f, 0.12f);
            bdRt.anchorMax = new Vector2(0.985f, 0.88f);
            bdRt.offsetMin = Vector2.zero;
            bdRt.offsetMax = Vector2.zero;
            brewDrinkButton.onClick.AddListener(BrewAndDrink);
        }

        void BuildSlotShadowAndTag(
            RectTransform parent, string slotName, float centerX, float shadowW, float tagW, Sprite sectionBoxSp,
            string initTitle, string initSub, UnityEngine.Events.UnityAction onClick,
            out Image tagBg, out TextMeshProUGUI titleTxt, out TextMeshProUGUI subTxt)
        {
            // Subtle contact shadow sitting right at TableBaselineY
            var sh = UiFactory.CreatePanel(slotName + "_Shadow", parent, new Color(0.18f, 0.10f, 0.04f, 0.34f), null, false);
            sh.rectTransform.anchorMin = sh.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            sh.rectTransform.anchoredPosition = new Vector2(centerX, TableBaselineY + 2f);
            sh.rectTransform.sizeDelta = new Vector2(shadowW, 14f);

            tagBg = UiFactory.CreatePanel(slotName + "_Tag", parent, new Color(0.98f, 0.94f, 0.82f, 0.97f), sectionBoxSp, onClick != null, 1.5f);
            tagBg.rectTransform.anchorMin = tagBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tagBg.rectTransform.pivot = new Vector2(0.5f, 1f);
            tagBg.rectTransform.anchoredPosition = new Vector2(centerX, TagTopY);
            tagBg.rectTransform.sizeDelta = new Vector2(tagW, 44f);

            titleTxt = UiFactory.CreateText("Title", tagBg.transform, initTitle, uiBodyBold, 12.2f, UiTheme.WoodBrown, TextAlignmentOptions.Top);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.46f);
            titleTxt.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            titleTxt.rectTransform.offsetMin = new Vector2(4f, 0f);
            titleTxt.rectTransform.offsetMax = new Vector2(-4f, -2f);

            subTxt = UiFactory.CreateText("Sub", tagBg.transform, initSub, uiBodyBold, 10.6f, UiTheme.NavyKhtn, TextAlignmentOptions.Bottom);
            subTxt.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            subTxt.rectTransform.anchorMax = new Vector2(1f, 0.52f);
            subTxt.rectTransform.offsetMin = new Vector2(4f, 2f);
            subTxt.rectTransform.offsetMax = new Vector2(-4f, 0f);

            if (onClick != null)
            {
                var btn = tagBg.gameObject.AddComponent<Button>();
                btn.targetGraphic = tagBg;
                btn.onClick.AddListener(onClick);
            }
        }

        void BuildCenterPhinAndGlass(RectTransform parent, Sprite glassCupSp, Sprite phinTopSp, Sprite coffeePhinSp, Sprite sectionBoxSp, Sprite roundedSp)
        {
            var centerRoot = new GameObject("CenterBrewGlass", typeof(RectTransform));
            centerRoot.transform.SetParent(parent, false);
            var rt = centerRoot.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, TableBaselineY - 2f);
            rt.sizeDelta = new Vector2(140f, 224f);

            // Liquid area aligned cleanly inside ribbed glass interior (behind glassCupSp!)
            var liquidBox = UiFactory.CreatePanel("LiquidArea", centerRoot.transform, new Color(1f, 1f, 1f, 0f), null, false);
            liquidBox.rectTransform.anchorMin = liquidBox.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            liquidBox.rectTransform.pivot = new Vector2(0.5f, 0f);
            liquidBox.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            liquidBox.rectTransform.sizeDelta = new Vector2(68f, 114f);

            // Rich espresso fill layer (crisp rectangular liquid fill inside glass)
            var coffeeFill = UiFactory.CreatePanel("CoffeeFill", liquidBox.transform, new Color(0.22f, 0.10f, 0.04f, 0.96f), null, false);
            coffeeFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            coffeeFill.rectTransform.anchorMax = new Vector2(1f, 0f);
            coffeeFill.rectTransform.pivot = new Vector2(0.5f, 0f);
            coffeeFill.rectTransform.anchoredPosition = Vector2.zero;
            coffeeFill.rectTransform.sizeDelta = new Vector2(0f, 0f);
            cupCoffeeFillRt = coffeeFill.rectTransform;

            // Condensed milk layer sitting visibly at the bottom of the glass
            var milkLayer = UiFactory.CreatePanel("MilkLayer", liquidBox.transform, new Color(0.96f, 0.89f, 0.70f, 0.98f), null, false);
            milkLayer.rectTransform.anchorMin = new Vector2(0f, 0f);
            milkLayer.rectTransform.anchorMax = new Vector2(1f, 0f);
            milkLayer.rectTransform.pivot = new Vector2(0.5f, 0f);
            milkLayer.rectTransform.anchoredPosition = Vector2.zero;
            milkLayer.rectTransform.sizeDelta = new Vector2(-4f, 25f);
            cupMilkLayer = milkLayer.gameObject;
            cupMilkLayer.SetActive(false);

            // Three crisp square pale-blue ice cubes floating near top of glass
            cupIceGroup = new GameObject("IceCubesGroup", typeof(RectTransform));
            cupIceGroup.transform.SetParent(liquidBox.transform, false);
            UiFactory.StretchFill(cupIceGroup.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            Vector2[] cubePos = { new Vector2(-13f, 20f), new Vector2(12f, 24f), new Vector2(-1f, 2f) };
            float[] cubeRot = { -8f, 12f, 3f };
            for (int c = 0; c < cubePos.Length; c++)
            {
                var cube = UiFactory.CreatePanel($"IceCube_{c}", cupIceGroup.transform, new Color(0.84f, 0.96f, 1f, 0.92f), null, false);
                cube.rectTransform.anchorMin = cube.rectTransform.anchorMax = new Vector2(0.5f, 0.56f);
                cube.rectTransform.anchoredPosition = cubePos[c];
                cube.rectTransform.sizeDelta = new Vector2(18f, 18f);
                cube.rectTransform.localEulerAngles = new Vector3(0f, 0f, cubeRot[c]);
                var cOut = cube.gameObject.AddComponent<Outline>();
                cOut.effectColor = new Color(0.41f, 0.65f, 0.78f, 0.95f);
                cOut.effectDistance = new Vector2(1.5f, -1.5f);
            }
            cupIceGroup.SetActive(false);

            // Ribbed Glass outer frame overlay (matching 32-bit Hi-Bit pixel art)
            if (glassCupSp != null)
            {
                var glassImg = new GameObject("GlassSprite", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                glassImg.transform.SetParent(centerRoot.transform, false);
                glassImg.sprite = glassCupSp;
                glassImg.preserveAspect = true;
                glassImg.raycastTarget = false;
                glassImg.rectTransform.anchorMin = glassImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                glassImg.rectTransform.pivot = new Vector2(0.5f, 0f);
                glassImg.rectTransform.anchoredPosition = Vector2.zero;
                glassImg.rectTransform.sizeDelta = new Vector2(128f, 144f);
            }
            else
            {
                var glassFrame = UiFactory.CreatePanel("GlassFallback", centerRoot.transform, new Color(0.80f, 0.88f, 0.94f, 0.34f), roundedSp, false);
                glassFrame.rectTransform.anchorMin = glassFrame.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                glassFrame.rectTransform.pivot = new Vector2(0.5f, 0f);
                glassFrame.rectTransform.anchoredPosition = new Vector2(0f, 2f);
                glassFrame.rectTransform.sizeDelta = new Vector2(92f, 132f);
            }

            // Dripping coffee drop falling from Phin bottom into glass
            var drip = UiFactory.CreatePanel("CoffeeDrip", centerRoot.transform, new Color(0.24f, 0.11f, 0.05f, 1f), roundedSp, false);
            drip.rectTransform.anchorMin = drip.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            drip.rectTransform.anchoredPosition = new Vector2(0f, 122f);
            drip.rectTransform.sizeDelta = new Vector2(7f, 14f);
            coffeeDripRt = drip.rectTransform;
            coffeeDripRt.gameObject.SetActive(false);

            // Ground coffee layer resting inside top rim of Phin
            var grounds = UiFactory.CreatePanel("PhinCoffeeGrounds", centerRoot.transform, new Color(0.25f, 0.13f, 0.06f, 0.98f), roundedSp, false);
            grounds.rectTransform.anchorMin = grounds.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            grounds.rectTransform.anchoredPosition = new Vector2(0f, 196f);
            grounds.rectTransform.sizeDelta = new Vector2(56f, 8f);
            phinCoffeeGrounds = grounds.gameObject;
            phinCoffeeGrounds.SetActive(false);

            // Crisp Aluminum Phin resting directly on glass rim (height 144 -> Phin bottom at ~136)
            Sprite resolvedPhin = phinTopSp != null ? phinTopSp : coffeePhinSp;
            if (resolvedPhin != null)
            {
                var phinImg = new GameObject("PhinSprite", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                phinImg.transform.SetParent(centerRoot.transform, false);
                phinImg.sprite = resolvedPhin;
                phinImg.preserveAspect = true;
                phinImg.raycastTarget = false;
                phinImg.rectTransform.anchorMin = phinImg.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                phinImg.rectTransform.pivot = new Vector2(0.5f, 0f);
                phinImg.rectTransform.anchoredPosition = new Vector2(0f, 134f);
                phinImg.rectTransform.sizeDelta = new Vector2(128f, 72f);
            }
            else
            {
                var phinCup = UiFactory.CreatePanel("PhinCupFallback", centerRoot.transform, new Color(0.74f, 0.78f, 0.82f, 1f), roundedSp, false);
                phinCup.rectTransform.anchorMin = phinCup.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                phinCup.rectTransform.pivot = new Vector2(0.5f, 0f);
                phinCup.rectTransform.anchoredPosition = new Vector2(0f, 136f);
                phinCup.rectTransform.sizeDelta = new Vector2(88f, 58f);
            }

            // Clean "Phin" pill centered cleanly above the Phin
            var phinBadge = UiFactory.CreatePanel("PhinBadge", centerRoot.transform, new Color(0.98f, 0.94f, 0.82f, 0.97f), sectionBoxSp, false, 1.5f);
            phinBadge.rectTransform.anchorMin = phinBadge.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            phinBadge.rectTransform.anchoredPosition = new Vector2(0f, 224f);
            phinBadge.rectTransform.sizeDelta = new Vector2(72f, 24f);
            var phinTxt = UiFactory.CreateText("PhinTxt", phinBadge.transform, "Phin", uiBodyBold, 12f, UiTheme.WoodBrown, TextAlignmentOptions.Center);
            UiFactory.StretchFill(phinTxt.rectTransform, 2f, 1f, 2f, 1f);
        }

        Button BuildMovableProp(
            RectTransform parent, string name, Vector2 homePos, Vector2 size,
            Sprite propSprite, Color fallbackColor, UnityEngine.Events.UnityAction onClick,
            out RectTransform propRt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = propSprite;
            img.preserveAspect = true;
            img.color = propSprite != null ? Color.white : fallbackColor;

            propRt = img.rectTransform;
            propRt.anchorMin = propRt.anchorMax = new Vector2(0.5f, 0.5f);
            propRt.pivot = new Vector2(0.5f, 0.5f);
            propRt.anchoredPosition = homePos;
            propRt.sizeDelta = size;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            return btn;
        }

        void BuildPouringKettleProp(RectTransform parent, Sprite kettleSp, Sprite roundedSp)
        {
            var kettleObj = new GameObject("PropKettle", typeof(RectTransform), typeof(Image));
            kettleObj.transform.SetParent(parent, false);
            var kettleImg = kettleObj.GetComponent<Image>();
            kettleImg.sprite = kettleSp;
            kettleImg.preserveAspect = true;
            kettleImg.color = kettleSp != null ? Color.white : new Color(0.82f, 0.24f, 0.18f, 1f);

            kettlePropRt = kettleImg.rectTransform;
            kettlePropRt.anchorMin = kettlePropRt.anchorMax = new Vector2(0.5f, 0.5f);
            kettlePropRt.pivot = new Vector2(0.5f, 0.5f);
            kettlePropRt.anchoredPosition = kettleHomePos;
            kettlePropRt.sizeDelta = new Vector2(116f, 98f);

            // Animated sparkling water stream extending cleanly from spout tip down into Phin
            var stream = UiFactory.CreatePanel("HotWaterStream", kettlePropRt, new Color(0.75f, 0.92f, 1f, 0.92f), roundedSp, false);
            stream.rectTransform.anchorMin = stream.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            stream.rectTransform.anchoredPosition = new Vector2(-68f, -24f);
            stream.rectTransform.sizeDelta = new Vector2(7f, 44f);
            stream.rectTransform.localEulerAngles = new Vector3(0f, 0f, -20f);
            waterStreamObj = stream.gameObject;
            waterStreamObj.SetActive(false);

            kettleButton = kettleObj.AddComponent<Button>();
            kettleButton.targetGraphic = kettleImg;
            kettleButton.onClick.AddListener(BrewAndDrink);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            selectedCoffee = false;
            selectedMilk = false;
            selectedIce = false;
            visualCoffeeShown = false;
            visualMilkShown = false;
            visualIceShown = false;
            activeAnim = AnimKind.None;
            propAnimTimer = 0f;
            propMidRevealDone = false;
            isBrewing = false;
            brewTimer = 0f;
            playing = false;
            waitingResult = false;

            SnapAllPropsHome();
            if (cupCoffeeFillRt != null) cupCoffeeFillRt.sizeDelta = new Vector2(0f, 0f);
            if (waterStreamObj != null) waterStreamObj.SetActive(false);
            if (coffeeDripRt != null) coffeeDripRt.gameObject.SetActive(false);
            if (ingredientPourFxImg != null) ingredientPourFxImg.gameObject.SetActive(false);

            RefreshBrewUi();

            shell.ShowIntro(
                "PHA CHẾ CÀ PHÊ GÓC BẾP TRỌ",
                $"Tự pha ly cà phê theo túi tiền và sở thích:\n" +
                $"- [1] <b>Gói cà phê</b> (bắt buộc): -{CoffeeCostCoins} Xu · +{CoffeeStamina:0} Thể lực\n" +
                $"- [2] <b>Đá viên</b> (tùy chọn): -{IceCostCoins} Xu · +{IceSanity:0} Tinh thần\n" +
                $"- [3] <b>Sữa đặc</b> (tùy chọn): -{MilkCostCoins} Xu · +{MilkStamina:0} Thể lực · +{MilkSanity:0} Tinh thần\n\n" +
                $"Chọn món nào thì món đó tự bay vào ly! Sau đó bấm <b>Ấm nước [Space]</b> để rót & thưởng thức.",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
            RefreshBrewUi();
        }

        void Update()
        {
            if (!IsRunning) return;
            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }
            if (!playing || waitingResult) return;

            if (activeAnim != AnimKind.None)
                UpdatePropGlideAnimation(Time.deltaTime);

            if (isBrewing)
            {
                UpdateBrewAnimation(Time.deltaTime);
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) ToggleCoffee();
            else if (Input.GetKeyDown(KeyCode.Alpha2)) ToggleIce();
            else if (Input.GetKeyDown(KeyCode.Alpha3)) ToggleMilk();
            else if (Input.GetKeyDown(KeyCode.R)) ResetSelections();
            else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) BrewAndDrink();
        }

        void UpdatePropGlideAnimation(float dt)
        {
            propAnimTimer += dt;
            float u = Mathf.Clamp01(propAnimTimer / PropGlideDuration);

            RectTransform targetRt = GetPropRt(activeAnim);
            Vector2 homePos = GetPropHomePos(activeAnim);
            bool fromLeft = activeAnim == AnimKind.Coffee || activeAnim == AnimKind.Ice;
            Vector2 pourPos = fromLeft ? new Vector2(-46f, 92f) : new Vector2(46f, 84f);
            float pourAngle = fromLeft ? -34f : 34f;

            if (targetRt != null)
            {
                if (u < 0.34f)
                {
                    float a = Mathf.SmoothStep(0f, 1f, u / 0.34f);
                    Vector2 pos = Vector2.Lerp(homePos, pourPos, a);
                    pos.y += Mathf.Sin(a * Mathf.PI) * 32f;
                    targetRt.anchoredPosition = pos;
                    targetRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, pourAngle * 0.7f, a));
                }
                else if (u < 0.66f)
                {
                    float p = (u - 0.34f) / 0.32f;
                    targetRt.anchoredPosition = pourPos + new Vector2(0f, Mathf.Sin(p * Mathf.PI) * -4f);
                    targetRt.localEulerAngles = new Vector3(0f, 0f, pourAngle);

                    if (ingredientPourFxImg != null)
                    {
                        ingredientPourFxImg.gameObject.SetActive(true);
                        ingredientPourFxImg.color = GetPourFxColor(activeAnim);
                        ingredientPourFxRt.anchoredPosition = new Vector2(0f, Mathf.Lerp(68f, 24f, p));
                        ingredientPourFxRt.sizeDelta = activeAnim == AnimKind.Ice ? new Vector2(18f, 18f) : new Vector2(10f, 44f);
                    }

                    if (!propMidRevealDone && u >= 0.46f)
                    {
                        propMidRevealDone = true;
                        RevealVisualFor(activeAnim, true);
                        RefreshBrewUi();
                    }
                }
                else
                {
                    if (ingredientPourFxImg != null) ingredientPourFxImg.gameObject.SetActive(false);
                    float b = Mathf.SmoothStep(0f, 1f, (u - 0.66f) / 0.34f);
                    targetRt.anchoredPosition = Vector2.Lerp(pourPos, homePos, b);
                    targetRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(pourAngle, 0f, b));
                }
            }

            if (u >= 1f)
            {
                if (ingredientPourFxImg != null) ingredientPourFxImg.gameObject.SetActive(false);
                if (targetRt != null)
                {
                    targetRt.anchoredPosition = homePos;
                    targetRt.localEulerAngles = Vector3.zero;
                }
                RevealVisualFor(activeAnim, true);
                activeAnim = AnimKind.None;
                RefreshBrewUi();
            }
        }

        void UpdateBrewAnimation(float dt)
        {
            brewTimer += dt;
            float t = Mathf.Clamp01(brewTimer / BrewDuration);
            Vector2 pourPos = new Vector2(88f, 94f);

            if (kettlePropRt != null)
            {
                if (t < 0.24f)
                {
                    float a = Mathf.SmoothStep(0f, 1f, t / 0.24f);
                    Vector2 pos = Vector2.Lerp(kettleHomePos, pourPos, a);
                    pos.y += Mathf.Sin(a * Mathf.PI) * 34f;
                    kettlePropRt.anchoredPosition = pos;
                    kettlePropRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(0f, 16f, a));
                }
                else if (t < 0.88f)
                {
                    float bob = Mathf.Sin((t - 0.24f) * 14f) * 2f;
                    kettlePropRt.anchoredPosition = pourPos + new Vector2(0f, bob);
                    kettlePropRt.localEulerAngles = new Vector3(0f, 0f, 18f);
                }
                else
                {
                    float b = Mathf.SmoothStep(0f, 1f, (t - 0.88f) / 0.12f);
                    kettlePropRt.anchoredPosition = Vector2.Lerp(pourPos, kettleHomePos, b);
                    kettlePropRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Lerp(18f, 0f, b));
                }
            }

            if (waterStreamObj != null)
                waterStreamObj.SetActive(t >= 0.22f && t < 0.84f);

            if (coffeeDripRt != null)
            {
                coffeeDripRt.gameObject.SetActive(t > 0.28f && t < 0.94f);
                float dripY = Mathf.Lerp(122f, 52f, Mathf.Repeat((brewTimer - 0.28f) * 3.0f, 1f));
                coffeeDripRt.anchoredPosition = new Vector2(0f, dripY);
            }

            if (cupCoffeeFillRt != null)
            {
                float fillT = Mathf.Clamp01((t - 0.28f) / 0.66f);
                cupCoffeeFillRt.sizeDelta = new Vector2(0f, Mathf.Lerp(0f, MaxCoffeeFillHeight, fillT));
            }

            if (t >= 1f)
            {
                isBrewing = false;
                if (waterStreamObj != null) waterStreamObj.SetActive(false);
                if (coffeeDripRt != null) coffeeDripRt.gameObject.SetActive(false);
                if (kettlePropRt != null)
                {
                    kettlePropRt.anchoredPosition = kettleHomePos;
                    kettlePropRt.localEulerAngles = Vector3.zero;
                }
                FinishBrewAndDrink();
            }
        }

        public void ToggleCoffee() => TryToggleIngredient(AnimKind.Coffee, ref selectedCoffee, ref visualCoffeeShown, CoffeeCostCoins, "Gói cà phê");
        public void ToggleIce() => TryToggleIngredient(AnimKind.Ice, ref selectedIce, ref visualIceShown, IceCostCoins, "Đá viên");
        public void ToggleMilk() => TryToggleIngredient(AnimKind.Milk, ref selectedMilk, ref visualMilkShown, MilkCostCoins, "Sữa đặc");

        void TryToggleIngredient(AnimKind kind, ref bool flag, ref bool visualFlag, int itemCost, string label)
        {
            if (!playing || waitingResult || isBrewing) return;

            FinishPendingPropAnimImmediately();

            if (!flag)
            {
                int coins = PlayerStatsManager.EnsureInstance().Coins;
                int newCost = TotalCostCoins + itemCost;
                if (coins < newCost)
                {
                    shell.TriggerShake(4.5f, 0.14f);
                    SetFeedback($"Không đủ Xu để thêm {label} (cần {newCost} Xu, hiện có {coins} Xu)!", UiTheme.ErrorText);
                    return;
                }
                flag = true;
                visualFlag = false;
                activeAnim = kind;
                propAnimTimer = 0f;
                propMidRevealDone = false;
                GetPropRt(kind)?.SetAsLastSibling();
                SetFeedback($"Đang cho {label} vào ly (-{itemCost} Xu)...", new Color(0.62f, 0.96f, 0.68f, 1f));
            }
            else
            {
                flag = false;
                visualFlag = false;
                SetFeedback($"Đã bỏ {label} khỏi ly.", new Color(0.98f, 0.92f, 0.78f, 1f));
            }

            RefreshBrewUi();
        }

        void ResetSelections()
        {
            if (!playing || waitingResult || isBrewing) return;
            activeAnim = AnimKind.None;
            selectedCoffee = false;
            selectedMilk = false;
            selectedIce = false;
            visualCoffeeShown = false;
            visualMilkShown = false;
            visualIceShown = false;
            SnapAllPropsHome();
            if (cupCoffeeFillRt != null) cupCoffeeFillRt.sizeDelta = new Vector2(0f, 0f);
            if (ingredientPourFxImg != null) ingredientPourFxImg.gameObject.SetActive(false);
            SetFeedback("Đã đặt lại ly trống. Bấm [1] Gói cà phê trước khi rót nước!", new Color(0.98f, 0.92f, 0.78f, 1f));
            RefreshBrewUi();
        }

        public void BrewAndDrink()
        {
            if (!playing || waitingResult || isBrewing) return;

            FinishPendingPropAnimImmediately();

            if (!selectedCoffee)
            {
                shell.TriggerShake(4.5f, 0.14f);
                SetFeedback("Bạn cần chọn [1] Gói cà phê bỏ vào Phin trước!", UiTheme.ErrorText);
                return;
            }

            int coins = PlayerStatsManager.EnsureInstance().Coins;
            int cost = TotalCostCoins;
            if (coins < cost)
            {
                shell.TriggerShake(4.5f, 0.14f);
                SetFeedback($"Không đủ Xu để pha ({cost} Xu, hiện có {coins} Xu)!", UiTheme.ErrorText);
                return;
            }

            isBrewing = true;
            brewTimer = 0f;
            kettlePropRt?.SetAsLastSibling();
            SetButtonsInteractable(false);
            SetFeedback($"Đang rót nước sôi pha {GetCurrentDrinkName()}...", UiTheme.BannerGold);
        }

        public void PrepareShowcaseForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            activeAnim = AnimKind.None;
            isBrewing = false;
            SnapAllPropsHome();
            selectedCoffee = true;
            selectedMilk = true;
            selectedIce = true;
            visualCoffeeShown = true;
            visualMilkShown = true;
            visualIceShown = true;
            if (cupCoffeeFillRt != null)
                cupCoffeeFillRt.sizeDelta = new Vector2(0f, MaxCoffeeFillHeight);
            RefreshBrewUi();
            SetFeedback("Đã chọn đủ Cà phê + Đá + Sữa — bấm Ấm nước [Space] để pha!", new Color(0.62f, 0.96f, 0.68f, 1f));
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();

            activeAnim = AnimKind.None;
            SnapAllPropsHome();

            int coins = PlayerStatsManager.EnsureInstance().Coins;
            selectedCoffee = coins >= CoffeeCostCoins;
            selectedMilk = selectedCoffee && coins >= CoffeeCostCoins + MilkCostCoins;
            selectedIce = selectedCoffee && coins >= (selectedMilk ? CoffeeCostCoins + MilkCostCoins + IceCostCoins : CoffeeCostCoins + IceCostCoins);
            visualCoffeeShown = selectedCoffee;
            visualMilkShown = selectedMilk;
            visualIceShown = selectedIce;

            isBrewing = false;
            if (cupCoffeeFillRt != null && selectedCoffee)
                cupCoffeeFillRt.sizeDelta = new Vector2(0f, MaxCoffeeFillHeight);

            RefreshBrewUi();
            if (selectedCoffee)
            {
                FinishBrewAndDrink();
                shell?.ConfirmResultForTesting();
            }
            else
            {
                CancelMinigame();
            }
        }

        void FinishPendingPropAnimImmediately()
        {
            if (activeAnim == AnimKind.None) return;
            var rt = GetPropRt(activeAnim);
            if (rt != null)
            {
                rt.anchoredPosition = GetPropHomePos(activeAnim);
                rt.localEulerAngles = Vector3.zero;
            }
            RevealVisualFor(activeAnim, true);
            activeAnim = AnimKind.None;
            if (ingredientPourFxImg != null) ingredientPourFxImg.gameObject.SetActive(false);
        }

        void SnapAllPropsHome()
        {
            ResetTransform(coffeePropRt, coffeeHomePos);
            ResetTransform(icePropRt, iceHomePos);
            ResetTransform(milkPropRt, milkHomePos);
            ResetTransform(kettlePropRt, kettleHomePos);
        }

        static void ResetTransform(RectTransform rt, Vector2 pos)
        {
            if (rt == null) return;
            rt.anchoredPosition = pos;
            rt.localEulerAngles = Vector3.zero;
        }

        RectTransform GetPropRt(AnimKind kind) => kind switch
        {
            AnimKind.Coffee => coffeePropRt,
            AnimKind.Ice => icePropRt,
            AnimKind.Milk => milkPropRt,
            _ => null
        };

        Vector2 GetPropHomePos(AnimKind kind) => kind switch
        {
            AnimKind.Coffee => coffeeHomePos,
            AnimKind.Ice => iceHomePos,
            AnimKind.Milk => milkHomePos,
            _ => Vector2.zero
        };

        static Color GetPourFxColor(AnimKind kind) => kind switch
        {
            AnimKind.Coffee => new Color(0.28f, 0.14f, 0.06f, 0.95f),
            AnimKind.Ice => new Color(0.76f, 0.93f, 1f, 0.95f),
            AnimKind.Milk => new Color(0.97f, 0.92f, 0.76f, 0.96f),
            _ => Color.white
        };

        void RevealVisualFor(AnimKind kind, bool shown)
        {
            if (kind == AnimKind.Coffee) visualCoffeeShown = shown;
            else if (kind == AnimKind.Ice) visualIceShown = shown;
            else if (kind == AnimKind.Milk) visualMilkShown = shown;
        }

        void RefreshBrewUi()
        {
            int coins = PlayerStatsManager.EnsureInstance().Coins;
            int cost = TotalCostCoins;
            float stam = TotalStaminaGain;
            float san = TotalSanityGain;

            if (hudCostText != null)
                hudCostText.text = $"Xu hiện có: {coins} Xu · Chi phí pha: -{cost} Xu";
            if (hudEffectText != null)
                hudEffectText.text = $"Hồi phục: +{stam:0} Thể lực · +{san:0} Tinh thần";

            UpdateTagVisual(coffeeTagImg, coffeeTagTitle, "Gói cà phê [1]", selectedCoffee);
            UpdateTagVisual(iceTagImg, iceTagTitle, "Đá viên [2]", selectedIce);
            UpdateTagVisual(milkTagImg, milkTagTitle, "Sữa đặc [3]", selectedMilk);

            if (phinCoffeeGrounds != null) phinCoffeeGrounds.SetActive(visualCoffeeShown);
            if (cupMilkLayer != null) cupMilkLayer.SetActive(visualMilkShown);
            if (cupIceGroup != null) cupIceGroup.SetActive(visualIceShown);

            string drinkName = GetCurrentDrinkName();
            if (cupLabelTitle != null)
            {
                cupLabelTitle.text = drinkName;
                cupLabelTitle.color = selectedCoffee ? new Color(0.10f, 0.45f, 0.20f, 1f) : UiTheme.WoodBrown;
            }
            if (cupTagImg != null)
            {
                cupTagImg.color = selectedCoffee
                    ? new Color(0.88f, 0.98f, 0.84f, 0.98f)
                    : new Color(0.98f, 0.94f, 0.82f, 0.97f);
            }
            if (cupLabelSub != null)
            {
                cupLabelSub.text = selectedCoffee
                    ? $"-{cost} Xu · +{stam:0} TL · +{san:0} TT"
                    : "Bấm [1] Gói cà phê trước";
            }

            if (brewDrinkLabel != null)
            {
                brewDrinkLabel.text = selectedCoffee
                    ? $"RÓT NƯỚC & UỐNG (-{cost} Xu)"
                    : "CHỌN CÀ PHÊ [1] TRƯỚC";
            }

            SetButtonsInteractable(!isBrewing);
            if (brewDrinkButton != null)
                brewDrinkButton.interactable = !isBrewing && selectedCoffee && coins >= cost;
        }

        static void UpdateTagVisual(Image tagImg, TextMeshProUGUI titleTxt, string baseLabel, bool active)
        {
            if (tagImg != null)
            {
                tagImg.color = active
                    ? new Color(0.88f, 0.98f, 0.84f, 0.98f)
                    : new Color(0.98f, 0.94f, 0.82f, 0.97f);
            }
            if (titleTxt != null)
            {
                titleTxt.text = active ? $"[OK] {baseLabel}" : baseLabel;
                titleTxt.color = active ? new Color(0.10f, 0.45f, 0.20f, 1f) : UiTheme.WoodBrown;
            }
        }

        void SetButtonsInteractable(bool interactable)
        {
            if (coffeeButton != null) coffeeButton.interactable = interactable;
            if (iceButton != null) iceButton.interactable = interactable;
            if (milkButton != null) milkButton.interactable = interactable;
            if (kettleButton != null) kettleButton.interactable = interactable;
            if (resetMixButton != null) resetMixButton.interactable = interactable;
        }

        void SetFeedback(string message, Color color)
        {
            if (cupFeedbackText == null) return;
            cupFeedbackText.text = message;
            cupFeedbackText.color = color;
        }

        string GetCurrentDrinkName()
        {
            if (!selectedCoffee)
                return (selectedMilk || selectedIce) ? "Thiếu Gói cà phê" : "Ly thủy tinh trống";
            if (selectedMilk && selectedIce) return "Cà phê sữa đá";
            if (selectedMilk) return "Cà phê sữa nóng";
            if (selectedIce) return "Cà phê đen đá";
            return "Cà phê đen nóng";
        }

        void FinishBrewAndDrink()
        {
            playing = false;
            waitingResult = true;

            int cost = TotalCostCoins;
            float stam = TotalStaminaGain;
            float san = TotalSanityGain;
            string drinkName = GetCurrentDrinkName();

            var q = ActiveQuest;
            // Offset against SO defaults so PlayerStatsManager.ApplyMinigameCompletion applies exact amounts once.
            var result = MinigameResult.Success(
                q.questId,
                $"Uống {drinkName} (+{stam:0} Thể lực, +{san:0} Tinh thần, -{cost} Xu)!",
                bonusCoins: -cost - q.rewardCoins,
                bonusSanity: san - q.rewardSanity,
                bonusStamina: stam - q.rewardStamina);

            shell.ShowResult("TỈNH TÁO!", new Color(0.18f, 0.56f, 0.30f, 1f),
                $"THƯỞNG THỨC {drinkName.ToUpperInvariant()}!",
                $"Hương cà phê phin phòng trọ thơm lừng!\n" +
                $"Hiệu ứng: <b>+{stam:0} Thể lực</b> · <b>+{san:0} Tinh thần</b> · <b>-{cost} Xu</b> nguyên liệu.",
                () => CompleteMinigame(result));
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            isBrewing = false;
            activeAnim = AnimKind.None;
            if (shell != null) shell.HideAll();
        }
    }
}
