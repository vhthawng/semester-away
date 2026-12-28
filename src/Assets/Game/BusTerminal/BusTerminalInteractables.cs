using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.BusTerminal
{
    public sealed class BusTerminalLuggageInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] BusTerminalController controller;

        public string InteractableId => "BUSTERMINAL_STYROFOAM_BOX";
        public string PromptLabel => "Lấy Thùng xốp đặc sản Mẹ gửi [E]";
        public Vector3 InteractionAnchor => transform.position + new Vector3(0f, 0.35f, 0f);
        public bool CanInteract => controller != null && controller.CanPickUpArrivalBox;

        public void Configure(BusTerminalController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PickUpArrivalBox();
    }

    public sealed class BusTerminalTicketInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] BusTerminalController controller;

        public string InteractableId => "BUSTERMINAL_TICKET_BOOTH";
        public string PromptLabel => controller != null && controller.HasCheckedReturnTicket
            ? "Xem lại vé xe về quê [E]"
            : "Soát vé xe giường nằm về quê [E]";
        public Vector3 InteractionAnchor => transform.position + new Vector3(0f, 0.6f, 0f);
        public bool CanInteract => controller != null && controller.IsDepartureMode;

        public void Configure(BusTerminalController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.CheckReturnTicket();
    }

    public sealed class BusTerminalCoachBoardInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] BusTerminalController controller;

        public string InteractableId => "BUSTERMINAL_BOARD_COACH_03";
        public string PromptLabel => "Lên xe giường nằm Cổng 03 về quê [E]";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => controller != null && controller.IsDepartureMode && !controller.IsPlayingReverseCoach;

        public void Configure(BusTerminalController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.TryBoardReturnCoach();
    }

    public sealed class BusTerminalFarewellNpcInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] BusTerminalController controller;
        [SerializeField] string npcId = "NPC-01";
        [SerializeField] string npcName = "Vy";

        public string InteractableId => "BUSTERMINAL_FAREWELL_" + npcId;
        public string PromptLabel => $"Chào tạm biệt {npcName} [E]";
        public Vector3 InteractionAnchor => transform.position + new Vector3(0f, 0.6f, 0f);
        public bool CanInteract => controller != null && controller.IsDepartureMode && !controller.IsPlayingReverseCoach;

        public void Configure(BusTerminalController ctrl, string id, string displayName)
        {
            controller = ctrl;
            npcId = id;
            npcName = displayName;
        }

        public void Interact(PlayerExplorer player) => controller?.TalkToFarewellFriend(npcId);
    }
}
