using UnityEngine;

namespace HollowHalls
{
    public sealed class FloorAccessInteractable : Interactable
    {
        public override string Prompt => "Unlock second-floor access (key required)";
        protected override void PerformInteraction(PlayerInventory inventory) => LevelOneGame.Instance?.TryUnlockSecondFloor();
    }
}
