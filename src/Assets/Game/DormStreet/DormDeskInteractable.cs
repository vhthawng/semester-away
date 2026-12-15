using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Study Desk in P.204 — stores carried backpack neatly by the desk or opens the survival handbook.</summary>
    public sealed class DormDeskInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "PROP_DORM_DESK";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
                if (controller != null && controller.IsWearingBackpack)
                    return "Cất Balo tân sinh viên lên Bàn học (E / Click)";

                return "Bàn học & Laptop đen (Xem sổ tay chỉ số · E / Click)";
            }
        }

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
            if (controller == null) return;

            if (controller.IsWearingBackpack)
                controller.StoreBackpackAtDesk();
            else
                controller.OpenDeskGuide();
        }
    }
}
