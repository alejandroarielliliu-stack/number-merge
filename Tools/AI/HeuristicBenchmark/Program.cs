using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using NumberDrop.AI;
using NumberDrop.Application;
using NumberDrop.Domain;

internal static class Program
{
    private static int Main(string[] arguments)
    {
        try
        {
            Options options = Options.Parse(arguments);
            ValidationSummary validation = ValidatePolicy();
            ulong[] seeds = new ulong[options.Games];
            for (int i = 0; i < seeds.Length; i++)
                seeds[i] = checked(options.SeedStart + (ulong)i);

            PolicyRun classic = RunClassic(seeds, options.Difficulty);
            PolicyRun advanced = RunAdvanced(seeds, options.Difficulty);
            Comparison comparison = Comparison.Create(classic, advanced);
            BenchmarkReport report = new BenchmarkReport
            {
                schemaVersion = 1,
                generatedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                seedStart = options.SeedStart.ToString(CultureInfo.InvariantCulture),
                games = options.Games,
                difficulty = options.Difficulty.ToString(),
                validation = validation,
                classic = classic.Summarize(),
                advanced = advanced.Summarize(),
                comparison = comparison,
                classicEpisodes = classic.Episodes,
                advancedEpisodes = advanced.Episodes
            };

            JsonSerializerOptions jsonOptions = new JsonSerializerOptions
            {
                WriteIndented = true,
                IncludeFields = true
            };
            string json = JsonSerializer.Serialize(report, jsonOptions);
            Console.WriteLine(json);
            if (!string.IsNullOrWhiteSpace(options.Output))
            {
                string fullPath = Path.GetFullPath(options.Output);
                string directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);
                if (File.Exists(fullPath))
                {
                    throw new IOException(
                        "Refusing to overwrite an existing benchmark: " + fullPath);
                }

                File.WriteAllText(fullPath, json);
            }

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static PolicyRun RunClassic(ulong[] seeds, GameDifficulty difficulty)
    {
        NumberDropHeuristicPolicy policy = new NumberDropHeuristicPolicy();
        return Run(
            "heuristic",
            seeds,
            difficulty,
            (simulation, state, valid) =>
                policy.ChooseAction(state, valid));
    }

    private static ValidationSummary ValidatePolicy()
    {
        const int RequiredStates = 100;
        NumberDropAdvancedHeuristicPolicy policy =
            new NumberDropAdvancedHeuristicPolicy();
        NumberDropHeuristicPolicy opening = new NumberDropHeuristicPolicy();
        NumberDropSimulation simulation = new NumberDropSimulation();
        int checkedStates = 0;
        ulong episodeSeed = 8100000UL;
        simulation.Reset(episodeSeed);

        while (checkedStates < RequiredStates)
        {
            if (simulation.IsGameOver)
            {
                episodeSeed++;
                simulation.Reset(episodeSeed);
            }

            NumberDropSimulationState before = simulation.GetState();
            GeneratorState randomBefore = simulation.Session.RandomState;
            long nextTileIdBefore = simulation.Session.NextTileId;
            int undoBefore = simulation.Session.UndoCount;
            bool[] valid = simulation.GetValidActions();
            GameSession firstSession = CloneWithRandomSeed(
                simulation.Session,
                111UL + (ulong)checkedStates);
            GameSession secondSession = CloneWithRandomSeed(
                simulation.Session,
                999999UL + (ulong)checkedStates);
            NumberDropSimulationState firstState = NumberDropStateCapture.FromSession(
                firstSession,
                before.Turns,
                before.Seed);
            NumberDropSimulationState secondState = NumberDropStateCapture.FromSession(
                secondSession,
                before.Turns,
                before.Seed);

            NumberDropAdvancedHeuristicDecision first = policy.Decide(
                firstSession,
                firstState,
                valid);
            NumberDropAdvancedHeuristicDecision second = policy.Decide(
                secondSession,
                secondState,
                valid);
            if (first.Action != second.Action ||
                !EqualValues(first.ActionValues, second.ActionValues))
            {
                throw new InvalidOperationException(
                    "Advanced heuristic depends on hidden random state.");
            }

            NumberDropAdvancedHeuristicDecision authoritative = policy.Decide(
                simulation.Session,
                before,
                valid);
            if (authoritative.Action != first.Action ||
                !EqualValues(authoritative.ActionValues, first.ActionValues))
            {
                throw new InvalidOperationException(
                    "Advanced heuristic differs between equivalent visible states.");
            }

            if (!simulation.Session.RandomState.Equals(randomBefore) ||
                simulation.Session.NextTileId != nextTileIdBefore ||
                simulation.Session.UndoCount != undoBefore ||
                !StatesEqual(before, simulation.GetState()))
            {
                throw new InvalidOperationException(
                    "Advanced heuristic mutated the authoritative session.");
            }

            int action = checkedStates < 20
                ? opening.ChooseAction(before, valid)
                : authoritative.Action;
            simulation.PlayColumn(action);
            checkedStates++;
        }

        return new ValidationSummary
        {
            checkedStates = checkedStates,
            hiddenRandomInvariant = true,
            authoritativeStateUnchanged = true,
            invalidActions = 0
        };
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
            new BenchmarkWeekProvider());
    }

