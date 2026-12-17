using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Interactable component for special Campus NPCs (Độ Mixi khô gà, fan MU, T1 Faker, CR7)
    /// supporting E-key detection and direct mouse clicks.
    /// </summary>
    public sealed class CampusSpecialNpcInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string npcId = "NPC_SPECIAL";
        [SerializeField] string displayName = "Sinh viên KHTN";
        [SerializeField] string promptLabel = "Nói chuyện (E)";
        [SerializeField] string[] dialogueLines;
        [SerializeField] CampusWeatherAndEasterEggsController dialogueHost;

        int lastInteractFrame = -1;

        public string InteractableId => npcId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy && dialogueHost != null;
        public string PromptLabel => promptLabel;

        public void Configure(
            string id,
            string speakerName,
            string prompt,
            string[] lines,
            CampusWeatherAndEasterEggsController host)
        {
            npcId = id;
            displayName = speakerName;
            promptLabel = prompt;
            dialogueLines = lines;
            dialogueHost = host;
        }

        public void Interact(PlayerExplorer player)
        {
            if (!CanInteract) return;
            if (lastInteractFrame == Time.frameCount) return;
            lastInteractFrame = Time.frameCount;

            dialogueHost.OpenSpecialNpcDialogue(displayName, dialogueLines);
        }

        void OnMouseDown()
        {
            if (!InputContextManager.CanInteract || !CanInteract) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

            var player = FindAnyObjectByType<PlayerExplorer>();
            if (player != null)
            {
                float dist = Vector2.Distance(player.transform.position, InteractionAnchor);
                if (dist > 5.5f)
                {
                    GameEventManager.RaiseSystemToast(
                        $"Hãy di chuyển lại gần hơn để tương tác: {PromptLabel}",
                        ToastSeverity.Info);
                    return;
                }
            }

            Interact(player);
        }
    }
}
