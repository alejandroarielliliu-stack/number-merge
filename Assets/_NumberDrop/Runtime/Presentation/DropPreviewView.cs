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
        [SerializeField] private Image prestigeBorder;
        [SerializeField] private RectTransform columnGlow;
        [SerializeField] private Image columnGlowImage;
        [SerializeField] private RectTransform landingGhost;
        [SerializeField] private Image landingGhostImage;
        [SerializeField] private TMP_Text landingGhostLabel;
        [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.28f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.25f, 0.32f, 0.35f);
        private Coroutine _invalidRoutine;
        private Coroutine _flightRoutine;
        private Vector2 _stablePosition;
        public bool IsVisible { get { return gameObject.activeSelf; } }
        public bool IsValid { get; private set; }
        public bool IsLandingGhostVisible
        {
            get { return landingGhost != null && landingGhost.gameObject.activeSelf; }
        }
        public Image Fill { get { return image; } }
        public RectTransform RectTransform { get { return rectTransform; } }
        public RectTransform LandingGhost { get { return landingGhost; } }
        public bool IsSquare
        {
            get
            {
                return rectTransform != null &&
                    Mathf.Approximately(rectTransform.rect.width, rectTransform.rect.height);
            }
        }
        public void Configure(RectTransform rect, Image previewImage, TMP_Text label = null, TileVisualCatalog visualCatalog = null, Image border = null)
        { rectTransform = rect; image = previewImage; valueLabel = label; catalog = visualCatalog; prestigeBorder = border; }
        public void ConfigureSelection(RectTransform glow, Image glowImage)
        {
            columnGlow = glow;
            columnGlowImage = glowImage;
        }

        public void ConfigureLandingGhost(
            RectTransform ghost,
            Image ghostImage,
            TMP_Text ghostLabel)
        {
            landingGhost = ghost;
            landingGhostImage = ghostImage;
            landingGhostLabel = ghostLabel;
            HideLandingGuide();
        }

        public void Show(BoardLayout layout, BoardPosition position, bool valid)
        {
            Show(layout, position, valid, new TileValue(2), true);
        }

        public void Show(BoardLayout layout, BoardPosition position, bool valid, TileValue value)
        {
            Show(layout, position, valid, value, true);
        }

        public void Show(
            BoardLayout layout,
            BoardPosition position,
            bool valid,
            TileValue value,
            bool showLandingGuide)
        {
            IsValid = valid;
            CancelFlight();
            gameObject.SetActive(true);
            if (rectTransform != null)
            {
                rectTransform.sizeDelta = layout.CellSize;
                Vector2 entry = layout.GetStagingLocalPosition(position.Column);
                rectTransform.anchoredPosition = entry;
                rectTransform.localScale = Vector3.one;
                _stablePosition = entry;
            }
            if (columnGlow != null)
            {
                Vector2 column = layout.GetLocalPosition(new BoardPosition(0, position.Column));
                columnGlow.sizeDelta = new Vector2(layout.CellSize.x, layout.ContentSize.y);
                columnGlow.anchoredPosition = new Vector2(column.x, 0f);
                columnGlow.gameObject.SetActive(showLandingGuide);
            }
            TileVisualStyle style = catalog == null
                ? default(TileVisualStyle)
                : catalog.GetStyle(value);
            if (image != null)
            {
                Color color = valid && catalog != null ? style.Fill : (valid ? validColor : invalidColor);
                color.a = valid ? 1f : 0.90f;
                image.color = color;
                if (columnGlowImage != null)
                {
                    Color glow = valid ? Color.clear : invalidColor;
                    glow.a = valid ? 0f : 0.14f;
                    columnGlowImage.color = glow;
                }
                if (valueLabel != null && valid && catalog != null) valueLabel.color = style.Text;
            }
            if (valueLabel != null) valueLabel.text = TileValueFormatter.FormatTile(value.Number);
            if (prestigeBorder != null) prestigeBorder.gameObject.SetActive(false);
            ShowLandingGhost(layout, position, valid, value, style, showLandingGuide);
        }
        public void PlayInvalidFeedback()
        {
            if (!isActiveAndEnabled || rectTransform == null) return;
            if (_invalidRoutine != null) StopCoroutine(_invalidRoutine);
            _invalidRoutine = StartCoroutine(InvalidRoutine());
        }
        public const float FlightDuration = 0.165f;
        public const float FlightStartAlpha = 0.42f;

        public void PlayFlightFrom(RectTransform sourceTile)
        {
            if (!UnityEngine.Application.isPlaying || !isActiveAndEnabled || rectTransform == null || sourceTile == null)
                return;
            RectTransform parent = rectTransform.parent as RectTransform;
            if (parent == null) return;
            CancelFlight();
            Vector3 worldCenter = sourceTile.TransformPoint(sourceTile.rect.center);
            Vector2 localStart = parent.InverseTransformPoint(worldCenter);
            float startScale = Mathf.Clamp(sourceTile.rect.width / Mathf.Max(1f, rectTransform.rect.width), 0.42f, 0.65f);
            _flightRoutine = StartCoroutine(FlightRoutine(localStart, _stablePosition, startScale, FlightDuration));
        }

        public void SetFlightAlpha(float alpha)
        {
            float clamped = Mathf.Clamp01(alpha);
            if (image != null)
            {
                Color c = image.color;
                c.a = clamped;
                image.color = c;
            }
            if (valueLabel != null)
            {
                Color tc = valueLabel.color;
                tc.a = clamped;
                valueLabel.color = tc;
            }
        }

        private void CancelFlight()
        {
            if (_flightRoutine != null)
            {
                StopCoroutine(_flightRoutine);
                _flightRoutine = null;
            }
            SetFlightAlpha(1f);
        }

        private System.Collections.IEnumerator FlightRoutine(Vector2 from, Vector2 to, float startScale, float duration)
        {
            float elapsed = 0f;
            rectTransform.anchoredPosition = from;
            rectTransform.localScale = Vector3.one * startScale;
            SetFlightAlpha(FlightStartAlpha);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                rectTransform.anchoredPosition = Vector2.Lerp(from, to, eased);
                rectTransform.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, eased);
                SetFlightAlpha(Mathf.Lerp(FlightStartAlpha, 1f, eased));
                yield return null;
            }
            rectTransform.anchoredPosition = to;
            rectTransform.localScale = Vector3.one;
            SetFlightAlpha(1f);
            _flightRoutine = null;
        }

        public void Hide()
        {
            CancelFlight();
            if (_invalidRoutine != null) StopCoroutine(_invalidRoutine);
            _invalidRoutine = null;
            if (rectTransform != null) rectTransform.localScale = Vector3.one;
            if (rectTransform != null) rectTransform.anchoredPosition = _stablePosition;
            HideLandingGuide();
            gameObject.SetActive(false);
        }

        private void ShowLandingGhost(
            BoardLayout layout,
            BoardPosition position,
            bool valid,
            TileValue value,
            TileVisualStyle style,
            bool showLandingGuide)
        {
            if (landingGhost == null) return;
            bool visible = valid && showLandingGuide;
            landingGhost.gameObject.SetActive(visible);
            if (!visible) return;

            landingGhost.anchorMin = landingGhost.anchorMax = new Vector2(0.5f, 0.5f);
            landingGhost.sizeDelta = layout.CellSize;
            landingGhost.anchoredPosition = layout.GetLocalPosition(position);
            landingGhost.localScale = Vector3.one;
            if (landingGhostImage != null)
            {
                Color fill = catalog == null ? validColor : style.Fill;
                fill.a = 0.48f;
                landingGhostImage.color = fill;
            }
            if (landingGhostLabel != null)
            {
                landingGhostLabel.text = TileValueFormatter.FormatTile(value.Number);
                Color text = catalog == null ? Color.white : style.Text;
                text.a = 0.94f;
                landingGhostLabel.color = text;
            }
        }

        private void HideLandingGuide()
        {
            if (columnGlow != null) columnGlow.gameObject.SetActive(false);
            if (landingGhost != null) landingGhost.gameObject.SetActive(false);
        }

        private System.Collections.IEnumerator InvalidRoutine()
        {
            const float duration = 0.14f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float shake = Mathf.Sin(t * Mathf.PI * 5f) * (1f - t) * 7f;
                rectTransform.anchoredPosition = _stablePosition + Vector2.right * shake;
                yield return null;
            }
            rectTransform.anchoredPosition = _stablePosition;
            _invalidRoutine = null;
        }
    }
}
