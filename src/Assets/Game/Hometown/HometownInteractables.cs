using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Hometown
{
    public sealed class HometownMomInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] HometownStationController controller;

        public string InteractableId => "HOMETOWN_MOM";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => controller != null && controller.IsInStationPhase && gameObject.activeInHierarchy;

        public string PromptLabel => controller != null && controller.HasTalkedToMom
            ? "Mẹ (Chúc con thượng lộ bình an)"
            : "Nói chuyện với Mẹ trước khi lên xe (E / Click)";

        public void Configure(HometownStationController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.OpenMomDialogue();
    }

    public sealed class HometownCoachInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] HometownStationController controller;

        public string InteractableId => "HOMETOWN_DEPARTURE_COACH";
        public Vector3 InteractionAnchor => transform.position + new Vector3(0f, 1.05f, 0f);
        public bool CanInteract => controller != null && controller.IsInStationPhase && gameObject.activeInHierarchy;

        public string PromptLabel => controller != null && controller.HasTalkedToMom
            ? "Lên xe khách giường nằm vào TP.HCM (E / Click)"
            : "Xe khách đang chờ · Hãy chào Mẹ trước (E / Click)";

        public void Configure(HometownStationController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.TryBoardCoach();
    }
}
