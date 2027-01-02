using System.Collections;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Minigames.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HocKyDauTien.Game.FinalExam
{
    /// <summary>
    /// Singleton coordinator for the entire Final Exam Week storyline (unlocked at 300 Knowledge):
    /// 1) Dorm Night Study (mandatory before entering exam hall; other side quests stay free).
    /// 2) Photo Shop Bubble Shooter (earns documents ONLY for Stages 1 &amp; 2, not PE Stage 3).
    /// 3) Ordered Exam Stages (1 attempt/day): Stage 1 (AI Stealth) -> Stage 2 (Pass Cheat Sheet) -> Stage 3 (Gym Max Score).
    /// 4) Dorm P.204 Packing Suitcase (Vali) Minigame -> Ready to go home.
    /// </summary>
    public sealed class FinalExamManager : MonoBehaviour
    {
        public static FinalExamManager Instance { get; private set; }

        FinalExamStudyNightMinigame studyMinigame;
        FinalExamPhotoBubbleMinigame photoMinigame;
        FinalExamStage1Minigame stage1Minigame;
        FinalExamStage2Minigame stage2Minigame;
        FinalExamPackingMinigame packingMinigame;
        FinalExamNightHeistMinigame nightHeistMinigame;

        public static FinalExamManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<FinalExamManager>();
            if (existing != null) { Instance = existing; return Instance; }
            var go = new GameObject("FinalExamManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<FinalExamManager>();
            return Instance;
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            studyMinigame = gameObject.AddComponent<FinalExamStudyNightMinigame>();
            photoMinigame = gameObject.AddComponent<FinalExamPhotoBubbleMinigame>();
            stage1Minigame = gameObject.AddComponent<FinalExamStage1Minigame>();
            stage2Minigame = gameObject.AddComponent<FinalExamStage2Minigame>();
            packingMinigame = gameObject.AddComponent<FinalExamPackingMinigame>();
            nightHeistMinigame = gameObject.AddComponent<FinalExamNightHeistMinigame>();
        }

        void OnEnable()
        {
            GameEventManager.OnQuestCompleted += HandleQuestCompletedForStage3;
        }

        void OnDisable()
        {
            GameEventManager.OnQuestCompleted -= HandleQuestCompletedForStage3;
        }

        SaveSlotData CurrentSlot => GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
        int CurrentDay => DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : (CurrentSlot != null ? Mathf.Max(1, CurrentSlot.dayIndex) : 1);

        /// <summary>Launches Night Study cutscene at Dorm P.204 (mandatory prerequisite for exams).</summary>
        public void StartNightStudy()
        {
            var slot = CurrentSlot;
            if (slot == null || !slot.IsFinalExamUnlocked) return;
            studyMinigame.Launch(won =>
            {
                if (!won) return;
                slot.examStudiedAtDorm = true;
                if (DayCycleManager.Instance != null)
                    DayCycleManager.Instance.SleepUntilMorning();
                else
                    HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
                GameEventManager.RaiseFinalExamStateChanged();
            });
        }

        /// <summary>Launches Photo Shop Bubble Shooter — only available while Stage 1 or 2 still need documents.</summary>
        public void StartPhotoShopBubbleShooter()
        {
            var slot = CurrentSlot;
            if (slot == null || !slot.IsFinalExamUnlocked) return;

            if (slot.examStageCompleted >= 2)
            {
                GameEventManager.RaiseSystemToast("Tài liệu Tiệm Photo chỉ áp dụng cho 2 môn thi Lý thuyết & Tự luận, không áp dụng cho môn Thể chất!", ToastSeverity.Info);
                return;
            }

            if (slot.examDocCount >= slot.RemainingDocumentExams)
            {
                GameEventManager.RaiseSystemToast($"Bạn đã có đủ {slot.examDocCount} bản tài liệu cho các môn còn lại rồi!", ToastSeverity.Info);
                return;
            }

            photoMinigame.Launch(won =>
            {
                if (!won) return;
                slot.examDocCount++;
                HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
                GameEventManager.RaiseFinalExamStateChanged();
            });
        }

        /// <summary>Starts the next ordered classroom exam (Stage 1 -> Stage 2) with 1 attempt/day enforcement.</summary>
        public void TryStartNextClassroomExam()
        {
            var slot = CurrentSlot;
            if (slot == null || !slot.IsFinalExamUnlocked) return;

            if (!slot.examStudiedAtDorm)
            {
                GameEventManager.RaiseSystemToast("Bạn chưa học bài ôn thi! Hãy về Phòng trọ P.204 hoàn thành Thức đêm Ôn thi trước khi vào phòng thi.", ToastSeverity.Warning);
                return;
            }

            if (slot.examStageCompleted >= 2)
            {
                if (slot.examStageCompleted == 2)
                    GameEventManager.RaiseSystemToast("Bạn đã qua 2 môn phòng thi! Hãy ra Nhà Thể Dục đạt điểm tối đa 1 môn thể thao để hoàn thành kỳ thi!", ToastSeverity.Info);
                else if (!slot.examPackingCompleted)
                    GameEventManager.RaiseSystemToast("Bạn đã hoàn thành toàn bộ kỳ thi cuối kỳ! Hãy về Phòng trọ P.204 gấp đồ bỏ vào Vali về quê!", ToastSeverity.Positive);
                return;
            }

            if (slot.lastExamAttemptDay == CurrentDay)
            {
                GameEventManager.RaiseSystemToast("Hôm nay bạn đã dùng hết 1/1 lượt thi cuối kỳ. Hãy về phòng trọ ngủ qua ngày mới để thi tiếp!", ToastSeverity.Warning);
                return;
            }

            // Consume today's single exam attempt
            slot.lastExamAttemptDay = CurrentDay;
            bool useDoc = slot.examDocCount > 0;
            if (useDoc) slot.examDocCount--;
            HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
            GameEventManager.RaiseFinalExamStateChanged();

            if (slot.examStageCompleted == 0)
            {
                stage1Minigame.Launch(useDoc, won => HandleClassroomExamOutcome(1, won));
            }
            else if (slot.examStageCompleted == 1)
            {
                stage2Minigame.Launch(useDoc, slot.friendlyPoints, won => HandleClassroomExamOutcome(2, won));
            }
        }

        void HandleClassroomExamOutcome(int stageNum, bool won)
        {
            var slot = CurrentSlot;
            if (slot == null) return;

            if (won)
            {
                slot.examStageCompleted = Mathf.Max(slot.examStageCompleted, stageNum);
            }
            else
            {
                slot.examFailCount++;
                PlayerStatsManager.EnsureInstance().ModifySanity(-15f, "Đình chỉ thi / Trượt lượt");
            }

            HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
            GameEventManager.RaiseFinalExamStateChanged();
        }

        /// <summary>
        /// Called directly by the existing Gym sports minigames (RQ-13 Penalty, RQ-14 Basketball, RQ-15 Aerobic)
        /// to check if the player achieved the max-score threshold for Stage 3 PE Final Exam.
        /// </summary>
        public static void ReportGymScore(string questId, bool achievedMaxScore, string scoreLabel)
        {
            if (GameSession.Instance == null || GameSession.Instance.CurrentSlot == null) return;
            var slot = GameSession.Instance.CurrentSlot;
            if (!slot.IsFinalExamUnlocked || !slot.examStudiedAtDorm || slot.examStageCompleted != 2) return;
            if (questId != GameIds.RQ_13 && questId != GameIds.RQ_14 && questId != GameIds.RQ_15) return;

            int currentDay = DayCycleManager.Instance != null ? DayCycleManager.Instance.DayIndex : Mathf.Max(1, slot.dayIndex);
            if (slot.lastExamAttemptDay == currentDay)
            {
                GameEventManager.RaiseSystemToast("Hôm nay bạn đã dùng hết 1/1 lượt thi cuối kỳ — ngủ qua ngày mới rồi ra Nhà Thể Dục thi tiếp nhé!", ToastSeverity.Warning);
                return;
            }

            slot.lastExamAttemptDay = currentDay;
            if (achievedMaxScore)
            {
                slot.examStageCompleted = 3;
                GameEventManager.RaiseSystemToast(
                    $"ĐẠT ĐIỂM TỐI ĐA ({scoreLabel}) — HOÀN THÀNH KỲ THI CUỐI KỲ! Hãy về Phòng trọ P.204 gấp đồ bỏ vào Vali về quê!",
                    ToastSeverity.Positive);
            }
            else
            {
                slot.examFailCount++;
                GameEventManager.RaiseSystemToast(
                    $"Đạt {scoreLabel} — chưa chạm mốc điểm tối đa để qua Thi Thể Chất! Hẹn ngày mai thi lại nhé.",
                    ToastSeverity.Warning);
            }

            HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
            GameEventManager.RaiseFinalExamStateChanged();
        }

        /// <summary>Fallback listener when no direct max-score report was sent.</summary>
        void HandleQuestCompletedForStage3(string questId, MinigameResult result)
        {
            // Handled accurately by ReportGymScore from RQ-13, RQ-14, RQ-15.
        }

        /// <summary>Launches Packing Suitcase (Vali) minigame at Dorm P.204 directly after passing all 3 exam stages.</summary>
        public void StartPackingForHome()
        {
            var slot = CurrentSlot;
            if (slot == null || slot.examStageCompleted < 3) return;
            packingMinigame.Launch(won =>
            {
                if (!won) return;
                slot.examPackingCompleted = true;
                slot.isReadyToGoHome = true;
                HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
                GameEventManager.RaiseFinalExamStateChanged();
            });
        }

        /// <summary>
        /// Launches Night Minigame 1: "Đột nhập lấy trộm đề thi cuối kỳ" (only during Night shift).
        /// Win -> Knowledge jumps straight to 300 (unlocks Final Exam Week) + permanent +20% exam speed buff.
        /// Caught -> Knowledge resets to 0 &amp; loses 50% of current coins (applied via ApplyExamHeistCaughtPenalty).
        /// </summary>
        public void StartNightExamHeist()
        {
            var slot = CurrentSlot;
            if (slot == null) return;

            if (slot.examHeistCompleted)
            {
                GameEventManager.RaiseSystemToast("Bạn đã lấy trộm đề thi cuối kỳ thành công rồi (+20% tốc độ làm bài thi)!", ToastSeverity.Info);
                return;
            }

            if (slot.examStageCompleted >= 2)
            {
                GameEventManager.RaiseSystemToast("Bạn đã vượt qua 2 môn phòng thi rồi — không cần đột nhập lấy đề nữa!", ToastSeverity.Info);
                return;
            }

            var shift = DayCycleManager.Instance != null ? DayCycleManager.Instance.CurrentShift : slot.CurrentShift;
            if (shift != DayShiftId.Night)
            {
                GameEventManager.RaiseSystemToast("Phi vụ đột nhập lấy đề thi chỉ có thể thực hiện vào Canh Đêm!", ToastSeverity.Warning);
                return;
            }

            if (slot.lastExamHeistAttemptDay == CurrentDay)
            {
                GameEventManager.RaiseSystemToast("Đêm nay bảo vệ Tòa Nhà Điều Hành đã siết chặt an ninh sau vụ vừa rồi — hẹn Canh Đêm ngày mai thử lại!", ToastSeverity.Warning);
                return;
            }

            slot.lastExamHeistAttemptDay = CurrentDay;
            HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);

            nightHeistMinigame.Launch(won =>
            {
                if (!won)
                {
                    HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
                    GameEventManager.RaiseFinalExamStateChanged();
                    return;
                }

                slot.examHeistCompleted = true;
                slot.examHeistSpeedBuff = true;
                slot.examScheduleUnlocked = true;

                var stats = PlayerStatsManager.EnsureInstance();
                int missingKnow = Mathf.Max(0, SaveSlotData.PassingKnowledgeThreshold - stats.Knowledge);
                if (missingKnow > 0)
                    stats.AddKnowledge(missingKnow, "Lấy trộm đề thi cuối kỳ");
                else
                    GameEventManager.RaiseSystemToast("LẤY ĐỀ THI THÀNH CÔNG! Nhận buff vĩnh viễn +20% tốc độ làm bài thi cuối kỳ!", ToastSeverity.Positive);

                HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
                GameEventManager.RaiseFinalExamStateChanged();
            });
        }

        /// <summary>Dev helper: launches Stage 1 (Building B Theory Exam / AI Stealth) directly for fast testing.</summary>
        public void StartClassroomExamStage1Direct(bool useDocBuff = true)
        {
            stage1Minigame.Launch(useDocBuff, won => HandleClassroomExamOutcome(1, won));
        }

        /// <summary>Dev helper: launches Stage 2 (Building B Cheat-Sheet Passing / Thay Dang Patrol) directly for fast testing.</summary>
        public void StartClassroomExamStage2Direct(bool useDocBuff = true, int friendlyPoints = 35)
        {
            stage2Minigame.Launch(useDocBuff, friendlyPoints, won => HandleClassroomExamOutcome(2, won));
        }

        /// <summary>Dev helper: launches Stage 2 (2-guard stealth hallway) of Night Exam Heist directly.</summary>
        public void StartNightExamHeistStage2Direct()
        {
            var slot = CurrentSlot;
            nightHeistMinigame.LaunchStage2OnlyInteractive(won =>
            {
                if (!won || slot == null) return;
                slot.examHeistCompleted = true;
                slot.examHeistSpeedBuff = true;
                slot.examScheduleUnlocked = true;
                var stats = PlayerStatsManager.EnsureInstance();
                int missingKnow = Mathf.Max(0, SaveSlotData.PassingKnowledgeThreshold - stats.Knowledge);
                if (missingKnow > 0)
                    stats.AddKnowledge(missingKnow, "Lấy trộm đề thi cuối kỳ");
                HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
                GameEventManager.RaiseFinalExamStateChanged();
            });
        }

        /// <summary>Applies high-risk caught penalty: loses ALL Knowledge (to 0) and 50% of current Coins.</summary>
        public static void ApplyExamHeistCaughtPenalty()
        {
            var stats = PlayerStatsManager.EnsureInstance();
            var slot = GameSession.Instance != null ? GameSession.Instance.CurrentSlot : null;
            if (slot == null) return;

            int lostKnow = stats.Knowledge;
            int lostCoins = stats.Coins / 2;

            if (lostKnow > 0)
                stats.AddKnowledge(-lostKnow, "Bị bảo vệ bắt khi lấy trộm đề thi");
            if (lostCoins > 0)
                stats.AddCoins(-lostCoins, "Phạt kỷ luật đột nhập (-1/2 Xu)");

            GameEventManager.RaiseSystemToast(
                $"BỊ BẢO VỆ BẮT QUẢ TANG! Mất toàn bộ Kiến thức (-{lostKnow}) và 1/2 số Xu (-{lostCoins} Xu)!",
                ToastSeverity.Warning);
            HocKyDauTien.Game.Save.SaveSlotManager.SaveSlot(slot);
            GameEventManager.RaiseFinalExamStateChanged();
        }
    }
}
