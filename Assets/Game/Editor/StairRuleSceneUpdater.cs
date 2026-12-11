using System;
using System.Collections.Generic;
using System.Linq;
using HollowHalls;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Levels 2-5: the Admission stair is open from the start, and the second-floor key opens the
// curved stair and one clue room. Updates the open gate's sign and the notes that mention the key.
// Safe to run more than once.
public static class StairRuleSceneUpdater
{
    const string OpenSign = "SECOND FLOOR OPEN\nTake the stairs up";

    static readonly (string scene, string room, string roomText)[] Levels =
    {
        ("Level2Medium", "Room 205", "Room 205"),
        ("Level3Hard", "High Sage Lab", "High Sage Lab"),
        ("Level4Extreme", "Library", "the Library"),
        ("Level5Nightmare", "Library", "the Library"),
    };

    static (string from, string to)[] Words(string room) => new[]
    {
        ("The separate second-floor key controls the stair barriers.",
            "The separate second-floor key opens Room 205 and the curved stair."),
        ("Press E at either stair barrier to unlock both approaches.",
            "It opens Room 205 and the curved stair. The stair across from Admission is already open."),
        ("Use the upstairs key at a glass stair barrier.",
            "Go up the open stair across from Admission; the upstairs key opens Room 205."),
        ("Dean's upstairs access key opens second-floor stair barriers;",
            "The upstairs access key opens the curved stair and one upstairs room;"),
        ("Second-floor access key found. Use it at a glass stair barrier.",
            "Second-floor access key found. It opens " + room + " upstairs and the curved stair."),
        ("Use it at either glass stair barrier.",
            "Go up the open stair across from Admission; the key opens High Sage Lab."),
        ("The tagged key on this desk opens both second-floor stair approaches.",
            "The tagged key on this desk opens High Sage Lab upstairs and the curved stair."),
        ("Use the upstairs key at either glass stair barrier.",
            "Go up the open stair across from Admission; the upstairs key opens the Library."),
    };

    [MenuItem("No Way Out/Apply stair and key rule")]
    public static void RunFromMenu() => Debug.Log(Run());

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
        return string.Join("\n", Levels.Select(level => Update(level.scene, level.room, level.roomText)));
    }

    static string Update(string name, string room, string roomText)
    {
        var scene = EditorSceneManager.OpenScene("Assets/Game/Scenes/" + name + ".unity", OpenSceneMode.Single);
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();

        var gate = all.FirstOrDefault(item => item.name == "Gate upstairs - admission stair");
        if (gate == null) throw new InvalidOperationException(name + ": the Admission stair gate is missing");
        foreach (var text in gate.GetComponentsInChildren<TMP_Text>(true)) text.text = OpenSign;

        var doors = all.Where(item => item.name.StartsWith("Door_L2_" + room + "_", StringComparison.Ordinal) &&
            item.GetComponent<SwingDoorInteractable>() != null).Select(item => item.name).ToArray();
        if (doors.Length == 0) throw new InvalidOperationException(name + ": no door found for " + room);

        int changed = 0;
        foreach (var pickup in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PickupInteractable>(true)))
        {
            var item = new SerializedObject(pickup);
            var property = item.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.String) continue;
                foreach (var (from, to) in Words(roomText))
                    if (property.stringValue.Contains(from))
                    {
                        property.stringValue = property.stringValue.Replace(from, to);
                        changed++;
                    }
            }
            item.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return name + ": open-stair sign set, clue doors " + string.Join(", ", doors) + ", notes changed " + changed;
    }
}
