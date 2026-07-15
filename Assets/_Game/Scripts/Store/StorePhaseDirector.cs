using System;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class StorePhaseDirector : MonoBehaviour
    {
        [SerializeField] private StoreScheduleDefinition _schedule;
        [SerializeField] private bool _automaticTick = true;
        [SerializeField] private bool _startRunning = true;
        [SerializeField, Range(0.1f, 20f)] private float _debugTimeMultiplier = 1f;

        private ITimeSource _timeSource;
        private StoreClock _clock;
        private bool _isRunning;

        public event Action<StorePhaseChange> PhaseChanged;
        public event Action<StorePhaseProgress> PhaseProgressed;
        public event Action<StoreClockSnapshot> ClockUpdated;
        public event Action<StoreClockSnapshot> PhaseReapplied;

        public StoreScheduleDefinition Schedule => _schedule;
        public bool IsInitialized => _clock != null;
        public bool IsRunning => _isRunning;
        public bool AutomaticTick => _automaticTick;
        public float DebugTimeMultiplier => _debugTimeMultiplier;
        public StorePhase CurrentPhase => _clock == null ? StorePhase.Open : _clock.CurrentPhase;
        public double ElapsedInPhase => _clock == null ? 0d : _clock.ElapsedInPhase;
        public double RemainingInPhase => _clock == null ? 0d : _clock.RemainingInPhase;
        public StoreClockSnapshot Snapshot => _clock == null
            ? new StoreClockSnapshot(StorePhase.Open, 0d, 0d)
            : _clock.Snapshot;

        private void Awake()
        {
            if (_schedule == null)
            {
                Debug.LogWarning(
                    "[After Closing] StorePhaseDirector is waiting for a StoreScheduleDefinition.",
                    this);
                enabled = false;
                return;
            }

            Initialize(_schedule, new UnityTimeSource(), _automaticTick, _startRunning);
        }

        private void Update()
        {
            TickFromTimeSource();
        }

        private void OnDestroy()
        {
            DetachClock();
        }

        private void OnValidate()
        {
            if (float.IsNaN(_debugTimeMultiplier) || float.IsInfinity(_debugTimeMultiplier))
            {
                _debugTimeMultiplier = 1f;
            }

            _debugTimeMultiplier = Mathf.Clamp(_debugTimeMultiplier, 0.1f, 20f);
        }

        public void Configure(
            StoreScheduleDefinition schedule,
            ITimeSource timeSource = null,
            bool automaticTick = true,
            bool startRunning = true)
        {
            if (schedule == null)
            {
                throw new ArgumentNullException(nameof(schedule));
            }

            bool wasInitialized = _clock != null;
            StorePhase previousPhase = CurrentPhase;
            _schedule = schedule;
            _automaticTick = automaticTick;
            _startRunning = startRunning;
            Initialize(schedule, timeSource ?? new UnityTimeSource(), automaticTick, startRunning);
            enabled = true;

            if (Application.isPlaying)
            {
                StoreClockSnapshot snapshot = _clock.Snapshot;
                if (wasInitialized && previousPhase != snapshot.Phase)
                {
                    PhaseChanged?.Invoke(new StorePhaseChange(
                        previousPhase,
                        snapshot.Phase,
                        true));
                }
                else
                {
                    PhaseReapplied?.Invoke(snapshot);
                }

                ClockUpdated?.Invoke(snapshot);
            }
        }

        public void TickFromTimeSource()
        {
            if (!_automaticTick || !_isRunning || _clock == null || _timeSource == null ||
                _timeSource.IsPaused)
            {
                return;
            }

            Advance(_timeSource.DeltaTime);
        }

        public void Advance(double deltaTime)
        {
            if (_clock == null)
            {
                return;
            }

            if (double.IsNaN(deltaTime) || double.IsInfinity(deltaTime) || deltaTime < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time must be finite and non-negative.");
            }

            _clock.Advance(deltaTime * _debugTimeMultiplier);
            ClockUpdated?.Invoke(_clock.Snapshot);
        }

        public void ForcePhase(StorePhase phase)
        {
            if (_clock == null)
            {
                return;
            }

            bool changed = _clock.ForcePhase(phase);
            if (!changed)
            {
                PhaseReapplied?.Invoke(_clock.Snapshot);
            }

            ClockUpdated?.Invoke(_clock.Snapshot);
        }

        public void RestartSchedule()
        {
            if (_clock == null)
            {
                return;
            }

            bool changed = _clock.Restart();
            if (!changed)
            {
                PhaseReapplied?.Invoke(_clock.Snapshot);
            }

            ClockUpdated?.Invoke(_clock.Snapshot);
        }

        public void SetRunning(bool isRunning)
        {
            _isRunning = isRunning;
        }

        public void SetDebugTimeMultiplier(float multiplier)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(multiplier),
                    multiplier,
                    "The store clock multiplier must be finite and greater than zero.");
            }

            _debugTimeMultiplier = Mathf.Clamp(multiplier, 0.1f, 20f);
        }

        private void Initialize(
            StoreScheduleDefinition schedule,
            ITimeSource timeSource,
            bool automaticTick,
            bool startRunning)
        {
            DetachClock();
            _schedule = schedule;
            _timeSource = timeSource;
            _automaticTick = automaticTick;
            _isRunning = startRunning;
            _clock = new StoreClock(schedule.CreateRuntimeSchedule());
            _clock.PhaseChanged += HandleClockPhaseChanged;
            _clock.PhaseProgressed += HandleClockPhaseProgressed;
        }

        private void DetachClock()
        {
            if (_clock != null)
            {
                _clock.PhaseChanged -= HandleClockPhaseChanged;
                _clock.PhaseProgressed -= HandleClockPhaseProgressed;
            }

            _clock = null;
            _timeSource = null;
        }

        private void HandleClockPhaseChanged(StorePhaseChange change)
        {
            PhaseChanged?.Invoke(change);
        }

        private void HandleClockPhaseProgressed(StorePhaseProgress progress)
        {
            PhaseProgressed?.Invoke(progress);
        }
    }
}
