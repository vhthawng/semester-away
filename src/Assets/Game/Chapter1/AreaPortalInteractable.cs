using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Exploration;
using UnityEngine;

namespace HocKyDauTien.Game.Chapter1
{
    public enum Chapter1Zone
    {
        CourtyardArea01 = 0,
        CorridorFloor1 = 1,
        CorridorFloor2 = 2,
        CorridorFloor3 = 3,
        ClassroomB204Area03 = 4,
        CivicHallToaF = 5,
        GymnasiumInterior = 6,
        LibraryInterior = 7,
        AcademicCorridor = 8
    }

    /// <summary>
    /// Portal trigger for moving smoothly between Đông Hòa campus, Tòa B Floors 1-3, and B204 classroom.
    /// </summary>
    public sealed class AreaPortalInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string portalId = "PORTAL_TO_AREA03";
        [SerializeField] string promptLabel = "Vào Tòa B — Tầng 1 (AREA-03)";
        [SerializeField] Chapter1Zone destinationZone = Chapter1Zone.CorridorFloor1;
        [SerializeField] Vector3 destinationPosition;
        [SerializeField] Chapter1Controller chapterController;

        public Vector3 DestinationPosition => destinationPosition;
        public string InteractableId => portalId;
        public string DisplayName => promptLabel;
        public string PromptLabel => promptLabel;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => isActiveAndEnabled && !HocKyDauTien.Game.Quests.CampusBuildingLecturePortal.ClaimsDoor(transform.position);

        public void Configure(string id, string prompt, Chapter1Zone destZone, Vector3 destPos, Chapter1Controller controller)
        {
            portalId = id;
            promptLabel = prompt;
            destinationZone = destZone;
            destinationPosition = destPos;
            chapterController = controller;
        }

        public void Interact(PlayerExplorer player)
        {
            if (chapterController == null) chapterController = FindAnyObjectByType<Chapter1Controller>();
            if (chapterController != null)
                chapterController.TransitionPlayerToZone(destinationZone, destinationPosition);
        }
    }
}
