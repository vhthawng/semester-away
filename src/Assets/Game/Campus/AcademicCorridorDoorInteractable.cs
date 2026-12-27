using HocKyDauTien.Game.Character;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Exploration;
using HocKyDauTien.Game.Minigames.PersonA;
using HocKyDauTien.Game.Quests;
using TMPro;
using UnityEngine;

namespace HocKyDauTien.Game.Campus
{
    /// <summary>
    /// Classroom door inside the World-Space Academic Corridor (1:1 twin of Building B doors).
    /// Launches RQ-03 directly into the classroom cutscene when the player enters today's scheduled room,
    /// or nudges the player to check [P] Phone timetable if the room is empty.
    /// </summary>
    public sealed class AcademicCorridorDoorInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string doorId = "ACAD_DOOR_0";
        [SerializeField] TextMeshPro roomCodeText;

        string buildingLabel = "Tòa E";
        string roomCode = "E101";
        CourseSpec scheduledCourse;
        CourseSpec todayCourse;

        public string InteractableId => doorId;
        public string RoomCode => roomCode;
        public Vector3 InteractionAnchor => transform.position + new Vector3(0f, -0.55f, 0f);
        public bool CanInteract => isActiveAndEnabled;
        public string PromptLabel => $"Vào phòng {roomCode} (E / Click)";

        public void Configure(string id, TextMeshPro codeLabel)
        {
            doorId = id;
            roomCodeText = codeLabel;
        }

        public void SetupDoor(string building, string code, CourseSpec matchedCourse, CourseSpec todayScheduled)
        {
            buildingLabel = building;
            roomCode = code;
            scheduledCourse = matchedCourse;
            todayCourse = todayScheduled;
            if (roomCodeText != null)
                roomCodeText.text = roomCode;
        }

        public void Interact(PlayerExplorer player)
        {
            var slot = GameSession.HasInstance ? GameSession.Instance.CurrentSlot : null;
            int day = DayCycleManager.Instance != null
                ? DayCycleManager.Instance.DayIndex
                : (slot != null ? Mathf.Max(1, slot.dayIndex) : 1);

            if (scheduledCourse != null)
            {
                if (slot != null && !slot.CanStudyCourse(scheduledCourse.courseId, day))
                {
                    GameEventManager.RaiseSystemToast(
                        $"Phòng {roomCode} ({scheduledCourse.courseName}) — bạn đã hoàn thành tiết học hôm nay rồi!",
                        ToastSeverity.Info);
                    return;
                }

                RQ03_LectureQteMinigame.SetDirectClassroomEntry(buildingLabel, scheduledCourse);
                RepeatableQuestManager.EnsureInstance().TryStartQuest(GameIds.RQ_03);
                return;
            }

            if (todayCourse != null)
            {
                string todayBldg = CourseCatalog.NormalizeBuildingName(todayCourse.buildingName);
                string todayRoom = CourseCatalog.GetRoomCode(todayCourse);
                string msg = todayBldg != buildingLabel
                    ? $"Phòng {roomCode} đang trống lịch — bấm [P] xem TKB (hôm nay học ở {todayBldg})!"
                    : $"Phòng {roomCode} không có tiết — bấm [P] xem Điện thoại để tìm đúng phòng ({todayRoom})!";
                GameEventManager.RaiseSystemToast(msg, ToastSeverity.Warning);
            }
            else
            {
                GameEventManager.RaiseSystemToast(
                    $"Phòng {roomCode} hiện đang trống lịch — bấm [P] xem TKB trên Điện thoại!",
                    ToastSeverity.Info);
            }
        }
    }
}
