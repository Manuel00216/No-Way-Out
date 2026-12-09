using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls
{
    // Drives an authored visual rig. Navigation remains responsible for root translation.
    [DisallowMultipleComponent]
    public sealed class CannibalAnimationDriver : MonoBehaviour
    {
        [SerializeField] Animator animator;
        NavMeshAgent agent;
        LevelOnePatrol patrol;
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int Search = Animator.StringToHash("Search");
        static readonly int Attack = Animator.StringToHash("Attack");
        public Animator Animator => animator;
        public void Configure(Animator value) { animator = value; animator.applyRootMotion = false; }
        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            agent = GetComponentInParent<NavMeshAgent>();
            patrol = GetComponentInParent<LevelOnePatrol>();
            if (animator != null) animator.applyRootMotion = false;
        }
        void OnEnable() { if (patrol != null) patrol.AttackPerformed += PlayAttack; }
        void OnDisable() { if (patrol != null) patrol.AttackPerformed -= PlayAttack; }
        void Update()
        {
            if (animator == null || agent == null) return; // The review scene supplies its own speed.
            var game = LevelOneGame.Instance;
            bool stopped = game != null && (game.Player.Paused || game.Player.RunEnded);
            animator.speed = stopped ? 0 : 1;
            if (stopped) return;
            float speed = agent.enabled && agent.isOnNavMesh && !agent.isStopped
                ? Vector3.ProjectOnPlane(agent.velocity, Vector3.up).magnitude : 0;
            animator.SetFloat(Speed, speed, .12f, Time.deltaTime);
            if (patrol != null) animator.SetBool(Search, patrol.Chasing && !patrol.HasVisualTarget && speed < .2f);
        }
        public void SetSearching(bool value)
        {
            if (animator != null) animator.SetBool(Search, value);
        }
        public void PlayAttack()
        {
            if (animator != null) animator.SetTrigger(Attack);
        }
    }
}
