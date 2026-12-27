using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Wooden exit mat inside the World-Space Academic Corridor (exact twin of Building B's ExitMat).
    /// Returns the player directly outside the building door they entered from.
    /// </summary>
    public sealed class AcademicCorridorExitInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] Chapter1Controller chapterController;
        string buildingLabel = "Tòa E";
        Vector3 returnPosition = new Vector3(10.6f, -15.5f, 0f);

        public string InteractableId => "PORTAL_ACAD_CORRIDOR_EXIT";
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => isActiveAndEnabled;
        public string PromptLabel => $"Ra sân trường {buildingLabel} (E / Click)";

        public void SetupReturn(string building, Vector3 outdoorPos, Chapter1Controller ch1)
        {
            buildingLabel = string.IsNullOrWhiteSpace(building) ? "Tòa học" : building;
            returnPosition = outdoorPos;
            if (ch1 != null) chapterController = ch1;
        }

        public void Interact(PlayerExplorer player)
        {
            if (chapterController == null) chapterController = FindAnyObjectByType<Chapter1Controller>();
            if (chapterController != null)
                chapterController.TransitionPlayerToZone(Chapter1Zone.CourtyardArea01, returnPosition);
        }
    }
}
