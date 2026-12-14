using System;
using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;
using UnityEngine;

namespace HocKyDauTien.Game.Journal
{
    [Serializable]
    public sealed class MemoryDefinition
    {
        public string memoryId;
        public string title;
        public MemoryCategory category;
        public bool isSemesterMemory = true;
        public string lockedHint;
        [TextArea(2, 5)] public string reflectionText;
        public Sprite illustration;

        public string CategoryDisplayName => category switch
        {
            MemoryCategory.Study => "Học tập",
            MemoryCategory.Friends => "Bạn bè",
            MemoryCategory.Food => "Ăn uống",
            MemoryCategory.Exploration => "Khám phá",
            _ => "Kỷ niệm"
        };
    }

    [Serializable]
    public sealed class NpcProfileDefinition
    {
        public string npcId;
        public string displayName;
        public string roleTitle;
        public Sprite portrait;
        public string level0Desc;
        public string level1Desc;
        public string level2Desc;

        public string GetLevelLabel(int level) => level switch
        {
            <= 0 => "Mới quen",
            1 => "Quen biết",
            _ => "Thân"
        };

        public string GetLevelDescription(int level) => level switch
        {
            <= 0 => level0Desc,
            1 => level1Desc,
            _ => level2Desc
        };
    }

    /// <summary>
    /// Data-driven catalog of the 9 P0 memories (MEM-01..09) and 2 main NPCs (NPC-01 Vy, NPC-02 Tuan).
    /// </summary>
    public sealed class MemoryCatalog : ScriptableObject
    {
        public List<MemoryDefinition> memories = new List<MemoryDefinition>();
        public List<NpcProfileDefinition> npcs = new List<NpcProfileDefinition>();

        [Header("Family & Faculty Portraits")]
        public Sprite momPortrait;
        public Sprite lecturerPortrait;

        public MemoryDefinition FindMemory(string memoryId)
        {
            if (string.IsNullOrEmpty(memoryId)) return null;
            return memories.Find(m => m.memoryId == memoryId);
        }

        public NpcProfileDefinition FindNpc(string npcId)
        {
            if (string.IsNullOrEmpty(npcId)) return null;
            return npcs.Find(n => n.npcId == npcId);
        }
    }
}
