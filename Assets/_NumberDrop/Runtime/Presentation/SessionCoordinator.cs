using System;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.Presentation
{
    public sealed class SessionCoordinator
    {
        private readonly NewGameCommand _newGameCommand;
        private readonly DropTileCommand _dropCommand;
        private readonly UndoCommand _undoCommand;
        private readonly RestartCommand _restartCommand;

        public SessionCoordinator(GameSession session, NewGameCommand newGameCommand)
        {
            Session = session ?? throw new ArgumentNullException(nameof(session));
            _newGameCommand = newGameCommand ?? throw new ArgumentNullException(nameof(newGameCommand));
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
            if (!InteractionEnabled) return false;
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

        public GameSession StartNewGame(GameDifficulty difficulty)
        {
            Session = _newGameCommand.Execute(difficulty);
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
