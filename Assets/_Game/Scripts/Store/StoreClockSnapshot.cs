using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Store
{
    public readonly struct StoreClockSnapshot
    {
        public StoreClockSnapshot(
            StorePhase phase,
            double elapsedInPhase,
            double phaseDuration)
        {
            Phase = phase;
            ElapsedInPhase = elapsedInPhase;
            PhaseDuration = phaseDuration;
        }

        public StorePhase Phase { get; }

        public double ElapsedInPhase { get; }

        public double PhaseDuration { get; }

        public double RemainingInPhase => PhaseDuration <= 0d
            ? 0d
            : System.Math.Max(0d, PhaseDuration - ElapsedInPhase);

        public float NormalizedProgress => PhaseDuration <= 0d
            ? 1f
            : (float)System.Math.Max(
                0d,
                System.Math.Min(1d, ElapsedInPhase / PhaseDuration));

        public bool IsExpired => PhaseDuration > 0d && RemainingInPhase <= 0d;
    }
}
