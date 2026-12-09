using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LevelOneEventTrigger : MonoBehaviour
    {
        [SerializeField] string eventId;
        [SerializeField] bool onExit;
        [SerializeField] string requiredItem;
        public void Configure(string id, bool exit = false, string item = null)
        { eventId = id; onExit = exit; requiredItem = item; }
        void Record(Collider other)
        {
            var game = LevelOneGame.Instance;
            if (game == null || !game.Ready || other.GetComponent<FirstPersonMotor>() == null) return;
            var inventory = other.GetComponent<PlayerInventory>();
            if (!string.IsNullOrWhiteSpace(requiredItem) && !inventory.Contains(requiredItem)) return;
            game.RecordEvent(eventId);
        }
        void OnTriggerEnter(Collider other) { if (!onExit) Record(other); }
        void OnTriggerExit(Collider other) { if (onExit) Record(other); }
    }
}
