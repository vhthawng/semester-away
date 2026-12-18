using HocKyDauTien.Game.Chapter1;
using HocKyDauTien.Game.DormStreet;
using UnityEngine;

namespace HocKyDauTien.Game.Quests
{
    /// <summary>
    /// Điểm đến của bước dẫn chuyện hiện tại, cho mũi tên và dấu chỉ đường. Khi điểm đến ở khu khác
    /// (trong tòa nhà, trong phòng), trả về cổng/cầu thang/cửa đầu tiên cần đi qua.
    /// Chỉ tồn tại trong phiên chơi, không lưu vào ô lưu.
    /// </summary>
    public static class StoryWaypoint
    {
        const float RefreshSeconds = 0.25f;
        const int ZoneCount = 6;
        const int ZoneFloor2 = 2;
        const int ZoneB204 = 4;

        static Vector3? destination;
        static Vector3 cached;
        static int cachedZone = -1;
        static float cachedAt;

        public static bool HasTarget => destination.HasValue;

        public static void Set(Vector3 worldPos)
        {
            if (destination == worldPos) return;
            destination = worldPos;
            cachedZone = -1;
        }

        public static void Clear()
        {
            destination = null;
            cachedZone = -1;
        }

        /// <summary>Where to head from <paramref name="from"/>. Only valid while <see cref="HasTarget"/>.</summary>
        public static Vector3 Resolve(Vector3 from)
        {
            if (!destination.HasValue) return from;
            int zone = ZoneOf(from);
            if (zone == cachedZone && Time.unscaledTime - cachedAt < RefreshSeconds) return cached;

            var door = NextDoor(from, destination.Value);
            cached = door != null ? door.position : destination.Value;
            cachedZone = zone;
            cachedAt = Time.unscaledTime;
            return cached;
        }

        // Matches the x-offsets Chapter1SceneBuilder lays the Tòa B / Tòa F interiors out at.
        static int ZoneOf(Vector3 p)
        {
            if (p.x <= QuestGuidance.InteriorMinX) return 0;
            if (p.x < 140f) return 1;
            if (p.x < 180f) return ZoneFloor2;
            if (p.x < 220f) return 3;
            if (p.x < 270f) return ZoneB204;
            return 5;
        }

        /// <summary>First portal, stairs or door on the way to <paramref name="to"/>, or null when none is needed.</summary>
        public static Transform NextDoor(Vector3 from, Vector3 to)
        {
            var portals = Object.FindObjectsByType<AreaPortalInteractable>(FindObjectsSortMode.None);
            if (portals.Length == 0) return NextDormDoor(from, to);

            int start = ZoneOf(from);
            int goal = ZoneOf(to);
            if (start == goal) return null;

            // Breadth-first over zones; firstDoor[z] is the door to take from the start zone to reach z.
            var firstDoor = new Transform[ZoneCount];
            var queue = new System.Collections.Generic.Queue<int>();
            queue.Enqueue(start);
            var doors = Object.FindObjectsByType<ClassroomDoorInteractable>(FindObjectsSortMode.None);

            while (queue.Count > 0)
            {
                int zone = queue.Dequeue();
                foreach (var portal in portals)
                    if (ZoneOf(portal.transform.position) == zone)
                        Visit(zone, ZoneOf(portal.DestinationPosition), portal.transform);

                // Phòng B204 is entered through its corridor door rather than a portal.
                if (zone == ZoneFloor2)
                    foreach (var door in doors)
                        if (door.RoomCode == "B204")
                            Visit(zone, ZoneB204, door.transform);
            }
            return firstDoor[goal];

            void Visit(int zone, int next, Transform via)
            {
                if (next == start || firstDoor[next] != null) return;
                firstDoor[next] = zone == start ? via : firstDoor[zone];
                queue.Enqueue(next);
            }
        }

        static Transform NextDormDoor(Vector3 from, Vector3 to)
        {
            if (QuestGuidance.IsInterior(from) == QuestGuidance.IsInterior(to)) return null;

            Transform best = null;
            float bestDist = float.MaxValue;
            foreach (var door in Object.FindObjectsByType<DormDoorPortalInteractable>(FindObjectsSortMode.None))
            {
                if (QuestGuidance.IsInterior(door.transform.position) != QuestGuidance.IsInterior(from)) continue;
                float d = Vector2.Distance(door.transform.position, from);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = door.transform;
                }
            }
            return best;
        }
    }
}
