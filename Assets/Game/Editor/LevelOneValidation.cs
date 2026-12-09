using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls.Editor
{
    public static partial class LevelOneInstaller
    {
        [MenuItem("No Way Out/Level 1/Validate Easy Route")]
        public static void Validate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before validating the saved scene.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();
            var game = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
            Require(game != null, "Level 1 route controller is missing.");
            var player = GameObject.Find("Player");
            Require(Vector3.Distance(player.transform.position, LevelOneGame.Room101Start) < .05f,
                "Player must start in ground-floor Room 101, not Room 203 or another edited scene position.");
            var opening = game.transform.Find("Room 101 opening spawn");
            Require(opening != null && Vector3.Distance(opening.position, LevelOneGame.Room101Start) < .05f,
                "Room 101 opening spawn is missing or misplaced.");
            Require(UnityEngine.Object.FindObjectsByType<Phase2Route>(FindObjectsSortMode.None).Length == 0,
                "The obsolete Room 203 prototype route is still installed.");
            var character = player.GetComponent<CharacterController>();
            character.enabled = false;
            Physics.SyncTransforms();
            Require(!Physics.CheckCapsule(player.transform.position + Vector3.up * .32f,
                player.transform.position + Vector3.up * 1.48f, .27f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore), "Starting player intersects a solid prop.");
            character.enabled = true;

            var pickups = game.GetComponentsInChildren<PickupInteractable>();
            Require(pickups.Select(p => p.ItemId).Distinct().Count() == pickups.Length, "Pickup IDs must be unique.");
            string[] required = { "l1.room101_key", "l1.guidance_note", "l1.administration_key", "l1.admission_note",
                "l1.registrar_key", "l1.exit_scroll", "l1.symbol_chart" };
            foreach (var id in required)
            {
                var pickup = pickups.SingleOrDefault(p => p.ItemId == id);
                Require(pickup != null, "Missing required pickup " + id);
                Require(pickup.GetComponent<SphereCollider>().isTrigger, "Pickup target must be a trigger: " + id);
                Require(pickup.GetComponentsInChildren<MeshRenderer>().Length > 0, "Pickup must be 3D: " + id);
                Require(pickup.transform.position.y < 2f, "Easy pickup is above the ground floor: " + id);
            }
            Require(UnityEngine.Object.FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None).Length == 1,
                "Easy requires one stair-watching patrol agent.");
            var gates = game.GetComponentsInChildren<BoxCollider>().Where(c => c.name.StartsWith("Gate ")).ToArray();
            Require(gates.Length >= 6, "Restricted stair, ramp and gym gates are missing.");
            foreach (var gate in gates)
            {
                Require(!gate.isTrigger, "Area gate cannot be a trigger.");
                Require(gate.GetComponentsInChildren<TMPro.TMP_Text>().Length >= 2, "Gate needs readable messages on both sides.");
                var normal = gate.transform.forward;
                Require(gate.Raycast(new Ray(gate.bounds.center + normal * .8f, -normal), out var hit, 1.6f),
                    "Gate does not block its approach: " + gate.name);
            }
            Require(game.GetComponent<NavMeshSurface>().navMeshData != null, "Navigation data is missing.");
            // Validate the traversable layout after doors are unlocked, independent of dynamic carving.
            foreach (var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))
                obstacle.enabled = false;
            game.GetComponent<NavMeshSurface>().BuildNavMesh();
            var start = player.transform.position;
            Require(NavMesh.SamplePosition(start, out var initial, 2f, NavMesh.AllAreas), "Start is not on ground navigation.");
            foreach (var pickup in pickups.Where(p => required.Contains(p.ItemId)))
            {
                bool reachable = false;
                for (int i = 0; i < 12 && !reachable; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    var approach = pickup.transform.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * .9f;
                    approach.y = .05f;
                    if (!NavMesh.SamplePosition(approach, out var target, .6f, NavMesh.AllAreas)) continue;
                    var path = new NavMeshPath();
                    reachable = NavMesh.CalculatePath(initial.position, target.position, NavMesh.AllAreas, path) &&
                        path.status == NavMeshPathStatus.PathComplete;
                }
                Require(reachable, "No navigable ground-floor route to " + pickup.ItemId);
            }
            var closet = game.GetComponentInChildren<HidingSpotInteractable>();
            Require(closet != null, "HRM hiding closet is missing.");
            var exitPoint = closet.transform.Find("Closet clear exit").position;
            Require(!Physics.CheckCapsule(exitPoint + Vector3.up * .3f, exitPoint + Vector3.up * 1.5f,
                .28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "Closet exit intersects a solid prop or wall.");
            Require(NavMesh.SamplePosition(exitPoint, out var closetApproach, .4f, NavMesh.AllAreas), "Closet approach is not walkable.");
            var closetPath = new NavMeshPath();
            Require(NavMesh.CalculatePath(initial.position, closetApproach.position, NavMesh.AllAreas, closetPath) &&
                closetPath.status == NavMeshPathStatus.PathComplete, "HRM closet cannot be reached from Room 101.");
            Debug.Log("[Level 1 validation] PASSED: " + pickups.Length + " unique 3D pickups; seven quest items reachable; " +
                gates.Length + " blocking panels; one stair-watching patrol; clear Room 101 start.");
        }
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
