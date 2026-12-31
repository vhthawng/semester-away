using System;
using System.Collections.Generic;

namespace HocKyDauTien.Game.Contracts
{
    [Serializable]
    public sealed class NpcRelationshipEntry
    {
        public string npcId;
        public int level;
    }

    [Serializable]
    public sealed class QuestCooldownEntry
    {
        public string questId;
        public float remainingSeconds;
    }

    [Serializable]
    public sealed class CourseStudyEntry
    {
        public string courseId;
        public int lastStudiedDay;
    }

    [Serializable]
    public sealed class SaveSlotData
    {
        public const int MinSupportedSchemaVersion = 1;
        public const int CurrentSchemaVersion = 3;
        public const int MaxRelationshipLevel = 2;

        public const int DefaultStartingCoins = 0;
        public const float DefaultMaxStamina = 100f;
        public const float DefaultMaxSanity = 100f;
        public const int PassingKnowledgeThreshold = 300;
        public const float DayDurationSeconds = 720f;
        public const int FoodBoxResupplyIntervalDays = 15;
        public const int FoodBoxServingsPerDelivery = 5;
        public const int CourseRegistrationCooldownDays = 60;

        public int schemaVersion = CurrentSchemaVersion;
        public int slotIndex = 1;
        public string savedAtUtc = "";
        public PlayerProfile profile = new PlayerProfile();

        public int currentChapter = 1;
        public string currentAreaId = GameIds.AREA_01;
        public string safeSpawnId = "entrance";

        // Core survival stats & progression (Phase 1 & 2)
        public int coins = DefaultStartingCoins;
        public float stamina = DefaultMaxStamina;
        public float maxStamina = DefaultMaxStamina;
        public float sanity = DefaultMaxSanity;
        public float maxSanity = DefaultMaxSanity;
        public int knowledge;
        public int friendlyPoints;

        public int dayIndex = 1;
        public float dayElapsedSeconds;
        public bool hasStudentCard;
        public bool fastTravelDormUnlocked;
        public int bestBusRunMeters;
        public bool isReadyToGoHome;

        public int fridgeFoodServings;
        public int lastFoodBoxDeliveryDay = 1;
        public bool pendingFoodBoxOutside = true;
        public bool backpackStoredAtDesk;

        public int nextRainDay;
        public bool isRainingToday;

        public int nextCourseRegistrationDay = 1;
        public List<string> registeredCourseIds = new List<string>();
        public List<CourseStudyEntry> courseStudyHistory = new List<CourseStudyEntry>();

        public List<QuestCooldownEntry> questCooldowns = new List<QuestCooldownEntry>();

        public List<string> activeQuests = new List<string>();
        public List<string> completedQuests = new List<string>();
        public List<string> wonMinigames = new List<string>();
        public CarryingItemId carryingItem = CarryingItemId.None;

        public List<string> unlockedMemories = new List<string>();
        public List<string> seenMemories = new List<string>();

        public List<NpcRelationshipEntry> relationships = new List<NpcRelationshipEntry>
        {
            new NpcRelationshipEntry { npcId = GameIds.NPC_01, level = 0 },
            new NpcRelationshipEntry { npcId = GameIds.NPC_02, level = 0 }
        };
        public List<string> appliedRelationshipEvents = new List<string>();
        public List<string> storyFlags = new List<string>();

        public List<string> selectedEndingMemories = new List<string>();
        public bool endingConfirmed;
        public bool endingSeen;

        // Gacha, Equipment Inventory & Giftcodes (Phase 3 / Schema v3)
        public List<InventoryItemEntry> ownedItems = new List<InventoryItemEntry>();
        public string equippedOutfitId = "";
        public string equippedCardId = "";
        public string equippedAiToolId = "";
        public List<BannerPityEntry> gachaPityCounters = new List<BannerPityEntry>();
        public List<string> redeemedGiftCodes = new List<string>();

        // Final Exam Week (Unlocked at 300 Knowledge)
        public bool examScheduleUnlocked;
        public bool examStudiedAtDorm;
        public int examStageCompleted;
        public int lastExamAttemptDay;
        public int examFailCount;
        public int examDocCount;
        public bool examPortalChecked;
        public bool examPackingCompleted;

