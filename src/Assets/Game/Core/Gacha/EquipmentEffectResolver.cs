using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core.Survival;
using UnityEngine;

namespace HocKyDauTien.Game.Core.Gacha
{
    /// <summary>
    /// Equips Outfit / StudentCard / AITool and aggregates passive buffs for gameplay,
    /// plus clean readiness getters for Phase 4 (stealth zones) and Phase 5 (exam bosses).
    /// </summary>
    public static class EquipmentEffectResolver
    {
        public static bool TryEquip(string itemId, out string error)
        {
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot == null)
            {
                error = "Chưa có lượt chơi đang hoạt động.";
                return false;
            }
            var item = GachaCatalog.GetItem(itemId);
            if (item == null)
            {
                error = "Không tìm thấy vật phẩm.";
                return false;
            }
            if (!slot.HasOwnedItem(itemId))
            {
                error = "Bạn chưa sở hữu vật phẩm này.";
                return false;
            }

            switch (item.category)
            {
                case GachaItemCategory.Outfit:
                    slot.equippedOutfitId = itemId;
                    if (slot.profile != null)
                        slot.profile.outfitId = itemId;
                    OnOutfitEquipped?.Invoke(itemId);
                    break;
                case GachaItemCategory.StudentCard:
                    slot.equippedCardId = itemId;
                    break;
                case GachaItemCategory.AITool:
                    slot.equippedAiToolId = itemId;
                    break;
                default:
                    error = "Vật phẩm này không phải trang bị mặc.";
                    return false;
            }

            error = "";
            GameEventManager.RaiseSystemToast($"Đã trang bị: {item.displayName}", ToastSeverity.Positive);
            return true;
        }

        public static event System.Action<string> OnOutfitEquipped;

        /// <summary>
        /// Computes how many questions the currently equipped AI tool auto-solves
        /// for a homework / exam session:
        /// - AI Free (Claude Free): 1 question
        /// - AI Plus (Gemini Ultra): 1/2 of total questions (rounded up)
        /// - AI Ultra (Claude Ultra): all questions
        /// </summary>
        public static int GetAiAutoSolveCount(int totalQuestions, SaveSlotData slot = null)
        {
            if (totalQuestions <= 0) return 0;
            slot ??= GameSession.Instance?.CurrentSlot;
            if (slot == null || string.IsNullOrEmpty(slot.equippedAiToolId)) return 0;

            return slot.equippedAiToolId switch
            {
                GameIds.ITEM_AI_MAX => totalQuestions,
                GameIds.ITEM_AI_PRO => Mathf.CeilToInt(totalQuestions * 0.5f),
                GameIds.ITEM_AI_FREE => Mathf.Min(1, totalQuestions),
                _ => 0
            };
        }

        public static bool TryUseConsumable(string itemId, out string message)
        {
            var slot = GameSession.Instance?.CurrentSlot;
            if (slot == null)
            {
                message = "Chưa có lượt chơi đang hoạt động.";
                return false;
            }
            var item = GachaCatalog.GetItem(itemId);
            if (item == null || !item.isConsumable)
            {
                message = "Vật phẩm này không thể tiêu hao.";
                return false;
            }
            var entry = slot.ownedItems?.Find(i => i.itemId == itemId);
            if (entry == null || entry.quantity <= 0)
            {
                message = $"Bạn đã hết {item.displayName}.";
                return false;
            }
            entry.quantity--;
            message = $"Đã sử dụng {item.displayName} (còn {entry.quantity}).";
            GameEventManager.RaiseSystemToast(message, ToastSeverity.Positive);
            return true;
        }

        public static EquipmentBuffs GetCombinedBuffs(SaveSlotData slot = null)
        {
            slot ??= GameSession.Instance?.CurrentSlot;
            var total = new EquipmentBuffs();
            if (slot == null) return total;

            Accumulate(ref total, GachaCatalog.GetItem(slot.equippedOutfitId));
            Accumulate(ref total, GachaCatalog.GetItem(slot.equippedCardId));
            Accumulate(ref total, GachaCatalog.GetItem(slot.equippedAiToolId));

            total.questCooldownReduction = Mathf.Clamp(total.questCooldownReduction, 0f, 0.70f);
            total.sanityDrainReduction = Mathf.Clamp(total.sanityDrainReduction, 0f, 0.70f);
            total.visionDetectReduction = Mathf.Clamp(total.visionDetectReduction, 0f, 0.85f);
            return total;
        }

        static void Accumulate(ref EquipmentBuffs total, GachaItemDef item)
        {
            if (item == null) return;
            var b = item.buffs;
            total.walkSpeedBonus += b.walkSpeedBonus;
            total.maxStaminaBonus += b.maxStaminaBonus;
            total.questCooldownReduction += b.questCooldownReduction;
            total.sanityDrainReduction += b.sanityDrainReduction;
            total.visionDetectReduction += b.visionDetectReduction;
            if (b.aiSpeedMultiplier > total.aiSpeedMultiplier)
            {
                total.aiSpeedMultiplier = b.aiSpeedMultiplier;
                total.aiHallucinationChance = b.aiHallucinationChance;
            }
            total.autoMinimizeCheat |= b.autoMinimizeCheat;
            total.bypassSecurityCards |= b.bypassSecurityCards;
        }

        // Phase 4 & 5 readiness helpers
        public static bool HasBasementKey(SaveSlotData slot = null) =>
            (slot ?? GameSession.Instance?.CurrentSlot)?.HasOwnedItem(GameIds.ITEM_KEY_BASEMENT) ?? false;

        public static bool HasRooftopKey(SaveSlotData slot = null) =>
            (slot ?? GameSession.Instance?.CurrentSlot)?.HasOwnedItem(GameIds.ITEM_KEY_ROOFTOP) ?? false;

        public static bool HasFlashlight(SaveSlotData slot = null) =>
            (slot ?? GameSession.Instance?.CurrentSlot)?.HasOwnedItem(GameIds.ITEM_FLASHLIGHT) ?? false;

        public static bool HasCartonBox(SaveSlotData slot = null) =>
            (slot ?? GameSession.Instance?.CurrentSlot)?.HasOwnedItem(GameIds.ITEM_CARTON_BOX) ?? false;

        public static bool HasBluetoothEarpiece(SaveSlotData slot = null) =>
            (slot ?? GameSession.Instance?.CurrentSlot)?.HasOwnedItem(GameIds.ITEM_EARPIECE_BT) ?? false;

        public static int GetSmokeBombCount(SaveSlotData slot = null) =>
            (slot ?? GameSession.Instance?.CurrentSlot)?.GetItemQuantity(GameIds.ITEM_SMOKE_BOMB) ?? 0;
    }
}
