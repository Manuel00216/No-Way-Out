using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowHalls
{
    // What a film crew adds to the tour: a real school day with people in it, the panic, a scare on each beat,
    // where-and-when titles, the colour grade and the sounds.
    public sealed partial class OpeningVideo
    {
        // The shots, counted from 0.
        const int SkyShot = 0, YardShot = 1, NightShot = 3, SecondShot = 4, ThirdShot = 5, GymShot = 6;

        sealed class Person
        {
            public Transform body;
            public CharacterFigure figure;
            public Vector3 from, way;
            public float speed, clock, begin, talk;
            public bool waves;
        }

        sealed class Beast
        {
            public Transform body, head;
            public Animator animator;
            public Quaternion rest;
            public Vector3 from;
        }

        struct Drift
        {
            public Transform piece;
            public Vector3 start;
            public float phase;
        }

        Transform stage, set;   // the stage lasts the whole film, the set only one shot
        readonly List<Person> people = new List<Person>();
        readonly List<Beast> beasts = new List<Beast>();
        readonly List<Drift> papers = new List<Drift>(), mist = new List<Drift>();
        Transform ball;
        Vector3 ballFrom;
        Light sun;
        Transform moon;
        readonly List<GameObject> streetFolk = new List<GameObject>();
        readonly List<Renderer> hiddenByDay = new List<Renderer>(), hills = new List<Renderer>(), fields = new List<Renderer>();
        Light ballLight;
        Color fogColour, skyLight, sideLight, groundLight, filmSky;
        CameraClearFlags filmClear;
        float fogDensity, flashLeft, criesEnd, criesLoud;
        bool daylight, looked;
        SplitToning toning;
        ChromaticAberration fringe;
        DepthOfField focus;
        ColorAdjustments grade;
        TextMeshProUGUI place;
        Image flash;
        AudioSource cries, extra;
        AudioClip bell, birds, siren, rush, boom, heart, moan, groan, scream, shrieks;
        Mesh cube, ballMesh;
        Material lit;
        Sprite soft;
        readonly HashSet<string> fired = new HashSet<string>();
        readonly List<UnityEngine.Object> made = new List<UnityEngine.Object>();

        void BuildLook()
        {
            fogColour = RenderSettings.fogColor;
            fogDensity = RenderSettings.fogDensity;
            skyLight = RenderSettings.ambientSkyColor;
            sideLight = RenderSettings.ambientEquatorColor;
            groundLight = RenderSettings.ambientGroundColor;
            filmClear = view.clearFlags;
            filmSky = view.backgroundColor;
            looked = true;

            stage = new GameObject("Opening stage").transform;
            sun = new GameObject("afternoon sun").AddComponent<Light>();
            sun.transform.SetParent(stage, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, .93f, .8f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(44f, 52f, 0f);
            sun.enabled = false;
            var street = FindFirstObjectByType<StreetScenery>();
            if (street != null)
            {
                moon = street.transform.Find("moon");
                foreach (Transform child in street.transform)
                    if (child.name == "Street cannibal" && child.gameObject.activeSelf) streetFolk.Add(child.gameObject);
                    else if (child.name == "ridge") hills.AddRange(child.GetComponents<Renderer>());
                    else if (child.name == "scenery" && child.TryGetComponent(out Renderer piece) && Soil(piece.sharedMaterial)) fields.Add(piece);
            }
            // Nobody stands on the ledges on an ordinary morning.
            var lurkers = GameObject.Find("Ambient lurkers");
            if (lurkers != null) hiddenByDay.AddRange(lurkers.GetComponentsInChildren<Renderer>().Where(skin => skin.enabled));
            lit = Resources.Load<Material>("Street/Lit");
            cube = MeshOf(PrimitiveType.Cube);
            ballMesh = MeshOf(PrimitiveType.Sphere);
            soft = SoftDot();

            var lens = view.GetUniversalAdditionalCameraData();
            lens.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            lens.antialiasingQuality = AntialiasingQuality.High;
            profile.TryGet(out grade);
            toning = profile.Add<SplitToning>(true);
            fringe = profile.Add<ChromaticAberration>(true);
            focus = profile.Add<DepthOfField>(true);
            focus.mode.value = DepthOfFieldMode.Off;

            place = HudKit.Label(transform, string.Empty, 17, HudKit.Paper);
            place.alignment = TextAlignmentOptions.Left;
            place.characterSpacing = 14f;
            HudKit.Place(place.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -26), new Vector2(900, 28));
            flash = HudKit.Box("Flash", transform, Color.clear);
            HudKit.Stretch(flash.rectTransform);
            flash.transform.SetSiblingIndex(1);

            BuildMoreSound();
        }

        // The bare ground around the school, which turns to grass in the sun.
        static bool Soil(Material material)
        {
            if (material == null || !material.HasProperty("_BaseColor")) return false;
            var c = material.GetColor("_BaseColor");
            ColorUtility.TryParseHtmlString("#1f2420", out var soil);
            return Mathf.Abs(c.r - soil.r) + Mathf.Abs(c.g - soil.g) + Mathf.Abs(c.b - soil.b) < .01f;
        }

        static Mesh MeshOf(PrimitiveType type)
        {
            var temporary = GameObject.CreatePrimitive(type);
            var mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            temporary.SetActive(false);
            Destroy(temporary);
            return mesh;
        }

        Sprite SoftDot()
        {
            var picture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(32f, 32f)) / 32f;
                    picture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - d), 2f)));
                }
            picture.Apply();
            var sprite = Sprite.Create(picture, new Rect(0, 0, 64, 64), new Vector2(.5f, .5f), 64f);
            made.Add(picture);
            made.Add(sprite);
            return sprite;
        }

        // ----- sound

        AudioClip Wave(string name, float seconds, Func<float, float> wave)
        {
            const int rate = 22050;
            var samples = new float[(int)(rate * seconds)];
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(wave(i / (float)rate), -1f, 1f);
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            made.Add(clip);
            return clip;
        }

        // A quiet recording brought up to full strength.
        AudioClip Raised(string path)
        {
            var clip = Resources.Load<AudioClip>(path);
            if (clip == null) return null;
            var wave = new float[clip.samples * clip.channels];
            if (!clip.GetData(wave, 0)) return clip;
            float peak = .01f;
            foreach (var sample in wave) peak = Mathf.Max(peak, Mathf.Abs(sample));
            for (int i = 0; i < wave.Length; i++) wave[i] *= .9f / peak;
            var loud = AudioClip.Create(clip.name, clip.samples, clip.channels, clip.frequency, false);
            loud.SetData(wave, 0);
            made.Add(loud);
            return loud;
        }

        void BuildMoreSound()
        {
            cries = Source("Voices of the others", 0f);
            extra = Source("More effects", .6f);
            moan = Raised("Story/zombie_moan");
            groan = Raised("Story/zombie_dying");
            scream = Resources.Load<AudioClip>("Story/zombie_scream");
            shrieks = Resources.Load<AudioClip>("Story/zombie_scream_f");
            var random = new System.Random(7);
            float Noise() => (float)(random.NextDouble() * 2 - 1);
            float Turn(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
            // The school bell.
            var notes = new[] { (0f, 659.25f), (.55f, 523.25f), (1.1f, 587.33f), (1.65f, 392f) };
            bell = Wave("Bell", 4f, t =>
            {
                float sum = 0f;
                foreach (var (at, pitch) in notes)
                {
                    float since = t - at;
                    if (since > 0f) sum += (Turn(since, pitch) + .35f * Turn(since, pitch * 2.01f) + .15f * Turn(since, pitch * 2.99f)) *
                        Mathf.Exp(-since * 2f) * Mathf.Clamp01(since * 60f) * .24f;
                }
                return sum;
            });
            var chirps = new List<(float at, float pitch, float loud)>();
            for (int i = 0; i < 34; i++)
                chirps.Add(((float)random.NextDouble() * 7.6f, 2600f + (float)random.NextDouble() * 2000f, .05f + (float)random.NextDouble() * .12f));
            birds = Wave("Birds", 8f, t =>
            {
                float sum = 0f;
                foreach (var (at, pitch, loud) in chirps)
                {
                    float since = t - at;
                    if (since > 0f && since < .11f) sum += Turn(since, pitch + since * 6000f) * Mathf.Sin(Mathf.PI * since / .11f) * loud;
                }
                return sum;
            });
            float phase = 0f;
            siren = Wave("Siren", 6f, t =>
            {
                phase += 2f * Mathf.PI * (680f + 260f * Turn(t, .42f)) / 22050f;
                return (Mathf.Sin(phase) + .3f * Mathf.Sin(phase * 2f)) * .3f * Mathf.Clamp01(t / 2.5f) * Mathf.Clamp01((6f - t) / 2f);
            });
            float low = 0f;
            rush = Wave("Rush", .6f, t => (low += (Noise() - low) * (.04f + t * .5f)) * Mathf.Pow(Mathf.Sin(Mathf.PI * t / .6f), 3f) * 1.6f);
            boom = Wave("Boom", 1.6f, t => Turn(t, 44f) * Mathf.Exp(-t * 2.6f) * .85f + Noise() * Mathf.Exp(-t * 20f) * .3f);
            heart = Wave("Pulse", .6f, t => Turn(t, 58f) * Mathf.Exp(-t * 20f) + Turn(t, 50f) * Mathf.Exp(-Mathf.Abs(t - .24f) * 28f) * .7f);
        }

        bool Reached(string key, float at) => time >= at && fired.Add(shot + key);

        void Hear(AudioClip clip, float volume = 1f)
        {
            if (clip != null) extra.PlayOneShot(clip, volume);
        }

        // Part of a recording: from this second of it, for this long.
        void Cry(AudioClip clip, float from, float length, float loud)
        {
            if (clip == null) return;
            cries.Stop();
            cries.clip = clip;
            cries.time = Mathf.Min(from, clip.length - .1f);
            cries.volume = criesLoud = loud;
            criesEnd = length;
            cries.Play();
        }

        // ----- one shot's set

        void Stage()
        {
            if (set != null) Destroy(set.gameObject);
            set = new GameObject("shot").transform;
            set.SetParent(stage, false);
            people.Clear();
            beasts.Clear();
            papers.Clear();
            mist.Clear();
            ball = null;
            Daylight(shot <= YardShot);
            switch (shot)
            {
                case SkyShot:
                case YardShot: SchoolDay(); break;
                case HallShot: Panic(); break;
                case NightShot: Papers(); break;
                case SecondShot: Lurker(1, new Vector3(23f, Floor(23f, 5.3f, 39f), 37.3f), Vector3.forward); break;
                case ThirdShot: Lurker(2, new Vector3(26.3f, Floor(26.3f, 8.8f, 15f), 15f), Vector3.back); break;
                case GymShot: Ball(); break;
                case ParkingShot: if (actor != null) beasts.Add(Knows(actor)); break;
                case CrossingShot:
                    if (actor != null) beasts.Add(Knows(actor));
                    Lurker(3, new Vector3(21.45f, 0f, 1.6f), Vector3.forward);
                    Lurker(2, new Vector3(22.95f, 0f, .4f), Vector3.forward);
                    break;
                case GateShot: Mist(); break;
            }
        }

        float Floor(float x, float eye, float z) =>
            Physics.Raycast(new Vector3(x, eye, z), Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore) ? hit.point.y : eye - 1.6f;

        // The same school in the sun, or the night it became.
        void Daylight(bool on)
        {
            daylight = on;
            RenderSettings.fogColor = on ? new Color(.7f, .8f, .92f) : fogColour;
            RenderSettings.fogDensity = on ? .004f : fogDensity;
            RenderSettings.ambientSkyColor = on ? new Color(.74f, .82f, .96f) : skyLight;
            RenderSettings.ambientEquatorColor = on ? new Color(.66f, .65f, .62f) : sideLight;
            RenderSettings.ambientGroundColor = on ? new Color(.42f, .37f, .32f) : groundLight;
            if (view != null)
            {
                view.clearFlags = on ? CameraClearFlags.SolidColor : filmClear;
                view.backgroundColor = on ? new Color(.53f, .73f, .95f) : filmSky;
            }
            if (sun != null) sun.enabled = on;
            if (moon != null) moon.gameObject.SetActive(!on);
            foreach (var one in streetFolk) if (one != null) one.SetActive(!on);
            foreach (var skin in hiddenByDay) if (skin != null) skin.enabled = !on;
            // The mountains turn hazy blue in the sun.
            MaterialPropertyBlock haze = null;
            if (on)
            {
                haze = new MaterialPropertyBlock();
                haze.SetColor("_BaseColor", new Color(.33f, .47f, .55f));
                haze.SetColor("_Color", new Color(.33f, .47f, .55f));
            }
            foreach (var hill in hills) if (hill != null) hill.SetPropertyBlock(haze);
            MaterialPropertyBlock grass = null;
            if (on)
            {
                grass = new MaterialPropertyBlock();
                grass.SetColor("_BaseColor", new Color(.3f, .44f, .2f));
            }
            foreach (var field in fields) if (field != null) field.SetPropertyBlock(grass);
            if (grade == null) return;
            grade.postExposure.value = on ? .1f : .55f;
            grade.contrast.value = on ? 12f : 18f;
            grade.saturation.value = on ? 14f : -15f;
            grade.colorFilter.value = on ? new Color(1f, .97f, .91f) : new Color(.92f, 1f, .98f);
        }

        Person Student(CharacterFigure figure, Transform body, Vector3 at, Vector3 way, float speed)
        {
            if (figure == null) { Destroy(body.gameObject); return null; }
            body.SetPositionAndRotation(at, Quaternion.LookRotation(way));
            var one = new Person { body = body, figure = figure, from = at, way = way.normalized, speed = speed, clock = people.Count * .37f, begin = people.Count * .37f };
            people.Add(one);
            return one;
        }

        Person Student(int who, Vector3 at, Vector3 way, float speed)
        {
            var body = new GameObject("student").transform;
            body.SetParent(set, false);
            return Student(CharacterFigure.Create(who, true, body), body, at, way, speed);
        }

        void SchoolDay()
        {
            // Ferdie, glad to see you.
            var body = new GameObject("Ferdie").transform;
            body.SetParent(set, false);
            var ferdie = Student(CharacterFigure.Friend(body), body, new Vector3(7.9f, 0f, -.4f), new Vector3(-.45f, 0f, -1f), 0f);
            if (ferdie != null) ferdie.waves = true;
            // Two talking, and others on their way somewhere.
            // Each spot and path is clear of the walls, the tricycle, the scooter and everyone else.
            var a = Student(0, new Vector3(6.12f, 0f, 2.1f), new Vector3(1f, 0f, .35f), 0f);
            var b = Student(3, new Vector3(7.12f, 0f, 2.45f), new Vector3(-1f, 0f, -.35f), 0f);
            if (a != null) a.talk = 1f;
            if (b != null) b.talk = .7f;
            Student(1, new Vector3(9.07f, 0f, 4.68f), new Vector3(-.94f, 0f, .33f), 1.06f);
            Student(2, new Vector3(7.61f, 0f, 5f), new Vector3(-.22f, 0f, .98f), 1.06f);
            Student(3, new Vector3(1.48f, 0f, 3.45f), new Vector3(.2f, 0f, .98f), 1.05f);
            Student(0, new Vector3(4.57f, 0f, 2.53f), new Vector3(-.33f, 0f, -.94f), 1.17f);
            Student(1, new Vector3(4.37f, 0f, 9.49f), new Vector3(-.27f, 0f, -.96f), 1.25f);
            Student(2, new Vector3(5.11f, 0f, .28f), new Vector3(.12f, 0f, .99f), 0f);
            Festival();
        }

        // Bunting and balloons for Foundation Week.
        void Festival()
        {
            var colours = new[] { "#d8372f", "#f2c230", "#2f6fd8", "#34a853", "#f4f1e8" };
            var paints = colours.Select(hex => Paint(hex)).ToArray();
            var wire = Paint("#4a4a4a");
            var flag = new Mesh
            {
                vertices = new[] { new Vector3(-.17f, 0f), new Vector3(.17f, 0f), new Vector3(0f, -.34f) },
                // Both ways round, so it shows from either side.
                triangles = new[] { 0, 1, 2, 0, 2, 1 },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up },
            };
            made.Add(flag);
            foreach (var z in new[] { -4f, 2.5f, 9f })
            {
                Vector3 Point(float u) => new Vector3(Mathf.Lerp(-3.9f, 11f, u), 4.3f - Mathf.Sin(Mathf.PI * u) * .55f, z);
                for (int i = 0; i < 30; i++)
                {
                    Vector3 p = Point(i / 30f), q = Point((i + 1) / 30f);
                    Piece(cube, (p + q) * .5f, Quaternion.LookRotation(q - p), new Vector3(.02f, .02f, Vector3.Distance(p, q)), wire);
                    Piece(flag, (p + q) * .5f, Quaternion.LookRotation(Vector3.Cross(q - p, Vector3.up)), Vector3.one, paints[i % paints.Length]);
                }
            }
            int n = 0;
            foreach (var at in new[] { new Vector3(10.6f, 2.5f, .6f), new Vector3(3.2f, 2.7f, 8.6f), new Vector3(10.4f, 2.4f, -5.8f) })
                for (int i = 0; i < 3; i++)
                {
                    var spot = at + new Vector3((i - 1) * .27f, (i % 2) * .22f, i * .08f);
                    Piece(ballMesh, spot, Quaternion.identity, new Vector3(.3f, .37f, .3f), paints[n++ % paints.Length]);
                    var foot = new Vector3(at.x, 0f, at.z);
                    Piece(cube, (spot + foot) * .5f, Quaternion.LookRotation(spot - foot), new Vector3(.016f, .016f, Vector3.Distance(spot, foot)), wire);
                }
        }

        Material Paint(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var colour);
            var material = new Material(lit) { color = colour };
            material.SetFloat("_Smoothness", .15f);
            made.Add(material);
            return material;
        }

        Transform Piece(Mesh mesh, Vector3 at, Quaternion turn, Vector3 size, Material material)
        {
            var piece = new GameObject("piece").transform;
            piece.SetParent(set, false);
            piece.SetPositionAndRotation(at, turn);
            piece.localScale = size;
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return piece;
        }

        // The lights fail and everyone runs the other way.
        void Panic()
        {
            Student(0, new Vector3(21.1f, 0f, 13f), Vector3.back, 3.5f);
            Student(3, new Vector3(22.9f, 0f, 15.5f), Vector3.back, 3.8f);
            Student(2, new Vector3(21.3f, 0f, 18.5f), Vector3.back, 3.6f);
            Student(1, new Vector3(22.7f, 0f, 21f), Vector3.back, 4f);
        }

        void Papers()
        {
            var sheet = Paint("#d8d4c6");
            var random = new System.Random(3);
            float Roll(float from, float to) => from + (to - from) * (float)random.NextDouble();
            for (int i = 0; i < 34; i++)
            {
                var start = new Vector3(Roll(11.5f, 17f), Roll(.2f, 2.8f), Roll(3f, 8f));
                var piece = Piece(cube, start, Quaternion.identity, new Vector3(.2f, .003f, .28f), sheet);
                papers.Add(new Drift { piece = piece, start = start, phase = Roll(0f, 20f) });
            }
        }

        void Ball()
        {
            ballFrom = new Vector3(29.2f, Floor(29f, 9.6f, 36.6f) + .14f, 36.6f);
            ballLight = new GameObject("ball light").AddComponent<Light>();
            ballLight.transform.SetParent(set, false);
            ballLight.type = LightType.Point;
            ballLight.color = new Color(1f, .78f, .52f);
            ballLight.intensity = 3.2f;
            ballLight.range = 3f;
            ball = Piece(ballMesh, ballFrom, Quaternion.identity, Vector3.one * .28f, Paint("#e0702a"));
            var seam = Paint("#1c120c");
            foreach (var turn in new[] { Quaternion.identity, Quaternion.Euler(0f, 90f, 0f), Quaternion.Euler(90f, 0f, 0f) })
            {
                var line = Piece(MeshOf(PrimitiveType.Cylinder), ballFrom, turn, new Vector3(1.006f, .012f, 1.006f), seam);
                line.SetParent(ball, false);
                line.localPosition = Vector3.zero;
                line.localRotation = turn;
                line.localScale = new Vector3(1.006f, .012f, 1.006f);
            }
        }

        void Mist()
        {
            var random = new System.Random(9);
            float Roll(float from, float to) => from + (to - from) * (float)random.NextDouble();
            for (int i = 0; i < 40; i++)
            {
                var piece = new GameObject("mist").transform;
                piece.SetParent(set, false);
                var face = piece.gameObject.AddComponent<SpriteRenderer>();
                face.sprite = soft;
                face.color = new Color(.5f, .62f, .68f, Roll(.1f, .2f));
                var start = new Vector3(Roll(-3f, 12f), Roll(.1f, .9f), Roll(-19f, -8.5f));
                piece.position = start;
                piece.localScale = new Vector3(Roll(2f, 4f), Roll(.8f, 1.5f), 1f);
                mist.Add(new Drift { piece = piece, start = start, phase = Roll(0f, 20f) });
            }
        }

        // A cannibal standing wherever the shot needs one.
        void Lurker(int who, Vector3 at, Vector3 heading)
        {
            var cast = Resources.Load<LurkerCast>("LurkerCast");
            if (cast == null || cast.characters.Length == 0) return;
            var prefab = cast.characters[who % cast.characters.Length];
            if (prefab == null) return;
            var body = Instantiate(prefab, at, Quaternion.LookRotation(heading), set);
            foreach (var driver in body.GetComponentsInChildren<CannibalAnimationDriver>()) Destroy(driver);
            var animator = body.GetComponentInChildren<Animator>();
            if (animator != null) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            beasts.Add(Knows(body));
        }

        static Beast Knows(GameObject body)
        {
            var one = new Beast { body = body.transform, animator = body.GetComponentInChildren<Animator>(), from = body.transform.position };
            one.head = body.GetComponentsInChildren<Transform>().FirstOrDefault(bone => bone.name.EndsWith("Head", StringComparison.Ordinal));
            if (one.head != null) one.rest = Quaternion.Inverse(one.body.rotation) * one.head.rotation;
            return one;
        }

        // In the car park and the corridor, the face turns to find the camera.
        void LateUpdate()
        {
            if (done || view == null || held) return;
            float turn = shot == ParkingShot ? Mathf.Clamp01((time - 2.2f) / .5f) : shot == CrossingShot ? .8f : shot == ThirdShot ? .9f : 0f;
            if (turn <= 0f) return;
            foreach (var one in beasts)
                if (one.head != null && one.body != null)
                    one.head.rotation = Quaternion.Slerp(one.head.rotation,
                        Quaternion.LookRotation(view.transform.position - one.head.position) * one.rest,
                        shot == CrossingShot && one == beasts[0] ? 1f : turn * .85f);
        }

        // ----- every frame, on top of the shot

        void Dress(float length)
        {
            float step = Mathf.Min(Time.deltaTime, .05f);

            // A camera on a shoulder, not on a rail; shaking when there is danger.
            float hand = shot == HallShot ? 1.5f : shot == CrossingShot ? 1.8f : .4f;
            view.transform.rotation *= Quaternion.Euler((Mathf.PerlinNoise(time * 1.9f, shot) - .5f) * hand,
                (Mathf.PerlinNoise(shot, time * 2.2f) - .5f) * hand,
                shot == CrossingShot ? -4f : shot == HallShot ? (Mathf.PerlinNoise(time * 1.3f, 5f) - .5f) * 5f : 0f);

            foreach (var one in people)
            {
                one.clock += step;
                one.body.position = one.from + one.way * (one.speed * (one.clock - one.begin));
                bool moving = one.speed > .05f, running = one.speed > 2.5f;
                one.figure.Pose(one.clock, one.clock, moving ? 1f : 0f, running ? 1f : 0f);
                one.figure.Gesture(one.talk * Mathf.Sin(one.clock * 1.3f) * 12f, one.talk * Mathf.Sin(one.clock * 3.1f) * 7f,
                    running ? 8f : 0f, moving ? 0f : 1f, 0f, 0f, Vector3.zero);
                if (one.waves)
                    one.figure.Reach("Right", one.body.position + one.body.up * 1.8f + one.body.forward * .15f +
                        one.body.right * (.36f + .15f * Mathf.Sin(one.clock * 9f)), one.body.right - one.body.up);
            }

            float focusAt = 0f, blackout = 0f, split = daylight ? .04f : .12f;
            fill.intensity = daylight ? 0f : fill.intensity;
            switch (shot)
            {
                case SkyShot:
                    if (Reached("birds", 0f)) Hear(birds, .8f);
                    if (Reached("bell", .4f)) Hear(bell, .8f);
                    break;

                case YardShot:
                    if (Reached("birds", 0f)) Hear(birds, .6f);
                    // Something is wrong, far off.
                    if (Reached("siren", Mathf.Max(0f, length - 2.6f))) Hear(siren, .55f);
                    focusAt = Vector3.Distance(view.transform.position, new Vector3(7.9f, 1.5f, -.4f));
                    break;

                case HallShot:
                    if (Reached("hit", .02f)) { flashLeft = .3f; Hear(boom); Hear(rush, .8f); }
                    if (Reached("scream", .45f)) Cry(shrieks, .15f, 2.3f, .6f);
                    if (Reached("again", 3f)) Cry(shrieks, 8.45f, length - 3f, .35f);
                    split += .5f * Mathf.Exp(-time * 3f);
                    break;

                case NightShot:
                    foreach (var one in papers)
                    {
                        float t = time + one.phase;
                        float y = Mathf.Repeat(one.start.y - t * .22f, 2.8f) + .1f;
                        one.piece.position = new Vector3(one.start.x + Mathf.Sin(t * 1.1f) * .25f, y, one.start.z + Mathf.Cos(t * .8f) * .2f);
                        one.piece.rotation = Quaternion.Euler(Mathf.Sin(t * 2f) * 40f, t * 40f, Mathf.Cos(t * 1.7f) * 35f);
                    }
                    break;

                case SecondShot:
                    if (beasts.Count > 0)
                    {
                        // Out through the open door, a turn, and away into the dark.
                        var runner = beasts[0];
                        float run = Mathf.Max(0f, time - 1.5f), out_ = (39f - runner.from.z) / 3.6f;
                        var at = runner.from;
                        at.z = Mathf.Min(39f, at.z + run * 3.6f);
                        at.x = Mathf.Min(26.3f, at.x + Mathf.Max(0f, run - out_) * 4f);
                        runner.body.position = at;
                        runner.body.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.LookRotation(Vector3.right), (run - out_ * .7f) / .2f);
                        if (at.x > 26.2f && runner.body.gameObject.activeSelf) runner.body.gameObject.SetActive(false);
                        if (runner.body.gameObject.activeSelf) runner.animator?.SetFloat("Speed", run > 0f ? 4.5f : 0f);
                        if (Reached("rush", 1.55f)) { Hear(rush); Cry(moan, 3.6f, 1.2f, .8f); }
                    }
                    break;

                case ThirdShot:
                    float first = length * .52f, second = length * .78f;
                    if (beasts.Count > 0)
                    {
                        var at = beasts[0].from;
                        if (time >= first) at.z = 11f;
                        if (time >= second) at.z = 8.3f;
                        beasts[0].body.position = at;
                    }
                    // The lights blink, and each time it is closer.
                    if (time >= first - .14f && time < first + .06f || time >= second - .12f && time < second + .05f) blackout = 1f;
                    if (Reached("near", first + .06f)) Hear(boom, .6f);
                    if (Reached("nearer", second + .05f)) { Hear(boom); Cry(groan, 2.1f, length - second, .8f); flashLeft = .08f; }
                    break;

                case GymShot:
                    if (ball != null)
                    {
                        float rolled = Mathf.Max(0f, time - .4f) * 1.15f;
                        var way = new Vector3(-.95f, 0f, .3f).normalized;
                        ball.position = ballFrom + way * rolled;
                        if (ballLight != null) ballLight.transform.position = ball.position + new Vector3(0f, .75f, .35f);
                        ball.rotation = Quaternion.AngleAxis(rolled / .13f * Mathf.Rad2Deg, Vector3.Cross(Vector3.up, way));
                    }
                    break;

                case ParkingShot:
                    if (Reached("moan", 2.2f)) { Cry(moan, 1.7f, length - 2.2f, .9f); Hear(boom, .35f); }
                    break;

                case CrossingShot:
                    float sprint = length * .5f;
                    for (int i = 0; i < beasts.Count; i++)
                    {
                        var one = beasts[i];
                        float walked = Mathf.Min(time, sprint) * 1.3f + Mathf.Max(0f, time - sprint) * (5.2f - i * .5f);
                        var at = one.from + Vector3.forward * walked;
                        at.z = Mathf.Min(at.z, i == 0 ? 11.55f : 10.7f);
                        one.body.position = at;
                        one.body.rotation = Quaternion.Euler(time > length - .6f && i == 0 ? 6f : 0f, 0f, 0f);
                        one.animator?.SetFloat("Speed", time > sprint ? 4.5f : 1.4f);
                    }
                    if (Reached("scream", length - 1.25f)) { Cry(scream, .35f, 1.25f, 1f); Hear(rush); }
                    if (Reached("slam", length - .16f)) Hear(boom);
                    split += .8f * Mathf.Clamp01((time - length + .8f) / .8f);
                    break;

                case GateShot:
                    foreach (var one in mist)
                        one.piece.SetPositionAndRotation(one.start + Vector3.right * Mathf.Sin(time * .18f + one.phase) * 1.4f, view.transform.rotation);
                    if (Reached("far", .3f)) Cry(moan, 1.7f, 4f, .3f);
                    break;

                case BlackShot:
                    if (Reached("pulse1", .5f)) Hear(heart);
                    if (Reached("pulse2", 1.45f)) Hear(heart);
                    if (Reached("pulse3", 2.3f)) Hear(heart, .8f);
                    break;
            }
            if (Reached("cut", 0f) && (shot == NightShot || shot == GymShot || shot == ParkingShot)) Hear(rush, .35f);

            if (blackout > 0f) black.color = new Color(0f, 0f, 0f, Mathf.Max(black.color.a, blackout));
            flashLeft -= step;
            flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(flashLeft / .25f) * .75f);

            if (cries.isPlaying)
            {
                criesEnd -= step;
                if (criesEnd <= 0f) cries.Stop();
                else cries.volume = criesLoud * Mathf.Clamp01(criesEnd / .4f) * (narrator.isPlaying ? .55f : 1f);
            }

            toning.shadows.value = daylight ? new Color(.49f, .5f, .54f) : new Color(.38f, .52f, .58f);
            toning.highlights.value = daylight ? new Color(.62f, .55f, .43f) : new Color(.58f, .52f, .45f);
            toning.balance.value = -10f;
            fringe.intensity.value = split;
            focus.mode.value = focusAt > 0f ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off;
            if (focusAt > 0f)
            {
                focus.focusDistance.value = focusAt;
                focus.focalLength.value = 55f;
                focus.aperture.value = 4f;
            }

            Where(length);
        }

        // Where and when, typed out in the corner.
        void Where(float length)
        {
            string words = shot == SkyShot ? HudKit.T("STI COLLEGE  •  FOUNDATION WEEK  •  8:15 AM", "STI COLLEGE  •  FOUNDATION WEEK  •  8:15 NG UMAGA")
                : shot == HallShot ? HudKit.T("THE SAME DAY  •  5:50 PM", "SA ARAW DING IYON  •  5:50 NG HAPON")
                : shot == NightShot ? HudKit.T("THAT NIGHT  •  11:30 PM", "NOONG GABI  •  11:30 NG GABI") : null;
            if (words == null || time < .5f) { place.alpha = 0f; return; }
            place.text = words;
            place.maxVisibleCharacters = Mathf.CeilToInt((time - .5f) * 32f);
            place.alpha = Mathf.Clamp01((length - time - .2f) / .4f);
        }

        void HoldLook(bool paused)
        {
            foreach (var source in new[] { cries, extra })
                if (source != null) { if (paused) source.Pause(); else source.UnPause(); }
        }

        void Restore()
        {
            if (!looked) return;
            looked = false;
            Daylight(false);
            if (stage != null) { stage.gameObject.SetActive(false); Destroy(stage.gameObject); }
            foreach (var asset in made) if (asset != null) Destroy(asset);
        }
    }
}
