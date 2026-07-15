using System;
using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Store
{
    public readonly struct StoreSchedule
    {
        public StoreSchedule(
            double openDuration,
            double closingWarningDuration,
            double closedDuration)
        {
            ValidateDuration(openDuration, nameof(openDuration));
            ValidateDuration(closingWarningDuration, nameof(closingWarningDuration));
            ValidateDuration(closedDuration, nameof(closedDuration));

            OpenDuration = openDuration;
            ClosingWarningDuration = closingWarningDuration;
            ClosedDuration = closedDuration;
        }

        public double OpenDuration { get; }

        public double ClosingWarningDuration { get; }

        public double ClosedDuration { get; }

        public double GetDuration(StorePhase phase)
        {
            switch (phase)
            {
                case StorePhase.Open:
                    return OpenDuration;
                case StorePhase.ClosingWarning:
                    return ClosingWarningDuration;
                case StorePhase.Closed:
                    return ClosedDuration;
                default:
                    return 0d;
            }
        }

        public bool TryGetNextAutomaticPhase(StorePhase phase, out StorePhase nextPhase)
        {
            switch (phase)
            {
                case StorePhase.Open:
                    nextPhase = StorePhase.ClosingWarning;
                    return true;
                case StorePhase.ClosingWarning:
                    nextPhase = StorePhase.Closed;
                    return true;
                default:
                    nextPhase = phase;
                    return false;
            }
        }

        private static void ValidateDuration(double duration, string parameterName)
        {
            if (double.IsNaN(duration) || double.IsInfinity(duration) || duration <= 0d)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    duration,
                    "Store phase durations must be finite and greater than zero.");
            }
        }
    }
}
