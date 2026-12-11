using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HollowHalls
{
    // Shown after escaping a level: a pop-up announcing the level just unlocked, then go on,
    // replay, or leave to the main menu. Each level has its own name, colour and "what's new".
    // The keys are handled by LevelOneGame; this screen is thrown away when a level loads.
    public sealed class LevelCompleteScreen : MonoBehaviour
    {
        CanvasGroup content;
        float opened;

        sealed class Unlock
        {
            public string Name, Mark;
            public Color Colour;
            public string[] News;
        }

        public static void Show(LevelOneGame game)
        {
            // Hide the gameplay HUD; this screen replaces its escape message.
            foreach (var other in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) other.enabled = false;
            var screen = new GameObject("LevelCompleteScreen").AddComponent<LevelCompleteScreen>();
            screen.opened = Time.unscaledTime;
            screen.Build(game);
        }

        // What the player is about to enter. List only what the level really contains.
        static Unlock For(int level)
        {
            switch (level)
            {
                case 2:
                    return new Unlock
                    {
                        Name = "MEDIUM · COMPUTER LAB", Mark = "010110",
                        Colour = new Color32(98, 196, 212, 255),
                        News = new[]
                        {
                            HudKit.T("The second floor: take the stairs across from Admission", "Ang second floor: umakyat sa hagdan sa tapat ng Admission"),
                            HudKit.T("A key for the curved stair and Room 205", "Susi para sa pakurbang hagdan at Room 205"),
                            HudKit.T("A code vault, 8 tasks and more cannibals", "Isang code vault, 8 gawain at mas maraming kanibal"),
                        }
                    };
                case 3:
                    return new Unlock
                    {
                        Name = "HARD · KITCHEN SHIFT", Mark = "1/2 CUP",
                        Colour = new Color32(236, 176, 82, 255),
                        News = new[]
                        {
                            HudKit.T("The third floor, reached with a rope and grappling hook", "Ang third floor, gamit ang lubid at grappling hook"),
                            HudKit.T("A key for the curved stair and High Sage Lab", "Susi para sa pakurbang hagdan at High Sage Lab"),
                            HudKit.T("10 tasks, and the way out is through the basement", "10 gawain, at sa basement ang labasan"),
                        }
                    };
                case 4:
                    return new Unlock
                    {
                        Name = "EXTREME · LOST TOUR", Mark = "N  E  S  W",
                        Colour = new Color32(128, 198, 126, 255),
                        News = new[]
                        {
                            HudKit.T("Underground parking and its vehicle ramp", "Underground parking at ang rampa ng sasakyan"),
                            HudKit.T("A crowbar for boarded doors", "Crowbar para sa mga napakuang pinto"),
                            HudKit.T("12 tasks and more cannibals", "12 gawain at mas maraming kanibal"),
                        }
                    };
                default:
                    return new Unlock
                    {
                        Name = "NIGHTMARE · FINAL EXAM", Mark = "FINAL EXAM",
                        Colour = new Color32(232, 92, 80, 255),
                        News = new[]
                        {
                            HudKit.T("The gym, and a 60-second final puzzle", "Ang gym, at 60 segundong huling palaisipan"),
                            HudKit.T("Bolt cutters, and a broken bell to silence", "Bolt cutters, at sirang kampanang dapat patahimikin"),
                            HudKit.T("14 tasks and more cannibals", "14 gawain at mas maraming kanibal"),
                        }
                    };
            }
        }

        static string Ferdie(int level) =>
            level == 1 ? HudKit.T("Ferdie is somewhere in this building. Find him.", "Nasa gusaling ito si Ferdie. Hanapin mo siya.") :
            level == 2 ? HudKit.T("Ferdie is alive. Keep going up.", "Buhay si Ferdie. Umakyat ka pa.") :
            level == 3 ? HudKit.T("Ferdie is hiding with nothing to eat. Hurry.", "Nagtatago si Ferdie at walang makain. Bilisan mo.") :
            HudKit.T("Ferdie is trapped in the gym. Get him out.", "Nakakulong si Ferdie sa gym. Ilabas mo siya.");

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

            int level = game.LevelNumber;
            bool last = level >= 5;
            var next = last ? null : For(level + 1);
            Color colour = last ? new Color32(236, 204, 112, 255) : next.Colour;

            var shade = HudKit.Box("Shade", transform, new Color(.02f, .015f, .02f, .9f));
            HudKit.Stretch(shade.rectTransform);
            // A large faint mark under the buttons gives each level's pop-up its own look.
            Line(transform, last ? "NO WAY OUT" : next.Mark, 110, new Color(colour.r, colour.g, colour.b, .22f), -265, 140, true)
                .characterSpacing = 12;

            var root = HudKit.Node("Content", transform);
            HudKit.Stretch(root);
            content = root.gameObject.AddComponent<CanvasGroup>();
            content.alpha = 0;

            Line(root, (last ? HudKit.T("NIGHTMARE COMPLETE", "TAPOS NA ANG NIGHTMARE")
                : HudKit.T("LEVEL " + level + " COMPLETE", "TAPOS NA ANG LEVEL " + level)) +
                "  ·  " + StoryPages.LevelTitle(level).ToUpperInvariant(), 18, HudKit.Text, 250, 28, false, true)
                .characterSpacing = 10;
            Line(root, last ? HudKit.T("YOU ESCAPED!", "NAKATAKAS KA!")
                : HudKit.T("YOU UNLOCKED LEVEL " + (level + 1), "NABUKSAN MO ANG LEVEL " + (level + 1)), 56, HudKit.Paper, 192, 78, true)
                .characterSpacing = 4;
            Line(root, last ? HudKit.T("ALL 5 LEVELS FINISHED", "TAPOS ANG LAHAT NG 5 LEVEL")
                : StoryPages.LevelTitle(level + 1).ToUpperInvariant() + " · " + next.Name, 22, colour, 138, 32, false, true)
                .characterSpacing = 8;

            var card = HudKit.Box("News", root, HudKit.Card);
            HudKit.Place(card.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 32), new Vector2(700, 150));
            HudKit.Outline(card.transform, colour, 2);
            if (last)
            {
                int pages = StoryPages.InJournal().Count;
                Line(card.transform, HudKit.T("You made it out and finished the campaign.",
                    "Nakalabas ka at natapos mo ang buong laro."), 20, HudKit.Text, 22, 40, false);
                Line(card.transform, StoryPages.All
                    ? HudKit.T("All 5 story pages found. You're coming back for them.", "Nakita ang lahat ng 5 pahina. Babalikan ninyo sila.")
                    : HudKit.T("Story pages: " + pages + " of 5  ·  find all five for the true ending",
                        "Mga pahina: " + pages + " sa 5  ·  hanapin ang lima para sa tunay na wakas"),
                    17, new Color32(201, 164, 92, 255), -26, 30, false, true);
            }
            else
            {
                Line(card.transform, HudKit.T("WHAT'S NEW", "ANO ANG BAGO"), 14, colour, 50, 22, false, true).characterSpacing = 10;
                for (int i = 0; i < next.News.Length; i++)
                    Line(card.transform, next.News[i], 18, HudKit.Text, 16 - i * 31, 28, false);
            }

            // Why the player is going on.
            if (!last)
                Line(root, Ferdie(level), 18, HudKit.Paper, -58, 28, false, true);

            // Levels 1-3 end on a stairway, and the next level starts back in Room 101.
            if (level < 4)
                Line(root, HudKit.T("You were caught on the stairs and woke up in Room 101.",
                    "Nahuli ka sa hagdan at nagising ka sa Room 101."), 16, HudKit.Muted, -86, 24, false);

            // One of the nurse's pages hides in every level: say how many are found.
            if (!last)
            {
                int pages = StoryPages.InJournal().Count;
                Line(root, StoryPages.Found(level)
                    ? HudKit.T("Story pages: " + pages + " of 5  ·  find all five for the true ending",
                        "Mga pahina: " + pages + " sa 5  ·  hanapin ang lima para sa tunay na wakas")
                    : HudKit.T("Story pages: " + pages + " of 5  ·  one is still hidden in this level",
                        "Mga pahina: " + pages + " sa 5  ·  may isang nakatago pa sa level na ito"),
                    16, new Color32(201, 164, 92, 255), -114, 24, false);
            }

            if (last)
            {
                Choice(root, "REPLAY", HudKit.T("REPLAY  [ENTER]", "ULITIN  [ENTER]"), -145, HudKit.Selected, game.RestartLevel);
                Choice(root, "MAIN MENU", HudKit.T("MAIN MENU  [M]", "PANGUNAHING MENU  [M]"), 145, HudKit.Card, game.OpenMainMenu);
            }
            else
            {
                Choice(root, "NEXT LEVEL", HudKit.T("PLAY LEVEL " + (level + 1) + "  [ENTER]", "LARUIN ANG LEVEL " + (level + 1) + "  [ENTER]"),
                    -290, HudKit.Selected, game.NextLevel);
                Choice(root, "REPLAY", HudKit.T("REPLAY  [R]", "ULITIN  [R]"), 0, HudKit.Card, game.RestartLevel);
                Choice(root, "MAIN MENU", HudKit.T("MAIN MENU  [M]", "PANGUNAHING MENU  [M]"), 290, HudKit.Card, game.OpenMainMenu);
            }

            // A lock clanking open: one strike for each level now unlocked.
            var speaker = gameObject.AddComponent<AudioSource>();
            speaker.ignoreListenerPause = true;
            var strikes = new float[Mathf.Clamp(level + 1, 2, 5)];
            for (int i = 0; i < strikes.Length; i++) strikes[i] = i * .16f;
            speaker.PlayOneShot(GateVisual.Metal("Level unlocked", 1.4f, strikes, 5f), .6f);
        }

        static TextMeshProUGUI Line(Transform parent, string text, float size, Color colour, float y, float height,
            bool title, bool bold = false)
        {
            var label = title ? HudKit.Title(parent, text, size, colour) : HudKit.Label(parent, text, size, colour, bold);
            label.alignment = TextAlignmentOptions.Center;
            HudKit.Place(label.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(1000, height));
            return label;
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
            HudKit.Place(box.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, -166), new Vector2(270, 56));
            HudKit.Outline(box.transform, HudKit.Border, 1);
            var label = HudKit.Label(box.transform, text, 16, HudKit.Text, true);
            label.alignment = TextAlignmentOptions.Center;
            label.characterSpacing = 3;
            HudKit.Stretch(label.rectTransform);
            var button = box.gameObject.AddComponent<Button>();
            // HudKit boxes ignore the mouse unless asked.
            box.raycastTarget = true;
            button.targetGraphic = box;
            button.onClick.AddListener(action);
        }

        void Update()
        {
            float age = Time.unscaledTime - opened;
            content.alpha = Mathf.Clamp01(age / .3f);
            // Pop in with a slight overshoot.
            float t = Mathf.Clamp01(age / .45f) - 1f;
            content.transform.localScale = Vector3.one * (.8f + .2f * (1f + 2.7f * t * t * t + 1.7f * t * t));
            // Escape or a focus change may lock the cursor again; the buttons need it.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
