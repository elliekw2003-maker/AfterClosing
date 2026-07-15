using System;

namespace AfterClosing.VillagePowerTarget
{
    /// <summary>
    /// Deterministic timeline model used by the visual target. It can consume large time steps
    /// without skipping events and has no dependency on Unity time or gameplay services.
    /// </summary>
    public sealed class VillagePowerSequenceModel
    {
        private const float BoundaryTolerance = 0.00001f;

        private int _nextStepIndex;

        public VillagePowerSequenceState State { get; private set; } = VillagePowerSequenceState.Off;

        public float ElapsedSeconds { get; private set; }

        public int ActiveCableCount { get; private set; }

        public int LitWindowCount { get; private set; }

        public bool IsRunning => State == VillagePowerSequenceState.Running;

        public bool IsComplete => State == VillagePowerSequenceState.Complete;

        public int NextStepIndex => _nextStepIndex;

        public bool TryStart(Action<VillagePowerSequenceStepId> stepApplied = null)
        {
            if (State != VillagePowerSequenceState.Off)
            {
                return false;
            }

            State = VillagePowerSequenceState.Running;
            ElapsedSeconds = 0f;
            _nextStepIndex = 0;
            ActiveCableCount = 0;
            LitWindowCount = 0;
            ConsumeReachedSteps(stepApplied);
            return true;
        }

        public int Advance(float deltaSeconds, Action<VillagePowerSequenceStepId> stepApplied = null)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Delta time must be finite and non-negative.");
            }

            if (!IsRunning || deltaSeconds <= 0f)
            {
                return 0;
            }

            ElapsedSeconds = Math.Min(
                VillagePowerSequenceDefinition.DurationSeconds,
                ElapsedSeconds + deltaSeconds);
            return ConsumeReachedSteps(stepApplied);
        }

        public bool Reset()
        {
            bool changed = State != VillagePowerSequenceState.Off ||
                           _nextStepIndex != 0 ||
                           ElapsedSeconds > 0f ||
                           ActiveCableCount != 0 ||
                           LitWindowCount != 0;

            State = VillagePowerSequenceState.Off;
            ElapsedSeconds = 0f;
            _nextStepIndex = 0;
            ActiveCableCount = 0;
            LitWindowCount = 0;
            return changed;
        }

        public void ForceComplete(Action<VillagePowerSequenceStepId> stepApplied = null)
        {
            Reset();
            State = VillagePowerSequenceState.Running;
            ElapsedSeconds = VillagePowerSequenceDefinition.DurationSeconds;
            ConsumeReachedSteps(stepApplied);
        }

        private int ConsumeReachedSteps(Action<VillagePowerSequenceStepId> stepApplied)
        {
            int appliedCount = 0;
            var steps = VillagePowerSequenceDefinition.Steps;
            while (_nextStepIndex < steps.Count &&
                   steps[_nextStepIndex].TimeSeconds <= ElapsedSeconds + BoundaryTolerance)
            {
                VillagePowerSequenceStepId stepId = steps[_nextStepIndex].Id;
                UpdateCounters(stepId);
                _nextStepIndex++;
                appliedCount++;
                stepApplied?.Invoke(stepId);

                if (stepId == VillagePowerSequenceStepId.Complete)
                {
                    State = VillagePowerSequenceState.Complete;
                }
            }

            return appliedCount;
        }

        private void UpdateCounters(VillagePowerSequenceStepId stepId)
        {
            int stepValue = (int)stepId;
            if (stepValue >= (int)VillagePowerSequenceStepId.Cable01 &&
                stepValue <= (int)VillagePowerSequenceStepId.Cable05)
            {
                ActiveCableCount = stepValue - (int)VillagePowerSequenceStepId.Cable01 + 1;
            }
            else if (stepValue >= (int)VillagePowerSequenceStepId.Window01 &&
                     stepValue <= (int)VillagePowerSequenceStepId.Window05)
            {
                LitWindowCount = stepValue - (int)VillagePowerSequenceStepId.Window01 + 1;
            }
        }
    }
}
