using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Mini Kitchen Counter in P.204 — cooks warm home meals from fridge servings or quick noodles.</summary>
    public sealed class DormKitchenInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_KITCHEN_CORNER";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance.CurrentSlot;
                int servings = slot != null ? slot.fridgeFoodServings : 0;
                return $"Khu Bếp Mini P.204 (Nấu ăn tại nhà · Tủ lạnh: {servings} phần · E / Click)";
            }
        }

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
            controller?.OpenKitchenModal();
        }
    }
}
