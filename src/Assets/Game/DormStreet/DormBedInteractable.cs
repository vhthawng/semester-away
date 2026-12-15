using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Personal Dorm Bed — Save Point &amp; Sleep Modal (next shift / overnight).</summary>
    public sealed class DormBedInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_BED_SAVEPOINT";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;
        public string PromptLabel
        {
            get
            {
                bool pastCurfew = DayCycleManager.Instance != null && DayCycleManager.Instance.IsPastCurfew;
                return pastCurfew
                    ? "Giường ngủ P.204 · [!] Lên giường ngủ kết thúc ngày (E / Click)"
                    : "Giường ngủ P.204 (Chợp mắt hồi sức · Ngủ qua đêm sau 17:30)";
            }
        }

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
            controller?.OpenSleepModal();
        }
    }
}
