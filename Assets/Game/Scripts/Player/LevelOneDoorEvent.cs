using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(SwingDoorInteractable))]
    public sealed class LevelOneDoorEvent : MonoBehaviour
    {
        [SerializeField] string eventId;
        SwingDoorInteractable door;
        public void Configure(string id) => eventId = id;
        void Awake() { door = GetComponent<SwingDoorInteractable>(); door.Opened += OnOpened; }
        void OnOpened(SwingDoorInteractable opened) => LevelOneGame.Instance?.RecordEvent(eventId);
        void OnDestroy() { if (door != null) door.Opened -= OnOpened; }
    }
}
