using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>2nd-floor dorm balcony door — launches Q8 (Dọn phòng &amp; Đổ rác).</summary>
    public sealed class BalconyTrashInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_BALCONY_Q8";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;
        public string PromptLabel => "Ban công P.204 — Dọn phòng & Đổ rác (Q8: +60 Xu, +30 Tinh thần)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
            controller?.RequestMinigame(GameIds.RQ_08);
        }
    }
}
