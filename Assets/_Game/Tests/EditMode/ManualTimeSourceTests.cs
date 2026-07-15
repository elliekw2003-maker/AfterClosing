using System;
using AfterClosing.Core.Time;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class ManualTimeSourceTests
    {
        private const double Tolerance = 0.000001d;

        [Test]
        public void Advance_AccumulatesElapsedTimeAndTracksLatestDelta()
        {
            var source = new ManualTimeSource();

            source.Advance(0.25f);
            source.Advance(0.5f);

            Assert.That(source.ElapsedTime, Is.EqualTo(0.75d).Within(Tolerance));
            Assert.That(source.DeltaTime, Is.EqualTo(0.5f).Within((float)Tolerance));
            Assert.That(source.IsPaused, Is.False);
        }

        [Test]
        public void Advance_WhenPaused_DoesNotMoveTime()
        {
            var source = new ManualTimeSource();
            source.Advance(0.5f);
            source.SetPaused(true);

            source.Advance(10f);

            Assert.That(source.ElapsedTime, Is.EqualTo(0.5d).Within(Tolerance));
            Assert.That(source.DeltaTime, Is.Zero);
            Assert.That(source.IsPaused, Is.True);
        }

        [Test]
        public void SetPaused_WhenResumed_KeepsDeltaAtZeroUntilNextAdvance()
        {
            var source = new ManualTimeSource();
            source.Advance(0.5f);
            source.SetPaused(true);
            source.SetPaused(false);

            Assert.That(source.DeltaTime, Is.Zero);
            Assert.That(source.ElapsedTime, Is.EqualTo(0.5d).Within(Tolerance));

            source.Advance(0.25f);

            Assert.That(source.DeltaTime, Is.EqualTo(0.25f).Within((float)Tolerance));
            Assert.That(source.ElapsedTime, Is.EqualTo(0.75d).Within(Tolerance));
        }

        [Test]
        public void Reset_RestoresRequestedElapsedTimeAndUnpauses()
        {
            var source = new ManualTimeSource();
            source.Advance(2f);
            source.SetPaused(true);

            source.Reset(1.25d);

            Assert.That(source.ElapsedTime, Is.EqualTo(1.25d).Within(Tolerance));
            Assert.That(source.DeltaTime, Is.Zero);
            Assert.That(source.IsPaused, Is.False);
        }

        [Test]
        public void Advance_RejectsInvalidValues()
        {
            var source = new ManualTimeSource();

            Assert.Throws<ArgumentOutOfRangeException>(() => source.Advance(-0.01f));
            Assert.Throws<ArgumentOutOfRangeException>(() => source.Advance(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => source.Advance(float.PositiveInfinity));
        }

        [Test]
        public void Reset_RejectsInvalidValues()
        {
            var source = new ManualTimeSource();

            Assert.Throws<ArgumentOutOfRangeException>(() => source.Reset(-0.01d));
            Assert.Throws<ArgumentOutOfRangeException>(() => source.Reset(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => source.Reset(double.PositiveInfinity));
        }
    }
}
