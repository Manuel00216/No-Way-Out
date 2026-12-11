using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowHalls
{
    // The first moments of a new Level 1 run: eyes open, vision clears, you sit up,
    // and something walks past outside the classroom. Nothing here can hurt the player.
    public sealed class WakeUpOpening : MonoBehaviour
    {
        // Set by the menu for a new game, so retries and Continue do not wake up again.
        public static bool Pending;
        public const float Length = 5.5f;
        const float SitDepth = .55f;
        // 0 is the male voice, 1 the female one. Character selection will set this.
        public const string VoicePreference = "NoWayOut.PlayerVoice";
        const float SpeakAt = 1f;

        // How closed the eyes are over time: two slow blinks.
        static readonly AnimationCurve Eyes = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(.8f, 1f),
            new Keyframe(1.6f, .3f), new Keyframe(2.1f, .92f), new Keyframe(3f, .12f), new Keyframe(3.4f, .5f), new Keyframe(4.2f, 0f));

        FirstPersonMotor player;
        ExplorationHUD hud;
        Canvas canvas;
        Image lids;
        TextMeshProUGUI thought;
        Volume volume;
        VolumeProfile profile;
        DepthOfField blur;
        UniversalAdditionalCameraData view;
        bool postBefore, growled, spoke;
        AudioSource voice;
        float elapsed, nextStep = 2f, viewHeight;
        AudioSource outside;
        AudioClip step;
        AudioClip[] growls;
        Vector3 from, to;

        public static WakeUpOpening Play(FirstPersonMotor player, ExplorationHUD hud)
        {
            var opening = new GameObject("Wake up").AddComponent<WakeUpOpening>();
            opening.Begin(player, hud);
            return opening;
        }

        void Begin(FirstPersonMotor motor, ExplorationHUD display)
        {
            player = motor;
            hud = display;
            player.Restrained = true;

            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the game's panels, so closed eyes hide them too. Switched off while paused.
            canvas.sortingOrder = 590;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            lids = HudKit.Box("Eyelids", transform, Color.black);
            HudKit.Stretch(lids.rectTransform);
            thought = HudKit.Label(transform, HudKit.T("Where am I? What happened?", "Nasaan ako? Ano'ng nangyari?"), 24, HudKit.Paper);
            thought.alignment = TextAlignmentOptions.Center;
            HudKit.Place(thought.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 110), new Vector2(900, 40));

            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            var who = PlayerPrefs.GetInt(VoicePreference, 0) == 1 ? "female" : "male";
            voice.clip = Resources.Load<AudioClip>($"Story/wake_{who}_{HudKit.T("en", "tl")}");

            if (player.View != null)
            {
                viewHeight = player.View.localPosition.y;
                SetHeight(viewHeight - SitDepth);
            }
            var camera = Camera.main;
            if (camera != null)
            {
                view = camera.GetUniversalAdditionalCameraData();
                postBefore = view.renderPostProcessing;
                view.renderPostProcessing = true;
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                // Post-processing is normally off. Hold the project's default effects at nothing,
                // so that only the blur changes the picture and nothing jumps when it ends.
                profile.Add<Tonemapping>(true);
                profile.Add<Bloom>(true);
                profile.Add<Vignette>(true);
                profile.Add<ColorAdjustments>(true);
                blur = profile.Add<DepthOfField>(true);
                blur.mode.value = DepthOfFieldMode.Bokeh;
                blur.focusDistance.value = .2f;
                blur.aperture.value = 2f;
                volume = gameObject.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 50;
                volume.profile = profile;
            }

            // Footsteps pass along the corridor on the far side of a classroom door.
            var door = FindDoor();
            var along = door != null ? Vector3.ProjectOnPlane(door.right, Vector3.up).normalized : player.transform.right;
            var middle = door != null ? door.position : player.transform.position + player.transform.forward * 4f;
            middle.y = player.transform.position.y + 1f;
            from = middle - along * 5f;
            to = middle + along * 5f;
            var speaker = new GameObject("Something outside");
            speaker.transform.SetParent(transform, false);
            speaker.transform.position = from;
            outside = speaker.AddComponent<AudioSource>();
            outside.spatialBlend = 1f;
            outside.minDistance = 2.5f;
            outside.maxDistance = 20f;
            outside.rolloffMode = AudioRolloffMode.Linear;
            step = LevelOnePatrol.FootstepClip();
            growls = Resources.LoadAll<AudioClip>("Cannibal/Growls_m");
            Apply();
        }

        static Transform FindDoor()
        {
            foreach (var door in FindObjectsByType<SwingDoorInteractable>(FindObjectsSortMode.None))
                if (door.name.StartsWith("Door_room101", System.StringComparison.Ordinal)) return door.transform;
            return null;
        }

        void SetHeight(float height)
        {
            var position = player.View.localPosition;
            position.y = height;
            player.View.localPosition = position;
        }

        void Update()
        {
            if (player == null) { Destroy(gameObject); return; }
            // The pause menu must stay visible.
            canvas.enabled = !player.Paused;
            if (player.Paused) { voice.Pause(); return; }
            voice.UnPause();
            elapsed += Time.deltaTime;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            bool skip = elapsed > .5f && (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) ||
                mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (skip || elapsed >= Length) { Finish(); return; }
            Apply();
            if (!spoke && elapsed >= SpeakAt) { spoke = true; voice.Play(); }

            outside.transform.position = Vector3.Lerp(from, to, Mathf.InverseLerp(2f, Length, elapsed));
            if (elapsed >= nextStep)
            {
                outside.PlayOneShot(step, 1f);
                nextStep += .6f;
            }
            if (!growled && elapsed >= 3.4f && growls.Length > 0)
            {
                growled = true;
                outside.PlayOneShot(growls[0], .9f);
            }
        }

        void Apply()
        {
            lids.color = new Color(0f, 0f, 0f, Mathf.Clamp01(Eyes.Evaluate(elapsed)));
            var colour = thought.color;
            colour.a = Mathf.Clamp01(Mathf.Min(elapsed - .5f, Length - .5f - elapsed));
            thought.color = colour;
            if (blur != null) blur.focalLength.value = Mathf.Lerp(80f, 1f, Mathf.InverseLerp(1.5f, Length - .7f, elapsed));
            if (player.View != null)
                SetHeight(viewHeight - SitDepth * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.4f, 4.6f, elapsed))));
        }

        public void Finish()
        {
            if (player != null)
            {
                if (player.View != null) SetHeight(viewHeight);
                player.Restrained = false;
            }
            if (view != null) view.renderPostProcessing = postBefore;
            if (hud != null) hud.SetMessage("Use WASD to walk and the mouse to look. Find Room 101's key.", 8f);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (profile != null) Destroy(profile);
            if (step != null) Destroy(step);
        }
    }
}
