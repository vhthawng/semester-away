using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Student Affairs desk at KHTN CS2 Main Gate that issues the plastic Student ID card (Phase 1).
    /// </summary>
    public sealed class StudentIdDeskInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] CampusExpansionController controller;

        public string InteractableId => "CAMPUS_STUDENT_ID_DESK";
        public Vector3 InteractionAnchor => transform.position;
        // During Night shift, yield Tòa Nhà Điều Hành entrance to the Exam Heist minigame once Student Card is already claimed.
        public bool CanInteract => gameObject.activeInHierarchy
            && !(PlayerStatsManager.Instance != null && PlayerStatsManager.Instance.HasStudentCard
                 && HocKyDauTien.Game.FinalExam.FinalExamNightHeistInteractable.IsActiveAtAdminBuilding());

        public string PromptLabel =>
            PlayerStatsManager.Instance != null && PlayerStatsManager.Instance.HasStudentCard
                ? "Bàn Công tác Sinh viên (Đã nhận Thẻ SV nhựa)"
                : "Nhận Thẻ Sinh Viên nhựa KHTN (Giai đoạn 1)";

        public void Configure(CampusExpansionController ctrl) => controller = ctrl;

        public void Interact(PlayerExplorer player) => controller?.ClaimStudentCard();
    }
}
