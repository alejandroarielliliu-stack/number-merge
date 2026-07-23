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
        [SerializeField] private Color surface = new Color(0.075f, 0.105f, 0.19f, 0.96f);
        [SerializeField] private Color surfaceElevated = new Color(0.10f, 0.14f, 0.25f, 1f);
        [SerializeField] private Color surfaceOutline = new Color(0.25f, 0.34f, 0.56f, 0.42f);
        [SerializeField] private Color boardFill = new Color(0.10f, 0.12f, 0.17f, 1f);
        [SerializeField] private Color boardBorder = new Color(0.22f, 0.24f, 0.32f, 1f);
        [SerializeField] private Color cellFill = new Color(0.22f, 0.29f, 0.43f, 0.30f);
        [SerializeField] private Color accent = new Color(0.31f, 0.82f, 0.95f, 1f);
        [SerializeField] private Color accentSecondary = new Color(0.55f, 0.43f, 0.96f, 1f);
        [SerializeField] private Color danger = new Color(0.96f, 0.34f, 0.43f, 1f);
        [SerializeField] private Color buttonFill = new Color(0.16f, 0.22f, 0.36f, 1f);
        [SerializeField] private Color buttonPressed = new Color(0.24f, 0.34f, 0.54f, 1f);
        [SerializeField] private Color buttonDisabled = new Color(0.13f, 0.16f, 0.23f, 0.72f);
        [SerializeField] private Color overlayShade = new Color(0.015f, 0.025f, 0.075f, 0.88f);
        [SerializeField] private Color primaryText = Color.white;
        [SerializeField] private Color secondaryText = new Color(0.68f, 0.70f, 0.78f, 1f);
        [SerializeField] private Color darkTileText = new Color(0.035f, 0.065f, 0.12f, 1f);
        [SerializeField] private Color shadow = new Color(0f, 0f, 0f, 0.55f);
        [SerializeField] private float borderWidth = 2f;
        [Min(4f), SerializeField] private float spacingUnit = 8f;
        [Min(0.01f), SerializeField] private float pressedScale = 0.96f;
        [Min(0f), SerializeField] private float modalEnterDuration = 0.16f;
        [Range(0f, 1f), SerializeField] private float tileHighlightOpacity = 0.16f;
        [SerializeField] private float titleFontSize = 21f;
        [SerializeField] private float scoreFontSize = 42f;
        [SerializeField] private float tileFontSize = 26f;
        [SerializeField] private float labelFontSize = 12f;
        [SerializeField] private float buttonFontSize = 14f;
        [SerializeField] private TMP_FontAsset primaryFont;
        [SerializeField] private TileColorEntry[] tileColors;

        public Color BackgroundTop { get { return backgroundTop; } }
        public Color BackgroundBottom { get { return backgroundBottom; } }
        public Color Surface { get { return surface; } }
        public Color SurfaceElevated { get { return surfaceElevated; } }
        public Color SurfaceOutline { get { return surfaceOutline; } }
        public Color BoardFill { get { return boardFill; } }
        public Color BoardBorder { get { return boardBorder; } }
        public Color CellFill { get { return cellFill; } }
        public Color Accent { get { return accent; } }
        public Color AccentSecondary { get { return accentSecondary; } }
        public Color Danger { get { return danger; } }
        public Color ButtonFill { get { return buttonFill; } }
        public Color ButtonPressed { get { return buttonPressed; } }
        public Color ButtonDisabled { get { return buttonDisabled; } }
        public Color OverlayShade { get { return overlayShade; } }
        public Color PrimaryText { get { return primaryText; } }
        public Color SecondaryText { get { return secondaryText; } }
        public Color DarkTileText { get { return darkTileText; } }
        public Color Shadow { get { return shadow; } }
        public float BorderWidth { get { return borderWidth; } }
        public float SpacingUnit { get { return spacingUnit; } }
        public float PressedScale { get { return pressedScale; } }
        public float ModalEnterDuration { get { return modalEnterDuration; } }
        public float TileHighlightOpacity { get { return tileHighlightOpacity; } }
        public float TitleFontSize { get { return titleFontSize; } }
        public float ScoreFontSize { get { return scoreFontSize; } }
        public float TileFontSize { get { return tileFontSize; } }
        public float LabelFontSize { get { return labelFontSize; } }
        public float ButtonFontSize { get { return buttonFontSize; } }
        public TMP_FontAsset PrimaryFont { get { return primaryFont; } }
        public TileColorEntry[] TileColors { get { return tileColors == null ? new TileColorEntry[0] : (TileColorEntry[])tileColors.Clone(); } }

        public void ApplyDefaults()
        {
            backgroundTop = Hex("07152F");
            backgroundBottom = Hex("030A1D");
            surface = Hex("111C35", 0.96f);
            surfaceElevated = Hex("182745");
            surfaceOutline = Hex("536FA8", 0.42f);
            boardFill = Hex("0E1830", 0.98f);
            boardBorder = Hex("405784", 0.70f);
            cellFill = Hex("344568", 0.30f);
            accent = Hex("50D2F3");
            accentSecondary = Hex("8C6DF5");
            danger = Hex("F45768");
            buttonFill = Hex("293958");
            buttonPressed = Hex("3D5789");
            buttonDisabled = Hex("20293B", 0.72f);
            overlayShade = Hex("04081C", 0.88f);
            primaryText = Hex("F5F8FF");
            secondaryText = Hex("A9B7D3");
            darkTileText = Hex("081326");
            shadow = Hex("01040E", 0.58f);
            borderWidth = 1.5f;
            spacingUnit = 8f;
            pressedScale = 0.96f;
            modalEnterDuration = 0.16f;
            tileHighlightOpacity = 0.16f;
            titleFontSize = 21f;
            scoreFontSize = 42f;
            tileFontSize = 26f;
            labelFontSize = 12f;
            buttonFontSize = 14f;
            tileColors = new[]
            {
                Entry("2", Hex("4F5D95")),
                Entry("4", Hex("596FC1")),
                Entry("8", Hex("7659D8")),
                Entry("16", Hex("A34FD1")),
                Entry("32", Hex("D4488A")),
                Entry("64", Hex("EF596E")),
                Entry("128", Hex("F2784A")),
                Entry("256", Hex("F5A338")),
                Entry("512", Hex("F0CA43")),
                Entry("1024", Hex("8BCB50")),
                Entry("2048", Hex("3BBDA0")),
                Entry("4096", Hex("35C8C1")),
                Entry("8192", Hex("49D986")),
                Entry("16384", Hex("52DBC9"))
            };
        }

        public void SetPrimaryFontIfMissing(TMP_FontAsset font)
        {
            if (primaryFont == null) primaryFont = font;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (borderWidth < 0f) errors.Add("Border width cannot be negative.");
            if (spacingUnit < 4f) errors.Add("Spacing unit must be at least 4 pixels.");
            if (pressedScale <= 0f || pressedScale > 1f) errors.Add("Pressed scale must be in the range (0, 1].");
            if (modalEnterDuration < 0f) errors.Add("Modal enter duration cannot be negative.");
            if (titleFontSize <= 0f || scoreFontSize <= 0f || tileFontSize <= 0f ||
                labelFontSize <= 0f || buttonFontSize <= 0f)
                errors.Add("Typography sizes must be positive.");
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

        private static Color Hex(string value, float alpha = 1f)
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString("#" + value, out color)) color = Color.magenta;
            color.a = alpha;
            return color;
        }
    }
}
