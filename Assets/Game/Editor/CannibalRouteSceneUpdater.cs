using System;
using System.Collections.Generic;
using System.Linq;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowHalls.Editor
{
    public static class CannibalRouteSceneUpdater
    {
        const float Second = 3.78f;
        const float Third = 7.28f;
        const float Parking = -2.85f;

        sealed class Route
        {
            public readonly string Name;
            public readonly Vector3 Spawn;
            public readonly Vector3[] Points;
            public Route(string name, Vector3 spawn, params Vector3[] points)
            { Name = name; Spawn = spawn; Points = points; }
        }

        sealed class Level
        {
            public readonly string Path;
            public readonly int Number;
            public readonly Route[] Routes;
            public Level(string path, int number, params Route[] routes)
            { Path = path; Number = number; Routes = routes; }
        }

        static readonly Level[] Plan =
        {
            new Level("Assets/Game/Scenes/Level2Medium.unity", 2,
                new Route("Level 2 curved stair patrol", new Vector3(11.82f,.05f,20.95f),
                    new Vector3(11.82f,0,20.95f), new Vector3(12.94f,Second,19.98f)),
                new Route("Level 2 admission stair patrol", new Vector3(9.28f,.05f,30.14f),
                    new Vector3(9.28f,0,30.14f), new Vector3(9.28f,Second,30.14f))),
            new Level("Assets/Game/Scenes/Level3Hard.unity", 3,
                new Route("Level 3 curved stair patrol", new Vector3(11.82f,.05f,20.95f),
                    new Vector3(11.82f,0,20.95f), new Vector3(12.94f,Second,19.98f), new Vector3(12.94f,Third,19.98f)),
                new Route("Level 3 admission stair patrol", new Vector3(9.28f,.05f,30.14f),
                    new Vector3(9.28f,0,30.14f), new Vector3(9.28f,Second,30.14f)),
                new Route("Level 3 janitorial stair patrol", new Vector3(38.65f,Second+.05f,21.6f),
                    new Vector3(38.65f,Second,21.6f), new Vector3(38.65f,Third,21.6f))),
            new Level("Assets/Game/Scenes/Level4Extreme.unity", 4,
                new Route("Level 4 curved stair patrol", new Vector3(11.82f,.05f,20.95f),
                    new Vector3(11.82f,0,20.95f), new Vector3(12.94f,Second,19.98f), new Vector3(12.94f,Third,19.98f)),
                new Route("Level 4 admission stair patrol", new Vector3(9.28f,.05f,30.14f),
                    new Vector3(9.28f,0,30.14f), new Vector3(9.28f,Second,30.14f)),
                new Route("Level 4 janitorial stair patrol", new Vector3(38.65f,Second+.05f,21.6f),
                    new Vector3(38.65f,Second,21.6f), new Vector3(38.65f,Third,21.6f)),
                new Route("Level 4 underground stair patrol", new Vector3(9.22f,.05f,33.06f),
                    new Vector3(9.22f,0,33.06f), new Vector3(9.22f,Parking,33.06f))),
            new Level("Assets/Game/Scenes/Level5Nightmare.unity", 5,
                new Route("Level 5 curved stair patrol", new Vector3(11.82f,.05f,20.95f),
                    new Vector3(11.82f,0,20.95f), new Vector3(12.94f,Second,19.98f), new Vector3(12.94f,Third,19.98f)),
                new Route("Level 5 admission stair patrol", new Vector3(9.28f,.05f,30.14f),
                    new Vector3(9.28f,0,30.14f), new Vector3(9.28f,Second,30.14f)),
                new Route("Level 5 janitorial stair patrol", new Vector3(38.65f,Second+.05f,21.6f),
                    new Vector3(38.65f,Second,21.6f), new Vector3(38.65f,Third,21.6f)),
                new Route("Level 5 underground stair patrol", new Vector3(9.22f,.05f,33.06f),
                    new Vector3(9.22f,0,33.06f), new Vector3(9.22f,Parking,33.06f)),
                new Route("Level 5 gym stair patrol", new Vector3(38.75f,Third,28.35f),
                    new Vector3(38.75f,Third,28.35f), new Vector3(33f,Third,38f)),
                new Route("Level 5 second floor roaming patrol", new Vector3(22,Second,17.5f),
                    new Vector3(22,Second,17.5f), new Vector3(12.94f,Second,19.98f),
                    new Vector3(38.65f,Second,21.6f), new Vector3(9.28f,Second,30.14f)))
        };

        [MenuItem("No Way Out/Campaign/Sync Saved Cannibal Routes and Counts")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before updating patrol scenes.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Level 1/Foundation is intentionally excluded here: Unity reports its
            // saved player component missing, so it needs a separate repair pass.
            var displayScene = EditorSceneManager.OpenScene("Assets/Game/Scenes/Level4Extreme.unity", OpenSceneMode.Single);
            var loadedByThisPass = new List<Scene>();
            var loaded = new Dictionary<Level, Scene>();
            try
            {
                foreach (var level in Plan)
                {
                    var scene = SceneManager.GetSceneByPath(level.Path);
                    if (!scene.IsValid() || !scene.isLoaded)
                    {
                        scene = EditorSceneManager.OpenScene(level.Path, OpenSceneMode.Additive);
                        loadedByThisPass.Add(scene);
                    }
                    loaded.Add(level, scene);
                }

                // Validate every source before changing any scene.
                foreach (var level in Plan)
                {
                    var scene = loaded[level];
                    var patrols = Components<LevelOnePatrol>(scene);
                    var game = Components<LevelOneGame>(scene).FirstOrDefault();
                    if (patrols.Length < level.Routes.Length)
                        throw new InvalidOperationException($"Level {level.Number} only has {patrols.Length} patrol objects; expected at least {level.Routes.Length}. Scene left unsaved.");
                    if (game == null || game.LevelNumber != level.Number)
                        throw new InvalidOperationException($"Level {level.Number} controller is missing or mismatched. Scene left unsaved.");
                }

                foreach (var level in Plan)
                {
                    var scene = loaded[level];
                    var patrols = Components<LevelOnePatrol>(scene).ToList();
                    var selected = new List<LevelOnePatrol>();
                    foreach (var route in level.Routes)
                    {
                        var patrol = patrols.OrderBy(p => Vector3.SqrMagnitude(p.transform.position - route.Spawn)).First();
                        patrols.Remove(patrol);
                        selected.Add(patrol);
                        Configure(patrol, route);
                    }

                    foreach (var extra in patrols) UnityEngine.Object.DestroyImmediate(extra.gameObject);
                    var game = Components<LevelOneGame>(scene).First();
                    var serializedGame = new SerializedObject(game);
                    var patrolArray = serializedGame.FindProperty("patrols");
                    patrolArray.arraySize = selected.Count;
                    for (int i = 0; i < selected.Count; i++) patrolArray.GetArrayElementAtIndex(i).objectReferenceValue = selected[i];
                    serializedGame.ApplyModifiedPropertiesWithoutUndo();
                    EditorSceneManager.MarkSceneDirty(scene);
                }

                foreach (var level in Plan)
                {
                    if (!EditorSceneManager.SaveScene(loaded[level], level.Path))
                        throw new InvalidOperationException("Unity failed to save " + level.Path);
                    Debug.Log($"[Cannibal route sync] Level {level.Number}: saved {level.Routes.Length} patrols with stair routes; structure untouched.");
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[Cannibal route sync] Saved Levels 2–5 at 2/3/4/6 patrols. Level 1/Foundation was left untouched for a separate player-scene repair.");
            }
            finally
            {
                foreach (var scene in loadedByThisPass)
                    if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                if (displayScene.IsValid() && displayScene.isLoaded) SceneManager.SetActiveScene(displayScene);
            }
        }

        static T[] Components<T>(Scene scene) where T : Component
        {
            if (!scene.IsValid() || !scene.isLoaded) return Array.Empty<T>();
            return scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
        }

        static void Configure(LevelOnePatrol patrol, Route route)
        {
            patrol.name = route.Name;
            patrol.transform.SetPositionAndRotation(route.Spawn, Quaternion.Euler(0, patrol.transform.eulerAngles.y, 0));
            var serialized = new SerializedObject(patrol);
            var points = serialized.FindProperty("patrolPoints");
            points.arraySize = route.Points.Length;
            for (int i = 0; i < route.Points.Length; i++) points.GetArrayElementAtIndex(i).vector3Value = route.Points[i];
            serialized.FindProperty("retreatPoint").vector3Value = route.Spawn;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
