using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter2
{
    public sealed class Chapter2GateInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] Chapter2Controller controller;

        public string InteractableId => "GATE_CH2_TO_CH3";
        public string PromptLabel => "[E] Cổng chuyển sang Chương 3 (Giữa kỳ)";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;

        public void Configure(Chapter2Controller ctrl)
        {
            controller = ctrl;
        }

        public void Interact(PlayerExplorer player)
        {
            if (controller != null)
                controller.OpenChapter2GateModal();
        }
    }
}
