using System;
using System.Collections.Generic;
using System.IO;
using HocKyDauTien.Game.Contracts;
using HocKyDauTien.Game.Core;
using HocKyDauTien.Game.Core.Gacha;
using HocKyDauTien.Game.Core.Survival;
using HocKyDauTien.Game.Save;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HocKyDauTien.Game.Editor.Verifiers
{
    /// <summary>
    /// Automated Play Mode verifier for Gacha (GĐ3), Starter Equipment, Giftcode, and Save v3 persistence.
    /// </summary>
    [InitializeOnLoad]
    public static class GachaVerifier
    {
        const string ActiveKey = "HKDT_GachaVerify_Active";
        const string BatchKey = "HKDT_GachaVerify_Batch";
        const string SaveRootKey = "HKDT_GachaVerify_SaveRoot";

        static int passed;
        static int failed;
        static readonly List<string> log = new List<string>();
        static int ticksWaited;

        static GachaVerifier() => EditorApplication.update += Tick;

        [MenuItem("Học Kỳ Đầu Tiên/Gacha/Verify Gacha & Giftcode (Play Mode)")]
        public static void RunFromMenu() => StartVerify(false);

        public static void Run() => StartVerify(true);

        static void StartVerify(bool exitBatch)
        {
            string tempSave = Path.Combine(Path.GetTempPath(), "HKDT_GachaVerify_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSave);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(BatchKey, exitBatch);
            SessionState.SetString(SaveRootKey, tempSave);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }

        static void Assert(bool cond, string msg)
        {
            if (cond) { passed++; log.Add("  [PASS] " + msg); }
            else { failed++; log.Add("  [FAIL] " + msg); }
        }

        static void Tick()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!EditorApplication.isPlaying) return;

            ticksWaited++;
            if (ticksWaited < 3) return;

            try { RunAllChecks(); }
            catch (Exception ex) { failed++; log.Add("  [FAIL] Unhandled exception: " + ex); }
            finally { Finish(); }
        }

        static void RunAllChecks()
        {
            passed = 0;
            failed = 0;
            log.Clear();

            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SaveSlotManager.SetCustomSaveRootForTesting(saveRoot);
            GameEventManager.ClearAllListeners();
            InputContextManager.ResetToExploration();

            // 1. Catalog integrity
            var cr7 = GachaCatalog.GetItem(GameIds.ITEM_OUTFIT_CR7);
            var m10 = GachaCatalog.GetItem(GameIds.ITEM_OUTFIT_M10);
            Assert(cr7 != null && cr7.rarity == GachaRarity.Legendary, "Ronaldo CR7 is registered as Legendary");
            Assert(m10 != null && m10.rarity == GachaRarity.Legendary, "Messi M10 is registered as Legendary");
            Assert(GachaCatalog.Banners.Count == 3, "Exactly 3 Gacha banners exist");

            // 2. Art files exist
            Assert(File.Exists("Assets/Game/Art/Gacha/gacha-vending-machine-32bit.png"), "Vending machine 32-bit sprite exists");
            Assert(File.Exists("Assets/Game/Art/Gacha/Icons/icon-outfit-cr7.png"), "Ronaldo CR7 icon exists");
            Assert(File.Exists("Assets/Game/Art/Gacha/Icons/icon-outfit-m10.png"), "Messi M10 icon exists");

            // 3. New save gets 1 default shirt + 1 default student card
            var slot1 = SaveSlotData.CreateNew(1, new PlayerProfile
            {
                playerName = "Test Gacha",
                outfitId = GameIds.OUTFIT_FIT_CNTT,
                hometown = HometownId.BinhDinh
            });
            GameSession.Instance.LoadSlot(slot1);
            slot1 = GameSession.Instance.CurrentSlot;
            PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(false);

            Assert(slot1.schemaVersion == 3, "New save uses schemaVersion 3");
            Assert(slot1.HasOwnedItem(GameIds.OUTFIT_FIT_CNTT), "New save owns starter shirt");
            Assert(slot1.equippedOutfitId == GameIds.OUTFIT_FIT_CNTT, "Starter shirt is auto-equipped");
            Assert(slot1.HasOwnedItem(GameIds.ITEM_CARD_PLASTIC), "New save owns default Plastic Student Card");
            Assert(slot1.equippedCardId == GameIds.ITEM_CARD_PLASTIC, "Default Plastic Student Card is auto-equipped");

            // 4. Insufficient coins blocked
            var failRoll = GachaService.RollOnce(GameIds.GACHA_BANNER_OUTFIT);
            Assert(!failRoll.success, "RollOnce fails cleanly when coins < 100");

            // 5. Giftcode redemption (case-insensitive + anti-replay)
            var redeem1 = GiftCodeService.Redeem("khtn-gacha-full-2026");
            Assert(redeem1.success, "Giftcode KHTN-GACHA-FULL-2026 redeems case-insensitively");
            Assert(slot1.coins >= 5000, "Giftcode grants at least 5000 Coins");
            Assert(slot1.HasOwnedItem(GameIds.ITEM_OUTFIT_CR7), "Giftcode grants Ronaldo CR7");
            Assert(slot1.HasOwnedItem(GameIds.ITEM_OUTFIT_M10), "Giftcode grants Messi M10");
            Assert(slot1.HasOwnedItem(GameIds.ITEM_CARD_GOLD), "Giftcode grants Gold VIP Card");
            Assert(slot1.HasOwnedItem(GameIds.ITEM_AI_MAX), "Giftcode grants AI Ultra (Max)");
            Assert(slot1.GetItemQuantity(GameIds.ITEM_SMOKE_BOMB) == 5, "Giftcode grants 5 Smoke Bombs");

            var redeemAgain = GiftCodeService.Redeem("KHTN-GACHA-FULL-2026");
            Assert(!redeemAgain.success, "Duplicate Giftcode redemption blocked on same save slot");

            // 6. Equip & passive buff resolution
            bool eqOk = EquipmentEffectResolver.TryEquip(GameIds.ITEM_OUTFIT_CR7, out _);
            Assert(eqOk && slot1.equippedOutfitId == GameIds.ITEM_OUTFIT_CR7, "Equipped Ronaldo CR7");
            EquipmentEffectResolver.TryEquip(GameIds.ITEM_CARD_GOLD, out _);
            EquipmentEffectResolver.TryEquip(GameIds.ITEM_AI_MAX, out _);
            var buffs = EquipmentEffectResolver.GetCombinedBuffs(slot1);
            Assert(buffs.walkSpeedBonus >= 0.25f, "Ronaldo CR7 walk speed bonus applied");
            Assert(buffs.bypassSecurityCards, "Gold VIP card security bypass active");
            Assert(buffs.autoMinimizeCheat && Mathf.Approximately(buffs.aiSpeedMultiplier, 3.5f), "AI Ultra buffs active");

            // 7. Rolling x10 refunds duplicates & consumes coins correctly
            int coinsBefore = slot1.coins;
            var roll10 = GachaService.RollTen(GameIds.GACHA_BANNER_OUTFIT, new System.Random(42));
            Assert(roll10.success && roll10.entries.Count == 10, "RollTen returns 10 entries");
            Assert(roll10.totalRefundCoins > 0, "Duplicate non-consumables refund Coins");
            Assert(slot1.coins == coinsBefore - 900 + roll10.totalRefundCoins, "Coin math exact after RollTen + refunds");

            // 8. Support banner stacks consumables
            int bombsBefore = slot1.GetItemQuantity(GameIds.ITEM_SMOKE_BOMB);
            var supportRoll = GachaService.RollTen(GameIds.GACHA_BANNER_SUPPORT, new System.Random(1));
            Assert(supportRoll.success, "Support banner RollTen succeeded");
            int bombsRolled = supportRoll.entries.FindAll(e => e.item.itemId == GameIds.ITEM_SMOKE_BOMB).Count;
            Assert(slot1.GetItemQuantity(GameIds.ITEM_SMOKE_BOMB) == bombsBefore + bombsRolled, "Smoke bombs stack cleanly");

            // 9. Pity reaches Legendary within 50 pulls
            var slot2 = SaveSlotData.CreateNew(2, new PlayerProfile { playerName = "Pity Test" });
            slot2.coins = 10000;
            GameSession.Instance.LoadSlot(slot2);
            slot2 = GameSession.Instance.CurrentSlot;
            PlayerStatsManager.EnsureInstance().SyncFromCurrentSlot(false);
            bool sawLegendary = false;
            var rng = new System.Random(99);
            for (int i = 0; i < 5; i++)
            {
                var r = GachaService.RollTen(GameIds.GACHA_BANNER_OUTFIT, rng);
                if (r.entries.Exists(e => e.item.rarity == GachaRarity.Legendary))
                    sawLegendary = true;
            }
            Assert(sawLegendary, "Guaranteed Legendary triggered within 50 pulls");
            Assert(!slot2.HasRedeemedGiftCode("KHTN-GACHA-FULL-2026"), "Save slot 2 has independent Giftcode state");

            // 10. Save & reload persistence
            SaveSlotManager.SaveSlot(slot1);
            var reloaded = SaveSlotManager.InspectSlot(1).data;
            Assert(reloaded != null && reloaded.schemaVersion == 3, "Reloaded slot1 is schema v3");
            Assert(reloaded.HasOwnedItem(GameIds.ITEM_OUTFIT_M10), "Reloaded slot1 keeps Messi M10");
            Assert(reloaded.HasRedeemedGiftCode("KHTN-GACHA-FULL-2026"), "Reloaded slot1 keeps redeemed giftcode");
            Assert(reloaded.equippedOutfitId == GameIds.ITEM_OUTFIT_CR7, "Reloaded slot1 keeps equipped Ronaldo CR7");

            // 11. AI auto-solve counts (Free=1, Plus=1/2, Ultra=All)
            slot1.equippedAiToolId = GameIds.ITEM_AI_FREE;
            Assert(EquipmentEffectResolver.GetAiAutoSolveCount(6, slot1) == 1, "AI Free auto-solves 1 question");
            slot1.equippedAiToolId = GameIds.ITEM_AI_PRO;
            Assert(EquipmentEffectResolver.GetAiAutoSolveCount(6, slot1) == 3, "AI Plus auto-solves half (3/6) questions");
            slot1.equippedAiToolId = GameIds.ITEM_AI_MAX;
            Assert(EquipmentEffectResolver.GetAiAutoSolveCount(6, slot1) == 6, "AI Ultra auto-solves all (6/6) questions");

            // 12. Consumable use & 4 legendary outfit folders
            GameSession.Instance.LoadSlot(slot1);
            slot1 = GameSession.Instance.CurrentSlot;
            int bombsNow = slot1.GetItemQuantity(GameIds.ITEM_SMOKE_BOMB);
            bool usedBomb = EquipmentEffectResolver.TryUseConsumable(GameIds.ITEM_SMOKE_BOMB, out _);
            Assert(usedBomb && slot1.GetItemQuantity(GameIds.ITEM_SMOKE_BOMB) == bombsNow - 1, "TryUseConsumable decrements Smoke Bomb");
            Assert(Directory.Exists("Assets/Game/Art/Character/Outfits/ITEM_OUTFIT_MU/light"), "MU spritesheet folder exists");
            Assert(Directory.Exists("Assets/Game/Art/Character/Outfits/ITEM_OUTFIT_T1/light"), "T1 spritesheet folder exists");
            Assert(Directory.Exists("Assets/Game/Art/Character/Outfits/ITEM_OUTFIT_CR7/light"), "CR7 spritesheet folder exists");
            Assert(Directory.Exists("Assets/Game/Art/Character/Outfits/ITEM_OUTFIT_M10/light"), "M10 spritesheet folder exists");

            // 13. Question bank: every course has >= 50 questions & 10-question session
            bool all50 = true;
            foreach (var c in HocKyDauTien.Game.Quests.CourseCatalog.AllCourses)
            {
                var bank = HocKyDauTien.Game.Quests.CourseQuestionBank.GetFullBank(c);
                if (bank == null || bank.Length < 50) all50 = false;
            }
            Assert(all50, "All 20 courses have at least 50 questions in CourseQuestionBank");
            var sample10 = HocKyDauTien.Game.Quests.CourseQuestionBank.PickSessionQuestions(
                HocKyDauTien.Game.Quests.CourseCatalog.AllCourses[0], 10, 7);
            Assert(sample10 != null && sample10.Length == 10, "Session picks exactly 10 questions");

            // 14. Wish Wheel lands on the won item's medallion (student card vs outfit)
            bool wheelLandsOnTarget = true;
            int[] wheelCounts = { 3, 6 };
            foreach (int count in wheelCounts)
            {
                for (int idx = 0; idx < count; idx++)
                {
                    for (int startZ = 0; startZ < 360; startZ += 37)
                    {
                        float delta = HocKyDauTien.Game.UI.Gacha.GachaOverlayUI.ComputeWheelSpinDelta(startZ, idx, count);
                        float finalZ = Mathf.Repeat(startZ - delta, 360f);
                        float expectedZ = Mathf.Repeat(idx * 360f / count, 360f);
                        if (delta < 720f || Mathf.Abs(Mathf.DeltaAngle(finalZ, expectedZ)) > 0.01f)
                            wheelLandsOnTarget = false;
                    }
                }
            }
            Assert(wheelLandsOnTarget, "Wish Wheel lands exactly on the won item's medallion for every slot");
        }

        static void Finish()
        {
            SessionState.SetBool(ActiveKey, false);
            bool exitBatch = SessionState.GetBool(BatchKey, false);
            string saveRoot = SessionState.GetString(SaveRootKey, "");
            SaveSlotManager.SetCustomSaveRootForTesting(null);

            Debug.Log($"[GachaVerifier] RESULT: {passed} passed, {failed} failed\n" + string.Join("\n", log));

            try
            {
                if (!string.IsNullOrEmpty(saveRoot) && Directory.Exists(saveRoot))
                    Directory.Delete(saveRoot, true);
            }
            catch { }

            EditorApplication.isPlaying = false;
            if (exitBatch)
                EditorApplication.Exit(failed == 0 ? 0 : 1);
        }
    }
}
