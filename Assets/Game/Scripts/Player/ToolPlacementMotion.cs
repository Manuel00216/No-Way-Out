using UnityEngine;

namespace HollowHalls
{
    // Visual deployment only. The anchor's existing event remains the sole owner of access/save state.
    public sealed class ToolPlacementMotion : MonoBehaviour
    {
        Vector3 settledScale;
        Quaternion settledRotation;
        float elapsed;
        public bool IsAnimating { get; private set; }
        void Awake() { settledScale = transform.localScale; settledRotation = transform.localRotation; }
        public void Play() { elapsed = 0; IsAnimating = true; }
        void Update()
        {
            if (!IsAnimating || LevelOneGame.Instance?.Player.Paused == true) return;
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / .6f); float eased = t * t * (3 - 2 * t);
            transform.localScale = settledScale * Mathf.Lerp(.25f, 1, eased);
            transform.localRotation = settledRotation * Quaternion.Euler(0, 0, (1 - eased) * 15);
            if (t >= 1) { IsAnimating = false; transform.localScale = settledScale; transform.localRotation = settledRotation; }
        }
    }
}
