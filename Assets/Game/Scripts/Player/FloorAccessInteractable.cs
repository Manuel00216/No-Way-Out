using UnityEngine;

namespace HollowHalls
{
    public sealed class FloorAccessInteractable : Interactable
    {
        public override string Prompt => "Unlock the curved stair (key required)";
        protected override void PerformInteraction(PlayerInventory inventory) => LevelOneGame.Instance?.TryUnlockSecondFloor();
    }
}
