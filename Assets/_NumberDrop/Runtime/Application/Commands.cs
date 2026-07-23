using System;
using NumberDrop.Domain;

namespace NumberDrop.Application
{
    public sealed class NewGameCommand
    {
        private readonly ISeedProvider _seedProvider;
        private readonly IWeekProvider _weekProvider;

        public NewGameCommand(ISeedProvider seedProvider, IWeekProvider weekProvider)
        {
            _seedProvider = seedProvider ?? throw new ArgumentNullException(nameof(seedProvider));
            _weekProvider = weekProvider ?? throw new ArgumentNullException(nameof(weekProvider));
        }

        public GameSession Execute(GameDifficulty difficulty = GameDifficulty.Normal)
        {
            return Execute(_seedProvider.CreateSeed(), GameSession.DefaultStream, difficulty);
        }

        public GameSession Execute(
            ulong seed,
            ulong stream = GameSession.DefaultStream,
            GameDifficulty difficulty = GameDifficulty.Normal,
            MergeMode mergeMode = MergeMode.Adjacent)
        {
            GameRules rules = new GameRules(
                GameRules.DefaultRows,
                GameRules.DefaultColumns,
                difficulty,
                mergeMode,
                true);
            return GameSession.CreateNew(rules, seed, stream, _weekProvider);
        }
    }

    public sealed class DropTileCommand
    {
        public TurnResult Execute(GameSession session, int column)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            return session.Drop(column);
        }
    }

    public sealed class UndoCommand
    {
        public bool Execute(GameSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            return session.Undo();
        }
    }

    public sealed class RestartCommand
    {
        public void Execute(GameSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            session.Restart();
        }
    }

    public sealed class SaveGameCommand
    {
        public SerializableGameState Execute(GameSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            return session.CaptureSerializableState();
        }
    }

    public sealed class LoadGameCommand
    {
        private readonly IWeekProvider _weekProvider;

        public LoadGameCommand(IWeekProvider weekProvider)
        {
            _weekProvider = weekProvider ?? throw new ArgumentNullException(nameof(weekProvider));
        }

        public GameSession Execute(SerializableGameState state)
        {
            return GameSession.RestoreSerializableState(state, _weekProvider);
        }
    }
}
