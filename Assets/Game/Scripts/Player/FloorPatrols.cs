using System.Collections.Generic;
using UnityEngine;

namespace HollowHalls
{
    // Which floor each cannibal looks after, and the halls it walks there. Every point is kept
    // well away from the stairs, so a cannibal never waits at the player's way up or down.
    public static class FloorPatrols
    {
        const float Second = 3.78f, Third = 7.28f, Basement = -2.85f;
        const float StairRoom = 6f;

        public sealed class Route
        {
            public readonly bool Gym;
            public readonly Vector3[] Points;
            public float Floor => Points[0].y;
            public Route(Vector3[] points, bool gym = false) { Points = points; Gym = gym; }
        }

        // The mouths of the stairs on each floor.
        static readonly Vector3[] Stairs =
        {
            new Vector3(11.82f, 0, 20.95f), new Vector3(9.28f, 0, 30.14f), new Vector3(9.22f, 0, 33.06f),
            new Vector3(12.94f, Second, 19.98f), new Vector3(9.28f, Second, 30.14f), new Vector3(38.65f, Second, 21.6f),
            new Vector3(12.94f, Third, 19.98f), new Vector3(38.65f, Third, 21.6f), new Vector3(38.75f, Third, 28.35f),
            new Vector3(9.22f, Basement, 33.06f),
        };

        static Vector3[] On(float y, params float[] xz)
        {
            var points = new Vector3[xz.Length / 2];
            for (int i = 0; i < points.Length; i++) points[i] = new Vector3(xz[i * 2], y, xz[i * 2 + 1]);
            return points;
        }

        // The saved patrols are named after the stair they used to guard.
        public static Route For(string patrol)
        {
            string name = patrol.ToLowerInvariant();
            if (name.Contains("second floor")) // Nightmare's extra cannibal takes the rear halls
                return new Route(On(Second, 14, 39, 24, 39, 30, 36, 30, 29, 23, 27, 30, 31));
            if (name.Contains("gym"))
                return new Route(On(Third, 20, 34, 33, 34, 33, 44, 20, 44), true);
            if (name.Contains("underground"))
                return new Route(On(Basement, 3, 39.5f, 14, 39.5f, 14, 42.5f, 3, 42.5f));
            if (name.Contains("janitorial"))
                return new Route(On(Third, 26.5f, 2, 26.5f, 8, 26.5f, 15, 20, 16, 24, 17, 26.5f, 12));
            if (name.Contains("admission"))
                return new Route(On(Second, 30, 6, 30, 13, 30, 20, 30, 27, 23, 27, 30, 27, 30, 13));
            return new Route(On(0, 22, 20, 22, 10, 22, 3, 22, 13.5f, 22, 26.4f, 28, 26.4f, 22, 26.4f));
        }

        public static bool NearStairs(Vector3 position)
        {
            foreach (var stair in Stairs)
                if (Mathf.Abs(position.y - stair.y) < 1f &&
                    new Vector2(position.x - stair.x, position.z - stair.z).magnitude < StairRoom) return true;
            return false;
        }

        // The route's points as the level's walkable area has them, leaving out any it cannot reach.
        public static Vector3[] Walkable(Route route)
        {
            var points = new List<Vector3>();
            var path = new UnityEngine.AI.NavMeshPath();
            foreach (var wanted in route.Points)
            {
                if (!UnityEngine.AI.NavMesh.SamplePosition(wanted, out var hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas) ||
                    Mathf.Abs(hit.position.y - wanted.y) > .6f) continue;
                if (points.Count > 0 && (!UnityEngine.AI.NavMesh.CalculatePath(points[0], hit.position, UnityEngine.AI.NavMesh.AllAreas, path) ||
                    path.status != UnityEngine.AI.NavMeshPathStatus.PathComplete)) continue;
                points.Add(hit.position);
            }
            return points.ToArray();
        }
    }
}
