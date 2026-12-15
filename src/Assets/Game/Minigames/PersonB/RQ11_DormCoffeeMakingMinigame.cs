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
    /// RQ-11: Pha chế cà phê trọ (Management &amp; Puzzle).
    /// Memorize 3 customer coffee/tea recipes (length 3, 4, 5) then click/key-select
    /// the exact string[] ingredient sequence within 5 seconds per order (+150 Xu, costs 30 Stamina).
    /// </summary>
    public sealed class RQ11_DormCoffeeMakingMinigame : MinigameBase
    {
        struct DrinkOrder
        {
            public string orderName;
            public string[] recipe;
        }

        static readonly string[] IngredientIds = { "Cà phê phin", "Sữa đặc", "Đá viên", "Trà đào", "Lá bạc hà" };

        static readonly DrinkOrder[] Orders =
        {
            new DrinkOrder
            {
                orderName = "Đơn 1: Bạc xỉu đá truyền thống (3 bước)",
                recipe = new[] { "Sữa đặc", "Cà phê phin", "Đá viên" }
            },
            new DrinkOrder
            {
                orderName = "Đơn 2: Cà phê sữa bạc hà (4 bước)",
                recipe = new[] { "Cà phê phin", "Sữa đặc", "Đá viên", "Lá bạc hà" }
            },
            new DrinkOrder
            {
                orderName = "Đơn 3: Trà sữa cà phê đặc biệt (5 bước)",
                recipe = new[] { "Trà đào", "Sữa đặc", "Cà phê phin", "Đá viên", "Lá bạc hà" }
            }
        };

        const float StudyPhaseSeconds = 2.4f;
        const float MixPhaseSeconds = 5.0f;

        MinigameStageShell shell;
        TextMeshProUGUI statusText;
        TextMeshProUGUI orderTitleText;
        TextMeshProUGUI recipeDisplayText;
        TextMeshProUGUI currentMixText;
        TextMeshProUGUI timerText;
        Button[] ingredientButtons = new Button[5];

        int orderIdx;
        int completedOrders;
        bool studyPhase;
        float phaseTimer;
        readonly List<string> playerMix = new List<string>();
        bool playing;
        bool waitingResult;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite coffeePhinSp, Sprite[] ingredientIcons)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ11_DormCoffeeMaking",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.24f, 0.17f, 0.12f, 1f);
            shell.SetHeader("Q11 · PHA CHẾ CÀ PHÊ XÓM TRỌ", "Ghi nhớ công thức rồi bấm đúng thứ tự nguyên liệu trong 5 giây (phím [1..5] hoặc Click)");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            var sPill = UiFactory.CreatePanel("StatusPill", stage, new Color(0.14f, 0.10f, 0.07f, 0.88f), roundedSp, false);
            sPill.rectTransform.anchorMin = sPill.rectTransform.anchorMax = sPill.rectTransform.pivot = new Vector2(0f, 1f);
            sPill.rectTransform.anchoredPosition = new Vector2(18f, -14f);
            sPill.rectTransform.sizeDelta = new Vector2(260f, 34f);
            statusText = UiFactory.CreateText("Status", sPill.transform, "Đơn 1/3 · Đạt: 0", bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(statusText.rectTransform, 8f, 2f, 8f, 2f);

            var tPill = UiFactory.CreatePanel("TimerPill", stage, new Color(0.14f, 0.10f, 0.07f, 0.88f), roundedSp, false);
            tPill.rectTransform.anchorMin = tPill.rectTransform.anchorMax = tPill.rectTransform.pivot = new Vector2(1f, 1f);
            tPill.rectTransform.anchoredPosition = new Vector2(-18f, -14f);
            tPill.rectTransform.sizeDelta = new Vector2(230f, 34f);
            timerText = UiFactory.CreateText("Timer", tPill.transform, "Ghi nhớ: 2.4s", bodyBold, 14f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(timerText.rectTransform, 8f, 2f, 8f, 2f);

            // Left Phin Coffee illustration
            var phinFrame = UiFactory.CreatePanel("PhinFrame", stage, Color.white, sectionBoxSp, false, 1.3f);
            phinFrame.rectTransform.anchorMin = phinFrame.rectTransform.anchorMax = phinFrame.rectTransform.pivot = new Vector2(0f, 0.5f);
            phinFrame.rectTransform.anchoredPosition = new Vector2(20f, 24f);
            phinFrame.rectTransform.sizeDelta = new Vector2(180f, 200f);

            var phinImg = new GameObject("PhinSprite", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            phinImg.transform.SetParent(phinFrame.transform, false);
            phinImg.sprite = coffeePhinSp;
            phinImg.preserveAspect = true;
            phinImg.color = Color.white;
            UiFactory.StretchFill(phinImg.rectTransform, 16f, 16f, 16f, 16f);

            // Right Recipe & Mixing Area
            var orderBox = UiFactory.CreatePanel("OrderBox", stage, Color.white, sectionBoxSp, false, 1.3f);
            orderBox.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            orderBox.rectTransform.anchorMax = new Vector2(1f, 0.86f);
            orderBox.rectTransform.offsetMin = new Vector2(216f, 0f);
            orderBox.rectTransform.offsetMax = new Vector2(-20f, 0f);

            orderTitleText = UiFactory.CreateText("OrderTitle", orderBox.transform, "", displayBold, 18f, UiTheme.WoodBrown, TextAlignmentOptions.TopLeft);
            orderTitleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            orderTitleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            orderTitleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            orderTitleText.rectTransform.anchoredPosition = new Vector2(0f, -14f);
            orderTitleText.rectTransform.sizeDelta = new Vector2(-36f, 28f);

            recipeDisplayText = UiFactory.CreateText("RecipeDisplay", orderBox.transform, "", bodyBold, 16f, UiTheme.InkPrimary, TextAlignmentOptions.TopLeft);
            recipeDisplayText.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            recipeDisplayText.rectTransform.anchorMax = new Vector2(1f, 0.82f);
            recipeDisplayText.rectTransform.offsetMin = new Vector2(20f, 0f);
            recipeDisplayText.rectTransform.offsetMax = new Vector2(-20f, -10f);

            currentMixText = UiFactory.CreateText("MixProgress", orderBox.transform, "", bodyFont, 15f, new Color(0.18f, 0.48f, 0.28f, 1f), TextAlignmentOptions.BottomLeft);
            currentMixText.rectTransform.anchorMin = new Vector2(0f, 0.08f);
            currentMixText.rectTransform.anchorMax = new Vector2(1f, 0.40f);
            currentMixText.rectTransform.offsetMin = new Vector2(20f, 6f);
            currentMixText.rectTransform.offsetMax = new Vector2(-20f, 0f);

            // 5 Ingredient buttons row
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var btn = UiFactory.CreateCozyButton($"BtnIng_{i}", stage, $"[{i + 1}] {IngredientIds[i]}",
                    bodyBold, woodBtnSp, UiTheme.InkOnWood, out var lbl, 13f, 1.4f, true);
                var rt = btn.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(20f + i * 169f, 24f);
                rt.sizeDelta = new Vector2(160f, 118f);

                if (ingredientIcons != null && i < ingredientIcons.Length && ingredientIcons[i] != null)
                {
                    var iconImg = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    iconImg.transform.SetParent(btn.transform, false);
                    iconImg.sprite = ingredientIcons[i];
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                    iconImg.rectTransform.anchorMin = iconImg.rectTransform.anchorMax = iconImg.rectTransform.pivot = new Vector2(0.5f, 1f);
                    iconImg.rectTransform.anchoredPosition = new Vector2(0f, -12f);
                    iconImg.rectTransform.sizeDelta = new Vector2(56f, 56f);

                    lbl.alignment = TextAlignmentOptions.Bottom;
                    lbl.rectTransform.offsetMin = new Vector2(6f, 8f);
                    lbl.rectTransform.offsetMax = new Vector2(-6f, -68f);
                }

                btn.onClick.AddListener(() => SelectIngredient(IngredientIds[idx]));
                ingredientButtons[i] = btn;
            }
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            orderIdx = 0;
            completedOrders = 0;
            playing = false;
            waitingResult = false;
            playerMix.Clear();
            StartOrder(0);

            shell.ShowIntro(
                "PHA CHẾ CÀ PHÊ XÓM TRỌ",
                "Khách gọi 3 món đặc biệt (3 → 4 → 5 nguyên liệu).\nGhi nhớ công thức trong 2.4 giây rồi chọn đúng thứ tự nguyên liệu trong 5 giây!",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
            StartOrder(0);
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

            phaseTimer -= Time.unscaledDeltaTime;

            if (studyPhase)
            {
                if (timerText != null) timerText.text = $"Ghi nhớ: {Mathf.Max(0f, phaseTimer):0.0}s";
                if (phaseTimer <= 0f)
                    EnterMixPhase();
                return;
            }

            if (timerText != null)
            {
                timerText.text = $"Pha chế: {Mathf.Max(0f, phaseTimer):0.0}s";
                timerText.color = phaseTimer < 1.8f ? new Color(1f, 0.45f, 0.40f, 1f) : Color.white;
            }

            if (phaseTimer <= 0f)
            {
                shell.TriggerShake(7f, 0.2f);
                AdvanceOrder(success: false);
                return;
            }

            for (int i = 0; i < 5; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SelectIngredient(IngredientIds[i]);
                    break;
                }
            }
        }

        public void SelectIngredient(string ingredientName)
        {
            if (!playing || waitingResult || orderIdx >= Orders.Length) return;
            if (studyPhase) EnterMixPhase();

            var recipe = Orders[orderIdx].recipe;
            int step = playerMix.Count;
            if (step >= recipe.Length) return;

            if (ingredientName != recipe[step])
            {
                shell.TriggerShake(7f, 0.2f);
                if (currentMixText != null)
                {
                    currentMixText.text = $"Sai nguyên liệu! ({ingredientName} ≠ {recipe[step]})";
                    currentMixText.color = new Color(0.76f, 0.16f, 0.14f, 1f);
                }
                AdvanceOrder(success: false);
                return;
            }

            playerMix.Add(ingredientName);
            RefreshMixProgress();

            if (playerMix.Count == recipe.Length)
                AdvanceOrder(success: true);
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            while (orderIdx < Orders.Length && playing)
            {
                var recipe = Orders[orderIdx].recipe;
                for (int i = 0; i < recipe.Length; i++)
                    SelectIngredient(recipe[i]);
            }
        }

        void StartOrder(int idx)
        {
            orderIdx = idx;
            studyPhase = true;
            phaseTimer = StudyPhaseSeconds;
            playerMix.Clear();

            var order = Orders[idx];
            if (orderTitleText != null) orderTitleText.text = order.orderName;
            if (recipeDisplayText != null) recipeDisplayText.text = "Công thức: " + string.Join("  →  ", order.recipe);
            if (currentMixText != null)
            {
                currentMixText.text = "Hãy ghi nhớ thứ tự rồi bắt đầu pha chế...";
                currentMixText.color = UiTheme.InkSecondary;
            }
            if (timerText != null) timerText.color = UiTheme.BannerGold;
            SetButtonsInteractable(true);
            RefreshStatus();
        }

        void EnterMixPhase()
        {
            studyPhase = false;
            phaseTimer = MixPhaseSeconds;
            var order = Orders[orderIdx];
            if (recipeDisplayText != null)
                recipeDisplayText.text = $"Công thức đã ẩn ({order.recipe.Length} nguyên liệu) — Hãy bấm đúng thứ tự!";
            RefreshMixProgress();
        }

        void RefreshMixProgress()
        {
            if (currentMixText == null || orderIdx >= Orders.Length) return;
            var recipe = Orders[orderIdx].recipe;
            currentMixText.color = new Color(0.18f, 0.48f, 0.28f, 1f);
            currentMixText.text = $"Đã chọn ({playerMix.Count}/{recipe.Length}): " +
                (playerMix.Count == 0 ? "(chưa thêm)" : string.Join(" → ", playerMix));
        }

        void AdvanceOrder(bool success)
        {
            if (success) completedOrders++;
            orderIdx++;
            if (orderIdx >= Orders.Length)
                FinishMinigame();
            else
                StartOrder(orderIdx);
        }

        void RefreshStatus()
        {
            if (statusText != null)
                statusText.text = $"Đơn {Mathf.Min(orderIdx + 1, Orders.Length)}/{Orders.Length} · Đạt: {completedOrders}";
        }

        void SetButtonsInteractable(bool interactable)
        {
            for (int i = 0; i < ingredientButtons.Length; i++)
            {
                if (ingredientButtons[i] != null)
                    ingredientButtons[i].interactable = interactable;
            }
        }

        void FinishMinigame()
        {
            playing = false;
            waitingResult = true;
            SetButtonsInteractable(false);
            var q = ActiveQuest;
            bool won = completedOrders >= 2;

            if (won)
            {
                int bonus = completedOrders == 3 ? 15 : 0;
                string rank = completedOrders == 3 ? "RANK S" : "RANK A";
                Color col = completedOrders == 3 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId,
                    $"Pha chế hoàn tất {completedOrders}/3 đơn cà phê!",
                    bonusCoins: bonus);

                shell.ShowResult(rank, col, "QUÁN CÀ PHÊ TRỌ ĐẮT KHÁCH!",
                    $"Hoàn thành chuẩn công thức: <b>{completedOrders}/{Orders.Length}</b> đơn\n" +
                    $"Thưởng: <b>+{q.rewardCoins + bonus} Xu</b>" + (bonus > 0 ? " (gồm +15 Xu pha chuẩn 100%!)" : ""),
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, $"Chỉ giao đúng {completedOrders}/3 đơn pha chế.");
                shell.ShowResult("NHẦM MÓN", new Color(0.58f, 0.24f, 0.20f, 1f), "PHA NHẦM CÔNG THỨC!",
                    $"Bạn mới đạt {completedOrders}/{Orders.Length} đơn.\nChú ý ghi nhớ kỹ thứ tự nguyên liệu nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            if (shell != null) shell.HideAll();
        }
    }
}
