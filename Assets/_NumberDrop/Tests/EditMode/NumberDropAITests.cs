using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using NumberDrop.AI;
using NumberDrop.Application;
using NumberDrop.Domain;
using UnityEngine;

namespace NumberDrop.Tests.EditMode
{
    public sealed class NumberDropAITests
    {
        [Test]
        public void Reset_WithSameSeed_ReproducesIdenticalState()
        {
            NumberDropSimulation first = new NumberDropSimulation(GameDifficulty.Normal);
            NumberDropSimulation second = new NumberDropSimulation(GameDifficulty.Normal);

            first.Reset(123456UL);
            second.Reset(123456UL);

            AssertStatesEqual(first.GetState(), second.GetState());
        }

        [Test]
        public void PlayColumn_IsDeterministicAndResolvesWholeTurn()
        {
            NumberDropSimulation first = new NumberDropSimulation(GameDifficulty.Normal);
            NumberDropSimulation second = new NumberDropSimulation(GameDifficulty.Normal);
            first.Reset(99117UL);
            second.Reset(99117UL);
            int[] actions = { 2, 2, 1, 3, 1, 3, 0, 4, 2, 2, 4, 0 };

            for (int i = 0; i < actions.Length; i++)
            {
                if (!first.CanDrop(actions[i])) continue;
                TurnResult firstResult = first.PlayColumn(actions[i]);
                TurnResult secondResult = second.PlayColumn(actions[i]);
                Assert.That(firstResult.Accepted, Is.True);
                Assert.That(secondResult.Accepted, Is.True);
                Assert.That(firstResult.ScoreGained, Is.EqualTo(secondResult.ScoreGained));
                Assert.That(firstResult.WaveCount, Is.EqualTo(secondResult.WaveCount));
                AssertStatesEqual(first.GetState(), second.GetState());
            }
        }

        [Test]
        public void ValidActions_NeverEmptyBeforeGameOver()
        {
            NumberDropSimulation simulation = new NumberDropSimulation(GameDifficulty.Normal);
            NumberDropHeuristicPolicy policy = new NumberDropHeuristicPolicy();
            simulation.Reset(8128UL);
            int guard = 0;

            while (!simulation.IsGameOver)
            {
                bool[] valid = simulation.GetValidActions();
                Assert.That(Array.Exists(valid, value => value), Is.True);
                int action = policy.ChooseAction(simulation.GetState(), valid);
                Assert.That(action, Is.InRange(0, NumberDropSimulation.ActionCount - 1));
                Assert.That(valid[action], Is.True);
                simulation.PlayColumn(action);
                guard++;
                Assert.That(guard, Is.LessThan(100000), "The deterministic episode did not terminate.");
            }

            Assert.That(simulation.GetValidActions(), Is.All.False);
        }

        [Test]
        public void Encoder_HasConstantSizeAndDocumentedRowMajorOrder()
        {
            TileValue?[] cells = new TileValue?[GameRules.DefaultRows * GameRules.DefaultColumns];
            cells[0] = new TileValue(2);
            cells[1] = new TileValue(4);
            cells[GameRules.DefaultColumns] = new TileValue(8);
            NumberDropSimulationState state = new NumberDropSimulationState(
                GameRules.DefaultRows,
                GameRules.DefaultColumns,
                cells,
                new TileValue(16),
                new TileValue(32),
                new TileValue(64),
                GameDifficulty.Hard,
                BigInteger.Zero,
                0,
                false,
                1UL);

            float[] encoded = NumberDropStateEncoder.Encode(state);

            Assert.That(encoded, Has.Length.EqualTo(NumberDropStateEncoder.ObservationSize));
            Assert.That(encoded[0], Is.EqualTo(NumberDropStateEncoder.EncodeTileValue(new TileValue(2))));
            Assert.That(encoded[1], Is.EqualTo(NumberDropStateEncoder.EncodeTileValue(new TileValue(4))));
            Assert.That(encoded[2], Is.Zero);
            Assert.That(
                encoded[GameRules.DefaultColumns],
                Is.EqualTo(NumberDropStateEncoder.EncodeTileValue(new TileValue(8))));
            Assert.That(
                encoded[NumberDropStateEncoder.CurrentIndex],
                Is.EqualTo(NumberDropStateEncoder.EncodeTileValue(new TileValue(16))));
            Assert.That(
                encoded[NumberDropStateEncoder.NextIndex],
                Is.EqualTo(NumberDropStateEncoder.EncodeTileValue(new TileValue(32))));
            Assert.That(
                encoded[NumberDropStateEncoder.MaximumUnlockedIndex],
                Is.EqualTo(NumberDropStateEncoder.EncodeTileValue(new TileValue(64))));
            Assert.That(encoded[NumberDropStateEncoder.DifficultyIndex], Is.EqualTo(1f));
        }

