using System;
using System.Collections.Generic;
using AfterClosing.Gameplay.Store;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class StockLedgerModelTests
    {
        [Test]
        public void Register_TrimsIdsRejectsDuplicatesAndTracksIndependentEntries()
        {
            var model = new StockLedgerModel();

            Assert.That(model.Register(" battery_9v ", 10d), Is.True);
            Assert.That(model.Register("battery_9v", 20d), Is.False);
            Assert.That(model.Register("label_roll", 5d), Is.True);

            Assert.That(model.Count, Is.EqualTo(2));
            Assert.That(model.Contains(" battery_9v"), Is.True);
            Assert.That(model.GetState("battery_9v"), Is.EqualTo(StockEntryState.InSlot));
            Assert.That(model.GetState("label_roll"), Is.EqualTo(StockEntryState.InSlot));
        }

        [Test]
        public void UnauthorizedRemoval_OpensMismatchAtExactGraceBoundaryOnlyOnce()
        {
            var model = new StockLedgerModel();
            model.Register("battery_9v", 10d);

            StockSlotEvaluation started = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                5d);
            StockSlotEvaluation beforeBoundary = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                14.999d);
            StockSlotEvaluation atBoundary = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                15d);
            StockSlotEvaluation repeated = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                16d);

            Assert.That(started.CurrentState, Is.EqualTo(StockEntryState.GracePeriod));
            Assert.That(started.RemainingGrace, Is.EqualTo(10d).Within(0.000001d));
            Assert.That(beforeBoundary.MismatchOpened, Is.False);
            Assert.That(beforeBoundary.RemainingGrace, Is.EqualTo(0.001d).Within(0.000001d));
            Assert.That(atBoundary.CurrentState, Is.EqualTo(StockEntryState.Mismatched));
            Assert.That(atBoundary.MismatchOpened, Is.True);
            Assert.That(repeated.CurrentState, Is.EqualTo(StockEntryState.Mismatched));
            Assert.That(repeated.MismatchOpened, Is.False);
        }

        [Test]
        public void ReturnBeforeDeadline_ResetsGraceForTheNextDeparture()
        {
            var model = new StockLedgerModel();
            model.Register("battery_9v", 10d);

            model.Evaluate("battery_9v", StockObservation.Unauthorized, 0d);
            StockSlotEvaluation returned = model.Evaluate(
                "battery_9v",
                StockObservation.InSlot,
                5d);
            StockSlotEvaluation departedAgain = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                20d);
            StockSlotEvaluation beforeBoundary = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                29.999d);
            StockSlotEvaluation atBoundary = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                30d);

            Assert.That(returned.CurrentState, Is.EqualTo(StockEntryState.InSlot));
            Assert.That(returned.MismatchClosed, Is.False);
            Assert.That(departedAgain.RemainingGrace, Is.EqualTo(10d).Within(0.000001d));
            Assert.That(beforeBoundary.MismatchOpened, Is.False);
            Assert.That(atBoundary.MismatchOpened, Is.True);
        }

        [Test]
        public void AuthorizedReturn_IsExemptUntilItLeavesTheReturnRoute()
        {
            var model = new StockLedgerModel();
            model.Register("battery_9v", 10d);

            StockSlotEvaluation authorized = model.Evaluate(
                "battery_9v",
                StockObservation.AuthorizedReturn,
                0d);
            StockSlotEvaluation stillAuthorized = model.Evaluate(
                "battery_9v",
                StockObservation.AuthorizedReturn,
                100d);
            StockSlotEvaluation leftRoute = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                100d);
            StockSlotEvaluation expired = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                110d);

            Assert.That(authorized.CurrentState, Is.EqualTo(StockEntryState.AuthorizedReturn));
            Assert.That(stillAuthorized.MismatchOpened, Is.False);
            Assert.That(leftRoute.CurrentState, Is.EqualTo(StockEntryState.GracePeriod));
            Assert.That(leftRoute.RemainingGrace, Is.EqualTo(10d).Within(0.000001d));
            Assert.That(expired.MismatchOpened, Is.True);
        }

        [Test]
        public void Installed_ClosesAnActiveMismatchAndIsTerminal()
        {
            var model = new StockLedgerModel();
            model.Register("battery_9v", 0d);
            StockSlotEvaluation mismatch = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                0d);

            StockSlotEvaluation installed = model.Evaluate(
                "battery_9v",
                StockObservation.Installed,
                1d);
            StockSlotEvaluation laterUnauthorized = model.Evaluate(
                "battery_9v",
                StockObservation.Unauthorized,
                100d);

            Assert.That(mismatch.MismatchOpened, Is.True);
            Assert.That(installed.CurrentState, Is.EqualTo(StockEntryState.ExemptInstalled));
            Assert.That(installed.MismatchClosed, Is.True);
            Assert.That(laterUnauthorized.CurrentState, Is.EqualTo(StockEntryState.ExemptInstalled));
            Assert.That(laterUnauthorized.MismatchOpened, Is.False);
        }

        [Test]
        public void Entries_UseIndependentClocksAndRejectPerEntryTimeRegression()
        {
            var model = new StockLedgerModel();
            model.Register("battery_9v", 10d);
            model.Register("label_roll", 5d);

            model.Evaluate("battery_9v", StockObservation.Unauthorized, 10d);
            StockSlotEvaluation labelStarted = model.Evaluate(
                "label_roll",
                StockObservation.Unauthorized,
                2d);
            StockSlotEvaluation labelExpired = model.Evaluate(
                "label_roll",
                StockObservation.Unauthorized,
                7d);

            Assert.That(labelStarted.RemainingGrace, Is.EqualTo(5d).Within(0.000001d));
            Assert.That(labelExpired.MismatchOpened, Is.True);
            Assert.That(model.GetState("battery_9v"), Is.EqualTo(StockEntryState.GracePeriod));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                model.Evaluate("battery_9v", StockObservation.InSlot, 9d));
        }

        [Test]
        public void Unregister_ReportsWhetherAMismatchWasActive()
        {
            var model = new StockLedgerModel();
            model.Register("battery_9v", 0d);
            model.Evaluate("battery_9v", StockObservation.Unauthorized, 0d);

            Assert.That(model.Unregister("battery_9v", out bool wasActive), Is.True);
            Assert.That(wasActive, Is.True);
            Assert.That(model.Unregister("battery_9v", out bool missingWasActive), Is.False);
            Assert.That(missingWasActive, Is.False);
        }

        [Test]
        public void InvalidRegistrationAndUnknownEvaluation_AreRejected()
        {
            var model = new StockLedgerModel();

            Assert.Throws<ArgumentException>(() => model.Register(" ", 1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Register("a", -1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => model.Register("a", double.NaN));
            Assert.Throws<KeyNotFoundException>(() =>
                model.Evaluate("missing", StockObservation.InSlot, 0d));
        }
    }
}
