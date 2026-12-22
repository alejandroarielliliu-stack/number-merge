using System;
using System.Diagnostics;
using System.Globalization;
using NumberDrop.Domain;
using Unity.InferenceEngine;

namespace NumberDrop.AI.Showcase
{
    public enum NumberDropShowcasePolicyKind
    {
        Ppo10M,
        Ppo8M,
        Heuristic,
        AdvancedHeuristic,
        Random
    }

    public sealed class NumberDropPolicyDecision
    {
        public int Action { get; internal set; }
        public double Milliseconds { get; internal set; }
        public float[] Distribution { get; internal set; }
        public string DistributionStatus { get; internal set; }

        public string SerializeDistribution()
        {
            if (Distribution == null || Distribution.Length == 0)
                return DistributionStatus ?? "N/D";
            string[] values = new string[Distribution.Length];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = Distribution[i].ToString(
                    "0.000000",
                    CultureInfo.InvariantCulture);
            }

            return string.Join("|", values);
        }

        public string SerializeDistributionCompact()
        {
            if (Distribution == null || Distribution.Length == 0)
                return DistributionStatus ?? "N/D";
            string[] values = new string[Distribution.Length];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = Distribution[i].ToString(
                    "0.000",
                    CultureInfo.InvariantCulture);
            }

            return string.Join("|", values);
        }
    }

    public sealed class NumberDropSentisPolicy : IDisposable
    {
        private const string ObservationInput = "obs_0";
        private const string ActionMaskInput = "action_masks";
        private const string DeterministicActionOutput =
            "deterministic_discrete_actions";
        private const string DiagnosticProbabilityOutput =
            "numberdrop_policy_probabilities";

        private Worker _worker;
        private bool _probabilitiesAvailable;

        public ModelAsset ModelAsset { get; private set; }

        public void Load(ModelAsset modelAsset)
        {
            if (modelAsset == null) throw new ArgumentNullException(nameof(modelAsset));
            DisposeWorker();
            Model model = ModelLoader.Load(modelAsset);
            Layer softmax = null;
            int softmaxCount = 0;
            for (int i = 0; i < model.layers.Count; i++)
            {
                Layer layer = model.layers[i];
                if (!string.Equals(layer.opName, "Softmax", StringComparison.Ordinal))
                    continue;
                softmax = layer;
                softmaxCount++;
            }

            _probabilitiesAvailable =
                softmaxCount == 1 &&
                softmax != null &&
                softmax.outputs != null &&
                softmax.outputs.Length == 1;
            if (_probabilitiesAvailable)
            {
                model.AddOutput(
                    DiagnosticProbabilityOutput,
                    softmax.outputs[0]);
            }

            _worker = new Worker(model, BackendType.CPU);
            ModelAsset = modelAsset;
        }

        public NumberDropPolicyDecision Decide(
            NumberDropSimulationState state,
            bool[] validActions)
        {
            if (_worker == null || ModelAsset == null)
                throw new InvalidOperationException("A PPO model must be loaded first.");
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (validActions == null) throw new ArgumentNullException(nameof(validActions));
            if (validActions.Length != NumberDropSimulation.ActionCount)
                throw new ArgumentException("Exactly five action-mask values are required.");
            if (NumberDropActionMask.CountValid(validActions) == 0)
                throw new InvalidOperationException("No decision is valid in a terminal state.");

            float[] observations = NumberDropStateEncoder.Encode(state);
            float[] mask = new float[validActions.Length];
            for (int i = 0; i < mask.Length; i++)
                mask[i] = validActions[i] ? 1f : 0f;

            Stopwatch stopwatch = Stopwatch.StartNew();
            using (Tensor<float> observationTensor = new Tensor<float>(
                new TensorShape(1, NumberDropStateEncoder.ObservationSize),
                observations))
            using (Tensor<float> maskTensor = new Tensor<float>(
                new TensorShape(1, NumberDropSimulation.ActionCount),
                mask))
            {
                _worker.Schedule(new Tensor[] { observationTensor, maskTensor });
            }

            int action;
            Tensor<int> actionOutput =
                _worker.PeekOutput(DeterministicActionOutput) as Tensor<int>;
            if (actionOutput == null)
                throw new InvalidOperationException(
                    "The ONNX model does not expose deterministic discrete actions.");
            using (Tensor<int> cpuAction = actionOutput.ReadbackAndClone())
            {
                int[] values = cpuAction.DownloadToArray();
                if (values.Length != 1)
                    throw new InvalidOperationException(
                        "The deterministic action output has an unexpected shape.");
                action = values[0];
            }

            float[] probabilities = null;
            string distributionStatus = null;
            if (_probabilitiesAvailable)
            {
                Tensor<float> probabilityOutput =
                    _worker.PeekOutput(DiagnosticProbabilityOutput) as Tensor<float>;
                if (probabilityOutput != null)
                {
                    using (Tensor<float> cpuProbabilities =
                        probabilityOutput.ReadbackAndClone())
                    {
                        probabilities = cpuProbabilities.DownloadToArray();
                    }
                }
            }

            stopwatch.Stop();
            if (probabilities == null ||
                probabilities.Length != NumberDropSimulation.ActionCount)
            {
                probabilities = null;
                distributionStatus =
                    "N/D: el ONNX no expone una distribución compatible";
            }

            if (action < 0 || action >= validActions.Length ||
                !validActions[action])
            {
                throw new InvalidOperationException(
                    "PPO selected an invalid masked action: " + action);
            }

            return new NumberDropPolicyDecision
            {
                Action = action,
                Milliseconds = stopwatch.Elapsed.TotalMilliseconds,
                Distribution = probabilities,
                DistributionStatus = distributionStatus
            };
        }

        public void Dispose()
        {
            DisposeWorker();
            ModelAsset = null;
        }

        private void DisposeWorker()
        {
            if (_worker != null) _worker.Dispose();
            _worker = null;
            _probabilitiesAvailable = false;
        }
    }
}
