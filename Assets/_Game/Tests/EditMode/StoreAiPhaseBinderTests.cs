using System.Collections.Generic;
using AfterClosing.AI;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using AfterClosing.Gameplay.Store;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class StoreAiPhaseBinderTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void PhaseChanges_ToggleAgentWithoutDisablingItsGameObject()
        {
            StoreScheduleDefinition schedule = Track(
                ScriptableObject.CreateInstance<StoreScheduleDefinition>());
            schedule.ConfigurePrototypeDefaults();

            GameObject systems = Track(new GameObject("StoreAiSystemsTest"));
            StorePhaseDirector director = systems.AddComponent<StorePhaseDirector>();
            director.Configure(schedule, new ManualTimeSource(), false, true);
            StoreScheduleEventDispatcher dispatcher =
                systems.AddComponent<StoreScheduleEventDispatcher>();
            dispatcher.Configure(director, schedule);

            GameObject agentObject = Track(new GameObject("StoreAiAgentTest"));
            StoreAiPhaseBinderTestAgent agent =
                agentObject.AddComponent<StoreAiPhaseBinderTestAgent>();
            StoreAiPhaseBinder binder = systems.AddComponent<StoreAiPhaseBinder>();
            binder.Configure(dispatcher, director, new MonoBehaviour[] { agent });

            Assert.That(agent.IsStoreAiActive, Is.False);
            Assert.That(agentObject.activeSelf, Is.True);

            director.ForcePhase(StorePhase.Closed);

            Assert.That(agent.IsStoreAiActive, Is.True);
            Assert.That(agentObject.activeSelf, Is.True);

            director.ForcePhase(StorePhase.Open);

            Assert.That(agent.IsStoreAiActive, Is.False);
            Assert.That(agentObject.activeSelf, Is.True);
            Assert.That(agent.ApplyCount, Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void ReplayCurrentState_UsesLatestMatchingCueInsteadOfPhaseDefault()
        {
            var closedDisabledCue = new StoreAiActivationCueDefinition();
            closedDisabledCue.Configure(
                "closed_override",
                StoreScheduleChannels.StoreAi,
                StorePhase.Closed,
                0f,
                false);
            StoreScheduleDefinition schedule = Track(
                ScriptableObject.CreateInstance<StoreScheduleDefinition>());
            schedule.Configure(
                10f,
                10f,
                10f,
                System.Array.Empty<StoreAnnouncementCueDefinition>(),
                System.Array.Empty<StoreLightingCueDefinition>(),
                System.Array.Empty<StoreDeviceCueDefinition>(),
                new[] { closedDisabledCue });

            GameObject systems = Track(new GameObject("StoreAiCueReplayTest"));
            StorePhaseDirector director = systems.AddComponent<StorePhaseDirector>();
            director.Configure(schedule, new ManualTimeSource(), false, true);
            StoreScheduleEventDispatcher dispatcher =
                systems.AddComponent<StoreScheduleEventDispatcher>();
            dispatcher.Configure(director, schedule);
            StoreAiPhaseBinderTestAgent agent =
                systems.AddComponent<StoreAiPhaseBinderTestAgent>();
            StoreAiPhaseBinder binder = systems.AddComponent<StoreAiPhaseBinder>();
            binder.Configure(dispatcher, director, new MonoBehaviour[] { agent });

            director.ForcePhase(StorePhase.Closed);
            binder.ReplayCurrentState();

            Assert.That(agent.IsStoreAiActive, Is.False);
        }

        private T Track<T>(T value) where T : Object
        {
            _createdObjects.Add(value);
            return value;
        }

    }

    public sealed class StoreAiPhaseBinderTestAgent : MonoBehaviour, IStoreAiAgent
    {
        public bool IsStoreAiActive { get; private set; }

        public int ApplyCount { get; private set; }

        public void SetStoreAiActive(bool isActive)
        {
            IsStoreAiActive = isActive;
            ApplyCount++;
        }
    }
}
