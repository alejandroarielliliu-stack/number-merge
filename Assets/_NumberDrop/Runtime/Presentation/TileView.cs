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
        [SerializeField] private Image highlight;
        private float _highlightAlpha;

        public long TileId { get; private set; }
        public TileValue Value { get; private set; }
        public BoardPosition Position { get; private set; }
        public RectTransform RectTransform { get { return rectTransform; } }
        public Image Fill { get { return fill; } }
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

        public void Configure(RectTransform rect, Image image, TMP_Text label, CanvasGroup group)
        {
            rectTransform = rect;
            fill = image;
            valueLabel = label;
            canvasGroup = group;
        }

        public void Configure(RectTransform rect, Image image, TMP_Text label, CanvasGroup group, Image highlightImage)
        {
            Configure(rect, image, label, group);
            highlight = highlightImage;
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
            if (valueLabel != null) valueLabel.text = TileValueFormatter.Format(value.Number);
            if (catalog != null)
            {
                TileVisualStyle style = catalog.GetStyle(value);
                if (fill != null) fill.color = style.Fill;
                if (valueLabel != null) valueLabel.color = style.Text;
                if (highlight != null)
                {
                    highlight.color = style.Highlight;
                    _highlightAlpha = style.Highlight.a;
                }
            }
        }

        public void SetPosition(BoardPosition value) { Position = value; }

        public void ResetVisualState()
        {
            if (rectTransform != null) rectTransform.localScale = Vector3.one;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            SetHighlightStrength(1f);
        }

        public void SetHighlightStrength(float multiplier)
        {
            if (highlight == null) return;
            Color color = highlight.color;
            color.a = _highlightAlpha * Mathf.Max(0f, multiplier);
            highlight.color = color;
        }

        public void ClearForPool()
        {
            TileId = 0L;
            Position = default(BoardPosition);
            ResetVisualState();
        }
    }

}
