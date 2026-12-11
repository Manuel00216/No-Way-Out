using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    // The security desk in Computer Lab 2 (ground floor). E at the screen opens the camera monitor.
    public sealed class CctvDesk : Interactable
    {
        public override string Prompt => HudKit.T("Use the camera monitor", "Gamitin ang camera monitor");

        protected override void PerformInteraction(PlayerInventory inventory) => CctvMonitor.Show(LevelOneGame.Instance);
    }

    // Puts the desk, the wall cameras and their blinking lights into every level when it loads, in code,
    // so no saved scene has to change.
    public static class CctvSystem
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Added;
            SceneManager.sceneLoaded += Added;
        }

        static void Added(Scene scene, LoadSceneMode mode)
        {
            if (UnityEngine.Object.FindFirstObjectByType<LevelOneGame>() == null) return;
            var root = new GameObject("CCTV");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<CctvInstaller>();
        }
    }

    sealed class CctvInstaller : MonoBehaviour
    {
        static readonly Color ScreenGlow = new Color(.22f, .72f, .58f) * .6f;
        static readonly Color LedOn = new Color(1f, .1f, .08f) * 3.2f;

        LevelOneGame game;
        Material template, led, screen;
        bool ledOn;
        float nextBlink;

        IEnumerator Start()
        {
            float waited = 0f;
            while ((LevelOneGame.Instance == null || !LevelOneGame.Instance.Ready) && waited < 90f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            game = LevelOneGame.Instance;
            if (game == null || !game.Ready) yield break;
            yield return null;
            template = game.GetComponentsInChildren<MeshRenderer>(true).Select(r => r.sharedMaterial)
                .FirstOrDefault(m => m != null && m.HasProperty("_BaseMap") && m.HasProperty("_BaseColor") &&
                    (!m.HasProperty("_Surface") || m.GetFloat("_Surface") < .5f));
            if (template == null) { Debug.LogWarning("[CCTV] No material to copy; the desk was not built."); yield break; }
            led = Paint(new Color(.35f, .02f, .02f), LedOn);
            PlaceDesk();
            foreach (var feed in CctvCameras.For(game.LevelNumber)) Hang(feed);
            Physics.SyncTransforms();
        }

        void Update()
        {
            if (led == null) return;
            if (Time.unscaledTime >= nextBlink)
            {
                ledOn = !ledOn;
                nextBlink = Time.unscaledTime + (ledOn ? .22f : 1.4f);
                led.SetColor("_EmissionColor", ledOn ? LedOn : Color.black);
            }
            if (screen != null)
                screen.SetColor("_EmissionColor", ScreenGlow * (.88f + Mathf.PerlinNoise(Time.unscaledTime * 1.7f, 3.1f) * .3f));
        }

        Material Paint(Color colour, Color? glow = null)
        {
            var material = new Material(template);
            material.SetTexture("_BaseMap", Texture2D.whiteTexture);
            material.SetColor("_BaseColor", colour);
            material.DisableKeyword("_NORMALMAP");
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .22f);
            if (glow.HasValue)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", glow.Value);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return material;
        }

        static GameObject Part(Transform parent, string name, Vector3 at, Vector3 size, Material material, float tilt = 0f)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            var solid = part.GetComponent<Collider>();
            solid.enabled = false;
            Destroy(solid);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            part.transform.localScale = size;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            return part;
        }

        // ---------------- the desk ----------------

        static bool Ground(float x, float z, out float y)
        {
            y = 0f;
            if (!Physics.Raycast(new Vector3(x, 1.6f, z), Vector3.down, out var hit, 2.2f, ~0, QueryTriggerInteraction.Ignore)) return false;
            y = hit.point.y;
            return y < .3f;
        }

        static bool Clear(Vector3 foot, Vector3 half, Quaternion turn) =>
            !Physics.CheckBox(foot + Vector3.up * (.12f + half.y), half, turn, ~0, QueryTriggerInteraction.Ignore);

        // The free spot in Lab 2 nearest the middle of its east side, with its back to a wall if it can.
        static bool FindSpot(out Vector3 spot, out float yaw)
        {
            spot = default;
            yaw = 0f;
            float best = float.MaxValue;
            for (float x = 12.2f; x <= 18.4f; x += .35f)
                for (float z = 1f; z <= 6.6f; z += .35f)
                {
                    if (Vector2.Distance(new Vector2(x, z), new Vector2(18.9f, .8f)) < 2.3f) continue; // not in the doorway
                    if (!Ground(x, z, out float y)) continue;
                    var foot = new Vector3(x, y, z);
                    for (int k = 0; k < 4; k++)
                    {
                        var turn = Quaternion.Euler(0f, k * 90f, 0f);
                        var front = turn * Vector3.forward;
                        if (!Clear(foot, new Vector3(.8f, .75f, .42f), turn)) continue;                 // the desk
                        if (!Clear(foot + front * 1.1f, new Vector3(.62f, .75f, .5f), turn)) continue;   // where the player stands
                        bool wall = Physics.Raycast(foot + Vector3.up, -front, out var hit, 1f, ~0, QueryTriggerInteraction.Ignore) && hit.distance < .6f;
                        float score = (wall ? 0f : 5f) + Vector2.Distance(new Vector2(x, z), new Vector2(17.2f, 3.2f)) * .5f;
                        if (score >= best) continue;
                        best = score;
                        spot = foot;
                        yaw = k * 90f;
                    }
                }
            return best < float.MaxValue;
        }

        void PlaceDesk()
        {
            if (!FindSpot(out var spot, out float yaw))
            {
                Debug.LogWarning("[CCTV] No free floor in Computer Lab 2; the desk is at a fallback spot.");
                spot = new Vector3(17.6f, 0f, 2.6f);
                yaw = 270f;
            }
            var wood = Paint(new Color(.17f, .13f, .1f));
            var steel = Paint(new Color(.1f, .11f, .12f));
            var plastic = Paint(new Color(.045f, .05f, .055f));
            screen = Paint(new Color(.03f, .07f, .06f), ScreenGlow);

            var desk = new GameObject("CCTV desk");
            desk.transform.SetParent(transform, false);
            desk.transform.SetPositionAndRotation(spot, Quaternion.Euler(0f, yaw, 0f));
            var t = desk.transform;
            Part(t, "Top", new Vector3(0f, .74f, 0f), new Vector3(1.5f, .05f, .75f), wood);
            Part(t, "Left panel", new Vector3(-.7f, .36f, 0f), new Vector3(.05f, .72f, .7f), wood);
            Part(t, "Right panel", new Vector3(.7f, .36f, 0f), new Vector3(.05f, .72f, .7f), wood);
            Part(t, "Back panel", new Vector3(0f, .46f, -.33f), new Vector3(1.38f, .5f, .03f), wood);
            Part(t, "Tower", new Vector3(-.45f, .26f, -.05f), new Vector3(.2f, .44f, .42f), steel);
            Part(t, "Monitor foot", new Vector3(0f, .77f, -.2f), new Vector3(.26f, .02f, .17f), plastic);
            Part(t, "Monitor neck", new Vector3(0f, .86f, -.22f), new Vector3(.045f, .18f, .04f), plastic);
            Part(t, "Monitor", new Vector3(0f, 1.12f, -.22f), new Vector3(.66f, .4f, .045f), plastic, -6f);
            Part(t, "Screen", new Vector3(0f, 1.12f, -.196f), new Vector3(.6f, .34f, .004f), screen, -6f);
            Part(t, "Keyboard", new Vector3(0f, .77f, .12f), new Vector3(.4f, .016f, .13f), plastic);
            Part(t, "Mouse", new Vector3(.32f, .77f, .13f), new Vector3(.06f, .02f, .09f), plastic);

            var box = desk.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, .8f, -.05f);
            box.size = new Vector3(1.55f, 1.6f, .85f);
            desk.AddComponent<CctvDesk>();

            var glow = new GameObject("Screen glow").AddComponent<Light>();
            glow.transform.SetParent(t, false);
            glow.transform.localPosition = new Vector3(0f, 1.2f, .45f);
            glow.type = LightType.Point;
            glow.color = new Color(.4f, .9f, .78f);
            glow.range = 3.4f;
            glow.intensity = 1.1f;
            glow.shadows = LightShadows.None;

            var hum = desk.AddComponent<AudioSource>();
            hum.clip = CctvAudio.Hum;
            hum.loop = true;
            hum.spatialBlend = 1f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.minDistance = .6f;
            hum.maxDistance = 5.5f;
            hum.volume = .16f;
            hum.Play();
            Debug.Log("[CCTV] Desk placed at " + spot.ToString("F1") + " facing " + yaw + " degrees in level " + game.LevelNumber + ".");
        }

        // ---------------- the cameras on the walls ----------------

        void Hang(CctvCameras.Feed feed)
        {
            if (Physics.CheckSphere(feed.Position, .12f, ~0, QueryTriggerInteraction.Ignore))
                Debug.LogWarning("[CCTV] " + feed.Short + " hangs inside the building's geometry at " + feed.Position.ToString("F1") + ".");
            var shell = Paint(new Color(.2f, .21f, .22f));
            var dark = Paint(new Color(.015f, .016f, .02f));
            var root = new GameObject(feed.Short + " camera").transform;
            root.SetParent(transform, false);
            root.SetPositionAndRotation(feed.Position, Quaternion.LookRotation((feed.Target - feed.Position).normalized, Vector3.up));
            Part(root, "Body", Vector3.zero, new Vector3(.14f, .12f, .3f), shell);
            Part(root, "Hood", new Vector3(0f, .075f, .05f), new Vector3(.16f, .012f, .24f), shell);
            Part(root, "Lens", new Vector3(0f, -.005f, .155f), new Vector3(.085f, .085f, .03f), dark);
            Part(root, "Light", new Vector3(.045f, .068f, -.1f), new Vector3(.028f, .02f, .028f), led);
            Part(root, "Arm", new Vector3(0f, .2f, -.11f), new Vector3(.04f, .3f, .04f), shell);
        }
    }
}
