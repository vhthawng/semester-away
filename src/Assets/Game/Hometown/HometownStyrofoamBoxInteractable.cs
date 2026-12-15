using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Hometown
{
    public sealed class HometownStyrofoamBoxInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] HometownStationController controller;

        public string InteractableId => "HOMETOWN_STYROFOAM_BOX";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => controller != null
            && controller.IsInStationPhase
            && !controller.HasPickedUpBox
            && gameObject.activeInHierarchy;

        public string PromptLabel => "Khiêng thùng xốp đặc sản Mẹ gói";

        public void Configure(HometownStationController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PickupStyrofoamBox();
    }
}
