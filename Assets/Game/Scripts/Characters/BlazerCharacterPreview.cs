using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    public sealed class BlazerCharacterPreview : MonoBehaviour
    {
        [SerializeField] Animator animator;
        [SerializeField] Transform reviewCamera;
        float yaw = 20;
        float pitch = 3;
        float distance = 3.2f;
        string motion = "Idle";
        public void Configure(Animator value, Transform cameraTransform)
        { animator = value; reviewCamera = cameraTransform; }
        void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Select(0);
        }
        public void Select(int index)
        {
            if (animator == null) return;
            animator.SetBool("Search", false);
            animator.ResetTrigger("Attack");
            animator.SetFloat("Speed", index == 1 ? 1.35f : index == 2 ? 3.55f : 0);
            if (index == 3) animator.SetBool("Search", true);
            if (index == 4) animator.SetTrigger("Attack");
            motion = new[] { "Idle", "Walk", "Run", "Search", "Attack" }[Mathf.Clamp(index, 0, 4)];
        }
        void Update()
        {
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.digit1Key.wasPressedThisFrame) Select(0);
                if (keys.digit2Key.wasPressedThisFrame) Select(1);
                if (keys.digit3Key.wasPressedThisFrame) Select(2);
                if (keys.digit4Key.wasPressedThisFrame) Select(3);
                if (keys.digit5Key.wasPressedThisFrame) Select(4);
                if (keys.spaceKey.wasPressedThisFrame && animator != null) animator.speed = animator.speed > 0 ? 0 : 1;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    yaw += mouse.delta.ReadValue().x * .18f;
                    pitch = Mathf.Clamp(pitch - mouse.delta.ReadValue().y * .12f, -20, 35);
                }
                distance = Mathf.Clamp(distance - mouse.scroll.ReadValue().y * .0015f, 1.7f, 5.5f);
            }
            if (reviewCamera != null)
            {
                var target = new Vector3(0, .96f, 0);
                reviewCamera.position = target + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * distance;
                reviewCamera.LookAt(target);
            }
        }
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(18, 18, 390, 190), GUI.skin.box);
            GUILayout.Label("BLAZER CHARACTER â€” ANIMATION DRAFT");
            GUILayout.Label("Current motion: " + motion);
            GUILayout.Label("Right mouse: orbit    Wheel: zoom    Space: pause");
            GUILayout.BeginHorizontal();
            string[] labels = { "1 Idle", "2 Walk", "3 Run", "4 Search", "5 Attack" };
            for (int i = 0; i < labels.Length; i++) if (GUILayout.Button(labels[i])) Select(i);
            GUILayout.EndHorizontal();
            GUILayout.Space(8);
            GUILayout.Label("Reference-based recreation. Facial likeness and clothing still need art review.");
            GUILayout.EndArea();
        }
    }
}
