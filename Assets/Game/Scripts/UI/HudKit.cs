using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HollowHalls
{
    // Shared colours and small builders for the in-game HUD and pause menu (1280x720 reference).
    static class HudKit
    {
        // Option A "Case File": the main menu's cream serif, deep navy and dark red.
        public static readonly Color Panel = new Color32(8, 10, 13, 214);
        public static readonly Color Card = new Color32(7, 17, 26, 250);
        public static readonly Color Dim = new Color32(5, 7, 10, 232);
        public static readonly Color Text = new Color32(236, 230, 214, 255);
        public static readonly Color Muted = new Color32(169, 178, 186, 255);
        public static readonly Color Accent = new Color32(226, 135, 127, 255);
        public static readonly Color Selected = new Color32(110, 31, 28, 255);
        public static readonly Color Marked = new Color32(110, 31, 28, 110);
        public static readonly Color Button = new Color32(24, 39, 50, 255);
        public static readonly Color Hover = new Color32(54, 75, 88, 255);
        public static readonly Color Line = new Color32(56, 77, 91, 255);
        public static readonly Color Border = new Color32(92, 102, 112, 255);
        public static readonly Color Paper = new Color32(228, 220, 198, 255);
        public static readonly Color Ink = new Color32(37, 32, 26, 255);
        public static readonly Color InkRed = new Color32(138, 42, 36, 255);
        public static readonly Color Health = new Color32(184, 67, 60, 255);
        public static readonly Color Light = new Color32(217, 207, 168, 255);

        static UiTheme theme;

        // The serif used by the main menu title.
        public static TMP_FontAsset TitleFont
        {
            get
            {
                if (theme == null) theme = Resources.Load<UiTheme>("UiTheme");
                return theme != null ? theme.titleFont : null;
            }
        }

        public static TextMeshProUGUI Title(Transform parent, string value, float size, Color color)
        {
            var label = Label(parent, value, size, color);
            if (TitleFont != null) label.font = TitleFont;
            return label;
        }

        // A thin outline drawn as four edges around a rectangle.
        public static void Outline(Transform target, Color color, float width)
        {
            for (int side = 0; side < 4; side++)
            {
                var edge = Box("Edge", target, color);
                edge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var rect = edge.rectTransform;
                bool horizontal = side < 2;
                bool far = side % 2 == 1;
                rect.anchorMin = horizontal ? new Vector2(0, far ? 1 : 0) : new Vector2(far ? 1 : 0, 0);
                rect.anchorMax = horizontal ? new Vector2(1, far ? 1 : 0) : new Vector2(far ? 1 : 0, 1);
                rect.pivot = horizontal ? new Vector2(.5f, far ? 1 : 0) : new Vector2(far ? 1 : 0, .5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = horizontal ? new Vector2(0, width) : new Vector2(width, 0);
            }
        }

        // Same preference as the main menu: 0 = English, 1 = Tagalog.
        public static string T(string english, string tagalog) =>
            PlayerPrefs.GetInt("HollowHalls.Language", 0) == 1 ? tagalog : english;

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image Box(string name, Transform parent, Color color)
        {
            var image = Node(name, parent).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static TextMeshProUGUI Label(Transform parent, string value, float size, Color color, bool bold = false)
        {
            var label = Node("Label", parent).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.text = value;
            label.fontSize = size;
            label.color = color;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
            return label;
        }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        public static VerticalLayoutGroup Column(Component target, int left, int right, int top, int bottom, float spacing)
        {
            var group = target.gameObject.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(left, right, top, bottom);
            group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandHeight = false;
            return group;
        }

        public static HorizontalLayoutGroup Row(Component target, float spacing)
        {
            var group = target.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            group.childAlignment = TextAnchor.MiddleLeft;
            return group;
        }

        public static LayoutElement Size(Component target, float width = -1, float height = -1, float flexibleWidth = -1)
        {
            var element = target.GetComponent<LayoutElement>();
            if (element == null) element = target.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = element.minWidth = width;
            element.preferredHeight = element.minHeight = height;
            element.flexibleWidth = flexibleWidth;
            return element;
        }

        public static void FitHeight(Component target) =>
            target.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        public static void Fit(Component target)
        {
            var fitter = target.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
        }
    }
}
