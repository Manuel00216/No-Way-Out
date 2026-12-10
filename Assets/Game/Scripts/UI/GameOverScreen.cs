using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowHalls
{
    // Shown when the player is caught: the cannibal that did it looms over a floor-level view.
    // Everything is staged at runtime and thrown away when the level reloads.
    public sealed class GameOverScreen : MonoBehaviour
    {
        const float Lean = 27f;

        LevelOneGame game;
        Transform killer;
        Transform head;
        Camera view;
        Light lamp;
        Vector3 toPlayer;
        Image flash;
        RawImage splatter;
        CanvasGroup menu;
        Texture2D texture;
        float opened;

        public static void Show(LevelOneGame game, LevelOnePatrol attacker, string levelName)
        {
            var screen = new GameObject("GameOverScreen").AddComponent<GameOverScreen>();
            screen.game = game;
            screen.opened = Time.unscaledTime;
            if (attacker != null) screen.Stage(attacker);
            screen.Build(levelName);
            screen.LateUpdate();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Stage(LevelOnePatrol attacker)
        {
            killer = attacker.transform;
            var player = game.Player;
            toPlayer = Vector3.ProjectOnPlane(player.transform.position - killer.position, Vector3.up);
            toPlayer = toPlayer.sqrMagnitude > .01f ? toPlayer.normalized : killer.forward;

            attacker.enabled = false;
            var agent = attacker.GetComponent<NavMeshAgent>();
            if (agent != null) agent.enabled = false;
            killer.rotation = Quaternion.LookRotation(toPlayer) * Quaternion.Euler(Lean, 0, 0);
            foreach (var part in killer.GetComponentsInChildren<Transform>())
                if (part.name.ToLowerInvariant() == "head") { head = part; break; }

            var main = Camera.main;
            if (main == null) return;
            view = new GameObject("GameOverCamera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            view.CopyFrom(main);
            view.nearClipPlane = .05f;
            view.fieldOfView = 56f;
            main.enabled = false;
            // The flashlight and held items would otherwise float in front of the new view.
            foreach (var part in player.GetComponentsInChildren<Renderer>()) part.enabled = false;
            foreach (var light in player.GetComponentsInChildren<Light>()) light.enabled = false;
            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;

            lamp = new GameObject("FaceLight").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, .72f, .6f);
            lamp.intensity = 1.5f;
            lamp.range = 3f;
        }

        void LateUpdate()
        {
            float time = Time.unscaledTime - opened;
            if (flash != null) flash.color = new Color(.45f, .02f, .01f, .85f * Mathf.Clamp01(1f - time / .5f));
            if (splatter != null) splatter.color = new Color(1, 1, 1, Mathf.Clamp01((time - .25f) / .8f));
            if (menu != null) menu.alpha = Mathf.Clamp01((time - 1.2f) / .6f);
            if (view == null || killer == null) return;

            var face = head != null ? head.position + Vector3.up * .06f : killer.position + Vector3.up * 1.4f;
            var side = Vector3.Cross(Vector3.up, toPlayer);
            var rest = face + toPlayer * .58f - Vector3.up * .62f + side * .16f;
            rest = KeepInRoom(face, rest);
            // Lunge in close, shake, then settle back.
            float settle = Mathf.SmoothStep(0, 1, (time - .35f) / 1f);
            var position = Vector3.Lerp(face, rest, Mathf.Lerp(.6f, 1f, settle));
            float shake = .03f * Mathf.Clamp01(1f - time / .7f);
            position += Random.insideUnitSphere * shake;
            view.transform.position = position;
            view.transform.rotation = Quaternion.LookRotation(face - Vector3.up * .1f - position) * Quaternion.Euler(0, 0, -16f);
            lamp.transform.position = face + toPlayer * .4f - Vector3.up * .45f - side * .2f;
        }

        // Pulls the view toward the face when a wall or furniture is in the way.
        Vector3 KeepInRoom(Vector3 face, Vector3 wanted)
        {
            var offset = wanted - face;
            float reach = offset.magnitude;
            foreach (var hit in Physics.RaycastAll(face, offset.normalized, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(killer) && !hit.transform.IsChildOf(game.Player.transform))
                    reach = Mathf.Min(reach, Mathf.Max(.35f, hit.distance - .08f));
            return face + offset.normalized * reach;
        }

        void Build(string levelName)
        {
            // Hide the gameplay HUD; this screen replaces its caught message.
            foreach (var other in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) other.enabled = false;

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            gameObject.AddComponent<GraphicRaycaster>();
            LevelCompleteScreen.EnsureUiInput();

            texture = Spatter(640, 360);
            splatter = HudKit.Node("Spatter", transform).gameObject.AddComponent<RawImage>();
            splatter.texture = texture;
            splatter.raycastTarget = false;
            HudKit.Stretch(splatter.rectTransform);
            flash = HudKit.Box("Flash", transform, Color.clear);
            flash.raycastTarget = false;
            HudKit.Stretch(flash.rectTransform);

            var content = HudKit.Node("Content", transform);
            HudKit.Stretch(content);
            menu = content.gameObject.AddComponent<CanvasGroup>();
            menu.alpha = 0;

            var title = HudKit.Title(content, HudKit.T("YOU WERE CAUGHT", "NAHULI KA"), 62, HudKit.Paper);
            title.alignment = TextAlignmentOptions.Center;
            title.characterSpacing = 4;
            HudKit.Place(title.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(900, 84));
            var line = HudKit.Label(content, levelName.ToUpperInvariant() + " · " +
                HudKit.T("There is no way out... yet.", "Wala pang daan palabas..."), 20, HudKit.Accent);
            line.alignment = TextAlignmentOptions.Center;
            HudKit.Place(line.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -102), new Vector2(900, 30));

            Choice(content, "TRY AGAIN", HudKit.T("TRY AGAIN  [ENTER]", "ULITIN  [ENTER]"), -145, HudKit.Selected,
                () => game.RestartLevel());
            Choice(content, "MAIN MENU", HudKit.T("MAIN MENU  [M]", "PANGUNAHING MENU  [M]"), 145, HudKit.Card,
                () => SceneManager.LoadScene("MainMenu"));
        }

        static void Choice(Transform parent, string id, string text, float x, Color color, UnityEngine.Events.UnityAction action)
        {
            var box = HudKit.Box(id, parent, color);
            HudKit.Place(box.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(x, 42), new Vector2(270, 56));
            HudKit.Outline(box.transform, HudKit.Border, 1);
            var label = HudKit.Label(box.transform, text, 17, HudKit.Text, true);
            label.alignment = TextAlignmentOptions.Center;
            label.characterSpacing = 4;
            HudKit.Stretch(label.rectTransform);
            var button = box.gameObject.AddComponent<Button>();
            // HudKit boxes ignore the mouse unless asked.
            box.raycastTarget = true;
            button.targetGraphic = box;
            button.onClick.AddListener(action);
        }

        // Dark red edges with blood drops, leaving the middle clear for the face.
        static Texture2D Spatter(int width, int height)
        {
            var random = new System.Random(5);
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float dx = (x - width * .5f) / (width * .5f), dy = (y - height * .5f) / (height * .5f);
                    float edge = Mathf.Clamp01((dx * dx + dy * dy - .25f) * .8f);
                    pixels[y * width + x] = new Color(.09f * edge, 0, 0, edge * .92f);
                }
            for (int i = 0; i < 260; i++)
            {
                float cx = (float)random.NextDouble() * width, cy = (float)random.NextDouble() * height;
                if (new Vector2((cx - width * .5f) / (width * .5f), (cy - height * .5f) / (height * .5f)).magnitude < .62f) continue;
                float size = random.NextDouble() < .07 ? 9f : 1f;
                float radius = 1.2f + (float)random.NextDouble() * 2.6f * size;
                float strength = .55f + (float)random.NextDouble() * .4f;
                for (int y = Mathf.Max(0, (int)(cy - radius * 2)); y < Mathf.Min(height, cy + radius * 2); y++)
                    for (int x = Mathf.Max(0, (int)(cx - radius * 2)); x < Mathf.Min(width, cx + radius * 2); x++)
                    {
                        float wobble = .75f + .5f * Mathf.PerlinNoise(x * .18f, y * .18f);
                        float distance = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / (radius * wobble);
                        float alpha = Mathf.Clamp01((1.15f - distance) * 2.2f) * strength;
                        if (alpha > 0) pixels[y * width + x] = Color.Lerp(pixels[y * width + x], new Color(.42f, .015f, .01f, 1f), alpha);
                    }
            }
            var result = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            result.SetPixels(pixels);
            result.Apply();
            return result;
        }

        void OnDestroy() { if (texture != null) Destroy(texture); }
    }
}