        // Night Minigame 1: Exam Paper Heist (Steal final exam -> 300 Knowledge + 20% exam speed buff; Caught -> 0 Knowledge & -50% Coins)
        public bool examHeistCompleted;
        public bool examHeistSpeedBuff;
        public int lastExamHeistAttemptDay;

        public bool IsFinalExamUnlocked => examScheduleUnlocked || knowledge >= PassingKnowledgeThreshold;
        public bool HasExamAttemptToday => lastExamAttemptDay != dayIndex;
        public int RemainingDocumentExams => Math.Max(0, 2 - Math.Min(2, examStageCompleted));

        public DayShiftId CurrentShift
        {
            get
            {
                float wrapped = dayElapsedSeconds % DayDurationSeconds;
                if (wrapped < 0f) wrapped += DayDurationSeconds;
                if (wrapped < 240f) return DayShiftId.Morning;
                if (wrapped < 480f) return DayShiftId.Afternoon;
                return DayShiftId.Night;
            }
        }

        public static SaveSlotData CreateNew(int slotIndex, PlayerProfile profile)
        {
            var data = new SaveSlotData
            {
                schemaVersion = CurrentSchemaVersion,
                slotIndex = slotIndex,
                savedAtUtc = DateTime.UtcNow.ToString("o"),
                profile = profile != null ? profile.Clone() : new PlayerProfile(),
                currentChapter = 1,
                currentAreaId = GameIds.AREA_01,
                safeSpawnId = "entrance",
                coins = DefaultStartingCoins,
                stamina = DefaultMaxStamina,
                maxStamina = DefaultMaxStamina,
                sanity = DefaultMaxSanity,
                maxSanity = DefaultMaxSanity,
                knowledge = 0,
                friendlyPoints = 0,
                dayIndex = 1,
                dayElapsedSeconds = 0f,
                fridgeFoodServings = 0,
                lastFoodBoxDeliveryDay = 1,
                pendingFoodBoxOutside = true,
                backpackStoredAtDesk = false,
                nextRainDay = 0,
                isRainingToday = false,
                nextCourseRegistrationDay = 1,
                registeredCourseIds = new List<string>(),
                courseStudyHistory = new List<CourseStudyEntry>()
            };
            data.EnsureStarterEquipment();
            return data;
        }

