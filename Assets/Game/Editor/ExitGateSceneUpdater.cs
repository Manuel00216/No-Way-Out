using System;
using System.Collections.Generic;
using System.Linq;
using HollowHalls;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Moves the final keypad of Levels 1-3 from the loose side-exit door to a stair gate and rewords the
// clues that pointed at the old door. Safe to run again, for example after rerunning a level installer.
public static class ExitGateSceneUpdater
{
    sealed class Plan
    {
        public string Scene, Gate, Keypad, Sign;
        public (string from, string to)[] Words;
    }

    static readonly Plan[] Plans =
    {
        new Plan
        {
            Scene = "Assets/Game/Scenes/Foundation.unity", Gate = "Gate upstairs - admission stair",
            Keypad = "stair gate keypad", Sign = "ENTER CODE TO GO UP",
            Words = new[]
            {
                ("The side exit follows the evacuation order", "The way up follows the evacuation order"),
                ("The keypad is at the ground-floor side exit.", "The keypad is at the stair gate across from Admission."),
            }
        },
        new Plan
        {
            Scene = "Assets/Game/Scenes/Level2Medium.unity", Gate = "Gate third floor - janitorial stair",
            Keypad = "stair gate keypad", Sign = "ENTER CODE TO GO UP",
            Words = new[]
            {
                ("The marked side exit is on the ground floor beside Registrar's curved stair.", "The marked keypad is upstairs, at the third-floor gate on the janitorial stair."),
                ("at the ground-floor side exit.", "at the third-floor gate on the janitorial stair."),
            }
        },
        new Plan
        {
            Scene = "Assets/Game/Scenes/Level3Hard.unity", Gate = "Gate underground - admission stair",
            Keypad = "basement gate keypad", Sign = "ENTER CODE TO GO DOWN",
            Words = new[]
            {
                ("Use the GROUND-FLOOR SIDE EXIT beside Registrar's curved staircase.", "Use the BASEMENT GATE keypad on the ground floor, in the stairwell across from Admission."),
                ("Registrar identifies the side exit.", "Registrar identifies the keypad."),
                ("Registrar side-exit directions", "Registrar exit directions"),
            }
        },
    };

    const string PostName = "Exit keypad post";

