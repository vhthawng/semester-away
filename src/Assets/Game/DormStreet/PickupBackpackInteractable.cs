using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Standalone Student Backpack prop — equips backpack visibly on player's back (+50 Xu).</summary>
    public sealed class PickupBackpackInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_PROP_BACKPACK";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeSelf;
        public string PromptLabel => "Đeo Balo tân sinh viên (+50 Xu)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PickupBackpack();
    }
}
