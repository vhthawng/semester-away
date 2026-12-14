using UnityEngine;

namespace HocKyDauTien.Game.Contracts
{
    /// <summary>
    /// Data-driven configuration asset for each of the 12 Phase 2 repeatable quests (RQ-01..RQ-12).
    /// </summary>
    [CreateAssetMenu(fileName = "RQ_NewQuest", menuName = "Học Kỳ Đầu Tiên/Quests/Repeatable Quest Data")]
    public sealed class RepeatableQuestDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string questId;
        public string displayName;
        [TextArea(2, 4)] public string description;
        public RepeatableQuestMechanicGroup mechanicGroup;
        public MinigameInputMode inputMode = MinigameInputMode.UiOnly;

        [Header("Requirements & Cooldown")]
        [Min(0f)] public float staminaCost;
        [Min(0f)] public float cooldownSeconds = 240f;

        [Header("Rewards")]
        public int rewardCoins;
        public float rewardStamina;
        public float rewardMaxStaminaBonus;
        public float rewardSanity;
        public int rewardKnowledge;
        public int rewardFriendlyPoints;
        public bool unlocksFastTravelDorm;
    }
}
