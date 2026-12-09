using UnityEngine;

namespace HollowHalls
{
    public sealed class KeyedAreaAccessInteractable : Interactable
    {
        [SerializeField] int destinationFloor = 3;
        public int DestinationFloor => destinationFloor;
        public void Configure(int floor) => destinationFloor = floor;
        public override string Prompt => destinationFloor == -1 ? "Unlock underground access (key required)" : "Unlock third-floor access (key required)";
        protected override void PerformInteraction(PlayerInventory inventory) => LevelOneGame.Instance?.TryUnlockExtremeArea(destinationFloor);
    }
}
