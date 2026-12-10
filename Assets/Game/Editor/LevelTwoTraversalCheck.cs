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
public static class LevelTwoTraversalCheck
{
    const string Active = "LevelTwoTraversalCheck.Active";
    static readonly string[] Prefs = { LevelOneGame.SaveKeyForLevel(2), "NoWayOut.ActiveRunLevel", "HollowHalls.HasSave" };
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static NavMeshPath path;
    static int corner;
    static bool prepared, finished;
    static double deadline;
    static LevelTwoTraversalCheck() { EditorApplication.update += Tick; EditorApplication.playModeStateChanged += StateChanged; }
    public static void Run()
    {
        for (int i = 0; i < Prefs.Length; i++)
        {
            SessionState.SetBool(Active + i + ".has", PlayerPrefs.HasKey(Prefs[i]));
            SessionState.SetString(Active + i + ".value", i == 0 ? PlayerPrefs.GetString(Prefs[i], "") : PlayerPrefs.GetInt(Prefs[i]).ToString());
        }
        PlayerPrefs.SetString(Prefs[0], JsonUtility.ToJson(new LevelOneGame.RunSave { level = 2 }));
        RunSelection.AllowEditorDevelopmentRun(2);
        SessionState.SetBool(Active, true);
        EditorSceneManager.OpenScene(HollowHalls.Editor.LevelTwoInstaller.ScenePath);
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
                inventory.Add("l2.room101_key"); inventory.Add("l2.guidance_note"); inventory.Add("l2.deans_office_key"); inventory.Add("l2.second_floor_key");
                foreach (var door in UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None)) door.RestoreState(true, true);
                game.RecordEvent("l2.room101_exited"); game.RecordEvent("l2.deans_office_unlocked");
                Need(game.TryUnlockSecondFloor(), "Could not prepare the earned second-floor access state");
                game.GetComponentsInChildren<CodeLockInteractable>().Single(k => !k.FinishesRoute).TrySubmit("4320");
                foreach (var obstacle in UnityEngine.Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None)) obstacle.enabled = false;
                game.GetComponent<NavMeshSurface>().BuildNavMesh();
                Physics.SyncTransforms();
                CheckPickupsAndHiding(game);
                Need(NavMesh.SamplePosition(motor.transform.position, out var start, .5f, NavMesh.AllAreas), "Walking start missing from navigation");
                Need(NavMesh.SamplePosition(new Vector3(21.5f, 3.83f, 14.5f), out var target, .5f, NavMesh.AllAreas), "Upstairs walking goal missing");
                path = new NavMeshPath();
                Need(NavMesh.CalculatePath(start.position, target.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, "No complete staircase walking path");
                corner = 1; prepared = true; deadline = EditorApplication.timeSinceStartup + 120;
                Debug.Log("[Level 2 traversal] Starting collision-based walk from Room 101 through existing stairs; AI paused only in this traversal harness.");
            }
            Need(EditorApplication.timeSinceStartup < deadline, "Character could not physically follow the staircase route; stopped at " + motor.transform.position + " corner " + corner + "/" + path.corners.Length);
            if (corner >= path.corners.Length)
            {
                Need(motor.transform.position.y > 3.5f && game.HasEvent("l2.second_floor_entered"), "Walking did not reach the second floor");
                Debug.Log("[Level 2 traversal] PASSED: actual CharacterController walked from ground-floor Room 101 through the existing staircase to the second floor, without teleporting.");
                Finish(0); return;
            }
            var offset = path.corners[corner] - motor.transform.position;
            var flat = new Vector3(offset.x, 0, offset.z);
            if (flat.magnitude < .18f && Mathf.Abs(offset.y) < .4f) { corner++; return; }
            if (flat.magnitude > .01f) motor.transform.rotation = Quaternion.LookRotation(flat);
            typeof(FirstPersonMotor).GetMethod("MovePlayer", Private).Invoke(motor, new object[] { Vector2.up, false, 1f / 60f });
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
            var p = pickup.transform.position; float floor = p.y > 3 ? 3.79f : .01f;
            bool accessible = false;
            for (int ring = 0; ring < 4 && !accessible; ring++)
            for (int i = 0; i < 24 && !accessible; i++)
            {
                float a = i * Mathf.PI / 12; float radius = .8f + ring * .7f;
                var candidate = new Vector3(p.x + Mathf.Cos(a) * radius, floor, p.z + Mathf.Sin(a) * radius);
                if (!NavMesh.SamplePosition(candidate, out var stand, .25f, NavMesh.AllAreas) || Mathf.Abs(stand.position.y - floor) > .3f) continue;
                if (Physics.CheckCapsule(stand.position + Vector3.up * .3f, stand.position + Vector3.up * 1.5f, .28f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var route = new NavMeshPath();
                if (!NavMesh.CalculatePath(initial.position, stand.position, NavMesh.AllAreas, route) || route.status != NavMeshPathStatus.PathComplete) continue;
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
        Debug.Log("[Level 2 pickup visibility] PASSED: " + pickups.Length + " items have a connected, collision-free approach and clear view within 3.5 metres; all hiding exits clear.");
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
