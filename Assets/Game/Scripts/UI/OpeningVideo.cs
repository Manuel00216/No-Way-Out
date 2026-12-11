using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowHalls
{
    // The opening film of a new game: a narrated camera tour of the real school, shot live.
    public sealed partial class OpeningVideo : MonoBehaviour
    {
        sealed class Shot
        {
            public Vector3 from, to, lookFrom, lookTo;
            public float fovFrom = 55f, fovTo = 55f, minimum = 4f;
            public string english, tagalog;
        }

        // Shot order matches the narrator files narrator1 to narrator11.
        static Shot[] Script() => new[]
        {
            // 1. High over the school grounds in the morning, coming down toward the classrooms.
            new Shot { from = new Vector3(-3.4f, 10.5f, -11.4f), to = new Vector3(-1.2f, 4.6f, -8.4f), lookFrom = new Vector3(15f, 3.5f, 9f), lookTo = new Vector3(13f, 1.8f, 5f), fovFrom = 60f, fovTo = 54f, minimum = 6f,
                english = "STI College. It started as an ordinary school day.", tagalog = "STI College. Nagsimula ito sa isang ordinaryong araw sa eskuwela." },
            // 2. Walking into the courtyard.
            new Shot { from = new Vector3(3f, 1.8f, -10f), to = new Vector3(5.5f, 1.8f, -2f), lookFrom = new Vector3(18f, 3f, 8f), lookTo = new Vector3(18f, 3.5f, 10f),
                english = "Classes. Friends. Foundation Week.", tagalog = "Mga klase. Mga kaibigan. Foundation Week." },
            // 3. Down a hallway as the lights fail.
            new Shot { from = new Vector3(22f, 1.6f, 3.5f), to = new Vector3(22f, 1.5f, 9f), lookFrom = new Vector3(22f, 1.4f, 20f), lookTo = new Vector3(22f, 1.4f, 20f), fovFrom = 60f, fovTo = 52f,
                english = "Then a mysterious outbreak spread through the campus.", tagalog = "Hanggang sa kumalat ang isang misteryosong outbreak sa campus." },
            // 4. A slow turn across an empty classroom.
            new Shot { from = new Vector3(18.2f, 2.3f, 2.5f), to = new Vector3(17f, 1.9f, 2.8f), lookFrom = new Vector3(11f, .9f, 5.5f), lookTo = new Vector3(14f, .8f, 7.5f),
                english = "By nightfall, the classrooms were empty.", tagalog = "Pagsapit ng gabi, wala nang tao sa mga silid-aralan." },
            // 5. Along the second floor.
            new Shot { from = new Vector3(14f, 5.33f, 39f), to = new Vector3(17.5f, 5.28f, 39f), lookFrom = new Vector3(30f, 5.08f, 39f), lookTo = new Vector3(30f, 5.08f, 39f), minimum = 3.8f,
                english = "On the second floor, doors were left open.", tagalog = "Sa ikalawang palapag, nakabukas ang mga pinto." },
            // 6. The long third floor corridor.
            new Shot { from = new Vector3(26f, 8.83f, 2.5f), to = new Vector3(26.1f, 8.78f, 6.5f), lookFrom = new Vector3(26.5f, 8.58f, 18f), lookTo = new Vector3(26.5f, 8.58f, 18f), minimum = 3.8f,
                english = "On the third, no one answered.", tagalog = "Sa ikatlo, walang sumasagot." },
            // 7. Sweeping across the gym.
            new Shot { from = new Vector3(23f, 9.68f, 44f), to = new Vector3(25f, 9.2f, 42f), lookFrom = new Vector3(35f, 8.1f, 33f), lookTo = new Vector3(27f, 8.5f, 28.5f), fovFrom = 62f, fovTo = 54f, minimum = 4.2f,
                english = "The gym went silent.", tagalog = "Tumahimik ang gym." },
            // 8. Down in the underground parking.
            new Shot { from = new Vector3(3f, -1.15f, 39.5f), to = new Vector3(6f, -1.35f, 39.8f), lookFrom = new Vector3(15f, -1.85f, 40.5f), lookTo = new Vector3(15f, -1.85f, 40.5f), minimum = 4f,
                english = "And below, something was waiting.", tagalog = "At sa ilalim, may naghihintay." },
            // 9. Something comes down the corridor toward us.
            new Shot { from = new Vector3(22f, 1.2f, 14f), to = new Vector3(22f, 1.2f, 13f), lookFrom = new Vector3(22f, 1.3f, 3f), lookTo = new Vector3(22f, 1.3f, 3f), fovFrom = 45f, fovTo = 36f,
                english = "Some people turned into cannibals.", tagalog = "Ang ilan ay naging mga kanibal." },
            // 10. Pushing in on the chained gate, then the title.
            new Shot { from = new Vector3(4.7f, 1.7f, -4f), to = new Vector3(4.7f, 1.55f, -9.2f), lookFrom = new Vector3(4.7f, 2f, -20f), lookTo = new Vector3(4.7f, 1.6f, -20f), fovFrom = 58f, fovTo = 46f, minimum = 7f,
                english = "Find the keys. Hide when they come. Get out alive.", tagalog = "Maghanap ng mga susi. Magtago kapag may papalapit. Makalabas nang buhay." },
            // 11. Black. The wake-up follows.
            new Shot { from = new Vector3(20.5f, 1.2f, 31f), to = new Vector3(20.5f, 1.2f, 31f), lookFrom = new Vector3(20.5f, 1.2f, 35f), lookTo = new Vector3(20.5f, 1.2f, 35f), minimum = 3.2f,
                english = "And you... remember nothing.", tagalog = "At ikaw... wala kang maalala." },
        };

        const int HallShot = 2, ParkingShot = 7, CrossingShot = 8, GateShot = 9, BlackShot = 10;
        const float Lead = .6f, Tail = .7f, Fade = .55f;
        // How long the title holds at the end of the gate shot.
        const float TitleTime = 4.4f;

        FirstPersonMotor player;
        Action finished;
        Shot[] shots;
        AudioClip[] narration;
        float[] lengths;
        int shot = -1;
        float time;
        bool tagalogChosen, done, held;

        Camera view;
        Canvas canvas;
        Image black;
        TextMeshProUGUI caption, title, titleShadow, tagline, hint;
        Image titleLine;
        bool whispered;
        AudioSource narrator, music, effects, wind;
        AudioClip hit;
        AudioClip[] growls;
        VolumeProfile profile;
        Light fill;
        GameObject actor;
        readonly List<Canvas> hidden = new List<Canvas>();
        readonly List<Renderer> patrols = new List<Renderer>();

        public int ShotNumber => shot + 1;
        public int ShotCount => shots.Length;

        public static OpeningVideo Play(FirstPersonMotor player, Action finished)
        {
            var video = new GameObject("Opening video").AddComponent<OpeningVideo>();
            video.player = player;
            video.finished = finished;
            video.Begin();
            return video;
        }

        void Begin()
        {
            player.Restrained = true;
            shots = Script();
            tagalogChosen = HudKit.T("en", "tl") == "tl";
            narration = new AudioClip[shots.Length];
            lengths = new float[shots.Length];
            for (int i = 0; i < shots.Length; i++)
            {
                narration[i] = Resources.Load<AudioClip>($"Story/narrator{i + 1}_{(tagalogChosen ? "tl" : "en")}");
                float spoken = narration[i] != null ? narration[i].length : 3f;
                // The gate holds longer, so the title lands after the narrator finishes.
                lengths[i] = Mathf.Max(shots[i].minimum, Lead + spoken + (i == GateShot ? TitleTime + .2f : Tail));
            }
            // The real patrols keep walking; keep them from wandering into a shot.
            foreach (var patrol in FindObjectsByType<LevelOnePatrol>(FindObjectsSortMode.None))
                foreach (var skin in patrol.GetComponentsInChildren<Renderer>())
                    if (skin.enabled) { patrols.Add(skin); skin.enabled = false; }
            BuildCamera();
            BuildScreen();
            BuildSound();
            BuildLook();
            Next();
        }

        void BuildCamera()
        {
            view = new GameObject("Film camera").AddComponent<Camera>();
            view.transform.SetParent(transform, false);
            var main = Camera.main;
            if (main != null) view.CopyFrom(main);
            view.depth = 50;
            var data = view.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            // Film colour: cool, contrasty, dark at the edges, with a little grain.
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Tonemapping>(true);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 1f; bloom.threshold.value = .9f; bloom.scatter.value = .7f;
            var colour = profile.Add<ColorAdjustments>(true);
            colour.postExposure.value = .55f; colour.contrast.value = 18f; colour.saturation.value = -15f;
            colour.colorFilter.value = new Color(.92f, 1f, .98f);
            var edge = profile.Add<Vignette>(true);
            edge.intensity.value = .38f; edge.smoothness.value = .45f;
            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.value = .35f;
            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 60;
            volume.profile = profile;
            // A soft light that travels with the camera, so dark rooms read on screen.
            fill = new GameObject("Film light").AddComponent<Light>();
            fill.transform.SetParent(view.transform, false);
            fill.type = LightType.Point;
            fill.color = new Color(.6f, .75f, .9f);
            fill.range = 11f;
        }

        void BuildScreen()
        {
            foreach (var other in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (other.enabled) { hidden.Add(other); other.enabled = false; }
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 600;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);

            black = HudKit.Box("Fade", transform, Color.black);
            HudKit.Stretch(black.rectTransform);
            // Cinema bars.
            foreach (var top in new[] { true, false })
            {
                var bar = HudKit.Box("Bar", transform, Color.black);
                var rect = bar.rectTransform;
                rect.anchorMin = new Vector2(0, top ? 1 : 0);
                rect.anchorMax = new Vector2(1, top ? 1 : 0);
                rect.pivot = new Vector2(.5f, top ? 1 : 0);
                rect.sizeDelta = new Vector2(0, 80);
                rect.anchoredPosition = Vector2.zero;
            }
            caption = HudKit.Label(transform, string.Empty, 22, HudKit.Paper);
            caption.alignment = TextAlignmentOptions.Center;
            HudKit.Place(caption.rectTransform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 22), new Vector2(1100, 40));
            // A blood-red copy sits just behind the title.
            titleShadow = TitleText(new Color(.62f, .03f, .02f));
            title = TitleText(HudKit.Paper);
            titleLine = HudKit.Box("Title line", transform, new Color(.62f, .03f, .02f, 0f));
            HudKit.Place(titleLine.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -42), new Vector2(0, 3));
            tagline = HudKit.Label(transform, HudKit.T("THERE IS NO ESCAPE", "WALANG MAKAKALABAS"), 22, HudKit.Paper);
            tagline.alignment = TextAlignmentOptions.Center;
            tagline.characterSpacing = 28f;
            HudKit.Place(tagline.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -84), new Vector2(1200, 34));
            tagline.alpha = 0f;
            hint = HudKit.Label(transform, HudKit.T("SPACE or click: skip", "SPACE o click: laktawan"), 14, HudKit.Muted);
            hint.alignment = TextAlignmentOptions.Right;
            HudKit.Place(hint.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -28), new Vector2(400, 24));
        }

        TextMeshProUGUI TitleText(Color colour)
        {
            var text = HudKit.Title(transform, "NO WAY OUT", 118, colour);
            text.alignment = TextAlignmentOptions.Center;
            text.characterSpacing = 12f;
            HudKit.Place(text.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 30), new Vector2(1250, 170));
            text.alpha = 0f;
            return text;
        }

        AudioSource Source(string name, float volume)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.spatialBlend = 0f;
            source.volume = volume;
            source.playOnAwake = false;
            return source;
        }

        void BuildSound()
        {
            narrator = Source("Narrator", 1f);
            music = Source("Music", .35f);
            effects = Source("Effects", .55f);
            wind = Source("Wind", 0f);
            wind.clip = Resources.Load<AudioClip>("Story/wind");
            wind.loop = true;
            wind.Play();
            hit = Boom();
            music.clip = Resources.Load<AudioClip>("Story/music");
            music.loop = true;
            music.Play();
            growls = Resources.LoadAll<AudioClip>("Cannibal/Growls_m");
        }

        // The deep hit under the title.
        static AudioClip Boom()
        {
            const int rate = 22050;
            var samples = new float[rate * 3];
            var random = new System.Random(11);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                samples[i] = Mathf.Sin(2f * Mathf.PI * (62f - 14f * t) * t) * Mathf.Exp(-t * 1.6f) * .9f +
                    (float)(random.NextDouble() * 2 - 1) * Mathf.Exp(-t * 14f) * .4f;
            }
            var clip = AudioClip.Create("Title hit", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void Next()
        {
            shot++;
            time = 0f;
            if (actor != null) Destroy(actor);
            if (shot >= shots.Length) { Finish(); return; }
            caption.text = tagalogChosen ? shots[shot].tagalog : shots[shot].english;
            if (shot == CrossingShot) actor = Walker(new Vector3(22f, 0f, 3.4f), Vector3.forward);
            // Something standing still among the pillars.
            if (shot == ParkingShot) actor = Walker(new Vector3(10.5f, -2.85f, 39.6f), Vector3.left);
            Stage();
        }

        GameObject Walker(Vector3 at, Vector3 heading)
        {
            var cast = Resources.Load<LurkerCast>("LurkerCast");
            if (cast == null || cast.characters.Length < 2 || cast.characters[1] == null) return null;
            // Not a child of this object: its canvas is scaled to the screen, which would stretch the body.
            var body = Instantiate(cast.characters[1], at, Quaternion.LookRotation(heading));
            foreach (var driver in body.GetComponentsInChildren<CannibalAnimationDriver>()) Destroy(driver);
            var animator = body.GetComponentInChildren<Animator>();
            if (animator != null) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            return body;
        }

        bool spoke, struck, cued;

        // One creepy sound for some shots: which shot, when in it, which file, how loud.
        static readonly (int shot, float at, string clip, float volume)[] Cues =
        {
            (3, .4f, "crow", .55f),      // the empty classroom at night
            (5, 1.8f, "whisper", .8f),   // third floor: no one answered
            (7, 2.4f, "laugh", .8f),     // parking: something was waiting
        };

        void Update()
        {
            if (done) return;
            if (player == null) { Destroy(gameObject); return; }
            Hold(player.Paused);
            if (player.Paused) return;

            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame) ||
                mouse != null && mouse.leftButton.wasPressedThisFrame) { Finish(); return; }

            // A slow first frame after loading must not swallow the first shot.
            time += Mathf.Min(Time.deltaTime, .05f);
            if (time >= lengths[shot]) { spoke = struck = cued = false; Next(); if (done) return; }
            Frame();
        }

        // Pausing brings back the game's menu and stops the film where it is.
        void Hold(bool paused)
        {
            if (paused == held) return;
            held = paused;
            canvas.enabled = !paused;
            HoldLook(paused);
            view.enabled = !paused;
            foreach (var other in hidden) if (other != null) other.enabled = paused;
            foreach (var source in new[] { narrator, music, effects, wind })
                if (paused) source.Pause(); else source.UnPause();
        }

        void Frame()
        {
            var current = shots[shot];
            float length = lengths[shot];
            float t = Mathf.SmoothStep(0f, 1f, time / length);
            var position = Vector3.Lerp(current.from, current.to, t);
            view.transform.position = position;
            view.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(current.lookFrom, current.lookTo, t) - position);
            view.fieldOfView = Mathf.Lerp(current.fovFrom, current.fovTo, t);

            float dark = 1f - Mathf.Clamp01(Mathf.Min(time, length - time) / Fade);
            fill.intensity = 2.2f;
            if (shot == HallShot)
            {
                // The lights stutter more and more.
                bool off = Mathf.PerlinNoise(time * 11f, 2f) < Mathf.Lerp(.1f, .5f, t);
                fill.intensity = off ? .1f : 2.6f;
                if (off) dark = Mathf.Max(dark, .45f);
            }
            if (shot == BlackShot) dark = 1f;
            black.color = new Color(0f, 0f, 0f, dark);

            caption.alpha = Mathf.Clamp01(Mathf.Min((time - Lead * .5f) / .4f, (length - time) / .5f));
            if (!spoke && time >= Lead)
            {
                spoke = true;
                if (narration[shot] != null) narrator.PlayOneShot(narration[shot]);
            }
            if (actor != null && shot == CrossingShot)
            {
                actor.transform.position += actor.transform.forward * (1.3f * Time.deltaTime);
                actor.GetComponentInChildren<Animator>()?.SetFloat("Speed", 1.4f);
                if (!struck && time >= 1.6f && growls.Length > 0) { struck = true; effects.PlayOneShot(growls[0]); }
            }
            foreach (var cue in Cues)
                if (!cued && cue.shot == shot && time >= cue.at)
                {
                    cued = true;
                    var sound = Resources.Load<AudioClip>("Story/" + cue.clip);
                    if (sound != null) effects.PlayOneShot(sound, cue.volume);
                }
            // Wind outdoors (street, courtyard, gate), barely there indoors.
            wind.volume = Mathf.MoveTowards(wind.volume, shot < 2 || shot == GateShot ? .25f : .04f, Time.deltaTime * .4f);
            // The title lands over the gate once the narrator has finished.
            float since = shot == GateShot ? time - (length - TitleTime) : -1f;
            Ending(since, length - time, dark);
            // The music falls away for the last line.
            music.volume = shot == BlackShot ? Mathf.Lerp(.16f, 0f, time / length) : since > .8f ? .16f : shot <= YardShot ? .14f : .35f;
            Dress(length);
        }

        // The title slams in over the darkened gate, glitches twice, and something whispers.
        void Ending(float since, float left, float dark)
        {
            bool showing = since >= 0f;
            float leave = Mathf.Clamp01(left / .35f);
            bool glitch = since > 1.9f && since < 1.99f || since > 2.12f && since < 2.18f || since > 3.35f && since < 3.42f;
            float seen = showing ? Mathf.Clamp01(since / .08f) * leave : 0f;

            if (showing)
            {
                black.color = new Color(0f, 0f, 0f, Mathf.Max(dark, .8f * Mathf.Clamp01(since / .18f)));
                caption.alpha = Mathf.Min(caption.alpha, 1f - since * 3f);
                float slam = 1f - Mathf.Pow(1f - Mathf.Clamp01(since / .4f), 3f);
                var size = Vector3.one * (Mathf.Lerp(1.5f, 1f, slam) + since * .014f);
                var shake = since < .55f ? UnityEngine.Random.insideUnitCircle * (12f * (1f - since / .55f)) : Vector2.zero;
                var rest = new Vector2(0f, 30f) + shake;
                title.rectTransform.localScale = titleShadow.rectTransform.localScale = size;
                title.rectTransform.anchoredPosition = rest;
                titleShadow.rectTransform.anchoredPosition = rest + (glitch ? new Vector2(18f, 0f) : new Vector2(5f, -5f));
            }
            title.alpha = glitch ? seen * .2f : seen;
            titleShadow.alpha = seen;
            titleLine.rectTransform.sizeDelta = new Vector2(620f * Mathf.SmoothStep(0f, 1f, (since - .35f) / .7f), 3f);
            var red = titleLine.color;
            red.a = seen;
            titleLine.color = red;
            tagline.alpha = showing ? Mathf.Clamp01((since - 1f) / .8f) * leave : 0f;
            hint.alpha = showing ? 0f : 1f;

            if (showing && !struck) { struck = true; effects.PlayOneShot(hit); }
            if (since >= 1.3f && !whispered)
            {
                whispered = true;
                var whisper = Resources.Load<AudioClip>("Story/iseeyou");
                if (whisper != null) narrator.PlayOneShot(whisper);
            }
        }

        public void Finish()
        {
            if (done) return;
            done = true;
            Restore();
            foreach (var other in hidden) if (other != null) other.enabled = true;
            foreach (var skin in patrols) if (skin != null) skin.enabled = true;
            if (player != null) player.Restrained = false;
            var then = finished;
            Destroy(gameObject);
            then?.Invoke();
        }

        void OnDestroy()
        {
            Restore();
            if (actor != null) Destroy(actor);
            if (profile != null) Destroy(profile);
            if (hit != null) Destroy(hit);
        }
    }
}
