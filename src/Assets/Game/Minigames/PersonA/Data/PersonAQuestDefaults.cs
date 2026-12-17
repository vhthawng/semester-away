using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Minigames.PersonA
{
    /// <summary>
    /// Runtime factory providing canonical RepeatableQuestDataSO instances for Person A's
    /// Phase 2 quests (RQ-01..04, RQ-07..08). Automatically prefers Resources-backed SO assets
    /// if Person B provides them, and falls back to exact design-doc parameters otherwise.
    /// </summary>
    public static class PersonAQuestDefaults
    {
        static readonly Dictionary<string, RepeatableQuestDataSO> Cache = new Dictionary<string, RepeatableQuestDataSO>();

        public static RepeatableQuestDataSO GetOrCreate(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            if (Cache.TryGetValue(questId, out var existing) && existing != null)
                return existing;

            var fromResources = Resources.Load<RepeatableQuestDataSO>("Quests/" + questId);
            if (fromResources != null)
            {
                Cache[questId] = fromResources;
                return fromResources;
            }

            var so = ScriptableObject.CreateInstance<RepeatableQuestDataSO>();
            so.hideFlags = HideFlags.HideAndDontSave;
            so.questId = questId;
            so.inputMode = MinigameInputMode.UiOnly;

            switch (questId)
            {
                case GameIds.RQ_01:
                    so.displayName = "Học bài Thư viện";
                    so.description = "Gõ chính xác đoạn code C++/Java hoặc khái niệm học thuật trên laptop thư viện trong thời gian giới hạn.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 10f;
                    so.cooldownSeconds = 300f;
                    so.rewardCoins = 80;
                    so.rewardKnowledge = 25;
                    break;

                case GameIds.RQ_02:
                    so.displayName = "Tập thể dục Công viên";
                    so.description = "Gõ luân phiên chân trái (A) ↔ chân phải (D) theo vòng nhịp tim (16 nhịp: 90 → 115 BPM).";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 12f;
                    so.cooldownSeconds = 300f;
                    so.rewardCoins = 70;
                    so.rewardMaxStaminaBonus = 5f;
                    break;

                case GameIds.RQ_03:
                    so.displayName = "Nghe giảng trên lớp";
                    so.description = "Vào giảng đường các môn đã đăng ký, lên bảng góc nhìn thứ 1 giải bài tập (hồi sau 1 ngày/môn).";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 10f;
                    so.cooldownSeconds = 0f;
                    so.rewardCoins = 80;
                    so.rewardKnowledge = 30;
                    break;

                case GameIds.RQ_04:
                    so.displayName = "Đăng ký Tín chỉ";
                    so.description = "Góc nhìn thứ 1 trên laptop: đăng nhập nhanh và săn đủ 5/20 môn ngẫu nhiên (hồi sau 2 tháng).";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 8f;
                    so.cooldownSeconds = 0f;
                    so.rewardCoins = 120;
                    break;

                case GameIds.RQ_07:
                    so.displayName = "Đón xe buýt giờ chót";
                    so.description = "Chạy 3 làn đường đuổi theo VinBus 08, né vũng nước và rào chắn trong 10 giây.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.PhysicsMovement;
                    so.staminaCost = 15f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 90;
                    so.unlocksFastTravelDorm = true;
                    break;

                case GameIds.RQ_08:
                    so.displayName = "Dọn phòng & Đổ rác";
                    so.description = "Canh góc và lực ném 5 túi rác từ ban công tầng 2 vượt hướng gió vào đúng xe rác dưới hẻm.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.PhysicsMovement;
                    so.staminaCost = 8f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 60;
                    so.rewardSanity = 30f;
                    break;

                default:
                    so.displayName = questId;
                    so.cooldownSeconds = 180f;
                    so.rewardCoins = 50;
                    break;
            }

            Cache[questId] = so;
            return so;
        }
    }
}
