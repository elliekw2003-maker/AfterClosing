using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Store
{
    public readonly struct StorePhaseProgress
    {
        private const double Epsilon = 0.000001d;

        public StorePhaseProgress(
            StorePhase phase,
            double previousElapsed,
            double currentElapsed,
            double phaseDuration)
        {
            Phase = phase;
            PreviousElapsed = previousElapsed;
            CurrentElapsed = currentElapsed;
            PhaseDuration = phaseDuration;
        }

        public StorePhase Phase { get; }

        public double PreviousElapsed { get; }

        public double CurrentElapsed { get; }

        public double PhaseDuration { get; }

        public bool Crossed(double timeFromPhaseStart)
        {
            return timeFromPhaseStart >= PreviousElapsed - Epsilon &&
                   timeFromPhaseStart <= CurrentElapsed + Epsilon;
        }
    }
}
