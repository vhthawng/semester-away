using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Hot-food counter at KHTN Canteen where players spend Coins to restore Stamina &amp; Sanity.
    /// </summary>
    public sealed class CanteenFoodCounterInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] CampusExpansionController controller;

        public string InteractableId => "CAMPUS_CANTEEN_COUNTER";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;
        public string PromptLabel => "Quầy cơm căn-tin";

        public void Configure(CampusExpansionController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.OpenCanteenModal();
    }
}
