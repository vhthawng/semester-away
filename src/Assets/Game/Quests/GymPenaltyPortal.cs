using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Minigames.PersonB;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Interactive entrance at Nhà Thể Dục KHTN launching the Penalty Kick minigame (RQ-13).
    /// </summary>
    public sealed class GymPenaltyPortal : MonoBehaviour, IInteractable
    {
        [SerializeField] string portalId = "PORTAL_GYM_PENALTY";
        [SerializeField] string label = "Nhà Thể Dục KHTN — Đá Penalty";
        [SerializeField] string questId = GameIds.RQ_13;

        public string InteractableId => portalId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                string qid = string.IsNullOrEmpty(questId) ? GameIds.RQ_13 : questId;
                var mgr = RepeatableQuestManager.Instance;
                if (mgr != null && mgr.IsOnCooldown(qid))
                {
                    float rem = mgr.GetRemainingCooldown(qid);
                    return $"{label} (Nghỉ hồi sức {RepeatableQuestManager.FormatCooldown(rem)})";
                }
                return $"{label} (E / Click)";
            }
        }

        public void Configure(string id, string title, string targetQuestId = GameIds.RQ_13)
        {
            portalId = id;
            label = title;
            questId = string.IsNullOrEmpty(targetQuestId) ? GameIds.RQ_13 : targetQuestId;
        }

        public void Interact(PlayerExplorer player)
        {
            string qid = string.IsNullOrEmpty(questId) ? GameIds.RQ_13 : questId;
            var mgr = RepeatableQuestManager.EnsureInstance();
            if (mgr.ResolveMinigame(qid) == null)
            {
                var hub = FindAnyObjectByType<PersonBMinigameHub>();
                hub?.RegisterAllWithQuestManager();
            }
            mgr.TryStartQuest(qid);
        }
    }
}
