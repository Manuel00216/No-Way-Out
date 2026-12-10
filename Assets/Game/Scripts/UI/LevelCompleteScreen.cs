using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HollowHalls
{
    // Shown after escaping a level: go on to the next one, replay, or leave to the main menu.
    // The keys are handled by LevelOneGame; this screen is thrown away when a level loads.
    public sealed class LevelCompleteScreen : MonoBehaviour
    {
        CanvasGroup content;
        float opened;

        public static void Show(LevelOneGame game)
        {
            // Hide the gameplay HUD; this screen replaces its escape message.
            foreach (var other in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) other.enabled = false;
            var screen = new GameObject("LevelCompleteScreen").AddComponent<LevelCompleteScreen>();
            screen.opened = Time.unscaledTime;
            screen.Build(game);
        }

        void Build(LevelOneGame game)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            gameObject.AddComponent<GraphicRaycaster>();
            EnsureUiInput();

            var shade = HudKit.Box("Shade", transform, new Color(.02f, .015f, .02f, .82f));
            HudKit.Stretch(shade.rectTransform);
            var root = HudKit.Node("Content", transform);
            HudKit.Stretch(root);
            content = root.gameObject.AddComponent<CanvasGroup>();
            content.alpha = 0;

            int level = game.LevelNumber;
            bool last = level >= 5;
            var title = HudKit.Title(root, HudKit.T("YOU ESCAPED", "NAKATAKAS KA"), 62, HudKit.Paper);
            title.alignment = TextAlignmentOptions.Center;
            title.characterSpacing = 4;
            HudKit.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 90), new Vector2(900, 84));
            var line = HudKit.Label(root, last
                ? HudKit.T("Nightmare complete. You finished the campaign.", "Tapos na ang Nightmare. Natapos mo ang buong laro.")
                : HudKit.T("Level " + level + " complete. Level " + (level + 1) + " unlocked.",
                    "Tapos na ang Level " + level + ". Bukas na ang Level " + (level + 1) + "."), 20, HudKit.Accent);
            line.alignment = TextAlignmentOptions.Center;
            HudKit.Place(line.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(900, 30));

            if (last)
            {
                Choice(root, "REPLAY", HudKit.T("REPLAY  [ENTER]", "ULITIN  [ENTER]"), -145, HudKit.Selected, game.RestartLevel);
                Choice(root, "MAIN MENU", HudKit.T("MAIN MENU  [M]", "PANGUNAHING MENU  [M]"), 145, HudKit.Card, game.OpenMainMenu);
            }
            else
            {
                Choice(root, "NEXT LEVEL", HudKit.T("NEXT LEVEL  [ENTER]", "SUSUNOD NA LEVEL  [ENTER]"), -290, HudKit.Selected, game.NextLevel);
                Choice(root, "REPLAY", HudKit.T("REPLAY  [R]", "ULITIN  [R]"), 0, HudKit.Card, game.RestartLevel);
                Choice(root, "MAIN MENU", HudKit.T("MAIN MENU  [M]", "PANGUNAHING MENU  [M]"), 290, HudKit.Card, game.OpenMainMenu);
            }
        }

        // Level scenes ship without UI input, which end-screen buttons need to be clickable.
        public static void EnsureUiInput()
        {
            if (EventSystem.current != null) return;
            var system = new GameObject("HudEventSystem", typeof(EventSystem));
            system.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        static void Choice(Transform parent, string id, string text, float x, Color color, UnityEngine.Events.UnityAction action)
        {
            var box = HudKit.Box(id, parent, color);
            HudKit.Place(box.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, -80), new Vector2(270, 56));
            HudKit.Outline(box.transform, HudKit.Border, 1);
            var label = HudKit.Label(box.transform, text, 17, HudKit.Text, true);
            label.alignment = TextAlignmentOptions.Center;
            label.characterSpacing = 4;
            HudKit.Stretch(label.rectTransform);
            var button = box.gameObject.AddComponent<Button>();
            // HudKit boxes ignore the mouse unless asked.
            box.raycastTarget = true;
            button.targetGraphic = box;
            button.onClick.AddListener(action);
        }

        void Update()
        {
            content.alpha = Mathf.Clamp01((Time.unscaledTime - opened) / .6f);
            // Escape or a focus change may lock the cursor again; the buttons need it.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
