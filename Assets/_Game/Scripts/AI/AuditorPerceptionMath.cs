using UnityEngine;

namespace AfterClosing.AI
{
    public static class AuditorPerceptionMath
    {
        private const float Epsilon = 0.000001f;

        public static bool IsWithinVisionCone(
            Vector3 origin,
            Vector3 forward,
            Vector3 target,
            float maximumDistance,
            float fullAngleDegrees)
        {
            if (!IsFiniteNonNegative(maximumDistance) ||
                !IsFiniteNonNegative(fullAngleDegrees))
            {
                return false;
            }

            Vector3 toTarget = target - origin;
            float squareDistance = toTarget.sqrMagnitude;
            if (squareDistance > maximumDistance * maximumDistance)
            {
                return false;
            }

            if (squareDistance <= Epsilon)
            {
                return true;
            }

            if (forward.sqrMagnitude <= Epsilon)
            {
                return false;
            }

            float clampedAngle = Mathf.Clamp(fullAngleDegrees, 0f, 360f);
            if (clampedAngle >= 360f - Epsilon)
            {
                return true;
            }

            float minimumDot = Mathf.Cos(clampedAngle * 0.5f * Mathf.Deg2Rad);
            float forwardDot = Vector3.Dot(forward.normalized, toTarget.normalized);
            return forwardDot >= minimumDot - Epsilon;
        }

        public static bool IsNoiseAudible(
            NoiseEvent noise,
            Vector3 listenerPosition,
            float hearingSensitivity,
            double observedAt,
            float maximumAge)
        {
            if (!IsFiniteNonNegative(hearingSensitivity) ||
                !IsFiniteNonNegative(maximumAge) ||
                double.IsNaN(observedAt) ||
                double.IsInfinity(observedAt) ||
                observedAt < 0d ||
                observedAt < noise.EmittedAt)
            {
                return false;
            }

            if (observedAt - noise.EmittedAt > maximumAge || noise.Loudness <= 0f)
            {
                return false;
            }

            double audibleDistance = (double)noise.Loudness * hearingSensitivity;
            if (audibleDistance <= 0d)
            {
                return false;
            }

            double squareDistance = (noise.Position - listenerPosition).sqrMagnitude;
            return squareDistance <= audibleDistance * audibleDistance;
        }

        public static float CalculateAudibilityScore(
            NoiseEvent noise,
            Vector3 listenerPosition,
            float hearingSensitivity)
        {
            if (!IsFiniteNonNegative(hearingSensitivity) ||
                noise.Loudness <= 0f ||
                hearingSensitivity <= 0f)
            {
                return 0f;
            }

            float audibleDistance = noise.Loudness * hearingSensitivity;
            float distance = Vector3.Distance(noise.Position, listenerPosition);
            return distance > audibleDistance
                ? 0f
                : audibleDistance / Mathf.Max(1f, distance);
        }

        private static bool IsFiniteNonNegative(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }
}
