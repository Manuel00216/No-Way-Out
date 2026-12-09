using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class NightmareSwitch : Interactable
    {
        [SerializeField] bool gymPower;
        [SerializeField] Transform lever;
        [SerializeField] Light greenIndicator, redIndicator;
        Quaternion baseRotation;
        bool on;
        AudioSource bell;
        AudioClip sound;
        public bool IsPowerSwitch => gymPower;
        public Transform Lever => lever;
        public override string Prompt => gymPower ? (on ? "Gym power on" : "Activate gym power - 60-second puzzle; checkpoint saved") : (on ? "Disable the school bell" : "Bell disabled");
        public void Configure(bool power, Transform pivot, Light green, Light red) { gymPower = power; lever = pivot; greenIndicator = green; redIndicator = red; }
        void Awake()
        {
            baseRotation = lever.localRotation;
            if (!gymPower)
            {
                sound = NightmareMotion.MakeTone("Room 303 school bell", 740, 2.1f, true);
                bell = gameObject.AddComponent<AudioSource>(); bell.clip = sound; bell.loop = true; bell.spatialBlend = 1;
                bell.volume = .22f; bell.minDistance = 1.5f; bell.maxDistance = 17; bell.rolloffMode = AudioRolloffMode.Linear;
            }
        }
        protected override void PerformInteraction(PlayerInventory inventory) => LevelOneGame.Instance?.TryNightmareSwitch(gymPower);
        public void ApplyState(bool instant)
        {
            var game = LevelOneGame.Instance; if (game == null) return;
            on = gymPower ? game.GymPowered : !game.HasEvent(game.Id("bell_disabled"));
            if (greenIndicator != null) greenIndicator.enabled = on;
            if (redIndicator != null) redIndicator.enabled = !on;
            if (instant && lever != null) lever.localRotation = Target;
        }
        Quaternion Target => baseRotation * Quaternion.Euler(on ? -38 : 38, 0, 0);
        void Update()
        {
            var game = LevelOneGame.Instance; if (game == null || !game.Ready) return;
            if (bell != null)
            {
                bool audible = on && !game.Player.Paused && !game.Player.RunEnded;
                if (audible && !bell.isPlaying) bell.Play(); else if (!audible && bell.isPlaying) bell.Pause();
            }
            if (!game.Player.Paused && !game.Player.RunEnded && lever != null) lever.localRotation = Quaternion.RotateTowards(lever.localRotation, Target, 220 * Time.deltaTime);
        }
        void OnDestroy() { if (sound != null) Destroy(sound); }
    }
}
