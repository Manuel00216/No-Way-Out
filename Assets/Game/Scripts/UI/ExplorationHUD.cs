using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Text;
using UnityEngine.UI;

namespace HollowHalls
{
    public sealed class ExplorationHUD : MonoBehaviour
    {
        [SerializeField] FirstPersonMotor player;
        [SerializeField] GameObject pausePanel;
        TMP_Text interactionPrompt;
        TMP_Text objectiveLabel;
        TMP_Text messageLabel;
        float messageUntil;
        GameObject cluePanel;
        TMP_Text clueText;
        TMP_Text controlsLabel;
        TMP_Text survivalLabel;
        TMP_Text aimReticle;
        bool cluesOpen;
        int cluePage;

        void Awake() => EnsureLabels();

        public void Configure(FirstPersonMotor motor, GameObject panel)
        {
            player = motor;
            pausePanel = panel;
            EnsureLabels();
            SetInteractionPrompt(string.Empty);
            SetObjective("Explore the classroom and find useful supplies.");
        }

        void EnsureLabels()
        {
            if (interactionPrompt == null) interactionPrompt = transform.Find("InteractionPrompt")?.GetComponent<TMP_Text>();
            if (objectiveLabel == null) objectiveLabel = transform.Find("CurrentObjective")?.GetComponent<TMP_Text>();
            if (messageLabel == null) messageLabel = transform.Find("PickupMessage")?.GetComponent<TMP_Text>();
            if (interactionPrompt == null) interactionPrompt = CreateLabel("InteractionPrompt", new Vector2(0, -72), new Vector2(800, 42), new Vector2(.5f, .5f), 22);
            if (objectiveLabel == null) objectiveLabel = CreateLabel("CurrentObjective", new Vector2(30, -105), new Vector2(700, 68), new Vector2(0, 1), 18);
            objectiveLabel.rectTransform.sizeDelta = new Vector2(700, 110);
            if (messageLabel == null) messageLabel = CreateLabel("PickupMessage", new Vector2(0, 80), new Vector2(900, 100), new Vector2(.5f, .5f), 19);
            if (controlsLabel == null) controlsLabel = transform.Find("ExplorationControls")?.GetComponent<TMP_Text>();
            if (controlsLabel == null) controlsLabel = CreateLabel("ExplorationControls", new Vector2(30, 20),
                new Vector2(1100, 35), Vector2.zero, 14);
            controlsLabel.text = "E  Interact     J  Collected clues     F  Flashlight     H  Heal     ESC  Pause";
            if (survivalLabel == null) survivalLabel = transform.Find("SurvivalStatus")?.GetComponent<TMP_Text>();
            if (survivalLabel == null) survivalLabel = CreateLabel("SurvivalStatus", new Vector2(-25, -105),
                new Vector2(270, 50), Vector2.one, 16);
            survivalLabel.alignment = TextAlignmentOptions.TopRight;
            if (aimReticle == null) aimReticle = transform.Find("AimReticle")?.GetComponent<TMP_Text>();
            if (aimReticle == null) aimReticle = CreateLabel("AimReticle", Vector2.zero, new Vector2(22, 22), new Vector2(.5f, .5f), 14);
            aimReticle.text = "+";
            aimReticle.color = new Color(1f, 1f, 1f, .75f);
        }

