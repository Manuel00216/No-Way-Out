using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BoardObstructionInteractable : Interactable
    {
        [SerializeField] string removalEvent;
        public string RemovalEvent => removalEvent;
        public void Configure(string id) => removalEvent = id;
        public override string Prompt => "Remove boards with crowbar";
        protected override void PerformInteraction(PlayerInventory inventory) => LevelOneGame.Instance?.TryRemoveBoards(removalEvent);
        public void ApplyState(bool instant = true)
        {
            var game = LevelOneGame.Instance;
            if (game != null && game.IsExtreme)
            {
                bool removed = game.HasEvent(removalEvent);
                if (removed && gameObject.activeSelf && !instant) NightmareMotion.RemoveBoards(transform);
                gameObject.SetActive(!removed);
            }
        }
    }
}
