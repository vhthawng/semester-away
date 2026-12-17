using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.UI.Survival
{
    /// <summary>
    /// Observer-driven Survival HUD displaying Coins (rolling counter), Stamina & Sanity
    /// (dual-layer animated trailing bars + low-stat pulse + Exhausted/Overthinking pills),
    /// Knowledge (/300 milestone bar), Day/Shift Clock with Morning/Afternoon/Night emblem,
    /// Student Card status badge, floating delta popups, and severity-coded system toasts.
    /// </summary>
    public sealed class SurvivalHudUI : MonoBehaviour
    {
        [Header("Stamina Bar")]
        [SerializeField] Image staminaFill;
        [SerializeField] Image staminaTrailFill;
        [SerializeField] TextMeshProUGUI staminaValueText;
        [SerializeField] GameObject exhaustedBadge;

        [Header("Sanity Bar")]
        [SerializeField] Image sanityFill;
        [SerializeField] Image sanityTrailFill;
        [SerializeField] TextMeshProUGUI sanityValueText;
        [SerializeField] GameObject overthinkingBadge;

        [Header("Coins & Knowledge")]
        [SerializeField] TextMeshProUGUI coinsValueText;
        [SerializeField] Image knowledgeFill;
        [SerializeField] TextMeshProUGUI knowledgeValueText;

        [Header("Day / Shift Clock & Student Card")]
        [SerializeField] Image shiftIconImage;
        [SerializeField] Sprite morningIcon;
        [SerializeField] Sprite afternoonIcon;
        [SerializeField] Sprite nightIcon;
        [SerializeField] TextMeshProUGUI clockTimeText;
        [SerializeField] TextMeshProUGUI dayShiftText;
        [SerializeField] Image studentCardBadgeBg;
        [SerializeField] TextMeshProUGUI studentCardText;

        [Header("Floating Delta & System Toast")]
        [SerializeField] RectTransform deltaPopupAnchor;
        [SerializeField] TMP_FontAsset popupFont;
        [SerializeField] GameObject systemToastRoot;
        [SerializeField] Image systemToastBg;
        [SerializeField] TextMeshProUGUI systemToastText;

        static readonly Color StaminaNormalColor = new Color(0.26f, 0.78f, 0.45f, 1f);
        static readonly Color StaminaLowColor = new Color(0.92f, 0.34f, 0.24f, 1f);
        static readonly Color SanityNormalColor = new Color(0.42f, 0.62f, 0.92f, 1f);
        static readonly Color SanityLowColor = new Color(0.74f, 0.34f, 0.78f, 1f);
        static readonly Color KnowledgeNormalColor = new Color(0.28f, 0.56f, 0.84f, 1f);
        static readonly Color KnowledgePassedColor = new Color(0.92f, 0.72f, 0.22f, 1f);

        float displayedCoins;
        float targetCoins;
        float targetStaminaRatio = 1f;
        float targetSanityRatio = 1f;
        float targetKnowledgeRatio;
        float toastTimer;
        const int MaxPendingToasts = 3;
        readonly Queue<(string message, ToastSeverity severity)> pendingToasts = new Queue<(string, ToastSeverity)>();
        string lastClockText = "";
        HudSpotlightOverlay spotlightOverlay;

        readonly List<FloatingDeltaItem> activeDeltas = new List<FloatingDeltaItem>();

        public string DisplayedCoinsText => coinsValueText != null ? coinsValueText.text : "";
        public string DisplayedStaminaText => staminaValueText != null ? staminaValueText.text : "";
        public string DisplayedSanityText => sanityValueText != null ? sanityValueText.text : "";
        public string DisplayedKnowledgeText => knowledgeValueText != null ? knowledgeValueText.text : "";
        public string DisplayedDayShiftText => dayShiftText != null ? dayShiftText.text : "";
        public bool IsExhaustedBadgeVisible => exhaustedBadge != null && exhaustedBadge.activeSelf;
        public bool IsOverthinkingBadgeVisible => overthinkingBadge != null && overthinkingBadge.activeSelf;
        public bool IsSpotlightActive => spotlightOverlay != null && spotlightOverlay.IsActive;
        public string SpotlightKey => spotlightOverlay != null ? spotlightOverlay.TargetKey : "";

        public void WireReferences(
            Image stamFill, Image stamTrail, TextMeshProUGUI stamTxt, GameObject exhBadge,
            Image sanFill, Image sanTrail, TextMeshProUGUI sanTxt, GameObject ovtBadge,
            TextMeshProUGUI coinTxt, Image knowFill, TextMeshProUGUI knowTxt,
            Image shiftImg, Sprite mornSp, Sprite aftSp, Sprite nightSp,
            TextMeshProUGUI clkTxt, TextMeshProUGUI dayTxt,
            Image cardBg, TextMeshProUGUI cardTxt,
            RectTransform deltaAnchor, TMP_FontAsset font,
            GameObject toastRoot, Image toastBg, TextMeshProUGUI toastTxt)
        {
            staminaFill = stamFill;
            staminaTrailFill = stamTrail;
            staminaValueText = stamTxt;
            exhaustedBadge = exhBadge;
            sanityFill = sanFill;
            sanityTrailFill = sanTrail;
            sanityValueText = sanTxt;
            overthinkingBadge = ovtBadge;
            coinsValueText = coinTxt;
            knowledgeFill = knowFill;
            knowledgeValueText = knowTxt;
            shiftIconImage = shiftImg;
            morningIcon = mornSp;
            afternoonIcon = aftSp;
            nightIcon = nightSp;
            clockTimeText = clkTxt;
            dayShiftText = dayTxt;
            studentCardBadgeBg = cardBg;
            studentCardText = cardTxt;
            deltaPopupAnchor = deltaAnchor;
            popupFont = font;
            systemToastRoot = toastRoot;
            systemToastBg = toastBg;
            systemToastText = toastTxt;
        }

        void OnEnable()
        {
            GameEventManager.OnStatChanged += HandleStatChanged;
            GameEventManager.OnShiftChanged += HandleShiftChanged;
            GameEventManager.OnDayAdvanced += HandleDayAdvanced;
            GameEventManager.OnCurfewChanged += HandleCurfewChanged;
            GameEventManager.OnExhaustedChanged += HandleExhaustedChanged;
            GameEventManager.OnOverthinkingChanged += HandleOverthinkingChanged;
            GameEventManager.OnStudentCardChanged += HandleStudentCardChanged;
            GameEventManager.OnSystemToastRequested += HandleSystemToast;
            GameEventManager.OnHudHighlightRequested += HandleHudHighlightRequested;
            GameEventManager.OnHudSpotlightChanged += HandleHudSpotlightChanged;
        }

        void OnDisable()
        {
            GameEventManager.OnStatChanged -= HandleStatChanged;
            GameEventManager.OnShiftChanged -= HandleShiftChanged;
            GameEventManager.OnDayAdvanced -= HandleDayAdvanced;
            GameEventManager.OnCurfewChanged -= HandleCurfewChanged;
            GameEventManager.OnExhaustedChanged -= HandleExhaustedChanged;
            GameEventManager.OnOverthinkingChanged -= HandleOverthinkingChanged;
            GameEventManager.OnStudentCardChanged -= HandleStudentCardChanged;
            GameEventManager.OnSystemToastRequested -= HandleSystemToast;
            GameEventManager.OnHudHighlightRequested -= HandleHudHighlightRequested;
            GameEventManager.OnHudSpotlightChanged -= HandleHudSpotlightChanged;
            ClearSpotlight();
        }

        void Start()
        {
            if (systemToastRoot != null) systemToastRoot.SetActive(false);
            RefreshAllFromManagers(instant: true);
        }

        public void RefreshAllFromManagers(bool instant = false)
        {
            var stats = PlayerStatsManager.Instance;
            if (stats != null && stats.HasActiveSlot)
            {
                targetCoins = stats.Coins;
                if (instant) displayedCoins = targetCoins;
                if (coinsValueText != null) coinsValueText.text = $"{Mathf.RoundToInt(displayedCoins)} Xu";

                UpdateStaminaVisuals(stats.Stamina, stats.MaxStamina, instant);
                UpdateSanityVisuals(stats.Sanity, stats.MaxSanity, instant);
                UpdateKnowledgeVisuals(stats.Knowledge, instant);
                HandleExhaustedChanged(stats.IsExhausted);
                HandleOverthinkingChanged(stats.IsOverthinking);
                HandleStudentCardChanged(stats.HasStudentCard);
            }

            var cycle = DayCycleManager.Instance;
            if (cycle != null)
            {
                UpdateShiftVisuals(cycle.CurrentShift, cycle.DayIndex);
                if (clockTimeText != null) clockTimeText.text = cycle.FormattedClock;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Smooth rolling coins counter
            if (!Mathf.Approximately(displayedCoins, targetCoins))
            {
                float step = Mathf.Max(40f, Mathf.Abs(targetCoins - displayedCoins) * 6f) * dt;
                displayedCoins = Mathf.MoveTowards(displayedCoins, targetCoins, step);
                if (coinsValueText != null) coinsValueText.text = $"{Mathf.RoundToInt(displayedCoins)} Xu";
            }

            // Dual-layer trailing bar interpolation + low-stat pulse
            TickBarVisuals(staminaFill, staminaTrailFill, targetStaminaRatio, StaminaNormalColor, StaminaLowColor, dt);
            TickBarVisuals(sanityFill, sanityTrailFill, targetSanityRatio, SanityNormalColor, SanityLowColor, dt);

            if (knowledgeFill != null)
                knowledgeFill.fillAmount = Mathf.Lerp(knowledgeFill.fillAmount, targetKnowledgeRatio, dt * 8f);

            // Digital clock readout refresh only when minute changes
            var cycle = DayCycleManager.Instance;
            if (cycle != null && clockTimeText != null)
            {
                string clk = cycle.FormattedClock;
                if (clk != lastClockText)
                {
                    lastClockText = clk;
                    clockTimeText.text = clk;
                }
            }

            // System toast auto-hide
            if (toastTimer > 0f)
            {
                toastTimer -= dt;
                if (toastTimer <= 0f && systemToastRoot != null)
                {
                    systemToastRoot.SetActive(false);
                    if (pendingToasts.Count > 0)
                    {
                        var next = pendingToasts.Dequeue();
                        ShowSystemToast(next.message, next.severity);
                    }
                }
            }

            // Animate floating stat delta popups
            for (int i = activeDeltas.Count - 1; i >= 0; i--)
            {
                var item = activeDeltas[i];
                item.elapsed += dt;
                float p = Mathf.Clamp01(item.elapsed / item.duration);
                if (item.rect != null)
                    item.rect.anchoredPosition = item.startPos + Vector2.up * (36f * p);
                if (item.label != null)
                {
                    var c = item.baseColor;
                    c.a = p < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (p - 0.65f) / 0.35f);
                    item.label.color = c;
                }
                if (item.elapsed >= item.duration)
                {
                    if (item.rect != null) Destroy(item.rect.gameObject);
                    activeDeltas.RemoveAt(i);
                }
            }
        }

        void TickBarVisuals(Image mainFill, Image trailFill, float targetRatio, Color normalColor, Color lowColor, float dt)
        {
            if (mainFill != null)
            {
                mainFill.fillAmount = Mathf.Lerp(mainFill.fillAmount, targetRatio, dt * 12f);
                if (targetRatio <= 0.25f)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
                    mainFill.color = Color.Lerp(lowColor, Color.white, pulse * 0.28f);
                }
                else
                {
                    mainFill.color = normalColor;
                }
            }
            if (trailFill != null)
            {
                float speed = trailFill.fillAmount > targetRatio ? 2.4f : 12f;
                trailFill.fillAmount = Mathf.Lerp(trailFill.fillAmount, targetRatio, dt * speed);
            }
        }

        void HandleStatChanged(StatChangedEvent e)
        {
            switch (e.statType)
            {
                case StatType.Coins:
                    targetCoins = e.newValue;
                    if (Mathf.Abs(e.delta) >= 1f)
                        SpawnDeltaPopup($"{(e.delta > 0 ? "+" : "")}{Mathf.RoundToInt(e.delta)} Xu", e.delta > 0 ? new Color(1f, 0.86f, 0.32f, 1f) : new Color(0.96f, 0.45f, 0.38f, 1f));
                    break;
                case StatType.Stamina:
                    UpdateStaminaVisuals(e.newValue, e.maxValue, instant: false);
                    if (Mathf.Abs(e.delta) >= 5f)
                        SpawnDeltaPopup($"{(e.delta > 0 ? "+" : "")}{Mathf.RoundToInt(e.delta)} Thể lực", e.delta > 0 ? StaminaNormalColor : StaminaLowColor);
                    break;
                case StatType.MaxStamina:
                    if (e.delta > 0.1f)
                        SpawnDeltaPopup($"+{Mathf.RoundToInt(e.delta)} Max Thể lực!", new Color(0.45f, 0.96f, 0.62f, 1f));
                    break;
                case StatType.Sanity:
                    UpdateSanityVisuals(e.newValue, e.maxValue, instant: false);
                    if (Mathf.Abs(e.delta) >= 5f)
                        SpawnDeltaPopup($"{(e.delta > 0 ? "+" : "")}{Mathf.RoundToInt(e.delta)} Tinh thần", e.delta > 0 ? SanityNormalColor : SanityLowColor);
                    break;
                case StatType.Knowledge:
                    UpdateKnowledgeVisuals(Mathf.RoundToInt(e.newValue), instant: false);
                    if (Mathf.Abs(e.delta) >= 1f)
                        SpawnDeltaPopup($"+{Mathf.RoundToInt(e.delta)} Kiến thức", new Color(0.54f, 0.84f, 1f, 1f));
                    break;
            }
        }

        void HandleShiftChanged(ShiftChangedEvent e) => UpdateShiftVisuals(e.currentShift, e.dayIndex);
        void HandleDayAdvanced(int day)
        {
            var cycle = DayCycleManager.Instance;
            UpdateShiftVisuals(cycle != null ? cycle.CurrentShift : DayShiftId.Morning, day);
        }
        void HandleCurfewChanged(bool _)
        {
            var cycle = DayCycleManager.Instance;
            if (cycle != null) UpdateShiftVisuals(cycle.CurrentShift, cycle.DayIndex);
        }

        void HandleExhaustedChanged(bool exhausted)
        {
            if (exhaustedBadge != null) exhaustedBadge.SetActive(exhausted);
        }

        void HandleOverthinkingChanged(bool overthinking)
        {
            if (overthinkingBadge != null) overthinkingBadge.SetActive(overthinking);
        }

        void HandleStudentCardChanged(bool hasCard)
        {
            if (studentCardText != null)
                studentCardText.text = hasCard ? "Thẻ SV Nhựa" : "Chưa có Thẻ SV";
            if (studentCardBadgeBg != null)
                studentCardBadgeBg.color = hasCard
                    ? new Color(0.16f, 0.44f, 0.72f, 1f)
                    : new Color(0.42f, 0.38f, 0.34f, 0.85f);
        }

        void HandleHudHighlightRequested(string hudKey, float seconds) => RequestHighlight(hudKey, seconds);
        void HandleHudSpotlightChanged(string hudKey, float seconds) => RequestSpotlight(hudKey, seconds);

        /// <summary>
        /// Darkens the whole HUD except one readout and frames it in gold while the guide
        /// mentions that stat. An empty key clears the spotlight; seconds &lt;= 0 keeps it
        /// visible until the next line changes key or clears it.
        /// </summary>
        public bool RequestSpotlight(string hudKey, float seconds = 0f)
        {
            if (string.IsNullOrEmpty(hudKey))
            {
                ClearSpotlight();
                return true;
            }

            EnsureSpotlightOverlay();
            if (spotlightOverlay == null) return false;
            var target = ResolveSpotlightTarget(hudKey);
            if (target == null) return false;
            spotlightOverlay.Show(target, hudKey, seconds);
            return true;
        }

        public void ClearSpotlight()
        {
            spotlightOverlay?.Hide();
        }

        void EnsureSpotlightOverlay()
        {
            if (spotlightOverlay != null) return;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            spotlightOverlay = HudSpotlightOverlay.Create(canvas.transform);
        }

        RectTransform ResolveSpotlightTarget(string hudKey)
        {
            switch (hudKey)
            {
                case GameIds.HUD_STAMINA:
                    return ResolveBarRow(staminaFill);
                case GameIds.HUD_SANITY:
                    return ResolveBarRow(sanityFill);
                case GameIds.HUD_KNOWLEDGE:
                    return ResolveBarRow(knowledgeFill);
                case GameIds.HUD_COINS:
                    return coinsValueText != null ? coinsValueText.transform.parent as RectTransform : null;
                case GameIds.HUD_STUDENT_CARD:
                    return studentCardText != null ? studentCardText.transform.parent as RectTransform : null;
                default:
                    return null;
            }
        }

        static RectTransform ResolveBarRow(Image fill)
        {
            if (fill == null) return null;
            if (fill.transform.parent == null) return null;
            return fill.transform.parent.parent as RectTransform;
        }

        /// <summary>
        /// Golden one-shot pulse over one HUD readout. Only tints a label and scales its row,
        /// so stamina/sanity bar values keep animating untouched.
        /// </summary>
        public bool RequestHighlight(string hudKey, float seconds = 1.8f)
        {
            switch (hudKey)
            {
                case GameIds.HUD_STAMINA:
                    return HighlightBarRow(staminaFill, staminaValueText, seconds);
                case GameIds.HUD_SANITY:
                    return HighlightBarRow(sanityFill, sanityValueText, seconds);
                case GameIds.HUD_KNOWLEDGE:
                    return HighlightBarRow(knowledgeFill, knowledgeValueText, seconds);
                case GameIds.HUD_COINS:
                    return HighlightLabel(coinsValueText, seconds);
                case GameIds.HUD_STUDENT_CARD:
                    return HighlightLabel(studentCardText, seconds);
                default:
                    return false;
            }
        }

        static bool HighlightBarRow(Image fill, TextMeshProUGUI label, float seconds)
        {
            RectTransform row = null;
            if (fill != null && fill.transform.parent != null)
                row = fill.transform.parent.parent as RectTransform;
            if (label == null && row == null) return false;
            return HudHighlightPulse.Play(label, row, seconds);
        }

        static bool HighlightLabel(TextMeshProUGUI label, float seconds)
        {
            if (label == null) return false;
            return HudHighlightPulse.Play(label, label.transform.parent as RectTransform, seconds);
        }

        /// <summary>
        /// One toast row under the clock: a new message waits for the visible one to finish
        /// (same text just refreshes its timer) so toasts never stack in several places.
        /// </summary>
        void HandleSystemToast(string message, ToastSeverity severity)
        {
            if (systemToastRoot == null || systemToastText == null) return;
            bool busy = systemToastRoot.activeSelf && toastTimer > 0f;
            if (busy && systemToastText.text != message)
            {
                if (pendingToasts.Count >= MaxPendingToasts) pendingToasts.Dequeue();
                pendingToasts.Enqueue((message, severity));
                return;
            }
            ShowSystemToast(message, severity);
        }

        public int PendingToastCount => pendingToasts.Count;
        public string DisplayedToastText => systemToastRoot != null && systemToastRoot.activeSelf && systemToastText != null
            ? systemToastText.text : "";

        void ShowSystemToast(string message, ToastSeverity severity)
        {
            systemToastText.text = message;
            if (systemToastBg != null)
            {
                systemToastBg.color = severity switch
                {
                    ToastSeverity.Positive => new Color(0.18f, 0.46f, 0.28f, 0.96f),
                    ToastSeverity.Warning => new Color(0.68f, 0.44f, 0.14f, 0.96f),
                    ToastSeverity.Critical => new Color(0.64f, 0.18f, 0.16f, 0.96f),
                    _ => new Color(0.24f, 0.20f, 0.16f, 0.94f)
                };
            }
            systemToastRoot.SetActive(true);
            toastTimer = severity == ToastSeverity.Critical ? 4.5f : 3.2f;
        }

        void UpdateStaminaVisuals(float val, float maxVal, bool instant)
        {
            float safeMax = Mathf.Max(1f, maxVal);
            targetStaminaRatio = Mathf.Clamp01(val / safeMax);
            if (instant)
            {
                if (staminaFill != null) staminaFill.fillAmount = targetStaminaRatio;
                if (staminaTrailFill != null) staminaTrailFill.fillAmount = targetStaminaRatio;
            }
            if (staminaValueText != null)
                staminaValueText.text = $"{Mathf.RoundToInt(val)} / {Mathf.RoundToInt(safeMax)}";
        }

        void UpdateSanityVisuals(float val, float maxVal, bool instant)
        {
            float safeMax = Mathf.Max(1f, maxVal);
            targetSanityRatio = Mathf.Clamp01(val / safeMax);
            if (instant)
            {
                if (sanityFill != null) sanityFill.fillAmount = targetSanityRatio;
                if (sanityTrailFill != null) sanityTrailFill.fillAmount = targetSanityRatio;
            }
            if (sanityValueText != null)
                sanityValueText.text = $"{Mathf.RoundToInt(val)} / {Mathf.RoundToInt(safeMax)}";
        }

        void UpdateKnowledgeVisuals(int knowledge, bool instant)
        {
            targetKnowledgeRatio = Mathf.Clamp01(knowledge / (float)SaveSlotData.PassingKnowledgeThreshold);
            if (instant && knowledgeFill != null) knowledgeFill.fillAmount = targetKnowledgeRatio;
            if (knowledgeFill != null)
                knowledgeFill.color = knowledge >= SaveSlotData.PassingKnowledgeThreshold ? KnowledgePassedColor : KnowledgeNormalColor;
            if (knowledgeValueText != null)
                knowledgeValueText.text = $"{knowledge} / {SaveSlotData.PassingKnowledgeThreshold}";
        }

        void UpdateShiftVisuals(DayShiftId shift, int dayIndex)
        {
            bool mustReturnHome = DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;
            if (dayShiftText != null)
                dayShiftText.text = mustReturnHome
                    ? $"Ngày {dayIndex} · Về nhà ngủ"
                    : $"Ngày {dayIndex} · {GameIds.DayShiftDisplayName(shift)}";
            if (clockTimeText != null)
                clockTimeText.color = mustReturnHome
                    ? new Color(1.0f, 0.80f, 0.34f, 1f)
                    : UiTheme.BannerGold;
            if (shiftIconImage != null)
            {
                shiftIconImage.sprite = shift switch
                {
                    DayShiftId.Morning => morningIcon,
                    DayShiftId.Afternoon => afternoonIcon,
                    _ => nightIcon
                };
            }
        }

        void SpawnDeltaPopup(string text, Color color)
        {
            if (deltaPopupAnchor == null) return;
            var go = new GameObject("DeltaPopup", typeof(RectTransform));
            go.transform.SetParent(deltaPopupAnchor, false);
            var rt = go.GetComponent<RectTransform>();
            Vector2 startPos = new Vector2(0f, -activeDeltas.Count * 22f);
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = startPos;
            rt.sizeDelta = new Vector2(220f, 24f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (popupFont != null) tmp.font = popupFont;
            tmp.text = text;
            tmp.fontSize = 15f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;

            activeDeltas.Add(new FloatingDeltaItem
            {
                rect = rt,
                label = tmp,
                startPos = startPos,
                baseColor = color,
                duration = 1.35f
            });
        }

        sealed class FloatingDeltaItem
        {
            public RectTransform rect;
            public TextMeshProUGUI label;
            public Vector2 startPos;
            public Color baseColor;
            public float elapsed;
            public float duration;
        }
    }
}
