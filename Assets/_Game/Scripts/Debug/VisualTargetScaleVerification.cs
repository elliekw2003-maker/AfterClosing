using System;
using UnityEngine;

namespace AfterClosing.Gameplay.Debugging
{
    public static class VisualTargetScaleVerification
    {
        public const float DefaultTolerance = 0.03f;

        public static float CalculateRelativeError(float actual, float target)
        {
            if (float.IsNaN(actual) || float.IsInfinity(actual) || actual < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(actual));
            }

            if (float.IsNaN(target) || float.IsInfinity(target) || target <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(target));
            }

            return Mathf.Abs(actual - target) / target;
        }

        public static bool IsWithinTolerance(
            float actual,
            float target,
            float tolerance = DefaultTolerance)
        {
            if (float.IsNaN(tolerance) || float.IsInfinity(tolerance) || tolerance < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(tolerance));
            }

            const float BoundaryAllowance = 0.000001f;
            return CalculateRelativeError(actual, target) <= tolerance + BoundaryAllowance;
        }
    }
}
