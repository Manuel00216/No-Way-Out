using UnityEngine;

namespace HollowHalls
{
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] string stableId;
        [SerializeField] string prompt = "Interact";

        public string StableId => stableId;
        public virtual string Prompt => prompt;

        protected virtual void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(stableId)) stableId = gameObject.name;
        }

        public abstract void Interact(PlayerInventory inventory);
    }
}
