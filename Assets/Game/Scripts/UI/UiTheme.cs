using TMPro;
using UnityEngine;

namespace HollowHalls
{
    // Lets the in-game UI load the main menu's title font at run time (Resources/UiTheme.asset).
    public sealed class UiTheme : ScriptableObject
    {
        public TMP_FontAsset titleFont;
    }
}
