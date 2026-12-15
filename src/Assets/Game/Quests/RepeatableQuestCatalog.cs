using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Canonical catalog and lookup for all 12 Phase 2 repeatable quests (RQ-01..RQ-12).
    /// Prefers serialized Resources/Quests/RQ-xx assets and falls back to exact design defaults.
    /// </summary>
    public static class RepeatableQuestCatalog
    {
        public static readonly string[] AllQuestIds =
        {
            GameIds.RQ_01, GameIds.RQ_02, GameIds.RQ_03, GameIds.RQ_04,
            GameIds.RQ_05, GameIds.RQ_06, GameIds.RQ_07, GameIds.RQ_08,
            GameIds.RQ_09, GameIds.RQ_10, GameIds.RQ_11, GameIds.RQ_12
        };

        static readonly Dictionary<string, RepeatableQuestDataSO> Cache = new Dictionary<string, RepeatableQuestDataSO>();

        public static RepeatableQuestDataSO GetQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            if (Cache.TryGetValue(questId, out var cached) && cached != null)
                return cached;

            var loaded = Resources.Load<RepeatableQuestDataSO>("Quests/" + questId);
            if (loaded != null)
            {
                Cache[questId] = loaded;
                return loaded;
            }

            var fallback = ScriptableObject.CreateInstance<RepeatableQuestDataSO>();
            fallback.hideFlags = HideFlags.HideAndDontSave;
            PopulateCanonicalSpec(fallback, questId);
            Cache[questId] = fallback;
            return fallback;
        }

        public static List<RepeatableQuestDataSO> GetAllQuests()
        {
            var list = new List<RepeatableQuestDataSO>(AllQuestIds.Length);
            for (int i = 0; i < AllQuestIds.Length; i++)
            {
                var q = GetQuest(AllQuestIds[i]);
                if (q != null) list.Add(q);
            }
            return list;
        }

        public static void ClearCache() => Cache.Clear();

        public static void PopulateCanonicalSpec(RepeatableQuestDataSO so, string questId)
        {
            if (so == null) return;
            so.questId = questId;
            so.displayName = questId;
            so.description = "";
            so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
            so.inputMode = MinigameInputMode.UiOnly;
            so.staminaCost = 0f;
            so.cooldownSeconds = 240f;
            so.rewardCoins = 0;
            so.rewardStamina = 0f;
            so.rewardMaxStaminaBonus = 0f;
            so.rewardSanity = 0f;
            so.rewardKnowledge = 0;
            so.rewardFriendlyPoints = 0;
            so.unlocksFastTravelDorm = false;

            switch (questId)
            {
                case GameIds.RQ_01:
                    so.displayName = "Học bài Thư viện";
                    so.description = "Canh thanh trượt dao động bấm đúng Vùng Xanh Tập Trung để tiếp thu kiến thức.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 10f;
                    so.cooldownSeconds = 300f;
                    so.rewardCoins = 80;
                    so.rewardKnowledge = 25;
                    break;

                case GameIds.RQ_02:
                    so.displayName = "Tập thể dục Công viên";
                    so.description = "Chạy bộ quanh hồ sinh thái, gõ luân phiên phím A và D đúng nhịp tim.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 12f;
                    so.cooldownSeconds = 300f;
                    so.rewardCoins = 70;
                    so.rewardMaxStaminaBonus = 5f;
                    break;

                case GameIds.RQ_03:
                    so.displayName = "Nghe giảng trên lớp";
                    so.description = "Bấm đúng tổ hợp mũi tên theo nhịp điệu để tiếp thu bài giảng và chống buồn ngủ.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 10f;
                    so.cooldownSeconds = 300f;
                    so.rewardCoins = 80;
                    so.rewardKnowledge = 30;
                    break;

                case GameIds.RQ_04:
                    so.displayName = "Đăng ký Tín chỉ";
                    so.description = "Canh đúng khung thời gian bấm F5 và Đăng Ký Nhanh trước khi sập cổng tín chỉ.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 8f;
                    so.cooldownSeconds = 600f;
                    so.rewardCoins = 120;
                    break;

                case GameIds.RQ_05:
                    so.displayName = "Tìm phòng học";
                    so.description = "Chạy qua mê cung các dãy nhà A, B, C trong 60 giây, né dòng sinh viên đi ngược chiều.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.PhysicsMovement;
                    so.staminaCost = 10f;
                    so.cooldownSeconds = 180f;
                    so.rewardCoins = 50;
                    break;

                case GameIds.RQ_06:
                    so.displayName = "Bưng khay cơm Căn-tin";
                    so.description = "Giữ thăng bằng khay cơm sườn trứng bằng phím Trái/Phải qua đám đông giờ cao điểm.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.PhysicsMovement;
                    so.staminaCost = 0f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 70;
                    so.rewardStamina = 20f;
                    break;

                case GameIds.RQ_07:
                    so.displayName = "Đón xe buýt giờ chót";
                    so.description = "Chạy nước rút 10 giây né vũng nước và chướng ngại vật để kịp lên xe buýt tuyến 08.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.PhysicsMovement;
                    so.staminaCost = 15f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 90;
                    so.unlocksFastTravelDorm = true;
                    break;

                case GameIds.RQ_08:
                    so.displayName = "Dọn phòng & Đổ rác";
                    so.description = "Canh góc và lực ném từ ban công phòng trọ để ném túi rác vượt gió vào xe rác.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.PhysicsMovement;
                    so.staminaCost = 8f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 60;
                    so.rewardSanity = 30f;
                    break;

                case GameIds.RQ_09:
                    so.displayName = "Làm quen bạn mới";
                    so.description = "Đọc biểu cảm và chọn câu mở đầu khớp sở thích (Mọt sách, Game thủ, Hướng nội).";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 5f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 60;
                    so.rewardFriendlyPoints = 10;
                    break;

                case GameIds.RQ_10:
                    so.displayName = "Trà đá vỉa hè";
                    so.description = "Chọn thẻ chủ đề bắt trend cùng bạn bè và kịp thu dọn né lực lượng tuần tra.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 0f;
                    so.cooldownSeconds = 360f;
                    so.rewardCoins = 90;
                    so.rewardSanity = 50f;
                    break;

                case GameIds.RQ_11:
                    so.displayName = "Pha chế cà phê trọ";
                    so.description = "Ghi nhớ công thức và kéo thả đúng 3–5 loại nguyên liệu trong 5 giây.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 30f;
                    so.cooldownSeconds = 360f;
                    so.rewardCoins = 150;
                    break;

                case GameIds.RQ_12:
                    so.displayName = "Xếp xe bãi giữ xe";
                    so.description = "Kéo đẩy các xe máy theo trục ngang/dọc trên lưới bãi xe để mở lối thoát.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 8f;
                    so.cooldownSeconds = 300f;
                    so.rewardCoins = 85;
                    break;
            }
        }
    }
}
