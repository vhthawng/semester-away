using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Modern HCMC VinBus Route 08 shelter — opens Bus Route &amp; Q7 modal.</summary>
    public sealed class BusStop08Interactable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_BUS_STOP_08";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;
        public string PromptLabel => "Trạm Xe Buýt Điện VinBus 08 (Đi KHTN / Q7)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            controller?.OpenBus08Modal();
        }
    }
}
