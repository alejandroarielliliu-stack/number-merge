using System;
using System.Collections.Generic;
using NumberDrop.Domain;
using Unity.InferenceEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using UnityEngine;

namespace NumberDrop.AI
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class NumberDropTrainingBootstrap : MonoBehaviour
    {
        [Header("Training")]
        [SerializeField, Range(1, 256)] private int parallelEnvironments = 32;
        [SerializeField] private GameDifficulty difficulty = GameDifficulty.Normal;
        [SerializeField] private MergeMode mergeMode = MergeMode.Adjacent;
        [SerializeField] private long baseSeed = 20260728L;
        [SerializeField, Min(1f)] private float rewardScale = 1024f;
        [SerializeField] private float terminalPenalty = -1f;
        [SerializeField, Range(1f, 100f)] private float simulationTimeScale = 20f;

        [Header("Inference / evaluation")]
        [SerializeField] private ModelAsset inferenceModel;
        [SerializeField] private bool deterministicInference = true;
        [SerializeField] private bool evaluationMode;
        [SerializeField, Min(1)] private int evaluationGames = 100;
        [SerializeField] private long evaluationSeedStart = 100000L;
        [SerializeField] private string evaluationOutputPath;

        private readonly List<GameObject> _instances = new List<GameObject>();
        private float _previousTimeScale;
        private int _previousVSync;
        private int _previousTargetFrameRate;
        private bool _headlessSmokeMode;

        public int ParallelEnvironments { get { return parallelEnvironments; } }
        public bool EvaluationMode { get { return evaluationMode; } }

        private void Awake()
        {
            _previousTimeScale = Time.timeScale;
            _previousVSync = QualitySettings.vSyncCount;
            _previousTargetFrameRate = UnityEngine.Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            UnityEngine.Application.targetFrameRate = -1;
            Time.timeScale = simulationTimeScale;

            if (evaluationMode && inferenceModel == null)
            {
                Debug.LogError(
                    "Number Drop evaluation mode requires an assigned trained ModelAsset.",
                    this);
                enabled = false;
                return;
            }

            NumberDropTrainingMetrics metrics = GetComponent<NumberDropTrainingMetrics>();
            if (metrics == null) metrics = gameObject.AddComponent<NumberDropTrainingMetrics>();
            int smokeEpisodes = GetCommandLineInteger("--numberdrop-smoke-episodes");
            _headlessSmokeMode = smokeEpisodes > 0;
            if (_headlessSmokeMode)
            {
                metrics.ConfigureHeadlessSmoke(smokeEpisodes);
            }

            int instanceCount = evaluationMode
                ? Mathf.Min(parallelEnvironments, evaluationGames)
                : parallelEnvironments;
            ulong[] evaluationSeeds = evaluationMode ? CreateEvaluationSeeds() : null;
            if (evaluationMode)
            {
                metrics.ConfigureEvaluation(
                    evaluationSeeds,
                    difficulty,
                    GetEvaluationOutputFromCommandLine(),
                    HasCommandLineFlag("--numberdrop-evaluation-quit"));
            }

            for (int index = 0; index < instanceCount; index++)
            {
                IList<ulong> assignedSeeds = evaluationMode
                    ? GetInterleavedSeeds(evaluationSeeds, index, instanceCount)
                    : null;
                CreateEnvironment(index, metrics, assignedSeeds);
            }
        }

        private void CreateEnvironment(
            int index,
            NumberDropTrainingMetrics metrics,
            IList<ulong> evaluationSeeds)
        {
            GameObject instance = new GameObject("NumberDropEnvironment_" + index);
            instance.SetActive(false);
            instance.transform.SetParent(transform, false);

            NumberDropEnvironment environment = instance.AddComponent<NumberDropEnvironment>();
            environment.Configure(
                difficulty,
                mergeMode,
                index,
                unchecked((ulong)baseSeed),
                rewardScale,
                terminalPenalty);
            if (evaluationSeeds != null)
            {
                environment.ConfigureEvaluationSeeds(evaluationSeeds);
            }

            BehaviorParameters behavior = instance.AddComponent<BehaviorParameters>();
            behavior.BehaviorName = "NumberDrop";
            behavior.BrainParameters.VectorObservationSize =
                NumberDropStateEncoder.ObservationSize;
            behavior.BrainParameters.NumStackedVectorObservations = 1;
            behavior.BrainParameters.ActionSpec =
                ActionSpec.MakeDiscrete(NumberDropSimulation.ActionCount);
            behavior.DeterministicInference = deterministicInference;
            behavior.Model = inferenceModel;
            behavior.BehaviorType = inferenceModel == null
                ? (_headlessSmokeMode ? BehaviorType.HeuristicOnly : BehaviorType.Default)
                : BehaviorType.InferenceOnly;

            NumberDropAgent agent = instance.AddComponent<NumberDropAgent>();
            agent.MaxStep = 0;
            agent.Configure(environment, metrics);

            // DecisionRequester requires an Agent. Add it only after the concrete
            // NumberDropAgent exists so Unity does not insert a second base Agent.
            DecisionRequester requester = instance.AddComponent<DecisionRequester>();
            requester.DecisionPeriod = 1;
            requester.DecisionStep = 0;
            requester.TakeActionsBetweenDecisions = true;
            _instances.Add(instance);
            instance.SetActive(true);
        }

        private ulong[] CreateEvaluationSeeds()
        {
            ulong[] seeds = new ulong[evaluationGames];
            ulong start = unchecked((ulong)evaluationSeedStart);
            for (int i = 0; i < seeds.Length; i++)
            {
                seeds[i] = unchecked(start + (ulong)i);
            }

            return seeds;
        }

        private static IList<ulong> GetInterleavedSeeds(
            ulong[] allSeeds,
            int offset,
            int stride)
        {
            List<ulong> result = new List<ulong>();
            for (int i = offset; i < allSeeds.Length; i += stride)
            {
                result.Add(allSeeds[i]);
            }

            return result;
        }

        private string GetEvaluationOutputFromCommandLine()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (string.Equals(
                    arguments[i],
                    "--numberdrop-evaluation-output",
                    StringComparison.Ordinal))
                {
                    return arguments[i + 1];
                }
            }

            return evaluationOutputPath;
        }

        private static bool HasCommandLineFlag(string flag)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length; i++)
            {
                if (string.Equals(arguments[i], flag, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static int GetCommandLineInteger(string key)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int i = 0; i < arguments.Length - 1; i++)
            {
                if (!string.Equals(arguments[i], key, StringComparison.Ordinal)) continue;
                int parsed;
                return int.TryParse(arguments[i + 1], out parsed) ? parsed : 0;
            }

            return 0;
        }

        private void OnDestroy()
        {
            Time.timeScale = _previousTimeScale;
            QualitySettings.vSyncCount = _previousVSync;
            UnityEngine.Application.targetFrameRate = _previousTargetFrameRate;
        }
    }
}
