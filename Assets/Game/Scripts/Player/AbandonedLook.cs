using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowHalls
{
    // Makes the school look left behind. It is built when a level loads, so the saved scenes stay
    // untouched: some ceiling lights die or flicker, the ambient light sinks, and scraps of paper,
    // floor stains and wall grime appear near the lights (every light hangs over somewhere walkable).
    // None of it has a collider, so it cannot block a route or hide a key. The decay grows with the
    // level: 1 is a fresh emergency, 5 is a place nobody has cleaned for months.
    public class AbandonedLook : MonoBehaviour
    {
        // Per level: share of lights that are dead, share that flicker, brightness of the rest,
        // ambient multiplier, extra fog, and how many scraps/stains/grime marks per light.
        static readonly float[] Dead = { .12f, .2f, .3f, .4f, .5f };
        static readonly float[] Flicker = { .1f, .15f, .2f, .25f, .3f };
        static readonly float[] Dim = { .9f, .8f, .72f, .65f, .58f };
        static readonly float[] Ambient = { .92f, .85f, .78f, .72f, .66f };
        static readonly float[] Fog = { 1.05f, 1.12f, 1.2f, 1.3f, 1.4f };
        static readonly float[] Scraps = { .35f, .5f, .65f, .8f, 1f };
        const float KeepClear = .7f;   // no decoration this close to anything the player can use

        int level = 1;
        System.Random random;
        Material paper, stain;
        Texture2D stainTexture, sheetTexture;
        Mesh quad;
        Transform root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= Add;
            SceneManager.sceneLoaded += Add;
        }

        static void Add(Scene scene, LoadSceneMode mode)
        {
            var game = FindFirstObjectByType<LevelOneGame>();
            if (game == null) return;
            var holder = new GameObject("Abandoned look");
            SceneManager.MoveGameObjectToScene(holder, scene);
            holder.AddComponent<AbandonedLook>().level = Mathf.Clamp(game.LevelNumber, 1, 5);
        }

        // Waits a frame so every collider in the scene is registered before anything is placed.
        IEnumerator Start()
        {
            yield return null;
            random = new System.Random(900 + level);
            root = transform;
            DimLights();
            SinkAmbient();
            if (!MakeMaterials()) yield break;
            Decorate();
        }

        float Next() => (float)random.NextDouble();

        // ---- lights -------------------------------------------------------------------------

        void DimLights()
        {
            int i = level - 1, dead = 0, flicker = 0, kept = 0;
            foreach (var lamp in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!IsCeilingLamp(lamp)) continue;
                float roll = Next();
                if (roll < Dead[i]) { lamp.enabled = false; dead++; continue; }
                lamp.intensity *= Dim[i] * (.85f + Next() * .3f);
                if (roll < Dead[i] + Flicker[i])
                {
                    var flicker1 = lamp.gameObject.AddComponent<FlickeringLamp>();
                    flicker1.Setup(Next(), .5f + Next());
                    flicker++;
                }
                else kept++;
            }
            Debug.Log($"[Abandoned] Level {level}: {dead} lights dead, {flicker} flickering, {kept} steady.");
        }

        // Only the building's fixed lamps: not the sun, the player's torch, Ferdie's glow, a street lamp
        // or anything that carries a script of its own.
        static bool IsCeilingLamp(Light lamp)
        {
            if (lamp.type == LightType.Directional || !lamp.gameObject.scene.IsValid()) return false;
            if (lamp.GetComponentInParent<FirstPersonMotor>() != null) return false;
            if (lamp.GetComponentInParent<FirstPersonHands>() != null) return false;
            if (lamp.transform.root.name == "Street and fence") return false;
            if (lamp.GetComponent<FlickeringLamp>() != null) return false;
            return lamp.gameObject.name.IndexOf("glow", System.StringComparison.OrdinalIgnoreCase) < 0
                && lamp.gameObject.name.IndexOf("Ferdie", System.StringComparison.OrdinalIgnoreCase) < 0
                && lamp.gameObject.name.IndexOf("closet", System.StringComparison.OrdinalIgnoreCase) < 0;
        }

        void SinkAmbient()
        {
            int i = level - 1;
            RenderSettings.ambientSkyColor *= Ambient[i];
            RenderSettings.ambientEquatorColor *= Ambient[i];
            RenderSettings.ambientGroundColor *= Ambient[i];
            if (RenderSettings.fog) RenderSettings.fogDensity *= Fog[i];
        }

        // ---- scraps, stains, grime ------------------------------------------------------------

        bool MakeMaterials()
        {
            var lit = Resources.Load<Material>("Street/Lit");
            var sprite = Shader.Find("Sprites/Default");
            if (lit == null || sprite == null)
            {
                Debug.LogWarning("[Abandoned] Materials missing; only the lights were changed.");
                return false;
            }
            stainTexture = Blob(64, true);
            sheetTexture = Blob(32, false);
            paper = new Material(lit) { name = "Scrap of paper", color = new Color(.62f, .62f, .56f) };
            paper.SetFloat("_Smoothness", .1f);
            stain = new Material(sprite) { name = "Stain", mainTexture = stainTexture };
            var temporary = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad = temporary.GetComponent<MeshFilter>().sharedMesh;
            temporary.SetActive(false);
            Destroy(temporary);
            return true;
        }

        // A soft, uneven round blob for a stain, or a plain ragged sheet for paper.
        Texture2D Blob(int size, bool soft)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float seed = Next() * 50f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f, v = y / (size - 1f) * 2f - 1f;
                    float alpha;
                    if (soft)
                    {
                        float edge = 1f - Mathf.Sqrt(u * u + v * v) + (Mathf.PerlinNoise(x * .13f + seed, y * .13f) - .5f) * .55f;
                        alpha = Mathf.Clamp01(edge * 2.2f);
                    }
                    else alpha = (Mathf.Abs(u) < .94f && Mathf.Abs(v) < .94f) ? 1f : 0f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        void Decorate()
        {
            int i = level - 1, scraps = 0, stains = 0, grime = 0;
            var lamps = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var lamp in lamps)
            {
                if (lamp.transform.IsChildOf(root) || lamp.type == LightType.Directional) continue;
                if (lamp.transform.root.name == "Street and fence") continue;
                if (lamp.GetComponentInParent<FirstPersonMotor>() != null) continue;
                // Several marks near each light, spread out so a room does not look patterned.
                int marks = 1 + (Next() < Scraps[i] ? 1 : 0) + (Next() < Scraps[i] - .4f ? 1 : 0);
                for (int m = 0; m < marks; m++)
                {
                    var from = lamp.transform.position + new Vector3((Next() - .5f) * 5f, 0f, (Next() - .5f) * 5f);
                    float pick = Next();
                    if (pick < .45f) { if (Scrap(from)) scraps++; }
                    else if (pick < .8f) { if (FloorStain(from)) stains++; }
                    else if (WallGrime(from)) grime++;
                }
            }
            Debug.Log($"[Abandoned] Level {level}: {scraps} scraps, {stains} floor stains, {grime} wall marks.");
        }

        bool Floor(Vector3 from, out RaycastHit hit)
        {
            hit = default;
            if (!Physics.Raycast(from, Vector3.down, out hit, 8f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < .95f) return false;
            // Not on the player or the things the player uses.
            if (hit.collider.GetComponentInParent<FirstPersonMotor>() != null) return false;
            return !NearUsable(hit.point + Vector3.up * .3f);
        }

        static bool NearUsable(Vector3 point)
        {
            foreach (var other in Physics.OverlapSphere(point, KeepClear, ~0, QueryTriggerInteraction.Collide))
                if (other.GetComponentInParent<Interactable>() != null) return true;
            return false;
        }

        bool Scrap(Vector3 from)
        {
            if (!Floor(from, out var hit)) return false;
            var sheet = new GameObject("Scrap of paper");
            sheet.transform.SetParent(root, false);
            sheet.transform.position = hit.point + hit.normal * .006f;
            sheet.transform.rotation = Quaternion.LookRotation(-hit.normal) * Quaternion.Euler(0f, 0f, Next() * 360f);
            sheet.transform.localScale = new Vector3(.18f + Next() * .12f, .24f + Next() * .12f, 1f);
            sheet.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = sheet.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paper;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return true;
        }

        bool FloorStain(Vector3 from)
        {
            if (!Floor(from, out var hit)) return false;
            bool blood = Next() < .12f * level / 2f;
            Mark(hit.point + hit.normal * .004f, hit.normal, blood ? .35f + Next() * .5f : .5f + Next() * .9f,
                blood ? new Color(.28f, .02f, .02f, .8f) : new Color(.03f, .03f, .025f, .22f + Next() * .22f));
            return true;
        }

        bool WallGrime(Vector3 from)
        {
            float angle = Next() * 360f;
            var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            var origin = from + Vector3.down * (.2f + Next() * 1.8f);
            if (!Physics.Raycast(origin, direction, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (Mathf.Abs(hit.normal.y) > .3f) return false;
            if (hit.collider.GetComponentInParent<FirstPersonMotor>() != null || NearUsable(hit.point + hit.normal * .3f)) return false;
            Mark(hit.point + hit.normal * .004f, hit.normal, .6f + Next() * 1.1f,
                new Color(.02f, .025f, .02f, .18f + Next() * .22f), true);
            return true;
        }

        void Mark(Vector3 position, Vector3 normal, float size, Color color, bool tall = false)
        {
            var mark = new GameObject("Stain");
            mark.transform.SetParent(root, false);
            mark.transform.position = position;
            mark.transform.rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Next() * 360f);
            // Wall grime runs downward from a point, like water, so it is stretched.
            mark.transform.localScale = new Vector3(size, tall ? size * 1.8f : size * (.7f + Next() * .6f), 1f);
            if (tall) mark.transform.rotation = Quaternion.LookRotation(-normal);
            mark.AddComponent<MeshFilter>().sharedMesh = quad;
            var renderer = mark.AddComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", color);
            renderer.sharedMaterial = stain;
            renderer.SetPropertyBlock(block);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    // A tired fluorescent tube: mostly steady, with short stutters and now and then a blackout.
    public class FlickeringLamp : MonoBehaviour
    {
        Light lamp;
        float normal, seed, speed, until, level = 1f;

        public void Setup(float offset, float rate)
        {
            seed = offset * 100f;
            speed = rate;
        }

        void Awake()
        {
            lamp = GetComponent<Light>();
            normal = lamp != null ? lamp.intensity : 1f;
        }

        void Update()
        {
            if (lamp == null) return;
            if (Time.time < until) { lamp.intensity = normal * level; return; }
            float noise = Mathf.PerlinNoise(seed, Time.time * speed * 3f);
            if (noise < .22f)
            {
                // A stutter: a short hold at a random low level, sometimes fully out.
                level = Random.value < .45f ? 0f : Random.Range(.15f, .6f);
                until = Time.time + Random.Range(.04f, .18f);
            }
            else { level = 1f; lamp.intensity = normal; }
        }
    }
}
