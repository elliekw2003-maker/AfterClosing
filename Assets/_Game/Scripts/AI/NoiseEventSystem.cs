using System;
using UnityEngine;

namespace AfterClosing.AI
{
    [DisallowMultipleComponent]
    public sealed class NoiseEventSystem : MonoBehaviour
    {
        private const int MaximumCapacity = 256;
        private const int DefaultCapacity = 64;
        private const float DefaultMaximumEventAge = 8f;

        [SerializeField, Range(1, MaximumCapacity)] private int _capacity = DefaultCapacity;
        [SerializeField, Min(0f)] private float _maximumEventAge = DefaultMaximumEventAge;

        private NoiseEvent[] _buffer = Array.Empty<NoiseEvent>();
        private int _nextWriteIndex;
        private int _bufferedCount;

        public event Action<NoiseEvent> NoiseReported;

        public int Capacity => _capacity;

        public int BufferedCount => _bufferedCount;

        public float MaximumEventAge => _maximumEventAge;

        private void Awake()
        {
            EnsureBuffer();
        }

        private void OnValidate()
        {
            _capacity = Mathf.Clamp(_capacity, 1, MaximumCapacity);
            _maximumEventAge = SanitizeNonNegative(
                _maximumEventAge,
                DefaultMaximumEventAge);
        }

        public void Configure(int capacity, float maximumEventAge)
        {
            _capacity = Mathf.Clamp(capacity, 1, MaximumCapacity);
            _maximumEventAge = SanitizeNonNegative(
                maximumEventAge,
                DefaultMaximumEventAge);
            RebuildBuffer();
        }

        public void Report(
            Vector3 position,
            float loudness,
            int sourceInstanceId = 0)
        {
            Report(new NoiseEvent(
                position,
                loudness,
                Time.timeAsDouble,
                sourceInstanceId));
        }

        public void Report(NoiseEvent noise)
        {
            EnsureBuffer();
            _buffer[_nextWriteIndex] = noise;
            _nextWriteIndex = (_nextWriteIndex + 1) % _buffer.Length;
            _bufferedCount = Mathf.Min(_bufferedCount + 1, _buffer.Length);
            NoiseReported?.Invoke(noise);
        }

        public bool TryGetStrongestAudible(
            Vector3 listenerPosition,
            float hearingSensitivity,
            double observedAt,
            out NoiseEvent noise)
        {
            EnsureBuffer();
            float strongestScore = 0f;
            bool found = false;
            NoiseEvent strongest = default;

            // Walk newest to oldest so equal-strength signals prefer the latest event.
            for (int i = 0; i < _bufferedCount; i++)
            {
                int index = _nextWriteIndex - 1 - i;
                if (index < 0)
                {
                    index += _buffer.Length;
                }

                NoiseEvent candidate = _buffer[index];
                if (!AuditorPerceptionMath.IsNoiseAudible(
                    candidate,
                    listenerPosition,
                    hearingSensitivity,
                    observedAt,
                    _maximumEventAge))
                {
                    continue;
                }

                float score = AuditorPerceptionMath.CalculateAudibilityScore(
                    candidate,
                    listenerPosition,
                    hearingSensitivity);
                if (found && score <= strongestScore)
                {
                    continue;
                }

                found = true;
                strongestScore = score;
                strongest = candidate;
            }

            noise = strongest;
            return found;
        }

        public void Clear()
        {
            if (_buffer.Length > 0)
            {
                Array.Clear(_buffer, 0, _buffer.Length);
            }

            _nextWriteIndex = 0;
            _bufferedCount = 0;
        }

        private void EnsureBuffer()
        {
            if (_buffer.Length != _capacity)
            {
                RebuildBuffer();
            }
        }

        private void RebuildBuffer()
        {
            _buffer = new NoiseEvent[_capacity];
            _nextWriteIndex = 0;
            _bufferedCount = 0;
        }

        private static float SanitizeNonNegative(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? fallback
                : Mathf.Max(0f, value);
        }
    }
}
