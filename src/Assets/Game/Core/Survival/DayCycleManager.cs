using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Core.Survival
{
    /// <summary>
    /// Manages the 12 real-minute (720s) daily survival clock split into 3 shifts:
    /// Morning (06:00-12:00, 0-240s), Afternoon (12:00-18:00, 240-480s), Night (18:00-24:00, 480-720s).
    /// Handles night-time Sanity drain, sleep transitions, and ambient lighting interpolation.
    /// </summary>
    public sealed class DayCycleManager : MonoBehaviour
    {
        public const float MorningEndSec = 240f;
        public const float AfternoonEndSec = 480f;
        public const float CurfewStartSec = 460f;
        public const float MaxElapsedBeforeSleepSec = 719.5f;
        public const float NightDrainIntervalSec = 15f;
        public const float NightSanityDrainPerTick = 1.5f;

        static DayCycleManager instance;
        public static DayCycleManager Instance => instance;

        public static DayCycleManager EnsureInstance()
        {
            if (instance != null) return instance;
            var existing = FindAnyObjectByType<DayCycleManager>();
            if (existing != null)
            {
                instance = existing;
                return instance;
            }
            var go = new GameObject("DayCycleManager");
            instance = go.AddComponent<DayCycleManager>();
            DontDestroyOnLoad(go);
            return instance;
        }

        [SerializeField] float timeScale = 1f;
        [SerializeField] bool clockPaused;

        DayShiftId lastObservedShift = DayShiftId.Morning;
        float nightDrainTimer;
        bool lateNightWarningSentForDay;
        bool isNightRestrictedActivityActive;
        bool curfewNoticeSentForDay;
        bool lastObservedMustReturnHome;

        SaveSlotData Slot => GameSession.HasInstance || Application.isPlaying ? GameSession.Instance?.CurrentSlot : null;

        public int DayIndex => Slot != null ? Mathf.Max(1, Slot.dayIndex) : 1;
        public float DayElapsedSeconds => Slot != null ? Slot.dayElapsedSeconds : 0f;
        public DayShiftId CurrentShift => Slot != null ? Slot.CurrentShift : DayShiftId.Morning;
        public float NormalizedDayProgress => Mathf.Clamp01(DayElapsedSeconds / SaveSlotData.DayDurationSeconds);
        public bool ClockPaused { get => clockPaused; set => clockPaused = value; }
        public float TimeScale { get => timeScale; set => timeScale = Mathf.Max(0f, value); }
        public bool IsNightRestrictedActivityActive => isNightRestrictedActivityActive;
        public bool IsPastCurfew => DayElapsedSeconds >= CurfewStartSec;
        public bool MustReturnHomeToSleep => IsPastCurfew && !isNightRestrictedActivityActive;
        public bool CanSleepOvernight => IsPastCurfew;

        /// <summary>Maps 0..720s cleanly to 06:00..24:00 (1 real minute = 1.5 in-game hours).</summary>
        public string FormattedClock
        {
            get
            {
                float totalMinutes = 6f * 60f + NormalizedDayProgress * (18f * 60f);
                int hrs = Mathf.FloorToInt(totalMinutes / 60f) % 24;
                int mins = Mathf.FloorToInt(totalMinutes % 60f);
                return $"{hrs:00}:{mins:00}";
            }
        }

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            if (Slot != null)
            {
                lastObservedShift = Slot.CurrentShift;
                lastObservedMustReturnHome = MustReturnHomeToSleep;
            }
        }

        public void BeginNightRestrictedActivity(string activityName = "")
        {
            isNightRestrictedActivityActive = true;
            NotifyCurfewStateIfChanged();
        }

        public void EndNightRestrictedActivity()
        {
            isNightRestrictedActivityActive = false;
            NotifyCurfewStateIfChanged();
            if (IsPastCurfew)
            {
                GameEventManager.RaiseSystemToast(
                    "Đã kết thúc khám phá — hãy về Phòng trọ P.204 lên giường ngủ để bắt đầu ngày mới!",
                    ToastSeverity.Info);
            }
        }

        void Update()
        {
            if (clockPaused || Slot == null) return;
            if (InputContextManager.Current != InputContext.Exploration &&
                InputContextManager.Current != InputContext.MinigameMove)
                return;

            AdvanceSeconds(Time.deltaTime * timeScale);
        }

        public void AdvanceSeconds(float deltaSeconds)
        {
            if (Slot == null || deltaSeconds <= 0f) return;

            Slot.dayElapsedSeconds = Mathf.Min(Slot.dayElapsedSeconds + deltaSeconds, MaxElapsedBeforeSleepSec);

            if (Slot.dayElapsedSeconds >= CurfewStartSec && !curfewNoticeSentForDay)
            {
                curfewNoticeSentForDay = true;
                if (!isNightRestrictedActivityActive)
                {
                    GameEventManager.RaiseSystemToast(
                        "Đã quá 17:30 chiều! Hãy ra Trạm VinBus 08 đón xe về Phòng trọ P.204 lên giường ngủ để kết thúc ngày (trừ khi đi khám phá Khu vực cấm).",
                        ToastSeverity.Warning);
                }
            }

            var currentShift = Slot.CurrentShift;
            if (currentShift != lastObservedShift)
            {
                var prev = lastObservedShift;
                lastObservedShift = currentShift;
                GameEventManager.RaiseShiftChanged(new ShiftChangedEvent(prev, currentShift, Slot.dayIndex));
            }

            // Late-night Sanity drain (18:00..24:00)
            if (currentShift == DayShiftId.Night)
            {
                if (!lateNightWarningSentForDay && Slot.dayElapsedSeconds >= 640f)
                {
                    lateNightWarningSentForDay = true;
                    GameEventManager.RaiseSystemToast("Đã 22:00 khuya rồi! Hãy về phòng trọ ngủ kẻo tụt Tinh thần.", ToastSeverity.Warning);
                }

                nightDrainTimer += deltaSeconds;
                while (nightDrainTimer >= NightDrainIntervalSec)
                {
                    nightDrainTimer -= NightDrainIntervalSec;
                    PlayerStatsManager.Instance?.ModifySanity(-NightSanityDrainPerTick, "Thức khuya");
                }
            }
            else
            {
                nightDrainTimer = 0f;
            }

            NotifyCurfewStateIfChanged();
        }

        /// <summary>Short nap to the start of the next shift (+50 Stamina, +15 Sanity).</summary>
        public string SleepNextShift()
        {
            if (Slot == null) return "";
            var prev = Slot.CurrentShift;
            if (prev == DayShiftId.Night || IsPastCurfew)
                return SleepUntilMorning();
            if (prev == DayShiftId.Morning)
                Slot.dayElapsedSeconds = MorningEndSec;
            else if (prev == DayShiftId.Afternoon)
                Slot.dayElapsedSeconds = AfternoonEndSec;

            lastObservedShift = Slot.CurrentShift;
            nightDrainTimer = 0f;

            var stats = PlayerStatsManager.EnsureInstance();
            stats.ModifyStamina(50f, "Chợp mắt");
            stats.ModifySanity(15f, "Chợp mắt");
            GameSession.Instance?.SaveCurrentSlot();

            GameEventManager.RaiseShiftChanged(new ShiftChangedEvent(prev, lastObservedShift, Slot.dayIndex));
            NotifyCurfewStateIfChanged();
            string summary = $"Ngày {Slot.dayIndex} · {GameIds.DayShiftDisplayName(lastObservedShift)} — Hồi +50 Thể lực, +15 Tinh thần. Đã tự động lưu!";
            GameEventManager.RaiseSystemToast(summary, ToastSeverity.Positive);
            return summary;
        }

        /// <summary>Full overnight rest to next morning 06:00 (100% Stamina, +40 Sanity).</summary>
        public string SleepUntilMorning()
        {
            if (Slot == null) return "";
            var prev = Slot.CurrentShift;
            Slot.dayIndex = Mathf.Max(1, Slot.dayIndex) + 1;
            Slot.dayElapsedSeconds = 0f;
            lastObservedShift = DayShiftId.Morning;
            lateNightWarningSentForDay = false;
            isNightRestrictedActivityActive = false;
            curfewNoticeSentForDay = false;
            nightDrainTimer = 0f;

            var stats = PlayerStatsManager.EnsureInstance();
            stats.ModifyStamina(stats.MaxStamina, "Ngủ qua đêm");
            stats.ModifySanity(40f, "Ngủ qua đêm");
            CheckAndDeliverPeriodicFoodBox();
            AdvanceRainScheduleForNewDay();
            GameSession.Instance.SaveCurrentSlot();

            GameEventManager.RaiseDayAdvanced(Slot.dayIndex);
            GameEventManager.RaiseShiftChanged(new ShiftChangedEvent(prev, DayShiftId.Morning, Slot.dayIndex));
            GameEventManager.RaiseWeatherChanged(IsRainingToday);
            NotifyCurfewStateIfChanged();
            string summary = $"Chào buổi sáng Ngày {Slot.dayIndex} (06:00)! Thể lực đầy 100%, hồi +40 Tinh thần. Đã tự động lưu!";
            GameEventManager.RaiseSystemToast(summary, ToastSeverity.Positive);
            return summary;
        }

        public bool IsRainingToday => Slot != null && Slot.isRainingToday;

        public void EnsureRainScheduleInitialized()
        {
            if (Slot == null) return;
            if (Slot.nextRainDay <= 0)
            {
                int currentDay = Mathf.Max(1, Slot.dayIndex);
                Slot.nextRainDay = currentDay + UnityEngine.Random.Range(2, 6);
                Slot.isRainingToday = false;
                GameSession.Instance?.SaveCurrentSlot();
            }
        }

        public void SetRainingForTesting(bool isRaining)
        {
            if (Slot == null) return;
            Slot.isRainingToday = isRaining;
            if (isRaining)
                Slot.nextRainDay = Mathf.Max(1, Slot.dayIndex) + UnityEngine.Random.Range(2, 6);
            GameSession.Instance?.SaveCurrentSlot();
            GameEventManager.RaiseWeatherChanged(isRaining);
        }

        void AdvanceRainScheduleForNewDay()
        {
            if (Slot == null) return;
            int day = Mathf.Max(1, Slot.dayIndex);
            if (Slot.nextRainDay <= 0)
            {
                Slot.nextRainDay = day + UnityEngine.Random.Range(2, 6);
                Slot.isRainingToday = false;
                return;
            }

            if (day >= Slot.nextRainDay)
            {
                Slot.isRainingToday = true;
                Slot.nextRainDay = day + UnityEngine.Random.Range(2, 6);
            }
            else
            {
                Slot.isRainingToday = false;
            }
        }

        public bool CheckAndDeliverPeriodicFoodBox()
        {
            if (Slot == null || Slot.pendingFoodBoxOutside) return false;
            int lastDay = Mathf.Max(1, Slot.lastFoodBoxDeliveryDay);
            if ((Slot.dayIndex - lastDay) < SaveSlotData.FoodBoxResupplyIntervalDays)
                return false;

            Slot.pendingFoodBoxOutside = true;
            Slot.lastFoodBoxDeliveryDay = Slot.dayIndex;
            GameEventManager.RaiseFoodBoxDelivered(Slot.dayIndex);
            GameEventManager.RaiseSystemToast(
                $"Mẹ vừa gửi thùng đồ ăn đặc sản quê mới lên (Ngày {Slot.dayIndex})! Ra ngoài Xóm trọ mang vào cất tủ lạnh nhé!",
                ToastSeverity.Positive);
            return true;
        }

        void NotifyCurfewStateIfChanged()
        {
            bool mustReturn = MustReturnHomeToSleep;
            if (mustReturn == lastObservedMustReturnHome) return;
            lastObservedMustReturnHome = mustReturn;
            GameEventManager.RaiseCurfewChanged(mustReturn);
        }

        public Color EvaluateAmbientOverlayColor()
        {
            float t = NormalizedDayProgress;
            Color morning = new Color(1.00f, 0.96f, 0.84f, 0.03f);
            Color afternoon = new Color(0.96f, 0.62f, 0.26f, 0.14f);
            Color night = new Color(0.06f, 0.11f, 0.28f, 0.38f);

            if (t < 0.333f)
                return Color.Lerp(morning, afternoon, Mathf.InverseLerp(0.24f, 0.333f, t));
            if (t < 0.666f)
                return Color.Lerp(afternoon, night, Mathf.InverseLerp(0.56f, 0.666f, t));
            return night;
        }
    }
}
