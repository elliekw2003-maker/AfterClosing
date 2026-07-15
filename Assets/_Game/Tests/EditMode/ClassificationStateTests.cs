using System.Collections.Generic;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using AfterClosing.Gameplay.Classification;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class ClassificationStateTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void Constructor_StartsUnregisteredWithoutEmittingChange()
        {
            var state = new ClassificationState(new ManualTimeSource());
            int changed = 0;
            state.ClassificationChanged += (_, __) => changed++;

            Assert.That(state.Type, Is.EqualTo(ClassificationType.Unregistered));
            Assert.That(state.Current.IsTimed, Is.False);
            Assert.That(state.RemainingDuration, Is.EqualTo(double.PositiveInfinity));
            Assert.That(changed, Is.Zero);
        }

        [Test]
        public void RefreshExpiry_AtAbsoluteExpiry_RevertsAndEmitsExactlyOnce()
        {
            var time = new ManualTimeSource();
            ClassificationDefinition display = CreateDefinition(
                "display_toy",
                ClassificationType.DisplayItem,
                5f);
            var state = new ClassificationState(time);
            int changed = 0;
            int expired = 0;
            state.ClassificationChanged += (_, __) => changed++;
            state.ClassificationExpired += _ => expired++;

            Assert.That(state.TryApply(display), Is.True);
            time.Advance(4.999f);
            Assert.That(state.RefreshExpiry(), Is.False);
            time.Reset(5d);

            Assert.That(state.RefreshExpiry(), Is.True);
            Assert.That(state.Type, Is.EqualTo(ClassificationType.Unregistered));
            Assert.That(changed, Is.EqualTo(2), "Apply and expiry each change state once.");
            Assert.That(expired, Is.EqualTo(1));

            Assert.That(state.RefreshExpiry(), Is.False);
            Assert.That(changed, Is.EqualTo(2));
            Assert.That(expired, Is.EqualTo(1));
        }

        [Test]
        public void IsCurrentActive_RejectsExpiredClassificationWithoutRefreshingState()
        {
            var time = new ManualTimeSource();
            ClassificationDefinition display = CreateDefinition(
                "display_toy",
                ClassificationType.DisplayItem,
                2f);
            var state = new ClassificationState(time);

            Assert.That(state.TryApply(display), Is.True);
            Assert.That(state.IsCurrentActive, Is.True);

            time.Advance(2f);

            Assert.That(state.IsCurrentActive, Is.False);
            Assert.That(
                state.Type,
                Is.EqualTo(ClassificationType.DisplayItem),
                "An authoritative read must not mutate state or publish expiry events.");
        }

        [Test]
        public void RefreshExpiry_WhilePaused_DoesNotExpire()
        {
            var time = new ManualTimeSource();
            ClassificationDefinition display = CreateDefinition(
                "display_toy",
                ClassificationType.DisplayItem,
                2f);
            var state = new ClassificationState(time);
            state.TryApply(display);
            time.Advance(1f);
            time.SetPaused(true);
            time.Advance(10f);

            Assert.That(state.RefreshExpiry(), Is.False);
            Assert.That(state.Type, Is.EqualTo(ClassificationType.DisplayItem));

            time.SetPaused(false);
            time.Advance(1f);
            Assert.That(state.RefreshExpiry(), Is.True);
        }

        [Test]
        public void TryApply_UsesCurrentAbsoluteTimeAndCanRefreshDuration()
        {
            var time = new ManualTimeSource();
            ClassificationDefinition display = CreateDefinition(
                "display_toy",
                ClassificationType.DisplayItem,
                4f);
            var state = new ClassificationState(time);
            time.Advance(10f);

            state.TryApply(display);

            Assert.That(state.Current.AppliedAt, Is.EqualTo(10d).Within(0.000001d));
            Assert.That(state.Current.ExpiresAt, Is.EqualTo(14d).Within(0.000001d));

            time.Advance(2f);
            Assert.That(state.TryApply(display), Is.True);
            Assert.That(state.Current.AppliedAt, Is.EqualTo(12d).Within(0.000001d));
            Assert.That(state.Current.ExpiresAt, Is.EqualTo(16d).Within(0.000001d));
        }

        [Test]
        public void ZeroDurationClassification_RemainsUntilExplicitlyCleared()
        {
            var time = new ManualTimeSource();
            ClassificationDefinition display = CreateDefinition(
                "permanent_display",
                ClassificationType.DisplayItem,
                0f);
            var state = new ClassificationState(time);
            state.TryApply(display);
            time.Advance(1000f);

            Assert.That(state.RefreshExpiry(), Is.False);
            Assert.That(state.Type, Is.EqualTo(ClassificationType.DisplayItem));
            Assert.That(state.Current.IsTimed, Is.False);
            Assert.That(state.Clear(), Is.True);
            Assert.That(state.Clear(), Is.False);
        }

        [Test]
        public void Constructor_RejectsNonUnregisteredFallbackDefinition()
        {
            ClassificationDefinition invalidFallback = CreateDefinition(
                "display_toy",
                ClassificationType.DisplayItem,
                5f);

            Assert.That(
                () => new ClassificationState(new ManualTimeSource(), invalidFallback),
                Throws.ArgumentException);
        }

        private ClassificationDefinition CreateDefinition(
            string id,
            ClassificationType type,
            float duration)
        {
            var definition = ScriptableObject.CreateInstance<ClassificationDefinition>();
            definition.Configure(
                id,
                type,
                id,
                duration,
                StoreMerchandiseCategory.Toys,
                false,
                type == ClassificationType.ReturnItem,
                type == ClassificationType.DisplayItem,
                1f,
                type == ClassificationType.ReturnItem
                    ? ClassificationDestinationType.CustomerServiceReturnCage
                    : ClassificationDestinationType.DisplayZone);
            _createdObjects.Add(definition);
            return definition;
        }
    }
}
