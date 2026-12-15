using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// World trigger for Phase 2 repeatable quests (RQ-01..RQ-12).
    /// Displays live Ready / Cooldown (mm:ss) / Overthinking status and launches via RepeatableQuestManager.
    /// </summary>
    public sealed class RepeatableQuestInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string questId = GameIds.RQ_01;
        [SerializeField] RepeatableQuestDataSO questAsset;
        [SerializeField] TextMeshPro worldStatusLabel;

        float lastUiRefresh;

        public string QuestId => questAsset != null && !string.IsNullOrEmpty(questAsset.questId) ? questAsset.questId : questId;
        public RepeatableQuestDataSO QuestData => questAsset != null ? questAsset : RepeatableQuestCatalog.GetQuest(QuestId);

        public string InteractableId => "RQ_INTERACT_" + QuestId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy && !string.IsNullOrEmpty(QuestId);
        public string PromptLabel => BuildPromptLabel();

        public void Configure(string targetQuestId, RepeatableQuestDataSO asset = null, TextMeshPro statusLabel = null)
        {
            questId = targetQuestId;
            questAsset = asset;
            worldStatusLabel = statusLabel;
            RefreshWorldLabel();
        }

        void OnEnable()
        {
            GameEventManager.OnQuestCooldownUpdated += HandleCooldownUpdated;
            GameEventManager.OnOverthinkingChanged += HandleStateChanged;
            GameEventManager.OnStatChanged += HandleStatChanged;
            RefreshWorldLabel();
        }

        void OnDisable()
        {
            GameEventManager.OnQuestCooldownUpdated -= HandleCooldownUpdated;
            GameEventManager.OnOverthinkingChanged -= HandleStateChanged;
            GameEventManager.OnStatChanged -= HandleStatChanged;
        }

        public void Interact(PlayerExplorer player)
        {
            RepeatableQuestManager.EnsureInstance().TryStartQuest(QuestId);
            RefreshWorldLabel();
        }

        public void RefreshWorldLabel()
        {
            if (worldStatusLabel == null) return;
            var data = QuestData;
            if (data == null)
            {
                worldStatusLabel.text = QuestId;
                return;
            }

            float cd = GetCooldownSeconds();
            var stats = PlayerStatsManager.Instance;
            bool overthinkingBlocked = stats != null && stats.IsOverthinking && data.rewardSanity <= 0f;

            if (overthinkingBlocked)
            {
                worldStatusLabel.text = $"{data.displayName}\n<color=#D9534F>Khóa (Overthinking)</color>";
            }
            else if (cd > 0.01f)
            {
                worldStatusLabel.text = $"{data.displayName}\n<color=#E6A23C>Hồi chiêu {RepeatableQuestManager.FormatCooldown(cd)}</color>";
            }
            else
            {
                worldStatusLabel.text = $"{data.displayName}\n<color=#4CAF50>Sẵn sàng [E]</color>";
            }
        }

        string BuildPromptLabel()
        {
            var data = QuestData;
            if (data == null) return QuestId;

            var stats = PlayerStatsManager.Instance;
            bool overthinkingBlocked = stats != null && stats.IsOverthinking && data.rewardSanity <= 0f;
            if (overthinkingBlocked)
                return $"{data.displayName} · Khóa (Overthinking)";

            float cd = GetCooldownSeconds();
            if (cd > 0.01f)
                return $"{data.displayName} · Hồi chiêu ({RepeatableQuestManager.FormatCooldown(cd)})";

            if (data.staminaCost > 0f && stats != null && stats.Stamina < data.staminaCost)
                return $"{data.displayName} · Thiếu Thể lực (cần {Mathf.CeilToInt(data.staminaCost)})";

            return $"{data.displayName} · Sẵn sàng";
        }

        float GetCooldownSeconds()
        {
            if (RepeatableQuestManager.Instance != null)
                return RepeatableQuestManager.Instance.GetRemainingCooldown(QuestId);
            if (PlayerStatsManager.Instance != null)
                return PlayerStatsManager.Instance.GetCooldownRemaining(QuestId);
            return 0f;
        }

        void HandleCooldownUpdated(string updatedQuestId, float remainingSeconds)
        {
            if (updatedQuestId != QuestId) return;
            if (remainingSeconds <= 0.01f || Time.unscaledTime - lastUiRefresh >= 0.5f)
            {
                lastUiRefresh = Time.unscaledTime;
                RefreshWorldLabel();
            }
        }

        void HandleStateChanged(bool _) => RefreshWorldLabel();

        void HandleStatChanged(StatChangedEvent e)
        {
            if (e.statType == StatType.Stamina || e.statType == StatType.Sanity)
                RefreshWorldLabel();
        }
    }
}
