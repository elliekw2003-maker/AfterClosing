using System;
using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Store
{
    public sealed class StoreClock
    {
        private const double Epsilon = 0.000001d;

        private readonly StoreSchedule _schedule;
        private StorePhase _currentPhase;
        private double _elapsedInPhase;

        public StoreClock(StoreSchedule schedule)
        {
            _schedule = schedule;
            _currentPhase = StorePhase.Open;
            _elapsedInPhase = 0d;
        }

        public event Action<StorePhaseChange> PhaseChanged;

        public event Action<StorePhaseProgress> PhaseProgressed;

        public StorePhase CurrentPhase => _currentPhase;

        public double ElapsedInPhase => _elapsedInPhase;

        public double PhaseDuration => _schedule.GetDuration(_currentPhase);

        public double RemainingInPhase => Snapshot.RemainingInPhase;

        public bool IsCurrentPhaseExpired => Snapshot.IsExpired;

        public StoreClockSnapshot Snapshot => new StoreClockSnapshot(
            _currentPhase,
            _elapsedInPhase,
            PhaseDuration);

        public void Advance(double deltaTime)
        {
            ValidateDeltaTime(deltaTime);
            if (deltaTime <= 0d)
            {
                return;
            }

            double remainingDelta = deltaTime;
            while (remainingDelta > Epsilon)
            {
                double phaseDuration = PhaseDuration;
                if (phaseDuration <= 0d)
                {
                    return;
                }

                double available = System.Math.Max(0d, phaseDuration - _elapsedInPhase);
                if (available <= Epsilon)
                {
                    if (!TryAdvanceAutomaticPhase())
                    {
                        _elapsedInPhase = phaseDuration;
                        return;
                    }

                    continue;
                }

                double step = System.Math.Min(remainingDelta, available);
                double previousElapsed = _elapsedInPhase;
                _elapsedInPhase = System.Math.Min(phaseDuration, _elapsedInPhase + step);
                remainingDelta -= step;

                PhaseProgressed?.Invoke(new StorePhaseProgress(
                    _currentPhase,
                    previousElapsed,
                    _elapsedInPhase,
                    phaseDuration));

                if (_elapsedInPhase >= phaseDuration - Epsilon &&
                    !TryAdvanceAutomaticPhase())
                {
                    _elapsedInPhase = phaseDuration;
                    return;
                }
            }
        }

        public bool ForcePhase(StorePhase phase)
        {
            ValidatePhase(phase);

            StorePhase previous = _currentPhase;
            _currentPhase = phase;
            _elapsedInPhase = 0d;
            if (previous == phase)
            {
                return false;
            }

            PhaseChanged?.Invoke(new StorePhaseChange(previous, phase, true));
            return true;
        }

        public bool Restart()
        {
            return ForcePhase(StorePhase.Open);
        }

        private bool TryAdvanceAutomaticPhase()
        {
            StorePhase nextPhase;
            if (!_schedule.TryGetNextAutomaticPhase(_currentPhase, out nextPhase))
            {
                return false;
            }

            StorePhase previous = _currentPhase;
            _currentPhase = nextPhase;
            _elapsedInPhase = 0d;
            PhaseChanged?.Invoke(new StorePhaseChange(previous, nextPhase, false));
            return true;
        }

        private static void ValidateDeltaTime(double deltaTime)
        {
            if (double.IsNaN(deltaTime) || double.IsInfinity(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time must be finite and non-negative.");
            }
        }

        private static void ValidatePhase(StorePhase phase)
        {
            if (!Enum.IsDefined(typeof(StorePhase), phase))
            {
                throw new ArgumentOutOfRangeException(nameof(phase), phase, "Unknown store phase.");
            }
        }
    }
}
