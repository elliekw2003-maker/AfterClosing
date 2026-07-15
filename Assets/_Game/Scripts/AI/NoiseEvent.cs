using System;
using UnityEngine;

namespace AfterClosing.AI
{
    public readonly struct NoiseEvent
    {
        public NoiseEvent(
            Vector3 position,
            float loudness,
            double emittedAt,
            int sourceInstanceId = 0)
        {
            ValidatePosition(position);
            ValidateFiniteNonNegative(loudness, nameof(loudness));
            ValidateFiniteNonNegative(emittedAt, nameof(emittedAt));

            Position = position;
            Loudness = loudness;
            EmittedAt = emittedAt;
            SourceInstanceId = sourceInstanceId;
        }

        public Vector3 Position { get; }

        // Loudness is the audible radius in world units at sensitivity 1.
        public float Loudness { get; }

        public double EmittedAt { get; }

        public int SourceInstanceId { get; }

        private static void ValidatePosition(Vector3 position)
        {
            if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(position),
                    position,
                    "Noise positions must contain finite coordinates.");
            }
        }

        private static void ValidateFiniteNonNegative(float value, string parameterName)
        {
            if (!IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Noise values must be finite and non-negative.");
            }
        }

        private static void ValidateFiniteNonNegative(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Noise time must be finite and non-negative.");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
