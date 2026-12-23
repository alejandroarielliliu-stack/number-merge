using System;
using System.Globalization;
using System.Numerics;

namespace NumberDrop.Domain
{
    public enum GameDifficulty
    {
        Normal = 0,
        Hard = 1,
        Easy = 2
    }

    public enum MergeMode
    {
        Adjacent = 0,
        VerticalOnly = 1
    }

    public enum DropRejection
    {
        None = 0,
        InvalidColumn = 1,
        ColumnFull = 2,
        GameOver = 3
    }

    [Serializable]
    public readonly struct BoardPosition : IEquatable<BoardPosition>, IComparable<BoardPosition>
    {
        public BoardPosition(int row, int column)
        {
            Row = row;
            Column = column;
        }

        public int Row { get; }
        public int Column { get; }

        public int CompareTo(BoardPosition other)
        {
            int rowComparison = Row.CompareTo(other.Row);
            return rowComparison != 0 ? rowComparison : Column.CompareTo(other.Column);
        }

        public bool Equals(BoardPosition other)
        {
            return Row == other.Row && Column == other.Column;
        }

        public override bool Equals(object obj)
        {
            return obj is BoardPosition && Equals((BoardPosition)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (Row * 397) ^ Column;
            }
        }

        public override string ToString()
        {
            return "(" + Row.ToString(CultureInfo.InvariantCulture) + "," +
                   Column.ToString(CultureInfo.InvariantCulture) + ")";
        }

        public static bool operator ==(BoardPosition left, BoardPosition right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(BoardPosition left, BoardPosition right)
        {
            return !left.Equals(right);
        }
    }

    [Serializable]
    public readonly struct TileValue : IEquatable<TileValue>, IComparable<TileValue>
    {
        private readonly BigInteger _value;

        public TileValue(BigInteger value)
        {
            if (value <= BigInteger.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "A tile value must be positive.");
            }

            _value = value;
        }

        public BigInteger Number
        {
            get { return _value; }
        }

        public TileValue MultiplyByPowerOfTwo(int exponent)
        {
            if (exponent < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(exponent));
            }

            return new TileValue(_value << exponent);
        }

        public int CompareTo(TileValue other)
        {
            return _value.CompareTo(other._value);
        }

        public bool Equals(TileValue other)
        {
            return _value.Equals(other._value);
        }

        public override bool Equals(object obj)
        {
            return obj is TileValue && Equals((TileValue)obj);
        }

        public override int GetHashCode()
        {
            return _value.GetHashCode();
        }

        public override string ToString()
        {
            return _value.ToString(CultureInfo.InvariantCulture);
        }

        public static TileValue Parse(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new FormatException("Tile value is missing.");
            }

            return new TileValue(BigInteger.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture));
        }

        public static implicit operator TileValue(int value)
        {
            return new TileValue(value);
        }

        public static implicit operator TileValue(long value)
        {
            return new TileValue(value);
        }

        public static bool operator ==(TileValue left, TileValue right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(TileValue left, TileValue right)
        {
            return !left.Equals(right);
        }
    }

    [Serializable]
    public readonly struct TileState : IEquatable<TileState>
    {
        public TileState(long id, TileValue value, BoardPosition position)
        {
            if (id <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }

            Id = id;
            Value = value;
            Position = position;
        }

        public long Id { get; }
        public TileValue Value { get; }
        public BoardPosition Position { get; }

        public TileState At(BoardPosition position)
        {
            return new TileState(Id, Value, position);
        }

        public TileState WithValue(TileValue value)
        {
            return new TileState(Id, value, Position);
        }

        public bool Equals(TileState other)
        {
            return Id == other.Id && Value == other.Value && Position == other.Position;
        }

        public override bool Equals(object obj)
        {
            return obj is TileState && Equals((TileState)obj);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Id.GetHashCode();
                hash = (hash * 397) ^ Value.GetHashCode();
                hash = (hash * 397) ^ Position.GetHashCode();
                return hash;
            }
        }
    }

    [Serializable]
    public sealed class GameRules
    {
        public const int DefaultRows = 6;
        public const int DefaultColumns = 5;
        public const int MaximumUndoUses = 10;

        public GameRules(
            int rows = DefaultRows,
            int columns = DefaultColumns,
            GameDifficulty difficulty = GameDifficulty.Normal,
            MergeMode mergeMode = MergeMode.Adjacent,
            bool allowChainMerges = true)
        {
            if (rows <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rows));
            }

            if (columns <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(columns));
            }

            if (!Enum.IsDefined(typeof(GameDifficulty), difficulty))
            {
                throw new ArgumentOutOfRangeException(nameof(difficulty));
            }

            if (!Enum.IsDefined(typeof(MergeMode), mergeMode))
            {
                throw new ArgumentOutOfRangeException(nameof(mergeMode));
            }

            Rows = rows;
            Columns = columns;
            Difficulty = difficulty;
            MergeMode = mergeMode;
            AllowChainMerges = allowChainMerges;
        }

        public int Rows { get; }
        public int Columns { get; }
        public GameDifficulty Difficulty { get; }
        public MergeMode MergeMode { get; }
        public bool AllowChainMerges { get; }
    }
}
