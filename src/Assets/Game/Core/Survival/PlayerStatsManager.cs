using System;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Minigames.Common;
using UnityEngine;

namespace HocKyDauTien.Game.Core.Survival
{
    /// <summary>
    /// Single source of truth for the 4 core survival stats (Coins, Stamina, Sanity, Knowledge)
    /// plus FriendlyPoints, StudentCard, FastTravel, status effects (Exhausted / Overthinking)
    /// with hysteresis, and repeatable quest reward/cooldown persistence onto SaveSlotData v2.
    /// </summary>
    public sealed class PlayerStatsManager : MonoBehaviour
    {
        public const float StatusRecoverThreshold = 15f;

        static PlayerStatsManager instance;
        public static PlayerStatsManager Instance => instance;

        public static PlayerStatsManager EnsureInstance()
        {
            if (instance != null) return instance;
            var existing = FindAnyObjectByType<PlayerStatsManager>();
            if (existing != null)
            {
                instance = existing;
                return instance;
            }
            var go = new GameObject("PlayerStatsManager");
            instance = go.AddComponent<PlayerStatsManager>();
            DontDestroyOnLoad(go);
            return instance;
        }

        [Tooltip("Set true by Person B's RepeatableQuestManager if it owns cooldown ticking.")]
        public bool ExternalCooldownOwner { get; set; }

        bool isExhausted;
        bool isOverthinking;

        SaveSlotData Slot => GameSession.HasInstance || Application.isPlaying ? GameSession.Instance?.CurrentSlot : null;

        public bool HasActiveSlot => Slot != null;
        public int Coins => Slot != null ? Slot.coins : 0;
        public float Stamina => Slot != null ? Slot.stamina : SaveSlotData.DefaultMaxStamina;
        public float MaxStamina => Slot != null ? Mathf.Max(1f, Slot.maxStamina) : SaveSlotData.DefaultMaxStamina;
        public float Sanity => Slot != null ? Slot.sanity : SaveSlotData.DefaultMaxSanity;
        public float MaxSanity => Slot != null ? Mathf.Max(1f, Slot.maxSanity) : SaveSlotData.DefaultMaxSanity;
        public int Knowledge => Slot != null ? Slot.knowledge : 0;
        public int FriendlyPoints => Slot != null ? Slot.friendlyPoints : 0;
        public bool HasStudentCard => Slot != null && Slot.hasStudentCard;
        public bool FastTravelDormUnlocked => Slot != null && Slot.fastTravelDormUnlocked;
        public bool IsExhausted => isExhausted;
        public bool IsOverthinking => isOverthinking;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            SyncFromCurrentSlot(emitEvents: false);
        }

        void Update()
        {
            if (ExternalCooldownOwner || Slot == null || Slot.questCooldowns == null || Slot.questCooldowns.Count == 0)
                return;
            if (InputContextManager.Current != InputContext.Exploration)
                return;

            float dt = Time.deltaTime;
            for (int i = Slot.questCooldowns.Count - 1; i >= 0; i--)
            {
                var entry = Slot.questCooldowns[i];
                entry.remainingSeconds = Mathf.Max(0f, entry.remainingSeconds - dt);
                GameEventManager.RaiseQuestCooldownUpdated(entry.questId, entry.remainingSeconds);
                if (entry.remainingSeconds <= 0f)
                    Slot.questCooldowns.RemoveAt(i);
            }
        }

