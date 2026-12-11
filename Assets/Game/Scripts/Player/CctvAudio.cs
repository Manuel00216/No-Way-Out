using System;
using UnityEngine;

namespace HollowHalls
{
    // The monitor's sounds, made in code so that no sound file is needed: a steady electrical hum,
    // a soft beep when a cannibal walks into a feed, a switch click and a short burst of static.
    public static class CctvAudio
    {
        const int Rate = 44100;
        static AudioClip hum, beep, click, burst;

        public static AudioClip Hum => hum != null ? hum : hum = Build("CCTV hum", 2f, (t, rng) =>
        {
            // Whole numbers of cycles in two seconds, so the loop has no seam.
            float tone = Mathf.Sin(2f * Mathf.PI * 100f * t) * .5f + Mathf.Sin(2f * Mathf.PI * 200f * t) * .22f +
                Mathf.Sin(2f * Mathf.PI * 300f * t) * .1f + Mathf.Sin(2f * Mathf.PI * 7000f * t) * .018f;
            return (tone + ((float)rng.NextDouble() - .5f) * .05f) * .55f;
        });

        public static AudioClip Beep => beep != null ? beep : beep = Build("CCTV beep", .2f, (t, rng) =>
        {
            float attack = Mathf.Clamp01(t / .006f), fade = Mathf.Exp(-t * 17f);
            return (Mathf.Sin(2f * Mathf.PI * 1320f * t) * .8f + Mathf.Sin(2f * Mathf.PI * 1980f * t) * .2f) * attack * fade * .5f;
        });

        public static AudioClip Click => click != null ? click : click = Build("CCTV click", .06f, (t, rng) =>
        {
            float crack = ((float)rng.NextDouble() - .5f) * Mathf.Exp(-t * 260f);
            float thump = Mathf.Sin(2f * Mathf.PI * 150f * t) * Mathf.Exp(-t * 90f);
            return (crack * .8f + thump * .5f) * .7f;
        });

        public static AudioClip Burst => burst != null ? burst : burst = Build("CCTV static", .24f, (t, rng) =>
        {
            float shape = Mathf.Clamp01(t / .01f) * Mathf.Exp(-t * 13f);
            return ((float)rng.NextDouble() - .5f) * shape * .55f;
        });

        static AudioClip Build(string name, float seconds, Func<float, System.Random, float> sample)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            var rng = new System.Random(name.GetHashCode() & 0x7fff);
            for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate, rng), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
