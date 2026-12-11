using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowHalls
{
    // The opening story, shown on black before a new Level 1 run (text from the team's Storyline document).
    public sealed class StoryIntroScreen : MonoBehaviour
    {
        static readonly (string english, string tagalog)[] Pages =
        {
            ("STI College.\nAn ordinary school day.",
             "STI College.\nIsang ordinaryong araw sa eskuwela."),
            ("Then a mysterious outbreak spread through the campus.\nSome people turned into cannibals.",
             "Hanggang sa kumalat ang isang misteryosong outbreak sa campus.\nAng ilan ay naging mga kanibal."),
            ("You wake up inside a classroom.\nYou remember nothing.\nIt is quiet. Almost no one is around.",
             "Nagising ka sa loob ng isang silid-aralan.\nWala kang maalala.\nTahimik. Halos walang tao sa paligid."),
            ("Find supplies and keys. Hide when they come near.\nChoose carefully, and get out of STI alive.",
             "Maghanap ng gamit at mga susi. Magtago kapag may papalapit.\nMagdesisyon nang maingat, at makalabas nang buhay sa STI."),
        };

        Action finished;
        TextMeshProUGUI story, hint;
        CanvasGroup content;
        int page, openedFrame;
        float shownAt;
        bool done;

        public int PageCount => Pages.Length;
        public int Page => page;

        public static StoryIntroScreen Show(Action finished)
        {
            var screen = new GameObject("StoryIntroScreen").AddComponent<StoryIntroScreen>();
            screen.finished = finished;
            screen.openedFrame = Time.frameCount;
            screen.Build();
            return screen;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            gameObject.AddComponent<GraphicRaycaster>();

            var black = HudKit.Box("Black", transform, Color.black);
            // Blocks clicks on the menu underneath.
            black.raycastTarget = true;
            HudKit.Stretch(black.rectTransform);

            var root = HudKit.Node("Content", transform);
            HudKit.Stretch(root);
            content = root.gameObject.AddComponent<CanvasGroup>();

            story = HudKit.Title(root, string.Empty, 34, HudKit.Paper);
            story.alignment = TextAlignmentOptions.Center;
            story.lineSpacing = 24;
            HudKit.Place(story.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(1100, 300));

            hint = HudKit.Label(root, string.Empty, 16, HudKit.Muted);
            hint.alignment = TextAlignmentOptions.Center;
            HudKit.Place(hint.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 40), new Vector2(900, 30));

            // So Enter or Space cannot press the menu button hidden behind the story.
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Present();
        }

        void Present()
        {
            story.text = HudKit.T(Pages[page].english, Pages[page].tagalog);
            hint.text = (page + 1) + " / " + Pages.Length + "     " +
                HudKit.T("ENTER or click: continue     ESC: skip", "ENTER o click: magpatuloy     ESC: laktawan");
            content.alpha = 0f;
            shownAt = Time.unscaledTime;
        }

        void Update()
        {
            if (done) return;
            content.alpha = Mathf.Clamp01((Time.unscaledTime - shownAt) / .8f);
            // The press that opened this screen must not also turn the first page.
            if (Time.frameCount == openedFrame) return;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) Finish();
            else if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame ||
                     keys.spaceKey.wasPressedThisFrame) || mouse != null && mouse.leftButton.wasPressedThisFrame)
                Next();
        }

        public void Next()
        {
            if (done) return;
            if (page + 1 >= Pages.Length) { Finish(); return; }
            page++;
            Present();
        }

        // Stays black until the level replaces the menu.
        public void Finish()
        {
            if (done) return;
            done = true;
            content.alpha = 0f;
            finished?.Invoke();
        }
    }
}
