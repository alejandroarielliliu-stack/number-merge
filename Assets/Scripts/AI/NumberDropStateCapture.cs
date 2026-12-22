using System;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.AI
{
    /// <summary>
    /// Creates the exact logical state consumed by the 44-value encoder from the
    /// authoritative GameSession used by both gameplay and headless simulation.
    /// </summary>
    public static class NumberDropStateCapture
    {
        public static NumberDropSimulationState FromSession(
            GameSession session,
            int turns,
            ulong seed)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (turns < 0) throw new ArgumentOutOfRangeException(nameof(turns));

            BoardSnapshot board = session.Board.CreateSnapshot();
            TileValue?[] cells = new TileValue?[board.Rows * board.Columns];
            TileState[] tiles = board.GetTiles();
            for (int i = 0; i < tiles.Length; i++)
            {
                BoardPosition position = tiles[i].Position;
                cells[(position.Row * board.Columns) + position.Column] =
                    tiles[i].Value;
            }

            TileValue maximumUnlocked = new TileGenerator().GetMaximumValue(
                session.Records.GetGeneratorHighest());
            return new NumberDropSimulationState(
                board.Rows,
                board.Columns,
                cells,
                session.Current,
                session.Next,
                maximumUnlocked,
                session.Rules.Difficulty,
                session.Score,
                turns,
                session.IsGameOver,
                seed);
        }
    }
}
