using System;
using AfterClosing.AI;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class AuditorStateMachineTests
    {
        [Test]
        public void NewStateMachine_StartsDormantWithZeroTime()
        {
            var stateMachine = new AuditorStateMachine();

            Assert.That(stateMachine.CurrentState, Is.EqualTo(AuditorState.Dormant));
            Assert.That(stateMachine.TimeInState, Is.Zero);
            Assert.That(stateMachine.TotalElapsedTime, Is.Zero);
        }

        [Test]
        public void TryTransition_ThroughCaptureFlow_AllowsExpectedPath()
        {
            var stateMachine = new AuditorStateMachine();

            Assert.That(stateMachine.TryTransition(AuditorState.Patrol), Is.True);
            Assert.That(stateMachine.TryTransition(AuditorState.ScanTarget), Is.True);
            Assert.That(stateMachine.TryTransition(AuditorState.ApproachTarget), Is.True);
            Assert.That(stateMachine.TryTransition(AuditorState.CaptureTarget), Is.True);
            Assert.That(stateMachine.TryTransition(AuditorState.TransportTarget), Is.True);
            Assert.That(stateMachine.TryTransition(AuditorState.ReturnToRoute), Is.True);
            Assert.That(stateMachine.TryTransition(AuditorState.Patrol), Is.True);
        }

        [Test]
        public void TryTransition_WhenTransitionIsIllegal_PreservesStateAndTime()
        {
            var stateMachine = new AuditorStateMachine();
            stateMachine.Advance(2.5d);

            bool changed = stateMachine.TryTransition(AuditorState.CaptureTarget);

            Assert.That(changed, Is.False);
            Assert.That(stateMachine.CurrentState, Is.EqualTo(AuditorState.Dormant));
            Assert.That(stateMachine.TimeInState, Is.EqualTo(2.5d));
            Assert.That(stateMachine.TotalElapsedTime, Is.EqualTo(2.5d));
        }

        [Test]
        public void AdvanceAndTransition_TrackDeterministicStateAndTotalTime()
        {
            var stateMachine = new AuditorStateMachine();
            AuditorStateTransition observed = default;
            int eventCount = 0;
            stateMachine.StateChanged += transition =>
            {
                observed = transition;
                eventCount++;
            };

            stateMachine.Advance(1.25d);
            bool changed = stateMachine.TryTransition(AuditorState.Patrol);

            Assert.That(changed, Is.True);
            Assert.That(eventCount, Is.EqualTo(1));
            Assert.That(observed.PreviousState, Is.EqualTo(AuditorState.Dormant));
            Assert.That(observed.CurrentState, Is.EqualTo(AuditorState.Patrol));
            Assert.That(observed.PreviousStateDuration, Is.EqualTo(1.25d));
            Assert.That(observed.TotalElapsedTime, Is.EqualTo(1.25d));
            Assert.That(stateMachine.TimeInState, Is.Zero);
            Assert.That(stateMachine.TotalElapsedTime, Is.EqualTo(1.25d));

            stateMachine.Advance(0.75d);

            Assert.That(stateMachine.TimeInState, Is.EqualTo(0.75d));
            Assert.That(stateMachine.TotalElapsedTime, Is.EqualTo(2d));
            Assert.That(stateMachine.HasElapsed(0.75d), Is.True);
        }

        [Test]
        public void TryTransition_ToSameState_DoesNotRaiseEventOrResetTime()
        {
            var stateMachine = new AuditorStateMachine(AuditorState.Patrol);
            int eventCount = 0;
            stateMachine.StateChanged += _ => eventCount++;
            stateMachine.Advance(3d);

            Assert.That(stateMachine.TryTransition(AuditorState.Patrol), Is.False);
            Assert.That(eventCount, Is.Zero);
            Assert.That(stateMachine.TimeInState, Is.EqualTo(3d));
        }

        [Test]
        public void TransitionToDormant_IsLegalFromEveryActiveState()
        {
            foreach (AuditorState state in Enum.GetValues(typeof(AuditorState)))
            {
                if (state == AuditorState.Dormant)
                {
                    continue;
                }

                Assert.That(
                    AuditorStateMachine.IsLegalTransition(state, AuditorState.Dormant),
                    Is.True,
                    $"{state} must be deactivatable when the store reopens.");
            }
        }

        [Test]
        public void Advance_WithInvalidTime_ThrowsWithoutMutatingState()
        {
            var stateMachine = new AuditorStateMachine();

            Assert.That(
                () => stateMachine.Advance(-0.01d),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(
                () => stateMachine.Advance(double.NaN),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(
                () => stateMachine.Advance(double.PositiveInfinity),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(stateMachine.TimeInState, Is.Zero);
            Assert.That(stateMachine.TotalElapsedTime, Is.Zero);
        }
    }
}
