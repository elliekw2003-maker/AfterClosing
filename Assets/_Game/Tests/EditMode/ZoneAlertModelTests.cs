using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Store;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class ZoneAlertModelTests
    {
        [Test]
        public void AddScore_UsesInclusiveThresholdsAndClampsAtMaximum()
        {
            var model = CreateModel(120f, 0f);

            model.AddScore(9.999f);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Clear));

            model.AddScore(0.001f);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Verification));

            model.AddScore(15f);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.AisleLockdown));

            model.AddScore(75f);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.FullSettlement));

            model.AddScore(100f);
            Assert.That(model.Score, Is.EqualTo(120f).Within(0.0001f));
            Assert.That(model.Level, Is.EqualTo(AlertLevel.FullSettlement));
        }

        [Test]
        public void OpenIncident_IsIdempotentUntilClosedAndCanThenOpenAgain()
        {
            var model = CreateModel(200f, 0f);

            ZoneAlertChange opened = model.OpenIncident(" battery_slot ", 20f);
            ZoneAlertChange duplicate = model.OpenIncident("battery_slot", 40f);
            ZoneAlertChange closed = model.CloseIncident("battery_slot");
            ZoneAlertChange duplicateClose = model.CloseIncident("battery_slot");
            ZoneAlertChange reopened = model.OpenIncident("battery_slot", 20f);

            Assert.That(opened.IncidentOpened, Is.True);
            Assert.That(duplicate.IncidentOpened, Is.False);
            Assert.That(closed.IncidentClosed, Is.True);
            Assert.That(duplicateClose.IncidentClosed, Is.False);
            Assert.That(reopened.IncidentOpened, Is.True);
            Assert.That(model.Score, Is.EqualTo(40f).Within(0.0001f));
            Assert.That(model.ActiveIncidentCount, Is.EqualTo(1));
        }

        [Test]
        public void AdvanceTo_DecaysDeterministicallyWithHysteresis()
        {
            var model = CreateModel(120f, 1f);
            model.AddScore(30f);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.AisleLockdown));

            model.AdvanceTo(6d);
            Assert.That(model.Score, Is.EqualTo(24f).Within(0.0001f));
            Assert.That(model.Level, Is.EqualTo(AlertLevel.AisleLockdown));

            model.AdvanceTo(7d);
            Assert.That(model.Score, Is.EqualTo(23f).Within(0.0001f));
            Assert.That(model.Level, Is.EqualTo(AlertLevel.AisleLockdown),
                "The lower hysteresis boundary is inclusive.");

            model.AdvanceTo(8d);
            Assert.That(model.Score, Is.EqualTo(22f).Within(0.0001f));
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Verification));

            model.AdvanceTo(22d);
            Assert.That(model.Score, Is.EqualTo(8f).Within(0.0001f));
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Verification));

            model.AdvanceTo(23d);
            Assert.That(model.Score, Is.EqualTo(7f).Within(0.0001f));
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Clear));
        }

        [Test]
        public void AdvanceTo_SameTimestampDoesNotDecayTwiceAndLargeAdvanceClampsToZero()
        {
            var model = CreateModel(120f, 2f);
            model.AddScore(20f);

            model.AdvanceTo(3d);
            float scoreAfterFirstAdvance = model.Score;
            ZoneAlertChange sameTimestamp = model.AdvanceTo(3d);

            Assert.That(scoreAfterFirstAdvance, Is.EqualTo(14f).Within(0.0001f));
            Assert.That(model.Score, Is.EqualTo(scoreAfterFirstAdvance).Within(0.0001f));
            Assert.That(sameTimestamp.ScoreChanged, Is.False);

            model.AdvanceTo(double.MaxValue);
            Assert.That(model.Score, Is.Zero);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Clear));
        }

        [Test]
        public void AdvanceTo_ActiveIncidentPreservesContributionFloorAndLevel()
        {
            var model = CreateModel(120f, 2f);
            model.OpenIncident("battery_slot", 50f);
            model.AddScore(20f);

            model.AdvanceTo(10_000d);

            Assert.That(model.Score, Is.EqualTo(50f).Within(0.0001f));
            Assert.That(model.Level, Is.EqualTo(AlertLevel.InventoryMismatch));
            Assert.That(model.ActiveIncidentCount, Is.EqualTo(1));
            Assert.That(model.IsIncidentOpen("battery_slot"), Is.True);
        }

        [Test]
        public void AdvanceTo_ClosedIncidentAllowsResidualScoreToDecayToClear()
        {
            var model = CreateModel(120f, 1f);
            model.OpenIncident("battery_slot", 50f);
            model.AdvanceTo(100d);

            ZoneAlertChange closed = model.CloseIncident("battery_slot");
            model.AdvanceTo(200d);

            Assert.That(closed.IncidentClosed, Is.True);
            Assert.That(model.ActiveIncidentCount, Is.Zero);
            Assert.That(model.Score, Is.Zero);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Clear));
        }

        [Test]
        public void AdvanceTo_RejectsTimeRegressionAndInvalidTime()
        {
            var model = CreateModel(120f, 1f);
            model.AdvanceTo(5d);

            Assert.Throws<ArgumentOutOfRangeException>(() => model.AdvanceTo(4d));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.AdvanceTo(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.AdvanceTo(double.PositiveInfinity));
        }

        [Test]
        public void InvalidConfigurationsAndScoreInputs_AreRejected()
        {
            Assert.Throws<ArgumentException>(() =>
                new ZoneAlertThresholds(10f, 10f, 50f, 100f, 2f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ZoneAlertThresholds(10f, 25f, 50f, 100f, 10f));
            Assert.Throws<ArgumentException>(() =>
                new ZoneAlertModel(default, 120f, 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ZoneAlertModel(CreateThresholds(), 99f, 1f));

            var model = CreateModel(120f, 1f);
            Assert.Throws<ArgumentOutOfRangeException>(() => model.AddScore(-1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.AddScore(float.NaN));
            Assert.Throws<ArgumentException>(() => model.OpenIncident(" ", 1f));
        }

        [Test]
        public void Reset_ClearsScoreLevelTimeAndIncidents()
        {
            var model = CreateModel(120f, 1f);
            model.OpenIncident("battery_slot", 60f);
            model.AdvanceTo(5d);

            model.Reset(100d);

            Assert.That(model.Score, Is.Zero);
            Assert.That(model.Level, Is.EqualTo(AlertLevel.Clear));
            Assert.That(model.LastElapsedTime, Is.EqualTo(100d));
            Assert.That(model.ActiveIncidentCount, Is.Zero);
            Assert.That(model.IsIncidentOpen("battery_slot"), Is.False);
        }

        private static ZoneAlertModel CreateModel(float maximumScore, float decayPerSecond)
        {
            return new ZoneAlertModel(CreateThresholds(), maximumScore, decayPerSecond);
        }

        private static ZoneAlertThresholds CreateThresholds()
        {
            return new ZoneAlertThresholds(10f, 25f, 50f, 100f, 2f);
        }
    }
}
