using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using UnityEngine;

namespace HocKyDauTien.Game.Core.Gacha
{
    public sealed class GachaRollEntry
    {
        public GachaItemDef item;
        public bool isNew;
        public int duplicateRefundCoins;
    }

    public sealed class GachaRollResult
    {
        public bool success;
        public string errorMessage = "";
        public int coinsSpent;
        public int totalRefundCoins;
        public readonly List<GachaRollEntry> entries = new List<GachaRollEntry>();
    }

    /// <summary>
    /// Handles weighted Gacha rolling (60/25/12/3), per-banner pity (10 Rare+, 50 Legendary),
    /// duplicate coin refunds for non-consumables, and stacking for consumables.
    /// </summary>
    public static class GachaService
    {
        public static GachaRollResult RollOnce(string bannerId, System.Random rng = null)
        {
            var banner = GachaCatalog.GetBanner(bannerId);
            if (banner == null)
                return Fail("Không tìm thấy Banner.");
            return ExecuteRolls(banner, 1, banner.singlePullCost, rng);
        }

        public static GachaRollResult RollTen(string bannerId, System.Random rng = null)
        {
            var banner = GachaCatalog.GetBanner(bannerId);
            if (banner == null)
                return Fail("Không tìm thấy Banner.");
            return ExecuteRolls(banner, 10, banner.tenPullCost, rng);
        }

        static GachaRollResult ExecuteRolls(GachaBannerDef banner, int count, int cost, System.Random rng)
        {
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot == null)
                return Fail("Chưa có lượt chơi đang hoạt động.");

            var stats = PlayerStatsManager.EnsureInstance();
            if (!stats.TrySpendCoins(cost, $"Gacha {banner.displayName} x{count}", out string failReason))
                return Fail(failReason);

            slot.EnsureStarterEquipment();
            rng ??= new System.Random();

            var result = new GachaRollResult
            {
                success = true,
                coinsSpent = cost
            };

            var pity = slot.GetOrCreatePity(banner.bannerId);

            for (int i = 0; i < count; i++)
            {
                pity.totalPulls++;
                pity.pullsSinceRare++;
                pity.pullsSinceEpic++;
                pity.pullsSinceLegendary++;

                var rarity = PickRarityWithPity(banner, pity, rng);
                var item = PickItemForRarity(banner, rarity, rng);

                if (item.rarity == GachaRarity.Legendary)
                {
                    pity.pullsSinceLegendary = 0;
                    pity.pullsSinceEpic = 0;
                    pity.pullsSinceRare = 0;
                }
                else if (item.rarity == GachaRarity.Epic)
                {
                    pity.pullsSinceEpic = 0;
                    pity.pullsSinceRare = 0;
                }
                else if (item.rarity == GachaRarity.Rare)
                {
                    pity.pullsSinceRare = 0;
                }

                bool alreadyOwned = slot.HasOwnedItem(item.itemId);
                int refund = 0;
                if (item.isConsumable || !alreadyOwned)
                {
                    slot.AddOwnedItem(item.itemId, 1);
                }
                else
                {
                    refund = item.duplicateCoinRefund;
                    if (refund > 0)
                    {
                        stats.AddCoins(refund, $"Hoàn Xu trùng {item.displayName}");
                        result.totalRefundCoins += refund;
                    }
                }

                result.entries.Add(new GachaRollEntry
                {
                    item = item,
                    isNew = !alreadyOwned,
                    duplicateRefundCoins = refund
                });
            }

            GameEventManager.RaiseSystemToast(
                count == 1
                    ? $"Nhận được: {result.entries[0].item.displayName} ({GachaRarityHelper.DisplayName(result.entries[0].item.rarity)})"
                    : $"Đã quay x{count} ({banner.displayName})!",
                ToastSeverity.Positive);

            return result;
        }

        static GachaRarity PickRarityWithPity(GachaBannerDef banner, BannerPityEntry pity, System.Random rng)
        {
            if (pity.pullsSinceLegendary >= banner.legendaryPityThreshold && HasRarity(banner, GachaRarity.Legendary))
                return GachaRarity.Legendary;

            bool forceRarePlus = pity.pullsSinceRare >= banner.rarePityThreshold;
            double roll = rng.NextDouble();

            GachaRarity picked;
            if (roll < GachaCatalog.RateLegendary) picked = GachaRarity.Legendary;
            else if (roll < GachaCatalog.RateLegendary + GachaCatalog.RateEpic) picked = GachaRarity.Epic;
            else if (roll < GachaCatalog.RateLegendary + GachaCatalog.RateEpic + GachaCatalog.RateRare) picked = GachaRarity.Rare;
            else picked = GachaRarity.Common;

            if (forceRarePlus && picked == GachaRarity.Common)
                picked = GachaRarity.Rare;

            return ResolveAvailableRarity(banner, picked);
        }

        static bool HasRarity(GachaBannerDef banner, GachaRarity rarity) =>
            banner.items.Exists(i => i.rarity == rarity);

        static GachaRarity ResolveAvailableRarity(GachaBannerDef banner, GachaRarity desired)
        {
            if (HasRarity(banner, desired)) return desired;
            // Fallback upward first, then downward so banners missing a tier stay valid
            for (int r = (int)desired + 1; r <= (int)GachaRarity.Legendary; r++)
                if (HasRarity(banner, (GachaRarity)r)) return (GachaRarity)r;
            for (int r = (int)desired - 1; r >= (int)GachaRarity.Common; r--)
                if (HasRarity(banner, (GachaRarity)r)) return (GachaRarity)r;
            return GachaRarity.Common;
        }

        static GachaItemDef PickItemForRarity(GachaBannerDef banner, GachaRarity rarity, System.Random rng)
        {
            var pool = banner.items.FindAll(i => i.rarity == rarity);
            if (pool.Count == 0) pool = banner.items;
            return pool[rng.Next(pool.Count)];
        }

        static GachaRollResult Fail(string message) => new GachaRollResult
        {
            success = false,
            errorMessage = message
        };
    }
}
