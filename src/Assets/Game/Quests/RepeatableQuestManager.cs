using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.Common;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Coordinates Phase 2 repeatable quests (RQ-01..RQ-12): eligibility checks (Overthinking,
    /// Stamina, Cooldown), single-completion minigame launch, reward payout via PlayerStatsManager,
    /// and persisted cooldown countdown synced with SaveSlotData v2.
    /// </summary>
    public sealed class RepeatableQuestManager : MonoBehaviour
    {
        static RepeatableQuestManager instance;
        public static RepeatableQuestManager Instance => instance;

        public static RepeatableQuestManager EnsureInstance()
        {
            if (instance != null) return instance;
            var existing = FindAnyObjectByType<RepeatableQuestManager>();
            if (existing != null)
            {
                instance = existing;
                return instance;
            }

            var go = new GameObject("RepeatableQuestManager");
            instance = go.AddComponent<RepeatableQuestManager>();
            DontDestroyOnLoad(go);
            return instance;
        }

        readonly Dictionary<string, IMinigame> registeredMinigames = new Dictionary<string, IMinigame>();
        IMinigame activeMinigame;
        int activeRunToken;

        public Func<string, IMinigame> FallbackResolver { get; set; }
        public bool IsAnyMinigameRunning => activeMinigame != null && activeMinigame.IsRunning;

        void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            ClaimCooldownOwnership(true);
        }

        void OnEnable()
        {
            if (instance == this)
                ClaimCooldownOwnership(true);
        }

        void OnDestroy()
        {
            if (instance == this)
            {
                ClaimCooldownOwnership(false);
                instance = null;
            }
        }

        void Update()
        {
            if (InputContextManager.Current != InputContext.Exploration)
                return;
            TickCooldowns(Time.deltaTime);
        }

        public void TickCooldowns(float deltaSeconds)
        {
            if (deltaSeconds <= 0f) return;
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot == null || slot.questCooldowns == null || slot.questCooldowns.Count == 0)
                return;

            for (int i = slot.questCooldowns.Count - 1; i >= 0; i--)
            {
                var entry = slot.questCooldowns[i];
                entry.remainingSeconds = Mathf.Max(0f, entry.remainingSeconds - deltaSeconds);
                GameEventManager.RaiseQuestCooldownUpdated(entry.questId, entry.remainingSeconds);
                if (entry.remainingSeconds <= 0f)
                    slot.questCooldowns.RemoveAt(i);
            }
        }

        public void RegisterMinigame(string questId, IMinigame minigame)
        {
            if (string.IsNullOrEmpty(questId) || minigame == null) return;
            registeredMinigames[questId] = minigame;
        }

        public void UnregisterMinigame(string questId, IMinigame minigame = null)
        {
            if (string.IsNullOrEmpty(questId)) return;
            if (!registeredMinigames.TryGetValue(questId, out var existing)) return;
            if (minigame == null || ReferenceEquals(existing, minigame))
                registeredMinigames.Remove(questId);
        }

        public IMinigame ResolveMinigame(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;

            if (registeredMinigames.TryGetValue(questId, out var registered))
            {
                if (registered is UnityEngine.Object unityObj && unityObj == null)
                    registeredMinigames.Remove(questId);
                else if (registered != null)
                    return registered;
            }

            return FallbackResolver?.Invoke(questId);
        }

        public RepeatableQuestDataSO GetQuestData(string questId) => RepeatableQuestCatalog.GetQuest(questId);

        public float GetRemainingCooldown(string questId)
        {
            var slot = GameSession.Instance?.CurrentSlot;
            return slot != null ? slot.GetQuestCooldown(questId) : 0f;
        }

        public bool IsOnCooldown(string questId) => GetRemainingCooldown(questId) > 0.01f;

        public static string FormatCooldown(float seconds)
        {
            int total = Mathf.Max(0, Mathf.CeilToInt(seconds));
            int mins = total / 60;
            int secs = total % 60;
            return $"{mins:00}:{secs:00}";
        }

        public bool CanStartQuest(string questId, out string failReason)
        {
            var questData = GetQuestData(questId);
            if (questData == null)
            {
                failReason = $"Không tìm thấy dữ liệu nhiệm vụ {questId}.";
                return false;
            }

            if (IsAnyMinigameRunning)
            {
                failReason = "Đang có hoạt động khác đang diễn ra.";
                return false;
            }

            if (DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep)
            {
                failReason = "Đã quá 17:30 chiều — hãy về Phòng trọ P.204 lên giường ngủ để bắt đầu ngày mới!";
                return false;
            }

            if (questId == GameIds.RQ_01 && !PlayerStatsManager.EnsureInstance().HasStudentCard)
            {
                failReason = "Cần lấy Thẻ Sinh Viên tại Tòa Nhà Điều Hành trước khi học bài ở Thư viện!";
                return false;
            }

            if (questId == GameIds.RQ_11 && PlayerStatsManager.EnsureInstance().Coins < 15)
            {
                failReason = "Cần ít nhất 15 Xu để mua gói cà phê phin!";
                return false;
            }

            var currentSlot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            int currentDay = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (currentSlot != null ? Mathf.Max(1, currentSlot.dayIndex) : 1);

            if ((questId == GameIds.RQ_03 || questId == GameIds.RQ_04) && currentSlot != null && currentSlot.IsFinalExamUnlocked)
            {
                failReason = "Bạn đã đạt 300 Kiến thức — các môn trong Lịch học đã hoàn tất! Hãy mở Điện thoại xem Lịch Thi Kết Thúc Học Phần.";
                return false;
            }

            if (questId == GameIds.RQ_04 && currentSlot != null && !currentSlot.CanRegisterCourses(currentDay))
            {
                failReason = $"Cổng ĐKMH đang đóng! Đợt tiếp theo mở vào Ngày {currentSlot.nextCourseRegistrationDay} (hồi sau 2 tháng).";
                return false;
            }

            if (questId == GameIds.RQ_03 && currentSlot != null
                && currentSlot.registeredCourseIds != null
                && currentSlot.registeredCourseIds.Count > 0
                && !currentSlot.HasAnyCourseReadyToStudy(currentDay))
            {
                failReason = "Hôm nay bạn đã học hết các môn đã đăng ký rồi — quay lại vào ngày mai nhé!";
                return false;
            }

            float cd = GetRemainingCooldown(questId);
            if (cd > 0.01f)
            {
                failReason = $"{questData.displayName} đang hồi chiêu ({FormatCooldown(cd)}).";
                return false;
            }

            var stats = PlayerStatsManager.EnsureInstance();
            // Overthinking blocks normal activities, but Sanity-recovery quests (e.g., RQ-08, RQ-10, RQ-11 milk/ice coffee) stay available.
            bool blockedByOverthinking = questData.rewardSanity <= 0f && questData.questId != GameIds.RQ_11;
            if (!stats.CanAcceptActivity(questData.staminaCost, blockedByOverthinking, out failReason))
                return false;

            failReason = "";
            return true;
        }

        public bool TryStartQuest(string questId, IMinigame overrideMinigame = null)
        {
            if (!CanStartQuest(questId, out string failReason))
            {
                GameEventManager.RaiseSystemToast(failReason, ToastSeverity.Warning);
                return false;
            }

            var questData = GetQuestData(questId);
            var target = overrideMinigame ?? ResolveMinigame(questId);
            if (target == null)
            {
                GameEventManager.RaiseSystemToast($"Chưa có minigame cho {questData.displayName} ({questId}).", ToastSeverity.Warning);
                return false;
            }

            var stats = PlayerStatsManager.EnsureInstance();
            if (questData.staminaCost > 0f &&
                !stats.TryConsumeStamina(questData.staminaCost, allowDropToZero: true, questData.displayName, out _))
            {
                return false;
            }

            activeMinigame = target;
            int runToken = ++activeRunToken;
            bool handled = false;

            target.StartMinigame(questData, result =>
            {
                if (handled || runToken != activeRunToken) return;
                handled = true;

                if (ReferenceEquals(activeMinigame, target))
                    activeMinigame = null;

                HandleMinigameCompleted(questData, result);
            });

            return true;
        }

        void HandleMinigameCompleted(RepeatableQuestDataSO questData, MinigameResult result)
        {
            var stats = PlayerStatsManager.EnsureInstance();
            stats.ApplyMinigameCompletion(questData, result);

            if (result.IsCompleted)
            {
                GameEventManager.RaiseSystemToast(
                    string.IsNullOrEmpty(result.summaryMessage)
                        ? $"Hoàn thành {questData.displayName}!"
                        : result.summaryMessage,
                    ToastSeverity.Positive);
            }
            else if (result.outcome == MinigameOutcome.Failed)
            {
                GameEventManager.RaiseSystemToast(
                    string.IsNullOrEmpty(result.summaryMessage)
                        ? $"Chưa đạt {questData.displayName} — thử lại nhé!"
                        : result.summaryMessage,
                    ToastSeverity.Warning);
            }
        }

        static void ClaimCooldownOwnership(bool owned)
        {
            if (owned)
            {
                var stats = PlayerStatsManager.EnsureInstance();
                if (stats != null) stats.ExternalCooldownOwner = true;
            }
            else if (PlayerStatsManager.Instance != null)
            {
                PlayerStatsManager.Instance.ExternalCooldownOwner = false;
            }
        }
    }
}
