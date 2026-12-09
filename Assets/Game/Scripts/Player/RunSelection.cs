using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HollowHalls
{
    public static class RunSelection
    {
        const string EditorRunOverrideKey = "NoWayOut.EditorLevelRunOverride";

        public static bool CanPlay(int level) => level == 1 || level >= 2 && level <= 5 && PlayerPrefs.GetInt("NoWayOut.UnlockedLevel", 1) >= level;

        public static bool CanLoadLevelScene(int level, string sceneName)
        {
            if (level < 1 || level > 5 || sceneName != LevelOneGame.SceneForLevel(level)) return false;
            bool editorOverride = false;
#if UNITY_EDITOR
            editorOverride = EditorPrefs.GetInt(EditorRunOverrideKey, 0) == level;
            EditorPrefs.DeleteKey(EditorRunOverrideKey);
#endif
            return CanPlay(level) || editorOverride;
        }

#if UNITY_EDITOR
        public static void AllowEditorDevelopmentRun(int level)
        {
            if (level >= 2 && level <= 5) EditorPrefs.SetInt(EditorRunOverrideKey, level);
        }
#endif

        public static int SavedLevel
        {
            get
            {
                int active = PlayerPrefs.GetInt("NoWayOut.ActiveRunLevel", 1);
                if (active >= 1 && active <= 5 && CanPlay(active) && PlayerPrefs.HasKey(LevelOneGame.SaveKeyForLevel(active))) return active;
                for (int level = 5; level >= 2; level--)
                    if (CanPlay(level) && PlayerPrefs.HasKey(LevelOneGame.SaveKeyForLevel(level))) return level;
                return PlayerPrefs.HasKey(LevelOneGame.SaveKey) ? 1 : 0;
            }
        }
    }
}
