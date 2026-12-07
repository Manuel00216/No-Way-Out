using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    public sealed class HidingSpotInteractable : Interactable
    {
        [SerializeField] Transform hidePoint;
        FirstPersonMotor hiddenPlayer;
        ExplorationHUD hud;
        Vector3 returnPosition;
        Quaternion returnRotation;
        int enterFrame;

        public override string Prompt => "Hide under desk";
        public void Configure(Transform point) => hidePoint = point;

        public override void Interact(PlayerInventory inventory)
        {
            if (hiddenPlayer != null || hidePoint == null || inventory == null) return;
            hiddenPlayer = inventory.GetComponent<FirstPersonMotor>();
            if (hiddenPlayer == null) return;
            hud = FindFirstObjectByType<ExplorationHUD>();
            returnPosition = hiddenPlayer.transform.position;
            returnRotation = hiddenPlayer.transform.rotation;
            MovePlayer(hidePoint.position, hidePoint.rotation);
            hiddenPlayer.SetHiding(true);
            enterFrame = Time.frameCount;
            if (hud != null) hud.SetInteractionPrompt("[E] Leave hiding place");
        }

        void Update()
        {
            if (hiddenPlayer == null || Time.frameCount == enterFrame || hiddenPlayer.Paused || hiddenPlayer.ReadingClues) return;
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Exit();
        }

        void Exit()
        {
            MovePlayer(returnPosition, returnRotation);
            hiddenPlayer.SetHiding(false);
            hiddenPlayer = null;
            if (hud != null) hud.SetInteractionPrompt(string.Empty);
        }

        void MovePlayer(Vector3 position, Quaternion rotation)
        {
            var controller = hiddenPlayer.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            hiddenPlayer.transform.SetPositionAndRotation(position, rotation);
            if (controller != null && !hiddenPlayer.IsHiding) controller.enabled = true;
        }

        void OnDisable()
        {
            if (hiddenPlayer != null) Exit();
        }
    }
}
