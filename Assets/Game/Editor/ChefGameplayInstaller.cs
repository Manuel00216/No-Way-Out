using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace HollowHalls.Editor
{
    public static class ChefGameplayInstaller
    {
        const string ScenePath = "Assets/Game/Scenes/Foundation.unity";
        const string PrefabPath = "Assets/Game/Characters/Chef/ChefCannibal.prefab";
        const string VisualName = "Chef cannibal visual";
        static readonly (string path, int level, int enemies)[] Scenes =
        {
            (ScenePath, 1, 2),
            ("Assets/Game/Scenes/Level2Medium.unity", 2, 3),
            ("Assets/Game/Scenes/Level3Hard.unity", 3, 4),
            ("Assets/Game/Scenes/Level4Extreme.unity", 4, 5),
            ("Assets/Game/Scenes/Level5Nightmare.unity", 5, 6)
        };
        [MenuItem("No Way Out/Characters/Install Chef in All Levels")]
        public static void Install()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before installing the chef.");
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) throw new InvalidOperationException("The verified chef character prefab is missing.");
            foreach (var entry in Scenes) InstallScene(entry.path, entry.level, entry.enemies, prefab);
            EditorSceneManager.OpenScene(ScenePath);
            Debug.Log("[Chef gameplay install] PASSED: all 20 existing cannibals across Levels 1-5 use the chef draft; no visible mannequin renderers remain.");
        }
        static void InstallScene(string path, int level, int enemies, GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var game = Object.FindFirstObjectByType<LevelOneGame>();
            Need(game != null && game.LevelNumber == level, "The approved route is required: " + path);
            var patrols = game.GetComponentsInChildren<LevelOnePatrol>(true);
            Need(patrols.Length == enemies, "Level " + level + " must retain its " + enemies + " existing cannibals.");
            var configurations = patrols.ToDictionary(p => p, p => EditorJsonUtility.ToJson(p));
            var agentConfigurations = patrols.ToDictionary(p => p, p => EditorJsonUtility.ToJson(p.GetComponent<NavMeshAgent>()));
            var routeConfiguration = EditorJsonUtility.ToJson(game);
            var semantics = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(m => m is Interactable || m is LevelOneEventTrigger || m is LevelOneDoorEvent || m is FirstPersonMotor)
                .ToDictionary(m => m, m => EditorJsonUtility.ToJson(m));
            var colliders = Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .ToDictionary(c => c, c => EditorJsonUtility.ToJson(c));
            var existing = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.GetComponentInParent<CannibalAnimationDriver>() == null)
                .ToDictionary(t => t, t => (t.position, t.rotation, t.lossyScale));
            foreach (var patrol in patrols)
            {
                EnsureVisual(patrol, prefab);
                EnsureVisual(patrol, prefab);
                Need(patrol.GetComponentsInChildren<CannibalAnimationDriver>(true).Length == 1, "Cannibal must have exactly one animated visual: " + patrol.name);
            }
            foreach (var entry in existing)
                Need(entry.Key != null && Vector3.Distance(entry.Value.position, entry.Key.position) < .0001f &&
                     Quaternion.Angle(entry.Value.rotation, entry.Key.rotation) < .01f && Vector3.Distance(entry.Value.lossyScale, entry.Key.lossyScale) < .0001f,
                     "Existing transform changed: " + entry.Key?.name);
            foreach (var entry in semantics) Need(entry.Key != null && EditorJsonUtility.ToJson(entry.Key) == entry.Value, "Interaction configuration changed: " + entry.Key?.name);
            foreach (var entry in colliders) Need(entry.Key != null && EditorJsonUtility.ToJson(entry.Key) == entry.Value, "Collider configuration changed: " + entry.Key?.name);
            foreach (var patrol in patrols)
                Need(EditorJsonUtility.ToJson(patrol) == configurations[patrol] && EditorJsonUtility.ToJson(patrol.GetComponent<NavMeshAgent>()) == agentConfigurations[patrol],
                     "Cannibal or navigation configuration changed: " + patrol.name);
            Need(EditorJsonUtility.ToJson(game) == routeConfiguration, "Objective configuration changed.");
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene, path);
            Debug.Log("[Chef gameplay install] PASS Level " + level + ": " + enemies + " animated chef visuals on the existing cannibals; " + existing.Count + " transforms, " + semantics.Count + " interactions and " + colliders.Count + " collider configurations preserved. Repeated installation creates no duplicate chef.");
        }
        static void EnsureVisual(LevelOnePatrol patrol, GameObject prefab)
        {
            var visual = patrol.transform.Find(VisualName);
            if (visual == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, patrol.transform);
                instance.name = VisualName; visual = instance.transform;
                visual.localPosition = Vector3.zero; visual.localRotation = Quaternion.identity; visual.localScale = Vector3.one;
            }
            Need(visual.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 1, "Chef skinned model is incomplete.");
            Need(visual.GetComponentsInChildren<Collider>(true).Length == 0, "Visual model must not introduce movement blockers.");
            foreach (var renderer in patrol.GetComponentsInChildren<Renderer>(true))
                if (!renderer.transform.IsChildOf(visual)) renderer.enabled = false;
            var gait = patrol.GetComponent<NightmareGait>(); if (gait != null) gait.enabled = false;
        }
        static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }

        [MenuItem("No Way Out/Characters/Play Level 1 With Chef")]
        public static void PlayGame() => LevelOneInstaller.PlayEasy();

        [MenuItem("No Way Out/Characters/Play Current Level With Chef")]
        public static void PlayCurrentGame()
        {
            if (EditorApplication.isPlaying) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var path = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (!Scenes.Any(entry => entry.path == path)) { PlayGame(); return; }
            EditorSceneManager.OpenScene(path);
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.isPlaying = true;
        }
    }
}
