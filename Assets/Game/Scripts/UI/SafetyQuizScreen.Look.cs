using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HollowHalls
{
    // How the quiz looks, sounds and moves. Every shape and sound is made here, so nothing is downloaded.
    public sealed partial class SafetyQuizScreen
    {
        static readonly Color Green = new Color32(92, 190, 132, 255);
        static readonly Color RightFill = new Color32(30, 98, 62, 255);
        static readonly Color WrongFill = new Color32(122, 40, 36, 255);
        static readonly Color Gold = new Color32(242, 196, 84, 255);
        static readonly Color Faint = new Color32(255, 255, 255, 26);

        RectTransform page;
        AudioSource speaker;

        // Things that slide in, in turn.
        readonly List<(RectTransform rect, CanvasGroup group, Vector2 home, float delay)> entering = new List<(RectTransform, CanvasGroup, Vector2, float)>();
        RectTransform shake, pulse;
        Vector2 shakeHome;
        TextMeshProUGUI counting;
        readonly List<(RectTransform star, float at)> popping = new List<(RectTransform, float)>();

        void BuildCanvas()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            gameObject.AddComponent<GraphicRaycaster>();
            LevelCompleteScreen.EnsureUiInput();
            speaker = gameObject.AddComponent<AudioSource>();
            speaker.ignoreListenerPause = true;

            var shade = HudKit.Box("Shade", transform, new Color(.018f, .028f, .035f, .97f));
            HudKit.Stretch(shade.rectTransform);
            var dark = HudKit.Node("Vignette", transform).gameObject.AddComponent<RawImage>();
            dark.texture = Vignette();
            dark.raycastTarget = false;
            HudKit.Stretch(dark.rectTransform);
            page = HudKit.Node("Page", transform);
            HudKit.Stretch(page);
        }

        void Draw()
        {
            StopAllCoroutines();
            HudKit.Clear(page);
            entering.Clear();
            popping.Clear();
            shake = pulse = null;
            counting = null;
            shown = Time.unscaledTime;

            var head = Text(page, HudKit.T("SAFETY QUIZ", "PAGSUSULIT SA KALIGTASAN") + "   •   LEVEL " + level, 16, Green, new Vector2(0, 322), new Vector2(900, 24), false, true);
            head.characterSpacing = 9;
            Text(page, Lesson.Title.Shown, 40, HudKit.Paper, new Vector2(0, 283), new Vector2(1000, 54), true);

            if (reading) DrawLesson();
            else if (finished) DrawScore();
            else DrawQuestion();
            Animate();
        }

        // ---------------- the three pages ----------------

        void DrawLesson()
        {
            Text(page, HudKit.T("You walked past the green leaflet. Read it first.", "Nalampasan mo ang berdeng polyeto. Basahin muna ito."),
                18, HudKit.Muted, new Vector2(0, 232), new Vector2(900, 26), false);
            var sheet = Paper("Lesson", new Vector2(0, 0), new Vector2(720, 410));
            var words = Text(sheet, Lesson.Text.Shown, 24, HudKit.Ink, Vector2.zero, new Vector2(640, 340), false);
            words.alignment = TextAlignmentOptions.MidlineLeft;
            words.textWrappingMode = TextWrappingModes.Normal;
            words.lineSpacing = 22;
            words.enableAutoSizing = true;
            words.fontSizeMin = 16;
            words.fontSizeMax = 24;
            Enter(sheet, .05f);
            Press("Next", HudKit.T("START QUIZ  [ENTER]", "SIMULAN  [ENTER]"), new Vector2(0, -254), new Vector2(320, 56), HudKit.Selected, StartQuestions);
            SkipButton();
        }

        void DrawQuestion()
        {
            Progress(new Vector2(0, 232), 22, 46);

            var card = Paper("Question", new Vector2(0, 162), new Vector2(820, 96));
            var tag = Text(card, HudKit.T("QUESTION " + (question + 1) + " OF " + Total, "TANONG " + (question + 1) + " SA " + Total),
                12, HudKit.InkRed, new Vector2(0, 32), new Vector2(760, 18), false, true);
            tag.characterSpacing = 8;
            var ask = Text(card, Asked.Ask.Shown, 24, HudKit.Ink, new Vector2(0, -9), new Vector2(770, 60), false, true);
            ask.textWrappingMode = TextWrappingModes.Normal;
            ask.enableAutoSizing = true;
            ask.fontSizeMin = 16;
            ask.fontSizeMax = 24;
            // A question too long for one line breaks into two even ones, not one word left over.
            float wide = ask.GetPreferredValues(Asked.Ask.Shown).x;
            if (wide > 770f) ask.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(wide * .56f, 460f, 770f), 60f);
            Enter(card, 0f);

            for (int i = 0; i < 4; i++) Choice(i);

            if (!Answered)
            {
                Text(page, HudKit.T("Press 1, 2, 3 or 4, or click your answer.", "Pindutin ang 1, 2, 3 o 4, o i-click ang sagot."),
                    15, HudKit.Muted, new Vector2(0, -184), new Vector2(900, 22), false);
                SkipButton();
                return;
            }

            bool right = marks[question] == 1;
            var panel = HudKit.Box("Why", page, new Color32(12, 24, 31, 255));
            HudKit.Place(panel.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -194), new Vector2(820, 82));
            var bar = HudKit.Box("Bar", panel.transform, right ? Green : HudKit.Accent);
            HudKit.Place(bar.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(6, 82));
            var verdict = right ? HudKit.T("Correct!", "Tama!") + (lastReward > 0 ? "   +" + lastReward + HudKit.T(" coins", " barya") : "")
                : HudKit.T("Not quite.", "Hindi iyan.");
            var line = Text(panel.transform, verdict, 21, right ? Green : HudKit.Accent, new Vector2(8, 20), new Vector2(770, 28), false, true);
            line.alignment = TextAlignmentOptions.MidlineLeft;
            var why = Text(panel.transform, Asked.Why.Shown, 17, HudKit.Paper, new Vector2(8, -16), new Vector2(770, 40), false);
            why.alignment = TextAlignmentOptions.MidlineLeft;
            why.textWrappingMode = TextWrappingModes.Normal;
            why.enableAutoSizing = true;
            why.fontSizeMin = 13;
            why.fontSizeMax = 17;
            Enter(panel.rectTransform, .05f);

            pulse = Press("Next", question == Total - 1 ? HudKit.T("SEE SCORE  [ENTER]", "TINGNAN ANG ISKOR  [ENTER]") : HudKit.T("NEXT  [ENTER]", "SUSUNOD  [ENTER]"),
                new Vector2(0, -270), new Vector2(300, 48), HudKit.Selected, Next);
            SkipButton();
        }

        void Choice(int place)
        {
            int choice = order[question][place];
            bool isRight = choice == Asked.Right, isPicked = picked == place;
            var fill = !Answered ? HudKit.Button : isRight ? RightFill : isPicked ? WrongFill : new Color32(14, 23, 30, 255);
            var at = new Vector2(0, 76 - place * 60);
            var box = HudKit.Box("Choice " + (place + 1), page, fill);
            HudKit.Place(box.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, new Vector2(820, 52));
            HudKit.Outline(box.transform, Answered && isRight ? Green : Answered && isPicked ? HudKit.Accent : HudKit.Line, Answered && (isRight || isPicked) ? 2 : 1);

            var badge = Shape(box.transform, Disc(), Answered && isRight ? Green : Answered && isPicked ? HudKit.Accent : HudKit.Paper,
                new Vector2(-379, 0), 34);
            Text(badge, (place + 1).ToString(), 18, HudKit.Ink, Vector2.zero, new Vector2(34, 34), false, true);
            var words = Text(box.transform, Lesson.Questions[question].Choices[choice].Shown, 19,
                Answered && !isRight && !isPicked ? HudKit.Muted : HudKit.Text, new Vector2(4, 0), new Vector2(690, 46), false, true);
            words.alignment = TextAlignmentOptions.MidlineLeft;
            words.textWrappingMode = TextWrappingModes.Normal;
            words.enableAutoSizing = true;
            words.fontSizeMin = 13;
            words.fontSizeMax = 19;

            if (Answered && isRight) Tick(box.transform, new Vector2(376, 0));
            else if (Answered && isPicked) Cross(box.transform, new Vector2(376, 0));

            if (!Answered)
            {
                Clickable(box, () => Answer(place));
                Enter(box.rectTransform, .07f + place * .06f);
            }
            else if (isPicked && !isRight) { shake = box.rectTransform; shakeHome = at; }
        }

        void DrawScore()
        {
            string title = score == Total ? HudKit.T("PERFECT!", "PERPEKTO!") : score == Total - 1 ? HudKit.T("WELL DONE!", "MAGALING!")
                : score > 0 ? HudKit.T("GOOD TRY", "MAHUSAY NA SUBOK") : HudKit.T("READ THE LESSON AGAIN", "BASAHIN ULIT ANG ARALIN");
            var cheer = Text(page, title, 30, score >= Total - 1 ? Gold : HudKit.Text, new Vector2(0, 204), new Vector2(900, 40), false, true);
            cheer.characterSpacing = 8;

            // One star for each right answer, in the shape of Ferdie's mark, lighting one by one.
            for (int i = 0; i < Total; i++)
            {
                var at = new Vector2((i - 1) * 150, i == 1 ? 98 : 80);
                float size = i == 1 ? 138 : 112;
                Shape(page, Star(), Faint, at, size);
                if (i >= score) continue;
                int nth = i;
                var lit = Shape(page, Star(), Gold, at, size);
                lit.localScale = Vector3.zero;
                popping.Add((lit, .35f + i * .38f));
                StartCoroutine(After(.35f + nth * .38f, () => Play(Bell, 0f, 1f + nth * .12f)));
            }
            Text(page, HudKit.T(score + " of " + Total + " correct", score + " sa " + Total + " ang tama"), 22, HudKit.Text, new Vector2(0, -6), new Vector2(900, 30), false, true);

            var wallet = HudKit.Box("Wallet", page, new Color32(12, 24, 31, 255));
            HudKit.Place(wallet.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -78), new Vector2(560, 84));
            HudKit.Outline(wallet.transform, new Color(Gold.r, Gold.g, Gold.b, .6f), 1);
            CoinMark(wallet.transform, new Vector2(-228, 0), 46);
            counting = Text(wallet.transform, string.Empty, 26, Gold, new Vector2(34, 14), new Vector2(440, 34), false, true);
            counting.alignment = TextAlignmentOptions.MidlineLeft;
            var note = Text(wallet.transform, earned > 0 ? HudKit.T("+" + earned + " from this quiz", "+" + earned + " mula sa pagsusulit na ito")
                : score > 0 ? HudKit.T("You already earned these coins before.", "Nakuha mo na ang mga baryang ito dati.")
                : HudKit.T("No coins this time.", "Walang barya ngayon."), 16, HudKit.Muted, new Vector2(34, -18), new Vector2(440, 24), false);
            note.alignment = TextAlignmentOptions.MidlineLeft;
            Enter(wallet.rectTransform, .2f);

            Text(page, HudKit.T("The lesson is in your journal: press J, then Tab.", "Nasa journal mo ang aralin: pindutin ang J, saka Tab."),
                15, HudKit.Muted, new Vector2(0, -160), new Vector2(900, 22), false);
            pulse = Press("Next", HudKit.T("CONTINUE  [ENTER]", "MAGPATULOY  [ENTER]"), new Vector2(0, -234), new Vector2(320, 56), HudKit.Selected, Next);
        }

        // Three small stars across the top: gold for right, red for wrong.
        void Progress(Vector2 at, float size, float gap)
        {
            for (int i = 0; i < Total; i++)
            {
                var colour = marks[i] == 1 ? Gold : marks[i] == 2 ? HudKit.Accent : i == question ? HudKit.Paper : (Color)Faint;
                var star = Shape(page, Star(), colour, at + new Vector2((i - 1) * gap, 0), i == question ? size * 1.3f : size);
                if (i == question && marks[i] == 0) popping.Add((star, 0f));
            }
        }

        // ---------------- movement and sound ----------------

        void Enter(RectTransform rect, float delay)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            entering.Add((rect, group, rect.anchoredPosition, delay));
        }

        void Animate()
        {
            float age = Time.unscaledTime - shown;
            foreach (var (rect, group, home, delay) in entering)
            {
                if (rect == null) continue;
                float t = Mathf.Clamp01((age - delay) / .28f), ease = 1f - Mathf.Pow(1f - t, 3f);
                group.alpha = ease;
                rect.anchoredPosition = home + new Vector2(0, (1f - ease) * -26f);
            }
            foreach (var (star, at) in popping)
            {
                if (star == null) continue;
                float t = Mathf.Clamp01((age - at) / .34f) - 1f;
                float pop = age < at ? 0f : 1f + 2.7f * t * t * t + 1.7f * t * t;
                star.localScale = Vector3.one * pop;
                star.localRotation = Quaternion.Euler(0, 0, (1f - Mathf.Clamp01(pop)) * 140f);
            }
            if (shake != null)
                shake.anchoredPosition = shakeHome + new Vector2(Mathf.Sin(age * 46f) * 11f * Mathf.Clamp01(1f - age / .45f), 0);
            if (pulse != null) pulse.localScale = Vector3.one * (1f + .025f * Mathf.Sin(Time.unscaledTime * 3.4f));
            if (counting != null)
            {
                // The total climbs from where it was before this quiz.
                float t = Mathf.Clamp01((age - 1.2f) / .8f);
                counting.text = HudKit.T("TOTAL COINS  ", "KABUUANG BARYA  ") + Mathf.RoundToInt(SafetyLessons.Coins - earned * (1f - t));
            }
        }

        IEnumerator After(float seconds, Action what)
        {
            yield return new WaitForSecondsRealtime(seconds);
            what();
        }

        void Play(Func<AudioClip> sound, float delay = 0f, float pitch = 1f)
        {
            if (delay > 0f) { StartCoroutine(After(delay, () => Play(sound, 0f, pitch))); return; }
            if (speaker == null) return;
            speaker.pitch = pitch;
            speaker.PlayOneShot(sound(), .55f);
        }

        static readonly Dictionary<string, AudioClip> sounds = new Dictionary<string, AudioClip>();

        static AudioClip Made(string name, float seconds, Func<float, float> wave)
        {
            if (sounds.TryGetValue(name, out var made) && made != null) return made;
            const int rate = 44100;
            var samples = new float[Mathf.CeilToInt(rate * seconds)];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                // A short rise and fall at the ends stops clicks.
                samples[i] = Mathf.Clamp(wave(t), -1f, 1f) * Mathf.Clamp01(t / .005f) * Mathf.Clamp01((seconds - t) / .03f);
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            sounds[name] = clip;
            return clip;
        }

        static float Tone(float t, float pitch, float start, float fall) =>
            t < start ? 0f : Mathf.Sin(2f * Mathf.PI * pitch * (t - start)) * Mathf.Exp(-(t - start) * fall);

        static AudioClip Chime() => Made("Quiz right", .7f, t => .34f * (Tone(t, 659.3f, 0f, 7f) + Tone(t, 880f, .1f, 6f) + Tone(t, 1318.5f, .2f, 6f)));
        static AudioClip Buzz() => Made("Quiz wrong", .38f, t => .2f * (Mathf.Sin(2f * Mathf.PI * 147f * t) + .5f * Mathf.Sin(2f * Mathf.PI * 156f * t) + .25f * Mathf.Sin(2f * Mathf.PI * 441f * t)) * Mathf.Exp(-t * 4f));
        static AudioClip Coin() => Made("Quiz coin", .5f, t => .22f * (Tone(t, 1975.5f, 0f, 18f) + Tone(t, 2637f, .07f, 9f)));
        static AudioClip Bell() => Made("Quiz star", .9f, t => .28f * (Tone(t, 1046.5f, 0f, 5f) + .4f * Tone(t, 2093f, 0f, 8f) + .2f * Tone(t, 3136f, 0f, 11f)));

        static AudioClip Swish()
        {
            var noise = new System.Random(7);
            float held = 0f;
            return Made("Quiz page", .22f, t =>
            {
                held = Mathf.Lerp(held, (float)noise.NextDouble() * 2f - 1f, .25f);
                return held * .22f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .22f));
            });
        }

        // ---------------- building blocks ----------------

        static TextMeshProUGUI Text(Transform parent, string value, float size, Color colour, Vector2 at, Vector2 area, bool title, bool bold = false)
        {
            var label = title ? HudKit.Title(parent, value, size, colour) : HudKit.Label(parent, value, size, colour, bold);
            label.alignment = TextAlignmentOptions.Center;
            HudKit.Place(label.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, area);
            return label;
        }

        // A sheet of the same paper as the journal.
        RectTransform Paper(string name, Vector2 at, Vector2 size)
        {
            var sheet = HudKit.Node(name, page).gameObject.AddComponent<RawImage>();
            sheet.texture = FirstPersonHands.PageTexture();
            sheet.raycastTarget = false;
            HudKit.Place(sheet.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, size);
            var shadow = sheet.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .6f);
            shadow.effectDistance = new Vector2(7, -8);
            return sheet.rectTransform;
        }

        static RectTransform Shape(Transform parent, Texture2D shape, Color colour, Vector2 at, float size)
        {
            var image = HudKit.Node(shape.name, parent).gameObject.AddComponent<RawImage>();
            image.texture = shape;
            image.color = colour;
            image.raycastTarget = false;
            HudKit.Place(image.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, new Vector2(size, size));
            return image.rectTransform;
        }

        // A gold coin with a darker rim and a star pressed into it. Also used by the main menu.
        public static void CoinMark(Transform parent, Vector2 at, float size)
        {
            Shape(parent, Disc(), new Color32(150, 108, 34, 255), at, size);
            Shape(parent, Disc(), Gold, at, size * .82f);
            Shape(parent, Star(), new Color32(150, 108, 34, 255), at, size * .56f);
        }

        static void Stroke(Transform parent, Vector2 at, float length, float angle, Color colour)
        {
            var line = HudKit.Box("Stroke", parent, colour);
            HudKit.Place(line.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, new Vector2(length, 5));
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        static void Tick(Transform parent, Vector2 at)
        {
            Stroke(parent, at + new Vector2(-8, -3), 13, -45, HudKit.Text);
            Stroke(parent, at + new Vector2(4, 1), 25, 48, HudKit.Text);
        }

        static void Cross(Transform parent, Vector2 at)
        {
            Stroke(parent, at, 23, 45, HudKit.Text);
            Stroke(parent, at, 23, -45, HudKit.Text);
        }

        static Texture2D disc, star, vignette;

        // White shapes with smooth edges, coloured where they are used.
        static Texture2D Mask(string name, Func<float, float, float> inside)
        {
            const int n = 128;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float sum = 0f;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                            sum += inside((x + (sx + .5f) / 3f) / n * 2f - 1f, (y + (sy + .5f) / 3f) / n * 2f - 1f);
                    pixels[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * sum / 9f));
                }
            texture.SetPixels32(pixels);
            texture.Apply(true);
            return texture;
        }

        static Texture2D Disc() => disc != null ? disc : disc = Mask("Disc", (x, y) => x * x + y * y <= .96f ? 1f : 0f);

        static Texture2D Star()
        {
            if (star != null) return star;
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float turn = i * Mathf.PI / 5f, length = i % 2 == 0 ? .98f : .43f;
                points[i] = new Vector2(Mathf.Sin(turn) * length, Mathf.Cos(turn) * length - .06f);
            }
            return star = Mask("Star", (x, y) =>
            {
                bool inside = false;
                for (int i = 0, j = 9; i < 10; j = i++)
                    if (points[i].y > y != points[j].y > y &&
                        x < (points[j].x - points[i].x) * (y - points[i].y) / (points[j].y - points[i].y) + points[i].x) inside = !inside;
                return inside ? 1f : 0f;
            });
        }

        static Texture2D Vignette()
        {
            if (vignette != null) return vignette;
            const int n = 64;
            vignette = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Quiz vignette", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x / (n - 1f) * 2f - 1f, dy = y / (n - 1f) * 2f - 1f;
                    vignette.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.Clamp01((dx * dx + dy * dy - .35f) * .55f)));
                }
            vignette.Apply();
            return vignette;
        }

        void SkipButton() =>
            Press("Skip", HudKit.T("SKIP QUIZ  [K]", "LAKTAWAN  [K]"), new Vector2(0, -326), new Vector2(220, 36), new Color32(14, 23, 30, 255), Skip);

        RectTransform Press(string id, string text, Vector2 at, Vector2 size, Color colour, Action action)
        {
            var box = HudKit.Box(id, page, colour);
            HudKit.Place(box.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), at, size);
            HudKit.Outline(box.transform, HudKit.Border, 1);
            var label = Text(box.transform, text, 17, HudKit.Text, Vector2.zero, size - new Vector2(24, 0), false, true);
            label.characterSpacing = 3;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12;
            label.fontSizeMax = size.y < 40 ? 14 : 17;
            Clickable(box, action);
            return box.rectTransform;
        }

        static void Clickable(Image box, Action action)
        {
            var button = box.gameObject.AddComponent<Button>();
            // HudKit boxes ignore the mouse unless asked.
            box.raycastTarget = true;
            button.targetGraphic = box;
            var colours = button.colors;
            colours.highlightedColor = new Color(1.55f, 1.55f, 1.55f, 1f);
            colours.selectedColor = Color.white;
            button.colors = colours;
            // No arrow-key or Enter focus: the keys are handled by the quiz itself.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                action();
            });
        }
    }
}
