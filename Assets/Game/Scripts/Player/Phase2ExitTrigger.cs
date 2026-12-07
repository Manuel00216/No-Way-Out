using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class Phase2ExitTrigger : MonoBehaviour
    {
        [SerializeField] Phase2Route route;
        public void Configure(Phase2Route value) => route = value;
        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<FirstPersonMotor>() != null && route != null) route.CompleteEscape();
        }
    }
}
