using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using UnityEngine;

namespace HocKyDauTien.Game.Minigames.Common
{
    public enum MinigameOutcome
    {
        Completed = 0,
        Failed = 1,
        Cancelled = 2
    }

    public readonly struct MinigameResult
    {
        public readonly string questId;
        public readonly MinigameOutcome outcome;
        public readonly int bonusCoins;
        public readonly int bonusKnowledge;
        public readonly float bonusSanity;
        public readonly float bonusStamina;
        public readonly string summaryMessage;

        public bool IsCompleted => outcome == MinigameOutcome.Completed;

        public MinigameResult(
            string questId,
            MinigameOutcome outcome,
            string summaryMessage = "",
            int bonusCoins = 0,
            int bonusKnowledge = 0,
            float bonusSanity = 0f,
            float bonusStamina = 0f)
        {
            this.questId = questId ?? "";
            this.outcome = outcome;
            this.summaryMessage = summaryMessage ?? "";
            this.bonusCoins = bonusCoins;
            this.bonusKnowledge = bonusKnowledge;
            this.bonusSanity = bonusSanity;
            this.bonusStamina = bonusStamina;
        }

        public static MinigameResult Success(
            string questId,
            string summaryMessage = "",
            int bonusCoins = 0,
            int bonusKnowledge = 0,
            float bonusSanity = 0f,
            float bonusStamina = 0f)
        {
            return new MinigameResult(
                questId,
                MinigameOutcome.Completed,
                summaryMessage,
                bonusCoins,
                bonusKnowledge,
                bonusSanity,
                bonusStamina);
        }

        public static MinigameResult Failure(string questId, string summaryMessage = "")
        {
            return new MinigameResult(questId, MinigameOutcome.Failed, summaryMessage);
        }

        public static MinigameResult Cancel(string questId, string summaryMessage = "")
        {
            return new MinigameResult(questId, MinigameOutcome.Cancelled, summaryMessage);
        }
    }

    public interface IMinigame
    {
        string QuestId { get; }
        bool IsRunning { get; }
        void StartMinigame(RepeatableQuestDataSO questData, Action<MinigameResult> onComplete);
        void CancelMinigame();
    }

    /// <summary>
    /// Shared lifecycle base for all 12 Phase 2 repeatable minigames.
    /// Automatically manages InputContextManager locking/restoration and prevents duplicate completion.
    /// </summary>
    public abstract class MinigameBase : MonoBehaviour, IMinigame
    {
        RepeatableQuestDataSO activeQuest;
        Action<MinigameResult> completionCallback;
        bool isRunning;

        public string QuestId => activeQuest != null ? activeQuest.questId : "";
        public bool IsRunning => isRunning;
        protected RepeatableQuestDataSO ActiveQuest => activeQuest;

        public void StartMinigame(RepeatableQuestDataSO questData, Action<MinigameResult> onComplete)
        {
            if (isRunning)
            {
                Debug.LogWarning($"[{GetType().Name}] StartMinigame ignored because minigame ({QuestId}) is already running.");
                return;
            }

            if (questData == null)
            {
                onComplete?.Invoke(MinigameResult.Cancel("", "Thiếu dữ liệu nhiệm vụ để khởi chạy minigame."));
                return;
            }

            activeQuest = questData;
            completionCallback = onComplete;
            isRunning = true;

            var targetContext = questData.inputMode == MinigameInputMode.Movement
                ? InputContext.MinigameMove
                : InputContext.MinigameUI;
            InputContextManager.SetContext(targetContext);
            MinigameAudioController.EnsureInstance()?.BeginMinigameMusic();

            OnMinigameStart(questData);
        }

        public void CancelMinigame()
        {
            if (!isRunning) return;
            FinishInternal(MinigameResult.Cancel(QuestId));
        }

        protected void CompleteMinigame(MinigameResult result)
        {
            if (!isRunning) return;
            string resolvedId = string.IsNullOrEmpty(result.questId) ? QuestId : result.questId;
            var normalized = new MinigameResult(
                resolvedId,
                result.outcome,
                result.summaryMessage,
                result.bonusCoins,
                result.bonusKnowledge,
                result.bonusSanity,
                result.bonusStamina);
            FinishInternal(normalized);
        }

        protected abstract void OnMinigameStart(RepeatableQuestDataSO questData);

        protected virtual void OnMinigameCleanup() { }

        protected virtual void OnDisable()
        {
            if (isRunning)
                FinishInternal(MinigameResult.Cancel(QuestId));
        }

        void FinishInternal(MinigameResult result)
        {
            var cb = completionCallback;
            isRunning = false;
            completionCallback = null;
            activeQuest = null;

            MinigameAudioController.EnsureInstance()?.EndMinigameMusic();
            OnMinigameCleanup();
            InputContextManager.ResetToExploration();
            cb?.Invoke(result);
        }
    }
}
