using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Mini Fridge in P.204 — stores delivered hometown food boxes and serves quick cold meals.</summary>
    public sealed class DormFridgeInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_MINI_FRIDGE";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
                if (controller != null && controller.IsCarryingStyrofoamBox)
                    return "Cất Thùng đồ ăn quê vào Tủ lạnh mini (+5 phần · E / Click)";

                var slot = GameSession.Instance.CurrentSlot;
                int servings = slot != null ? slot.fridgeFoodServings : 0;
                return $"Tủ lạnh mini ({servings} phần đồ ăn quê · E / Click)";
            }
        }

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
            if (controller == null) return;

            if (controller.IsCarryingStyrofoamBox)
                controller.StoreFoodBoxInFridge();
            else
                controller.OpenFridgeModal();
        }
    }
}
