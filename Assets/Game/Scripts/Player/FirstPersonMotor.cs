using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonMotor : MonoBehaviour
    {
        [SerializeField] Transform viewTarget;
        [SerializeField] Light flashlight;
        [SerializeField, Min(0.5f)] float walkSpeed = 3.2f;
        [SerializeField, Min(0.5f)] float sprintSpeed = 4.8f;
        [SerializeField, Range(0.01f, 1f)] float sensitivity = 0.12f;
        CharacterController controller;
        float pitch;
        float verticalSpeed;
        float standingViewHeight;
        public bool Paused { get; private set; }
        public bool IsHiding { get; set; }
        public bool ReadingClues { get; set; }

        public void Configure(Transform target, Light lightSource)
        {
            viewTarget = target;
            flashlight = lightSource;
        }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (viewTarget != null) standingViewHeight = viewTarget.localPosition.y;
        }
        public void SetHiding(bool value)
        {
            if (viewTarget != null && standingViewHeight <= 0f) standingViewHeight = viewTarget.localPosition.y;
            IsHiding = value;
            if (viewTarget != null)
            {
                var position = viewTarget.localPosition;
                position.y = value ? .65f : standingViewHeight;
                viewTarget.localPosition = position;
            }
            if (controller != null) controller.enabled = !value;
        }
        void Start()
        {
            sensitivity = PlayerPrefs.GetFloat("HollowHalls.MouseSensitivity", sensitivity);
            if (GetComponent<PlayerInventory>() == null) gameObject.AddComponent<PlayerInventory>();
            if (GetComponent<PlayerHealth>() == null) gameObject.AddComponent<PlayerHealth>();
            if (GetComponent<PlayerInteractor>() == null) gameObject.AddComponent<PlayerInteractor>();
            if (flashlight != null) flashlight.enabled = false;
            SetPaused(false);
            Debug.Log("[HollowHalls] First-person exploration ready. WASD/mouse, Shift sprint, F flashlight, Escape pause.");
        }

        void Update()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) SetPaused(!Paused);
            if (Paused || Cursor.lockState != CursorLockMode.Locked || !Application.isFocused) return;
            if (ReadingClues) return;

            if (mouse != null && viewTarget != null)
            {
                var delta = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 180f) * sensitivity;
                transform.Rotate(0f, delta.x, 0f);
                pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                viewTarget.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            if (IsHiding) return;
            var input = new Vector2((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
            input = Vector2.ClampMagnitude(input, 1f);
            float speed = keys.leftShiftKey.isPressed ? sprintSpeed : walkSpeed;
            if (controller.isGrounded && verticalSpeed < 0) verticalSpeed = -2f;
            verticalSpeed += Physics.gravity.y * Time.deltaTime;
            var velocity = (transform.right * input.x + transform.forward * input.y) * speed;
            velocity.y = verticalSpeed;
            controller.Move(velocity * Time.deltaTime);
            if (flashlight != null && keys.fKey.wasPressedThisFrame &&
                GetComponent<PlayerInventory>()?.Contains("flashlight") == true)
                flashlight.enabled = !flashlight.enabled;
        }

        public void SetPaused(bool value)
        {
            Paused = value;
            Time.timeScale = value ? 0 : 1;
            Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && controller != null) SetPaused(true);
        }

        void OnDisable()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
