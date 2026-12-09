using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class UndergroundExitTrigger : MonoBehaviour
    {
        BoxCollider boundary;
        bool approachedFromParking;
        void Awake() => boundary = GetComponent<BoxCollider>();
        void Update()
        {
            var game = LevelOneGame.Instance;
            if (game == null || !game.Ready || !(game.IsExtreme || game.IsNightmare) || game.Player.Paused) return;
            // Sample the actual controller centre, including after Continue or an edit-mode teleport.
            // CharacterController trigger-stay callbacks are not required to detect a crossing.
            var local = transform.InverseTransformPoint(game.Player.transform.position + Vector3.up * .9f) - boundary.center;
            var half = boundary.size * .5f;
            if (Mathf.Abs(local.x) > half.x || Mathf.Abs(local.y) > half.y || Mathf.Abs(local.z) > half.z)
            { approachedFromParking = false; return; }
            if (!game.CanUnlockExit) return;
            float side = local.z;
            if (side > .12f) approachedFromParking = true;
            else if (side < -.12f && approachedFromParking) game.TryEscape();
        }
    }
}
