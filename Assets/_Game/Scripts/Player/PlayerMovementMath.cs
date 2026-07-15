using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    public static class PlayerMovementMath
    {
        public static Vector3 CalculateCameraRelativeDirection(
            Vector2 input,
            Vector3 cameraForward,
            Vector3 cameraRight,
            Vector3 up)
        {
            Vector2 clampedInput = Vector2.ClampMagnitude(input, 1f);
            Vector3 planarForward = Vector3.ProjectOnPlane(cameraForward, up).normalized;
            Vector3 planarRight = Vector3.ProjectOnPlane(cameraRight, up).normalized;

            if (planarForward.sqrMagnitude < 0.0001f)
            {
                planarForward = Vector3.ProjectOnPlane(Vector3.forward, up).normalized;
            }

            if (planarRight.sqrMagnitude < 0.0001f)
            {
                planarRight = Vector3.Cross(up, planarForward).normalized;
            }

            Vector3 direction = planarForward * clampedInput.y + planarRight * clampedInput.x;
            return Vector3.ClampMagnitude(direction, 1f);
        }

        public static float CalculateTargetSpeed(
            float inputMagnitude,
            bool sprintHeld,
            bool isCrouching,
            PlayerMotorSettings settings)
        {
            if (settings == null)
            {
                return 0f;
            }

            float speed = isCrouching
                ? settings.CrouchSpeed
                : sprintHeld ? settings.SprintSpeed : settings.WalkSpeed;
            return speed * Mathf.Clamp01(inputMagnitude);
        }

        public static Vector3 MovePlanarVelocity(
            Vector3 current,
            Vector3 desired,
            bool isGrounded,
            bool hasInput,
            float deltaTime,
            PlayerMotorSettings settings)
        {
            if (settings == null || deltaTime <= 0f)
            {
                return current;
            }

            float acceleration = hasInput
                ? settings.GroundAcceleration
                : settings.GroundDeceleration;
            if (!isGrounded)
            {
                acceleration *= settings.AirControl;
            }

            return Vector3.MoveTowards(current, desired, acceleration * deltaTime);
        }

        public static float CalculateJumpVelocity(float jumpHeight, float gravity)
        {
            if (jumpHeight <= 0f || gravity >= 0f)
            {
                return 0f;
            }

            return Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        public static float IntegrateVerticalVelocity(
            float currentVelocity,
            bool isGrounded,
            bool jumpPressed,
            float deltaTime,
            PlayerMotorSettings settings)
        {
            if (settings == null)
            {
                return currentVelocity;
            }

            if (isGrounded && currentVelocity < 0f)
            {
                currentVelocity = settings.GroundingVelocity;
            }

            if (isGrounded && jumpPressed)
            {
                return CalculateJumpVelocity(settings.JumpHeight, settings.Gravity);
            }

            if (deltaTime > 0f)
            {
                currentVelocity += settings.Gravity * deltaTime;
            }

            return Mathf.Max(currentVelocity, -settings.MaximumFallSpeed);
        }
    }
}
