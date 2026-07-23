using System;
using System.IO;
using NumberDrop.Application;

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

        public bool Save(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            try
            {
                PreserveInvalidMainBeforeReplacement();
                SaveFileEnvelope envelope = SaveFileEnvelope.Create(
                    _saveCommand.Execute(session),
                    _clock.UtcNow,
                    _serializer);
                string json = _serializer.Serialize(envelope, true);
                _storage.WriteAllTextAtomic(MainFileName, json, BackupFileName);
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

        public GameLoadResult TryLoad()
        {
            string mainError;
            GameSession session;
            if (TryLoadFile(MainFileName, out session, out mainError))
            {
                return GameLoadResult.Loaded(session, GameLoadSource.MainFile);
            }

            if (_storage.Exists(MainFileName))
            {
                TryPreserve(MainFileName, mainError);
            }

            string backupError;
            if (TryLoadFile(BackupFileName, out session, out backupError))
            {
                return GameLoadResult.Loaded(session, GameLoadSource.BackupFile);
            }

            if (_storage.Exists(BackupFileName))
            {
                TryPreserve(BackupFileName, backupError);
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

        private void PreserveInvalidMainBeforeReplacement()
        {
            if (!_storage.Exists(MainFileName)) return;

            string json = _storage.ReadAllText(MainFileName);
            SaveFileEnvelope ignoredEnvelope;
            string ignoredJson;
            string error;
            if (!_validator.TryValidate(json, out ignoredEnvelope, out ignoredJson, out error))
            {
                _corruptHandler.Preserve(MainFileName, error, _clock.UtcNow);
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
    }
}
