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

        // Muted warm/cool smoky-pastel cluster palette matching the reference video merge clouds.
        private static readonly Color[] SmokyClusterPalette =
        {
            new Color(0.66f, 0.49f, 0.37f, 1f), // warm terracotta brown
            new Color(0.45f, 0.53f, 0.65f, 1f), // smoky slate blue
            new Color(0.72f, 0.48f, 0.42f, 1f), // dusty rose terracotta
            new Color(0.56f, 0.62f, 0.47f, 1f), // soft muted olive
            new Color(0.76f, 0.69f, 0.56f, 1f), // warm sand cream
            new Color(0.54f, 0.51f, 0.65f, 1f), // smoky lavender
            new Color(0.62f, 0.55f, 0.48f, 1f), // soft stone
            new Color(0.51f, 0.59f, 0.56f, 1f)  // muted sage
        };

        // Wrapped organically around the merge cell so the cloud hugs the tile as it falls under gravity.
        private static readonly Vector2[] SmokyClusterOffsets =
        {
            new Vector2(-30f,  10f),
            new Vector2( -4f,  24f),
            new Vector2( 26f,  14f),
            new Vector2(-28f, -14f),
            new Vector2( 22f, -12f),
            new Vector2(-14f,  28f),
            new Vector2( 14f,  26f),
            new Vector2(  2f,  -4f)
        };

        private static readonly Vector2[] WhiteSparkOffsets =
        {
            new Vector2(-18f,  18f),
            new Vector2(  6f,  34f),
            new Vector2( 22f,  12f),
            new Vector2( -6f,   6f)
        };

        // Organically staggered dust glints near the bottom edge (not a straight horizontal row).
        private static readonly Vector2[] LandingSparkOffsets =
        {
            new Vector2(-24f, -24f),
            new Vector2(-15f, -37f),
            new Vector2( -5f, -29f),
            new Vector2(  7f, -36f),
            new Vector2( 16f, -23f),
            new Vector2( 24f, -32f)
        };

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
            for (int i = 0; i < LandingSparkOffsets.Length; i++)
            {
                Image particle = particles[_particleCursor++ % particles.Length];
                if (particle == null) continue;
                particle.gameObject.SetActive(true);
                bool pureWhite = (i & 1) == 0;
                Color sparkColor = pureWhite ? Color.white : Color.Lerp(color, Color.white, 0.68f);
                sparkColor.a = pureWhite ? 0.78f : 0.64f;
                particle.color = sparkColor;
                RectTransform rect = particle.rectTransform;
                Vector2 start = localPosition + LandingSparkOffsets[i];
                rect.anchoredPosition = start;
                float scale = 0.34f + ((i * 3) % 5) * 0.065f;
                rect.localScale = Vector3.one * scale;
                Vector2 drift = new Vector2((i - 2.5f) * 3.0f, 5f + (i % 3) * 3.5f);
                _activeEffectCount++;
                StartCoroutine(AnimateSparkDot(particle, start, drift, (0.24f + (i % 3) * 0.03f) / PlaybackSpeed));
            }
        }

        public void Play(Vector2 localPosition, Color color, string points, int waveIndex)
        {
            using (SpawnMarker.Auto())
            {
                // Reference parity: keep merge digits razor-sharp (no giant circular white bloom washout).
                if (mergeBloom != null) mergeBloom.gameObject.SetActive(false);

                int requested = Mathf.Clamp(12, 1, maxParticlesPerWave);
                int smokyCount = Mathf.Min(SmokyClusterOffsets.Length, Mathf.Max(1, requested - WhiteSparkOffsets.Length));
                int sparkCount = Mathf.Min(WhiteSparkOffsets.Length, Mathf.Max(0, requested - smokyCount));

                for (int i = 0; i < smokyCount; i++)
                    SpawnSmokySquare(localPosition, color, i, waveIndex);
                for (int i = 0; i < sparkCount; i++)
                    SpawnWhiteSpark(localPosition, i, waveIndex);

                // Keep double cascades (x2) clean like the reference video; celebrate x3+ combos.
                if (waveIndex >= 3 && comboBannerRoot != null && isActiveAndEnabled)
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
            _comboRoutine = null;
            _activeEffectCount = 0;
            DeactivateAll();
        }

        private void SpawnSmokySquare(Vector2 origin, Color tileColor, int index, int waveIndex)
        {
            if (particles == null || particles.Length == 0) return;
            Image particle = particles[_particleCursor++ % particles.Length];
            if (particle == null) return;
            particle.gameObject.SetActive(true);
            particle.color = GetSmokyColor(index, waveIndex, tileColor);

            RectTransform rect = particle.rectTransform;
            Vector2 offset = GetSmokyStartOffset(index, waveIndex);
            Vector2 start = origin + offset;
            rect.anchoredPosition = start;

            float baseScale = GetSmokyTargetScale(index, waveIndex);
            rect.localScale = Vector3.one * baseScale;
            Vector2 drift = GetSmokyDrift(index, offset);
            _activeEffectCount++;
            StartCoroutine(AnimateSmokyPuff(
                particle,
                start,
                drift,
                baseScale,
                (0.39f + (index % 3) * 0.045f) / PlaybackSpeed));
        }

        private void SpawnWhiteSpark(Vector2 origin, int index, int waveIndex)
        {
            if (particles == null || particles.Length == 0) return;
            Image particle = particles[_particleCursor++ % particles.Length];
            if (particle == null) return;
            particle.gameObject.SetActive(true);
            particle.color = new Color(1f, 0.99f, 0.96f, 0.96f);
            RectTransform rect = particle.rectTransform;
            Vector2 offset = GetWhiteSparkOffset(index, waveIndex);
            Vector2 start = origin + offset;
            rect.anchoredPosition = start;
            float baseScale = 0.30f + (index % 3) * 0.055f;
            rect.localScale = Vector3.one * baseScale;
            Vector2 drift = new Vector2(offset.x * 0.22f, 16f + (index % 3) * 6f);
            _activeEffectCount++;
            StartCoroutine(AnimateSparkDot(
                particle,
                start,
                drift,
                (0.35f + (index % 2) * 0.05f) / PlaybackSpeed));
        }

        private IEnumerator AnimateSmokyPuff(
            Image particle,
            Vector2 origin,
            Vector2 drift,
            float targetScale,
            float duration)
        {
            try
            {
                RectTransform rect = particle.rectTransform;
                Color baseColor = particle.color;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    float eased = 1f - (1f - t) * (1f - t);
                    rect.anchoredPosition = origin + drift * eased;
                    float pop = t < 0.20f
                        ? Mathf.Lerp(0.75f, 1.05f, t / 0.20f)
                        : Mathf.Lerp(1.05f, 0.88f, (t - 0.20f) / 0.80f);
                    rect.localScale = Vector3.one * (targetScale * pop);
                    Color color = baseColor;
                    float alphaCurve = t < 0.15f ? (t / 0.15f) : (1f - Mathf.Pow((t - 0.15f) / 0.85f, 1.35f));
                    color.a = baseColor.a * Mathf.Clamp01(alphaCurve);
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

        private IEnumerator AnimateSparkDot(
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
                    rect.localScale = startScale * Mathf.Lerp(1f, 0.20f, t);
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

        public static Color GetSmokyColor(int index, int waveIndex, Color tileColor)
        {
            Color baseTone = SmokyClusterPalette[(index + waveIndex * 3) % SmokyClusterPalette.Length];
            Color tint = Color.Lerp(baseTone, tileColor, 0.18f);
            tint.a = 0.38f + (index % 3) * 0.08f;
            return tint;
        }

        public static Vector2 GetSmokyStartOffset(int index, int waveIndex)
        {
            Vector2 offset = SmokyClusterOffsets[index % SmokyClusterOffsets.Length];
            if ((waveIndex & 1) == 0) offset.x = -offset.x;
            return offset;
        }

        public static float GetSmokyTargetScale(int index, int waveIndex)
        {
            return Mathf.Lerp(1.80f, 2.75f, ((index * 5 + waveIndex) % 7) / 6f);
        }

        public static Vector2 GetSmokyDrift(int index, Vector2 offset)
        {
            float dy = offset.y < 0f ? -6f : (5f + (index % 3) * 4.5f);
            return new Vector2(offset.x * 0.22f, dy);
        }

        public static Vector2 GetWhiteSparkOffset(int index, int waveIndex)
        {
            Vector2 offset = WhiteSparkOffsets[index % WhiteSparkOffsets.Length];
            if ((waveIndex & 1) == 0) offset.x = -offset.x;
            return offset;
        }

        public static Vector2[] GetLandingSparkOffsets()
        {
            return (Vector2[])LandingSparkOffsets.Clone();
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
