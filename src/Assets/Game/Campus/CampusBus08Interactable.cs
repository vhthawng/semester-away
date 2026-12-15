using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// VinBus Route 08 shelter at KHTN CS2 Main Gate returning to Scene_DormStreet.
    /// </summary>
    public sealed class CampusBus08Interactable : MonoBehaviour, IInteractable
    {
        [SerializeField] CampusExpansionController controller;

        public string InteractableId => "CAMPUS_BUS_STOP_08";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                if (DayCycleManager.Instance != null && DayCycleManager.Instance.MustReturnHomeToSleep)
                    return "Trạm VinBus 08 · [!] Đón xe về Phòng trọ ngủ (E / Click)";

                return PlayerStatsManager.Instance != null && PlayerStatsManager.Instance.FastTravelDormUnlocked
                    ? "Trạm VinBus 08 · Fast-Travel về Phòng trọ (Miễn phí)"
                    : "Trạm VinBus 08 (Về Xóm trọ / Bến xe Miền Đông)";
            }
        }

        public void Configure(CampusExpansionController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.OpenBusReturnModal();
    }
}
