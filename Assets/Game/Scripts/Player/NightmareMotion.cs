using System.Linq;
using UnityEngine;

namespace HollowHalls
{
    // Shared by all five levels. The original class name is retained for Unity script GUID compatibility.
    // Temporary visual copies only: inventory/save ownership is committed atomically by the interaction.
    public sealed class NightmareMotion : MonoBehaviour
    {
        Vector3 origin, destination;
        Quaternion rotation;
        float elapsed, duration;
        int mode;
        AudioClip sound;
        Transform view, hand;
        FirstPersonHands holder;
        Transform[] pieces;
        Vector3[] piecePositions;
        Quaternion[] pieceRotations;
        public static int ActiveVisuals { get; private set; }
        static NightmareMotion CopyVisual(Transform source, int motion, float seconds)
        {
            var go = new GameObject("Nightmare interaction motion");
            go.transform.SetPositionAndRotation(source.position, source.rotation);
            foreach (var filter in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || filter.GetComponent<TMPro.TMP_Text>() != null) continue;
                var original = filter.GetComponent<MeshRenderer>(); if (original == null) continue;
                var child = new GameObject(filter.name);
                child.transform.SetParent(go.transform, false);
                child.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                child.transform.localScale = filter.transform.lossyScale;
                child.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                child.AddComponent<MeshRenderer>().sharedMaterials = original.sharedMaterials;
            }
            var effect = go.AddComponent<NightmareMotion>();
            effect.origin = source.position; effect.rotation = source.rotation; effect.duration = seconds; effect.mode = motion;
            ActiveVisuals++; return effect;
        }
        public static void Collect(PickupInteractable source)
        {
            var effect = CopyVisual(source.transform, 0, .32f);
            var camera = Camera.main;
            effect.destination = camera == null ? source.transform.position + Vector3.up * .3f : camera.transform.position + camera.transform.forward * .6f - camera.transform.up * .14f;
            effect.Tone(700, .045f, .12f);
            // With hands, the item goes into the hand that reaches for it.
            var hands = LevelOneGame.Instance != null ? LevelOneGame.Instance.Player.GetComponent<FirstPersonHands>() : null;
            if (hands == null || hands.Palm == null) return;
            hands.Reach(source.transform.position);
            effect.hand = hands.Palm;
            effect.holder = hands;
            effect.duration = 1.25f;
        }
        public static void UseSupply(string kind)
        {
            var game = LevelOneGame.Instance; if (game == null || Camera.main == null) return;
            var source = game.GetComponentsInChildren<PickupInteractable>(true).FirstOrDefault(p => p.ItemId == kind || p.ItemId.EndsWith("_" + kind) || p.ItemId.Contains(".supply." + kind + "."));
            if (source == null) return;
            var effect = CopyVisual(source.transform, 4, .6f); effect.view = Camera.main.transform;
            effect.origin = new Vector3(.13f, -.26f, .55f); effect.destination = new Vector3(.10f, -.12f, .55f);
            effect.transform.position = effect.view.TransformPoint(effect.origin); effect.transform.rotation = effect.view.rotation;
            game.Player.GetComponent<FirstPersonHands>()?.Carry(effect.transform, .55f);
        }
        public static void OpenBarrier(GameObject source)
        {
            // A barrier hidden behind a dressed gate has nothing of its own to animate.
            var panel = source == null ? null : source.GetComponent<Renderer>();
            if (panel == null || !panel.enabled) return;
            var effect = CopyVisual(source.transform, 2, .5f); effect.destination = source.transform.position + Vector3.up * 3.8f;
        }
        public static void RemoveBoards(Transform source)
        {
            var effect = CopyVisual(source, 5, .55f); effect.destination = effect.origin;
            effect.pieces = effect.transform.Cast<Transform>().ToArray();
            effect.piecePositions = effect.pieces.Select(p => p.position).ToArray();
            effect.pieceRotations = effect.pieces.Select(p => p.rotation).ToArray();
            effect.Tone(175, .16f, .16f);
        }
        public static void GateUnlocked(Vector3 position)
        {
            var effect = new GameObject("Nightmare lock click").AddComponent<NightmareMotion>();
            effect.transform.position = position; effect.origin = effect.destination = position; effect.duration = .22f; effect.mode = 3;
            ActiveVisuals++; effect.Tone(950, .10f, .18f);
        }
        void Tone(float frequency, float seconds, float volume)
        {
            sound = MakeTone("Interaction", frequency, seconds, false);
            var audio = gameObject.AddComponent<AudioSource>(); audio.spatialBlend = .6f; audio.volume = volume; audio.maxDistance = 8; audio.rolloffMode = AudioRolloffMode.Linear; audio.clip = sound; audio.Play();
        }
        public static AudioClip MakeTone(string label, float frequency, float seconds, bool pulse)
        {
            int count = Mathf.CeilToInt(22050 * seconds); var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / 22050f; float envelope = pulse ? Mathf.Exp(-(t % .7f) * 12) : Mathf.Sin(Mathf.PI * i / count);
                data[i] = Mathf.Sin(2 * Mathf.PI * frequency * t) * envelope * .35f;
            }
            var clip = AudioClip.Create(label, count, 1, 22050, false); clip.SetData(data, 0); return clip;
        }
        void Update()
        {
            var game = LevelOneGame.Instance;
            if (game != null && game.Player.Paused) return;
            elapsed += Time.deltaTime; float t = Mathf.Clamp01(elapsed / duration);
            if (holder != null && holder.HoldingPaper) { Destroy(gameObject); return; }
            transform.position = Vector3.Lerp(origin, destination, t * t * (3 - 2 * t));
            if (mode == 0 && hand != null && hand.gameObject.activeInHierarchy)
            {
                float taken = Mathf.SmoothStep(0, 1, t / .2f);
                transform.position = Vector3.Lerp(origin, hand.position, taken);
                transform.rotation = rotation * Quaternion.Euler(0, taken * 25, taken * 10);
                // Small enough to sit in a palm.
                transform.localScale = Vector3.one * Mathf.Lerp(1f, .35f, taken) * (1f - Mathf.Clamp01((t - .86f) / .14f));
            }
            else if (mode == 0) { transform.rotation = rotation * Quaternion.Euler(0, t * 35, t * 12); transform.localScale = Vector3.one * (1 - t * .96f); }
            else if (mode == 1) transform.rotation = rotation * Quaternion.Euler(t * 80, 0, t * 30);
            else if (mode == 4 && view != null)
            {
                transform.position = view.TransformPoint(Vector3.Lerp(origin, destination, Mathf.Sin(t * Mathf.PI)));
                transform.rotation = view.rotation * Quaternion.Euler(Mathf.Sin(t * Mathf.PI) * -20, 0, Mathf.Sin(t * Mathf.PI) * 12);
                transform.localScale = Vector3.one * .8f * (1 - Mathf.Clamp01((t - .85f) / .15f));
            }
            else if (mode == 5 && pieces != null)
            {
                for (int i = 0; i < pieces.Length; i++)
                {
                    var start = piecePositions[i];
                    pieces[i].position = Vector3.Lerp(start, new Vector3(start.x, origin.y + .04f, start.z - .14f), t * t);
                    pieces[i].rotation = pieceRotations[i] * Quaternion.Euler(35 * t, (i % 2 == 0 ? 1 : -1) * 42 * t, 20 * t);
                }
            }
            if (t >= 1) Destroy(gameObject);
        }
        void OnDestroy() { ActiveVisuals = Mathf.Max(0, ActiveVisuals - 1); if (sound != null) Destroy(sound); }
    }
}
