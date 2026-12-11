using System;
using System.Linq;
using HollowHalls;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Clears objects left floating in the levels. Safe to run again, for example after rerunning a level installer.
public static class LooseObjectFix
{
    const string OldClue = "The ground side exit is sealed;";
    const string NewClue = "The ground floor exits are sealed;";
    static readonly Vector3 OnStockRoomDesk = new(22.30f, .80f, 46.10f);

    [MenuItem("No Way Out/Fix floating objects")]
    public static void Apply() => Debug.Log(Run());

    public static string Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play mode first.");
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty) throw new InvalidOperationException("Save or discard the changes in " + active.name + " first.");
        var back = active.path;
        var report = MoveNote("Assets/Game/Scenes/Level3Hard.unity") + "\n" +
            RemoveSideDoor("Assets/Game/Scenes/Level4Extreme.unity") + "\n" +
            RemoveSideDoor("Assets/Game/Scenes/Level5Nightmare.unity");
        if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back);
        return report;
    }

    static string MoveNote(string path)
    {
        var scene = EditorSceneManager.OpenScene(path);
        var note = UnityEngine.Object.FindObjectsByType<PickupInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(item => item.name == "Stock Room rope-use note");
        var from = note.transform.position;
        note.transform.position = OnStockRoomDesk;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return scene.name + ": rope-use note " + from.ToString("F2") + " -> " + OnStockRoomDesk.ToString("F2") + " (on the desk)";
    }

    // The loose side door and its hanging sign were left over from the old ground-floor exit.
    static string RemoveSideDoor(string path)
    {
        var scene = EditorSceneManager.OpenScene(path);
        var game = UnityEngine.Object.FindFirstObjectByType<LevelOneGame>(FindObjectsInactive.Include);
        var data = new SerializedObject(game);
        var doors = data.FindProperty("doors");
        var old = UnityEngine.Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(door => door.name.Contains("side exit hinge"));
        bool hadDoor = old != null;
        if (hadDoor)
        {
            for (int i = doors.arraySize - 1; i >= 0; i--)
                if (doors.GetArrayElementAtIndex(i).objectReferenceValue == old)
                {
                    doors.GetArrayElementAtIndex(i).objectReferenceValue = null;
                    doors.DeleteArrayElementAtIndex(i);
                }
            data.ApplyModifiedPropertiesWithoutUndo();
            UnityEngine.Object.DestroyImmediate(old.gameObject);
        }
        var signs = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<TMP_Text>(true))
            .Where(label => label.text.StartsWith("GROUND EXIT SEALED", StringComparison.Ordinal)).ToArray();
        foreach (var sign in signs) UnityEngine.Object.DestroyImmediate(sign.gameObject);

        int clues = 0;
        foreach (var pickup in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PickupInteractable>(true)))
        {
            var item = new SerializedObject(pickup);
            var property = item.GetIterator();
            while (property.NextVisible(true))
                if (property.propertyType == SerializedPropertyType.String && property.stringValue.Contains(OldClue))
                {
                    property.stringValue = property.stringValue.Replace(OldClue, NewClue);
                    clues++;
                }
            item.ApplyModifiedPropertiesWithoutUndo();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return scene.name + ": side door removed=" + hadDoor + ", signs removed=" + signs.Length + ", clues reworded=" + clues;
    }
}
