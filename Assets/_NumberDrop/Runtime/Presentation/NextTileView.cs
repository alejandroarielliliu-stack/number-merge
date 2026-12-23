using System.Collections;
using NumberDrop.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    public sealed class NextTileView : MonoBehaviour
    {
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private TMP_Text followingValueLabel;
        [SerializeField] private Image fill;
        [SerializeField] private TileVisualCatalog catalog;
        [SerializeField] private Image prestigeBorder;

        private Coroutine _popRoutine;
        private string _lastDisplayed;

        public string DisplayedValue { get { return valueLabel == null ? string.Empty : valueLabel.text; } }
        public Image Fill { get { return fill; } }
        public RectTransform TileRect { get { return fill == null ? null : fill.rectTransform; } }
        public bool IsSquare
        {
            get
            {
                RectTransform rect = TileRect;
                return rect != null && Mathf.Approximately(rect.rect.width, rect.rect.height);
            }
        }

        public void Configure(TMP_Text label, TMP_Text followingLabel, Image image, TileVisualCatalog visualCatalog, Image border = null)
        {
            valueLabel = label;
            followingValueLabel = followingLabel;
            fill = image;
            catalog = visualCatalog;
            prestigeBorder = border;
        }

        public const float DepartureEmptyDelay = 0.085f;
        public const float PopInDuration = 0.115f;

        public void Show(TileValue value, bool forcePopIn = false)
        {
            string formatted = TileValueFormatter.FormatTile(value.Number);
            bool changed = forcePopIn || (!string.IsNullOrEmpty(_lastDisplayed) && _lastDisplayed != formatted);
            _lastDisplayed = formatted;

            if (valueLabel != null) valueLabel.text = formatted;
            if (prestigeBorder != null) prestigeBorder.gameObject.SetActive(false);
            if (catalog != null)
            {
                TileVisualStyle style = catalog.GetStyle(value);
                if (fill != null) fill.color = style.Fill;
                if (valueLabel != null) valueLabel.color = style.Text;
            }

            if (changed && UnityEngine.Application.isPlaying && isActiveAndEnabled && TileRect != null)
            {
                if (_popRoutine != null) StopCoroutine(_popRoutine);
                _popRoutine = StartCoroutine(PopInRoutine());
            }
            else if (TileRect != null)
            {
                TileRect.localScale = Vector3.one;
            }
        }

        public void Show(TileValue current, TileValue next)
        {
            Show(next, false);
            if (followingValueLabel != null) followingValueLabel.text = "SIGUIENTE";
        }

        public void ShowAfterDeparture(TileValue current, TileValue next)
        {
            Show(next, true);
            if (followingValueLabel != null) followingValueLabel.text = "SIGUIENTE";
        }

        public static float EvaluateDeparturePopScale(float elapsedSeconds)
        {
            if (elapsedSeconds < DepartureEmptyDelay) return 0f;
            float t = Mathf.Clamp01((elapsedSeconds - DepartureEmptyDelay) / PopInDuration);
            float overshoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.10f;
            return Mathf.Lerp(0.18f, 1f, 1f - (1f - t) * (1f - t)) * (t > 0.5f ? overshoot : 1f);
        }

        private IEnumerator PopInRoutine()
        {
            RectTransform rect = TileRect;
            float totalDuration = DepartureEmptyDelay + PopInDuration;
            float elapsed = 0f;
            rect.localScale = Vector3.zero;
            while (elapsed < totalDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                rect.localScale = Vector3.one * EvaluateDeparturePopScale(elapsed);
                yield return null;
            }
            rect.localScale = Vector3.one;
            _popRoutine = null;
        }

        private void OnDisable()
        {
            if (_popRoutine != null) StopCoroutine(_popRoutine);
            _popRoutine = null;
            if (TileRect != null) TileRect.localScale = Vector3.one;
        }
    }
}
