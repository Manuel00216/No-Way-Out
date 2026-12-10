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
public static class LevelThreeTraversalCheck
{
    const string Active = "LevelThreeTraversalCheck.Active";
    static readonly string[] Prefs = { LevelOneGame.SaveKeyForLevel(3), "NoWayOut.ActiveRunLevel", "HollowHalls.HasSave" };
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static NavMeshPath path;
    static int corner;
    static int leg;
    static readonly Vector3[] Goals = { new Vector3(26, .03f, 10.9f), new Vector3(14.5f, 3.83f, 19.9f), new Vector3(25, 7.33f, 20), new Vector3(22, 7.33f, 10.6f), new Vector3(20.5f, 3.83f, 11.8f), new Vector3(22, .03f, 20) };
    static bool prepared, finished;
    static Vector3 lastProgress;
    static double lastProgressAt;
    static double deadline;
    static LevelThreeTraversalCheck() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += StateChanged; }
    public static void Run()
    {
        for (int i = 0; i < Prefs.Length; i++)
        {
            SessionState.SetBool(Active + i + ".has", PlayerPrefs.HasKey(Prefs[i]));
            SessionState.SetString(Active + i + ".value", i == 0 ? PlayerPrefs.GetString(Prefs[i], "") : PlayerPrefs.GetInt(Prefs[i]).ToString());
        }
        PlayerPrefs.SetString(Prefs[0], JsonUtility.ToJson(new LevelOneGame.RunSave { level = 3 }));
        RunSelection.AllowEditorDevelopmentRun(3);
        SessionState.SetBool(Active, true);
        EditorSceneManager.OpenScene(HollowHalls.Editor.LevelThreeInstaller.ScenePath);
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
                inventory.Add("l3.room101_key"); inventory.Add("l3.guidance_note"); inventory.Add("l3.second_floor_key");
                foreach (var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None)) door.RestoreState(true, true);
                game.RecordEvent("l3.room101_exited"); 
                Need(game.TryUnlockSecondFloor(), "Could not prepare the earned second-floor access state");
                game.GetComponentsInChildren<CodeLockInteractable>().Single(k => !k.FinishesRoute).TrySubmit("3068");
                inventory.Add("l3.rope"); inventory.Add("l3.grappling_hook"); Need(game.TrySecureClimbingAnchor(), "Could not secure climbing tools");
                foreach (var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None)) obstacle.enabled = false;
                // Freeze the open leaves into this traversal bake. Production uses their dynamic carving;
                // ignoring both the leaf geometry and carving would plan a walk through an open door panel.
                foreach(var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).Where(d=>d.name.StartsWith("Door_L3_")))
                {var modifier=door.GetComponent<NavMeshModifier>();if(modifier!=null)modifier.ignoreFromBuild=false;}
                var walkingSurface=game.GetComponent<NavMeshSurface>();walkingSurface.ignoreNavMeshObstacle=false;walkingSurface.BuildNavMesh();
                Physics.SyncTransforms();
                CheckPickupsAndHiding(game);
                Need(NavMesh.SamplePosition(motor.transform.position, out var start, .5f, NavMesh.AllAreas), "Walking start missing from navigation");
                Need(NavMesh.SamplePosition(Goals[leg], out var target, .5f, NavMesh.AllAreas), "Walking goal missing");
                path = new NavMeshPath();
                Need(NavMesh.CalculatePath(start.position, target.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "No complete staircase walking path");
                corner = 1; prepared = true; deadline = EditorApplication.timeSinceStartup + 300;
                lastProgress=motor.transform.position;lastProgressAt=EditorApplication.timeSinceStartup;
                Debug.Log("[Level 3 traversal] Starting collision-based walk from Room 101 through existing stairs; AI paused only in this traversal harness.");
            }
            Need(EditorApplication.timeSinceStartup < deadline, "Character could not physically follow the staircase route; stopped at " + motor.transform.position + " corner " + corner + "/" + path.corners.Length);
            if(Vector3.Distance(lastProgress,motor.transform.position)>.2f){lastProgress=motor.transform.position;lastProgressAt=EditorApplication.timeSinceStartup;}
            Need(EditorApplication.timeSinceStartup-lastProgressAt<20,"Physical walking blocked at "+motor.transform.position+" leg "+leg+" corner "+corner+" target "+path.corners[Mathf.Min(corner,path.corners.Length-1)]);
            if (corner >= path.corners.Length)
            {
                Debug.Log("[Level 3 walking leg] Reached " + leg + " at " + motor.transform.position);
                if (++leg < Goals.Length)
                {
                    Need(NavMesh.SamplePosition(motor.transform.position, out var from, .5f, NavMesh.AllAreas) && NavMesh.SamplePosition(Goals[leg], out _, .5f, NavMesh.AllAreas), "Walking leg endpoint missing");
                    NavMesh.SamplePosition(Goals[leg], out var to, .5f, NavMesh.AllAreas);
                    path = new NavMeshPath(); Need(NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "Walking return route disconnected: leg " + leg);
                    corner = 1; return;
                }
                Need(game.HasEvent("l3.third_floor_entered") && motor.transform.position.y < .5f, "Walking did not visit the third floor and return downstairs");
                Debug.Log("[Level 3 traversal] PASSED: actual CharacterController walked from Room 101 into Administration, to the second-floor anchor, third-floor corridor and Room 304, back to second-floor Library and ground floor, without teleporting. AI paused only for traversal.");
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
    static void CheckPickupsAndHiding(LevelOneGame game)
    {
        var cc = game.Player.GetComponent<CharacterController>(); cc.enabled = false;
        NavMesh.SamplePosition(LevelOneGame.Room101Start, out var initial, .5f, NavMesh.AllAreas);
        var inaccessible = new System.Collections.Generic.List<string>();
        var pickups = game.GetComponentsInChildren<PickupInteractable>(true);
        foreach (var pickup in pickups)
        {
            var p = pickup.transform.position; float floor = p.y > 6 ? 7.29f : p.y > 3 ? 3.79f : .01f;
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
        var anchor = game.GetComponentInChildren<ClimbingAnchorInteractable>();
        var anchorStand = anchor.transform.position - anchor.transform.forward * .9f; anchorStand.y = 3.8f;
        Need(NavMesh.SamplePosition(anchorStand, out var anchorFloor, .3f, NavMesh.AllAreas), "Anchor has no nearby standing point");
        var anchorEye = anchorFloor.position + Vector3.up * 1.65f; var anchorRay = anchor.transform.position - anchorEye;
        Need(!Physics.Raycast(anchorEye, anchorRay.normalized, out var anchorHit, anchorRay.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || anchorHit.collider.transform.IsChildOf(anchor.transform), "Anchor is hidden behind building geometry");
        var target = typeof(PlayerInteractor).GetMethod("FindTarget", Private).Invoke(game.Player.GetComponent<PlayerInteractor>(), new object[] { anchorEye, anchorRay.normalized });
        Need(target == anchor, "Normal first-person targeting cannot select the mounted stair anchor");
        var blockedSpots = new System.Collections.Generic.List<string>();
        foreach (var spot in game.GetComponentsInChildren<HidingSpotInteractable>())
        {
            var data = new SerializedObject(spot); var leave = (Transform)data.FindProperty("exitPoint").objectReferenceValue;
            if (leave == null || Physics.CheckCapsule(leave.position + Vector3.up * .3f, leave.position + Vector3.up * 1.5f, .28f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) blockedSpots.Add(spot.name);
        }
        Need(blockedSpots.Count == 0, "Hiding exits blocked: " + string.Join("; ", blockedSpots));
        cc.enabled = true;
        Debug.Log("[Level 3 pickup visibility] PASSED: " + pickups.Length + " items have a connected, collision-free approach and clear view within 3.5 metres; all hiding exits clear.");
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
