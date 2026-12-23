using System;

namespace NumberDrop.Presentation
{
    public sealed class PresentationState
    {
        public bool IsAnimating { get; private set; }
        public bool IsStartMenuOpen { get; private set; }
        public bool IsContinuePromptOpen { get; private set; }
        public bool IsQuickHelpOpen { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool IsRestartConfirmationOpen { get; private set; }
        public bool IsSettingsOpen { get; private set; }

        public bool HasBlockingOverlay
        {
            get
            {
                return IsStartMenuOpen ||
                       IsContinuePromptOpen ||
                       IsQuickHelpOpen ||
                       IsPaused ||
                       IsGameOver ||
                       IsRestartConfirmationOpen ||
                       IsSettingsOpen;
            }
        }

        public bool CanAcceptBoardInput
        {
            get { return !IsAnimating && !HasBlockingOverlay; }
        }

        public void SetAnimating(bool value) { IsAnimating = value; }
        public void SetStartMenu(bool value) { IsStartMenuOpen = value; }
        public void SetContinuePrompt(bool value) { IsContinuePromptOpen = value; }
        public void SetQuickHelp(bool value) { IsQuickHelpOpen = value; }
        public void SetPaused(bool value) { IsPaused = value; }
        public void SetGameOver(bool value) { IsGameOver = value; }
        public void SetRestartConfirmation(bool value) { IsRestartConfirmationOpen = value; }
        public void SetSettings(bool value) { IsSettingsOpen = value; }

        public void ResetForSession(bool gameOver)
        {
            IsAnimating = false;
            IsStartMenuOpen = false;
            IsContinuePromptOpen = false;
            IsQuickHelpOpen = false;
            IsPaused = false;
            IsRestartConfirmationOpen = false;
            IsSettingsOpen = false;
            IsGameOver = gameOver;
        }
    }

    public static class TileValueFormatter
    {
        private static readonly string[] Suffixes = { "", "K", "M", "B", "T", "Q" };
        private static readonly string[] TileTierSuffixes = { "", "k", "M", "B", "T", "Q" };

        public static string FormatTile(System.Numerics.BigInteger value)
        {
            if (value.Sign < 0) return "-" + FormatTile(System.Numerics.BigInteger.Abs(value));
            if (value < 16384)
                return value.ToString(System.Globalization.CultureInfo.InvariantCulture);

            if ((value & (value - System.Numerics.BigInteger.One)) == System.Numerics.BigInteger.Zero)
            {
                int exponent = 0;
                System.Numerics.BigInteger cursor = value;
                while (cursor > System.Numerics.BigInteger.One)
                {
                    cursor >>= 1;
                    exponent++;
                }

                int tier = exponent / 10;
                if (tier > 0 && tier < TileTierSuffixes.Length)
                {
                    int mantissa = 1 << (exponent % 10);
                    return mantissa.ToString(System.Globalization.CultureInfo.InvariantCulture) + TileTierSuffixes[tier];
                }
            }

            return Format(value);
        }

        public static string Format(System.Numerics.BigInteger value)
        {
            if (value.Sign < 0) return "-" + Format(System.Numerics.BigInteger.Abs(value));
            string digits = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (digits.Length <= 6) return digits;

            int group = (digits.Length - 1) / 3;
            if (group < Suffixes.Length)
            {
                int integerDigits = digits.Length - group * 3;
                int decimalCount = Math.Min(2, digits.Length - integerDigits);
                string fraction = decimalCount == 0 ? string.Empty : digits.Substring(integerDigits, decimalCount).TrimEnd('0');
                return digits.Substring(0, integerDigits) +
                       (fraction.Length == 0 ? string.Empty : "." + fraction) + Suffixes[group];
            }

            int significant = Math.Min(3, digits.Length);
            string mantissaFraction = significant <= 1 ? string.Empty : digits.Substring(1, significant - 1).TrimEnd('0');
            return digits.Substring(0, 1) +
                   (mantissaFraction.Length == 0 ? string.Empty : "." + mantissaFraction) +
                   "e" + (digits.Length - 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string FormatScore(System.Numerics.BigInteger value)
        {
            if (value.Sign < 0) return "-" + FormatScore(System.Numerics.BigInteger.Abs(value));
            string digits = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if (digits.Length <= 6)
            {
                return value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            }
            return Format(value);
        }
    }
}
