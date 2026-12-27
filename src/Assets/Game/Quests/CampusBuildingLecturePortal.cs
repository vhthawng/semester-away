using HocKyDauTien.Game.Chapter1;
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
        // A story door on the same spot keeps the doorway unless a class OR final exam is waiting here today.
        public bool CanInteract => gameObject.activeInHierarchy && (!SharesStoryDoor || HasPendingClass || HasFinalExamAtBuildingB);

        public string BuildingLabel => buildingLabel;

        bool HasFinalExamAtBuildingB
        {
            get
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                return slot != null && slot.IsFinalExamUnlocked && slot.examStageCompleted < 2 && buildingLabel == "Tòa B";
            }
        }

        public bool HasPendingClass
        {
            get
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (slot != null && slot.IsFinalExamUnlocked) return false;
                int day = Today(slot);
                var spec = CourseCatalog.GetTodayScheduledCourse(slot, day);
                return spec != null && CourseCatalog.NormalizeBuildingName(spec.buildingName) == buildingLabel
                    && slot.CanStudyCourse(spec.courseId, day);
            }
        }

        bool SharesStoryDoor
        {
            get
            {
                if (!sharesStoryDoor.HasValue)
                {
                    sharesStoryDoor = false;
                    foreach (var door in FindObjectsByType<AreaPortalInteractable>(FindObjectsInactive.Include))
                        if (Vector2.Distance(door.transform.position, transform.position) < DoorRadius) sharesStoryDoor = true;
                }
                return sharesStoryDoor.Value;
            }
        }

        bool? sharesStoryDoor;
        const float DoorRadius = 1f;

        /// <summary>True when a class or final exam waiting today takes over the doorway at this position.</summary>
        public static bool ClaimsDoor(Vector3 position)
        {
            foreach (var portal in FindObjectsByType<CampusBuildingLecturePortal>())
                if (Vector2.Distance(portal.transform.position, position) < DoorRadius && (portal.HasPendingClass || portal.HasFinalExamAtBuildingB)) return true;
            return false;
        }

        /// <summary>Door of the building today's class is in (the sample class when nothing is registered).</summary>
        public static CampusBuildingLecturePortal ForTodaysClass()
        {
            var spec = TodaysClass();
            if (spec == null) return null;
            string building = CourseCatalog.NormalizeBuildingName(spec.buildingName);
            foreach (var portal in FindObjectsByType<CampusBuildingLecturePortal>())
                if (portal.buildingLabel == building) return portal;
            return null;
        }

        public static CourseSpec TodaysClass()
        {
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            return CourseCatalog.GetTodayScheduledCourse(slot, Today(slot)) ?? CourseCatalog.AllCourses[0];
        }

        static int Today(SaveSlotData slot) => DayCycleManager.Instance != null
            ? DayCycleManager.Instance.DayIndex
            : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);

        public string PromptLabel
        {
            get
            {
                var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
                if (slot != null && slot.IsFinalExamUnlocked)
                {
                    if (buildingLabel == "Tòa B" && slot.examStageCompleted < 2)
                    {
                        if (!slot.examStudiedAtDorm)
                            return "Tòa B · Phòng thi cuối kỳ (Cần về P.204 ôn bài trước) (E / Click)";
                        return slot.examStageCompleted == 0
                            ? "Vào phòng thi Tòa B — Chặng 1: Thi Lý thuyết (E / Click)"
                            : "Vào phòng thi Tòa B — Chặng 2: Truyền phao cứu bạn (E / Click)";
                    }
                    return $"{buildingLabel} · Đã đóng lịch học (Đang trong Tuần thi cuối kỳ)";
                }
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
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot != null && slot.IsFinalExamUnlocked)
            {
                if (buildingLabel == "Tòa B")
                {
                    HocKyDauTien.Game.FinalExam.FinalExamManager.EnsureInstance().TryStartNextClassroomExam();
                    return;
                }
                GameEventManager.RaiseSystemToast("Các môn trong Lịch học đã đóng để thi cuối kỳ! Hãy đến Tòa B (hoặc Nhà Thể Dục) theo Lịch thi trên Điện thoại.", ToastSeverity.Info);
                return;
            }
            var corridor = FindAnyObjectByType<HocKyDauTien.Game.Campus.AcademicCorridorController>(FindObjectsInactive.Include);
            if (corridor != null)
            {
                corridor.EnterBuilding(buildingLabel, transform.position + new Vector3(0f, -0.9f, 0f));
                return;
            }
            RQ03_LectureQteMinigame.SetEnteredBuildingContext(buildingLabel);
            RepeatableQuestManager.EnsureInstance().TryStartQuest(GameIds.RQ_03);
        }
    }
}
