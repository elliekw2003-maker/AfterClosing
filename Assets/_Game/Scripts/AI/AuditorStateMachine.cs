using System;

namespace AfterClosing.AI
{
    public sealed class AuditorStateMachine
    {
        public AuditorStateMachine(AuditorState initialState = AuditorState.Dormant)
        {
            ValidateState(initialState, nameof(initialState));
            CurrentState = initialState;
        }

        public event Action<AuditorStateTransition> StateChanged;

        public AuditorState CurrentState { get; private set; }

        public double TimeInState { get; private set; }

        public double TotalElapsedTime { get; private set; }

        public void Advance(double deltaTime)
        {
            ValidateDeltaTime(deltaTime);
            TimeInState += deltaTime;
            TotalElapsedTime += deltaTime;
        }

        public bool HasElapsed(double duration)
        {
            ValidateDeltaTime(duration);
            return TimeInState >= duration;
        }

        public bool CanTransitionTo(AuditorState nextState)
        {
            ValidateState(nextState, nameof(nextState));
            return CurrentState != nextState && IsLegalTransition(CurrentState, nextState);
        }

        public bool TryTransition(AuditorState nextState)
        {
            ValidateState(nextState, nameof(nextState));
            if (!CanTransitionTo(nextState))
            {
                return false;
            }

            AuditorState previous = CurrentState;
            double previousDuration = TimeInState;
            CurrentState = nextState;
            TimeInState = 0d;
            StateChanged?.Invoke(new AuditorStateTransition(
                previous,
                nextState,
                previousDuration,
                TotalElapsedTime));
            return true;
        }

        public void TransitionOrThrow(AuditorState nextState)
        {
            if (!TryTransition(nextState))
            {
                throw new InvalidOperationException(
                    $"Auditor cannot transition from {CurrentState} to {nextState}.");
            }
        }

        public void Reset(AuditorState state = AuditorState.Dormant)
        {
            ValidateState(state, nameof(state));
            CurrentState = state;
            TimeInState = 0d;
            TotalElapsedTime = 0d;
        }

        public static bool IsLegalTransition(AuditorState from, AuditorState to)
        {
            ValidateState(from, nameof(from));
            ValidateState(to, nameof(to));
            if (from == to)
            {
                return false;
            }

            // Reopening the store must be able to deactivate an auditor from any state.
            if (to == AuditorState.Dormant)
            {
                return true;
            }

            switch (from)
            {
                case AuditorState.Dormant:
                    return to == AuditorState.Patrol;

                case AuditorState.Patrol:
                    return to == AuditorState.InvestigateNoise ||
                        to == AuditorState.InspectMismatch ||
                        to == AuditorState.ScanTarget;

                case AuditorState.InvestigateNoise:
                    return to == AuditorState.InspectMismatch ||
                        to == AuditorState.ScanTarget ||
                        to == AuditorState.SearchArea ||
                        to == AuditorState.ReturnToRoute;

                case AuditorState.InspectMismatch:
                    return to == AuditorState.ScanTarget ||
                        to == AuditorState.SearchArea ||
                        to == AuditorState.ReturnToRoute;

                case AuditorState.ScanTarget:
                    return to == AuditorState.ApproachTarget ||
                        to == AuditorState.TransportTarget ||
                        to == AuditorState.SearchArea ||
                        to == AuditorState.ReturnToRoute;

                case AuditorState.ApproachTarget:
                    return to == AuditorState.ScanTarget ||
                        to == AuditorState.CaptureTarget ||
                        to == AuditorState.SearchArea ||
                        to == AuditorState.ReturnToRoute;

                case AuditorState.CaptureTarget:
                    return to == AuditorState.TransportTarget ||
                        to == AuditorState.SearchArea ||
                        to == AuditorState.ReturnToRoute;

                case AuditorState.TransportTarget:
                    return to == AuditorState.ReturnToRoute;

                case AuditorState.SearchArea:
                    return to == AuditorState.InspectMismatch ||
                        to == AuditorState.ScanTarget ||
                        to == AuditorState.ApproachTarget ||
                        to == AuditorState.ReturnToRoute;

                case AuditorState.ReturnToRoute:
                    return to == AuditorState.Patrol ||
                        to == AuditorState.InvestigateNoise ||
                        to == AuditorState.InspectMismatch ||
                        to == AuditorState.ScanTarget;

                default:
                    return false;
            }
        }

        private static void ValidateDeltaTime(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(value),
                    value,
                    "Time values must be finite and non-negative.");
            }
        }

        private static void ValidateState(AuditorState state, string parameterName)
        {
            if (!Enum.IsDefined(typeof(AuditorState), state))
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    state,
                    "Unknown auditor state.");
            }
        }
    }
}
