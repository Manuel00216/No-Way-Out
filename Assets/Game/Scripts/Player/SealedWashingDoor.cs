using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    // The washing area leads nowhere, so each level seals it when it loads: a rusted door with a
    // fogged porthole, nailed planks, a chain and padlock, a leak and warm light under the gap.
    // Water runs behind it until the player comes close. After they try the door and turn away,
    // something knocks twice and the light goes out.
    public sealed class SealedWashingDoor : Interactable
    {
        const float Height = 2.32f;
        static AudioClip waterSound, rattleSound, knockSound;

        AudioSource water, speaker;
        GameObject glow;
        float knockAt = -1;
        bool tried, knocked;

        public override string Prompt => "Try the door";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Seal;
            SceneManager.sceneLoaded += Seal;
        }

        static void Seal(Scene scene, LoadSceneMode mode)
        {
            if (FindFirstObjectByType<LevelOneGame>() == null) return;
            var doorway = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .FirstOrDefault(part => part.name == "Door_washing");
            if (doorway != null) Build(doorway);
        }

        static void Build(Transform doorway)
        {
            var jambs = doorway.Cast<Transform>().Where(part => part.name == "DoorJamb").ToArray();
            var label = doorway.GetComponentInChildren<TMP_Text>(true);
            if (jambs.Length != 2 || label == null) return;
            var centre = (jambs[0].position + jambs[1].position) * .5f;
            centre.y = 0;
            var width = Vector3.Distance(jambs[0].position, jambs[1].position) - .06f;
            // The sign hangs on the corridor side, so the door faces the same way.
            var facing = Vector3.Cross(jambs[1].position - jambs[0].position, Vector3.up).normalized;
            if (Vector3.Dot(facing, label.transform.position - centre) < 0) facing = -facing;

            var door = new GameObject("Sealed washing door");
            door.transform.SetPositionAndRotation(centre, Quaternion.LookRotation(facing));
            var solid = door.AddComponent<BoxCollider>();
            solid.center = new Vector3(0, Height * .5f, 0);
            solid.size = new Vector3(width, Height, .12f);
            var obstacle = door.AddComponent<NavMeshObstacle>();
            obstacle.center = solid.center;
            obstacle.size = new Vector3(width, Height, .5f);
            obstacle.carving = true;

            var sealedDoor = door.AddComponent<SealedWashingDoor>();
            sealedDoor.Dress(width, jambs[0].GetComponent<Renderer>().sharedMaterial);

            // The sign has slipped and lost some paint.
            label.transform.Rotate(0, 0, 3.5f, Space.Self);
            label.text = "WASHING AR<alpha=#38>E<alpha=#FF>A";
        }

        void Dress(float width, Material source)
        {
            var paint = Paint(source, Color.white, .35f, .3f, RustedPaint());
            var dark = Paint(source, new Color(.09f, .07f, .06f), .5f, .25f);
            var iron = Paint(source, new Color(.42f, .45f, .46f), .75f, .45f);
            var timber = Paint(source, new Color(.30f, .21f, .13f), 0, .12f);
            var fog = Paint(source, new Color(.27f, .37f, .35f), .1f, .75f);
            var print = Paint(source, new Color(.82f, .88f, .82f), 0, .2f);
            var brass = Paint(source, new Color(.55f, .42f, .18f), .8f, .5f);
            var wet = Paint(source, new Color(.04f, .07f, .09f), .2f, .95f);

            var parts = new GateVisual.Parts();
            var disc = Quaternion.Euler(90, 0, 0);
            var cylinder = GateVisual.Shape(PrimitiveType.Cylinder);
            parts.Box(paint, new Vector3(0, Height * .5f, 0), new Vector3(width, Height, .08f));

            // Porthole, cracks and a handprint pressed from the inside.
            var window = new Vector3(0, 1.68f, 0);
            parts.Add(dark, cylinder, window + Vector3.forward * .045f, new Vector3(.46f, .012f, .46f), disc);
            parts.Add(fog, cylinder, window + Vector3.forward * .056f, new Vector3(.36f, .006f, .36f), disc);
            parts.Add(print, cylinder, window + new Vector3(0, -.04f, .064f), new Vector3(.09f, .002f, .1f), disc);
            for (int finger = 0; finger < 4; finger++)
            {
                float lean = (finger - 1.5f) * 11;
                var from = window + new Vector3(0, -.02f, .064f);
                parts.Box(print, from + Quaternion.Euler(0, 0, -lean) * Vector3.up * .078f, new Vector3(.018f, .082f, .003f), -lean);
            }
            parts.Box(print, window + new Vector3(-.07f, -.035f, .064f), new Vector3(.018f, .07f, .003f), 55);
            parts.Box(dark, window + new Vector3(.05f, .06f, .066f), new Vector3(.2f, .004f, .002f), 38);
            parts.Box(dark, window + new Vector3(.09f, .02f, .066f), new Vector3(.12f, .004f, .002f), -22);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                parts.Ball(iron, window + new Vector3(Mathf.Cos(angle) * .2f, Mathf.Sin(angle) * .2f, .058f), .014f);
            }

            // Two planks nailed across from the corridor side.
            foreach (var (y, roll) in new[] { (1.27f, 6f), (.4f, -5f) })
            {
                parts.Box(timber, new Vector3(0, y, .08f), new Vector3(width + .14f, .17f, .045f), roll);
                foreach (var side in new[] { -1f, 1f })
                {
                    float x = side * (width * .5f - .06f);
                    parts.Ball(iron, new Vector3(x, y + Mathf.Tan(roll * Mathf.Deg2Rad) * x, .108f), .018f);
                }
            }

            // Crossed chain and padlock.
            var link = GateVisual.LinkMesh();
            const int links = 18;
            foreach (var side in new[] { -1f, 1f })
                for (int i = 0; i <= links; i++)
                {
                    float u = i / (float)links * 2 - 1;
                    var at = new Vector3(u * width * .5f, .84f + side * u * .22f, .115f);
                    float slope = Mathf.Atan2(side * .22f, width * .5f) * Mathf.Rad2Deg;
                    parts.Add(iron, link, at, Vector3.one, Quaternion.Euler(i % 2 == 0 ? 0 : 70, 0, slope));
                }
            parts.Rod(iron, new Vector3(-.045f, .81f, .14f), .012f, .1f);
            parts.Rod(iron, new Vector3(.045f, .81f, .14f), .012f, .1f);
            parts.Rod(iron, new Vector3(0, .86f, .14f), .012f, .1f, 90);
            parts.Box(brass, new Vector3(0, .71f, .14f), new Vector3(.17f, .15f, .06f));
            parts.Box(dark, new Vector3(0, .7f, .172f), new Vector3(.022f, .05f, .004f));

            // Water leaking out from under the door.
            // (x, distance from the door, width, depth, turn) of the overlapping splashes.
            foreach (var (x, z, across, deep, turn) in new[] { (-.2f, .17f, .74f, .3f, 4f), (.26f, .22f, .62f, .36f, -12f),
                (.05f, .36f, .46f, .3f, 28f), (.3f, .45f, .22f, .2f, -35f), (-.3f, .62f, .15f, .22f, 40f), (-.36f, .84f, .09f, .12f, 0f) })
                parts.Add(wet, cylinder, new Vector3(x, .006f + turn * .00001f, z), new Vector3(across, .003f, deep), Quaternion.Euler(0, turn, 0));
            parts.Into(transform);

            BuildGlow(width, source);
            water = Speaker(waterSound != null ? waterSound : waterSound = Water(), 9);
            water.loop = true;
            water.volume = .5f;
            water.Play();
            speaker = Speaker(null, 18);
        }

        // The only warm colour in the corridor: a line of light in the gap at the floor.
        void BuildGlow(float width, Material source)
        {
            glow = new GameObject("Light under the door");
            glow.transform.SetParent(transform, false);
            var warm = new Color(1f, .68f, .3f);
            var lens = gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>(true))
                .FirstOrDefault(part => part.name.EndsWith("Lens", System.StringComparison.Ordinal));
            var shine = Paint(lens != null ? lens.sharedMaterial : source, warm, 0, 0);
            shine.EnableKeyword("_EMISSION");
            shine.SetColor("_EmissionColor", warm * 1.6f);
            var parts = new GateVisual.Parts();
            parts.Box(shine, new Vector3(0, .018f, .043f), new Vector3(width - .08f, .022f, .008f));
            parts.Into(glow.transform);
            var light = new GameObject("Spill").AddComponent<Light>();
            light.transform.SetParent(glow.transform, false);
            light.transform.localPosition = new Vector3(0, .1f, .22f);
            light.type = LightType.Point;
            light.color = warm;
            light.intensity = .55f;
            light.range = 1.5f;
        }

        protected override void PerformInteraction(PlayerInventory inventory)
        {
            speaker.PlayOneShot(rattleSound != null ? rattleSound :
                rattleSound = GateVisual.Metal("Washing chain", .55f, new[] { 0f, .09f, .17f, .3f, .38f }, 24f), .7f);
            FindFirstObjectByType<ExplorationHUD>()?.SetMessage("It's locked from this side.");
            tried = true;
        }

        void Update()
        {
            var view = Camera.main;
            if (view == null || water == null) return;
            var offset = transform.position - view.transform.position;
            offset.y = 0;
            // Only someone on the corridor side of the door, on this floor, counts as close.
            bool sameFloor = Mathf.Abs(view.transform.position.y - transform.position.y - 1.6f) < 1.4f;
            float distance = sameFloor ? offset.magnitude : 100;

            bool flowing = !knocked && !tried && distance > 2.2f;
            water.volume = Mathf.MoveTowards(water.volume, flowing ? .5f : 0, Time.deltaTime * (flowing ? .25f : 3f));

            if (!tried || knocked) return;
            var forward = view.transform.forward;
            forward.y = 0;
            bool turnedAway = Vector3.Dot(forward.normalized, offset.normalized) < .2f || distance > 3.5f;
            if (knockAt < 0 && turnedAway) knockAt = Time.time + .6f;
            if (knockAt < 0 || Time.time < knockAt) return;
            knocked = true;
            speaker.PlayOneShot(knockSound != null ? knockSound : knockSound = Knocks(), 1f);
            glow.SetActive(false);
        }

        AudioSource Speaker(AudioClip clip, float reach)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.spatialBlend = 1;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.5f;
            source.maxDistance = reach;
            source.playOnAwake = false;
            return source;
        }

        static Material Paint(Material source, Color color, float metallic, float smoothness, Texture2D texture = null)
        {
            var material = new Material(source) { name = "Washing door paint" };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.SetTexture("_BaseMap", texture);
            return material;
        }

        // Grey-green paint with rust creeping up from the floor and a few runs from the top.
        static Texture2D RustedPaint()
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true) { wrapMode = TextureWrapMode.Clamp };
            var paint = new Color(.24f, .31f, .29f);
            var rust = new Color(.30f, .16f, .09f);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float up = y / (float)size;
                    float blot = Mathf.PerlinNoise(x * .045f, y * .045f) * .65f + Mathf.PerlinNoise(x * .17f + 9, y * .17f) * .35f;
                    float creep = Mathf.Clamp01((.36f + (blot - .5f) * .55f - up) * 9);
                    float run = Mathf.Clamp01((Mathf.PerlinNoise(x * .11f + 3, y * .006f) - .64f) * 7) * Mathf.Clamp01(up * 1.6f - .5f);
                    float wear = .82f + Mathf.PerlinNoise(x * .3f, y * .3f) * .3f;
                    pixels[y * size + x] = Color.Lerp(paint, rust, Mathf.Max(creep, run * .8f)) * wear;
                }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        // A tap left running into a basin: soft hiss with irregular drips. Loops over four seconds.
        static AudioClip Water()
        {
            const int rate = 22050;
            var samples = new float[rate * 4];
            var random = new System.Random(41);
            float low = 0, lower = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float noise = (float)(random.NextDouble() * 2 - 1);
                low += (noise - low) * .28f;
                lower += (low - lower) * .06f;
                samples[i] = (low - lower) * .22f;
            }
            foreach (var start in new[] { .35f, 1.1f, 1.72f, 2.6f, 3.4f })
                for (int i = 0; i < rate / 8; i++)
                {
                    float t = i / (float)rate;
                    samples[Mathf.RoundToInt(start * rate) + i] += Mathf.Sin(2 * Mathf.PI * (900 * t + 2600 * t * t)) * Mathf.Exp(-t * 38) * .35f;
                }
            var clip = AudioClip.Create("Washing area water", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // Two slow, heavy knocks on a steel door.
        static AudioClip Knocks()
        {
            const int rate = 22050;
            var samples = new float[Mathf.RoundToInt(rate * 1.7f)];
            var random = new System.Random(13);
            foreach (var start in new[] { 0f, .75f })
                for (int i = Mathf.RoundToInt(start * rate); i < samples.Length; i++)
                {
                    float t = i / (float)rate - start;
                    float thud = Mathf.Sin(2 * Mathf.PI * 72 * t) * Mathf.Exp(-t * 11) + Mathf.Sin(2 * Mathf.PI * 191 * t) * Mathf.Exp(-t * 17) * .45f;
                    samples[i] = Mathf.Clamp(samples[i] + thud * .8f + (float)(random.NextDouble() * 2 - 1) * Mathf.Exp(-t * 90) * .4f, -1, 1);
                }
            var clip = AudioClip.Create("Washing area knocks", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
