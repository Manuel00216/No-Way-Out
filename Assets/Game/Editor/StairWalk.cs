using System.Collections.Generic;
using System.Linq;
using HollowHalls;
using UnityEngine;

// Test helper: finds a walkable route up or down a stairway from the colliders alone,
// because the stairs have no NavMesh.
public static class StairWalk
{
    const float Cell = .2f, Step = .45f, Radius = .28f;
    static List<Vector3> path;
    static int next;

    // Puts the player in front of the opened exit gate, facing the stairs it leads to.
    public static void Begin(LevelOneGame game)
    {
        var gate = game.ExitGate.transform;
        var keypad = Object.FindObjectsByType<CodeLockInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(k => k.FinishesRoute);
        var normal = gate.forward;
        if (Vector3.Dot(keypad.transform.position - gate.position, normal) < 0) normal = -normal;
        var start = gate.position + normal * .7f;
        start.y = gate.position.y - gate.lossyScale.y * .5f + .2f;
        Physics.SyncTransforms();
        float target = game.LevelNumber == 1 ? 3.65f : game.LevelNumber == 2 ? 7.25f : -2.6f;
        var route = Route(start, target, out var furthest);
        if (route == null) throw new System.Exception("No walkable stair route past the exit gate; got as far as " + furthest.ToString("F2"));
        path = route.Where((point, i) => i % 3 == 0 || i == route.Count - 1).ToList();
        next = 1;
        var body = game.Player.GetComponent<CharacterController>();
        body.enabled = false;
        game.Player.transform.position = path[0] + Vector3.up * .05f;
        body.enabled = true;
    }

    // Walks the real player one frame further along the route.
    public static void Walk(LevelOneGame game)
    {
        var player = game.Player.transform;
        var to = path[next] - player.position;
        to.y = 0;
        if (to.magnitude < .15f && next < path.Count - 1) { next++; return; }
        // Past the last point, keep walking in the same direction.
        if (to.magnitude < .15f) { to = path[next] - path[next - 1]; to.y = 0; }
        player.rotation = Quaternion.LookRotation(to.normalized);
        typeof(FirstPersonMotor).GetMethod("MovePlayer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(game.Player, new object[] { Vector2.up, false, 1f / 60f });
    }

    // Points from start until the floor height reaches target, or null if no walkable route gets there.
    public static List<Vector3> Route(Vector3 start, float target, out Vector3 furthest)
    {
        bool up = target > start.y;
        furthest = start;
        if (!Floor(start.x, start.z, start.y + Step, out var ground)) return null;
        start.y = ground;
        var points = new List<Vector3> { start };
        var parents = new List<int> { -1 };
        var seen = new HashSet<Vector3Int> { Key(start) };
        for (int index = 0; index < points.Count && points.Count < 40000; index++)
        {
            var from = points[index];
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    var to = from + new Vector3(x * Cell, 0, z * Cell);
                    if (Mathf.Abs(to.x - start.x) > 16 || Mathf.Abs(to.z - start.z) > 16) continue;
                    if (!Floor(to.x, to.z, from.y + Step, out var height) || Mathf.Abs(height - from.y) > Step) continue;
                    to.y = height;
                    if (seen.Contains(Key(to)) || !Clear(to)) continue;
                    seen.Add(Key(to));
                    points.Add(to);
                    parents.Add(index);
                    if (up ? height > furthest.y : height < furthest.y) furthest = to;
                    if (up ? height < target : height > target) continue;
                    var route = new List<Vector3>();
                    for (int i = points.Count - 1; i >= 0; i = parents[i]) route.Add(points[i]);
                    route.Reverse();
                    return route;
                }
        }
        return null;
    }

    static Vector3Int Key(Vector3 p) => new(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.y / .6f), Mathf.RoundToInt(p.z / Cell));

    static bool Ignored(Collider collider) =>
        collider.GetComponentInParent<FirstPersonMotor>() != null || collider.GetComponentInParent<LevelOnePatrol>() != null;

    static bool Floor(float x, float z, float from, out float height)
    {
        var hits = Physics.RaycastAll(new Vector3(x, from, z), Vector3.down, Step * 2 + .1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            .Where(hit => !Ignored(hit.collider)).ToArray();
        height = hits.Length > 0 ? hits.Max(hit => hit.point.y) : 0;
        return hits.Length > 0;
    }

    static bool Clear(Vector3 feet) =>
        Physics.OverlapCapsule(feet + Vector3.up * (Step + Radius), feet + Vector3.up * (1.8f - Radius), Radius,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).All(Ignored);
}
