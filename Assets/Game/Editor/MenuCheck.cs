using System.Reflection;
using HollowHalls;
using UnityEngine.UI;

// Shared by the level play checks. Level cards stay clickable so locked levels can be viewed;
// what a lock disables is the PLAY LEVEL button.
internal static class MenuCheck
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    public static bool Playable(MainMenuController menu, int level)
    {
        typeof(MainMenuController).GetMethod("SelectLevel", Private).Invoke(menu, new object[] { level - 1, false });
        return ((Button)typeof(MainMenuController).GetField("levelPlayButton", Private).GetValue(menu)).interactable;
    }
}
