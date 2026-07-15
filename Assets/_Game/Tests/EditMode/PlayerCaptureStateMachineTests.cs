using AfterClosing.Core.State;
using AfterClosing.Gameplay.Player;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class PlayerCaptureStateMachineTests
    {
        [Test]
        public void FullTransportAndRescueSequence_UsesOnlyValidatedTransitions()
        {
            var machine = new PlayerCaptureStateMachine();

            Assert.That(machine.TryTransition(PlayerCaptureState.BeingCaptured), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.Packaged), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.InTransit), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.AwaitingRescue), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.Escaping), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.Rescued), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.Free), Is.True);
            Assert.That(machine.CurrentState, Is.EqualTo(PlayerCaptureState.Free));
        }

        [Test]
        public void DirectPackageFromFree_AndDuplicateState_AreRejected()
        {
            var machine = new PlayerCaptureStateMachine();
            int changeCount = 0;
            machine.StateChanged += _ => changeCount++;

            Assert.That(machine.TryTransition(PlayerCaptureState.Packaged), Is.False);
            Assert.That(machine.TryTransition(PlayerCaptureState.Free), Is.False);
            Assert.That(machine.TryTransition(PlayerCaptureState.BeingCaptured), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.BeingCaptured), Is.False);

            Assert.That(machine.CurrentState, Is.EqualTo(PlayerCaptureState.BeingCaptured));
            Assert.That(changeCount, Is.EqualTo(1));
        }

        [Test]
        public void PackagedPlayer_CanWaitForRescueWithoutTransit()
        {
            var machine = new PlayerCaptureStateMachine();

            Assert.That(machine.TryTransition(PlayerCaptureState.BeingCaptured), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.Packaged), Is.True);
            Assert.That(machine.TryTransition(PlayerCaptureState.AwaitingRescue), Is.True);
            Assert.That(machine.CurrentState, Is.EqualTo(PlayerCaptureState.AwaitingRescue));
        }

        [Test]
        public void AdministrativeReset_IsExplicitAndIdempotent()
        {
            var machine = new PlayerCaptureStateMachine();
            PlayerCaptureStateChange lastChange = default;
            int changeCount = 0;
            machine.StateChanged += change =>
            {
                lastChange = change;
                changeCount++;
            };

            machine.TryTransition(PlayerCaptureState.BeingCaptured);
            Assert.That(machine.ResetToFree(), Is.True);
            Assert.That(machine.ResetToFree(), Is.False);

            Assert.That(machine.CurrentState, Is.EqualTo(PlayerCaptureState.Free));
            Assert.That(lastChange.IsAdministrativeReset, Is.True);
            Assert.That(changeCount, Is.EqualTo(2));
        }
    }
}
