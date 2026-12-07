using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowHalls
{
    public sealed class CodeLockInteractable : Interactable
    {
        [SerializeField] string fourDigitCode = "2031";
        [SerializeField] string lockLabel = "keypad";
        [SerializeField] GameObject revealOnUnlock;
        [SerializeField] bool finishRoute;
        [SerializeField] SwingDoorInteractable linkedDoor;
        [SerializeField] string requiredItemId;
        [SerializeField] string denialMessage;

        string entered = "";
        ExplorationHUD hud;
        bool unlocked;
        static CodeLockInteractable activeInput;
        static readonly Key[] NumberKeys = { Key.Digit0, Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4,
            Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        static readonly Key[] NumpadKeys = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
            Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
        public static bool InputActive => activeInput != null;
        public bool IsUnlocked => unlocked;
        public bool FinishesRoute => finishRoute;
        public event Action<CodeLockInteractable> Unlocked;
        public override string Prompt => unlocked ? "Open " + lockLabel : "Use " + lockLabel;

        public void Configure(string code, string label, GameObject contents = null, bool completesRoute = false,
            SwingDoorInteractable door = null, string itemRequirement = null, string deniedMessage = null)
        {
            fourDigitCode = code;
            lockLabel = label;
            revealOnUnlock = contents;
            finishRoute = completesRoute;
            linkedDoor = door;
            requiredItemId = itemRequirement;
            denialMessage = deniedMessage;
        }

        void Awake()
        {
            if (revealOnUnlock != null) revealOnUnlock.SetActive(false);
        }

        public override void Interact(PlayerInventory inventory)
        {
            if (unlocked || InputActive) return;
            if (!string.IsNullOrWhiteSpace(requiredItemId) &&
                (inventory == null || !inventory.Contains(requiredItemId)))
            {
                hud = FindFirstObjectByType<ExplorationHUD>();
                if (hud != null) hud.SetMessage(string.IsNullOrWhiteSpace(denialMessage)
                    ? "You need " + requiredItemId + "." : denialMessage);
                return;
            }
            hud = FindFirstObjectByType<ExplorationHUD>();
            entered = "";
            activeInput = this;
            ShowInput();
        }

        void Update()
        {
            if (activeInput != this || hud == null) return;
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.tabKey.wasPressedThisFrame)
            {
                CloseInput();
                return;
            }
            if (keyboard.backspaceKey.wasPressedThisFrame && entered.Length > 0)
                entered = entered.Substring(0, entered.Length - 1);
            for (int digit = 0; digit < 10; digit++)
            {
                if (keyboard[NumberKeys[digit]].wasPressedThisFrame || keyboard[NumpadKeys[digit]].wasPressedThisFrame)
                {
                    if (entered.Length < 4) entered += digit.ToString();
                    break;
                }
            }
            if (entered.Length == 4)
            {
                if (entered == fourDigitCode)
                {
                    unlocked = true;
                    if (revealOnUnlock != null) revealOnUnlock.SetActive(true);
                    if (linkedDoor != null) linkedDoor.UnlockAndOpen();
                    CloseInput();
                    Unlocked?.Invoke(this);
                }
                else entered = "";
            }
            if (InputActive) ShowInput();
        }

        void ShowInput() => hud.SetInteractionPrompt(lockLabel.ToUpperInvariant() + "  " + entered.PadRight(4, '_') + "   (0-9, Backspace, Tab to cancel)");
        void CloseInput()
        {
            if (activeInput == this) activeInput = null;
            if (hud != null) hud.SetInteractionPrompt(string.Empty);
        }
        void OnDisable() { if (InputActive) CloseInput(); }
    }
}
