using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Night-shift world interactable at Tòa Nhà Điều Hành (Administration Building) in Scene_Campus.
    /// Active ONLY during DayShiftId.Night while the player has not yet completed the Exam Heist
    /// and has not already finished both written exams.
    /// </summary>
    public sealed class FinalExamNightHeistInteractable : MonoBehaviour, IInteractable
    {
        public string InteractableId => "NIGHT_HEIST_TOA_DIEU_HANH";
        public Vector3 InteractionAnchor => transform.position;

        public static bool IsActiveAtAdminBuilding()
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot == null || slot.examHeistCompleted || slot.examStageCompleted >= 2) return false;
            var shift = DayCycleManager.Instance != null ? DayCycleManager.Instance.CurrentShift : slot.CurrentShift;
            return shift == DayShiftId.Night;
        }

        public bool CanInteract => gameObject.activeInHierarchy && IsActiveAtAdminBuilding();

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                int today = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);
                if (slot != null && slot.lastExamHeistAttemptDay == today)
                    return "Tòa Nhà Điều Hành · Bảo vệ đang siết an ninh đêm nay (Hẹn đêm mai)";
                return "Tòa Nhà Điều Hành · Đột nhập lấy trộm Đề thi Cuối kỳ (Canh Đêm) (E / Click)";
            }
        }

        public void Interact(PlayerExplorer player)
        {
            FinalExamManager.EnsureInstance().StartNightExamHeist();
        }
    }
}
