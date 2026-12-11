using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class PickupInteractable : Interactable
    {
        [SerializeField] string itemId;
        [SerializeField, TextArea] string pickupMessage;
        [SerializeField] string displayName;
        [SerializeField] bool collectAsClue;
        Renderer[] renderers;
        MaterialPropertyBlock[] originalProperties;

        public override string Prompt => "Pick up " + ItemName;
        public string ItemId => itemId;
        public string DisplayName => ItemName;
        public bool IsClue => collectAsClue || itemId == "vault-note" || itemId == "exit-scroll";
        protected override bool IsAvailableInLevel(LevelOneGame game) => game.IsContentIdAllowed(itemId);
        string ItemName => !string.IsNullOrWhiteSpace(displayName) ? displayName : itemId switch
        {
            "classroom-key" => "classroom key",
            "flashlight" => "flashlight",
            "bandage" => "bandage",
            "emergency-kit" => "emergency kit",
            "vault-note" => "vault code note",
            "exit-scroll" => "exit code scroll",
            _ => gameObject.name
        };

        public void SetHighlighted(bool highlighted)
        {
            if (renderers == null)
            {
                renderers = GetComponentsInChildren<MeshRenderer>();
                originalProperties = new MaterialPropertyBlock[renderers.Length];
                for (int i = 0; i < renderers.Length; i++)
                {
                    originalProperties[i] = new MaterialPropertyBlock();
                    renderers[i].GetPropertyBlock(originalProperties[i]);
                }
            }
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!highlighted)
                {
                    renderers[i].SetPropertyBlock(originalProperties[i]);
                    continue;
                }
                var material = renderers[i].sharedMaterial;
                if (material == null || !material.HasProperty("_BaseColor")) continue;
                var properties = new MaterialPropertyBlock();
                renderers[i].GetPropertyBlock(properties);
                properties.SetColor("_BaseColor", Color.Lerp(material.GetColor("_BaseColor"),
                    new Color(1f, .9f, .55f), .65f));
                renderers[i].SetPropertyBlock(properties);
            }
        }

        public void Configure(string id, string message = null, string name = null, bool isClue = false)
        {
            itemId = id;
            pickupMessage = message;
            displayName = name;
            collectAsClue = isClue;
        }

        // For a copy of a placed supply, which needs an id of its own to be saved.
        public void Rename(string id) => itemId = id;

        void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
        }

        protected override void PerformInteraction(PlayerInventory inventory)
        {
            if (inventory == null || string.IsNullOrWhiteSpace(itemId)) return;
            var player = inventory.GetComponent<FirstPersonMotor>();
            if (player != null && (player.Restrained || player.RunEnded)) return;
            if (inventory.Contains(itemId)) return;
            if (!inventory.Add(itemId)) return;
            bool isClue = collectAsClue || itemId == "vault-note" || itemId == "exit-scroll";
            if (isClue) inventory.RememberClue(ItemName, pickupMessage);
            var hud = FindFirstObjectByType<ExplorationHUD>();
            if (hud != null && !string.IsNullOrWhiteSpace(pickupMessage))
                hud.SetMessage(pickupMessage + (isClue ? "\nPress J to read collected clues." : ""));
            if (LevelOneGame.Instance != null) NightmareMotion.Collect(this);
            // A note is held up to be looked at.
            if (isClue) inventory.GetComponent<FirstPersonHands>()?.ShowPaper(ItemName, pickupMessage);
            gameObject.SetActive(false);
            if (LevelOneGame.Instance != null) LevelOneGame.Instance.PickupCollected(this);
        }

        void OnDisable() => SetHighlighted(false);
    }
}