        public void SyncFromCurrentSlot(bool emitEvents = true)
        {
            if (Slot == null)
            {
                isExhausted = false;
                isOverthinking = false;
                return;
            }

            if (Slot.maxStamina <= 0f) Slot.maxStamina = SaveSlotData.DefaultMaxStamina;
            if (Slot.maxSanity <= 0f) Slot.maxSanity = SaveSlotData.DefaultMaxSanity;
            Slot.stamina = Mathf.Clamp(Slot.stamina, 0f, Slot.maxStamina);
            Slot.sanity = Mathf.Clamp(Slot.sanity, 0f, Slot.maxSanity);

            bool nextExhausted = Slot.stamina <= 0.001f;
            bool nextOverthinking = Slot.sanity <= 0.001f;
            isExhausted = nextExhausted;
            isOverthinking = nextOverthinking;

            if (!emitEvents) return;

            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Coins, Slot.coins, Slot.coins, 0f));
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Stamina, Slot.stamina, Slot.stamina, Slot.maxStamina));
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Sanity, Slot.sanity, Slot.sanity, Slot.maxSanity));
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Knowledge, Slot.knowledge, Slot.knowledge, SaveSlotData.PassingKnowledgeThreshold));
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.FriendlyPoints, Slot.friendlyPoints, Slot.friendlyPoints, 0f));
            GameEventManager.RaiseExhaustedChanged(isExhausted);
            GameEventManager.RaiseOverthinkingChanged(isOverthinking);
            GameEventManager.RaiseStudentCardChanged(Slot.hasStudentCard);
            GameEventManager.RaiseFastTravelUnlocked(Slot.fastTravelDormUnlocked);
        }

        public bool CanAcceptActivity(float staminaCost, bool blockedByOverthinking, out string failReason)
        {
            if (Slot == null)
            {
                failReason = "Chưa có lượt chơi đang hoạt động.";
                return false;
            }
            if (blockedByOverthinking && isOverthinking)
            {
                failReason = "Đang Overthinking (Tinh thần = 0)! Hãy ghé Quán trà đá, dọn phòng hoặc ngủ nghỉ trước.";
                return false;
            }
            if (staminaCost > 0f && Slot.stamina < staminaCost)
            {
                failReason = $"Không đủ Thể lực (cần {Mathf.CeilToInt(staminaCost)}, hiện có {Mathf.FloorToInt(Slot.stamina)}). Hãy ăn hoặc ngủ nghỉ!";
                return false;
            }
            failReason = "";
            return true;
        }

        public bool TrySpendCoins(int amount, string reason, out string failReason)
        {
            if (Slot == null || amount <= 0)
            {
                failReason = "";
                return Slot != null;
            }
            if (Slot.coins < amount)
            {
                failReason = $"Không đủ Xu (cần {amount} Xu, hiện có {Slot.coins} Xu).";
                GameEventManager.RaiseSystemToast(failReason, ToastSeverity.Warning);
                return false;
            }
            AddCoins(-amount, reason);
            failReason = "";
            return true;
        }

        public bool TryConsumeStamina(float amount, bool allowDropToZero, string reason, out string failReason)
        {
            if (Slot == null || amount <= 0f)
            {
                failReason = "";
                return Slot != null;
            }
            if (!allowDropToZero && Slot.stamina < amount)
            {
                failReason = $"Không đủ Thể lực (cần {Mathf.CeilToInt(amount)}).";
                GameEventManager.RaiseSystemToast(failReason, ToastSeverity.Warning);
                return false;
            }
            ModifyStamina(-amount, reason);
            failReason = "";
            return true;
        }

        public void AddCoins(int delta, string reason = "")
        {
            if (Slot == null || delta == 0) return;
            float oldVal = Slot.coins;
            Slot.coins = Math.Max(0, Slot.coins + delta);
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Coins, oldVal, Slot.coins, 0f, reason));
        }

        public void ModifyStamina(float delta, string reason = "")
        {
            if (Slot == null || Mathf.Approximately(delta, 0f)) return;
            float oldVal = Slot.stamina;
            Slot.stamina = Mathf.Clamp(Slot.stamina + delta, 0f, MaxStamina);
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Stamina, oldVal, Slot.stamina, MaxStamina, reason));
            EvaluateExhaustedState();
        }

        public void AddMaxStamina(float bonus, string reason = "")
        {
            if (Slot == null || bonus <= 0f) return;
            float oldMax = MaxStamina;
            Slot.maxStamina = oldMax + bonus;
            Slot.stamina = Mathf.Clamp(Slot.stamina + bonus, 0f, Slot.maxStamina);
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.MaxStamina, oldMax, Slot.maxStamina, Slot.maxStamina, reason));
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Stamina, Slot.stamina - bonus, Slot.stamina, Slot.maxStamina, reason));
            EvaluateExhaustedState();
        }

        public void ModifySanity(float delta, string reason = "")
        {
            if (Slot == null || Mathf.Approximately(delta, 0f)) return;
            float oldVal = Slot.sanity;
            Slot.sanity = Mathf.Clamp(Slot.sanity + delta, 0f, MaxSanity);
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Sanity, oldVal, Slot.sanity, MaxSanity, reason));
            EvaluateOverthinkingState();
        }

        public void AddKnowledge(int delta, string reason = "")
        {
            if (Slot == null || delta == 0) return;
            float oldVal = Slot.knowledge;
            Slot.knowledge = Math.Max(0, Slot.knowledge + delta);
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.Knowledge, oldVal, Slot.knowledge, SaveSlotData.PassingKnowledgeThreshold, reason));

            if (oldVal < SaveSlotData.PassingKnowledgeThreshold && Slot.knowledge >= SaveSlotData.PassingKnowledgeThreshold)
            {
                Slot.examScheduleUnlocked = true;
                GameEventManager.RaiseFinalExamStateChanged();
                GameEventManager.RaiseSystemToast(
                    $"Đạt mốc {SaveSlotData.PassingKnowledgeThreshold} Kiến thức! Đã có Lịch Thi Kết Thúc Học Phần trên Điện thoại — hãy về phòng trọ ôn bài!",
                    ToastSeverity.Positive);
            }
        }

        public void AddFriendlyPoints(int delta, string reason = "")
        {
            if (Slot == null || delta == 0) return;
            float oldVal = Slot.friendlyPoints;
            Slot.friendlyPoints = Math.Max(0, Slot.friendlyPoints + delta);
            GameEventManager.RaiseStatChanged(new StatChangedEvent(StatType.FriendlyPoints, oldVal, Slot.friendlyPoints, 0f, reason));
        }

        public void GrantStudentCard()
        {
            if (Slot == null || Slot.hasStudentCard) return;
            Slot.hasStudentCard = true;
            if (!Slot.storyFlags.Contains(GameIds.FLAG_HAS_STUDENT_CARD))
                Slot.storyFlags.Add(GameIds.FLAG_HAS_STUDENT_CARD);
            GameSession.Instance?.SaveCurrentSlot();
            GameEventManager.RaiseStudentCardChanged(true);
            GameEventManager.RaiseSystemToast("Đã nhận Thẻ Sinh Viên nhựa KHTN!", ToastSeverity.Positive);
        }

        public void UnlockFastTravelDorm()
        {
            if (Slot == null || Slot.fastTravelDormUnlocked) return;
            Slot.fastTravelDormUnlocked = true;
            GameSession.Instance?.SaveCurrentSlot();
            GameEventManager.RaiseFastTravelUnlocked(true);
            GameEventManager.RaiseSystemToast("Đã mở khóa Fast-Travel về Phòng trọ tại Trạm Xe Buýt 08!", ToastSeverity.Positive);
        }

        public float GetCooldownRemaining(string questId) => Slot != null ? Slot.GetQuestCooldown(questId) : 0f;

        public void ApplyMinigameCompletion(RepeatableQuestDataSO questData, MinigameResult result)
        {
            if (Slot == null || questData == null) return;

            if (result.IsCompleted)
            {
                int totalCoins = questData.rewardCoins + result.bonusCoins;
                int totalKnowledge = questData.rewardKnowledge + result.bonusKnowledge;
                float totalSanity = questData.rewardSanity + result.bonusSanity;
                float totalStamina = questData.rewardStamina + result.bonusStamina;

                if (totalCoins != 0) AddCoins(totalCoins, questData.displayName);
                if (totalKnowledge != 0) AddKnowledge(totalKnowledge, questData.displayName);
                if (!Mathf.Approximately(totalSanity, 0f)) ModifySanity(totalSanity, questData.displayName);
                if (!Mathf.Approximately(totalStamina, 0f)) ModifyStamina(totalStamina, questData.displayName);
                if (questData.rewardMaxStaminaBonus > 0f) AddMaxStamina(questData.rewardMaxStaminaBonus, questData.displayName);
                if (questData.rewardFriendlyPoints != 0) AddFriendlyPoints(questData.rewardFriendlyPoints, questData.displayName);
                if (questData.unlocksFastTravelDorm) UnlockFastTravelDorm();

                bool usesDayCooldown = questData.questId == GameIds.RQ_03 || questData.questId == GameIds.RQ_04;
                if (!usesDayCooldown && questData.cooldownSeconds > 0f)
                {
                    Slot.SetQuestCooldown(questData.questId, questData.cooldownSeconds);
                    GameEventManager.RaiseQuestCooldownUpdated(questData.questId, questData.cooldownSeconds);
                }

                GameSession.Instance?.SaveCurrentSlot();
            }

            GameEventManager.RaiseQuestCompleted(questData.questId, result);
        }

        void EvaluateExhaustedState()
        {
            if (Slot == null) return;
            if (!isExhausted && Slot.stamina <= 0.001f)
            {
                isExhausted = true;
                GameEventManager.RaiseExhaustedChanged(true);
                GameEventManager.RaiseSystemToast("Kiệt sức! Tốc độ giảm 60% và khóa chạy nhanh. Hãy ăn hoặc ngủ nghỉ!", ToastSeverity.Critical);
            }
            else if (isExhausted && Slot.stamina >= StatusRecoverThreshold)
            {
                isExhausted = false;
                GameEventManager.RaiseExhaustedChanged(false);
                GameEventManager.RaiseSystemToast("Đã hồi phục khỏi trạng thái Kiệt sức!", ToastSeverity.Positive);
            }
        }

        void EvaluateOverthinkingState()
        {
            if (Slot == null) return;
            if (!isOverthinking && Slot.sanity <= 0.001f)
            {
                isOverthinking = true;
                GameEventManager.RaiseOverthinkingChanged(true);
                GameEventManager.RaiseSystemToast("Overthinking! Tinh thần cạn kiệt — khóa học tập & nhận nhiệm vụ.", ToastSeverity.Critical);
            }
            else if (isOverthinking && Slot.sanity >= StatusRecoverThreshold)
            {
                isOverthinking = false;
                GameEventManager.RaiseOverthinkingChanged(false);
                GameEventManager.RaiseSystemToast("Đầu óc nhẹ nhõm hơn rồi — đã thoát trạng thái Overthinking!", ToastSeverity.Positive);
            }
        }
    }
}
