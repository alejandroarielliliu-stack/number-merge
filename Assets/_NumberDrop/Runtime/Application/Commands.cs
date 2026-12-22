using System;
using NumberDrop.Domain;

namespace NumberDrop.Application
{
    public sealed class NewGameCommand
    {
        private readonly ISeedProvider _seedProvider;
        private readonly IWeekProvider _weekProvider;
        private readonly IDayProvider _dayProvider;

        public NewGameCommand(
            ISeedProvider seedProvider,
            IWeekProvider weekProvider,
            IDayProvider dayProvider = null)
        {
            _seedProvider = seedProvider ?? throw new ArgumentNullException(nameof(seedProvider));
            _weekProvider = weekProvider ?? throw new ArgumentNullException(nameof(weekProvider));
            _dayProvider = dayProvider ?? new SystemDayProvider();
        }

        public GameSession Execute(GameDifficulty difficulty = GameDifficulty.Normal)
        {
            return Execute(_seedProvider.CreateSeed(), GameSession.DefaultStream, difficulty);
        }

        public GameSession ExecutePreservingRecords(
            GameDifficulty difficulty,
            PlayerRecords preservedRecords)
        {
            GameRules rules = new GameRules(
                GameRules.DefaultRows,
                GameRules.DefaultColumns,
                difficulty,
                MergeMode.Adjacent,
                true);
            return GameSession.CreateNewWithRecords(
                rules,
                _seedProvider.CreateSeed(),
                GameSession.DefaultStream,
                preservedRecords,
                _weekProvider,
                _dayProvider);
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
            return GameSession.CreateNew(rules, seed, stream, _weekProvider, _dayProvider);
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
        private readonly IDayProvider _dayProvider;

        public LoadGameCommand(IWeekProvider weekProvider, IDayProvider dayProvider = null)
        {
            _weekProvider = weekProvider ?? throw new ArgumentNullException(nameof(weekProvider));
            _dayProvider = dayProvider ?? new SystemDayProvider();
        }

        public GameSession Execute(SerializableGameState state)
        {
            return GameSession.RestoreSerializableState(state, _weekProvider, _dayProvider);
        }
    }
}
