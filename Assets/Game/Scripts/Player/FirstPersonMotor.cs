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
        bool peeking;
        float peekYaw;
        AudioSource runningSteps;
        // The last frame in which the player actually ran.
        int ranFrame = -1;
        // True on frames where the player is really sprinting.
        public bool Running => ranFrame == Time.frameCount;
        const float RunningVolume = .6f;
        public bool Paused { get; private set; }
        public bool IsHiding { get; set; }
        public bool ReadingClues { get; set; }
        // Held in place (may still look around) while waking up.
        public bool Restrained { get; set; }
        public Transform View => viewTarget;
        public bool RunEnded { get; set; }
        public float FlashlightCharge { get; set; } = 120f;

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
        // Looking out of a closet: start level, facing the doors, with only a little room to turn.
        public void PeekOut()
        {
            peeking = true;
            peekYaw = transform.eulerAngles.y;
            pitch = 0;
            if (viewTarget != null) viewTarget.localRotation = Quaternion.identity;
        }
        public void SetHiding(bool value, float eyeHeight = .65f)
        {
            if (viewTarget != null && standingViewHeight <= 0f) standingViewHeight = viewTarget.localPosition.y;
            IsHiding = value;
            if (!value) peeking = false;
            if (viewTarget != null)
            {
                var position = viewTarget.localPosition;
                float previousHeight = position.y;
                position.y = value ? eyeHeight : standingViewHeight;
                viewTarget.localPosition = position;
                GetComponent<NightmareViewMotion>()?.Crouch(viewTarget, previousHeight, position.y);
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
            if (GetComponent<PlayerBody>() == null) gameObject.AddComponent<PlayerBody>();
            if (GetComponent<FirstPersonHands>() == null) gameObject.AddComponent<FirstPersonHands>();
            runningSteps = gameObject.AddComponent<AudioSource>();
            runningSteps.clip = Resources.Load<AudioClip>("Player/running");
            runningSteps.loop = true;
            runningSteps.playOnAwake = false;
            runningSteps.spatialBlend = 0f;
            runningSteps.volume = 0f;
            SetPaused(false);
            Debug.Log("[HollowHalls] First-person exploration ready. WASD/mouse, Shift sprint, F flashlight, Escape pause.");
        }

        void Update()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame && !CctvMonitor.SwallowsEscape) SetPaused(!Paused);
            if (!Paused && !RunEnded && flashlight != null && flashlight.enabled)
            {
                FlashlightCharge = Mathf.Max(0, FlashlightCharge - Time.deltaTime);
                if (FlashlightCharge <= 0) flashlight.enabled = false;
            }
            if (!Paused && !RunEnded && !ReadingClues && !CodeLockInteractable.InputActive && Application.isFocused &&
                Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (Paused || Cursor.lockState != CursorLockMode.Locked || !Application.isFocused) return;
            if (ReadingClues || CodeLockInteractable.InputActive || RunEnded) return;

            if (mouse != null && viewTarget != null)
            {
                var delta = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 180f) * sensitivity;
                transform.Rotate(0f, delta.x, 0f);
                pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
                if (peeking)
                {
                    float turn = Mathf.Clamp(Mathf.DeltaAngle(peekYaw, transform.eulerAngles.y), -28f, 28f);
                    transform.rotation = Quaternion.Euler(0, peekYaw + turn, 0);
                    pitch = Mathf.Clamp(pitch, -20f, 28f);
                }
                viewTarget.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            if (IsHiding || Restrained) return;
            var input = new Vector2((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
            MovePlayer(input, keys.leftShiftKey.isPressed, Time.deltaTime);
            if (flashlight != null && keys.fKey.wasPressedThisFrame &&
                GetComponent<PlayerInventory>()?.Contains("flashlight") == true)
            {
                if (FlashlightCharge <= 0 && GetComponent<PlayerInventory>().TryConsumeSupply("battery"))
                { FlashlightCharge = 120f; if (LevelOneGame.Instance != null) NightmareMotion.UseSupply("battery"); }
                if (FlashlightCharge <= 0)
                {
                    FindFirstObjectByType<ExplorationHUD>()?.SetMessage("Flashlight empty. Find a spare battery, then press F.");
                    return;
                }
                flashlight.enabled = !flashlight.enabled;
            }
        }

        // Puts in a spare battery. False when there is none or the one inside is still full.
        public bool ChangeBattery()
        {
            var inventory = GetComponent<PlayerInventory>();
            if (FlashlightCharge > 114f || inventory == null || !inventory.TryConsumeSupply("battery")) return false;
            FlashlightCharge = 120f;
            if (LevelOneGame.Instance != null)
            {
                NightmareMotion.UseSupply("battery");
                LevelOneGame.Instance.Save();
            }
            return true;
        }

        void MovePlayer(Vector2 input, bool sprint, float deltaTime)
        {
            if (controller == null || !controller.enabled || Paused || Restrained || IsHiding ||
                ReadingClues || RunEnded || CodeLockInteractable.InputActive) return;
            input = Vector2.ClampMagnitude(input, 1f);
            float speed = sprint ? sprintSpeed : walkSpeed;
            if (controller.isGrounded && verticalSpeed < 0) verticalSpeed = -2f;
            verticalSpeed += Physics.gravity.y * deltaTime;
            var velocity = (transform.right * input.x + transform.forward * input.y) * speed;
            velocity.y = verticalSpeed;
            controller.Move(velocity * deltaTime);
            // Shift against a wall is not running.
            var moved = controller.velocity;
            if (sprint && input != Vector2.zero && new Vector2(moved.x, moved.z).magnitude > walkSpeed * .6f) ranFrame = Time.frameCount;
        }

        void LateUpdate()
        {
            if (runningSteps == null || runningSteps.clip == null) return;
            bool running = ranFrame == Time.frameCount && !Paused && !RunEnded;
            // A quick fade, so stopping does not click. Silence at once when paused.
            runningSteps.volume = Paused ? 0f : Mathf.MoveTowards(runningSteps.volume, running ? RunningVolume : 0f, Time.unscaledDeltaTime * 5f);
            if (running && !runningSteps.isPlaying)
            {
                runningSteps.UnPause();
                if (!runningSteps.isPlaying) runningSteps.Play();
            }
            else if (runningSteps.volume <= 0f && runningSteps.isPlaying) runningSteps.Pause();
        }

        public void SetSensitivity(float value) => sensitivity = value;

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
