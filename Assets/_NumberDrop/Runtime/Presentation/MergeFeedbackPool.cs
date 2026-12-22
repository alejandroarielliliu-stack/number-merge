using System.Collections;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class MergeFeedbackPool : MonoBehaviour
    {
        private static readonly ProfilerMarker SpawnMarker =
            new ProfilerMarker("NumberDrop.ParticleSpawn");
        private static readonly Color ComboGoldColor = new Color(1f, 0.72f, 0.20f, 1f);
        private static readonly Color ComboOrangeColor = new Color(1f, 0.48f, 0.16f, 1f);

        [SerializeField] private RectTransform effectsRoot;
        [SerializeField] private Image[] particles;
        [SerializeField] private TMP_Text[] floatingTexts;
        [SerializeField] private Image mergeBloom;
        [SerializeField] private RectTransform comboBannerRoot;
        [SerializeField] private TMP_Text comboPrefixLabel;
        [SerializeField] private TMP_Text comboMultiplierLabel;
        [SerializeField] private Image comboRingImage;
        [SerializeField, Range(1, 16)] private int maxParticlesPerWave = 12;
        [SerializeField, Min(0.1f)] private float floatingScoreDuration = 0.48f;

        private int _particleCursor;
        private int _activeEffectCount;
        private Coroutine _bloomRoutine;
        private Coroutine _comboRoutine;

        public int ParticleCapacity { get { return particles == null ? 0 : particles.Length; } }
        public int TextCapacity { get { return floatingTexts == null ? 0 : floatingTexts.Length; } }
        public int MaxParticlesPerWave { get { return maxParticlesPerWave; } }
        public float FloatingScoreDuration { get { return floatingScoreDuration; } }
        public float PlaybackSpeed { get; private set; } = 1f;
        public bool IsActive { get { return _activeEffectCount > 0; } }

        public void Configure(RectTransform root, Image[] particleViews, TMP_Text[] textViews, int perWaveLimit)
        {
            effectsRoot = root;
            particles = particleViews;
            floatingTexts = textViews;
            maxParticlesPerWave = Mathf.Clamp(perWaveLimit, 1, 16);
            DeactivateAll();
        }

        public void ConfigureReferenceEffects(
            Image bloomImage,
            RectTransform comboRoot,
            TMP_Text comboPrefix,
            TMP_Text comboMultiplier,
            Image comboRing)
        {
            mergeBloom = bloomImage;
            comboBannerRoot = comboRoot;
            comboPrefixLabel = comboPrefix;
            comboMultiplierLabel = comboMultiplier;
            comboRingImage = comboRing;
            DeactivateReferenceEffects();
        }

        public void SetFloatingScoreDuration(float duration)
        {
            floatingScoreDuration = Mathf.Max(0.1f, duration);
        }

        public void SetPlaybackSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0f)
                throw new System.ArgumentOutOfRangeException(nameof(speed));
            PlaybackSpeed = speed;
        }

        public void PlayLanding(Vector2 localPosition, Color color)
        {
            if (!isActiveAndEnabled || particles == null || particles.Length == 0) return;
            for (int i = 0; i < 3; i++)
            {
                Image particle = particles[_particleCursor++ % particles.Length];
                if (particle == null) continue;
                particle.gameObject.SetActive(true);
                Color sparkColor = i == 1 ? Color.white : Color.Lerp(color, Color.white, 0.55f);
                sparkColor.a = 0.78f;
                particle.color = sparkColor;
                RectTransform rect = particle.rectTransform;
                float xOffset = (i - 1) * 18f;
                Vector2 start = localPosition + new Vector2(xOffset, -16f);
                rect.anchoredPosition = start;
                rect.localScale = Vector3.one * (i == 1 ? 0.55f : 0.72f);
                Vector2 velocity = new Vector2((i - 1) * 24f, 18f + (i == 1 ? 14f : 6f));
                _activeEffectCount++;
                StartCoroutine(AnimateRisingSquare(particle, start, velocity, 0.24f / PlaybackSpeed));
            }
        }

        public void Play(Vector2 localPosition, Color color, string points, int waveIndex)
        {
            using (SpawnMarker.Auto())
            {
                int requested = Mathf.Clamp(8 + waveIndex * 2, 1, maxParticlesPerWave);
                for (int i = 0; i < requested; i++)
                    SpawnMergeSquare(localPosition, color, i, requested, waveIndex);

                if (mergeBloom != null && isActiveAndEnabled)
                {
                    if (_bloomRoutine != null) { StopCoroutine(_bloomRoutine); _activeEffectCount = Mathf.Max(0, _activeEffectCount - 1); }
                    _activeEffectCount++;
                    _bloomRoutine = StartCoroutine(AnimateBloom(localPosition, color, 0.26f / PlaybackSpeed));
                }

                if (waveIndex >= 2 && comboBannerRoot != null && isActiveAndEnabled)
                {
                    if (_comboRoutine != null) { StopCoroutine(_comboRoutine); _activeEffectCount = Mathf.Max(0, _activeEffectCount - 1); }
                    _activeEffectCount++;
                    _comboRoutine = StartCoroutine(AnimateComboBanner(waveIndex, 1.35f / PlaybackSpeed));
                }
            }
        }

        public void CancelAll()
        {
            StopAllCoroutines();
            _bloomRoutine = null;
            _comboRoutine = null;
            _activeEffectCount = 0;
            DeactivateAll();
        }

        private void SpawnMergeSquare(Vector2 origin, Color color, int index, int count, int waveIndex)
        {
            if (particles == null || particles.Length == 0) return;
            Image particle = particles[_particleCursor++ % particles.Length];
            if (particle == null) return;
            particle.gameObject.SetActive(true);
            bool isWhiteSpark = index % 3 == 0;
            Color tint = isWhiteSpark
                ? new Color(1f, 0.98f, 0.92f, 0.95f)
                : new Color(
                    Mathf.Lerp(color.r, 1f, 0.22f),
                    Mathf.Lerp(color.g, 1f, 0.22f),
                    Mathf.Lerp(color.b, 1f, 0.22f),
                    0.78f);
            particle.color = tint;
            RectTransform rect = particle.rectTransform;
            float spreadX = ((index % 5) - 2f) * 14f + ((waveIndex % 2 == 0) ? 4f : -4f);
            float spreadY = ((index / 5) - 0.5f) * 16f;
            Vector2 start = origin + new Vector2(spreadX * 0.55f, spreadY * 0.5f);
            rect.anchoredPosition = start;
            float baseScale = isWhiteSpark ? 0.45f : Mathf.Lerp(0.85f, 1.55f, (index % 4) / 3f);
            rect.localScale = Vector3.one * baseScale;
            float angle = (index / (float)count) * Mathf.PI * 2f + waveIndex * 0.47f;
            Vector2 drift = new Vector2(
                Mathf.Cos(angle) * (isWhiteSpark ? 44f : 32f),
                Mathf.Sin(angle) * 22f + (isWhiteSpark ? 48f : 34f));
            _activeEffectCount++;
            StartCoroutine(AnimateRisingSquare(
                particle,
                start,
                drift,
                (0.32f + 0.03f * (index % 3)) / PlaybackSpeed));
        }

        private IEnumerator AnimateRisingSquare(
            Image particle,
            Vector2 origin,
            Vector2 drift,
            float duration)
        {
            try
            {
                RectTransform rect = particle.rectTransform;
                Color baseColor = particle.color;
                Vector3 startScale = rect.localScale;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float eased = 1f - (1f - t) * (1f - t);
                    rect.anchoredPosition = origin + drift * eased;
                    rect.localScale = startScale * Mathf.Lerp(1f, 0.35f, t);
                    Color color = baseColor;
                    color.a = baseColor.a * (1f - t * t);
                    particle.color = color;
                    yield return null;
                }
                particle.gameObject.SetActive(false);
                rect.localScale = Vector3.one;
            }
            finally
            {
                _activeEffectCount = Mathf.Max(0, _activeEffectCount - 1);
            }
        }

        private IEnumerator AnimateBloom(Vector2 origin, Color color, float duration)
        {
            try
            {
                mergeBloom.gameObject.SetActive(true);
                RectTransform rect = mergeBloom.rectTransform;
                rect.anchoredPosition = origin;
                Color baseColor = Color.Lerp(color, Color.white, 0.58f);
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float eased = 1f - (1f - t) * (1f - t);
                    rect.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.55f, eased);
                    Color c = baseColor;
                    c.a = (1f - t) * 0.72f;
                    mergeBloom.color = c;
                    yield return null;
                }
                mergeBloom.gameObject.SetActive(false);
            }
            finally
            {
                _bloomRoutine = null;
                _activeEffectCount = Mathf.Max(0, _activeEffectCount - 1);
            }
        }

        private IEnumerator AnimateComboBanner(int waveIndex, float totalDuration)
        {
            try
            {
                comboBannerRoot.gameObject.SetActive(true);
                comboBannerRoot.transform.SetAsLastSibling();
                CanvasGroup group = comboBannerRoot.GetComponent<CanvasGroup>();
                if (group != null) group.alpha = 1f;
                if (comboPrefixLabel != null)
                {
                    comboPrefixLabel.text = "COMBO";
                    comboPrefixLabel.rectTransform.localScale = Vector3.one * 0.35f;
                }
                if (comboMultiplierLabel != null)
                {
                    comboMultiplierLabel.text = "x" + waveIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) + "!";
                    comboMultiplierLabel.color = waveIndex >= 4 ? ComboOrangeColor : ComboGoldColor;
                    comboMultiplierLabel.rectTransform.localScale = Vector3.zero;
                }
                if (comboRingImage != null)
                {
                    comboRingImage.gameObject.SetActive(true);
                    comboRingImage.rectTransform.localScale = Vector3.one * 0.12f;
                    comboRingImage.color = new Color(1f, 0.80f, 0.25f, 0.95f);
                }

                // Entry phase (~0.24s): golden ring expands, COMBO pops, xN! bursts inside ring
                float entryDuration = Mathf.Min(0.26f / PlaybackSpeed, totalDuration * 0.35f);
                float elapsed = 0f;
                while (elapsed < entryDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / entryDuration);
                    if (comboPrefixLabel != null)
                    {
                        float pt = Mathf.Clamp01(t / 0.55f);
                        float pScale = Mathf.Lerp(0.4f, 1f, 1f - (1f - pt) * (1f - pt)) + Mathf.Sin(pt * Mathf.PI) * 0.10f;
                        comboPrefixLabel.rectTransform.localScale = Vector3.one * pScale;
                    }
                    if (comboRingImage != null)
                    {
                        float rScale = Mathf.Lerp(0.12f, 1.55f, 1f - (1f - t) * (1f - t));
                        comboRingImage.rectTransform.localScale = Vector3.one * rScale;
                        Color rc = comboRingImage.color;
                        rc.a = (1f - t) * 0.92f;
                        comboRingImage.color = rc;
                    }
                    if (comboMultiplierLabel != null)
                    {
                        float mt = Mathf.Clamp01((t - 0.28f) / 0.72f);
                        float mScale = mt <= 0f ? 0f : Mathf.Lerp(0.35f, 1f, 1f - (1f - mt) * (1f - mt)) + Mathf.Sin(mt * Mathf.PI) * 0.26f;
                        comboMultiplierLabel.rectTransform.localScale = Vector3.one * mScale;
                    }
                    yield return null;
                }

                if (comboPrefixLabel != null) comboPrefixLabel.rectTransform.localScale = Vector3.one;
                if (comboMultiplierLabel != null) comboMultiplierLabel.rectTransform.localScale = Vector3.one;
                if (comboRingImage != null) comboRingImage.gameObject.SetActive(false);

                // Hold phase
                float fadeDuration = 0.26f / PlaybackSpeed;
                float holdDuration = Mathf.Max(0.25f, totalDuration - entryDuration - fadeDuration);
                float hold = 0f;
                while (hold < holdDuration)
                {
                    hold += Time.unscaledDeltaTime;
                    yield return null;
                }

                // Fade out
                float fade = 0f;
                while (fade < fadeDuration)
                {
                    fade += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(fade / fadeDuration);
                    if (group != null) group.alpha = 1f - t;
                    yield return null;
                }
                comboBannerRoot.gameObject.SetActive(false);
                if (group != null) group.alpha = 1f;
            }
            finally
            {
                _comboRoutine = null;
                _activeEffectCount = Mathf.Max(0, _activeEffectCount - 1);
            }
        }

        private void DeactivateAll()
        {
            if (particles != null)
                for (int i = 0; i < particles.Length; i++)
                    if (particles[i] != null) particles[i].gameObject.SetActive(false);
            if (floatingTexts != null)
                for (int i = 0; i < floatingTexts.Length; i++)
                    if (floatingTexts[i] != null) floatingTexts[i].gameObject.SetActive(false);
            DeactivateReferenceEffects();
        }

        private void DeactivateReferenceEffects()
        {
            if (mergeBloom != null) mergeBloom.gameObject.SetActive(false);
            if (comboRingImage != null) comboRingImage.gameObject.SetActive(false);
            if (comboBannerRoot != null) comboBannerRoot.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            CancelAll();
        }
    }
}
