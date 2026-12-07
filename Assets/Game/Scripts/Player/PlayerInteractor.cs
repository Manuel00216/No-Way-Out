using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    [RequireComponent(typeof(PlayerInventory))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        public const float DefaultReach = 3.1f;

        [SerializeField, Min(.5f)] float reach = DefaultReach;
        [SerializeField, Min(.05f)] float aimAssistRadius = .32f;
        Camera viewCamera;
        PlayerInventory inventory;
        ExplorationHUD hud;
        FirstPersonMotor motor;
        Interactable focused;

        void Awake()
        {
            inventory = GetComponent<PlayerInventory>();
            hud = FindFirstObjectByType<ExplorationHUD>();
            motor = GetComponent<FirstPersonMotor>();
        }

        void Update()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (hud == null) hud = FindFirstObjectByType<ExplorationHUD>();
            if (viewCamera == null || hud == null || (motor != null && motor.Paused))
            {
                if (focused != null && hud != null) hud.SetInteractionPrompt(string.Empty);
                SetFocus(null);
                return;
            }
            if ((motor != null && (motor.IsHiding || motor.ReadingClues)) || CodeLockInteractable.InputActive)
            {
                SetFocus(null);
                return;
            }

            var next = FindTarget(viewCamera.transform.position, viewCamera.transform.forward);

            if (next != focused || next != null)
            {
                SetFocus(next);
                hud.SetInteractionPrompt(focused == null ? string.Empty : $"[E] {focused.Prompt}");
            }

            if (focused != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
                focused.Interact(inventory);
        }

        void SetFocus(Interactable next)
        {
            if (next == focused) return;
            if (focused is PickupInteractable previousPickup) previousPickup.SetHighlighted(false);
            focused = next;
            if (focused is PickupInteractable pickup) pickup.SetHighlighted(true);
        }

        Interactable FindTarget(Vector3 origin, Vector3 direction)
        {
            const int layers = Physics.DefaultRaycastLayers;
            if (Physics.Raycast(origin, direction, out var directHit, reach, layers, QueryTriggerInteraction.Ignore) &&
                directHit.collider.GetComponentInParent<Interactable>() is { isActiveAndEnabled: true } directTarget)
                return directTarget;

            // Try nearby targets, but check a straight path to each target before accepting it.
            var hits = Physics.SphereCastAll(origin, aimAssistRadius, direction, reach, layers,
                QueryTriggerInteraction.Collide);
            Interactable best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
                var target = hit.collider.GetComponentInParent<Interactable>();
                if (target == null || !target.isActiveAndEnabled) continue;

                // Pickup triggers are larger than the props and can extend past an obstruction.
                var point = target is PickupInteractable ? hit.collider.bounds.center : hit.point;
                if (hit.distance <= 0f && target is not PickupInteractable) continue;
                var offset = point - origin;
                float distance = offset.magnitude;
                if (distance > reach || distance >= bestDistance || Vector3.Dot(offset, direction) <= 0f)
                    continue;

                if (Physics.Raycast(origin, offset / distance, out var obstruction, distance, layers,
                        QueryTriggerInteraction.Ignore) &&
                    obstruction.collider.GetComponentInParent<Interactable>() != target)
                    continue;

                best = target;
                bestDistance = distance;
            }

            return best;
        }

        void OnDisable()
        {
            SetFocus(null);
            if (hud != null) hud.SetInteractionPrompt(string.Empty);
        }
    }
}
