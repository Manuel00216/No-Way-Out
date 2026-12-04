using TMPro;
using UnityEngine;

namespace HollowHalls
{
    public sealed class MenuTextLanguage : MonoBehaviour
    {
        [SerializeField] TMP_Text target;
        [SerializeField] string english;
        [SerializeField] string tagalog;

        public void Configure(TMP_Text label, string tagalogText)
        {
            target = label;
            english = label != null ? label.text : string.Empty;
            tagalog = tagalogText;
        }

        public void SetLanguage(int language)
        {
            if (target != null) target.text = language == 1 ? tagalog : english;
        }
    }
}
