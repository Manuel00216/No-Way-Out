using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowHalls
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] Button[] menuButtons;
        [SerializeField] TMP_Text[] menuLabels;
        [SerializeField] CanvasGroup[] menuItems;
        [SerializeField] RectTransform selectionMarker;
        [SerializeField] CanvasGroup transitionGroup;
        [SerializeField] GameObject mainPanel;
        [SerializeField] GameObject optionsPanel;
        [SerializeField] GameObject floorPanel;
        [SerializeField] GameObject creditsPanel;
        [SerializeField] Button[] floorButtons;
        [SerializeField] Button[] optionButtons;
        [SerializeField] TMP_Text volumeValue;
        [SerializeField] TMP_Text sensitivityValue;
        [SerializeField] TMP_Text fullscreenValue;
        [SerializeField] AudioSource menuMusic;
        [SerializeField] AudioSource wolfHowlSource;
        [SerializeField] Button floorBackButton;
        [SerializeField] Button creditsBackButton;
        [SerializeField] MenuTextLanguage[] localizedTexts;
        [SerializeField] TMP_Text languageSectionLabel;
        [SerializeField] Button[] languageButtons;

        readonly Color normalColor = new Color32(151, 165, 173, 255);
        readonly Color selectedColor = new Color32(239, 233, 216, 255);
        readonly Color disabledColor = new Color32(91, 103, 110, 255);
        int selectedIndex = 1;
        int hoveredIndex = -1;
        Vector2 markerVelocity;
        float volume = 0.8f;
        float sensitivity = 0.12f;
        bool fullscreen = true;
        bool loading;
        int language;

        public void Configure(Button[] buttons, TMP_Text[] labels, CanvasGroup[] itemGroups,
            RectTransform marker, CanvasGroup transition, GameObject main, GameObject options,
            GameObject floors, GameObject credits, Button[] floorChoices, Button[] optionChoices,
            TMP_Text volumeText, TMP_Text sensitivityText, TMP_Text fullscreenText, AudioSource music,
            AudioSource wolves,
            Button floorBack, Button creditsBack, MenuTextLanguage[] localizable,
            TMP_Text languageLabel, Button[] languageChoices)
        {
            menuButtons = buttons;
            menuLabels = labels;
            menuItems = itemGroups;
            selectionMarker = marker;
            transitionGroup = transition;
            mainPanel = main;
            optionsPanel = options;
            floorPanel = floors;
            creditsPanel = credits;
            floorButtons = floorChoices;
            optionButtons = optionChoices;
            volumeValue = volumeText;
            sensitivityValue = sensitivityText;
            fullscreenValue = fullscreenText;
            menuMusic = music;
            wolfHowlSource = wolves;
            floorBackButton = floorBack;
            creditsBackButton = creditsBack;
            localizedTexts = localizable;
            languageSectionLabel = languageLabel;
            languageButtons = languageChoices;
        }

        void Awake()
        {
            volume = PlayerPrefs.GetFloat("HollowHalls.Volume", 0.8f);
            sensitivity = PlayerPrefs.GetFloat("HollowHalls.MouseSensitivity", 0.12f);
            fullscreen = PlayerPrefs.GetInt("HollowHalls.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            language = PlayerPrefs.GetInt("HollowHalls.Language", 0) == 1 ? 1 : 0;
            AudioListener.volume = volume;
            if (!Application.isEditor) Screen.fullScreen = fullscreen;

            if (menuButtons != null && menuButtons.Length >= 6)
            {
                menuButtons[0].interactable = RunSelection.SavedLevel != 0;
                menuButtons[0].onClick.AddListener(ContinueGame);
                menuButtons[1].onClick.AddListener(StartGame);
                menuButtons[2].onClick.AddListener(OpenFloorSelect);
                menuButtons[3].onClick.AddListener(OpenOptions);
                menuButtons[4].onClick.AddListener(OpenCredits);
                menuButtons[5].onClick.AddListener(QuitGame);
            }
            if (floorBackButton != null) floorBackButton.onClick.AddListener(ReturnToMenu);
            if (creditsBackButton != null) creditsBackButton.onClick.AddListener(ReturnToMenu);
            if (optionButtons != null && optionButtons.Length >= 8)
            {
                optionButtons[0].onClick.AddListener(() => SetVolume(volume - 0.1f));
                optionButtons[1].onClick.AddListener(() => SetVolume(volume + 0.1f));
                optionButtons[2].onClick.AddListener(() => SetSensitivity(sensitivity - 0.02f));
                optionButtons[3].onClick.AddListener(() => SetSensitivity(sensitivity + 0.02f));
                optionButtons[4].onClick.AddListener(ToggleFullscreen);
                optionButtons[5].onClick.AddListener(() => SetLanguage(0));
                optionButtons[6].onClick.AddListener(() => SetLanguage(1));
                optionButtons[7].onClick.AddListener(ReturnToMenu);
            }

            ApplyLanguage();
            UpdateOptionLabels();
            Focus(1, false);
        }

        void Update()
        {
            if (loading || menuButtons == null || menuButtons.Length == 0) return;
            var keyboard = Keyboard.current;
            if (keyboard != null && mainPanel != null && mainPanel.activeSelf)
            {
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                    MoveSelection(1);
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
                    MoveSelection(-1);
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                {
                    if (selectedIndex >= 0 && selectedIndex < menuButtons.Length && menuButtons[selectedIndex].interactable)
                        menuButtons[selectedIndex].onClick.Invoke();
                }
            }
            else if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                ReturnToMenu();
            }

            if (menuLabels == null) return;
            for (int i = 0; i < menuLabels.Length; i++)
            {
                if (menuLabels[i] == null) continue;
                bool enabled = menuButtons[i].interactable;
                bool selected = i == selectedIndex;
                bool hovered = i == hoveredIndex;
                bool focused = selected || hovered;
                float emphasis = selected && hovered ? 1f : (focused ? 0.82f : 0f);
                Color target = !enabled ? disabledColor : (focused ? selectedColor : normalColor);
                menuLabels[i].color = Color.Lerp(menuLabels[i].color, target, Time.unscaledDeltaTime * 12f);
                float scale = enabled ? 1f + 0.065f * emphasis : 1f;
                menuLabels[i].transform.localScale = Vector3.Lerp(menuLabels[i].transform.localScale,
                    Vector3.one * scale, Time.unscaledDeltaTime * 11f);
                var labelRect = menuLabels[i].rectTransform;
                var targetPosition = new Vector2(focused ? (selected ? 15f : 10f) : 0f, 0f);
                labelRect.anchoredPosition = Vector2.Lerp(labelRect.anchoredPosition, targetPosition,
                    Time.unscaledDeltaTime * 11f);

                // Fade a restrained red wash behind the focused row so mouse hover and
                // keyboard selection share a clear, animated focus state.
                var background = menuButtons[i].targetGraphic;
                if (background != null)
                {
                    Color backgroundTarget = !enabled || !focused
                        ? Color.clear
                        : new Color32(120, 39, 34, (byte)(selected && hovered ? 42 : 30));
                    background.color = Color.Lerp(background.color, backgroundTarget,
                        Time.unscaledDeltaTime * 9f);
                    float rowScale = enabled && focused ? 1f + 0.018f * emphasis : 1f;
                    menuButtons[i].transform.localScale = Vector3.Lerp(menuButtons[i].transform.localScale,
                        Vector3.one * rowScale, Time.unscaledDeltaTime * 9f);
                }
            }
            if (selectionMarker != null && selectedIndex >= 0 && selectedIndex < menuItems.Length)
            {
                var item = menuItems[selectedIndex].GetComponent<RectTransform>();
                if (item != null)
                {
                    Vector2 target = new Vector2(selectionMarker.anchoredPosition.x, item.anchoredPosition.y);
                    selectionMarker.anchoredPosition = Vector2.SmoothDamp(selectionMarker.anchoredPosition,
                        target, ref markerVelocity, 0.10f, Mathf.Infinity, Time.unscaledDeltaTime);
                }
            }
        }

        void MoveSelection(int direction)
        {
            int next = selectedIndex;
            for (int i = 0; i < menuButtons.Length; i++)
            {
                next = (next + direction + menuButtons.Length) % menuButtons.Length;
                if (menuButtons[next].interactable)
                {
                    Focus(next, true);
                    return;
                }
            }
        }

        public void Focus(int index, bool selectEventSystem)
        {
            if (menuButtons == null || index < 0 || index >= menuButtons.Length || !menuButtons[index].interactable) return;
            selectedIndex = index;
            if (selectionMarker != null) selectionMarker.gameObject.SetActive(true);
            if (selectEventSystem && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(menuButtons[index].gameObject);
        }

        public void SetPointerHover(int index, bool isHovered)
        {
            if (isHovered)
            {
                if (menuButtons != null && index >= 0 && index < menuButtons.Length && menuButtons[index].interactable)
                    hoveredIndex = index;
            }
            else if (hoveredIndex == index)
            {
                hoveredIndex = -1;
            }
        }

        public void StartGame() => StartLevel(1);

        public void StartLevel(int level)
        {
            if (loading || !RunSelection.CanPlay(level)) return;
            PlayerPrefs.DeleteKey(LevelOneGame.SaveKeyForLevel(level));
            PlayerPrefs.SetInt("NoWayOut.ActiveRunLevel", level);
            PlayerPrefs.SetInt("HollowHalls.HasSave", 0);
            PlayerPrefs.Save();
            StartCoroutine(FadeAndLoad(LevelOneGame.SceneForLevel(level)));
        }

        void ContinueGame()
        {
            int level = RunSelection.SavedLevel;
            if (!loading && level != 0) StartCoroutine(FadeAndLoad(LevelOneGame.SceneForLevel(level)));
        }

        public void OpenFloorSelect() => ShowPanel(floorPanel);
        public void OpenOptions() => ShowPanel(optionsPanel);
        public void OpenCredits() => ShowPanel(creditsPanel);

        void ShowPanel(GameObject panel)
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (floorPanel != null) floorPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (panel != null) panel.SetActive(true);
        }

        public void ReturnToMenu()
        {
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (floorPanel != null) floorPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (mainPanel != null) mainPanel.SetActive(true);
            Focus(selectedIndex, true);
        }

        public void SetVolume(float value)
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("HollowHalls.Volume", volume);
            UpdateOptionLabels();
        }

        public void SetSensitivity(float value)
        {
            sensitivity = Mathf.Clamp(value, 0.04f, 0.40f);
            PlayerPrefs.SetFloat("HollowHalls.MouseSensitivity", sensitivity);
            UpdateOptionLabels();
        }

        public void ToggleFullscreen()
        {
            fullscreen = !fullscreen;
            if (!Application.isEditor) Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt("HollowHalls.Fullscreen", fullscreen ? 1 : 0);
            UpdateOptionLabels();
        }

        void UpdateOptionLabels()
        {
            if (volumeValue != null) volumeValue.text = language == 0
                ? $"MASTER VOLUME     {Mathf.RoundToInt(volume * 100f)}%"
                : $"LAKAS NG TUNOG     {Mathf.RoundToInt(volume * 100f)}%";
            if (sensitivityValue != null) sensitivityValue.text = language == 0
                ? $"MOUSE SENSITIVITY     {sensitivity:0.00}"
                : $"SENSITIBIDAD NG MOUSE     {sensitivity:0.00}";
            if (fullscreenValue != null) fullscreenValue.text = language == 0
                ? $"DISPLAY MODE     {(fullscreen ? "FULLSCREEN" : "WINDOWED")}"
                : $"MODE NG DISPLAY     {(fullscreen ? "BUONG SCREEN" : "NASA WINDOW")}";
        }

        public void SetLanguage(int value)
        {
            language = value == 1 ? 1 : 0;
            PlayerPrefs.SetInt("HollowHalls.Language", language);
            ApplyLanguage();
            UpdateOptionLabels();
        }

        void ApplyLanguage()
        {
            if (localizedTexts != null)
                foreach (var localized in localizedTexts)
                    if (localized != null) localized.SetLanguage(language);
            if (languageSectionLabel != null) languageSectionLabel.text = language == 0 ? "LANGUAGE" : "WIKA";
            if (languageButtons != null)
            {
                for (int i = 0; i < languageButtons.Length; i++)
                {
                    var label = languageButtons[i] != null ? languageButtons[i].GetComponentInChildren<TMP_Text>() : null;
                    if (label != null) label.color = (i == language) ? selectedColor : normalColor;
                }
            }
            RefreshLevelChoices();
        }

        void RefreshLevelChoices()
        {
            if (floorButtons == null || floorButtons.Length == 0 || floorButtons[0] == null) return;
            if (floorButtons.Length < 5)
            {
                var expanded = new Button[5];
                System.Array.Copy(floorButtons, expanded, floorButtons.Length);
                for (int i = floorButtons.Length; i < expanded.Length; i++)
                    expanded[i] = Instantiate(floorButtons[0], floorButtons[0].transform.parent);
                floorButtons = expanded;
            }
            string[] names = { "EASY", "MEDIUM", "HARD", "EXTREME", "NIGHTMARE" };
            int unlocked = PlayerPrefs.GetInt("NoWayOut.UnlockedLevel", 1);
            for (int i = 0; i < floorButtons.Length; i++)
            {
                if (floorButtons[i] == null) continue;
                floorButtons[i].GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 145 - i * 70);
                int level = i + 1;
                floorButtons[i].interactable = RunSelection.CanPlay(level);
                floorButtons[i].onClick.RemoveAllListeners();
                if (level <= 5) floorButtons[i].onClick.AddListener(() => StartLevel(level));
                var label = floorButtons[i].GetComponentInChildren<TMP_Text>();
                string state = RunSelection.CanPlay(level) ? (language == 0 ? "PLAY" : "MAGLARO") :
                    i < unlocked ? (language == 0 ? "UNLOCKED - COMING NEXT" : "BUKAS - SUSUNOD") :
                    (language == 0 ? "LOCKED" : "SARADO");
                if (label != null) label.text = "LEVEL " + (i + 1) + "  " + names[i] + "     " + state;
            }
            if (menuLabels != null && menuLabels.Length > 2 && menuLabels[2] != null)
                menuLabels[2].text = language == 0 ? "LEVEL SELECT" : "PUMILI NG ANTAS";
            var heading = floorPanel != null ? floorPanel.transform.Find("Card/Heading")?.GetComponent<TMP_Text>() : null;
            var eyebrow = floorPanel != null ? floorPanel.transform.Find("Card/Eyebrow")?.GetComponent<TMP_Text>() : null;
            if (heading != null) heading.text = language == 0 ? "SELECT LEVEL" : "PUMILI NG ANTAS";
            if (eyebrow != null) eyebrow.text = language == 0 ? "COMPLETE EASY TO UNLOCK MEDIUM" : "TAPUSIN ANG EASY PARA BUKSAN ANG MEDIUM";
        }

        public void QuitGame()
        {
            PlayerPrefs.Save();
            Application.Quit();
        }

        IEnumerator FadeAndLoad(string sceneName)
        {
            loading = true;
            if (transitionGroup != null)
            {
                transitionGroup.gameObject.SetActive(true);
                transitionGroup.blocksRaycasts = true;
                float musicStart = menuMusic != null ? menuMusic.volume : 0f;
                float wolfStart = wolfHowlSource != null ? wolfHowlSource.volume : 0f;
                float elapsed = 0f;
                while (elapsed < 0.75f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / 0.75f);
                    transitionGroup.alpha = Mathf.SmoothStep(0f, 1f, t);
                    if (menuMusic != null) menuMusic.volume = Mathf.Lerp(musicStart, 0f, t);
                    if (wolfHowlSource != null) wolfHowlSource.volume = Mathf.Lerp(wolfStart, 0f, t);
                    yield return null;
                }
            }
            PlayerPrefs.Save();
            SceneManager.LoadScene(sceneName);
        }
    }

}
