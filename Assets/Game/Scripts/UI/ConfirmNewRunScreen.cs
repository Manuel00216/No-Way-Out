using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HollowHalls
{
    // Asks before a saved run is erased by starting that level again from the menu.
    public sealed class ConfirmNewRunScreen : MonoBehaviour
    {
        Action startOver;
        GameObject returnSelection;
        int openedFrame;

        public static ConfirmNewRunScreen Show(int level, Action startOver)
        {
            var screen = new GameObject("ConfirmNewRunScreen").AddComponent<ConfirmNewRunScreen>();
            screen.startOver = startOver;
            screen.openedFrame = Time.frameCount;
            screen.Build(level);
            return screen;
        }

        void Build(int level)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            gameObject.AddComponent<GraphicRaycaster>();
            LevelCompleteScreen.EnsureUiInput();

            var shade = HudKit.Box("Shade", transform, new Color(.02f, .015f, .02f, .9f));
            // Blocks clicks on the menu underneath.
            shade.raycastTarget = true;
            HudKit.Stretch(shade.rectTransform);

            var title = HudKit.Title(transform, HudKit.T("START OVER?", "MAGSIMULA ULIT?"), 52, HudKit.Paper);
            title.alignment = TMPro.TextAlignmentOptions.Center;
            HudKit.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 80), new Vector2(900, 70));
            var line = HudKit.Label(transform, HudKit.T("Your saved run on Level " + level + " will be erased.",
                "Mabubura ang naka-save mong laro sa Level " + level + "."), 20, HudKit.Accent);
            line.alignment = TMPro.TextAlignmentOptions.Center;
            HudKit.Place(line.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(900, 30));

            var keep = Choice("KEEP MY RUN", HudKit.T("KEEP MY RUN", "ITAGO ANG LARO"), -145, HudKit.Selected, Close);
            Choice("START OVER", HudKit.T("START OVER", "MAGSIMULA ULIT"), 145, HudKit.Card, () =>
            {
                var action = startOver;
                Close();
                action?.Invoke();
            });
            returnSelection = EventSystem.current.currentSelectedGameObject;
            EventSystem.current.SetSelectedGameObject(keep.gameObject);
        }

        Button Choice(string id, string text, float x, Color color, Action action)
        {
            var box = HudKit.Box(id, transform, color);
            HudKit.Place(box.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, -80), new Vector2(270, 56));
            HudKit.Outline(box.transform, HudKit.Border, 1);
            var label = HudKit.Label(box.transform, text, 17, HudKit.Text, true);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            HudKit.Stretch(label.rectTransform);
            var button = box.gameObject.AddComponent<Button>();
            box.raycastTarget = true;
            button.targetGraphic = box;
            // The Enter press that opened this screen must not also answer it.
            button.onClick.AddListener(() => { if (Time.frameCount != openedFrame) action(); });
            return button;
        }

        public void Close()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(returnSelection);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
