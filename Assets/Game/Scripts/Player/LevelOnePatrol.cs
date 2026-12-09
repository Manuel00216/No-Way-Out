using UnityEngine;
using UnityEngine.AI;

namespace HollowHalls
{
    [RequireComponent(typeof(NavMeshAgent), typeof(AudioSource))]
    public sealed class LevelOnePatrol : MonoBehaviour
    {
        [SerializeField] Vector3[] patrolPoints;
        [SerializeField] Vector3 retreatPoint;
        [SerializeField] Transform leftArm;
        [SerializeField] Transform rightArm;
        [SerializeField, Min(1f)] float speedMultiplier = 1f;
        NavMeshAgent agent;
        AudioSource audioSource;
        AudioClip footstep;
        int station;
        float lastSeen = -100;
        float nextHit;
        float waitUntil;
        float nextPatrolRetry;
        float nextLeashCheck;
        float distanceWalked;
        Vector3 previousPosition;
        Vector3 lastKnown;
        bool outsideLeashCached;
        const float PatrolLeashDistance = 16f;
        bool departing;
        bool sawPlayerHide;
        public bool Chasing { get; private set; }
        public bool HasVisualTarget { get; private set; }
        public event System.Action AttackPerformed;
        public float SpeedMultiplier => speedMultiplier;
        [System.Serializable] public sealed class PatrolState
        {
            public string id;
            public Vector3 position, lastKnown, destination;
            public float yaw, seenAgo, hitIn, waitFor;
            public int station;
            public bool chasing, departing, sawHide, hasPath;
        }
        public PatrolState CaptureState() => new PatrolState { id = name, position = transform.position,
            yaw = transform.eulerAngles.y, station = station, lastKnown = lastKnown, chasing = Chasing,
            departing = departing, sawHide = sawPlayerHide, seenAgo = Time.time - lastSeen,
            hitIn = Mathf.Max(0, nextHit - Time.time), waitFor = Mathf.Max(0, waitUntil - Time.time),
            hasPath = agent != null && agent.isOnNavMesh && agent.hasPath,
            destination = agent != null && agent.isOnNavMesh && agent.hasPath ? agent.destination : transform.position };
        public void RestoreState(PatrolState state)
        {
            if (state == null || state.id != name || agent == null || !agent.isOnNavMesh) return;
            if (NavMesh.SamplePosition(state.position, out var hit, .65f, NavMesh.AllAreas)) agent.Warp(hit.position);
            transform.rotation = Quaternion.Euler(0, state.yaw, 0);
            station = Mathf.Clamp(state.station, 0, patrolPoints.Length - 1); lastKnown = state.lastKnown;
            Chasing = state.chasing; departing = state.departing; sawPlayerHide = state.sawHide;
            lastSeen = Time.time - state.seenAgo; nextHit = Time.time + state.hitIn; waitUntil = Time.time + state.waitFor;
            if (state.hasPath) agent.SetDestination(state.destination); else agent.ResetPath();
            previousPosition = transform.position; distanceWalked = 0;
        }
        public void AlertFinalReturn(Vector3 origin)
        {
            lastKnown = origin; lastSeen = Time.time; Chasing = true; departing = false;
            if (agent != null && agent.isOnNavMesh) { agent.isStopped = false; agent.SetDestination(origin); }
        }
        public void SetSpeedMultiplier(float multiplier) => speedMultiplier = Mathf.Max(1f, multiplier);

