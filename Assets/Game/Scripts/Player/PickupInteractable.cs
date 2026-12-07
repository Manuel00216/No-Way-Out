using UnityEngine;

namespace HollowHalls
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class PickupInteractable : Interactable
    {
        [SerializeField] string itemId;
        [SerializeField, TextArea] string pickupMessage;
        Renderer[] renderers;
        MaterialPropertyBlock[] originalProperties;

        public override string Prompt => "Pick up " + ItemName;
        string ItemName => itemId switch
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
                    new Color(.9f, .82f, .52f), .35f));
                renderers[i].SetPropertyBlock(properties);
            }
        }

        public void Configure(string id, string message = null)
        {
            itemId = id;
            pickupMessage = message;
        }

        void Awake()
        {
            GetComponent<SphereCollider>().isTrigger = true;
        }

        public override void Interact(PlayerInventory inventory)
        {
            if (inventory == null || string.IsNullOrWhiteSpace(itemId)) return;
            if (!inventory.Add(itemId)) return;
            bool isClue = itemId == "vault-note" || itemId == "exit-scroll";
            if (isClue) inventory.RememberClue(ItemName, pickupMessage);
            var hud = FindFirstObjectByType<ExplorationHUD>();
            if (hud != null && !string.IsNullOrWhiteSpace(pickupMessage))
                hud.SetMessage(pickupMessage + (isClue ? "\nPress J to read collected clues." : ""));
            gameObject.SetActive(false);
        }

        void OnDisable() => SetHighlighted(false);
    }
}
