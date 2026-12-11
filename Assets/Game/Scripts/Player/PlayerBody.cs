using UnityEngine;

namespace HollowHalls
{
    // What you see of yourself when you look down: your uniform, walking and running with you.
    public sealed class PlayerBody : MonoBehaviour
    {
        const float Back = .27f;   // the body sits behind the eyes, so the camera is never inside it

        FirstPersonMotor motor;
        FirstPersonHands hands;
        CharacterFigure figure;
        Vector3 last;
        float walkTime, runTime, moving, running, nextLook;
        bool videoPlaying;

        public bool Shown => figure != null && figure.gameObject.activeSelf;

        void Start()
        {
            motor = GetComponent<FirstPersonMotor>();
            // No head: the camera is the head.
            figure = CharacterFigure.Create(CharacterChoice.Index, false, transform);
            if (figure == null) return;
            figure.name = "Your body";
            var controller = GetComponent<CharacterController>();
            float feet = controller != null ? controller.center.y - controller.height * .5f - controller.skinWidth : 0f;
            figure.transform.localPosition = new Vector3(0f, feet, -Back);
            walkTime = figure.StillTime;
            last = transform.position;
        }

        void LateUpdate()
        {
            if (figure == null) return;
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + .2f;
                videoPlaying = FindFirstObjectByType<OpeningVideo>() != null;
            }
            bool show = !videoPlaying && !motor.IsHiding && !motor.Restrained && !motor.RunEnded;
            if (figure.gameObject.activeSelf != show) figure.gameObject.SetActive(show);

            float delta = Time.deltaTime;
            var step = transform.position - last;
            last = transform.position;
            if (!show || delta <= 0f) return;
            float speed = new Vector2(step.x, step.z).magnitude / delta;
            // A jump to another spot is not running.
            if (speed > 12f) speed = 0f;
            moving = Mathf.MoveTowards(moving, speed > .35f ? 1f : 0f, delta * 6f);
            running = Mathf.MoveTowards(running, speed > 3.9f ? 1f : 0f, delta * 5f);
            if (moving > 0f)
            {
                walkTime += delta * Mathf.Clamp(speed / 2f, .8f, 1.7f);
                runTime += delta * Mathf.Clamp(speed / 4.2f, .8f, 1.3f);
            }
            else walkTime = figure.StillTime;
            figure.Pose(walkTime, runTime, moving, running);
            if (hands == null) hands = GetComponent<FirstPersonHands>();
            figure.ShowArm("Right", hands == null || !hands.RightShown);
            figure.ShowArm("Left", hands == null || !hands.LeftShown);
        }
    }
}
