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
        [Tooltip("Tick for a male character. The current chef is female.")]
        [SerializeField] bool maleVoice;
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
        bool routeChecked;
        const float PatrolLeashDistance = 16f;
        bool departing;
        bool sawPlayerHide;
        bool wasHiding;
        bool investigating;
        float investigateUntil;
        float alarmedUntil;
        float stillSince;
        int headingStation = -1;
        bool roaming;
        Vector3 roamPoint;
        FloorPatrols.Route home;
        bool homeChecked;
        const float SearchSeconds = 10f;
        const float InvestigateSeconds = 8f;
        // How long the gym alarm and the final pursuit keep patrols coming from anywhere in the school.
        const float AlarmSeconds = 45f;
        const float PursuitSeconds = 30f;
        public bool Chasing { get; private set; }
        public bool HasVisualTarget { get; private set; }
        public bool Investigating => investigating && !Chasing;
        public event System.Action AttackPerformed;
        public float SpeedMultiplier => speedMultiplier;
        public bool MaleVoice => maleVoice;
        [System.Serializable] public sealed class PatrolState
        {
            public string id;
            public Vector3 position, lastKnown, destination;
            public float yaw, seenAgo, hitIn, waitFor;
            public int station;
            public bool chasing, departing, sawHide, hasPath, investigating;
            public float investigateFor, alarmFor;
        }
        public PatrolState CaptureState() => new PatrolState { id = name, position = transform.position,
            yaw = transform.eulerAngles.y, station = station, lastKnown = lastKnown, chasing = Chasing,
            departing = departing, sawHide = sawPlayerHide, seenAgo = Time.time - lastSeen,
            investigating = investigating, investigateFor = Mathf.Max(0, investigateUntil - Time.time),
            alarmFor = Mathf.Max(0, alarmedUntil - Time.time),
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
            if (state.hasPath && !IsOutsideBuilding(state.destination)) agent.SetDestination(state.destination); else agent.ResetPath();
            previousPosition = transform.position; distanceWalked = 0;
            investigating = state.investigating; investigateUntil = Time.time + state.investigateFor;
            alarmedUntil = Time.time + state.alarmFor;
            headingStation = -1; stillSince = Time.time; wasHiding = false; HasVisualTarget = false;
        }
        public void AlertFinalReturn(Vector3 origin)
        {
            if (IsOutsideBuilding(origin)) return;
            // A later last-seen time gives distant patrols long enough to get there before giving up.
            lastKnown = origin; lastSeen = Time.time + PursuitSeconds - SearchSeconds; Chasing = true; departing = false; investigating = false;
            alarmedUntil = Time.time + PursuitSeconds;
            if (agent != null && agent.isOnNavMesh) { agent.isStopped = false; agent.SetDestination(origin); }
        }
        // A noise loud enough for the whole school, such as the gym power alarm.
        public void HearAlarm(Vector3 origin)
        {
            if (Chasing || IsOutsideBuilding(origin)) return;
            lastKnown = origin; investigating = true; departing = false; roaming = false; waitUntil = Time.time;
            investigateUntil = alarmedUntil = Time.time + AlarmSeconds;
        }
        public void SetSpeedMultiplier(float multiplier) => speedMultiplier = Mathf.Max(1f, multiplier);

        public void Configure(Vector3[] points, Vector3 leavePoint, Transform armLeft, Transform armRight)
        { patrolPoints = points; retreatPoint = leavePoint; leftArm = armLeft; rightArm = armRight; }
        // Shifts waypoints (and a patrol standing on one) away from places it must not wait, such as inside a gate.
        public void StandClear(System.Func<Vector3, Vector3> adjust)
        {
            for (int i = 0; i < patrolPoints.Length; i++)
                if (!OnExposedStair(patrolPoints[i])) patrolPoints[i] = adjust(patrolPoints[i]);
            if (!OnExposedStair(retreatPoint)) retreatPoint = adjust(retreatPoint);
            if (agent == null || !agent.isOnNavMesh || OnExposedStair(transform.position)) return;
            var clear = adjust(transform.position);
            if (clear != transform.position) { agent.Warp(clear); previousPosition = clear; }
        }
        public static AudioClip FootstepClip()
        {
            var samples = new float[3528];
            var random = new System.Random(431);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / 22050f;
                samples[i] = (Mathf.Sin(t * 480f) * .3f + (float)(random.NextDouble() * 2 - 1) * .22f) * Mathf.Exp(-t * 38f);
            }
            var clip = AudioClip.Create("Concrete footsteps", samples.Length, 1, 22050, false);
            clip.SetData(samples, 0);
            return clip;
        }
        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            audioSource = GetComponent<AudioSource>();
            previousPosition = transform.position;
            footstep = FootstepClip();
            gameObject.AddComponent<CannibalVoice>();
            StairNavigation.Ensure(GetComponent<NavMeshAgent>().agentTypeID);
        }
        public void LeaveIntroArea()
        {
            // A patrol that watched the player get in does not walk away.
            if (!agent.isOnNavMesh || sawPlayerHide || HasVisualTarget) return;
            departing = true;
            Chasing = false;
            investigating = false;
            headingStation = -1;
            agent.speed = 2f * speedMultiplier;
            int home = IsOutsideBuilding(retreatPoint) ? FindNearestReachablePatrolPoint(transform.position, out _) : -1;
            if (home >= 0) agent.SetDestination(patrolPoints[home]);
            else if (!IsOutsideBuilding(retreatPoint)) agent.SetDestination(retreatPoint);
            else agent.ResetPath();
        }
        // Gives this cannibal its own floor's halls, moving it there if it is elsewhere or on the stairs.
        void TakeFloor(Vector3 playerPosition)
        {
            homeChecked = true;
            var route = FloorPatrols.For(name);
            var points = FloorPatrols.Walkable(route);
            if (points.Length < 2) { Debug.LogWarning(name + ": its floor has no walkable route; keeping the saved one."); return; }
            home = route;
            patrolPoints = points;
            retreatPoint = points[0];
            station = 0;
            headingStation = -1;
            if (Mathf.Abs(transform.position.y - route.Floor) < 1f && !FloorPatrols.NearStairs(transform.position)) return;
            int farthest = 0;
            for (int i = 1; i < points.Length; i++)
                if ((points[i] - playerPosition).sqrMagnitude > (points[farthest] - playerPosition).sqrMagnitude) farthest = i;
            agent.Warp(points[farthest]);
            agent.ResetPath();
            station = farthest;
            previousPosition = transform.position;
        }
        // A normal chase stays on the cannibal's own floor. Alarms still bring it anywhere.
        bool OffMyFloor(LevelOneGame game, Vector3 position) =>
            home != null && (Mathf.Abs(position.y - home.Floor) > 1.2f || home.Gym && !game.IsGymArea(position));
        void Update()
        {
            var game = LevelOneGame.Instance;
            if (game == null || !game.Ready || !agent.isOnNavMesh) return;
            if (!homeChecked) TakeFloor(game.Player.transform.position);
            if (!routeChecked && patrolPoints.Length > 0)
            {
                routeChecked = true;
                if (NextIndoorStation(0) < 0)
                {
                    // Older scenes place the curved-stair guard entirely outdoors.
                    patrolPoints = new[] { new Vector3(22f, 0f, 20f), new Vector3(22f, 0f, 26.4f) };
                    retreatPoint = patrolPoints[0];
                    station = 0;
                }
            }
            if (IsOutsideBuilding(transform.position))
            {
                int indoorStation = FindNearestReachablePatrolPoint(transform.position, out _);
                Vector3 safePosition = indoorStation >= 0 ? patrolPoints[indoorStation] : new Vector3(22f, 0f, 20f);
                if (NavMesh.SamplePosition(safePosition, out var safe, 1f, NavMesh.AllAreas) &&
                    !IsOutsideBuilding(safe.position))
                {
                    station = indoorStation >= 0 ? indoorStation : NextIndoorStation(0);
                    agent.Warp(safe.position);
                    agent.ResetPath();
                    Chasing = false;
                    departing = false;
                    investigating = false;
                    headingStation = -1;
                    waitUntil = Time.time;
                }
            }
            var player = game.Player;
            // A cannibal with its own floor keeps walking there even while the player cannot get in.
            if (home == null && (game.IsNightmare && !game.GymUnlocked && game.IsGymArea(transform.position) ||
                game.LevelNumber >= 3 && (transform.position.y > 6f && !game.ThirdFloorUnlocked ||
                transform.position.y > 3f && !game.SecondFloorUnlocked || transform.position.y < -.65f && !game.UndergroundUnlocked)))
            { agent.isStopped = true; return; }
            // Only the ground floor waits for the player to leave Room 101.
            if (player.Paused || player.RunEnded ||
                (home == null || Mathf.Abs(home.Floor) < 1f) && !game.HasEvent(game.Id("room101_exited")))
            { agent.isStopped = true; return; }
            agent.isStopped = false;

            if (Time.time >= nextLeashCheck)
            {
                outsideLeashCached = IsOutsideBuilding(player.transform.position) ||
                                     OffMyFloor(game, player.transform.position) ||
                                     IsOutsidePatrolLeash(player.transform.position);
                nextLeashCheck = Time.time + .25f;
            }
            // The leash keeps a local chase local; an alarm overrides it indoors.
            bool outsideLeash = outsideLeashCached &&
                (Time.time >= alarmedUntil || IsOutsideBuilding(player.transform.position));
            // Hiding counts as witnessed only if this patrol could see the player as they got in.
            // HasVisualTarget still holds the previous frame's sight at this point.
            if (player.IsHiding && !wasHiding && HasVisualTarget)
            {
                sawPlayerHide = true;
                nextHit = Mathf.Max(nextHit, Time.time + 1.5f);
            }
            if (!player.IsHiding) sawPlayerHide = false;
            wasHiding = player.IsHiding;
            bool canSee = !outsideLeash && CanSeePlayer(player);
            HasVisualTarget = canSee;
            if (outsideLeash && Chasing) GiveUp();
            if (canSee)
            {
                Chasing = true;
                departing = false;
                investigating = false;
                lastSeen = Time.time;
                lastKnown = player.transform.position;
            }
            if (Chasing)
            {
                // Only ever head for where the player was last seen, never their live position.
                agent.speed = 3.55f * speedMultiplier;
                agent.SetDestination(lastKnown);
                headingStation = -1;
                roaming = false;
                bool inReach = canSee && Vector3.Distance(transform.position, player.transform.position) < 1.3f;
                // A witnessed hiding place is searched when the patrol gets to it; walls and doors still protect.
                bool pulledOut = sawPlayerHide && IsAt(lastKnown, 1.3f) && ClearLine(lastKnown) &&
                                 Vector3.Distance(transform.position, player.transform.position) < 2.5f;
                if ((inReach || pulledOut) && Time.time > nextHit)
                {
                    game.LastAttacker = this;
                    player.GetComponent<PlayerHealth>().ApplyDamage(35);
                    AttackPerformed?.Invoke();
                    nextHit = Time.time + 1.6f;
                    FindFirstObjectByType<ExplorationHUD>()?.SetMessage("You were hit. Break sight and find cover. H uses a medical supply.", 3f);
                    game.Save();
                }
                if (!canSee && IsAt(lastKnown, .8f)) LookAround();
                if (!canSee && Time.time - lastSeen > SearchSeconds) GiveUp();
            }
            else if (departing)
            {
                if (!agent.pathPending && agent.remainingDistance < .6f)
                { departing = false; waitUntil = Time.time + 6f; }
            }
            else
            {
                // Running can be heard nearby, even outside the sight cone.
                var controller = player.GetComponent<CharacterController>();
                if (!outsideLeash && !player.IsHiding && controller.velocity.magnitude > 3.8f &&
                    Vector3.Distance(player.transform.position, transform.position) < 6f)
                {
                    investigating = true;
                    investigateUntil = Mathf.Max(investigateUntil, Time.time + InvestigateSeconds);
                    lastKnown = player.transform.position;
                    waitUntil = Time.time;
                }
                if (investigating)
                {
                    agent.speed = 2f * speedMultiplier;
                    agent.SetDestination(lastKnown);
                    headingStation = -1;
                    roaming = false;
                    if (IsAt(lastKnown, .8f)) LookAround();
                    if (Time.time >= investigateUntil) { investigating = false; waitUntil = Time.time + 1f; }
                }
                else if (Time.time >= waitUntil) Patrol();
                else stillSince = Time.time;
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
        void Patrol()
        {
            if (patrolPoints.Length == 0 || agent.pathPending) return;
            agent.speed = 1.35f * speedMultiplier;
            if (station < 0) station = NextIndoorStation(0);
            if (station < 0) return;
            if (agent.velocity.sqrMagnitude > .01f) stillSince = Time.time;
            bool stuck = Time.time - stillSince > 3f;
            if (roaming)
            {
                if (!stuck && !IsAt(roamPoint, agent.stoppingDistance + .35f)) return;
                roaming = false;
                headingStation = -1;
                stillSince = Time.time;
                stuck = false;
            }
            // Arrival is measured from the waypoint: the agent drops its path once it gets there.
            if (IsAt(patrolPoints[station], agent.stoppingDistance + .35f) || stuck)
            {
                station = NextIndoorStation((station + 1) % patrolPoints.Length);
                headingStation = -1;
                stillSince = Time.time;
                // Standing still means a closed gate: pace the area, then try the route again.
                // Otherwise it sometimes turns aside to search nearby before moving on.
                if ((stuck || Random.value < .35f) && TryRoam()) return;
            }
            if (station >= 0 && (headingStation != station || !agent.hasPath && Time.time >= nextPatrolRetry))
            {
                agent.SetDestination(patrolPoints[station]);
                headingStation = station;
                nextPatrolRetry = Time.time + 1f;
            }
        }
        bool TryRoam()
        {
            var path = new NavMeshPath();
            for (int attempt = 0; attempt < 16; attempt++)
            {
                var offset = Random.insideUnitCircle * 7f;
                if (!NavMesh.SamplePosition(transform.position + new Vector3(offset.x, 0, offset.y), out var hit, .8f, NavMesh.AllAreas) ||
                    Mathf.Abs(hit.position.y - transform.position.y) > .5f || IsAt(hit.position, 2.5f) || IsOutsideBuilding(hit.position) ||
                    FloorPatrols.NearStairs(hit.position) || home != null && home.Gym && !LevelOneGame.Instance.IsGymArea(hit.position) ||
                    !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                roaming = true;
                roamPoint = hit.position;
                headingStation = -1;
                agent.SetDestination(roamPoint);
                return true;
            }
            return false;
        }
        void GiveUp()
        {
            Chasing = false;
            sawPlayerHide = false;
            investigating = false;
            headingStation = -1;
            roaming = false;
            int home = FindNearestReachablePatrolPoint(transform.position, out _);
            if (home >= 0) station = home;
            agent.ResetPath();
            waitUntil = Time.time + 1.5f;
        }
        bool IsAt(Vector3 point, float range)
        {
            var offset = point - transform.position;
            return Mathf.Abs(offset.y) < 1f && new Vector2(offset.x, offset.z).magnitude < range;
        }
        void LookAround() => transform.Rotate(0, 100f * Time.deltaTime, 0);
        bool ClearLine(Vector3 point) =>
            !Physics.Linecast(transform.position + Vector3.up * 1.2f, point + Vector3.up, out var hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
            hit.collider.GetComponent<FirstPersonMotor>() != null || hit.transform.IsChildOf(transform);
        bool IsOutsidePatrolLeash(Vector3 position)
        {
            int nearest = FindNearestReachablePatrolPoint(position, out float distance);
            if (nearest >= 0) return distance > PatrolLeashDistance;
            float directDistance = float.PositiveInfinity;
            foreach (var point in patrolPoints) directDistance = Mathf.Min(directDistance, Vector3.Distance(position, point));
            return directDistance > PatrolLeashDistance;
        }
        // The registrar's curved stair is exposed on every level.
        static bool OnExposedStair(Vector3 position) =>
            position.x >= 11.2f && position.x <= 13.5f &&
            position.z >= 19.3f && position.z <= 21.4f &&
            position.y >= -.5f && position.y <= 9.5f;
        static bool IsOutsideBuilding(Vector3 position)
        {
            if (OnExposedStair(position)) return true;
            if (position.y < -.5f || position.y > 2.5f) return false;
            bool foundCourtyard = false;
            foreach (var hit in Physics.RaycastAll(position + Vector3.up * .8f, Vector3.down, 4f,
                         Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.name == "Courtyard") foundCourtyard = true;
                if (hit.collider.name != "Floor") continue;
                for (var parent = hit.collider.transform.parent; parent != null; parent = parent.parent)
                    if (parent.name.StartsWith("Hallway_") || parent.name.StartsWith("Room_")) return false;
            }
            return foundCourtyard;
        }
        int NextIndoorStation(int start)
        {
            for (int offset = 0; offset < patrolPoints.Length; offset++)
            {
                int index = (Mathf.Max(0, start) + offset) % patrolPoints.Length;
                if (!IsOutsideBuilding(patrolPoints[index])) return index;
            }
            return -1;
        }
        int FindNearestReachablePatrolPoint(Vector3 origin, out float nearestDistance)
        {
            nearestDistance = float.PositiveInfinity;
            int nearest = -1;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (IsOutsideBuilding(patrolPoints[i])) continue;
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
            if (player.IsHiding) return false;
            var origin = transform.position + Vector3.up * 1.55f;
            var target = player.transform.position + Vector3.up * 1.2f;
            var offset = target - origin;
            if (offset.magnitude > 11f) return false;
            // All-round awareness lasts only briefly after losing sight; after that it has to look.
            bool alert = Chasing && Time.time - lastSeen < 1.5f;
            if (!alert && Vector3.Angle(transform.forward, offset) > 60f) return false;
            if (Physics.Raycast(origin, offset.normalized, out var hit, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return hit.collider.GetComponent<FirstPersonMotor>() == player;
            return true;
        }
        void OnDestroy() { if (footstep != null) Destroy(footstep); }
    }
}