    private static bool EqualValues(double[] left, double[] right)
    {
        if (left == null || right == null || left.Length != right.Length)
            return false;
        for (int i = 0; i < left.Length; i++)
            if (!left[i].Equals(right[i])) return false;
        return true;
    }

    private static bool StatesEqual(
        NumberDropSimulationState left,
        NumberDropSimulationState right)
    {
        if (left.Rows != right.Rows ||
            left.Columns != right.Columns ||
            left.Current != right.Current ||
            left.Next != right.Next ||
            left.MaximumUnlocked != right.MaximumUnlocked ||
            left.Difficulty != right.Difficulty ||
            left.Score != right.Score ||
            left.Turns != right.Turns ||
            left.IsGameOver != right.IsGameOver ||
            left.Seed != right.Seed)
        {
            return false;
        }

        TileValue?[] leftCells = left.GetCellsRowMajor();
        TileValue?[] rightCells = right.GetCellsRowMajor();
        if (leftCells.Length != rightCells.Length) return false;
        for (int i = 0; i < leftCells.Length; i++)
            if (!leftCells[i].Equals(rightCells[i])) return false;
        return true;
    }

    private static PolicyRun RunAdvanced(ulong[] seeds, GameDifficulty difficulty)
    {
        NumberDropAdvancedHeuristicPolicy policy =
            new NumberDropAdvancedHeuristicPolicy();
        return Run(
            "advanced-heuristic",
            seeds,
            difficulty,
            (simulation, state, valid) =>
                policy.ChooseAction(simulation.Session, state, valid));
    }

    private static PolicyRun Run(
        string name,
        ulong[] seeds,
        GameDifficulty difficulty,
        Func<NumberDropSimulation, NumberDropSimulationState, bool[], int> choose)
    {
        PolicyRun run = new PolicyRun(name, seeds.Length);
        Stopwatch policyClock = new Stopwatch();
        for (int game = 0; game < seeds.Length; game++)
        {
            NumberDropSimulation simulation = new NumberDropSimulation(difficulty);
            simulation.Reset(seeds[game]);
            int decisions = 0;
            while (!simulation.IsGameOver)
            {
                NumberDropSimulationState state = simulation.GetState();
                bool[] valid = simulation.GetValidActions();
                policyClock.Start();
                int action = choose(simulation, state, valid);
                policyClock.Stop();
                if (action < 0 || action >= valid.Length || !valid[action])
                    throw new InvalidOperationException(name + " returned an invalid action.");
                simulation.PlayColumn(action);
                decisions++;
                if (decisions >= 100000)
                    throw new InvalidOperationException(name + " exceeded the episode watchdog.");
            }

            NumberDropSimulationState finalState = simulation.GetState();
            run.Episodes[game] = new Episode
            {
                seed = seeds[game].ToString(CultureInfo.InvariantCulture),
                score = finalState.Score.ToString(CultureInfo.InvariantCulture),
                turns = finalState.Turns,
                maximumTile = finalState.GetHighestTileOrDefault(
                    new TileValue(2)).Number.ToString(CultureInfo.InvariantCulture)
            };
            run.Decisions += decisions;
        }

        run.DecisionMilliseconds = policyClock.Elapsed.TotalMilliseconds;
        return run;
    }

    private sealed class Options
    {
        public int Games = 20;
        public ulong SeedStart = 5000000UL;
        public GameDifficulty Difficulty = GameDifficulty.Normal;
        public string Output;

        public static Options Parse(string[] arguments)
        {
            Options options = new Options();
            for (int i = 0; i < arguments.Length; i++)
            {
                string argument = arguments[i];
                if (argument == "--games")
                    options.Games = int.Parse(RequireValue(arguments, ref i), CultureInfo.InvariantCulture);
                else if (argument == "--seed-start")
                    options.SeedStart = ulong.Parse(RequireValue(arguments, ref i), CultureInfo.InvariantCulture);
                else if (argument == "--difficulty")
                    options.Difficulty = (GameDifficulty)Enum.Parse(
                        typeof(GameDifficulty),
                        RequireValue(arguments, ref i),
                        true);
                else if (argument == "--output")
                    options.Output = RequireValue(arguments, ref i);
                else
                    throw new ArgumentException("Unknown argument: " + argument);
            }

            if (options.Games <= 0) throw new ArgumentOutOfRangeException("games");
            return options;
        }

