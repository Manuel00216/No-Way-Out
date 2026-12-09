using UnityEditor;

namespace HollowHalls.Editor
{
    // Preserve the existing menu entry while installing the current approved Easy route.
    public static class Phase2Installer
    {
        [MenuItem("No Way Out/Install Phase 2 Interactions")]
        public static void Install() => LevelOneInstaller.Install();

        [MenuItem("No Way Out/Validate Phase 2 Interactions")]
        public static void Validate() => LevelOneInstaller.Validate();
    }
}
