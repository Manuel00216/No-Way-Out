using System;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowHalls.Editor
{
    public static class LevelContentAccessAudit
    {
        const string UnlockedLevelKey = "NoWayOut.UnlockedLevel";
        const string EditorOverrideKey = "NoWayOut.EditorLevelRunOverride";
        static readonly int[] ExpectedPatrolCounts = { 1, 2, 3, 4, 6 };

        [MenuItem("No Way Out/Validation/Audit Locked-Level Content")]
        public static void Audit()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before auditing level scenes.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string originalScenePath = SceneManager.GetActiveScene().path;
            bool hadUnlock = PlayerPrefs.HasKey(UnlockedLevelKey);
            int previousUnlock = PlayerPrefs.GetInt(UnlockedLevelKey, 1);
            bool hadOverride = EditorPrefs.HasKey(EditorOverrideKey);
            int previousOverride = EditorPrefs.GetInt(EditorOverrideKey, 0);

            try
            {
                EditorPrefs.DeleteKey(EditorOverrideKey);
                AuditSceneAccessMatrix();
                for (int level = 1; level <= 5; level++) AuditLevelScene(level);
                Debug.Log("[Level content audit] PASS: locked scenes are denied; each scene contains only its own level-prefixed gameplay IDs and approved cannibal count.");
            }
            finally
            {
                if (hadUnlock) PlayerPrefs.SetInt(UnlockedLevelKey, previousUnlock);
                else PlayerPrefs.DeleteKey(UnlockedLevelKey);
                PlayerPrefs.Save();
                if (hadOverride) EditorPrefs.SetInt(EditorOverrideKey, previousOverride);
                else EditorPrefs.DeleteKey(EditorOverrideKey);
                if (!string.IsNullOrWhiteSpace(originalScenePath) && System.IO.File.Exists(originalScenePath))
                    EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
        }

        static void AuditSceneAccessMatrix()
        {
            for (int unlocked = 1; unlocked <= 5; unlocked++)
            {
                PlayerPrefs.SetInt(UnlockedLevelKey, unlocked);
                for (int requested = 1; requested <= 5; requested++)
                {
                    bool allowed = RunSelection.CanLoadLevelScene(requested, LevelOneGame.SceneForLevel(requested));
                    Require(allowed == (requested <= unlocked), "Unlock level " + unlocked + " incorrectly " + (allowed ? "allows" : "blocks") + " level " + requested + ".");
                }
            }
            PlayerPrefs.SetInt(UnlockedLevelKey, 1);
            for (int requested = 2; requested <= 5; requested++)
                Require(!RunSelection.CanLoadLevelScene(requested, "WrongScene"), "A mismatched scene name was accepted for level " + requested + ".");
        }

        static void AuditLevelScene(int level)
        {
            string path = "Assets/Game/Scenes/" + LevelOneGame.SceneForLevel(level) + ".unity";
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var game = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>();
            Require(game != null && game.LevelNumber == level, "Wrong or missing level controller in " + path + ".");

            var patrols = game.GetComponentsInChildren<LevelOnePatrol>(true);
            Require(patrols.Length == ExpectedPatrolCounts[level - 1], "Wrong cannibal count in Level " + level + ": " + patrols.Length + ".");

            foreach (var pickup in UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (pickup == null || pickup.gameObject.scene != scene) continue;
                if (LevelOneGame.TryGetContentLevel(pickup.ItemId, out int ownerLevel))
                    Require(ownerLevel == level, "Level " + level + " scene contains pickup " + pickup.ItemId + " owned by Level " + ownerLevel + ".");
            }

            foreach (var component in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (component == null || component.gameObject.scene != scene) continue;
                var serialized = new SerializedObject(component);
                var property = serialized.GetIterator();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.String ||
                        !LevelOneGame.TryGetContentLevel(property.stringValue, out int ownerLevel)) continue;
                    Require(ownerLevel == level, "Level " + level + " scene contains " + component.GetType().Name + " reference " + property.stringValue + " owned by Level " + ownerLevel + ".");
                }
            }
        }

        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
