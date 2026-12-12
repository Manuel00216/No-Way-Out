using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HollowHalls
{
    // Shown before a new game: pick who you are, then play.
    public sealed class CharacterSelectScreen : MonoBehaviour
    {
        readonly List<Image> frames = new List<Image>();
        readonly List<RawImage> photos = new List<RawImage>();
        readonly List<CharacterFigure> figures = new List<CharacterFigure>();
        // What turns on each stage: the team's own 3D likeness, or the built figure if it is missing.
        readonly List<Transform> models = new List<Transform>();
        readonly List<Object> made = new List<Object>();
        readonly List<Camera> cameras = new List<Camera>();
        readonly List<float> zoom = new List<float>();
        // The generated heads are turned a little; this brings each face round to the viewer.
        static readonly float[] FaceTurn = { -24f, -20f, -4f, -6f };
        readonly List<RenderTexture> pictures = new List<RenderTexture>();
        GameObject studio;
        float walkTime, pickedAt;
        Action play;
        GameObject returnSelection;
        int openedFrame, chosen;

        public static CharacterSelectScreen Show(Action play)
        {
            var screen = new GameObject("CharacterSelectScreen").AddComponent<CharacterSelectScreen>();
            screen.play = play;
            screen.openedFrame = Time.frameCount;
            screen.Build();
            return screen;
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<GraphicRaycaster>();
            LevelCompleteScreen.EnsureUiInput();

            var shade = HudKit.Box("Shade", transform, new Color(.02f, .015f, .02f, .97f));
            // Blocks clicks on the menu underneath.
            shade.raycastTarget = true;
            HudKit.Stretch(shade.rectTransform);

            var title = HudKit.Title(transform, HudKit.T("WHO ARE YOU?", "SINO KA?"), 52, HudKit.Paper);
            title.alignment = TMPro.TextAlignmentOptions.Center;
            Centre(title.rectTransform, 0, 292, 900, 66);

            for (int i = 0; i < CharacterChoice.All.Length; i++) Card(i, (i - (CharacterChoice.All.Length - 1) * .5f) * 258f);

            var start = Choice("PLAY", HudKit.T("PLAY", "MAGLARO"), 145, HudKit.Selected, () =>
            {
                CharacterChoice.Choose(chosen);
                var action = play;
                Close();
                action?.Invoke();
            });
            Choice("BACK", HudKit.T("BACK", "BUMALIK"), -145, HudKit.Card, Close);

            Pick(CharacterChoice.Index);
            returnSelection = EventSystem.current.currentSelectedGameObject;
            EventSystem.current.SetSelectedGameObject(start.gameObject);
        }

        static void Centre(RectTransform rect, float x, float y, float width, float height) =>
            HudKit.Place(rect, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, y), new Vector2(width, height));

        void Card(int index, float x)
        {
            var student = CharacterChoice.All[index];
            var frame = HudKit.Box("Student " + (index + 1), transform, HudKit.Card);
            Centre(frame.rectTransform, x, 12, 240, 484);
            frame.raycastTarget = true;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.onClick.AddListener(() => Pick(index));
            frames.Add(frame);

            var view = HudKit.Node("View", frame.transform).gameObject.AddComponent<RawImage>();
            view.raycastTarget = false;
            view.texture = Stage(index);
            Centre(view.rectTransform, 0, 22, 224, 424);
            photos.Add(view);

            var name = HudKit.Label(frame.transform, student.Name, 18, HudKit.Text, true);
            name.alignment = TMPro.TextAlignmentOptions.Center;
            Centre(name.rectTransform, 0, -215, 230, 30);
        }

        // Each student stands on a small stage far below the menu, filmed by a camera of their own.
        RenderTexture Stage(int index)
        {
            if (studio == null)
            {
                studio = new GameObject("Character studio");
                studio.transform.position = new Vector3(0f, -500f, 0f);
            }
            var spot = new GameObject("Stage " + (index + 1)).transform;
            spot.SetParent(studio.transform, false);
            spot.localPosition = new Vector3(index * 20f, 0f, 0f);
            var likeness = Likeness(index, spot);
            var figure = likeness == null ? CharacterFigure.Create(index, true, spot) : null;
            figures.Add(figure);
            models.Add(likeness != null ? likeness : figure != null ? figure.transform : null);

            var picture = new RenderTexture(448, 848, 24) { antiAliasing = 4 };
            pictures.Add(picture);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(spot, false);
            camera.transform.localPosition = new Vector3(0f, .9f, 4.2f);
            camera.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            camera.fieldOfView = 24f;
            camera.nearClipPlane = .5f;
            camera.farClipPlane = 12f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.2f, .18f, .2f);
            camera.targetTexture = picture;
            cameras.Add(camera);
            zoom.Add(0f);

            Lamp(spot, new Vector3(1.4f, 2.2f, 2f), 5f);
            Lamp(spot, new Vector3(-1.8f, 1.2f, 1.8f), 2.5f);
            Lamp(spot, new Vector3(.5f, 2.4f, -1.6f), 3f);
            return picture;
        }

        // 3D models made from the team's photos. They stay on the team's computers.
        Transform Likeness(int index, Transform spot)
        {
            var name = "Portraits/student" + (index + 1);
            var model = Resources.Load<GameObject>(name);
            var body = Resources.Load<Texture2D>(name + "_body");
            var face = Resources.Load<Texture2D>(name + "_face");
            if (model == null || body == null || face == null) return null;

            var turntable = new GameObject("Likeness").transform;
            turntable.SetParent(spot, false);
            var copy = Instantiate(model, turntable, false);
            // The model is one unit tall.
            copy.transform.localScale = Vector3.one * (CharacterChoice.All[index].Female ? 1.64f : 1.74f);
            // The pictures already carry their own light and shade.
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var renderer in copy.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    bool isFace = materials[i] != null ? materials[i].name.StartsWith("face") : i > 0;
                    var material = new Material(shader);
                    material.SetTexture("_BaseMap", isFace ? face : body);
                    materials[i] = material;
                    made.Add(material);
                }
                renderer.sharedMaterials = materials;
            }
            return turntable;
        }

        static void Lamp(Transform parent, Vector3 at, float strength)
        {
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = at;
            lamp.type = LightType.Point;
            lamp.range = 7f;
            lamp.intensity = strength;
            lamp.color = new Color(1f, .96f, .92f);
        }

        void Pick(int index)
        {
            chosen = index;
            pickedAt = walkTime;
            for (int i = 0; i < frames.Count; i++)
            {
                frames[i].color = i == index ? HudKit.Accent : HudKit.Card;
                frames[i].rectTransform.localScale = Vector3.one * (i == index ? 1.04f : 1f);
                photos[i].color = i == index ? Color.white : new Color(.82f, .8f, .8f);
            }
        }

        Button Choice(string id, string text, float x, Color color, Action action)
        {
            var box = HudKit.Box(id, transform, color);
            Centre(box.rectTransform, x, -296, 270, 54);
            HudKit.Outline(box.transform, HudKit.Border, 1);
            var label = HudKit.Label(box.transform, text, 18, HudKit.Text, true);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            HudKit.Stretch(label.rectTransform);
            var button = box.gameObject.AddComponent<Button>();
            box.raycastTarget = true;
            button.targetGraphic = box;
            // The Enter press that opened this screen must not also answer it.
            button.onClick.AddListener(() => { if (Time.frameCount != openedFrame) action(); });
            return button;
        }

        void Update()
        {
            // The chosen student walks on the spot and turns to show every side.
            walkTime += Time.unscaledDeltaTime;
            for (int i = 0; i < models.Count; i++)
            {
                if (models[i] == null) continue;
                bool picked = i == chosen;
                if (figures[i] != null) figures[i].Pose(walkTime, 0f, picked ? 1f : 0f, 0f);
                float facing = figures[i] == null ? FaceTurn[i] : 0f;
                float turn = picked ? facing + Mathf.Sin((walkTime - pickedAt) * .8f) * 32f : 0f;
                models[i].localRotation = Quaternion.Euler(0f, turn, 0f);
                // The chosen one is shown closer, head and shoulders; the others full length.
                zoom[i] = Mathf.MoveTowards(zoom[i], picked ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
                float near = Mathf.SmoothStep(0f, 1f, zoom[i]);
                float head = CharacterChoice.All[i].Female ? 1.34f : 1.43f;
                cameras[i].fieldOfView = Mathf.Lerp(24f, 10.5f, near);
                cameras[i].transform.localPosition = new Vector3(0f, Mathf.Lerp(.9f, head, near), 4.2f);
            }
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame && Time.frameCount != openedFrame) Close();
        }

        void OnDestroy()
        {
            if (studio != null) Destroy(studio);
            foreach (var picture in pictures) { picture.Release(); Destroy(picture); }
            foreach (var thing in made) Destroy(thing);
        }

        public void Close()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(returnSelection);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
