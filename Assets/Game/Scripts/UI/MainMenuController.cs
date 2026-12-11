using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
        [SerializeField] Button levelPlayButton;
        [SerializeField] Texture2D[] levelPreviewArt;
        [SerializeField] RawImage selectedLevelArtwork;
        [SerializeField] TMP_Text routeHeading;
        [SerializeField] TMP_Text selectedHeading;
        [SerializeField] TMP_Text selectedLevelId;
        [SerializeField] TMP_Text selectedLevelTitle;
        [SerializeField] TMP_Text selectedLevelDifficulty;
        [SerializeField] TMP_Text selectedLevelStatus;
        [SerializeField] Button[] optionButtons;
        [SerializeField] TMP_Text volumeValue;
        [SerializeField] TMP_Text sensitivityValue;
        [SerializeField] TMP_Text fullscreenValue;
        [SerializeField] TMP_Text graphicsQualityLabel;
        [SerializeField] Button[] graphicsQualityButtons;
        [SerializeField] UnityEngine.UI.Slider volumeSlider;
        [SerializeField] UnityEngine.UI.Slider sensitivitySlider;
        [SerializeField] AudioSource menuMusic;
        [SerializeField] AudioSource wolfHowlSource;
        [SerializeField] Button floorBackButton;
        [SerializeField] Button creditsBackButton;
        [SerializeField] Button creditsAssetsButton;
        [SerializeField] GameObject creditsTeamContent;
        [SerializeField] GameObject creditsAssetContent;
        [SerializeField] GameObject quitConfirmation;
        [SerializeField] Button quitYesButton;
        [SerializeField] Button quitNoButton;
        [SerializeField] MenuTextLanguage[] localizedTexts;
        [SerializeField] TMP_Text languageSectionLabel;
        [SerializeField] Button[] languageButtons;

        readonly Color normalColor = new Color32(151, 165, 173, 255);
        readonly Color selectedColor = new Color32(239, 233, 216, 255);
        readonly Color disabledColor = new Color32(91, 103, 110, 255);
        int selectedIndex = 1;
        int selectedLevelIndex;
        int hoveredIndex = -1;
        Vector2 markerVelocity;
        float volume = 0.8f;
        float sensitivity = 0.12f;
        bool fullscreen = true;
        bool loading;
        int language;
        int graphicsQuality = 1;

        const string GraphicsQualityPreference = "NoWayOut.GraphicsQuality";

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
            ConfigureOptionsPanel(options, optionChoices, localizable, languageLabel, languageChoices);
        }

        public void ConfigureQuitPanel(GameObject panel, MenuTextLanguage[] localizable)
        {
            quitConfirmation = panel;
            quitYesButton = panel != null ? panel.transform.Find("YesButton")?.GetComponent<Button>() : null;
            quitNoButton = panel != null ? panel.transform.Find("NoButton")?.GetComponent<Button>() : null;
            localizedTexts = localizable;
        }

        public void ConfigureCreditsPanel(GameObject panel, MenuTextLanguage[] localizable)
        {
            creditsPanel = panel;
            localizedTexts = localizable;
            creditsBackButton = panel != null ? panel.transform.Find("BackButton")?.GetComponent<Button>() : null;
            creditsAssetsButton = panel != null ? panel.transform.Find("AssetsButton")?.GetComponent<Button>() : null;
            creditsTeamContent = panel != null ? panel.transform.Find("TeamContent")?.gameObject : null;
            creditsAssetContent = panel != null ? panel.transform.Find("AssetContent")?.gameObject : null;
        }

        public void ConfigureOptionsPanel(GameObject panel, Button[] actions,
            MenuTextLanguage[] localizable, TMP_Text languageLabel, Button[] languageChoices)
        {
            optionsPanel = panel;
            optionButtons = actions;
            localizedTexts = localizable;
            languageSectionLabel = languageLabel;
            languageButtons = languageChoices;

            volumeValue = panel != null ? panel.transform.Find("VolumeValue")?.GetComponent<TMP_Text>() : null;
            sensitivityValue = panel != null ? panel.transform.Find("SensitivityValue")?.GetComponent<TMP_Text>() : null;
            fullscreenValue = panel != null ? panel.transform.Find("FullscreenValue")?.GetComponent<TMP_Text>() : null;
            graphicsQualityLabel = panel != null
                ? panel.transform.Find("GraphicsQualityLabel")?.GetComponent<TMP_Text>()
                : null;
            graphicsQualityButtons = actions != null && actions.Length >= 8
                ? new[] { actions[5], actions[6], actions[7] }
                : null;
            volumeSlider = panel != null ? panel.transform.Find("VolumeSlider")?.GetComponent<UnityEngine.UI.Slider>() : null;
            sensitivitySlider = panel != null ? panel.transform.Find("SensitivitySlider")?.GetComponent<UnityEngine.UI.Slider>() : null;
        }

        public void ConfigureLevelSelection(GameObject panel, Button[] choices, Texture2D[] previewArt,
            Button playButton, Button backButton)
        {
            floorPanel = panel;
            floorButtons = choices;
            levelPreviewArt = previewArt;
            levelPlayButton = playButton;
            floorBackButton = backButton;

            var card = panel != null ? panel.transform.Find("Card") : null;
            routeHeading = card != null ? card.Find("RouteHeading")?.GetComponent<TMP_Text>() : null;
            selectedHeading = card != null ? card.Find("SelectedHeading")?.GetComponent<TMP_Text>() : null;
            selectedLevelArtwork = card != null
                ? card.Find("SelectedPreview/Artwork")?.GetComponent<RawImage>()
                : null;
            selectedLevelId = card != null ? card.Find("SelectedLevelId")?.GetComponent<TMP_Text>() : null;
            selectedLevelTitle = card != null ? card.Find("SelectedLevelTitle")?.GetComponent<TMP_Text>() : null;
            selectedLevelDifficulty = card != null ? card.Find("SelectedLevelDifficulty")?.GetComponent<TMP_Text>() : null;
            var status = card != null ? card.Find("SelectedStatus") : null;
            selectedLevelStatus = status != null ? status.Find("StatusLabel")?.GetComponent<TMP_Text>() : null;
            RefreshLevelChoices();
        }

        void Awake()
        {
            CarEnding.Previewing = false;
            volume = Mathf.Clamp01(PlayerPrefs.GetFloat("HollowHalls.Volume", 0.8f));
            sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("HollowHalls.MouseSensitivity", 0.12f), 0.04f, 0.40f);
            fullscreen = PlayerPrefs.GetInt("HollowHalls.Fullscreen", Screen.fullScreen ? 1 : 0) == 1;
            language = PlayerPrefs.GetInt("HollowHalls.Language", 0) == 1 ? 1 : 0;
            graphicsQuality = Mathf.Clamp(PlayerPrefs.GetInt(GraphicsQualityPreference, 1), 0, 2);
            ApplyGraphicsQuality(graphicsQuality);
            AudioListener.volume = volume;
            if (!Application.isEditor) Screen.fullScreen = fullscreen;

            if (menuButtons != null && menuButtons.Length >= 6)
            {
                menuButtons[0].interactable = RunSelection.SavedLevel != 0;
                menuButtons[0].onClick.AddListener(ContinueGame);
                menuButtons[1].onClick.AddListener(() => RequestLevel(1));
                menuButtons[2].onClick.AddListener(OpenFloorSelect);
                menuButtons[3].onClick.AddListener(OpenOptions);
                menuButtons[4].onClick.AddListener(OpenCredits);
                menuButtons[5].onClick.AddListener(QuitGame);
            }
            AddWatchEnding();
            AddCoinTotal();
            if (floorBackButton != null) floorBackButton.onClick.AddListener(ReturnToMenu);
            if (creditsBackButton != null) creditsBackButton.onClick.AddListener(CreditsBack);
            if (creditsAssetsButton != null) creditsAssetsButton.onClick.AddListener(() => ShowAssetCredits(
                creditsAssetContent == null || !creditsAssetContent.activeSelf));
            if (quitYesButton != null) quitYesButton.onClick.AddListener(ConfirmQuit);
            if (quitNoButton != null) quitNoButton.onClick.AddListener(CancelQuit);
            if (optionButtons != null && optionButtons.Length >= 11)
            {
                optionButtons[0].onClick.AddListener(() => SetVolume(volume - 0.1f));
                optionButtons[1].onClick.AddListener(() => SetVolume(volume + 0.1f));
                optionButtons[2].onClick.AddListener(() => SetSensitivity(sensitivity - 0.02f));
                optionButtons[3].onClick.AddListener(() => SetSensitivity(sensitivity + 0.02f));
                optionButtons[4].onClick.AddListener(() => SetFullscreen(false));
                optionButtons[5].onClick.AddListener(() => SetGraphicsQuality(0));
                optionButtons[6].onClick.AddListener(() => SetGraphicsQuality(1));
                optionButtons[7].onClick.AddListener(() => SetGraphicsQuality(2));
                optionButtons[8].onClick.AddListener(() => SetLanguage(0));
                optionButtons[9].onClick.AddListener(() => SetLanguage(1));
                optionButtons[10].onClick.AddListener(ReturnToMenu);
                if (optionButtons.Length >= 13)
                {
                    optionButtons[11].onClick.AddListener(RestoreDefaults);
                    optionButtons[12].onClick.AddListener(() => SetFullscreen(true));
                }
            }
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(SetVolume);
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(SetSensitivity);

            ApplyLanguage();
            UpdateOptionLabels();
            Focus(1, false);
        }

        void Update()
        {
            if (loading || menuButtons == null || menuButtons.Length == 0) return;
            var keyboard = Keyboard.current;
            if (newRunConfirmation != null)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) newRunConfirmation.Close();
                return;
            }
            if (quitConfirmation != null && quitConfirmation.activeSelf)
            {
                if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) CancelQuit();
                return;
            }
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
            else if (keyboard != null && floorPanel != null && floorPanel.activeSelf)
            {
                if (floorButtons != null && floorButtons.Length > 0)
                {
                    if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
                        SelectLevel(Mathf.Min(selectedLevelIndex + 1, floorButtons.Length - 1), true);
                    if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
                        SelectLevel(Mathf.Max(selectedLevelIndex - 1, 0), true);
                }

                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                    keyboard.spaceKey.wasPressedThisFrame)
                {
                    var focused = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                    bool focusIsRoute = false;
                    if (floorButtons != null)
                        foreach (var routeButton in floorButtons)
                            if (routeButton != null && routeButton.gameObject == focused) focusIsRoute = true;
                    if ((focused == null || focusIsRoute || (levelPlayButton != null && focused == levelPlayButton.gameObject)) &&
                        levelPlayButton != null && levelPlayButton.interactable)
                        levelPlayButton.onClick.Invoke();
                }

                if (keyboard.escapeKey.wasPressedThisFrame) ReturnToMenu();
            }
            else if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (creditsPanel != null && creditsPanel.activeSelf) CreditsBack();
                else ReturnToMenu();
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
            if (quitConfirmation != null && quitConfirmation.activeSelf) return;
            if (menuButtons == null || index < 0 || index >= menuButtons.Length || !menuButtons[index].interactable) return;
            selectedIndex = index;
            if (selectionMarker != null) selectionMarker.gameObject.SetActive(true);
            if (selectEventSystem && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(menuButtons[index].gameObject);
        }

        public void SetPointerHover(int index, bool isHovered)
        {
            if (quitConfirmation != null && quitConfirmation.activeSelf) return;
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

        TMP_Text watchLabel;
        TMP_Text coinLabel;

        // The coins picked up in the levels and won in the safety quizzes.
        void AddCoinTotal()
        {
            if (mainPanel == null) return;
            var wallet = HudKit.Node("CoinTotal", mainPanel.transform);
            HudKit.Place(wallet, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 32), new Vector2(360, 44));
            SafetyQuizScreen.CoinMark(wallet, new Vector2(160, 0), 36);
            coinLabel = HudKit.Label(wallet, string.Empty, 22, HudKit.Paper, true);
            coinLabel.alignment = TextAlignmentOptions.MidlineRight;
            coinLabel.characterSpacing = 4;
            HudKit.Place(coinLabel.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-30, 0), new Vector2(300, 40));
        }

        // Once Level 5 is finished, one more row under QUIT plays the ending again.
        void AddWatchEnding()
        {
            if (PlayerPrefs.GetInt("NoWayOut.CampaignComplete", 0) != 1 || menuButtons == null || menuButtons.Length != 6 ||
                menuLabels == null || menuLabels.Length != 6 || menuItems == null || menuItems.Length != 6) return;
            var above = (RectTransform)menuButtons[4].transform;
            var last = (RectTransform)menuButtons[5].transform;
            var row = Instantiate(menuButtons[5].gameObject, last.parent);
            row.name = "Menu_WatchEnding";
            ((RectTransform)row.transform).anchoredPosition = last.anchoredPosition * 2f - above.anchoredPosition;
            foreach (var fixedText in row.GetComponentsInChildren<MenuTextLanguage>(true)) DestroyImmediate(fixedText);
            var button = row.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(WatchEnding);
            var pointer = row.GetComponent<MainMenuPointer>();
            if (pointer != null) pointer.Configure(this, 6);
            watchLabel = row.GetComponentInChildren<TMP_Text>();
            System.Array.Resize(ref menuButtons, 7);
            System.Array.Resize(ref menuLabels, 7);
            System.Array.Resize(ref menuItems, 7);
            menuButtons[6] = button;
            menuLabels[6] = watchLabel;
            menuItems[6] = row.GetComponent<CanvasGroup>();
        }

        void WatchEnding()
        {
            if (loading || !RunSelection.CanPlay(5)) return;
            CarEnding.Previewing = true;
            StartCoroutine(FadeAndLoad(LevelOneGame.SceneForLevel(5)));
        }

        public void StartGame() => StartLevel(1);

        ConfirmNewRunScreen newRunConfirmation;
        CharacterSelectScreen characterSelect;
        // Menu buttons come through here; StartLevel itself always begins a fresh run.
        void RequestLevel(int level)
        {
            if (loading || newRunConfirmation != null || characterSelect != null || !RunSelection.CanPlay(level)) return;
            if (PlayerPrefs.HasKey(LevelOneGame.SaveKeyForLevel(level)))
                newRunConfirmation = ConfirmNewRunScreen.Show(level, () => ChooseThenBegin(level));
            else ChooseThenBegin(level);
        }

        // A new story starts by choosing who you are. Later levels keep that choice.
        void ChooseThenBegin(int level)
        {
            if (level == 1) characterSelect = CharacterSelectScreen.Show(() => BeginRun(level));
            else BeginRun(level);
        }

        // A new Level 1 run opens with the video and the wake-up.
        void BeginRun(int level)
        {
            if (level == 1) WakeUpOpening.Pending = true;
            StartLevel(level);
        }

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
        public void OpenCredits()
        {
            ShowAssetCredits(false);
            ShowPanel(creditsPanel);
        }

        void CreditsBack()
        {
            if (creditsAssetContent != null && creditsAssetContent.activeSelf) ShowAssetCredits(false);
            else ReturnToMenu();
        }

        void ShowAssetCredits(bool show)
        {
            if (creditsTeamContent != null) creditsTeamContent.SetActive(!show);
            if (creditsAssetContent != null) creditsAssetContent.SetActive(show);
            var label = creditsAssetsButton != null ? creditsAssetsButton.GetComponentInChildren<TMP_Text>() : null;
            if (label != null) label.text = show
                ? (language == 0 ? "TEAM CREDITS" : "MGA LUMIKHA")
                : (language == 0 ? "ASSETS & AUDIO" : "MGA ASSET AT TUNOG");
        }

        void ShowPanel(GameObject panel)
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (floorPanel != null) floorPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (panel != null) panel.SetActive(true);

            if (panel == floorPanel && floorButtons != null && floorButtons.Length > 0)
                SelectLevel(Mathf.Clamp(selectedLevelIndex, 0, floorButtons.Length - 1), true);
            else if (panel == optionsPanel)
                SelectFirstAvailable(optionButtons, null);
            else if (panel == creditsPanel && creditsBackButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(creditsBackButton.gameObject);
        }

        static void SelectFirstAvailable(Button[] buttons, Button fallback)
        {
            if (EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            if (buttons != null)
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    if (buttons[i] == null || !buttons[i].interactable) continue;
                    EventSystem.current.SetSelectedGameObject(buttons[i].gameObject);
                    return;
                }
            }
            if (fallback != null) EventSystem.current.SetSelectedGameObject(fallback.gameObject);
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
            PlayerPrefs.Save();
            UpdateOptionLabels();
        }

        public void SetSensitivity(float value)
        {
            sensitivity = Mathf.Clamp(value, 0.04f, 0.40f);
            PlayerPrefs.SetFloat("HollowHalls.MouseSensitivity", sensitivity);
            PlayerPrefs.Save();
            UpdateOptionLabels();
        }

        public void ToggleFullscreen()
        {
            SetFullscreen(!fullscreen);
        }

        void SetFullscreen(bool value)
        {
            fullscreen = value;
            if (!Application.isEditor) Screen.fullScreen = fullscreen;
            PlayerPrefs.SetInt("HollowHalls.Fullscreen", fullscreen ? 1 : 0);
            PlayerPrefs.Save();
            UpdateOptionLabels();
        }

        void RestoreDefaults()
        {
            SetVolume(0.8f);
            SetSensitivity(0.12f);
            SetFullscreen(true);
            SetGraphicsQuality(1);
            SetLanguage(0);
        }

        public void SetGraphicsQuality(int value)
        {
            graphicsQuality = Mathf.Clamp(value, 0, 2);
            ApplyGraphicsQuality(graphicsQuality);
            PlayerPrefs.SetInt(GraphicsQualityPreference, graphicsQuality);
            PlayerPrefs.Save();
            UpdateOptionLabels();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplySavedGraphicsQuality()
        {
            ApplyGraphicsQuality(Mathf.Clamp(PlayerPrefs.GetInt(GraphicsQualityPreference, 1), 0, 2));
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("HollowHalls.Volume", 0.8f));
        }

        internal static void ApplyGraphicsQuality(int value)
        {
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            switch (Mathf.Clamp(value, 0, 2))
            {
                case 0:
                    QualitySettings.lodBias = 0.75f;
                    QualitySettings.globalTextureMipmapLimit = 1;
                    if (pipeline != null)
                    {
                        pipeline.renderScale = 0.75f;
                        pipeline.shadowDistance = 22f;
                        pipeline.msaaSampleCount = 1;
                    }
                    break;
                case 1:
                    QualitySettings.lodBias = 1.5f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    if (pipeline != null)
                    {
                        pipeline.renderScale = 1f;
                        pipeline.shadowDistance = 40f;
                        pipeline.msaaSampleCount = 1;
                    }
                    break;
                default:
                    QualitySettings.lodBias = 2f;
                    QualitySettings.globalTextureMipmapLimit = 0;
                    if (pipeline != null)
                    {
                        pipeline.renderScale = 1f;
                        pipeline.shadowDistance = 55f;
                        pipeline.msaaSampleCount = 4;
                    }
                    break;
            }
        }

        void UpdateOptionLabels()
        {
            if (volumeValue != null) volumeValue.text = $"{Mathf.RoundToInt(volume * 100f)}%";
            if (sensitivityValue != null) sensitivityValue.text = $"{sensitivity:0.00}";
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(volume);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(sensitivity);
            if (optionButtons != null && optionButtons.Length >= 13)
            {
                StyleChoice(optionButtons[4], !fullscreen);
                StyleChoice(optionButtons[12], fullscreen);
                StyleChoice(optionButtons[8], language == 0);
                StyleChoice(optionButtons[9], language == 1);
                var back = optionButtons[10].GetComponentInChildren<TMP_Text>();
                if (back != null) back.text = language == 0 ? "BACK  ·  ESC" : "BUMALIK  ·  ESC";
            }
            RefreshGraphicsQualityButtons();
        }

        static void StyleChoice(Button button, bool selected)
        {
            if (button == null) return;
            button.targetGraphic.color = Color.white;
            var colors = button.colors;
            colors.normalColor = selected ? new Color32(110, 39, 34, 255) : new Color32(24, 39, 50, 255);
            colors.selectedColor = colors.highlightedColor = selected
                ? new Color32(142, 57, 49, 255) : new Color32(54, 75, 88, 255);
            button.colors = colors;
        }

        void RefreshGraphicsQualityButtons()
        {
            if (graphicsQualityButtons == null) return;
            for (int i = 0; i < graphicsQualityButtons.Length; i++)
            {
                var button = graphicsQualityButtons[i];
                if (button == null) continue;
                bool selected = i == graphicsQuality;
                StyleChoice(button, selected);
                var label = button.GetComponentInChildren<TMP_Text>();
                if (label != null) label.color = selected ? selectedColor : normalColor;
            }
        }

        public void SetLanguage(int value)
        {
            language = value == 1 ? 1 : 0;
            PlayerPrefs.SetInt("HollowHalls.Language", language);
            PlayerPrefs.Save();
            ApplyLanguage();
            UpdateOptionLabels();
        }

        void ApplyLanguage()
        {
            if (localizedTexts != null)
                foreach (var localized in localizedTexts)
                    if (localized != null) localized.SetLanguage(language);
            var backLabel = floorBackButton != null ? floorBackButton.GetComponentInChildren<TMP_Text>() : null;
            if (backLabel != null) backLabel.text = language == 0 ? "BACK  ·  ESC" : "BUMALIK  ·  ESC";
            var creditsBackLabel = creditsBackButton != null ? creditsBackButton.GetComponentInChildren<TMP_Text>() : null;
            if (creditsBackLabel != null) creditsBackLabel.text = language == 0 ? "BACK  ·  ESC" : "BUMALIK  ·  ESC";
            ShowAssetCredits(creditsAssetContent != null && creditsAssetContent.activeSelf);
            if (watchLabel != null) watchLabel.text = language == 0 ? "WATCH ENDING" : "PANOORIN ANG WAKAS";
            if (coinLabel != null) coinLabel.text = (language == 0 ? "COINS  " : "BARYA  ") + SafetyLessons.Coins;
            if (languageSectionLabel != null) languageSectionLabel.text = language == 0 ? "LANGUAGE" : "WIKA";
            if (graphicsQualityLabel != null)
                graphicsQualityLabel.text = language == 0 ? "GRAPHICS QUALITY" : "KALIDAD NG GRAPHICS";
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
            if (floorButtons == null || floorButtons.Length == 0) return;

            string[] names = language == 0
                ? new[] { "EASY", "MEDIUM", "HARD", "EXTREME", "NIGHTMARE" }
                : new[] { "MADALI", "KATAMTAMAN", "MAHIRAP", "EXTREMO", "BANGUNGOT" };
            string[] locations = language == 0
                ? new[] { "GROUND FLOOR", "SECOND FLOOR", "THIRD FLOOR", "UNDERGROUND", "GYMNASIUM" }
                : new[] { "UNANG PALAPAG", "IKALAWANG PALAPAG", "IKATLONG PALAPAG", "ILALIM NG LUPA", "PAARALAN GYM" };
            string routeTitle = language == 0 ? "ESCAPE ROUTE" : "RUTA NG PAGTAKAS";
            string previewTitle = language == 0 ? "SELECTED LEVEL" : "ANTAS NA NAPILI";
            int choiceCount = Mathf.Min(floorButtons.Length, names.Length);

            if (routeHeading != null) routeHeading.text = routeTitle;
            if (selectedHeading != null) selectedHeading.text = previewTitle;
            if (menuLabels != null && menuLabels.Length > 2 && menuLabels[2] != null)
                menuLabels[2].text = language == 0 ? "LEVEL SELECT" : "PUMILI NG ANTAS";

            if (levelPlayButton != null)
            {
                levelPlayButton.onClick.RemoveAllListeners();
                levelPlayButton.onClick.AddListener(() => RequestLevel(selectedLevelIndex + 1));
            }

            for (int i = 0; i < choiceCount; i++)
            {
                var button = floorButtons[i];
                if (button == null) continue;
                int level = i + 1;
                bool canPlay = RunSelection.CanPlay(level);
                button.interactable = true;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => SelectLevel(level - 1, true));

                var number = button.transform.Find("LevelNumber")?.GetComponent<TMP_Text>();
                var title = button.transform.Find("LevelName")?.GetComponent<TMP_Text>();
                var statusText = button.transform.Find("StatusPill/StatusLabel")?.GetComponent<TMP_Text>();
                var statusPill = button.transform.Find("StatusPill")?.GetComponent<RawImage>();
                var lockIcon = button.transform.Find("StatusPill/LockIcon");
                if (number != null) number.text = level.ToString("00");
                if (title != null) title.text = names[i];
                if (statusText != null)
                {
                    statusText.text = canPlay
                        ? (language == 0 ? "AVAILABLE" : "BUKAS")
                        : (language == 0 ? "LOCKED" : "SARADO");
                    statusText.color = new Color32(239, 237, 227, 255);
                }
                if (statusPill != null)
                    statusPill.color = canPlay ? new Color32(135, 49, 42, 255) : new Color32(53, 66, 75, 255);
                if (lockIcon != null) lockIcon.gameObject.SetActive(!canPlay);
            }

            if (levelPlayButton != null && levelPlayButton.transform.Find("Label")?.GetComponent<TMP_Text>() is TMP_Text playLabel)
                playLabel.text = language == 0 ? "PLAY LEVEL" : "LARUIN ANG ANTAS";

            SelectLevel(Mathf.Clamp(selectedLevelIndex, 0, choiceCount - 1), false);
        }

        void SelectLevel(int index, bool selectEventSystem)
        {
            if (floorButtons == null || floorButtons.Length == 0) return;
            selectedLevelIndex = Mathf.Clamp(index, 0, floorButtons.Length - 1);

            for (int i = 0; i < floorButtons.Length; i++)
            {
                var routeButton = floorButtons[i];
                if (routeButton == null) continue;
                bool selected = i == selectedLevelIndex;
                var marker = routeButton.transform.Find("SelectedMarker");
                if (marker != null) marker.gameObject.SetActive(selected);
                var background = routeButton.transform.Find("RowBackground")?.GetComponent<RawImage>();
                var frame = routeButton.transform.Find("Frame")?.GetComponent<RawImage>();
                if (background != null)
                    background.color = selected ? new Color32(25, 42, 55, 255) : new Color32(12, 24, 34, 255);
                if (frame != null)
                    frame.color = selected ? new Color32(117, 141, 154, 255) : new Color32(64, 83, 96, 255);
            }

            int selectedLevel = selectedLevelIndex + 1;
            bool canPlay = RunSelection.CanPlay(selectedLevel);
            if (selectedLevelArtwork != null && levelPreviewArt != null && selectedLevelIndex < levelPreviewArt.Length)
                selectedLevelArtwork.texture = levelPreviewArt[selectedLevelIndex];

            string[] names = language == 0
                ? new[] { "EASY", "MEDIUM", "HARD", "EXTREME", "NIGHTMARE" }
                : new[] { "MADALI", "KATAMTAMAN", "MAHIRAP", "EXTREMO", "BANGUNGOT" };
            string[] locations = language == 0
                ? new[] { "GROUND FLOOR", "SECOND FLOOR", "THIRD FLOOR", "UNDERGROUND", "GYMNASIUM" }
                : new[] { "UNANG PALAPAG", "IKALAWANG PALAPAG", "IKATLONG PALAPAG", "ILALIM NG LUPA", "PAARALAN GYM" };
            // The story title is the headline; the floor goes beside the level number.
            if (selectedLevelId != null) selectedLevelId.text = "LEVEL " + selectedLevel.ToString("00") + "  ·  " + locations[selectedLevelIndex];
            if (selectedLevelTitle != null) selectedLevelTitle.text = StoryPages.LevelTitle(selectedLevel, language == 1).ToUpperInvariant();
            if (selectedLevelDifficulty != null) selectedLevelDifficulty.text = names[selectedLevelIndex];
            if (selectedLevelStatus != null)
                selectedLevelStatus.text = canPlay
                    ? (language == 0 ? "AVAILABLE" : "BUKAS")
                    : (language == 0 ? "LOCKED" : "SARADO");

            var selectedStatusPill = floorPanel != null
                ? floorPanel.transform.Find("Card/SelectedStatus")?.GetComponent<RawImage>()
                : null;
            if (selectedStatusPill != null)
                selectedStatusPill.color = canPlay ? new Color32(135, 49, 42, 255) : new Color32(39, 53, 64, 255);
            var selectedLockIcon = floorPanel != null ? floorPanel.transform.Find("Card/SelectedStatus/LockIcon") : null;
            if (selectedLockIcon != null) selectedLockIcon.gameObject.SetActive(!canPlay);

            if (levelPlayButton != null)
            {
                levelPlayButton.interactable = canPlay;
                var background = levelPlayButton.transform.Find("Background")?.GetComponent<RawImage>();
                if (background != null)
                    background.color = canPlay ? new Color32(105, 34, 31, 255) : new Color32(48, 59, 67, 255);
            }

            if (selectEventSystem && EventSystem.current != null && floorButtons[selectedLevelIndex] != null)
                EventSystem.current.SetSelectedGameObject(floorButtons[selectedLevelIndex].gameObject);
        }

        public void QuitGame()
        {
            if (loading || quitConfirmation == null || quitConfirmation.activeSelf) return;
            quitConfirmation.transform.SetAsLastSibling();
            quitConfirmation.SetActive(true);
            if (EventSystem.current != null && quitNoButton != null)
                EventSystem.current.SetSelectedGameObject(quitNoButton.gameObject);
        }

        public void CancelQuit()
        {
            if (quitConfirmation == null || !quitConfirmation.activeSelf) return;
            quitConfirmation.SetActive(false);
            ReturnToMenu();
            Focus(5, true);
        }

        void ConfirmQuit()
        {
            if (loading || quitConfirmation == null || !quitConfirmation.activeSelf) return;
            loading = true;
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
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
