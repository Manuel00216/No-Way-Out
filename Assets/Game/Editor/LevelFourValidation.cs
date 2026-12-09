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
    public static partial class LevelFourInstaller
    {
        internal static readonly string[] RequiredItems = { "room101_key", "guidance_note", "deans_office_key", "second_floor_key",
            "library_route_note", "third_floor_key", "stock_room_key", "underground_key", "parking_search_note", "vault_scroll",
            "station_order", "crowbar", "maintenance_note", "exit_scroll", "library_priorities", "lab_priorities" };

        [MenuItem("No Way Out/Level 4/Validate Extreme")]
        public static void Validate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath); Physics.SyncTransforms();
            var game = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
            Need(game != null && game.LevelNumber == 4, "Extreme controller missing.");
            Need(UnityEngine.Object.FindObjectsByType<LevelOneGame>(FindObjectsSortMode.None).Length == 1, "Multiple run controllers.");
            Need(Vector3.Distance(game.Player.transform.position, LevelOneGame.Room101Start) < .1f, "Extreme does not start in Room 101.");
            var cc = game.Player.GetComponent<CharacterController>(); cc.enabled = false; Physics.SyncTransforms();
            Need(!Physics.CheckCapsule(game.Player.transform.position + Vector3.up*.32f, game.Player.transform.position + Vector3.up*1.48f,.27f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore), "Room 101 spawn blocked.");
            cc.enabled = true;
            var pickups = game.GetComponentsInChildren<PickupInteractable>(true);
            Need(pickups.Select(p=>p.ItemId).Distinct().Count() == pickups.Length, "Duplicate Extreme pickup IDs.");
            Need(!pickups.Any(p=>p.ItemId.StartsWith("l1.") || p.ItemId.StartsWith("l2.") || p.ItemId.StartsWith("l3.")), "Earlier level quest IDs remain.");
            foreach (var pickup in pickups) Need(pickup.GetComponentsInChildren<MeshRenderer>(true).Length > 0, "Pickup is not volumetric: " + pickup.ItemId);
            foreach (var id in RequiredItems) Need(pickups.Count(p=>p.ItemId == "l4." + id) == 1, "Required find missing/duplicated: " + id);
            Need(game.GetComponentsInChildren<ClimbingAnchorInteractable>(true).Length == 0, "Hard's rope gate remains in Extreme.");
            Need(game.GetComponentsInChildren<BoardObstructionInteractable>().Length == 2, "Expected two separate board obstructions.");
            Need(game.GetComponentsInChildren<ParkingContainerInteractable>().Length == 1, "Parking search container missing.");
            Need(!pickups.Single(p=>p.ItemId == "l4.vault_scroll").gameObject.activeInHierarchy, "Closed container exposes its scroll.");
            Need(!pickups.Single(p=>p.ItemId == "l4.crowbar").gameObject.activeInHierarchy, "Closed vault exposes the crowbar.");
            Need(UnityEngine.Object.FindObjectsByType<Phase2ExitTrigger>(FindObjectsSortMode.None).Length == 0, "An old ground completion trigger remains.");
            Need(game.GetComponentsInChildren<UndergroundExitTrigger>().Length == 1, "Directional underground completion missing.");
            var locks = game.GetComponentsInChildren<CodeLockInteractable>(); Need(locks.Length == 2 && locks.Count(k=>k.FinishesRoute) == 1, "Unexpected code locks or old side-exit keypad.");
            var gates = game.GetComponentsInChildren<BoxCollider>().Where(c=>c.name.StartsWith("Gate ",StringComparison.Ordinal)).ToArray();
            Need(gates.Length == 8, "Expected eight area panels including both gym entrances.");
            foreach (var gate in gates)
            {
                Need(!gate.isTrigger && gate.GetComponentsInChildren<TMP_Text>().Length >= 2, "Missing solid glass/reason: " + gate.name);
                Need(gate.Raycast(new Ray(gate.bounds.center + gate.transform.forward,-gate.transform.forward),out _,2), "Gate does not block: " + gate.name);
                if (!gate.name.StartsWith("Gate gym",StringComparison.Ordinal)) gate.gameObject.SetActive(false);
            }
            Need(game.GetComponentsInChildren<KeyedAreaAccessInteractable>(true).Count(g=>g.DestinationFloor == 3) == 2, "Third-floor approaches do not share a key gate.");
            Need(game.GetComponentsInChildren<KeyedAreaAccessInteractable>(true).Count(g=>g.DestinationFloor == -1) == 2, "Underground approaches do not share a key gate.");
            foreach (var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None)) obstacle.enabled = false;
            var surface = game.GetComponent<NavMeshSurface>(); Need(surface != null && surface.navMeshData != null, "Extreme navigation asset missing."); surface.BuildNavMesh();
            Need(NavMesh.SamplePosition(LevelOneGame.Room101Start,out var start,.5f,NavMesh.AllAreas), "Opening is not navigable.");
            foreach (var id in RequiredItems)
            { var p = pickups.Single(i=>i.ItemId == "l4."+id); Need(Reachable(start.position,p.transform.position), "No four-floor route to " + id + " at " + p.transform.position); }
            Need(ExactReachable(start.position,new Vector3(2.2f,-2.41f,24.5f)), "Existing vehicle ramp is not connected.");
            Need(NavMesh.SamplePosition(new Vector3(30,7.33f,38),out var gym,.5f,NavMesh.AllAreas), "Gym audit point missing.");
            var gymPath = new NavMeshPath(); Need(!NavMesh.CalculatePath(start.position,gym.position,NavMesh.AllAreas,gymPath) || gymPath.status != NavMeshPathStatus.PathComplete, "Gym is reachable in Extreme.");
            var patrols = game.GetComponentsInChildren<LevelOnePatrol>(); Need(patrols.Length == 4, "Extreme needs four stair patrols.");
            foreach (var patrol in patrols)
            {
                Need(ExactReachable(start.position,patrol.transform.position), "Patrol spawn disconnected: " + patrol.name);
                var data = new SerializedObject(patrol); var points = data.FindProperty("patrolPoints");
                for (int i=0;i<points.arraySize;i++) Need(ExactReachable(start.position,points.GetArrayElementAtIndex(i).vector3Value), "Patrol station disconnected: " + patrol.name + " " + i);
                Need(ExactReachable(start.position,data.FindProperty("retreatPoint").vector3Value), "Patrol retreat disconnected: " + patrol.name);
            }
            Debug.Log("[Level 4 validation] PASSED: " + pickups.Length + " unique 3D pickups, 16 mandatory finds, four-floor navigation, existing ramp, two board sets, free-search chest, eight glass barriers, disconnected gym and five connected patrols.");
        }
        internal static bool ExactReachable(Vector3 start, Vector3 point)
        {
            if (!NavMesh.SamplePosition(point,out var target,.45f,NavMesh.AllAreas) || Mathf.Abs(target.position.y-point.y) > .35f) return false;
            var path = new NavMeshPath(); return NavMesh.CalculatePath(start,target.position,NavMesh.AllAreas,path) && path.status == NavMeshPathStatus.PathComplete;
        }
        static bool Reachable(Vector3 start, Vector3 point)
        {
            float floor = FloorAt(point.y);
            for (int ring=0;ring<4;ring++) for (int i=0;i<24;i++)
            {
                float a = i*Mathf.PI/12; var p = new Vector3(point.x+Mathf.Cos(a)*(.6f+ring*.5f),floor,point.z+Mathf.Sin(a)*(.6f+ring*.5f));
                if (!NavMesh.SamplePosition(p,out var target,.3f,NavMesh.AllAreas) || Mathf.Abs(target.position.y-floor) > .3f) continue;
                var path = new NavMeshPath(); if (NavMesh.CalculatePath(start,target.position,NavMesh.AllAreas,path) && path.status == NavMeshPathStatus.PathComplete) return true;
            }
            return false;
        }
        internal static float FloorAt(float y) => y < -.5f ? ParkingFloor+.02f : y > 6 ? Third+.02f : y > 3 ? Second+.02f : .02f;
        static void Need(bool value, string reason) { if (!value) throw new InvalidOperationException(reason); }
    }
}
