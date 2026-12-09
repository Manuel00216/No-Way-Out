using UnityEngine;

namespace HollowHalls
{
    public sealed class ParkingContainerInteractable : Interactable
    {
        [SerializeField] Transform lidHinge;
        [SerializeField] GameObject contents;
        Quaternion closedRotation;
        bool opened;
        public bool IsOpen => opened;
        public override string Prompt => opened ? "Parking container open - collect the scroll" : "Open parking container";
        public void Configure(Transform hinge, GameObject reveal) { lidHinge = hinge; contents = reveal; }
        void Awake() { closedRotation = lidHinge.localRotation; }
        protected override void PerformInteraction(PlayerInventory inventory) => LevelOneGame.Instance?.TrySearchParkingContainer();
        public void ApplyState(bool instant)
        {
            var game = LevelOneGame.Instance;
            opened = game != null && game.HasEvent(game.Id("parking_container_opened"));
            if (contents != null) contents.SetActive(opened);
            if (instant && lidHinge != null) lidHinge.localRotation = Target;
        }
        Quaternion Target => closedRotation * Quaternion.Euler(opened ? -105f : 0f, 0, 0);
        void Update()
        {
            var game = LevelOneGame.Instance;
            if (lidHinge == null || game == null || game.Player.Paused || game.Player.RunEnded) return;
            lidHinge.localRotation = Quaternion.RotateTowards(lidHinge.localRotation, Target, 300f * Time.deltaTime);
        }
    }
}
