using AfterClosing.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace AfterClosing.Tests.EditMode
{
    public sealed class PlayerMovementMathTests
    {
        private const float Tolerance = 0.0001f;

        [Test]
        public void PlayerMotorSettings_SanitizeRepairsInvalidSerializedValues()
        {
            var settings = new PlayerMotorSettings();
            JsonUtility.FromJsonOverwrite(
                "{\"_walkSpeed\":-4,\"_sprintSpeed\":-2,\"_crouchSpeed\":99," +
                "\"_airControl\":5,\"_gravity\":3,\"_standingHeight\":0," +
                "\"_crouchingHeight\":9}",
                settings);

            settings.Sanitize();

            Assert.That(settings.WalkSpeed, Is.Zero);
            Assert.That(settings.SprintSpeed, Is.GreaterThanOrEqualTo(settings.WalkSpeed));
            Assert.That(settings.CrouchSpeed, Is.InRange(0f, settings.WalkSpeed));
            Assert.That(settings.AirControl, Is.InRange(0f, 1f));
            Assert.That(settings.Gravity, Is.LessThan(0f));
            Assert.That(settings.StandingHeight, Is.GreaterThanOrEqualTo(0.2f));
            Assert.That(settings.CrouchingHeight, Is.LessThanOrEqualTo(settings.StandingHeight));
        }

        [Test]
        public void CalculateCameraRelativeDirection_ProjectsCameraAxesOntoMovementPlane()
        {
            Vector3 result = PlayerMovementMath.CalculateCameraRelativeDirection(
                Vector2.up,
                new Vector3(1f, 1f, 0f),
                new Vector3(0f, 1f, -1f),
                Vector3.up);

            Assert.That(result.x, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(result.y, Is.Zero.Within(Tolerance));
            Assert.That(result.z, Is.Zero.Within(Tolerance));
        }

        [Test]
        public void CalculateCameraRelativeDirection_ClampsDiagonalInputToUnitLength()
        {
            Vector3 result = PlayerMovementMath.CalculateCameraRelativeDirection(
                new Vector2(1f, 1f),
                Vector3.forward,
                Vector3.right,
                Vector3.up);

            Assert.That(result.magnitude, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(result.x, Is.GreaterThan(0f));
            Assert.That(result.z, Is.GreaterThan(0f));
        }

        [Test]
        public void CalculateTargetSpeed_UsesMovementModeAndClampedInputMagnitude()
        {
            var settings = new PlayerMotorSettings();
            settings.Sanitize();

            Assert.That(
                PlayerMovementMath.CalculateTargetSpeed(1f, false, false, settings),
                Is.EqualTo(settings.WalkSpeed).Within(Tolerance));
            Assert.That(
                PlayerMovementMath.CalculateTargetSpeed(1f, true, false, settings),
                Is.EqualTo(settings.SprintSpeed).Within(Tolerance));
            Assert.That(
                PlayerMovementMath.CalculateTargetSpeed(1f, true, true, settings),
                Is.EqualTo(settings.CrouchSpeed).Within(Tolerance));
            Assert.That(
                PlayerMovementMath.CalculateTargetSpeed(2f, false, false, settings),
                Is.EqualTo(settings.WalkSpeed).Within(Tolerance));
        }

        [Test]
        public void MovePlanarVelocity_AppliesReducedControlWhileAirborne()
        {
            var settings = new PlayerMotorSettings();
            settings.Sanitize();
            var desired = new Vector3(10f, 0f, 0f);

            Vector3 grounded = PlayerMovementMath.MovePlanarVelocity(
                Vector3.zero,
                desired,
                true,
                true,
                0.1f,
                settings);
            Vector3 airborne = PlayerMovementMath.MovePlanarVelocity(
                Vector3.zero,
                desired,
                false,
                true,
                0.1f,
                settings);

            Assert.That(grounded.x, Is.EqualTo(settings.GroundAcceleration * 0.1f).Within(Tolerance));
            Assert.That(
                airborne.x,
                Is.EqualTo(settings.GroundAcceleration * settings.AirControl * 0.1f)
                    .Within(Tolerance));
            Assert.That(airborne.x, Is.LessThan(grounded.x));
        }

        [Test]
        public void IntegrateVerticalVelocity_JumpsFromGroundAndCapsFallSpeed()
        {
            var settings = new PlayerMotorSettings();
            settings.Sanitize();

            float jumpVelocity = PlayerMovementMath.IntegrateVerticalVelocity(
                settings.GroundingVelocity,
                true,
                true,
                0.02f,
                settings);
            float expectedJumpVelocity = Mathf.Sqrt(settings.JumpHeight * -2f * settings.Gravity);
            float cappedFallVelocity = PlayerMovementMath.IntegrateVerticalVelocity(
                -settings.MaximumFallSpeed,
                false,
                false,
                1f,
                settings);

            Assert.That(jumpVelocity, Is.EqualTo(expectedJumpVelocity).Within(Tolerance));
            Assert.That(
                cappedFallVelocity,
                Is.EqualTo(-settings.MaximumFallSpeed).Within(Tolerance));
        }
    }
}
