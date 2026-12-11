using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using TMPro;
using System.Text;
using UnityEngine.UI;

namespace HollowHalls
{
    public sealed class ExplorationHUD : MonoBehaviour
    {
        [SerializeField] FirstPersonMotor player;
        [SerializeField] GameObject pausePanel;

        static readonly Regex ObjectiveHeader = new Regex(@"^([A-Z]+)\s+(\d+)/(\d+)$");
        static readonly Regex KeyPrompt = new Regex(@"\[(\w+)\]\s*");

        bool built;
        readonly List<(TMP_Text label, string english, string tagalog)> translated = new List<(TMP_Text, string, string)>();
        RectTransform gameplay;
        TMP_Text objectiveCounter;
        string promptSource = string.Empty;
        string messageSource = string.Empty;
        RectTransform objectiveRows;
        GameObject objectivePanel;
        string objective = string.Empty;
        string description = string.Empty;
        int taskNumber, taskTotal;
        string taskLevel = string.Empty;
        // The current task's to-do list; null while only a sentence is shown.
        string stepSignature, stepTitle;
        readonly System.Collections.Generic.List<(string text, bool done)> stepList = new();
        float nextStepCheck;

        RectTransform promptPanel;
        GameObject promptKeyBox;
        TMP_Text promptKey, promptLabel;
        GameObject messagePanel;
        TMP_Text messageLabel;
        float messageUntil;
        GameObject subtitlePanel;
        TMP_Text subtitleLabel;
        float subtitleUntil;

        GameObject statusPanel, chips, reticle, mouseHint;
        TMP_Text healthValue, lightValue;
        Image healthBar, lightBar;

        PauseMenu pauseMenu;
        bool wasPaused;
        PlayerHealth health;
        PlayerInventory inventory;

        GameObject cluePanel;
        TMP_Text clueText;
        bool cluesOpen;
        int cluePage;

        public string Objective => Loc.Tr(description);
        public string LevelName => Loc.Tr(taskLevel);
        public string Heading => stepSignature != null ? stepTitle : HudKit.T("Current objective", "Kasalukuyang layunin");

        void Awake() => Build();

        public void Configure(FirstPersonMotor motor, GameObject panel)
        {
            player = motor;
            pausePanel = panel;
            Build();
            SetInteractionPrompt(string.Empty);
            SetObjective("Explore the classroom and find useful supplies.");
        }

        void Build()
        {
            // Editor scene builders call Configure; the interface itself only exists while playing.
            if (built || !Application.isPlaying) return;
            built = true;

            // Scenes still contain the earlier plain-text labels; hide them.
            foreach (Transform child in transform)
                if (child.gameObject != pausePanel && child.name != "PausePanel") child.gameObject.SetActive(false);

            gameplay = HudKit.Node("GameplayHud", transform);
            HudKit.Stretch(gameplay);
            BuildObjectivePanel();
            BuildReticleAndPrompt();
            BuildMessage();
            BuildStatus();
            BuildChips();
            InventoryBar.Create(gameplay);
        }

        void BuildObjectivePanel()
        {
            var panel = HudKit.Box("Objectives", gameplay, HudKit.Panel);
            objectivePanel = panel.gameObject;
            HudKit.Place(panel.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -36), new Vector2(370, 0));
            HudKit.Column(panel, 22, 22, 16, 18, 8);
            HudKit.FitHeight(panel);

            objectiveCounter = HudKit.Label(panel.transform, string.Empty, 13, HudKit.Accent, true);
            objectiveCounter.characterSpacing = 8;

            objectiveRows = HudKit.Node("Rows", panel.transform);
            HudKit.Column(objectiveRows, 0, 0, 0, 0, 7);
        }

