using System;
using System.IO;
using System.Text;
using HollowHalls;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace HollowHalls.Editor
{
    public static class BuildMainMenu
    {
        const string ScenePath = "Assets/Game/Scenes/MainMenu.unity";
        const string BackgroundPath = "Assets/Game/Art/Menu/TheHollowHalls-MenuBackground-Scene.png";
        const string TitleFontSourcePath = "Assets/Game/Art/Menu/IMFeENrm28P.ttf";
        const string TitleFontAssetPath = "Assets/Game/Art/Menu/IM Fell English SDF.asset";
        const string MusicPath = "Assets/Game/Audio/MenuAmbience.wav";

        [MenuItem("Hollow Halls/Build Animated Main Menu")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Stop Play mode before building the main menu.");
                return;
            }

            EnsureAssets();
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
            var musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var titleFont = GetOrCreateTitleFont();
            if (background == null || font == null || titleFont == null || musicClip == null)
            {
                Debug.LogError("Main menu art, ambience, or TextMesh Pro font failed to import.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "MainMenu";
            var canvasObject = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var musicObject = Child("MenuAmbience", canvasObject.transform);
            var music = musicObject.AddComponent<AudioSource>();
            music.clip = musicClip;
            music.playOnAwake = false;
            music.loop = true;
            music.volume = 0.30f;
            music.spatialBlend = 0f;
            music.dopplerLevel = 0f;
            music.priority = 128;
            music.ignoreListenerPause = true;
            musicObject.AddComponent<AudioListener>();
            musicObject.transform.SetAsFirstSibling();

            var backgroundRoot = Child("Atmosphere", canvasObject.transform);
            Stretch(backgroundRoot.GetComponent<RectTransform>());
            var backgroundGroup = backgroundRoot.AddComponent<CanvasGroup>();
            backgroundGroup.alpha = 0f;
            var backgroundImage = MakeRawImage("SchoolExterior", backgroundRoot.transform, background, Color.white);
            Stretch(backgroundImage.rectTransform);
            var lightning = MakeRawImage("LightningFlash", backgroundRoot.transform, Texture2D.whiteTexture,
                new Color(0.68f, 0.81f, 1f, 0f));
            Stretch(lightning.rectTransform);
            var rainRoot = Child("RainLayer", backgroundRoot.transform).GetComponent<RectTransform>();
            Stretch(rainRoot);

            var titleRoot = Child("TitleReveal", canvasObject.transform);
            var titleGroup = titleRoot.AddComponent<CanvasGroup>();
            var titleRect = titleRoot.GetComponent<RectTransform>();
            TopLeft(titleRect, new Vector2(88, -72), new Vector2(620, 282));
            var title = MakeText("GameTitle", titleRoot.transform, font, "THE\nHOLLOW\nHALLS", 58,
                new Color32(231, 228, 216, 255), FontStyles.Bold, TextAlignmentOptions.TopLeft);
            title.font = titleFont;
            Stretch(title.rectTransform);
            title.characterSpacing = 1.5f;
            title.lineSpacing = -4f;
            title.outlineColor = new Color32(8, 14, 20, 235);
            title.outlineWidth = 0.15f;

            var subtitleRoot = Child("SchoolLabel", canvasObject.transform);
            var subtitleGroup = subtitleRoot.AddComponent<CanvasGroup>();
            var subtitleRect = subtitleRoot.GetComponent<RectTransform>();
            TopLeft(subtitleRect, new Vector2(94, -355), new Vector2(480, 30));
            var subtitle = MakeText("Location", subtitleRoot.transform, font, "STI COLLEGE BALIUAG", 17,
                new Color32(159, 179, 191, 255), FontStyles.Bold, TextAlignmentOptions.Left);
            Stretch(subtitle.rectTransform);
            subtitle.characterSpacing = 4f;

            var menuPanel = Child("MainMenu", canvasObject.transform);
            Stretch(menuPanel.GetComponent<RectTransform>());
            var menuButtons = new Button[6];
            var menuLabels = new TMP_Text[6];
            var itemGroups = new CanvasGroup[6];
            string[] options = { "CONTINUE", "NEW GAME", "FLOOR SELECT", "OPTIONS", "CREDITS", "QUIT" };
            for (int i = 0; i < options.Length; i++)
            {
                var button = MakeButton("Menu_" + options[i].Replace(" ", ""), menuPanel.transform,
                    options[i], new Vector2(116, -405 - i * 65), new Vector2(468, 48), 26, font,
                    new Color32(151, 165, 173, 255), true, true, out var label, out var group);
                menuButtons[i] = button;
                menuLabels[i] = label;
                itemGroups[i] = group;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }

            var markerObject = Child("SelectedOptionMarker", menuPanel.transform);
            var marker = markerObject.GetComponent<RectTransform>();
            TopLeft(marker, new Vector2(92, -418), new Vector2(4, 25));
            var markerImage = markerObject.AddComponent<RawImage>();
            markerImage.texture = Texture2D.whiteTexture;
            markerImage.color = new Color32(205, 76, 58, 255);
            markerImage.raycastTarget = false;

            var hint = MakeText("ControlHint", canvasObject.transform, font,
                "ARROWS / W S  SELECT     ENTER  CONFIRM", 13,
                new Color32(141, 156, 166, 220), FontStyles.Normal, TextAlignmentOptions.Left);
            var hintRect = hint.rectTransform;
            BottomLeft(hintRect, new Vector2(94, 36), new Vector2(500, 24));
            hint.characterSpacing = 1.5f;

            var optionsPanel = BuildOptionsPanel(canvasObject.transform, font,
                out var optionButtons, out var volumeLabel, out var sensitivityLabel, out var fullscreenLabel);
            var floorPanel = BuildFloorPanel(canvasObject.transform, font, out var floorButtons);
            var creditsPanel = BuildCreditsPanel(canvasObject.transform, font);

            var transitionRoot = Child("SceneTransition", canvasObject.transform);
            Stretch(transitionRoot.GetComponent<RectTransform>());
            transitionRoot.transform.SetAsLastSibling();
            var transitionGroup = transitionRoot.AddComponent<CanvasGroup>();
            transitionGroup.alpha = 0f;
            transitionGroup.blocksRaycasts = false;
            var transitionImage = MakeRawImage("BlackFade", transitionRoot.transform, Texture2D.whiteTexture,
                new Color32(3, 7, 12, 255));
            Stretch(transitionImage.rectTransform);
            transitionRoot.SetActive(false);

            var controllerRoot = Child("MenuController", canvasObject.transform);
            var controller = controllerRoot.AddComponent<MainMenuController>();
            var localizableTexts = LocalizeMenuText(canvasObject.transform);
            var floorBack = floorPanel.transform.Find("BackButton").GetComponent<Button>();
            var creditsBack = creditsPanel.transform.Find("BackButton").GetComponent<Button>();
            controller.Configure(menuButtons, menuLabels, itemGroups, marker, transitionGroup,
                menuPanel, optionsPanel, floorPanel, creditsPanel, floorButtons, optionButtons,
                volumeLabel, sensitivityLabel, fullscreenLabel, music, floorBack, creditsBack,
                localizableTexts, optionsPanel.transform.Find("LanguageLabel").GetComponent<TMP_Text>(),
                new[] { optionButtons[5], optionButtons[6] });
            for (int i = 0; i < menuButtons.Length; i++)
            {
                var pointer = menuButtons[i].gameObject.AddComponent<MainMenuPointer>();
                pointer.Configure(controller, i);
            }

            var atmosphereRoot = Child("MenuAnimation", canvasObject.transform);
            var atmosphere = atmosphereRoot.AddComponent<MainMenuAtmosphere>();
            atmosphere.Configure(backgroundGroup, backgroundImage.rectTransform, titleGroup, titleRect,
                subtitleGroup, itemGroups, lightning, rainRoot, music);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/Game/Scenes/Foundation.unity", true)
            };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HollowHalls] Animated main menu built. It is the first desktop scene; New Game opens Foundation.");
        }

        static void EnsureAssets()
        {
            Directory.CreateDirectory("Assets/Game/Art/Menu");
            Directory.CreateDirectory("Assets/Game/Audio");
            CreateAmbientWav();
            AssetDatabase.Refresh();
            ConfigureTexture(BackgroundPath, 2048, TextureImporterCompression.Compressed);
            if (File.Exists(TitleFontSourcePath)) AssetDatabase.ImportAsset(TitleFontSourcePath, ImportAssetOptions.ForceUpdate);
            ConfigureAudio(MusicPath);
        }

        static TMP_FontAsset GetOrCreateTitleFont()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TitleFontAssetPath);
            if (asset != null && asset.atlasTextures != null && asset.atlasTextures.Length > 0 && asset.atlasTextures[0] != null)
                return asset;
            if (asset != null) AssetDatabase.DeleteAsset(TitleFontAssetPath);
            var source = AssetDatabase.LoadAssetAtPath<Font>(TitleFontSourcePath);
            if (source == null) return null;
            asset = TMP_FontAsset.CreateFontAsset(source, 120, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            if (asset == null) return null;
            asset.name = "IM Fell English SDF";
            AssetDatabase.CreateAsset(asset, TitleFontAssetPath);
            if (asset.atlasTextures != null)
                foreach (var atlas in asset.atlasTextures)
                    if (atlas != null) AssetDatabase.AddObjectToAsset(atlas, asset);
            if (asset.material != null) AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return asset;
        }

        static void ConfigureAudio(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) return;
            importer.forceToMono = true;
            importer.loadInBackground = true;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.65f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }

        static void CreateAmbientWav()
        {
            if (File.Exists(MusicPath)) return;
            const int sampleRate = 22050;
            const int seconds = 48;
            const int count = sampleRate * seconds;
            const short bitsPerSample = 16;
            int dataLength = count * sizeof(short);
            using (var stream = new FileStream(MusicPath, FileMode.CreateNew, FileAccess.Write))
            using (var writer = new BinaryWriter(stream, Encoding.ASCII))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + dataLength);
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(sampleRate);
                writer.Write(sampleRate * bitsPerSample / 8);
                writer.Write((short)(bitsPerSample / 8));
                writer.Write(bitsPerSample);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataLength);

                uint random = 0x193a72c5u;
                float filteredNoise = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)sampleRate;
                    random = random * 1664525u + 1013904223u;
                    float white = (random / (float)uint.MaxValue) * 2f - 1f;
                    filteredNoise += (white - filteredNoise) * 0.0015f;
                    float slow = Mathf.Sin(2f * Mathf.PI * 0.019f * t);
                    float breath = 0.78f + 0.22f * Mathf.Sin(2f * Mathf.PI * 0.031f * t + 0.7f);
                    float detune = 0.035f * Mathf.Sin(2f * Mathf.PI * 0.043f * t);
                    float drone = Mathf.Sin(2f * Mathf.PI * 55f * t + detune) * 0.16f
                        + Mathf.Sin(2f * Mathf.PI * 73.42f * t) * 0.105f
                        + Mathf.Sin(2f * Mathf.PI * 82.41f * t + 0.2f * slow) * 0.07f
                        + Mathf.Sin(2f * Mathf.PI * 110f * t + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.027f * t)) * 0.035f;
                    float chimePulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * (t / seconds) * 3f + 0.25f)), 16f);
                    float chime = Mathf.Sin(2f * Mathf.PI * 293.66f * t) * chimePulse * 0.025f;
                    float fadeIn = Mathf.SmoothStep(0f, 1f, t / 1.35f);
                    float fadeOut = Mathf.SmoothStep(0f, 1f, (seconds - t) / 1.35f);
                    float sample = (drone * breath + filteredNoise * 0.12f + chime) * fadeIn * fadeOut;
                    short pcm = (short)(Mathf.Clamp(sample, -0.75f, 0.75f) * short.MaxValue);
                    writer.Write(pcm);
                }
            }
        }

        static void ConfigureTexture(string path, int maxSize, TextureImporterCompression compression)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = compression;
            importer.SaveAndReimport();
        }

        static GameObject BuildOptionsPanel(Transform parent, TMP_FontAsset font, out Button[] actions,
            out TMP_Text volume, out TMP_Text sensitivity, out TMP_Text fullscreen)
        {
            var root = PanelRoot("OptionsPanel", parent, font, "OPTIONS", "DESKTOP SETTINGS");
            volume = MakeText("VolumeValue", root.transform, font, "MASTER VOLUME     80%", 20,
                new Color32(218, 226, 226, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(volume.rectTransform, new Vector2(0, 126), new Vector2(480, 36));
            sensitivity = MakeText("SensitivityValue", root.transform, font, "MOUSE SENSITIVITY     0.12", 20,
                new Color32(218, 226, 226, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(sensitivity.rectTransform, new Vector2(0, -25), new Vector2(480, 36));
            fullscreen = MakeText("FullscreenValue", root.transform, font, "DISPLAY MODE     FULLSCREEN", 18,
                new Color32(218, 226, 226, 255), FontStyles.Bold, TextAlignmentOptions.Center);

            actions = new Button[8];
            actions[0] = PanelButton(root.transform, font, "−", new Vector2(-82, 76), new Vector2(54, 42));
            actions[1] = PanelButton(root.transform, font, "+", new Vector2(82, 76), new Vector2(54, 42));
            actions[2] = PanelButton(root.transform, font, "−", new Vector2(-82, -75), new Vector2(54, 42));
            actions[3] = PanelButton(root.transform, font, "+", new Vector2(82, -75), new Vector2(54, 42));
            actions[4] = PanelButton(root.transform, font, "TOGGLE DISPLAY MODE", new Vector2(0, -168), new Vector2(350, 46));
            var language = MakeText("LanguageLabel", root.transform, font, "LANGUAGE", 18,
                new Color32(218, 226, 226, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(language.rectTransform, new Vector2(0, -198), new Vector2(480, 30));
            actions[5] = PanelButton(root.transform, font, "ENGLISH", new Vector2(-105, -235), new Vector2(190, 42));
            actions[6] = PanelButton(root.transform, font, "TAGALOG", new Vector2(105, -235), new Vector2(190, 42));
            fullscreen.rectTransform.anchoredPosition = new Vector2(0, -280);
            actions[7] = PanelButton(root.transform, font, "BACK", new Vector2(0, -322), new Vector2(280, 42));
            return root;
        }

        static MenuTextLanguage[] LocalizeMenuText(Transform root)
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            var result = new System.Collections.Generic.List<MenuTextLanguage>();
            foreach (var text in texts)
            {
                string tagalog = TagalogFor(text.text);
                if (string.IsNullOrEmpty(tagalog)) continue;
                var localizer = text.gameObject.AddComponent<MenuTextLanguage>();
                localizer.Configure(text, tagalog);
                result.Add(localizer);
            }
            return result.ToArray();
        }

        static string TagalogFor(string english)
        {
            switch (english)
            {
                case "CONTINUE": return "IPAGPATULOY";
                case "NEW GAME": return "BAGONG LARO";
                case "FLOOR SELECT": return "PUMILI NG PALAPAG";
                case "OPTIONS": return "MGA OPSIYON";
                case "CREDITS": return "PASASALAMAT";
                case "QUIT": return "UMALIS";
                case "ARROWS / W S  SELECT     ENTER  CONFIRM": return "GAMITIN ANG ARROW / W S UPANG PUMILI     ENTER UPANG KUMPIRMAHIN";
                case "DESKTOP SETTINGS": return "MGA SETTING SA DESKTOP";
                case "MASTER VOLUME     80%": return "LAKAS NG TUNOG     80%";
                case "MOUSE SENSITIVITY     0.12": return "SENSITIBIDAD NG MOUSE     0.12";
                case "DISPLAY MODE     FULLSCREEN": return "MODE NG DISPLAY     BUONG SCREEN";
                case "TOGGLE DISPLAY MODE": return "PALITAN ANG DISPLAY MODE";
                case "LANGUAGE": return "WIKA";
                case "SELECT FLOOR": return "PUMILI NG PALAPAG";
                case "ONLY THE GROUND FLOOR IS OPEN": return "BUKAS LAMANG ANG UNANG PALAPAG";
                case "GROUND FLOOR     AVAILABLE": return "UNANG PALAPAG     BUKAS";
                case "SECOND FLOOR     LOCKED": return "IKALAWANG PALAPAG     SARADO";
                case "THIRD FLOOR     LOCKED": return "IKATLONG PALAPAG     SARADO";
                case "UNDERGROUND     LOCKED": return "ILALIM NG LUPA     SARADO";
                case "THE HOLLOW HALLS": return "THE HOLLOW HALLS";
                case "A STUDENT GAME PROJECT\n\nINSPIRED BY STI COLLEGE BALIUAG\n\nTHANK YOU FOR PLAYING": return "ISANG PROYEKTO NG LARO NG MGA MAG-AARAL\n\nHANGO SA STI COLLEGE BALIUAG\n\nSALAMAT SA PAGLALARO";
                case "BACK": return "BUMALIK";
                default: return null;
            }
        }

        static GameObject BuildFloorPanel(Transform parent, TMP_FontAsset font, out Button[] choices)
        {
            var root = PanelRoot("FloorSelectPanel", parent, font, "SELECT FLOOR", "ONLY THE GROUND FLOOR IS OPEN");
            choices = new Button[4];
            string[] names = { "GROUND FLOOR     AVAILABLE", "SECOND FLOOR     LOCKED", "THIRD FLOOR     LOCKED", "UNDERGROUND     LOCKED" };
            for (int i = 0; i < choices.Length; i++)
            {
                choices[i] = PanelButton(root.transform, font, names[i], new Vector2(0, 125 - i * 76), new Vector2(510, 52));
                if (i > 0) choices[i].interactable = false;
            }
            PanelButton(root.transform, font, "BACK", new Vector2(0, -255), new Vector2(280, 44));
            return root;
        }

        static GameObject BuildCreditsPanel(Transform parent, TMP_FontAsset font)
        {
            var root = PanelRoot("CreditsPanel", parent, font, "CREDITS", "THE HOLLOW HALLS");
            var credits = MakeText("CreditsText", root.transform, font,
                "A STUDENT GAME PROJECT\n\nINSPIRED BY STI COLLEGE BALIUAG\n\nTHANK YOU FOR PLAYING", 19,
                new Color32(174, 190, 197, 255), FontStyles.Normal, TextAlignmentOptions.Center);
            Center(credits.rectTransform, new Vector2(0, -20), new Vector2(520, 200));
            PanelButton(root.transform, font, "BACK", new Vector2(0, -230), new Vector2(280, 44));
            return root;
        }

        static GameObject PanelRoot(string name, Transform parent, TMP_FontAsset font, string heading, string eyebrow)
        {
            var root = Child(name, parent);
            Stretch(root.GetComponent<RectTransform>());
            var overlay = MakeRawImage("Backdrop", root.transform, Texture2D.whiteTexture, new Color(0.015f, 0.025f, 0.04f, 0.78f));
            Stretch(overlay.rectTransform);
            var cardObject = Child("Card", root.transform);
            var cardRect = cardObject.GetComponent<RectTransform>();
            Center(cardRect, Vector2.zero, new Vector2(690, 690));
            var card = cardObject.AddComponent<RawImage>();
            card.texture = Texture2D.whiteTexture;
            card.color = new Color32(12, 22, 31, 242);
            var accentObject = Child("CardAccent", cardObject.transform);
            var accentRect = accentObject.GetComponent<RectTransform>();
            TopLeft(accentRect, Vector2.zero, new Vector2(4, 690));
            var accent = accentObject.AddComponent<RawImage>();
            accent.texture = Texture2D.whiteTexture;
            accent.color = new Color32(190, 66, 54, 255);
            var eyebrowText = MakeText("Eyebrow", cardObject.transform, font, eyebrow, 13,
                new Color32(151, 171, 182, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(eyebrowText.rectTransform, new Vector2(0, 288), new Vector2(580, 24));
            eyebrowText.characterSpacing = 2.8f;
            var headingText = MakeText("Heading", cardObject.transform, font, heading, 37,
                new Color32(232, 231, 220, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(headingText.rectTransform, new Vector2(0, 236), new Vector2(580, 58));
            var lineObject = Child("HeadingRule", cardObject.transform);
            var lineRect = lineObject.GetComponent<RectTransform>();
            Center(lineRect, new Vector2(0, 198), new Vector2(470, 1));
            var line = lineObject.AddComponent<RawImage>();
            line.texture = Texture2D.whiteTexture;
            line.color = new Color32(112, 133, 146, 105);
            root.SetActive(false);
            return root;
        }

        static Button PanelButton(Transform parent, TMP_FontAsset font, string text, Vector2 position, Vector2 size)
        {
            var button = MakeButton(text == "BACK" ? "BackButton" : "Action_" + text.Replace(" ", ""), parent,
                text, position, size, 17, font, new Color32(208, 219, 223, 255), true, false,
                out _, out _);
            var colors = button.colors;
            colors.normalColor = new Color(0.25f, 0.34f, 0.40f, 0.0f);
            colors.highlightedColor = new Color(0.45f, 0.58f, 0.66f, 0.18f);
            colors.selectedColor = new Color(0.45f, 0.58f, 0.66f, 0.15f);
            colors.pressedColor = new Color(0.65f, 0.75f, 0.82f, 0.24f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.12f);
            button.colors = colors;
            return button;
        }

        static Button MakeButton(string name, Transform parent, string text, Vector2 position,
            Vector2 size, float fontSize, TMP_FontAsset font, Color color, bool enabled, bool topLeft,
            out TMP_Text label, out CanvasGroup group)
        {
            var root = Child(name, parent);
            var rect = root.GetComponent<RectTransform>();
            if (topLeft) TopLeft(rect, position, size); else Center(rect, position, size);
            group = root.AddComponent<CanvasGroup>();
            var graphic = root.AddComponent<RawImage>();
            graphic.texture = Texture2D.whiteTexture;
            graphic.color = Color.clear;
            var button = root.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.interactable = enabled;
            button.transition = Selectable.Transition.None;
            label = MakeText("Label", root.transform, font, text, fontSize, color,
                FontStyles.Bold, TextAlignmentOptions.Left);
            Stretch(label.rectTransform);
            label.raycastTarget = false;
            label.characterSpacing = 1.7f;
            return button;
        }

        static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, string text,
            float size, Color color, FontStyles style, TextAlignmentOptions alignment)
        {
            var go = Child(name, parent);
            var label = go.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = style;
            label.alignment = alignment;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        static RawImage MakeRawImage(string name, Transform parent, Texture texture, Color color)
        {
            var go = Child(name, parent);
            var image = go.AddComponent<RawImage>();
            image.texture = texture;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static GameObject Child(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void BottomLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
