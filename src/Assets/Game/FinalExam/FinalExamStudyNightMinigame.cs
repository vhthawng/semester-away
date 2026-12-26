using System;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Minigame Thức đêm Ôn thi tại Phòng trọ P.204 — phiên bản 15-frame hành động thật (3 hành động x 5 frame):
    /// - Nền phòng trọ ban đêm liền khối (cửa sổ trăng sao, kệ sách, tủ lạnh, quạt Senko, đèn ngủ, giường 1 tầng thật P.204).
    /// - Tự động đồng bộ đúng áo người chơi đang mặc (MU / T1 / CR7 / M10 / Đồng phục KHTN).
    /// - 3 hoạt ảnh 5-frame đầy đủ: Ngồi học gõ phím &amp; lật vở · Cầm ly Cà phê sữa đá uống · Cầm ấm rót &amp; nhấp chén Trà nóng.
    /// - Bộ giao diện Cozy RPG viền vàng đồng với ô icon vuông và chấm tròn số lượng (2/2 Cà phê, 3/3 Trà).
    /// </summary>
    public sealed class FinalExamStudyNightMinigame : MonoBehaviour
    {
        const int MaxCoffeeUses = 2;
        const int MaxTeaUses = 3;

        Canvas canvas;
        FinalExamModalOverlay modal;
        Image actorDeskImg;
        TextMeshProUGUI dayHeaderBannerText;
        TextMeshProUGUI floatPopupTxt;
        Image alertnessFill;
        Image progressFill;
        Image topEyelid;
        Image bottomEyelid;
        TextMeshProUGUI alertnessText;
        TextMeshProUGUI progressText;
        TextMeshProUGUI statusText;
        Button coffeeBtn;
        Button teaBtn;
        TextMeshProUGUI coffeeCountTxt;
        TextMeshProUGUI teaCountTxt;
        readonly Image[] coffeePips = new Image[MaxCoffeeUses];
        readonly Image[] teaPips = new Image[MaxTeaUses];

        float alertness = 92f;
        float progress;
        int coffeeLeft;
        int teaLeft;
        float teaCalmTimer;

        // Animation state: "study", "coffee", "tea"
        string currentAction = "study";
        int studyFrame;
        float actionTimer;
        float floatTimer;
        bool playingDrinkAnim;
        const float DrinkTotalDuration = 1.15f;

        bool running;
        bool finished;
        bool isDaytimeScene;
        Action<bool> onComplete;

        public void Launch(Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            alertness = 92f;
            progress = 0f;
            coffeeLeft = MaxCoffeeUses;
            teaLeft = MaxTeaUses;
            teaCalmTimer = 0f;
            currentAction = "study";
            studyFrame = 0;
            playingDrinkAnim = false;
            floatTimer = 0f;
            running = true;
            finished = false;
            isDaytimeScene = DayCycleManager.Instance == null || DayCycleManager.Instance.CurrentShift != HocKyDauTien.Game.Contracts.DayShiftId.Night;

            InputContextManager.SetContext(InputContext.MinigameUI);
            BuildUi();
            string shiftTitle = isDaytimeScene ? "ÔN THI CUỐI KỲ PHÒNG P.204 (BAN NGÀY)" : "THỨC ĐÊM ÔN THI PHÒNG P.204 (BAN ĐÊM)";
            modal.ShowIntro(
                shiftTitle,
                "• Nhấn liên tục phím <b>[SPACE]</b> (hoặc bấm nút <b>HỌC BÀI</b>) để tăng tiến độ Thuộc bài lên <b>100%</b>.\n" +
                "• Thanh <b>Tỉnh táo</b> sẽ giảm dần — bấm <b>[1] Cà phê sữa đá</b> (+42% Tỉnh táo, 2 lượt) hoặc <b>[2] Bình Trà nóng</b> (+24% & giảm buồn ngủ 5.5s, 3 lượt).\n" +
                "• Hoàn thành để mở khóa quyền vào phòng thi <b>Tòa B</b>!",
                null);
        }

        public void SetDaytimeForTest(bool daytime)
        {
            isDaytimeScene = daytime;
            if (actorDeskImg != null)
                actorDeskImg.sprite = FinalExamAssets.LoadNightStudyStraightScene(currentAction, isDaytimeScene);
            if (dayHeaderBannerText != null)
                dayHeaderBannerText.text = isDaytimeScene
                    ? "ÔN THI CUỐI KỲ PHÒNG P.204 (BAN NGÀY)"
                    : "THỨC ĐÊM ÔN THI PHÒNG P.204";
        }
        public void DismissIntroForTest() => modal?.Hide();
        public void ShowResultForTest(bool won) => OpenResultCard(won);

        public bool IsRunning => running;
        public float Progress => progress;
        public float Alertness => alertness;
        public void SimulateStudyTapForTest() => DoStudyTap();
        public void SimulateCoffeeForTest() => UseCoffee();
        public void SimulateTeaForTest() => UseTea();

        public void SnapActionFrameForTest(string action, int frameIdx, string popupText = "")
        {
            modal?.Hide();
            currentAction = action;
            playingDrinkAnim = false; // Freeze on exact pose for crisp verification capture
            actionTimer = 0f;
            if (actorDeskImg != null)
                actorDeskImg.sprite = FinalExamAssets.LoadNightStudyStraightScene(action, isDaytimeScene);
            if (!string.IsNullOrEmpty(popupText) && floatPopupTxt != null)
            {
                floatPopupTxt.text = popupText;
                floatPopupTxt.gameObject.SetActive(true);
                floatPopupTxt.rectTransform.anchoredPosition = new Vector2(-10f, 152f);
                floatTimer = 99f;
            }
            if (action == "coffee" && coffeeLeft == MaxCoffeeUses) { coffeeLeft--; alertness = 100f; }
            if (action == "tea" && teaLeft == MaxTeaUses) { teaLeft--; teaCalmTimer = 5.5f; alertness = 88f; }
            RefreshHud();
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamStudyNightCanvas", 1450);

            var dim = FinalExamAssets.CreateImage("Dim", canvas.transform, null, new Color(0.16f, 0.10f, 0.07f, 1f));
            FinalExamAssets.Stretch(dim.rectTransform);

            // Warm Cozy Top Title Banner (dynamically switches Morning/Afternoon vs Night title!)
            var titleImg = FinalExamAssets.CreatePixelSlicedImage("TitleBanner", canvas.transform, FinalExamAssets.PxFrameGoldNavy, Color.white, 0.55f);
            SetAnchors(titleImg.rectTransform, 0.01f, 0.932f, 0.99f, 0.996f);
            dayHeaderBannerText = FinalExamAssets.CreateText("TitleTxt", titleImg.transform,
                isDaytimeScene
                    ? "ÔN THI CUỐI KỲ PHÒNG P.204 (BAN NGÀY)"
                    : "THỨC ĐÊM ÔN THI PHÒNG P.204",
                19f, new Color(1f, 0.95f, 0.72f), TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(dayHeaderBannerText.rectTransform, 6f);

            // Exact Ornate Alertness & Progress Bar Frames straight from user reference!
            BuildExactOrnateBar(canvas.transform, "AlertnessBar", new Vector2(0.025f, 0.870f), new Vector2(0.490f, 0.928f),
                FinalExamAssets.HdrBarAlertFrame, new Color(0.20f, 0.84f, 0.44f), out alertnessFill, out alertnessText, "Tỉnh táo: 92%");

            BuildExactOrnateBar(canvas.transform, "ProgressBar", new Vector2(0.515f, 0.870f), new Vector2(0.980f, 0.928f),
                FinalExamAssets.HdrBarProgFrame, new Color(0.18f, 0.68f, 0.96f), out progressFill, out progressText, "Thuộc bài: 0%");

            // Full Straight-Desk Dorm Room P.204 (automatically Sunlit Day during Morning/Afternoon, Cozy Night at Night!)
            actorDeskImg = FinalExamAssets.CreateImage("RoomStage", canvas.transform, FinalExamAssets.LoadNightStudyStraightScene("study", isDaytimeScene), Color.white);
            actorDeskImg.preserveAspect = false;
            SetAnchors(actorDeskImg.rectTransform, 0.02f, 0.125f, 0.98f, 0.865f);
            var roomRt = actorDeskImg.rectTransform;

            // Floating "+42% Tỉnh táo" green text above player's head
            floatPopupTxt = FinalExamAssets.CreateText("FloatPopup", roomRt, "", 24f, new Color(0.62f, 1f, 0.56f), TextAlignmentOptions.Center, FontStyles.Bold);
            floatPopupTxt.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            floatPopupTxt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            floatPopupTxt.rectTransform.sizeDelta = new Vector2(320f, 44f);
            floatPopupTxt.rectTransform.anchoredPosition = new Vector2(-10f, 150f);
            floatPopupTxt.gameObject.SetActive(false);

            // Keep floor 100% clean (no permanent tutorial text on the room floor!)
            statusText = FinalExamAssets.CreateText("Status", roomRt, "",
                17f, new Color(0.96f, 0.97f, 1f, 0.92f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(statusText.rectTransform, 0.08f, 0.015f, 0.92f, 0.085f);
            statusText.gameObject.SetActive(false);

            // Eyelid vignette
            topEyelid = FinalExamAssets.CreateImage("TopEyelid", roomRt, null, new Color(0.02f, 0.02f, 0.05f, 0f));
            topEyelid.rectTransform.anchorMin = new Vector2(0f, 1f);
            topEyelid.rectTransform.anchorMax = new Vector2(1f, 1f);
            topEyelid.rectTransform.pivot = new Vector2(0.5f, 1f);
            topEyelid.rectTransform.sizeDelta = Vector2.zero;
            topEyelid.raycastTarget = false;

            bottomEyelid = FinalExamAssets.CreateImage("BottomEyelid", roomRt, null, new Color(0.02f, 0.02f, 0.05f, 0f));
            bottomEyelid.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomEyelid.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomEyelid.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomEyelid.rectTransform.sizeDelta = Vector2.zero;
            bottomEyelid.raycastTarget = false;

            // --- Exact 4 Ornate Bottom Dock Buttons straight from user reference! ---
            BuildExactDockButton("StudyBtn", new Vector2(0.02f, 0.015f), new Vector2(0.275f, 0.112f),
                FinalExamAssets.DockBtnStudy, DoStudyTap, out _, null, null);

            coffeeBtn = BuildExactDockButton("CoffeeBtn", new Vector2(0.292f, 0.015f), new Vector2(0.558f, 0.112f),
                FinalExamAssets.DockBtnCoffee, UseCoffee, out coffeeCountTxt, $"Số lượng: {coffeeLeft}/{MaxCoffeeUses}", coffeePips);

            teaBtn = BuildExactDockButton("TeaBtn", new Vector2(0.575f, 0.015f), new Vector2(0.848f, 0.112f),
                FinalExamAssets.DockBtnTea, UseTea, out teaCountTxt, $"Số lượng: {teaLeft}/{MaxTeaUses}", teaPips);

            BuildExactDockButton("ExitBtn", new Vector2(0.862f, 0.015f), new Vector2(0.985f, 0.112f),
                FinalExamAssets.DockBtnExit, () => Close(false), out _, null, null);

            modal = FinalExamModalOverlay.Create(canvas.transform);
            RefreshHud();
        }

        void Update()
        {
            if (!running || finished) return;
            if (canvas == null || actorDeskImg == null) { running = false; return; }
            if (modal != null && modal.IsVisible) return;

            if (Input.GetKeyDown(KeyCode.Escape)) { Close(false); return; }
            if (UnityEngine.EventSystems.EventSystem.current != null && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            if (Input.GetKeyDown(KeyCode.Space)) DoStudyTap();
            if (Input.GetKeyDown(KeyCode.Alpha1)) UseCoffee();
            if (Input.GetKeyDown(KeyCode.Alpha2)) UseTea();

            float dt = Time.unscaledDeltaTime;
            if (teaCalmTimer > 0f) teaCalmTimer = Mathf.Max(0f, teaCalmTimer - dt);

            if (playingDrinkAnim)
            {
                actionTimer += dt;
                if (actionTimer >= DrinkTotalDuration)
                {
                    playingDrinkAnim = false;
                    currentAction = "study";
                    actorDeskImg.sprite = FinalExamAssets.LoadNightStudyStraightScene("study", isDaytimeScene);
                }
            }

            if (floatTimer > 0f)
            {
                floatTimer -= dt;
                floatPopupTxt.rectTransform.anchoredPosition += new Vector2(0f, 24f * dt);
                if (floatTimer <= 0f) floatPopupTxt.gameObject.SetActive(false);
            }

            float baseDrain = 7.2f + (progress * 0.055f);
            if (teaCalmTimer > 0f) baseDrain *= 0.45f;
            alertness = Mathf.Max(0f, alertness - baseDrain * dt);

            RefreshHud();

            if (alertness <= 0.01f)
            {
                finished = true;
                GameEventManager.RaiseSystemToast("Bạn đã gục ngủ trên bàn học! Hãy cân đối lại thời điểm uống cà phê & bình trà nhé.", ToastSeverity.Warning);
                OpenResultCard(false);
            }
        }

        void DoStudyTap()
        {
            if (!running || finished) return;
            float gain = alertness > 30f ? 2.4f : 1.3f;
            progress = Mathf.Min(100f, progress + gain);
            alertness = Mathf.Max(0f, alertness - 0.55f);

            studyFrame = (studyFrame + 1) % 5;
            if (!playingDrinkAnim)
                actorDeskImg.sprite = FinalExamAssets.LoadNightStudyStraightScene("study", isDaytimeScene);

            RefreshHud();

            if (progress >= 100f)
            {
                finished = true;
                GameEventManager.RaiseSystemToast("Ôn bài cuối kỳ thành công! Bạn đã sẵn sàng vào phòng thi Tòa B!", ToastSeverity.Positive);
                OpenResultCard(true);
            }
        }

        void OpenResultCard(bool won)
        {
            if (won)
            {
                modal.ShowResult(
                    true,
                    "HOÀN THÀNH · 100% THUỘC BÀI!",
                    "ÔN THI CUỐI KỲ THÀNH CÔNG!",
                    "• Bạn đã nắm chắc toàn bộ kiến thức trọng tâm cho Tuần thi cuối kỳ.\n" +
                    "• <b>Đã mở khóa phòng thi Tòa B (Chặng 1 & 2)!</b>\n" +
                    "• Mẹo: Bạn có thể ghé <b>Tiệm Photocopy Thời Đại</b> bắn bóng kiếm Tài liệu trước khi lên Tòa B.",
                    () => Close(true));
            }
            else
            {
                modal.ShowResult(
                    false,
                    "HẾT TỈNH TÁO",
                    "BẠN ĐÃ GỤC NGỦ TRÊN BÀN HỌC!",
                    $"• Tiến độ đạt được: <b>{Mathf.FloorToInt(progress)}% / 100%</b>.\n" +
                    "• Hãy cân đối uống <b>Cà phê sữa đá [1]</b> và <b>Bình Trà nóng [2]</b> sớm hơn để giữ tỉnh táo tới 100%!",
                    () => Close(false));
            }
        }

        void UseCoffee()
        {
            if (!running || finished || coffeeLeft <= 0 || playingDrinkAnim) return;
            coffeeLeft--;
            alertness = Mathf.Min(100f, alertness + 42f);
            currentAction = "coffee";
            playingDrinkAnim = true;
            actionTimer = 0f;
            actorDeskImg.sprite = FinalExamAssets.LoadNightStudyStraightScene("coffee", isDaytimeScene);
            ShowFloatingPopup("+42% Tỉnh táo");
            statusText.text = "Ngụm cà phê sữa đá đậm đặc! Tỉnh táo tăng mạnh (+42%).";
            RefreshHud();
        }

        void UseTea()
        {
            if (!running || finished || teaLeft <= 0 || playingDrinkAnim) return;
            teaLeft--;
            alertness = Mathf.Min(100f, alertness + 24f);
            teaCalmTimer = 5.5f;
            currentAction = "tea";
            playingDrinkAnim = true;
            actionTimer = 0f;
            actorDeskImg.sprite = FinalExamAssets.LoadNightStudyStraightScene("tea", isDaytimeScene);
            ShowFloatingPopup("+24% Tỉnh táo (Trà êm)");
            statusText.text = "Rót chén trà ấm thơm lừng! Hồi +24% Tỉnh táo & giảm buồn ngủ trong 5.5 giây.";
            RefreshHud();
        }

        void ShowFloatingPopup(string msg)
        {
            if (floatPopupTxt == null) return;
            floatPopupTxt.text = msg;
            floatPopupTxt.rectTransform.anchoredPosition = new Vector2(-10f, 150f);
            floatPopupTxt.gameObject.SetActive(true);
            floatTimer = 1.2f;
        }

        void RefreshHud()
        {
            if (alertnessFill != null)
            {
                alertnessFill.fillAmount = alertness / 100f;
                alertnessFill.color = alertness < 28f
                    ? new Color(0.88f, 0.26f, 0.24f)
                    : (alertness < 55f ? new Color(0.95f, 0.72f, 0.22f) : new Color(0.24f, 0.76f, 0.38f));
            }
            if (alertnessText != null)
                alertnessText.text = teaCalmTimer > 0f ? $"Tỉnh táo: {Mathf.CeilToInt(alertness)}% (Trà êm)" : $"Tỉnh táo: {Mathf.CeilToInt(alertness)}%";
            if (progressFill != null) progressFill.fillAmount = progress / 100f;
            if (progressText != null) progressText.text = $"Thuộc bài: {Mathf.FloorToInt(progress)}%";

            if (coffeeBtn != null) coffeeBtn.interactable = coffeeLeft > 0;
            if (teaBtn != null) teaBtn.interactable = teaLeft > 0;
            if (coffeeCountTxt != null) coffeeCountTxt.text = $"Số lượng: {coffeeLeft}/{MaxCoffeeUses}";
            if (teaCountTxt != null) teaCountTxt.text = $"Số lượng: {teaLeft}/{MaxTeaUses}";

            for (int i = 0; i < coffeePips.Length; i++)
                if (coffeePips[i] != null) coffeePips[i].sprite = i < coffeeLeft ? FinalExamAssets.CozyPipOn : FinalExamAssets.CozyPipOff;
            for (int i = 0; i < teaPips.Length; i++)
                if (teaPips[i] != null) teaPips[i].sprite = i < teaLeft ? FinalExamAssets.CozyPipOn : FinalExamAssets.CozyPipOff;

            float drowsy = Mathf.Clamp01(1f - alertness / 60f);
            if (topEyelid != null)
            {
                topEyelid.color = new Color(0.02f, 0.02f, 0.05f, drowsy * 0.80f);
                topEyelid.rectTransform.sizeDelta = new Vector2(0f, drowsy * 170f);
            }
            if (bottomEyelid != null)
            {
                bottomEyelid.color = new Color(0.02f, 0.02f, 0.05f, drowsy * 0.80f);
                bottomEyelid.rectTransform.sizeDelta = new Vector2(0f, drowsy * 170f);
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

        static void BuildExactOrnateBar(Transform parent, string name, Vector2 min, Vector2 max, Sprite frameSp,
            Color fillCol, out Image fillImg, out TextMeshProUGUI label, string initialText)
        {
            var bg = FinalExamAssets.CreateImage(name, parent, frameSp, Color.white);
            bg.preserveAspect = false;
            SetAnchors(bg.rectTransform, min.x, min.y, max.x, max.y);

            var fillHolder = new GameObject("FillArea");
            fillHolder.transform.SetParent(bg.transform, false);
            var fhRt = fillHolder.AddComponent<RectTransform>();
            SetAnchors(fhRt, 0.090f, 0.22f, 0.966f, 0.78f);

            fillImg = FinalExamAssets.CreateImage("Fill", fhRt, FinalExamAssets.IsoUiRectWhite, fillCol);
            fillImg.preserveAspect = false;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            FinalExamAssets.Stretch(fillImg.rectTransform);

            label = FinalExamAssets.CreateText("Label", fhRt, initialText, 18f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(label.rectTransform);
        }

        Button BuildExactDockButton(string name, Vector2 min, Vector2 max, Sprite artSp,
            UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI countLabel, string countText, Image[] pipTargets)
        {
            var go = new GameObject(name);
            go.transform.SetParent(canvas.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = artSp;
            img.preserveAspect = false;
            img.color = Color.white;
            SetAnchors(go.GetComponent<RectTransform>(), min.x, min.y, max.x, max.y);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(() =>
            {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick?.Invoke();
            });

            countLabel = null;
            if (!string.IsNullOrEmpty(countText))
            {
                countLabel = FinalExamAssets.CreateText("Count", go.transform, countText, 14f, new Color(0.95f, 0.95f, 0.92f),
                    TextAlignmentOptions.Left, FontStyles.Normal);
                SetAnchors(countLabel.rectTransform, 0.215f, 0.18f, 0.65f, 0.46f);
            }

            if (pipTargets != null)
            {
                float startX = pipTargets.Length == 2 ? 0.775f : 0.725f;
                for (int i = 0; i < pipTargets.Length; i++)
                {
                    var pip = FinalExamAssets.CreateImage($"Pip_{i}", go.transform, FinalExamAssets.CozyPipOn, Color.white);
                    pip.raycastTarget = false;
                    float px = startX + i * 0.078f;
                    SetAnchors(pip.rectTransform, px, 0.28f, px + 0.068f, 0.72f);
                    pipTargets[i] = pip;
                }
            }

            return btn;
        }

        static void BuildCozyStatBar(Transform parent, string name, Vector2 min, Vector2 max, Sprite iconSp,
            Color fillCol, out Image fillImg, out TextMeshProUGUI label, string initialText)
        {
            var bg = FinalExamAssets.CreateImage(name, parent, FinalExamAssets.CozyBarFrame, Color.white);
            bg.type = Image.Type.Sliced;
            SetAnchors(bg.rectTransform, min.x, min.y, max.x, max.y);

            // Fill bar to right of square icon slot
            var fillHolder = new GameObject("FillArea");
            fillHolder.transform.SetParent(bg.transform, false);
            var fhRt = fillHolder.AddComponent<RectTransform>();
            SetAnchors(fhRt, 0.09f, 0.16f, 0.985f, 0.84f);

            fillImg = FinalExamAssets.CreateImage("Fill", fhRt, FinalExamAssets.IsoUiRectWhite, fillCol);
            fillImg.preserveAspect = false;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            FinalExamAssets.Stretch(fillImg.rectTransform);

            // Square icon badge on left
            var iconBox = FinalExamAssets.CreateImage("IconBox", bg.transform, FinalExamAssets.CozyBarFrame, Color.white);
            iconBox.type = Image.Type.Sliced;
            SetAnchors(iconBox.rectTransform, 0.005f, 0.06f, 0.088f, 0.94f);
            if (iconSp != null)
            {
                var ic = FinalExamAssets.CreateImage("Ic", iconBox.transform, iconSp, Color.white);
                FinalExamAssets.Stretch(ic.rectTransform, 4f);
            }

            label = FinalExamAssets.CreateText("Label", fhRt, initialText, 17f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(label.rectTransform);
        }

        Button BuildDockButton(string name, Vector2 min, Vector2 max, Sprite bgSp, Sprite iconSp,
            string title, string subText, UnityEngine.Events.UnityAction onClick)
        {
            return BuildDockButton(name, min, max, bgSp, iconSp, title, subText, onClick, out _, null);
        }

        Button BuildDockButton(string name, Vector2 min, Vector2 max, Sprite bgSp, Sprite iconSp,
            string title, string subText, UnityEngine.Events.UnityAction onClick,
            out TextMeshProUGUI subLabel, Image[] pipTargets)
        {
            var go = new GameObject(name);
            go.transform.SetParent(canvas.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = bgSp;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var rt = go.GetComponent<RectTransform>();
            SetAnchors(rt, min.x, min.y, max.x, max.y);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(() =>
            {
                if (UnityEngine.EventSystems.EventSystem.current != null)
                    UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
                onClick?.Invoke();
            });

            float textLeft = 0.06f;
            if (iconSp != null)
            {
                var ic = FinalExamAssets.CreateImage("Icon", go.transform, iconSp, Color.white);
                ic.raycastTarget = false;
                SetAnchors(ic.rectTransform, 0.04f, 0.14f, 0.21f, 0.86f);
                textLeft = 0.23f;
            }

            float textRight = pipTargets != null ? 0.72f : 0.94f;
            var t = FinalExamAssets.CreateText("Title", go.transform, title, 18f, new Color(1f, 0.96f, 0.84f),
                iconSp != null ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(t.rectTransform, textLeft, 0.46f, textRight, 0.90f);

            subLabel = FinalExamAssets.CreateText("Sub", go.transform, subText, 13f, new Color(0.88f, 0.92f, 0.96f),
                iconSp != null ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, FontStyles.Normal);
            SetAnchors(subLabel.rectTransform, textLeft, 0.10f, textRight, 0.48f);

            if (pipTargets != null)
            {
                for (int i = 0; i < pipTargets.Length; i++)
                {
                    var pip = FinalExamAssets.CreateImage($"Pip_{i}", go.transform, FinalExamAssets.CozyPipOn, Color.white);
                    pip.raycastTarget = false;
                    float px = 0.73f + i * 0.085f;
                    SetAnchors(pip.rectTransform, px, 0.30f, px + 0.072f, 0.70f);
                    pipTargets[i] = pip;
                }
            }

            return btn;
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
