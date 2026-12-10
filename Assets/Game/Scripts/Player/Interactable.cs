using UnityEngine;

namespace HollowHalls
{
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] string stableId;
        [SerializeField] string prompt = "Interact";

        public string StableId => stableId;
        public virtual string Prompt => prompt;
        public bool CanInteractNow
        {
            get
            {
                var game = LevelOneGame.Instance;
                return isActiveAndEnabled && game != null && game.CanAcceptPlayerInteractions &&
                    IsStableIdAllowed(game) && IsAvailableInLevel(game);
            }
        }

        protected virtual void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(stableId)) stableId = gameObject.name;
        }

        public void Interact(PlayerInventory inventory)
        {
            if (!CanInteractNow) return;
            PerformInteraction(inventory);
            // A barrier that is still shut after the press rattles.
            GateVisual.Pressed(gameObject);
        }

        bool IsStableIdAllowed(LevelOneGame game)
        {
            return !LevelOneGame.TryGetContentLevel(StableId, out int ownerLevel) || ownerLevel == game.LevelNumber;
        }

        protected virtual bool IsAvailableInLevel(LevelOneGame game) => true;
        protected abstract void PerformInteraction(PlayerInventory inventory);
    }
}
