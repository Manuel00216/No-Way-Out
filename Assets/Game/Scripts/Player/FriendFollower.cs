using System.Collections.Generic;
using UnityEngine;

namespace HollowHalls
{
    // Ferdie on his feet: he walks where you walked, a couple of steps behind, so every door and
    // stair you can use he can use too. Cannibals pay him no attention, and he cannot block you.
    public sealed class FriendFollower : MonoBehaviour
    {
        const float Keep = 1.8f, Crumb = .3f, TooFar = 20f;

        readonly List<Vector3> path = new List<Vector3>();
        FirstPersonMotor player;
        CharacterFigure figure;
        Light glow;
        AudioSource steps;
        Vector3 lastFeet;
        float feetBelow, speed, walkTime, runTime, moving, running;
        float look, glance, nextGlance, crouch, point, pointUntil;
        Vector3 danger;
        bool visible = true;

        public bool Visible => visible;
        // Set while one of his own lines is playing.
        public bool Talking { get; set; }
        public float Crouched => crouch;

        // He swings round, looks and points.
        public void Point(Vector3 at)
        {
            danger = at;
            pointUntil = Time.time + 1.6f;
        }

        public void Setup(CharacterFigure walker)
        {
            figure = walker;
            if (figure != null) walkTime = figure.StillTime;
            // A faint light of his own, so he is not lost in the dark behind you.
            glow = new GameObject("Light on Ferdie").AddComponent<Light>();
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = new Vector3(0f, 2.05f, .55f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, .88f, .72f);
            glow.range = 2.4f;
            glow.intensity = .45f;
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            enabled = false;
        }

        // fromAfar: a loaded save, so he starts just behind you rather than where he stands.
        public void Begin(FirstPersonMotor motor, bool fromAfar)
        {
            player = motor;
            var body = player.GetComponent<CharacterController>();
            feetBelow = body != null ? body.center.y - body.height * .5f - body.skinWidth : 0f;
            lastFeet = Feet();
            path.Clear();
            transform.localScale = Vector3.one;
            if (fromAfar) Snap(lastFeet);
            glow.enabled = true;
            steps = gameObject.AddComponent<AudioSource>();
            steps.clip = Resources.Load<AudioClip>("Player/running");
            steps.loop = true;
            steps.playOnAwake = false;
            steps.spatialBlend = 1f;
            steps.minDistance = 1.5f;
            steps.volume = .35f;
            enabled = true;
        }

        Vector3 Feet() => player.transform.position + Vector3.up * feetBelow;

        void LateUpdate()
        {
            if (player == null) return;
            float delta = Time.deltaTime;
            if (player.Paused || player.RunEnded || delta <= 0f) { Quiet(); return; }
            // While you hide, he gets down where he is and keeps still.
            if (player.IsHiding)
            {
                Quiet();
                var gap = transform.position - player.transform.position;
                gap.y = 0f;
                Show(gap.sqrMagnitude > .8f);
                Stride(0f, delta);
                return;
            }

            var feet = Feet();
            bool jumped = (feet - lastFeet).sqrMagnitude > 9f;
            lastFeet = feet;
            if (jumped || Length(feet) > TooFar) Snap(feet);
            else if (path.Count == 0 || (feet - path[path.Count - 1]).sqrMagnitude > Crumb * Crumb) path.Add(feet);

            var from = transform.position;
            var apart = from - feet;
            float level = Mathf.Abs(apart.y);
            apart.y = 0f;
            float near = apart.magnitude;
            if (near < .8f && level < 1f)
            {
                // You walked into him: he steps out of the way.
                var away = near > .05f ? apart / near : -player.transform.forward;
                var to = new Vector3(feet.x, from.y, feet.z) + away * .85f;
                if (Clear(from, to)) transform.position = Vector3.MoveTowards(from, to, 3.5f * delta);
                path.Clear();
                speed = 0f;
            }
            else
            {
                // Close and in plain sight: no need to retrace your every step.
                if (near < Keep + .5f && level < .5f && Clear(from, feet)) path.Clear();
                float left = path.Count == 0 ? 0f : Length(feet) - Keep;
                float wanted = left > .05f ? Mathf.Clamp(1.4f + left * 2.2f, 1.4f, 6.5f) : 0f;
                speed = Mathf.MoveTowards(speed, wanted, 16f * delta);
                float stride = Mathf.Min(speed * delta, Mathf.Max(0f, left));
                while (stride > 0f && path.Count > 0)
                {
                    var next = path[0] - transform.position;
                    float far = next.magnitude;
                    if (far <= stride) { transform.position = path[0]; path.RemoveAt(0); stride -= far; }
                    else { transform.position += next / far * stride; stride = 0f; }
                }
            }
            // Never inside your eyes.
            Show(Vector3.Distance(transform.position, feet) > .45f);

            var moved = transform.position - from;
            moved.y = 0f;
            float pace = moved.magnitude / delta;
            var face = pace > .3f ? moved : (Time.time < pointUntil ? danger : feet) - transform.position;
            face.y = 0f;
            if (face.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(face), 540f * delta);
            Stride(pace, delta);

            bool pounding = visible && running > .5f && moving > .5f;
            if (pounding && !steps.isPlaying) steps.Play();
            else if (!pounding) Quiet();
        }

