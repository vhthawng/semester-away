using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;

namespace HocKyDauTien.Game.Core.Gacha
{
    public sealed class GiftCodeRedeemResult
    {
        public bool success;
        public string message = "";
        public int coinsAdded;
        public int itemsGranted;
        public readonly List<string> grantedLabels = new List<string>();
    }

    /// <summary>
    /// Case-insensitive, per-save-slot idempotent Giftcode redemption service.
    /// </summary>
    public static class GiftCodeService
    {
        public static GiftCodeRedeemResult Redeem(string rawCode)
        {
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot == null)
                return Fail("Chưa có lượt chơi đang hoạt động.");

            if (string.IsNullOrWhiteSpace(rawCode))
                return Fail("Hãy nhập mã Giftcode.");

            string normalized = rawCode.Trim().ToUpperInvariant();
            var def = GachaCatalog.GetGiftCode(normalized);
            if (def == null)
                return Fail("Mã Giftcode không hợp lệ.");

            if (slot.HasRedeemedGiftCode(normalized))
                return Fail($"Mã {normalized} đã được sử dụng trên ô lưu này.");

            slot.EnsureStarterEquipment();
            slot.redeemedGiftCodes.Add(normalized);

            var result = new GiftCodeRedeemResult { success = true };
            var stats = PlayerStatsManager.EnsureInstance();

            if (def.coinReward > 0)
            {
                stats.AddCoins(def.coinReward, $"Giftcode {normalized}");
                result.coinsAdded += def.coinReward;
                result.grantedLabels.Add($"+{def.coinReward} Xu");
            }

            foreach (var reward in def.items)
            {
                var item = GachaCatalog.GetItem(reward.itemId);
                if (item == null || reward.quantity <= 0) continue;

                bool alreadyOwned = slot.HasOwnedItem(item.itemId);
                if (item.isConsumable || !alreadyOwned)
                {
                    slot.AddOwnedItem(item.itemId, reward.quantity);
                    result.itemsGranted += reward.quantity;
                    result.grantedLabels.Add(reward.quantity > 1
                        ? $"{item.displayName} x{reward.quantity}"
                        : item.displayName);
                }
                else if (item.duplicateCoinRefund > 0)
                {
                    stats.AddCoins(item.duplicateCoinRefund, $"Hoàn Xu trùng {item.displayName}");
                    result.coinsAdded += item.duplicateCoinRefund;
                    result.grantedLabels.Add($"{item.displayName} (đã có → +{item.duplicateCoinRefund} Xu)");
                }
            }

            result.message = $"Đổi thành công {normalized}! Nhận {result.coinsAdded} Xu & {result.itemsGranted} vật phẩm.";
            GameEventManager.RaiseSystemToast(result.message, ToastSeverity.Positive);
            return result;
        }

        static GiftCodeRedeemResult Fail(string msg) => new GiftCodeRedeemResult
        {
            success = false,
            message = msg
        };
    }
}
