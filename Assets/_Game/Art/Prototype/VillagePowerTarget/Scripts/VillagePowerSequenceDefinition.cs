using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AfterClosing.VillagePowerTarget
{
    public enum VillagePowerSequenceState
    {
        Off,
        Running,
        Complete
    }

    public enum VillagePowerSequenceStepId
    {
        BatteryLock,
        GeneratorReaction,
        Spark,
        GeneratorIndicator,
        Cable01,
        Cable02,
        Cable03,
        Cable04,
        Cable05,
        Window01,
        Window02,
        Window03,
        Window04,
        Window05,
        CentralLight,
        ElevatorIndicator,
        ElevatorMotor,
        ElevatorDoors,
        ResidentsMove,
        Complete
    }

    public readonly struct VillagePowerSequenceStep
    {
        public VillagePowerSequenceStep(VillagePowerSequenceStepId id, float timeSeconds)
        {
            Id = id;
            TimeSeconds = timeSeconds;
        }

        public VillagePowerSequenceStepId Id { get; }

        public float TimeSeconds { get; }
    }

    /// <summary>
    /// The locked seven-second visual target timeline. It intentionally contains no mission,
    /// save, upgrade, or inventory concepts.
    /// </summary>
    public static class VillagePowerSequenceDefinition
    {
        public const float DurationSeconds = 7f;
        public const int CableCount = 5;
        public const int WindowCount = 5;
        public const int ResidentCount = 3;

        private static readonly VillagePowerSequenceStep[] SequenceSteps =
        {
            new(VillagePowerSequenceStepId.BatteryLock, 0f),
            new(VillagePowerSequenceStepId.GeneratorReaction, 0.4f),
            new(VillagePowerSequenceStepId.Spark, 0.7f),
            new(VillagePowerSequenceStepId.GeneratorIndicator, 1f),
            new(VillagePowerSequenceStepId.Cable01, 1.2f),
            new(VillagePowerSequenceStepId.Cable02, 1.4f),
            new(VillagePowerSequenceStepId.Cable03, 1.6f),
            new(VillagePowerSequenceStepId.Cable04, 1.8f),
            new(VillagePowerSequenceStepId.Cable05, 2f),
            new(VillagePowerSequenceStepId.Window01, 2.3f),
            new(VillagePowerSequenceStepId.Window02, 2.7f),
            new(VillagePowerSequenceStepId.Window03, 3.1f),
            new(VillagePowerSequenceStepId.Window04, 3.5f),
            new(VillagePowerSequenceStepId.Window05, 3.9f),
            new(VillagePowerSequenceStepId.CentralLight, 4.3f),
            new(VillagePowerSequenceStepId.ElevatorIndicator, 4.8f),
            new(VillagePowerSequenceStepId.ElevatorMotor, 5.2f),
            new(VillagePowerSequenceStepId.ElevatorDoors, 5.6f),
            new(VillagePowerSequenceStepId.ResidentsMove, 6.2f),
            new(VillagePowerSequenceStepId.Complete, DurationSeconds)
        };

        private static readonly ReadOnlyCollection<VillagePowerSequenceStep> ReadOnlySteps =
            Array.AsReadOnly(SequenceSteps);

        public static IReadOnlyList<VillagePowerSequenceStep> Steps => ReadOnlySteps;

        public static bool Validate(out string reason)
        {
            if (SequenceSteps.Length == 0)
            {
                reason = "The sequence has no steps.";
                return false;
            }

            float previousTime = -1f;
            for (int index = 0; index < SequenceSteps.Length; index++)
            {
                VillagePowerSequenceStep step = SequenceSteps[index];
                if (step.TimeSeconds < 0f || step.TimeSeconds < previousTime)
                {
                    reason = $"Step {step.Id} has an invalid time {step.TimeSeconds}.";
                    return false;
                }

                if ((int)step.Id != index)
                {
                    reason = $"Step order diverges from the enum at index {index}.";
                    return false;
                }

                previousTime = step.TimeSeconds;
            }

            VillagePowerSequenceStep finalStep = SequenceSteps[^1];
            if (finalStep.Id != VillagePowerSequenceStepId.Complete ||
                Math.Abs(finalStep.TimeSeconds - DurationSeconds) > 0.0001f)
            {
                reason = "The final step must complete at exactly seven seconds.";
                return false;
            }

            reason = string.Empty;
            return true;
        }
    }
}
