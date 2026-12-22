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
                    so.description = "Gõ chính xác đoạn code C++/Java hoặc khái niệm học thuật trên laptop thư viện trước khi hết giờ.";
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
                    so.description = "Vào giảng đường các môn đã đăng ký, nghe thầy giảng và lên bảng góc nhìn thứ 1 giải bài (hồi 1 ngày/môn).";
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

                case GameIds.RQ_05:
                    so.displayName = "Tìm phòng học";
                    so.description = "So khớp gợi ý ảnh (màu áo thầy, vị trí, số dãy bàn) để chọn đúng phòng trong 6 phòng.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.PhysicsMovement;
                    so.staminaCost = 10f;
                    so.cooldownSeconds = 180f;
                    so.rewardCoins = 50;
                    break;

                case GameIds.RQ_06:
                    so.displayName = "Bưng khay cơm Căn-tin";
                    so.description = "Di chuyển trong Căn-tin bưng cơm từ quầy tới đúng bàn khách, tránh va phải sinh viên đi qua.";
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
                    so.description = "Lắng nghe 3 bạn mới giới thiệu Tên, Quê quán và Ngành học rồi trả lời đúng câu hỏi để kết bạn.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 5f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 60;
                    so.rewardFriendlyPoints = 10;
                    break;

                case GameIds.RQ_10:
                    so.displayName = "Trà đá vỉa hè";
                    so.description = "Ngồi ghế quán trà đá bắt trend cùng bạn, đứng dậy chạy tới VinBus 08 hoặc Phòng trọ né Trật tự đô thị.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 0f;
                    so.cooldownSeconds = 360f;
                    so.rewardCoins = 90;
                    so.rewardSanity = 50f;
                    break;

                case GameIds.RQ_11:
                    so.displayName = "Pha chế cà phê trọ";
                    so.description = "Tự chọn nguyên liệu (Cà phê 15 Xu, Sữa đặc 10 Xu, Đá viên 5 Xu) để hồi Thể lực & Tinh thần theo từng món.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 0f;
                    so.cooldownSeconds = 360f;
                    so.rewardCoins = 0;
                    so.rewardStamina = 45f;
                    break;

                case GameIds.RQ_12:
                    so.displayName = "Xếp xe bãi giữ xe";
                    so.description = "Xoay và sắp xếp các xe kích thước khác nhau lấp kín toàn bộ bãi giữ xe đa giác 20 ô.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.ManagementPuzzle;
                    so.staminaCost = 8f;
                    so.cooldownSeconds = 300f;
                    so.rewardCoins = 85;
                    break;

                case GameIds.RQ_13:
                    so.displayName = "Đá Penalty Nhà Thể Dục";
                    so.description = "Ngắm góc sút tự do và canh lực sút qua vùng phủ của thủ môn (5 lượt) tại Nhà Thể Dục KHTN.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 6f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 75;
                    so.rewardSanity = 14f;
                    break;

                case GameIds.RQ_14:
                    so.displayName = "Ném Bóng Rổ Nhà Thể Dục";
                    so.description = "Canh quỹ đạo và lực ném parabol để ghi điểm 2đ/3đ tại sân Bóng Rổ Nhà Thể Dục KHTN.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 6f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 75;
                    so.rewardSanity = 14f;
                    break;

                case GameIds.RQ_15:
                    so.displayName = "Thể Dục Aerobic (Audition)";
                    so.description = "Nhảy đồng diễn Aerobic cùng đội hình 15 sinh viên theo chuỗi mũi tên và nhịp Space chuẩn beat.";
                    so.mechanicGroup = RepeatableQuestMechanicGroup.TimingRhythm;
                    so.staminaCost = 6f;
                    so.cooldownSeconds = 240f;
                    so.rewardCoins = 80;
                    so.rewardSanity = 16f;
                    so.rewardStamina = 8f;
                    break;
            }
        }
    }
}
