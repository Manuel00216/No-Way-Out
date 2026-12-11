using UnityEditor;
using UnityEditor.SceneManagement;

namespace HollowHalls.Editor
{
    // Pressing Play starts at the main menu, whichever scene is open for editing.
    // Tools that need the open scene set playModeStartScene to null just before playing.
    [InitializeOnLoad]
    public static class PlayFromMainMenu
    {
        const string Toggle = "No Way Out/Play Starts at Main Menu";
        const string Preference = "NoWayOut.PlayFromMainMenu";
        const string MainMenu = "Assets/Game/Scenes/MainMenu.unity";

        static PlayFromMainMenu()
        {
            EditorApplication.delayCall += Apply;
            EditorApplication.playModeStateChanged += state => { if (state == PlayModeStateChange.EnteredEditMode) Apply(); };
        }

        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorSceneManager.playModeStartScene = EditorPrefs.GetBool(Preference, true)
                ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenu) : null;
        }

        [MenuItem("No Way Out/Play Open Scene")]
        static void PlayOpenScene()
        {
            if (EditorApplication.isPlaying || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.playModeStartScene = null;
            EditorApplication.isPlaying = true;
        }

        [MenuItem(Toggle)]
        static void Switch()
        {
            EditorPrefs.SetBool(Preference, !EditorPrefs.GetBool(Preference, true));
            Apply();
        }

        [MenuItem(Toggle, true)]
        static bool Tick()
        {
            Menu.SetChecked(Toggle, EditorPrefs.GetBool(Preference, true));
            return true;
        }
    }
}
