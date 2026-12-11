using UnityEngine;
using System;

namespace HollowHalls
{
    // Attach to a door leaf (or its parent). The pivot must sit on the hinge edge.
    public sealed class SwingDoorInteractable : Interactable
    {
        [SerializeField] Transform hinge;
        [SerializeField] string requiredKeyId;
        [SerializeField, Range(-180f, 180f)] float openAngle = 90f;
        [SerializeField, Min(0.05f)] float duration = 0.35f;
        [SerializeField] bool startsOpen;
        [SerializeField] bool startsLocked;

        Quaternion closedRotation;
        bool open;
        bool locked;
        bool keyUnlocked;
        string lockedMessage;
        public bool IsOpen => open;
        public bool IsUnlocked => !locked && (string.IsNullOrWhiteSpace(requiredKeyId) || keyUnlocked);
        public event Action<SwingDoorInteractable> Opened;

        public override string Prompt => locked ? "Locked door" : !string.IsNullOrWhiteSpace(requiredKeyId)
            ? (open ? "Close door" : "Open door (key required)")
            : (open ? "Close door" : "Open door");

        public void Configure(Transform pivot, float angle, bool initiallyOpen = false, string keyId = null,
            bool initiallyLocked = false)
        {
            hinge = pivot;
            openAngle = angle;
            startsOpen = initiallyOpen;
            requiredKeyId = keyId;
            startsLocked = initiallyLocked;
        }
        public void RequireKey(string keyId, string message)
        {
            requiredKeyId = keyId;
            lockedMessage = message;
            // A door that now needs a key must be shut, even if the building shows it open.
            open = false;
            if (hinge != null) hinge.localRotation = closedRotation;
        }
        public void UnlockAndOpen()
        {
            locked = false;
            open = true;
            keyUnlocked = true;
            Opened?.Invoke(this);
        }

        public void RestoreState(bool unlocked, bool opened)
        {
            keyUnlocked = unlocked;
            locked = startsLocked && !unlocked;
            open = opened && unlocked;
            if (hinge != null) hinge.localRotation = closedRotation * Quaternion.Euler(0, open ? openAngle : 0, 0);
        }

        void Awake()
        {
            if (hinge != null) closedRotation = hinge.localRotation * Quaternion.Euler(0f, startsOpen ? -openAngle : 0f, 0f);
            open = startsOpen;
            locked = startsLocked;
        }

        void Update()
        {
            if (hinge == null || locked) return;
            var target = closedRotation * Quaternion.Euler(0f, open ? openAngle : 0f, 0f);
            hinge.localRotation = Quaternion.RotateTowards(hinge.localRotation, target,
                Mathf.Abs(openAngle) / duration * Time.deltaTime);
        }

        protected override void PerformInteraction(PlayerInventory inventory)
        {
            if (hinge == null || locked) return;
            if (!keyUnlocked && !string.IsNullOrWhiteSpace(requiredKeyId) && (inventory == null || !inventory.Contains(requiredKeyId)))
            {
                FindFirstObjectByType<ExplorationHUD>()?.SetMessage(lockedMessage ?? "This door needs its labelled room key.");
                return;
            }
            keyUnlocked = true;
            open = !open;
            if (open) Opened?.Invoke(this);
            LevelOneGame.Instance?.Save();
        }
    }
}
