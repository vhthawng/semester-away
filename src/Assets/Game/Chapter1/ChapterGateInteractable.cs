using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter1
{
    /// <summary>
    /// End-of-Chapter-1 gate in AREA-01 courtyard. Checks Q-01_DONE and Q-02_DONE regardless of completion order.
    /// </summary>
    public sealed class ChapterGateInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] Chapter1Controller chapterController;
        [SerializeField] string gateId = "GATE_CH1_TO_CH2";
        [SerializeField] string promptLabel = "Kiểm tra mốc sang Chương 2";

        public string InteractableId => gateId;
        public string DisplayName => "Cổng sang Chương 2";
        public string PromptLabel => promptLabel;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => isActiveAndEnabled;

        public void Configure(Chapter1Controller controller)
        {
            chapterController = controller;
        }

        public void Interact(PlayerExplorer player)
        {
            if (chapterController == null) chapterController = FindAnyObjectByType<Chapter1Controller>();
            if (chapterController != null)
                chapterController.OpenChapterGateModal();
        }
    }
}
