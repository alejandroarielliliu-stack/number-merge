using System.Collections;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public sealed class ScreenShakeController : MonoBehaviour
    {
        [SerializeField] private RectTransform boardVisualRoot;
        private Coroutine _routine;
        private Vector2 _restPosition;
        public bool IsActive { get { return _routine != null; } }
        public float PlaybackSpeed { get; private set; } = 1f;

        public void Configure(RectTransform root)
        {
            boardVisualRoot = root;
            if (boardVisualRoot != null) _restPosition = boardVisualRoot.anchoredPosition;
        }

        public void Play(float intensity, float duration)
        {
            if (boardVisualRoot == null || intensity <= 0f || duration <= 0f) return;
            Cancel();
            _restPosition = boardVisualRoot.anchoredPosition;
            _routine = StartCoroutine(
                ShakeRoutine(intensity, duration / PlaybackSpeed));
        }

        public void PlayLandingThud(float amplitude = 1.4f, float duration = 0.065f)
        {
            if (boardVisualRoot == null || amplitude <= 0f || duration <= 0f || IsActive) return;
            _restPosition = boardVisualRoot.anchoredPosition;
            _routine = StartCoroutine(
                LandingThudRoutine(amplitude, duration / PlaybackSpeed));
        }

        public void SetPlaybackSpeed(float speed)
        {
            if (float.IsNaN(speed) || float.IsInfinity(speed) || speed <= 0f)
                throw new System.ArgumentOutOfRangeException(nameof(speed));
            PlaybackSpeed = speed;
        }

        public void Cancel()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            if (boardVisualRoot != null) boardVisualRoot.anchoredPosition = _restPosition;
        }

        private IEnumerator LandingThudRoutine(float amplitude, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float offsetY = -Mathf.Sin(t * Mathf.PI) * amplitude * (1f - t * 0.35f);
                boardVisualRoot.anchoredPosition = _restPosition + new Vector2(0f, offsetY);
                yield return null;
            }
            boardVisualRoot.anchoredPosition = _restPosition;
            _routine = null;
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                boardVisualRoot.anchoredPosition =
                    _restPosition + EvaluateOffset(normalizedTime, intensity);
                yield return null;
            }
            boardVisualRoot.anchoredPosition = _restPosition;
            _routine = null;
        }

        public static Vector2 EvaluateOffset(float normalizedTime, float intensity)
        {
            float t = Mathf.Clamp01(normalizedTime);
            if (t <= 0f || t >= 1f || intensity <= 0f) return Vector2.zero;

            // A damped, deterministic impulse reads as impact instead of camera noise.
            float envelope = (1f - t) * (1f - t);
            float horizontal = Mathf.Sin(t * Mathf.PI * 10f);
            float vertical = Mathf.Sin(t * Mathf.PI * 13f) * 0.58f;
            return new Vector2(horizontal, vertical) * (intensity * envelope);
        }

        private void OnDisable() { Cancel(); }
    }
}
