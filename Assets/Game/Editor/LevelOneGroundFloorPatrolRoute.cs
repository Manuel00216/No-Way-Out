using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace HollowHalls.Editor
{
    public static partial class LevelOneInstaller
    {
        // Keep the existing stair-watch start and loop the Level 1 cannibal
        // through the ground-floor halls outside both computer labs.
        internal static Vector3[] GroundFloorHallPatrolPoints() => new[]
        {
            new Vector3(11.82f, 0f, 20.95f), // Curved-stair approach
            new Vector3(22f, 0f, 20f),       // Main hall
            new Vector3(22f, 0f, 10f),       // Main hall toward Lab 2
            new Vector3(22f, 0f, 7.5f),      // Hall outside Computer Lab 2
            new Vector3(22f, 0f, 13.5f),     // Main hall return
            new Vector3(22f, 0f, 26.4f),     // Cross hall
            new Vector3(9.28f, 0f, 30.14f),  // Admission-stair approach
            new Vector3(22f, 0f, 26.4f),     // Return to cross hall
            new Vector3(22f, 0f, 39.6f),     // Hall outside Computer Lab 1
            new Vector3(22f, 0f, 39.6f),     // Main hall return
            new Vector3(22f, 0f, 26.4f),     // Cross hall return
            new Vector3(11.82f, 0f, 20.95f)  // Complete the ground-floor loop
        };

        [MenuItem("No Way Out/Level 1/Update Ground-Floor Hall Patrol")]
        public static void UpdateGroundFloorHallPatrol()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play Mode before updating the Level 1 patrol route.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var originalScene = SceneManager.GetActiveScene();
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = false;
            try
            {
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                    openedHere = true;
                }
                if (SceneManager.GetActiveScene().handle != scene.handle && !SceneManager.SetActiveScene(scene))
                    throw new InvalidOperationException("Could not activate the saved Level 1 scene.");

                var roots = scene.GetRootGameObjects();
                var game = roots.SelectMany(root => root.GetComponentsInChildren<LevelOneGame>(true)).SingleOrDefault();
                if (game == null || game.LevelNumber != 1)
                    throw new InvalidOperationException("Foundation must contain exactly one Level 1 controller.");
                var patrols = roots.SelectMany(root => root.GetComponentsInChildren<LevelOnePatrol>(true)).ToArray();
                if (patrols.Length != 1)
                    throw new InvalidOperationException("Level 1 must retain its single existing cannibal.");
                if (game.GetComponent<NavMeshSurface>()?.navMeshData == null)
                    throw new InvalidOperationException("Foundation's baked navigation data is missing; no patrol changes were saved.");

                string[] requiredRooms = { "ComputerLab2_FormerRoom103", "ComputerLab1_ReferenceBlockout" };
                var sceneTransforms = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                foreach (var roomName in requiredRooms)
                    if (!sceneTransforms.Any(t => t.name == roomName))
                        throw new InvalidOperationException("Missing existing ground-floor room " + roomName + "; no patrol changes were saved.");

                var requested = GroundFloorHallPatrolPoints();
                var route = new Vector3[requested.Length];
                for (int i = 0; i < requested.Length; i++)
                {
                    if (!NavMesh.SamplePosition(requested[i], out var sampled, 2f, NavMesh.AllAreas) ||
                        Mathf.Abs(sampled.position.y - requested[i].y) > .7f)
                        throw new InvalidOperationException("Level 1 patrol waypoint is not on the ground-floor NavMesh: " + i + " at " + requested[i] + ". No changes were saved.");
                    route[i] = sampled.position;
                }

                for (int i = 0; i < route.Length; i++)
                {
                    var next = route[(i + 1) % route.Length];
                    var path = new NavMeshPath();
                    if (!NavMesh.CalculatePath(route[i], next, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        throw new InvalidOperationException("Cannibal cannot walk route leg " + i + " from " + route[i] + " to " + next + ". No patrol changes were saved.");
                }

                var patrol = patrols[0];
                var serialized = new SerializedObject(patrol);
                var points = serialized.FindProperty("patrolPoints");
                points.arraySize = route.Length;
                for (int i = 0; i < route.Length; i++) points.GetArrayElementAtIndex(i).vector3Value = route[i];
                serialized.FindProperty("retreatPoint").vector3Value = route[0];
                serialized.ApplyModifiedPropertiesWithoutUndo();
                patrol.name = "Cannibal patrol 1 (ground-floor hall patrol)";
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException("Unity could not save the Level 1 patrol route.");

                Debug.Log("[Level 1 patrol] PASS: the existing cannibal has a complete NavMesh loop along the halls outside Computer Labs 2 and 1 and the stair approach; only the patrol route was saved.");
            }
            finally
            {
                if (openedHere && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                if (originalScene.IsValid() && originalScene.isLoaded) SceneManager.SetActiveScene(originalScene);
            }
        }
    }
}
