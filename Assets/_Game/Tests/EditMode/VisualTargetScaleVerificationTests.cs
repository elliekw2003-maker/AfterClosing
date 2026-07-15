using System;
using AfterClosing.Gameplay.Debugging;
using NUnit.Framework;

namespace AfterClosing.Tests.EditMode
{
    public sealed class VisualTargetScaleVerificationTests
    {
        [TestCase(0.97f, 1f)]
        [TestCase(1.03f, 1f)]
        [TestCase(1.164f, 1.2f)]
        [TestCase(1.236f, 1.2f)]
        [TestCase(2.425f, 2.5f)]
        [TestCase(2.575f, 2.5f)]
        [TestCase(4.85f, 5f)]
        [TestCase(5.15f, 5f)]
        [TestCase(5.82f, 6f)]
        [TestCase(6.18f, 6f)]
        public void IsWithinTolerance_InclusiveAtThreePercent(float actual, float target)
        {
            Assert.That(
                VisualTargetScaleVerification.IsWithinTolerance(actual, target),
                Is.True);
        }

        [TestCase(0.969f, 1f)]
        [TestCase(1.031f, 1f)]
        [TestCase(1.163f, 1.2f)]
        [TestCase(1.237f, 1.2f)]
        [TestCase(2.424f, 2.5f)]
        [TestCase(2.576f, 2.5f)]
        [TestCase(4.849f, 5f)]
        [TestCase(5.151f, 5f)]
        [TestCase(5.819f, 6f)]
        [TestCase(6.181f, 6f)]
        public void IsWithinTolerance_RejectsValuesOutsideThreePercent(float actual, float target)
        {
            Assert.That(
                VisualTargetScaleVerification.IsWithinTolerance(actual, target),
                Is.False);
        }

        [Test]
        public void CalculateRelativeError_ReturnsTargetRelativeDifference()
        {
            Assert.That(
                VisualTargetScaleVerification.CalculateRelativeError(5.15f, 5f),
                Is.EqualTo(0.03f).Within(0.00001f));
        }

        [TestCase(-0.1f, 1f)]
        [TestCase(1f, 0f)]
        public void CalculateRelativeError_RejectsInvalidInputs(float actual, float target)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                VisualTargetScaleVerification.CalculateRelativeError(actual, target));
        }

        [Test]
        public void IsWithinTolerance_RejectsInvalidTolerance()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                VisualTargetScaleVerification.IsWithinTolerance(1f, 1f, -0.01f));
        }
    }
}
