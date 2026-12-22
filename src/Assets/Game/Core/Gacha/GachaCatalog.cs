using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Core.Gacha
{
    public sealed class GachaItemDef
    {
        public string itemId;
        public string displayName;
        public string bannerId;
        public GachaRarity rarity;
        public GachaItemCategory category;
        public bool isConsumable;
        public bool isStarterDefault;
        public int duplicateCoinRefund;
        public string artAssetPath;
        public string description;
        public EquipmentBuffs buffs;
    }

    public sealed class GachaBannerDef
    {
        public string bannerId;
        public string displayName;
        public string description;
        public int singlePullCost = 100;
        public int tenPullCost = 900;
        public int rarePityThreshold = 10;
        public int legendaryPityThreshold = 50;
        public readonly List<GachaItemDef> items = new List<GachaItemDef>();
    }

    /// <summary>
    /// Built-in runtime catalog mirroring the GĐ3 Gacha plan, including starter defaults
    /// (shirt + Plastic Student Card), Ronaldo CR7 & Messi M10 (Legendary), and Giftcodes.
    /// </summary>
    public static class GachaCatalog
    {
        public const float RateCommon = 0.60f;
        public const float RateRare = 0.25f;
        public const float RateEpic = 0.12f;
        public const float RateLegendary = 0.03f;

        static readonly Dictionary<string, GachaItemDef> itemsById = new Dictionary<string, GachaItemDef>(StringComparer.Ordinal);
        static readonly List<GachaBannerDef> banners = new List<GachaBannerDef>();
        static readonly Dictionary<string, GiftCodeDefinition> giftCodes = new Dictionary<string, GiftCodeDefinition>(StringComparer.OrdinalIgnoreCase);
        static bool initialized;

        public static IReadOnlyList<GachaBannerDef> Banners
        {
            get { EnsureInitialized(); return banners; }
        }

        public static IReadOnlyDictionary<string, GachaItemDef> Items
        {
            get { EnsureInitialized(); return itemsById; }
        }

        public static GachaItemDef GetItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            EnsureInitialized();
            return itemsById.TryGetValue(itemId, out var def) ? def : null;
        }

        public static GachaBannerDef GetBanner(string bannerId)
        {
            EnsureInitialized();
            return banners.Find(b => b.bannerId == bannerId);
        }

        public static GiftCodeDefinition GetGiftCode(string rawCode)
        {
            if (string.IsNullOrWhiteSpace(rawCode)) return null;
            EnsureInitialized();
            string key = rawCode.Trim().ToUpperInvariant();
            return giftCodes.TryGetValue(key, out var def) ? def : null;
        }

        static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            // --- Starter defaults (given automatically on new save, not pulled from Gacha) ---
            RegisterStarter(GameIds.OUTFIT_KHTN, "Áo Trường KHTN", GachaItemCategory.Outfit, GachaRarity.Common,
                "Đồng phục mặc định. +10% tốc độ đi bộ, -15% tầm chú ý bảo vệ.",
                new EquipmentBuffs { walkSpeedBonus = 0.10f, visionDetectReduction = 0.15f },
                "Assets/Game/Art/Gacha/Showcase/icon-outfit-khtn.png");
            RegisterStarter(GameIds.OUTFIT_KHTN_WHITE, "Áo Sơ Mi Trắng KHTN", GachaItemCategory.Outfit, GachaRarity.Common,
                "Trang phục khởi đầu. +10% tốc độ đi bộ, -10% hao Sanity.",
                new EquipmentBuffs { walkSpeedBonus = 0.10f, sanityDrainReduction = 0.10f },
                "Assets/Game/Art/Gacha/Showcase/icon-outfit-khtn-white.png");
            RegisterStarter(GameIds.OUTFIT_FIT_CNTT, "Áo Khoa CNTT", GachaItemCategory.Outfit, GachaRarity.Rare,
                "Trang phục khoa CNTT. +15% tốc độ giải đố logic, -10% hao Sanity.",
                new EquipmentBuffs { sanityDrainReduction = 0.10f },
                "Assets/Game/Art/Gacha/Showcase/icon-outfit-fit-cntt.png");
            RegisterStarter(GameIds.OUTFIT_RED_POLO, "Áo Polo Đỏ", GachaItemCategory.Outfit, GachaRarity.Common,
                "Trang phục khởi đầu. +10% tốc độ đi bộ.",
                new EquipmentBuffs { walkSpeedBonus = 0.10f },
                "Assets/Game/Art/Gacha/Showcase/icon-outfit-red-polo.png");
            RegisterStarter(GameIds.OUTFIT_BIO_POLO, "Áo Khoa Sinh Học", GachaItemCategory.Outfit, GachaRarity.Common,
                "Trang phục khởi đầu. -10% hao Sanity.",
                new EquipmentBuffs { sanityDrainReduction = 0.10f },
                "Assets/Game/Art/Gacha/Showcase/icon-outfit-bio-polo.png");
            RegisterStarter(GameIds.OUTFIT_JACKET, "Áo Khoác Xanh", GachaItemCategory.Outfit, GachaRarity.Common,
                "Trang phục khởi đầu. +5 Max Thể lực.",
                new EquipmentBuffs { maxStaminaBonus = 5f },
                "Assets/Game/Art/Gacha/Showcase/icon-outfit-blue-jacket.png");
            RegisterStarter(GameIds.ITEM_CARD_PLASTIC, "Thẻ Sinh Viên Nhựa", GachaItemCategory.StudentCard, GachaRarity.Common,
                "Thẻ sinh viên mặc định nhận khi nhập học.",
                new EquipmentBuffs(),
                "Assets/Game/Art/Gacha/Showcase/icon-card-plastic.png");

            // --- Banner 1: Trang phục & Thẻ Sinh Viên ---
            var bOutfit = new GachaBannerDef
            {
                bannerId = GameIds.GACHA_BANNER_OUTFIT,
                displayName = "Trang Phục & Thẻ SV",
                description = "Trang phục và thẻ sinh viên nâng cấp chỉ số nhân vật."
            };
            AddBannerItem(bOutfit, GameIds.ITEM_OUTFIT_MU, "Áo Bóng Đá MU — Quỷ Đỏ", GachaRarity.Epic, GachaItemCategory.Outfit,
                "Assets/Game/Art/Gacha/Icons/icon-outfit-mu.png",
                "+30% Max Thể lực & tốc độ chạy. Nội tại: Tinh Thần Bất Khuất khi Stamina < 20%.",
                new EquipmentBuffs { maxStaminaBonus = 30f, walkSpeedBonus = 0.20f });
            AddBannerItem(bOutfit, GameIds.ITEM_OUTFIT_T1, "Áo Đấu T1 Tuyển Thủ Esport", GachaRarity.Legendary, GachaItemCategory.Outfit,
                "Assets/Game/Art/Gacha/Icons/icon-outfit-t1.png",
                "Giảm 30% tốc độ thanh trượt QTE/Timing, x2 tốc độ gõ code thi thực hành.",
                new EquipmentBuffs { walkSpeedBonus = 0.15f, questCooldownReduction = 0.15f });
            AddBannerItem(bOutfit, GameIds.ITEM_OUTFIT_CR7, "Áo Ronaldo CR7 (Ricons)", GachaRarity.Legendary, GachaItemCategory.Outfit,
                "Assets/Game/Art/Gacha/Icons/icon-outfit-cr7.png",
                "Huyền thoại số 7: +25% tốc độ di chuyển, +35 Max Thể lực, giảm 15% hao Sanity.",
                new EquipmentBuffs { walkSpeedBonus = 0.25f, maxStaminaBonus = 35f, sanityDrainReduction = 0.15f });
            AddBannerItem(bOutfit, GameIds.ITEM_OUTFIT_M10, "Áo Messi M10 (Raucons)", GachaRarity.Legendary, GachaItemCategory.Outfit,
                "Assets/Game/Art/Gacha/Icons/icon-outfit-m10.png",
                "Huyền thoại số 10: +20% tốc độ di chuyển, -20% cooldown nhiệm vụ, -25% hao Sanity.",
                new EquipmentBuffs { walkSpeedBonus = 0.20f, questCooldownReduction = 0.20f, sanityDrainReduction = 0.25f });
            AddBannerItem(bOutfit, GameIds.ITEM_CARD_SILVER, "Thẻ Sinh Viên Bạc", GachaRarity.Rare, GachaItemCategory.StudentCard,
                "Assets/Game/Art/Gacha/Icons/icon-card-silver.png",
                "Giảm 15% cooldown nhiệm vụ kiếm Xu nhóm A & B. Mở khu tự học tầng 2.",
                new EquipmentBuffs { questCooldownReduction = 0.15f });
            AddBannerItem(bOutfit, GameIds.ITEM_CARD_GOLD, "Thẻ Sinh Viên Vàng VIP", GachaRarity.Legendary, GachaItemCategory.StudentCard,
                "Assets/Game/Art/Gacha/Icons/icon-card-gold.png",
                "Giảm 25% cooldown toàn bộ 12 nhiệm vụ. Qua cổng quét thẻ không báo động.",
                new EquipmentBuffs { questCooldownReduction = 0.25f, bypassSecurityCards = true });
            banners.Add(bOutfit);

            // --- Banner 2: Công cụ AI ---
            var bAi = new GachaBannerDef
            {
                bannerId = GameIds.GACHA_BANNER_AI,
                displayName = "Công Cụ AI",
                description = "Trợ lý AI tự động giải bài tập và hỗ trợ thi cuối kỳ."
            };
            AddBannerItem(bAi, GameIds.ITEM_AI_FREE, "Claude (AI Free)", GachaRarity.Common, GachaItemCategory.AITool,
                "Assets/Game/Art/Gacha/Icons/icon-ai-free.png",
                "Mỗi lần làm bài tập/thi: tự động giải 1 câu (có 20% rủi ro ảo giác).",
                new EquipmentBuffs { aiSpeedMultiplier = 1.0f, aiHallucinationChance = 0.20f });
            AddBannerItem(bAi, GameIds.ITEM_AI_PRO, "Gemini Ultra (AI Plus)", GachaRarity.Epic, GachaItemCategory.AITool,
                "Assets/Game/Art/Gacha/Icons/icon-ai-pro.png",
                "Mỗi lần làm bài tập/thi: tự động giải 1/2 số câu. Dark Mode -40% bị phát hiện.",
                new EquipmentBuffs { aiSpeedMultiplier = 2.0f, visionDetectReduction = 0.40f });
            AddBannerItem(bAi, GameIds.ITEM_AI_MAX, "Claude Ultra (AI Ultra)", GachaRarity.Legendary, GachaItemCategory.AITool,
                "Assets/Game/Art/Gacha/Icons/icon-ai-max.png",
                "Mỗi lần làm bài tập/thi: tự động giải TOÀN BỘ câu hỏi, chính xác 100% + Auto-Minimize.",
                new EquipmentBuffs { aiSpeedMultiplier = 3.5f, aiHallucinationChance = 0f, autoMinimizeCheat = true, visionDetectReduction = 0.50f });
            banners.Add(bAi);

            // --- Banner 3: Vật phẩm hỗ trợ & Chìa khóa khu vực cấm ---
            var bSupport = new GachaBannerDef
            {
                bannerId = GameIds.GACHA_BANNER_SUPPORT,
                displayName = "Hỗ Trợ & Chìa Khóa",
                description = "Vật phẩm hỗ trợ lén lút và chìa khóa mở khu vực cấm."
            };
            AddBannerItem(bSupport, GameIds.ITEM_SMOKE_BOMB, "Bom Khói Tự Chế", GachaRarity.Common, GachaItemCategory.Consumable,
                "Assets/Game/Art/Gacha/Icons/icon-smoke-bomb.png",
                "Tiêu hao: Tạo khói mù 6 giây, khóa hoàn toàn Vision Cone của bảo vệ.",
                new EquipmentBuffs(), isConsumable: true);
            AddBannerItem(bSupport, GameIds.ITEM_FLASHLIGHT, "Đèn Pin Siêu Sáng", GachaRarity.Rare, GachaItemCategory.SupportGear,
                "Assets/Game/Art/Gacha/Icons/icon-flashlight.png",
                "Tăng gấp 3 tầm nhìn trong bản đồ tối của Khu Ký Túc Xá Cũ.",
                new EquipmentBuffs());
            AddBannerItem(bSupport, GameIds.ITEM_CARTON_BOX, "Hộp Carton Ngụy Trang", GachaRarity.Rare, GachaItemCategory.SupportGear,
                "Assets/Game/Art/Gacha/Icons/icon-carton-box.png",
                "Chui vào hộp ngồi bất động (Space) để qua mặt tuần tra.",
                new EquipmentBuffs { visionDetectReduction = 0.35f });
            AddBannerItem(bSupport, GameIds.ITEM_KEY_BASEMENT, "Thẻ Từ Hội Kín", GachaRarity.Epic, GachaItemCategory.Key,
                "Assets/Game/Art/Gacha/Icons/icon-key-basement.png",
                "Mở cửa sắt dẫn xuống Tầng hầm Thư viện.",
                new EquipmentBuffs());
            AddBannerItem(bSupport, GameIds.ITEM_KEY_ROOFTOP, "Chìa Khóa Vạn Năng Tầng Thượng", GachaRarity.Epic, GachaItemCategory.Key,
                "Assets/Game/Art/Gacha/Icons/icon-key-rooftop.png",
                "Mở cửa thoát hiểm lên Phòng Server & Kho Đề Thi.",
                new EquipmentBuffs());
            AddBannerItem(bSupport, GameIds.ITEM_EARPIECE_BT, "Tai Nghe Bluetooth Siêu Nhỏ", GachaRarity.Legendary, GachaItemCategory.SupportGear,
                "Assets/Game/Art/Gacha/Icons/icon-earpiece-bt.png",
                "Nhận tín hiệu lời giải từ AI/bạn bè trong phòng thi vấn đáp không gây tiếng động.",
                new EquipmentBuffs());
            banners.Add(bSupport);

            // --- Giftcodes ---
            RegisterGiftCode(new GiftCodeDefinition
            {
                code = "KHTN-GACHA-FULL-2026",
                description = "Gói quà đầy đủ tất cả các loại vật phẩm Gacha + 5000 Xu.",
                coinReward = 5000,
                items = new List<GiftCodeRewardItem>
                {
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_OUTFIT_MU, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_OUTFIT_T1, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_OUTFIT_CR7, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_OUTFIT_M10, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_CARD_SILVER, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_CARD_GOLD, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_AI_FREE, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_AI_PRO, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_AI_MAX, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_KEY_BASEMENT, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_KEY_ROOFTOP, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_FLASHLIGHT, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_SMOKE_BOMB, quantity = 5 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_CARTON_BOX, quantity = 1 },
                    new GiftCodeRewardItem { itemId = GameIds.ITEM_EARPIECE_BT, quantity = 1 }
                }
            });
        }

        static void RegisterStarter(string id, string name, GachaItemCategory category, GachaRarity rarity,
            string desc, EquipmentBuffs buffs, string artPath = "")
        {
            itemsById[id] = new GachaItemDef
            {
                itemId = id,
                displayName = name,
                bannerId = "",
                rarity = rarity,
                category = category,
                isStarterDefault = true,
                duplicateCoinRefund = 0,
                artAssetPath = artPath,
                description = desc,
                buffs = buffs
            };
        }

        static void AddBannerItem(GachaBannerDef banner, string id, string name, GachaRarity rarity,
            GachaItemCategory category, string artPath, string desc, EquipmentBuffs buffs, bool isConsumable = false)
        {
            var def = new GachaItemDef
            {
                itemId = id,
                displayName = name,
                bannerId = banner.bannerId,
                rarity = rarity,
                category = category,
                isConsumable = isConsumable,
                duplicateCoinRefund = GachaRarityHelper.DefaultDuplicateRefund(rarity),
                artAssetPath = artPath,
                description = desc,
                buffs = buffs
            };
            banner.items.Add(def);
            itemsById[id] = def;
        }

        static void RegisterGiftCode(GiftCodeDefinition def)
        {
            if (def == null || string.IsNullOrWhiteSpace(def.code)) return;
            string key = def.code.Trim().ToUpperInvariant();
            def.code = key;
            giftCodes[key] = def;
        }
    }
}
