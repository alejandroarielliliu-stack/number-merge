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

        [SerializeField] private RectTransform effectsRoot;
        [SerializeField] private Image[] particles;
        [SerializeField] private TMP_Text[] floatingTexts;
        [SerializeField, Range(1, 16)] private int maxParticlesPerWave = 10;
        private int _particleCursor;
        private int _textCursor;

        public int ParticleCapacity { get { return particles == null ? 0 : particles.Length; } }
        public int TextCapacity { get { return floatingTexts == null ? 0 : floatingTexts.Length; } }
        public int MaxParticlesPerWave { get { return maxParticlesPerWave; } }

        public void Configure(RectTransform root, Image[] particleViews, TMP_Text[] textViews, int perWaveLimit)
        {
            effectsRoot = root;
            particles = particleViews;
            floatingTexts = textViews;
            maxParticlesPerWave = Mathf.Clamp(perWaveLimit, 1, 16);
            DeactivateAll();
        }

        public void Play(Vector2 localPosition, Color color, string points, int waveIndex)
        {
            using (SpawnMarker.Auto())
            {
                int requested = Mathf.Clamp(6 + waveIndex * 2, 1, maxParticlesPerWave);
                for (int i = 0; i < requested; i++) SpawnParticle(localPosition, color, i, requested, waveIndex);
                SpawnText(localPosition, color, points, waveIndex);
            }
        }

        public void CancelAll()
        {
            StopAllCoroutines();
            DeactivateAll();
        }

        private void SpawnParticle(Vector2 origin, Color color, int index, int count, int waveIndex)
        {
            if (particles == null || particles.Length == 0) return;
            Image particle = particles[_particleCursor++ % particles.Length];
            if (particle == null) return;
            particle.gameObject.SetActive(true);
            particle.color = color;
            RectTransform rect = particle.rectTransform;
            rect.anchoredPosition = origin;
            rect.localScale = Vector3.one * Mathf.Lerp(0.65f, 1f, (index % 3) / 2f);
            float angle = (index / (float)count) * Mathf.PI * 2f + waveIndex * 0.31f;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            StartCoroutine(AnimateParticle(particle, origin, direction, 0.28f + 0.025f * waveIndex));
        }

        private void SpawnText(Vector2 origin, Color color, string points, int waveIndex)
        {
            if (floatingTexts == null || floatingTexts.Length == 0) return;
            TMP_Text label = floatingTexts[_textCursor++ % floatingTexts.Length];
            if (label == null) return;
            label.gameObject.SetActive(true);
            label.text = points;
            label.color = Color.Lerp(Color.white, color, 0.24f);
            label.rectTransform.anchoredPosition = origin + new Vector2(0f, 16f + waveIndex * 3f);
            StartCoroutine(AnimateText(label, 0.48f));
        }

        private static IEnumerator AnimateParticle(Image particle, Vector2 origin, Vector2 direction, float duration)
        {
            RectTransform rect = particle.rectTransform;
            Color baseColor = particle.color;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                rect.anchoredPosition = origin + direction * Mathf.Lerp(4f, 38f, 1f - (1f - t) * (1f - t));
                rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.2f, t);
                Color color = baseColor;
                color.a = 1f - t;
                particle.color = color;
                yield return null;
            }
            particle.gameObject.SetActive(false);
            rect.localScale = Vector3.one;
        }

        private static IEnumerator AnimateText(TMP_Text label, float duration)
        {
            Vector2 origin = label.rectTransform.anchoredPosition;
            Color baseColor = label.color;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                label.rectTransform.anchoredPosition = origin + Vector2.up * (42f * t);
                Color color = baseColor;
                color.a = 1f - t;
                label.color = color;
                yield return null;
            }
            label.gameObject.SetActive(false);
        }

        private void DeactivateAll()
        {
            if (particles != null)
                for (int i = 0; i < particles.Length; i++)
                    if (particles[i] != null) particles[i].gameObject.SetActive(false);
            if (floatingTexts != null)
                for (int i = 0; i < floatingTexts.Length; i++)
                    if (floatingTexts[i] != null) floatingTexts[i].gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            CancelAll();
        }
    }
}
