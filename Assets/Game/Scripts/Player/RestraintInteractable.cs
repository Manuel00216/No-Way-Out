using UnityEngine;

namespace HollowHalls
{
    public sealed class RestraintInteractable : Interactable
    {
        public override string Prompt => "Free your hands to start walking";
        public bool CanRelease(PlayerInventory inventory)
        {
            var game = LevelOneGame.Instance;
            return inventory != null && game != null && game.Ready &&
                inventory.GetComponent<FirstPersonMotor>() == game.Player && game.Player.Restrained &&
                Vector3.Distance(game.Player.transform.position, transform.position) <= 1.75f;
        }
        void Start()
        {
            if (LevelOneGame.Instance != null && LevelOneGame.Instance.HasEvent(LevelOneGame.Instance.Id("restraints_released"))) gameObject.SetActive(false);
        }
        protected override void PerformInteraction(PlayerInventory inventory)
        {
            if (!CanRelease(inventory)) return;
            LevelOneGame.Instance.RecordEvent(LevelOneGame.Instance.Id("restraints_released"));
            if (!LevelOneGame.Instance.Player.Restrained)
            {
                FindFirstObjectByType<ExplorationHUD>()?.SetMessage("Your hands are free. WASD to walk; E to pick up the room key.");
                NightmareMotion.Release(this);
                gameObject.SetActive(false);
            }
        }
    }
}
