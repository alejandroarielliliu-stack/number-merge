using System.Collections;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public sealed class ScreenShakeController : MonoBehaviour
    {
        [SerializeField] private RectTransform boardVisualRoot;
        private Coroutine _routine;
        private Vector2 _restPosition;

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
            _routine = StartCoroutine(ShakeRoutine(intensity, duration));
        }

        public void Cancel()
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            if (boardVisualRoot != null) boardVisualRoot.anchoredPosition = _restPosition;
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float fade = 1f - Mathf.Clamp01(elapsed / duration);
                boardVisualRoot.anchoredPosition = _restPosition + Random.insideUnitCircle * intensity * fade;
                yield return null;
            }
            boardVisualRoot.anchoredPosition = _restPosition;
            _routine = null;
        }

        private void OnDisable() { Cancel(); }
    }
}