        [Test]
        public void Encoder_NormalizationRemainsMonotonicForUnseenHighTiles()
        {
            float known = NumberDropStateEncoder.EncodeTileValue(new TileValue(4096));
            float unseen = NumberDropStateEncoder.EncodeTileValue(
                new TileValue(BigInteger.One << 128));

            Assert.That(known, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.That(unseen, Is.GreaterThan(known).And.LessThan(1f));
        }

        [Test]
        public void Simulation_ProducesSameLogicalResultsAsHumanGameSession()
        {
            const ulong seed = 501991UL;
            FixedWeekProvider week = new FixedWeekProvider();
            GameSession human = GameSession.CreateNew(
                new GameRules(),
                seed,
                GameSession.DefaultStream,
                week);
            NumberDropSimulation simulation = new NumberDropSimulation(GameDifficulty.Normal);
            simulation.Reset(seed);
            int[] actions = { 2, 1, 3, 0, 4, 2, 1, 3, 0, 4, 4, 3, 2, 1, 0 };

            for (int i = 0; i < actions.Length; i++)
            {
                if (!simulation.CanDrop(actions[i])) continue;
                TurnResult humanResult = human.Drop(actions[i]);
                TurnResult simulationResult = simulation.PlayColumn(actions[i]);
                Assert.That(simulationResult.Accepted, Is.EqualTo(humanResult.Accepted));
                Assert.That(simulationResult.ScoreGained, Is.EqualTo(humanResult.ScoreGained));
                Assert.That(simulationResult.WaveCount, Is.EqualTo(humanResult.WaveCount));
                Assert.That(simulationResult.GameOver, Is.EqualTo(humanResult.GameOver));
                AssertSnapshotMatchesState(human.Board.CreateSnapshot(), simulation.GetState());
                Assert.That(simulation.GetState().Score, Is.EqualTo(human.Score));
                Assert.That(simulation.GetState().Current, Is.EqualTo(human.Current));
                Assert.That(simulation.GetState().Next, Is.EqualTo(human.Next));
            }
        }

        [Test]
        public void Reset_AfterPreviousGameDoesNotLeakRecordsOrRandomState()
        {
            NumberDropSimulation reused = new NumberDropSimulation(GameDifficulty.Hard);
            NumberDropSimulation fresh = new NumberDropSimulation(GameDifficulty.Hard);
            reused.Reset(10UL);
            for (int i = 0; i < 25 && !reused.IsGameOver; i++)
            {
                bool[] valid = reused.GetValidActions();
                int action = Array.FindIndex(valid, value => value);
                reused.PlayColumn(action);
            }

            reused.Reset(20UL);
            fresh.Reset(20UL);

            AssertStatesEqual(fresh.GetState(), reused.GetState());
        }

        [Test]
        public void EnvironmentReward_IsOnlyScaledScorePlusConfiguredTerminalPenalty()
        {
            GameObject gameObject = new GameObject("NumberDropEnvironmentTest");
            try
            {
                NumberDropEnvironment environment =
                    gameObject.AddComponent<NumberDropEnvironment>();
                environment.Configure(
                    GameDifficulty.Normal,
                    MergeMode.Adjacent,
                    0,
                    1UL,
                    1024f,
                    -0.75f);

                Assert.That(environment.GetScoreReward(new BigInteger(2048)), Is.EqualTo(2f));
                Assert.That(environment.GetScoreReward(BigInteger.Zero), Is.Zero);
                Assert.That(environment.TerminalPenalty, Is.EqualTo(-0.75f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void ParallelEnvironmentSeeds_AreDeterministicAndDistinct()
        {
            ulong first = NumberDropEnvironment.CreateEpisodeSeed(99UL, 0, 0);
            ulong repeated = NumberDropEnvironment.CreateEpisodeSeed(99UL, 0, 0);
            ulong otherEnvironment = NumberDropEnvironment.CreateEpisodeSeed(99UL, 1, 0);
            ulong otherEpisode = NumberDropEnvironment.CreateEpisodeSeed(99UL, 0, 1);

            Assert.That(repeated, Is.EqualTo(first));
            Assert.That(otherEnvironment, Is.Not.EqualTo(first));
            Assert.That(otherEpisode, Is.Not.EqualTo(first));
        }

        [Test]
        public void Evaluator_ReplaysRandomBaselineOnExactlyTheSameSeeds()
        {
            ulong[] seeds = { 7001UL, 7002UL };
            NumberDropEpisodeMetrics[] first =
                NumberDropEvaluator.EvaluateRandom(seeds, GameDifficulty.Normal);
            NumberDropEpisodeMetrics[] second =
                NumberDropEvaluator.EvaluateRandom(seeds, GameDifficulty.Normal);

            Assert.That(first, Has.Length.EqualTo(seeds.Length));
            Assert.That(second, Has.Length.EqualTo(seeds.Length));
            for (int i = 0; i < seeds.Length; i++)
            {
                Assert.That(first[i].seed, Is.EqualTo(seeds[i].ToString()));
                Assert.That(second[i].seed, Is.EqualTo(first[i].seed));
                Assert.That(second[i].score, Is.EqualTo(first[i].score));
                Assert.That(second[i].turns, Is.EqualTo(first[i].turns));
                Assert.That(second[i].maximumTile, Is.EqualTo(first[i].maximumTile));
                Assert.That(second[i].completedByGameOver, Is.True);
            }
        }

        [TestCase(GameDifficulty.Normal, 0f)]
        [TestCase(GameDifficulty.Hard, 1f)]
        public void Encoder_IncludesDifficultyWhenGeneratorProbabilitiesChange(
            GameDifficulty difficulty,
            float expected)
        {
            NumberDropSimulation simulation = new NumberDropSimulation(difficulty);
            simulation.Reset(77UL);
            float[] encoded = NumberDropStateEncoder.Encode(simulation.GetState());
            Assert.That(encoded[NumberDropStateEncoder.DifficultyIndex], Is.EqualTo(expected));
        }

        private static void AssertStatesEqual(
            NumberDropSimulationState expected,
            NumberDropSimulationState actual)
        {
            Assert.That(actual.Rows, Is.EqualTo(expected.Rows));
            Assert.That(actual.Columns, Is.EqualTo(expected.Columns));
            Assert.That(actual.Current, Is.EqualTo(expected.Current));
            Assert.That(actual.Next, Is.EqualTo(expected.Next));
            Assert.That(actual.MaximumUnlocked, Is.EqualTo(expected.MaximumUnlocked));
            Assert.That(actual.Difficulty, Is.EqualTo(expected.Difficulty));
            Assert.That(actual.Score, Is.EqualTo(expected.Score));
            Assert.That(actual.Turns, Is.EqualTo(expected.Turns));
            Assert.That(actual.IsGameOver, Is.EqualTo(expected.IsGameOver));
            Assert.That(actual.Seed, Is.EqualTo(expected.Seed));

            TileValue?[] expectedCells = expected.GetCellsRowMajor();
            TileValue?[] actualCells = actual.GetCellsRowMajor();
            Assert.That(actualCells, Is.EqualTo(expectedCells));
        }

        private static void AssertSnapshotMatchesState(
            BoardSnapshot snapshot,
            NumberDropSimulationState state)
        {
            Dictionary<BoardPosition, TileValue> expected =
                new Dictionary<BoardPosition, TileValue>();
            TileState[] tiles = snapshot.GetTiles();
            for (int i = 0; i < tiles.Length; i++)
            {
                expected.Add(tiles[i].Position, tiles[i].Value);
            }

            for (int row = 0; row < state.Rows; row++)
            {
                for (int column = 0; column < state.Columns; column++)
                {
                    BoardPosition position = new BoardPosition(row, column);
                    TileValue actual;
                    bool occupied = state.TryGetValue(row, column, out actual);
                    Assert.That(occupied, Is.EqualTo(expected.ContainsKey(position)));
                    if (occupied) Assert.That(actual, Is.EqualTo(expected[position]));
                }
            }
        }

        private sealed class FixedWeekProvider : IWeekProvider
        {
            public string GetCurrentWeekId()
            {
                return "AI-TEST";
            }
        }
    }
}
