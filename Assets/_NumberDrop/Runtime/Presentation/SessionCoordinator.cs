using System;
using NumberDrop.Application;
using NumberDrop.Domain;
using NumberDrop.Infrastructure;

namespace NumberDrop.Presentation
{
    public sealed class SessionCoordinator
    {
        private readonly NewGameCommand _newGameCommand;
        private readonly DropTileCommand _dropCommand;
        private readonly UndoCommand _undoCommand;
        private readonly RestartCommand _restartCommand;
        private readonly GameSaveRepository _repository;

        public SessionCoordinator(
            GameSession session,
            NewGameCommand newGameCommand,
            GameSaveRepository repository = null)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session));
            _newGameCommand = newGameCommand ?? throw new ArgumentNullException(nameof(newGameCommand));
            _repository = repository;
            _dropCommand = new DropTileCommand();
            _undoCommand = new UndoCommand();
            _restartCommand = new RestartCommand();
            InteractionEnabled = true;
        }

        public GameSession Session { get; private set; }
        public bool InteractionEnabled { get; private set; }

        public event Action SessionChanged;

        public void SetInteractionEnabled(bool enabled)
        {
            InteractionEnabled = enabled;
        }

        public bool TryDrop(int column, out TurnResult result)
        {
            result = null;
            if (!InteractionEnabled) return false;
            result = _dropCommand.Execute(Session, column);
            if (result.Accepted) NotifyChanged();
            return result.Accepted;
        }

        public bool TryUndo()
        {
            bool restored = _undoCommand.Execute(Session);
            if (restored) NotifyChanged();
            return restored;
        }

        public bool TryRestart()
        {
            if (!InteractionEnabled) return false;
            _restartCommand.Execute(Session);
            NotifyChanged();
            return true;
        }

        public GameLoadResult PeekDifficultySlot(GameDifficulty difficulty)
        {
            if (_repository == null)
            {
                return Session.Rules.Difficulty == difficulty
                    ? GameLoadResult.Loaded(Session, GameLoadSource.MainFile)
                    : GameLoadResult.NewGameRequired("No repository configured.");
            }

            return _repository.TryLoadForDifficulty(difficulty);
        }

        public bool HasResumableGame(GameDifficulty difficulty, out GameSession savedSession)
        {
            if (_repository != null)
            {
                return _repository.TryGetResumableSession(difficulty, out savedSession);
            }

            if (Session.Rules.Difficulty == difficulty && Session.HasInProgressGame)
            {
                savedSession = Session;
                return true;
            }

            savedSession = null;
            return false;
        }

        public GameSession AdoptSession(GameSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            Session = session;
            InteractionEnabled = !session.IsGameOver;
            return Session;
        }

        public GameSession StartNewGame(GameDifficulty difficulty)
        {
            PlayerRecords preservedRecords = null;
            if (_repository != null)
            {
                GameLoadResult existing = _repository.TryLoadForDifficulty(difficulty);
                if (existing.Success) preservedRecords = existing.Session.Records;
            }
            else if (Session != null && Session.Rules.Difficulty == difficulty)
            {
                preservedRecords = Session.Records;
            }

            Session = preservedRecords != null
                ? _newGameCommand.ExecutePreservingRecords(difficulty, preservedRecords)
                : _newGameCommand.Execute(difficulty);
            InteractionEnabled = true;
            NotifyChanged();
            return Session;
        }

        private void NotifyChanged()
        {
            Action changed = SessionChanged;
            if (changed != null) changed();
        }
    }
}
