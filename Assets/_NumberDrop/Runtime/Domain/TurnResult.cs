using System;
using System.Numerics;

namespace NumberDrop.Domain
{
    [Serializable]
    public sealed class TurnResult
    {
        private readonly MergeWave[] _waves;

        private TurnResult(
            bool accepted,
            DropRejection rejection,
            BoardSnapshot before,
            BoardSnapshot after,
            TileSpawn? spawn,
            MergeWave[] waves,
            BigInteger scoreGained,
            bool gameOver,
            TileValue current,
            TileValue next)
        {
            Accepted = accepted;
            Rejection = rejection;
            Before = before;
            After = after;
            Spawn = spawn;
            _waves = waves == null ? new MergeWave[0] : (MergeWave[])waves.Clone();
            ScoreGained = scoreGained;
            GameOver = gameOver;
            Current = current;
            Next = next;
        }

        public bool Accepted { get; }
        public DropRejection Rejection { get; }
        public BoardSnapshot Before { get; }
        public BoardSnapshot After { get; }
        public TileSpawn? Spawn { get; }
        public BigInteger ScoreGained { get; }
        public bool GameOver { get; }
        public TileValue Current { get; }
        public TileValue Next { get; }
        public int WaveCount { get { return _waves.Length; } }

        public MergeWave[] GetWaves()
        {
            return (MergeWave[])_waves.Clone();
        }

        public static TurnResult Reject(
            DropRejection rejection,
            BoardSnapshot stableBoard,
            bool gameOver,
            TileValue current,
            TileValue next)
        {
            if (rejection == DropRejection.None)
            {
                throw new ArgumentException("A rejected turn needs a reason.", nameof(rejection));
            }

            return new TurnResult(
                false,
                rejection,
                stableBoard,
                stableBoard,
                null,
                new MergeWave[0],
                BigInteger.Zero,
                gameOver,
                current,
                next);
        }

        public static TurnResult Accept(
            BoardSnapshot before,
            BoardSnapshot after,
            TileSpawn spawn,
            MergeWave[] waves,
            BigInteger scoreGained,
            bool gameOver,
            TileValue current,
            TileValue next)
        {
            return new TurnResult(
                true,
                DropRejection.None,
                before,
                after,
                spawn,
                waves,
                scoreGained,
                gameOver,
                current,
                next);
        }
    }
}
