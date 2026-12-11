using System;
using System.Linq;
using System.Reflection;
using HollowHalls;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class LevelFourTraversalCheck
{
    const string Active = "LevelFourTraversalCheck.Active";
    static readonly string[] Prefs = { LevelOneGame.SaveKeyForLevel(4), "NoWayOut.ActiveRunLevel", "HollowHalls.HasSave" };
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static NavMeshPath path;
    static int corner;
    static int leg;
    static readonly Vector3[] Goals = { new Vector3(18.5f,.03f,43), new Vector3(23.3f,.03f,45), new Vector3(25.45f,7.33f,21), new Vector3(28.5f,7.33f,13.6f), new Vector3(20.5f,3.83f,11.8f), new Vector3(9.65f,.03f,33.06f), new Vector3(8.9f,-2.80f,31.5f), new Vector3(6.8f,-2.80f,42.8f), new Vector3(2.18f,-2.80f,26.8f), new Vector3(2.18f,.03f,17.4f), new Vector3(7.9f,-2.80f,34), new Vector3(9.65f,.03f,33.06f), new Vector3(20.5f,.03f,31.15f) };
    static bool prepared, finished;
    static Vector3 lastProgress;
    static double lastProgressAt;
    static double deadline;
    static LevelFourTraversalCheck() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += StateChanged; }
    public static void Run()
    {
        for (int i = 0; i < Prefs.Length; i++)
        {
            SessionState.SetBool(Active + i + ".has", PlayerPrefs.HasKey(Prefs[i]));
            SessionState.SetString(Active + i + ".value", i == 0 ? PlayerPrefs.GetString(Prefs[i], "") : PlayerPrefs.GetInt(Prefs[i]).ToString());
        }
        PlayerPrefs.SetString(Prefs[0], JsonUtility.ToJson(new LevelOneGame.RunSave { level = 4 }));
        RunSelection.AllowEditorDevelopmentRun(4);
        SessionState.SetBool(Active, true);
        EditorSceneManager.OpenScene(HollowHalls.Editor.LevelFourInstaller.ScenePath);
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null; EditorApplication.isPlaying = true;
    }
    static void Need(bool value, string reason) { if (!value) throw new Exception(reason); }
    static void Tick()
    {
        if (!SessionState.GetBool(Active, false) || !EditorApplication.isPlaying || finished) return;
        var game = LevelOneGame.Instance; if (game == null || !game.Ready) return;
        try
        {
            var motor = game.Player; motor.SetPaused(false);
            if (!prepared)
            {
                foreach (var patrol in game.GetComponentsInChildren<LevelOnePatrol>())
                { patrol.enabled = false; patrol.GetComponent<NavMeshAgent>().isStopped = true; }
                var inventory = motor.GetComponent<PlayerInventory>();
                UnityEngine.Object.FindFirstObjectByType<RestraintInteractable>().Interact(inventory);
                foreach(var suffix in new[]{"room101_key","guidance_note","deans_office_key","second_floor_key","third_floor_key","stock_room_key","underground_key","crowbar"}) inventory.Add("l4."+suffix);
                foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None)) door.RestoreState(true,true);
                game.RecordEvent("l4.room101_exited");game.RecordEvent("l4.deans_office_unlocked");game.RecordEvent("l4.stock_room_unlocked");
                Need(game.TryUnlockSecondFloor()&&game.TryUnlockExtremeArea(3)&&game.TryUnlockExtremeArea(-1),"Could not prepare earned four-floor access");
                game.GetComponentsInChildren<CodeLockInteractable>().Single(k=>!k.FinishesRoute).TrySubmit("6382");
                Need(game.TryRemoveBoards("l4.room303_boards_removed")&&game.TryRemoveBoards("l4.underground_exit_boards_removed"),"Could not clear both crowbar obstructions");
                Need(game.TrySearchParkingContainer(),"Could not open the unlocked clue chest");
                game.GetComponentInChildren<ParkingContainerInteractable>().ApplyState(true);
                foreach(var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None))obstacle.enabled=false;
                foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_L4_")||d.name.StartsWith("Door_stock")||d.name.StartsWith("Door_dean")))
                {var modifier=door.GetComponent<NavMeshModifier>();if(modifier!=null)modifier.ignoreFromBuild=false;}
                var walkingSurface=game.GetComponent<NavMeshSurface>();walkingSurface.ignoreNavMeshObstacle=false;walkingSurface.BuildNavMesh();
                Physics.SyncTransforms();CheckPickupsAndHiding(game);
                Need(NavMesh.SamplePosition(motor.transform.position, out var start, .5f, NavMesh.AllAreas), "Walking start missing from navigation");
                Need(NavMesh.SamplePosition(Goals[leg], out var target, .5f, NavMesh.AllAreas), "Walking goal missing");
                path = new NavMeshPath();
                Need(NavMesh.CalculatePath(start.position, target.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "No complete staircase walking path");
                corner = 1; prepared = true; deadline = EditorApplication.timeSinceStartup + 300;
                lastProgress=motor.transform.position;lastProgressAt=EditorApplication.timeSinceStartup;
                Debug.Log("[Level 4 traversal] Starting collision-based walk from Room 101 through existing stairs; AI paused only in this traversal harness.");
            }
            Need(EditorApplication.timeSinceStartup < deadline, "Character could not physically follow the staircase route; stopped at " + motor.transform.position + " corner " + corner + "/" + path.corners.Length);
            if(Vector3.Distance(lastProgress,motor.transform.position)>.2f){lastProgress=motor.transform.position;lastProgressAt=EditorApplication.timeSinceStartup;}
            Need(EditorApplication.timeSinceStartup-lastProgressAt<20,"Physical walking blocked at "+motor.transform.position+" leg "+leg+" corner "+corner+" target "+path.corners[Mathf.Min(corner,path.corners.Length-1)]);
            if (corner >= path.corners.Length)
            {
                Debug.Log("[Level 4 walking leg] Reached " + leg + " at " + motor.transform.position);
                if (++leg < Goals.Length)
                {
                    Need(NavMesh.SamplePosition(motor.transform.position, out var from, .5f, NavMesh.AllAreas) && NavMesh.SamplePosition(Goals[leg], out _, .5f, NavMesh.AllAreas), "Walking leg endpoint missing");
                    NavMesh.SamplePosition(Goals[leg], out var to, .5f, NavMesh.AllAreas);
                    path = new NavMeshPath(); Need(NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "Walking return route disconnected: leg " + leg);
                    corner = 1; return;
                }
                Need(game.HasEvent("l4.third_floor_entered") && game.HasEvent("l4.underground_entered") && motor.transform.position.y < .5f, "Walking did not visit the third floor and return downstairs");
                Debug.Log("[Level 4 traversal] PASSED: actual CharacterController walked from Room 101 through Dean and Stock Room, third-floor Room 303, Library, the existing interior parking stairs in both directions, the parking chest and the vehicle ramp in both directions, without teleporting. AI paused only for traversal.");
                Finish(0); return;
            }
            // Advance five ordinary collision movement steps per editor tick; no teleports or collision bypass.
            for(int step=0;step<5&&corner<path.corners.Length;step++)
            {
                var offset=path.corners[corner]-motor.transform.position;var flat=new Vector3(offset.x,0,offset.z);
                if(flat.magnitude<.08f&&Mathf.Abs(offset.y)<.4f){corner++;continue;}
                if(flat.magnitude>.01f)motor.transform.rotation=Quaternion.LookRotation(flat);
                typeof(FirstPersonMotor).GetMethod("MovePlayer",Private).Invoke(motor,new object[]{Vector2.up,false,1f/60f});
            }
        }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }
    internal static void CheckPickupsAndHiding(LevelOneGame game, string label = "Level 4")
    {
        var cc = game.Player.GetComponent<CharacterController>(); cc.enabled = false;
        NavMesh.SamplePosition(LevelOneGame.Room101Start, out var initial, .5f, NavMesh.AllAreas);
        var inaccessible = new System.Collections.Generic.List<string>();
        var pickups = game.GetComponentsInChildren<PickupInteractable>(true);
        foreach (var pickup in pickups)
        {
            var p = pickup.transform.position; float floor = p.y < -.5f ? -2.83f : p.y > 6 ? 7.29f : p.y > 3 ? 3.79f : .01f;
            bool accessible = false;
            for (int ring = 0; ring < 4 && !accessible; ring++)
            for (int i = 0; i < 24 && !accessible; i++)
            {
                float a = i * Mathf.PI / 12; float radius = .8f + ring * .7f;
                var candidate = new Vector3(p.x + Mathf.Cos(a) * radius, floor, p.z + Mathf.Sin(a) * radius);
                if (!NavMesh.SamplePosition(candidate, out var stand, .25f, NavMesh.AllAreas) || Mathf.Abs(stand.position.y - floor) > .3f) continue;
                if (Physics.CheckCapsule(stand.position + Vector3.up * .3f, stand.position + Vector3.up * 1.5f, .28f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) {
                    continue;
                }
                var route = new NavMeshPath();
                if (!NavMesh.CalculatePath(initial.position, stand.position, NavMesh.AllAreas, route) || route.status != NavMeshPathStatus.PathComplete) {
                    continue;
                }
                var eye = stand.position + Vector3.up * 1.65f; var ray = p - eye;
                if (ray.magnitude > 3.5f) continue;
                accessible = !Physics.Raycast(eye, ray.normalized, out var hit, ray.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    hit.collider.GetComponentInParent<PickupInteractable>() == pickup;
            }
            if (!accessible) inaccessible.Add(pickup.ItemId + " at " + p);
        }
        Need(inaccessible.Count == 0, "Pickups lack a reachable clear view: " + string.Join("; ", inaccessible));
        var blockedSpots = new System.Collections.Generic.List<string>();
        foreach (var spot in game.GetComponentsInChildren<HidingSpotInteractable>())
        {
            var data = new SerializedObject(spot); var leave = (Transform)data.FindProperty("exitPoint").objectReferenceValue;
            if (leave == null || Physics.CheckCapsule(leave.position + Vector3.up * .3f, leave.position + Vector3.up * 1.5f, .28f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) blockedSpots.Add(spot.name);
        }
        Need(blockedSpots.Count == 0, "Hiding exits blocked: " + string.Join("; ", blockedSpots));
        cc.enabled = true;
        Debug.Log("[" + label + " pickup visibility] PASSED: " + pickups.Length + " items have a connected, collision-free approach and clear view within 3.5 metres; all hiding exits clear.");
    }
    static void Finish(int code) { finished = true; SessionState.SetInt(Active + ".exit", code); EditorApplication.isPlaying = false; }
    static void StateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Active, false)) return;
        for (int i = 0; i < Prefs.Length; i++)
        {
            if (!SessionState.GetBool(Active + i + ".has", false)) PlayerPrefs.DeleteKey(Prefs[i]);
            else if (i == 0) PlayerPrefs.SetString(Prefs[i], SessionState.GetString(Active + i + ".value", ""));
            else PlayerPrefs.SetInt(Prefs[i], int.Parse(SessionState.GetString(Active + i + ".value", "0")));
        }
        PlayerPrefs.Save(); SessionState.SetBool(Active, false); EditorApplication.Exit(SessionState.GetInt(Active + ".exit", 1));
    }
}