        void BuildReticleAndPrompt()
        {
            var dot = HudKit.Box("Reticle", gameplay, HudKit.Text);
            HudKit.Place(dot.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(5, 5));
            reticle = dot.gameObject;

            var panel = HudKit.Box("Prompt", gameplay, HudKit.Panel);
            promptPanel = panel.rectTransform;
            var row = HudKit.Row(panel, 14);
            row.padding = new RectOffset(10, 22, 10, 10);
            HudKit.Fit(panel);

            var keyBox = HudKit.Node("Key", panel.transform);
            promptKeyBox = keyBox.gameObject;
            HudKit.Size(keyBox, 38, 38);
            HudKit.Outline(keyBox, HudKit.Text, 2);
            promptKey = HudKit.Label(keyBox, "E", 20, HudKit.Text, true);
            promptKey.alignment = TextAlignmentOptions.Center;
            HudKit.Stretch(promptKey.rectTransform);

            promptLabel = HudKit.Title(panel.transform, string.Empty, 24, HudKit.Text);
            promptPanel.gameObject.SetActive(false);
        }

        void BuildMessage()
        {
            var panel = HudKit.Box("Message", gameplay, HudKit.Panel);
            messagePanel = panel.gameObject;
            HudKit.Place(panel.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 104), new Vector2(520, 0));
            HudKit.Column(panel, 20, 20, 12, 12, 0);
            HudKit.FitHeight(panel);
            messageLabel = HudKit.Label(panel.transform, string.Empty, 18, HudKit.Text);
            messageLabel.alignment = TextAlignmentOptions.Center;
            messagePanel.SetActive(false);

