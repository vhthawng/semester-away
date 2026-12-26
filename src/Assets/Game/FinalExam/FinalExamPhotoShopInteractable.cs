using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Interactable for Tiệm Photocopy Thời Đại (left of VinBus 08 stop, opposite Parking Lot RQ-12) —
    /// launches Bubble Shooter to earn study documents for Final Exam Stages 1 &amp; 2 (not applicable to Stage 3 PE).
    /// </summary>
    public sealed class FinalExamPhotoShopInteractable : MonoBehaviour, IInteractable
    {
        public string InteractableId => "PROP_FINAL_EXAM_PHOTOSHOP";
        public Vector3 InteractionAnchor => transform.position + new Vector3(0f, 0.35f, 0f);

        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (slot == null || !slot.IsFinalExamUnlocked)
                    return "Tiệm Photocopy Thời Đại (Mở săn Tài liệu khi đạt 300 Kiến thức)";
                if (slot.examStageCompleted >= 2)
                    return "Tiệm Photocopy Thời Đại (Tài liệu chỉ áp dụng cho Chặng 1 & 2)";
                return "Tiệm Photocopy Thời Đại — Bắn bóng săn Tài liệu thi cuối kỳ (E / Click)";
            }
        }

        public void Interact(PlayerExplorer player)
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot == null || !slot.IsFinalExamUnlocked)
            {
                GameEventManager.RaiseSystemToast(
                    "Tiệm Photocopy Thời Đại mở minigame bắn bóng săn Tài liệu ôn thi khi bạn đạt 300 Kiến thức!",
                    ToastSeverity.Info);
                return;
            }
            FinalExamManager.EnsureInstance().StartPhotoShopBubbleShooter();
        }
    }
}
