using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    public sealed class HidingSpotInteractable : Interactable
    {
        [SerializeField] Transform hidePoint;
        [SerializeField] Transform exitPoint;
        [SerializeField] bool introCloset;
        [SerializeField] string hidePrompt = "Hide under desk";
        FirstPersonMotor hiddenPlayer;
        ExplorationHUD hud;
        Vector3 returnPosition;
        Quaternion returnRotation;
        int enterFrame;
        ClosetVisual closet;

        public override string Prompt => hidePrompt;
        public void SetPrompt(string value) => hidePrompt = value;
        public void Configure(Transform point, bool isIntroCloset = false, Transform safeExit = null)
        { hidePoint = point; introCloset = isIntroCloset; exitPoint = safeExit; hidePrompt = isIntroCloset ? "Hide inside the closet" : "Hide under desk"; }

        void Start() => closet = ClosetVisual.Dress(transform);

        protected override void PerformInteraction(PlayerInventory inventory)
        {
            if (hiddenPlayer != null || hidePoint == null || inventory == null) return;
            hiddenPlayer = inventory.GetComponent<FirstPersonMotor>();
            if (hiddenPlayer == null) return;
            hud = FindFirstObjectByType<ExplorationHUD>();
            returnPosition = hiddenPlayer.transform.position;
            returnRotation = hiddenPlayer.transform.rotation;
            MovePlayer(hidePoint.position, hidePoint.rotation);
            if (closet != null)
            {
                hiddenPlayer.SetHiding(true, ClosetVisual.EyeHeight);
                hiddenPlayer.PeekOut();
                closet.SetInside(true);
            }
            else hiddenPlayer.SetHiding(true);
            GetComponent<NightmareHidingMotion>()?.Pulse();
            enterFrame = Time.frameCount;
            if (hud != null) hud.SetInteractionPrompt("[E] Leave hiding place");
            LevelOneGame.Instance?.BeginHiding(introCloset);
        }

        void Update()
        {
            if (hiddenPlayer == null || Time.frameCount == enterFrame || hiddenPlayer.Paused || hiddenPlayer.ReadingClues) return;
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) Exit();
        }

        void Exit()
        {
            var point = returnPosition;
            var bottom = point + Vector3.up * .3f;
            var top = point + Vector3.up * 1.5f;
            if (exitPoint != null && Physics.CheckCapsule(bottom, top, .28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                point = exitPoint.position;
            if (Physics.CheckCapsule(point + Vector3.up * .3f, point + Vector3.up * 1.5f, .28f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                hud?.SetMessage("The space outside is blocked. Wait for a clear exit.");
                return;
            }
            returnPosition = point;
            MovePlayer(returnPosition, returnRotation);
            hiddenPlayer.SetHiding(false);
            closet?.SetInside(false);
            GetComponent<NightmareHidingMotion>()?.Pulse();
            LevelOneGame.Instance?.EndHiding();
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
            if (hiddenPlayer == null) return;
            MovePlayer(returnPosition, returnRotation);
            hiddenPlayer.SetHiding(false);
            if (closet != null) closet.SetInside(false);
            hiddenPlayer = null;
        }
    }
}
