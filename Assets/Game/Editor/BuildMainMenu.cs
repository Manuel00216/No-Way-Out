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
        const string MusicPath = "Assets/Game/Audio/MenuHorrorTheme.wav";
        const string WolfHowlsPath = "Assets/Game/Audio/WolfHowls.ogg";
        static readonly string[] LevelCardArtPaths =
        {
            "Assets/Game/Art/Menu/LevelCards/Level01-Easy.png",
            "Assets/Game/Art/Menu/LevelCards/Level02-Medium.png",
            "Assets/Game/Art/Menu/LevelCards/Level03-Hard.png",
            "Assets/Game/Art/Menu/LevelCards/Level04-Extreme.png",
            "Assets/Game/Art/Menu/LevelCards/Level05-Nightmare.png"
        };

        [MenuItem("No Way Out/Build Animated Main Menu")]
        public static void Build()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Stop Play mode before building the main menu.");
                return;
            }

            EnsureAssets();
            AssetDatabase.Refresh();
            var levelCardArt = LoadLevelCardArt();
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
            var musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
            var wolfHowlsClip = AssetDatabase.LoadAssetAtPath<AudioClip>(WolfHowlsPath);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var titleFont = GetOrCreateTitleFont();
            if (background == null || font == null || titleFont == null || musicClip == null || wolfHowlsClip == null || levelCardArt == null)
            {
                Debug.LogError("Main menu art, level card art, horror theme, wolf call, or TextMesh Pro font failed to import.");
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

            var menuCameraObject = new GameObject("MenuCamera");
            var menuCamera = menuCameraObject.AddComponent<Camera>();
            menuCamera.clearFlags = CameraClearFlags.SolidColor;
            menuCamera.backgroundColor = new Color32(4, 8, 13, 255);
            menuCamera.cullingMask = 0;
            menuCamera.targetDisplay = 0;
            menuCamera.depth = -10f;
            menuCamera.useOcclusionCulling = false;
            menuCamera.allowHDR = false;
            menuCamera.allowMSAA = false;

            var eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var musicObject = Child("HorrorTheme", canvasObject.transform);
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

            var wolfObject = Child("DistantWolfCalls", canvasObject.transform);
            var wolves = wolfObject.AddComponent<AudioSource>();
            wolves.clip = wolfHowlsClip;
            wolves.playOnAwake = false;
            wolves.loop = false;
            wolves.volume = 0.16f;
            wolves.pitch = 1f;
            wolves.spatialBlend = 0f;
            wolves.panStereo = 0f;
            wolves.dopplerLevel = 0f;
            wolves.priority = 150;
            wolves.ignoreListenerPause = true;
            var wolfLowPass = wolfObject.AddComponent<AudioLowPassFilter>();
            wolfLowPass.cutoffFrequency = 2900f;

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
            TopLeft(titleRect, new Vector2(92, -70), new Vector2(900, 220));
            var titleColor = new Color32(231, 228, 216, 255);
            var titleName = MakeText("TitleNoWayOut", titleRoot.transform, titleFont, "NO WAY OUT:", 112,
                titleColor, FontStyles.Normal, TextAlignmentOptions.Left);
            TopLeft(titleName.rectTransform, Vector2.zero, new Vector2(900, 138));
            titleName.characterSpacing = 0.5f;
            var titleTagline = MakeText("TitleTagline", titleRoot.transform, titleFont,
                "SURVIVE, ESCAPE, OR BE HUNTED", 30,
                titleColor, FontStyles.Normal, TextAlignmentOptions.Left);
            TopLeft(titleTagline.rectTransform, new Vector2(3, -138), new Vector2(900, 46));
            titleTagline.characterSpacing = 1.1f;

            var menuPanel = Child("MainMenu", canvasObject.transform);
            Stretch(menuPanel.GetComponent<RectTransform>());
            var menuButtons = new Button[6];
            var menuLabels = new TMP_Text[6];
            var itemGroups = new CanvasGroup[6];
            string[] options = { "CONTINUE", "NEW GAME", "LEVEL SELECT", "OPTIONS", "CREDITS", "QUIT" };
            for (int i = 0; i < options.Length; i++)
            {
                var button = MakeButton("Menu_" + options[i].Replace(" ", ""), menuPanel.transform,
                    options[i], new Vector2(116, -455 - i * 80), new Vector2(550, 54), 34, font,
                    new Color32(151, 165, 173, 255), true, true, out var label, out var group);
                label.font = titleFont;
                label.fontSize = 34;
                label.fontStyle = FontStyles.Normal;
                label.characterSpacing = 0.8f;
                menuButtons[i] = button;
                menuLabels[i] = label;
                itemGroups[i] = group;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            }

            var optionsPanel = BuildOptionsPanel(canvasObject.transform, font,
                out var optionButtons, out var volumeLabel, out var sensitivityLabel, out var fullscreenLabel);
            var floorPanel = BuildFloorPanel(canvasObject.transform, font, titleFont, levelCardArt,
                out var floorButtons, out var floorPlayButton, out var floorBackButton);
            var creditsPanel = BuildCreditsPanel(canvasObject.transform, font);
            var quitPanel = BuildQuitPanel(canvasObject.transform, font);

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
            var creditsBack = creditsPanel.transform.Find("BackButton").GetComponent<Button>();
            controller.Configure(menuButtons, menuLabels, itemGroups, null, transitionGroup,
                menuPanel, optionsPanel, floorPanel, creditsPanel, floorButtons, optionButtons,
                volumeLabel, sensitivityLabel, fullscreenLabel, music, wolves, floorBackButton, creditsBack,
                localizableTexts, optionsPanel.transform.Find("LanguageLabel").GetComponent<TMP_Text>(),
                new[] { optionButtons[8], optionButtons[9] });
            controller.ConfigureLevelSelection(floorPanel, floorButtons, levelCardArt, floorPlayButton, floorBackButton);
            controller.ConfigureCreditsPanel(creditsPanel, localizableTexts);
            controller.ConfigureQuitPanel(quitPanel, localizableTexts);
            for (int i = 0; i < menuButtons.Length; i++)
            {
                var pointer = menuButtons[i].gameObject.AddComponent<MainMenuPointer>();
                pointer.Configure(controller, i);
            }

            var atmosphereRoot = Child("MenuAnimation", canvasObject.transform);
            var atmosphere = atmosphereRoot.AddComponent<MainMenuAtmosphere>();
            atmosphere.Configure(backgroundGroup, backgroundImage.rectTransform, titleGroup, titleRect,
                null, itemGroups, lightning, rainRoot, music, wolves);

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

        [MenuItem("No Way Out/Refresh Level Select Panel")]
        public static void RefreshLevelSelectPanel()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Stop Play mode before refreshing the level select cards.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogError("Open MainMenu.unity before refreshing its Level Select panel.");
                return;
            }

            var canvas = GameObject.Find("MainMenuCanvas");
            var controllerObject = canvas != null ? canvas.transform.Find("MenuController") : null;
            var oldPanel = canvas != null ? canvas.transform.Find("FloorSelectPanel") : null;
            var controller = controllerObject != null ? controllerObject.GetComponent<MainMenuController>() : null;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            var titleFont = GetOrCreateTitleFont();
            var levelCardArt = LoadLevelCardArt();
            if (canvas == null || oldPanel == null || controller == null || font == null || titleFont == null || levelCardArt == null)
            {
                Debug.LogError("The open MainMenu scene, menu controller, fonts, or level preview art could not be found.");
                return;
            }

            int oldSiblingIndex = oldPanel.GetSiblingIndex();
            var newPanel = BuildFloorPanel(canvas.transform, font, titleFont, levelCardArt,
                out var choices, out var playButton, out var backButton);
            if (newPanel == null)
            {
                Debug.LogError("Could not build the new Level Select panel.");
                return;
            }

            Undo.RegisterCreatedObjectUndo(newPanel, "Refresh Level Select Cards");
            Undo.DestroyObjectImmediate(oldPanel.gameObject);
            newPanel.transform.SetSiblingIndex(Mathf.Min(oldSiblingIndex, canvas.transform.childCount - 1));
            controller.ConfigureLevelSelection(newPanel, choices, levelCardArt, playButton, backButton);
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Refreshed the Level Select panel in the open MainMenu scene.");
        }

        [MenuItem("No Way Out/Refresh Settings Panel")]
        public static void RefreshSettingsPanel()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Stop Play mode before refreshing the settings panel.");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogError("Open MainMenu.unity before refreshing its Settings panel.");
                return;
            }

            var canvas = GameObject.Find("MainMenuCanvas");
            var controllerObject = canvas != null ? canvas.transform.Find("MenuController") : null;
            var oldPanel = canvas != null ? canvas.transform.Find("OptionsPanel") : null;
            var controller = controllerObject != null ? controllerObject.GetComponent<MainMenuController>() : null;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
                "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (canvas == null || oldPanel == null || controller == null || font == null)
            {
                Debug.LogError("The open MainMenu scene, Options panel, menu controller, or font could not be found.");
                return;
            }

            int oldSiblingIndex = oldPanel.GetSiblingIndex();
            var newPanel = BuildOptionsPanel(canvas.transform, font,
                out var actions, out _, out _, out _);
            if (newPanel == null)
            {
                Debug.LogError("Could not build the refreshed Settings panel.");
                return;
            }

            Undo.RegisterCreatedObjectUndo(newPanel, "Refresh Settings Panel");
            Undo.DestroyObjectImmediate(oldPanel.gameObject);
            newPanel.transform.SetSiblingIndex(Mathf.Min(oldSiblingIndex, canvas.transform.childCount - 1));

            var localizableTexts = LocalizeMenuText(canvas.transform);
            controller.ConfigureOptionsPanel(newPanel, actions, localizableTexts,
                newPanel.transform.Find("LanguageLabel")?.GetComponent<TMP_Text>(),
                new[] { actions[8], actions[9] });
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Refreshed the Settings panel in the open MainMenu scene.");
        }

        [MenuItem("No Way Out/Refresh Credits Panel")]
        public static void RefreshCreditsPanel()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Stop Play mode before refreshing the Credits panel.");
                return;
            }
            var scene = EditorSceneManager.GetActiveScene();
            var canvas = GameObject.Find("MainMenuCanvas");
            var controller = canvas != null ? canvas.transform.Find("MenuController")?.GetComponent<MainMenuController>() : null;
            var panel = canvas != null ? canvas.transform.Find("CreditsPanel") : null;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (scene.path != ScenePath || controller == null || panel == null || font == null)
            {
                Debug.LogError("Open the existing MainMenu scene before refreshing Credits.");
                return;
            }
            int sibling = panel.GetSiblingIndex();
            var replacement = BuildCreditsPanel(canvas.transform, font);
            Undo.RegisterCreatedObjectUndo(replacement, "Refresh Credits Panel");
            Undo.RecordObject(controller, "Wire Credits Panel");
            controller.ConfigureCreditsPanel(replacement, LocalizeMenuText(replacement.transform));
            Undo.DestroyObjectImmediate(panel.gameObject);
            replacement.transform.SetSiblingIndex(sibling);
            controller.ConfigureCreditsPanel(replacement, LocalizeMenuText(canvas.transform));
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Refreshed and saved the Credits panel.");
        }

        [MenuItem("No Way Out/Refresh Quit Confirmation")]
        public static void RefreshQuitConfirmation()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("Stop Play mode before refreshing Quit confirmation.");
                return;
            }
            var scene = EditorSceneManager.GetActiveScene();
            var canvas = GameObject.Find("MainMenuCanvas");
            var controller = canvas != null ? canvas.transform.Find("MenuController")?.GetComponent<MainMenuController>() : null;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
            if (scene.path != ScenePath || controller == null || font == null)
            {
                Debug.LogError("Open the existing MainMenu scene before refreshing Quit confirmation.");
                return;
            }
            var previous = canvas.transform.Find("QuitConfirmation");
            var panel = BuildQuitPanel(canvas.transform, font);
            Undo.RegisterCreatedObjectUndo(panel, "Refresh Quit Confirmation");
            Undo.RecordObject(controller, "Wire Quit Confirmation");
            if (previous != null) Undo.DestroyObjectImmediate(previous.gameObject);
            var transition = canvas.transform.Find("SceneTransition");
            if (transition != null) panel.transform.SetSiblingIndex(transition.GetSiblingIndex());
            controller.ConfigureQuitPanel(panel, LocalizeMenuText(canvas.transform));
            EditorUtility.SetDirty(controller);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Refreshed and saved Quit confirmation.");
        }

        static Texture2D[] LoadLevelCardArt()
        {
            var art = new Texture2D[LevelCardArtPaths.Length];
            for (int i = 0; i < LevelCardArtPaths.Length; i++)
            {
                art[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(LevelCardArtPaths[i]);
                if (art[i] == null) return null;
            }
            return art;
        }

        static void EnsureAssets()
        {
            Directory.CreateDirectory("Assets/Game/Art/Menu");
            Directory.CreateDirectory("Assets/Game/Audio");
            CreateHorrorThemeWav();
            AssetDatabase.Refresh();
            ConfigureTexture(BackgroundPath, 2048, TextureImporterCompression.Compressed);
            if (File.Exists(TitleFontSourcePath)) AssetDatabase.ImportAsset(TitleFontSourcePath, ImportAssetOptions.ForceUpdate);
            ConfigureAudio(MusicPath);
            ConfigureAudio(WolfHowlsPath);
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

        static void CreateHorrorThemeWav()
        {
            if (File.Exists(MusicPath)) return;
            const int sampleRate = 22050;
            const int seconds = 60;
            const int count = sampleRate * seconds;
            const short bitsPerSample = 16;
            int dataLength = count * sizeof(short);
            var samples = new float[count];
            float filteredNoise = 0f;
            uint random = 0x72a319c5u;
            double[] roots = { 55.0, 51.913, 58.270, 49.0 };
            double[] fifths = { 73.416, 69.296, 77.782, 65.406 };
            double[] bellStarts = { 4.8, 12.7, 20.9, 29.8, 38.1, 46.4, 54.2 };
            double[] bellFrequencies = { 293.66, 311.13, 220.0, 277.18, 196.0, 233.08, 146.83 };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                int section = Mathf.Min(3, (int)(t / (seconds / 4f)));
                int next = (section + 1) % 4;
                float sectionProgress = (t - section * (seconds / 4f)) / (seconds / 4f);
                float chordBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.78f, 1f, sectionProgress));
                float slowBreath = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * (3f / seconds) * t + 0.4f);
                float swell = 0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * (2f / seconds) * t - 0.6f);

                float low = Mathf.Sin(2f * Mathf.PI * (float)roots[section] * t) * (1f - chordBlend)
                    + Mathf.Sin(2f * Mathf.PI * (float)roots[next] * t) * chordBlend;
                float fifth = Mathf.Sin(2f * Mathf.PI * (float)fifths[section] * t + 0.12f * slowBreath) * (1f - chordBlend)
                    + Mathf.Sin(2f * Mathf.PI * (float)fifths[next] * t + 0.12f * slowBreath) * chordBlend;
                float tritone = Mathf.Sin(2f * Mathf.PI * 41.203f * t + 0.16f * Mathf.Sin(2f * Mathf.PI * 0.05f * t));
                float drone = (low * 0.23f + fifth * 0.15f + tritone * 0.09f) * slowBreath;

                float bowed = Mathf.Sin(2f * Mathf.PI * 146.832f * t + 0.035f * Mathf.Sin(2f * Mathf.PI * 0.05f * t)) * 0.055f
                    + Mathf.Sin(2f * Mathf.PI * 220.0f * t + 0.16f * slowBreath) * 0.035f
                    + Mathf.Sin(2f * Mathf.PI * 293.66f * t + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.0333f * t)) * 0.018f;

                float bells = 0f;
                for (int note = 0; note < bellStarts.Length; note++)
                {
                    float age = t - (float)bellStarts[note];
                    if (age < 0f || age > 5.5f) continue;
                    float attack = 1f - Mathf.Exp(-age * 17f);
                    float decay = Mathf.Exp(-age * 0.92f);
                    float tone = Mathf.Sin(2f * Mathf.PI * (float)bellFrequencies[note] * age)
                        + 0.26f * Mathf.Sin(2f * Mathf.PI * (float)bellFrequencies[note] * 2.017f * age)
                        + 0.08f * Mathf.Sin(2f * Mathf.PI * (float)bellFrequencies[note] * 3.91f * age);
                    bells += tone * attack * decay * 0.10f;
                }

                random = random * 1664525u + 1013904223u;
                float white = (random / (float)uint.MaxValue) * 2f - 1f;
                filteredNoise += (white - filteredNoise) * 0.0035f;
                float air = filteredNoise * (0.045f + 0.02f * slowBreath)
                    + Mathf.Sin(2f * Mathf.PI * 0.17f * t) * 0.012f;
                samples[i] = (drone * swell + bowed + bells + air) * 1.35f;
            }

            // Blend the last second into the opening second so the loop restarts without a click.
            int crossfadeSamples = sampleRate;
            for (int i = 0; i < crossfadeSamples; i++)
            {
                float blend = Mathf.SmoothStep(0f, 1f, i / (float)(crossfadeSamples - 1));
                int tailIndex = count - crossfadeSamples + i;
                samples[tailIndex] = Mathf.Lerp(samples[tailIndex], samples[i], blend);
            }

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

                for (int i = 0; i < count; i++)
                {
                    short pcm = (short)(Mathf.Clamp(samples[i], -0.75f, 0.75f) * short.MaxValue);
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
            var root = Child("OptionsPanel", parent);
            Stretch(root.GetComponent<RectTransform>());
            var backdrop = MakeRawImage("Backdrop", root.transform, Texture2D.whiteTexture, new Color(0.012f, 0.022f, 0.032f, 0.83f));
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;
            var frame = MakeRawImage("CardFrame", root.transform, Texture2D.whiteTexture, new Color32(75, 96, 109, 255));
            Center(frame.rectTransform, Vector2.zero, new Vector2(1400, 820));
            var card = MakeRawImage("Card", root.transform, Texture2D.whiteTexture, new Color32(7, 17, 26, 250));
            Center(card.rectTransform, Vector2.zero, new Vector2(1396, 816));
            var title = MakeText("Heading", root.transform, GetOrCreateTitleFont(), "OPTIONS", 42,
                new Color32(232, 225, 211, 255), FontStyles.Normal, TextAlignmentOptions.Left);
            Center(title.rectTransform, new Vector2(-350, 334), new Vector2(560, 60));
            var eyebrow = MakeText("Eyebrow", root.transform, font, "DESKTOP SETTINGS", 15,
                new Color32(151, 171, 182, 255), FontStyles.Bold, TextAlignmentOptions.Right);
            Center(eyebrow.rectTransform, new Vector2(370, 334), new Vector2(500, 40));
            AddRule("HeadingRule", root.transform, new Vector2(0, 285), new Vector2(1260, 1.5f));
            string[] categories = { "AUDIO", "CONTROLS", "DISPLAY", "GRAPHICS", "LANGUAGE" };
            string[] labels = { "MASTER VOLUME", "MOUSE SENSITIVITY", "DISPLAY MODE", "GRAPHICS QUALITY", "LANGUAGE" };
            for (int i = 0; i < 5; i++)
            {
                float y = 220 - i * 94;
                var category = MakeText("Category" + i, root.transform, font, categories[i], 14,
                    new Color32(137, 159, 174, 255), FontStyles.Bold, TextAlignmentOptions.Left);
                Center(category.rectTransform, new Vector2(-530, y), new Vector2(200, 32));
                string name = i == 3 ? "GraphicsQualityLabel" : i == 4 ? "LanguageLabel" : "SettingLabel" + i;
                var label = MakeText(name, root.transform, font, labels[i], 19,
                    new Color32(232, 225, 211, 255), FontStyles.Normal, TextAlignmentOptions.Left);
                Center(label.rectTransform, new Vector2(-240, y), new Vector2(340, 36));
                AddRule("RowRule" + i, root.transform, new Vector2(0, y - 47), new Vector2(1260, 1));
            }
            volume = MakeText("VolumeValue", root.transform, font, "80%", 19,
                Color.white, FontStyles.Normal, TextAlignmentOptions.Right);
            Center(volume.rectTransform, new Vector2(590, 220), new Vector2(80, 36));
            sensitivity = MakeText("SensitivityValue", root.transform, font, "0.12", 19,
                Color.white, FontStyles.Normal, TextAlignmentOptions.Right);
            Center(sensitivity.rectTransform, new Vector2(590, 126), new Vector2(80, 36));
            BuildSettingsSlider(root.transform, "VolumeSlider", new Vector2(290, 220), 0, 1, 0.8f);
            BuildSettingsSlider(root.transform, "SensitivitySlider", new Vector2(290, 126), 0.04f, 0.4f, 0.12f);
            actions = new Button[13];
            // Preserve the original action slots for saved controller references.
            actions[0] = SettingsButton(root.transform, font, "−", new Vector2(70, 220), new Vector2(42, 44));
            actions[1] = SettingsButton(root.transform, font, "+", new Vector2(510, 220), new Vector2(42, 44));
            actions[2] = SettingsButton(root.transform, font, "−", new Vector2(70, 126), new Vector2(42, 44));
            actions[3] = SettingsButton(root.transform, font, "+", new Vector2(510, 126), new Vector2(42, 44));
            actions[4] = SettingsButton(root.transform, font, "WINDOWED", new Vector2(180, 32), new Vector2(235, 52));
            actions[12] = SettingsButton(root.transform, font, "FULLSCREEN", new Vector2(435, 32), new Vector2(235, 52));
            fullscreen = actions[4].GetComponentInChildren<TMP_Text>();
            actions[5] = SettingsButton(root.transform, font, "LOW", new Vector2(140, -62), new Vector2(145, 52));
            actions[6] = SettingsButton(root.transform, font, "STANDARD", new Vector2(310, -62), new Vector2(175, 52));
            actions[7] = SettingsButton(root.transform, font, "HIGH", new Vector2(490, -62), new Vector2(145, 52));
            actions[8] = SettingsButton(root.transform, font, "ENGLISH", new Vector2(180, -156), new Vector2(235, 52));
            actions[9] = SettingsButton(root.transform, font, "TAGALOG", new Vector2(435, -156), new Vector2(235, 52));
            actions[11] = SettingsButton(root.transform, font, "RESTORE DEFAULTS", new Vector2(-440, -326), new Vector2(350, 56));
            actions[10] = SettingsButton(root.transform, font, "BACK", new Vector2(440, -326), new Vector2(350, 56));
            root.SetActive(false);
            return root;
        }

        static Button SettingsButton(Transform parent, TMP_FontAsset font, string text, Vector2 position, Vector2 size)
        {
            var button = PanelButton(parent, font, text, position, size);
            button.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Center;
            button.transition = Selectable.Transition.ColorTint;
            button.targetGraphic.color = Color.white;
            var colors = button.colors;
            colors.normalColor = new Color32(24, 39, 50, 255);
            colors.highlightedColor = new Color32(54, 75, 88, 255);
            colors.selectedColor = new Color32(54, 75, 88, 255);
            colors.pressedColor = new Color32(97, 43, 39, 255);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            return button;
        }

        static void BuildSettingsSlider(Transform parent, string name, Vector2 position, float min, float max, float value)
        {
            var root = Child(name, parent);
            Center(root.GetComponent<RectTransform>(), position, new Vector2(360, 44));
            var hit = root.AddComponent<UnityEngine.UI.Image>();
            hit.color = Color.clear;
            var track = MakeRawImage("Track", root.transform, Texture2D.whiteTexture, new Color32(56, 77, 91, 255));
            Center(track.rectTransform, Vector2.zero, new Vector2(360, 4));
            var area = Child("HandleArea", root.transform);
            Center(area.GetComponent<RectTransform>(), Vector2.zero, new Vector2(360, 24));
            var handle = MakeRawImage("Handle", area.transform, Texture2D.whiteTexture, new Color32(232, 225, 211, 255));
            Center(handle.rectTransform, Vector2.zero, new Vector2(12, 0));
            var slider = root.AddComponent<UnityEngine.UI.Slider>();
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
        }

        static MenuTextLanguage[] LocalizeMenuText(Transform root)
        {
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            var result = new System.Collections.Generic.List<MenuTextLanguage>();
            foreach (var text in texts)
            {
                string tagalog = TagalogFor(text.text);
                if (string.IsNullOrEmpty(tagalog)) continue;
                var localizer = text.GetComponent<MenuTextLanguage>();
                if (localizer == null) localizer = text.gameObject.AddComponent<MenuTextLanguage>();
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
                case "LEVEL SELECT": return "PUMILI NG ANTAS";
                case "OPTIONS": return "MGA OPSIYON";
                case "CREDITS": return "PASASALAMAT";
                case "THE PEOPLE BEHIND THE ESCAPE": return "MGA TAO SA LIKOD NG LARO";
                case "DEVELOPMENT TEAM": return "MGA LUMIKHA";
                case "ACADEMIC PROJECT": return "PROYEKTONG PANG-AKADEMIKO";
                case "COURSE INSTRUCTOR": return "GURO SA KURSO";
                case "Thank you for playing.": return "Salamat sa paglalaro.";
                case "ASSETS & AUDIO": return "MGA ASSET AT TUNOG";
                case "TITLE FONT": return "FONT NG PAMAGAT";
                case "UI FONT": return "FONT NG UI";
                case "AMBIENCE & MUSIC": return "TUNOG AT MUSIKA";
                case "CHARACTER FOUNDATION": return "BATAYAN NG KARAKTER";
                case "QUIT": return "UMALIS";
                case "QUIT GAME?": return "ISARA ANG LARO?";
                case "Are you sure you want to quit?": return "Sigurado ka bang nais mong isara ang laro?";
                case "YES": return "OO";
                case "NO": return "HINDI";
                case "ESC TO CANCEL": return "ESC PARA BUMALIK";
                case "DESKTOP SETTINGS": return "MGA SETTING SA DESKTOP";
                case "MASTER VOLUME     80%": return "LAKAS NG TUNOG     80%";
                case "MOUSE SENSITIVITY     0.12": return "SENSITIBIDAD NG MOUSE     0.12";
                case "DISPLAY MODE     FULLSCREEN": return "MODE NG DISPLAY     BUONG SCREEN";
                case "TOGGLE DISPLAY MODE": return "PALITAN ANG DISPLAY MODE";
                case "LANGUAGE": return "WIKA";
                case "AUDIO": return "TUNOG";
                case "CONTROLS": return "KONTROL";
                case "DISPLAY": return "DISPLAY";
                case "GRAPHICS": return "GRAPHICS";
                case "MASTER VOLUME": return "LAKAS NG TUNOG";
                case "MOUSE SENSITIVITY": return "SENSITIBIDAD NG MOUSE";
                case "DISPLAY MODE": return "MODE NG DISPLAY";
                case "WINDOWED": return "NASA WINDOW";
                case "FULLSCREEN": return "BUONG SCREEN";
                case "RESTORE DEFAULTS": return "IBALIK SA DEFAULT";
                case "GRAPHICS QUALITY": return "KALIDAD NG GRAPHICS";
                case "LOW": return "MABABA";
                case "STANDARD": return "KARANIWAN";
                case "HIGH": return "MATAAS";
                case "SELECT LEVEL": return "PUMILI NG ANTAS";
                case "FINISH EACH LEVEL TO UNLOCK THE NEXT": return "KUMPLETUHIN ANG ANTAS PARA MABUKSAN ANG SUSUNOD";
                case "NO WAY OUT: SURVIVE, ESCAPE, OR BE HUNTED": return "NO WAY OUT: SURVIVE, ESCAPE, OR BE HUNTED";
                case "A STUDENT GAME PROJECT\n\nINSPIRED BY STI COLLEGE BALIUAG\n\nTHANK YOU FOR PLAYING": return "ISANG PROYEKTO NG LARO NG MGA MAG-AARAL\n\nHANGO SA STI COLLEGE BALIUAG\n\nSALAMAT SA PAGLALARO";
                case "BACK": return "BUMALIK";
                default: return null;
            }
        }

        static GameObject BuildFloorPanel(Transform parent, TMP_FontAsset font, TMP_FontAsset titleFont,
            Texture2D[] levelArt, out Button[] choices, out Button playButton, out Button backButton)
        {
            choices = new Button[0];
            playButton = null;
            backButton = null;
            if (levelArt == null || levelArt.Length < 5 || font == null || titleFont == null) return null;

            var root = Child("FloorSelectPanel", parent);
            Stretch(root.GetComponent<RectTransform>());
            var backdrop = MakeRawImage("Backdrop", root.transform, Texture2D.whiteTexture,
                new Color(0.012f, 0.022f, 0.032f, 0.83f));
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;

            var frameObject = Child("CardFrame", root.transform);
            Center(frameObject.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1580, 860));
            var frame = frameObject.AddComponent<RawImage>();
            frame.texture = Texture2D.whiteTexture;
            frame.color = new Color32(75, 96, 109, 255);
            frame.raycastTarget = false;

            var cardObject = Child("Card", root.transform);
            Center(cardObject.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1576, 856));
            var card = cardObject.AddComponent<RawImage>();
            card.texture = Texture2D.whiteTexture;
            card.color = new Color32(7, 17, 26, 250);
            card.raycastTarget = false;

            var routeHeading = MakeText("RouteHeading", cardObject.transform, titleFont, "ESCAPE ROUTE", 36,
                new Color32(232, 225, 211, 255), FontStyles.Normal, TextAlignmentOptions.Left);
            Center(routeHeading.rectTransform, new Vector2(-507, 365), new Vector2(490, 56));
            routeHeading.characterSpacing = 2.0f;

            var selectedHeading = MakeText("SelectedHeading", cardObject.transform, titleFont, "SELECTED LEVEL", 37,
                new Color32(232, 225, 211, 255), FontStyles.Normal, TextAlignmentOptions.Left);
            Center(selectedHeading.rectTransform, new Vector2(260, 365), new Vector2(900, 56));
            selectedHeading.characterSpacing = 2.0f;

            AddRule("RouteHeadingRule", cardObject.transform, new Vector2(-507, 320), new Vector2(490, 1.5f));
            AddRule("SelectedHeadingRule", cardObject.transform, new Vector2(260, 320), new Vector2(900, 1.5f));
            AddRule("ColumnDivider", cardObject.transform, new Vector2(-230, -12), new Vector2(1.5f, 690));

            choices = new Button[5];
            for (int i = 0; i < choices.Length; i++)
            {
                float rowY = 226 - i * 96;
                choices[i] = BuildRouteRow(cardObject.transform, font, titleFont, i,
                    new Vector2(-507, rowY), new Vector2(490, 78));
            }

            var previewFrameObject = Child("SelectedPreview", cardObject.transform);
            Center(previewFrameObject.GetComponent<RectTransform>(), new Vector2(260, 112), new Vector2(900, 304));
            var previewFrame = previewFrameObject.AddComponent<RawImage>();
            previewFrame.texture = Texture2D.whiteTexture;
            previewFrame.color = new Color32(70, 91, 104, 255);
            previewFrame.raycastTarget = false;
            previewFrameObject.AddComponent<RectMask2D>();
            var preview = MakeRawImage("Artwork", previewFrameObject.transform, levelArt[0], Color.white);
            Center(preview.rectTransform, Vector2.zero, new Vector2(896, 300));
            var aspect = preview.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = (float)levelArt[0].width / levelArt[0].height;

            var levelId = MakeText("SelectedLevelId", cardObject.transform, font, "LEVEL 01", 16,
                new Color32(178, 194, 203, 255), FontStyles.Bold, TextAlignmentOptions.Left);
            Center(levelId.rectTransform, new Vector2(25, -76), new Vector2(430, 28));
            levelId.characterSpacing = 1.6f;

            var levelTitle = MakeText("SelectedLevelTitle", cardObject.transform, titleFont, "GROUND FLOOR", 34,
                new Color32(232, 225, 211, 255), FontStyles.Normal, TextAlignmentOptions.Left);
            Center(levelTitle.rectTransform, new Vector2(65, -116), new Vector2(510, 42));
            levelTitle.characterSpacing = 1.8f;

            var difficulty = MakeText("SelectedLevelDifficulty", cardObject.transform, font, "EASY", 18,
                new Color32(176, 192, 202, 255), FontStyles.Normal, TextAlignmentOptions.Left);
            Center(difficulty.rectTransform, new Vector2(65, -150), new Vector2(510, 26));
            difficulty.characterSpacing = 1.7f;

            var statusObject = Child("SelectedStatus", cardObject.transform);
            Center(statusObject.GetComponent<RectTransform>(), new Vector2(638, -116), new Vector2(184, 46));
            var selectedStatusPill = statusObject.AddComponent<RawImage>();
            selectedStatusPill.texture = Texture2D.whiteTexture;
            selectedStatusPill.color = new Color32(135, 49, 42, 255);
            selectedStatusPill.raycastTarget = false;
            AddLockIcon(statusObject.transform, new Vector2(-63, 0), true);
            var selectedStatusText = MakeText("StatusLabel", statusObject.transform, font, "AVAILABLE", 14,
                new Color32(248, 239, 222, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(selectedStatusText.rectTransform, new Vector2(8, 0), new Vector2(145, 42));
            selectedStatusText.characterSpacing = 1.2f;

            AddRule("DetailsRule", cardObject.transform, new Vector2(260, -198), new Vector2(900, 1.5f));
            playButton = BuildPlayButton(cardObject.transform, titleFont);

            AddRule("BackRuleLeft", cardObject.transform, new Vector2(-475, -389), new Vector2(500, 1.5f));
            AddRule("BackRuleRight", cardObject.transform, new Vector2(475, -389), new Vector2(500, 1.5f));
            backButton = PanelButton(cardObject.transform, titleFont, "BACK", new Vector2(0, -389), new Vector2(260, 42));
            var backLabel = backButton.GetComponentInChildren<TMP_Text>();
            if (backLabel != null)
            {
                backLabel.text = "BACK  ·  ESC";
                backLabel.alignment = TextAlignmentOptions.Center;
                backLabel.fontSize = 21;
                backLabel.fontStyle = FontStyles.Normal;
                backLabel.characterSpacing = 2.2f;
            }

            root.SetActive(false);
            return root;
        }

        static Button BuildRouteRow(Transform parent, TMP_FontAsset font, TMP_FontAsset titleFont,
            int level, Vector2 position, Vector2 size)
        {
            string rowName = "LevelRow_" + (level + 1).ToString("00");
            var root = Child(rowName, parent);
            Center(root.GetComponent<RectTransform>(), position, size);

            var frame = MakeRawImage("Frame", root.transform, Texture2D.whiteTexture,
                new Color32(64, 83, 96, 255));
            Stretch(frame.rectTransform);
            var background = MakeRawImage("RowBackground", root.transform, Texture2D.whiteTexture,
                new Color32(12, 24, 34, 255));
            Center(background.rectTransform, Vector2.zero, new Vector2(size.x - 2, size.y - 2));
            background.raycastTarget = true;

            var selectedMarker = MakeRawImage("SelectedMarker", root.transform, Texture2D.whiteTexture,
                new Color32(232, 225, 211, 255));
            Center(selectedMarker.rectTransform, new Vector2(-size.x * 0.5f + 3, 0), new Vector2(4, size.y - 4));
            selectedMarker.gameObject.SetActive(level == 0);

            var number = MakeText("LevelNumber", root.transform, titleFont, (level + 1).ToString("00"), 30,
                new Color32(218, 216, 207, 255), FontStyles.Normal, TextAlignmentOptions.Center);
            Center(number.rectTransform, new Vector2(-205, 0), new Vector2(72, 48));

            var separator = MakeRawImage("NumberRule", root.transform, Texture2D.whiteTexture,
                new Color32(92, 115, 129, 210));
            Center(separator.rectTransform, new Vector2(-158, 0), new Vector2(1, 46));

            var title = MakeText("LevelName", root.transform, titleFont, "EASY", 25,
                new Color32(229, 224, 211, 255), FontStyles.Normal, TextAlignmentOptions.Left);
            Center(title.rectTransform, new Vector2(-55, 0), new Vector2(190, 46));
            title.characterSpacing = 1.4f;

            var statusObject = Child("StatusPill", root.transform);
            Center(statusObject.GetComponent<RectTransform>(), new Vector2(151, 0), new Vector2(166, 42));
            var statusPill = statusObject.AddComponent<RawImage>();
            statusPill.texture = Texture2D.whiteTexture;
            statusPill.color = level == 0 ? new Color32(135, 49, 42, 255) : new Color32(39, 53, 64, 255);
            statusPill.raycastTarget = false;
            AddLockIcon(statusObject.transform, new Vector2(-58, 0), level != 0);
            var status = MakeText("StatusLabel", statusObject.transform, font,
                level == 0 ? "AVAILABLE" : "LOCKED", 12,
                new Color32(239, 237, 227, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(status.rectTransform, new Vector2(level == 0 ? 0 : 15, 0), new Vector2(level == 0 ? 160 : 126, 36));
            status.characterSpacing = 0.8f;

            var button = root.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.13f, 1.10f, 1f);
            colors.selectedColor = new Color(1.12f, 1.08f, 1.06f, 1f);
            colors.pressedColor = new Color(0.78f, 0.80f, 0.82f, 1f);
            colors.disabledColor = new Color(0.50f, 0.52f, 0.54f, 0.70f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            return button;
        }

        static Button BuildPlayButton(Transform parent, TMP_FontAsset titleFont)
        {
            var root = Child("PlayLevelButton", parent);
            Center(root.GetComponent<RectTransform>(), new Vector2(260, -294), new Vector2(720, 88));
            var background = MakeRawImage("Background", root.transform, Texture2D.whiteTexture,
                new Color32(105, 34, 31, 255));
            Stretch(background.rectTransform);
            background.raycastTarget = true;
            var label = MakeText("Label", root.transform, titleFont, "PLAY LEVEL", 33,
                new Color32(248, 239, 222, 255), FontStyles.Normal, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.characterSpacing = 2.6f;

            var button = root.AddComponent<Button>();
            button.targetGraphic = background;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.10f, 1.08f, 1f);
            colors.selectedColor = new Color(1.12f, 1.05f, 1.04f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.50f, 0.52f, 0.54f, 0.70f);
            colors.fadeDuration = 0.12f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            return button;
        }

        static void AddLockIcon(Transform parent, Vector2 position, bool visible)
        {
            var lockObject = Child("LockIcon", parent);
            lockObject.SetActive(visible);
            Center(lockObject.GetComponent<RectTransform>(), position, new Vector2(20, 22));
            var shackle = MakeRawImage("Shackle", lockObject.transform, Texture2D.whiteTexture,
                new Color32(202, 211, 214, 255));
            Center(shackle.rectTransform, new Vector2(0, 4), new Vector2(13, 12));
            var opening = MakeRawImage("Opening", lockObject.transform, Texture2D.whiteTexture,
                new Color32(39, 53, 64, 255));
            Center(opening.rectTransform, new Vector2(0, 3), new Vector2(7, 8));
            var body = MakeRawImage("Body", lockObject.transform, Texture2D.whiteTexture,
                new Color32(202, 211, 214, 255));
            Center(body.rectTransform, new Vector2(0, -5), new Vector2(18, 11));
            var keyhole = MakeRawImage("Keyhole", lockObject.transform, Texture2D.whiteTexture,
                new Color32(39, 53, 64, 255));
            Center(keyhole.rectTransform, new Vector2(0, -4), new Vector2(3, 5));
        }

        static void AddRule(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var line = MakeRawImage(name, parent, Texture2D.whiteTexture,
                new Color32(112, 137, 150, 165));
            Center(line.rectTransform, position, size);
        }

        static GameObject BuildQuitPanel(Transform parent, TMP_FontAsset font)
        {
            var root = Child("QuitConfirmation", parent);
            Stretch(root.GetComponent<RectTransform>());
            var backdrop = MakeRawImage("Backdrop", root.transform, Texture2D.whiteTexture,
                new Color(0.012f, 0.022f, 0.032f, 0.85f));
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;
            var frame = MakeRawImage("Frame", root.transform, Texture2D.whiteTexture, new Color32(75, 96, 109, 255));
            Center(frame.rectTransform, Vector2.zero, new Vector2(820, 430));
            var card = MakeRawImage("Card", root.transform, Texture2D.whiteTexture, new Color32(7, 17, 26, 255));
            Center(card.rectTransform, Vector2.zero, new Vector2(816, 426));
            card.raycastTarget = true;
            CreditsLabel(root.transform, GetOrCreateTitleFont(), "Heading", "QUIT GAME?", new Vector2(0, 125), new Vector2(700, 60), 40, TextAlignmentOptions.Center);
            AddRule("HeadingRule", root.transform, new Vector2(0, 72), new Vector2(680, 1.5f));
            CreditsLabel(root.transform, font, "Message", "Are you sure you want to quit?", new Vector2(0, 15), new Vector2(720, 48), 23, TextAlignmentOptions.Center);
            var yes = SettingsButton(root.transform, font, "YES", new Vector2(-178, -77), new Vector2(310, 58));
            yes.name = "YesButton";
            var colors = yes.colors;
            colors.normalColor = new Color32(110, 39, 34, 255);
            colors.highlightedColor = colors.selectedColor = new Color32(142, 57, 49, 255);
            yes.colors = colors;
            var no = SettingsButton(root.transform, font, "NO", new Vector2(178, -77), new Vector2(310, 58));
            no.name = "NoButton";
            yes.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = no, selectOnLeft = no, selectOnUp = no, selectOnDown = no };
            no.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = yes, selectOnRight = yes, selectOnUp = yes, selectOnDown = yes };
            CreditsLabel(root.transform, font, "Hint", "ESC TO CANCEL", new Vector2(0, -160), new Vector2(700, 30), 14, TextAlignmentOptions.Center, true);
            root.SetActive(false);
            return root;
        }

        static GameObject BuildCreditsPanel(Transform parent, TMP_FontAsset font)
        {
            var root = Child("CreditsPanel", parent);
            Stretch(root.GetComponent<RectTransform>());
            var backdrop = MakeRawImage("Backdrop", root.transform, Texture2D.whiteTexture,
                new Color(0.012f, 0.022f, 0.032f, 0.83f));
            Stretch(backdrop.rectTransform);
            backdrop.raycastTarget = true;
            var frame = MakeRawImage("CardFrame", root.transform, Texture2D.whiteTexture, new Color32(75, 96, 109, 255));
            Center(frame.rectTransform, Vector2.zero, new Vector2(1400, 820));
            var card = MakeRawImage("Card", root.transform, Texture2D.whiteTexture, new Color32(7, 17, 26, 250));
            Center(card.rectTransform, Vector2.zero, new Vector2(1396, 816));
            var titleFont = GetOrCreateTitleFont();
            CreditsLabel(root.transform, titleFont, "Heading", "CREDITS", new Vector2(-350, 334), new Vector2(560, 60), 42);
            CreditsLabel(root.transform, font, "Eyebrow", "THE PEOPLE BEHIND THE ESCAPE", new Vector2(355, 334), new Vector2(550, 40), 14,
                TextAlignmentOptions.Right, true);
            AddRule("HeadingRule", root.transform, new Vector2(0, 285), new Vector2(1260, 1.5f));
            CreditsLabel(root.transform, titleFont, "GameTitle", "NO WAY OUT", new Vector2(0, 229), new Vector2(1100, 52), 36, TextAlignmentOptions.Center);
            CreditsLabel(root.transform, font, "Tagline", "SURVIVE, ESCAPE, OR BE HUNTED", new Vector2(0, 183), new Vector2(1100, 32), 16,
                TextAlignmentOptions.Center, true);

            var team = Child("TeamContent", root.transform);
            Stretch(team.GetComponent<RectTransform>());
            CreditsLabel(team.transform, font, "TeamHeading", "DEVELOPMENT TEAM", new Vector2(-310, 94), new Vector2(620, 32), 16, muted: true);
            string[] names = { "Alexandria Nicole Carlos", "Ferdinand Fuentebella", "Manuel Brillantes", "Mickaela Rizza Hernandez", "Rencie Maeh Gervacio" };
            for (int i = 0; i < names.Length; i++)
                CreditsLabel(team.transform, font, "TeamMember" + (i + 1), names[i], new Vector2(-310, 39 - i * 49), new Vector2(620, 40), 24);
            AddRule("ColumnDivider", team.transform, new Vector2(55, -36), new Vector2(1.5f, 300));
            CreditsLabel(team.transform, font, "AcademicHeading", "ACADEMIC PROJECT", new Vector2(385, 94), new Vector2(450, 32), 16, muted: true);
            CreditsLabel(team.transform, font, "School", "STI College Baliuag", new Vector2(385, 39), new Vector2(450, 40), 24);
            CreditsLabel(team.transform, font, "Course", "Game Development Finals", new Vector2(385, -3), new Vector2(450, 36), 20);
            CreditsLabel(team.transform, font, "InstructorHeading", "COURSE INSTRUCTOR", new Vector2(385, -85), new Vector2(450, 32), 16, muted: true);
            CreditsLabel(team.transform, font, "InstructorName", "John Loyd Cruz", new Vector2(385, -133), new Vector2(450, 40), 24);
            CreditsLabel(team.transform, titleFont, "Thanks", "Thank you for playing.", new Vector2(0, -239), new Vector2(1200, 40), 24, TextAlignmentOptions.Center);

            var assets = Child("AssetContent", root.transform);
            Stretch(assets.GetComponent<RectTransform>());
            CreditsLabel(assets.transform, font, "AssetHeading", "ASSETS & AUDIO", new Vector2(0, 109), new Vector2(1200, 32), 16, TextAlignmentOptions.Center, true);
            CreditsLabel(assets.transform, font, "FontTitle", "TITLE FONT", new Vector2(-310, 46), new Vector2(620, 28), 14, muted: true);
            CreditsLabel(assets.transform, font, "FontCredit", "IM Fell English — Igino Marini\nSIL Open Font License 1.1", new Vector2(-310, -1), new Vector2(620, 70), 20);
            CreditsLabel(assets.transform, font, "BodyFontTitle", "UI FONT", new Vector2(-310, -84), new Vector2(620, 28), 14, muted: true);
            CreditsLabel(assets.transform, font, "BodyFontCredit", "Liberation Sans\nSIL Open Font License 1.1", new Vector2(-310, -132), new Vector2(620, 70), 20);
            CreditsLabel(assets.transform, font, "AudioTitle", "AMBIENCE & MUSIC", new Vector2(335, 46), new Vector2(530, 28), 14, muted: true);
            CreditsLabel(assets.transform, font, "AudioCredit", "Wolf howls — U.S. Fish and Wildlife Service\nMenu theme — generated for this project", new Vector2(335, -1), new Vector2(530, 70), 18);
            CreditsLabel(assets.transform, font, "CharacterTitle", "CHARACTER FOUNDATION", new Vector2(335, -84), new Vector2(530, 28), 14, muted: true);
            CreditsLabel(assets.transform, font, "CharacterCredit", "MakeHuman hm08 base — CC0\nData Collection AB · Joel Palmius\nJonas Hauquier", new Vector2(335, -141), new Vector2(530, 90), 18);
            CreditsLabel(assets.transform, font, "ProjectAssets", "Environment, props and procedural animation created for this project.", new Vector2(0, -239), new Vector2(1200, 36), 17, TextAlignmentOptions.Center, true);
            assets.SetActive(false);

            AddRule("FooterRule", root.transform, new Vector2(0, -280), new Vector2(1260, 1.5f));
            var assetsButton = SettingsButton(root.transform, font, "ASSETS & AUDIO", new Vector2(-440, -326), new Vector2(350, 56));
            assetsButton.name = "AssetsButton";
            var back = SettingsButton(root.transform, font, "BACK", new Vector2(440, -326), new Vector2(350, 56));
            back.name = "BackButton";
            root.SetActive(false);
            return root;
        }

        static TMP_Text CreditsLabel(Transform parent, TMP_FontAsset font, string name, string text, Vector2 position,
            Vector2 size, float fontSize, TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool muted = false)
        {
            var label = MakeText(name, parent, font, text, fontSize,
                muted ? new Color32(151, 171, 182, 255) : new Color32(232, 225, 211, 255),
                FontStyles.Normal, alignment);
            Center(label.rectTransform, position, size);
            label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        static GameObject PanelRoot(string name, Transform parent, TMP_FontAsset font, string heading, string eyebrow)
        {
            return PanelRoot(name, parent, font, heading, eyebrow, new Vector2(690, 690));
        }

        static GameObject PanelRoot(string name, Transform parent, TMP_FontAsset font, string heading, string eyebrow,
            Vector2 cardSize)
        {
            bool standardPanelSize = cardSize == new Vector2(690, 690);
            var root = Child(name, parent);
            Stretch(root.GetComponent<RectTransform>());
            var overlay = MakeRawImage("Backdrop", root.transform, Texture2D.whiteTexture, new Color(0.015f, 0.025f, 0.04f, 0.78f));
            Stretch(overlay.rectTransform);
            var cardObject = Child("Card", root.transform);
            var cardRect = cardObject.GetComponent<RectTransform>();
            Center(cardRect, Vector2.zero, cardSize);
            var card = cardObject.AddComponent<RawImage>();
            card.texture = Texture2D.whiteTexture;
            card.color = new Color32(12, 22, 31, 242);
            var accentObject = Child("CardAccent", cardObject.transform);
            var accentRect = accentObject.GetComponent<RectTransform>();
            TopLeft(accentRect, Vector2.zero, new Vector2(4, cardSize.y));
            var accent = accentObject.AddComponent<RawImage>();
            accent.texture = Texture2D.whiteTexture;
            accent.color = new Color32(190, 66, 54, 255);
            var eyebrowText = MakeText("Eyebrow", cardObject.transform, font, eyebrow, 13,
                new Color32(151, 171, 182, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(eyebrowText.rectTransform, new Vector2(0, standardPanelSize ? 288 : cardSize.y * 0.5f - 47),
                new Vector2(standardPanelSize ? 580 : cardSize.x - 120, 24));
            eyebrowText.characterSpacing = 2.8f;
            var headingText = MakeText("Heading", cardObject.transform, font, heading, 37,
                new Color32(232, 231, 220, 255), FontStyles.Bold, TextAlignmentOptions.Center);
            Center(headingText.rectTransform, new Vector2(0, standardPanelSize ? 236 : cardSize.y * 0.5f - 96),
                new Vector2(standardPanelSize ? 580 : cardSize.x - 120, 58));
            var lineObject = Child("HeadingRule", cardObject.transform);
            var lineRect = lineObject.GetComponent<RectTransform>();
            Center(lineRect, new Vector2(0, standardPanelSize ? 198 : cardSize.y * 0.5f - 136),
                new Vector2(standardPanelSize ? 470 : cardSize.x - 160, 1));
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
