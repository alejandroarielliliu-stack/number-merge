using System;
using System.Collections.Generic;
using System.Globalization;
using NumberDrop.Domain;

namespace NumberDrop.Infrastructure
{
    public interface ISaveMigration
    {
        int FromVersion { get; }
        int ToVersion { get; }

        bool TryMigrate(
            string sourceJson,
            IJsonSerializer serializer,
            out string migratedJson,
            out string error);
    }

    [Serializable]
    internal sealed class SaveVersionProbe
    {
        public int FormatVersion;
    }

    [Serializable]
    internal sealed class LegacySaveFileEnvelopeV0
    {
        public int FormatVersion;
        public string WrittenAtUtc;
        public SerializableGameState GameState;
    }

    public sealed class SaveMigrationV0ToV1 : ISaveMigration
    {
        public int FromVersion { get { return 0; } }
        public int ToVersion { get { return 1; } }

        public bool TryMigrate(
            string sourceJson,
            IJsonSerializer serializer,
            out string migratedJson,
            out string error)
        {
            migratedJson = null;
            error = null;
            LegacySaveFileEnvelopeV0 legacy = serializer.Deserialize<LegacySaveFileEnvelopeV0>(sourceJson);
            if (legacy == null || legacy.GameState == null)
            {
                error = "Version 0 save is incomplete.";
                return false;
            }

            DateTime writtenAt;
            if (!DateTime.TryParse(
                    legacy.WrittenAtUtc,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out writtenAt))
            {
                error = "Version 0 save timestamp is invalid.";
                return false;
            }

            SaveFileEnvelope current = SaveFileEnvelope.Create(legacy.GameState, writtenAt, serializer);
            migratedJson = serializer.Serialize(current, true);
            return true;
        }
    }

    public sealed class SaveMigrationRegistry
    {
        private readonly Dictionary<int, ISaveMigration> _migrations;

        public SaveMigrationRegistry(IEnumerable<ISaveMigration> migrations)
        {
            _migrations = new Dictionary<int, ISaveMigration>();
            if (migrations == null) return;

            foreach (ISaveMigration migration in migrations)
            {
                if (migration == null) continue;
                if (migration.ToVersion != migration.FromVersion + 1)
                {
                    throw new ArgumentException("Save migrations must advance exactly one version.", nameof(migrations));
                }

                if (_migrations.ContainsKey(migration.FromVersion))
                {
                    throw new ArgumentException("Duplicate save migration source version.", nameof(migrations));
                }

                _migrations.Add(migration.FromVersion, migration);
            }
        }

        public static SaveMigrationRegistry CreateDefault()
        {
            return new SaveMigrationRegistry(new ISaveMigration[] { new SaveMigrationV0ToV1() });
        }

        public bool TryMigrateToCurrent(
            int sourceVersion,
            string sourceJson,
            IJsonSerializer serializer,
            out string migratedJson,
            out string error)
        {
            migratedJson = sourceJson;
            error = null;
            int version = sourceVersion;
            int guard = 0;
            while (version != SaveFileEnvelope.CurrentFormatVersion)
            {
                if (version < 0 || version > SaveFileEnvelope.CurrentFormatVersion)
                {
                    error = "Unknown save format version " + version.ToString(CultureInfo.InvariantCulture) + ".";
                    return false;
                }

                ISaveMigration migration;
                if (!_migrations.TryGetValue(version, out migration))
                {
                    error = "No migration is registered for save format version " +
                            version.ToString(CultureInfo.InvariantCulture) + ".";
                    return false;
                }

                string nextJson;
                if (!migration.TryMigrate(migratedJson, serializer, out nextJson, out error))
                {
                    return false;
                }

                migratedJson = nextJson;
                version = migration.ToVersion;
                guard++;
                if (guard > 32)
                {
                    error = "Save migration chain exceeded the safety limit.";
                    return false;
                }
            }

            return true;
        }
    }

    public sealed class SaveFileValidator
    {
        private readonly IJsonSerializer _serializer;
        private readonly SaveMigrationRegistry _migrations;

        public SaveFileValidator(IJsonSerializer serializer, SaveMigrationRegistry migrations)
        {
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _migrations = migrations ?? throw new ArgumentNullException(nameof(migrations));
        }

        public bool TryValidate(
            string json,
            out SaveFileEnvelope envelope,
            out string normalizedJson,
            out string error)
        {
            envelope = null;
            normalizedJson = null;
            error = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Save file is empty.";
                return false;
            }

            SaveVersionProbe probe = _serializer.Deserialize<SaveVersionProbe>(json);
            if (probe == null)
            {
                error = "Save file is not valid JSON.";
                return false;
            }

            normalizedJson = json;
            if (probe.FormatVersion != SaveFileEnvelope.CurrentFormatVersion &&
                !_migrations.TryMigrateToCurrent(
                    probe.FormatVersion,
                    json,
                    _serializer,
                    out normalizedJson,
                    out error))
            {
                return false;
            }

            envelope = _serializer.Deserialize<SaveFileEnvelope>(normalizedJson);
            if (envelope == null || envelope.FormatVersion != SaveFileEnvelope.CurrentFormatVersion)
            {
                error = "Save envelope is incomplete or has an unsupported version.";
                return false;
            }

            DateTime timestamp;
            if (!DateTime.TryParse(
                    envelope.WrittenAtUtc,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out timestamp))
            {
                error = "Save timestamp is invalid.";
                return false;
            }

            string calculated = envelope.CalculateChecksum(_serializer);
            if (string.IsNullOrWhiteSpace(envelope.Checksum) ||
                !string.Equals(envelope.Checksum, calculated, StringComparison.OrdinalIgnoreCase))
            {
                error = "Save checksum does not match its contents.";
                return false;
            }

            if (!SerializableStateValidator.TryValidate(envelope.GameState, out error))
            {
                return false;
            }

            return true;
        }
    }
}