        TMP_Text CreateLabel(string labelName, Vector2 position, Vector2 size, Vector2 anchor, float fontSize)
        {
            var go = new GameObject(labelName, typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var label = go.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = anchor.x == .5f ? TextAlignmentOptions.Center : TextAlignmentOptions.TopLeft;
            label.raycastTarget = false;
            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return label;
        }

        public void SetInteractionPrompt(string value)
        {
            if (interactionPrompt == null) return;
            interactionPrompt.text = value;
            interactionPrompt.gameObject.SetActive(!string.IsNullOrWhiteSpace(value));
        }

        public void SetObjective(string value)
        {
            if (objectiveLabel != null) objectiveLabel.text = string.IsNullOrWhiteSpace(value) ? string.Empty : "OBJECTIVE\n" + value;
        }

        public void SetMessage(string value, float seconds = 5f)
        {
            EnsureLabels();
            messageLabel.text = value;
            messageUntil = Time.unscaledTime + seconds;
        }

        void Update()
        {
            if (messageLabel != null && messageLabel.text.Length > 0 && Time.unscaledTime >= messageUntil)
                messageLabel.text = string.Empty;
            if (player == null || pausePanel == null) return;
            if (aimReticle != null) aimReticle.gameObject.SetActive(!player.Paused && !player.ReadingClues && !player.RunEnded);
            controlsLabel.text = player.Restrained ? "E  Free your hands to start walking     ESC  Pause" :
                !player.Paused && !player.RunEnded && Cursor.lockState != CursorLockMode.Locked ?
                "Click the Game view to capture the mouse     WASD  Move     ESC  Pause" :
                "WASD  Move     E  Interact     J  Collected clues     F  Flashlight     H  Heal     ESC  Pause";
            var health = player.GetComponent<PlayerHealth>();
            if (survivalLabel != null && health != null)
                survivalLabel.text = "HEALTH  " + health.CurrentHealth + "/" + health.MaxHealth + "\nFLASHLIGHT  " + Mathf.CeilToInt(player.FlashlightCharge / 120f * 100f) + "%";
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.jKey.wasPressedThisFrame && !player.Paused &&
                !player.RunEnded && !CodeLockInteractable.InputActive) SetCluesOpen(!cluesOpen);
            if (cluesOpen && keyboard != null && !player.Paused)
            {
                int direction = keyboard.rightArrowKey.wasPressedThisFrame ? 1 : keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 0;
                if (direction != 0) { cluePage += direction; SetCluesOpen(true); }
            }
            pausePanel.SetActive(player.Paused);
            if (player.Paused && pausePanel != null) pausePanel.transform.SetAsLastSibling();
            if (player.Paused && Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame)
                player.SetPaused(false);
        }

        void SetCluesOpen(bool open)
        {
            if (cluePanel == null)
            {
                cluePanel = new GameObject("CollectedClues", typeof(RectTransform), typeof(Image));
                cluePanel.transform.SetParent(transform, false);
                var rect = cluePanel.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(.12f, .18f);
                rect.anchorMax = new Vector2(.88f, .82f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                cluePanel.GetComponent<Image>().color = new Color(.025f, .04f, .055f, .97f);
                clueText = CreateLabel("ClueText", Vector2.zero, Vector2.zero, new Vector2(0, 1), 21);
                clueText.transform.SetParent(cluePanel.transform, false);
                clueText.rectTransform.anchorMin = Vector2.zero;
                clueText.rectTransform.anchorMax = Vector2.one;
                clueText.rectTransform.offsetMin = new Vector2(30, 30);
                clueText.rectTransform.offsetMax = new Vector2(-30, -30);
                clueText.richText = false;
            }
            cluesOpen = open;
            player.ReadingClues = open;
            cluePanel.SetActive(open);
            if (open)
            {
                var inventory = player.GetComponent<PlayerInventory>();
                int count = inventory == null ? 0 : inventory.Clues.Count;
                cluePage = Mathf.Clamp(cluePage, 0, Mathf.Max(0, count - 1));
                var text = new StringBuilder("COLLECTED CLUES  " + (cluePage + 1) + "/" + Mathf.Max(1, count) + "\n\n");
                if (inventory == null || inventory.Clues.Count == 0)
                    text.Append("Search desks and read the notes you find.\n");
                else
                {
                    int index = 0;
                    foreach (var clue in inventory.Clues)
                        if (index++ == cluePage) text.Append(clue.Key.ToUpperInvariant()).Append('\n').Append(clue.Value).Append("\n\n");
                }
                text.Append("\nLeft / Right arrows: previous / next clue.\nPress J to return to the game.");
                clueText.text = text.ToString();
                cluePanel.transform.SetAsLastSibling();
                SetInteractionPrompt(string.Empty);
            }
            else if (player.IsHiding) SetInteractionPrompt("[E] Leave hiding place");
        }

        void OnDisable()
        {
            cluesOpen = false;
            if (player != null) player.ReadingClues = false;
            if (cluePanel != null) cluePanel.SetActive(false);
        }
    }
}
