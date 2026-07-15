using UnityEngine;

namespace AfterClosing.Gameplay.Items
{
    public static class CarryPoseSolver
    {
        private const float MinimumSpanSqrMagnitude = 0.0001f;

        public static bool TrySolve(
            CarryPoseSample[] samples,
            int sampleCount,
            Quaternion fallbackRotation,
            out Vector3 position,
            out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = NormalizeOrIdentity(fallbackRotation);
            if (samples == null || sampleCount <= 0 || sampleCount > samples.Length)
            {
                return false;
            }

            if (sampleCount == 1)
            {
                rotation = YawOnly(samples[0].WorldAnchorRotation, rotation);
                position = samples[0].WorldAnchorPosition -
                    rotation * samples[0].LocalHandlePosition;
                return IsFinite(position) && IsFinite(rotation);
            }

            int firstIndex = 0;
            int secondIndex = 1;
            float longestLocalSpan = -1f;
            for (int i = 0; i < sampleCount - 1; i++)
            {
                for (int j = i + 1; j < sampleCount; j++)
                {
                    Vector3 localSpan = samples[j].LocalHandlePosition -
                        samples[i].LocalHandlePosition;
                    localSpan.y = 0f;
                    float span = localSpan.sqrMagnitude;
                    if (span > longestLocalSpan)
                    {
                        longestLocalSpan = span;
                        firstIndex = i;
                        secondIndex = j;
                    }
                }
            }

            Vector3 selectedLocalSpan = samples[secondIndex].LocalHandlePosition -
                samples[firstIndex].LocalHandlePosition;
            Vector3 selectedWorldSpan = samples[secondIndex].WorldAnchorPosition -
                samples[firstIndex].WorldAnchorPosition;
            selectedLocalSpan.y = 0f;
            selectedWorldSpan.y = 0f;
            if (selectedLocalSpan.sqrMagnitude >= MinimumSpanSqrMagnitude &&
                selectedWorldSpan.sqrMagnitude >= MinimumSpanSqrMagnitude)
            {
                float yaw = Vector3.SignedAngle(
                    selectedLocalSpan,
                    selectedWorldSpan,
                    Vector3.up);
                rotation = Quaternion.AngleAxis(yaw, Vector3.up);
            }

            Vector3 sum = Vector3.zero;
            for (int i = 0; i < sampleCount; i++)
            {
                sum += samples[i].WorldAnchorPosition -
                    rotation * samples[i].LocalHandlePosition;
            }

            position = sum / sampleCount;
            return IsFinite(position) && IsFinite(rotation);
        }

        private static Quaternion YawOnly(Quaternion source, Quaternion fallback)
        {
            Vector3 forward = source * Vector3.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < MinimumSpanSqrMagnitude)
            {
                forward = fallback * Vector3.forward;
                forward.y = 0f;
            }

            return forward.sqrMagnitude < MinimumSpanSqrMagnitude
                ? Quaternion.identity
                : Quaternion.LookRotation(forward.normalized, Vector3.up);
        }

        private static Quaternion NormalizeOrIdentity(Quaternion value)
        {
            float magnitude = Mathf.Sqrt(
                value.x * value.x + value.y * value.y +
                value.z * value.z + value.w * value.w);
            if (magnitude < 0.0001f || !float.IsFinite(magnitude))
            {
                return Quaternion.identity;
            }

            float inverse = 1f / magnitude;
            return new Quaternion(
                value.x * inverse,
                value.y * inverse,
                value.z * inverse,
                value.w * inverse);
        }

        private static bool IsFinite(Vector3 value)
        {
            return float.IsFinite(value.x) &&
                float.IsFinite(value.y) &&
                float.IsFinite(value.z);
        }

        private static bool IsFinite(Quaternion value)
        {
            return float.IsFinite(value.x) &&
                float.IsFinite(value.y) &&
                float.IsFinite(value.z) &&
                float.IsFinite(value.w);
        }
    }
}
