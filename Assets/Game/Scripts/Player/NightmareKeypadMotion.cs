using System.Linq;
using TMPro;
using UnityEngine;

namespace HollowHalls
{
    public sealed class NightmareKeypadMotion : MonoBehaviour
    {
        Transform[] keys;
        Vector3[] original;
        TMP_Text screen;
        int pressed = -1;
        float elapsed;
        void Awake()
        { Bind(); }
        void Bind()
        {
            if(keys!=null)return;
            keys = GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("Raised keypad button ")).ToArray();
            original = keys.Select(k => k.localPosition).ToArray();
            screen = GetComponentsInChildren<TMP_Text>().FirstOrDefault(t => t.text == "----");
        }
        public void Press(int number, string entered)
        {
            Bind();
            ResetKeys(); pressed = System.Array.FindIndex(keys, t => t.name.EndsWith(" " + number)); elapsed = 0;
            if (screen != null) screen.text = entered.PadRight(4, '-');
        }
        public void Accepted() { if (screen != null) { screen.text = "OPEN"; screen.color = new Color(.2f, 1, .5f); } }
        public void RestoreState(bool unlocked)
        {
            Bind(); ResetKeys(); pressed=-1;
            if(screen!=null){screen.text=unlocked?"OPEN":"----";screen.color=unlocked?new Color(.2f,1,.5f):new Color(.9f,.93f,.91f);}
        }
        void ResetKeys() { for (int i = 0; i < keys.Length; i++) keys[i].localPosition = original[i]; }
        void Update()
        {
            if (pressed < 0 || LevelOneGame.Instance?.Player.Paused == true) return;
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / .16f);
            keys[pressed].localPosition = original[pressed] + transform.InverseTransformVector(transform.forward * .012f) * Mathf.Sin(t * Mathf.PI);
            if (t >= 1) { ResetKeys(); pressed = -1; }
        }
    }
}
