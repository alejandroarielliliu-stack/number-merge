using System;
using NumberDrop.Domain;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Policies;
using Unity.MLAgents.Sensors;
using UnityEngine;

namespace NumberDrop.AI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NumberDropEnvironment))]
    [RequireComponent(typeof(BehaviorParameters))]
    public sealed class NumberDropAgent : Agent
    {
        private NumberDropEnvironment _environment;
        private NumberDropTrainingMetrics _metrics;
        private NumberDropHeuristicPolicy _heuristic;
        private float[] _observationBuffer;
        private bool _episodeActive;

        public NumberDropEnvironment Environment { get { return _environment; } }

        public void Configure(
            NumberDropEnvironment environment,
            NumberDropTrainingMetrics metrics)
        {
            _environment = environment != null
                ? environment
                : throw new ArgumentNullException(nameof(environment));
            _metrics = metrics;
        }

        public override void Initialize()
        {
            if (_environment == null)
            {
                _environment = GetComponent<NumberDropEnvironment>();
            }

            _heuristic = new NumberDropHeuristicPolicy();
            _observationBuffer = new float[NumberDropStateEncoder.ObservationSize];
        }

        public override void OnEpisodeBegin()
        {
            _episodeActive = _environment.BeginEpisode();
            if (_episodeActive) return;

            DecisionRequester requester = GetComponent<DecisionRequester>();
            if (requester != null) requester.enabled = false;
            enabled = false;
        }

        public override void CollectObservations(VectorSensor sensor)
        {
            if (!_episodeActive)
            {
                for (int i = 0; i < NumberDropStateEncoder.ObservationSize; i++)
                {
                    sensor.AddObservation(0f);
                }

                return;
            }

            NumberDropStateEncoder.Encode(
                _environment.Simulation.GetState(),
                _observationBuffer);
            for (int i = 0; i < _observationBuffer.Length; i++)
            {
                sensor.AddObservation(_observationBuffer[i]);
            }
        }

        public override void WriteDiscreteActionMask(IDiscreteActionMask actionMask)
        {
            if (!_episodeActive || _environment.Simulation.IsGameOver)
            {
                return;
            }

            bool[] valid = GetValidActions();
            bool anyValid = false;
            for (int column = 0; column < valid.Length; column++)
            {
                anyValid |= valid[column];
            }

            // ML-Agents forbids masking every action. A logically terminal board is
            // ended in OnActionReceived before another decision is requested.
            if (!anyValid) return;
            for (int column = 0; column < valid.Length; column++)
            {
                if (!valid[column])
                {
                    actionMask.SetActionEnabled(0, column, false);
                }
            }
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            if (!_episodeActive) return;
            if (_environment.Simulation.IsGameOver)
            {
                FinishEpisode();
                return;
            }

            int column = actions.DiscreteActions[0];
            if (!_environment.Simulation.CanDrop(column))
            {
                // A masked action should never arrive. Do not invent an auxiliary
                // reward or alter the game; simply leave the state unchanged.
                return;
            }

            TurnResult result = _environment.Simulation.PlayColumn(column);
            AddReward(_environment.GetScoreReward(result.ScoreGained));
            if (result.GameOver)
            {
                AddReward(_environment.TerminalPenalty);
                FinishEpisode();
            }
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            int action = 0;
            if (_episodeActive)
            {
                bool[] valid = GetValidActions();
                int selected = _heuristic.ChooseAction(
                    _environment.Simulation.GetState(),
                    valid);
                if (selected >= 0) action = selected;
            }

            ActionSegment<int> discreteActions = actionsOut.DiscreteActions;
            discreteActions[0] = action;
        }

        private bool[] GetValidActions()
        {
            return NumberDropActionMask.FromSimulation(_environment.Simulation);
        }

        private void FinishEpisode()
        {
            if (!_episodeActive) return;
            NumberDropSimulationState finalState = _environment.Simulation.GetState();
            _environment.CompleteEpisode();
            _episodeActive = false;
            if (_metrics != null)
            {
                _metrics.ReportEpisode(
                    _environment.EnvironmentIndex,
                    finalState,
                    GetCumulativeReward());
            }

            EndEpisode();
        }
    }
}
