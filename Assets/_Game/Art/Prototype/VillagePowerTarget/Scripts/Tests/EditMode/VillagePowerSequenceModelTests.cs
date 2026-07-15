using System;
using System.Collections.Generic;
using AfterClosing.VillagePowerTarget;
using NUnit.Framework;

namespace AfterClosing.VillagePowerTarget.Tests.EditMode
{
    public sealed class VillagePowerSequenceModelTests
    {
        private const float BoundaryProbeSeconds = 0.0001f;

        private static readonly VillagePowerSequenceStepId[] ExpectedStepIds =
        {
            VillagePowerSequenceStepId.BatteryLock,
            VillagePowerSequenceStepId.GeneratorReaction,
            VillagePowerSequenceStepId.Spark,
            VillagePowerSequenceStepId.GeneratorIndicator,
            VillagePowerSequenceStepId.Cable01,
            VillagePowerSequenceStepId.Cable02,
            VillagePowerSequenceStepId.Cable03,
            VillagePowerSequenceStepId.Cable04,
            VillagePowerSequenceStepId.Cable05,
            VillagePowerSequenceStepId.Window01,
            VillagePowerSequenceStepId.Window02,
            VillagePowerSequenceStepId.Window03,
            VillagePowerSequenceStepId.Window04,
            VillagePowerSequenceStepId.Window05,
            VillagePowerSequenceStepId.CentralLight,
            VillagePowerSequenceStepId.ElevatorIndicator,
            VillagePowerSequenceStepId.ElevatorMotor,
            VillagePowerSequenceStepId.ElevatorDoors,
            VillagePowerSequenceStepId.ResidentsMove,
            VillagePowerSequenceStepId.Complete
        };

        private static readonly float[] ExpectedStepTimes =
        {
            0f,
            0.4f,
            0.7f,
            1f,
            1.2f,
            1.4f,
            1.6f,
            1.8f,
            2f,
            2.3f,
            2.7f,
            3.1f,
            3.5f,
            3.9f,
            4.3f,
            4.8f,
            5.2f,
            5.6f,
            6.2f,
            7f
        };

        [Test]
        public void Definition_UsesTheLockedSevenSecondTimeline()
        {
            Assert.That(VillagePowerSequenceDefinition.Validate(out string reason), Is.True, reason);
            Assert.That(VillagePowerSequenceDefinition.DurationSeconds, Is.EqualTo(7f));
            Assert.That(VillagePowerSequenceDefinition.CableCount, Is.EqualTo(5));
            Assert.That(VillagePowerSequenceDefinition.WindowCount, Is.EqualTo(5));
            Assert.That(VillagePowerSequenceDefinition.ResidentCount, Is.EqualTo(3));
            Assert.That(VillagePowerSequenceDefinition.Steps.Count, Is.EqualTo(ExpectedStepIds.Length));

            for (int index = 0; index < ExpectedStepIds.Length; index++)
            {
                VillagePowerSequenceStep actual = VillagePowerSequenceDefinition.Steps[index];
                Assert.That(actual.Id, Is.EqualTo(ExpectedStepIds[index]), $"Unexpected step at index {index}.");
                Assert.That(
                    actual.TimeSeconds,
                    Is.EqualTo(ExpectedStepTimes[index]).Within(0.00001f),
                    $"Unexpected time for {actual.Id}.");
            }
        }

        [Test]
        public void Advance_AppliesEveryStepAtItsExactBoundaryAndInOrder()
        {
            var model = new VillagePowerSequenceModel();
            var observed = new List<VillagePowerSequenceStepId>();

            Assert.That(model.TryStart(observed.Add), Is.True);
            CollectionAssert.AreEqual(
                new[] { VillagePowerSequenceStepId.BatteryLock },
                observed,
                "The zero-second battery lock must be applied synchronously when the sequence starts.");

            for (int index = 1; index < ExpectedStepIds.Length; index++)
            {
                float secondsUntilBoundary = ExpectedStepTimes[index] - model.ElapsedSeconds;
                Assert.That(secondsUntilBoundary, Is.GreaterThan(BoundaryProbeSeconds));

                int beforeBoundary = model.Advance(
                    secondsUntilBoundary - BoundaryProbeSeconds,
                    observed.Add);
                Assert.That(beforeBoundary, Is.Zero, $"{ExpectedStepIds[index]} fired before its boundary.");
                Assert.That(observed.Count, Is.EqualTo(index));

                int atBoundary = model.Advance(BoundaryProbeSeconds, observed.Add);
                Assert.That(atBoundary, Is.EqualTo(1), $"{ExpectedStepIds[index]} did not fire at its boundary.");
                Assert.That(observed[index], Is.EqualTo(ExpectedStepIds[index]));
                Assert.That(
                    model.ElapsedSeconds,
                    Is.EqualTo(ExpectedStepTimes[index]).Within(0.00002f));
            }

            CollectionAssert.AreEqual(ExpectedStepIds, observed);
            Assert.That(model.State, Is.EqualTo(VillagePowerSequenceState.Complete));
            Assert.That(model.ActiveCableCount, Is.EqualTo(VillagePowerSequenceDefinition.CableCount));
            Assert.That(model.LitWindowCount, Is.EqualTo(VillagePowerSequenceDefinition.WindowCount));
        }

