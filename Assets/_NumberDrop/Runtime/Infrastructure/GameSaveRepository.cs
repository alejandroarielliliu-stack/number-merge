using System;
using System.IO;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.Infrastructure
{
    public enum GameLoadSource
    {
        None = 0,
        MainFile = 1,
        BackupFile = 2
    }

    public sealed class GameLoadResult
    {
        private GameLoadResult(bool success, GameSession session, GameLoadSource source, string error)
        {
            Success = success;
            Session = session;
            Source = source;
            Error = error;
        }

        public bool Success { get; }
        public GameSession Session { get; }
        public GameLoadSource Source { get; }
        public string Error { get; }

        public static GameLoadResult Loaded(GameSession session, GameLoadSource source)
        {
            return new GameLoadResult(true, session, source, null);
        }

        public static GameLoadResult NewGameRequired(string error)
        {
            return new GameLoadResult(false, null, GameLoadSource.None, error);
        }
    }

    public interface IUtcClock
    {
        DateTime UtcNow { get; }
    }

    public sealed class SystemUtcClock : IUtcClock
    {
        public DateTime UtcNow { get { return DateTime.UtcNow; } }
    }

    public sealed class GameSaveRepository
    {
        public const string MainFileName = "number_drop_save.json";
        public const string BackupFileName = "number_drop_save.backup.json";

        private readonly ISaveStorage _storage;
        private readonly IJsonSerializer _serializer;
        private readonly SaveFileValidator _validator;
        private readonly CorruptSaveHandler _corruptHandler;
        private readonly SaveGameCommand _saveCommand;
        private readonly LoadGameCommand _loadCommand;
        private readonly IUtcClock _clock;
        private readonly Action<string> _logError;

        public GameSaveRepository(
            ISaveStorage storage,
            IJsonSerializer serializer,
            SaveFileValidator validator,
            CorruptSaveHandler corruptHandler,
            LoadGameCommand loadCommand,
            IUtcClock clock,
            Action<string> logError)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
            _validator = validator ?? throw new ArgumentNullException(nameof(validator));
            _corruptHandler = corruptHandler ?? throw new ArgumentNullException(nameof(corruptHandler));
            _loadCommand = loadCommand ?? throw new ArgumentNullException(nameof(loadCommand));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _logError = logError ?? delegate { };
            _saveCommand = new SaveGameCommand();
        }

        public static string GetMainFileName(GameDifficulty difficulty)
        {
            return "number_drop_save_" + GetSlotKey(difficulty) + ".json";
        }

        public static string GetBackupFileName(GameDifficulty difficulty)
        {
            return "number_drop_save_" + GetSlotKey(difficulty) + ".backup.json";
        }

        public bool Save(GameSession session)
        {
            return SaveToSlot(session, MainFileName, BackupFileName);
        }

        public bool SaveForDifficulty(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            GameDifficulty difficulty = session.Rules.Difficulty;
            return SaveToSlot(session, GetMainFileName(difficulty), GetBackupFileName(difficulty));
        }

        public GameLoadResult TryLoad()
        {
            return TryLoadFromSlot(MainFileName, BackupFileName, true);
        }

        public GameLoadResult TryLoadForDifficulty(GameDifficulty difficulty)
        {
            string mainFile = GetMainFileName(difficulty);
            string backupFile = GetBackupFileName(difficulty);
            if (_storage.Exists(mainFile) || _storage.Exists(backupFile))
            {
                return TryLoadFromSlot(mainFile, backupFile, true);
            }

            // Backwards compatibility: fall back to the legacy single-slot save if it matches this difficulty.
            if (_storage.Exists(MainFileName) || _storage.Exists(BackupFileName))
            {
                GameLoadResult legacy = TryLoadFromSlot(MainFileName, BackupFileName, false);
                if (legacy.Success && legacy.Session.Rules.Difficulty == difficulty)
                {
                    return legacy;
                }
            }

            return GameLoadResult.NewGameRequired("No saved game exists for " + difficulty + ".");
        }

        public bool TryGetResumableSession(GameDifficulty difficulty, out GameSession session)
        {
            GameLoadResult loaded = TryLoadForDifficulty(difficulty);
            if (loaded.Success && loaded.Session.HasInProgressGame)
            {
                session = loaded.Session;
                return true;
            }

            session = null;
            return false;
        }

        private bool SaveToSlot(GameSession session, string mainFileName, string backupFileName)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            try
            {
                PreserveInvalidMainBeforeReplacement(mainFileName);
                SaveFileEnvelope envelope = SaveFileEnvelope.Create(
                    _saveCommand.Execute(session),
                    _clock.UtcNow,
                    _serializer);
                string json = _serializer.Serialize(envelope, true);
                _storage.WriteAllTextAtomic(mainFileName, json, backupFileName);
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidOperationException ||
                exception is ArgumentException)
            {
                _logError("Number Drop could not save the current game: " + exception.Message);
                return false;
            }
        }

        private GameLoadResult TryLoadFromSlot(string mainFileName, string backupFileName, bool preserveCorrupt)
        {
            string mainError;
            GameSession session;
            if (TryLoadFile(mainFileName, out session, out mainError))
            {
                return GameLoadResult.Loaded(session, GameLoadSource.MainFile);
            }

            if (preserveCorrupt && _storage.Exists(mainFileName))
            {
                TryPreserve(mainFileName, mainError);
            }

            string backupError;
            if (TryLoadFile(backupFileName, out session, out backupError))
            {
                return GameLoadResult.Loaded(session, GameLoadSource.BackupFile);
            }

            if (preserveCorrupt && _storage.Exists(backupFileName))
            {
                TryPreserve(backupFileName, backupError);
            }

            string combined = "No valid saved game was available.";
            if (!string.IsNullOrWhiteSpace(mainError)) combined += " Main: " + mainError;
            if (!string.IsNullOrWhiteSpace(backupError)) combined += " Backup: " + backupError;
            return GameLoadResult.NewGameRequired(combined);
        }

        private bool TryLoadFile(string fileName, out GameSession session, out string error)
        {
            session = null;
            error = null;
            if (!_storage.Exists(fileName)) return false;

            try
            {
                string json = _storage.ReadAllText(fileName);
                SaveFileEnvelope envelope;
                string normalizedJson;
                if (!_validator.TryValidate(json, out envelope, out normalizedJson, out error))
                {
                    return false;
                }

                session = _loadCommand.Execute(envelope.GameState);
                return true;
            }
            catch (Exception exception) when (
                exception is IOException ||
                exception is UnauthorizedAccessException ||
                exception is InvalidOperationException ||
                exception is ArgumentException ||
                exception is FormatException)
            {
                error = exception.Message;
                return false;
            }
        }

        private void PreserveInvalidMainBeforeReplacement(string mainFileName)
        {
            if (!_storage.Exists(mainFileName)) return;

            string json = _storage.ReadAllText(mainFileName);
            SaveFileEnvelope ignoredEnvelope;
            string ignoredJson;
            string error;
            if (!_validator.TryValidate(json, out ignoredEnvelope, out ignoredJson, out error))
            {
                _corruptHandler.Preserve(mainFileName, error, _clock.UtcNow);
            }
        }

        private void TryPreserve(string fileName, string reason)
        {
            try
            {
                _corruptHandler.Preserve(fileName, reason ?? "Unreadable save file.", _clock.UtcNow);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                _logError("Number Drop could not preserve corrupt file '" + fileName + "': " + exception.Message);
            }
        }

        private static string GetSlotKey(GameDifficulty difficulty)
        {
            switch (difficulty)
            {
                case GameDifficulty.Easy: return "easy";
                case GameDifficulty.Hard: return "hard";
                default: return "normal";
            }
        }
    }
}
