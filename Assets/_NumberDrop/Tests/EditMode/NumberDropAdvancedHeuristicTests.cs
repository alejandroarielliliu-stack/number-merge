using System;
using System.Numerics;
using NUnit.Framework;
using NumberDrop.AI;
using NumberDrop.Application;
using NumberDrop.Domain;

namespace NumberDrop.Tests.EditMode
{
    public sealed class NumberDropAdvancedHeuristicTests
    {
        [Test]
        public void Decide_IsDeterministicValidAndDoesNotMutateTheSession()
        {
            NumberDropSimulation simulation = new NumberDropSimulation();
            NumberDropHeuristicPolicy opening = new NumberDropHeuristicPolicy();
            NumberDropAdvancedHeuristicPolicy policy =
                new NumberDropAdvancedHeuristicPolicy();
            simulation.Reset(812345UL);

            for (int turn = 0; turn < 35 && !simulation.IsGameOver; turn++)
            {
                bool[] openingMask = simulation.GetValidActions();
                simulation.PlayColumn(opening.ChooseAction(
                    simulation.GetState(),
                    openingMask));
            }

            NumberDropSimulationState before = simulation.GetState();
            GeneratorState randomBefore = simulation.Session.RandomState;
            long nextTileIdBefore = simulation.Session.NextTileId;
            int undoBefore = simulation.Session.UndoCount;
            bool[] valid = simulation.GetValidActions();

            NumberDropAdvancedHeuristicDecision first = policy.Decide(
                simulation.Session,
                before,
                valid);
            NumberDropAdvancedHeuristicDecision repeated = policy.Decide(
                simulation.Session,
                before,
                valid);

            Assert.That(first.Action, Is.EqualTo(repeated.Action));
            Assert.That(first.ActionValues, Is.EqualTo(repeated.ActionValues));
            Assert.That(first.EvaluatedTransitions,
                Is.EqualTo(repeated.EvaluatedTransitions));
            Assert.That(valid[first.Action], Is.True);
            Assert.That(simulation.Session.RandomState, Is.EqualTo(randomBefore));
            Assert.That(simulation.Session.NextTileId, Is.EqualTo(nextTileIdBefore));
            Assert.That(simulation.Session.UndoCount, Is.EqualTo(undoBefore));
            AssertStatesEqual(before, simulation.GetState());
        }

        [Test]
        public void Decide_IsInvariantToHiddenRandomState()
        {
            NumberDropSimulation source = new NumberDropSimulation();
            NumberDropHeuristicPolicy opening = new NumberDropHeuristicPolicy();
            source.Reset(913579UL);
            for (int turn = 0; turn < 45 && !source.IsGameOver; turn++)
            {
                bool[] valid = source.GetValidActions();
                source.PlayColumn(opening.ChooseAction(source.GetState(), valid));
            }

            GameSession firstSession = CloneWithRandomSeed(
                source.Session,
                111UL);
            GameSession secondSession = CloneWithRandomSeed(
                source.Session,
                999999UL);
            NumberDropSimulationState firstState =
                NumberDropStateCapture.FromSession(
                    firstSession,
                    source.Turns,
                    1UL);
            NumberDropSimulationState secondState =
                NumberDropStateCapture.FromSession(
                    secondSession,
                    source.Turns,
                    1UL);
            bool[] mask = NumberDropActionMask.FromState(firstState);
            NumberDropAdvancedHeuristicPolicy policy =
                new NumberDropAdvancedHeuristicPolicy();

            NumberDropAdvancedHeuristicDecision first = policy.Decide(
                firstSession,
                firstState,
                mask);
            NumberDropAdvancedHeuristicDecision second = policy.Decide(
                secondSession,
                secondState,
                mask);

            AssertStatesEqual(firstState, secondState);
            Assert.That(first.Action, Is.EqualTo(second.Action));
            Assert.That(first.ActionValues, Is.EqualTo(second.ActionValues));
        }

        [Test]
        public void WholeEpisode_UsesOnlyValidActionsAndTerminates()
        {
            NumberDropSimulation simulation = new NumberDropSimulation();
            NumberDropAdvancedHeuristicPolicy policy =
                new NumberDropAdvancedHeuristicPolicy();
            simulation.Reset(100037UL);

            int guard = 0;
            while (!simulation.IsGameOver)
            {
                NumberDropSimulationState state = simulation.GetState();
                bool[] valid = simulation.GetValidActions();
                int action = policy.ChooseAction(
                    simulation.Session,
                    state,
                    valid);
                Assert.That(action, Is.InRange(0, valid.Length - 1));
                Assert.That(valid[action], Is.True);
                TurnResult result = simulation.PlayColumn(action);
                Assert.That(result.Accepted, Is.True);
                guard++;
                Assert.That(guard, Is.LessThan(10000));
            }

            Assert.That(simulation.GetState().IsGameOver, Is.True);
        }

        private static GameSession CloneWithRandomSeed(
            GameSession source,
            ulong randomSeed)
        {
            PlayerRecords records = new PlayerRecords(
                source.Records.GlobalScore,
                source.Records.WeeklyScore,
                source.Records.WeekId,
                source.Records.HighestTile,
                source.Records.AcceptedTurns,
                source.Records.MergeGroups);
            return GameSession.CreateCustom(
                source.Rules,
                source.Board,
                source.Current,
                source.Next,
                new SeededRandomSource(randomSeed, GameSession.DefaultStream),
                source.Score,
                source.NextTileId,
                source.IsGameOver,
                records,
                new FixedWeekProvider());
        }

        private static void AssertStatesEqual(
            NumberDropSimulationState expected,
            NumberDropSimulationState actual)
        {
            Assert.That(actual.Rows, Is.EqualTo(expected.Rows));
            Assert.That(actual.Columns, Is.EqualTo(expected.Columns));
            Assert.That(actual.GetCellsRowMajor(), Is.EqualTo(
                expected.GetCellsRowMajor()));
            Assert.That(actual.Current, Is.EqualTo(expected.Current));
            Assert.That(actual.Next, Is.EqualTo(expected.Next));
            Assert.That(actual.MaximumUnlocked, Is.EqualTo(expected.MaximumUnlocked));
            Assert.That(actual.Difficulty, Is.EqualTo(expected.Difficulty));
            Assert.That(actual.Score, Is.EqualTo(expected.Score));
            Assert.That(actual.Turns, Is.EqualTo(expected.Turns));
            Assert.That(actual.IsGameOver, Is.EqualTo(expected.IsGameOver));
            Assert.That(actual.Seed, Is.EqualTo(expected.Seed));
        }

        private sealed class FixedWeekProvider : IWeekProvider
        {
            public string GetCurrentWeekId()
            {
                return "AI-ADVANCED-HEURISTIC-TEST";
            }
        }
    }
}
