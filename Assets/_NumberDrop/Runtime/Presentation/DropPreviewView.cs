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
                Color color = valid && catalog != null ? catalog.GetStyle(value).Fill : (valid ? validColor : invalidColor);
                color.a = valid ? 0.48f : invalidColor.a;
                image.color = color;
            }
            if (valueLabel != null) valueLabel.text = TileValueFormatter.Format(value.Number);
        }
        public void Hide() { gameObject.SetActive(false); }
    }
}
