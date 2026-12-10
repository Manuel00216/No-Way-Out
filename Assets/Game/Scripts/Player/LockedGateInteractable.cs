namespace HollowHalls
{
    // Lets the player press E on a barrier that has no unlock action of its own.
    public sealed class LockedGateInteractable : Interactable
    {
        string message;
        public void Describe(string text) => message = text;
        public override string Prompt => "Locked gate";
        protected override void PerformInteraction(PlayerInventory inventory) =>
            UnityEngine.Object.FindFirstObjectByType<ExplorationHUD>()?.SetMessage(message);
    }
}
