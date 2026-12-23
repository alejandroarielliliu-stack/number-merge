using System;
using System.Globalization;
using System.Numerics;
using NUnit.Framework;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.Tests.EditMode
{
    public sealed class NumberDropModelTests
    {
        private const string Week = "2026-W30";

        [Test]
        public void Board_DefaultDimensionsAreFiveBySix()
        {
            BoardState board = new BoardState();

            Assert.That(board.Columns, Is.EqualTo(5));
            Assert.That(board.Rows, Is.EqualTo(6));
            Assert.That(GameSession.MaximumUndoHistory, Is.EqualTo(10));
            Assert.That(GameSession.DefaultUndoUsesPerGame, Is.EqualTo(10));
        }

        [Test]
        public void DropLanding_EmptyColumn_UsesBottomRow()
        {
            BoardState board = new BoardState();
            BoardPosition landing;

            Assert.That(board.TryGetLandingPosition(2, out landing), Is.True);
            Assert.That(landing, Is.EqualTo(new BoardPosition(5, 2)));
        }

        [Test]
        public void DropLanding_StackedColumn_UsesCellAboveStack()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 2, 5, 2));
            board.PlaceTile(Tile(2, 4, 4, 2));
            BoardPosition landing;

            Assert.That(board.TryGetLandingPosition(2, out landing), Is.True);
            Assert.That(landing, Is.EqualTo(new BoardPosition(3, 2)));
        }

        [Test]
        public void Drop_FullColumn_NonMatchingTop_IsRejectedWithoutMutation()
        {
            BoardState board = new BoardState();
            for (int row = 0; row < board.Rows; row++)
            {
                board.PlaceTile(Tile(row + 1, row % 2 == 0 ? 2 : 4, row, 0));
            }

            GameSession session = CustomSession(board, 8, 16, 9L);
            string boardBefore = Signature(session.Board);
            GeneratorState randomBefore = session.RandomState;
            TileValue currentBefore = session.Current;
            TileValue nextBefore = session.Next;

            TurnResult result = new DropTileCommand().Execute(session, 0);

            Assert.That(result.Accepted, Is.False);
            Assert.That(result.Rejection, Is.EqualTo(DropRejection.ColumnFull));
            Assert.That(Signature(session.Board), Is.EqualTo(boardBefore));
            Assert.That(session.RandomState, Is.EqualTo(randomBefore));
            Assert.That(session.Current, Is.EqualTo(currentBefore));
            Assert.That(session.Next, Is.EqualTo(nextBefore));
            Assert.That(session.CanUndo, Is.False);
        }

        [Test]
        public void OverflowMerge_FullColumnMatchingTopTile_MergesAndScores()
        {
            BoardState board = new BoardState();
            int[] values = { 2, 8, 2, 8, 2, 8 };
            for (int row = 0; row < board.Rows; row++)
            {
                board.PlaceTile(Tile(row + 1, values[row], row, 0));
            }

            GameSession session = CustomSession(board, 2, 16, 10L);
            TurnResult result = session.Drop(0);

            Assert.That(result.Accepted, Is.True);
            Assert.That(result.Spawn.HasValue, Is.True);
            Assert.That(result.Spawn.Value.Position, Is.EqualTo(new BoardPosition(0, 0)));
            Assert.That(result.WaveCount, Is.EqualTo(1));
            Assert.That(result.ScoreGained, Is.EqualTo(new BigInteger(4)));
            Assert.That(session.Board.Count, Is.EqualTo(6));
            AssertTile(session.Board, 0, 0, 1L, 4);
            Assert.That(session.Current, Is.EqualTo(new TileValue(16)));
            Assert.That(session.CanUndo, Is.True);
        }

        [Test]
        public void OverflowMerge_FullColumnMatchingTopTile_TriggersCascadeAndGravity()
        {
            BoardState board = new BoardState();
            int[] values = { 2, 4, 8, 16, 32, 64 };
            for (int row = 0; row < board.Rows; row++)
            {
                board.PlaceTile(Tile(row + 1, values[row], row, 0));
            }

            GameSession session = CustomSession(board, 2, 4, 10L);
            TurnResult result = session.Drop(0);

            Assert.That(result.Accepted, Is.True);
            Assert.That(result.WaveCount, Is.EqualTo(6));
            Assert.That(result.ScoreGained, Is.EqualTo(new BigInteger(510)));
            Assert.That(session.Board.Count, Is.EqualTo(1));
            AssertTile(session.Board, 5, 0, 1L, 128);
            Assert.That(session.IsGameOver, Is.False);
        }

        [Test]
        public void Merge_HorizontalPair_ProducesDoubleValue()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 2, 5, 0));
            board.PlaceTile(Tile(2, 2, 5, 1));

            MergeWave wave = Resolver().ResolveWave(board, 1, new[] { 2L });

            Assert.That(wave, Is.Not.Null);
            Assert.That(wave.MergeCount, Is.EqualTo(1));
            Assert.That(board.Count, Is.EqualTo(1));
            AssertTile(board, 5, 1, 2L, 4);
        }

        [Test]
        public void Merge_VerticalOnly_MergesVerticalButNotHorizontal()
        {
            GameRules verticalRules = new GameRules(
                mergeMode: MergeMode.VerticalOnly);
            BoardState vertical = new BoardState();
            vertical.PlaceTile(Tile(1, 4, 4, 2));
            vertical.PlaceTile(Tile(2, 4, 5, 2));
            MergeWave verticalWave = Resolver(verticalRules).ResolveWave(vertical, 1, new[] { 2L });

            BoardState horizontal = new BoardState();
            horizontal.PlaceTile(Tile(1, 4, 5, 1));
            horizontal.PlaceTile(Tile(2, 4, 5, 2));
            MergeWave horizontalWave = Resolver(verticalRules).ResolveWave(horizontal, 1, new[] { 2L });

            Assert.That(verticalWave, Is.Not.Null);
            Assert.That(vertical.Count, Is.EqualTo(1));
            Assert.That(horizontalWave, Is.Null);
            Assert.That(horizontal.Count, Is.EqualTo(2));
        }

        [Test]
        public void Merge_DiagonalTiles_DoNotConnect()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 8, 4, 1));
            board.PlaceTile(Tile(2, 8, 5, 2));

            MergeWave wave = Resolver().ResolveWave(board, 1, new[] { 2L });

            Assert.That(wave, Is.Null);
            Assert.That(board.Count, Is.EqualTo(2));
        }

        [Test]
        public void Merge_ComponentOfThree_ConsumesWholeComponent()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 2, 5, 0));
            board.PlaceTile(Tile(2, 2, 5, 1));
            board.PlaceTile(Tile(3, 2, 5, 2));

            MergeWave wave = Resolver().ResolveWave(board, 1, new[] { 2L });

            Assert.That(wave.GetMerges()[0].ComponentSize, Is.EqualTo(3));
            Assert.That(board.Count, Is.EqualTo(1));
            AssertTile(board, 5, 1, 2L, 8);
        }

        [Test]
        public void Merge_LShape_UsesOrthogonalConnectivity()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 2, 4, 0));
            board.PlaceTile(Tile(2, 2, 5, 0));
            board.PlaceTile(Tile(3, 2, 5, 1));

            MergeWave wave = Resolver().ResolveWave(board, 1, new[] { 3L });

            Assert.That(wave.GetMerges()[0].ComponentSize, Is.EqualTo(3));
            AssertTile(board, 5, 1, 3L, 8);
        }

        [Test]
        public void Merge_IndependentComponents_ResolveInSameWave()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 2, 5, 0));
            board.PlaceTile(Tile(2, 2, 5, 1));
            board.PlaceTile(Tile(3, 4, 5, 3));
            board.PlaceTile(Tile(4, 4, 5, 4));

            MergeWave wave = Resolver().ResolveWave(board, 1, new long[0]);

            Assert.That(wave.MergeCount, Is.EqualTo(2));
            Assert.That(wave.Score, Is.EqualTo(new BigInteger(12)));
            Assert.That(board.Count, Is.EqualTo(2));
        }

        [Test]
        public void Merge_AppliesGravityAfterWholeWave()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 4, 1, 0));
            board.PlaceTile(Tile(2, 2, 2, 0));
            board.PlaceTile(Tile(3, 2, 3, 0));

            MergeWave wave = Resolver().ResolveWave(board, 1, new long[0]);
            TileMovement[] movements = wave.GetGravityMovements();

            Assert.That(movements.Length, Is.EqualTo(2));
            Assert.That(movements[0].TileId, Is.EqualTo(3L));
            Assert.That(movements[0].To, Is.EqualTo(new BoardPosition(5, 0)));
            Assert.That(movements[1].TileId, Is.EqualTo(1L));
            Assert.That(movements[1].To, Is.EqualTo(new BoardPosition(4, 0)));
        }

        [Test]
        public void Drop_Cascade_ResolvesMultipleWaves()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 16, 5, 0));
            board.PlaceTile(Tile(2, 8, 5, 1));
            board.PlaceTile(Tile(3, 16, 5, 2));
            GameSession session = CustomSession(board, 8, 2, 4L);

            TurnResult result = session.Drop(1);

            Assert.That(result.WaveCount, Is.EqualTo(2));
            Assert.That(result.ScoreGained, Is.EqualTo(new BigInteger(96)));
            Assert.That(session.Board.Count, Is.EqualTo(1));
            Assert.That(session.Board.GetTilesRowMajor()[0].Value.Number, Is.EqualTo(new BigInteger(64)));
        }

        [Test]
        public void Merge_ResultOrder_PrefersPreviousSurvivorsThenRowMajor()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 2, 5, 0));
            board.PlaceTile(Tile(2, 2, 5, 1));
            board.PlaceTile(Tile(3, 4, 5, 3));
            board.PlaceTile(Tile(4, 4, 5, 4));

            MergeWave wave = Resolver().ResolveWave(board, 2, new[] { 4L });
            TileMerge[] merges = wave.GetMerges();

            Assert.That(merges[0].SurvivorAfter.Id, Is.EqualTo(4L));
            Assert.That(merges[1].SurvivorAfter.Position.Column, Is.EqualTo(0));
            Assert.That(wave.GetSurvivorIds(), Is.EqualTo(new[] { 4L, 1L }));
        }

        [Test]
        public void Score_UsesExactOneBasedWaveFormula()
        {
            ScoreCalculator calculator = new ScoreCalculator();
            TileValue veryLarge = new TileValue(BigInteger.One << 160);

            Assert.That(calculator.Calculate(16, 1), Is.EqualTo(new BigInteger(16)));
            Assert.That(calculator.Calculate(64, 2), Is.EqualTo(new BigInteger(80)));
            Assert.That(
                calculator.Calculate(veryLarge, 7),
                Is.EqualTo((veryLarge.Number * 10) / 4));
        }

        [Test]
        public void GameOver_IsEvaluatedOnlyAfterMergeStabilization()
        {
            BoardState board = new BoardState();
            long id = 1L;
            for (int row = 0; row < board.Rows; row++)
            {
                for (int column = 0; column < board.Columns; column++)
                {
                    if (row == 0 && column == 0)
                    {
                        continue;
                    }

                    int value = (row + column) % 2 == 0 ? 2 : 4;
                    board.PlaceTile(Tile(id++, value, row, column));
                }
            }

            GameSession session = CustomSession(board, 4, 2, id);
            TurnResult result = session.Drop(0);

            Assert.That(result.Accepted, Is.True);
            Assert.That(result.WaveCount, Is.GreaterThan(0));
            Assert.That(result.GameOver, Is.False);
            Assert.That(session.Board.IsFull, Is.False);
        }

        [Test]
        public void GameOver_FullBoardWithMatchingTopRowTile_IsNotGameOverAndAllowsOverflowMerge()
        {
            BoardState board = new BoardState();
            long id = 1L;
            for (int row = 0; row < board.Rows; row++)
            {
                for (int column = 0; column < board.Columns; column++)
                {
                    if (row == 0 && column == 0) continue;
                    int value = (row + column) % 2 == 0 ? 2 : 4;
                    board.PlaceTile(Tile(id++, value, row, column));
                }
            }

            // Drop 16 into (0,0) -> board fills completely without merging, and next tile is 4 which matches (0,1).
            GameSession session = CustomSession(board, 16, 4, id);
            TurnResult fillResult = session.Drop(0);

            Assert.That(fillResult.Accepted, Is.True);
            Assert.That(session.Board.IsFull, Is.True);
            Assert.That(fillResult.GameOver, Is.False);
            Assert.That(session.IsGameOver, Is.False);

            TurnResult overflowResult = session.Drop(1);
            Assert.That(overflowResult.Accepted, Is.True);
            Assert.That(overflowResult.WaveCount, Is.GreaterThan(0));
        }

        [Test]
        public void GameOver_FullBoardWithoutMatchingTopRowTile_TriggersGameOver()
        {
            BoardState board = new BoardState();
            long id = 1L;
            for (int row = 0; row < board.Rows; row++)
            {
                for (int column = 0; column < board.Columns; column++)
                {
                    if (row == 0 && column == 0) continue;
                    int value = (row + column) % 2 == 0 ? 2 : 4;
                    board.PlaceTile(Tile(id++, value, row, column));
                }
            }

            // Drop 16 into (0,0) -> board fills completely, next tile is 32 which matches no top-row tile (16,4,2,4,2).
            GameSession session = CustomSession(board, 16, 32, id);
            TurnResult fillResult = session.Drop(0);

            Assert.That(fillResult.Accepted, Is.True);
            Assert.That(session.Board.IsFull, Is.True);
            Assert.That(fillResult.GameOver, Is.True);
            Assert.That(session.IsGameOver, Is.True);
            Assert.That(session.Drop(0).Rejection, Is.EqualTo(DropRejection.GameOver));
        }

        [Test]
        public void TileValue_MergesBeyondMachineIntegerLimits()
        {
            BigInteger source = BigInteger.One << 200;
            BoardState board = new BoardState();
            board.PlaceTile(new TileState(1, new TileValue(source), new BoardPosition(5, 0)));
            board.PlaceTile(new TileState(2, new TileValue(source), new BoardPosition(5, 1)));
            board.PlaceTile(new TileState(3, new TileValue(source), new BoardPosition(5, 2)));

            Resolver().ResolveWave(board, 1, new[] { 2L });

            Assert.That(board.GetTilesRowMajor()[0].Value.Number, Is.EqualTo(source << 2));
        }

        [Test]
        public void PCG32_SameSeedAndStream_ReproduceSequence()
        {
            SeededRandomSource first = new SeededRandomSource(123456789UL, 77UL);
            SeededRandomSource second = new SeededRandomSource(123456789UL, 77UL);

            for (int i = 0; i < 32; i++)
            {
                Assert.That(first.NextUInt(), Is.EqualTo(second.NextUInt()));
            }
        }

        [Test]
        public void PCG32_RestoredState_ContinuesAtExactNextValue()
        {
            SeededRandomSource source = new SeededRandomSource(98765UL, 123UL);
            for (int i = 0; i < 9; i++)
            {
                source.NextUInt();
            }

            GeneratorState checkpoint = source.CaptureState();
            uint[] expected = { source.NextUInt(), source.NextUInt(), source.NextUInt() };
            SeededRandomSource restored = new SeededRandomSource(checkpoint);

            Assert.That(
                new[] { restored.NextUInt(), restored.NextUInt(), restored.NextUInt() },
                Is.EqualTo(expected));
        }

        [Test]
        public void Generator_UsesExactProgressionThresholdsPerDifficulty()
        {
            TileGenerator generator = new TileGenerator();

            // Easy: starts at 16, unlocks 32 at 256, 64 at 1024, 128 at 8192
            Assert.That(generator.GetMaximumValue(GameDifficulty.Easy, 2).Number, Is.EqualTo(new BigInteger(16)));
            Assert.That(generator.GetMaximumValue(GameDifficulty.Easy, 255).Number, Is.EqualTo(new BigInteger(16)));
            Assert.That(generator.GetMaximumValue(GameDifficulty.Easy, 256).Number, Is.EqualTo(new BigInteger(32)));
            Assert.That(generator.GetMaximumValue(GameDifficulty.Easy, 1024).Number, Is.EqualTo(new BigInteger(64)));

            // Medium (Normal): starts at 32, unlocks 64 at 128, 128 at 512, 256 at 4096
            Assert.That(generator.GetMaximumValue(127).Number, Is.EqualTo(new BigInteger(32)));
            Assert.That(generator.GetMaximumValue(128).Number, Is.EqualTo(new BigInteger(64)));
            Assert.That(generator.GetMaximumValue(511).Number, Is.EqualTo(new BigInteger(64)));
            Assert.That(generator.GetMaximumValue(512).Number, Is.EqualTo(new BigInteger(128)));
            Assert.That(generator.GetMaximumValue(4095).Number, Is.EqualTo(new BigInteger(128)));
            Assert.That(generator.GetMaximumValue(4096).Number, Is.EqualTo(new BigInteger(256)));

            // Hard: starts at 64 (2..64 with {20,24,22,18,11,5}), unlocks 128 at 256, 256 at 1024
            Assert.That(generator.GetMaximumValue(GameDifficulty.Hard, 2).Number, Is.EqualTo(new BigInteger(64)));
            Assert.That(generator.GetMaximumValue(GameDifficulty.Hard, 255).Number, Is.EqualTo(new BigInteger(64)));
            Assert.That(generator.GetMaximumValue(GameDifficulty.Hard, 256).Number, Is.EqualTo(new BigInteger(128)));
            Assert.That(generator.GetMaximumValue(GameDifficulty.Hard, 1024).Number, Is.EqualTo(new BigInteger(256)));
        }

        [Test]
        public void Generator_HardSpawnsUpTo64FromTurnOne_AndEasyCapsAt16()
        {
            TileGenerator generator = new TileGenerator();
            SeededRandomSource hardRng = new SeededRandomSource(4242UL, GameSession.DefaultStream);
            SeededRandomSource easyRng = new SeededRandomSource(4242UL, GameSession.DefaultStream);

            BigInteger hardMaxSeen = BigInteger.Zero;
            BigInteger easyMaxSeen = BigInteger.Zero;
            for (int i = 0; i < 400; i++)
            {
                TileValue h = generator.Generate(GameDifficulty.Hard, 2, hardRng);
                TileValue e = generator.Generate(GameDifficulty.Easy, 2, easyRng);
                if (h.Number > hardMaxSeen) hardMaxSeen = h.Number;
                if (e.Number > easyMaxSeen) easyMaxSeen = e.Number;
            }

            Assert.That(hardMaxSeen, Is.EqualTo(new BigInteger(64)));
            Assert.That(easyMaxSeen, Is.EqualTo(new BigInteger(16)));
        }

        [Test]
        public void Records_DailyScorePersistsAndResetsOnDayRolloverWithoutResettingWeeklyOrGlobal()
        {
            MutableWeekProvider week = new MutableWeekProvider(Week);
            MutableDayProvider day = new MutableDayProvider("2026-07-22");
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 16, 5, 0));
            board.PlaceTile(Tile(2, 8, 5, 1));
            board.PlaceTile(Tile(3, 16, 5, 2));
            GameSession session = GameSession.CreateCustom(
                new GameRules(difficulty: GameDifficulty.Hard),
                board,
                8,
                2,
                new SeededRandomSource(777UL, GameSession.DefaultStream),
                BigInteger.Zero,
                4L,
                false,
                new PlayerRecords(Week, "2026-07-22"),
                week,
                day);

            Assert.That(session.Drop(1).Accepted, Is.True);
            Assert.That(session.Records.DailyScore, Is.EqualTo(new BigInteger(96)));
            Assert.That(session.Records.WeeklyScore, Is.EqualTo(new BigInteger(96)));
            Assert.That(session.Records.GlobalScore, Is.EqualTo(new BigInteger(96)));
            Assert.That(session.Records.DayId, Is.EqualTo("2026-07-22"));

            SerializableGameState saved = new SaveGameCommand().Execute(session);
            GameSession sameDay = new LoadGameCommand(week, day).Execute(saved);
            Assert.That(sameDay.Records.DailyScore, Is.EqualTo(new BigInteger(96)));
            Assert.That(sameDay.Records.DayId, Is.EqualTo("2026-07-22"));

            day.Value = "2026-07-23";
            GameSession nextDay = new LoadGameCommand(week, day).Execute(saved);
            Assert.That(nextDay.Records.DayId, Is.EqualTo("2026-07-23"));
            Assert.That(nextDay.Records.DailyScore, Is.EqualTo(BigInteger.Zero));
            Assert.That(nextDay.Records.WeeklyScore, Is.EqualTo(new BigInteger(96)));
            Assert.That(nextDay.Records.GlobalScore, Is.EqualTo(new BigInteger(96)));
        }

        [Test]
        public void Undo_RestoresBoardScoreQueueIdsAndRandomState()
        {
            GameSession session = NewSession(41UL);
            string boardBefore = Signature(session.Board);
            BigInteger scoreBefore = session.Score;
            TileValue currentBefore = session.Current;
            TileValue nextBefore = session.Next;
            long idBefore = session.NextTileId;
            GeneratorState randomBefore = session.RandomState;

            Assert.That(session.Drop(2).Accepted, Is.True);
            Assert.That(session.Undo(), Is.True);

            Assert.That(Signature(session.Board), Is.EqualTo(boardBefore));
            Assert.That(session.Score, Is.EqualTo(scoreBefore));
            Assert.That(session.Current, Is.EqualTo(currentBefore));
            Assert.That(session.Next, Is.EqualTo(nextBefore));
            Assert.That(session.NextTileId, Is.EqualTo(idBefore));
            Assert.That(session.RandomState, Is.EqualTo(randomBefore));
            Assert.That(session.UndoCount, Is.Zero);
            Assert.That(session.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame - 1));
            Assert.That(session.CanUndo, Is.False);
        }

        [Test]
        public void Undo_PerGameLimit_AllowsTenUndosAndBlocksEleventhEvenAfterSubsequentDrops()
        {
            GameSession session = NewSession(910UL);
            Assert.That(session.UndoUsesRemaining, Is.EqualTo(10));
            Assert.That(session.CanUndo, Is.False);

            // Play 12 drops and undo 10 times consecutively down to 0 remaining.
            for (int i = 0; i < 12; i++)
                Assert.That(DropAnyValid(session).Accepted, Is.True);

            Assert.That(session.UndoUsesRemaining, Is.EqualTo(10));
            Assert.That(session.UndoCount, Is.EqualTo(10));
            Assert.That(session.CanUndo, Is.True);

            for (int i = 1; i <= 10; i++)
            {
                Assert.That(session.Undo(), Is.True);
                Assert.That(session.UndoUsesRemaining, Is.EqualTo(10 - i));
            }

            Assert.That(session.UndoUsesRemaining, Is.Zero);
            Assert.That(session.UndoCount, Is.Zero);
            Assert.That(session.CanUndo, Is.False);
            Assert.That(session.Undo(), Is.False);

            // Subsequent drops in the same match do NOT replenish the 10 Undo limit.
            Assert.That(DropAnyValid(session).Accepted, Is.True);
            Assert.That(session.UndoUsesRemaining, Is.Zero);
            Assert.That(session.UndoCount, Is.Zero);
            Assert.That(session.CanUndo, Is.False);
            Assert.That(session.Undo(), Is.False);
        }

        [Test]
        public void Undo_MoreThanCapacity_KeepsOnlyMostRecentTurn()
        {
            GameSession session = NewSession(914UL);
            GameSession oldestRetained = null;
            int totalTurns = GameSession.MaximumUndoHistory + 5;

            for (int turn = 0; turn < totalTurns; turn++)
            {
                Assert.That(DropAnyValid(session).Accepted, Is.True);
                if (turn == totalTurns - GameSession.MaximumUndoHistory - 1)
                {
                    oldestRetained = new LoadGameCommand(
                        new MutableWeekProvider(Week)).Execute(
                            new SaveGameCommand().Execute(session));
                }
            }

            Assert.That(oldestRetained, Is.Not.Null);
            Assert.That(
                session.UndoCount,
                Is.EqualTo(GameSession.MaximumUndoHistory));
            for (int i = 0; i < GameSession.MaximumUndoHistory; i++)
                Assert.That(session.Undo(), Is.True);

            Assert.That(session.CanUndo, Is.False);
            AssertPlayableStateEqual(oldestRetained, session);
        }

        [Test]
        public void Load_LegacyOversizedUndoHistory_RetainsNewestEntry()
        {
            MutableWeekProvider week = new MutableWeekProvider(Week);
            GameSession source = GameSession.CreateNew(
                new GameRules(),
                915UL,
                GameSession.DefaultStream,
                week);
            int legacyHistoryLength = GameSession.MaximumUndoHistory + 5;
            SerializablePlayableState[] legacyHistory =
                new SerializablePlayableState[legacyHistoryLength];
            GameSession oldestRetained = null;

            for (int turn = 0; turn < legacyHistoryLength; turn++)
            {
                SerializableGameState beforeDrop =
                    new SaveGameCommand().Execute(source);
                legacyHistory[turn] = beforeDrop.Playable;
                if (turn == legacyHistoryLength - GameSession.MaximumUndoHistory)
                {
                    oldestRetained = new LoadGameCommand(week).Execute(beforeDrop);
                }

                Assert.That(DropAnyValid(source).Accepted, Is.True);
            }

            SerializableGameState legacySave =
                new SaveGameCommand().Execute(source);
            legacySave.UndoUsesRemaining = GameSession.DefaultUndoUsesPerGame;
            legacySave.UndoHistory = legacyHistory;
            GameSession loaded = new LoadGameCommand(week).Execute(legacySave);

            Assert.That(oldestRetained, Is.Not.Null);
            Assert.That(
                loaded.UndoCount,
                Is.EqualTo(GameSession.MaximumUndoHistory));
            for (int i = 0; i < GameSession.MaximumUndoHistory; i++)
                Assert.That(loaded.Undo(), Is.True);
            AssertPlayableStateEqual(oldestRetained, loaded);
        }

        [Test]
        public void Undo_RepeatingSameDrop_ReplaysDeterministically()
        {
            GameSession session = NewSession(911UL);
            TurnResult first = session.Drop(3);
            string boardAfter = Signature(session.Board);
            BigInteger scoreAfter = session.Score;
            TileValue currentAfter = session.Current;
            TileValue nextAfter = session.Next;
            GeneratorState randomAfter = session.RandomState;
            long nextIdAfter = session.NextTileId;

            Assert.That(first.Accepted, Is.True);
            Assert.That(session.Undo(), Is.True);
            TurnResult replay = session.Drop(3);

            Assert.That(replay.Accepted, Is.True);
            Assert.That(Signature(session.Board), Is.EqualTo(boardAfter));
            Assert.That(session.Score, Is.EqualTo(scoreAfter));
            Assert.That(session.Current, Is.EqualTo(currentAfter));
            Assert.That(session.Next, Is.EqualTo(nextAfter));
            Assert.That(session.RandomState, Is.EqualTo(randomAfter));
            Assert.That(session.NextTileId, Is.EqualTo(nextIdAfter));
        }

        [Test]
        public void Undo_ExhaustedPerGameLimit_IsRestoredOnRestart()
        {
            GameSession session = NewSession(912UL);
            for (int i = 0; i < GameSession.DefaultUndoUsesPerGame; i++)
            {
                Assert.That(DropAnyValid(session).Accepted, Is.True);
                Assert.That(session.Undo(), Is.True);
            }
            Assert.That(session.UndoUsesRemaining, Is.Zero);
            Assert.That(session.Drop(1).Accepted, Is.True);
            Assert.That(session.CanUndo, Is.False);

            session.Restart();

            Assert.That(session.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame));
            Assert.That(session.CanUndo, Is.False);
            Assert.That(session.Drop(2).Accepted, Is.True);
            Assert.That(session.CanUndo, Is.True);
            Assert.That(session.Undo(), Is.True);
        }

        [Test]
        public void Undo_FromGameOver_RestoresPlayableSnapshot()
        {
            MutableWeekProvider week = new MutableWeekProvider(Week);
            GameSession source = GameSession.CreateNew(
                new GameRules(), 913UL, GameSession.DefaultStream, week);
            Assert.That(source.Drop(0).Accepted, Is.True);
            SerializableGameState state = new SaveGameCommand().Execute(source);
            int totalCells = GameRules.DefaultRows * GameRules.DefaultColumns;
            SerializableTileState[] fullBoard = new SerializableTileState[totalCells];
            int index = 0;
            for (int row = 0; row < GameRules.DefaultRows; row++)
            {
                for (int column = 0; column < GameRules.DefaultColumns; column++)
                {
                    fullBoard[index] = new SerializableTileState
                    {
                        Id = index + 1,
                        Value = ((row + column) % 2 == 0 ? 2 : 4)
                            .ToString(CultureInfo.InvariantCulture),
                        Row = row,
                        Column = column
                    };
                    index++;
                }
            }

            state.Playable.Tiles = fullBoard;
            state.Playable.CurrentValue = "8";
            state.Playable.NextTileId = totalCells + 1L;
            state.Playable.GameOver = true;
            GameSession gameOver = new LoadGameCommand(week).Execute(state);

            Assert.That(gameOver.IsGameOver, Is.True);
            Assert.That(gameOver.CanUndo, Is.True);
            Assert.That(gameOver.Undo(), Is.True);
            Assert.That(gameOver.IsGameOver, Is.False);
            Assert.That(gameOver.Board.Count, Is.Zero);
            Assert.That(gameOver.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame - 1));
        }

        [Test]
        public void Undo_DoesNotReduceHistoricalRecords()
        {
            BoardState board = new BoardState();
            board.PlaceTile(Tile(1, 16, 5, 0));
            board.PlaceTile(Tile(2, 8, 5, 1));
            board.PlaceTile(Tile(3, 16, 5, 2));
            GameSession session = CustomSession(board, 8, 2, 4L);

            session.Drop(1);
            BigInteger global = session.Records.GlobalScore;
            BigInteger weekly = session.Records.WeeklyScore;
            BigInteger highest = session.Records.HighestTile;
            long turns = session.Records.AcceptedTurns;
            long merges = session.Records.MergeGroups;
            session.Undo();

            Assert.That(session.Score, Is.EqualTo(BigInteger.Zero));
            Assert.That(session.Records.GlobalScore, Is.EqualTo(global));
            Assert.That(session.Records.WeeklyScore, Is.EqualTo(weekly));
            Assert.That(session.Records.HighestTile, Is.EqualTo(highest));
            Assert.That(session.Records.AcceptedTurns, Is.EqualTo(turns));
            Assert.That(session.Records.MergeGroups, Is.EqualTo(merges));
        }

        [Test]
        public void Restart_PreservesRecordsAndContinuesRandomStream()
        {
            GameSession session = NewSession(55UL);
            session.Drop(2);
            BigInteger global = session.Records.GlobalScore;
            long turns = session.Records.AcceptedTurns;
            GeneratorState beforeRestart = session.RandomState;
            SeededRandomSource expectedRandom = new SeededRandomSource(beforeRestart);
            TileGenerator generator = new TileGenerator();
            TileValue expectedCurrent = generator.Generate(
                session.Rules.Difficulty,
                session.Records.GetGeneratorHighest(),
                expectedRandom);
            TileValue expectedNext = generator.Generate(
                session.Rules.Difficulty,
                session.Records.GetGeneratorHighest(),
                expectedRandom);

            session.Restart();

            Assert.That(session.Board.Count, Is.Zero);
            Assert.That(session.Score, Is.EqualTo(BigInteger.Zero));
            Assert.That(session.NextTileId, Is.EqualTo(1L));
            Assert.That(session.UndoCount, Is.Zero);
            Assert.That(session.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame));
            Assert.That(session.Records.GlobalScore, Is.EqualTo(global));
            Assert.That(session.Records.AcceptedTurns, Is.EqualTo(turns));
            Assert.That(session.Current, Is.EqualTo(expectedCurrent));
            Assert.That(session.Next, Is.EqualTo(expectedNext));
            Assert.That(session.RandomState, Is.EqualTo(expectedRandom.CaptureState()));
        }

        [Test]
        public void SaveLoad_RestoresCompleteStateAndUndoLimitSafely()
        {
            MutableWeekProvider week = new MutableWeekProvider(Week);
            GameSession original = GameSession.CreateNew(
                new GameRules(),
                8080UL,
                GameSession.DefaultStream,
                week);
            original.Drop(1);
            original.Drop(2);
            original.Drop(3);
            SerializableGameState saved = new SaveGameCommand().Execute(original);

            GameSession loaded = new LoadGameCommand(week).Execute(saved);

            AssertSessionsEqual(original, loaded);
            Assert.That(loaded.CanUndo, Is.True);
            Assert.That(loaded.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame));
            Assert.That(loaded.UndoCount, Is.EqualTo(3));
            Assert.That(loaded.Undo(), Is.True);
            Assert.That(original.Undo(), Is.True);
            Assert.That(loaded.CanUndo, Is.True);
            Assert.That(loaded.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame - 1));
            AssertSessionsEqual(original, loaded);

            SerializableGameState savedAgain = new SaveGameCommand().Execute(loaded);
            week.Value = "2026-W31";
            GameSession nextWeek = new LoadGameCommand(week).Execute(savedAgain);
            Assert.That(nextWeek.Records.WeekId, Is.EqualTo("2026-W31"));
            Assert.That(nextWeek.Records.WeeklyScore, Is.EqualTo(BigInteger.Zero));
            Assert.That(nextWeek.Records.GlobalScore, Is.EqualTo(loaded.Records.GlobalScore));
            Assert.That(nextWeek.UndoUsesRemaining, Is.EqualTo(GameSession.DefaultUndoUsesPerGame - 1));
            Assert.That(nextWeek.Drop(4).Accepted, Is.True);
            Assert.That(nextWeek.CanUndo, Is.True);
        }

        [Test]
        public void Load_RejectsStructurallyInvalidSave()
        {
            MutableWeekProvider week = new MutableWeekProvider(Week);
            GameSession session = GameSession.CreateNew(
                new GameRules(),
                123UL,
                GameSession.DefaultStream,
                week);
            session.Drop(0);
            SerializableGameState save = new SaveGameCommand().Execute(session);
            save.Playable.Tiles[0].Value = "3";

            Assert.Throws<InvalidOperationException>(
                () => new LoadGameCommand(week).Execute(save));
        }

        [Test]
        public void IsoWeek_UsesIsoWeekYearAcrossCalendarBoundary()
        {
            Assert.That(
                SystemWeekProvider.GetIsoWeekId(new DateTime(2019, 12, 30)),
                Is.EqualTo("2020-W01"));
            Assert.That(
                SystemWeekProvider.GetIsoWeekId(new DateTime(2021, 1, 1)),
                Is.EqualTo("2020-W53"));
            Assert.That(
                SystemWeekProvider.GetIsoWeekId(new DateTime(2021, 1, 4)),
                Is.EqualTo("2021-W01"));
        }

        private static MergeResolver Resolver(GameRules rules = null)
        {
            return new MergeResolver(
                rules ?? new GameRules(),
                new GravityResolver(),
                new ScoreCalculator());
        }

        private static TileState Tile(long id, int value, int row, int column)
        {
            return new TileState(id, value, new BoardPosition(row, column));
        }

        private static void AssertTile(
            BoardState board,
            int row,
            int column,
            long id,
            BigInteger value)
        {
            TileState tile;
            Assert.That(board.TryGetTile(new BoardPosition(row, column), out tile), Is.True);
            Assert.That(tile.Id, Is.EqualTo(id));
            Assert.That(tile.Value.Number, Is.EqualTo(value));
        }

        private static GameSession NewSession(ulong seed)
        {
            return GameSession.CreateNew(
                new GameRules(),
                seed,
                GameSession.DefaultStream,
                new MutableWeekProvider(Week));
        }

        private static GameSession CustomSession(
            BoardState board,
            TileValue current,
            TileValue next,
            long nextTileId)
        {
            return GameSession.CreateCustom(
                new GameRules(),
                board,
                current,
                next,
                new SeededRandomSource(1234UL, GameSession.DefaultStream),
                BigInteger.Zero,
                nextTileId,
                false,
                new PlayerRecords(Week),
                new MutableWeekProvider(Week));
        }

        private static string Signature(BoardState board)
        {
            TileState[] tiles = board.GetTilesRowMajor();
            string result = board.Rows.ToString(CultureInfo.InvariantCulture) + "x" +
                            board.Columns.ToString(CultureInfo.InvariantCulture) + ":";
            for (int i = 0; i < tiles.Length; i++)
            {
                result += tiles[i].Id.ToString(CultureInfo.InvariantCulture) + "@" +
                          tiles[i].Position.Row.ToString(CultureInfo.InvariantCulture) + "," +
                          tiles[i].Position.Column.ToString(CultureInfo.InvariantCulture) + "=" +
                          tiles[i].Value.ToString() + ";";
            }

            return result;
        }

        private static void AssertSessionsEqual(GameSession expected, GameSession actual)
        {
            Assert.That(Signature(actual.Board), Is.EqualTo(Signature(expected.Board)));
            Assert.That(actual.Score, Is.EqualTo(expected.Score));
            Assert.That(actual.Current, Is.EqualTo(expected.Current));
            Assert.That(actual.Next, Is.EqualTo(expected.Next));
            Assert.That(actual.NextTileId, Is.EqualTo(expected.NextTileId));
            Assert.That(actual.IsGameOver, Is.EqualTo(expected.IsGameOver));
            Assert.That(actual.UndoUsesRemaining, Is.EqualTo(expected.UndoUsesRemaining));
            Assert.That(actual.UndoCount, Is.EqualTo(expected.UndoCount));
            Assert.That(actual.RandomState, Is.EqualTo(expected.RandomState));
            Assert.That(actual.Records.GlobalScore, Is.EqualTo(expected.Records.GlobalScore));
            Assert.That(actual.Records.WeeklyScore, Is.EqualTo(expected.Records.WeeklyScore));
            Assert.That(actual.Records.WeekId, Is.EqualTo(expected.Records.WeekId));
            Assert.That(actual.Records.HighestTile, Is.EqualTo(expected.Records.HighestTile));
            Assert.That(actual.Records.AcceptedTurns, Is.EqualTo(expected.Records.AcceptedTurns));
            Assert.That(actual.Records.MergeGroups, Is.EqualTo(expected.Records.MergeGroups));
        }

        private static TurnResult DropAnyValid(GameSession session)
        {
            for (int column = 0; column < session.Board.Columns; column++)
            {
                BoardPosition ignored;
                if (session.Board.TryGetLandingPosition(column, out ignored))
                    return session.Drop(column);
            }

            Assert.Fail("Expected at least one valid column.");
            return null;
        }

        private static void AssertPlayableStateEqual(
            GameSession expected,
            GameSession actual)
        {
            Assert.That(Signature(actual.Board), Is.EqualTo(Signature(expected.Board)));
            Assert.That(actual.Score, Is.EqualTo(expected.Score));
            Assert.That(actual.Current, Is.EqualTo(expected.Current));
            Assert.That(actual.Next, Is.EqualTo(expected.Next));
            Assert.That(actual.NextTileId, Is.EqualTo(expected.NextTileId));
            Assert.That(actual.IsGameOver, Is.EqualTo(expected.IsGameOver));
            Assert.That(actual.RandomState, Is.EqualTo(expected.RandomState));
        }

        private sealed class MutableWeekProvider : IWeekProvider
        {
            public MutableWeekProvider(string value)
            {
                Value = value;
            }

            public string Value { get; set; }

            public string GetCurrentWeekId()
            {
                return Value;
            }
        }

        private sealed class MutableDayProvider : IDayProvider
        {
            public MutableDayProvider(string value)
            {
                Value = value;
            }

            public string Value { get; set; }

            public string GetCurrentDayId()
            {
                return Value;
            }
        }
    }
}
