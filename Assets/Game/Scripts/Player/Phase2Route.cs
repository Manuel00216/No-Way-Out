using UnityEngine;

namespace HollowHalls
{
    public sealed class Phase2Route : MonoBehaviour
    {
        [SerializeField] PlayerInventory inventory;
        [SerializeField] CodeLockInteractable vault;
        [SerializeField] CodeLockInteractable exit;
        ExplorationHUD hud;
        bool complete;

        public void Configure(PlayerInventory playerInventory, CodeLockInteractable vaultLock, CodeLockInteractable exitLock)
        {
            inventory = playerInventory;
            vault = vaultLock;
            exit = exitLock;
        }

        void Start()
        {
            hud = FindFirstObjectByType<ExplorationHUD>();
            if (inventory != null) inventory.ItemAdded += OnItemAdded;
            if (vault != null) vault.Unlocked += OnLockOpened;
            if (exit != null) exit.Unlocked += OnLockOpened;
            RefreshObjective();
            if (hud != null) hud.SetMessage("Check the classroom desk for supplies. Aim at the desk and press E to practice hiding.", 9f);
        }

        void OnItemAdded(string itemId) => RefreshObjective();
        void OnLockOpened(CodeLockInteractable opened)
        {
            if (opened == exit)
            {
                if (hud != null) hud.SetObjective("The side exit is open. Walk outside.");
            }
            else RefreshObjective();
        }

        public void CompleteEscape()
        {
            if (complete || exit == null || !exit.IsUnlocked) return;
            complete = true;
            if (hud == null) hud = FindFirstObjectByType<ExplorationHUD>();
            if (hud == null) return;
            hud.SetObjective("You escaped the building.");
            hud.SetMessage("You found a way out.", 12f);
        }

        void RefreshObjective()
        {
            if (hud == null || inventory == null || complete) return;
            if (exit != null && exit.IsUnlocked) hud.SetObjective("The side exit is open. Walk outside.");
            else if (inventory.Contains("exit-scroll")) hud.SetObjective("Find the side exit keypad on the ground floor. Press J to reread the exit scroll.");
            else if (vault != null && vault.IsUnlocked) hud.SetObjective("Take the exit-code scroll from the vault.");
            else if (!inventory.Contains("classroom-key")) hud.SetObjective("Search the desk inside Room 101 for the classroom key and flashlight.");
            else if (vault == null) hud.SetObjective("Leave Room 101, reach the second floor, and search Room 203 for the exit scroll.");
            else if (!inventory.Contains("vault-note")) hud.SetObjective("Unlock the classroom door. Go downstairs and search the registrar's desk for a note.");
            else hud.SetObjective("Find the vault beside the registrar's desk. Press J to reread its code note.");
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.ItemAdded -= OnItemAdded;
            if (vault != null) vault.Unlocked -= OnLockOpened;
            if (exit != null) exit.Unlocked -= OnLockOpened;
        }
    }
}
