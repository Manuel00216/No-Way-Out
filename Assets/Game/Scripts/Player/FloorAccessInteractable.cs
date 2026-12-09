using UnityEngine;

namespace HollowHalls
{
    public sealed class FloorAccessInteractable : Interactable
    {
        public override string Prompt => "Unlock second-floor access (key required)";
        public override void Interact(PlayerInventory inventory) => LevelOneGame.Instance?.TryUnlockSecondFloor();
    }
}
