using UnityEngine;

namespace HollowHalls
{
    public sealed class NightmareViewMotion : MonoBehaviour
    {
        Transform target;
        float from, to, elapsed;
        public void Crouch(Transform view, float previous, float next)
        {
            target = view; from = previous; to = next; elapsed = 0;
            var position = target.localPosition; position.y = from; target.localPosition = position;
        }
        void LateUpdate()
        {
            if (target == null || GetComponent<FirstPersonMotor>().Paused) return;
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / .22f);
            var position = target.localPosition; position.y = Mathf.Lerp(from, to, t * t * (3 - 2 * t)); target.localPosition = position;
            if (t >= 1) target = null;
        }
    }
}
