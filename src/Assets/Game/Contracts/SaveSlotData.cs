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
    public sealed class SaveSlotData
    {
        public const int CurrentSchemaVersion = 1;
        public const int MaxRelationshipLevel = 2;

        public int schemaVersion = CurrentSchemaVersion;
        public int slotIndex = 1;
        public string savedAtUtc = "";
        public PlayerProfile profile = new PlayerProfile();

        public int currentChapter = 1;
        public string currentAreaId = GameIds.AREA_01;
        public string safeSpawnId = "entrance";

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
                safeSpawnId = "entrance"
            };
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
                endingSeen = endingSeen
            };
            foreach (var r in relationships)
                copy.relationships.Add(new NpcRelationshipEntry { npcId = r.npcId, level = r.level });
            return copy;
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
    }
}
