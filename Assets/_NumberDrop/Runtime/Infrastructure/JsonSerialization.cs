using System;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Infrastructure
{
    public interface IJsonSerializer
    {
        string Serialize<T>(T value, bool prettyPrint = false);
        T Deserialize<T>(string json) where T : class;
    }

    public sealed class UnityJsonSerializer : IJsonSerializer
    {
        public string Serialize<T>(T value, bool prettyPrint = false)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            return JsonUtility.ToJson(value, prettyPrint);
        }

        public T Deserialize<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }

    public static class ChecksumUtility
    {
        public static string ComputeSha256(string content)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            using (SHA256 algorithm = SHA256.Create())
            {
                byte[] hash = algorithm.ComputeHash(bytes);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                }

                return builder.ToString();
            }
        }
    }

    [Serializable]
    public sealed class SaveFileEnvelope
    {
        public const int CurrentFormatVersion = 2;

        public int FormatVersion;
        public string WrittenAtUtc;
        public SerializableGameState GameState;
        public string Checksum;

        public static SaveFileEnvelope Create(
            SerializableGameState state,
            DateTime writtenAtUtc,
            IJsonSerializer serializer)
        {
            SaveFileEnvelope envelope = new SaveFileEnvelope
            {
                FormatVersion = CurrentFormatVersion,
                WrittenAtUtc = writtenAtUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture),
                GameState = state
            };
            envelope.Checksum = envelope.CalculateChecksum(serializer);
            return envelope;
        }

        public string CalculateChecksum(IJsonSerializer serializer)
        {
            string stateJson = GameState == null ? string.Empty : serializer.Serialize(GameState, false);
            string canonical = FormatVersion.ToString(CultureInfo.InvariantCulture) + "|" +
                               (WrittenAtUtc ?? string.Empty) + "|" + stateJson;
            return ChecksumUtility.ComputeSha256(canonical);
        }
    }

    public static class SerializableStateValidator
    {
        public static bool TryValidate(SerializableGameState state, out string error)
        {
            if (state == null) return Fail("Game state is missing.", out error);
            if (state.Version != SerializableGameState.CurrentVersion)
                return Fail("Unsupported game-state version.", out error);
            if (state.Rows != GameRules.DefaultRows || state.Columns != GameRules.DefaultColumns)
                return Fail("Board dimensions must be 5 × 6.", out error);
            if (!EnumName<GameDifficulty>(state.Difficulty) || !EnumName<MergeMode>(state.MergeMode))
                return Fail("Difficulty or merge mode is invalid.", out error);
            if (!TryValidatePlayable(state.Playable, state.Rows, state.Columns, out error)) return false;
            if (state.UndoHistory == null)
                return Fail("Undo history is missing.", out error);
            if (state.UndoUsesRemaining < 0 || state.UndoUsesRemaining > GameRules.MaximumUndoUses)
                return Fail("Undo counter is invalid.", out error);
            if (state.UndoUsesRemaining == 0 && state.UndoHistory.Length > 0)
                return Fail("Undo history cannot exist when no undo uses remain.", out error);
            for (int i = 0; i < state.UndoHistory.Length; i++)
            {
                if (!TryValidatePlayable(state.UndoHistory[i], state.Rows, state.Columns, out error))
                {
                    error = "Undo history entry " +
                        i.ToString(CultureInfo.InvariantCulture) + " is invalid: " + error;
                    return false;
                }
            }

            if (state.Records == null) return Fail("Records are missing.", out error);
            BigInteger global;
            BigInteger weekly;
            BigInteger highest;
            if (!TryNonNegative(state.Records.GlobalScore, out global) ||
                !TryNonNegative(state.Records.WeeklyScore, out weekly) ||
                !TryNonNegative(state.Records.HighestTile, out highest))
                return Fail("Record values must be invariant non-negative integers.", out error);
            if (weekly > global) return Fail("Weekly record cannot exceed global record.", out error);
            if (!string.IsNullOrWhiteSpace(state.Records.DailyScore))
            {
                BigInteger daily;
                if (!TryNonNegative(state.Records.DailyScore, out daily))
                    return Fail("Daily record must be an invariant non-negative integer.", out error);
                if (daily > global) return Fail("Daily record cannot exceed global record.", out error);
            }
            if (highest > BigInteger.Zero && !IsPowerOfTwo(highest))
                return Fail("Highest tile must be zero or a power of two.", out error);
            if (string.IsNullOrWhiteSpace(state.Records.WeekId))
                return Fail("ISO week ID is missing.", out error);
            if (state.Records.AcceptedTurns < 0 || state.Records.MergeGroups < 0)
                return Fail("Historical counters cannot be negative.", out error);

            error = null;
            return true;
        }

        private static bool TryValidatePlayable(
            SerializablePlayableState playable,
            int rows,
            int columns,
            out string error)
        {
            if (playable == null || playable.Tiles == null)
                return Fail("Playable state is incomplete.", out error);
            BigInteger score;
            BigInteger current;
            BigInteger next;
            if (!TryNonNegative(playable.Score, out score) ||
                !TryPositive(playable.CurrentValue, out current) ||
                !TryPositive(playable.NextValue, out next))
                return Fail("Score or queue values are invalid decimal strings.", out error);
            if (!IsPowerOfTwo(current) || !IsPowerOfTwo(next))
                return Fail("Queue values must be powers of two.", out error);

            ulong randomState;
            ulong randomIncrement;
            if (!ulong.TryParse(playable.RandomState, NumberStyles.Integer, CultureInfo.InvariantCulture, out randomState) ||
                !ulong.TryParse(playable.RandomIncrement, NumberStyles.Integer, CultureInfo.InvariantCulture, out randomIncrement) ||
                (randomIncrement & 1UL) == 0UL)
                return Fail("PCG32 state is invalid.", out error);

            bool[,] occupied = new bool[rows, columns];
            bool hasOverflowMove = false;
            long highestId = 0;
            System.Collections.Generic.HashSet<long> ids = new System.Collections.Generic.HashSet<long>();
            for (int i = 0; i < playable.Tiles.Length; i++)
            {
                SerializableTileState tile = playable.Tiles[i];
                BigInteger value;
                if (tile == null || tile.Id <= 0 || !TryPositive(tile.Value, out value) || !IsPowerOfTwo(value))
                    return Fail("A saved tile is invalid.", out error);
                if (tile.Row < 0 || tile.Row >= rows || tile.Column < 0 || tile.Column >= columns)
                    return Fail("A saved tile is outside the board.", out error);
                if (occupied[tile.Row, tile.Column] || !ids.Add(tile.Id))
                    return Fail("Saved tile positions and IDs must be unique.", out error);
                occupied[tile.Row, tile.Column] = true;
                if (tile.Row == 0 && value == current) hasOverflowMove = true;
                if (tile.Id > highestId) highestId = tile.Id;
            }

            if (playable.NextTileId <= highestId || playable.NextTileId <= 0)
                return Fail("Next tile ID is not monotonic.", out error);
            for (int column = 0; column < columns; column++)
            {
                bool emptyBelow = false;
                for (int row = rows - 1; row >= 0; row--)
                {
                    if (!occupied[row, column]) emptyBelow = true;
                    else if (emptyBelow) return Fail("Saved board is not gravity-stable.", out error);
                }
            }

            bool full = playable.Tiles.Length == rows * columns;
            bool expectedGameOver = full && !hasOverflowMove;
            if (playable.GameOver != expectedGameOver)
                return Fail("Game-over flag does not match board state.", out error);
            error = null;
            return true;
        }

        private static bool EnumName<T>(string value) where T : struct
        {
            T parsed;
            return Enum.TryParse(value, false, out parsed) && Enum.IsDefined(typeof(T), parsed);
        }

        private static bool TryNonNegative(string text, out BigInteger value)
        {
            return BigInteger.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) &&
                   value >= BigInteger.Zero;
        }

        private static bool TryPositive(string text, out BigInteger value)
        {
            return BigInteger.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value) &&
                   value > BigInteger.Zero;
        }

        private static bool IsPowerOfTwo(BigInteger value)
        {
            return value >= new BigInteger(2) && (value & (value - BigInteger.One)) == BigInteger.Zero;
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}
