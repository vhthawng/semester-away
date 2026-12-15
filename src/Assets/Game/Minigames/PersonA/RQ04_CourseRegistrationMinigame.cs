using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// RQ-04: Đăng ký Tín chỉ (Button Mashing / Tug-of-War Meter F5 inside an illustrated Dorm Laptop Stage).
    /// Renders a live HCMUS Course Registration Portal pixel-fitted inside q4-laptop-stage.png:
    /// - 3-second countdown to 00:00:00 portal opening with live jittering online-student counter (~4,892)
    /// - Spam F5 / Space / Click tactile F5 keycap to push connection progress 0% -> 100% against server drag
    /// - Periodic 502 Bad Gateway spikes (1.5s) increase drag + flash red popup alerts + shake laptop frame
    /// - Remaining seats tick down (30/60 -> 0/60 in 12s). Hit 100% to unlock the glowing Confirm Register button!
    /// </summary>
    public sealed class RQ04_CourseRegistrationMinigame : MinigameBase
    {
        const float CountdownDuration = 3.0f;
        const float RegistrationDuration = 16.0f;
        const int InitialSeats = 30;
        const float NormalDragPerSec = 18.0f;
        const float SpikeDragPerSec = 29.0f;
        const float MashGainPerPress = 6.2f;

        MinigameStageShell shell;
        RectTransform laptopScreenRect;

        TextMeshProUGUI onlineCounterText;
        TextMeshProUGUI seatsCounterText;
        TextMeshProUGUI timerText;
        TextMeshProUGUI portalStateText;
        Image tugBarFill;
        TextMeshProUGUI tugPercentText;

        GameObject countdownBanner;
        TextMeshProUGUI countdownClockText;

        GameObject spikeAlertPopup;
        TextMeshProUGUI spikeAlertText;

        Button f5MashButton;
        RectTransform f5KeyRect;
        Button confirmRegisterButton;
        Image confirmBtnImg;

        enum Phase { Intro, Countdown, Mashing, ReadyToConfirm, Result }
        Phase phase;

        float countdownTimer;
        float regTimeLeft;
        float progress; // 0..100
        float spikeCycleTimer;
        float spikeRemaining;
        float f5PressBounce;
        float onlineJitterTimer;
        int mashCount;
        MinigameResult pendingResult;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite laptopStageSp, Sprite f5KeySp, Sprite roundedSp)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ04_CourseRegistration",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                laptopStageSp, new Vector2(880f, 495f));
            shell.SetHeader("Q4 · ĐĂNG KÝ TÍN CHỈ KHTN — KÉO CO F5", "Spam [F5] / [Space] / Click phím F5 kéo thanh kết nối chạm 100% rồi bấm XÁC NHẬN trước khi hết slot!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Pixel-exact portal viewport fitted cleanly inside the black laptop bezel of q4-laptop-stage.png!
            // Measured UV: xMin=0.2396..0.7583, yMinBottom=0.3407..0.8593
            var screenGo = new GameObject("LaptopPortalScreen", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            screenGo.transform.SetParent(stage, false);
            laptopScreenRect = screenGo.GetComponent<RectTransform>();
            laptopScreenRect.anchorMin = new Vector2(0.244f, 0.346f);
            laptopScreenRect.anchorMax = new Vector2(0.754f, 0.854f);
            laptopScreenRect.offsetMin = Vector2.zero;
            laptopScreenRect.offsetMax = Vector2.zero;
            var screenImg = screenGo.GetComponent<Image>();
            screenImg.color = new Color(0.94f, 0.96f, 0.99f, 1f);

            // Browser URL bar + HCMUS Navy Portal Top Header inside laptop screen
            var topBar = UiFactory.CreatePanel("PortalHeader", laptopScreenRect, new Color(0.08f, 0.24f, 0.48f, 1f), null, false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 0.84f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.offsetMin = Vector2.zero;
            topBar.rectTransform.offsetMax = Vector2.zero;

            var urlTxt = UiFactory.CreateText("PortalUrl", topBar.transform, "🔒 dkmh.hcmus.edu.vn · CỔNG ĐĂNG KÝ HỌC PHẦN",
                bodyBold, 11.5f, new Color(0.95f, 0.98f, 1f, 1f), TextAlignmentOptions.Left);
            UiFactory.StretchFill(urlTxt.rectTransform, 10f, 2f, 130f, 2f);

            onlineCounterText = UiFactory.CreateText("OnlineCount", topBar.transform, "● 4,892 online",
                bodyBold, 11f, new Color(0.55f, 1f, 0.65f, 1f), TextAlignmentOptions.Right);
            UiFactory.StretchFill(onlineCounterText.rectTransform, 10f, 2f, 10f, 2f);

            // Course Row Card inside Portal (Giải tích 1B — Seats ticking down!)
            var courseRow = UiFactory.CreatePanel("CourseRow", laptopScreenRect, new Color(0.86f, 0.91f, 0.97f, 1f), roundedSp, false);
            courseRow.rectTransform.anchorMin = new Vector2(0.04f, 0.63f);
            courseRow.rectTransform.anchorMax = new Vector2(0.96f, 0.80f);
            courseRow.rectTransform.offsetMin = Vector2.zero;
            courseRow.rectTransform.offsetMax = Vector2.zero;

            var courseName = UiFactory.CreateText("CourseName", courseRow.transform, "MTH00003 · Giải tích 1B (Thầy dạy siêu hay)",
                bodyBold, 12.5f, new Color(0.10f, 0.18f, 0.30f, 1f), TextAlignmentOptions.Left);
            UiFactory.StretchFill(courseName.rectTransform, 10f, 2f, 150f, 2f);

            seatsCounterText = UiFactory.CreateText("SeatsLeft", courseRow.transform, "Còn 30 / 60 chỗ",
                bodyBold, 12.5f, new Color(0.80f, 0.22f, 0.16f, 1f), TextAlignmentOptions.Right);
            UiFactory.StretchFill(seatsCounterText.rectTransform, 10f, 2f, 10f, 2f);

            // Server Connection Tug-of-War Bar (0% -> 100%)
            portalStateText = UiFactory.CreateText("PortalState", laptopScreenRect, "Sẵn sàng bấm F5 khi mở cổng...",
                bodyBold, 12.5f, new Color(0.18f, 0.26f, 0.38f, 1f), TextAlignmentOptions.Left);
            portalStateText.rectTransform.anchorMin = new Vector2(0.04f, 0.52f);
            portalStateText.rectTransform.anchorMax = new Vector2(0.72f, 0.61f);
            portalStateText.rectTransform.offsetMin = Vector2.zero;
            portalStateText.rectTransform.offsetMax = Vector2.zero;

            timerText = UiFactory.CreateText("RegTimer", laptopScreenRect, "16.0s",
                displayBold, 14f, new Color(0.82f, 0.24f, 0.16f, 1f), TextAlignmentOptions.Right, FontStyles.Bold);
            timerText.rectTransform.anchorMin = new Vector2(0.72f, 0.52f);
            timerText.rectTransform.anchorMax = new Vector2(0.96f, 0.61f);
            timerText.rectTransform.offsetMin = Vector2.zero;
            timerText.rectTransform.offsetMax = Vector2.zero;

            var barBg = UiFactory.CreatePanel("TugBarBg", laptopScreenRect, new Color(0.18f, 0.22f, 0.28f, 1f), roundedSp, false);
            barBg.rectTransform.anchorMin = new Vector2(0.04f, 0.36f);
            barBg.rectTransform.anchorMax = new Vector2(0.96f, 0.50f);
            barBg.rectTransform.offsetMin = Vector2.zero;
            barBg.rectTransform.offsetMax = Vector2.zero;

            tugBarFill = UiFactory.CreatePanel("TugBarFill", barBg.transform, new Color(0.24f, 0.64f, 0.96f, 1f), roundedSp, false);
            tugBarFill.rectTransform.anchorMin = new Vector2(0f, 0f);
            tugBarFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            tugBarFill.rectTransform.offsetMin = new Vector2(3f, 3f);
            tugBarFill.rectTransform.offsetMax = new Vector2(-3f, -3f);

            tugPercentText = UiFactory.CreateText("TugPct", barBg.transform, "KẾT NỐI SERVER: 0%",
                bodyBold, 13f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(tugPercentText.rectTransform);

            // Confirm Registration Button (lights up bright emerald green when Tug-of-War hits 100%!)
            confirmRegisterButton = UiFactory.CreateCozyButton("BtnConfirmCourse", laptopScreenRect,
                "🔒 Đang tải danh sách lớp (Kéo đủ 100% để mở khóa)...",
                bodyBold, greenBtnSp, UiTheme.InkOnDark, out _, 13f, 1.3f, true);
            confirmBtnImg = confirmRegisterButton.GetComponent<Image>();
            var cfRt = confirmRegisterButton.GetComponent<RectTransform>();
            cfRt.anchorMin = new Vector2(0.08f, 0.08f);
            cfRt.anchorMax = new Vector2(0.92f, 0.29f);
            cfRt.offsetMin = Vector2.zero;
            cfRt.offsetMax = Vector2.zero;
            confirmRegisterButton.onClick.AddListener(HandleConfirmClick);

            // Red 502 Bad Gateway Spike Alert Popup inside Laptop Screen
            var spikeImg = UiFactory.CreatePanel("Spike502Popup", laptopScreenRect, new Color(0.76f, 0.14f, 0.14f, 0.95f), roundedSp, false);
            spikeImg.rectTransform.anchorMin = new Vector2(0.54f, 0.62f);
            spikeImg.rectTransform.anchorMax = new Vector2(0.97f, 0.82f);
            spikeImg.rectTransform.offsetMin = Vector2.zero;
            spikeImg.rectTransform.offsetMax = Vector2.zero;
            spikeAlertText = UiFactory.CreateText("SpikeTxt", spikeImg.transform, "⚠ 502 BAD GATEWAY!\nServer đang kéo tụt mạnh!",
                bodyBold, 11f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(spikeAlertText.rectTransform, 4f, 2f, 4f, 2f);
            spikeAlertPopup = spikeImg.gameObject;
            spikeAlertPopup.SetActive(false);

            // Pre-open 3-second Countdown Overlay inside Laptop Screen
            var cdImg = UiFactory.CreatePanel("CountdownOverlay", laptopScreenRect, new Color(0.06f, 0.12f, 0.22f, 0.90f), null, false);
            UiFactory.StretchFill(cdImg.rectTransform);
            countdownClockText = UiFactory.CreateText("CountdownClock", cdImg.transform, "23:59:57\nCHUẨN BỊ SPAM F5!",
                displayBold, 26f, new Color(1f, 0.90f, 0.34f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(countdownClockText.rectTransform, 14f, 14f, 14f, 14f);
            countdownBanner = cdImg.gameObject;
            countdownBanner.SetActive(false);

            // Tactile 3D Mechanical F5 Keycap resting right over the laptop keyboard below the screen!
            var f5Go = new GameObject("BtnF5MechanicalKey", typeof(RectTransform), typeof(Image), typeof(Button));
            f5Go.transform.SetParent(stage, false);
            f5KeyRect = f5Go.GetComponent<RectTransform>();
            f5KeyRect.anchorMin = f5KeyRect.anchorMax = new Vector2(0.50f, 0.18f);
            f5KeyRect.sizeDelta = new Vector2(156f, 88f);
            var f5Img = f5Go.GetComponent<Image>();
            f5Img.sprite = f5KeySp;
            f5Img.type = Image.Type.Simple;
            f5MashButton = f5Go.GetComponent<Button>();
            f5MashButton.onClick.AddListener(HandleMashF5);

            var f5Lbl = UiFactory.CreateText("F5Label", f5Go.transform, "F5 / SPACE\nSPAM TẢI LẠI!",
                displayBold, 14.5f, new Color(0.20f, 0.14f, 0.08f, 1f), TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.StretchFill(f5Lbl.rectTransform, 8f, 14f, 8f, 6f);
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            phase = Phase.Intro;
            countdownTimer = CountdownDuration;
            regTimeLeft = RegistrationDuration;
            progress = 0f;
            spikeCycleTimer = 2.0f;
            spikeRemaining = 0f;
            f5PressBounce = 0f;
            mashCount = 0;
            spikeAlertPopup.SetActive(false);
            countdownBanner.SetActive(false);
            SetConfirmUnlocked(false);
            RefreshPortalVisuals();

            shell.ShowIntro(
                "ĐĂNG KÝ TÍN CHỈ — SĂN LỚP GIẢI TÍCH 1B",
                "Hơn <b>4,800 sinh viên</b> đang cùng F5 Cổng Đào Tạo KHTN!\n" +
                "• Sau 3 giây đếm ngược, hãy <b>spam liên tục [F5] / [Space] / Click phím F5</b> kéo thanh kết nối lên <b>100%</b>.\n" +
                "• Cẩn thận đợt nghẽn <b>502 Bad Gateway</b> kéo tụt mạnh! Chạm 100% lập tức bấm <b>XÁC NHẬN</b> trước khi hết chỗ (+120 Xu, xong sớm còn >4s thưởng thêm +30 Xu)!",
                BeginCountdown);
        }

        void BeginCountdown()
        {
            shell.HideIntro();
            phase = Phase.Countdown;
            countdownTimer = CountdownDuration;
            countdownBanner.SetActive(true);
            RefreshPortalVisuals();
        }

        void Update()
        {
            if (!IsRunning) return;

            if (Time.frameCount != InputContextManager.LastChangedFrame && Input.GetKeyDown(KeyCode.Escape))
            {
                CancelMinigame();
                return;
            }

            float dt = Time.unscaledDeltaTime;

            // Tactile mechanical F5 key bounce back
            if (f5PressBounce > 0f && f5KeyRect != null)
            {
                f5PressBounce = Mathf.Max(0f, f5PressBounce - dt * 8f);
                float pressOffset = -f5PressBounce * 9f;
                f5KeyRect.anchoredPosition = new Vector2(0f, pressOffset);
                f5KeyRect.localScale = Vector3.one * (1f - f5PressBounce * 0.06f);
            }

            // Live jittering online student count
            onlineJitterTimer -= dt;
            if (onlineJitterTimer <= 0f)
            {
                onlineJitterTimer = 0.28f;
                int online = Random.Range(4780, 5140);
                if (onlineCounterText != null)
                    onlineCounterText.text = $"● {online:N0} online";
            }

            if (phase == Phase.Countdown)
            {
                countdownTimer -= dt;
                int sec = Mathf.CeilToInt(Mathf.Max(0f, countdownTimer));
                int clockSec = 60 - Mathf.Clamp(sec, 1, 3);
                countdownClockText.text = sec > 0
                    ? $"23:59:{clockSec:00}\nCHUẨN BỊ SPAM F5! ({sec})"
                    : "00:00:00 — MỞ CỔNG!";

                if (countdownTimer <= 0f)
                {
                    countdownBanner.SetActive(false);
                    phase = Phase.Mashing;
                    progress = 8f;
                    shell.TriggerShake(5f, 0.16f);
                    RefreshPortalVisuals();
                }
                return;
            }

            if (phase != Phase.Mashing && phase != Phase.ReadyToConfirm)
                return;

            // Registration seat timer ticks down continuously!
            regTimeLeft = Mathf.Max(0f, regTimeLeft - dt);
            if (regTimeLeft <= 0f)
            {
                FinishRegistration(won: false);
                return;
            }

            if (phase == Phase.Mashing)
            {
                // Periodic 502 Bad Gateway network spikes (1.5s duration)
                if (spikeRemaining > 0f)
                {
                    spikeRemaining -= dt;
                    spikeAlertPopup.SetActive(Mathf.Sin(Time.unscaledTime * 18f) > -0.35f);
                    if (spikeRemaining <= 0f)
                    {
                        spikeAlertPopup.SetActive(false);
                        spikeCycleTimer = Random.Range(1.8f, 2.7f);
                    }
                }
                else
                {
                    spikeCycleTimer -= dt;
                    if (spikeCycleTimer <= 0f)
                    {
                        spikeRemaining = 1.7f;
                        shell.TriggerShake(8f, 0.28f);
                    }
                }

                // Server drag continuously pulls the tug-of-war bar backward
                float drag = spikeRemaining > 0f ? SpikeDragPerSec : NormalDragPerSec;
                progress = Mathf.Max(0f, progress - drag * dt);

                if (Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.Space))
                    HandleMashF5();
            }
            else if (phase == Phase.ReadyToConfirm)
            {
                // Pulse confirm button so player immediately hits it!
                float pulse = 1f + Mathf.Sin(Time.unscaledTime * 10f) * 0.035f;
                confirmRegisterButton.transform.localScale = Vector3.one * pulse;
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.F5))
                    HandleConfirmClick();
            }

            RefreshPortalVisuals();
        }

        void HandleMashF5()
        {
            if (phase != Phase.Mashing) return;

            mashCount++;
            f5PressBounce = 1f;
            progress = Mathf.Min(100f, progress + MashGainPerPress);

            if (progress >= 100f)
            {
                phase = Phase.ReadyToConfirm;
                spikeRemaining = 0f;
                spikeAlertPopup.SetActive(false);
                SetConfirmUnlocked(true);
                shell.TriggerShake(4f, 0.12f);
            }

            RefreshPortalVisuals();
        }

        void HandleConfirmClick()
        {
            if (phase != Phase.ReadyToConfirm) return;
            FinishRegistration(won: true);
        }

        void SetConfirmUnlocked(bool unlocked)
        {
            if (confirmRegisterButton == null) return;
            confirmRegisterButton.interactable = unlocked;
            var txt = confirmRegisterButton.GetComponentInChildren<TextMeshProUGUI>();
            if (txt != null)
            {
                txt.text = unlocked
                    ? "✓ XÁC NHẬN ĐĂNG KÝ NGAY! [ENTER / CLICK]"
                    : "🔒 Đang vượt nghẽn server (Kéo đủ 100% để mở khóa)...";
            }
            if (confirmBtnImg != null)
                confirmBtnImg.color = unlocked ? Color.white : new Color(0.55f, 0.58f, 0.62f, 0.85f);
            confirmRegisterButton.transform.localScale = Vector3.one;
        }

        void FinishRegistration(bool won)
        {
            phase = Phase.Result;
            spikeAlertPopup.SetActive(false);
            var q = ActiveQuest;
            int bonusCoins = (won && regTimeLeft > 4.0f) ? 30 : 0;

            if (won)
            {
                string rank = regTimeLeft > 5.0f ? "RANK S" : (regTimeLeft > 2.5f ? "RANK A" : "RANK B");
                Color rCol = regTimeLeft > 5.0f ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                pendingResult = MinigameResult.Success(q.questId,
                    $"Đăng ký thành công Giải tích 1B (còn {regTimeLeft:0.0}s, {mashCount} lần F5)!",
                    bonusCoins: bonusCoins);

                shell.ShowResult(rank, rCol, "ĐĂNG KÝ TÍN CHỈ THÀNH CÔNG!",
                    $"Vượt nghẽn sau <b>{mashCount} cú F5</b> · Còn dư <b>{regTimeLeft:0.1}s</b>!\n" +
                    $"Thưởng: <b>+{q.rewardCoins + bonusCoins} Xu</b>" +
                    (bonusCoins > 0 ? " (gồm +30 Xu bonus chốt sớm >4s!)" : ""),
                    () => CompleteMinigame(pendingResult));
            }
            else
            {
                pendingResult = MinigameResult.Failure(q.questId, "Hết chỗ mất rồi! Lớp Giải tích 1B đã 60/60.");
                shell.ShowResult("FULL 60/60", new Color(0.62f, 0.22f, 0.18f, 1f), "HẾT SLOT ĐĂNG KÝ!",
                    "Server quá tải và lớp đã kín 60/60 chỗ!\nChuẩn bị tay bấm F5 nhanh hơn rồi săn đợt bổ sung nhé!",
                    () => CompleteMinigame(pendingResult));
            }
        }

        void RefreshPortalVisuals()
        {
            int seatsLeft = Mathf.Clamp(Mathf.CeilToInt((regTimeLeft / RegistrationDuration) * InitialSeats), 0, InitialSeats);
            if (seatsCounterText != null)
                seatsCounterText.text = $"Còn {seatsLeft} / 60 chỗ";
            if (timerText != null)
                timerText.text = $"{regTimeLeft:0.1}s";

            if (tugBarFill != null)
            {
                tugBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress / 100f), 1f);
                tugBarFill.color = phase == Phase.ReadyToConfirm
                    ? new Color(0.22f, 0.78f, 0.42f, 1f)
                    : (spikeRemaining > 0f ? new Color(0.92f, 0.30f, 0.24f, 1f) : new Color(0.24f, 0.62f, 0.94f, 1f));
            }
            if (tugPercentText != null)
                tugPercentText.text = phase == Phase.ReadyToConfirm
                    ? "ĐÃ KẾT NỐI 100% — BẤM XÁC NHẬN NGAY!"
                    : $"KẾT NỐI SERVER: {progress:0}%";

            if (portalStateText != null)
            {
                portalStateText.text = phase == Phase.ReadyToConfirm
                    ? "✓ Đã vào được trang đăng ký!"
                    : (spikeRemaining > 0f
                        ? "⚠ NGHẼN 502! Spam F5 nhanh hơn!"
                        : "Đang kéo co vượt nghẽn server...");
                portalStateText.color = spikeRemaining > 0f
                    ? new Color(0.80f, 0.16f, 0.14f, 1f)
                    : new Color(0.16f, 0.26f, 0.40f, 1f);
            }
        }

        protected override void OnMinigameCleanup()
        {
            phase = Phase.Intro;
            if (shell != null) shell.HideAll();
        }
    }
}
