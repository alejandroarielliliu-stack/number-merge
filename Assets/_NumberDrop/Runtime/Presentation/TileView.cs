using NumberDrop.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NumberDrop.Presentation
{
    [DisallowMultipleComponent]
    public sealed class TileView : MonoBehaviour
    {
        [SerializeField] private RectTransform rectTransform;
        [SerializeField] private Image fill;
        [SerializeField] private TMP_Text valueLabel;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image prestigeBorder;

        private Color _baseFillColor = Color.white;
        private Color _baseTextColor = Color.white;
        private bool _hasBaseColors;

        public long TileId { get; private set; }
        public TileValue Value { get; private set; }
        public BoardPosition Position { get; private set; }
        public RectTransform RectTransform { get { return rectTransform; } }
        public Image Fill { get { return fill; } }
        public bool HasPrestigeBorder { get { return prestigeBorder != null && prestigeBorder.gameObject.activeSelf; } }
        public bool IsSquare
        {
            get
            {
                return rectTransform != null &&
                    Mathf.Approximately(rectTransform.rect.width, rectTransform.rect.height);
            }
        }
        public bool HasCircularMask { get { return GetComponent<Mask>() != null; } }
        public bool UsesCustomMaterial { get { return fill != null && fill.material != null && fill.material != fill.defaultMaterial; } }

        public void Configure(RectTransform rect, Image image, TMP_Text label, CanvasGroup group, Image border = null)
        {
            rectTransform = rect;
            fill = image;
            valueLabel = label;
            canvasGroup = group;
            prestigeBorder = border;
        }

        public void Bind(TileState tile, TileVisualCatalog catalog)
        {
            Bind(tile.Id, tile.Value, tile.Position, catalog);
        }

        public void Bind(long tileId, TileValue value, BoardPosition position, TileVisualCatalog catalog)
        {
            TileId = tileId;
            Value = value;
            Position = position;
            if (valueLabel != null) valueLabel.text = TileValueFormatter.FormatTile(value.Number);
            if (catalog != null)
            {
                TileVisualStyle style = catalog.GetStyle(value);
                _baseFillColor = style.Fill;
                _baseTextColor = style.Text;
                _hasBaseColors = true;
                if (fill != null) fill.color = style.Fill;
                if (valueLabel != null) valueLabel.color = style.Text;
            }
            if (prestigeBorder != null)
            {
                prestigeBorder.gameObject.SetActive(false);
                prestigeBorder.color = Color.white;
            }
        }

        public void SetPrestigeHighlighted(bool highlighted)
        {
            if (prestigeBorder == null) return;
            prestigeBorder.gameObject.SetActive(highlighted);
            if (highlighted) prestigeBorder.color = Color.white;
        }

        public void SetDesaturation(float amount)
        {
            float t = Mathf.Clamp01(amount);
            if (!_hasBaseColors)
            {
                if (fill != null) _baseFillColor = fill.color;
                if (valueLabel != null) _baseTextColor = valueLabel.color;
                _hasBaseColors = true;
            }

            if (fill != null) fill.color = DesaturateColor(_baseFillColor, t);
            if (valueLabel != null)
                valueLabel.color = Color.Lerp(_baseTextColor, new Color(0.76f, 0.78f, 0.82f, _baseTextColor.a), t * 0.52f);
            if (prestigeBorder != null)
                prestigeBorder.color = Color.Lerp(Color.white, new Color(0.72f, 0.74f, 0.78f, 0.85f), t * 0.65f);
        }

        public static Color DesaturateColor(Color source, float amount)
        {
            float t = Mathf.Clamp01(amount);
            if (t <= 0f) return source;
            float lum = source.r * 0.299f + source.g * 0.587f + source.b * 0.114f;
            Color mutedGray = new Color(
                Mathf.Lerp(lum, 0.49f, 0.38f),
                Mathf.Lerp(lum, 0.50f, 0.38f),
                Mathf.Lerp(lum, 0.54f, 0.38f),
                source.a);
            return Color.Lerp(source, mutedGray, t * 0.58f);
        }

        public void SetPosition(BoardPosition value) { Position = value; }

        public void SetAlpha(float alpha)
        {
            float clamped = Mathf.Clamp01(alpha);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = clamped;
                return;
            }

            if (fill != null)
            {
                Color c = fill.color;
                c.a = clamped;
                fill.color = c;
            }
            if (valueLabel != null)
            {
                Color tc = valueLabel.color;
                tc.a = clamped;
                valueLabel.color = tc;
            }
        }

        public void ResetVisualState()
        {
            if (rectTransform != null) rectTransform.localScale = Vector3.one;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (_hasBaseColors)
            {
                if (fill != null) fill.color = _baseFillColor;
                if (valueLabel != null) valueLabel.color = _baseTextColor;
            }
            if (prestigeBorder != null) prestigeBorder.color = Color.white;
        }

        public void ClearForPool()
        {
            TileId = 0L;
            Position = default(BoardPosition);
            if (prestigeBorder != null) prestigeBorder.gameObject.SetActive(false);
            ResetVisualState();
        }
    }

}
