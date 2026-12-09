using System;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls.Editor
{
    public static partial class LevelTwoInstaller
    {
        internal static readonly string[] RequiredItems = { "l2.room101_key", "l2.guidance_note", "l2.deans_office_key",
            "l2.second_floor_key", "l2.vault_scroll", "l2.lab_factor", "l2.library_factor", "l2.exit_scroll", "l2.exit_records" };
        [MenuItem("No Way Out/Level 2/Validate Medium")]
        public static void Validate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();
            var game = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
            Need(game != null && game.LevelNumber == 2, "Medium run controller is missing or configured as Easy.");
            Need(GameObject.Find("Level1_Gameplay") == null, "Easy gameplay remains in the Medium scene.");
            Need(Vector3.Distance(GameObject.Find("Player").transform.position, LevelOneGame.Room101Start) < .05f, "Medium must start in ground-floor Room 101.");
            var player = GameObject.Find("Player");
            var character = player.GetComponent<CharacterController>();
            character.enabled = false; Physics.SyncTransforms();
            Need(!Physics.CheckCapsule(player.transform.position + Vector3.up * .32f, player.transform.position + Vector3.up * 1.48f,
                .27f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "Room 101 spawn intersects a solid object.");
            character.enabled = true;
            var pickups = game.GetComponentsInChildren<PickupInteractable>(true);
            Need(pickups.Select(p => p.ItemId).Distinct().Count() == pickups.Length, "Medium pickup IDs are not unique.");
            foreach (var id in RequiredItems)
            {
                var pickup = pickups.SingleOrDefault(p => p.ItemId == id);
                Need(pickup != null, "Missing quest item " + id);
                Need(pickup.GetComponentsInChildren<MeshRenderer>(true).Length > 0, "Quest item is not a 3D mesh: " + id);
            }
            Need(game.GetComponentsInChildren<LevelOnePatrol>().Length == 2, "Medium requires two stair patrols.");
            var gates = game.GetComponentsInChildren<BoxCollider>(true).Where(c => c.name.StartsWith("Gate ")).ToArray();
            Need(gates.Length == 7, "Expected seven restricted approaches.");
            Need(game.GetComponentsInChildren<FloorAccessInteractable>().Length == 2, "Both second-floor approaches need key interactions.");
            foreach (var gate in gates)
            {
                Need(!gate.isTrigger && gate.GetComponentsInChildren<TMP_Text>(true).Length >= 2, "Barrier collision or reason text missing: " + gate.name);
                Need(gate.Raycast(new Ray(gate.bounds.center + gate.transform.forward, -gate.transform.forward), out var hit, 2), "Barrier does not block its approach.");
            }
            foreach (var gate in game.GetComponentsInChildren<FloorAccessInteractable>()) gate.gameObject.SetActive(false);
            foreach (var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None)) obstacle.enabled = false;
            var surface = game.GetComponent<NavMeshSurface>();
            Need(surface != null && surface.navMeshData != null, "Medium navigation data is missing.");
            surface.BuildNavMesh();
            Need(NavMesh.SamplePosition(player.transform.position, out var start, 1, NavMesh.AllAreas), "Room 101 start is not navigable.");
            foreach (var id in RequiredItems)
            {
                var pickup = pickups.Single(p => p.ItemId == id);
                Need(Reachable(start.position, pickup.transform.position), "No two-floor navigation route to " + id + " at " + pickup.transform.position);
            }
            var closet = GameObject.Find("Room 201 hiding closet").GetComponent<HidingSpotInteractable>();
            var exit = closet.transform.Find("Closet clear exit").position;
            Need(!Physics.CheckCapsule(exit + Vector3.up * .3f, exit + Vector3.up * 1.5f, .28f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "Room 201 closet exit is blocked.");
            Need(Reachable(start.position, exit), "Room 201 closet cannot be reached from the ground floor.");
            foreach (var patrol in game.GetComponentsInChildren<LevelOnePatrol>())
            {
                Need(ExactReachable(start.position, patrol.transform.position), "Patrol has no connected route: " + patrol.name);
                var data = new SerializedObject(patrol);
                var points = data.FindProperty("patrolPoints");
                for (int i = 0; i < points.arraySize; i++) Need(ExactReachable(start.position, points.GetArrayElementAtIndex(i).vector3Value),
                    "Patrol waypoint is disconnected: " + patrol.name + " point " + i);
                Need(ExactReachable(start.position, data.FindProperty("retreatPoint").vector3Value), "Patrol retreat is disconnected: " + patrol.name);
            }
            Debug.Log("[Level 2 validation] PASSED: " + pickups.Length + " unique 3D pickups, nine quest finds reachable, two-floor navigation, clear Room 101/Room 201, seven barriers and two stair patrols.");
        }
        static bool ExactReachable(Vector3 start, Vector3 point)
        {
            if (!NavMesh.SamplePosition(point, out var target, .4f, NavMesh.AllAreas) || Mathf.Abs(target.position.y - point.y) > .35f) return false;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(start, target.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }
        static bool Reachable(Vector3 start, Vector3 point)
        {
            float y = point.y > 3 ? Floor + .05f : .05f;
            for (int ring = 0; ring < 3; ring++)
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8;
                var candidate = new Vector3(point.x + Mathf.Cos(a) * (.6f + ring * .45f), y, point.z + Mathf.Sin(a) * (.6f + ring * .45f));
                if (!NavMesh.SamplePosition(candidate, out var target, .35f, NavMesh.AllAreas) || Mathf.Abs(target.position.y - y) > .35f) continue;
                var path = new NavMeshPath();
                if (NavMesh.CalculatePath(start, target.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) return true;
            }
            return false;
        }
        static void Need(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
    }
}
