using System;
using NumberDrop.Domain;

namespace NumberDrop.Infrastructure
{
    [Serializable]
    public sealed class FeedbackSettings
    {
        public bool ScreenShake = true;
        public bool Haptics = true;

        public FeedbackSettings Clone()
        {
            return new FeedbackSettings { ScreenShake = ScreenShake, Haptics = Haptics };
        }
    }

    [Serializable]
    public sealed class UserSettings
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string DefaultDifficulty = GameDifficulty.Normal.ToString();
        public int TargetFrameRate = 60;
        public FeedbackSettings Feedback = new FeedbackSettings();
        public bool MusicEnabled = true;
        public bool EffectsEnabled = true;
        public float MusicVolume = 0.7f;
        public float EffectsVolume = 1f;

        public static UserSettings CreateDefault()
        {
            return new UserSettings();
        }

        public UserSettings Clone()
        {
            return new UserSettings
            {
                Version = Version,
                DefaultDifficulty = DefaultDifficulty,
                TargetFrameRate = TargetFrameRate,
                Feedback = Feedback == null ? null : Feedback.Clone(),
                MusicEnabled = MusicEnabled,
                EffectsEnabled = EffectsEnabled,
                MusicVolume = MusicVolume,
                EffectsVolume = EffectsVolume
            };
        }

        public bool TryGetDifficulty(out GameDifficulty difficulty)
        {
            return Enum.TryParse(DefaultDifficulty, false, out difficulty) &&
                   Enum.IsDefined(typeof(GameDifficulty), difficulty);
        }

        public bool TryValidate(out string error)
        {
            if (Version != CurrentVersion)
            {
                error = "Unsupported user-settings version.";
                return false;
            }

            GameDifficulty difficulty;
            if (!TryGetDifficulty(out difficulty))
            {
                error = "Default difficulty must be Easy, Normal, or Hard.";
                return false;
            }

            if (TargetFrameRate != 30 && TargetFrameRate != 60)
            {
                error = "Target frame rate must be 30 or 60.";
                return false;
            }

            if (Feedback == null)
            {
                error = "Feedback settings are missing.";
                return false;
            }

            if (float.IsNaN(MusicVolume) || float.IsInfinity(MusicVolume) ||
                float.IsNaN(EffectsVolume) || float.IsInfinity(EffectsVolume) ||
                MusicVolume < 0f || MusicVolume > 1f ||
                EffectsVolume < 0f || EffectsVolume > 1f)
            {
                error = "Audio volumes must be finite values between 0 and 1.";
                return false;
            }

            error = null;
            return true;
        }
    }

    [Serializable]
    public sealed class SettingsFileEnvelope
    {
        public const int CurrentFormatVersion = 1;

        public int FormatVersion;
        public string WrittenAtUtc;
        public UserSettings Settings;
        public string Checksum;

        public static SettingsFileEnvelope Create(
            UserSettings settings,
            DateTime writtenAtUtc,
            IJsonSerializer serializer)
        {
            SettingsFileEnvelope envelope = new SettingsFileEnvelope
            {
                FormatVersion = CurrentFormatVersion,
                WrittenAtUtc = writtenAtUtc.ToUniversalTime().ToString("O", System.Globalization.CultureInfo.InvariantCulture),
                Settings = settings == null ? null : settings.Clone()
            };
            envelope.Checksum = envelope.CalculateChecksum(serializer);
            return envelope;
        }

        public string CalculateChecksum(IJsonSerializer serializer)
        {
            string settingsJson = Settings == null ? string.Empty : serializer.Serialize(Settings, false);
            return ChecksumUtility.ComputeSha256(
                FormatVersion.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" +
                (WrittenAtUtc ?? string.Empty) + "|" + settingsJson);
        }
    }
}
