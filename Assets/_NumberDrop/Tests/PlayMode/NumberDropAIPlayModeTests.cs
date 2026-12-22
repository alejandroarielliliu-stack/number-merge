using System.Collections;
using NUnit.Framework;
using NumberDrop.AI;
using Unity.MLAgents;
using Unity.MLAgents.Policies;
using UnityEngine;
using UnityEngine.TestTools;

namespace NumberDrop.Tests.PlayMode
{
    public sealed class NumberDropAIPlayModeTests
    {
        [UnityTest]
        public IEnumerator TrainingBootstrap_CreatesParallelHeadlessEnvironments()
        {
            GameObject root = new GameObject("NumberDropTrainingSmoke");
            root.SetActive(false);
            root.AddComponent<NumberDropTrainingMetrics>();
            root.AddComponent<NumberDropTrainingBootstrap>();
            root.SetActive(true);

            yield return null;
            yield return new WaitForFixedUpdate();

            Assert.That(root.transform.childCount, Is.EqualTo(32));
            for (int i = 0; i < root.transform.childCount; i++)
            {
                GameObject instance = root.transform.GetChild(i).gameObject;
                Assert.That(instance.GetComponent<NumberDropEnvironment>(), Is.Not.Null);
                Assert.That(instance.GetComponent<NumberDropAgent>(), Is.Not.Null);
                Assert.That(instance.GetComponents<Agent>(), Has.Length.EqualTo(1));
                BehaviorParameters behavior = instance.GetComponent<BehaviorParameters>();
                Assert.That(behavior, Is.Not.Null);
                Assert.That(
                    behavior.BrainParameters.VectorObservationSize,
                    Is.EqualTo(NumberDropStateEncoder.ObservationSize));
                Assert.That(
                    behavior.BrainParameters.ActionSpec.NumDiscreteActions,
                    Is.EqualTo(1));
                Assert.That(
                    behavior.BrainParameters.ActionSpec.BranchSizes[0],
                    Is.EqualTo(NumberDropSimulation.ActionCount));
                Assert.That(instance.GetComponentInChildren<Camera>(), Is.Null);
                Assert.That(instance.GetComponentInChildren<AudioSource>(), Is.Null);
                Assert.That(instance.GetComponentInChildren<Canvas>(), Is.Null);
            }

            Object.Destroy(root);
            yield return null;
        }
    }
}
