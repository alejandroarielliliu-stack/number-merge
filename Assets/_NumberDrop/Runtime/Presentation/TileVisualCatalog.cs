using System;
using System.Collections.Generic;
using System.Numerics;
using NumberDrop.Config;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Presentation
{
    public readonly struct TileVisualStyle
    {
        public TileVisualStyle(Color fill, Color text, Color highlight)
        {
            Fill = fill;
            Text = text;
            Highlight = highlight;
        }

        public Color Fill { get; }
        public Color Text { get; }
        public Color Highlight { get; }
    }

    [DisallowMultipleComponent]
    public sealed class TileVisualCatalog : MonoBehaviour
    {
        [SerializeField] private VisualTheme theme;
        private readonly Dictionary<string, Color> _colors = new Dictionary<string, Color>(StringComparer.Ordinal);
        private bool _built;

        public VisualTheme Theme { get { return theme; } }

        public void Configure(VisualTheme value)
        {
            theme = value;
            _built = false;
        }

        public TileVisualStyle GetStyle(TileValue value)
        {
            EnsureBuilt();
            string key = value.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Color fill;
            if (!_colors.TryGetValue(key, out fill)) fill = CreateFallback(value.Number);
            Color text = theme == null || RelativeLuminance(fill) < 0.53f ?
                (theme == null ? Color.white : theme.PrimaryText) : theme.DarkTileText;
            Color highlight = Color.white;
            highlight.a = theme == null ? 0.14f : theme.TileHighlightOpacity;
            return new TileVisualStyle(fill, text, highlight);
        }

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;
            _colors.Clear();
            if (theme == null) return;
            TileColorEntry[] entries = theme.TileColors;
            for (int i = 0; i < entries.Length; i++)
            {
                TileColorEntry entry = entries[i];
                if (entry != null && !string.IsNullOrWhiteSpace(entry.Value)) _colors[entry.Value] = entry.Color;
            }
        }

        private static Color CreateFallback(BigInteger value)
        {
            int exponent = 0;
            BigInteger cursor = value;
            while (cursor > BigInteger.One && exponent < 4096)
            {
                cursor >>= 1;
                exponent++;
            }

            float hue = Mathf.Repeat(0.56f + exponent * 0.0618f, 1f);
            return Color.HSVToRGB(hue, 0.58f, 0.86f);
        }

        private static float RelativeLuminance(Color color)
        {
            Color linear = color.linear;
            return linear.r * 0.2126f + linear.g * 0.7152f + linear.b * 0.0722f;
        }
    }
}
