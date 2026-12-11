using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowHalls
{
    // The film after Level 5: your car leaves the basement, breaks the gate and drives into the morning.
    // It is staged live in the real school, like the opening film, and can be skipped.
    public sealed partial class CarEnding : MonoBehaviour
    {
        enum Part { Wide, Key, Lamps, Dies, Behind, Scare, Pray, Roar, Ramp, Horn, Gate, Away, LookBack, Dark, Morning, Hero }
        // Every cut sits on the music: its big hits are at 0.56, 9.28, 13.8, 18.02, 23.18 and 35.44 seconds.
        static readonly float[] Starts = { 0f, 5.14f, 7.1f, 9.28f, 11.6f, 13.8f, 15.6f, 18.02f, 19.66f, 21.58f, 22.45f, 24.56f, 25.66f, 27.62f, 31.5f, 35.44f };
        static readonly float[] Hits = { .56f, 13.8f, 18.02f, 23.18f, 35.44f };
        static readonly float[] Beats = { 27.62f, 28.08f, 28.66f, 29.1f, 30.3f };
        const float Impact = 23.18f, SlowUntil = 24.56f, CreditsAt = 40.2f, Length = 48f;
        static readonly string[] Team = { "Alexandria Nicole Carlos", "Ferdinand Fuentebella", "Manuel Brillantes",
            "Mickaela Rizza Hernandez", "Rencie Maeh Gervacio" };
        const float Basement = -2.85f, RampTop = 18.3f, RampFoot = 25.45f, Ahead = 2.1f;

        // Where the car goes, seen from above (x, z).
        static readonly Vector2[] Route =
        {
            new Vector2(2.18f, 37f), new Vector2(2.18f, 31f), new Vector2(2.18f, 25.4f), new Vector2(2.18f, 18.3f),
            new Vector2(2.5f, 13f), new Vector2(3.9f, 5f), new Vector2(4.7f, -3f), new Vector2(4.7f, -12.6f),
            new Vector2(4.8f, -18f), new Vector2(6.8f, -22.4f), new Vector2(11.5f, -24.8f), new Vector2(20f, -25f),
            new Vector2(45f, -25f), new Vector2(75f, -25f), new Vector2(110f, -25f),
        };

        sealed class Runner
        {
            public Transform body;
            public Animator animator;
            public Vector3 to;
            public float speed, wait, lean;
            public Transform head;
            public Quaternion rest;
        }

        struct Spark
        {
            public Transform piece;
            public Vector3 velocity;
            public float life, size;
        }

        // Set by the main menu: Level 5 then loads only to show this film.
        public static bool Previewing;
        static CarEnding current;
        static int closedFrame = -10;
        public static CarEnding Current => current;
        // The game's own keys stay quiet while the film is on, and for the frame that ends it.
        public static bool Playing => current != null || Time.frameCount <= closedFrame + 1;

        FirstPersonMotor player;
        Action finished;
        Part part;
        float time, now, captionLeft, travelled, headlight = -1f, shake, sinceCrash;
        bool started;
        Vector3 chainSpeed = new Vector3(1.8f, 3.5f, -6f);
        bool done, held, tagalog, crashed;
        readonly HashSet<string> fired = new HashSet<string>();

        Camera view;
        Light fill, dawn, flash;
        Canvas canvas;
        Image black;
        TextMeshProUGUI caption, title, below, hint, credits;
        Image shade;
        readonly Transform[] flares = new Transform[2];
        AudioSource music, wind, engine, effects, voice;
        AudioClip crank, stall, motor, crash, door, crackle, horn, heart;
        VolumeProfile profile;
        ColorAdjustments colour;

        Transform set, car, friend, seat, sun, glow, moon, gateLeft, gateRight, gateChain;
        readonly Transform[] wheels = new Transform[4];
        readonly List<Light> beams = new List<Light>();
        Material beamFace, tailFace, sparkFace;
        CharacterFigure walker, rider;
        readonly List<Runner> runners = new List<Runner>();
        Spark[] sparks;
        int nextSpark;
        float walkTime, runTime;
        Vector3 chainMiddle;

        readonly List<Vector2> samples = new List<Vector2>();
        readonly List<float> lengths = new List<float>();
        float parked, rampOut, gateAt, roadEast, roadEnd;

        Mesh cube, cylinder, sphere;
        Material lit, glowing;
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();

        readonly List<Canvas> hiddenScreens = new List<Canvas>();
        readonly List<Renderer> hiddenParts = new List<Renderer>();
        readonly List<Light> hiddenLights = new List<Light>();
        readonly List<AudioSource> muted = new List<AudioSource>();
        List<Light> schoolLights = new List<Light>();
        Color fogColour, skyLight, sideLight, groundLight;
        float fogDensity;

        public int ShotNumber => (int)part + 1;
        public float Clock => now;

        public static CarEnding Play(FirstPersonMotor player, Action finished)
        {
            var film = new GameObject("Car ending").AddComponent<CarEnding>();
            current = film;
            film.player = player;
            film.finished = finished;
            film.Begin();
            return film;
        }

        void Begin()
        {
            tagalog = HudKit.T("en", "tl") == "tl";
            player.Restrained = true;
            fogColour = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            skyLight = RenderSettings.ambientSkyColor;
            sideLight = RenderSettings.ambientEquatorColor;
            groundLight = RenderSettings.ambientGroundColor;
            ClearStage();
            Survey();
            set = new GameObject("Car ending set").transform;
            lit = Resources.Load<Material>("Street/Lit");
            glowing = Resources.Load<Material>("Street/Glow");
            cube = Primitive(PrimitiveType.Cube);
            cylinder = Primitive(PrimitiveType.Cylinder);
            sphere = Primitive(PrimitiveType.Sphere);
            BuildCar();
            BuildPeople();
            BuildEffects();
            BuildCamera();
            BuildScreen();
            BuildSound();
            BuildLook();
            Enter(Part.Wide);
            Drive(0f);
        }

        // ----- getting the school ready

        void ClearStage()
        {
            foreach (var screen in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (screen.enabled) { hiddenScreens.Add(screen); screen.enabled = false; }
            // The run is over: the real hunters and the following Ferdie leave the stage.
            foreach (var patrol in FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None)) patrol.gameObject.SetActive(false);
            foreach (var follower in FindObjectsByType<FriendFollower>(FindObjectsSortMode.None)) follower.gameObject.SetActive(false);
            foreach (var skin in player.GetComponentsInChildren<Renderer>())
                if (skin.enabled) { hiddenParts.Add(skin); skin.enabled = false; }
            foreach (var lamp in player.GetComponentsInChildren<Light>())
                if (lamp.enabled) { hiddenLights.Add(lamp); lamp.enabled = false; }
            foreach (var source in player.GetComponentsInChildren<AudioSource>())
                if (!source.mute) { muted.Add(source); source.mute = true; }

            // The ramp's gate is still shut when the film is watched from the menu.
            var leaf = GameObject.Find("Underground evacuation gate leaf");
            if (leaf != null) leaf.transform.parent.gameObject.SetActive(false);

            var street = FindFirstObjectByType<StreetScenery>();
            if (street != null)
            {
                gateLeft = street.GateLeft;
                gateRight = street.GateRight;
                gateChain = street.GateChain;
                moon = street.transform.Find("moon");
                // Nobody stands where the car is about to drive.
                foreach (Transform child in street.transform)
                    if (child.name == "Street cannibal" && child.position.z > -27f && child.position.z < -12f &&
                        child.position.x > 0f && child.position.x < 12f) child.gameObject.SetActive(false);
            }
        }

        void Survey()
        {
            for (int i = 0; i < Route.Length - 1; i++)
            {
                Vector2 a = Route[Mathf.Max(0, i - 1)], b = Route[i], c = Route[i + 1], d = Route[Mathf.Min(Route.Length - 1, i + 2)];
                for (int k = 0; k < 24; k++)
                {
                    float t = k / 24f, t2 = t * t, t3 = t2 * t;
                    samples.Add(.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
                }
            }
            samples.Add(Route[Route.Length - 1]);
            lengths.Add(0f);
            for (int i = 1; i < samples.Count; i++) lengths.Add(lengths[i - 1] + Vector2.Distance(samples[i - 1], samples[i]));
            parked = Mark(2.18f, 31f);
            rampOut = Mark(2.18f, RampTop);
            gateAt = Mark(4.7f, -12.6f);
            roadEast = Mark(20f, -25f);
            roadEnd = Mark(100f, -25f);
        }

        float Mark(float x, float z)
        {
            var at = new Vector2(x, z);
            int best = 0;
            for (int i = 1; i < samples.Count; i++)
                if ((samples[i] - at).sqrMagnitude < (samples[best] - at).sqrMagnitude) best = i;
            return lengths[best];
        }

        Vector3 OnRoute(float along)
        {
            int i = lengths.BinarySearch(along);
            if (i < 0) i = ~i;
            i = Mathf.Clamp(i, 1, samples.Count - 1);
            var p = Vector2.Lerp(samples[i - 1], samples[i], Mathf.InverseLerp(lengths[i - 1], lengths[i], along));
            float height = p.x < 5f && p.y > RampTop && p.y < 45f ? Mathf.Lerp(0f, Basement, Mathf.InverseLerp(RampTop, RampFoot, p.y)) : 0f;
            return new Vector3(p.x, height, p.y);
        }

        void PlaceCar(float along)
        {
            Vector3 front = OnRoute(along + 1.32f), back = OnRoute(along - 1.32f);
            car.SetPositionAndRotation((front + back) * .5f, Quaternion.LookRotation(front - back));
            travelled = along;
            // It leaves the top of the ramp for a moment.
            float air = Mathf.InverseLerp(rampOut + .2f, rampOut + 4.4f, along);
            if (air > 0f && air < 1f)
            {
                car.position += Vector3.up * (.42f * Mathf.Sin(air * Mathf.PI));
                car.rotation *= Quaternion.Euler(-7f * Mathf.Sin(air * 2f * Mathf.PI), 0f, 0f);
            }
            steer = Mathf.Clamp(Vector3.SignedAngle(Flat(front - back), Flat(OnRoute(along + 3.8f) - front), Vector3.up), -26f, 26f);
            var spin = Quaternion.Euler(along / .34f * Mathf.Rad2Deg, 0f, 0f);
            for (int i = 0; i < wheels.Length; i++)
                wheels[i].localRotation = (i % 2 == 1 ? Quaternion.Euler(0f, steer, 0f) : Quaternion.Euler(extraSpin, 0f, 0f)) * spin;
        }

        // ----- the car, Ferdie and the hunters

        static Mesh Primitive(PrimitiveType type)
        {
            var temporary = GameObject.CreatePrimitive(type);
            var mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            temporary.SetActive(false);
            Destroy(temporary);
            return mesh;
        }

        Material Paint(string hex, float smooth = .2f)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            var material = new Material(lit) { color = color };
            material.SetFloat("_Smoothness", smooth);
            made.Add(material);
            return material;
        }

        Material Shine(Color emission)
        {
            var material = new Material(glowing) { color = Color.black };
            material.SetColor("_EmissionColor", emission);
            made.Add(material);
            return material;
        }

        Transform Group(string name, Transform parent, Vector3 at)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = at;
            return group;
        }

        Transform Piece(Transform parent, Mesh mesh, Vector3 at, Quaternion turn, Vector3 size, Material material)
        {
            var piece = new GameObject("piece").transform;
            piece.SetParent(parent, false);
            piece.localPosition = at;
            piece.localRotation = turn;
            piece.localScale = size;
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return piece;
        }

        Transform Box(Transform parent, float x, float y, float z, float w, float h, float d, Material material) =>
            Piece(parent, cube, new Vector3(x, y, z), Quaternion.identity, new Vector3(w, h, d), material);

        void Bar(Transform parent, Vector3 a, Vector3 b, float thick, Material material) =>
            Piece(parent, cube, (a + b) * .5f, Quaternion.LookRotation(b - a), new Vector3(thick, thick, Vector3.Distance(a, b)), material);

        // A flat pane seen from one side only, so the driver looks straight out through it.
        void Pane(Transform parent, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Material material)
        {
            var mesh = new Mesh();
            mesh.vertices = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f ? new[] { a, b, c, d } : new[] { a, d, c, b };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            made.Add(mesh);
            Piece(parent, mesh, Vector3.zero, Quaternion.identity, Vector3.one, material);
        }

        // His likeness when this computer has it; a plain figure otherwise.
        CharacterFigure Figure(Transform holder)
        {
            var figure = CharacterFigure.Friend(holder);
            if (figure != null) return figure;
            Piece(holder, sphere, new Vector3(0f, 1.6f, 0f), Quaternion.identity, new Vector3(.23f, .26f, .23f), Paint("#b8855f"));
            Piece(holder, cube, new Vector3(0f, 1.2f, 0f), Quaternion.identity, new Vector3(.4f, .55f, .24f), Paint("#9ea3a8"));
            Piece(holder, cube, new Vector3(0f, .48f, 0f), Quaternion.identity, new Vector3(.34f, .92f, .2f), Paint("#33353b"));
            return null;
        }

        Runner Hunter(int who, Vector3 from, Vector3 to, float speed, float wait = 0f)
        {
            var cast = Resources.Load<LurkerCast>("LurkerCast");
            if (cast == null || cast.characters.Length == 0) return null;
            var prefab = cast.characters[who % cast.characters.Length];
            if (prefab == null) return null;
            var body = Instantiate(prefab, from, Quaternion.LookRotation(Flat(to - from)), set);
            foreach (var driver in body.GetComponentsInChildren<CannibalAnimationDriver>()) Destroy(driver);
            var animator = body.GetComponentInChildren<Animator>();
            if (animator != null) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            var runner = new Runner { body = body.transform, animator = animator, to = to, speed = speed, wait = wait };
            runners.Add(runner);
            return runner;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Run(float step)
        {
            foreach (var runner in runners)
            {
                if (runner.body == null) continue;
                bool going = time >= runner.wait && (runner.to - runner.body.position).sqrMagnitude > .04f;
                if (going)
                {
                    var heading = Flat(runner.to - runner.body.position);
                    if (heading.sqrMagnitude > .01f) runner.body.rotation = Quaternion.LookRotation(heading);
                    runner.body.position = Vector3.MoveTowards(runner.body.position, runner.to, runner.speed * step);
                }
                if (runner.lean > 0f)
                    runner.body.rotation = Quaternion.Euler(0f, runner.body.eulerAngles.y, 0f) * Quaternion.Euler(runner.lean, 0f, 0f);
                if (runner.animator != null) runner.animator.SetFloat("Speed", going ? runner.speed : 0f);
            }
        }

        void BuildEffects()
        {
            sparkFace = Shine(new Color(5f, 2.3f, .4f));
            sparks = new Spark[90];
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i].piece = Box(set, 0f, -50f, 0f, .1f, .1f, .1f, sparkFace);
                sparks[i].piece.gameObject.SetActive(false);
            }
            flash = Group("flash", set, Vector3.zero).gameObject.AddComponent<Light>();
            flash.type = LightType.Point;
            flash.intensity = 0f;
            flash.range = 34f;
            flash.color = new Color(.7f, .85f, 1f);

            dawn = Group("dawn", set, Vector3.zero).gameObject.AddComponent<Light>();
            dawn.type = LightType.Directional;
            dawn.color = new Color(1f, .66f, .4f);
            dawn.intensity = 0f;
            dawn.transform.rotation = Quaternion.LookRotation(new Vector3(-1f, -.3f, .25f));
            sun = Disc("sun", new Color(1f, .93f, .68f), .5f);
            for (int i = 0; i < flares.Length; i++) flares[i] = Disc("flare", new Color(1f, .94f, .76f, .75f), .05f);
            glow = Disc("sun glow", new Color(1f, .56f, .25f, .75f), 0f);
        }

        Transform Disc(string name, Color colourOf, float solid)
        {
            var picture = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++)
                for (int x = 0; x < 128; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 64f)) / 64f;
                    float alpha = d < solid ? 1f : Mathf.Pow(Mathf.Clamp01(1f - d), 2.2f) * .8f;
                    picture.SetPixel(x, y, new Color(colourOf.r, colourOf.g, colourOf.b, alpha * colourOf.a));
                }
            picture.Apply();
            var sprite = Sprite.Create(picture, new Rect(0, 0, 128, 128), new Vector2(.5f, .5f), 128f);
            made.Add(picture);
            made.Add(sprite);
            var disc = Group(name, set, Vector3.zero);
            disc.gameObject.AddComponent<SpriteRenderer>().sprite = sprite;
            disc.gameObject.SetActive(false);
            return disc;
        }

        void Burst(Vector3 at, int count, float force, float size = 1f)
        {
            for (int i = 0; i < count; i++)
            {
                nextSpark = (nextSpark + 1) % sparks.Length;
                var spark = sparks[nextSpark];
                spark.life = UnityEngine.Random.Range(.35f, .9f);
                spark.size = size;
                spark.velocity = UnityEngine.Random.onUnitSphere * force + Vector3.up * force * .5f;
                spark.piece.position = at + UnityEngine.Random.insideUnitSphere * .5f;
                spark.piece.gameObject.SetActive(true);
                sparks[nextSpark] = spark;
            }
        }

        void FlySparks(float step)
        {
            for (int i = 0; i < sparks.Length; i++)
            {
                if (sparks[i].life <= 0f) continue;
                sparks[i].life -= step;
                sparks[i].velocity += Vector3.down * 9f * step;
                var piece = sparks[i].piece;
                piece.position += sparks[i].velocity * step;
                // A streak along the way it flies, thinning as it dies.
                float speed = sparks[i].velocity.magnitude;
                if (speed > .01f) piece.rotation = Quaternion.LookRotation(sparks[i].velocity);
                float thin = .022f * sparks[i].size * Mathf.Clamp01(sparks[i].life * 4f);
                piece.localScale = new Vector3(thin, thin, Mathf.Clamp(speed * .045f, .05f, .34f) * sparks[i].size);
                if (sparks[i].life <= 0f) sparks[i].piece.gameObject.SetActive(false);
            }
        }

        // ----- camera, words and sound

        void BuildCamera()
        {
            view = new GameObject("Ending camera").AddComponent<Camera>();
            view.transform.SetParent(set, false);
            var main = Camera.main;
            if (main != null) view.CopyFrom(main);
            view.depth = 50;
            view.nearClipPlane = .03f;
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 1f; bloom.threshold.value = .9f; bloom.scatter.value = .7f;
            colour = profile.Add<ColorAdjustments>(true);
            colour.postExposure.value = .55f; colour.contrast.value = 16f; colour.saturation.value = -10f;
            colour.colorFilter.value = new Color(.92f, 1f, .98f);
            var edge = profile.Add<Vignette>(true);
            edge.intensity.value = .36f; edge.smoothness.value = .45f;
            profile.Add<FilmGrain>(true).intensity.value = .3f;
            var volume = set.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 60;
            volume.profile = profile;
            fill = new GameObject("Ending light").AddComponent<Light>();
            fill.transform.SetParent(view.transform, false);
            fill.type = LightType.Point;
            fill.color = new Color(.6f, .75f, .9f);
            fill.range = 11f;
        }

        void BuildScreen()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            black = HudKit.Box("Fade", transform, Color.black);
            HudKit.Stretch(black.rectTransform);
            foreach (var top in new[] { true, false })
            {
                var bar = HudKit.Box("Bar", transform, Color.black).rectTransform;
                bar.anchorMin = new Vector2(0, top ? 1 : 0);
                bar.anchorMax = new Vector2(1, top ? 1 : 0);
                bar.pivot = new Vector2(.5f, top ? 1 : 0);
                bar.sizeDelta = new Vector2(0, 90);
                bar.anchoredPosition = Vector2.zero;
            }
            shade = HudKit.Box("Shade", transform, Color.clear);
            HudKit.Stretch(shade.rectTransform);
            caption = HudKit.Label(transform, string.Empty, 22, HudKit.Paper);
            caption.alignment = TextAlignmentOptions.Center;
            HudKit.Place(caption.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(1100, 40));
            title = HudKit.Title(transform, HudKit.T("YOU BOTH MADE IT OUT", "NAKALABAS KAYONG DALAWA"), tagalog ? 58 : 68, HudKit.Paper);
            title.alignment = TextAlignmentOptions.Center;
            title.characterSpacing = 8f;
            HudKit.Place(title.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(1240, 100));
            title.alpha = 0f;
            below = HudKit.Label(transform, HudKit.T("THE END", "WAKAS"), 24, HudKit.Paper);
            below.alignment = TextAlignmentOptions.Center;
            below.characterSpacing = 30f;
            HudKit.Place(below.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 54), new Vector2(900, 34));
            below.alpha = 0f;
            credits = HudKit.Label(transform, "<size=44>NO WAY OUT</size>\n\n<size=18><color=#c9a45c>" +
                HudKit.T("DEVELOPMENT TEAM", "MGA LUMIKHA") + "</color></size>\n" + string.Join("\n", Team) + "\n\n<size=18>" +
                HudKit.T("Thank you for playing", "Salamat sa paglalaro") + "</size>", 28, HudKit.Paper);
            credits.alignment = TextAlignmentOptions.Center;
            HudKit.Place(credits.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 520));
            credits.alpha = 0f;
            hint = HudKit.Label(transform, HudKit.T("SPACE or click: skip", "SPACE o click: laktawan"), 14, HudKit.Muted);
            hint.alignment = TextAlignmentOptions.Right;
            HudKit.Place(hint.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -28), new Vector2(400, 24));
        }

        AudioSource Source(string name, float volume, bool loop = false)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(set, false);
            source.spatialBlend = 0f;
            source.volume = volume;
            source.loop = loop;
            source.playOnAwake = false;
            return source;
        }

        void BuildSound()
        {
            music = Source("Music", .78f);
            music.clip = Resources.Load<AudioClip>("Story/ending_music");
            horn = Resources.Load<AudioClip>("Story/horn");
            wind = Source("Wind", 0f, true);
            wind.clip = Resources.Load<AudioClip>("Story/wind");
            if (wind.clip != null) wind.Play();
            effects = Source("Effects", .62f);
            voice = Source("Voices", 1f);
            var random = new System.Random(5);
            float Noise() => (float)(random.NextDouble() * 2 - 1);
            float soft = 0f;
            float Rumble() => soft += (Noise() - soft) * .18f;
            float Turn(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
            // The starter motor grinding.
            crank = Clip("Crank", 1.2f, t =>
            {
                float push = Mathf.Pow(Mathf.Max(0f, Turn(t, 7.5f)), 2f);
                return (push * (.45f * Turn(t, 96f) + .2f * Turn(t, 193f) + .8f * Rumble()) + .08f * Turn(t, 410f)) *
                    Mathf.Clamp01(t * 20f) * Mathf.Clamp01((1.2f - t) * 12f);
            });
            float phase = 0f;
            stall = Clip("Stall", 1.3f, t =>
            {
                phase += 2f * Mathf.PI * Mathf.Lerp(34f, 9f, t / 1.3f) / 22050f;
                float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(phase)), 3f);
                return (beat * (.7f + 1.4f * Rumble()) + .25f * Mathf.Sin(phase * 2f)) * Mathf.Clamp01(1f - t / 1.3f);
            });
            // One second of a running engine; whole cycles, so it loops cleanly.
            motor = Clip("Motor", 1f, t => .34f * Turn(t, 38f) + .22f * Turn(t, 76f) + .12f * Turn(t, 114f) +
                Mathf.Pow(Mathf.Max(0f, Turn(t, 38f)), 4f) * Rumble() * 1.3f);
            crash = Clip("Crash", 2f, t => Noise() * Mathf.Exp(-t * 6f) * .7f + Turn(t, 52f) * Mathf.Exp(-t * 5f) * .6f +
                (Turn(t, 311f) * .2f + Turn(t, 527f) * .17f + Turn(t, 803f) * .12f + Turn(t, 1190f) * .09f) * Mathf.Exp(-t * 2.6f));
            door = Clip("Door", .4f, t => Turn(t, 85f) * Mathf.Exp(-t * 20f) * .8f + Noise() * Mathf.Exp(-t * 55f) * .5f);
            float pop = 0f;
            crackle = Clip("Crackle", 2.6f, t =>
            {
                if (random.NextDouble() < .002) pop = 1f;
                pop *= .985f;
                return Noise() * pop * .7f;
            });
            // A pair of thumps, like your own pulse.
            heart = Clip("Heartbeat", .5f, t => Turn(t, 58f) * Mathf.Exp(-t * 22f) + Turn(t, 52f) * Mathf.Exp(-Mathf.Abs(t - .2f) * 30f) * .7f);
            engine = Source("Engine", 0f, true);
            engine.clip = motor;
            engine.Play();
        }

        AudioClip Clip(string name, float seconds, Func<float, float> wave)
        {
            const int rate = 22050;
            var samplesOf = new float[(int)(rate * seconds)];
            for (int i = 0; i < samplesOf.Length; i++) samplesOf[i] = Mathf.Clamp(wave(i / (float)rate), -1f, 1f);
            var clip = AudioClip.Create(name, samplesOf.Length, 1, rate, false);
            clip.SetData(samplesOf, 0);
            made.Add(clip);
            return clip;
        }

        void Play(AudioClip clip, float volume = 1f)
        {
            if (clip != null) effects.PlayOneShot(clip, volume);
        }

        // A caption, with the team's recording of the line if this computer has one.
        void Say(bool yours, string name, string english, string tagalogLine, float seconds)
        {
            string who = yours ? HudKit.T("You: ", "Ikaw: ") : "Ferdie: ";
            caption.text = who + (tagalog ? tagalogLine : english);
            captionLeft = seconds;
            string voiceOf = yours ? "you_" + name + (CharacterChoice.Current.Female ? "_f" : "_m") : "ferdie_" + name;
            var clip = Resources.Load<AudioClip>($"Friend/{voiceOf}_{(tagalog ? "tl" : "en")}");
            if (clip != null) voice.PlayOneShot(clip);
        }

        void Note(string english, string tagalogLine, float seconds)
        {
            caption.text = tagalog ? tagalogLine : english;
            captionLeft = seconds;
        }

        // True once, the first frame the music has reached this moment.
        bool Once(string key, float at) => now >= at && fired.Add(key);

        // ----- the film

        void Enter(Part next)
        {
            part = next;
            shake = 0f;
            // The one at your window stays while you try the key again.
            if (part != Part.Pray)
            {
                foreach (var runner in runners) if (runner.body != null) Destroy(runner.body.gameObject);
                runners.Clear();
            }
            friend.gameObject.SetActive(part == Part.Wide);
            seat.gameObject.SetActive(part != Part.Wide);
            float y = Basement;
            if (part == Part.Behind)
            {
                Hunter(0, new Vector3(4.2f, y, 41.5f), new Vector3(2.9f, y, 34.1f), 3.4f);
                Hunter(1, new Vector3(1.4f, y, 43f), new Vector3(1.5f, y, 34f), 3.6f, .2f);
                Hunter(2, new Vector3(6.4f, y, 39.5f), new Vector3(3.8f, y, 32.8f), 3f, .4f);
            }
            if (part == Part.Scare)
            {
                var at = car.TransformPoint(new Vector3(-1.7f, -.2f, .22f));
                var near = car.TransformPoint(new Vector3(-1.28f, -.2f, .22f));
                var lunger = Hunter(1, at, near, 3f);
                if (lunger != null)
                {
                    lunger.lean = 9f;
                    lunger.head = lunger.body.GetComponentsInChildren<Transform>()
                        .FirstOrDefault(bone => bone.name.EndsWith("Head", StringComparison.Ordinal));
                    if (lunger.head != null) lunger.rest = Quaternion.Inverse(lunger.body.rotation) * lunger.head.rotation;
                }
                Play(door);
            }
            if (part == Part.Roar || part == Part.Ramp)
            {
                Hunter(0, new Vector3(2f, y, 35.5f), new Vector3(2f, y, 26f), 4f);
                Hunter(3, new Vector3(3.2f, y, 37f), new Vector3(3.2f, y, 26f), 4.2f);
            }
            if (part == Part.Horn)
            {
                // Two in the way, who think better of it.
                Hunter(0, new Vector3(3.8f, 0f, -.4f), new Vector3(.4f, 0f, -.8f), 5.5f, .25f);
                Hunter(2, new Vector3(5.2f, 0f, -1.6f), new Vector3(9.6f, 0f, -2f), 5.5f, .35f);
            }
            if (part == Part.LookBack || part == Part.Dark)
            {
                // Out through the broken gate after you.
                Hunter(0, new Vector3(3.6f, 0f, -8f), new Vector3(7f, 0f, -22f), 4.4f);
                Hunter(1, new Vector3(5.8f, 0f, -6f), new Vector3(9.5f, 0f, -21f), 4.6f, .2f);
                Hunter(2, new Vector3(4.6f, 0f, -3f), new Vector3(5f, 0f, -21f), 4.8f);
                Hunter(3, new Vector3(2.4f, 0f, -5f), new Vector3(3f, 0f, -19.5f), 4f, .4f);
            }
            if (part == Part.Dark)
            {
                schoolLights = FindObjectsByType<Light>(FindObjectsSortMode.None)
                    .Where(l => l.enabled && l.type != LightType.Directional && StreetScenery.Inside(l.transform.position) &&
                        !l.transform.IsChildOf(set) && !l.transform.IsChildOf(car))
                    .OrderBy(l => l.transform.position.z).ToList();
            }
        }

        void Update()
        {
            if (done) return;
            if (player == null) { Destroy(gameObject); return; }
            Hold(player.Paused);
            if (player.Paused) return;

            if (!started)
            {
                started = true;
                if (music.clip != null) music.Play();
            }
            float step = Mathf.Min(Time.deltaTime, .05f);
            now += step;
            // The picture follows the music, so a slow frame cannot push a cut off its beat.
            if (music.isPlaying && music.time > .1f && Mathf.Abs(music.time - now) > .08f) now = music.time;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (now > .8f && (keys != null && keys.spaceKey.wasPressedThisFrame ||
                mouse != null && mouse.leftButton.wasPressedThisFrame)) { Finish(); return; }
            if (now >= Length) { Finish(); return; }
            while ((int)part + 1 < Starts.Length && now >= Starts[(int)part + 1]) Enter(part + 1);
            Drive(step);
        }

        // The face at your window turns to look straight at you.
        void LateUpdate()
        {
            if (done || view == null) return;
            foreach (var runner in runners)
                if (runner.head != null)
                    runner.head.rotation = Quaternion.Slerp(runner.head.rotation,
                        Quaternion.LookRotation(view.transform.position - runner.head.position) * runner.rest, .8f);
        }

        // Pausing brings back the game's menu and stops the film where it is.
        void Hold(bool paused)
        {
            if (paused == held) return;
            held = paused;
            canvas.enabled = !paused;
            view.enabled = !paused;
            if (paused && rear != null) rear.enabled = false;
            HoldThroats(paused);
            foreach (var screen in hiddenScreens) if (screen != null) screen.enabled = paused;
            foreach (var source in new[] { music, wind, engine, effects, voice })
                if (paused) source.Pause(); else source.UnPause();
        }

        // Where the car is along its route at a moment of the music.
        float Along(float at)
        {
            float Share(float from, float to) => Mathf.InverseLerp(from, to, at);
            float k;
            if (at < 18.02f) return parked;
            if (at < 19.66f) { k = Share(18.02f, 19.66f); return Mathf.Lerp(parked, parked + 2.6f, k * k); }
            if (at < 21.58f) return Mathf.Lerp(parked + 2.6f, rampOut + 5f, Mathf.Pow(Share(19.66f, 21.58f), 1.3f));
            if (at < 22.45f) return Mathf.Lerp(gateAt - 17f, gateAt - Ahead - 6.5f, Share(21.58f, 22.45f));
            if (at < Impact) return Mathf.Lerp(gateAt - Ahead - 6.5f, gateAt - Ahead, Share(22.45f, Impact));
            // Slow motion as the gate gives way.
            if (at < SlowUntil) return Mathf.Lerp(gateAt - Ahead, gateAt - Ahead + 2.4f, Share(Impact, SlowUntil));
            if (at < 25.66f) return Mathf.Lerp(gateAt - Ahead + 2.4f, gateAt + 9f, Share(SlowUntil, 25.66f));
            if (at < 27.62f) return Mathf.Lerp(gateAt + 9f, roadEast - 3f, Share(25.66f, 27.62f));
            if (at < 31.5f) return Mathf.Lerp(roadEast - 3f, roadEast + 8f, Share(27.62f, 31.5f));
            if (at < 35.44f) return Mathf.Lerp(roadEast + 8f, roadEast + 32f, Share(31.5f, 35.44f));
            return Mathf.Lerp(roadEast + 32f, roadEnd, Share(35.44f, Length));
        }

        // How strongly the latest big hit of the music still rings.
        float Ring(float fade)
        {
            float since = -1f;
            foreach (var hit in Hits) if (now >= hit) since = now - hit;
            return since < 0f ? 0f : Mathf.Exp(-since * fade);
        }

        void Drive(float step)
        {
            float start = Starts[(int)part];
            float end = (int)part + 1 < Starts.Length ? Starts[(int)part + 1] : Length;
            time = now - start;
            float k = Mathf.Clamp01(time / (end - start)), smooth = Mathf.SmoothStep(0f, 1f, k);
            // Slow motion for the things that fly.
            float slow = now >= Impact && now < SlowUntil ? .28f : 1f;
            PlaceCar(Along(now));

            Vector3 eye, look;
            float fov = 56f, light = 1.2f, rev = 0f, pitch = 1f, beam = 1f, hand = 0f, exposure = .55f;
            var seatEye = car.TransformPoint(new Vector3(-.42f, 1.25f, -.1f));
            Vector3 Inside(float x, float y, float z) => car.TransformPoint(new Vector3(x, y, z));
            switch (part)
            {
                case Part.Wide:
                    // The wide view, a close one as he calls you, and wide again for the doors.
                    if (now >= 3.28f && now < 4.5f)
                    {
                        eye = Vector3.Lerp(new Vector3(1.1f, -1.32f, 29.45f), new Vector3(.98f, -1.32f, 29.75f), (now - 3.28f) / 1.2f);
                        look = new Vector3(.66f, -1.36f, 31.2f);
                        fov = 46f;
                    }
                    else
                    {
                        eye = Vector3.Lerp(new Vector3(1.35f, -1.35f, 26.5f), new Vector3(1.2f, -1.6f, 27.5f), smooth);
                        look = new Vector3(1.8f, -1.8f, 31.8f);
                    }
                    light = 2f;
                    beam = 0f;
                    Board(step);
                    break;

                case Part.Key:
                    eye = seatEye;
                    look = Inside(-.36f, .9f, .75f);
                    fov = Mathf.Lerp(66f, 56f, smooth);
                    light = .6f;
                    beam = time < .5f ? 0f : .5f;
                    hand = .004f;
                    Rider(-20f);
                    if (Once("crank1", 5.4f)) Play(crank);
                    break;

                case Part.Lamps:
                    // Close on the headlight as the engine tries.
                    eye = Vector3.Lerp(new Vector3(3.4f, -2.3f, 27.1f), new Vector3(3.15f, -2.25f, 27.7f), k);
                    look = new Vector3(2f, -2.08f, 29.1f);
                    fov = 46f;
                    light = .7f;
                    beam = Mathf.PerlinNoise(now * 15f, 1f) > .42f ? .7f : .05f;
                    if (Once("you_come", 7.15f)) Say(true, "come", "Come on...", "Sige na...", 1.8f);
                    if (Once("crank2", 7.6f)) Play(crank);
                    break;

                case Part.Dies:
                    float toHim = Mathf.SmoothStep(0f, 1f, (time - .55f) / .6f);
                    eye = seatEye;
                    look = Vector3.Lerp(Inside(-.25f, 1.06f, 2.6f), Inside(.42f, 1.12f, -.02f), toHim);
                    fov = 70f;
                    light = .55f;
                    beam = time < .5f && Mathf.PerlinNoise(now * 19f, 3f) > .5f ? .5f : 0f;
                    hand = .006f;
                    Rider(toHim * -62f);
                    if (Once("stall", 9.28f)) Play(stall);
                    if (Once("dies", 9.35f)) Note("The engine coughs... and dies.", "Umubo ang makina... at namatay.", .7f);
                    if (Once("ferdie_coming", 10.1f)) Say(false, "coming", "They're coming!", "Paparating na sila!", 1.5f);
                    break;

                case Part.Behind:
                    // Low beside the tail, so they walk straight at the lens.
                    eye = Vector3.Lerp(new Vector3(3.9f, -1.7f, 30.2f), new Vector3(3.7f, -1.85f, 31f), smooth);
                    look = new Vector3(2.7f, -1.75f, 38f);
                    fov = Mathf.Lerp(46f, 36f, k);
                    light = 2.4f;
                    beam = 0f;
                    hand = .012f;
                    break;

                case Part.Scare:
                    float whip = Mathf.SmoothStep(0f, 1f, time / .16f);
                    eye = seatEye;
                    look = Vector3.Lerp(Inside(-.2f, 1.08f, 2f), Inside(-1.05f, 1.27f, .2f), whip);
                    fov = 62f;
                    light = 1.7f;
                    beam = 0f;
                    hand = .015f;
                    shake = .045f * Mathf.Exp(-time * 3.5f);
                    Rider(-70f);
                    if (Once("ferdie_window", 14.1f)) Say(false, "window", "The window!", "Ang bintana!", 1.3f);
                    break;

                case Part.Pray:
                    eye = seatEye;
                    look = Vector3.Lerp(Inside(-.9f, 1.1f, .45f), Inside(-.76f, 1.04f, .52f), smooth);
                    fov = Mathf.Lerp(66f, 54f, smooth);
                    light = .75f;
                    beam = time > 1.2f && Mathf.PerlinNoise(now * 23f, 5f) > .55f ? .45f : 0f;
                    hand = .008f + .012f * k;
                    Rider(-45f);
                    if (Once("you_please", 15.75f)) Say(true, "please", "Start, please start!", "Umandar ka na, please!", 1.9f);
                    if (Once("heart1", 15.65f)) Play(heart);
                    if (Once("heart2", 16.45f)) Play(heart);
                    if (Once("heart3", 17.05f)) Play(heart);
                    if (Once("crank3", 16.8f)) Play(crank);
                    if (Once("heart4", 17.55f)) Play(heart);
                    break;

                case Part.Roar:
                    // Low and head-on as it comes to life.
                    eye = Vector3.Lerp(new Vector3(2.45f, -2.45f, 26.5f), new Vector3(2.55f, -2.34f, 26.3f), k);
                    look = car.position + Vector3.up * .75f;
                    fov = 50f;
                    light = .8f;
                    hand = .018f;
                    rev = 1f;
                    pitch = time < .45f ? Mathf.Lerp(.8f, 2f, time / .45f) : Mathf.Lerp(1.25f, 1.7f, (time - .45f) / 1.2f);
                    Rider(0f);
                    break;

                case Part.Ramp:
                    eye = new Vector3(-.85f, .75f, 14.2f);
                    look = Vector3.Lerp(new Vector3(2.3f, -.9f, 22f), car.position + Vector3.up * .8f, Mathf.SmoothStep(0f, 1f, k * 1.8f - .35f));
                    fov = Mathf.Lerp(34f, 62f, k * k);
                    hand = .02f;
                    rev = 1f;
                    pitch = 1.3f + k * .5f;
                    break;

                case Part.Horn:
                    eye = Inside(-.38f, 1.27f, -.1f);
                    look = Inside(-.12f, 1.05f, 6f);
                    fov = 70f;
                    light = 1.4f;
                    hand = .025f;
                    rev = 1f;
                    pitch = 1.7f;
                    Rider(-8f);
                    if (Once("horn", 21.6f)) Play(horn);
                    break;

                case Part.Gate:
                    eye = Vector3.Lerp(new Vector3(9.9f, 1.55f, -19.8f), new Vector3(9.2f, 1.45f, -18.6f), smooth);
                    look = new Vector3(4.2f, 1.35f, -12f);
                    fov = 54f;
                    rev = 1f;
                    pitch = slow < 1f ? .75f : 1.75f;
                    if (Once("you_holdon", 22.5f)) Say(true, "holdon", "Hold on!", "Kapit!", 1.2f);
                    if (!crashed && now >= Impact) Smash();
                    break;

                case Part.Away:
                    eye = new Vector3(10.6f, .45f, -23.7f);
                    look = Vector3.Lerp(new Vector3(4.8f, 1.1f, -15f), car.position + Vector3.up * .8f, smooth);
                    fov = 60f;
                    hand = .02f;
                    rev = 1f;
                    pitch = 1.8f;
                    break;

                case Part.LookBack:
                    eye = Inside(0f, 1.9f, -1.6f);
                    look = new Vector3(4.7f, 1.4f, -9f);
                    fov = 38f;
                    hand = .018f;
                    rev = .75f;
                    pitch = 1.5f;
                    exposure = .5f;
                    break;

                case Part.Dark:
                    // A crane up, in front of the street banner so nothing hides the school.
                    eye = Vector3.Lerp(new Vector3(5.5f, 6.5f, -16.8f), new Vector3(3.5f, 11f, -16.8f), smooth);
                    look = new Vector3(13f, 5f, 12f);
                    fov = 62f;
                    rev = Mathf.Lerp(.4f, .1f, k);
                    pitch = 1.4f;
                    exposure = .5f - .15f * Beats.Count(b => now >= b);
                    if (Once("dark", 28f)) Note("Behind you, the school goes dark.", "Sa likod ninyo, dumilim ang buong paaralan.", 3f);
                    Darken();
                    break;

                case Part.Morning:
                    eye = seatEye;
                    // His face in the first light, then the road and the sun ahead.
                    if (now < 34.2f)
                    {
                        look = Inside(.62f, 1.13f, -.04f);
                        fov = Mathf.Lerp(60f, 46f, smooth);
                        Rider(-62f);
                    }
                    else
                    {
                        look = Inside(-.16f, 1.12f, 3f);
                        fov = 62f;
                        Rider(-20f);
                    }
                    light = .45f;
                    rev = .35f;
                    pitch = 1.3f;
                    exposure = .45f;
                    hand = .004f;
                    if (Once("ferdie_wemadeit", 32.7f)) Say(false, "wemadeit", "We made it.", "Nakaligtas tayo.", 1.5f);
                    if (Once("you_bothofus", 34.25f)) Say(true, "bothofus", "Both of us.", "Tayong dalawa.", 1.2f);
                    Sunrise(eye);
                    break;

                default:
                    float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(35.44f, Length, now));
                    eye = car.position + new Vector3(Mathf.Lerp(-7f, -13f, rise), Mathf.Lerp(2.3f, 5.2f, rise), -.7f);
                    look = car.position + new Vector3(24f, 5.6f, .4f);
                    light = 0f;
                    rev = Mathf.Lerp(.35f, .06f, rise);
                    pitch = 1.3f;
                    beam = 1f - Mathf.Clamp01(time / 3f);
                    exposure = .35f;
                    Sunrise(eye);
                    break;
            }

            Cutaway(ref eye, ref look, ref fov, ref light, ref hand);

            // A hand-held camera, plus a jolt from impacts, and a punch on the beat.
            var drift = new Vector3(Mathf.PerlinNoise(now * 2.3f, 0f) - .5f, Mathf.PerlinNoise(0f, now * 2.7f) - .5f, 0f) * hand * 2f;
            var jolt = shake > 0f ? UnityEngine.Random.insideUnitSphere * shake : Vector3.zero;
            view.transform.position = eye + jolt;
            view.transform.rotation = Quaternion.LookRotation(look - eye + drift * Vector3.Distance(look, eye)) * Quaternion.Euler(0f, 0f, tilt);
            view.fieldOfView = fov - 4.5f * Ring(5f);
            colour.postExposure.value = exposure + 1.5f * Ring(9f);
            fill.intensity = light;
            Headlights(beam);
            engine.volume = Mathf.MoveTowards(engine.volume, rev * .38f, step * 2.5f);
            engine.pitch = Mathf.Clamp(pitch, .6f, 2.2f);
            wind.volume = Mathf.MoveTowards(wind.volume, part >= Part.Ramp ? .2f : .03f, step * .5f);
            // The music steps back while someone speaks.
            music.volume = Mathf.MoveTowards(music.volume, voice.isPlaying ? .42f : .78f, step * 2f);
            Run(step);
            FlySparks(step * slow);
            if (crashed) Swing(step * slow);
            Dress(step, slow, beam);

            captionLeft -= step;
            caption.alpha = Mathf.Clamp01(captionLeft / .25f);
            // Black until the first hit, and again at the very end.
            float dark = Mathf.Max(1f - Mathf.Clamp01((now - .5f) / .12f), Mathf.Clamp01((now - Length + 1.4f) / 1.3f));
            // A breath of black before the morning.
            if (now > 31f && now < 32.1f) dark = Mathf.Max(dark, 1f - Mathf.Abs(now - 31.5f) / .55f);
            black.color = new Color(0f, 0f, 0f, dark);

            float since = now - 35.44f, leaving = 1f - Mathf.Clamp01((now - CreditsAt + .6f) / .5f);
            title.alpha = Mathf.Clamp01(since / .08f) * leaving;
            title.rectTransform.localScale = Vector3.one * (Mathf.Lerp(1.45f, 1f, 1f - Mathf.Pow(1f - Mathf.Clamp01(since / .4f), 3f)) +
                Mathf.Max(0f, since) * .012f);
            below.alpha = Mathf.Clamp01((since - 1.4f) / .8f) * leaving;
            float roll = Mathf.Clamp01((now - CreditsAt) / .9f);
            credits.alpha = roll * (1f - dark);
            credits.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-45f, 25f, Mathf.InverseLerp(CreditsAt, Length, now)));
            shade.color = new Color(0f, 0f, 0f, .55f * roll);
            hint.alpha = since > 0f && now < CreditsAt ? 0f : 1f;
        }

        void Board(float step)
        {
            // Round the back of the car to the passenger door.
            var path = new[] { new Vector3(5.6f, Basement, 34.8f), new Vector3(3.5f, Basement, 34.4f),
                new Vector3(.95f, Basement, 33.5f), new Vector3(.62f, Basement, 31.2f) };
            float gone = Mathf.Max(0f, now - .7f) * 3.1f;
            Vector3 at = path[0], heading = path[1] - path[0];
            bool moving = false;
            for (int i = 1; i < path.Length; i++)
            {
                float piece = Vector3.Distance(path[i - 1], path[i]);
                heading = path[i] - path[i - 1];
                if (gone < piece) { at = Vector3.Lerp(path[i - 1], path[i], gone / piece); moving = true; break; }
                gone -= piece;
                at = path[i];
            }
            friend.position = at;
            var wanted = Quaternion.LookRotation(moving ? Flat(heading) : Flat(view.transform.position - at));
            friend.rotation = Quaternion.Slerp(friend.rotation, wanted, now < .1f ? 1f : step * 10f);
            if (walker != null)
            {
                runTime += step;
                walker.Pose(walkTime, runTime, moving ? 1f : 0f, 1f);
                walker.Gesture(0f, 0f, moving ? 9f : 0f, moving ? 0f : 1f, 0f, 0f, Vector3.zero);
            }
            if (Once("getin", 3.35f)) Say(false, "getin", "Get in!", "Sakay na!", 1.6f);
            if (now > 4.5f) friend.gameObject.SetActive(false);
            if (Once("door", 4.55f)) Play(door);
            if (Once("door2", 4.95f)) Play(door, .7f);
        }

        // Where Ferdie is looking; he is posed with you after the shot is set up.
        void Rider(float look) => hisLook = look;

        void Headlights(float on)
        {
            foreach (var beam in beams) beam.intensity = 34f * on;
            // Glare, only when the camera is in front of the lamps.
            for (int i = 0; i < flares.Length && i < beams.Count; i++)
            {
                var lamp = beams[i].transform.position;
                var toCamera = view.transform.position - lamp;
                bool seen = on > .1f && Vector3.Dot(toCamera, car.forward) > 1f;
                flares[i].gameObject.SetActive(seen);
                if (!seen) continue;
                flares[i].SetPositionAndRotation(lamp + toCamera.normalized * .35f, view.transform.rotation);
                flares[i].localScale = Vector3.one * (Mathf.Clamp(toCamera.magnitude * .28f, .5f, 1.05f) * (.4f + .6f * on));
            }
            if (Mathf.Approximately(on, headlight)) return;
            headlight = on;
            beamFace.SetColor("_EmissionColor", Color.Lerp(new Color(.04f, .04f, .03f), new Color(3f, 2.6f, 1.7f), on));
        }

        void Smash()
        {
            crashed = true;
            Play(crash);
            Burst(new Vector3(4.7f, 1.2f, -12.7f), 80, 6f, 1.2f);
            chainMiddle = new Vector3(4.7f, 1.2f, -12.45f);
            sinceCrash = 0f;
            Shatter(chainMiddle);
        }

        void Swing(float step)
        {
            sinceCrash += step;
            float open = 112f * (1f - Mathf.Exp(-sinceCrash * 7f)) + 9f * Mathf.Sin(sinceCrash * 13f) * Mathf.Exp(-sinceCrash * 2.5f);
            Hinge(gateLeft, StreetScenery.GateFrom, open);
            Hinge(gateRight, StreetScenery.GateTo, -open);
            if (gateChain != null && chainMiddle.y > .1f)
            {
                chainSpeed += Vector3.down * 9f * step;
                var move = chainSpeed * step;
                gateChain.position += move;
                chainMiddle += move;
                gateChain.RotateAround(chainMiddle, new Vector3(1f, .3f, .5f).normalized, 320f * step);
            }
            if (part == Part.Gate) shake = Mathf.Max(0f, .15f * (1f - sinceCrash * 2.2f));
        }

        static void Hinge(Transform leaf, float x, float angle)
        {
            if (leaf == null) return;
            leaf.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            leaf.RotateAround(new Vector3(x, 0f, StreetScenery.South), Vector3.up, angle);
        }

        // The lights fail from the front of the school to the back, a group on each beat, and the gym shorts out.
        void Darken()
        {
            int beats = Beats.Count(b => now >= b);
            int off = Mathf.RoundToInt(beats / (float)Beats.Length * schoolLights.Count);
            for (int i = 0; i < off; i++) if (schoolLights[i] != null) schoolLights[i].enabled = false;
            var gym = new Vector3(31f, 12.6f, 34f);
            flash.transform.position = gym + Vector3.up;
            float since = beats == 0 ? 9f : now - Beats[beats - 1];
            flash.intensity = 320f * Mathf.Exp(-since * 9f);
            if (beats > 0 && fired.Add("spark" + beats))
            {
                for (int i = 0; i < 4; i++)
                    Burst(gym + new Vector3(UnityEngine.Random.Range(-5f, 5f), 0f, UnityEngine.Random.Range(-4f, 4f)), 8, 7f, 4f);
                Play(crackle, .5f);
            }
        }

        void Sunrise(Vector3 eye)
        {
            float k = Mathf.SmoothStep(0f, 1f, (now - 31f) / 5.5f);
            flash.intensity = 0f;
            if (moon != null) moon.gameObject.SetActive(false);
            var sky = Color.Lerp(new Color(.1f, .12f, .24f), new Color(.88f, .55f, .38f), k);
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = sky;
            RenderSettings.fogColor = sky;
            RenderSettings.fogDensity = Mathf.Lerp(fogDensity * .8f, .0065f, k);
            RenderSettings.ambientSkyColor = Color.Lerp(skyLight, new Color(.72f, .6f, .56f), k);
            RenderSettings.ambientEquatorColor = Color.Lerp(sideLight, new Color(.62f, .46f, .36f), k);
            RenderSettings.ambientGroundColor = Color.Lerp(groundLight, new Color(.34f, .25f, .2f), k);
            dawn.intensity = 1.4f * k;
            colour.saturation.value = Mathf.Lerp(-10f, 8f, k);
            colour.colorFilter.value = Color.Lerp(new Color(.92f, 1f, .98f), new Color(1f, .95f, .87f), k);

            // The sun climbs out from behind the hills, straight down the road.
            float height = Mathf.Lerp(8f, 19f, Mathf.SmoothStep(0f, 1f, (now - 31.5f) / 14f)) * Mathf.Deg2Rad;
            var toward = new Vector3(Mathf.Cos(height), Mathf.Sin(height), .02f).normalized;
            float far = Mathf.Min(view.farClipPlane * .9f, 480f);
            foreach (var (disc, size) in new[] { (sun, .12f), (glow, .7f) })
            {
                disc.gameObject.SetActive(true);
                disc.SetPositionAndRotation(eye + toward * far, Quaternion.LookRotation(toward));
                disc.localScale = Vector3.one * (far * size);
            }
        }

        // ----- ending

        public void Finish()
        {
            if (done) return;
            done = true;
            Restore();
            closedFrame = Time.frameCount;
            current = null;
            var then = finished;
            Destroy(gameObject);
            then?.Invoke();
        }

        void Restore()
        {
            RenderSettings.fogColor = fogColour;
            RenderSettings.fogDensity = fogDensity;
            RenderSettings.ambientSkyColor = skyLight;
            RenderSettings.ambientEquatorColor = sideLight;
            RenderSettings.ambientGroundColor = groundLight;
            foreach (var screen in hiddenScreens) if (screen != null) screen.enabled = true;
            foreach (var skin in hiddenParts) if (skin != null) skin.enabled = true;
            foreach (var lamp in hiddenLights) if (lamp != null) lamp.enabled = true;
            foreach (var source in muted) if (source != null) source.mute = false;
            foreach (var lamp in schoolLights) if (lamp != null) lamp.enabled = true;
            if (moon != null) moon.gameObject.SetActive(true);
            if (set != null) { set.gameObject.SetActive(false); Destroy(set.gameObject); }
        }

        void OnDestroy()
        {
            // Leaving for another scene in the middle of the film.
            if (!done && set != null) Destroy(set.gameObject);
            if (profile != null) Destroy(profile);
            foreach (var asset in made) if (asset != null) Destroy(asset);
        }
    }
}