        public void Configure(Vector3[] points, Vector3 leavePoint, Transform armLeft, Transform armRight)
        { patrolPoints = points; retreatPoint = leavePoint; leftArm = armLeft; rightArm = armRight; }
        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            audioSource = GetComponent<AudioSource>();
            previousPosition = transform.position;
            var samples = new float[3528];
            var random = new System.Random(431);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / 22050f;
                samples[i] = (Mathf.Sin(t * 480f) * .3f + (float)(random.NextDouble() * 2 - 1) * .22f) * Mathf.Exp(-t * 38f);
            }
            footstep = AudioClip.Create("Concrete footsteps", samples.Length, 1, 22050, false);
            footstep.SetData(samples, 0);
        }
        public void LeaveIntroArea()
        {
            if (!agent.isOnNavMesh || sawPlayerHide) return;
            departing = true;
            Chasing = false;
            agent.speed = 2f * speedMultiplier;
            agent.SetDestination(retreatPoint);
        }
        void Update()
        {
            var game = LevelOneGame.Instance;
            if (game == null || !game.Ready || !agent.isOnNavMesh) return;
            var player = game.Player;
            if (game.IsNightmare && !game.GymUnlocked && game.IsGymArea(transform.position)) { agent.isStopped = true; return; }
            if (game.LevelNumber >= 3 && (transform.position.y > 6f && !game.ThirdFloorUnlocked ||
                transform.position.y > 3f && !game.SecondFloorUnlocked || transform.position.y < -.65f && !game.UndergroundUnlocked)) { agent.isStopped = true; return; }
            if (player.Paused || player.RunEnded || !game.HasEvent(game.Id("room101_exited")))
            { agent.isStopped = true; return; }
            agent.isStopped = false;

            if (Time.time >= nextLeashCheck)
            {
                outsideLeashCached = IsOutsidePatrolLeash(player.transform.position);
                nextLeashCheck = Time.time + .25f;
            }
            bool outsideLeash = outsideLeashCached;
            bool canSee = !outsideLeash && CanSeePlayer(player);
            HasVisualTarget = canSee;
            if (player.IsHiding && Time.time - lastSeen < .7f) sawPlayerHide = true;
            if (!player.IsHiding) sawPlayerHide = false;
            if (outsideLeash && Chasing)
            {
                Chasing = false;
                sawPlayerHide = false;
                int home = FindNearestReachablePatrolPoint(transform.position, out _);
                if (home >= 0)
                {
                    station = home;
                    agent.SetDestination(patrolPoints[station]);
                }
                waitUntil = Time.time + 1.5f;
            }
            if (canSee)
            {
                Chasing = true;
                departing = false;
                lastSeen = Time.time;
                lastKnown = player.transform.position;
            }
            if (Chasing)
            {
                agent.speed = 3.55f * speedMultiplier;
                agent.SetDestination(sawPlayerHide ? player.transform.position : lastKnown);
                if ((canSee || sawPlayerHide) && Vector3.Distance(transform.position, player.transform.position) < 1.3f && Time.time > nextHit)
                {
                    player.GetComponent<PlayerHealth>().ApplyDamage(35);
                    AttackPerformed?.Invoke();
                    nextHit = Time.time + 1.6f;
                    FindFirstObjectByType<ExplorationHUD>()?.SetMessage("You were hit. Break sight and find cover. H uses a medical supply.", 3f);
                    game.Save();
                }
                if (Time.time - lastSeen > 5f && !sawPlayerHide) { Chasing = false; waitUntil = Time.time + 1.5f; }
            }
            else if (departing)
            {
                if (!agent.pathPending && agent.remainingDistance < .6f)
                { departing = false; waitUntil = Time.time + 6f; }
            }
            else if (Time.time >= waitUntil)
            {
                agent.speed = 1.35f * speedMultiplier;
                if (patrolPoints.Length > 0 && !agent.pathPending && agent.hasPath &&
                    agent.pathStatus == NavMeshPathStatus.PathComplete && agent.remainingDistance < .6f)
                {
                    station = (station + 1) % patrolPoints.Length;
                    agent.SetDestination(patrolPoints[station]);
                    nextPatrolRetry = Time.time + 1f;
                }
                else if (patrolPoints.Length > 0 && !agent.pathPending &&
                    (!agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathInvalid ||
                     agent.pathStatus != NavMeshPathStatus.PathComplete && agent.remainingDistance < .65f) &&
                    Time.time >= nextPatrolRetry)
                {
                    // A closed floor gate produces a partial/no path. Wait at its reachable
                    // edge and retry the same stair waypoint after the player unlocks it.
                    agent.SetDestination(patrolPoints[station]);
                    nextPatrolRetry = Time.time + 1f;
                }
                // Running can be heard nearby, even outside the sight cone.
                var controller = player.GetComponent<CharacterController>();
                if (!outsideLeash && !player.IsHiding && controller.velocity.magnitude > 3.8f &&
                    Vector3.Distance(player.transform.position, transform.position) < 6f)
                    agent.SetDestination(player.transform.position);
            }

            distanceWalked += Vector3.Distance(transform.position, previousPosition);
            previousPosition = transform.position;
            if (distanceWalked > .85f)
            {
                distanceWalked = 0;
                audioSource.PlayOneShot(footstep, Chasing ? .8f : .55f);
            }
            float swing = agent.velocity.magnitude > .2f ? Mathf.Sin(Time.time * (Chasing ? 9f : 5f)) * 18f : 0;
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(swing, 0, -5);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-swing, 0, 5);
        }
        bool IsOutsidePatrolLeash(Vector3 position)
        {
            int nearest = FindNearestReachablePatrolPoint(position, out float distance);
            if (nearest >= 0) return distance > PatrolLeashDistance;
            float directDistance = float.PositiveInfinity;
            foreach (var point in patrolPoints) directDistance = Mathf.Min(directDistance, Vector3.Distance(position, point));
            return directDistance > PatrolLeashDistance;
        }
        int FindNearestReachablePatrolPoint(Vector3 origin, out float nearestDistance)
        {
            nearestDistance = float.PositiveInfinity;
            int nearest = -1;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(origin, patrolPoints[i], NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                float length = 0;
                var corners = path.corners;
                for (int c = 1; c < corners.Length; c++) length += Vector3.Distance(corners[c - 1], corners[c]);
                if (length >= nearestDistance) continue;
                nearestDistance = length;
                nearest = i;
            }
            return nearest;
        }
        bool CanSeePlayer(FirstPersonMotor player)
        {
            if (player.IsHiding && !sawPlayerHide) return false;
            var origin = transform.position + Vector3.up * 1.55f;
            var target = player.transform.position + Vector3.up * (player.IsHiding ? .65f : 1.2f);
            var offset = target - origin;
            if (offset.magnitude > 11f) return false;
            if (!Chasing && Vector3.Angle(transform.forward, offset) > 60f) return false;
            if (Physics.Raycast(origin, offset.normalized, out var hit, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponent<FirstPersonMotor>() == player;
            return true;
        }
        void OnDestroy() { if (footstep != null) Destroy(footstep); }
    }
}
