using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using NumberDrop.Domain;

namespace NumberDrop.Application
{
    public sealed class GameSession
    {
        public const ulong DefaultStream = 0x9E3779B97F4A7C15UL;
        public const int MaximumUndoHistory = GameRules.MaximumUndoUses;
        public const int DefaultUndoUsesPerGame = GameRules.MaximumUndoUses;

        private readonly IWeekProvider _weekProvider;
        private readonly IDayProvider _dayProvider;
        private readonly TileGenerator _tileGenerator;
        private readonly GravityResolver _gravityResolver;
        private readonly ScoreCalculator _scoreCalculator;
        private readonly GameOverEvaluator _gameOverEvaluator;
        private SeededRandomSource _random;
        private readonly List<PlayableSnapshot> _undoHistory;

        private GameSession(
            GameRules rules,
            BoardState board,
            SeededRandomSource random,
            TileValue current,
            TileValue next,
            BigInteger score,
            long nextTileId,
            bool gameOver,
            PlayerRecords records,
            IWeekProvider weekProvider,
            IDayProvider dayProvider,
            IEnumerable<PlayableSnapshot> undoHistory,
            int undoUsesRemaining = DefaultUndoUsesPerGame)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            Board = board ?? throw new ArgumentNullException(nameof(board));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Records = records ?? throw new ArgumentNullException(nameof(records));
            _weekProvider = weekProvider ?? throw new ArgumentNullException(nameof(weekProvider));
            _dayProvider = dayProvider ?? new SystemDayProvider();
            _tileGenerator = new TileGenerator();
            _gravityResolver = new GravityResolver();
            _scoreCalculator = new ScoreCalculator();
            _gameOverEvaluator = new GameOverEvaluator();
            Current = current;
            Next = next;
            Score = score;
            NextTileId = nextTileId;
            IsGameOver = gameOver;
            UndoUsesRemaining = Math.Max(0, Math.Min(DefaultUndoUsesPerGame, undoUsesRemaining));
            _undoHistory = UndoUsesRemaining > 0
                ? CreateBoundedUndoHistory(undoHistory)
                : new List<PlayableSnapshot>(MaximumUndoHistory);
        }

        public GameRules Rules { get; }
        public BoardState Board { get; private set; }
        public TileValue Current { get; private set; }
        public TileValue Next { get; private set; }
        public BigInteger Score { get; private set; }
        public long NextTileId { get; private set; }
        public bool IsGameOver { get; private set; }
        public bool HasInProgressGame { get { return !IsGameOver && (Board.Count > 0 || Score > BigInteger.Zero); } }
        public int UndoUsesRemaining { get; private set; }
        public int UndoCount { get { return UndoUsesRemaining > 0 ? _undoHistory.Count : 0; } }
        public bool CanUndo { get { return UndoUsesRemaining > 0 && _undoHistory.Count > 0; } }
        public PlayerRecords Records { get; }

        public GeneratorState RandomState
        {
            get { return _random.CaptureState(); }
        }

        public static GameSession CreateNew(
            GameRules rules,
            ulong seed,
            ulong stream,
            IWeekProvider weekProvider,
            IDayProvider dayProvider = null)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (weekProvider == null)
            {
                throw new ArgumentNullException(nameof(weekProvider));
            }

