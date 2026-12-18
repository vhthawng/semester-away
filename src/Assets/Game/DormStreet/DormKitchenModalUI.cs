using System;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>
    /// Interactive Cozy Wood + 32-bit Hi-Bit kitchen modal for Dorm Room P.204.
    /// Replaces static text lines with clickable recipe cards, live stat-gain bar previews,
    /// an interactive dorm mini-gas-stove stage (pot wobble, flame glow, steam puffs),
    /// tactile ingredient staging &amp; pot stirring, and a non-timed simmering progress bar.
    /// </summary>
    public sealed class DormKitchenModalUI : MonoBehaviour
    {
        public enum RecipeKind
        {
            HomeMeal = 0,
            Noodle = 1
        }

        [Header("Top Resource & Stat Preview Bars")]
        [SerializeField] TextMeshProUGUI fridgeCountText;
        [SerializeField] TextMeshProUGUI coinsCountText;
        [SerializeField] RectTransform staminaFillRect;
        [SerializeField] RectTransform staminaPreviewRect;
        [SerializeField] TextMeshProUGUI staminaValueText;
        [SerializeField] TextMeshProUGUI staminaGainBadgeText;
        [SerializeField] RectTransform sanityFillRect;
        [SerializeField] RectTransform sanityPreviewRect;
        [SerializeField] TextMeshProUGUI sanityValueText;
        [SerializeField] TextMeshProUGUI sanityGainBadgeText;

        [Header("Left Menu Recipe Cards")]
        [SerializeField] UnityEngine.UI.Button homeCardButton;
        [SerializeField] UnityEngine.UI.Image homeCardBg;
        [SerializeField] TextMeshProUGUI homeCostText;
        [SerializeField] UnityEngine.UI.Button noodleCardButton;
        [SerializeField] UnityEngine.UI.Image noodleCardBg;
        [SerializeField] TextMeshProUGUI noodleCostText;

        [Header("Right Interactive Stove Stage")]
        [SerializeField] UnityEngine.UI.Button stovePotButton;
        [SerializeField] RectTransform stoveStageTransform;
        [SerializeField] UnityEngine.UI.Image flameGlowImage;
        [SerializeField] RectTransform[] steamPuffRects;
        [SerializeField] UnityEngine.UI.Image[] steamPuffImages;

        [Header("Ingredient Staging & Stirring")]
        [SerializeField] UnityEngine.UI.Button stageIngredientButton;
        [SerializeField] UnityEngine.UI.Image stageIngredientIcon;
        [SerializeField] TextMeshProUGUI stageIngredientText;
        [SerializeField] GameObject stageReadyBadge;
        [SerializeField] UnityEngine.UI.Button stirPotButton;
        [SerializeField] TextMeshProUGUI stirPotLabel;

        [Header("Simmering Bar & Primary Cook Buttons")]
        [SerializeField] RectTransform simmerFillRect;
        [SerializeField] TextMeshProUGUI simmerStatusText;
        [SerializeField] UnityEngine.UI.Button cookHomeButton;
        [SerializeField] TextMeshProUGUI cookHomeLabel;
        [SerializeField] UnityEngine.UI.Button cookNoodleButton;
        [SerializeField] TextMeshProUGUI cookNoodleLabel;

        [Header("Shared Visual Assets")]
        [SerializeField] Sprite cardNormalSprite;
        [SerializeField] Sprite cardSelectedSprite;
        [SerializeField] Sprite homeIngredientSprite;
        [SerializeField] Sprite noodleIngredientSprite;

        RecipeKind selectedRecipe = RecipeKind.HomeMeal;
        int cachedServings;
        int cachedCoins;
        float cachedStamina;
        float cachedMaxStamina = 100f;
        float cachedSanity;
        float cachedMaxSanity = 100f;

        bool ingredientStaged;
        float simmerProgress;
        float targetSimmerProgress;
        float potWobbleTimer;
        float cookFlashTimer;
        bool isCelebratingCook;
        string customStatusOverride;
        bool listenersBound;

        public RecipeKind SelectedRecipe => selectedRecipe;
        public bool IsIngredientStaged => ingredientStaged;

        public void WireReferences(
            TextMeshProUGUI fridgeTxt,
            TextMeshProUGUI coinsTxt,
            RectTransform stamFill,
            RectTransform stamPreview,
            TextMeshProUGUI stamValTxt,
            TextMeshProUGUI stamGainTxt,
            RectTransform sanFill,
            RectTransform sanPreview,
            TextMeshProUGUI sanValTxt,
            TextMeshProUGUI sanGainTxt,
            UnityEngine.UI.Button homeCardBtn,
            UnityEngine.UI.Image homeCardImg,
            TextMeshProUGUI homeCostTxt,
            UnityEngine.UI.Button noodleCardBtn,
            UnityEngine.UI.Image noodleCardImg,
            TextMeshProUGUI noodleCostTxt,
            UnityEngine.UI.Button stoveBtn,
            RectTransform stoveRt,
            UnityEngine.UI.Image flameImg,
            RectTransform[] steamRts,
            UnityEngine.UI.Image[] steamImgs,
            UnityEngine.UI.Button stageBtn,
            UnityEngine.UI.Image stageIcon,
            TextMeshProUGUI stageTxt,
            GameObject readyBadge,
            UnityEngine.UI.Button stirBtn,
            TextMeshProUGUI stirLbl,
            RectTransform simmerFill,
            TextMeshProUGUI simmerTxt,
            UnityEngine.UI.Button cookHomeBtn,
            TextMeshProUGUI cookHomeLbl,
            UnityEngine.UI.Button cookNoodleBtn,
            TextMeshProUGUI cookNoodleLbl,
            Sprite normalCardSp,
            Sprite selectedCardSp,
            Sprite homeIngSp,
            Sprite noodleIngSp)
        {
            fridgeCountText = fridgeTxt;
            coinsCountText = coinsTxt;
            staminaFillRect = stamFill;
            staminaPreviewRect = stamPreview;
            staminaValueText = stamValTxt;
            staminaGainBadgeText = stamGainTxt;
            sanityFillRect = sanFill;
            sanityPreviewRect = sanPreview;
            sanityValueText = sanValTxt;
            sanityGainBadgeText = sanGainTxt;
            homeCardButton = homeCardBtn;
            homeCardBg = homeCardImg;
            homeCostText = homeCostTxt;
            noodleCardButton = noodleCardBtn;
            noodleCardBg = noodleCardImg;
            noodleCostText = noodleCostTxt;
            stovePotButton = stoveBtn;
            stoveStageTransform = stoveRt;
            flameGlowImage = flameImg;
            steamPuffRects = steamRts;
            steamPuffImages = steamImgs;
            stageIngredientButton = stageBtn;
            stageIngredientIcon = stageIcon;
            stageIngredientText = stageTxt;
            stageReadyBadge = readyBadge;
            stirPotButton = stirBtn;
            stirPotLabel = stirLbl;
            simmerFillRect = simmerFill;
            simmerStatusText = simmerTxt;
            cookHomeButton = cookHomeBtn;
            cookHomeLabel = cookHomeLbl;
            cookNoodleButton = cookNoodleBtn;
            cookNoodleLabel = cookNoodleLbl;
            cardNormalSprite = normalCardSp;
            cardSelectedSprite = selectedCardSp;
            homeIngredientSprite = homeIngSp;
            noodleIngredientSprite = noodleIngSp;

            BindListeners();
        }

        void Awake() => BindListeners();

        void BindListeners()
        {
            if (listenersBound) return;
            listenersBound = true;

            if (homeCardButton != null)
                homeCardButton.onClick.AddListener(() => SelectRecipe(RecipeKind.HomeMeal));
            if (noodleCardButton != null)
                noodleCardButton.onClick.AddListener(() => SelectRecipe(RecipeKind.Noodle));
            if (stageIngredientButton != null)
                stageIngredientButton.onClick.AddListener(HandleStageIngredientClick);
            if (stirPotButton != null)
                stirPotButton.onClick.AddListener(HandleStirPotClick);
            if (stovePotButton != null)
                stovePotButton.onClick.AddListener(HandleStirPotClick);
        }

        public void OnModalOpened(int servings, PlayerStatsManager stats)
        {
            BindListeners();
            ingredientStaged = false;
            isCelebratingCook = false;
            customStatusOverride = null;
            simmerProgress = 0.15f;
            targetSimmerProgress = 0.15f;
            potWobbleTimer = 0f;
            cookFlashTimer = 0f;

            // Default to Home Meal whenever fridge servings are available so primary action & verifier match seamlessly.
            if (servings > 0)
                selectedRecipe = RecipeKind.HomeMeal;
            else if (stats != null && stats.Coins >= 10)
                selectedRecipe = RecipeKind.Noodle;
            else
                selectedRecipe = RecipeKind.HomeMeal;

            RefreshState(servings, stats, preserveCelebration: false);
        }

        public void SelectRecipe(RecipeKind kind)
        {
            if (selectedRecipe == kind) return;
            selectedRecipe = kind;
            ingredientStaged = false;
            isCelebratingCook = false;
            customStatusOverride = null;
            targetSimmerProgress = CanCookSelected() ? 0.20f : 0.05f;
            potWobbleTimer = 0.2f;
            ApplyVisualState();
        }

        public void RefreshState(int servings, PlayerStatsManager stats, bool preserveCelebration = true)
        {
            cachedServings = Mathf.Max(0, servings);
            if (stats != null)
            {
                cachedCoins = stats.Coins;
                cachedStamina = stats.Stamina;
                cachedMaxStamina = Mathf.Max(1f, stats.MaxStamina);
                cachedSanity = stats.Sanity;
                cachedMaxSanity = Mathf.Max(1f, stats.MaxSanity);
            }

            if (!preserveCelebration)
            {
                isCelebratingCook = false;
                customStatusOverride = null;
            }

            ApplyVisualState();
        }

        public void PlayCookCelebration(RecipeKind cookedKind)
        {
            selectedRecipe = cookedKind;
            ingredientStaged = false;
            isCelebratingCook = true;
            cookFlashTimer = 1.35f;
            potWobbleTimer = 0.65f;
            simmerProgress = 0.45f;
            targetSimmerProgress = 1.0f;
            customStatusOverride = cookedKind == RecipeKind.HomeMeal
                ? "Nấu xong bữa cơm quê! (+65 TL · +45 TT)"
                : "Nấu xong tô mì trứng nóng! (+35 TL · +15 TT)";
            ApplyVisualState();
        }

        void HandleStageIngredientClick()
        {
            if (!CanCookSelected())
            {
                potWobbleTimer = 0.15f;
                customStatusOverride = selectedRecipe == RecipeKind.HomeMeal
                    ? "Tủ lạnh hết phần đồ quê — hãy chọn Mì trứng hoặc đợi thùng mới!"
                    : "Không đủ 10 Xu để nấu mì trứng!";
                ApplyVisualState();
                return;
            }

            isCelebratingCook = false;
            if (!ingredientStaged)
            {
                ingredientStaged = true;
                targetSimmerProgress = 0.55f;
                potWobbleTimer = 0.32f;
                customStatusOverride = "Đã bỏ nguyên liệu vào nồi — Bật bếp nấu ngay!";
            }
            else
            {
                targetSimmerProgress = Mathf.Max(targetSimmerProgress, 0.72f);
                potWobbleTimer = 0.25f;
                customStatusOverride = "Nguyên liệu đã sẵn sàng — bấm BẬT BẾP NẤU NGAY!";
            }
            ApplyVisualState();
        }

        void HandleStirPotClick()
        {
            if (!CanCookSelected())
            {
                potWobbleTimer = 0.18f;
                return;
            }

            isCelebratingCook = false;
            potWobbleTimer = 0.42f;
            if (!ingredientStaged)
            {
                ingredientStaged = true;
                targetSimmerProgress = 0.55f;
                customStatusOverride = "Đã cho nguyên liệu vào nồi và đảo nhẹ!";
            }
            else
            {
                targetSimmerProgress = Mathf.Min(0.92f, Mathf.Max(targetSimmerProgress + 0.18f, 0.72f));
                customStatusOverride = "Khuấy đều tay — mùi thơm đang bốc lên!";
            }
            ApplyVisualState();
        }

        bool CanCookSelected()
        {
            return selectedRecipe == RecipeKind.HomeMeal ? cachedServings > 0 : cachedCoins >= 10;
        }

        void ApplyVisualState()
        {
            bool canHome = cachedServings > 0;
            bool canNoodle = cachedCoins >= 10;
            bool canSelected = selectedRecipe == RecipeKind.HomeMeal ? canHome : canNoodle;

            float gainStam = selectedRecipe == RecipeKind.HomeMeal ? 65f : 35f;
            float gainSan = selectedRecipe == RecipeKind.HomeMeal ? 45f : 15f;

            if (fridgeCountText != null)
                fridgeCountText.text = $"Tủ lạnh: <b>{cachedServings} phần</b>";
            if (coinsCountText != null)
                coinsCountText.text = $"<b>{cachedCoins} Xu</b>";

            UpdateStatBar(staminaFillRect, staminaPreviewRect, staminaValueText, staminaGainBadgeText,
                cachedStamina, cachedMaxStamina, gainStam, "Thể lực");
            UpdateStatBar(sanityFillRect, sanityPreviewRect, sanityValueText, sanityGainBadgeText,
                cachedSanity, cachedMaxSanity, gainSan, "Tinh thần");

            if (homeCardBg != null)
                homeCardBg.sprite = selectedRecipe == RecipeKind.HomeMeal ? cardSelectedSprite : cardNormalSprite;
            if (noodleCardBg != null)
                noodleCardBg.sprite = selectedRecipe == RecipeKind.Noodle ? cardSelectedSprite : cardNormalSprite;

            if (homeCostText != null)
            {
                homeCostText.text = canHome ? "1 phần tủ lạnh" : "Hết phần tủ lạnh";
                homeCostText.color = UI.UiSkin.TextColor(homeCostText.transform, canHome ? UiTheme.InkSecondary : UiTheme.ErrorText);
            }
            if (noodleCostText != null)
            {
                noodleCostText.text = canNoodle ? "10 Xu" : "Thiếu Xu (10 Xu)";
                noodleCostText.color = UI.UiSkin.TextColor(noodleCostText.transform, canNoodle ? UiTheme.InkSecondary : UiTheme.ErrorText);
            }

            if (stageIngredientIcon != null)
            {
                stageIngredientIcon.sprite = selectedRecipe == RecipeKind.HomeMeal ? homeIngredientSprite : noodleIngredientSprite;
                stageIngredientIcon.color = canSelected ? Color.white : new Color(0.65f, 0.62f, 0.58f, 0.75f);
            }
            if (stageIngredientText != null)
            {
                if (selectedRecipe == RecipeKind.HomeMeal)
                    stageIngredientText.text = canHome ? (ingredientStaged ? "Đã bỏ vào nồi!" : "Đồ quê: 1/1") : "Đồ quê: 0/1";
                else
                    stageIngredientText.text = canNoodle ? (ingredientStaged ? "Đã bỏ vào nồi!" : "Mì & Trứng: 10 Xu") : "Cần 10 Xu";
                stageIngredientText.color = UI.UiSkin.TextColor(stageIngredientText.transform, canSelected ? UiTheme.InkPrimary : UiTheme.ErrorText);
            }
            if (stageReadyBadge != null)
                stageReadyBadge.SetActive(canSelected && ingredientStaged);

            if (stirPotButton != null)
                stirPotButton.interactable = canSelected;
            if (stirPotLabel != null)
                stirPotLabel.text = ingredientStaged ? "Khuấy nồi" : "Bỏ vào & Khuấy";

            if (!isCelebratingCook)
            {
                targetSimmerProgress = canSelected
                    ? (ingredientStaged ? Mathf.Max(targetSimmerProgress, 0.55f) : 0.25f)
                    : 0.05f;
            }

            if (simmerStatusText != null)
            {
                if (!string.IsNullOrEmpty(customStatusOverride))
                {
                    simmerStatusText.text = customStatusOverride;
                }
                else if (!canSelected)
                {
                    simmerStatusText.text = selectedRecipe == RecipeKind.HomeMeal
                        ? "Tủ lạnh hết phần — chọn Mì trứng hoặc đợi thùng mới"
                        : "Không đủ 10 Xu để nấu mì trứng";
                }
                else
                {
                    simmerStatusText.text = ingredientStaged
                        ? "Đã cho nguyên liệu vào nồi — Bật bếp nấu ngay!"
                        : "Sẵn sàng nấu! (Bấm bỏ nguyên liệu hoặc bật bếp)";
                }
            }

            if (cookHomeButton != null)
            {
                cookHomeButton.gameObject.SetActive(selectedRecipe == RecipeKind.HomeMeal);
                cookHomeButton.interactable = canHome;
            }
            if (cookHomeLabel != null)
                cookHomeLabel.text = canHome ? "BẬT BẾP NẤU NGAY!" : "HẾT ĐỒ QUÊ TRONG TỦ";

            if (cookNoodleButton != null)
            {
                cookNoodleButton.gameObject.SetActive(selectedRecipe == RecipeKind.Noodle);
                cookNoodleButton.interactable = canNoodle;
            }
            if (cookNoodleLabel != null)
                cookNoodleLabel.text = canNoodle ? "BẬT BẾP NẤU NGAY!" : "KHÔNG ĐỦ 10 XU";
        }

        static void UpdateStatBar(
            RectTransform fillRt,
            RectTransform previewRt,
            TextMeshProUGUI valueTxt,
            TextMeshProUGUI gainBadgeTxt,
            float current,
            float max,
            float gain,
            string label)
        {
            float safeMax = Mathf.Max(1f, max);
            float curRatio = Mathf.Clamp01(current / safeMax);
            float afterRatio = Mathf.Clamp01((current + gain) / safeMax);

            if (fillRt != null)
            {
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = new Vector2(curRatio, 1f);
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
            }

            if (previewRt != null)
            {
                previewRt.gameObject.SetActive(afterRatio > curRatio + 0.001f);
                previewRt.anchorMin = Vector2.zero;
                previewRt.anchorMax = new Vector2(afterRatio, 1f);
                previewRt.offsetMin = Vector2.zero;
                previewRt.offsetMax = Vector2.zero;
            }

            if (valueTxt != null)
                valueTxt.text = $"{label} {Mathf.RoundToInt(current)}/{Mathf.RoundToInt(safeMax)}";
            if (gainBadgeTxt != null)
                gainBadgeTxt.text = $"+{Mathf.RoundToInt(gain)}";
        }

        void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            float dt = Time.unscaledDeltaTime;

            // Smoothly animate simmering bar (cozy visual feedback, no countdown penalty)
            if (simmerFillRect != null)
            {
                simmerProgress = Mathf.MoveTowards(simmerProgress, targetSimmerProgress, dt * (isCelebratingCook ? 1.8f : 1.2f));
                simmerFillRect.anchorMin = Vector2.zero;
                simmerFillRect.anchorMax = new Vector2(Mathf.Clamp01(simmerProgress), 1f);
                simmerFillRect.offsetMin = Vector2.zero;
                simmerFillRect.offsetMax = Vector2.zero;
            }

            if (cookFlashTimer > 0f)
            {
                cookFlashTimer -= dt;
                if (cookFlashTimer <= 0f && isCelebratingCook)
                {
                    isCelebratingCook = false;
                    customStatusOverride = null;
                    ApplyVisualState();
                }
            }

            // Subtle cozy wobble on stove stage when stirring / dropping ingredient / cooking
            if (stoveStageTransform != null)
            {
                if (potWobbleTimer > 0f)
                {
                    potWobbleTimer -= dt;
                    float sway = Mathf.Sin(Time.unscaledTime * 28f) * 1.6f * Mathf.Clamp01(potWobbleTimer * 2.5f);
                    stoveStageTransform.localRotation = Quaternion.Euler(0f, 0f, sway);
                    float pulse = 1f + Mathf.Sin(Time.unscaledTime * 18f) * 0.015f;
                    stoveStageTransform.localScale = new Vector3(pulse, pulse, 1f);
                }
                else
                {
                    stoveStageTransform.localRotation = Quaternion.identity;
                    stoveStageTransform.localScale = Vector3.one;
                }
            }

            // Warm burner flame glow pulse
            if (flameGlowImage != null)
            {
                bool activeHeat = CanCookSelected() || isCelebratingCook;
                float baseAlpha = isCelebratingCook ? 0.55f : (ingredientStaged ? 0.36f : (activeHeat ? 0.22f : 0.04f));
                float flicker = activeHeat ? Mathf.Sin(Time.unscaledTime * 11f) * 0.07f : 0f;
                var c = flameGlowImage.color;
                c.a = Mathf.Clamp01(baseAlpha + flicker);
                flameGlowImage.color = c;
            }

            // Gentle rising steam wisps above the pot
            if (steamPuffRects != null && steamPuffImages != null)
            {
                bool showSteam = CanCookSelected() || isCelebratingCook;
                float speed = isCelebratingCook ? 1.45f : (ingredientStaged ? 1.0f : 0.65f);
                for (int i = 0; i < steamPuffRects.Length && i < steamPuffImages.Length; i++)
                {
                    if (steamPuffRects[i] == null || steamPuffImages[i] == null) continue;
                    float phase = Mathf.Repeat(Time.unscaledTime * speed * 0.45f + i * 0.33f, 1f);
                    float xDrift = Mathf.Sin(phase * Mathf.PI * 2f + i * 1.7f) * 8f + (i - 1) * 12f;
                    float yRise = 18f + phase * 42f;
                    steamPuffRects[i].anchoredPosition = new Vector2(xDrift, yRise);
                    float s = 0.65f + phase * 0.55f;
                    steamPuffRects[i].localScale = new Vector3(s, s, 1f);
                    var sc = steamPuffImages[i].color;
                    sc.a = showSteam ? Mathf.Sin(phase * Mathf.PI) * (isCelebratingCook ? 0.48f : 0.28f) : 0f;
                    steamPuffImages[i].color = sc;
                }
            }
        }
    }
}
