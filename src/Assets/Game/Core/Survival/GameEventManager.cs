using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Minigames.Common;

namespace HocKyDauTien.Game.Core.Survival
{
    public enum StatType
    {
        Coins = 0,
        Stamina = 1,
        MaxStamina = 2,
        Sanity = 3,
        Knowledge = 4,
        FriendlyPoints = 5
    }

    public enum ToastSeverity
    {
        Info = 0,
        Positive = 1,
        Warning = 2,
        Critical = 3
    }

    public readonly struct StatChangedEvent
    {
        public readonly StatType statType;
        public readonly float oldValue;
        public readonly float newValue;
        public readonly float maxValue;
        public readonly float delta;
        public readonly string reason;

        public StatChangedEvent(StatType type, float oldVal, float newVal, float maxVal, string reasonText = "")
        {
            statType = type;
            oldValue = oldVal;
            newValue = newVal;
            maxValue = maxVal;
            delta = newVal - oldVal;
            reason = reasonText ?? "";
        }
    }

    public readonly struct ShiftChangedEvent
    {
        public readonly DayShiftId previousShift;
        public readonly DayShiftId currentShift;
        public readonly int dayIndex;

        public ShiftChangedEvent(DayShiftId prev, DayShiftId curr, int day)
        {
            previousShift = prev;
            currentShift = curr;
            dayIndex = day;
        }
    }

    /// <summary>
    /// Centralized Observer Pattern event bus decoupling Survival Core logic from HUD, VFX,
    /// Player FSM, Audio, and Person B's RepeatableQuestManager.
    /// </summary>
    public static class GameEventManager
    {
        public static event Action<StatChangedEvent> OnStatChanged;
        public static event Action<ShiftChangedEvent> OnShiftChanged;
        public static event Action<int> OnDayAdvanced;
        public static event Action<bool> OnExhaustedChanged;
        public static event Action<bool> OnOverthinkingChanged;
        public static event Action<bool> OnStudentCardChanged;
        public static event Action<bool> OnFastTravelUnlocked;
        public static event Action<string, MinigameResult> OnQuestCompleted;
        public static event Action<string, float> OnQuestCooldownUpdated;
        public static event Action<string, ToastSeverity> OnSystemToastRequested;
        public static event Action<bool> OnCurfewChanged;
        public static event Action<int> OnFoodBoxDelivered;
        public static event Action<bool> OnWeatherChanged;
        public static event Action<string, float> OnHudHighlightRequested;
        public static event Action<string, float> OnHudSpotlightChanged;
        public static event Action OnFinalExamStateChanged;

        public static void RaiseStatChanged(StatChangedEvent e) => OnStatChanged?.Invoke(e);
        public static void RaiseShiftChanged(ShiftChangedEvent e) => OnShiftChanged?.Invoke(e);
        public static void RaiseDayAdvanced(int dayIndex) => OnDayAdvanced?.Invoke(dayIndex);
        public static void RaiseExhaustedChanged(bool isExhausted) => OnExhaustedChanged?.Invoke(isExhausted);
        public static void RaiseOverthinkingChanged(bool isOverthinking) => OnOverthinkingChanged?.Invoke(isOverthinking);
        public static void RaiseStudentCardChanged(bool hasCard) => OnStudentCardChanged?.Invoke(hasCard);
        public static void RaiseFastTravelUnlocked(bool unlocked) => OnFastTravelUnlocked?.Invoke(unlocked);
        public static void RaiseQuestCompleted(string questId, MinigameResult result) => OnQuestCompleted?.Invoke(questId, result);
        public static void RaiseQuestCooldownUpdated(string questId, float remainingSeconds) => OnQuestCooldownUpdated?.Invoke(questId, remainingSeconds);
        public static void RaiseSystemToast(string message, ToastSeverity severity = ToastSeverity.Info) => OnSystemToastRequested?.Invoke(message, severity);
        public static void RaiseCurfewChanged(bool mustReturnHome) => OnCurfewChanged?.Invoke(mustReturnHome);
        public static void RaiseFoodBoxDelivered(int dayIndex) => OnFoodBoxDelivered?.Invoke(dayIndex);
        public static void RaiseWeatherChanged(bool isRaining) => OnWeatherChanged?.Invoke(isRaining);
        public static void RaiseHudHighlightRequested(string hudKey, float seconds = 1.8f) => OnHudHighlightRequested?.Invoke(hudKey, seconds);
        public static void RaiseHudSpotlightChanged(string hudKey, float seconds = 0f) => OnHudSpotlightChanged?.Invoke(hudKey ?? "", seconds);
        public static void RaiseFinalExamStateChanged() => OnFinalExamStateChanged?.Invoke();

        public static void ClearAllListeners()
        {
            OnStatChanged = null;
            OnShiftChanged = null;
            OnDayAdvanced = null;
            OnExhaustedChanged = null;
            OnOverthinkingChanged = null;
            OnStudentCardChanged = null;
            OnFastTravelUnlocked = null;
            OnQuestCompleted = null;
            OnQuestCooldownUpdated = null;
            OnSystemToastRequested = null;
            OnCurfewChanged = null;
            OnFoodBoxDelivered = null;
            OnWeatherChanged = null;
            OnHudHighlightRequested = null;
            OnHudSpotlightChanged = null;
            OnFinalExamStateChanged = null;
        }
    }
}
