using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Standalone Hometown Styrofoam Box prop — player visibly carries it in their arms into P.204.</summary>
    public sealed class PickupStyrofoamBoxInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_PROP_STYROFOAM_BOX";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeSelf;

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance.CurrentSlot;
                string town = slot != null ? GameIds.HometownDisplayName(slot.profile.hometown) : "quê nhà";
                return $"Khiêng Thùng xốp đặc sản {town} về Phòng trọ P.204";
            }
        }

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PickupStyrofoamBox();
    }
}
