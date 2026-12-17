using HocKyDauTien.Game.Contracts;

namespace HocKyDauTien.Game.Story
{
    /// <summary>
    /// Trạng thái chuỗi ngày đầu, suy ra hoàn toàn từ dữ liệu ô lưu. Dùng chung cho StoryDirector,
    /// trạm VinBus và app Việc làm thêm.
    /// </summary>
    public static class FirstDayGuide
    {
        public enum Step
        {
            StudentCard = 0,
            Orientation = 1,
            FirstLesson = 2,
            Finished = 3,
            RegisterCourses = 4,
            AttendClass = 5
        }

        static bool Has(SaveSlotData slot, string flag) => slot != null && slot.storyFlags.Contains(flag);

        static bool FirstLessonDone(SaveSlotData slot)
            => Has(slot, GameIds.STORY_FIRST_LESSON) || (slot != null && slot.completedQuests.Contains(GameIds.Q_01));

        public static Step Current(SaveSlotData slot)
        {
            if (slot == null) return Step.Finished;
            if (!FirstLessonDone(slot))
            {
                if (!slot.hasStudentCard && !Has(slot, GameIds.STORY_CARD_STEP)) return Step.StudentCard;
                return Has(slot, GameIds.STORY_ORIENTATION) ? Step.FirstLesson : Step.Orientation;
            }

            // Saves that passed B204 before orientation existed never replay the chain.
            if (!Has(slot, GameIds.STORY_ORIENTATION) || Has(slot, GameIds.STORY_GUIDE_DONE)) return Step.Finished;
            if (slot.registeredCourseIds == null || slot.registeredCourseIds.Count == 0) return Step.RegisterCourses;
            if (slot.courseStudyHistory == null || slot.courseStudyHistory.Count == 0) return Step.AttendClass;
            return Step.Finished;
        }

        /// <summary>Repeatable quest the current step asks for, or null.</summary>
        public static string SuggestedQuestId(SaveSlotData slot)
        {
            switch (Current(slot))
            {
                case Step.RegisterCourses: return GameIds.RQ_04;
                case Step.AttendClass: return GameIds.RQ_03;
                default: return null;
            }
        }

        /// <summary>Why the first ride to campus is not available yet, or null when it is.</summary>
        public static string BusBlockReason(SaveSlotData slot)
        {
            if (!Has(slot, GameIds.STORY_DORM_ARRIVAL) || FirstLessonDone(slot)) return null;
            if (!Has(slot, GameIds.FLAG_DORM_UNLOCKED))
                return "Chưa nhận chìa khóa phòng — gặp Cô Chủ Trọ trước đã.";
            if (slot.pendingFoodBoxOutside)
                return "Thùng đồ ăn mẹ gửi còn ngoài cửa — cất vào tủ lạnh trong phòng P.204 rồi hãy đi.";
            return null;
        }
    }
}
