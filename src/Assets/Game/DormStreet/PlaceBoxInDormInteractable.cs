using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Drop spot beside Study Desk in P.204 to set down the carried hometown styrofoam box.</summary>
    public sealed class PlaceBoxInDormInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_PLACE_BOX_SPOT";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => controller != null && controller.IsCarryingStyrofoamBox;
        public string PromptLabel => "Đặt Thùng xốp đặc sản quê cạnh bàn học";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PlaceStyrofoamBoxInDorm();
    }
}