            IDayProvider resolvedDayProvider = dayProvider ?? new SystemDayProvider();
            PlayerRecords records = new PlayerRecords(
                weekProvider.GetCurrentWeekId(),
                resolvedDayProvider.GetCurrentDayId());
            return CreateNewWithRecords(rules, seed, stream, records, weekProvider, resolvedDayProvider);
        }

        public static GameSession CreateNewWithRecords(
            GameRules rules,
            ulong seed,
            ulong stream,
            PlayerRecords preservedRecords,
            IWeekProvider weekProvider,
            IDayProvider dayProvider = null)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (weekProvider == null)
            {
                throw new ArgumentNullException(nameof(weekProvider));
            }

            IDayProvider resolvedDayProvider = dayProvider ?? new SystemDayProvider();
            PlayerRecords records = preservedRecords == null
                ? new PlayerRecords(weekProvider.GetCurrentWeekId(), resolvedDayProvider.GetCurrentDayId())
                : preservedRecords.Clone();
            records.EnsureCurrentWeek(weekProvider.GetCurrentWeekId());
            records.EnsureCurrentDay(resolvedDayProvider.GetCurrentDayId());

            SeededRandomSource random = new SeededRandomSource(seed, stream);
            TileGenerator generator = new TileGenerator();
            TileValue initialHighest = records.GetGeneratorHighest();
            TileValue current = generator.Generate(rules.Difficulty, initialHighest, random);
            TileValue next = generator.Generate(rules.Difficulty, initialHighest, random);

            return new GameSession(
                rules,
                new BoardState(rules.Rows, rules.Columns),
                random,
                current,
                next,
                BigInteger.Zero,
                1L,
                false,
                records,
                weekProvider,
                resolvedDayProvider,
                Array.Empty<PlayableSnapshot>());
        }

        /// <summary>
        /// Creates an isolated logical fork for counterfactual diagnostics.
        /// Mutating the returned session cannot alter this session, its random
        /// generator, records, board or undo history.
        /// </summary>
        public GameSession ForkForAnalysis()
        {
            return new GameSession(
                Rules,
                Board.Clone(),
                new SeededRandomSource(_random.CaptureState()),
                Current,
                Next,
                Score,
                NextTileId,
                IsGameOver,
                Records.Clone(),
                _weekProvider,
                _dayProvider,
                Array.Empty<PlayableSnapshot>(),
                UndoUsesRemaining);
        }

        internal static GameSession CreateCustom(
            GameRules rules,
            BoardState board,
            TileValue current,
            TileValue next,
            SeededRandomSource random,
            BigInteger score,
            long nextTileId,
            bool gameOver,
            PlayerRecords records,
            IWeekProvider weekProvider,
            IDayProvider dayProvider = null)
        {
            ValidatePlayable(board, score, nextTileId, rules);
            return new GameSession(
                rules,
                board.Clone(),
                random,
                current,
                next,
                score,
                nextTileId,
                gameOver,
                records,
                weekProvider,
                dayProvider,
                Array.Empty<PlayableSnapshot>());
        }

        public TurnResult Drop(int column)
        {
            DropRejection rejection = GetRejection(column);
            if (rejection != DropRejection.None)
            {
                return TurnResult.Reject(
                    rejection,
                    Board.CreateSnapshot(),
                    IsGameOver,
                    Current,
                    Next);
            }

            BoardSnapshot before = Board.CreateSnapshot();
            RememberUndoSnapshot();
            BoardPosition landing;
            bool isOverflowMerge;
            Board.TryGetDropTarget(column, Current, out landing, out isOverflowMerge);
            long droppedId = NextTileId++;
            TileState droppedTile = new TileState(droppedId, Current, landing);

            List<MergeWave> waves = new List<MergeWave>();
            BigInteger gained = BigInteger.Zero;
            long[] preferredIds;
            int waveIndex = 1;
            bool continueChain = true;

            if (isOverflowMerge)
            {
                TileState topTile;
                Board.TryGetTile(landing, out topTile);
                TileValue mergedValue = topTile.Value.MultiplyByPowerOfTwo(1);
                TileState survivorAfter = new TileState(topTile.Id, mergedValue, topTile.Position);
                Board.RemoveTile(topTile.Position);
                Board.PlaceTile(survivorAfter);

                TileMerge overflowMerge = new TileMerge(
                    1,
                    topTile,
                    survivorAfter,
                    new[] { droppedTile });
                BigInteger overflowScore = _scoreCalculator.Calculate(mergedValue, 1);
                TileMovement[] overflowGravity = _gravityResolver.Resolve(Board);
                MergeWave overflowWave = new MergeWave(
                    1,
                    new[] { overflowMerge },
                    overflowGravity,
                    new[] { survivorAfter.Id },
                    overflowScore);
                waves.Add(overflowWave);
                gained += overflowWave.Score;
                preferredIds = new[] { survivorAfter.Id };
                waveIndex = 2;
                continueChain = Rules.AllowChainMerges;
            }
            else
            {
                Board.PlaceTile(droppedTile);
                preferredIds = new[] { droppedId };
            }

            MergeResolver mergeResolver = new MergeResolver(Rules, _gravityResolver, _scoreCalculator);
            while (continueChain)
            {
                MergeWave wave = mergeResolver.ResolveWave(Board, waveIndex, preferredIds);
                if (wave == null)
                {
                    break;
                }

                waves.Add(wave);
                gained += wave.Score;
                preferredIds = wave.GetSurvivorIds();
                waveIndex++;
                if (!Rules.AllowChainMerges)
                {
                    break;
                }
            }

            Score += gained;
            BigInteger boardHighest = GetBoardHighest();
            int mergeGroups = CountMergeGroups(waves);
            Records.ObserveAcceptedTurn(
                Score,
                boardHighest,
                mergeGroups,
                _weekProvider.GetCurrentWeekId(),
                _dayProvider.GetCurrentDayId());

            Current = Next;
            Next = _tileGenerator.Generate(Rules.Difficulty, Records.GetGeneratorHighest(), _random);
            IsGameOver = _gameOverEvaluator.IsGameOver(Board, Current);

            return TurnResult.Accept(
                before,
                Board.CreateSnapshot(),
                new TileSpawn(droppedTile.Id, droppedTile.Value, droppedTile.Position),
                waves.ToArray(),
                gained,
                IsGameOver,
                Current,
                Next);
        }

        public bool Undo()
        {
            if (!CanUndo)
            {
                return false;
            }

            int top = _undoHistory.Count - 1;
            PlayableSnapshot snapshot = _undoHistory[top];
            _undoHistory.RemoveAt(top);
            UndoUsesRemaining = Math.Max(0, UndoUsesRemaining - 1);
            if (UndoUsesRemaining == 0)
            {
                _undoHistory.Clear();
            }
            RestorePlayable(snapshot);
            Records.EnsureCurrentWeek(_weekProvider.GetCurrentWeekId());
            Records.EnsureCurrentDay(_dayProvider.GetCurrentDayId());
            return true;
        }

        public void Restart()
        {
            Records.EnsureCurrentWeek(_weekProvider.GetCurrentWeekId());
            Records.EnsureCurrentDay(_dayProvider.GetCurrentDayId());
            Board = new BoardState(Rules.Rows, Rules.Columns);
            Score = BigInteger.Zero;
            NextTileId = 1L;
            IsGameOver = false;
            UndoUsesRemaining = DefaultUndoUsesPerGame;
            _undoHistory.Clear();
            Current = _tileGenerator.Generate(Rules.Difficulty, Records.GetGeneratorHighest(), _random);
            Next = _tileGenerator.Generate(Rules.Difficulty, Records.GetGeneratorHighest(), _random);
        }

        internal SerializableGameState CaptureSerializableState()
        {
            Records.EnsureCurrentWeek(_weekProvider.GetCurrentWeekId());
            Records.EnsureCurrentDay(_dayProvider.GetCurrentDayId());
            return new SerializableGameState
            {
                Version = SerializableGameState.CurrentVersion,
                Rows = Rules.Rows,
                Columns = Rules.Columns,
                Difficulty = Rules.Difficulty.ToString(),
                MergeMode = Rules.MergeMode.ToString(),
                AllowChainMerges = Rules.AllowChainMerges,
                Playable = ToSerializablePlayable(CapturePlayable()),
                UndoUsesRemaining = UndoUsesRemaining,
                UndoHistory = UndoUsesRemaining > 0
                    ? ToSerializableHistory(_undoHistory)
                    : Array.Empty<SerializablePlayableState>(),
                Records = new SerializableRecords
                {
                    GlobalScore = ToInvariant(Records.GlobalScore),
                    WeeklyScore = ToInvariant(Records.WeeklyScore),
                    WeekId = Records.WeekId,
                    DailyScore = ToInvariant(Records.DailyScore),
                    DayId = Records.DayId,
                    HighestTile = ToInvariant(Records.HighestTile),
                    AcceptedTurns = Records.AcceptedTurns,
                    MergeGroups = Records.MergeGroups
                }
            };
        }

        internal static GameSession RestoreSerializableState(
            SerializableGameState state,
            IWeekProvider weekProvider,
            IDayProvider dayProvider = null)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (weekProvider == null)
            {
                throw new ArgumentNullException(nameof(weekProvider));
            }

            IDayProvider resolvedDayProvider = dayProvider ?? new SystemDayProvider();

            if (state.Version != SerializableGameState.CurrentVersion)
            {
                throw new InvalidOperationException("Unsupported save version.");
            }

            if (state.Rows != GameRules.DefaultRows || state.Columns != GameRules.DefaultColumns)
            {
                throw new InvalidOperationException("Saved board dimensions are not valid for this rules version.");
            }

            GameDifficulty difficulty;
            MergeMode mergeMode;
            if (!Enum.TryParse(state.Difficulty, false, out difficulty) ||
                !Enum.IsDefined(typeof(GameDifficulty), difficulty))
            {
                throw new InvalidOperationException("Invalid saved difficulty.");
            }

            if (!Enum.TryParse(state.MergeMode, false, out mergeMode) ||
                !Enum.IsDefined(typeof(MergeMode), mergeMode))
            {
                throw new InvalidOperationException("Invalid saved merge mode.");
            }

            GameRules rules = new GameRules(
                state.Rows,
                state.Columns,
                difficulty,
                mergeMode,
                state.AllowChainMerges);
            PlayableSnapshot playable = FromSerializablePlayable(state.Playable, rules);

            if (state.Records == null)
            {
                throw new InvalidOperationException("Saved records are missing.");
            }

            BigInteger dailyScore = string.IsNullOrWhiteSpace(state.Records.DailyScore)
                ? BigInteger.Zero
                : ParseNonNegative(state.Records.DailyScore, "daily score");
            string dayId = string.IsNullOrWhiteSpace(state.Records.DayId)
                ? resolvedDayProvider.GetCurrentDayId()
                : state.Records.DayId;

            PlayerRecords records = new PlayerRecords(
                ParseNonNegative(state.Records.GlobalScore, "global score"),
                ParseNonNegative(state.Records.WeeklyScore, "weekly score"),
                state.Records.WeekId,
                dailyScore,
                dayId,
                ParseNonNegative(state.Records.HighestTile, "highest tile"),
                state.Records.AcceptedTurns,
                state.Records.MergeGroups);
            if (records.WeeklyScore > records.GlobalScore ||
                records.DailyScore > records.GlobalScore ||
                (records.HighestTile > BigInteger.Zero && !IsPowerOfTwo(records.HighestTile)))
            {
                throw new InvalidOperationException("Saved historical records are inconsistent.");
            }

            records.EnsureCurrentWeek(weekProvider.GetCurrentWeekId());
            records.EnsureCurrentDay(resolvedDayProvider.GetCurrentDayId());

            if (state.UndoHistory == null)
                throw new InvalidOperationException("Saved undo history is missing.");
            if (state.UndoUsesRemaining < 0 || state.UndoUsesRemaining > DefaultUndoUsesPerGame)
                throw new InvalidOperationException("Saved undo counter is invalid.");
            if (state.UndoUsesRemaining == 0 && state.UndoHistory.Length > 0)
                throw new InvalidOperationException("Saved undo history is inconsistent with remaining undo uses.");
            int undoStart = Math.Max(
                0,
                state.UndoHistory.Length - MaximumUndoHistory);
            List<PlayableSnapshot> undoHistory = new List<PlayableSnapshot>(
                state.UndoHistory.Length - undoStart);
            for (int i = undoStart; i < state.UndoHistory.Length; i++)
                undoHistory.Add(FromSerializablePlayable(state.UndoHistory[i], rules));

            return new GameSession(
                rules,
                playable.Board,
                new SeededRandomSource(playable.RandomState),
                playable.Current,
                playable.Next,
                playable.Score,
                playable.NextTileId,
                playable.GameOver,
                records,
                weekProvider,
                resolvedDayProvider,
                undoHistory,
                state.UndoUsesRemaining);
        }

        private DropRejection GetRejection(int column)
        {
            if (IsGameOver)
            {
                return DropRejection.GameOver;
            }

            if (column < 0 || column >= Board.Columns)
            {
                return DropRejection.InvalidColumn;
            }

            BoardPosition ignored;
            bool isOverflow;
            return Board.TryGetDropTarget(column, Current, out ignored, out isOverflow)
                ? DropRejection.None
                : DropRejection.ColumnFull;
        }

        private BigInteger GetBoardHighest()
        {
            TileState[] tiles = Board.GetTilesRowMajor();
            BigInteger highest = BigInteger.Zero;
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i].Value.Number > highest)
                {
                    highest = tiles[i].Value.Number;
                }
            }

            return highest;
        }

        private static int CountMergeGroups(List<MergeWave> waves)
        {
            int total = 0;
            for (int i = 0; i < waves.Count; i++)
            {
                total += waves[i].MergeCount;
            }

            return total;
        }

        private PlayableSnapshot CapturePlayable()
        {
            return new PlayableSnapshot(
                Board.Clone(),
                Score,
                Current,
                Next,
                _random.CaptureState(),
                NextTileId,
                IsGameOver);
        }

        private void RememberUndoSnapshot()
        {
            if (UndoUsesRemaining <= 0)
            {
                _undoHistory.Clear();
                return;
            }

            PlayableSnapshot snapshot = CapturePlayable();
            if (_undoHistory.Count >= MaximumUndoHistory)
                _undoHistory.RemoveAt(0);
            _undoHistory.Add(snapshot);
        }

        private static List<PlayableSnapshot> CreateBoundedUndoHistory(
            IEnumerable<PlayableSnapshot> history)
        {
            List<PlayableSnapshot> result =
                new List<PlayableSnapshot>(MaximumUndoHistory);
            if (history == null) return result;

            foreach (PlayableSnapshot snapshot in history)
            {
                if (result.Count >= MaximumUndoHistory)
                    result.RemoveAt(0);
                result.Add(snapshot);
            }

            return result;
        }

        private void RestorePlayable(PlayableSnapshot snapshot)
        {
            Board = snapshot.Board.Clone();
            Score = snapshot.Score;
            Current = snapshot.Current;
            Next = snapshot.Next;
            _random.RestoreState(snapshot.RandomState);
            NextTileId = snapshot.NextTileId;
            IsGameOver = snapshot.GameOver;
        }

        private static SerializablePlayableState ToSerializablePlayable(PlayableSnapshot snapshot)
        {
            TileState[] tiles = snapshot.Board.GetTilesRowMajor();
            SerializableTileState[] serializedTiles = new SerializableTileState[tiles.Length];
            for (int i = 0; i < tiles.Length; i++)
            {
                serializedTiles[i] = new SerializableTileState
                {
                    Id = tiles[i].Id,
                    Value = tiles[i].Value.ToString(),
                    Row = tiles[i].Position.Row,
                    Column = tiles[i].Position.Column
                };
            }

            return new SerializablePlayableState
            {
                Tiles = serializedTiles,
                Score = ToInvariant(snapshot.Score),
                CurrentValue = snapshot.Current.ToString(),
                NextValue = snapshot.Next.ToString(),
                RandomState = snapshot.RandomState.State.ToString(CultureInfo.InvariantCulture),
                RandomIncrement = snapshot.RandomState.Increment.ToString(CultureInfo.InvariantCulture),
                NextTileId = snapshot.NextTileId,
                GameOver = snapshot.GameOver
            };
        }

        private static SerializablePlayableState[] ToSerializableHistory(
            IList<PlayableSnapshot> history)
        {
            int count = Math.Min(history.Count, MaximumUndoHistory);
            int start = history.Count - count;
            SerializablePlayableState[] result =
                new SerializablePlayableState[count];
            for (int i = 0; i < count; i++)
                result[i] = ToSerializablePlayable(history[start + i]);
            return result;
        }

        private static PlayableSnapshot FromSerializablePlayable(
            SerializablePlayableState state,
            GameRules rules)
        {
            if (state == null || state.Tiles == null)
            {
                throw new InvalidOperationException("Saved playable state is incomplete.");
            }

            BoardState board = new BoardState(rules.Rows, rules.Columns);
            long maximumId = 0L;
            for (int i = 0; i < state.Tiles.Length; i++)
            {
                SerializableTileState tile = state.Tiles[i];
                if (tile == null)
                {
                    throw new InvalidOperationException("Saved tile is missing.");
                }

                TileValue restoredValue = TileValue.Parse(tile.Value);
                if (!IsPowerOfTwo(restoredValue.Number))
                {
                    throw new InvalidOperationException("Saved tile values must be powers of two.");
                }

                TileState restored = new TileState(
                    tile.Id,
                    restoredValue,
                    new BoardPosition(tile.Row, tile.Column));
                board.PlaceTile(restored);
                if (tile.Id > maximumId)
                {
                    maximumId = tile.Id;
                }
            }

            BigInteger score = ParseNonNegative(state.Score, "score");
            ulong randomState;
            ulong randomIncrement;
            if (!ulong.TryParse(state.RandomState, NumberStyles.Integer, CultureInfo.InvariantCulture, out randomState) ||
                !ulong.TryParse(state.RandomIncrement, NumberStyles.Integer, CultureInfo.InvariantCulture, out randomIncrement))
            {
                throw new InvalidOperationException("Saved RNG state is invalid.");
            }

            if (state.NextTileId <= maximumId)
            {
                throw new InvalidOperationException("Next tile ID must exceed every board tile ID.");
            }

            GeneratorState generatorState = new GeneratorState(randomState, randomIncrement);
            TileValue current = TileValue.Parse(state.CurrentValue);
            TileValue next = TileValue.Parse(state.NextValue);
            if (!IsPowerOfTwo(current.Number) || !IsPowerOfTwo(next.Number))
            {
                throw new InvalidOperationException("Saved queue values must be powers of two.");
            }

            ValidateStableBoard(board, state.GameOver, current);
            ValidatePlayable(board, score, state.NextTileId, rules);
            return new PlayableSnapshot(
                board,
                score,
                current,
                next,
                generatorState,
                state.NextTileId,
                state.GameOver);
        }

        private static void ValidatePlayable(
            BoardState board,
            BigInteger score,
            long nextTileId,
            GameRules rules)
        {
            if (board == null || rules == null)
            {
                throw new ArgumentNullException(board == null ? nameof(board) : nameof(rules));
            }

            if (board.Rows != rules.Rows || board.Columns != rules.Columns)
            {
                throw new InvalidOperationException("Board dimensions do not match the rules.");
            }

            if (score < BigInteger.Zero || nextTileId <= 0)
            {
                throw new InvalidOperationException("Playable state contains invalid counters.");
            }
        }

        private static BigInteger ParseNonNegative(string value, string fieldName)
        {
            BigInteger parsed;
            if (!BigInteger.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) ||
                parsed < BigInteger.Zero)
            {
                throw new InvalidOperationException("Invalid saved " + fieldName + ".");
            }

            return parsed;
        }

        private static void ValidateStableBoard(BoardState board, bool gameOver, TileValue current)
        {
            for (int column = 0; column < board.Columns; column++)
            {
                bool foundEmpty = false;
                for (int row = board.Rows - 1; row >= 0; row--)
                {
                    TileState ignored;
                    bool occupied = board.TryGetTile(new BoardPosition(row, column), out ignored);
                    if (!occupied)
                    {
                        foundEmpty = true;
                    }
                    else if (foundEmpty)
                    {
                        throw new InvalidOperationException("Saved board is not gravity-stable.");
                    }
                }
            }

            bool expectedGameOver = new GameOverEvaluator().IsGameOver(board, current);
            if (gameOver != expectedGameOver)
            {
                throw new InvalidOperationException("Saved game-over flag is inconsistent with the board.");
            }
        }

        private static bool IsPowerOfTwo(BigInteger value)
        {
            return value >= new BigInteger(2) &&
                   (value & (value - BigInteger.One)) == BigInteger.Zero;
        }

        private static string ToInvariant(BigInteger value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private sealed class PlayableSnapshot
        {
            public PlayableSnapshot(
                BoardState board,
                BigInteger score,
                TileValue current,
                TileValue next,
                GeneratorState randomState,
                long nextTileId,
                bool gameOver)
            {
                Board = board;
                Score = score;
                Current = current;
                Next = next;
                RandomState = randomState;
                NextTileId = nextTileId;
                GameOver = gameOver;
            }

            public BoardState Board { get; }
            public BigInteger Score { get; }
            public TileValue Current { get; }
            public TileValue Next { get; }
            public GeneratorState RandomState { get; }
            public long NextTileId { get; }
            public bool GameOver { get; }
        }
    }
}
