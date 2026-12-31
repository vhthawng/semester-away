using System;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Chặng 1 — Thi Lý Thuyết (Phòng học Tòa B góc nhìn chính diện 1-point theo Ảnh 1 mới):
    /// - Người chơi ngồi đúng tư thế quay lưng hướng lên bảng trên bàn gỗ đôi chuẩn phòng thi.
    /// - Thầy Giám thị đứng trên bục gỗ quay lưng viết bảng → hạ phấn ngoảnh đầu → quay mặt quan sát cả lớp.
    /// - Giữ [SPACE] để rút điện thoại tra AI dưới gầm bàn (đổi trạng thái nhân vật + sáng khung cận cảnh điện thoại góc phải dưới).
    /// </summary>
    public sealed class FinalExamStage1Minigame : MonoBehaviour
    {
        enum ProctorState { WritingBack, Warning, Looking }

        Canvas canvas;
        FinalExamModalOverlay modal;
        RectTransform stageRt;
        Image stageBgImg;
        Image proctorImg;
        Image alertImg;
        Image playerArrowImg;
        Image phoneInsetImg;
        Image stampImg;
        Image progressFill;
        TextMeshProUGUI timerText;
        TextMeshProUGUI progressText;
        TextMeshProUGUI stateText;

        ProctorState proctorState = ProctorState.WritingBack;
        float stateTimer;
        float animTimer;
        int consecutiveQuickChecks;
        float timeLeft = 90f;
        float progress;
        float aiSpeedMult = 1f;
        float aiHallucinationChance;

        bool running;
        bool caught;
        bool previewForceHold;
        bool testHoldInput;
        float caughtCloseTimer;
        Action<bool> onComplete;

        public void Launch(bool useDocBuff, Action<bool> callback)
        {
            if (running) return;
            onComplete = callback;
            running = true;
            caught = false;
            previewForceHold = false;
            progress = 0f;
            timeLeft = 90f;

            var buffs = EquipmentEffectResolver.GetCombinedBuffs();
            aiSpeedMult = Mathf.Max(1f, buffs.aiSpeedMultiplier);
            aiHallucinationChance = buffs.aiHallucinationChance;
            if (useDocBuff) aiSpeedMult += 0.30f;

            InputContextManager.SetContext(InputContext.MinigameUI);
            BuildUi();
            SwitchProctorState(ProctorState.WritingBack);
            UpdatePlayerVisual(false);
            string buffNote = useDocBuff ? "\n• <b>Đã kích hoạt Tài liệu Tiệm Photo (+30% tốc độ làm bài)!</b>" : "";
            modal.ShowIntro(
                "CHẶNG 1 · PHÒNG THI LÝ THUYẾT (TÒA B)",
                "• Khi thầy Giám thị <b>quay lưng viết bảng</b>: <b>GIỮ [SPACE]</b> để tra AI dưới gầm bàn làm bài.\n" +
                "• Khi thấy cảnh báo <b>[!]</b> hoặc thầy quay mặt xuống lớp: <b>THẢ PHÍM NGAY</b> để giả vờ làm bài!\n" +
                "• Đạt <b>100% Tiến độ</b> trước khi hết 01:30 để qua Môn 1 (mỗi ngày chỉ thi 1 lượt)." + buffNote,
                null);
        }

        public bool IsRunning => running;
        public bool IsProctorSafe => proctorState == ProctorState.WritingBack;
        public bool IsProctorWarning => proctorState == ProctorState.Warning;
        public bool IsProctorLooking => proctorState == ProctorState.Looking;
        public float Progress => progress;
        public void SetTestHoldSpace(bool hold) => testHoldInput = hold;
        public void SetAiSpeedMultForTest(float mult) => aiSpeedMult = mult;
        public void ForceProctorPhaseForTest(int p) => SwitchProctorState((ProctorState)Mathf.Clamp(p, 0, 2));

        public void SelectSeatForTest(int deskIndex) { }

        public void DismissIntroForTest() => modal?.Hide();

        public void SnapPreviewForTest(int deskIndex, float progressPct, bool holdingPhone)
        {
            modal?.Hide();
            progress = Mathf.Clamp(progressPct, 0f, 100f);
            previewForceHold = holdingPhone;
            SwitchProctorState(ProctorState.WritingBack);
            stateTimer = 99f;
            if (progressFill != null) progressFill.fillAmount = progress / 100f;
            if (progressText != null) progressText.text = $"Tiến độ bài thi: {Mathf.FloorToInt(progress)}%";
            UpdatePlayerVisual(holdingPhone);
        }

        void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = FinalExamAssets.CreateOverlayCanvas("FinalExamStage1Canvas", 1450);

            stageRt = FinalExamAssets.BuildFullBleedExamFrame(
                canvas.transform,
                FinalExamAssets.S1V4StageIdle,
                out stageBgImg,
                out var topHudRt,
                out var bottomHudRt);

            // --- TOP HUD (matching new Image 1) ---
            var header = FinalExamAssets.CreateText("Header", topHudRt,
                "CHẶNG 1 · PHÒNG THI LÝ THUYẾT (TÒA B)",
                19f, new Color(1f, 0.94f, 0.68f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(header.rectTransform, 0.02f, 0.54f, 0.98f, 0.96f);

            var barBorder = FinalExamAssets.CreatePixelSlicedImage("ProgressBorder", topHudRt, FinalExamAssets.PxBarFrame, Color.white, 0.65f);
            SetAnchors(barBorder.rectTransform, 0.015f, 0.10f, 0.665f, 0.52f);

            progressFill = FinalExamAssets.CreateImage("Fill", barBorder.transform, FinalExamAssets.PxBarFill ?? FinalExamAssets.IsoUiRectWhite, new Color(0.18f, 0.70f, 0.98f, 1f));
            progressFill.preserveAspect = false;
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            FinalExamAssets.Stretch(progressFill.rectTransform, 5f);

            progressText = FinalExamAssets.CreateText("ProgTxt", barBorder.transform, "Tiến độ bài thi: 0%", 15f, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            FinalExamAssets.Stretch(progressText.rectTransform);

            timerText = FinalExamAssets.CreateText("TimerTxt", topHudRt, "Thời gian: 01:30", 19f, new Color(1f, 0.87f, 0.45f), TextAlignmentOptions.Right, FontStyles.Bold);
            SetAnchors(timerText.rectTransform, 0.72f, 0.12f, 0.985f, 0.54f);

            // --- LIVE STAGE ACTORS (exact 1-point perspective alignment on 1016x450 stage) ---
            // 1. Proctor standing straight on wooden stage in front of center green chalkboard
            proctorImg = FinalExamAssets.CreateImage("Proctor", stageRt, FinalExamAssets.IsoS1Proctor(0), Color.white);
            proctorImg.preserveAspect = true;
            proctorImg.raycastTarget = false;
            SetAnchors(proctorImg.rectTransform, 0.464f, 0.525f, 0.530f, 0.755f);

            // Warning [!] beside proctor head
            alertImg = FinalExamAssets.CreateImage("AlertIcon", stageRt, FinalExamAssets.PropAlertExclaim, Color.white);
            alertImg.preserveAspect = true;
            alertImg.raycastTarget = false;
            SetAnchors(alertImg.rectTransform, 0.524f, 0.680f, 0.568f, 0.785f);
            alertImg.enabled = false;

            // 2. Golden bobbing arrow right above red-shirt player at bottom-left desk (Row 4 Col 1)
            playerArrowImg = FinalExamAssets.CreateImage("PlayerPointerArrow", stageRt, FinalExamAssets.PlayerPointerArrow, Color.white);
            playerArrowImg.preserveAspect = true;
            playerArrowImg.raycastTarget = false;
            SetAnchors(playerArrowImg.rectTransform, 0.200f, 0.292f, 0.236f, 0.376f);

            // 3. Bottom-right glowing AI phone hands inset with crisp 32-bit pixel gold-navy frame
            var insetFrame = FinalExamAssets.CreatePixelSlicedImage("PhoneInsetFrame", stageRt, FinalExamAssets.PxFrameGoldNavy, Color.white, 0.60f);
            insetFrame.raycastTarget = false;
            SetAnchors(insetFrame.rectTransform, 0.824f, 0.012f, 0.988f, 0.285f);
            phoneInsetImg = FinalExamAssets.CreateImage("PhoneUnderDesk", insetFrame.transform, FinalExamAssets.S1V4PhoneInset, Color.white);
            phoneInsetImg.preserveAspect = false;
            phoneInsetImg.raycastTarget = false;
            FinalExamAssets.Stretch(phoneInsetImg.rectTransform, 5f);

            // 4. Red suspended stamp on caught
            stampImg = FinalExamAssets.CreateImage("SuspendedStamp", canvas.transform, FinalExamAssets.PropStampSuspended, Color.white);
            stampImg.preserveAspect = true;
            stampImg.raycastTarget = false;
            SetAnchors(stampImg.rectTransform, 0.34f, 0.30f, 0.66f, 0.68f);
            stampImg.enabled = false;

            // --- BOTTOM HUD (concise live proctor status only — no tutorial text clutter!) ---
            stateText = FinalExamAssets.CreateText("StateTxt", bottomHudRt,
                "Giám thị đang viết bảng",
                17f, new Color(0.92f, 0.96f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            SetAnchors(stateText.rectTransform, 0.04f, 0.08f, 0.89f, 0.92f);

            var quitBtn = FinalExamAssets.CreateCozyButton("QuitBtn", bottomHudRt, "THOÁT", FinalExamAssets.PxBtnGold ?? FinalExamAssets.UiBtnGold, Color.white, new Color(0.18f, 0.11f, 0.03f), () => Close(false), 16f);
            SetAnchors(quitBtn.GetComponent<RectTransform>(), 0.905f, 0.14f, 0.988f, 0.86f);

            modal = FinalExamModalOverlay.Create(canvas.transform);
        }

        void SwitchProctorState(ProctorState next)
        {
            ProctorState prev = proctorState;
            proctorState = next;
            float tension = Mathf.Clamp01(progress / 100f); // Càng gần 100%, thầy quay càng nhanh & khó đoán!
            switch (next)
            {
                case ProctorState.WritingBack:
                {
                    // 40% xác suất "quay lại đột ngột lần 2" ngay sau khi vừa quay lên bảng!
                    bool quickDoubleCheck = prev == ProctorState.Looking && consecutiveQuickChecks < 2 && UnityEngine.Random.value < (0.36f + tension * 0.22f);
                    if (quickDoubleCheck)
                    {
                        consecutiveQuickChecks++;
                        stateTimer = UnityEngine.Random.Range(0.45f, 0.95f);
                    }
                    else
                    {
                        consecutiveQuickChecks = 0;
                        float minSafe = Mathf.Lerp(1.05f, 0.65f, tension);
                        float maxSafe = Mathf.Lerp(2.75f, 1.85f, tension);
                        stateTimer = UnityEngine.Random.Range(minSafe, maxSafe);
                    }
                    alertImg.enabled = false;
                    proctorImg.sprite = FinalExamAssets.IsoS1Proctor(0);
                    stateText.text = "Giám thị đang viết bảng";
                    stateText.color = new Color(0.86f, 0.96f, 0.88f);
                    break;
                }
                case ProctorState.Warning:
                    // Cửa sổ phản xạ nhanh & biến thiên khó đoán (0.34s .. 0.62s)
                    stateTimer = UnityEngine.Random.Range(Mathf.Lerp(0.42f, 0.32f, tension), Mathf.Lerp(0.64f, 0.48f, tension));
                    alertImg.enabled = true;
                    proctorImg.sprite = FinalExamAssets.IsoS1Proctor(1);
                    stateText.text = "CẢNH BÁO! Thầy đang quay đầu lại!";
                    stateText.color = new Color(1f, 0.86f, 0.36f);
                    break;
                case ProctorState.Looking:
                    stateTimer = UnityEngine.Random.Range(0.75f, 2.25f);
                    alertImg.enabled = false;
                    proctorImg.sprite = FinalExamAssets.IsoS1Proctor(3);
                    stateText.text = "NGUY HIỂM! Thầy đang quan sát cả lớp!";
                    stateText.color = new Color(1f, 0.44f, 0.44f);
                    break;
            }
        }

        void UpdatePlayerVisual(bool holding)
        {
            if (stageBgImg != null)
            {
                stageBgImg.sprite = holding
                    ? (FinalExamAssets.S1V4StageActive ?? FinalExamAssets.S1V4StageIdle)
                    : (FinalExamAssets.S1V4StageIdle ?? FinalExamAssets.S1V4StageActive);
            }

            if (phoneInsetImg != null)
            {
                phoneInsetImg.color = holding
                    ? Color.white
                    : new Color(0.75f, 0.80f, 0.88f, 0.72f);
            }
        }

        void Update()
        {
            if (!running) return;
            if (canvas == null || stageRt == null) { running = false; return; }
            if (modal != null && modal.IsVisible) return;
            float dt = Time.unscaledDeltaTime;

            if (caught)
            {
                caughtCloseTimer -= dt;
                if (caughtCloseTimer <= 0f)
                {
                    caughtCloseTimer = 999f;
                    modal.ShowResult(false, "ĐÌNH CHỈ THI", "CHƯA VƯỢT QUA CHẶNG 1!",
                        $"• {stateText.text}\n• Bạn đã dùng hết lượt thi hôm nay (-15 Tinh thần). Hãy về Phòng trọ P.204 ngủ qua ngày mới rồi thi lại!",
                        () => Close(false));
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape)) { Close(false); return; }

            timeLeft = Mathf.Max(0f, timeLeft - dt);
            timerText.text = $"Thời gian: {Mathf.FloorToInt(timeLeft / 60f):00}:{Mathf.FloorToInt(timeLeft % 60f):00}";
            if (timeLeft <= 0f)
            {
                TriggerFail("Hết giờ làm bài! Bạn chưa kịp hoàn thành 100% đề thi.");
                return;
            }

            stateTimer -= dt;
            animTimer += dt;

            if (playerArrowImg != null)
                playerArrowImg.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Sin(Time.unscaledTime * 5f) * 5f);

            if (proctorState == ProctorState.WritingBack)
            {
                proctorImg.sprite = FinalExamAssets.IsoS1Proctor(0);
                proctorImg.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(animTimer * 4.5f) * 2.5f, 0f);
            }
            else if (proctorState == ProctorState.Looking)
            {
                proctorImg.sprite = (Mathf.FloorToInt(animTimer * 1.8f) % 2 == 0)
                    ? FinalExamAssets.IsoS1Proctor(2)
                    : FinalExamAssets.IsoS1Proctor(3);
                proctorImg.rectTransform.anchoredPosition = Vector2.zero;
            }
            else
            {
                proctorImg.rectTransform.anchoredPosition = Vector2.zero;
            }

            if (stateTimer <= 0f)
            {
                if (proctorState == ProctorState.WritingBack) SwitchProctorState(ProctorState.Warning);
                else if (proctorState == ProctorState.Warning)
                {
                    // 22% xác suất nhử (ngoảnh đầu nhẹ rồi quay lại viết bảng, gây rối nhịp!)
                    bool fakeOut = UnityEngine.Random.value < 0.22f;
                    SwitchProctorState(fakeOut ? ProctorState.WritingBack : ProctorState.Looking);
                }
                else SwitchProctorState(ProctorState.WritingBack);
            }

            bool holding = previewForceHold || testHoldInput || Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0);
            UpdatePlayerVisual(holding);

            if (holding && !previewForceHold)
            {
                if (proctorState == ProctorState.Looking)
                {
                    TriggerFail("BỊ BẮT QUẢ TANG! Thầy Giám thị thấy bạn đang dùng AI dưới gầm bàn!");
                    return;
                }

                float heistMult = (GameSession.Instance?.CurrentSlot?.examHeistSpeedBuff == true) ? 1.20f : 1.0f;
                float rate = 5.4f * aiSpeedMult * heistMult;
                progress = Mathf.Min(100f, progress + rate * dt);
                if (aiHallucinationChance > 0f && UnityEngine.Random.value < aiHallucinationChance * dt * 0.4f)
                {
                    progress = Mathf.Max(0f, progress - 3.5f);
                    stateText.text = "AI Free bị Ảo giác! Lỡ viết nhầm công thức (-3.5% tiến độ)!";
                }
            }

            progressFill.fillAmount = progress / 100f;
            progressText.text = $"Tiến độ bài thi: {Mathf.FloorToInt(progress)}%";

            if (progress >= 100f)
            {
                GameEventManager.RaiseSystemToast("CHÚC MỪNG! Bạn đã vượt qua Chặng 1 — Thi Lý Thuyết!", ToastSeverity.Positive);
                modal.ShowResult(
                    true,
                    "HOÀN THÀNH CHẶNG 1 / 3!",
                    "QUA MÔN 1 — THI LÝ THUYẾT!",
                    $"• Hoàn thành <b>100%</b> đề thi (còn dư {Mathf.FloorToInt(timeLeft / 60f):00}:{Mathf.FloorToInt(timeLeft % 60f):00}) mà không bị giám thị phát hiện!\n" +
                    "• Tiến độ Tuần thi cuối kỳ: <b>1 / 3 môn</b>.\n" +
                    "• Bước tiếp theo: Về <b>Phòng trọ P.204</b> ngủ qua ngày mới, rồi quay lại <b>Tòa B</b> thi <b>Chặng 2 (Truyền phao)</b>!",
                    () => Close(true));
            }
        }

        void TriggerFail(string reason)
        {
            caught = true;
            caughtCloseTimer = 1.9f;
            proctorImg.sprite = FinalExamAssets.IsoS1Proctor(3);
            alertImg.enabled = true;
            stampImg.enabled = true;
            stateText.text = reason;
            stateText.color = new Color(1f, 0.35f, 0.35f);
            GameEventManager.RaiseSystemToast(reason, ToastSeverity.Critical);
        }

        void Close(bool won)
        {
            running = false;
            previewForceHold = false;
            testHoldInput = false;
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            InputContextManager.ResetToExploration();
            onComplete?.Invoke(won);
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
