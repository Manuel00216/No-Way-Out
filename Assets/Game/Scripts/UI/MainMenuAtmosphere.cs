using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HollowHalls
{
    public sealed class MainMenuAtmosphere : MonoBehaviour
    {
        [SerializeField] CanvasGroup backgroundGroup;
        [SerializeField] RectTransform backgroundTransform;
        [SerializeField] CanvasGroup titleGroup;
        [SerializeField] RectTransform titleTransform;
        [SerializeField] CanvasGroup subtitleGroup;
        [SerializeField] CanvasGroup[] itemGroups;
        [SerializeField] RawImage lightningFlash;
        [SerializeField] RectTransform rainRoot;
        [SerializeField] AudioSource menuMusic;

        readonly List<RainDrop> drops = new List<RainDrop>(42);
        Vector2 titleStart;
        float lightningTimer;
        float lightningAlpha;
        float flashDuration;
        float elapsed;

        struct RainDrop
        {
            public RectTransform rect;
            public float speed;
            public float drift;
        }

        public void Configure(CanvasGroup background, RectTransform backgroundRect,
            CanvasGroup title, RectTransform titleRect, CanvasGroup subtitle,
            CanvasGroup[] items, RawImage flash, RectTransform rain, AudioSource music)
        {
            backgroundGroup = background;
            backgroundTransform = backgroundRect;
            titleGroup = title;
            titleTransform = titleRect;
            subtitleGroup = subtitle;
            itemGroups = items;
            lightningFlash = flash;
            rainRoot = rain;
            menuMusic = music;
        }

        void Start()
        {
            titleStart = titleTransform != null ? titleTransform.anchoredPosition : Vector2.zero;
            if (backgroundGroup != null) backgroundGroup.alpha = 0f;
            if (titleGroup != null) titleGroup.alpha = 0f;
            if (subtitleGroup != null) subtitleGroup.alpha = 0f;
            if (itemGroups != null)
                foreach (var group in itemGroups) if (group != null) group.alpha = 0f;
            if (lightningFlash != null) lightningFlash.color = new Color(0.68f, 0.81f, 1f, 0f);

            CreateRain();
            if (menuMusic != null)
            {
                menuMusic.volume = 0f;
                menuMusic.Play();
                StartCoroutine(FadeMusicIn());
            }
            StartCoroutine(IntroSequence());
            lightningTimer = Random.Range(8f, 15f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            if (backgroundTransform != null)
            {
                float wave = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(elapsed / 42f, 1f));
                backgroundTransform.localScale = Vector3.one * Mathf.Lerp(1.045f, 1.09f, wave);
                backgroundTransform.anchoredPosition = new Vector2(Mathf.Sin(elapsed * 0.045f) * 8f,
                    Mathf.Cos(elapsed * 0.035f) * 5f);
            }

            if (rainRoot != null)
            {
                Rect rect = rainRoot.rect;
                for (int i = 0; i < drops.Count; i++)
                {
                    var drop = drops[i];
                    Vector2 p = drop.rect.anchoredPosition;
                    p.y -= drop.speed * dt;
                    p.x += drop.drift * dt;
                    if (p.y < -rect.height * 0.55f)
                        p = new Vector2(Random.Range(-rect.width * 0.5f, rect.width * 0.5f), rect.height * 0.55f);
                    drop.rect.anchoredPosition = p;
                }
            }

            UpdateLightning(dt);
        }

        void CreateRain()
        {
            if (rainRoot == null) return;
            Rect rect = rainRoot.rect;
            for (int i = 0; i < 42; i++)
            {
                var go = new GameObject("RainStreak", typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(rainRoot, false);
                var image = go.GetComponent<RawImage>();
                image.texture = Texture2D.whiteTexture;
                image.raycastTarget = false;
                image.color = new Color(0.60f, 0.73f, 0.88f, Random.Range(0.04f, 0.16f));
                var rectTransform = go.GetComponent<RectTransform>();
                float h = Random.Range(12f, 34f);
                rectTransform.sizeDelta = new Vector2(Random.Range(1f, 1.8f), h);
                rectTransform.anchoredPosition = new Vector2(Random.Range(-rect.width * 0.5f, rect.width * 0.5f),
                    Random.Range(-rect.height * 0.5f, rect.height * 0.5f));
                drops.Add(new RainDrop { rect = rectTransform, speed = Random.Range(210f, 420f), drift = Random.Range(12f, 38f) });
            }
        }

        IEnumerator IntroSequence()
        {
            yield return Fade(backgroundGroup, 1f, 1.15f);
            yield return new WaitForSecondsRealtime(0.25f);
            if (titleTransform != null)
            {
                titleTransform.anchoredPosition = titleStart + Vector2.up * 20f;
                StartCoroutine(MoveTitleIntoPlace());
            }
            yield return Fade(titleGroup, 1f, 0.8f);
            if (subtitleGroup != null) yield return Fade(subtitleGroup, 1f, 0.55f);
            if (itemGroups == null) yield break;
            for (int i = 0; i < itemGroups.Length; i++)
            {
                if (itemGroups[i] != null) yield return Fade(itemGroups[i], 1f, 0.25f);
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }

        IEnumerator FadeMusicIn()
        {
            const float duration = 2.8f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                menuMusic.volume = Mathf.Lerp(0f, 0.30f, Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }
            menuMusic.volume = 0.30f;
        }

        static IEnumerator Fade(CanvasGroup group, float target, float duration)
        {
            if (group == null) yield break;
            float start = group.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Lerp(start, target, t * t * (3f - 2f * t));
                yield return null;
            }
            group.alpha = target;
        }

        IEnumerator MoveTitleIntoPlace()
        {
            Vector2 start = titleTransform.anchoredPosition;
            float elapsed = 0f;
            const float duration = 0.9f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                titleTransform.anchoredPosition = Vector2.LerpUnclamped(start, titleStart, t);
                yield return null;
            }
            titleTransform.anchoredPosition = titleStart;
        }

        void UpdateLightning(float dt)
        {
            if (lightningFlash == null) return;
            if (flashDuration > 0f)
            {
                flashDuration -= dt;
                lightningAlpha = flashDuration > 0.22f ? 0.16f : (flashDuration > 0.12f ? 0.035f : 0.10f);
                if (flashDuration <= 0f)
                {
                    lightningAlpha = 0f;
                    lightningTimer = Random.Range(18f, 32f);
                }
            }
            else
            {
                lightningTimer -= dt;
                if (lightningTimer <= 0f) flashDuration = 0.32f;
            }
            var color = lightningFlash.color;
            color.a = lightningAlpha;
            lightningFlash.color = color;
        }
    }
}
