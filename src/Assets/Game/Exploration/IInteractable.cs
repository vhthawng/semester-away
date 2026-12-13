using HocKyDauTien.Game.Character;
using UnityEngine;

namespace HocKyDauTien.Game.Exploration
{
    public interface IInteractable
    {
        string InteractableId { get; }
        string PromptLabel { get; }
        Vector3 InteractionAnchor { get; }
        bool CanInteract { get; }
        void Interact(PlayerExplorer player);
    }
}
