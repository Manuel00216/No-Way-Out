using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowHalls
{
    // The true ending. With all five of the nurse's pages found, the car film is followed by one last card:
    // the cure, and the promise to go back. Without all five pages it does nothing at all.
    public sealed class CureCard : MonoBehaviour
    {
        public static bool Open { get; private set; }

        const float SkipAfter = 3f, AutoAfter = 11f, FadeOut = 1.1f;
        static readonly Color Gold = new Color32(201, 164, 92, 255);

        Action then;
        float clock, leaving = -1f;   // the card's own time: it stops while the game is paused
        FirstPersonMotor player;
        CanvasGroup everything;
        TextMeshProUGUI pages, line, sub, hint;
        Image rule;

        public static void Show(Action then)
        {
            if (!StoryPages.All) { then?.Invoke(); return; }
            var card = new GameObject("Cure card").AddComponent<CureCard>();
            card.then = then;
            card.player = LevelOneGame.Instance != null ? LevelOneGame.Instance.Player : null;
            card.Build();
            Open = true;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 700;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            var black = HudKit.Box("Black", transform, Color.black);
            HudKit.Stretch(black.rectTransform);
            var root = HudKit.Node("Content", transform);
            HudKit.Stretch(root);
            everything = root.gameObject.AddComponent<CanvasGroup>();

            bool tagalog = HudKit.T("en", "tl") == "tl";
            pages = Text(root, HudKit.T("THE NURSE'S PAGES  ·  5 OF 5", "ANG MGA PAHINA NG NARS  ·  5 SA 5"), 17, Gold, 92, 28, false, true);
            pages.characterSpacing = 9;
            rule = HudKit.Box("Rule", root, Gold);
            HudKit.Place(rule.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 58), new Vector2(120, 2));
            line = Text(root, HudKit.T("WE'RE COMING BACK FOR THEM.", "BABALIKAN NAMIN SILA."), tagalog ? 52 : 56, HudKit.Paper, 0, 110, true, false);
            line.characterSpacing = 4;
            sub = Text(root, HudKit.T("The tubes in the clinic's cold box can become a cure.",
                "Ang mga tubo sa cold box ng klinika ay maaaring maging lunas."), 20, HudKit.Muted, -70, 36, false, false);
            hint = Text(root, HudKit.T("SPACE: continue", "SPACE: magpatuloy"), 14, HudKit.Muted, -290, 24, false, false);
            pages.alpha = line.alpha = sub.alpha = hint.alpha = 0f;
            rule.color = new Color(Gold.r, Gold.g, Gold.b, 0f);
        }

        static TextMeshProUGUI Text(Transform parent, string text, float size, Color colour, float y, float height, bool title, bool bold)
        {
            var label = title ? HudKit.Title(parent, text, size, colour) : HudKit.Label(parent, text, size, colour, bold);
            label.alignment = TextAlignmentOptions.Center;
            HudKit.Place(label.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(1180, height));
            return label;
        }

        static float Ramp(float age, float start, float length) => Mathf.Clamp01((age - start) / length);

        void Update()
        {
            // Esc pauses the game, so the card waits while the pause menu is open and Esc is not one of its keys.
            bool held = player != null && player.Paused;
            if (!held) clock += Time.unscaledDeltaTime;
            float age = clock;
            pages.alpha = Ramp(age, .7f, .9f);
            rule.color = new Color(Gold.r, Gold.g, Gold.b, Ramp(age, 1.5f, .8f));
            float rise = Ramp(age, 2f, 1.1f);
            line.alpha = rise;
            line.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, 1f - Mathf.Pow(1f - rise, 3f));
            sub.alpha = Ramp(age, 4.4f, 1.2f);
            hint.alpha = .6f * Ramp(age, SkipAfter, .6f);

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            bool pressed = !held && (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame) ||
                mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (leaving < 0f && (pressed && age > SkipAfter || age > AutoAfter)) leaving = clock;
            if (leaving < 0f) return;
            float gone = Mathf.Clamp01((clock - leaving) / FadeOut);
            everything.alpha = 1f - gone;
            if (gone >= 1f) Close();
        }

        void Close()
        {
            Open = false;
            var next = then;
            then = null;
            Destroy(gameObject);
            next?.Invoke();
        }

        void OnDestroy() => Open = false;
    }
}
