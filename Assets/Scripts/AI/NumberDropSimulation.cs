using System;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Thin deterministic adapter over the same GameSession used by the human game.
    /// It contains no Unity presentation, timing, animation, audio or persistence.
    /// </summary>
    public sealed class NumberDropSimulation : INumberDropSimulation
    {
        public const int ActionCount = GameRules.DefaultColumns;

        private readonly GameRules _rules;
        private readonly ulong _stream;
        private readonly IWeekProvider _weekProvider;
        private GameSession _session;
        private ulong _seed;
        private int _turns;

        public NumberDropSimulation(
            GameDifficulty difficulty = GameDifficulty.Normal,
            MergeMode mergeMode = MergeMode.Adjacent,
            ulong stream = GameSession.DefaultStream)
        {
            _rules = new GameRules(
                GameRules.DefaultRows,
                GameRules.DefaultColumns,
                difficulty,
                mergeMode,
                true);
            _stream = stream;
            _weekProvider = new TrainingWeekProvider();
        }

        public bool IsGameOver
        {
            get
            {
                EnsureReset();
                return _session.IsGameOver;
            }
        }

        public GameDifficulty Difficulty
        {
            get { return _rules.Difficulty; }
        }

        public GameSession Session
        {
            get
            {
                EnsureReset();
                return _session;
            }
        }

        public ulong Seed { get { return _seed; } }
        public int Turns { get { return _turns; } }

        public void Reset(ulong seed)
        {
            _seed = seed;
            _turns = 0;
            _session = GameSession.CreateNew(_rules, seed, _stream, _weekProvider);
        }

        public NumberDropSimulationState GetState()
        {
            EnsureReset();
            return NumberDropStateCapture.FromSession(_session, _turns, _seed);
        }

        public bool CanDrop(int column)
        {
            EnsureReset();
            if (_session.IsGameOver || column < 0 || column >= _session.Board.Columns)
            {
                return false;
            }

            BoardPosition ignored;
            return _session.Board.TryGetLandingPosition(column, out ignored);
        }

        public TurnResult PlayColumn(int column)
        {
            EnsureReset();
            TurnResult result = _session.Drop(column);
            if (result.Accepted)
            {
                _turns++;
            }

            return result;
        }

        public bool[] GetValidActions()
        {
            return NumberDropActionMask.FromSimulation(this);
        }

        private void EnsureReset()
        {
            if (_session == null)
            {
                throw new InvalidOperationException("Reset(seed) must be called before using the simulation.");
            }
        }

        private sealed class TrainingWeekProvider : IWeekProvider
        {
            public string GetCurrentWeekId()
            {
                return "AI-TRAINING";
            }
        }
    }
}