        // Moves his arms and legs for the pace he is going, then adds the small things people do.
        public void Stride(float pace, float delta)
        {
            if (figure == null) return;
            moving = Mathf.MoveTowards(moving, pace > .3f ? 1f : 0f, delta * 6f);
            running = Mathf.MoveTowards(running, pace > 3.6f ? 1f : 0f, delta * 5f);
            if (moving > 0f)
            {
                walkTime += delta * Mathf.Clamp(pace / 2f, .8f, 1.7f);
                runTime += delta * Mathf.Clamp(pace / 4.2f, .8f, 1.3f);
            }
            else walkTime = figure.StillTime;
            figure.Pose(walkTime, runTime, moving, running);
            Act(delta);
        }

        void Act(float delta)
        {
            bool hiding = player != null && player.IsHiding;
            bool pointing = Time.time < pointUntil;
            crouch = Mathf.MoveTowards(crouch, hiding ? 1f : 0f, delta * 3.5f);
            point = Mathf.MoveTowards(point, pointing && moving < .5f ? 1f : 0f, delta * 6f);
            // Where his head goes: at the danger, at you while he talks, all around while he waits.
            float goal = 0f;
            if (pointing) goal = Bearing(danger);
            else if (Talking && player != null) goal = Bearing(player.transform.position);
            else if (moving < .1f)
            {
                if (Time.time >= nextGlance)
                {
                    nextGlance = Time.time + Random.Range(1.1f, 2.6f);
                    glance = glance != 0f && Random.value < .35f ? 0f : Random.Range(35f, 70f) * (glance > 0f ? -1f : 1f);
                }
                // Not so far while he is shut in the closet.
                goal = player == null ? glance * .5f : glance;
            }
            look = Mathf.MoveTowards(look, Mathf.Clamp(goal, -75f, 75f), delta * 150f);
            // Breathing, faster when he is hiding from them.
            float breath = Mathf.Sin(Time.time * (hiding ? 4.4f : 2.3f));
            float nod = Talking ? Mathf.Sin(Time.time * 8f) * 4f : -breath;
            figure.Gesture(look, nod, breath * 2f + running * moving * 9f, 1f - moving, crouch, point, danger);
        }

        float Bearing(Vector3 at)
        {
            var to = at - transform.position;
            to.y = 0f;
            return Vector3.SignedAngle(transform.forward, to, Vector3.up);
        }

        float Length(Vector3 feet)
        {
            var at = transform.position;
            float sum = 0f;
            foreach (var point in path)
            {
                sum += Vector3.Distance(at, point);
                at = point;
            }
            return sum + Vector3.Distance(at, feet);
        }

        // Nothing solid between two spots, at chest height. You yourself do not count.
        bool Clear(Vector3 a, Vector3 b)
        {
            var start = a + Vector3.up;
            var way = b + Vector3.up - start;
            foreach (var hit in Physics.RaycastAll(start, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(player.transform)) return false;
            return true;
        }

        // Just behind you, wherever there is floor and nothing in between.
        void Snap(Vector3 feet)
        {
            path.Clear();
            speed = 0f;
            foreach (float turn in new[] { 180f, 145f, 215f, 90f, 270f, 0f })
            {
                var spot = feet + Quaternion.Euler(0f, turn, 0f) * player.transform.forward * 1.5f;
                if (!Clear(feet, spot) || !Physics.Raycast(spot + Vector3.up, Vector3.down, out var floor, 1.6f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                spot.y = floor.point.y;
                var look = feet - spot;
                look.y = 0f;
                transform.SetPositionAndRotation(spot, Quaternion.LookRotation(look));
                return;
            }
            transform.position = feet;
        }

        void Show(bool shown)
        {
            if (visible == shown) return;
            visible = shown;
            foreach (var part in GetComponentsInChildren<Renderer>(true)) part.enabled = shown;
            glow.enabled = shown;
        }

        void Quiet()
        {
            if (steps != null && steps.isPlaying) steps.Stop();
        }
    }
}
