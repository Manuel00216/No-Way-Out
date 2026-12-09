using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ClimbingAnchorInteractable : Interactable
    {
        public override string Prompt => LevelOneGame.Instance != null && LevelOneGame.Instance.ThirdFloorUnlocked
            ? "Rope and hook secured - third-floor stairs open" : "Secure rope and grappling hook";
        public override void Interact(PlayerInventory inventory) => LevelOneGame.Instance?.TrySecureClimbingAnchor();
    }
}