        private static string RequireValue(string[] arguments, ref int index)
        {
            if (index + 1 >= arguments.Length)
                throw new ArgumentException("Missing value for " + arguments[index]);
            index++;
            return arguments[index];
        }
    }

    public sealed class PolicyRun
    {
        public PolicyRun(string name, int games)
        {
            Name = name;
            Episodes = new Episode[games];
        }

        public string Name { get; }
        public Episode[] Episodes { get; }
        public long Decisions { get; set; }
        public double DecisionMilliseconds { get; set; }

        public Summary Summarize()
        {
            double[] scores = Episodes
                .Select(episode => (double)BigInteger.Parse(
                    episode.score,
                    CultureInfo.InvariantCulture))
                .OrderBy(value => value)
                .ToArray();
            double[] turns = Episodes
                .Select(episode => (double)episode.turns)
                .OrderBy(value => value)
                .ToArray();
            return new Summary
            {
                policy = Name,
                games = Episodes.Length,
                meanScore = scores.Average(),
                medianScore = Percentile(scores, 0.5d),
                percentile10 = Percentile(scores, 0.1d),
                percentile90 = Percentile(scores, 0.9d),
                meanTurns = turns.Average(),
                decisionCount = Decisions,
                totalDecisionMilliseconds = DecisionMilliseconds,
                meanDecisionMilliseconds = Decisions == 0
                    ? 0d
                    : DecisionMilliseconds / Decisions
            };
        }
    }

    public sealed class BenchmarkReport
    {
        public int schemaVersion;
        public string generatedUtc;
        public string seedStart;
        public int games;
        public string difficulty;
        public ValidationSummary validation;
        public Summary classic;
        public Summary advanced;
        public Comparison comparison;
        public Episode[] classicEpisodes;
        public Episode[] advancedEpisodes;
    }

    public sealed class ValidationSummary
    {
        public int checkedStates;
        public bool hiddenRandomInvariant;
        public bool authoritativeStateUnchanged;
        public int invalidActions;
    }

    public sealed class Episode
    {
        public string seed;
        public string score;
        public int turns;
        public string maximumTile;
    }

    public sealed class Summary
    {
        public string policy;
        public int games;
        public double meanScore;
        public double medianScore;
        public double percentile10;
        public double percentile90;
        public double meanTurns;
        public long decisionCount;
        public double totalDecisionMilliseconds;
        public double meanDecisionMilliseconds;
    }

    public sealed class Comparison
    {
        public double meanPairedScoreDifference;
        public int advancedWins;
        public int ties;
        public int classicWins;

        public static Comparison Create(PolicyRun classic, PolicyRun advanced)
        {
            if (classic.Episodes.Length != advanced.Episodes.Length)
                throw new ArgumentException("Policy episode counts differ.");
            double totalDifference = 0d;
            int advancedWins = 0;
            int ties = 0;
            int classicWins = 0;
            for (int i = 0; i < classic.Episodes.Length; i++)
            {
                BigInteger classicScore = BigInteger.Parse(classic.Episodes[i].score);
                BigInteger advancedScore = BigInteger.Parse(advanced.Episodes[i].score);
                totalDifference += (double)(advancedScore - classicScore);
                int comparison = advancedScore.CompareTo(classicScore);
                if (comparison > 0) advancedWins++;
                else if (comparison < 0) classicWins++;
                else ties++;
            }

            return new Comparison
            {
                meanPairedScoreDifference = totalDifference / classic.Episodes.Length,
                advancedWins = advancedWins,
                ties = ties,
                classicWins = classicWins
            };
        }
    }

    private static double Percentile(double[] sorted, double percentile)
    {
        if (sorted.Length == 1) return sorted[0];
        double position = (sorted.Length - 1) * percentile;
        int lower = (int)Math.Floor(position);
        int upper = (int)Math.Ceiling(position);
        if (lower == upper) return sorted[lower];
        double fraction = position - lower;
        return sorted[lower] + ((sorted[upper] - sorted[lower]) * fraction);
    }

    private sealed class BenchmarkWeekProvider : IWeekProvider
    {
        public string GetCurrentWeekId()
        {
            return "AI-HEURISTIC-BENCHMARK";
        }
    }
}
