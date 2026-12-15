using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Pooling;
using HocKyDauTien.Game.Minigames.Common;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.Minigames.PersonB
{
    /// <summary>
    /// RQ-06: Bưng khay cơm Căn-tin (Physics &amp; Movement).
    /// Virtual Inverted Pendulum balance simulation using q6-rice-tray.png while dodging
    /// pooled canteen crowd bumps using Left/Right arrows (or A/D). Survive 16 seconds.
    /// </summary>
    public sealed class RQ06_CanteenTrayBalanceMinigame : MinigameBase
    {
        const float DurationSeconds = 16f;
        const float SpillAngleDegrees = 42f;

        sealed class CrowdPasser
        {
            public Image visual;
            public float xPos;
            public float speed;
            public bool nudged;
        }

        MinigameStageShell shell;
        RectTransform trayPivotRect;
        RectTransform needleIndicatorRect;
        TextMeshProUGUI timerText;
        TextMeshProUGUI angleText;
        TextMeshProUGUI feedbackText;
        GenericObjectPool<Image> crowdPool;
        readonly List<CrowdPasser> passers = new List<CrowdPasser>();

        float angleDeg;
        float angularVel;
        float maxAngleReached;
        float elapsed;
        float nextCrowdSpawn;
        bool playing;
        bool waitingResult;
        float manualSteerInput;

        public float CurrentAngleDegrees => angleDeg;

        public void BuildStage(
            Transform canvasRoot,
            TMP_FontAsset displayBold, TMP_FontAsset bodyFont, TMP_FontAsset bodyBold,
            Sprite modalFrameSp, Sprite sectionBoxSp, Sprite woodBtnSp, Sprite greenBtnSp,
            Sprite roundedSp, Sprite riceTraySp)
        {
            shell = MinigameStageShell.Create(canvasRoot, "Minigame_RQ06_CanteenTrayBalance",
                displayBold, bodyFont, bodyBold, modalFrameSp, sectionBoxSp, woodBtnSp, greenBtnSp,
                null, new Vector2(880f, 495f));
            shell.StageBackground.color = new Color(0.24f, 0.19f, 0.15f, 1f);
            shell.SetHeader("Q6 · BƯNG KHAY CƠM CĂN-TIN", "Giữ [◀ / ▶] hoặc [A / D] cân bằng đĩa cơm sườn trứng trong 16s · Đừng nghiêng quá 42°!");
            shell.BindClose(CancelMinigame);

            var stage = shell.StageViewport;

            // Background walkway strip for pooled canteen crowd
            var floorBand = UiFactory.CreatePanel("WalkwayBand", stage, new Color(0.84f, 0.78f, 0.66f, 0.25f), roundedSp, false);
            floorBand.rectTransform.anchorMin = new Vector2(0.05f, 0.16f);
            floorBand.rectTransform.anchorMax = new Vector2(0.95f, 0.34f);
            floorBand.rectTransform.offsetMin = Vector2.zero;
            floorBand.rectTransform.offsetMax = Vector2.zero;

            var crowdHost = new GameObject("CanteenCrowdHost", typeof(RectTransform));
            crowdHost.transform.SetParent(stage, false);
            UiFactory.StretchFill(crowdHost.GetComponent<RectTransform>());
            crowdPool = new GenericObjectPool<Image>(() =>
            {
                var img = UiFactory.CreatePanel("CanteenStudent", crowdHost.transform, new Color(0.22f, 0.50f, 0.80f, 0.90f), roundedSp, false);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.rectTransform.sizeDelta = new Vector2(46f, 64f);
                var lbl = UiFactory.CreateText("Lbl", img.transform, "SV", bodyBold, 12f, Color.white, TextAlignmentOptions.Center);
                UiFactory.StretchFill(lbl.rectTransform);
                return img;
            }, crowdHost.transform, prewarmCount: 3);

            // Top HUD chips
            var timerPill = UiFactory.CreatePanel("TimerPill", stage, new Color(0.14f, 0.10f, 0.08f, 0.88f), roundedSp, false);
            timerPill.rectTransform.anchorMin = timerPill.rectTransform.anchorMax = timerPill.rectTransform.pivot = new Vector2(0f, 1f);
            timerPill.rectTransform.anchoredPosition = new Vector2(18f, -14f);
            timerPill.rectTransform.sizeDelta = new Vector2(190f, 34f);
            timerText = UiFactory.CreateText("TimerText", timerPill.transform, "Còn 16.0s", bodyBold, 14f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            UiFactory.StretchFill(timerText.rectTransform, 8f, 2f, 8f, 2f);

            var anglePill = UiFactory.CreatePanel("AnglePill", stage, new Color(0.14f, 0.10f, 0.08f, 0.88f), roundedSp, false);
            anglePill.rectTransform.anchorMin = anglePill.rectTransform.anchorMax = anglePill.rectTransform.pivot = new Vector2(1f, 1f);
            anglePill.rectTransform.anchoredPosition = new Vector2(-18f, -14f);
            anglePill.rectTransform.sizeDelta = new Vector2(210f, 34f);
            angleText = UiFactory.CreateText("AngleText", anglePill.transform, "Độ nghiêng: 0°", bodyBold, 14f, Color.white, TextAlignmentOptions.Center);
            UiFactory.StretchFill(angleText.rectTransform, 8f, 2f, 8f, 2f);

            // Tilting Tray Pivot + Illustrated 32-bit Rice Tray Sprite
            var pivotGo = new GameObject("TrayPivot", typeof(RectTransform));
            pivotGo.transform.SetParent(stage, false);
            trayPivotRect = pivotGo.GetComponent<RectTransform>();
            trayPivotRect.anchorMin = trayPivotRect.anchorMax = trayPivotRect.pivot = new Vector2(0.5f, 0.54f);
            trayPivotRect.sizeDelta = new Vector2(300f, 220f);

            var barImg = UiFactory.CreatePanel("TrayBar", trayPivotRect, new Color(0.45f, 0.30f, 0.18f, 1f), roundedSp, false);
            barImg.rectTransform.anchorMin = barImg.rectTransform.anchorMax = barImg.rectTransform.pivot = new Vector2(0.5f, 0.15f);
            barImg.rectTransform.sizeDelta = new Vector2(260f, 16f);

            var trayImg = new GameObject("RiceTraySprite", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            trayImg.transform.SetParent(trayPivotRect, false);
            trayImg.sprite = riceTraySp;
            trayImg.preserveAspect = true;
            trayImg.color = riceTraySp != null ? Color.white : new Color(0.86f, 0.86f, 0.88f, 1f);
            trayImg.rectTransform.anchorMin = trayImg.rectTransform.anchorMax = trayImg.rectTransform.pivot = new Vector2(0.5f, 0.55f);
            trayImg.rectTransform.sizeDelta = new Vector2(240f, 175f);

            // Bottom balance gauge bar
            var gaugeTrack = UiFactory.CreatePanel("BalanceGauge", stage, new Color(0.14f, 0.10f, 0.08f, 0.90f), roundedSp, false);
            gaugeTrack.rectTransform.anchorMin = gaugeTrack.rectTransform.anchorMax = gaugeTrack.rectTransform.pivot = new Vector2(0.5f, 0f);
            gaugeTrack.rectTransform.anchoredPosition = new Vector2(0f, 22f);
            gaugeTrack.rectTransform.sizeDelta = new Vector2(460f, 26f);

            var safeBand = UiFactory.CreatePanel("SafeZone", gaugeTrack.transform, new Color(0.24f, 0.72f, 0.38f, 0.65f), roundedSp, false);
            safeBand.rectTransform.anchorMin = safeBand.rectTransform.anchorMax = safeBand.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            safeBand.rectTransform.sizeDelta = new Vector2(220f, 18f);

            var needle = UiFactory.CreatePanel("AngleNeedle", gaugeTrack.transform, new Color(1f, 0.86f, 0.24f, 1f), roundedSp, false);
            needleIndicatorRect = needle.rectTransform;
            needleIndicatorRect.anchorMin = needleIndicatorRect.anchorMax = needleIndicatorRect.pivot = new Vector2(0.5f, 0.5f);
            needleIndicatorRect.sizeDelta = new Vector2(14f, 30f);

            // Left / Right push buttons for mouse support
            var btnLeft = UiFactory.CreateCozyButton("BtnSteerLeft", stage, "◀ Nghiêng Trái", bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13.5f, 1.4f, true);
            var lRt = btnLeft.GetComponent<RectTransform>();
            lRt.anchorMin = lRt.anchorMax = lRt.pivot = new Vector2(0f, 0f);
            lRt.anchoredPosition = new Vector2(20f, 16f);
            lRt.sizeDelta = new Vector2(160f, 40f);
            btnLeft.onClick.AddListener(() => manualSteerInput -= 1.0f);

            var btnRight = UiFactory.CreateCozyButton("BtnSteerRight", stage, "Nghiêng Phải ▶", bodyBold, woodBtnSp, UiTheme.InkOnWood, out _, 13.5f, 1.4f, true);
            var rRt = btnRight.GetComponent<RectTransform>();
            rRt.anchorMin = rRt.anchorMax = rRt.pivot = new Vector2(1f, 0f);
            rRt.anchoredPosition = new Vector2(-20f, 16f);
            rRt.sizeDelta = new Vector2(160f, 40f);
            btnRight.onClick.AddListener(() => manualSteerInput += 1.0f);

            feedbackText = UiFactory.CreateText("Feedback", stage, "", displayBold, 20f, UiTheme.BannerGold, TextAlignmentOptions.Center);
            feedbackText.rectTransform.anchorMin = new Vector2(0.2f, 0.80f);
            feedbackText.rectTransform.anchorMax = new Vector2(0.8f, 0.90f);
            feedbackText.rectTransform.offsetMin = Vector2.zero;
            feedbackText.rectTransform.offsetMax = Vector2.zero;
        }

        protected override void OnMinigameStart(RepeatableQuestDataSO questData)
        {
            playing = false;
            waitingResult = false;
            angleDeg = 4f;
            angularVel = 0f;
            maxAngleReached = 0f;
            elapsed = 0f;
            nextCrowdSpawn = 1.6f;
            ClearPassers();
            UpdateTrayVisuals();
            if (feedbackText != null) feedbackText.text = "";

            shell.ShowIntro(
                "BƯNG KHAY CƠM CĂN-TIN",
                "Giữ thăng bằng đĩa cơm sườn trứng bằng phím <b>◀ / ▶</b> (hoặc <b>A / D</b>) suốt 16 giây!\nCẩn thận các bạn sinh viên đi ngang qua va quẹt làm nghiêng khay.",
                BeginPlay);
        }

        void BeginPlay()
        {
            shell.HideIntro();
            playing = true;
            waitingResult = false;
        }

        void ClearPassers()
        {
            passers.Clear();
            crowdPool?.ReleaseAll();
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

            float dt = Time.unscaledDeltaTime;
            elapsed += dt;

            // Virtual inverted pendulum dynamics
            float input = Input.GetAxisRaw("Horizontal");
            float steerForce = input * 118f + manualSteerInput * 28f;
            manualSteerInput = 0f;

            float gravityTorque = 68f * Mathf.Sin(angleDeg * Mathf.Deg2Rad);
            float damping = -1.65f * angularVel;
            angularVel += (gravityTorque - steerForce + damping) * dt;
            angleDeg += angularVel * dt;

            maxAngleReached = Mathf.Max(maxAngleReached, Mathf.Abs(angleDeg));

            // Spawn & tick pooled canteen passers
            nextCrowdSpawn -= dt;
            if (nextCrowdSpawn <= 0f)
            {
                SpawnPasser();
                nextCrowdSpawn = 2.6f;
            }
            TickPassers(dt);

            UpdateTrayVisuals();

            if (Mathf.Abs(angleDeg) >= SpillAngleDegrees)
            {
                FinishRound(won: false);
                return;
            }

            if (elapsed >= DurationSeconds)
                FinishRound(won: true);
        }

        void SpawnPasser()
        {
            var img = crowdPool.Get();
            if (img == null) return;
            bool fromLeft = Random.value < 0.5f;
            var p = new CrowdPasser
            {
                visual = img,
                xPos = fromLeft ? -410f : 410f,
                speed = fromLeft ? 220f : -220f,
                nudged = false
            };
            img.rectTransform.anchoredPosition = new Vector2(p.xPos, -125f);
            passers.Add(p);
        }

        void TickPassers(float dt)
        {
            for (int i = passers.Count - 1; i >= 0; i--)
            {
                var p = passers[i];
                p.xPos += p.speed * dt;
                p.visual.rectTransform.anchoredPosition = new Vector2(p.xPos, -125f);

                if (!p.nudged && Mathf.Abs(p.xPos) < 28f)
                {
                    p.nudged = true;
                    float dir = p.speed > 0f ? 1f : -1f;
                    angularVel += dir * 24f;
                    shell.TriggerShake(5f, 0.16f);
                    if (feedbackText != null) feedbackText.text = "Coi chừng va quẹt!";
                }

                if (Mathf.Abs(p.xPos) > 450f)
                {
                    crowdPool.Release(p.visual);
                    passers.RemoveAt(i);
                }
            }
        }

        void UpdateTrayVisuals()
        {
            if (trayPivotRect != null)
                trayPivotRect.localRotation = Quaternion.Euler(0f, 0f, -angleDeg);

            if (needleIndicatorRect != null)
            {
                float norm = Mathf.Clamp(angleDeg / SpillAngleDegrees, -1f, 1f);
                needleIndicatorRect.anchoredPosition = new Vector2(norm * 214f, 0f);
            }

            float rem = Mathf.Max(0f, DurationSeconds - elapsed);
            if (timerText != null) timerText.text = $"Còn {rem:0.0}s";
            if (angleText != null)
            {
                int deg = Mathf.RoundToInt(Mathf.Abs(angleDeg));
                angleText.text = $"Độ nghiêng: {deg}°";
                angleText.color = deg > 28 ? new Color(1f, 0.45f, 0.38f, 1f) : Color.white;
            }
        }

        public void CompleteForTesting()
        {
            if (!IsRunning) return;
            if (shell.IsIntroVisible) BeginPlay();
            elapsed = DurationSeconds;
            FinishRound(won: true);
        }

        void FinishRound(bool won)
        {
            playing = false;
            waitingResult = true;
            ClearPassers();
            var q = ActiveQuest;

            if (won)
            {
                int bonus = maxAngleReached <= 22f ? 10 : 0;
                string rank = bonus > 0 ? "RANK S" : (maxAngleReached <= 32f ? "RANK A" : "RANK B");
                Color col = bonus > 0 ? new Color(0.86f, 0.52f, 0.06f, 1f) : new Color(0.18f, 0.56f, 0.30f, 1f);
                var result = MinigameResult.Success(q.questId,
                    $"Bưng khay cơm sườn trứng nguyên vẹn ({Mathf.RoundToInt(maxAngleReached)}° max)!",
                    bonusCoins: bonus);

                shell.ShowResult(rank, col, "GIAO KHAY CƠM AN TOÀN!",
                    $"Nghiêng tối đa: <b>{Mathf.RoundToInt(maxAngleReached)}°</b> / {SpillAngleDegrees:0}°\n" +
                    $"Thưởng: <b>+{q.rewardCoins + bonus} Xu</b> · <b>+{Mathf.RoundToInt(q.rewardStamina)} Thể lực</b>",
                    () => CompleteMinigame(result));
            }
            else
            {
                var result = MinigameResult.Failure(q.questId, "Nghiêng quá 42° làm đổ khay cơm căn-tin!");
                shell.ShowResult("ĐỔ CƠM", new Color(0.58f, 0.24f, 0.20f, 1f), "ĐỔ ĐĨA SƯỜN TRỨNG!",
                    "Khay cơm bị nghiêng quá mức cho phép.\nBấm Thử lại để bưng khay khác nhé!",
                    () => CompleteMinigame(result));
            }
        }

        protected override void OnMinigameCleanup()
        {
            playing = false;
            waitingResult = false;
            ClearPassers();
            if (shell != null) shell.HideAll();
        }
    }
}
