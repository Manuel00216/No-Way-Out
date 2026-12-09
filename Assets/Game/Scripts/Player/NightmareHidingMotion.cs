using UnityEngine;

namespace HollowHalls
{
    public sealed class NightmareHidingMotion : MonoBehaviour
    {
        [SerializeField] Transform[] leaves;
        Quaternion[] closed;
        float elapsed = 1;
        public void Configure(Transform[] pivots) => leaves = pivots;
        void Awake()
        {
            closed = new Quaternion[leaves.Length]; for (int i = 0; i < leaves.Length; i++) closed[i] = leaves[i].localRotation;
        }
        public void Pulse() => elapsed = 0;
        void LateUpdate()
        {
            if (elapsed >= .65f || LevelOneGame.Instance?.Player.Paused == true) return;
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / .65f);
            for (int i = 0; i < leaves.Length; i++) leaves[i].localRotation = closed[i] * Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * Mathf.Sin(t * Mathf.PI) * 65, 0);
        }
    }
}
