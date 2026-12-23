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
        public const int TileSpriteSizePixels = 64;
        public const int TileCornerRadiusPixels = 10;
        public static readonly float TileCornerRadiusRatio =
            (float)TileCornerRadiusPixels / TileSpriteSizePixels;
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
        [SerializeField] private float titleFontSize = 21f;
        [SerializeField] private float scoreFontSize = 42f;
        [SerializeField] private float tileFontSize = 26f;
        [SerializeField] private float labelFontSize = 12f;
        [SerializeField] private float buttonFontSize = 14f;
        [SerializeField] private TMP_FontAsset primaryFont;
        [SerializeField] private TMP_FontAsset digitFont;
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
        public float TitleFontSize { get { return titleFontSize; } }
        public float ScoreFontSize { get { return scoreFontSize; } }
        public float TileFontSize { get { return tileFontSize; } }
        public float LabelFontSize { get { return labelFontSize; } }
        public float ButtonFontSize { get { return buttonFontSize; } }
        public TMP_FontAsset PrimaryFont { get { return primaryFont; } }
        public TMP_FontAsset DigitFont { get { return digitFont != null ? digitFont : primaryFont; } }
        public TileColorEntry[] TileColors { get { return tileColors == null ? new TileColorEntry[0] : (TileColorEntry[])tileColors.Clone(); } }

        public void ApplyDefaults()
        {
            backgroundTop = Hex("17181C");
            backgroundBottom = Hex("141519");
            surface = Hex("0F1012", 0.98f);
            surfaceElevated = Hex("1F1D24", 0.99f);
            surfaceOutline = Hex("3B3C40", 0.78f);
            boardFill = Hex("1B1C20");
            boardBorder = Hex("3B3C40");
            cellFill = Hex("FFFFFF", 0.03f);
            accent = Hex("29A443");
            accentSecondary = Hex("FFC501");
            danger = Hex("DD7460");
            buttonFill = Hex("2A2B33", 0.98f);
            buttonPressed = Hex("3C3E48");
            buttonDisabled = Hex("414A53", 0.92f);
            overlayShade = Hex("18131A", 0.88f);
            primaryText = Hex("FFFFFF");
            secondaryText = Hex("C5C0C8");
            darkTileText = Hex("FFFFFF");
            shadow = Hex("000000", 0.45f);
            borderWidth = 1.5f;
            spacingUnit = 8f;
            pressedScale = 0.96f;
            modalEnterDuration = 0.16f;
            titleFontSize = 24f;
            scoreFontSize = 38f;
            tileFontSize = 38f;
            labelFontSize = 13f;
            buttonFontSize = 14f;
            tileColors = new[]
            {
                Entry("2", Hex("FF7777")),
                Entry("4", Hex("A977F4")),
                Entry("8", Hex("FFC501")),
                Entry("16", Hex("83CA64")),
                Entry("32", Hex("67C4FF")),
                Entry("64", Hex("FEB274")),
                Entry("128", Hex("527BCB")),
                Entry("256", Hex("AE8363")),
                Entry("512", Hex("5567B2")),
                Entry("1024", Hex("8786FE")),
                Entry("2048", Hex("F5B82E")),
                Entry("4096", Hex("34B89B")),
                Entry("8192", Hex("2FC2DA")),
                Entry("16384", Hex("6BD274"))
            };
        }

        public void SetPrimaryFontIfMissing(TMP_FontAsset font)
        {
            if (primaryFont == null) primaryFont = font;
        }

        public void SetFonts(TMP_FontAsset primary, TMP_FontAsset digits)
        {
            if (primary != null) primaryFont = primary;
            if (digits != null) digitFont = digits;
        }

        public override void CollectValidationErrors(List<string> errors)
        {
            if (borderWidth < 0f) errors.Add("Border width cannot be negative.");
            if (spacingUnit < 4f) errors.Add("Spacing unit must be at least 4 pixels.");
            if (pressedScale <= 0f || pressedScale > 1f) errors.Add("Pressed scale must be in the range (0, 1].");
            if (modalEnterDuration < 0f) errors.Add("Modal enter duration cannot be negative.");
            if (TileCornerRadiusRatio < 0.12f || TileCornerRadiusRatio > 0.18f)
                errors.Add("Tile corner radius ratio must stay between 12% and 18%.");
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
