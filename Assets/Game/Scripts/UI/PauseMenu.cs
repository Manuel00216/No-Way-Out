using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowHalls
{
    // Full-screen case file: actions on the left, the selected page on the right.
    sealed class PauseMenu
    {
        enum Page { Overview, Clues, Options, ConfirmRestart }

        sealed class MenuButton
        {
            public Button button;
            public Image background;
            public TMP_Text label;
            public bool chosen; // the current page, or the current value of a setting
        }

        readonly ExplorationHUD hud;
        readonly FirstPersonMotor player;
        readonly RectTransform content;
        Transform sheet; // the card the current page is written on
        readonly List<MenuButton> buttons = new List<MenuButton>();
        readonly List<MenuButton> pageButtons = new List<MenuButton>();
        readonly Button resume;
        readonly List<(TMP_Text label, string english, string tagalog)> translated = new List<(TMP_Text, string, string)>();
        Page page;
        int cluePage;

        public PauseMenu(GameObject pausePanel, ExplorationHUD owner, FirstPersonMotor motor)
        {
            hud = owner;
            player = motor;

            // Replace the plain "PAUSED" text that the scenes ship with.
            foreach (Transform child in pausePanel.transform) child.gameObject.SetActive(false);
            var shade = pausePanel.GetComponent<Image>();
            if (shade != null) shade.color = HudKit.Dim;

            var left = HudKit.Node("Sidebar", pausePanel.transform);
            HudKit.Place(left, new Vector2(0, 1), new Vector2(0, 1), new Vector2(72, -76), new Vector2(330, 0));
            HudKit.Column(left, 0, 0, 0, 0, 6);
            HudKit.FitHeight(left);
            var title = HudKit.Title(left, string.Empty, 60, HudKit.Text);
            title.enableAutoSizing = true;
            title.fontSizeMin = 34;
            title.fontSizeMax = 60;
            HudKit.Size(title, height: 96);
            title.alignment = TextAlignmentOptions.TopLeft;
            Translate(title, "PAUSED", "NAKA-PAUSE");

            resume = Side(left, "Resume", "Ipagpatuloy", () => player.SetPaused(false)).button;
            Side(left, "Collected clues", "Mga nakuhang clue", () => Show(Page.Clues));
            Side(left, "Options", "Mga setting", () => Show(Page.Options));
            Side(left, "Restart level", "Ulitin ang antas", () => Show(Page.ConfirmRestart));
            Side(left, "Main menu", "Pangunahing menu", QuitToMenu);

            content = HudKit.Node("Content", pausePanel.transform);
            HudKit.Place(content, new Vector2(0, 1), new Vector2(0, 1), new Vector2(480, -108), new Vector2(728, 0));
            HudKit.Column(content, 0, 0, 0, 0, 24);
            HudKit.FitHeight(content);
        }

        void Translate(TMP_Text label, string english, string tagalog)
        {
            translated.Add((label, english, tagalog));
            label.text = HudKit.T(english, tagalog);
        }

        // Button objects keep their English names in capitals; only the visible text changes.
        MenuButton Side(Transform parent, string english, string tagalog, Action action)
        {
            var item = Add(parent, english.ToUpperInvariant(), action, buttons);
            if (HudKit.TitleFont != null) item.label.font = HudKit.TitleFont;
            item.label.fontStyle = FontStyles.Normal;
            item.label.fontSize = 26;
            HudKit.Size(item.background, height: 52);
            Translate(item.label, english, tagalog);
            return item;
        }

        MenuButton PageButton(Transform parent, string id, string text, Action action)
        {
            var item = Add(parent, text, action, pageButtons);
            item.background.name = id;
            return item;
        }

        public void Open()
        {
            cluePage = 0;
            Show(Page.Overview);
            Select(resume.gameObject);
        }

        public void Tick(Keyboard keyboard)
        {
            var events = EventSystem.current;
            var selected = events != null ? events.currentSelectedGameObject : null;
            foreach (var item in buttons)
            {
                bool active = selected == item.button.gameObject;
                item.background.color = active ? HudKit.Selected : item.chosen ? HudKit.Marked : Color.clear;
                item.label.color = active || item.chosen ? Color.white : HudKit.Text;
            }
            foreach (var item in pageButtons)
            {
                bool active = selected == item.button.gameObject;
                item.background.color = item.chosen ? HudKit.Selected : active ? HudKit.Hover : HudKit.Button;
                item.label.color = active || item.chosen ? Color.white : HudKit.Text;
            }
            // Enter activates the selected button; with nothing selected it resumes.
            if (selected == null && keyboard != null && keyboard.enterKey.wasPressedThisFrame) player.SetPaused(false);
        }

        static void Select(GameObject target)
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target);
        }

        MenuButton Add(Transform parent, string text, Action action, List<MenuButton> list)
        {
            var background = HudKit.Box(text, parent, Color.clear);
            background.raycastTarget = true;
            HudKit.Size(background, height: 46);
            var layout = HudKit.Row(background, 0);
            layout.padding = new RectOffset(16, 16, 0, 0);
            var label = HudKit.Label(background.transform, text, 17, HudKit.Text, true);

            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => action());

            var hover = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            hover.callback.AddListener(_ => Select(background.gameObject));
            background.gameObject.AddComponent<EventTrigger>().triggers.Add(hover);

            var item = new MenuButton { button = button, background = background, label = label };
            list.Add(item);
            return item;
        }

        void Show(Page next)
        {
            page = next;
            pageButtons.Clear();
            HudKit.Clear(content);
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].chosen = page == Page.Clues && i == 1 || page == Page.Options && i == 2 || page == Page.ConfirmRestart && i == 3;
            if (page == Page.Overview) Overview();
            else if (page == Page.Clues) Clues();
            else if (page == Page.Options) Options();
            else ConfirmRestart();
        }

        // Paper for case notes, navy (like the main menu's panels) for settings.
        void Sheet(Color color)
        {
            var card = HudKit.Box("Sheet", content, color);
            HudKit.Column(card, 36, 36, 30, 30, 12);
            if (color == HudKit.Card) HudKit.Outline(card.transform, HudKit.Line, 1);
            sheet = card.transform;
        }

        void Caption(string text, Color color)
        {
            var label = HudKit.Label(sheet, text, 13, color, true);
            label.characterSpacing = 8;
        }

        TMP_Text Paragraph(Transform parent, string text, Color color, float size = 18)
        {
            var label = HudKit.Label(parent, text, size, color);
            label.alignment = TextAlignmentOptions.TopLeft;
            return label;
        }

        void Overview()
        {
            var game = LevelOneGame.Instance;
            var inventory = player.GetComponent<PlayerInventory>();
            int clues = inventory != null ? inventory.Clues.Count : 0;

            Sheet(HudKit.Paper);
            Caption((HudKit.T("CASE FILE", "TALAAN NG KASO") + " \u00b7 " + hud.LevelName).TrimEnd(' ', '\u00b7'), HudKit.InkRed);
            HudKit.Title(sheet, hud.Heading, 30, HudKit.Ink);
            Paragraph(sheet, hud.Objective, HudKit.Ink);
            var note = HudKit.Title(sheet, clues == 0
                ? HudKit.T("No clues collected yet.", "Wala pang nakuhang clue.")
                : HudKit.T("Clues collected: ", "Mga nakuhang clue: ") + clues, 19, HudKit.Ink);
            note.fontStyle = FontStyles.Italic;

            var grid = HudKit.Node("Controls", content);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(348, 22);
            layout.spacing = new Vector2(32, 10);
            foreach (var line in new[]
            {
                HudKit.T("WASD \u2014 Move", "WASD \u2014 Galaw"),
                HudKit.T("E \u2014 Interact", "E \u2014 Gamitin"),
                HudKit.T("Shift \u2014 Sprint", "Shift \u2014 Takbo"),
                "F \u2014 Flashlight",
                HudKit.T("H \u2014 Heal", "H \u2014 Gamot"),
                "J \u2014 Clues",
                HudKit.T("ESC \u2014 Resume", "ESC \u2014 Ipagpatuloy"),
            })
                HudKit.Label(grid, line, 16, HudKit.Muted);
            Paragraph(content, HudKit.T("Progress is saved automatically.", "Awtomatikong nase-save ang iyong progreso."), HudKit.Muted, 14);
        }

        void Clues()
        {
            var inventory = player.GetComponent<PlayerInventory>();
            int count = inventory != null ? inventory.Clues.Count : 0;
            Sheet(HudKit.Paper);
            Caption(HudKit.T("COLLECTED CLUES", "MGA NAKUHANG CLUE"), HudKit.InkRed);
            if (count == 0)
            {
                Paragraph(sheet, HudKit.T("Search desks and read the notes you find.", "Maghanap sa mga mesa at basahin ang mga makikitang tala."), HudKit.Ink);
                return;
            }
            cluePage = (cluePage % count + count) % count;
            var clue = inventory.Clues.ElementAt(cluePage);
            HudKit.Title(sheet, Loc.Tr(clue.Key), 28, HudKit.Ink);
            var body = Paragraph(sheet, Loc.Tr(clue.Value), HudKit.Ink);
            body.richText = false;
            body.enableAutoSizing = true;
            body.fontSizeMin = 13;
            body.fontSizeMax = 18;
            HudKit.Size(body, height: 250);
            Caption((cluePage + 1) + " / " + count, HudKit.InkRed);
            if (count < 2) return;
            var row = HudKit.Node("Pager", content);
            HudKit.Row(row, 12);
            HudKit.Size(PageButton(row, "PREVIOUS", HudKit.T("PREVIOUS", "NAKARAAN"), () => Turn(-1)).background, 160, 46);
            HudKit.Size(PageButton(row, "NEXT", HudKit.T("NEXT", "SUSUNOD"), () => Turn(1)).background, 150, 46);
        }

        void Turn(int direction)
        {
            cluePage += direction;
            Show(Page.Clues);
            Reselect(direction < 0 ? "PREVIOUS" : "NEXT");
        }

        void Reselect(string id)
        {
            var item = pageButtons.FirstOrDefault(entry => entry.button.name == id);
            if (item != null) Select(item.button.gameObject);
        }

        // The same settings and preference keys as the main menu's Options screen.
        void Options()
        {
            Sheet(HudKit.Card);
            HudKit.Title(sheet, HudKit.T("Options", "Mga setting"), 30, HudKit.Text);
            float volume = Mathf.Clamp01(PlayerPrefs.GetFloat("HollowHalls.Volume", .8f));
            float sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("HollowHalls.MouseSensitivity", .12f), .04f, .40f);
            bool fullscreen = PlayerPrefs.GetInt("HollowHalls.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            int quality = Mathf.Clamp(PlayerPrefs.GetInt("NoWayOut.GraphicsQuality", 1), 0, 2);
            int language = PlayerPrefs.GetInt("HollowHalls.Language", 0) == 1 ? 1 : 0;

            var row = Setting(HudKit.T("Master volume", "Lakas ng tunog"));
            Stepper(row, "VOLUME", Mathf.RoundToInt(volume * 100) + "%", direction => SetVolume(volume + direction * .1f));

            row = Setting(HudKit.T("Mouse sensitivity", "Sensitibidad ng mouse"));
            Stepper(row, "SENSITIVITY", sensitivity.ToString("0.00"), direction => SetSensitivity(sensitivity + direction * .02f));

            row = Setting(HudKit.T("Display mode", "Mode ng display"));
            Choice(row, "WINDOWED", HudKit.T("WINDOWED", "NASA WINDOW"), 150, !fullscreen, () => SetFullscreen(false));
            Choice(row, "FULLSCREEN", HudKit.T("FULLSCREEN", "BUONG SCREEN"), 164, fullscreen, () => SetFullscreen(true));

            row = Setting(HudKit.T("Graphics quality", "Kalidad ng graphics"));
            Choice(row, "LOW", HudKit.T("LOW", "MABABA"), 100, quality == 0, () => SetQuality(0));
            Choice(row, "STANDARD", HudKit.T("STANDARD", "KARANIWAN"), 146, quality == 1, () => SetQuality(1));
            Choice(row, "HIGH", HudKit.T("HIGH", "MATAAS"), 100, quality == 2, () => SetQuality(2));

            row = Setting(HudKit.T("Language", "Wika"));
            Choice(row, "ENGLISH", "ENGLISH", 150, language == 0, () => SetLanguage(0));
            Choice(row, "TAGALOG", "TAGALOG", 150, language == 1, () => SetLanguage(1));

            var reset = PageButton(sheet, "RESTORE DEFAULTS", HudKit.T("RESTORE DEFAULTS", "IBALIK SA DEFAULT"), () =>
            {
                SetVolume(.8f);
                SetSensitivity(.12f);
                SetFullscreen(true);
                SetQuality(1);
                SetLanguage(0);
                Apply("RESTORE DEFAULTS");
            });
            reset.label.alignment = TextAlignmentOptions.Midline;
        }

        RectTransform Setting(string name)
        {
            var row = HudKit.Node(name, sheet);
            HudKit.Row(row, 8);
            HudKit.Size(row, height: 46);
            HudKit.Size(HudKit.Label(row, name, 17, HudKit.Text), flexibleWidth: 1);
            return row;
        }

        void Stepper(Transform row, string id, string value, Action<int> change)
        {
            HudKit.Size(PageButton(row, id + " -", "-", () => { change(-1); Apply(id + " -"); }).background, 46, 46);
            var number = HudKit.Label(row, value, 18, HudKit.Text, true);
            number.alignment = TextAlignmentOptions.Center;
            HudKit.Size(number, 72);
            HudKit.Size(PageButton(row, id + " +", "+", () => { change(1); Apply(id + " +"); }).background, 46, 46);
        }

        void Choice(Transform row, string id, string text, float width, bool chosen, Action action)
        {
            var item = PageButton(row, id, text, () => { action(); Apply(id); });
            item.chosen = chosen;
            item.label.fontSize = 16;
            item.label.alignment = TextAlignmentOptions.Midline;
            HudKit.Size(item.label, flexibleWidth: 1);
            HudKit.Size(item.background, width, 46);
        }

        // Save, redraw the page with the new values and keep the same control selected.
        void Apply(string id)
        {
            PlayerPrefs.Save();
            Show(Page.Options);
            Reselect(id);
        }

        static void SetVolume(float value)
        {
            value = Mathf.Clamp01(value);
            AudioListener.volume = value;
            PlayerPrefs.SetFloat("HollowHalls.Volume", value);
        }

        void SetSensitivity(float value)
        {
            value = Mathf.Clamp(value, .04f, .40f);
            player.SetSensitivity(value);
            PlayerPrefs.SetFloat("HollowHalls.MouseSensitivity", value);
        }

        static void SetFullscreen(bool value)
        {
            if (!Application.isEditor) Screen.fullScreen = value;
            PlayerPrefs.SetInt("HollowHalls.Fullscreen", value ? 1 : 0);
        }

        static void SetQuality(int value)
        {
            MainMenuController.ApplyGraphicsQuality(value);
            PlayerPrefs.SetInt("NoWayOut.GraphicsQuality", value);
        }

        void SetLanguage(int value)
        {
            PlayerPrefs.SetInt("HollowHalls.Language", value);
            foreach (var entry in translated) entry.label.text = HudKit.T(entry.english, entry.tagalog);
            hud.RefreshLanguage();
        }

        void ConfirmRestart()
        {
            Sheet(HudKit.Card);
            HudKit.Title(sheet, HudKit.T("Restart level?", "Ulitin ang antas?"), 30, HudKit.Text);
            Paragraph(sheet, HudKit.T("Your progress in this run will be lost and the level starts from the beginning.",
                "Mawawala ang progreso mo sa larong ito at magsisimula ulit ang antas."), HudKit.Text);
            var cancel = PageButton(sheet, "KEEP PLAYING", HudKit.T("KEEP PLAYING", "MAGPATULOY"), () => player.SetPaused(false));
            PageButton(sheet, "YES, RESTART", HudKit.T("YES, RESTART", "OO, ULITIN"), Restart);
            Select(cancel.button.gameObject);
        }

        void Restart()
        {
            if (LevelOneGame.Instance != null) LevelOneGame.Instance.RestartLevel();
            else
            {
                player.SetPaused(false);
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        void QuitToMenu()
        {
            LevelOneGame.Instance?.Save();
            player.SetPaused(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("MainMenu");
        }
    }
}
