using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Dialogue;
using UnityEngine;

namespace HocKyDauTien.Game.Exploration
{
    /// <summary>
    /// Interactive campus sign or notice board that launches a short dialogue/info graph.
    /// </summary>
    public sealed class SignInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string signId = "SIGN_SCHEDULE";
        [SerializeField] string promptLabel = "Xem bảng lịch học";
        [SerializeField] string dialogueResourcePath = "Content/Dialogues/campus_notice_board";

        public string InteractableId => signId;
        public string PromptLabel => promptLabel;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => isActiveAndEnabled && !string.IsNullOrEmpty(dialogueResourcePath);

        public void Configure(string id, string prompt, string dialoguePath)
        {
            signId = id;
            promptLabel = prompt;
            dialogueResourcePath = dialoguePath;
        }

        public void Interact(PlayerExplorer player)
        {
            var runner = FindFirstObjectByType<DialogueRunner>();
            if (runner != null)
                runner.StartDialogueFromResource(dialogueResourcePath);
        }
    }
}
