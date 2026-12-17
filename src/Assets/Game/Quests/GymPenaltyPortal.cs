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

        public string InteractableId => portalId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                var mgr = RepeatableQuestManager.Instance;
                if (mgr != null && mgr.IsOnCooldown(GameIds.RQ_13))
                {
                    float rem = mgr.GetRemainingCooldown(GameIds.RQ_13);
                    return $"{label} (Nghỉ hồi sức {RepeatableQuestManager.FormatCooldown(rem)})";
                }
                return $"{label} (E / Click)";
            }
        }

        public void Configure(string id, string title)
        {
            portalId = id;
            label = title;
        }

        public void Interact(PlayerExplorer player)
        {
            var mgr = RepeatableQuestManager.EnsureInstance();
            if (mgr.ResolveMinigame(GameIds.RQ_13) == null)
            {
                var hub = FindAnyObjectByType<PersonBMinigameHub>();
                hub?.RegisterAllWithQuestManager();
            }
            mgr.TryStartQuest(GameIds.RQ_13);
        }
    }
}
