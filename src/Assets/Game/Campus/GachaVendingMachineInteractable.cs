using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.UI.Gacha;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Interactive "Magic Vending Machine" placed behind the KHTN canteen.
    /// Pressing E opens the Gacha, Giftcode, and Equipment Inventory overlay.
    /// </summary>
    public sealed class GachaVendingMachineInteractable : MonoBehaviour, IInteractable
    {
        public string interactableId = "gacha_vending_machine";
        public string promptLabel = "E · Shop đồ";

        public string InteractableId => interactableId;
        public string PromptLabel => promptLabel;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;

        public void Interact(PlayerExplorer player)
        {
            GachaOverlayUI.OpenModal();
        }
    }
}
