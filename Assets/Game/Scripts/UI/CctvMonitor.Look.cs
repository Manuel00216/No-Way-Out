using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HollowHalls
{
    // How the monitor looks: a dark security station with a header, four live tiles, a camera list on the left,
    // a motion log on the right and key hints along the bottom. All text is English and Tagalog.
    public sealed partial class CctvMonitor
    {
        static readonly Color Backdrop = new Color32(3, 6, 7, 255);
        static readonly Color Panel = new Color32(9, 15, 17, 255);
        static readonly Color Phosphor = new Color32(124, 226, 170, 255);
        static readonly Color Alarm = new Color32(226, 62, 50, 255);
        static readonly Color Quiet = new Color32(112, 136, 134, 255);
        static readonly Color Rim = new Color32(36, 58, 60, 255);

        const float GridX = 112f, GridY = 62f, TileW = 525f, TileH = 295f, Gap = 6f;
        const float ZoomX = 112f, ZoomY = 58f, ZoomW = 1056f, ZoomH = 594f;

        sealed class Box
        {
            public RectTransform root;
            public TextMeshProUGUI label;
        }

        sealed class Tile
        {
            public RectTransform rect;
            public CanvasGroup group;
            public RawImage image;
            public Material material;
            public Image strip, recDot;
            public TextMeshProUGUI label, stamp, motion, none, rec;
            public Image[] frame;
            public readonly List<Box> boxes = new List<Box>();
            public Vector4 now, goal;

            public Box BoxAt(int index, CctvMonitor owner)
            {
                while (boxes.Count <= index) boxes.Add(owner.NewBox(rect));
                return boxes[index];
            }
        }

        sealed class Chip
        {
            public RectTransform rect;
            public Image back;
            public TextMeshProUGUI text;
        }

        sealed class Button
        {
            public RectTransform rect;
            public Image back;
            public Color normal;
            public TextMeshProUGUI text;
        }

        Canvas canvas;
        Shader feedShader;
        Tile[] tiles;
        readonly List<Chip> chips = new List<Chip>();
        Button closeButton, prevButton, nextButton;
        Image bootCover, warnBack, toastBack;
        TextMeshProUGUI bootText, title, sub, pageText, clockText, hint, warnText, logHead, logText, toastText;
        Image[] alertEdges;
        readonly List<string> log = new List<string>();
        float toastUntil, nextText;
        bool wasNear;

        // ---------------- building ----------------

        static void At(RectTransform rect, float x, float y, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
        }

        static TextMeshProUGUI Words(Transform parent, string text, float size, Color colour, TextAlignmentOptions align, bool bold = false, float spacing = 0f)
        {
            var label = HudKit.Label(parent, text, size, colour, bold);
            label.alignment = align;
            label.characterSpacing = spacing;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        static Image Fill(Transform parent, Color colour, float x, float y, float w, float h)
        {
            var image = HudKit.Box("Panel", parent, colour);
            At(image.rectTransform, x, y, w, h);
            return image;
        }

        Button MakeButton(Transform parent, float x, float y, float w, float h, Color colour, float size)
        {
            var button = new Button { normal = colour };
            button.back = Fill(parent, colour, x, y, w, h);
            button.rect = button.back.rectTransform;
            button.text = Words(button.rect, "", size, HudKit.Text, TextAlignmentOptions.Center, true, 2f);
            HudKit.Stretch(button.text.rectTransform);
            return button;
        }

        void BuildInterface()
        {
            if (canvas != null) return;
            feedShader = Resources.Load<Shader>("Cctv/CctvFeed");
            if (feedShader == null) Debug.LogWarning("[CCTV] The feed shader is missing; pictures will be plain.");

            var holder = new GameObject("CCTV monitor screen");
            holder.transform.SetParent(transform, false);
            canvas = holder.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            var scaler = holder.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var wall = HudKit.Box("Backdrop", holder.transform, Backdrop);
            HudKit.Stretch(wall.rectTransform);
            var frame = HudKit.Node("Station", holder.transform);
            HudKit.Place(frame, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1280, 720));

            Fill(frame, Panel, 0, 0, 1280, 50);
            Fill(frame, Rim, 0, 50, 1280, 1);
            Fill(frame, Panel, 0, 660, 1280, 60);
            Fill(frame, Rim, 0, 660, 1280, 1);
            Fill(frame, Panel, 8, 56, 98, 598);
            Fill(frame, Panel, 1174, 56, 98, 598);

            title = Words(frame, "", 18, Phosphor, TextAlignmentOptions.MidlineLeft, true, 4f);
            At(title.rectTransform, 18, 0, 300, 50);
            sub = Words(frame, "", 12, Quiet, TextAlignmentOptions.MidlineLeft, false, 1f);
            At(sub.rectTransform, 296, 0, 220, 50);
            prevButton = MakeButton(frame, 548, 12, 72, 26, new Color32(20, 36, 38, 255), 13);
            nextButton = MakeButton(frame, 722, 12, 72, 26, new Color32(20, 36, 38, 255), 13);
            pageText = Words(frame, "", 15, HudKit.Text, TextAlignmentOptions.Center, true, 2f);
            At(pageText.rectTransform, 620, 0, 102, 50);
            clockText = Words(frame, "", 15, Phosphor, TextAlignmentOptions.MidlineRight, true, 2f);
            At(clockText.rectTransform, 960, 0, 180, 50);
            closeButton = MakeButton(frame, 1156, 10, 112, 30, new Color32(94, 30, 26, 255), 13);

            hint = Words(frame, "", 13, Quiet, TextAlignmentOptions.Center, false, 1f);
            At(hint.rectTransform, 0, 694, 1280, 22);

            logHead = Words(frame, "", 10, Quiet, TextAlignmentOptions.TopLeft, true, 2f);
            At(logHead.rectTransform, 1184, 64, 86, 16);
            logText = Words(frame, "", 10, HudKit.Text, TextAlignmentOptions.TopLeft);
            logText.richText = true;
            At(logText.rectTransform, 1184, 86, 86, 560);

            for (int i = 0; i < feeds.Count; i++)
            {
                var chip = new Chip();
                chip.back = Fill(frame, Panel, 14, 62 + i * 31, 86, 26);
                chip.rect = chip.back.rectTransform;
                chip.text = Words(chip.rect, "", 12, HudKit.Text, TextAlignmentOptions.Center, true, 1f);
                HudKit.Stretch(chip.text.rectTransform);
                chips.Add(chip);
            }

            tiles = new Tile[4];
            for (int s = 0; s < 4; s++) tiles[s] = MakeTile(frame, s);

            warnBack = Fill(frame, new Color(Alarm.r, Alarm.g, Alarm.b, .9f), 340, 664, 600, 28);
            warnText = Words(warnBack.rectTransform, "", 15, Color.white, TextAlignmentOptions.Center, true, 2f);
            HudKit.Stretch(warnText.rectTransform);
            warnBack.gameObject.SetActive(false);

            toastBack = Fill(frame, new Color32(16, 58, 44, 245), 300, 626, 680, 26);
            toastText = Words(toastBack.rectTransform, "", 13, Phosphor, TextAlignmentOptions.Center, true, 2f);
            HudKit.Stretch(toastText.rectTransform);
            toastBack.gameObject.SetActive(false);

            // A red glow around the screen's edge when a cannibal is close.
            var glow = HudKit.Node("Alert glow", holder.transform);
            HudKit.Stretch(glow);
            HudKit.Outline(glow, new Color(Alarm.r, Alarm.g, Alarm.b, 0f), 14f);
            alertEdges = Enumerable.Range(0, glow.childCount).Select(i => glow.GetChild(i).GetComponent<Image>()).Where(i => i != null).ToArray();

            bootCover = HudKit.Box("Boot", holder.transform, Backdrop);
            HudKit.Stretch(bootCover.rectTransform);
            bootText = Words(bootCover.rectTransform, "", 18, Phosphor, TextAlignmentOptions.Center, true, 5f);
            HudKit.Stretch(bootText.rectTransform);
            holder.SetActive(false);
        }

        Tile MakeTile(Transform parent, int slot)
        {
            var tile = new Tile();
            tile.rect = HudKit.Node("Tile " + slot, parent);
            At(tile.rect, GridX, GridY, TileW, TileH);
            tile.group = tile.rect.gameObject.AddComponent<CanvasGroup>();
            tile.now = tile.goal = new Vector4(GridX, GridY, TileW, TileH);

            var black = HudKit.Box("Back", tile.rect, Color.black);
            HudKit.Stretch(black.rectTransform);
            var picture = HudKit.Node("Feed", tile.rect);
            HudKit.Stretch(picture);
            tile.image = picture.gameObject.AddComponent<RawImage>();
            tile.image.raycastTarget = false;
            if (feedShader != null)
            {
                tile.material = new Material(feedShader);
                tile.image.material = tile.material;
            }

            tile.strip = HudKit.Box("Label strip", tile.rect, new Color(0f, 0f, 0f, .55f));
            At(tile.strip.rectTransform, 8, 8, 300, 22);
            tile.label = Words(tile.strip.rectTransform, "", 13, Phosphor, TextAlignmentOptions.MidlineLeft, true, 1f);
            HudKit.Stretch(tile.label.rectTransform);
            tile.label.rectTransform.offsetMin = new Vector2(8, 0);
            tile.stamp = Words(tile.rect, "", 12, new Color(Phosphor.r, Phosphor.g, Phosphor.b, .9f), TextAlignmentOptions.BottomLeft, false, 1f);
            tile.stamp.rectTransform.anchorMin = tile.stamp.rectTransform.anchorMax = Vector2.zero;
            tile.stamp.rectTransform.pivot = Vector2.zero;
            tile.stamp.rectTransform.anchoredPosition = new Vector2(10, 8);
            tile.stamp.rectTransform.sizeDelta = new Vector2(280, 20);
            tile.recDot = HudKit.Box("Rec dot", tile.rect, Alarm);
            RightTop(tile.recDot.rectTransform, 62, 13, 9, 9);
            tile.rec = Words(tile.rect, "REC", 12, Alarm, TextAlignmentOptions.MidlineRight, true, 2f);
            RightTop(tile.rec.rectTransform, 10, 7, 48, 20);
            tile.motion = Words(tile.rect, "", 12, Quiet, TextAlignmentOptions.BottomRight, true, 1f);
            tile.motion.rectTransform.anchorMin = tile.motion.rectTransform.anchorMax = new Vector2(1f, 0f);
            tile.motion.rectTransform.pivot = new Vector2(1f, 0f);
            tile.motion.rectTransform.anchoredPosition = new Vector2(-10, 8);
            tile.motion.rectTransform.sizeDelta = new Vector2(300, 20);
            tile.none = Words(tile.rect, "", 22, Quiet, TextAlignmentOptions.Center, true, 6f);
            HudKit.Stretch(tile.none.rectTransform);

            int first = tile.rect.childCount;
            HudKit.Outline(tile.rect, Rim, 2f);
            tile.frame = Enumerable.Range(first, 4).Select(i => tile.rect.GetChild(i).GetComponent<Image>()).ToArray();
            return tile;
        }

        static void RightTop(RectTransform rect, float right, float top, float w, float h)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(w, h);
        }

        Box NewBox(RectTransform tile)
        {
            var box = new Box { root = HudKit.Node("Subject", tile) };
            box.root.offsetMin = box.root.offsetMax = Vector2.zero;
            var fill = HudKit.Box("Fill", box.root, new Color(Alarm.r, Alarm.g, Alarm.b, .1f));
            HudKit.Stretch(fill.rectTransform);
            HudKit.Outline(box.root, Alarm, 2f);
            box.label = Words(box.root, "", 11, Alarm, TextAlignmentOptions.BottomLeft, true, 1f);
            box.label.rectTransform.anchorMin = box.label.rectTransform.anchorMax = new Vector2(0f, 1f);
            box.label.rectTransform.pivot = new Vector2(0f, 0f);
            box.label.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            box.label.rectTransform.sizeDelta = new Vector2(240f, 16f);
            return box;
        }

        // The text that depends on the language, set each time the monitor opens.
        void OpenInterface()
        {
            title.text = HudKit.T("SECURITY CAMERAS", "MGA SECURITY CAMERA");
            sub.text = HudKit.T("LEVEL " + game.LevelNumber + "  -  " + feeds.Count + " ONLINE", "LEVEL " + game.LevelNumber + "  -  " + feeds.Count + " ANG GUMAGANA");
            prevButton.text.text = "<  Q";
            nextButton.text.text = "E  >";
            closeButton.text.text = HudKit.T("ESC  CLOSE", "ESC  ISARA");
            hint.text = HudKit.T("Q / E  PAGE          CLICK or 1-4  ENLARGE          BACKSPACE  GRID          ESC  CLOSE",
                "Q / E  PAHINA          I-CLICK o 1-4  PALAKIHIN          BACKSPACE  GRID          ESC  ISARA");
            logHead.text = HudKit.T("MOTION LOG", "TALA NG GALAW");
            bootText.text = HudKit.T("CONNECTING TO CAMERAS", "KUMOKONEKTA SA MGA CAMERA");
            log.Clear();
            logText.text = "";
            toastBack.gameObject.SetActive(false);
            toastUntil = 0f;
            wasNear = false;
            nextText = 0f;
            for (int i = 0; i < chips.Count; i++) chips[i].text.text = feeds[i].Short.Replace("CAM ", "");
            RefreshChips();
        }

        void RefreshChips()
        {
            for (int i = 0; i < chips.Count; i++) chips[i].text.text = feeds[i].Number.ToString("00");
        }

        // ---------------- every frame ----------------

        void AddLog(string cam)
        {
            log.Insert(0, "<color=#7CE2AA>" + System.DateTime.Now.ToString("HH:mm:ss") + "</color>\n" + cam + " " + HudKit.T("MOTION", "GALAW"));
            if (log.Count > 9) log.RemoveAt(log.Count - 1);
            logText.text = string.Join("\n\n", log);
        }

        void Toast(string message)
        {
            toastText.text = message;
            toastBack.gameObject.SetActive(true);
            toastUntil = clock + 4f;
            Play(CctvAudio.Click, .4f);
        }

        static bool Hit(RectTransform rect, Vector2 at) =>
            rect != null && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);

        void Click(Vector2 at)
        {
            if (Hit(closeButton.rect, at)) { Close(); return; }
            if (Hit(prevButton.rect, at)) { Step(-1); return; }
            if (Hit(nextButton.rect, at)) { Step(1); return; }
            for (int i = 0; i < chips.Count; i++) if (Hit(chips[i].rect, at)) { Zoom(i); return; }
            for (int s = 0; s < 4; s++)
            {
                if (!TileShown(s) || !Hit(tiles[s].rect, at)) continue;
                if (zoomed >= 0) Unzoom(); else Zoom(feedAt[s]);
                return;
            }
        }

        void Present(float dt)
        {
            float ease = 1f - Mathf.Exp(-16f * dt);
            var mouse = UnityEngine.InputSystem.Mouse.current;
            var pointer = mouse != null ? mouse.position.ReadValue() : new Vector2(-1f, -1f);
            float boot = 1f - Mathf.Clamp01((clock - .2f) / .6f);
            bootCover.gameObject.SetActive(boot > .01f);
            bootCover.color = new Color(Backdrop.r, Backdrop.g, Backdrop.b, boot);
            bootText.alpha = boot * (.55f + .45f * Mathf.Sin(clock * 16f));

            bool refreshText = clock >= nextText;
            if (refreshText) nextText = clock + .2f;
            string stamp = refreshText ? System.DateTime.Now.ToString("yyyy-MM-dd  HH:mm:ss") : null;

            for (int s = 0; s < 4; s++)
            {
                var tile = tiles[s];
                int f = feedAt[s];
                bool shown = f >= 0 ? TileShown(s) : zoomed < 0;
                if (zoomed >= 0 && f == zoomed) tile.goal = new Vector4(ZoomX, ZoomY, ZoomW, ZoomH);
                else tile.goal = new Vector4(GridX + (s % 2) * (TileW + Gap), GridY + (s / 2) * (TileH + Gap), TileW, TileH);
                tile.now = Vector4.Lerp(tile.now, tile.goal, ease);
                At(tile.rect, tile.now.x, tile.now.y, tile.now.z, tile.now.w);
                tile.group.alpha = Mathf.MoveTowards(tile.group.alpha, shown ? 1f : 0f, dt * 8f);
                tile.rect.gameObject.SetActive(shown || tile.group.alpha > .01f);
                burst[s] = Mathf.MoveTowards(burst[s], 0f, dt * 2.4f);

                bool live = f >= 0;
                tile.strip.gameObject.SetActive(live);
                tile.stamp.gameObject.SetActive(live);
                tile.recDot.gameObject.SetActive(live && Mathf.Repeat(clock, 1.6f) < 1f);
                tile.rec.gameObject.SetActive(live);
                tile.motion.gameObject.SetActive(live);
                tile.none.gameObject.SetActive(!live);
                if (!live)
                {
                    tile.image.texture = Texture2D.blackTexture;
                    tile.none.text = HudKit.T("NO SIGNAL", "WALANG SIGNAL");
                    SetMaterial(tile, .45f, 0f, s);
                    foreach (var box in tile.boxes) box.root.gameObject.SetActive(false);
                    continue;
                }

                tile.image.texture = f == zoomed ? (Texture)bigTexture : slotTextures[s];
                SetMaterial(tile, Mathf.Clamp01(burst[s] * .9f + boot), Dark ? .62f : 0f, s + f * 5);
                if (refreshText)
                {
                    tile.label.text = feeds[f].Label;
                    tile.stamp.text = stamp;
                    if (motionNow[f]) tile.motion.text = HudKit.T("MOTION NOW", "MAY GALAW NGAYON");
                    else if (lastMotion[f] >= 0f) tile.motion.text = HudKit.T("LAST MOTION  ", "HULING GALAW  ") + Mathf.RoundToInt(clock - lastMotion[f]) + " s";
                    else tile.motion.text = HudKit.T("NO MOTION", "WALANG GALAW");
                    tile.motion.color = motionNow[f] ? Alarm : Quiet;
                }
                bool hover = shown && Hit(tile.rect, pointer);
                foreach (var edge in tile.frame) edge.color = motionNow[f] ? Alarm : hover ? Phosphor : Rim;
                if (shown) Mark(s, f, tile);
            }

            for (int i = 0; i < chips.Count; i++)
            {
                bool onPage = i / 4 == page;
                var chip = chips[i];
                Color colour = i == zoomed ? new Color32(45, 92, 80, 255) : onPage ? new Color32(26, 52, 50, 255) : new Color32(14, 24, 26, 255);
                if (motionNow[i]) colour = Mathf.Repeat(clock, .5f) < .3f ? Alarm : new Color32(104, 28, 24, 255);
                chip.back.color = colour;
                chip.text.color = onPage || i == zoomed || motionNow[i] ? HudKit.Text : Quiet;
            }

            Hover(closeButton, pointer);
            Hover(prevButton, pointer);
            Hover(nextButton, pointer);
            if (refreshText)
            {
                pageText.text = zoomed >= 0 ? feeds[zoomed].Short : HudKit.T("PAGE ", "PAHINA ") + (page + 1) + " / " + PageCount;
                clockText.text = System.DateTime.Now.ToString("HH:mm:ss");
            }

            Warning();
            if (toastBack.gameObject.activeSelf)
            {
                toastText.alpha = Mathf.Clamp01((toastUntil - clock) / .5f);
                if (clock >= toastUntil) toastBack.gameObject.SetActive(false);
            }
        }

        void SetMaterial(Tile tile, float burstAmount, float dark, float seed)
        {
            if (tile.material == null) return;
            tile.material.SetFloat("_Burst", burstAmount);
            tile.material.SetFloat("_Dark", dark);
            tile.material.SetFloat("_Seed", seed * 3.1f);
        }

        static void Hover(Button button, Vector2 pointer) =>
            button.back.color = Hit(button.rect, pointer) ? Color.Lerp(button.normal, Color.white, .18f) : button.normal;

        void Warning()
        {
            Warn(out float metres, out var nearest);
            bool chasing = nearest != null && nearest.Chasing;
            bool near = nearest != null && (metres <= NearMetres || chasing);
            warnBack.gameObject.SetActive(near);
            if (near)
            {
                warnText.text = (chasing ? HudKit.T("CANNIBAL CHASING YOU", "HINAHABOL KA NG CANNIBAL") : HudKit.T("CANNIBAL NEARBY", "MAY CANNIBAL MALAPIT")) +
                    "  -  " + Mathf.RoundToInt(metres) + " m  -  " + Bearing(nearest);
                float pulse = metres < 7f || chasing ? .65f + .35f * Mathf.Sin(clock * 11f) : 1f;
                warnBack.color = new Color(Alarm.r, Alarm.g, Alarm.b, .9f * pulse);
                if (!wasNear) Play(CctvAudio.Beep, .35f);
            }
            wasNear = near;
            float edge = near ? Mathf.Clamp01(1f - metres / NearMetres) * (.2f + .18f * Mathf.Sin(clock * 6f)) : 0f;
            foreach (var image in alertEdges) image.color = new Color(Alarm.r, Alarm.g, Alarm.b, Mathf.Max(0f, edge));
        }
    }
}
