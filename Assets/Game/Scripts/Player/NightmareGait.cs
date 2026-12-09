using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls
{
    public sealed class NightmareGait : MonoBehaviour
    {
        [SerializeField] Transform leftLeg, rightLeg;
        public void Configure(Transform left, Transform right) { leftLeg = left; rightLeg = right; }
        void LateUpdate()
        {
            var game = LevelOneGame.Instance; var agent = GetComponent<NavMeshAgent>();
            if (game == null || game.Player.Paused || game.Player.RunEnded) return;
            float swing = agent != null && !agent.isStopped && agent.velocity.magnitude > .15f ? Mathf.Sin(Time.time * (GetComponent<LevelOnePatrol>().Chasing ? 9 : 5)) * 21 : 0;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
        }
    }
}
