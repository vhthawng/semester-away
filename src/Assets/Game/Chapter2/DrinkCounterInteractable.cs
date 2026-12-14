using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter2
{
    /// <summary>
    /// Drink counter at AREA-06 that launches MG-04 (DrinkMixMinigameUI) when Q-06 is active
    /// and player is not already carrying a drink.
    /// </summary>
    public sealed class DrinkCounterInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] Chapter2Controller controller;
        [SerializeField] DrinkMixMinigameUI drinkMixUi;

        public string InteractableId => "COUNTER_AREA06";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance.CurrentSlot;
                if (slot != null && slot.carryingItem == CarryingItemId.Drink)
                    return "[E] Đang cầm ly Trà đào đá — mang giao cho Vy";
                if (slot != null && slot.completedQuests.Contains(GameIds.Q_06))
                    return "[E] Pha thêm ly Trà đào đá (đã hoàn thành Q-06)";
                return "[E] Quầy pha nước (Pha Trà đào đá)";
            }
        }

        public void Configure(Chapter2Controller ctrl, DrinkMixMinigameUI mg04)
        {
            controller = ctrl;
            drinkMixUi = mg04;
        }

        public void Interact(PlayerExplorer player)
        {
            var slot = GameSession.Instance.CurrentSlot;
            if (slot == null) return;

            if (slot.carryingItem == CarryingItemId.Drink)
            {
                if (controller != null)
                    controller.ShowTransientStatus("Bạn đã pha xong ly Trà đào đá rồi! Mang lại bàn CLB giao cho Vy nhé.");
                return;
            }

            bool q6Accepted = slot.storyFlags.Contains(GameIds.FLAG_Q06_ACCEPTED)
                || slot.activeQuests.Contains(GameIds.Q_06)
                || slot.completedQuests.Contains(GameIds.Q_06);

            if (!q6Accepted)
            {
                if (controller != null)
                    controller.ShowTransientStatus("Hãy lại bàn CLB nói chuyện với Vy trước để nhận đơn pha nước nhé!");
                return;
            }

            if (drinkMixUi != null)
                drinkMixUi.OpenMinigame();
        }
    }
}