        public SaveSlotData Clone()
        {
            var copy = new SaveSlotData
            {
                schemaVersion = schemaVersion,
                slotIndex = slotIndex,
                savedAtUtc = savedAtUtc,
                profile = profile != null ? profile.Clone() : new PlayerProfile(),
                currentChapter = currentChapter,
                currentAreaId = currentAreaId,
                safeSpawnId = safeSpawnId,
                coins = coins,
                stamina = stamina,
                maxStamina = maxStamina,
                sanity = sanity,
                maxSanity = maxSanity,
                knowledge = knowledge,
                friendlyPoints = friendlyPoints,
                dayIndex = dayIndex,
                dayElapsedSeconds = dayElapsedSeconds,
                hasStudentCard = hasStudentCard,
                fastTravelDormUnlocked = fastTravelDormUnlocked,
                bestBusRunMeters = bestBusRunMeters,
                isReadyToGoHome = isReadyToGoHome,
                fridgeFoodServings = fridgeFoodServings,
                lastFoodBoxDeliveryDay = lastFoodBoxDeliveryDay,
                pendingFoodBoxOutside = pendingFoodBoxOutside,
                backpackStoredAtDesk = backpackStoredAtDesk,
                nextRainDay = nextRainDay,
                isRainingToday = isRainingToday,
                nextCourseRegistrationDay = nextCourseRegistrationDay,
                registeredCourseIds = registeredCourseIds != null ? new List<string>(registeredCourseIds) : new List<string>(),
                courseStudyHistory = new List<CourseStudyEntry>(),
                questCooldowns = new List<QuestCooldownEntry>(),
                activeQuests = new List<string>(activeQuests),
                completedQuests = new List<string>(completedQuests),
                wonMinigames = new List<string>(wonMinigames),
                carryingItem = carryingItem,
                unlockedMemories = new List<string>(unlockedMemories),
                seenMemories = new List<string>(seenMemories),
                relationships = new List<NpcRelationshipEntry>(),
                appliedRelationshipEvents = new List<string>(appliedRelationshipEvents),
                storyFlags = new List<string>(storyFlags),
                selectedEndingMemories = new List<string>(selectedEndingMemories),
                endingConfirmed = endingConfirmed,
                endingSeen = endingSeen,
                ownedItems = new List<InventoryItemEntry>(),
                equippedOutfitId = equippedOutfitId ?? "",
                equippedCardId = equippedCardId ?? "",
                equippedAiToolId = equippedAiToolId ?? "",
                gachaPityCounters = new List<BannerPityEntry>(),
                redeemedGiftCodes = redeemedGiftCodes != null ? new List<string>(redeemedGiftCodes) : new List<string>(),
                examScheduleUnlocked = examScheduleUnlocked,
                examStudiedAtDorm = examStudiedAtDorm,
                examStageCompleted = examStageCompleted,
                lastExamAttemptDay = lastExamAttemptDay,
                examFailCount = examFailCount,
                examDocCount = examDocCount,
                examPortalChecked = examPortalChecked,
                examPackingCompleted = examPackingCompleted,
                examHeistCompleted = examHeistCompleted,
                examHeistSpeedBuff = examHeistSpeedBuff,
                lastExamHeistAttemptDay = lastExamHeistAttemptDay
            };
            if (ownedItems != null)
            {
                foreach (var it in ownedItems)
                    copy.ownedItems.Add(new InventoryItemEntry { itemId = it.itemId, quantity = it.quantity });
            }
            if (gachaPityCounters != null)
            {
                foreach (var p in gachaPityCounters)
                {
                    copy.gachaPityCounters.Add(new BannerPityEntry
                    {
                        bannerId = p.bannerId,
                        totalPulls = p.totalPulls,
                        pullsSinceRare = p.pullsSinceRare,
                        pullsSinceEpic = p.pullsSinceEpic,
                        pullsSinceLegendary = p.pullsSinceLegendary
                    });
                }
            }
            if (questCooldowns != null)
            {
                foreach (var c in questCooldowns)
                    copy.questCooldowns.Add(new QuestCooldownEntry { questId = c.questId, remainingSeconds = c.remainingSeconds });
            }
            if (courseStudyHistory != null)
            {
                foreach (var cs in courseStudyHistory)
                    copy.courseStudyHistory.Add(new CourseStudyEntry { courseId = cs.courseId, lastStudiedDay = cs.lastStudiedDay });
            }
            if (relationships != null)
            {
                foreach (var r in relationships)
                    copy.relationships.Add(new NpcRelationshipEntry { npcId = r.npcId, level = r.level });
            }
            return copy;
        }

