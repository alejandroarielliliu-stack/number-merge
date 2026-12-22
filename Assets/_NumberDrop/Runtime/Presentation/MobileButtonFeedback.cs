using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class MobileButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RectTransform target;
        [SerializeField, Range(0.8f, 1f)] private float pressedScale = 0.96f;
        private const float ReleaseDuration = 0.11f;
        private const float ReleaseOvershoot = 0.012f;
        private Coroutine _scaleRoutine;

        public void Configure(RectTransform scaleTarget, float scale)
        {
            target = scaleTarget;
            pressedScale = Mathf.Clamp(scale, 0.8f, 1f);
            Restore();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (target == null) return;
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = null;
            target.localScale = Vector3.one * pressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            AnimateScale(1f, ReleaseDuration, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            AnimateScale(1f, ReleaseDuration, true);
        }

        public static float EvaluateScale(
            float start,
            float end,
            float normalizedTime,
            bool addReleaseOvershoot)
        {
            float t = Mathf.Clamp01(normalizedTime);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float scale = Mathf.LerpUnclamped(start, end, eased);
            if (addReleaseOvershoot)
                scale += Mathf.Sin(t * Mathf.PI) * ReleaseOvershoot;
            return scale;
        }

        private void AnimateScale(float destination, float duration, bool addReleaseOvershoot)
        {
            if (target == null) return;
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = StartCoroutine(
                ScaleRoutine(destination, duration, addReleaseOvershoot));
        }

        private IEnumerator ScaleRoutine(
            float destination,
            float duration,
            bool addReleaseOvershoot)
        {
            float start = target.localScale.x;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float scale = EvaluateScale(
                    start,
                    destination,
                    elapsed / duration,
                    addReleaseOvershoot);
                target.localScale = Vector3.one * scale;
                yield return null;
            }

            target.localScale = Vector3.one * destination;
            _scaleRoutine = null;
        }

        private void OnDisable()
        {
            if (_scaleRoutine != null) StopCoroutine(_scaleRoutine);
            _scaleRoutine = null;
            Restore();
        }

        private void Restore()
        {
            if (target != null) target.localScale = Vector3.one;
        }
    }
}
