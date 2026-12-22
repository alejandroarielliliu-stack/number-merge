using System;
using System.IO;
using System.Numerics;
using NUnit.Framework;
using NumberDrop.AI;
using NumberDrop.AI.Showcase;
using NumberDrop.Application;
using NumberDrop.Domain;
using Unity.InferenceEngine;
using UnityEditor;

namespace NumberDrop.Tests.EditMode
{
    public sealed class NumberDropAIShowcaseTests
    {
        private const string Ppo10ModelPath =
            "Assets/Models/NumberDrop/PPO-10M.onnx";
        private const string Ppo8ModelPath =
            "Assets/Models/NumberDrop/PPO-8M.onnx";

        [Test]
        public void ActionMask_StateAndSimulationStayIdenticalForWholeEpisode()
        {
            NumberDropSimulation simulation = new NumberDropSimulation();
            NumberDropHeuristicPolicy heuristic = new NumberDropHeuristicPolicy();
            simulation.Reset(100037UL);

            int guard = 0;
            while (!simulation.IsGameOver)
            {
                NumberDropSimulationState state = simulation.GetState();
                bool[] fromSimulation =
                    NumberDropActionMask.FromSimulation(simulation);
                bool[] fromState = NumberDropActionMask.FromState(state);

                Assert.That(fromState, Is.EqualTo(fromSimulation));
                int action = heuristic.ChooseAction(state, fromSimulation);
                Assert.That(fromSimulation[action], Is.True);
                simulation.PlayColumn(action);
                guard++;
                Assert.That(guard, Is.LessThan(100000));
            }

            Assert.That(
                NumberDropActionMask.FromState(simulation.GetState()),
                Is.All.False);
        }

        [Test]
        public void Reflection_IsAnExactInvolutionForStateMaskAndActions()
        {
            NumberDropSimulation simulation = new NumberDropSimulation();
            simulation.Reset(77123UL);
            int[] opening = { 0, 4, 1, 3, 2, 0, 4, 2, 1, 3 };
            for (int i = 0; i < opening.Length; i++)
            {
                if (simulation.CanDrop(opening[i]))
                    simulation.PlayColumn(opening[i]);
            }

            NumberDropSimulationState original = simulation.GetState();
            NumberDropSimulationState roundTrip =
                NumberDropStateReflection.Reflect(
                    NumberDropStateReflection.Reflect(original));
            AssertStatesEqual(original, roundTrip);

            bool[] mask = NumberDropActionMask.FromState(original);
            Assert.That(
                NumberDropStateReflection.ReflectMask(
                    NumberDropStateReflection.ReflectMask(mask)),
                Is.EqualTo(mask));
            for (int action = 0; action < original.Columns; action++)
            {
                Assert.That(
                    NumberDropStateReflection.ReflectAction(
                        NumberDropStateReflection.ReflectAction(
                            action,
                            original.Columns),
                        original.Columns),
                    Is.EqualTo(action));
            }
        }

        [Test]
        public void CounterfactualAnalysis_DoesNotMutateAuthoritativeSession()
        {
            NumberDropSimulation simulation = new NumberDropSimulation();
            simulation.Reset(100000UL);
            for (int i = 0; i < 30 && !simulation.IsGameOver; i++)
            {
                bool[] openingMask = simulation.GetValidActions();
                int openingAction = Array.FindIndex(
                    openingMask,
                    value => value);
                simulation.PlayColumn(openingAction);
            }

            NumberDropSimulationState before = simulation.GetState();
            bool[] valid = simulation.GetValidActions();
            NumberDropCounterfactualAnalysis first =
                NumberDropCounterfactualAnalyzer.Analyze(
                    simulation.Session,
                    before,
                    valid);
            NumberDropCounterfactualAnalysis second =
                NumberDropCounterfactualAnalyzer.Analyze(
                    simulation.Session,
                    before,
                    valid);

            AssertStatesEqual(before, simulation.GetState());
            Assert.That(second.HeuristicAction, Is.EqualTo(first.HeuristicAction));
            Assert.That(
                second.ImmediateScoresByAction,
                Is.EqualTo(first.ImmediateScoresByAction));
            Assert.That(
                second.LegalColumnsAfterByAction,
                Is.EqualTo(first.LegalColumnsAfterByAction));
        }

