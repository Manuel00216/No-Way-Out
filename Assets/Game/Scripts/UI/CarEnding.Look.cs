using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowHalls
{
    // What a film crew adds on top: inserts, light beams, smoke, the colour grade, the side mirror and sound effects.
    public sealed partial class CarEnding
    {
        const float Mirrored = 26.55f;

        struct Puff
        {
            public Transform piece;
            public SpriteRenderer face;
            public Vector3 velocity;
            public Color tint;
            public float age, life, size;
        }

        struct Shard
        {
            public Transform piece;
            public Vector3 velocity, spin;
        }

        Puff[] puffs;
        int nextPuff;
        readonly List<Shard> shards = new List<Shard>();
        readonly Transform[] streaks = new Transform[2];
        Material beamCone;
        readonly List<GameObject> cones = new List<GameObject>();
        SplitToning toning;
        ChromaticAberration fringe;
        DepthOfField focus;
        Camera rear;
        GameObject mirrorGlass;
        Light tailGlow;
        TextMeshProUGUI place;
        Image rule;
        AudioClip boom, whoosh, screech, clunk, jingle, thud;
        float focusAt, tilt, exhaustIn, stepIn;
        bool outside;
        Part heard;

        // The hunters' voices: each has its own source, so one can fade while the next begins.
        AudioClip moan, dying, scream, shrieks;
        readonly AudioSource[] throats = new AudioSource[3];
        readonly float[] criesEnd = new float[3], criesLoud = new float[3];
        int nextCry;

        // A quiet recording brought up to full strength.
        AudioClip Louder(string path)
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

        // Plays part of a recording: from this second of it, for this long.
        void Cry(AudioClip clip, float from, float length, float loud)
        {
            if (clip == null) return;
            nextCry = (nextCry + 1) % throats.Length;
            var throat = throats[nextCry];
            throat.Stop();
            throat.clip = clip;
            throat.time = Mathf.Min(from, clip.length - .1f);
            throat.volume = loud;
            criesLoud[nextCry] = loud;
            criesEnd[nextCry] = now + length;
            throat.Play();
        }

        void Throats()
        {
            // On the beats of the music.
            if (Once("moan0", .9f)) Cry(moan, 1.6f, 2.8f, .28f);
            if (Once("moan1", 11.6f)) Cry(moan, 1.7f, 2.4f, 1f);
            if (Once("scream1", 13.8f)) Cry(scream, .35f, 2f, .9f);
            if (Once("moan2", 15.9f)) Cry(moan, 3.5f, 2.1f, .4f);
            if (Once("scream2", 19.05f)) Cry(shrieks, 8.45f, 2.5f, .55f);
            if (Once("scream3", 25.66f)) Cry(shrieks, 16.3f, 2.1f, .8f);
            if (Once("dying", 27.62f)) Cry(dying, 2f, 3.8f, .8f);
            if (Once("scream4", 29.1f)) Cry(shrieks, 24.7f, 2.3f, .28f);
            for (int i = 0; i < throats.Length; i++)
            {
                if (!throats[i].isPlaying) continue;
                if (now >= criesEnd[i]) { throats[i].Stop(); continue; }
                // They fade at the end, and step back when someone speaks.
                throats[i].volume = criesLoud[i] * Mathf.Clamp01((criesEnd[i] - now) / .5f) * (voice.isPlaying ? .45f : 1f);
            }
        }

        void HoldThroats(bool paused)
        {
            foreach (var throat in throats)
                if (throat != null) { if (paused) throat.Pause(); else throat.UnPause(); }
        }

        void BuildLook()
        {
            toning = profile.Add<SplitToning>(true);
            fringe = profile.Add<ChromaticAberration>(true);
            focus = profile.Add<DepthOfField>(true);
            focus.mode.value = DepthOfFieldMode.Off;

            BuildBeams();

            var soft = Disc("smoke", Color.white, 0f);
            puffs = new Puff[130];
            for (int i = 0; i < puffs.Length; i++)
            {
                var piece = i == 0 ? soft : Group("smoke", set, Vector3.zero);
                var face = i == 0 ? soft.GetComponent<SpriteRenderer>() : piece.gameObject.AddComponent<SpriteRenderer>();
                if (i > 0) face.sprite = soft.GetComponent<SpriteRenderer>().sprite;
                piece.gameObject.SetActive(false);
                puffs[i] = new Puff { piece = piece, face = face };
            }
            for (int i = 0; i < streaks.Length; i++) streaks[i] = Disc("streak", new Color(.62f, .78f, 1f, .5f), 0f);

            BuildMirror();

            tailGlow = Group("tail glow", car, new Vector3(0f, 1f, -2.6f)).gameObject.AddComponent<Light>();
            tailGlow.type = LightType.Point;
            tailGlow.color = new Color(1f, .16f, .1f);
            tailGlow.range = 15f;
            tailGlow.intensity = 0f;

            place = HudKit.Label(transform, string.Empty, 17, HudKit.Paper);
            place.alignment = TextAlignmentOptions.Left;
            place.characterSpacing = 14f;
            HudKit.Place(place.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(54, 112), new Vector2(760, 28));
            rule = HudKit.Box("Rule", transform, Color.clear);
            HudKit.Place(rule.rectTransform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 79), new Vector2(0, 2));

            BuildEffectsSound();
        }

        // Shafts of light in the damp air.
        void BuildBeams()
        {
            var shaft = Resources.Load<Material>("Story/CarBeam");
            if (shaft == null) return;
            var fade = new Texture2D(64, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
                for (int y = 0; y < 4; y++)
                    fade.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(1f - x / 63f, 2f)));
            fade.Apply();
            made.Add(fade);
            beamCone = new Material(shaft) { mainTexture = fade };
            made.Add(beamCone);
            const int sides = 18;
            foreach (var wide in new[] { 1f, .55f })
            {
                var points = new List<Vector3>();
                var uv = new List<Vector2>();
                var faces = new List<int>();
                for (int i = 0; i <= sides; i++)
                {
                    float angle = i / (float)sides * Mathf.PI * 2f;
                    var around = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                    points.Add(around * (.06f * wide));
                    uv.Add(new Vector2(0f, .5f));
                    points.Add(around * (1.15f * wide) + Vector3.forward * 6.5f);
                    uv.Add(new Vector2(1f, .5f));
                    if (i == sides) break;
                    int a = i * 2;
                    faces.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
                }
                var mesh = new Mesh();
                mesh.SetVertices(points);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateBounds();
                made.Add(mesh);
                foreach (var lamp in beams)
                    cones.Add(Piece(lamp.transform, mesh, Vector3.zero, Quaternion.identity, Vector3.one, beamCone).gameObject);
            }
        }

        void BuildMirror()
        {
            var face = Resources.Load<Material>("Story/CarMirror");
            if (face == null) return;
            var picture = new RenderTexture(384, 232, 16);
            made.Add(picture);
            var shown = new Material(face) { mainTexture = picture };
            made.Add(shown);
            var mesh = new Mesh
            {
                vertices = new[] { new Vector3(-.095f, -.055f), new Vector3(-.095f, .055f), new Vector3(.095f, .055f), new Vector3(.095f, -.055f) },
                // Left and right swapped, as in a real mirror.
                uv = new[] { new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(0, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            made.Add(mesh);
            mirrorGlass = Piece(car, mesh, new Vector3(-1.07f, 1.05f, .587f), Quaternion.identity, Vector3.one, shown).gameObject;
            mirrorGlass.SetActive(false);
            rear = new GameObject("Mirror camera").AddComponent<Camera>();
            rear.transform.SetParent(set, false);
            rear.CopyFrom(view);
            rear.depth = 40;
            rear.targetTexture = picture;
            rear.fieldOfView = 34f;
            rear.enabled = false;
        }

        void BuildEffectsSound()
        {
            moan = Louder("Story/zombie_moan");
            dying = Louder("Story/zombie_dying");
            scream = Resources.Load<AudioClip>("Story/zombie_scream");
            shrieks = Resources.Load<AudioClip>("Story/zombie_scream_f");
            for (int i = 0; i < throats.Length; i++) throats[i] = Source("Hunter voice", 0f);
            var random = new System.Random(11);
            float Noise() => (float)(random.NextDouble() * 2 - 1);
            float soft = 0f;
            float Turn(float t, float f) => Mathf.Sin(2f * Mathf.PI * f * t);
            boom = Clip("Boom", 1.4f, t => Turn(t, 44f) * Mathf.Exp(-t * 3f) * .85f + Noise() * Mathf.Exp(-t * 22f) * .25f);
            whoosh = Clip("Whoosh", .55f, t => (soft += (Noise() - soft) * (.04f + t * .5f)) * Mathf.Pow(Mathf.Sin(Mathf.PI * t / .55f), 3f) * 1.6f);
            screech = Clip("Screech", .9f, t => (Turn(t, 930f + 40f * Turn(t, 9f)) * .26f + Turn(t, 1385f + 55f * Turn(t, 6f)) * .16f + Noise() * .2f) *
                Mathf.Clamp01(t * 14f) * Mathf.Clamp01((.9f - t) * 3f));
            clunk = Clip("Clunk", .22f, t => Turn(t, 140f) * Mathf.Exp(-t * 30f) + Noise() * Mathf.Exp(-t * 90f) * .55f);
            jingle = Clip("Keys", .5f, t =>
            {
                float sum = 0f;
                for (int i = 0; i < 6; i++)
                {
                    float since = t - i * .055f - (i % 2) * .02f;
                    if (since > 0f) sum += Turn(since, 3100f + 430f * ((i * 5) % 7)) * Mathf.Exp(-since * 46f) * .3f;
                }
                return sum;
            });
            thud = Clip("Step", .2f, t => Turn(t, 72f) * Mathf.Exp(-t * 26f) * .8f + Noise() * Mathf.Exp(-t * 75f) * .3f);
        }

        // The inserts a camera crew would shoot separately, cut in on the beat.
        void Cutaway(ref Vector3 eye, ref Vector3 look, ref float fov, ref float light, ref float hand)
        {
            Vector3 At(float x, float y, float z) => car.TransformPoint(new Vector3(x, y, z));
            focusAt = 0f;
            tilt = part == Part.Behind ? 4.5f : part == Part.Scare ? -7f * Mathf.Exp(-time * 1.4f) : part == Part.Roar ? -3f : 0f;
            outside = !(part == Part.Key || part == Part.Dies || part == Part.Scare || part == Part.Pray || part == Part.Horn || part == Part.Morning);
            if (now >= 3.28f && now < 4.5f) focusAt = Vector3.Distance(eye, look);
            if (part == Part.Lamps) focusAt = 2f;
            if (part == Part.Morning && now < 34.2f) focusAt = Vector3.Distance(eye, rider != null ? seat.position + Vector3.up * 1.55f : look);

            if (now >= 5.55f && now < 6.45f || now >= 17.38f && now < 18.02f)
            {
                // The key.
                float push = now < 12f ? Mathf.InverseLerp(5.55f, 6.45f, now) : Mathf.InverseLerp(17.38f, 18.02f, now);
                eye = At(.07f, 1.07f, .23f - .03f * (1f - push));
                look = At(-.215f, .885f, .46f);
                fov = Mathf.Lerp(31f, 25f, push);
                light = .22f;
                hand = .004f;
                outside = false;
                focusAt = Vector3.Distance(eye, look);
            }
            else if (now >= 16.72f && now < 17.38f)
            {
                // Both of you through the windscreen, and the hunter still at your window.
                float push = Mathf.InverseLerp(16.72f, 17.38f, now);
                eye = Vector3.Lerp(At(.2f, 1.42f, 2.75f), At(.1f, 1.38f, 2.45f), push);
                look = At(-.18f, 1.13f, -.1f);
                fov = 31f;
                light = .9f;
                hand = .006f;
                outside = true;
                tilt = 3f;
                focusAt = Vector3.Distance(eye, look);
            }
            else if (now >= 18.5f && now < 19.1f)
            {
                // The back wheel biting the floor.
                eye = At(-2.05f, .3f, -2.35f);
                look = At(-.75f, .4f, -1.2f);
                fov = 46f;
                light = 1.6f;
                hand = .02f;
                outside = true;
                tilt = -5f;
                focusAt = Vector3.Distance(eye, At(-.82f, .34f, -1.32f));
            }
            else if (now >= 23.55f && now < 24.15f)
            {
                // From the road, as it comes through at you.
                eye = new Vector3(2.15f, .45f, -17.4f);
                look = new Vector3(4.9f, 1.05f, -12.6f);
                fov = 46f;
                light = 1.5f;
                outside = true;
                tilt = 5f;
            }
            else if (now >= Mirrored && now < 27.62f)
            {
                // They are in the side mirror.
                float push = Mathf.InverseLerp(Mirrored, 27.62f, now);
                eye = At(-1.2f - .02f * (1f - push), 1.1f, .17f - .06f * (1f - push));
                look = At(-1.07f, 1.047f, .59f);
                fov = Mathf.Lerp(34f, 29f, push);
                light = .25f;
                hand = .005f;
                outside = true;
                focusAt = Vector3.Distance(eye, look);
            }
        }

        void Smoke(Vector3 at, Vector3 velocity, float size, float life, Color tint)
        {
            nextPuff = (nextPuff + 1) % puffs.Length;
            var puff = puffs[nextPuff];
            puff.piece.position = at;
            puff.velocity = velocity;
            puff.size = size;
            puff.life = life;
            puff.age = 0f;
            puff.tint = tint;
            puff.face.color = Color.clear;
            puff.piece.gameObject.SetActive(true);
            puffs[nextPuff] = puff;
        }

        static float Roll(float from, float to) => UnityEngine.Random.Range(from, to);

        void FlySmoke(float step)
        {
            for (int i = 0; i < puffs.Length; i++)
            {
                var puff = puffs[i];
                if (!puff.piece.gameObject.activeSelf) continue;
                puff.age += step;
                float k = puff.age / puff.life;
                if (k >= 1f) { puff.piece.gameObject.SetActive(false); puffs[i] = puff; continue; }
                puff.piece.position += puff.velocity * step;
                puff.velocity *= Mathf.Exp(-step * 1.4f);
                puff.piece.rotation = view.transform.rotation;
                puff.piece.localScale = Vector3.one * (puff.size * (.5f + 1.5f * k));
                var tint = puff.tint;
                tint.a *= Mathf.Clamp01(k * 8f) * (1f - k);
                puff.face.color = tint;
                puffs[i] = puff;
            }
        }

        // Pieces of the gate, thrown out into the road.
        void Shatter(Vector3 at)
        {
            Material iron = Paint("#3a3d44", .6f), rust = Paint("#7a2a22", .4f);
            for (int i = 0; i < 26; i++)
            {
                var piece = Box(set, 0f, 0f, 0f, Roll(.03f, .07f), Roll(.03f, .07f), Roll(.12f, .6f), i % 3 == 0 ? rust : iron);
                piece.position = at + new Vector3(Roll(-1.6f, 1.6f), Roll(-.8f, 1.1f), 0f);
                shards.Add(new Shard
                {
                    piece = piece,
                    velocity = new Vector3(Roll(-4f, 3f), Roll(1f, 5.5f), Roll(-11f, -4f)),
                    spin = UnityEngine.Random.onUnitSphere * Roll(200f, 720f),
                });
            }
            for (int i = 0; i < 16; i++)
                Smoke(at + new Vector3(Roll(-2f, 2f), Roll(-1f, .6f), 0f), new Vector3(Roll(-1.5f, 1.5f), Roll(0f, 1.2f), Roll(-3f, .5f)),
                    Roll(.9f, 1.8f), Roll(1.4f, 2.4f), new Color(.55f, .57f, .62f, .38f));
        }

        void FlyShards(float step)
        {
            for (int i = 0; i < shards.Count; i++)
            {
                var shard = shards[i];
                if (shard.piece.position.y <= .05f) continue;
                shard.velocity += Vector3.down * 9f * step;
                shard.piece.position += shard.velocity * step;
                shard.piece.Rotate(shard.spin * step, Space.World);
                shards[i] = shard;
            }
        }

        // Everything that changes from frame to frame on top of the shot itself. beam is how bright the headlamps are.
        void Dress(float step, float slow, float beam)
        {
            Vector3 At(float x, float y, float z) => car.TransformPoint(new Vector3(x, y, z));
            bool aboard = now >= 4.55f;
            if (driver != null) driver.gameObject.SetActive(aboard && outside);
            if (hands != null) hands.gameObject.SetActive(aboard && !outside);
            foreach (var glint in glints) glint.SetActive(outside);
            cabin.intensity = now >= 16.72f && now < 17.38f ? .55f : part >= Part.Morning ? .15f : .28f;

            // The wheel follows the road; the key turns while the starter grinds.
            wheelHold.localRotation = Quaternion.Euler(24f, 0f, 0f) * Quaternion.Euler(0f, 0f, -steer * 2f);
            bool cranking = now >= 5.4f && now < 6.6f || now >= 7.6f && now < 8.8f || now >= 16.8f && now < 18.02f || now >= 18.02f;
            ignition.localRotation = Quaternion.Euler(0f, 0f, cranking ? -42f + (now < 18.02f ? Mathf.Sin(now * 60f) * 3f : 0f) : 0f);
            needle.localRotation = Quaternion.Euler(0f, 0f, 120f - 220f * Mathf.Clamp01(engine.volume * 2f * (engine.pitch - .6f)));
            PosePeople();

            // Wheelspin, exhaust and the landing off the ramp.
            bool burning = now >= 18.1f && now < 19.35f;
            if (burning)
            {
                extraSpin += step * 1900f;
                foreach (var x in new[] { -.82f, .82f })
                    Smoke(At(x, .12f, -1.55f), car.TransformDirection(new Vector3(x * Roll(.2f, 1.2f), Roll(.2f, .9f), Roll(-2.6f, -1f))),
                        Roll(.6f, 1.05f), Roll(.9f, 1.6f), new Color(.74f, .76f, .8f, .5f));
            }
            exhaustIn -= step * slow;
            if (engine.volume > .06f && part < Part.Morning && exhaustIn <= 0f)
            {
                exhaustIn = .07f;
                Smoke(At(.55f, .31f, -2.28f), car.TransformDirection(new Vector3(Roll(-.15f, .25f), Roll(.1f, .4f), Roll(-1.4f, -.7f))),
                    Roll(.18f, .34f), Roll(.7f, 1.1f), new Color(.6f, .62f, .66f, .22f));
            }
            if (part == Part.Ramp && travelled > rampOut + 4.2f && fired.Add("landed"))
            {
                foreach (var x in new[] { -.8f, .8f })
                {
                    Burst(At(x, .1f, 1.3f), 14, 2.6f);
                    for (int i = 0; i < 5; i++)
                        Smoke(At(x, .15f, Roll(-1.3f, 1.3f)), new Vector3(Roll(-1f, 1f), Roll(.1f, .6f), Roll(-1f, 1f)), .8f, 1.2f, new Color(.5f, .5f, .52f, .3f));
                }
                Play(boom, .6f);
            }
            FlySmoke(step * slow);
            FlyShards(step * slow);

            // Beams and lens streaks.
            if (beamCone != null)
            {
                float shaft = beam * (part >= Part.Morning ? .25f : outside ? 1f : .45f);
                beamCone.color = new Color(1f, .9f, .68f, .085f * shaft);
                foreach (var cone in cones) cone.SetActive(shaft > .05f);
            }
            for (int i = 0; i < streaks.Length; i++)
            {
                bool seen = flares[i].gameObject.activeSelf && part < Part.Morning;
                streaks[i].gameObject.SetActive(seen);
                if (!seen) continue;
                streaks[i].SetPositionAndRotation(flares[i].position, view.transform.rotation);
                float size = flares[i].localScale.x;
                streaks[i].localScale = new Vector3(size * 5.5f, size * .07f, 1f);
            }

            // The mirror, and the red of the tail lamps on whoever runs after you.
            if (rear != null)
            {
                rear.enabled = now >= Mirrored && now < 27.62f;
                mirrorGlass.SetActive(rear.enabled);
                if (rear.enabled)
                {
                    float push = Mathf.InverseLerp(Mirrored, 27.62f, now);
                    int i = 0;
                    foreach (var runner in runners)
                    {
                        if (runner.body == null) continue;
                        var spot = car.TransformPoint(new Vector3(-1.75f - (i % 3) * .8f, 0f, -6f - i * 1.1f + push * 2.4f));
                        spot.y = 0f;
                        var ahead = Flat(car.forward).normalized;
                        runner.body.SetPositionAndRotation(spot, Quaternion.LookRotation(ahead));
                        runner.to = spot + ahead * 8f;
                        i++;
                    }
                    var from = car.TransformPoint(new Vector3(-1.16f, 1.12f, -.02f));
                    rear.transform.SetPositionAndRotation(from, Quaternion.LookRotation(car.TransformPoint(new Vector3(-2.2f, .8f, -8f)) - from));
                    rear.fieldOfView = 27f;
                }
            }
            tailGlow.intensity = part == Part.LookBack ? 28f : 0f;

            // Colour: teal shadows and warm lights; the lens splits colour on the hits.
            float warm = Mathf.Clamp01((now - 31.5f) / 3f);
            toning.shadows.value = Color.Lerp(new Color(.38f, .52f, .58f), new Color(.52f, .46f, .55f), warm);
            toning.highlights.value = Color.Lerp(new Color(.58f, .52f, .45f), new Color(.68f, .54f, .38f), warm);
            toning.balance.value = -12f;
            fringe.intensity.value = .09f + .7f * Ring(6f);
            focus.mode.value = focusAt > 0f ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Off;
            if (focusAt > 0f)
            {
                focus.focusDistance.value = focusAt;
                focus.focalLength.value = focusAt < .8f ? 42f : 70f;
                focus.aperture.value = 4.5f;
            }

            Titles();
            Noises(step);
        }

        // Where and when, typed out in the corner, and a gold rule under the last title.
        void Titles()
        {
            string words = null;
            float from = 0f, to = 0f;
            if (now < 5f)
            {
                words = HudKit.T("BASEMENT PARKING  •  2:47 AM", "PARADAHAN SA BASEMENT  •  2:47 NG MADALING-ARAW");
                from = .9f; to = 4.4f;
            }
            else if (now > 32f && now < 35.4f)
            {
                words = HudKit.T("THE HIGHWAY  •  5:58 AM", "SA HIGHWAY  •  5:58 NG UMAGA");
                from = 32.1f; to = 35.2f;
            }
            if (words == null || now < from) place.alpha = 0f;
            else
            {
                place.text = words;
                place.maxVisibleCharacters = Mathf.CeilToInt((now - from) * 30f);
                place.alpha = Mathf.Clamp01((to - now) / .4f);
            }
            float since = now - 35.44f;
            var gold = new Color(.79f, .64f, .36f, Mathf.Clamp01((since - .5f) / .3f) * Mathf.Clamp01((CreditsAt - now) / .5f));
            rule.color = gold;
            rule.rectTransform.sizeDelta = new Vector2(620f * Mathf.SmoothStep(0f, 1f, (since - .5f) / 1.1f), 2f);
        }

        void Noises(float step)
        {
            Throats();
            // A rush of air into the faster shots, and a low blow with the music's big hits.
            if (heard != part)
            {
                heard = part;
                if (part == Part.Behind || part == Part.Ramp || part == Part.Horn || part == Part.Away || part == Part.Dark || part == Part.Hero)
                    Play(whoosh, .5f);
            }
            for (int i = 1; i < Hits.Length; i++) if (Once("boom" + i, Hits[i])) Play(boom, .45f);
            if (Once("keys", 5.18f)) Play(jingle, .7f);
            if (Once("keys2", 17.4f)) Play(jingle, .45f);
            if (Once("gear", 18.12f)) Play(clunk);
            if (Once("burn", 18.45f)) Play(screech, .5f);
            if (Once("bend", 25.8f)) Play(screech, .35f);
            // Ferdie's feet on the concrete.
            if (part == Part.Wide && friend.gameObject.activeSelf && now > .7f && now < 2.9f)
            {
                stepIn -= step;
                if (stepIn <= 0f) { stepIn = .29f; Play(thud, .5f); }
            }
        }
    }
}
