using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Minigames.PersonA;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Outdoor building entrance trigger (Tòa A–G) for entering the scheduled building's classroom hallway (RQ-03).
    /// </summary>
    public sealed class CampusBuildingLecturePortal : MonoBehaviour, IInteractable
    {
        [SerializeField] string portalId = "PORTAL_TOA_B";
        [SerializeField] string buildingLabel = "Tòa B";

        public string InteractableId => portalId;
        public Vector3 InteractionAnchor => transform.position;
        public bool CanInteract => gameObject.activeInHierarchy;

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                int day = DayCycleManager.Instance != null
                    ? DayCycleManager.Instance.DayIndex
                    : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);
                var todaySpec = CourseCatalog.GetTodayScheduledCourse(slot, day);
                if (todaySpec != null && CourseCatalog.NormalizeBuildingName(todaySpec.buildingName) == buildingLabel)
                {
                    string room = CourseCatalog.GetRoomCode(todaySpec);
                    return $"Vào {buildingLabel} · [!] Lớp {todaySpec.courseName} ({room}) (E / Click)";
                }
                return $"Vào hành lang {buildingLabel} (E / Click)";
            }
        }

        public void Configure(string id, string building)
        {
            portalId = id;
            buildingLabel = CourseCatalog.NormalizeBuildingName(building);
        }

        public void Interact(PlayerExplorer player)
        {
            RQ03_LectureQteMinigame.SetEnteredBuildingContext(buildingLabel);
            RepeatableQuestManager.EnsureInstance().TryStartQuest(GameIds.RQ_03);
        }
    }
}
