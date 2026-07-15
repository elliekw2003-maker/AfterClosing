using System;
using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Player
{
    public readonly struct PlayerCaptureStateChange
    {
        public PlayerCaptureStateChange(
            PlayerCaptureState previous,
            PlayerCaptureState current,
            bool isAdministrativeReset)
        {
            Previous = previous;
            Current = current;
            IsAdministrativeReset = isAdministrativeReset;
        }

        public PlayerCaptureState Previous { get; }

        public PlayerCaptureState Current { get; }

        public bool IsAdministrativeReset { get; }
    }

    public sealed class PlayerCaptureStateMachine
    {
        public event Action<PlayerCaptureStateChange> StateChanged;

        public PlayerCaptureState CurrentState { get; private set; } =
            PlayerCaptureState.Free;

        public bool CanTransitionTo(PlayerCaptureState target)
        {
            return IsAllowedTransition(CurrentState, target);
        }

        public bool TryTransition(PlayerCaptureState target)
        {
            if (!CanTransitionTo(target))
            {
                return false;
            }

            SetState(target, false);
            return true;
        }

        public bool ResetToFree()
        {
            if (CurrentState == PlayerCaptureState.Free)
            {
                return false;
            }

            SetState(PlayerCaptureState.Free, true);
            return true;
        }

        public static bool IsAllowedTransition(
            PlayerCaptureState current,
            PlayerCaptureState target)
        {
            return current switch
            {
                PlayerCaptureState.Free => target == PlayerCaptureState.BeingCaptured,
                PlayerCaptureState.BeingCaptured => target == PlayerCaptureState.Packaged,
                PlayerCaptureState.Packaged =>
                    target == PlayerCaptureState.InTransit ||
                    target == PlayerCaptureState.AwaitingRescue ||
                    target == PlayerCaptureState.Escaping,
                PlayerCaptureState.InTransit =>
                    target == PlayerCaptureState.AwaitingRescue ||
                    target == PlayerCaptureState.Escaping,
                PlayerCaptureState.AwaitingRescue => target == PlayerCaptureState.Escaping,
                PlayerCaptureState.Escaping => target == PlayerCaptureState.Rescued,
                PlayerCaptureState.Rescued => target == PlayerCaptureState.Free,
                _ => false
            };
        }

        private void SetState(PlayerCaptureState target, bool isAdministrativeReset)
        {
            PlayerCaptureState previous = CurrentState;
            CurrentState = target;
            StateChanged?.Invoke(
                new PlayerCaptureStateChange(previous, target, isAdministrativeReset));
        }
    }
}