        [Test]
        public void TryStart_WhenAlreadyRunningOrComplete_IsAnIdempotentNoOp()
        {
            var model = new VillagePowerSequenceModel();
            var observed = new List<VillagePowerSequenceStepId>();
            Assert.That(model.TryStart(observed.Add), Is.True);
            model.Advance(2.5f, observed.Add);

            float elapsedBeforeDuplicate = model.ElapsedSeconds;
            int nextStepBeforeDuplicate = model.NextStepIndex;
            int cableCountBeforeDuplicate = model.ActiveCableCount;
            int windowCountBeforeDuplicate = model.LitWindowCount;
            int callbackCountBeforeDuplicate = observed.Count;

            Assert.That(model.TryStart(observed.Add), Is.False);
            Assert.That(model.ElapsedSeconds, Is.EqualTo(elapsedBeforeDuplicate));
            Assert.That(model.NextStepIndex, Is.EqualTo(nextStepBeforeDuplicate));
            Assert.That(model.ActiveCableCount, Is.EqualTo(cableCountBeforeDuplicate));
            Assert.That(model.LitWindowCount, Is.EqualTo(windowCountBeforeDuplicate));
            Assert.That(observed.Count, Is.EqualTo(callbackCountBeforeDuplicate));

            model.Advance(100f, observed.Add);
            callbackCountBeforeDuplicate = observed.Count;
            Assert.That(model.State, Is.EqualTo(VillagePowerSequenceState.Complete));
            Assert.That(model.TryStart(observed.Add), Is.False);
            Assert.That(observed.Count, Is.EqualTo(callbackCountBeforeDuplicate));
        }

        [Test]
        public void Advance_WithLargeDelta_CatchesUpWithoutSkippingOrRepeatingSteps()
        {
            var model = new VillagePowerSequenceModel();
            var observed = new List<VillagePowerSequenceStepId>();

            Assert.That(model.TryStart(observed.Add), Is.True);
            int appliedByLargeAdvance = model.Advance(1000f, observed.Add);

            Assert.That(appliedByLargeAdvance, Is.EqualTo(ExpectedStepIds.Length - 1));
            CollectionAssert.AreEqual(ExpectedStepIds, observed);
            Assert.That(model.ElapsedSeconds, Is.EqualTo(VillagePowerSequenceDefinition.DurationSeconds));
            Assert.That(model.State, Is.EqualTo(VillagePowerSequenceState.Complete));
            Assert.That(model.ActiveCableCount, Is.EqualTo(5));
            Assert.That(model.LitWindowCount, Is.EqualTo(5));

            int callbackCountAfterCompletion = observed.Count;
            Assert.That(model.Advance(1000f, observed.Add), Is.Zero);
            Assert.That(observed.Count, Is.EqualTo(callbackCountAfterCompletion));
        }

        [Test]
        public void Reset_IsIdempotentCancelsProgressAndAllowsAFreshStart()
        {
            var model = new VillagePowerSequenceModel();
            var observed = new List<VillagePowerSequenceStepId>();
            Assert.That(model.TryStart(observed.Add), Is.True);
            model.Advance(3.2f, observed.Add);
            Assert.That(model.ActiveCableCount, Is.EqualTo(5));
            Assert.That(model.LitWindowCount, Is.EqualTo(3));

            Assert.That(model.Reset(), Is.True);
            Assert.That(model.Reset(), Is.False, "A duplicate reset must not report another state change.");
            Assert.That(model.State, Is.EqualTo(VillagePowerSequenceState.Off));
            Assert.That(model.ElapsedSeconds, Is.Zero);
            Assert.That(model.NextStepIndex, Is.Zero);
            Assert.That(model.ActiveCableCount, Is.Zero);
            Assert.That(model.LitWindowCount, Is.Zero);

            int callbacksBeforeCancelledAdvance = observed.Count;
            Assert.That(model.Advance(100f, observed.Add), Is.Zero);
            Assert.That(observed.Count, Is.EqualTo(callbacksBeforeCancelledAdvance));

            var replayed = new List<VillagePowerSequenceStepId>();
            Assert.That(model.TryStart(replayed.Add), Is.True);
            CollectionAssert.AreEqual(
                new[] { VillagePowerSequenceStepId.BatteryLock },
                replayed,
                "A replay after reset must restart at the first step.");
        }

        [Test]
        public void Advance_RejectsInvalidDeltaAndTreatsZeroAsNoOp()
        {
            var model = new VillagePowerSequenceModel();
            Assert.That(model.TryStart(), Is.True);

            float[] invalidValues =
            {
                -0.001f,
                float.NaN,
                float.PositiveInfinity,
                float.NegativeInfinity
            };

            foreach (float value in invalidValues)
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => model.Advance(value));
            }

            Assert.That(model.Advance(0f), Is.Zero);
            Assert.That(model.ElapsedSeconds, Is.Zero);
            Assert.That(model.State, Is.EqualTo(VillagePowerSequenceState.Running));
        }
    }
}
