using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Floating yellow circular "!" quest indicator mounted above campus/dorm locations
    /// whenever at least one assigned quest is ready to play (not on cooldown or locked).
    /// </summary>
    public sealed class WorldQuestBeacon : MonoBehaviour
    {
        public enum FinalExamBeaconKind
        {
            None = 0,
            DormDesk = 1,
            CampusPhotoShop = 2,
            CampusBuildingB = 3,
            CampusGym = 4,
            CampusNightHeist = 5
        }

        [SerializeField] string[] questIds;
        [SerializeField] bool showOnlyDuringCurfew;
        [SerializeField] bool alwaysVisible;
        [SerializeField] FinalExamBeaconKind finalExamKind = FinalExamBeaconKind.None;
        [SerializeField] GameObject badgeRoot;
        [SerializeField] Vector3 baseLocalPos = new Vector3(0f, 1.85f, -0.05f);

        static Sprite runtimeFallbackCircleSprite;

        public bool IsBeaconVisible => badgeRoot != null && badgeRoot.activeSelf;
        public string[] QuestIds => questIds;
        /// <summary>True while QuestGuidance points at this beacon (badge forced visible and pulsing).</summary>
        public bool IsGuidedTarget => QuestGuidance.Instance != null && QuestGuidance.Instance.IsGuiding
            && QuestGuidance.Instance.CurrentTarget == transform;
        Vector3 baseBadgeScale = Vector3.one;

        public void Configure(string[] targetQuestIds, Vector3 localOffset, TMP_FontAsset font, Sprite circleSprite)
        {
            showOnlyDuringCurfew = false;
            questIds = targetQuestIds;
            baseLocalPos = localOffset;
            EnsureVisual(font, circleSprite);
            RefreshVisibility();
        }

        public void ConfigureCurfewBeacon(Vector3 localOffset, TMP_FontAsset font, Sprite circleSprite = null)
        {
            alwaysVisible = false;
            showOnlyDuringCurfew = true;
            questIds = null;
            baseLocalPos = localOffset;
            EnsureVisual(font, circleSprite);
            RefreshVisibility();
        }

        public void ConfigureAlwaysVisible(Vector3 localOffset, TMP_FontAsset font, Sprite circleSprite = null)
        {
            alwaysVisible = true;
            showOnlyDuringCurfew = false;
            finalExamKind = FinalExamBeaconKind.None;
            questIds = null;
            baseLocalPos = localOffset;
            EnsureVisual(font, circleSprite);
            RefreshVisibility();
        }

        public void ConfigureFinalExamBeacon(FinalExamBeaconKind kind, Vector3 localOffset, TMP_FontAsset font, Sprite circleSprite = null)
        {
            alwaysVisible = false;
            showOnlyDuringCurfew = false;
            finalExamKind = kind;
            questIds = null;
            baseLocalPos = localOffset;
            EnsureVisual(font, circleSprite);
            RefreshVisibility();
        }

        void EnsureVisual(TMP_FontAsset font, Sprite circleSprite)
        {
            if (badgeRoot != null) return;
            if (circleSprite == null) circleSprite = GetOrCreateRuntimeCircleSprite();
            if (font == null) font = TMP_Settings.defaultFontAsset;

            badgeRoot = new GameObject("YellowQuestBeacon");
            badgeRoot.transform.SetParent(transform, false);
            badgeRoot.transform.localPosition = baseLocalPos;

            float invX = Mathf.Abs(transform.localScale.x) > 0.001f ? 1f / transform.localScale.x : 1f;
            float invY = Mathf.Abs(transform.localScale.y) > 0.001f ? 1f / transform.localScale.y : 1f;
            badgeRoot.transform.localScale = new Vector3(invX, invY, 1f);
            baseBadgeScale = badgeRoot.transform.localScale;

            float baseW = circleSprite != null && circleSprite.bounds.size.x > 0.01f ? circleSprite.bounds.size.x : 1f;

            // Outer dark-brown rim
            var rimGo = new GameObject("Rim");
            rimGo.transform.SetParent(badgeRoot.transform, false);
            rimGo.transform.localScale = Vector3.one * (0.76f / baseW);
            var rimSr = rimGo.AddComponent<SpriteRenderer>();
            rimSr.sprite = circleSprite;
            rimSr.color = new Color(0.24f, 0.14f, 0.05f, 1f);
            rimSr.sortingOrder = 26000;

            // Inner bright yellow circle
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(badgeRoot.transform, false);
            fillGo.transform.localScale = Vector3.one * (0.62f / baseW);
            var fillSr = fillGo.AddComponent<SpriteRenderer>();
            fillSr.sprite = circleSprite;
            fillSr.color = new Color(1.0f, 0.80f, 0.12f, 1f);
            fillSr.sortingOrder = 26001;

            // Bold "!" glyph
            var txtGo = new GameObject("Exclamation");
            txtGo.transform.SetParent(badgeRoot.transform, false);
            txtGo.transform.localPosition = new Vector3(0f, 0.01f, -0.02f);
            var tmp = txtGo.AddComponent<TextMeshPro>();
            tmp.font = font;
            tmp.text = "!";
            tmp.fontSize = 4.6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.26f, 0.14f, 0.04f, 1f);
            tmp.sortingOrder = 26002;
            tmp.rectTransform.sizeDelta = new Vector2(1.0f, 1.0f);
        }

        void OnEnable()
        {
            GameEventManager.OnQuestCooldownUpdated += HandleCooldown;
            GameEventManager.OnOverthinkingChanged += HandleBoolChanged;
            GameEventManager.OnCurfewChanged += HandleBoolChanged;
            GameEventManager.OnDayAdvanced += HandleDayAdvanced;
            GameEventManager.OnQuestCompleted += HandleCompleted;
            GameEventManager.OnStatChanged += HandleStatChanged;
            GameEventManager.OnFinalExamStateChanged += HandleFinalExamChanged;
            GameEventManager.OnShiftChanged += HandleShiftChanged;
            QuestGuidance.OnGuidanceChanged += HandleGuidanceChanged;
            if (badgeRoot != null) baseBadgeScale = badgeRoot.transform.localScale;
            RefreshVisibility();
        }

        void OnDisable()
        {
            GameEventManager.OnQuestCooldownUpdated -= HandleCooldown;
            GameEventManager.OnOverthinkingChanged -= HandleBoolChanged;
            GameEventManager.OnCurfewChanged -= HandleBoolChanged;
            GameEventManager.OnDayAdvanced -= HandleDayAdvanced;
            GameEventManager.OnQuestCompleted -= HandleCompleted;
            GameEventManager.OnStatChanged -= HandleStatChanged;
            GameEventManager.OnFinalExamStateChanged -= HandleFinalExamChanged;
            GameEventManager.OnShiftChanged -= HandleShiftChanged;
            QuestGuidance.OnGuidanceChanged -= HandleGuidanceChanged;
            if (badgeRoot != null) badgeRoot.transform.localScale = baseBadgeScale;
        }

        void Update()
        {
            if (badgeRoot == null || !badgeRoot.activeSelf) return;
            float bob = Mathf.Sin(Time.unscaledTime * 3.6f) * 0.09f;
            badgeRoot.transform.localPosition = baseLocalPos + new Vector3(0f, bob, 0f);

            if (IsGuidedTarget)
            {
                float pulse = 1f + 0.28f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f));
                badgeRoot.transform.localScale = baseBadgeScale * pulse;
            }
            else if (badgeRoot.transform.localScale != baseBadgeScale)
            {
                badgeRoot.transform.localScale = baseBadgeScale;
            }
        }

        public void RefreshVisibility()
        {
            if (badgeRoot == null) return;
            badgeRoot.SetActive(IsGuidedTarget || HasAnyReadyQuest());
        }

        public bool HasAnyReadyQuest()
        {
            if (alwaysVisible)
                return true;

            if (showOnlyDuringCurfew)
                return Application.isPlaying && DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep;

            if (finalExamKind != FinalExamBeaconKind.None)
            {
                if (!Application.isPlaying) return false;
                var feSlot = GameSession.Instance?.CurrentSlot;
                if (feSlot == null) return false;
                int today = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : Mathf.Max(1, feSlot.dayIndex);
                if (finalExamKind == FinalExamBeaconKind.CampusNightHeist)
                {
                    var shift = DayCycleManager.Instance != null ? DayCycleManager.Instance.CurrentShift : feSlot.CurrentShift;
                    return shift == DayShiftId.Night && !feSlot.examHeistCompleted && feSlot.examStageCompleted < 2 && feSlot.lastExamHeistAttemptDay != today;
                }
                if (!feSlot.IsFinalExamUnlocked) return false;
                return finalExamKind switch
                {
                    FinalExamBeaconKind.DormDesk => !feSlot.examStudiedAtDorm || (feSlot.examStageCompleted >= 3 && !feSlot.examPackingCompleted),
                    FinalExamBeaconKind.CampusPhotoShop => feSlot.examStageCompleted < 2 && feSlot.examDocCount < feSlot.RemainingDocumentExams,
                    FinalExamBeaconKind.CampusBuildingB => feSlot.examStudiedAtDorm && feSlot.examStageCompleted < 2 && feSlot.lastExamAttemptDay != today,
                    FinalExamBeaconKind.CampusGym => feSlot.examStudiedAtDorm && feSlot.examStageCompleted == 2 && feSlot.lastExamAttemptDay != today,
                    _ => false
                };
            }

            if (questIds == null || questIds.Length == 0) return false;
            if (!Application.isPlaying) return true;
            if (DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep) return false;
            var slot = GameSession.Instance?.CurrentSlot;
            var stats = PlayerStatsManager.Instance;
            bool overthinking = stats != null && stats.IsOverthinking;

            for (int i = 0; i < questIds.Length; i++)
            {
                string id = questIds[i];
                if (string.IsNullOrEmpty(id)) continue;

                // Regular classes & course registration close once Final Exam Week unlocks
                if (slot != null && slot.IsFinalExamUnlocked && (id == GameIds.RQ_03 || id == GameIds.RQ_04))
                    continue;

                if (id == GameIds.RQ_01 && stats != null && !stats.HasStudentCard)
                    continue;

                float cd = slot != null ? slot.GetQuestCooldown(id) : 0f;
                if (cd > 0.05f) continue;

                var data = RepeatableQuestCatalog.GetQuest(id);
                if (data == null) continue;
                if (overthinking && data.rewardSanity <= 0f) continue;

                return true;
            }
            return false;
        }

        static Sprite GetOrCreateRuntimeCircleSprite()
        {
            if (runtimeFallbackCircleSprite != null) return runtimeFallbackCircleSprite;
            const int Size = 48;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            float center = (Size - 1) * 0.5f;
            float radiusSq = 21.5f * 21.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    tex.SetPixel(x, y, (dx * dx + dy * dy) <= radiusSq ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            runtimeFallbackCircleSprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 48f);
            return runtimeFallbackCircleSprite;
        }

        void HandleCooldown(string _, float __) => RefreshVisibility();
        void HandleGuidanceChanged(string _) => RefreshVisibility();
        void HandleBoolChanged(bool _) => RefreshVisibility();
        void HandleDayAdvanced(int _) => RefreshVisibility();
        void HandleCompleted(string _, Minigames.Common.MinigameResult __) => RefreshVisibility();
        void HandleFinalExamChanged() => RefreshVisibility();
        void HandleShiftChanged(ShiftChangedEvent _) => RefreshVisibility();
        void HandleStatChanged(StatChangedEvent e)
        {
            if (e.statType == StatType.Sanity || e.statType == StatType.Knowledge)
                RefreshVisibility();
        }
    }
}
