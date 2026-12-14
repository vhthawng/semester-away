using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter2
{
    public enum Chapter2Zone
    {
        CampusArea02 = 0,
        ClubCafeArea06 = 1
    }

    public sealed class Chapter2PortalInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string portalId = "PORTAL_TO_AREA06";
        [SerializeField] string promptLabel = "[E] Vào Khu sinh hoạt CLB & Quán nước (AREA-06)";
        [SerializeField] Chapter2Zone destinationZone = Chapter2Zone.ClubCafeArea06;
        [SerializeField] Chapter2Controller controller;

        public string InteractableId => portalId;
        public string PromptLabel => promptLabel;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;

        public void Configure(string id, string label, Chapter2Zone dest, Chapter2Controller ctrl)
        {
            portalId = id;
            promptLabel = label;
            destinationZone = dest;
            controller = ctrl;
        }

        public void Interact(PlayerExplorer player)
        {
            if (controller != null)
                controller.TransitionToZone(destinationZone);
        }
    }
}
