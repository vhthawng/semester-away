using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Hometown
{
    public sealed class HometownCoachInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] HometownStationController controller;
        [SerializeField] Transform boardingAnchorOverride;

        public string InteractableId => "HOMETOWN_DEPARTURE_COACH";
        public Vector3 InteractionAnchor => boardingAnchorOverride != null
            ? boardingAnchorOverride.position
            : transform.position + new Vector3(-0.7f, 1.4f, 0f);

        public bool CanInteract => controller != null && controller.IsInStationPhase && gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                if (controller == null) return "Lên xe khách vào TP.HCM";
                if (!controller.HasTalkedToMom) return "Xe khách đang chờ · Hãy chào Mẹ trước";
                if (!controller.HasPickedUpBox) return "Xe khách đang chờ · Nhớ khiêng thùng xốp đặc sản";
                return "Lên xe khách giường nằm vào TP.HCM";
            }
        }

        public void Configure(HometownStationController ctrl, Transform anchorOverride = null)
        {
            controller = ctrl;
            boardingAnchorOverride = anchorOverride;
        }

        public void Interact(PlayerExplorer player) => controller?.TryBoardCoach();
    }
}
