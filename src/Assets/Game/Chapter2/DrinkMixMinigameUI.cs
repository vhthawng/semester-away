using System;
using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Chapter2
{
    public enum DrinkIngredientId
    {
        PeachTea = 0,
        FreshMilk = 1,
        IceCubes = 2,
        PeachSlices = 3,
        MintLeaf = 4
    }

    /// <summary>
    /// Upgraded MG-04 (Pha nước theo đơn) Cozy Barista uGUI modal:
    /// - 2 distinct club drinks in sequence:
    ///     Drink 1 (cho Vy): Trà đào đá (Trà đào -> Lát đào tươi -> Đá viên -> Lá bạc hà -> Khuấy 3 nhịp)
    ///     Drink 2 (cho nhóm CLB): Trà sữa đào (Trà đào -> Sữa tươi -> Đá viên -> Khuấy 3 nhịp)
    /// - 5 ingredient buttons selectable by Mouse or A/D (Arrows) + E/Enter.
    /// - Interactive "Khuấy đều (0/3)" button with cup shake animation & visual feedback.
    /// - Fixed top-right MinigameHintController preserves current drink & step.
    /// - Zero countdown timer, zero fail state; wrong ingredient resets ONLY current drink.
    /// - Winning sets MG-04 + carryingItem = Drink (NOT Q-06_DONE or MEM-03) and saves immediately.
    /// </summary>
    public sealed class DrinkMixMinigameUI : MonoBehaviour
    {
        struct DrinkOrderDef
        {
            public string OrderTitle;
            public DrinkIngredientId[] Steps;
        }

        static readonly DrinkOrderDef[] Orders =
        {
            new DrinkOrderDef
            {
                OrderTitle = "Đơn 1/2 (cho Vy): Trà đào đá",
                Steps = new[]
                {
                    DrinkIngredientId.PeachTea,
                    DrinkIngredientId.PeachSlices,
                    DrinkIngredientId.IceCubes,
                    DrinkIngredientId.MintLeaf
                }
            },
            new DrinkOrderDef
            {
                OrderTitle = "Đơn 2/2 (cho nhóm CLB): Trà sữa đào",
                Steps = new[]
                {
                    DrinkIngredientId.PeachTea,
                    DrinkIngredientId.FreshMilk,
                    DrinkIngredientId.IceCubes
                }
            }
        };

        const int RequiredStirs = 3;

        [Header("Modal & Ticket")]
        [SerializeField] GameObject modalRoot;
        [SerializeField] TextMeshProUGUI titleText;
        [SerializeField] TextMeshProUGUI orderProgressText;
        [SerializeField] TextMeshProUGUI[] stepTicketTexts = new TextMeshProUGUI[4];
        [SerializeField] Image[] stepStatusBadges = new Image[4];
        [SerializeField] Image[] stepIcons = new Image[4];

        [Header("Cup Visual & Stir")]
        [SerializeField] Image cupDisplayImage;
        [SerializeField] Sprite cupEmptySprite;
        [SerializeField] Sprite cupPeachTeaSprite;
        [SerializeField] Sprite cupPeachSlicesSprite;
        [SerializeField] Sprite cupPeachDoneSprite;
        [SerializeField] Sprite cupMilkTeaSprite;
        [SerializeField] Sprite cupMilkDoneSprite;
        [SerializeField] Sprite[] ingredientIcons = new Sprite[5];
        [SerializeField] TextMeshProUGUI feedbackText;
        [SerializeField] Button stirButton;
        [SerializeField] TextMeshProUGUI stirButtonLabel;

        [Header("5 Ingredient Buttons")]
        [SerializeField] Button[] ingredientButtons = new Button[5];
        [SerializeField] Image[] ingredientHighlights = new Image[5];

        [Header("Actions & Hint")]
        [SerializeField] Button leaveButton;
        [SerializeField] MinigameHintController hintController;

        int currentOrderIndex; // 0 = Drink 1, 1 = Drink 2
        int currentStep;
        int stirCount;
        int selectedButtonIndex;
        float pourAnimTimer;
        float shakeAnimTimer;
        Vector3 cupBaseScale = Vector3.one;
        Vector2 cupBasePos;

        public event Action OnDrinkBrewed;
        public event Action OnMinigameClosed;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;
        public int CurrentOrderIndex => currentOrderIndex;
        public int CurrentStep => currentStep;
        public int StirCount => stirCount;
        public string LastFeedbackText => feedbackText != null ? feedbackText.text : "";
        public Sprite CurrentCupSprite => cupDisplayImage != null ? cupDisplayImage.sprite : null;
        public MinigameHintController HintController => hintController;

        public void WireReferences(
            GameObject root,
            TextMeshProUGUI titleTxt,
            TextMeshProUGUI progressTxt,
            TextMeshProUGUI[] sTxts,
            Image[] sBadges,
            Image[] sIcons,
            Image cupImg,
            Sprite emptySpr,
            Sprite peachSpr,
            Sprite peachSlicesSpr,
            Sprite peachDoneSpr,
            Sprite milkSpr,
            Sprite milkDoneSpr,
            Sprite[] ingIconSprs,
            TextMeshProUGUI fbTxt,
            Button stirBtn,
            TextMeshProUGUI stirLbl,
            Button[] ingBtns,
            Image[] ingHighlights,
            Button leaveBtn,
            MinigameHintController hintCtrl)
        {
            modalRoot = root;
            titleText = titleTxt;
            orderProgressText = progressTxt;
            stepTicketTexts = sTxts;
            stepStatusBadges = sBadges;
            stepIcons = sIcons;
            cupDisplayImage = cupImg;
            cupEmptySprite = emptySpr;
            cupPeachTeaSprite = peachSpr;
            cupPeachSlicesSprite = peachSlicesSpr;
            cupPeachDoneSprite = peachDoneSpr;
            cupMilkTeaSprite = milkSpr;
            cupMilkDoneSprite = milkDoneSpr;
            ingredientIcons = ingIconSprs;
            feedbackText = fbTxt;
            stirButton = stirBtn;
            stirButtonLabel = stirLbl;
            ingredientButtons = ingBtns;
            ingredientHighlights = ingHighlights;
            leaveButton = leaveBtn;
            hintController = hintCtrl;
        }

        void Awake()
        {
            if (cupDisplayImage != null)
            {
                cupBaseScale = cupDisplayImage.rectTransform.localScale;
                cupBasePos = cupDisplayImage.rectTransform.anchoredPosition;
            }

            if (ingredientButtons != null)
            {
                for (int i = 0; i < ingredientButtons.Length; i++)
                {
                    int idx = i;
                    if (ingredientButtons[i] != null)
                        ingredientButtons[i].onClick.AddListener(() => SelectIngredient((DrinkIngredientId)idx));
                }
            }

            if (stirButton != null)
                stirButton.onClick.AddListener(PerformStir);

            if (leaveButton != null)
                leaveButton.onClick.AddListener(CloseAndReset);

            if (modalRoot != null)
                modalRoot.SetActive(false);
        }

        void Update()
        {
            if (!IsOpen) return;

            if (cupDisplayImage != null)
            {
                if (pourAnimTimer > 0f)
                {
                    pourAnimTimer = Mathf.Max(0f, pourAnimTimer - Time.unscaledDeltaTime);
                    float pulse = 1f + Mathf.Sin((1f - pourAnimTimer / 0.28f) * Mathf.PI) * 0.14f;
                    cupDisplayImage.rectTransform.localScale = cupBaseScale * pulse;
                }
                else
                {
                    cupDisplayImage.rectTransform.localScale = cupBaseScale;
                }

                if (shakeAnimTimer > 0f)
                {
                    shakeAnimTimer = Mathf.Max(0f, shakeAnimTimer - Time.unscaledDeltaTime);
                    float sway = Mathf.Sin(shakeAnimTimer * 52f) * 10f;
                    cupDisplayImage.rectTransform.anchoredPosition = cupBasePos + new Vector2(sway, 0f);
                }
                else
                {
                    cupDisplayImage.rectTransform.anchoredPosition = cupBasePos;
                }
            }

            if (hintController != null && (hintController.IsHintOpen || hintController.LastClosedFrame == Time.frameCount))
                return;
            if (Time.frameCount == InputContextManager.LastChangedFrame)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseAndReset();
                return;
            }

            bool readyToStir = IsReadyToStir();
            if (readyToStir)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return))
                    PerformStir();
                return;
            }

            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                selectedButtonIndex = (selectedButtonIndex + 4) % 5;
                RefreshSelectionVisuals();
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                selectedButtonIndex = (selectedButtonIndex + 1) % 5;
                RefreshSelectionVisuals();
            }
            else if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Return))
            {
                SelectIngredient((DrinkIngredientId)selectedButtonIndex);
            }
        }

        public void OpenMinigame()
        {
            currentOrderIndex = 0;
            currentStep = 0;
            stirCount = 0;
            selectedButtonIndex = 0;
            pourAnimTimer = 0f;
            shakeAnimTimer = 0f;

            if (modalRoot != null) modalRoot.SetActive(true);
            InputContextManager.SetContext(InputContext.MinigameUI);

            if (hintController != null)
            {
                hintController.ConfigureContent(
                    "Gợi ý: Pha nước CLB (MG-04)",
                    "• Bạn cần pha 2 ly theo đúng thứ tự từng bước trên phiếu:\n" +
                    "  - Đơn 1 (cho Vy): Trà đào → Lát đào tươi → Đá viên → Lá bạc hà → Khuấy 3 lần.\n" +
                    "  - Đơn 2 (cho nhóm CLB): Trà đào → Sữa tươi → Đá viên → Khuấy 3 lần.\n" +
                    "• Khi đủ nguyên liệu, bấm nút Khuấy đều (hoặc Space/E) 3 nhịp để hoàn tất ly.\n" +
                    "• Chọn nhầm không bị phạt — chỉ làm lại ly đang pha!");
                hintController.SetHudVisible(true);
            }

            RefreshOrderVisuals("Đơn 1/2 (cho Vy): Chọn lần lượt từng nguyên liệu theo phiếu phía trên!");
        }

        public void CloseAndReset()
        {
            if (!IsOpen) return;
            currentOrderIndex = 0;
            currentStep = 0;
            stirCount = 0;
            if (hintController != null)
            {
                if (hintController.IsHintOpen) hintController.CloseHint();
                hintController.SetHudVisible(false);
            }
            if (modalRoot != null) modalRoot.SetActive(false);
            InputContextManager.SetContext(InputContext.Exploration);
            OnMinigameClosed?.Invoke();
        }

        bool IsReadyToStir()
        {
            return currentOrderIndex < Orders.Length && currentStep >= Orders[currentOrderIndex].Steps.Length;
        }

        public bool SelectIngredient(DrinkIngredientId ingredient)
        {
            if (!IsOpen || currentOrderIndex >= Orders.Length) return false;
            selectedButtonIndex = (int)ingredient;
            RefreshSelectionVisuals();

            if (IsReadyToStir())
            {
                RefreshOrderVisuals("Đã đủ nguyên liệu rồi! Hãy bấm nút Khuấy đều (3 nhịp) ở cạnh ly nhé!");
                return false;
            }

            var steps = Orders[currentOrderIndex].Steps;
            DrinkIngredientId expected = steps[currentStep];
            if (ingredient == expected)
            {
                currentStep++;
                pourAnimTimer = 0.28f;

                if (currentStep < steps.Length)
                {
                    RefreshOrderVisuals(
                        $"✓ Đã thêm {IngredientDisplayName(ingredient)}! Bước tiếp theo: chọn {IngredientDisplayName(steps[currentStep])}.");
                }
                else
                {
                    RefreshOrderVisuals("✓ Đủ nguyên liệu rồi! Bấm nút [Khuấy đều] 3 lần để hoàn tất ly nước!");
                }
                return true;
            }
            else
            {
                int failedStep = currentStep + 1;
                currentStep = 0;
                stirCount = 0;
                RefreshOrderVisuals(
                    $"✗ Chưa khớp Bước {failedStep}: cần {IngredientDisplayName(expected)} (bạn chọn {IngredientDisplayName(ingredient)}). Ly đang pha đã đặt lại từ Bước 1!");
                return false;
            }
        }

        public void PerformStir()
        {
            if (!IsOpen || !IsReadyToStir()) return;
            stirCount++;
            shakeAnimTimer = 0.25f;
            pourAnimTimer = 0.20f;

            if (stirCount < RequiredStirs)
            {
                RefreshOrderVisuals($"✨ Khuấy nhịp {stirCount}/{RequiredStirs}! Bấm thêm {RequiredStirs - stirCount} lần nữa cho thật đều vị!");
                return;
            }

            // Current drink finished!
            if (currentOrderIndex == 0)
            {
                currentOrderIndex = 1;
                currentStep = 0;
                stirCount = 0;
                RefreshOrderVisuals("★ Xong ly 1/2 (Trà đào đá cho Vy)! Tiếp tục pha ly 2/2: Trà sữa đào cho nhóm CLB!");
            }
            else
            {
                CompleteAllDrinks();
            }
        }

        void CompleteAllDrinks()
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot != null)
            {
                if (!slot.wonMinigames.Contains(GameIds.MG_04))
                    slot.wonMinigames.Add(GameIds.MG_04);
                if (!slot.completedQuests.Contains(GameIds.Q_06))
                    slot.carryingItem = CarryingItemId.Drink;
                slot.currentAreaId = GameIds.AREA_06;
                slot.safeSpawnId = "club_area06";
                GameSession.Instance.SaveCurrentSlot();
            }

            if (hintController != null)
            {
                if (hintController.IsHintOpen) hintController.CloseHint();
                hintController.SetHudVisible(false);
            }
            if (modalRoot != null) modalRoot.SetActive(false);
            InputContextManager.SetContext(InputContext.Exploration);
            OnDrinkBrewed?.Invoke();
        }

        void RefreshOrderVisuals(string message)
        {
            var order = Orders[Mathf.Clamp(currentOrderIndex, 0, Orders.Length - 1)];

            if (titleText != null)
                titleText.text = $"Quầy Pha Nước CLB — {order.OrderTitle}";
            if (orderProgressText != null)
                orderProgressText.text = currentOrderIndex == 0 ? "Tiến độ: Ly 1 / 2" : "Tiến độ: Ly 2 / 2 (Ly cuối!)";

            for (int i = 0; i < 4; i++)
            {
                bool active = i < order.Steps.Length;
                if (stepStatusBadges != null && i < stepStatusBadges.Length && stepStatusBadges[i] != null)
                {
                    stepStatusBadges[i].gameObject.SetActive(active);
                    if (active)
                    {
                        bool done = currentStep > i;
                        stepStatusBadges[i].color = done
                            ? new Color(0.28f, 0.66f, 0.34f, 1f)
                            : (currentStep == i ? new Color(0.92f, 0.72f, 0.34f, 1f) : new Color(0.80f, 0.70f, 0.54f, 1f));
                    }
                }
                if (active && stepTicketTexts != null && i < stepTicketTexts.Length && stepTicketTexts[i] != null)
                {
                    string prefix = currentStep > i ? "✓ " : $"{i + 1}. ";
                    stepTicketTexts[i].text = prefix + IngredientDisplayName(order.Steps[i]);
                }
                if (active && stepIcons != null && i < stepIcons.Length && stepIcons[i] != null && ingredientIcons != null)
                {
                    int iconIdx = (int)order.Steps[i];
                    if (iconIdx >= 0 && iconIdx < ingredientIcons.Length)
                        stepIcons[i].sprite = ingredientIcons[iconIdx];
                }
            }

            if (cupDisplayImage != null)
                cupDisplayImage.sprite = ResolveCupSprite();

            bool readyToStir = IsReadyToStir();
            if (stirButton != null)
                stirButton.gameObject.SetActive(readyToStir);
            if (stirButtonLabel != null)
                stirButtonLabel.text = $"Khuấy đều ({stirCount}/{RequiredStirs})";

            if (feedbackText != null)
                feedbackText.text = message;

            RefreshSelectionVisuals();
        }

        Sprite ResolveCupSprite()
        {
            if (currentOrderIndex == 0)
            {
                return currentStep switch
                {
                    0 => cupEmptySprite,
                    1 => cupPeachTeaSprite,
                    2 => cupPeachSlicesSprite != null ? cupPeachSlicesSprite : cupPeachTeaSprite,
                    _ => cupPeachDoneSprite
                };
            }
            else
            {
                return currentStep switch
                {
                    0 => cupEmptySprite,
                    1 => cupPeachTeaSprite,
                    2 => cupMilkTeaSprite != null ? cupMilkTeaSprite : cupPeachTeaSprite,
                    _ => cupMilkDoneSprite != null ? cupMilkDoneSprite : cupPeachDoneSprite
                };
            }
        }

        void RefreshSelectionVisuals()
        {
            if (ingredientHighlights == null) return;
            for (int i = 0; i < ingredientHighlights.Length; i++)
            {
                if (ingredientHighlights[i] != null)
                    ingredientHighlights[i].color = i == selectedButtonIndex
                        ? new Color(0.95f, 0.78f, 0.36f, 1f)
                        : new Color(0.76f, 0.65f, 0.50f, 0.50f);
            }
        }

        public static string IngredientDisplayName(DrinkIngredientId id) => id switch
        {
            DrinkIngredientId.PeachTea => "Trà đào",
            DrinkIngredientId.FreshMilk => "Sữa tươi",
            DrinkIngredientId.IceCubes => "Đá viên",
            DrinkIngredientId.PeachSlices => "Lát đào",
            DrinkIngredientId.MintLeaf => "Bạc hà",
            _ => id.ToString()
        };
    }
}
