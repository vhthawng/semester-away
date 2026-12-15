using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Casual Saigon student drink kiosk — fallback quick drink recovery when not replaced by LocationHubInteractable.</summary>
    public sealed class SaigonDrinkKioskInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_SAIGON_DRINK_KIOSK";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;
        public string PromptLabel => "Quán nước sinh viên (Mua đồ uống & Trà đá Q10)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            controller?.BuyQuickSaigonDrink();
        }
    }
}
