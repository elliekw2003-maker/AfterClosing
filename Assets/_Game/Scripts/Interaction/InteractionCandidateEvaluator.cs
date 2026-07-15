using UnityEngine;

namespace AfterClosing.Gameplay.Interaction
{
    public static class InteractionCandidateEvaluator
    {
        public const float InvalidScore = -1f;

        public static bool IsWithinDistance(
            Vector3 origin,
            Vector3 target,
            float maximumDistance)
        {
            if (maximumDistance < 0f)
            {
                return false;
            }

            return (target - origin).sqrMagnitude <= maximumDistance * maximumDistance;
        }

        public static float CalculateScore(
            Vector3 origin,
            Vector3 forward,
            Vector3 target,
            float maximumDistance,
            float minimumForwardDot)
        {
            Vector3 toTarget = target - origin;
            float distance = toTarget.magnitude;
            if (distance > maximumDistance || maximumDistance <= 0f)
            {
                return InvalidScore;
            }

            float forwardDot = distance <= 0.0001f
                ? 1f
                : Vector3.Dot(forward.normalized, toTarget / distance);
            if (forwardDot < minimumForwardDot)
            {
                return InvalidScore;
            }

            float distanceScore = 1f - Mathf.Clamp01(distance / maximumDistance);
            return forwardDot * 2f + distanceScore;
        }
    }
}
