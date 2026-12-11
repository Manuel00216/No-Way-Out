using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    // Dresses every "Gate ..." barrier of a level as a real gate or door when the level loads.
    // The barrier object keeps its collider and unlock rules; only what the player sees and hears changes.
    // Locked: shut with a chain and padlock. Barrier switched off (unlocked): the lock drops and the gate swings open.
    // A cannibal walking through swings it open for a moment.
    public sealed class GateVisual : MonoBehaviour
    {
        enum Kind { Grille, Steel, ChainLink, Wood }

        const float Height = 3.2f;
        // The vehicle ramp's gate stands at the bottom of the ramp, where it enters the parking under a low roof.
        static readonly Vector3 RampMouth = new(2.18f, -2.85f, 25.52f);
        const float RampWidth = 3.75f, RampHeadroom = 2.42f, RampGateHeight = 2.3f;
        static readonly Dictionary<GameObject, GateVisual> All = new();
        static readonly Dictionary<PrimitiveType, Mesh> Shapes = new();
        static AudioClip rattleSound, openSound, clangSound;
        static Mesh linkMesh;

        GameObject gate;
        LevelOnePatrol[] patrols = System.Array.Empty<LevelOnePatrol>();
        AudioSource speaker;
        readonly List<(Transform leaf, float swing)> leaves = new();
        readonly List<(Transform part, Vector3 from, Vector3 to, Quaternion turnFrom, Quaternion turnTo)> falls = new();
        float width, opened, passing, shake, passUntil;
        bool unlocked;

        // How far the gate has swung, 0 shut to 1 open.
        public float Openness => Mathf.Max(opened, passing);
        public static GateVisual For(GameObject barrier) => barrier != null && All.TryGetValue(barrier, out var found) ? found : null;
        public static void Pressed(GameObject barrier)
        {
            var visual = For(barrier);
            if (visual != null && barrier.activeSelf) visual.Rattle();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Dress;
            SceneManager.sceneLoaded += Dress;
        }

        static void Dress(Scene scene, LoadSceneMode mode)
        {
            var game = FindFirstObjectByType<LevelOneGame>();
            if (game == null) return;
            All.Clear();
            Physics.SyncTransforms();
            var barriers = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BoxCollider>(true))
                .Where(box => box.name.StartsWith("Gate ", System.StringComparison.Ordinal)).ToArray();
            var patrols = FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None);
            foreach (var barrier in barriers) Create(barrier, game, patrols);
        }

        static void Create(BoxCollider barrier, LevelOneGame game, LevelOnePatrol[] patrols)
        {
            var source = barrier.transform;
            var renderers = barrier.GetComponentsInChildren<Renderer>(true);
            var edge = source.Find("Barrier edge");
            var label = barrier.GetComponentInChildren<TMP_Text>(true);
            if (edge == null || label == null) return;
            var kind = barrier.name.Contains("vehicle ramp") ? Kind.ChainLink : barrier.name.Contains("underground") ? Kind.Steel :
                barrier.name.Contains("gym") ? Kind.Wood : Kind.Grille;
            var baseMaterial = edge.GetComponent<Renderer>().sharedMaterial;
            var text = label.text;
            foreach (var renderer in renderers) renderer.enabled = false;
            // Nightmare's gym already has its own doors, boards and chains behind the barrier.
            if (kind == Kind.Wood && game.LevelNumber == 5) return;
            if (barrier.name == "Gate gym") FitGymDoorway(barrier);

            bool ramp = kind == Kind.ChainLink;
            if (ramp)
            {
                // The ramp mouth now has a real gate, so the old leaves drawn folded open beside it go.
                foreach (var root in barrier.gameObject.scene.GetRootGameObjects())
                    foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
                        if (part.name.StartsWith("OpenGarageGate", System.StringComparison.Ordinal)) part.enabled = false;
                // Extreme and Nightmare already close this opening with the evacuation exit; give that gate the look.
                var exit = GameObject.Find("Underground evacuation gate leaf");
                if (exit != null)
                {
                    DressExit(exit.transform.parent, baseMaterial);
                    barrier.enabled = false;
                    return;
                }
                source.position = RampMouth + Vector3.up * (RampHeadroom * .5f);
                source.localScale = new Vector3(RampWidth, RampHeadroom, .14f);
                Physics.SyncTransforms();
            }

            var width = source.lossyScale.x;
            var bottom = source.position.y - source.lossyScale.y * .5f;
            var normal = source.forward;
            // Face the side the player stands on: the one with level floor rather than stairs or a drop.
            if (SideUnevenness(source.position, -normal, bottom) < SideUnevenness(source.position, normal, bottom)) normal = -normal;
            var floor = bottom + .1f;
            if (FloorUnder(source.position + normal * .6f, bottom, out var found)) floor = Mathf.Clamp(found, bottom, bottom + .4f);
            // Players walk down the ramp to this one, so its chain and sign face up the slope.
            if (ramp) { normal = Vector3.back; floor = RampMouth.y; }
            // Both sides of the gym doorway are level; the boards and sign belong on the hallway side.
            if (barrier.name == "Gate gym") normal = Vector3.back;

            var visual = new GameObject("Gate visual - " + barrier.name).AddComponent<GateVisual>();
            visual.transform.SetPositionAndRotation(new Vector3(source.position.x, floor, source.position.z), Quaternion.LookRotation(normal));
            visual.gate = barrier.gameObject;
            visual.width = width;
            visual.patrols = patrols;
            visual.speaker = visual.gameObject.AddComponent<AudioSource>();
            visual.speaker.spatialBlend = 1; visual.speaker.rolloffMode = AudioRolloffMode.Linear;
            visual.speaker.minDistance = 2; visual.speaker.maxDistance = 20; visual.speaker.playOnAwake = false;

            bool wholeLevel = text.Contains("Available in Level");
            visual.Build(kind, baseMaterial, wholeLevel, wholeLevel ? text : text.Split('\n')[0], label);
            All[barrier.gameObject] = visual;

            if (barrier.GetComponent<Interactable>() == null)
            {
                var lines = text.Split('\n');
                barrier.gameObject.AddComponent<LockedGateInteractable>()
                    .Describe(lines[0] + ". " + string.Join(" ", lines.Skip(1)).Trim() + ".");
            }
            // Waypoints that sit inside a gate would leave a cannibal standing in the bars.
            foreach (var patrol in patrols) patrol.StandClear(point => visual.Clear(point));
        }

        // Easy and Medium stood this barrier on one of the folded-back leaves, covering only half the doorway.
        static void FitGymDoorway(BoxCollider barrier)
        {
            var head = GameObject.Find("Gym gate head");
            if (head == null) return;
            var frame = head.transform.position;
            barrier.transform.position = new Vector3(frame.x, frame.y - .54f, frame.z);
            barrier.transform.localScale = new Vector3(head.transform.lossyScale.x + .12f, 3.65f, .14f);
            // The shut doors replace the old leaves drawn folded open into the gym.
            foreach (var root in barrier.gameObject.scene.GetRootGameObjects())
                foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
                    if (part.name == "Open gym gate leaf" || part.name.StartsWith("Gym gate horizontal", System.StringComparison.Ordinal) ||
                        part.name.StartsWith("Gym gate diagonal", System.StringComparison.Ordinal))
                    {
                        part.enabled = false;
                        if (part.TryGetComponent<Collider>(out var solid)) solid.enabled = false;
                    }
            Physics.SyncTransforms();
        }

        static bool FloorUnder(Vector3 point, float bottom, out float height)
        {
            bool hit = Physics.Raycast(new Vector3(point.x, bottom + 2.2f, point.z), Vector3.down, out var found, 6f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            height = found.point.y;
            return hit;
        }

        static float SideUnevenness(Vector3 centre, Vector3 direction, float bottom)
        {
            float total = 0;
            foreach (var distance in new[] { .6f, 1.4f })
                total += FloorUnder(centre + direction * distance, bottom, out var height) ? Mathf.Abs(height - bottom - .1f) : 6f;
            return total;
        }

        // Moves a point that is inside this gate out to the player's side of it.
        Vector3 Clear(Vector3 point)
        {
            var local = transform.InverseTransformPoint(point);
            if (Mathf.Abs(local.z) >= .6f || Mathf.Abs(local.x) > width * .5f + .2f || local.y < -.6f || local.y > 1.5f) return point;
            // Some stair feet have no walkable floor right beside the gate, so try a little farther out too.
            foreach (var distance in new[] { .75f, 1.15f, 1.55f })
            {
                local.z = distance;
                if (NavMesh.SamplePosition(transform.TransformPoint(local), out var hit, .5f, NavMesh.AllAreas) &&
                    transform.InverseTransformPoint(hit.position).z >= .6f) return hit.position;
            }
            return point;
        }

        // ---------------- Building ----------------

        internal sealed class Parts
        {
            readonly Dictionary<Material, List<CombineInstance>> pieces = new();
            public void Add(Material material, Mesh mesh, Vector3 position, Vector3 scale, Quaternion rotation)
            {
                if (!pieces.TryGetValue(material, out var list)) pieces[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(position, rotation, scale) });
            }
            public void Box(Material material, Vector3 position, Vector3 size, float roll = 0) =>
                Add(material, Shape(PrimitiveType.Cube), position, size, Quaternion.Euler(0, 0, roll));
            public void Rod(Material material, Vector3 position, float radius, float length, float roll = 0) =>
                Add(material, Shape(PrimitiveType.Cylinder), position, new Vector3(radius * 2, length * .5f, radius * 2), Quaternion.Euler(0, 0, roll));
            public void Ball(Material material, Vector3 position, float radius) =>
                Add(material, Shape(PrimitiveType.Sphere), position, Vector3.one * radius * 2, Quaternion.identity);
            public void Into(Transform parent)
            {
                foreach (var pair in pieces)
                {
                    var part = new GameObject("Mesh");
                    part.transform.SetParent(parent, false);
                    var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                    part.AddComponent<MeshFilter>().sharedMesh = mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
                }
            }
        }

        internal static Mesh Shape(PrimitiveType type)
        {
            if (Shapes.TryGetValue(type, out var mesh) && mesh != null) return mesh;
            var temporary = GameObject.CreatePrimitive(type);
            Shapes[type] = mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            temporary.SetActive(false);
            Destroy(temporary);
            return mesh;
        }

        Transform Child(string name, Vector3 position, Transform parent = null)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent != null ? parent : transform, false);
            child.localPosition = position;
            return child;
        }

        static Material Paint(Material source, Color color, float metallic, float smoothness, Texture2D texture = null)
        {
            var material = new Material(source) { name = "Gate paint" };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetTexture("_BaseMap", texture);
            return material;
        }

        static Texture2D Grain(Color baseColor, Color other, bool streaks)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float noise = streaks ? Mathf.PerlinNoise(x * .19f, y * .018f) : Mathf.PerlinNoise(x * .07f, y * .07f);
                    float fine = Mathf.PerlinNoise(x * .45f + 7, y * (streaks ? .05f : .45f) + 3);
                    pixels[y * size + x] = Color.Lerp(baseColor, other, Mathf.Clamp01((noise * .7f + fine * .5f - .45f) * 2.2f));
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        void Build(Kind kind, Material source, bool wholeLevel, string words, TMP_Text label)
        {
            var iron = Paint(source, new Color(.12f, .14f, .16f), .7f, .45f);
            var steel = Paint(source, new Color(.55f, .59f, .62f), .75f, .5f);
            var frame = Paint(source, new Color(.27f, .32f, .35f), .3f, .35f);
            // A rusted lock marks a gate that cannot be opened in this level; brass marks one that can.
            var lockPaint = wholeLevel ? Paint(source, new Color(.42f, .22f, .13f), .4f, .15f) : Paint(source, new Color(.83f, .63f, .27f), .8f, .6f);
            var chainPaint = wholeLevel ? Paint(source, new Color(.45f, .30f, .22f), .5f, .2f) : steel;

            float height = kind == Kind.ChainLink ? RampGateHeight : Height;
            var surround = new Parts();
            foreach (var side in new[] { -1f, 1f }) surround.Box(frame, new Vector3(side * width * .5f, height * .5f, 0), new Vector3(.1f, height, .2f));
            surround.Box(frame, new Vector3(0, height + .06f, 0), new Vector3(width + .1f, .12f, .2f));
            surround.Into(transform);

            float lockX = 0, lockY = 1.35f;
            if (kind == Kind.Steel)
            {
                var rust = Paint(source, Color.white, .35f, .25f, Grain(new Color(.36f, .25f, .20f), new Color(.55f, .28f, .14f), false));
                var dark = Paint(source, new Color(.16f, .11f, .09f), .5f, .3f);
                var leaf = Child("Leaf", new Vector3(-width * .5f, 0, 0));
                var parts = new Parts();
                parts.Box(rust, new Vector3(width * .5f, Height * .5f, 0), new Vector3(width - .1f, Height - .04f, .09f));
                foreach (var y in new[] { .22f, 1.05f, 2.9f }) parts.Box(dark, new Vector3(width * .5f, y, .055f), new Vector3(width - .22f, .08f, .02f));
                for (float y = .25f; y < Height - .1f; y += .38f)
                    foreach (var x in new[] { .12f, width - .12f }) parts.Ball(dark, new Vector3(x, y, .06f), .028f);
                parts.Box(iron, new Vector3(width * .5f, 2.45f, .048f), new Vector3(.74f, .46f, .01f));
                for (int i = 0; i < 4; i++) parts.Rod(dark, new Vector3(width * .5f - .27f + i * .18f, 2.45f, .07f), .016f, .48f);
                parts.Box(steel, new Vector3(width - .3f, 1.45f, .09f), new Vector3(.24f, .06f, .06f));
                parts.Into(leaf);
                leaves.Add((leaf, -100f));
                lockX = width * .5f - .36f; lockY = 1.28f;
            }
            else
            {
                float half = width * .5f - .05f;
                Material planks = null, alternate = null;
                if (kind == Kind.Wood)
                {
                    planks = Paint(source, Color.white, 0, .2f, Grain(new Color(.40f, .26f, .15f), new Color(.24f, .15f, .08f), true));
                    alternate = Paint(source, new Color(.85f, .85f, .85f), 0, .2f, planks.GetTexture("_BaseMap") as Texture2D);
                }
                foreach (var side in new[] { -1f, 1f })
                {
                    var leaf = Child("Leaf", new Vector3(side * width * .5f, 0, 0));
                    var parts = new Parts();
                    float inward = -side;
                    if (kind == Kind.Grille)
                    {
                        foreach (var y in new[] { .2f, 1.55f, 2.9f }) parts.Box(iron, new Vector3(inward * (half * .5f + .03f), y, 0), new Vector3(half, .07f, .06f));
                        int bars = Mathf.Max(4, Mathf.RoundToInt(half / .16f));
                        for (int i = 0; i < bars; i++)
                        {
                            float x = inward * (.06f + i * (half - .06f) / (bars - 1));
                            parts.Rod(iron, new Vector3(x, 1.56f, 0), .018f, 3.0f);
                            parts.Box(iron, new Vector3(x, 3.09f, 0), new Vector3(.05f, .05f, .05f), 45);
                        }
                    }
                    else if (kind == Kind.ChainLink)
                    {
                        ChainLinkLeaf(parts, steel, inward, half, .14f, height - .1f);
                    }
                    else
                    {
                        int count = Mathf.Max(3, Mathf.RoundToInt(half / .24f));
                        for (int i = 0; i < count; i++)
                            parts.Box(i % 2 == 0 ? planks : alternate, new Vector3(inward * (.05f + (i + .5f) * half / count), Height * .5f, 0), new Vector3(half / count - .008f, Height - .04f, .08f));
                        parts.Box(steel, new Vector3(inward * (half - .14f), 1.45f, .08f), new Vector3(.06f, .3f, .06f));
                    }
                    parts.Into(leaf);
                    leaves.Add((leaf, side * 100f));
                }
                if (kind == Kind.Wood)
                {
                    var timber = Paint(source, new Color(1.3f, 1.15f, .95f), 0, .15f, planks.GetTexture("_BaseMap") as Texture2D);
                    int index = 0;
                    foreach (var (y, roll, z) in new[] { (2.2f, -8f, .11f), (1.95f, 9f, .15f), (.62f, 5f, .11f) })
                    {
                        var board = Child("Board", new Vector3(0, y, z));
                        var parts = new Parts();
                        parts.Add(timber, Shape(PrimitiveType.Cube), Vector3.zero, new Vector3(.22f, width + .15f, .045f), Quaternion.Euler(0, 0, 90));
                        foreach (var x in new[] { -width * .5f + .1f, width * .5f - .1f }) parts.Ball(iron, new Vector3(x, 0, .03f), .025f);
                        parts.Into(board);
                        board.localRotation = Quaternion.Euler(0, 0, roll);
                        Fall(board, new Vector3(0, .05f + index * .05f, .55f + index * .3f), Quaternion.Euler(90, 0, roll * 2.5f));
                        index++;
                    }
                }
            }

            // Chain, padlock and hanging sign fall together when the gate is unlocked.
            var chain = Child("Chain", new Vector3(lockX, lockY, kind == Kind.Wood ? .19f : .11f));
            var links = new Parts();
            float span = kind == Kind.Steel ? .46f : .6f;
            int total = Mathf.RoundToInt(span / .07f);
            for (int i = 0; i <= total; i++)
            {
                float u = i / (float)total * 2 - 1;
                links.Add(chainPaint, LinkMesh(), new Vector3(u * span * .5f, u * u * .1f - .04f, 0), Vector3.one,
                    Quaternion.Euler(i % 2 == 0 ? 0 : 70, 0, u * 20));
            }
            links.Rod(chainPaint, new Vector3(-.055f, -.11f, .02f), .014f, .1f);
            links.Rod(chainPaint, new Vector3(.055f, -.11f, .02f), .014f, .1f);
            links.Rod(chainPaint, new Vector3(0, -.065f, .02f), .014f, .11f, 90);
            links.Box(lockPaint, new Vector3(0, -.22f, .02f), new Vector3(.18f, .16f, .07f));
            links.Box(iron, new Vector3(0, -.23f, .058f), new Vector3(.022f, .055f, .006f));
            links.Into(chain);
            Sign(chain, words, label, wholeLevel, Paint(source, new Color(.82f, .78f, .68f), 0, .1f), chainPaint,
                new Vector3(-lockX * .5f, wholeLevel ? -.66f : -.56f, .06f));
            Fall(chain, new Vector3(lockX, .06f, .5f), Quaternion.Euler(-85, 0, 25));
        }

        // A tube frame filled with diagonal wire, drawn from the hinge toward "inward".
        static void ChainLinkLeaf(Parts parts, Material steel, float inward, float half, float low, float high)
        {
            foreach (var y in new[] { low, high }) parts.Rod(steel, new Vector3(inward * (half * .5f + .03f), y, 0), .035f, half, 90);
            foreach (var x in new[] { .05f, half }) parts.Rod(steel, new Vector3(inward * x, (low + high) * .5f, 0), .035f, high - low);
            foreach (var slope in new[] { 1f, -1f })
                for (float offset = -(high - low); offset < half; offset += .17f)
                {
                    // The 45 degree wire x = offset + t (or mirrored), clipped to the frame.
                    float from = Mathf.Max(0, -offset), to = Mathf.Min(high - low, half - .05f - offset);
                    if (to <= from) continue;
                    float x = offset + (from + to) * .5f + .05f;
                    float y = slope > 0 ? low + (from + to) * .5f : high - (from + to) * .5f;
                    parts.Box(steel, new Vector3(inward * x, y, 0), new Vector3((to - from) * 1.414f, .008f, .008f), 45 * slope * inward);
                }
        }

        // The evacuation gate keeps its collider, keypad and swing; only its flat panel is redrawn.
        static void DressExit(Transform hinge, Material source)
        {
            var panel = hinge.Find("Underground evacuation gate leaf");
            if (panel == null) return;
            panel.GetComponent<Renderer>().enabled = false;
            var steel = Paint(source, new Color(.55f, .59f, .62f), .75f, .5f);
            var mesh = new GameObject("Chain link").transform;
            mesh.SetParent(hinge, false);
            var parts = new Parts();
            ChainLinkLeaf(parts, steel, 1, 3.5f, .08f, 2.2f);
            parts.Into(mesh);
        }

        void Fall(Transform part, Vector3 to, Quaternion turnTo) => falls.Add((part, part.localPosition, to, part.localRotation, turnTo));

        void Sign(Transform parent, string words, TMP_Text label, bool wholeLevel, Material board, Material cord, Vector3 position)
        {
            var sign = Child("Sign", position, parent);
            float signWidth = Mathf.Min(width - .3f, wholeLevel ? 1.15f : .95f), signHeight = wholeLevel ? .42f : .24f;
            var parts = new Parts();
            parts.Box(board, Vector3.zero, new Vector3(signWidth, signHeight, .02f));
            parts.Rod(cord, new Vector3(0, signHeight * .5f + .08f, -.01f), .006f, .17f);
            parts.Into(sign);
            var text = Child("Words", new Vector3(0, 0, .014f), sign).gameObject.AddComponent<TextMeshPro>();
            text.font = label.font;
            text.text = Loc.Tr(words);
            text.color = new Color(.16f, .09f, .05f);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            // Shrink to fit instead of breaking a line in the middle of a phrase.
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSizeMin = .2f; text.fontSizeMax = 1.2f;
            text.rectTransform.sizeDelta = new Vector2(signWidth - .06f, signHeight - .04f);
            // TextMeshPro reads from behind its forward axis, so turn it toward the player.
            text.rectTransform.localRotation = Quaternion.Euler(0, 180, 0);
        }

        internal static Mesh LinkMesh()
        {
            if (linkMesh != null) return linkMesh;
            const int around = 14, tube = 6;
            var vertices = new Vector3[(around + 1) * (tube + 1)];
            var normals = new Vector3[vertices.Length];
            var triangles = new List<int>();
            for (int i = 0; i <= around; i++)
                for (int j = 0; j <= tube; j++)
                {
                    float a = i * Mathf.PI * 2 / around, b = j * Mathf.PI * 2 / tube;
                    var radial = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    int index = i * (tube + 1) + j;
                    normals[index] = radial * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                    vertices[index] = Vector3.Scale(radial * .047f, new Vector3(1, .75f, 1)) + normals[index] * .012f;
                    if (i == around || j == tube) continue;
                    int next = index + tube + 1;
                    triangles.AddRange(new[] { index, next, index + 1, index + 1, next, next + 1 });
                }
            linkMesh = new Mesh { name = "Chain link", vertices = vertices, normals = normals, uv = new Vector2[vertices.Length] };
            linkMesh.SetTriangles(triangles, 0);
            return linkMesh;
        }

        // ---------------- Behaviour ----------------

        void Rattle()
        {
            shake = .55f;
            speaker.PlayOneShot(rattleSound != null ? rattleSound : rattleSound = Metal("Gate rattle", .55f, new[] { 0f, .09f, .17f, .3f, .38f }, 24f), .7f);
        }

        void Start()
        {
            // A restored run may already have this gate unlocked.
            if (gate != null && !gate.activeSelf) { unlocked = true; opened = 1; Pose(); }
        }

        void Update()
        {
            if (gate == null) return;
            bool shouldBeOpen = !gate.activeSelf;
            if (shouldBeOpen != unlocked)
            {
                unlocked = shouldBeOpen;
                if (unlocked && Time.timeSinceLevelLoad < 1f) opened = 1;
                else if (unlocked) speaker.PlayOneShot(openSound != null ? openSound : openSound = Metal("Gate opening", 1.2f, new[] { 0f, .18f, .55f }, 5f), .8f);
            }
            if (!unlocked && patrols.Any(IsPassing))
            {
                if (Time.time >= passUntil)
                    speaker.PlayOneShot(clangSound != null ? clangSound : clangSound = Metal("Gate clang", .9f, new[] { 0f, .07f }, 6f), 1f);
                passUntil = Time.time + .8f;
            }
            opened = Mathf.MoveTowards(opened, unlocked ? 1 : 0, Time.deltaTime / 1.5f);
            passing = Mathf.MoveTowards(passing, !unlocked && Time.time < passUntil ? 1 : 0, Time.deltaTime / .3f);
            shake = Mathf.Max(0, shake - Time.deltaTime);
            Pose();
        }

        bool IsPassing(LevelOnePatrol patrol)
        {
            if (patrol == null) return false;
            var local = transform.InverseTransformPoint(patrol.transform.position);
            return Mathf.Abs(local.z) < .45f && Mathf.Abs(local.x) < width * .5f + .1f && local.y > -.8f && local.y < 1.5f;
        }

        void Pose()
        {
            float drop = Mathf.Clamp01(opened / .45f), swing = Mathf.Max(Mathf.SmoothStep(0, 1, (opened - .35f) / .65f), passing);
            float jitter = Mathf.Sin(shake * 70f) * shake;
            foreach (var (leaf, angle) in leaves)
                leaf.localRotation = Quaternion.Euler(0, angle * swing + jitter * 5f * Mathf.Sign(angle), 0);
            foreach (var (part, from, to, turnFrom, turnTo) in falls)
            {
                var position = Vector3.Lerp(from, to, drop);
                position.y = Mathf.Lerp(from.y, to.y, drop * drop);
                part.localPosition = position + Vector3.right * jitter * .06f;
                part.localRotation = Quaternion.Slerp(turnFrom, turnTo, drop * drop);
                // Whoever walks through has a key: the chain is out of the way while they pass.
                part.gameObject.SetActive(passing <= .01f);
            }
        }

        // Short metallic strikes made from a few clashing tones and noise.
        internal static AudioClip Metal(string name, float seconds, float[] strikes, float decay)
        {
            var samples = new float[Mathf.CeilToInt(22050 * seconds)];
            var random = new System.Random(name.Length * 97);
            var tones = new[] { 523f, 1187f, 1741f, 2633f };
            foreach (var strike in strikes)
                for (int i = Mathf.RoundToInt(strike * 22050); i < samples.Length; i++)
                {
                    float t = i / 22050f - strike, envelope = Mathf.Exp(-t * decay);
                    float ring = 0;
                    for (int k = 0; k < tones.Length; k++) ring += Mathf.Sin(2 * Mathf.PI * tones[k] * t + k) / (k + 2);
                    samples[i] += (ring * .22f + (float)(random.NextDouble() * 2 - 1) * Mathf.Exp(-t * 40f) * .35f) * envelope;
                }
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(samples[i], -1, 1);
            var clip = AudioClip.Create(name, samples.Length, 1, 22050, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
