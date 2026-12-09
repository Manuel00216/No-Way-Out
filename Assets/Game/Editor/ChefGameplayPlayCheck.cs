using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace HollowHalls.Editor
{
    [InitializeOnLoad]
    public static class ChefGameplayPlayCheck
    {
        const string Key = "NoWayOut.ChefGameplayCheck";
        static readonly string[] Prefs = { LevelOneGame.SaveKey, "HollowHalls.HasSave", "NoWayOut.UnlockedLevel", "NoWayOut.ActiveRunLevel" };
        static int stage;
        static double deadline, since;
        static Vector3 initial, initialSecond, pausedPosition;
        static float pauseTime;
        static bool reportedSight;
        static int health;
        static ChefGameplayPlayCheck() { EditorApplication.update += Tick; }
        public static void Begin()
        {
            ChefGameplayInstaller.Install();
            for (int i = 0; i < Prefs.Length; i++)
            {
                SessionState.SetBool(Key + i + ".has", PlayerPrefs.HasKey(Prefs[i]));
                SessionState.SetString(Key + i + ".value", i == 0 ? PlayerPrefs.GetString(Prefs[i]) : PlayerPrefs.GetInt(Prefs[i]).ToString());
            }
            PlayerPrefs.DeleteKey(LevelOneGame.SaveKey); SessionState.SetBool(Key, true); EditorApplication.EnterPlaymode();
        }
        static void Place(FirstPersonMotor player, Vector3 position)
        {
            if (!NavMesh.SamplePosition(position, out var hit, .45f, NavMesh.AllAreas)) throw new Exception("Test position is off navigation.");
            var controller = player.GetComponent<CharacterController>(); controller.enabled = false;
            player.transform.position = hit.position + Vector3.up * .06f; controller.enabled = true;
            Physics.SyncTransforms();
        }
        static void PlaceInReachableSight(FirstPersonMotor player, LevelOnePatrol patrol)
        {
            var origin = patrol.transform.position;
            foreach (float radius in new[] { 4f, 3f, 2.2f })
                for (int i = 0; i < 16; i++)
                {
                    var direction = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                    if (!NavMesh.SamplePosition(origin + direction * radius, out var hit, .2f, NavMesh.AllAreas)) continue;
                    if (Mathf.Abs(hit.position.y - origin.y) > .2f || NavMesh.Raycast(origin, hit.position, out _, NavMesh.AllAreas)) continue;
                    var path = new NavMeshPath();
                    if (!NavMesh.CalculatePath(origin, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                    var delta = hit.position + Vector3.up * 1.25f - (origin + Vector3.up * 1.55f);
                    if (Physics.Raycast(origin + Vector3.up * 1.55f, delta.normalized, out var obstruction, delta.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                        && obstruction.collider.GetComponent<FirstPersonMotor>() != player) continue;
                    Place(player, hit.position);
                    patrol.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(hit.position - origin, Vector3.up));
                    Physics.SyncTransforms();
                    Debug.Log("[Chef fixture] Reachable visible chase target=" + hit.position + " distance=" + radius);
                    return;
                }
            throw new Exception("No directly reachable and visible chase fixture position.");
        }
        static void Tick()
        {
            if (!SessionState.GetBool(Key, false) || !EditorApplication.isPlaying) return;
            if (deadline == 0) deadline = EditorApplication.timeSinceStartup + 80;
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Chef gameplay check timed out at stage " + stage);
                var game = LevelOneGame.Instance; if (game == null || !game.Ready) return;
                var drivers = Object.FindObjectsByType<CannibalAnimationDriver>(FindObjectsSortMode.None);
                Need(drivers.Length == 2, "Both Level 1 cannibals must use the animated chef visual.");
                var driver = drivers.Single(d => d.GetComponentInParent<LevelOnePatrol>().name.StartsWith("Cannibal patrol 1 ", StringComparison.Ordinal));
                var second = drivers.Single(d => d != driver);
                var patrol = driver.GetComponentInParent<LevelOnePatrol>(); var agent = patrol.GetComponent<NavMeshAgent>();
                var player = game.Player; var animator = driver.Animator;
                // Hidden Editors can lose OS focus during startup, which pauses the
                // production motor. Keep this fixture running until its explicit pause case.
                if (stage != 4) player.SetPaused(false);
                if (stage == 0)
                {
                    Need(game.LevelNumber == 1 && player.Restrained && Vector3.Distance(player.transform.position, LevelOneGame.Room101Start) < .1f, "Normal Room 101 opening changed.");
                    Need(Object.FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None).Length == 2, "Enemy count changed.");
                    foreach (var visual in drivers)
                    {
                        Need(visual.GetComponentsInChildren<Collider>().Length == 0 && visual.GetComponentsInChildren<SkinnedMeshRenderer>().Length == 1, "Chef visual adds collision or has missing skin.");
                        Need(visual.GetComponentInParent<LevelOnePatrol>().GetComponentsInChildren<Renderer>().All(r => r.transform.IsChildOf(visual.transform) || !r.enabled), "A legacy mannequin is still visible.");
                    }
                    Object.FindFirstObjectByType<RestraintInteractable>().Interact(player.GetComponent<PlayerInventory>());
                    var inventory = player.GetComponent<PlayerInventory>();
                    Object.FindObjectsByType<PickupInteractable>(FindObjectsSortMode.None).Single(p => p.ItemId == "l1.room101_key").Interact(inventory);
                    Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None).First(d => d.name.StartsWith("Door_room101")).Interact(inventory);
                    game.RecordEvent("l1.room101_exited");
                    initial = patrol.transform.position; initialSecond = second.GetComponentInParent<LevelOnePatrol>().transform.position;
                    since = EditorApplication.timeSinceStartup; stage++; return;
                }
                if (stage == 1)
                {
                    if (EditorApplication.timeSinceStartup - since < 1.0) return;
                    Need(Vector3.Distance(initial, patrol.transform.position) > .2f && animator.GetFloat("Speed") > .5f, "Actual patrol does not drive walking animation.");
                    Need(Vector3.Distance(initialSecond, second.GetComponentInParent<LevelOnePatrol>().transform.position) > .2f && second.Animator.GetFloat("Speed") > .5f, "The second cannibal does not drive walking animation.");
                    Debug.Log("[Chef gameplay] PASS: approved Room 101 start, two collider-free chefs, no visible mannequins; actual navigation movement drives both walking animations.");
                    PlaceInReachableSight(player, patrol);
                    since = EditorApplication.timeSinceStartup; stage++; return;
                }
                if (stage == 2)
                {
                    if (!reportedSight && EditorApplication.timeSinceStartup - since > 1)
                    {
                        var offset = player.transform.position + Vector3.up * 1.2f - (patrol.transform.position + Vector3.up * 1.55f);
                        Physics.Raycast(patrol.transform.position + Vector3.up * 1.55f, offset.normalized, out var obstruction, offset.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        Debug.Log("[Chef fixture] player=" + player.transform.position + " enemy=" + patrol.transform.position + " sightHit=" + obstruction.collider?.name + " visible=" + patrol.HasVisualTarget + " chase=" + patrol.Chasing + " speed=" + agent.velocity.magnitude + " animation=" + animator.GetFloat("Speed"));
                        reportedSight = true;
                    }
                    if (!patrol.Chasing || agent.velocity.magnitude < 2.3f || animator.GetFloat("Speed") < 2.3f) return;
                    Debug.Log("[Chef gameplay] PASS: live sight detection and chase accelerate the actual chef and its locomotion controller.");
                    health = player.GetComponent<PlayerHealth>().CurrentHealth;
                    Place(player, patrol.transform.position + patrol.transform.forward * .95f);
                    since = EditorApplication.timeSinceStartup; stage++; return;
                }
                if (stage == 3)
                {
                    if (player.GetComponent<PlayerHealth>().CurrentHealth >= health || !animator.GetCurrentAnimatorStateInfo(0).IsName("Attack")) return;
                    Debug.Log("[Chef gameplay] PASS: real attack damage triggers the imported reaching animation.");
                    player.SetPaused(true); pausedPosition = patrol.transform.position; pauseTime = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                    since = EditorApplication.timeSinceStartup; stage++; return;
                }
                if (stage == 4)
                {
                    if (EditorApplication.timeSinceStartup - since < .3) return;
                    Need(Vector3.Distance(pausedPosition, patrol.transform.position) < .001f && Mathf.Abs(animator.GetCurrentAnimatorStateInfo(0).normalizedTime - pauseTime) < .001f, "Pause does not freeze the actual chef.");
                    Place(player, patrol.transform.position + patrol.transform.forward * 2.7f);
                    player.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(patrol.transform.position - player.transform.position, Vector3.up));
                    var camera = Camera.main; camera.transform.LookAt(patrol.transform.position + Vector3.up * 1.05f);
                    var light = player.GetComponentInChildren<Light>(); if (light != null) light.enabled = true;
                    var target = new RenderTexture(1280, 900, 24); target.Create();
                    RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target }); RenderTexture.active = target;
                    var image = new Texture2D(1280, 900, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1280, 900), 0, 0); image.Apply();
                    var folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "ChefGameplayReview"); Directory.CreateDirectory(folder);
                    File.WriteAllBytes(Path.Combine(folder, "chef-in-level1.png"), image.EncodeToPNG());
                    RenderTexture.active = null; target.Release(); Object.DestroyImmediate(image); Object.DestroyImmediate(target);
                    player.SetPaused(false);
                    Debug.Log("[Chef gameplay] PASSED: real Level 1 opening, existing patrol count/navigation, actual walk/chase/attack animation and pause. Review pose/light was not saved to the scene.");
                    Finish(0);
                }
            }
            catch (Exception error) { Debug.LogException(error); Finish(1); }
        }
        static void Need(bool value, string message) { if (!value) throw new Exception(message); }
        static void Finish(int code)
        {
            if (LevelOneGame.Instance != null) LevelOneGame.Instance.enabled = false;
            for (int i = 0; i < Prefs.Length; i++)
            {
                if (!SessionState.GetBool(Key + i + ".has", false)) PlayerPrefs.DeleteKey(Prefs[i]);
                else if (i == 0) PlayerPrefs.SetString(Prefs[i], SessionState.GetString(Key + i + ".value", ""));
                else PlayerPrefs.SetInt(Prefs[i], int.Parse(SessionState.GetString(Key + i + ".value", "0")));
            }
            PlayerPrefs.Save(); SessionState.SetBool(Key, false); EditorApplication.Exit(code);
        }
    }
}
