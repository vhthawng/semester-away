using System;
using System.Collections.Generic;
using UnityEngine;

namespace HocKyDauTien.Game.Contracts
{
    public enum GachaRarity
    {
        Common = 0,
        Rare = 1,
        Epic = 2,
        Legendary = 3
    }

    public enum GachaItemCategory
    {
        Outfit = 0,
        StudentCard = 1,
        AITool = 2,
        Key = 3,
        Consumable = 4,
        SupportGear = 5
    }

    [Serializable]
    public sealed class InventoryItemEntry
    {
        public string itemId = "";
        public int quantity = 1;
    }

    [Serializable]
    public sealed class BannerPityEntry
    {
        public string bannerId = "";
        public int totalPulls;
        public int pullsSinceRare;
        public int pullsSinceEpic;
        public int pullsSinceLegendary;
    }

    [Serializable]
    public struct EquipmentBuffs
    {
        public float walkSpeedBonus;
        public float maxStaminaBonus;
        public float questCooldownReduction;
        public float sanityDrainReduction;
        public float visionDetectReduction;
        public float aiSpeedMultiplier;
        public float aiHallucinationChance;
        public bool autoMinimizeCheat;
        public bool bypassSecurityCards;
    }

    [CreateAssetMenu(fileName = "GachaItem_", menuName = "Học Kỳ Đầu Tiên/Gacha/Gacha Item")]
    public sealed class GachaItemDataSO : ScriptableObject
    {
        public string itemId = "";
        public string displayName = "";
        public string bannerId = GameIds.GACHA_BANNER_OUTFIT;
        public GachaRarity rarity = GachaRarity.Common;
        public GachaItemCategory category = GachaItemCategory.Outfit;
        public bool isConsumable;
        public bool isStarterDefault;
        public int duplicateCoinRefund = 30;
        public string iconResourcePath = "";
        public Sprite icon;
        [TextArea(2, 4)] public string description = "";
        public EquipmentBuffs buffs;
    }

    [CreateAssetMenu(fileName = "GachaBanner_", menuName = "Học Kỳ Đầu Tiên/Gacha/Gacha Banner")]
    public sealed class GachaBannerDataSO : ScriptableObject
    {
        public string bannerId = "";
        public string displayName = "";
        [TextArea(1, 3)] public string description = "";
        public int singlePullCost = 100;
        public int tenPullCost = 900;
        public int rarePityThreshold = 10;
        public int legendaryPityThreshold = 50;
        public List<GachaItemDataSO> items = new List<GachaItemDataSO>();
    }

    [Serializable]
    public sealed class GiftCodeRewardItem
    {
        public string itemId = "";
        public int quantity = 1;
    }

    [Serializable]
    public sealed class GiftCodeDefinition
    {
        public string code = "";
        public string description = "";
        public int coinReward;
        public List<GiftCodeRewardItem> items = new List<GiftCodeRewardItem>();
    }

    public static class GachaRarityHelper
    {
        public static string DisplayName(GachaRarity rarity) => rarity switch
        {
            GachaRarity.Common => "Common",
            GachaRarity.Rare => "Rare",
            GachaRarity.Epic => "Epic",
            _ => "Legendary"
        };

        public static Color RarityColor(GachaRarity rarity) => rarity switch
        {
            GachaRarity.Common => new Color(0.88f, 0.87f, 0.84f, 1f),
            GachaRarity.Rare => new Color(0.28f, 0.62f, 0.96f, 1f),
            GachaRarity.Epic => new Color(0.68f, 0.36f, 0.92f, 1f),
            _ => new Color(0.98f, 0.76f, 0.20f, 1f)
        };

        public static int DefaultDuplicateRefund(GachaRarity rarity) => rarity switch
        {
            GachaRarity.Common => 30,
            GachaRarity.Rare => 60,
            GachaRarity.Epic => 150,
            _ => 400
        };
    }
}
