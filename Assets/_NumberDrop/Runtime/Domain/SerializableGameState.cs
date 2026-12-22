using System;

namespace NumberDrop.Domain
{
    [Serializable]
    public sealed class SerializableTileState
    {
        public long Id;
        public string Value;
        public int Row;
        public int Column;
    }

    [Serializable]
    public sealed class SerializablePlayableState
    {
        public SerializableTileState[] Tiles;
        public string Score;
        public string CurrentValue;
        public string NextValue;
        public string RandomState;
        public string RandomIncrement;
        public long NextTileId;
        public bool GameOver;
    }

    [Serializable]
    public sealed class SerializableRecords
    {
        public string GlobalScore;
        public string WeeklyScore;
        public string WeekId;
        public string DailyScore;
        public string DayId;
        public string HighestTile;
        public long AcceptedTurns;
        public long MergeGroups;
    }

    [Serializable]
    public sealed class SerializableGameState
    {
        public const int CurrentVersion = 2;

        public int Version;
        public int Rows;
        public int Columns;
        public string Difficulty;
        public string MergeMode;
        public bool AllowChainMerges;
        public SerializablePlayableState Playable;
        public int UndoUsesRemaining;
        public SerializablePlayableState[] UndoHistory;
        public SerializableRecords Records;
    }
}