        public void MigrateToCurrentSchema()
        {
            if (schemaVersion < 2)
            {
                coins = DefaultStartingCoins;
                maxStamina = DefaultMaxStamina;
                stamina = DefaultMaxStamina;
                maxSanity = DefaultMaxSanity;
                sanity = DefaultMaxSanity;
                knowledge = 0;
                friendlyPoints = 0;
                dayIndex = 1;
                dayElapsedSeconds = 0f;
                hasStudentCard = false;
                fastTravelDormUnlocked = false;
                isReadyToGoHome = false;
            }

            if (questCooldowns == null) questCooldowns = new List<QuestCooldownEntry>();
            if (registeredCourseIds == null) registeredCourseIds = new List<string>();
            if (courseStudyHistory == null) courseStudyHistory = new List<CourseStudyEntry>();
            if (nextCourseRegistrationDay < 1) nextCourseRegistrationDay = 1;
            if (activeQuests == null) activeQuests = new List<string>();
            if (completedQuests == null) completedQuests = new List<string>();
            if (wonMinigames == null) wonMinigames = new List<string>();
            if (unlockedMemories == null) unlockedMemories = new List<string>();
            if (seenMemories == null) seenMemories = new List<string>();
            if (relationships == null) relationships = new List<NpcRelationshipEntry>();
            if (appliedRelationshipEvents == null) appliedRelationshipEvents = new List<string>();
            if (storyFlags == null) storyFlags = new List<string>();
            if (selectedEndingMemories == null) selectedEndingMemories = new List<string>();

            if (maxStamina <= 0f) maxStamina = DefaultMaxStamina;
            if (maxSanity <= 0f) maxSanity = DefaultMaxSanity;
            stamina = Math.Max(0f, Math.Min(maxStamina, stamina));
            sanity = Math.Max(0f, Math.Min(maxSanity, sanity));
            if (coins < 0) coins = 0;
            if (knowledge < 0) knowledge = 0;
            if (friendlyPoints < 0) friendlyPoints = 0;
            if (dayIndex < 1) dayIndex = 1;
            if (dayElapsedSeconds < 0f) dayElapsedSeconds = 0f;
            if (fridgeFoodServings < 0) fridgeFoodServings = 0;
            if (lastFoodBoxDeliveryDay < 1) lastFoodBoxDeliveryDay = 1;

            if (ownedItems == null) ownedItems = new List<InventoryItemEntry>();
            if (gachaPityCounters == null) gachaPityCounters = new List<BannerPityEntry>();
            if (redeemedGiftCodes == null) redeemedGiftCodes = new List<string>();
            EnsureStarterEquipment();

            schemaVersion = CurrentSchemaVersion;
        }

        public void EnsureStarterEquipment()
        {
            if (ownedItems == null) ownedItems = new List<InventoryItemEntry>();

            string starterOutfit = profile != null && !string.IsNullOrEmpty(profile.outfitId)
                ? profile.outfitId
                : GameIds.OUTFIT_KHTN;

            if (!HasOwnedItem(starterOutfit))
                AddOwnedItem(starterOutfit, 1);
            if (string.IsNullOrEmpty(equippedOutfitId))
                equippedOutfitId = starterOutfit;

            if (!HasOwnedItem(GameIds.ITEM_CARD_PLASTIC))
                AddOwnedItem(GameIds.ITEM_CARD_PLASTIC, 1);
            if (string.IsNullOrEmpty(equippedCardId))
                equippedCardId = GameIds.ITEM_CARD_PLASTIC;
        }

        public bool HasOwnedItem(string itemId) => GetItemQuantity(itemId) > 0;

        public int GetItemQuantity(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || ownedItems == null) return 0;
            var entry = ownedItems.Find(i => i.itemId == itemId);
            return entry != null ? Math.Max(0, entry.quantity) : 0;
        }

