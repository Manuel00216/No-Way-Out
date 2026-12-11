using UnityEngine;

namespace HollowHalls
{
    // The story no longer starts with tied hands. The ties saved in the level scenes are just hidden.
    public sealed class RestraintInteractable : Interactable
    {
        public override string Prompt => string.Empty;
        void Awake() => gameObject.SetActive(false);
        protected override void PerformInteraction(PlayerInventory inventory) { }
    }
}
