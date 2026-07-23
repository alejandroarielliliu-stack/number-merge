using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace NumberDrop.Config
{
    [Serializable]
    public sealed class TileColorEntry
    {
        public string Value;
        public Color Color;
    }

    [CreateAssetMenu(menuName = "Number Drop/Config/Visual Theme", fileName = "VisualTheme")]
    public sealed class VisualTheme : ValidatedConfigAsset
    {
        [SerializeField] private Color backgroundTop = new Color(0.035f, 0.039f, 0.055f, 1f);
        [SerializeField] private Color backgroundBottom = new Color(0.012f, 0.014f, 0.022f, 1f);
        [SerializeField] private Color boardFill = new Color(0.10f, 0.12f, 0.17f, 1f);
        [SerializeField] private Color boardBorder = new Color(0.22f, 0.24f, 0.32f, 1f);
        [SerializeField] private Color primaryText = Color.white;
        [SerializeField] private Color secondaryText = new Color(0.68f, 0.70f, 0.78f, 1f);
        [SerializeField] private Color shadow = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private float borderWidth = 2f;
        [SerializeField] private TMP_FontAsset primaryFont;
        [SerializeField] private TileColorEntry[] tileColors;

        public Color BackgroundTop { get { return backgroundTop; } }
        public Color BackgroundBottom { get { return backgroundBottom; } }
        public Color BoardFill { get { return boardFill; } }
        public Color BoardBorder { get { return boardBorder; } }
        public Color PrimaryText { get { return primaryText; } }
        public Color SecondaryText { get { return secondaryText; } }
        public Color Shadow { get { return shadow; } }
        public float BorderWidth { get { return borderWidth; } }
        public TMP_FontAsset PrimaryFont { get { return primaryFont; } }
        public TileColorEntry[] TileColors { get { return tileColors == null ? new TileColorEntry[0] : (TileColorEntry[])tileColors.Clone(); } }

        public void ApplyDefaults()
        {
            backgroundTop = new Color(0.035f, 0.039f, 0.055f, 1f);
            backgroundBottom = new Color(0.012f, 0.014f, 0.022f, 1f);
            boardFill = new Color(0.10f, 0.12f, 0.17f, 1f);
            boardBorder = new Color(0.22f, 0.24f, 0.32f, 1f);
            primaryText = Color.white;
            secondaryText = new Color(0.68f, 0.70f, 0.78f, 1f);
            shadow = new Color(0f, 0f, 0f, 0.55f);
            borderWidth = 2f;
            tileColors = new[]
            {
                Entry("2", new Color(0.34f, 0.31f, 0.52f, 1f)),
                Entry("4", new Color(0.38f, 0.34f, 0.68f, 1f)),
                Entry("8", new Color(0.47f, 0.30f, 0.76f, 1f)),
                Entry("16", new Color(0.62f, 0.28f, 0.69f, 1f)),
                Entry("32", new Color(0.76f, 0.27f, 0.52f, 1f)),
                Entry("64", new Color(0.87f, 0.32f, 0.39f, 1f)),
                Entry("128", new Color(0.91f, 0.46f, 0.29f, 1f)),
                Entry("256", new Color(0.91f, 0.61f, 0.24f, 1f)),
                Entry("512", new Color(0.78f, 0.72f, 0.22f, 1f)),
                Entry("1024", new Color(0.48f, 0.72f, 0.30f, 1f)),
                Entry("2048", new Color(0.23f, 0.68f, 0.55f, 1f))
            };
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (borderWidth < 0f) errors.Add("Border width cannot be negative.");
            if (tileColors == null || tileColors.Length == 0)
            {
                errors.Add("At least one tile color is required.");
                return;
            }

            HashSet<string> values = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < tileColors.Length; i++)
            {
                TileColorEntry entry = tileColors[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.Value))
                {
                    errors.Add("Tile color entries require a decimal value.");
                    continue;
                }

                if (!values.Add(entry.Value)) errors.Add("Duplicate tile color for value " + entry.Value + ".");
            }
        }

        private static TileColorEntry Entry(string value, Color color)
        {
            return new TileColorEntry { Value = value, Color = color };
        }
    }
}
