using NumberDrop.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    public sealed class DropPreviewView : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image image;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private TileVisualCatalog catalog;
        [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.28f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.25f, 0.32f, 0.35f);
        private Coroutine _invalidRoutine;
        public bool IsVisible { get { return gameObject.activeSelf; } }
        public bool IsValid { get; private set; }
        public void Configure(RectTransform rect, Image previewImage, TMP_Text label = null, TileVisualCatalog visualCatalog = null)
        { rectTransform = rect; image = previewImage; valueLabel = label; catalog = visualCatalog; }
        public void Show(BoardLayout layout, BoardPosition position, bool valid) { Show(layout, position, valid, new TileValue(2)); }
        public void Show(BoardLayout layout, BoardPosition position, bool valid, TileValue value)
        {
            IsValid = valid;
            gameObject.SetActive(true);
            if (rectTransform != null)
            {
                rectTransform.sizeDelta = layout.CellSize;
                rectTransform.anchoredPosition = layout.GetLocalPosition(position);
            }
            if (image != null)
            {
                TileVisualStyle style = catalog == null ? default(TileVisualStyle) : catalog.GetStyle(value);
                Color color = valid && catalog != null ? style.Fill : (valid ? validColor : invalidColor);
                color.a = valid ? 0.48f : invalidColor.a;
                image.color = color;
                if (valueLabel != null && valid && catalog != null) valueLabel.color = style.Text;
            }
            if (valueLabel != null) valueLabel.text = TileValueFormatter.Format(value.Number);
        }
        public void PlayInvalidFeedback()
        {
            if (!isActiveAndEnabled || rectTransform == null) return;
            if (_invalidRoutine != null) StopCoroutine(_invalidRoutine);
            _invalidRoutine = StartCoroutine(InvalidRoutine());
        }
        public void Hide()
        {
            if (_invalidRoutine != null) StopCoroutine(_invalidRoutine);
            _invalidRoutine = null;
            if (rectTransform != null) rectTransform.localScale = Vector3.one;
            gameObject.SetActive(false);
        }

        private System.Collections.IEnumerator InvalidRoutine()
        {
            const float duration = 0.16f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float pulse = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * 0.055f;
                rectTransform.localScale = Vector3.one * (1f + pulse);
                yield return null;
            }
            rectTransform.localScale = Vector3.one;
            _invalidRoutine = null;
        }
    }
}
