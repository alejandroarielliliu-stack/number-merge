using System;
using System.Collections.Generic;
using System.Numerics;

namespace NumberDrop.Domain
{
    [Serializable]
    public sealed class BoardSnapshot
    {
        private readonly TileState[] _tiles;

        public BoardSnapshot(int rows, int columns, TileState[] tiles)
        {
            Rows = rows;
            Columns = columns;
            _tiles = tiles == null ? new TileState[0] : (TileState[])tiles.Clone();
        }

        public int Rows { get; }
        public int Columns { get; }
        public int Count { get { return _tiles.Length; } }

        public TileState[] GetTiles()
        {
            return (TileState[])_tiles.Clone();
        }
    }

    public sealed class BoardState
    {
        private readonly TileState?[,] _cells;
        private int _count;

        public BoardState(int rows = GameRules.DefaultRows, int columns = GameRules.DefaultColumns)
        {
            if (rows <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows));
            }

            if (columns <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(columns));
            }

            Rows = rows;
            Columns = columns;
            _cells = new TileState?[rows, columns];
        }

        public int Rows { get; }
        public int Columns { get; }
        public int Count { get { return _count; } }
        public bool IsFull { get { return _count == Rows * Columns; } }

        public bool IsInside(BoardPosition position)
        {
            return position.Row >= 0 && position.Row < Rows &&
                   position.Column >= 0 && position.Column < Columns;
        }

        public bool TryGetTile(BoardPosition position, out TileState tile)
        {
            if (IsInside(position))
            {
                TileState? candidate = _cells[position.Row, position.Column];
                if (candidate.HasValue)
                {
                    tile = candidate.Value;
                    return true;
                }
            }

            tile = default(TileState);
            return false;
        }

        public bool TryGetLandingPosition(int column, out BoardPosition position)
        {
            if (column < 0 || column >= Columns)
            {
                position = default(BoardPosition);
                return false;
            }

            for (int row = Rows - 1; row >= 0; row--)
            {
                if (!_cells[row, column].HasValue)
                {
                    position = new BoardPosition(row, column);
                    return true;
                }
            }

            position = default(BoardPosition);
            return false;
        }

        public bool CanOverflowMerge(int column, TileValue incomingValue)
        {
            if (column < 0 || column >= Columns)
            {
                return false;
            }

            BoardPosition ignored;
            if (TryGetLandingPosition(column, out ignored))
            {
                return false;
            }

            TileState topTile;
            return TryGetTile(new BoardPosition(0, column), out topTile) &&
                   topTile.Value == incomingValue;
        }

        public bool TryGetDropTarget(
            int column,
            TileValue incomingValue,
            out BoardPosition target,
            out bool isOverflowMerge)
        {
            if (TryGetLandingPosition(column, out target))
            {
                isOverflowMerge = false;
                return true;
            }

            if (CanOverflowMerge(column, incomingValue))
            {
                target = new BoardPosition(0, column);
                isOverflowMerge = true;
                return true;
            }

            target = default(BoardPosition);
            isOverflowMerge = false;
            return false;
        }

        public bool HasAnyValidDrop(TileValue incomingValue)
        {
            for (int column = 0; column < Columns; column++)
            {
                BoardPosition ignored;
                bool isOverflow;
                if (TryGetDropTarget(column, incomingValue, out ignored, out isOverflow))
                {
                    return true;
                }
            }

            return false;
        }

        public void PlaceTile(TileState tile)
        {
            if (!IsInside(tile.Position))
            {
                throw new ArgumentOutOfRangeException(nameof(tile), "Tile position is outside the board.");
            }

            if (_cells[tile.Position.Row, tile.Position.Column].HasValue)
            {
                throw new InvalidOperationException("The target cell is occupied.");
            }

            if (ContainsId(tile.Id))
            {
                throw new InvalidOperationException("Tile IDs must be unique.");
            }

            _cells[tile.Position.Row, tile.Position.Column] = tile;
            _count++;
        }

        public TileState RemoveTile(BoardPosition position)
        {
            if (!IsInside(position))
            {
                throw new ArgumentOutOfRangeException(nameof(position));
            }

            TileState? tile = _cells[position.Row, position.Column];
            if (!tile.HasValue)
            {
                throw new InvalidOperationException("The source cell is empty.");
            }

            _cells[position.Row, position.Column] = null;
            _count--;
            return tile.Value;
        }

        public TileState MoveTile(BoardPosition from, BoardPosition to)
        {
            if (!IsInside(to))
            {
                throw new ArgumentOutOfRangeException(nameof(to));
            }

            if (_cells[to.Row, to.Column].HasValue)
            {
                throw new InvalidOperationException("The destination cell is occupied.");
            }

            TileState source = RemoveTile(from);
            TileState moved = source.At(to);
            _cells[to.Row, to.Column] = moved;
            _count++;
            return moved;
        }

        public bool ContainsId(long id)
        {
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    TileState? tile = _cells[row, column];
                    if (tile.HasValue && tile.Value.Id == id)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public TileState[] GetTilesRowMajor()
        {
            TileState[] tiles = new TileState[_count];
            int index = 0;
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    TileState? tile = _cells[row, column];
                    if (tile.HasValue)
                    {
                        tiles[index++] = tile.Value;
                    }
                }
            }

            return tiles;
        }

        public TileValue GetHighestValueOrDefault(TileValue fallback)
        {
            BigInteger highest = BigInteger.Zero;
            for (int row = 0; row < Rows; row++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    TileState? tile = _cells[row, column];
                    if (tile.HasValue && tile.Value.Value.Number > highest)
                    {
                        highest = tile.Value.Value.Number;
                    }
                }
            }

            return highest > BigInteger.Zero ? new TileValue(highest) : fallback;
        }

        public BoardSnapshot CreateSnapshot()
        {
            return new BoardSnapshot(Rows, Columns, GetTilesRowMajor());
        }

        public BoardState Clone()
        {
            BoardState clone = new BoardState(Rows, Columns);
            TileState[] tiles = GetTilesRowMajor();
            for (int i = 0; i < tiles.Length; i++)
            {
                clone.PlaceTile(tiles[i]);
            }

            return clone;
        }

        public static BoardState FromSnapshot(BoardSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            BoardState board = new BoardState(snapshot.Rows, snapshot.Columns);
            TileState[] tiles = snapshot.GetTiles();
            for (int i = 0; i < tiles.Length; i++)
            {
                board.PlaceTile(tiles[i]);
            }

            return board;
        }
    }
}