            var subtitle = HudKit.Box("Subtitle", gameplay, HudKit.Panel);
            subtitlePanel = subtitle.gameObject;
            HudKit.Place(subtitle.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -36), new Vector2(420, 0));
            HudKit.Column(subtitle, 18, 18, 8, 8, 0);
            HudKit.FitHeight(subtitle);
            subtitleLabel = HudKit.Label(subtitle.transform, string.Empty, 18, HudKit.Accent);
            subtitleLabel.alignment = TextAlignmentOptions.Center;
            subtitlePanel.SetActive(false);
        }

        void BuildStatus()
        {
            var panel = HudKit.Node("Status", gameplay);
            statusPanel = panel.gameObject;
            HudKit.Place(panel, Vector2.zero, Vector2.zero, new Vector2(40, 36), new Vector2(250, 0));
            HudKit.Column(panel, 0, 0, 0, 0, 12);
            HudKit.FitHeight(panel);
            healthBar = Meter(panel, "HEALTH", "KALUSUGAN", HudKit.Health, out healthValue);
            lightBar = Meter(panel, "FLASHLIGHT", "FLASHLIGHT", HudKit.Light, out lightValue);
        }

        Image Meter(Transform parent, string name, string tagalog, Color color, out TMP_Text value)
        {
            var meter = HudKit.Node(name, parent);
            HudKit.Column(meter, 0, 0, 0, 0, 5);
            var header = HudKit.Node("Header", meter);
            HudKit.Row(header, 8);
            var title = HudKit.Label(header, string.Empty, 13, HudKit.Text, true);
            Translate(title, name, tagalog);
            title.characterSpacing = 8;
            HudKit.Size(title, flexibleWidth: 1);
            value = HudKit.Label(header, string.Empty, 13, HudKit.Text, true);

            var track = HudKit.Box("Track", meter, HudKit.Panel);
            HudKit.Size(track, height: 6);
            var fill = HudKit.Box("Fill", track.transform, color);
            HudKit.Stretch(fill.rectTransform);
            return fill;
        }

        void BuildChips()
        {
            var chip = HudKit.Box("PauseHint", gameplay, HudKit.Panel);
            HudKit.Place(chip.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 28), new Vector2(0, 44));
            var row = HudKit.Row(chip, 0);
            row.padding = new RectOffset(16, 16, 0, 0);
            row.childForceExpandHeight = true;
            chip.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            HudKit.Outline(chip.transform, HudKit.Border, 1);
            var text = HudKit.Label(chip.transform, string.Empty, 14, HudKit.Text, true);
            text.characterSpacing = 4;
            Translate(text, "ESC \u00b7 PAUSE", "ESC \u00b7 PAUSE");
            chips = chip.gameObject;

            var hint = HudKit.Label(gameplay, string.Empty, 15, HudKit.Muted);
            Translate(hint, "Click the game to capture the mouse", "I-click ang laro para makontrol ang mouse");
            HudKit.Place(hint.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-32, 80), new Vector2(360, 24));
            hint.alignment = TextAlignmentOptions.MidlineRight;
            mouseHint = hint.gameObject;
        }

        void Translate(TMP_Text label, string english, string tagalog)
        {
            translated.Add((label, english, tagalog));
            label.text = HudKit.T(english, tagalog);
        }

        // Called after the language option changes.
        public void RefreshLanguage()
        {
            foreach (var entry in translated) entry.label.text = HudKit.T(entry.english, entry.tagalog);
            RenderObjective();
            if (messageLabel != null && messageLabel.text.Length > 0) messageLabel.text = Loc.Tr(messageSource);
            if (promptPanel != null && promptPanel.gameObject.activeSelf) SetInteractionPrompt(promptSource);
        }

        public void SetInteractionPrompt(string value)
        {
            Build();
            if (promptPanel == null) return;
            promptSource = value;
            // Nothing is offered over a note that is being held up.
            bool reading = player != null && player.GetComponent<FirstPersonHands>() is { HoldingPaper: true };
            if (string.IsNullOrWhiteSpace(value) || reading)
            {
                promptPanel.gameObject.SetActive(false);
                return;
            }
            value = Loc.Tr(value);
            var match = KeyPrompt.Match(value);
            bool hasKey = match.Success;
            string text = hasKey ? value.Remove(match.Index, match.Length) : value;
            promptKeyBox.SetActive(hasKey);
            if (hasKey) promptKey.text = match.Groups[1].Value;
            promptLabel.text = text.Trim();
            var element = HudKit.Size(promptLabel);
            element.preferredWidth = Mathf.Min(promptLabel.GetPreferredValues(promptLabel.text, Mathf.Infinity, 0).x + 1, 560);
            element.minWidth = -1;
            HudKit.Place(promptPanel, new Vector2(.5f, .5f), new Vector2(.5f, 1), new Vector2(0, -64), promptPanel.sizeDelta);
            promptPanel.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(promptPanel);
        }

        public void SetObjective(string value)
        {
            Build();
            value = value ?? string.Empty;
            if (value == objective) return;
            objective = value;
            if (objectiveRows == null) return;

            var lines = value.Split(new[] { '\n' }, 2);
            var header = ObjectiveHeader.Match(lines[0]);
            if (header.Success && lines.Length > 1)
            {
                taskLevel = header.Groups[1].Value;
                taskNumber = int.Parse(header.Groups[2].Value);
                taskTotal = int.Parse(header.Groups[3].Value);
                description = lines[1];
            }
            else
            {
                taskTotal = 0;
                description = value;
            }
            RenderObjective();
        }

        void RenderObjective()
        {
            if (objectiveRows == null) return;
            HudKit.Clear(objectiveRows);
            objectivePanel.SetActive(!string.IsNullOrWhiteSpace(description));
            objectiveCounter.text = taskTotal > 0
                ? LevelName + " \u00b7 " + HudKit.T("OBJECTIVE " + taskNumber + " OF " + taskTotal, "LAYUNIN " + taskNumber + " SA " + taskTotal)
                : HudKit.T("OBJECTIVE", "LAYUNIN");
            stepSignature = null;
            var game = LevelOneGame.Instance;
            if (taskTotal > 0 && game != null && (stepTitle = game.CurrentSteps(stepList)) != null)
            {
                stepSignature = Signature(stepTitle);
                HudKit.Title(objectiveRows, stepTitle, 22, HudKit.Text);
                bool next = true;
                foreach (var (step, done) in stepList)
                {
                    Check(step, done, !done && next);
                    next &= done;
                }
                return;
            }
            var text = HudKit.Title(objectiveRows, Objective, 19, HudKit.Text);
            text.alignment = TextAlignmentOptions.TopLeft;
        }

        string Signature(string title)
        {
            var signature = title;
            foreach (var (step, done) in stepList) signature += (done ? "\n+" : "\n-") + step;
            return signature;
        }

        // Steps tick off on events that do not change the task, such as reaching a floor.
        void RefreshSteps()
        {
            var game = LevelOneGame.Instance;
            if (stepSignature == null || game == null || Time.unscaledTime < nextStepCheck) return;
            nextStepCheck = Time.unscaledTime + .25f;
            var title = game.CurrentSteps(stepList);
            if (title != null && Signature(title) != stepSignature) RenderObjective();
        }

        void Check(string text, bool done, bool next)
        {
            var row = HudKit.Node("Task", objectiveRows);
            HudKit.Row(row, 10).childAlignment = TextAnchor.UpperLeft;
            var slot = HudKit.Node("Slot", row);
            HudKit.Size(slot, 12, 18);
            var box = HudKit.Box("Box", slot, next ? HudKit.Accent : HudKit.Muted);
            HudKit.Place(box.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -4), new Vector2(12, 12));
            if (!done)
            {
                var hole = HudKit.Box("Hole", box.transform, HudKit.Card);
                HudKit.Stretch(hole.rectTransform);
                hole.rectTransform.offsetMin = new Vector2(2, 2);
                hole.rectTransform.offsetMax = new Vector2(-2, -2);
            }
            var label = HudKit.Label(row, text, 16, next ? HudKit.Text : HudKit.Muted);
            label.alignment = TextAlignmentOptions.TopLeft;
            if (done) label.fontStyle = FontStyles.Strikethrough;
            HudKit.Size(label, flexibleWidth: 1);
        }

        public void SetMessage(string value, float seconds = 5f)
        {
            Build();
            if (messageLabel == null) return;
            messageSource = value;
            messageLabel.text = Loc.Tr(value);
            messageUntil = Time.unscaledTime + seconds;
        }

        // A spoken line, already in the chosen language.
        public void SetSubtitle(string value, float seconds)
        {
            Build();
            if (subtitleLabel == null) return;
            subtitleLabel.text = value;
            subtitleUntil = Time.unscaledTime + seconds;
        }

        void Update()
        {
            if (player == null || pausePanel == null || !built) return;
            if (health == null) health = player.GetComponent<PlayerHealth>();
            if (inventory == null) inventory = player.GetComponent<PlayerInventory>();

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.jKey.wasPressedThisFrame && !player.Paused &&
                !player.RunEnded && !CodeLockInteractable.InputActive && !CctvMonitor.Open) SetCluesOpen(!cluesOpen);
            if (cluesOpen && keyboard != null && !player.Paused)
            {
                int direction = keyboard.rightArrowKey.wasPressedThisFrame ? 1 : keyboard.leftArrowKey.wasPressedThisFrame ? -1 : 0;
                if (direction != 0)
                {
                    if (journalTab == 1) lessonPage += direction; else if (journalTab == 2) storyPage += direction; else cluePage += direction;
                    SetCluesOpen(true);
                }
                if (keyboard.tabKey.wasPressedThisFrame) { journalTab = (journalTab + 1) % 3; SetCluesOpen(true); }
            }

            AnimateCluePage();
            UpdateGameplay();
            UpdatePause(keyboard);
        }

        void UpdateGameplay()
        {
            gameplay.gameObject.SetActive(!player.Paused);
            if (player.Paused) return;

            bool playing = !player.RunEnded && !player.ReadingClues;
            reticle.SetActive(playing && !(player.GetComponent<FirstPersonHands>() is { HoldingPaper: true }));
            statusPanel.SetActive(playing);
            chips.SetActive(playing);
            mouseHint.SetActive(playing && Cursor.lockState != CursorLockMode.Locked);

            subtitlePanel.SetActive(playing && Time.unscaledTime < subtitleUntil);

            RefreshSteps();

            if (messageLabel.text.Length > 0 && Time.unscaledTime >= messageUntil) messageLabel.text = string.Empty;
            // Messages wait until the player has finished waking up.
            var held = player.GetComponent<FirstPersonHands>();
            messagePanel.SetActive(messageLabel.text.Length > 0 && (!player.Restrained || player.RunEnded) &&
                                   (held == null || !held.HoldingPaper));
            var message = (RectTransform)messagePanel.transform;
            HudKit.Place(message, new Vector2(.5f, player.RunEnded ? .5f : 0), new Vector2(.5f, player.RunEnded ? .5f : 0),
                new Vector2(0, player.RunEnded ? 0 : 104), message.sizeDelta);

            if (health == null) return;
            float life = health.CurrentHealth / (float)health.MaxHealth;
            healthValue.text = health.CurrentHealth + " / " + health.MaxHealth;
            Fill(healthBar, life);
            healthValue.color = life <= .3f && Mathf.PingPong(Time.unscaledTime * 2f, 1f) > .5f ? HudKit.Accent : HudKit.Text;

            bool hasLight = inventory != null && inventory.Contains("flashlight");
            float charge = player.FlashlightCharge / 120f;
            lightValue.text = hasLight ? Mathf.CeilToInt(charge * 100f) + "%" : HudKit.T("NOT FOUND", "WALA PA");
            lightValue.color = hasLight ? HudKit.Text : HudKit.Muted;
            Fill(lightBar, hasLight ? charge : 0);
        }

        static void Fill(Image bar, float amount) => bar.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(amount), 1);

        void UpdatePause(Keyboard keyboard)
        {
            pausePanel.SetActive(player.Paused);
            if (!player.Paused)
            {
                wasPaused = false;
                return;
            }
            pausePanel.transform.SetAsLastSibling();
            if (pauseMenu == null)
            {
                EnsureUiInput();
                pauseMenu = new PauseMenu(pausePanel, this, player);
            }
            if (!wasPaused) pauseMenu.Open();
            wasPaused = true;
            pauseMenu.Tick(keyboard);
        }

        // Level scenes ship without UI input, which the pause buttons need.
        void EnsureUiInput()
        {
            if (GetComponent<GraphicRaycaster>() == null) gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current != null) return;
            var system = new GameObject("HudEventSystem", typeof(EventSystem));
            system.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        TextMeshProUGUI clueHead, clueTitle, clueFoot;
        CanvasGroup clueFade;
        RawImage cluePicture;
        float clueShown;
        int cluePageShown = -1;
        // The journal's other parts: the safety lessons and the nurse's story pages found so far, from any level.
        int journalTab, lessonPage, storyPage, pendingTab = -1, pendingLevel;

        // The next time the journal is opened it opens on this part, at this level's page.
        public void OpenJournalOn(int tab, int level)
        {
            pendingTab = tab;
            pendingLevel = level;
        }

        // The three part names across the top, the open one underlined in its own colour.
        string Tabs(string count)
        {
            string[] names = { HudKit.T("CLUES", "MGA CLUE"), HudKit.T("SAFETY LESSONS", "MGA ARALIN"), HudKit.T("STORY PAGES", "KUWENTO") };
            string[] colours = { "#8A2A24", "#1B6E40", "#6A4A12" };
            var line = new System.Text.StringBuilder();
            for (int i = 0; i < names.Length; i++)
                line.Append(i == 0 ? "" : "     ").Append(i == journalTab
                    ? "<color=" + colours[i] + "><b><u>" + names[i] + "  " + count + "</u></b></color>"
                    : "<color=#9C8F76>" + names[i] + "</color>");
            return line.ToString();
        }

        static string JournalFoot() => HudKit.T("Left / Right: turn the page     Tab: next part\nPress J to return to the game",
            "Kaliwa / Kanan: ilipat ang pahina     Tab: susunod na bahagi\nPindutin ang J para bumalik sa laro");

        void BuildCluePage()
        {
            var shade = HudKit.Box("CollectedClues", transform, new Color(0f, 0f, 0f, .55f));
            cluePanel = shade.gameObject;
            HudKit.Stretch(shade.rectTransform);
            clueFade = cluePanel.AddComponent<CanvasGroup>();

            var sheet = new GameObject("Page", typeof(RectTransform)).AddComponent<RawImage>();
            sheet.transform.SetParent(shade.transform, false);
            sheet.texture = FirstPersonHands.PageTexture();
            sheet.raycastTarget = false;
            var page = sheet.rectTransform;
            page.anchorMin = new Vector2(.5f, .5f);
            page.anchorMax = new Vector2(.5f, .5f);
            page.sizeDelta = new Vector2(500, 630);
            var shadow = sheet.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .55f);
            shadow.effectDistance = new Vector2(10, -12);

            TextMeshProUGUI Line(string name, float top, float height, float size, Color colour, TextAlignmentOptions align, bool serif)
            {
                var label = serif ? HudKit.Title(page, string.Empty, size, colour) : HudKit.Label(page, string.Empty, size, colour);
                label.name = name;
                label.alignment = align;
                label.richText = false;
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(1, 1);
                rect.pivot = new Vector2(.5f, 1);
                rect.offsetMin = new Vector2(48, -top - height);
                rect.offsetMax = new Vector2(-48, -top);
                return label;
            }
            void Rule(float top)
            {
                var rule = HudKit.Box("Rule", page, HudKit.InkRed);
                var rect = rule.rectTransform;
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(1, 1);
                rect.pivot = new Vector2(.5f, 1);
                rect.offsetMin = new Vector2(48, -top - 2);
                rect.offsetMax = new Vector2(-48, -top);
            }
            clueHead = Line("Head", 30, 22, 15, new Color32(104, 88, 68, 255), TextAlignmentOptions.Center, false);
            clueHead.richText = true;
            clueHead.enableAutoSizing = true;
            clueHead.fontSizeMin = 11;
            clueHead.fontSizeMax = 15;
            clueHead.textWrappingMode = TextWrappingModes.NoWrap;
            clueTitle = Line("Title", 58, 62, 31, HudKit.InkRed, TextAlignmentOptions.Bottom, true);
            clueTitle.enableAutoSizing = true;
            clueTitle.fontSizeMin = 18;
            clueTitle.fontSizeMax = 31;
            Rule(130);
            clueText = Line("Body", 150, 390, 23, HudKit.Ink, TextAlignmentOptions.TopLeft, false);
            clueText.lineSpacing = 8;
            clueText.enableAutoSizing = true;
            clueText.fontSizeMin = 15;
            clueText.fontSizeMax = 23;
            var picture = new GameObject("Picture", typeof(RectTransform)).AddComponent<RawImage>();
            picture.transform.SetParent(page, false);
            picture.raycastTarget = false;
            picture.rectTransform.anchorMin = picture.rectTransform.anchorMax = new Vector2(.5f, 1f);
            picture.rectTransform.pivot = new Vector2(.5f, 1f);
            cluePicture = picture;
            Rule(558);
            clueFoot = Line("Foot", 570, 44, 15, new Color32(104, 88, 68, 255), TextAlignmentOptions.Center, false);
        }

        void SetCluesOpen(bool open)
        {
            if (cluePanel == null) BuildCluePage();
            bool wasOpen = cluesOpen;
            if (open && !wasOpen && pendingTab >= 0)
            {
                journalTab = pendingTab;
                if (pendingTab == 2) storyPage = Mathf.Max(0, StoryPages.InJournal().IndexOf(pendingLevel));
                pendingTab = -1;
            }
            cluesOpen = open;
            player.ReadingClues = open;
            cluePanel.SetActive(open);
            if (open && journalTab == 1) ShowLessonPage(wasOpen);
            else if (open && journalTab == 2) ShowStoryPage(wasOpen);
            else if (open)
            {
                var clues = player.GetComponent<PlayerInventory>();
                int count = clues == null ? 0 : clues.Clues.Count;
                cluePage = Mathf.Clamp(cluePage, 0, Mathf.Max(0, count - 1));
                clueHead.text = Tabs((count == 0 ? 0 : cluePage + 1) + " / " + count);
                clueTitle.text = HudKit.T("NOTHING YET", "WALA PA");
                clueText.text = HudKit.T("Search desks and read the notes you find.", "Maghanap sa mga mesa at basahin ang mga makikitang tala.");
                int index = 0;
                if (count > 0)
                    foreach (var clue in clues.Clues)
                        if (index++ == cluePage)
                        {
                            clueTitle.text = Loc.Tr(clue.Key).ToUpperInvariant();
                            clueText.text = Loc.Tr(clue.Value);
                        }
                // Some clues come with a picture, above the words.
                float tall = 0f;
                Texture2D shown = null;
                index = 0;
                if (count > 0)
                    foreach (var clue in clues.Clues)
                        if (index++ == cluePage) shown = FriendTrail.Picture(clue.Key, out tall);
                cluePicture.gameObject.SetActive(shown != null);
                float textTop = 150f;
                if (shown != null)
                {
                    cluePicture.texture = shown;
                    float high = tall * 2100f, wide = Mathf.Min(404f, high * shown.width / shown.height);
                    cluePicture.rectTransform.sizeDelta = new Vector2(wide, high);
                    cluePicture.rectTransform.anchoredPosition = new Vector2(0f, -144f);
                    textTop = 156f + high;
                }
                clueText.rectTransform.offsetMax = new Vector2(-48f, -textTop);
                clueText.rectTransform.offsetMin = new Vector2(48f, -542f);
                clueFoot.text = JournalFoot();
                // The page slides in when opened, and again when it is turned.
                if (!wasOpen || cluePageShown != cluePage) clueShown = Time.unscaledTime;
                cluePageShown = cluePage;
                AnimateCluePage();
                cluePanel.transform.SetAsLastSibling();
                SetInteractionPrompt(string.Empty);
            }
            else if (player.IsHiding) SetInteractionPrompt("[E] Leave hiding place");
        }

        void ShowStoryPage(bool wasOpen)
        {
            var found = StoryPages.InJournal();
            storyPage = Mathf.Clamp(storyPage, 0, Mathf.Max(0, found.Count - 1));
            clueHead.text = Tabs((found.Count == 0 ? 0 : storyPage + 1) + " / " + found.Count);
            clueTitle.text = found.Count == 0 ? HudKit.T("NOTHING YET", "WALA PA") : StoryPages.Title(found[storyPage]).ToUpperInvariant();
            clueText.text = found.Count == 0 ? HudKit.T("One torn page of the nurse's log is hidden in every level. Search the side rooms.",
                "May isang punit na pahina ng tala ng nars na nakatago sa bawat level. Halughugin ang mga silid sa gilid.") : StoryPages.Text(found[storyPage]);
            cluePicture.gameObject.SetActive(false);
            clueText.rectTransform.offsetMax = new Vector2(-48f, -150f);
            clueText.rectTransform.offsetMin = new Vector2(48f, -542f);
            clueFoot.text = JournalFoot();
            if (!wasOpen || cluePageShown != 200 + storyPage) clueShown = Time.unscaledTime;
            cluePageShown = 200 + storyPage;
            AnimateCluePage();
            cluePanel.transform.SetAsLastSibling();
            SetInteractionPrompt(string.Empty);
        }

        void ShowLessonPage(bool wasOpen)
        {
            var found = SafetyLessons.InJournal();
            lessonPage = Mathf.Clamp(lessonPage, 0, Mathf.Max(0, found.Count - 1));
            clueHead.text = Tabs((found.Count == 0 ? 0 : lessonPage + 1) + " / " + found.Count);
            var lesson = found.Count == 0 ? null : SafetyLessons.For(found[lessonPage]);
            clueTitle.text = lesson == null ? HudKit.T("NOTHING YET", "WALA PA") : lesson.Title.Shown.ToUpperInvariant();
            clueText.text = lesson == null ? HudKit.T("Look for the green leaflet beside Guidance's note.",
                "Hanapin ang berdeng polyeto sa tabi ng tala sa Guidance.") : lesson.Text.Shown;
            cluePicture.gameObject.SetActive(false);
            clueText.rectTransform.offsetMax = new Vector2(-48f, -150f);
            clueText.rectTransform.offsetMin = new Vector2(48f, -542f);
            clueFoot.text = JournalFoot();
            if (!wasOpen || cluePageShown != 100 + lessonPage) clueShown = Time.unscaledTime;
            cluePageShown = 100 + lessonPage;
            AnimateCluePage();
            cluePanel.transform.SetAsLastSibling();
            SetInteractionPrompt(string.Empty);
        }

        void AnimateCluePage()
        {
            if (cluePanel == null || !cluePanel.activeSelf) return;
            float t = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - clueShown) / .28f);
            clueFade.alpha = Mathf.Lerp(.15f, 1f, t);
            var page = (RectTransform)cluePanel.transform.GetChild(0);
            page.anchoredPosition = new Vector2(0f, Mathf.Lerp(-70f, 0f, t));
            page.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-3.5f, -.6f, t));
            page.localScale = Vector3.one * Mathf.Lerp(.94f, 1f, t);
        }

        void OnDisable()
        {
            cluesOpen = false;
            if (player != null) player.ReadingClues = false;
            if (cluePanel != null) cluePanel.SetActive(false);
        }
    }
}
