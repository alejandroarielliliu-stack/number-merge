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
        public void Configure(TMP_Text label, TMP_Text followingLabel, Image image, TileVisualCatalog visualCatalog)
        { valueLabel = label; followingValueLabel = followingLabel; fill = image; catalog = visualCatalog; }
        public void Show(TileValue value)
        {
            if (valueLabel != null) valueLabel.text = TileValueFormatter.Format(value.Number);
            if (catalog == null) return;
            TileVisualStyle style = catalog.GetStyle(value);
            if (fill != null) fill.color = style.Fill;
            if (valueLabel != null) valueLabel.color = style.Text;
        }
        public void Show(TileValue current, TileValue next)
        {
            Show(current);
            if (followingValueLabel != null) followingValueLabel.text = "NEXT " + TileValueFormatter.Format(next.Number);
        }
    }
}
