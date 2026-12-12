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
        [SerializeField, Min(.5f)] float pickupReach = 3.5f;
        [SerializeField, Min(.05f)] float pickupAimAssistRadius = .65f;
        Camera viewCamera;
        PlayerInventory inventory;
        ExplorationHUD hud;
        FirstPersonMotor motor;
        Interactable focused;
        bool wasHiding;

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
            if ((motor != null && (motor.IsHiding || motor.ReadingClues || motor.RunEnded)) || CodeLockInteractable.InputActive)
            {
                wasHiding = motor != null && motor.IsHiding;
                SetFocus(null);
                return;
            }
            // The E press that left a hiding place must not also be used on what is in view,
            // or the player climbs straight back in.
            if (wasHiding)
            {
                wasHiding = false;
                return;
            }

            // Nothing can be used while the player is still waking up.
            Interactable next = motor != null && motor.Restrained ? null : FindTarget(viewCamera.transform.position, viewCamera.transform.forward);

            if (next != focused || next != null)
            {
                SetFocus(next);
                hud.SetInteractionPrompt(focused == null ? string.Empty : $"[E] {focused.Prompt}");
            }

            var keyboard = Keyboard.current;
            if (focused != null && keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                if (focused is not PickupInteractable)
                    GetComponent<FirstPersonHands>()?.Reach(viewCamera.transform.position + viewCamera.transform.forward * .6f, false);
                focused.Interact(inventory);
            }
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
            var worldTarget = FindWorldTarget(origin, direction);
            var pickup = FindPickupTarget(origin, direction);
            if (pickup == null) return worldTarget;
            if (worldTarget == null || worldTarget is PickupInteractable) return pickup;
            // Aiming at an item lying on a hiding desk picks the item; the rest of the desk still offers to hide.
            if (worldTarget is HidingSpotInteractable &&
                Vector3.Cross(pickup.transform.position - origin, direction).magnitude < .25f) return pickup;
            var worldCollider = worldTarget.GetComponentInChildren<Collider>();
            float worldDistance = worldCollider != null ? Vector3.Distance(origin, worldCollider.ClosestPoint(origin)) :
                Vector3.Distance(origin, worldTarget.transform.position);
            // A door behind a nearby item must not steal the item's interaction prompt.
            float pickupDistance = Vector3.Dot(pickup.transform.position - origin, direction);
            return pickupDistance <= worldDistance + .15f ? pickup : worldTarget;
        }

        PickupInteractable FindPickupTarget(Vector3 origin, Vector3 direction)
        {
            PickupInteractable best = null;
            float bestScore = float.PositiveInfinity;
            var hits = Physics.SphereCastAll(origin, pickupAimAssistRadius, direction, pickupReach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            foreach (var hit in hits)
            {
                var pickup = hit.collider.GetComponentInParent<PickupInteractable>();
                if (pickup == null || !pickup.CanInteractNow) continue;
                var offset = hit.collider.bounds.center - origin;
                float distance = offset.magnitude;
                if (distance < .001f || distance > pickupReach || Vector3.Dot(offset, direction) <= 0) continue;
                if (FirstSolid(origin, offset / distance, distance, out var obstruction) &&
                    obstruction.collider.GetComponentInParent<Interactable>() != pickup) continue;
                // Prefer the item nearest the reticle, with a small preference for closer items.
                float score = Vector3.Cross(offset, direction).magnitude + distance * .12f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = pickup;
            }
            return best;
        }

        Interactable FindWorldTarget(Vector3 origin, Vector3 direction)
        {
            const int layers = Physics.DefaultRaycastLayers;
            if (FirstSolid(origin, direction, reach, out var directHit) &&
                directHit.collider.GetComponentInParent<Interactable>() is { CanInteractNow: true } directTarget)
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
                if (target == null || !target.CanInteractNow) continue;

                // Pickup triggers are larger than the props and can extend past an obstruction.
                var point = target is PickupInteractable ? hit.collider.bounds.center : hit.point;
                if (hit.distance <= 0f && target is not PickupInteractable) continue;
                var offset = point - origin;
                float distance = offset.magnitude;
                if (distance > reach || distance >= bestDistance || Vector3.Dot(offset, direction) <= 0f)
                    continue;

                if (FirstSolid(origin, offset / distance, distance, out var obstruction) &&
                    obstruction.collider.GetComponentInParent<Interactable>() != target)
                    continue;

                best = target;
                bestDistance = distance;
            }

            return best;
        }

        // The nearest solid thing along a line, leaving out the player's own body: the eyes sit just
        // above it, so a look down at the floor would otherwise be stopped by it.
        bool FirstSolid(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(origin, direction, distance, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(transform) || hit.distance >= best) continue;
                best = hit.distance;
                nearest = hit;
            }
            return best < float.PositiveInfinity;
        }

        void OnDisable()
        {
            SetFocus(null);
            if (hud != null) hud.SetInteractionPrompt(string.Empty);
        }
    }
}
