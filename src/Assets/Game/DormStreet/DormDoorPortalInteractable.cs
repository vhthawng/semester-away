using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Portal between Exterior Dorm Street and Interior Dorm Room P.204.</summary>
    public sealed class DormDoorPortalInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string portalId = "PORTAL_ENTER_DORM";
        [SerializeField] string promptLabel = "Vào Phòng Trọ P.204";
        [SerializeField] DormStreetZone destination = DormStreetZone.DormRoomInterior;
        [SerializeField] bool requiresDormUnlock = true;
        [SerializeField] DormStreetController controller;

        public string InteractableId => portalId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;
        public string PromptLabel
        {
            get
            {
                if (!requiresDormUnlock) return promptLabel;
                var slot = GameSession.Instance.CurrentSlot;
                bool unlocked = slot != null && slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED);
                return unlocked ? promptLabel : "Cửa Phòng Trọ P.204 (Đang khóa — Hỏi Cô Chủ Trọ)";
            }
        }

        public void Configure(string id, string label, DormStreetZone dest, bool needsUnlock, DormStreetController ctrl)
        {
            portalId = id;
            promptLabel = label;
            destination = dest;
            requiresDormUnlock = needsUnlock;
            controller = ctrl;
        }

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
            if (controller == null) return;

            if (requiresDormUnlock)
            {
                var slot = GameSession.Instance.CurrentSlot;
                if (slot != null && !slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
                {
                    GameEventManager.RaiseSystemToast(
                        "Phòng P.204 đang khóa — hãy nói chuyện với Cô Chủ Trọ ngay bên trái cửa để nhận chìa khóa!",
                        ToastSeverity.Warning);
                    return;
                }
            }
            controller.TransitionToZone(destination);
        }
    }
}
