using System.Collections.Generic;
using HocKyDauTien.Game.Contracts;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// UI-only metadata for the phone "Việc làm thêm" app: where each repeatable quest is played
    /// (location label + owning scene). Rewards, cooldown and how-to text stay in RepeatableQuestDataSO.
    /// </summary>
    public static class RepeatableQuestGuideTable
    {
        public readonly struct Entry
        {
            public readonly string questId;
            public readonly string locationName;
            public readonly string sceneName;

            public Entry(string id, string location, string scene)
            {
                questId = id;
                locationName = location;
                sceneName = scene;
            }

            public bool IsCampus => sceneName == GameIds.SCENE_CAMPUS;
            public string AreaLabel => IsCampus ? "Trường" : "Khu trọ";
        }

        static readonly Entry[] Entries =
        {
            new Entry(GameIds.RQ_01, "Thư viện KHTN", GameIds.SCENE_CAMPUS),
            new Entry(GameIds.RQ_02, "Hồ trung tâm", GameIds.SCENE_CAMPUS),
            new Entry(GameIds.RQ_03, "Giảng đường Tòa B", GameIds.SCENE_CAMPUS),
            new Entry(GameIds.RQ_04, "Thư viện KHTN", GameIds.SCENE_CAMPUS),
            new Entry(GameIds.RQ_05, "Hành lang Tòa B–C", GameIds.SCENE_CAMPUS),
            new Entry(GameIds.RQ_06, "Căn-tin KHTN", GameIds.SCENE_CAMPUS),
            new Entry(GameIds.RQ_07, "Trạm VinBus 08", GameIds.SCENE_DORM_STREET),
            new Entry(GameIds.RQ_08, "Ban công phòng P.204", GameIds.SCENE_DORM_STREET),
            new Entry(GameIds.RQ_09, "Sân Vườn Điều", GameIds.SCENE_CAMPUS),
            new Entry(GameIds.RQ_10, "Quán trà đá vỉa hè", GameIds.SCENE_DORM_STREET),
            new Entry(GameIds.RQ_11, "Góc pha chế phòng P.204", GameIds.SCENE_DORM_STREET),
            new Entry(GameIds.RQ_12, "Bãi giữ xe KHTN", GameIds.SCENE_CAMPUS),
        };

        static readonly List<string> OrderedIds = BuildOrderedIds();

        public static IReadOnlyList<string> QuestIds => OrderedIds;
        public static int Count => Entries.Length;

        public static bool TryGet(string questId, out Entry entry)
        {
            for (int i = 0; i < Entries.Length; i++)
            {
                if (Entries[i].questId == questId)
                {
                    entry = Entries[i];
                    return true;
                }
            }
            entry = default;
            return false;
        }

        static List<string> BuildOrderedIds()
        {
            var list = new List<string>(Entries.Length);
            for (int i = 0; i < Entries.Length; i++) list.Add(Entries[i].questId);
            return list;
        }
    }
}
