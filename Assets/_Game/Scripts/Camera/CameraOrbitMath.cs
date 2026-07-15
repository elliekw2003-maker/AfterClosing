using UnityEngine;

namespace AfterClosing.Gameplay.Cameras
{
    public static class CameraOrbitMath
    {
        public static float ClampPitch(float pitch, float minimum, float maximum)
        {
            float min = Mathf.Min(minimum, maximum);
            float max = Mathf.Max(minimum, maximum);
            return Mathf.Clamp(pitch, min, max);
        }

        public static Vector2 CalculateLookDelta(
            Vector2 rawInput,
            bool isPointerDelta,
            float mouseSensitivity,
            float stickDegreesPerSecond,
            float deltaTime)
        {
            float scale = isPointerDelta
                ? Mathf.Max(0f, mouseSensitivity)
                : Mathf.Max(0f, stickDegreesPerSecond) * Mathf.Max(0f, deltaTime);
            return new Vector2(rawInput.x, -rawInput.y) * scale;
        }
    }
}
