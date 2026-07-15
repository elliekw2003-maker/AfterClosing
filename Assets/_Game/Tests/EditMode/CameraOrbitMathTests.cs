using AfterClosing.Gameplay.Cameras;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class CameraOrbitMathTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void ClampPitch_AcceptsBoundsInEitherOrder()
        {
            Assert.That(CameraOrbitMath.ClampPitch(80f, -30f, 60f), Is.EqualTo(60f));
            Assert.That(CameraOrbitMath.ClampPitch(-80f, 60f, -30f), Is.EqualTo(-30f));
            Assert.That(CameraOrbitMath.ClampPitch(15f, 60f, -30f), Is.EqualTo(15f));
        }

        [Test]
        public void CalculateLookDelta_ForPointer_UsesSensitivityWithoutFrameScaling()
        {
            Vector2 result = CameraOrbitMath.CalculateLookDelta(
                new Vector2(3f, -2f),
                true,
                0.5f,
                120f,
                0.25f);

            Assert.That(result.x, Is.EqualTo(1.5f).Within(Tolerance));
            Assert.That(result.y, Is.EqualTo(1f).Within(Tolerance));
        }

        [Test]
        public void CalculateLookDelta_ForStick_UsesDegreesPerSecondAndDeltaTime()
        {
            Vector2 result = CameraOrbitMath.CalculateLookDelta(
                new Vector2(0.5f, 0.25f),
                false,
                1f,
                120f,
                0.5f);

            Assert.That(result.x, Is.EqualTo(30f).Within(Tolerance));
            Assert.That(result.y, Is.EqualTo(-15f).Within(Tolerance));
        }

        [Test]
        public void CalculateLookDelta_WithNegativeScaleInputs_ReturnsZero()
        {
            Assert.That(
                CameraOrbitMath.CalculateLookDelta(Vector2.one, true, -1f, 120f, 1f),
                Is.EqualTo(Vector2.zero));
            Assert.That(
                CameraOrbitMath.CalculateLookDelta(Vector2.one, false, 1f, -120f, 1f),
                Is.EqualTo(Vector2.zero));
        }
    }
}
