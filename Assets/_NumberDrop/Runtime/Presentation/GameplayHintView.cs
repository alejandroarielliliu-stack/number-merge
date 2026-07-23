using System.Collections;
using TMPro;
using UnityEngine;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class GameplayHintView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(1f)] private float inactivityDelay = 8f;
        [SerializeField, Min(0.05f)] private float fadeDuration = 0.28f;
        private float _lastInteractionTime;
        private bool _hasPlayed;
        private Coroutine _fadeRoutine;

        public bool HasPlayed { get { return _hasPlayed; } }
        public float Alpha { get { return canvasGroup == null ? 0f : canvasGroup.alpha; } }

        public void Configure(CanvasGroup group, TMP_Text hintLabel, float delay = 8f)
        {
            canvasGroup = group;
            label = hintLabel;
            inactivityDelay = Mathf.Max(1f, delay);
        }

        public void ShowInitial()
        {
            _hasPlayed = false;
            _lastInteractionTime = Time.unscaledTime;
            SetAlpha(1f);
        }

        public void NotifyInteraction()
        {
            _lastInteractionTime = Time.unscaledTime;
        }

        public void NotifyTurnCompleted()
        {
            _hasPlayed = true;
            _lastInteractionTime = Time.unscaledTime;
            FadeTo(0f);
        }

        private void Update()
        {
            if (!_hasPlayed || canvasGroup == null || canvasGroup.alpha > 0.001f) return;
            if (Time.unscaledTime - _lastInteractionTime >= inactivityDelay) FadeTo(1f);
        }

        private void FadeTo(float target)
        {
            if (!isActiveAndEnabled)
            {
                SetAlpha(target);
                return;
            }
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeRoutine(target));
        }

        private IEnumerator FadeRoutine(float target)
        {
            float start = canvasGroup == null ? 0f : canvasGroup.alpha;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / fadeDuration)));
                yield return null;
            }
            SetAlpha(target);
            _fadeRoutine = null;
        }

        private void SetAlpha(float value)
        {
            if (canvasGroup != null) canvasGroup.alpha = value;
        }
    }
}