        [Test]
        public void TraceCsv_WritesRequiredReplayFieldsWithoutColumnDrift()
        {
            NumberDropSimulation simulation = new NumberDropSimulation();
            simulation.Reset(42UL);
            NumberDropSimulationState before = simulation.GetState();
            bool[] valid = simulation.GetValidActions();
            NumberDropCounterfactualAnalysis analysis =
                NumberDropCounterfactualAnalyzer.Analyze(
                    simulation.Session,
                    before,
                    valid);
            int action = analysis.HeuristicAction;
            TurnResult result = simulation.PlayColumn(action);
            NumberDropSimulationState after = simulation.GetState();
            NumberDropTurnTrace trace = NumberDropTurnTrace.Create(
                "test,\"quoted\"",
                "PPO-10M.onnx",
                before,
                valid,
                action,
                analysis,
                result,
                after,
                1.25d,
                0.5d,
                "0.1|0.2|0.3|0.2|0.2");
            string path = Path.Combine(
                Path.GetTempPath(),
                "numberdrop-showcase-" + Guid.NewGuid().ToString("N") + ".csv");

            try
            {
                using (NumberDropTurnTraceCsvWriter writer =
                    new NumberDropTurnTraceCsvWriter(path))
                {
                    writer.Write(trace);
                }

                string[] lines = File.ReadAllLines(path);
                Assert.That(lines, Has.Length.EqualTo(2));
                Assert.That(lines[0], Does.Contain("seed"));
                Assert.That(lines[0], Does.Contain("board_before"));
                Assert.That(lines[0], Does.Contain("action_distribution"));
                Assert.That(lines[1], Does.Contain("\"test,\"\"quoted\"\"\""));
                Assert.That(lines[1], Does.Contain("\"42\""));
                Assert.That(lines[1], Does.Contain(
                    "\"" + NumberDropBoardDiagnostics.SerializeBoard(before) + "\""));
                Assert.That(lines[1], Does.Contain(
                    "\"" + NumberDropBoardDiagnostics.SerializeBoard(after) + "\""));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [TestCase(100000UL, "12948", 249, "1024")]
        [TestCase(100073UL, "18494", 366, "1024")]
        [TestCase(100097UL, "24607", 446, "1024")]
        public void Ppo10SentisInference_ReproducesArchivedEpisodeExactly(
            ulong seed,
            string expectedScore,
            int expectedTurns,
            string expectedMaximum)
        {
            AssertModelEpisode(
                Ppo10ModelPath,
                seed,
                expectedScore,
                expectedTurns,
                expectedMaximum);
        }

        [TestCase(100000UL, "6692", 178, "512")]
        [TestCase(100073UL, "7758", 228, "512")]
        [TestCase(100097UL, "17023", 363, "1024")]
        public void Ppo8SentisInference_ReproducesArchivedEpisodeExactly(
            ulong seed,
            string expectedScore,
            int expectedTurns,
            string expectedMaximum)
        {
            AssertModelEpisode(
                Ppo8ModelPath,
                seed,
                expectedScore,
                expectedTurns,
                expectedMaximum);
        }

        private static void AssertModelEpisode(
            string modelPath,
            ulong seed,
            string expectedScore,
            int expectedTurns,
            string expectedMaximum)
        {
            ModelAsset model =
                AssetDatabase.LoadAssetAtPath<ModelAsset>(modelPath);
            Assert.That(
                model,
                Is.Not.Null,
                modelPath + " failed to import as ModelAsset.");

            NumberDropSimulation simulation = new NumberDropSimulation();
            simulation.Reset(seed);
            using (NumberDropSentisPolicy policy = new NumberDropSentisPolicy())
            {
                policy.Load(model);
                int guard = 0;
                while (!simulation.IsGameOver)
                {
                    bool[] valid = simulation.GetValidActions();
                    NumberDropPolicyDecision decision =
                        policy.Decide(simulation.GetState(), valid);
                    Assert.That(decision.Action, Is.InRange(0, 4));
                    Assert.That(valid[decision.Action], Is.True);
                    if (decision.Distribution != null)
                    {
                        AssertDistribution(
                            decision.Distribution,
                            valid,
                            decision.Action);
                    }

                    TurnResult result = simulation.PlayColumn(decision.Action);
                    Assert.That(result.Accepted, Is.True);
                    guard++;
                    Assert.That(guard, Is.LessThan(100000));
                }
            }

            NumberDropSimulationState final = simulation.GetState();
            Assert.That(final.Score, Is.EqualTo(BigInteger.Parse(expectedScore)));
            Assert.That(final.Turns, Is.EqualTo(expectedTurns));
            Assert.That(
                final.GetHighestTileOrDefault(new TileValue(2)).Number,
                Is.EqualTo(BigInteger.Parse(expectedMaximum)));
        }

        private static void AssertDistribution(
            float[] distribution,
            bool[] valid,
            int selectedAction)
        {
            Assert.That(distribution, Has.Length.EqualTo(valid.Length));
            double sum = 0d;
            int best = -1;
            float bestProbability = float.NegativeInfinity;
            for (int i = 0; i < distribution.Length; i++)
            {
                Assert.That(float.IsNaN(distribution[i]), Is.False);
                Assert.That(float.IsInfinity(distribution[i]), Is.False);
                Assert.That(distribution[i], Is.GreaterThanOrEqualTo(0f));
                if (!valid[i])
                    Assert.That(distribution[i], Is.LessThan(0.000001f));
                if (distribution[i] > bestProbability)
                {
                    bestProbability = distribution[i];
                    best = i;
                }

                sum += distribution[i];
            }

            Assert.That(sum, Is.EqualTo(1d).Within(0.0001d));
            Assert.That(best, Is.InRange(0, valid.Length - 1));
            Assert.That(best, Is.EqualTo(selectedAction));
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
    }
}
