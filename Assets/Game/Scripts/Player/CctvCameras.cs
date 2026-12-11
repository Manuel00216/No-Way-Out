using System.Collections.Generic;
using UnityEngine;

namespace HollowHalls
{
    // The building's twelve security cameras: where each hangs, what it looks at, and the first level
    // whose run has opened the area it watches. Halls, stairs and open areas only, never inside a room.
    public static class CctvCameras
    {
        public sealed class Feed
        {
            public readonly int Number;
            public readonly string English, Tagalog;
            public readonly int FromLevel;
            public readonly Vector3 Position, Target;
            public readonly float Fov;

            public Feed(int number, string english, string tagalog, int fromLevel, Vector3 position, Vector3 target, float fov = 78f)
            {
                Number = number; English = english; Tagalog = tagalog; FromLevel = fromLevel;
                Position = position; Target = target; Fov = fov;
            }

            public string Name => HudKit.T(English, Tagalog);
            public string Short => "CAM " + Number.ToString("00");
            public string Label => Short + " - " + Name;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        // Positions are a little under each floor's ceiling: ground 3.05, second 6.83, third 9.9, parking -0.55.
        static readonly Feed[] all =
        {
            new Feed(1, "FRONT HALL", "HARAPANG PASILYO", 1, V(28.5f, 3.05f, 39f), V(12f, 1.4f, 39f)),
            new Feed(2, "NORTH-SOUTH CORRIDOR", "PASILYONG HILAGA-TIMOG", 1, V(22f, 3.05f, .8f), V(22f, 1.2f, 22f)),
            new Feed(3, "CROSS CORRIDOR", "PASILYONG TULAY", 1, V(29.5f, 3.05f, 27.2f), V(6f, 1.3f, 27f)),
            new Feed(4, "ADMISSION STAIR", "HAGDAN NG ADMISSION", 1, V(10.6f, 3.05f, 28.8f), V(10.6f, 1f, 35.5f)),
            new Feed(5, "LAB 2 DOORWAY", "PINTO NG LAB 2", 1, V(23.3f, 3.05f, 5.5f), V(19.2f, 1.1f, .8f)),
            new Feed(6, "2F HALL", "PASILYO SA 2F", 2, V(21f, 6.82f, 4f), V(12.6f, 4.4f, 8.9f), 72f),
            new Feed(7, "2F EAST CORRIDOR", "SILANGANG PASILYO SA 2F", 2, V(39f, 6.82f, 9.5f), V(30.6f, 4.4f, 4.6f), 72f),
            new Feed(8, "3F HALL", "PASILYO SA 3F", 3, V(13.5f, 10.04f, 7f), V(21.9f, 7.6f, 2.1f), 72f),
            new Feed(9, "3F EAST CORRIDOR", "SILANGANG PASILYO SA 3F", 3, V(39f, 10.04f, 20f), V(30.6f, 7.6f, 15.1f), 72f),
            new Feed(10, "PARKING AISLE", "DAANAN SA PARKING", 4, V(14f, -1f, 43f), V(3f, -2.2f, 35f), 72f),
            new Feed(11, "PARKING EXIT GATE", "PINTO NG LABASAN SA PARKING", 4, V(2.5f, -1f, 29f), V(2.2f, -1.8f, 21f), 72f),
            new Feed(12, "GYM", "GYM", 5, V(38.5f, 11f, 46.5f), V(14f, 7.8f, 31f), 84f),
        };

        public static IReadOnlyList<Feed> All => all;

        // The cameras a level can see: 5, 7, 9, 11 and 12.
        public static List<Feed> For(int level)
        {
            var list = new List<Feed>();
            foreach (var feed in all) if (feed.FromLevel <= level) list.Add(feed);
            return list;
        }
    }
}
