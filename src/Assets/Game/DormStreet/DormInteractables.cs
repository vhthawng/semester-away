using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    public enum DormStreetZone
    {
        ExteriorStreet = 0,
        DormRoomInterior = 1
    }

    /// <summary>Standalone Student Backpack prop — equips backpack visibly on player's back (+50 Xu).</summary>
    public sealed class PickupBackpackInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_PROP_BACKPACK";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeSelf;
        public string PromptLabel => "Đeo Balo tân sinh viên (+50 Xu)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PickupBackpack();
    }

    /// <summary>Standalone Hometown Styrofoam Box prop — player visibly carries it in their arms into P.204.</summary>
    public sealed class PickupStyrofoamBoxInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_PROP_STYROFOAM_BOX";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeSelf;

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance.CurrentSlot;
                string town = slot != null ? GameIds.HometownDisplayName(slot.profile.hometown) : "quê nhà";
                return $"Khiêng Thùng xốp đặc sản {town} về Phòng trọ P.204";
            }
        }

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PickupStyrofoamBox();
    }

    /// <summary>Drop spot beside Study Desk in P.204 to set down the carried hometown styrofoam box.</summary>
    public sealed class PlaceBoxInDormInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_PLACE_BOX_SPOT";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => controller != null && controller.IsCarryingStyrofoamBox;
        public string PromptLabel => "Đặt Thùng xốp đặc sản quê cạnh bàn học";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.PlaceStyrofoamBoxInDorm();
    }

    /// <summary>Modern HCMC VinBus Route 08 shelter — opens Bus Route & Q7 modal.</summary>
    public sealed class BusStop08Interactable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_BUS_STOP_08";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;
        public string PromptLabel => "Trạm Xe Buýt Điện VinBus 08 (Đi KHTN / Q7)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            controller?.OpenBus08Modal();
        }
    }

    /// <summary>Casual Saigon student drink kiosk — quick Sanity recovery (10 Xu -> +25 Sanity) & Q10 anchor.</summary>
    public sealed class SaigonDrinkKioskInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_SAIGON_DRINK_KIOSK";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;
        public string PromptLabel => "Quán nước sinh viên (Mua ly trà tắc/cà phê: 10 Xu → +25 Tinh thần)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            controller?.BuyQuickSaigonDrink();
        }
    }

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
        public bool CanInteract => true;
        public string PromptLabel => promptLabel;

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
            if (controller == null) return;
            if (requiresDormUnlock)
            {
                var slot = GameSession.Instance.CurrentSlot;
                if (slot != null && !slot.storyFlags.Contains(GameIds.FLAG_DORM_UNLOCKED))
                {
                    GameEventManager.RaiseSystemToast(
                        "Phòng P.204 đang khóa — hãy nói chuyện với Cô Chủ Trọ ngay bên cạnh để nhận chìa khóa!",
                        ToastSeverity.Warning);
                    return;
                }
            }
            controller.TransitionToZone(destination);
        }
    }

    /// <summary>Personal Dorm Bed — Save Point & Sleep Modal (next shift / overnight).</summary>
    public sealed class DormBedInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_BED_SAVEPOINT";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;
        public string PromptLabel => "Giường ngủ P.204 (Nghỉ ngơi · Hồi Thể lực · Lưu game)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            controller?.OpenSleepModal();
        }
    }

    /// <summary>2nd-floor dorm balcony door — launches Q8 (Dọn phòng & Đổ rác).</summary>
    public sealed class BalconyTrashInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_BALCONY_Q8";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;
        public string PromptLabel => "Ban công P.204 — Dọn phòng & Đổ rác (Q8: +60 Xu, +30 Tinh thần)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            controller?.RequestMinigame(GameIds.RQ_08);
        }
    }

    /// <summary>MVP Practice & Job Board at dorm alley for testing all 6 Person A minigames directly.</summary>
    public sealed class MvpPracticeBoardInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "DORM_MVP_PRACTICE_BOARD";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => true;
        public string PromptLabel => "Bảng Luyện Tập MVP (Mở nhanh 6 Minigame Người A)";

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            controller?.OpenPracticeBoardModal();
        }
    }
}
