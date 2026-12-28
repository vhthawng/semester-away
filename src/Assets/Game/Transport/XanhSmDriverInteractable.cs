using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Transport
{
    /// <summary>
    /// Interactable attached to Anh Tý's Xanh SM electric bike once he has pulled up to the curb.
    /// </summary>
    public sealed class XanhSmDriverInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] XanhSmPickupController controller;
        [SerializeField] string interactId = "XANHSM_DRIVER";
        [SerializeField] string promptLabel = "Lên xe Xanh SM của Anh Tý [E]";

        public string InteractableId => interactId;
        public string PromptLabel => promptLabel;
        public Vector3 InteractionAnchor => transform.position + new Vector3(0f, 2.0f, 0f);

        public bool CanInteract
        {
            get => controller != null && controller.IsDriverWaitingForPlayer;
        }

        public void Configure(XanhSmPickupController pickupController, string id, string prompt)
        {
            controller = pickupController;
            if (!string.IsNullOrEmpty(id)) interactId = id;
            if (!string.IsNullOrEmpty(prompt)) promptLabel = prompt;
        }

        public void Interact(PlayerExplorer player)
        {
            if (controller != null)
                controller.OnPlayerInteractWithDriver();
        }
    }
}
