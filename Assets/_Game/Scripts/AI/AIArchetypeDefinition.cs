using AfterClosing.Core.Identification;
using UnityEngine;

namespace AfterClosing.AI
{
    [CreateAssetMenu(
        fileName = "AIArchetypeDefinition",
        menuName = "After Closing/AI/AI Archetype Definition")]
    public sealed class AIArchetypeDefinition : ScriptableObject, IIdentifiedAsset
    {
        private const float DefaultPatrolSpeed = 2.25f;
        private const float DefaultApproachSpeed = 3.5f;
        private const float DefaultTransportSpeed = 1.75f;
        private const float DefaultVisionDistance = 12f;
        private const float DefaultVisionAngle = 100f;
        private const float DefaultHearingSensitivity = 1f;
        private const float DefaultPerceptionInterval = 0.1f;
        private const float DefaultScanDuration = 1.25f;
        private const float DefaultCaptureDistance = 1.25f;
        private const float DefaultCaptureDuration = 0.8f;
        private const float DefaultInvestigateDuration = 4f;
        private const float DefaultInspectMismatchDuration = 3f;
        private const float DefaultSearchDuration = 6f;
        private const float DefaultReturnTimeout = 8f;
        private const float DefaultNoiseMemoryDuration = 5f;

        [SerializeField] private string _id = "auditor_basic";
        [Header("Movement")]
        [SerializeField, Min(0f)] private float _patrolSpeed = DefaultPatrolSpeed;
        [SerializeField, Min(0f)] private float _approachSpeed = DefaultApproachSpeed;
        [SerializeField, Min(0f)] private float _transportSpeed = DefaultTransportSpeed;

        [Header("Perception")]
        [SerializeField, Min(0f)] private float _visionDistance = DefaultVisionDistance;
        [SerializeField, Range(0f, 360f)] private float _visionAngle = DefaultVisionAngle;
        [SerializeField, Min(0f)] private float _hearingSensitivity = DefaultHearingSensitivity;
        [SerializeField, Min(0.02f)] private float _perceptionInterval =
            DefaultPerceptionInterval;
        [SerializeField, Min(0f)] private float _noiseMemoryDuration =
            DefaultNoiseMemoryDuration;

        [Header("Scanning and Capture")]
        [SerializeField, Min(0f)] private float _scanDuration = DefaultScanDuration;
        [SerializeField, Min(0f)] private float _captureDistance = DefaultCaptureDistance;
        [SerializeField, Min(0f)] private float _captureDuration = DefaultCaptureDuration;

        [Header("State Durations")]
        [SerializeField, Min(0f)] private float _investigateDuration =
            DefaultInvestigateDuration;
        [SerializeField, Min(0f)] private float _inspectMismatchDuration =
            DefaultInspectMismatchDuration;
        [SerializeField, Min(0f)] private float _searchDuration = DefaultSearchDuration;
        [SerializeField, Min(0f)] private float _returnToRouteTimeout = DefaultReturnTimeout;

        public string Id => _id;
        public float PatrolSpeed => _patrolSpeed;
        public float ApproachSpeed => _approachSpeed;
        public float TransportSpeed => _transportSpeed;
        public float VisionDistance => _visionDistance;
        public float VisionAngle => _visionAngle;
        public float HearingSensitivity => _hearingSensitivity;
        public float PerceptionInterval => _perceptionInterval;
        public float NoiseMemoryDuration => _noiseMemoryDuration;
        public float ScanDuration => _scanDuration;
        public float CaptureDistance => _captureDistance;
        public float CaptureDuration => _captureDuration;
        public float InvestigateDuration => _investigateDuration;
        public float InspectMismatchDuration => _inspectMismatchDuration;
        public float SearchDuration => _searchDuration;
        public float ReturnToRouteTimeout => _returnToRouteTimeout;

        public void Configure(
            string id,
            float patrolSpeed,
            float approachSpeed,
            float transportSpeed,
            float visionDistance,
            float visionAngle,
            float hearingSensitivity,
            float perceptionInterval,
            float noiseMemoryDuration,
            float scanDuration,
            float captureDistance,
            float captureDuration,
            float investigateDuration,
            float inspectMismatchDuration,
            float searchDuration,
            float returnToRouteTimeout)
        {
            _id = NormalizeId(id);
            _patrolSpeed = SanitizeNonNegative(patrolSpeed, DefaultPatrolSpeed);
            _approachSpeed = SanitizeNonNegative(approachSpeed, DefaultApproachSpeed);
            _transportSpeed = SanitizeNonNegative(transportSpeed, DefaultTransportSpeed);
            _visionDistance = SanitizeNonNegative(visionDistance, DefaultVisionDistance);
            _visionAngle = Mathf.Clamp(SanitizeNonNegative(
                visionAngle,
                DefaultVisionAngle), 0f, 360f);
            _hearingSensitivity = SanitizeNonNegative(
                hearingSensitivity,
                DefaultHearingSensitivity);
            _perceptionInterval = Mathf.Max(0.02f, SanitizeNonNegative(
                perceptionInterval,
                DefaultPerceptionInterval));
            _noiseMemoryDuration = SanitizeNonNegative(
                noiseMemoryDuration,
                DefaultNoiseMemoryDuration);
            _scanDuration = SanitizeNonNegative(scanDuration, DefaultScanDuration);
            _captureDistance = SanitizeNonNegative(captureDistance, DefaultCaptureDistance);
            _captureDuration = SanitizeNonNegative(captureDuration, DefaultCaptureDuration);
            _investigateDuration = SanitizeNonNegative(
                investigateDuration,
                DefaultInvestigateDuration);
            _inspectMismatchDuration = SanitizeNonNegative(
                inspectMismatchDuration,
                DefaultInspectMismatchDuration);
            _searchDuration = SanitizeNonNegative(searchDuration, DefaultSearchDuration);
            _returnToRouteTimeout = SanitizeNonNegative(
                returnToRouteTimeout,
                DefaultReturnTimeout);
        }

        private void OnValidate()
        {
            Configure(
                _id,
                _patrolSpeed,
                _approachSpeed,
                _transportSpeed,
                _visionDistance,
                _visionAngle,
                _hearingSensitivity,
                _perceptionInterval,
                _noiseMemoryDuration,
                _scanDuration,
                _captureDistance,
                _captureDuration,
                _investigateDuration,
                _inspectMismatchDuration,
                _searchDuration,
                _returnToRouteTimeout);
        }

        private static string NormalizeId(string value)
        {
            string normalized = (value ?? string.Empty).Trim();
            return normalized.Length > 0 ? normalized : "auditor_basic";
        }

        private static float SanitizeNonNegative(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? fallback
                : Mathf.Max(0f, value);
        }
    }
}
