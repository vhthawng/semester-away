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
            : "Nói chuyện tạm biệt Mẹ";

        public void Configure(HometownStationController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.OpenMomDialogue();
    }
}