        public void AddOwnedItem(string itemId, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemId) || amount <= 0) return;
            if (ownedItems == null) ownedItems = new List<InventoryItemEntry>();
            var entry = ownedItems.Find(i => i.itemId == itemId);
            if (entry != null) entry.quantity += amount;
            else ownedItems.Add(new InventoryItemEntry { itemId = itemId, quantity = amount });
        }

        public BannerPityEntry GetOrCreatePity(string bannerId)
        {
            if (gachaPityCounters == null) gachaPityCounters = new List<BannerPityEntry>();
            var entry = gachaPityCounters.Find(p => p.bannerId == bannerId);
            if (entry == null)
            {
                entry = new BannerPityEntry { bannerId = bannerId };
                gachaPityCounters.Add(entry);
            }
            return entry;
        }

        public bool HasRedeemedGiftCode(string normalizedCode)
        {
            if (string.IsNullOrEmpty(normalizedCode) || redeemedGiftCodes == null) return false;
            return redeemedGiftCodes.Exists(c => string.Equals(c, normalizedCode, StringComparison.OrdinalIgnoreCase));
        }

        public float GetQuestCooldown(string questId)
        {
            if (string.IsNullOrEmpty(questId) || questCooldowns == null) return 0f;
            var entry = questCooldowns.Find(c => c.questId == questId);
            return entry != null && entry.remainingSeconds > 0f ? entry.remainingSeconds : 0f;
        }

        public void SetQuestCooldown(string questId, float remainingSeconds)
        {
            if (string.IsNullOrEmpty(questId)) return;
            if (questCooldowns == null) questCooldowns = new List<QuestCooldownEntry>();
            if (registeredCourseIds == null) registeredCourseIds = new List<string>();
            if (courseStudyHistory == null) courseStudyHistory = new List<CourseStudyEntry>();
            if (nextCourseRegistrationDay < 1) nextCourseRegistrationDay = 1;

            float clamped = Math.Max(0f, remainingSeconds);
            var entry = questCooldowns.Find(c => c.questId == questId);
            if (clamped <= 0f)
            {
                if (entry != null) questCooldowns.Remove(entry);
                return;
            }

            if (entry == null)
            {
                entry = new QuestCooldownEntry { questId = questId, remainingSeconds = clamped };
                questCooldowns.Add(entry);
            }
            else
            {
                entry.remainingSeconds = clamped;
            }
        }

        public bool TryUnlockMemory(string memoryId)
        {
            if (string.IsNullOrEmpty(memoryId) || unlockedMemories.Contains(memoryId)) return false;
            unlockedMemories.Add(memoryId);
            return true;
        }

        public bool TryApplyRelationshipEvent(string eventId, string npcId, int delta)
        {
            if (string.IsNullOrEmpty(eventId) || appliedRelationshipEvents.Contains(eventId)) return false;
            appliedRelationshipEvents.Add(eventId);
            var entry = relationships.Find(r => r.npcId == npcId);
            if (entry == null)
            {
                entry = new NpcRelationshipEntry { npcId = npcId, level = 0 };
                relationships.Add(entry);
            }
            entry.level = Math.Max(0, Math.Min(MaxRelationshipLevel, entry.level + delta));
            return true;
        }

        public int GetRelationshipLevel(string npcId)
        {
            var entry = relationships.Find(r => r.npcId == npcId);
            return entry != null ? entry.level : 0;
        }

        public bool CompleteQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return false;
            activeQuests.Remove(questId);
            if (completedQuests.Contains(questId)) return false;
            completedQuests.Add(questId);
            return true;
        }

        public bool CanRegisterCourses(int currentDay) => Math.Max(1, currentDay) >= Math.Max(1, nextCourseRegistrationDay);

        public bool CanStudyCourse(string courseId, int currentDay)
        {
            if (string.IsNullOrEmpty(courseId)) return false;
            if (courseStudyHistory == null) return true;
            var entry = courseStudyHistory.Find(c => c != null && c.courseId == courseId);
            return entry == null || Math.Max(1, currentDay) > entry.lastStudiedDay;
        }

        public bool HasAnyCourseReadyToStudy(int currentDay)
        {
            if (registeredCourseIds == null || registeredCourseIds.Count == 0) return true;
            for (int i = 0; i < registeredCourseIds.Count; i++)
            {
                if (CanStudyCourse(registeredCourseIds[i], currentDay))
                    return true;
            }
            return false;
        }

        public void MarkCourseStudied(string courseId, int currentDay)
        {
            if (string.IsNullOrEmpty(courseId)) return;
            if (courseStudyHistory == null) courseStudyHistory = new List<CourseStudyEntry>();
            int day = Math.Max(1, currentDay);
            var entry = courseStudyHistory.Find(c => c != null && c.courseId == courseId);
            if (entry == null)
                courseStudyHistory.Add(new CourseStudyEntry { courseId = courseId, lastStudiedDay = day });
            else
                entry.lastStudiedDay = Math.Max(entry.lastStudiedDay, day);
        }

        public void SaveRegisteredCourses(List<string> courseIds, int currentDay)
        {
            if (registeredCourseIds == null) registeredCourseIds = new List<string>();
            registeredCourseIds.Clear();
            if (courseIds != null)
            {
                for (int i = 0; i < courseIds.Count; i++)
                {
                    string id = courseIds[i];
                    if (!string.IsNullOrEmpty(id) && !registeredCourseIds.Contains(id))
                        registeredCourseIds.Add(id);
                }
            }
            if (courseStudyHistory == null) courseStudyHistory = new List<CourseStudyEntry>();
            courseStudyHistory.Clear();
            nextCourseRegistrationDay = Math.Max(1, currentDay) + CourseRegistrationCooldownDays;
        }
    }
}
