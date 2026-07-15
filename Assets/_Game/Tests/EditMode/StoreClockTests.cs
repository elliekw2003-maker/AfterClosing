using System;
using System.Collections.Generic;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using AfterClosing.Gameplay.Store;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class StoreClockTests
    {
        private readonly List<UnityEngine.Object> _createdObjects =
            new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void Advance_AtExactPhaseBoundaries_EntersNextPhaseAtZeroElapsed()
        {
            var clock = new StoreClock(new StoreSchedule(10d, 5d, 20d));

            clock.Advance(10d);

            Assert.That(clock.CurrentPhase, Is.EqualTo(StorePhase.ClosingWarning));
            Assert.That(clock.ElapsedInPhase, Is.EqualTo(0d).Within(0.000001d));
            Assert.That(clock.RemainingInPhase, Is.EqualTo(5d).Within(0.000001d));

            clock.Advance(5d);

            Assert.That(clock.CurrentPhase, Is.EqualTo(StorePhase.Closed));
            Assert.That(clock.ElapsedInPhase, Is.EqualTo(0d).Within(0.000001d));
            Assert.That(clock.RemainingInPhase, Is.EqualTo(20d).Within(0.000001d));
        }

        [Test]
        public void Advance_WithLargeDelta_CrossesEachBoundaryExactlyOnce()
        {
            var clock = new StoreClock(new StoreSchedule(10d, 5d, 20d));
            var changes = new List<StorePhaseChange>();
            clock.PhaseChanged += changes.Add;

            clock.Advance(17d);

            Assert.That(changes, Has.Count.EqualTo(2));
            Assert.That(changes[0].PreviousPhase, Is.EqualTo(StorePhase.Open));
            Assert.That(changes[0].CurrentPhase, Is.EqualTo(StorePhase.ClosingWarning));
            Assert.That(changes[0].WasForced, Is.False);
            Assert.That(changes[1].PreviousPhase, Is.EqualTo(StorePhase.ClosingWarning));
            Assert.That(changes[1].CurrentPhase, Is.EqualTo(StorePhase.Closed));
            Assert.That(changes[1].WasForced, Is.False);
            Assert.That(clock.ElapsedInPhase, Is.EqualTo(2d).Within(0.000001d));

            clock.Advance(1d);

            Assert.That(changes, Has.Count.EqualTo(2),
                "Advancing inside Closed must not re-emit crossed phase boundaries.");
        }

        [Test]
        public void ForcePhase_ResetsElapsedAndRaisesOneForcedChange()
        {
            var clock = new StoreClock(new StoreSchedule(10d, 5d, 20d));
            StorePhaseChange observed = default;
            int changeCount = 0;
            clock.PhaseChanged += change =>
            {
                observed = change;
                changeCount++;
            };
            clock.Advance(3d);

            bool changed = clock.ForcePhase(StorePhase.Closed);

            Assert.That(changed, Is.True);
            Assert.That(changeCount, Is.EqualTo(1));
            Assert.That(observed.PreviousPhase, Is.EqualTo(StorePhase.Open));
            Assert.That(observed.CurrentPhase, Is.EqualTo(StorePhase.Closed));
            Assert.That(observed.WasForced, Is.True);
            Assert.That(clock.ElapsedInPhase, Is.Zero);

            bool reapplied = clock.ForcePhase(StorePhase.Closed);

            Assert.That(reapplied, Is.False);
            Assert.That(changeCount, Is.EqualTo(1),
                "Reapplying the current phase is not a phase transition.");
            Assert.That(clock.ElapsedInPhase, Is.Zero);
        }

        [Test]
        public void Advance_WithInvalidDelta_ThrowsWithoutChangingClock()
        {
            var clock = new StoreClock(new StoreSchedule(10d, 5d, 20d));

            Assert.That(
                () => clock.Advance(-0.01d),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(
                () => clock.Advance(double.NaN),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(
                () => clock.Advance(double.PositiveInfinity),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(
                () => clock.Advance(double.NegativeInfinity),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(clock.CurrentPhase, Is.EqualTo(StorePhase.Open));
            Assert.That(clock.ElapsedInPhase, Is.Zero);
        }

        [Test]
        public void Advance_AfterClosedDuration_ClampsAtTerminalPhase()
        {
            var clock = new StoreClock(new StoreSchedule(10d, 5d, 20d));
            var changes = new List<StorePhaseChange>();
            clock.PhaseChanged += changes.Add;

            clock.Advance(1000d);

            Assert.That(clock.CurrentPhase, Is.EqualTo(StorePhase.Closed));
            Assert.That(clock.ElapsedInPhase, Is.EqualTo(20d).Within(0.000001d));
            Assert.That(clock.RemainingInPhase, Is.Zero);
            Assert.That(clock.IsCurrentPhaseExpired, Is.True);
            Assert.That(changes, Has.Count.EqualTo(2));

            clock.Advance(1000d);

            Assert.That(clock.CurrentPhase, Is.EqualTo(StorePhase.Closed));
            Assert.That(clock.ElapsedInPhase, Is.EqualTo(20d).Within(0.000001d));
            Assert.That(changes, Has.Count.EqualTo(2));
        }

        [Test]
        public void Director_ManualTimeSourcePause_PreventsClockProgress()
        {
            StorePhaseDirector director = CreateDirector(out ManualTimeSource timeSource);
            timeSource.SetPaused(true);
            timeSource.Advance(12f);

            director.TickFromTimeSource();

            Assert.That(director.CurrentPhase, Is.EqualTo(StorePhase.Open));
            Assert.That(director.ElapsedInPhase, Is.Zero);

            timeSource.SetPaused(false);
            timeSource.Advance(2f);
            director.TickFromTimeSource();

            Assert.That(director.ElapsedInPhase, Is.EqualTo(2d).Within(0.000001d));

            director.SetRunning(false);
            timeSource.Advance(3f);
            director.TickFromTimeSource();

            Assert.That(
                director.ElapsedInPhase,
                Is.EqualTo(2d).Within(0.000001d),
                "A stopped director must not consume a ManualTimeSource delta.");
        }

        [Test]
        public void Director_DebugMultiplier_ScalesOnlyConsumedDelta()
        {
            StorePhaseDirector director = CreateDirector(out ManualTimeSource timeSource);
            director.SetDebugTimeMultiplier(5f);
            timeSource.Advance(2f);

            director.TickFromTimeSource();

            Assert.That(director.ElapsedInPhase, Is.EqualTo(10d).Within(0.000001d));
            Assert.That(timeSource.ElapsedTime, Is.EqualTo(2d).Within(0.000001d));
            Assert.That(timeSource.DeltaTime, Is.EqualTo(2f).Within(0.000001f));
        }

        [Test]
        public void Dispatcher_UnsortedCues_DispatchesAndResolvesByPhaseTime()
        {
            var lateAnnouncement = new StoreAnnouncementCueDefinition();
            lateAnnouncement.Configure(
                "late",
                StorePhase.ClosingWarning,
                8f,
                "Late",
                1f);
            var earlyAnnouncement = new StoreAnnouncementCueDefinition();
            earlyAnnouncement.Configure(
                "early",
                StorePhase.ClosingWarning,
                2f,
                "Early",
                1f);
            var lateDevice = new StoreDeviceCueDefinition();
            lateDevice.Configure(
                "late_device",
                "TestChannel",
                StorePhase.ClosingWarning,
                8f,
                false);
            var earlyDevice = new StoreDeviceCueDefinition();
            earlyDevice.Configure(
                "early_device",
                "TestChannel",
                StorePhase.ClosingWarning,
                2f,
                true);

            var schedule = Track(ScriptableObject.CreateInstance<StoreScheduleDefinition>());
            schedule.Configure(
                10f,
                20f,
                30f,
                new[] { lateAnnouncement, earlyAnnouncement },
                Array.Empty<StoreLightingCueDefinition>(),
                new[] { lateDevice, earlyDevice },
                Array.Empty<StoreAiActivationCueDefinition>());
            var systemObject = Track(new GameObject("UnsortedScheduleTest"));
            var director = systemObject.AddComponent<StorePhaseDirector>();
            director.Configure(schedule, new ManualTimeSource(), false, true);
            var dispatcher = systemObject.AddComponent<StoreScheduleEventDispatcher>();
            dispatcher.Configure(director, schedule);
            var observed = new List<string>();
            dispatcher.AnnouncementCueTriggered += cue => observed.Add(cue.Id);

            director.ForcePhase(StorePhase.ClosingWarning);
            director.Advance(9d);

            Assert.That(observed, Is.EqualTo(new[] { "early", "late" }));
            Assert.That(dispatcher.TryGetDeviceState("TestChannel", out bool active), Is.True);
            Assert.That(active, Is.False, "The latest cue by time must win, not the last array item.");
        }

        private StorePhaseDirector CreateDirector(out ManualTimeSource timeSource)
        {
            var schedule = Track(ScriptableObject.CreateInstance<StoreScheduleDefinition>());
            schedule.ConfigurePrototypeDefaults();
            var directorObject = Track(new GameObject("StorePhaseDirectorTest"));
            var director = directorObject.AddComponent<StorePhaseDirector>();
            timeSource = new ManualTimeSource();
            director.Configure(schedule, timeSource, true, true);
            return director;
        }

        private T Track<T>(T value) where T : UnityEngine.Object
        {
            _createdObjects.Add(value);
            return value;
        }
    }
}
