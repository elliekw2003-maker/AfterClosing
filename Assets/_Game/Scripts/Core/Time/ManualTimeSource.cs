using System;

namespace AfterClosing.Core.Time
{
    public sealed class ManualTimeSource : ITimeSource
    {
        private float _deltaTime;
        private double _elapsedTime;
        private bool _isPaused;

        public float DeltaTime => _deltaTime;

        public double ElapsedTime => _elapsedTime;

        public bool IsPaused => _isPaused;

        public void Advance(float seconds)
        {
            ValidateFiniteNonNegative(seconds, nameof(seconds));

            if (_isPaused)
            {
                _deltaTime = 0f;
                return;
            }

            _deltaTime = seconds;
            _elapsedTime += seconds;
        }

        public void SetPaused(bool isPaused)
        {
            if (_isPaused == isPaused)
            {
                return;
            }

            _isPaused = isPaused;
            _deltaTime = 0f;
        }

        public void Reset(double elapsedTime = 0d)
        {
            ValidateFiniteNonNegative(elapsedTime, nameof(elapsedTime));

            _elapsedTime = elapsedTime;
            _deltaTime = 0f;
            _isPaused = false;
        }

        private static void ValidateFiniteNonNegative(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Time values must be finite and non-negative.");
            }
        }

        private static void ValidateFiniteNonNegative(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Time values must be finite and non-negative.");
            }
        }
    }
}
