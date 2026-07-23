using System;
using System.Globalization;
using System.IO;

namespace NumberDrop.Infrastructure
{
    public sealed class SettingsRepository
    {
        public const string MainFileName = "number_drop_settings.json";
        public const string BackupFileName = "number_drop_settings.backup.json";

        private readonly ISaveStorage _storage;
        private readonly IJsonSerializer _serializer;
        private readonly CorruptSaveHandler _corruptHandler;
        private readonly IUtcClock _clock;
        private readonly Action<string> _logError;

        public SettingsRepository(
            ISaveStorage storage,
            IJsonSerializer serializer,
            CorruptSaveHandler corruptHandler,
            IUtcClock clock,
            Action<string> logError)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _corruptHandler = corruptHandler ?? throw new ArgumentNullException(nameof(corruptHandler));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _logError = logError ?? delegate { };
        }

        public UserSettings LoadOrDefault()
        {
            UserSettings settings;
            string error;
            if (TryLoadFile(MainFileName, out settings, out error)) return settings;
            if (_storage.Exists(MainFileName)) TryPreserve(MainFileName, error);

            if (TryLoadFile(BackupFileName, out settings, out error)) return settings;
            if (_storage.Exists(BackupFileName)) TryPreserve(BackupFileName, error);

            return UserSettings.CreateDefault();
        }

        public bool Save(UserSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            string validationError;
            if (!settings.TryValidate(out validationError))
            {
                throw new ArgumentException(validationError, nameof(settings));
            }

            try
            {
                PreserveInvalidMainBeforeReplacement();
                SettingsFileEnvelope envelope = SettingsFileEnvelope.Create(settings, _clock.UtcNow, _serializer);
                _storage.WriteAllTextAtomic(
                    MainFileName,
                    _serializer.Serialize(envelope, true),
                    BackupFileName);
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidOperationException ||
                exception is ArgumentException)
            {
                _logError("Number Drop could not save user settings: " + exception.Message);
                return false;
            }
        }

        private bool TryLoadFile(string fileName, out UserSettings settings, out string error)
        {
            settings = null;
            error = null;
            if (!_storage.Exists(fileName)) return false;
            try
            {
                SettingsFileEnvelope envelope = _serializer.Deserialize<SettingsFileEnvelope>(_storage.ReadAllText(fileName));
                if (!TryValidateEnvelope(envelope, out error)) return false;
                settings = envelope.Settings.Clone();
                return true;
            }
            catch (Exception exception) when (
                exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                error = exception.Message;
                return false;
            }
        }

        private bool TryValidateEnvelope(SettingsFileEnvelope envelope, out string error)
        {
            if (envelope == null || envelope.FormatVersion != SettingsFileEnvelope.CurrentFormatVersion)
            {
                error = "Settings envelope is missing or has an unsupported version.";
                return false;
            }

            DateTime timestamp;
            if (!DateTime.TryParse(
                    envelope.WrittenAtUtc,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out timestamp))
            {
                error = "Settings timestamp is invalid.";
                return false;
            }

            string checksum = envelope.CalculateChecksum(_serializer);
            if (string.IsNullOrWhiteSpace(envelope.Checksum) ||
                !string.Equals(envelope.Checksum, checksum, StringComparison.OrdinalIgnoreCase))
            {
                error = "Settings checksum does not match its contents.";
                return false;
            }

            if (envelope.Settings == null)
            {
                error = "Settings payload is missing.";
                return false;
            }

            if (!envelope.Settings.TryValidate(out error)) return false;
            return true;
        }

        private void PreserveInvalidMainBeforeReplacement()
        {
            if (!_storage.Exists(MainFileName)) return;
            UserSettings ignored;
            string error;
            if (!TryLoadFile(MainFileName, out ignored, out error)) TryPreserve(MainFileName, error);
        }

        private void TryPreserve(string fileName, string reason)
        {
            try
            {
                _corruptHandler.Preserve(fileName, reason ?? "Unreadable settings file.", _clock.UtcNow);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                _logError("Number Drop could not preserve corrupt settings file: " + exception.Message);
            }
        }
    }
}
