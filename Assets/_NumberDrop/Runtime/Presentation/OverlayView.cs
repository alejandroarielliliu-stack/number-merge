using System.Collections;
using Unity.Profiling;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public abstract class OverlayView : MonoBehaviour
    {
        private static readonly ProfilerMarker TransitionMarker =
            new ProfilerMarker("NumberDrop.OverlayTransition");
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform panel;
        [SerializeField, Min(0f)] private float enterDuration = 0.16f;
        private Coroutine _enterRoutine;
        public bool IsOpen { get { return gameObject.activeSelf; } }
        public void ConfigureOverlay(CanvasGroup group) { canvasGroup = group; }
        public void ConfigureOverlay(CanvasGroup group, RectTransform modalPanel, float duration)
        {
            canvasGroup = group;
            panel = modalPanel;
            enterDuration = Mathf.Max(0f, duration);
        }
        public virtual void Show()
        {
            using (TransitionMarker.Auto())
            {
                gameObject.SetActive(true);
                if (canvasGroup != null) { canvasGroup.alpha = 1f; canvasGroup.blocksRaycasts = true; canvasGroup.interactable = true; }
                if (_enterRoutine != null) StopCoroutine(_enterRoutine);
                if (!UnityEngine.Application.isPlaying || panel == null || enterDuration <= 0f)
                {
                    if (panel != null) panel.localScale = Vector3.one;
                    return;
                }
                _enterRoutine = StartCoroutine(EnterRoutine());
            }
        }
        public virtual void Hide()
        {
            if (_enterRoutine != null) StopCoroutine(_enterRoutine);
            _enterRoutine = null;
            if (panel != null) panel.localScale = Vector3.one;
            if (canvasGroup != null) { canvasGroup.alpha = 0f; canvasGroup.blocksRaycasts = false; canvasGroup.interactable = false; }
            gameObject.SetActive(false);
        }

        private IEnumerator EnterRoutine()
        {
            float elapsed = 0f;
            while (elapsed < enterDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / enterDuration);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                panel.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, eased);
                yield return null;
            }
            panel.localScale = Vector3.one;
            _enterRoutine = null;
        }
    }
}
