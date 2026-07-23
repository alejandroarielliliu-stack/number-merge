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
        public void Configure(TMP_Text label, TMP_Text followingLabel, Image image, TileVisualCatalog visualCatalog)
        { valueLabel = label; followingValueLabel = followingLabel; fill = image; catalog = visualCatalog; }
        public void Show(TileValue value)
        {
            if (valueLabel != null) valueLabel.text = TileValueFormatter.Format(value.Number);
            if (fill != null && catalog != null) fill.color = catalog.GetStyle(value).Fill;
        }
        public void Show(TileValue current, TileValue next)
        {
            Show(current);
            if (followingValueLabel != null) followingValueLabel.text = "NEXT " + TileValueFormatter.Format(next.Number);
        }
    }
}
