using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.FinalExam;
using UnityEngine;

namespace HocKyDauTien.Game.DormStreet
{
    /// <summary>Study Desk in P.204 — stores carried backpack neatly by the desk or opens the survival handbook.</summary>
    public sealed class DormDeskInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] DormStreetController controller;

        public string InteractableId => "PROP_DORM_DESK";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
                if (controller != null && controller.IsWearingBackpack)
                    return "Cất Balo tân sinh viên lên Bàn học (E / Click)";

                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (slot != null && slot.IsFinalExamUnlocked)
                {
                    if (!slot.examStudiedAtDorm)
                        return "Thức đêm Ôn thi cuối kỳ (Bắt buộc trước khi thi · E / Click)";
                    if (slot.examStageCompleted >= 3 && !slot.examPackingCompleted)
                        return "Gấp đồ bỏ vào Vali về quê (E / Click)";
                }

                return "Bàn học & Laptop đen (Xem sổ tay chỉ số · E / Click)";
            }
        }

        public void Configure(DormStreetController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player)
        {
            if (controller == null) controller = FindAnyObjectByType<DormStreetController>();
            if (controller == null) return;

            if (controller.IsWearingBackpack)
                controller.StoreBackpackAtDesk();
            else
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (slot != null && slot.IsFinalExamUnlocked)
                {
                    if (!slot.examStudiedAtDorm)
                    {
                        FinalExamManager.EnsureInstance().StartNightStudy();
                        return;
                    }
                    if (slot.examStageCompleted >= 3 && !slot.examPackingCompleted)
                    {
                        FinalExamManager.EnsureInstance().StartPackingForHome();
                        return;
                    }
                }
                controller.OpenDeskGuide();
            }
        }
    }
}
