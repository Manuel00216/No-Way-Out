using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    // The fence and big gate around the school, and the abandoned highway and town beyond them.
    // Built when a level loads, from simple shapes; the saved scenes are not changed.
    // Only the fence, gate and gate posts can be touched. Everything outside is scenery.
    public sealed class StreetScenery : MonoBehaviour
    {
        // The audited fence line. The gate is in line with the basement ramp.
        public const float West = -4f, East = 40.5f, South = -12.6f, North = 49.6f;
        public const float GateFrom = 1.2f, GateTo = 8.2f;
        public Transform GateLeft { get; private set; }
        public Transform GateRight { get; private set; }
        public Transform GateChain { get; private set; }
        const float Cell = 14f;

        static Mesh cube, cylinder, sphere;
        Material litBase, glowBase, flatBase;
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        // Shapes are gathered per material and area, then merged so they cost few draw calls.
        readonly Dictionary<(Material, int, int), List<CombineInstance>> shapes = new Dictionary<(Material, int, int), List<CombineInstance>>();
        readonly List<Mesh> built = new List<Mesh>();
        readonly List<(Light light, float intensity, int kind)> lights = new List<(Light, float, int)>();
        readonly List<(Transform flame, Vector3 size, float phase)> flames = new List<(Transform, Vector3, float)>();
        System.Random random;
        Transform moon;
        AudioSource voice;
        AudioClip[] growls;
        float nextGrowl, nextWarning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Add;
            SceneManager.sceneLoaded += Add;
        }

        static void Add(Scene scene, LoadSceneMode mode)
        {
            if (FindFirstObjectByType<LevelOneGame>() == null) return;
            var root = new GameObject("Street and fence");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<StreetScenery>();
        }

        public static bool Inside(Vector3 p) => p.x > West && p.x < East && p.z > South && p.z < North;

        void Awake()
        {
            litBase = Resources.Load<Material>("Street/Lit");
            glowBase = Resources.Load<Material>("Street/Glow");
            flatBase = Resources.Load<Material>("Street/Flat");
            if (litBase == null || glowBase == null || flatBase == null)
            {
                Debug.LogError("[Street] Materials missing from Resources/Street.");
                enabled = false;
                return;
            }
            cube = Primitive(PrimitiveType.Cube);
            cylinder = Primitive(PrimitiveType.Cylinder);
            sphere = Primitive(PrimitiveType.Sphere);
            // The same layout every time.
            random = new System.Random(7);
            BuildFence();
            BuildRoad();
            BuildPolesAndLamps();
            BuildTown();
            BuildOutbreak();
            BuildDistance();
            Merge();
        }

        // A save made before the fence existed may be standing outside it.
        void Start()
        {
            var game = LevelOneGame.Instance;
            if (game == null || game.Player == null) return;
            var at = game.Player.transform.position;
            if (Inside(at)) return;
            var body = game.Player.GetComponent<CharacterController>();
            body.enabled = false;
            game.Player.transform.position = new Vector3((GateFrom + GateTo) * .5f, .06f, South + 4f);
            body.enabled = true;
        }

        void OnDestroy()
        {
            foreach (var mesh in built) Destroy(mesh);
            foreach (var material in materials.Values) Destroy(material);
        }

        void Update()
        {
            float time = Time.time;
            foreach (var (light, intensity, kind) in lights)
            {
                if (light == null) continue;
                if (kind == 1) light.intensity = intensity * (Mathf.PerlinNoise(time * 13f, light.transform.position.x) > .34f ? 1f : .08f);
                else if (kind == 2) light.intensity = intensity * (.75f + .5f * Mathf.PerlinNoise(time * 7f, 3f));
                else if (kind == 3) light.intensity = intensity * (Mathf.Repeat(time, 1.1f) < .45f ? 1f : .05f);
            }
            foreach (var (flame, size, phase) in flames)
                flame.localScale = Vector3.Scale(size, new Vector3(1f, .6f + .8f * Mathf.PerlinNoise(time * 4f, phase), 1f));

            var camera = Camera.main;
            if (camera != null && moon != null)
            {
                var direction = new Vector3(-.25f, .42f, -.87f).normalized;
                moon.position = camera.transform.position + direction * (camera.farClipPlane * .92f);
                moon.rotation = Quaternion.LookRotation(direction);
                moon.localScale = Vector3.one * (camera.farClipPlane * .1f);
            }

            var game = LevelOneGame.Instance;
            if (game == null || game.Player == null) return;
            var player = game.Player.transform.position;
            bool atGate = player.y < 1.5f && player.x > GateFrom - 1f && player.x < GateTo + 1f && player.z < South + 3.2f;
            if (atGate && Time.time >= nextWarning)
            {
                var hud = FindFirstObjectByType<ExplorationHUD>();
                if (hud != null) hud.SetMessage("The gate is chained. Find another way out.", 4f);
                nextWarning = Time.time + 12f;
            }
            if (voice != null && growls.Length > 0 && time >= nextGrowl)
            {
                voice.pitch = .85f + Random.value * .2f;
                voice.PlayOneShot(growls[Random.Range(0, growls.Length)]);
                nextGrowl = time + 5f + Random.value * 8f;
            }
        }

        // ----- building blocks

        static Mesh Primitive(PrimitiveType type)
        {
            var temporary = GameObject.CreatePrimitive(type);
            var mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            temporary.SetActive(false);
            Destroy(temporary);
            return mesh;
        }

        float Next() => (float)random.NextDouble();

        Material Make(Material source, string key, Color color, float smooth)
        {
            if (materials.TryGetValue(key, out var material)) return material;
            material = new Material(source) { color = color };
            material.SetFloat("_Smoothness", smooth);
            materials[key] = material;
            return material;
        }

        Material M(string hex, float smooth = .15f)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return Make(litBase, hex + smooth, color, smooth);
        }

        Material Glow(string key, Color emission)
        {
            var material = Make(glowBase, "glow" + key, Color.black, 0f);
            material.SetColor("_EmissionColor", emission);
            return material;
        }

        Material Flat(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return Make(flatBase, "flat" + hex, color, 0f);
        }

        void Shape(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale, Material material)
        {
            var key = (material, Mathf.FloorToInt(position.x / Cell), Mathf.FloorToInt(position.z / Cell));
            if (!shapes.TryGetValue(key, out var list)) shapes[key] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) });
        }

        void Box(float x, float y, float z, float w, float h, float d, Material m, float yaw = 0f) =>
            Shape(cube, new Vector3(x, y, z), Quaternion.Euler(0f, yaw, 0f), new Vector3(w, h, d), m);

        void Rod(Vector3 a, Vector3 b, float thick, Material m)
        {
            if ((b - a).sqrMagnitude < .0001f) return;
            Shape(cube, (a + b) * .5f, Quaternion.LookRotation(b - a), new Vector3(thick, thick, Vector3.Distance(a, b)), m);
        }

        void Wire(Vector3 a, Vector3 b, float sag)
        {
            var last = a;
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f;
                var point = Vector3.Lerp(a, b, t) - Vector3.up * (sag * 4f * t * (1f - t));
                Rod(last, point, .035f, M("#15161a"));
                last = point;
            }
        }

        void Merge(Transform parent = null)
        {
            foreach (var pair in shapes)
            {
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                built.Add(mesh);
                var piece = new GameObject("scenery");
                piece.transform.SetParent(parent != null ? parent : transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key.Item1;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            shapes.Clear();
        }

        TextMeshPro Words(string text, Vector3 position, float yaw, float width, float height, string hex)
        {
            var label = new GameObject("sign").AddComponent<TextMeshPro>();
            label.transform.SetParent(transform, false);
            label.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            label.text = text;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 1f;
            label.fontSizeMax = 40f;
            label.fontStyle = FontStyles.Bold;
            label.rectTransform.sizeDelta = new Vector2(width, height);
            ColorUtility.TryParseHtmlString(hex, out var color);
            label.color = color;
            return label;
        }

        Light Lamp(Vector3 at, Color color, float intensity, float range, int kind = 0)
        {
            var light = new GameObject("street light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.position = at;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            if (kind != 0) lights.Add((light, intensity, kind));
            return light;
        }

        // ----- the fence line

        void Solid(Vector3 a, Vector3 b, float height)
        {
            var wall = new GameObject("fence collision");
            wall.transform.SetParent(transform, false);
            wall.transform.SetPositionAndRotation((a + b) * .5f, Quaternion.LookRotation(b - a));
            var box = wall.AddComponent<BoxCollider>();
            box.center = Vector3.up * (height * .5f);
            box.size = new Vector3(.24f, height, Vector3.Distance(a, b) + .24f);
            // Cannibals follow the navigation mesh, not collision, so cut it here too.
            var cut = wall.AddComponent<NavMeshObstacle>();
            cut.shape = NavMeshObstacleShape.Box;
            cut.center = box.center;
            cut.size = box.size;
            cut.carving = true;
        }

        void Bars(float x0, float z0, float x1, float z1, string hex, float height)
        {
            var a = new Vector3(x0, 0f, z0);
            var b = new Vector3(x1, 0f, z1);
            float length = Vector3.Distance(a, b);
            var step = (b - a) / length;
            var iron = M(hex, .35f);
            for (float d = 0f; d <= length; d += .25f) { var p = a + step * d; Box(p.x, height / 2f, p.z, .045f, height, .045f, iron); }
            Rod(a + Vector3.up * .3f, b + Vector3.up * .3f, .08f, iron);
            Rod(a + Vector3.up * (height - .35f), b + Vector3.up * (height - .35f), .08f, iron);
            for (float d = 0f; d <= length; d += 3.5f) { var p = a + step * d; Box(p.x, height / 2f + .15f, p.z, .22f, height + .3f, .22f, iron); }
            Solid(a, b, height);
        }

        void BuildFence()
        {
            float middle = (GateFrom + GateTo) * .5f;
            BuildGate(middle);
            Bars(West, South, GateFrom, South, "#1c1f26", 3f);
            Bars(GateTo, South, East, South, "#1c1f26", 3f);
            Bars(East, South, East, North, "#1c1f26", 3f);
            Bars(East, North, West, North, "#1c1f26", 3f);
            Bars(West, North, West, South, "#1c1f26", 3f);
            foreach (var x in new[] { GateFrom - .2f, GateTo + .2f })
            {
                Box(x, 2.1f, South, .55f, 4.2f, .55f, M("#8d8a80"));
                Shape(sphere, new Vector3(x, 4.4f, South), Quaternion.identity, Vector3.one * .45f, M("#d9cfa8", .5f));
            }
            Lamp(new Vector3(middle, 4.8f, South + 1.6f), new Color(.55f, .75f, .85f), 7f, 11f);
        }

        // The gate is built in three parts of its own, so the ending can break it open.
        void BuildGate(float middle)
        {
            Bars(GateFrom, South, middle - .05f, South, "#6e1f1c", 3.6f);
            var signs = new List<TextMeshPro>();
            foreach (var face in new[] { 1, -1 })
            {
                Box(middle - 1.8f, 2.15f, South + face * .13f, 2.2f, 1.1f, .05f, M("#a8942f"));
                signs.Add(Words("QUARANTINE\n<size=62%>HUWAG LUMABAS</size>", new Vector3(middle - 1.8f, 2.15f, South + face * .17f),
                    face > 0 ? 180f : 0f, 2.05f, 1f, "#4a0a08"));
            }
            GateLeft = Apart("gate left");
            foreach (var sign in signs) sign.transform.SetParent(GateLeft, true);
            Bars(middle + .05f, South, GateTo, South, "#6e1f1c", 3.6f);
            GateRight = Apart("gate right");
            // Chain and padlock.
            for (int i = 0; i < 34; i++)
            {
                float t = i / 33f;
                Shape(cylinder, new Vector3(Mathf.Lerp(middle - 1.4f, middle + 1.4f, t), 1.55f - 1.8f * t * (1f - t), South + .15f),
                    Quaternion.Euler(i % 2 == 0 ? 90f : 0f, 0f, 0f), new Vector3(.17f, .02f, .11f), M("#8a8f93", .7f));
            }
            Box(middle, .95f, South + .15f, .34f, .42f, .16f, M("#6d6147", .6f));
            GateChain = Apart("gate chain");
        }

        Transform Apart(string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(transform, false);
            Merge(group);
            return group;
        }

        // ----- outside the fence

        void BuildRoad()
        {
            var asphalt = M("#34363a", .72f);
            for (float x = -91f; x < 121f; x += 7f)
            {
                Box(x, -.09f, -23.25f, 7.02f, .1f, 15.5f, asphalt);
                Box(x, 0f, -14.2f, 7.02f, .14f, 2.6f, M("#6f6c64", .35f));
                Box(x, 0f, -33f, 7.02f, .14f, 4f, M("#67645d", .35f));
                Box(x, 0f, -23.25f, 7.02f, .16f, 1.3f, M("#3c402f"));
            }
            for (float x = -94f; x < 120f; x += 1.6f)
            {
                var curb = M(Mathf.RoundToInt(x / 1.6f) % 2 == 0 ? "#a3892f" : "#222428");
                Box(x, .02f, -15.55f, 1.6f, .18f, .22f, curb);
                Box(x, .02f, -31f, 1.6f, .18f, .22f, curb);
            }
            for (float x = -90f; x < 120f; x += 7f)
            {
                Box(x, -.035f, -19.1f, 3f, .01f, .16f, M("#9d9a8f"));
                Box(x, -.035f, -27.4f, 3f, .01f, .16f, M("#9d9a8f"));
                foreach (var z in new[] { -22.45f, -24.05f }) Box(x, -.034f, z, 7f, .01f, .12f, M("#927725"));
                foreach (var z in new[] { -16f, -30.5f }) Box(x, -.034f, z, 7f, .01f, .12f, M("#9d9a8f"));
            }
            // Crosswalk in front of the gate.
            for (float z = -16.2f; z > -30.6f; z -= 1.1f)
                if (z > -22.4f || z < -24.2f) Box(4.7f, -.025f, z, 6.4f, .01f, .55f, M("#a5a296"));
            foreach (var side in new[] { -22f, 46f })
                for (float z = -35f; z > -84f; z -= 6f)
                {
                    Box(side, -.08f, z - 2f, 9f, .1f, 6.02f, asphalt);
                    Box(side, -.02f, z, .16f, .01f, 2.6f, M("#927725"));
                }
            for (int i = 0; i < 70; i++)
                Box(Next() * 120f - 45f, -.033f, -16.5f - Next() * 13.5f, .25f + Next() * .5f, .008f, .18f,
                    M(i % 3 == 0 ? "#8d877a" : "#4d4130"), random.Next(180));
        }

        void BuildPolesAndLamps()
        {
            var tops = new List<Vector3>();
            int number = 0;
            for (float x = -57f; x <= 90f; x += 14.5f)
            {
                var wood = M("#3a3129");
                Shape(cylinder, new Vector3(x, 5.5f, -32f), Quaternion.identity, new Vector3(.34f, 5.5f, .34f), wood);
                Box(x, 10.4f, -32f, .14f, .14f, 2.6f, wood);
                Box(x, 9.6f, -32f, .12f, .12f, 1.8f, wood);
                if (number++ % 2 == 0)
                    foreach (var dz in new[] { -.5f, .5f })
                        Shape(cylinder, new Vector3(x, 8.5f, -32f + dz), Quaternion.identity, new Vector3(.6f, .55f, .6f), M("#55585c", .4f));
                tops.Add(new Vector3(x, 10.45f, -32f));
            }
            for (int i = 1; i < tops.Count; i++)
                foreach (var dz in new[] { -1.2f, -.6f, .6f, 1.2f })
                    Wire(tops[i - 1] + Vector3.forward * dz, tops[i] + Vector3.forward * dz, .35f + Next() * .5f);
            // Most street lamps are dead. The two that work flicker.
            foreach (var x in new[] { -40f, -31f, 25f, 46f, 68f })
            {
                var steel = M("#2d3237", .4f);
                Shape(cylinder, new Vector3(x, 3.4f, -14.6f), Quaternion.identity, new Vector3(.18f, 3.4f, .18f), steel);
                Rod(new Vector3(x, 6.7f, -14.6f), new Vector3(x, 7f, -17.2f), .12f, steel);
                Box(x, 6.95f, -17.4f, .45f, .18f, .8f, M("#22262a"));
                if (x != -31f && x != 25f) continue;
                Box(x, 6.85f, -17.4f, .32f, .05f, .6f, Glow("lamp", new Color(2.4f, 1.5f, .7f)));
                var light = Lamp(new Vector3(x, 6.6f, -17.8f), new Color(1f, .68f, .32f), 60f, 18f, 1);
                light.type = LightType.Spot;
                light.spotAngle = 105f;
                light.innerSpotAngle = 40f;
                light.transform.rotation = Quaternion.Euler(78f, 180f, 0f);
            }
            // Torn welcome banner hanging low on one side, and what is left of the banderitas.
            foreach (var z in new[] { -14.8f, -31.6f })
                Shape(cylinder, new Vector3(14f, 3.6f, z), Quaternion.identity, new Vector3(.24f, 3.6f, .24f), M("#5c5f62", .4f));
            Wire(new Vector3(14f, 7f, -14.8f), new Vector3(14f, 7f, -31.6f), .1f);
            var tilt = Quaternion.Euler(9f, 0f, 0f);
            Shape(cube, new Vector3(14f, 5.1f, -23.2f), tilt, new Vector3(.08f, 2.1f, 13f), M("#133021"));
            var banner = Words("STI COLLEGE\n<size=70%>FOUNDATION WEEK  -  WELCOME</size>", new Vector3(13.93f, 5.1f, -23.2f), 90f, 12.4f, 1.9f, "#86806a");
            banner.transform.rotation = Quaternion.AngleAxis(9f, Vector3.right) * banner.transform.rotation;
            var flags = new[] { "#7c261d", "#8f7226", "#1d4569", "#8f8c82", "#1f5034" };
            foreach (var (from, to) in new[] { (-40f, -30f), (30f, 38f), (52f, 44f) })
            {
                var a = new Vector3(from, 7.4f, -14.8f);
                var b = new Vector3(to, 7.4f, -32f);
                Wire(a, b, .5f);
                for (int i = 1; i < 28; i++)
                {
                    float t = i / 28f;
                    var point = Vector3.Lerp(a, b, t) - Vector3.up * (2f * t * (1f - t) + .17f);
                    Shape(cube, point, Quaternion.LookRotation(b - a) * Quaternion.Euler(45f, 0f, 0f), new Vector3(.04f, .26f, .26f), M(flags[i % 5]));
                }
            }
        }

        // A pitched roof: a triangle pushed along z.
        void Roof(float x, float y, float z, float w, float h, float d, Material m)
        {
            var a = new Vector3(-w / 2, 0, -d / 2); var b = new Vector3(w / 2, 0, -d / 2); var c = new Vector3(0, h, -d / 2);
            var e = new Vector3(-w / 2, 0, d / 2); var f = new Vector3(w / 2, 0, d / 2); var g = new Vector3(0, h, d / 2);
            var corners = new[] { a, c, b, e, f, g, a, e, g, a, g, c, b, c, g, b, g, f };
            var mesh = new Mesh { vertices = corners };
            var order = new int[corners.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            mesh.triangles = order;
            mesh.uv = new Vector2[corners.Length];
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            built.Add(mesh);
            Shape(mesh, new Vector3(x, y, z), Quaternion.identity, Vector3.one, m);
        }

        void Palm(float x, float z)
        {
            float h = 6f + Next() * 2.5f;
            var top = new Vector3(x + .5f, h, z);
            Rod(new Vector3(x, 0f, z), top, .3f, M("#40362a"));
            for (int i = 0; i < 9; i++)
            {
                var away = Quaternion.Euler(0f, i * 40 + random.Next(20), 0f) * Vector3.forward;
                var middle = top + away * 1.5f + Vector3.up * .35f;
                var end = top + away * 3f - Vector3.up * .7f;
                Shape(cube, (top + middle) / 2f, Quaternion.LookRotation(middle - top), new Vector3(.55f, .05f, Vector3.Distance(top, middle)), M("#24401f"));
                Shape(cube, (middle + end) / 2f, Quaternion.LookRotation(end - middle), new Vector3(.38f, .05f, Vector3.Distance(middle, end)), M("#2c4a24"));
            }
        }

        void DeadTree(float x, float z)
        {
            var bark = M("#14100d", 0f);
            Rod(new Vector3(x, 0f, z), new Vector3(x + .2f, 3.4f, z), .3f, bark);
            for (int i = 0; i < 11; i++)
            {
                var from = new Vector3(x + .15f, 2f + Next() * 1.6f, z);
                var to = from + new Vector3(Next() * 3f - 1.5f, .5f + Next() * 1.7f, Next() * 2f - 1f);
                Rod(from, to, .09f, bark);
                Rod(to, to + new Vector3(Next() - .5f, Next() * .8f, Next() - .5f), .04f, bark);
            }
        }

        void Car(float x, float z, float yaw, string hex, float length, float cabin)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var centre = new Vector3(x, 0f, z);
            Shape(cube, centre + Vector3.up * .72f, turn, new Vector3(length, .7f, 1.85f), M(hex, .65f));
            Shape(cube, centre + turn * new Vector3(-.2f, 1.38f, 0f), turn, new Vector3(cabin, .65f, 1.75f), M("#1a222b", .85f));
            Shape(cube, centre + turn * new Vector3(-.2f, 1.74f, 0f), turn, new Vector3(cabin, .09f, 1.8f), M(hex, .65f));
            foreach (var wx in new[] { -length * .32f, length * .32f })
                foreach (var wz in new[] { -.92f, .92f })
                    Shape(cylinder, centre + turn * new Vector3(wx, .36f, wz), turn * Quaternion.Euler(90f, 0f, 0f), new Vector3(.7f, .14f, .7f), M("#101116"));
        }

        void BuildTown()
        {
            var walls = new[] { "#8d8264", "#75827c", "#948f84", "#815f50", "#617082", "#8f854a" };
            var roofs = new[] { "#4c231e", "#30383f", "#43474a", "#274536" };
            var names = new[] { "SARI-SARI STORE", "PANADERIA", "CARINDERIA", "PHOTOCOPY - PRINT", "PHARMACY", "BARBER SHOP", "LOADING STATION", "HARDWARE" };
            int shop = 0;
            const float front = -36.2f;
            for (float x = -52f; x < 95f;)
            {
                float w = 6f + Next() * 4f, h = 3.2f + random.Next(3) * 1.4f, middle = x + w / 2f;
                x += w + 1.1f;
                if (Mathf.Abs(middle + 22f) < 8.5f || Mathf.Abs(middle - 46f) < 8.5f) continue;
                Box(middle, h / 2f, front - 3.5f, w, h, 7f, M(walls[random.Next(walls.Length)]));
                Roof(middle, h, front - 3.5f, w + .5f, 1.5f + Next(), 7.5f, M(roofs[random.Next(roofs.Length)], .45f));
                Box(middle, 1.15f, front + .02f, w * .62f, 2.1f, .06f, M("#161a1f", .6f));
                Box(middle, 2.75f, front + .55f, w * .92f, .1f, 1.2f, M(roofs[random.Next(roofs.Length)]));
                for (float wx = middle - w / 2f + 1.1f; h > 4f && wx < middle + w / 2f - .6f; wx += 1.7f)
                    Box(wx, h - .9f, front + .03f, 1f, 1f, .05f, M("#2b3844", .7f));
                Box(middle, 3.55f, front + .5f, w * .8f, .7f, .08f, M("#17263a"));
                Words(names[shop++ % names.Length], new Vector3(middle, 3.55f, front + .56f), 180f, w * .75f, .55f, "#8f8a7b");
            }
            for (float x = -75f; x < 120f; x += 8.5f)
            {
                float h = 3f + random.Next(4), z = -52f - random.Next(12);
                if (Mathf.Abs(x + 22f) < 8f || Mathf.Abs(x - 46f) < 8f) continue;
                Box(x, h / 2f, z, 6.5f, h, 6f, M(walls[random.Next(walls.Length)]));
                Roof(x, h, z, 7f, 1.6f, 6.4f, M(roofs[random.Next(roofs.Length)]));
            }
            // A few windows still lit.
            foreach (var x in new[] { -31f, 15.5f, 38f })
                Box(x, 1.2f, front + .2f, 1.1f, 1.3f, .06f, Glow("window", new Color(1.1f, .62f, .22f)));
            Lamp(new Vector3(15.5f, 1.6f, -34.8f), new Color(1f, .65f, .3f), 5f, 6f);
            foreach (var x in new[] { -45f, -30f, -7f, 32f, 60f, 77f }) Palm(x, -35f);
            for (float x = -70f; x < 115f; x += 9f) Palm(x + random.Next(4), -47f - random.Next(4));
            foreach (var x in new[] { -44f, 38f, 70f }) Palm(x, -23.25f);
            DeadTree(-15.5f, -14.5f); DeadTree(33f, -14.5f); DeadTree(1.5f, -34.6f); DeadTree(-37f, -34.6f);
            // Waiting shed.
            foreach (var x in new[] { -4.5f, -1.5f })
                foreach (var z in new[] { -32.2f, -34f }) Box(x, 1.25f, z, .12f, 2.5f, .12f, M("#2d3237"));
            Box(-3f, 2.55f, -33.1f, 3.8f, .14f, 2.4f, M("#1d4569", .4f));
            Box(-3f, .55f, -33.8f, 3f, .12f, .45f, M("#40362a"));
        }

        void Splash(float x, float y, float z, float size)
        {
            for (int i = 0; i < 14; i++)
            {
                float r = size * (i == 0 ? 1f : .12f + Next() * .35f), angle = Next() * 6.28f;
                float far = i == 0 ? 0f : size * (.4f + Next() * .8f);
                Shape(cylinder, new Vector3(x + Mathf.Cos(angle) * far, y + i * .0004f, z + Mathf.Sin(angle) * far),
                    Quaternion.Euler(0f, random.Next(180), 0f), new Vector3(r, .004f, r * (.5f + Next() * .6f)), M("#2c0305", .85f));
            }
        }

        void BuildOutbreak()
        {
            Car(-7f, -18f, 8f, "#5c1d18", 4.3f, 2.2f);
            Car(13f, -20.5f, -37f, "#8d8c87", 4.5f, 2.4f);
            Car(33f, -27f, 182f, "#1d2f44", 4.2f, 2.1f);
            Car(58f, -18.2f, 2f, "#26292e", 4.4f, 2.3f);
            Car(-30f, -28.6f, 176f, "#4f4d44", 4.2f, 2.2f);
            // A jeepney left in the far lane.
            Car(26f, -29f, 186f, "#74777a", 6.4f, 4.6f);
            Box(26f, 1.05f, -27.95f, 5.2f, .14f, .05f, M("#7c261d"));
            // Ambulance with its beacon still turning.
            Car(18f, -18.5f, 168f, "#80807b", 5.2f, 3.4f);
            Box(18f, 1.95f, -18.5f, .5f, .22f, .9f, Glow("beacon", new Color(1.6f, .05f, .03f)), 168f);
            Lamp(new Vector3(18f, 2.5f, -18.5f), new Color(1f, .07f, .05f), 24f, 11f, 3);
            Words("AMBULANCE", new Vector3(18f, 1f, -17.45f), 168f, 3.4f, .5f, "#5c0a0a");
            foreach (var (x, z, yaw) in new[] { (10f, -17f, 15f), (12.4f, -16.5f, -5f), (-1.5f, -17.3f, -20f) })
            {
                Box(x, .55f, z, 1.9f, .5f, .14f, M("#9c5415"), yaw);
                Box(x, .55f, z + .09f, .5f, .5f, .02f, M("#9d998d"), yaw);
                foreach (var side in new[] { -.75f, .75f }) Box(x + side, .22f, z, .1f, .44f, .5f, M("#22262a"), yaw);
            }
            // The burning car.
            Car(-6f, -26.5f, 24f, "#1b1a19", 4.4f, 2.2f);
            for (int i = 0; i < 22; i++)
            {
                float k = Next();
                var flame = new GameObject("flame");
                flame.transform.SetParent(transform, false);
                flame.transform.position = new Vector3(-6f + Next() * 1.8f - .9f, 1.5f + k * 1.1f, -26.5f + Next() - .5f);
                flame.AddComponent<MeshFilter>().sharedMesh = sphere;
                var renderer = flame.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = i % 3 == 0 ? Glow("flame2", new Color(2.2f, .7f, .03f)) : Glow("flame1", new Color(1.5f, .17f, 0f));
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                var size = new Vector3(.16f, .4f + k * .35f, .16f);
                flame.transform.localScale = size;
                flames.Add((flame.transform, size, Next() * 10f));
            }
            Lamp(new Vector3(-6f, 2.6f, -25.5f), new Color(1f, .38f, .08f), 45f, 18f, 2);
            Splash(4.4f, -.025f, -18.4f, 1.4f); Splash(11.5f, -.025f, -21f, 1.1f); Splash(-12f, -.025f, -19.5f, .9f); Splash(5.2f, .09f, -14f, .8f);
            for (float t = 0f; t < 1f; t += .04f) Splash(Mathf.Lerp(4.4f, -2.5f, t), -.024f, Mathf.Lerp(-18.4f, -29f, t), .22f);
            Words("TULONG!", new Vector3(-8.6f, 1.6f, -34.9f), 180f, 5f, 1.6f, "#7a0c09");
            Words("WAG KAYONG\nPUMASOK", new Vector3(9.5f, 1.7f, -34.9f), 180f, 5f, 1.8f, "#7a0c09");
            Lamp(new Vector3(4.5f, 3.2f, -26f), new Color(.45f, .85f, .8f), 18f, 12f);
            Lamp(new Vector3(4.8f, 2.2f, -13.3f), new Color(.7f, .9f, .85f), 3f, 3.5f);
            BuildCannibals();
        }

        // Standing out in the road and at the gate. They never move or harm anyone.
        void BuildCannibals()
        {
            var cast = Resources.Load<LurkerCast>("LurkerCast");
            if (cast != null && cast.characters.Length > 0)
                foreach (var (x, z, who) in new[] { (5.6f, -22f, 0), (2f, -27.5f, 1), (8.6f, -29.5f, 2), (24f, -21f, 3),
                    (-2.5f, -30f, 3), (31f, -25f, 1), (-13f, -24f, 2), (3.55f, -13.5f, 0), (6f, -13.55f, 3) })
                {
                    var prefab = cast.characters[who % cast.characters.Length];
                    if (prefab == null) continue;
                    var look = new Vector3(4.7f - x, 0f, -6f - z);
                    var body = Instantiate(prefab, new Vector3(x, 0f, z), Quaternion.LookRotation(look), transform);
                    body.name = "Street cannibal";
                    foreach (var driver in body.GetComponentsInChildren<CannibalAnimationDriver>()) Destroy(driver);
                    foreach (var animator in body.GetComponentsInChildren<Animator>())
                    {
                        animator.applyRootMotion = false;
                        animator.cullingMode = AnimatorCullingMode.CullCompletely;
                    }
                }
            growls = Resources.LoadAll<AudioClip>("Cannibal/Growls_m");
            var source = new GameObject("gate growls");
            source.transform.SetParent(transform, false);
            source.transform.position = new Vector3(4.7f, 1.5f, -14f);
            voice = source.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.minDistance = 2f;
            voice.maxDistance = 22f;
            voice.rolloffMode = AudioRolloffMode.Linear;
        }

        // A tree-covered ridge: a jagged strip seen from far away.
        void Ridge(Vector3 from, Vector3 to, float height, float seed, string hex)
        {
            const int steps = 500;
            var points = new Vector3[(steps + 1) * 2];
            var order = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                var at = Vector3.Lerp(from, to, t);
                float h = height * (.35f + .75f * Mathf.PerlinNoise(seed + t * 4.2f, seed)) * Mathf.Clamp01(Mathf.Min(t, 1f - t) * 6f)
                    + (i % 2 == 0 ? 0f : 1f + 1.8f * Next());
                points[i * 2] = at + Vector3.down * 3f;
                points[i * 2 + 1] = at + Vector3.up * h;
                if (i == 0) continue;
                int k = i * 2;
                // Both windings, so it shows from either side.
                order.AddRange(new[] { k - 2, k - 1, k + 1, k - 2, k + 1, k, k - 2, k + 1, k - 1, k - 2, k, k + 1 });
            }
            var mesh = new Mesh { vertices = points };
            mesh.SetTriangles(order, 0);
            mesh.RecalculateBounds();
            built.Add(mesh);
            var ridge = new GameObject("ridge");
            ridge.transform.SetParent(transform, false);
            ridge.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = ridge.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Flat(hex);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        void BuildDistance()
        {
            // Ground beyond the existing paving, kept clear of the site so nothing cuts into the basement.
            var soil = M("#1f2420", 0f);
            Box(16f, -.3f, 133f, 340f, .1f, 140f, soil);
            Box(-86.5f, -.3f, 25f, 135f, .1f, 76f, soil);
            Box(118.5f, -.3f, 25f, 135f, .1f, 76f, soil);
            Box(16f, -.3f, -82f, 340f, .1f, 138f, soil);
            Ridge(new Vector3(-190f, 0f, -105f), new Vector3(230f, 0f, -115f), 26f, 3.1f, "#0d1814");
            Ridge(new Vector3(165f, 0f, 120f), new Vector3(150f, 0f, -140f), 30f, 5.4f, "#101d18");
            Ridge(new Vector3(-150f, 0f, -140f), new Vector3(-140f, 0f, 120f), 28f, 1.9f, "#101d18");
            Ridge(new Vector3(-160f, 0f, 125f), new Vector3(180f, 0f, 130f), 28f, 6.2f, "#101d18");

            var face = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 64f)) / 64f;
                    float alpha = d < .5f ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d), 2f) * .7f;
                    float shade = d < .5f ? .82f + .18f * Mathf.PerlinNoise(x / 12f, y / 12f) : 1f;
                    face.SetPixel(x, y, new Color(.8f * shade, .86f * shade, .8f * shade, alpha));
                }
            face.Apply();
            var disc = new GameObject("moon");
            disc.transform.SetParent(transform, false);
            disc.AddComponent<SpriteRenderer>().sprite = Sprite.Create(face, new Rect(0, 0, 128, 128), new Vector2(.5f, .5f), 128f);
            moon = disc.transform;
        }
    }
}
