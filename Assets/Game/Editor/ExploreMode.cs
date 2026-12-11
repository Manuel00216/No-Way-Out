using System.Linq;
using HollowHalls;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor only, never part of a build: walk through the whole building. Opens every gate and door,
// removes the cannibals and lights the rooms. Saved runs are put back when Play mode stops.
[InitializeOnLoad]
public static class ExploreMode
{
    const string Flag = "NoWayOut.Explore";
    static LevelOneGame prepared;
    static GameObject[] gates;

    static ExploreMode()
    {
        EditorApplication.update += Prepare;
        EditorApplication.playModeStateChanged += Finish;
    }

    static string[] RunKeys => Enumerable.Range(1, 5).Select(LevelOneGame.SaveKeyForLevel).ToArray();
    static readonly string[] NumberKeys = { "NoWayOut.ActiveRunLevel", "HollowHalls.HasSave" };

    [MenuItem("No Way Out/Explore the whole building")]
    public static void Begin()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Stop Play mode first."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (var key in RunKeys)
            SessionState.SetString(Flag + key, PlayerPrefs.HasKey(key) ? "1" + PlayerPrefs.GetString(key) : "0");
        foreach (var key in NumberKeys)
            SessionState.SetString(Flag + key, PlayerPrefs.HasKey(key) ? "1" + PlayerPrefs.GetInt(key) : "0");
        SessionState.SetString(Flag + "scene", EditorSceneManager.GetActiveScene().path);
        PlayerPrefs.SetInt("NoWayOut.UnlockedLevel", 5);
        // A clean Nightmare run always starts in Room 101.
        PlayerPrefs.DeleteKey(LevelOneGame.SaveKeyForLevel(5));
        PlayerPrefs.Save();
        // Nightmare is the level that contains every floor, the parking and the gym.
        EditorSceneManager.OpenScene("Assets/Game/Scenes/Level5Nightmare.unity");
        SessionState.SetBool(Flag, true);
        // Play normally boots from the main menu; this run starts in the level itself.
        EditorSceneManager.playModeStartScene = null;
        EditorApplication.isPlaying = true;
    }

    static void Prepare()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Flag, false)) return;
        var game = LevelOneGame.Instance;
        if (game == null || !game.Ready) return;
        if (game == prepared)
        {
            // The level's own rules can put a gate back, for example after a pickup.
            foreach (var gate in gates) if (gate != null && gate.activeSelf) gate.SetActive(false);
            return;
        }
        prepared = game;
        // No being caught, no being sent back downstairs, no timers.
        game.enabled = false;
        game.Player.Restrained = false;
        foreach (var item in Object.FindObjectsByType<RestraintInteractable>(FindObjectsSortMode.None)) item.gameObject.SetActive(false);
        foreach (var patrol in Object.FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None)) patrol.gameObject.SetActive(false);
        gates = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(box => box.name.StartsWith("Gate ")).Select(box => box.gameObject).ToArray();
        foreach (var door in Object.FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None)) door.UnlockAndOpen();
        // Boards and chains: keep them visible but let the player through.
        var obstructions = Object.FindObjectsByType<BoardObstructionInteractable>(FindObjectsSortMode.None).Cast<Component>()
            .Concat(Object.FindObjectsByType<NightmareObstruction>(FindObjectsSortMode.None));
        foreach (var collider in obstructions.SelectMany(item => item.GetComponentsInChildren<Collider>())) collider.enabled = false;

        var light = new GameObject("Explore light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = .8f;
        light.shadows = LightShadows.None;
        light.transform.rotation = Quaternion.Euler(55f, 35f, 0f);
        RenderSettings.fog = false;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.4f, .4f, .42f);
        Object.FindFirstObjectByType<ExplorationHUD>()?.SetMessage(
            "Explore mode: every gate and door is open. Click Unity's Play button again to stop.", 15f);
    }

    static void Finish(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Flag, false)) return;
        SessionState.SetBool(Flag, false);
        prepared = null;
        foreach (var key in RunKeys.Concat(NumberKeys))
        {
            var saved = SessionState.GetString(Flag + key, "0");
            if (saved == "0") PlayerPrefs.DeleteKey(key);
            else if (NumberKeys.Contains(key)) PlayerPrefs.SetInt(key, int.Parse(saved.Substring(1)));
            else PlayerPrefs.SetString(key, saved.Substring(1));
        }
        PlayerPrefs.Save();
        var scene = SessionState.GetString(Flag + "scene", "");
        if (!string.IsNullOrEmpty(scene)) EditorSceneManager.OpenScene(scene);
    }
}