    public static string Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        var report = new System.Text.StringBuilder();
        foreach (var plan in Plans) report.AppendLine(Update(plan));
        return report.ToString();
    }

    static string Update(Plan plan)
    {
        var scene = EditorSceneManager.OpenScene(plan.Scene, OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var game = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>(FindObjectsInactive.Include);
        var gate = all.First(t => t.name == plan.Gate);
        var data = new SerializedObject(game);
        var keypad = (CodeLockInteractable)data.FindProperty("exitKeypad").objectReferenceValue;
        data.FindProperty("exitGate").objectReferenceValue = gate.gameObject;

        // The loose door is no longer part of the level.
        var lockData = new SerializedObject(keypad);
        var oldDoor = (SwingDoorInteractable)lockData.FindProperty("linkedDoor").objectReferenceValue;
        lockData.FindProperty("linkedDoor").objectReferenceValue = null;
        lockData.FindProperty("lockLabel").stringValue = plan.Keypad;
        lockData.ApplyModifiedPropertiesWithoutUndo();
        bool removedDoor = oldDoor != null;
        if (removedDoor)
        {
            var doors = data.FindProperty("doors");
            for (int i = doors.arraySize - 1; i >= 0; i--)
                if (doors.GetArrayElementAtIndex(i).objectReferenceValue == oldDoor)
                {
                    doors.GetArrayElementAtIndex(i).objectReferenceValue = null;
                    doors.DeleteArrayElementAtIndex(i);
                }
            UnityEngine.Object.DestroyImmediate(oldDoor.gameObject);
        }
        data.ApplyModifiedPropertiesWithoutUndo();

        // The gate faces the side with level floor, which is where the player stands.
        Physics.SyncTransforms();
        var centre = gate.position;
        float width = gate.lossyScale.x, bottom = centre.y - gate.lossyScale.y * .5f;
        var normal = gate.forward;
        if (Unevenness(centre, -normal, bottom) < Unevenness(centre, normal, bottom)) normal = -normal;
        float floor = Floor(centre + normal * .6f, bottom, out var found) ? Mathf.Clamp(found, bottom, bottom + .4f) : bottom + .1f;

        // Mount the keypad on the wall beside the gate, or on its own post where there is none.
        var oldPost = all.FirstOrDefault(t => t != null && t.name == PostName);
        if (oldPost != null) UnityEngine.Object.DestroyImmediate(oldPost.gameObject);
        var right = Vector3.Cross(Vector3.up, normal).normalized;
        var spot = Vector3.zero;
        var outward = normal;
        string mounted = null;
        keypad.gameObject.SetActive(false); // so a rerun doesn't mount it on itself
        Physics.SyncTransforms();
        foreach (var side in new[] { 1f, -1f })
        {
            var from = new Vector3(centre.x, floor + 1.35f, centre.z) + right * side * (width * .5f + .24f) + normal;
            if (Physics.Raycast(from, -normal, out var wall, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                Mathf.Abs(wall.distance - 1f) < .35f)
            {
                spot = wall.point + normal * .075f;
                mounted = "wall (" + wall.collider.name + ")";
                break;
            }
        }
        // Next best is a side wall that runs along the stairwell right at the gate's edge.
        if (mounted == null)
            foreach (var side in new[] { 1f, -1f })
            {
                var from = new Vector3(centre.x, floor + 1.35f, centre.z) + normal * .35f;
                if (!Physics.Raycast(from, right * side, out var wall, width * .5f + .35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    wall.distance < width * .5f - .2f || wall.collider.name.StartsWith("Door")) continue;
                outward = wall.normal;
                spot = wall.point + outward * .075f;
                mounted = "side wall (" + wall.collider.name + ")";
                break;
            }
        // Never on the gate itself: the keypad would be left in mid-air when the gate swings open.
        if (mounted == null)
            foreach (var side in new[] { 1f, -1f })
            {
                var at = new Vector3(centre.x, floor, centre.z) + right * side * (width * .5f + .2f) + normal * .22f;
                if (!Floor(at, bottom, out var ground) || Mathf.Abs(ground - floor) > .45f ||
                    Physics.CheckBox(new Vector3(at.x, floor + 1f, at.z), new Vector3(.1f, .7f, .1f), Quaternion.identity,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                spot = new Vector3(at.x, floor + 1.35f, at.z);
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                post.name = PostName;
                post.transform.position = new Vector3(at.x, (ground + floor + 1.2f) * .5f, at.z) - normal * .03f;
                post.transform.localScale = new Vector3(.08f, floor + 1.2f - ground, .08f);
                post.GetComponent<Renderer>().sharedMaterial = keypad.GetComponentInChildren<Renderer>(true).sharedMaterial;
                mounted = "new post";
                break;
            }
        if (mounted == null) throw new InvalidOperationException("No free place for the keypad beside " + plan.Gate);
        keypad.gameObject.SetActive(true);
        var facing = Quaternion.LookRotation(-outward);
        keypad.transform.SetPositionAndRotation(spot, facing);
        foreach (var digit in keypad.GetComponentsInChildren<TMP_Text>(true)) digit.transform.rotation = facing;

        // The old doorway's sign would float in the open; the gate's own sign explains the keypad.
        foreach (var sign in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true))
            .Where(label => label.text == "SIDE EXIT" || label.text == "EXIT CODE").ToArray())
            UnityEngine.Object.DestroyImmediate(sign.gameObject);

        // The level now finishes at the end of the stairs, so the old doorway finish zone goes.
        var zone = UnityEngine.Object.FindFirstObjectByType<Phase2ExitTrigger>(FindObjectsInactive.Include);
        if (zone != null) UnityEngine.Object.DestroyImmediate(zone.gameObject);

        foreach (var text in gate.GetComponentsInChildren<TMP_Text>(true))
            text.text = plan.Sign + "\nUse the keypad beside this gate";

        var used = new HashSet<string>();
        foreach (var pickup in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PickupInteractable>(true)))
        {
            var item = new SerializedObject(pickup);
            var property = item.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.String) continue;
                foreach (var (from, to) in plan.Words)
                    if (property.stringValue.Contains(from))
                    {
                        property.stringValue = property.stringValue.Replace(from, to);
                        used.Add(from);
                    }
            }
            item.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        var unused = plan.Words.Select(w => w.from).Where(from => !used.Contains(from)).ToArray();
        return scene.name + ": gate '" + plan.Gate + "' facing " + normal.ToString("F0") + ", keypad on " + mounted + " at " + spot.ToString("F2") +
            ", removed door=" + removedDoor + ", clue phrases replaced " + used.Count + "/" + plan.Words.Length +
            (unused.Length > 0 ? " (not found: " + string.Join(" | ", unused) + ")" : "");
    }

    static bool Floor(Vector3 point, float bottom, out float height)
    {
        bool hit = Physics.Raycast(new Vector3(point.x, bottom + 2.2f, point.z), Vector3.down, out var found, 6f,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        height = found.point.y;
        return hit;
    }

    static float Unevenness(Vector3 centre, Vector3 direction, float bottom)
    {
        float total = 0;
        foreach (var distance in new[] { .6f, 1.4f })
            total += Floor(centre + direction * distance, bottom, out var height) ? Mathf.Abs(height - bottom - .1f) : 6f;
        return total;
    }
}
