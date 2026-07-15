using UnityEngine;

namespace AfterClosing.AI
{
    [DisallowMultipleComponent]
    public sealed class AuditorPerception : MonoBehaviour
    {
        [SerializeField] private AIArchetypeDefinition _archetype;
        [SerializeField] private Transform _eye;
        [SerializeField] private NoiseEventSystem _noiseEventSystem;
        [SerializeField] private LayerMask _occlusionLayers = ~0;
        [SerializeField] private QueryTriggerInteraction _triggerInteraction =
            QueryTriggerInteraction.Ignore;

        private bool _isSubscribed;
        private bool _hasRememberedNoise;
        private NoiseEvent _rememberedNoise;

        public AIArchetypeDefinition Archetype => _archetype;

        public Transform Eye => _eye != null ? _eye : transform;

        public bool HasRememberedNoise => _hasRememberedNoise;

        private void OnEnable()
        {
            SubscribeToNoiseEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromNoiseEvents();
        }

        public void Configure(
            AIArchetypeDefinition archetype,
            Transform eye,
            NoiseEventSystem noiseEventSystem,
            LayerMask occlusionLayers,
            QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore)
        {
            UnsubscribeFromNoiseEvents();
            _archetype = archetype;
            _eye = eye;
            _noiseEventSystem = noiseEventSystem;
            _occlusionLayers = occlusionLayers;
            _triggerInteraction = triggerInteraction;
            SubscribeToNoiseEvents();
        }

        public bool CanSeePoint(Vector3 targetPosition)
        {
            if (_archetype == null)
            {
                return false;
            }

            Transform eye = Eye;
            if (!AuditorPerceptionMath.IsWithinVisionCone(
                eye.position,
                eye.forward,
                targetPosition,
                _archetype.VisionDistance,
                _archetype.VisionAngle))
            {
                return false;
            }

            return !Physics.Linecast(
                eye.position,
                targetPosition,
                _occlusionLayers,
                _triggerInteraction);
        }

        public bool AcceptNoise(NoiseEvent noise)
        {
            if (_archetype == null)
            {
                return false;
            }

            double observedAt = Time.timeAsDouble;
            if (!AuditorPerceptionMath.IsNoiseAudible(
                noise,
                transform.position,
                _archetype.HearingSensitivity,
                observedAt,
                _archetype.NoiseMemoryDuration))
            {
                return false;
            }

            if (_hasRememberedNoise &&
                IsNoiseRemembered(_rememberedNoise, observedAt) &&
                AuditorPerceptionMath.CalculateAudibilityScore(
                    noise,
                    transform.position,
                    _archetype.HearingSensitivity) <
                AuditorPerceptionMath.CalculateAudibilityScore(
                    _rememberedNoise,
                    transform.position,
                    _archetype.HearingSensitivity))
            {
                return false;
            }

            _rememberedNoise = noise;
            _hasRememberedNoise = true;
            return true;
        }

        public bool TryPeekRememberedNoise(double observedAt, out NoiseEvent noise)
        {
            if (!_hasRememberedNoise || !IsNoiseRemembered(_rememberedNoise, observedAt))
            {
                _hasRememberedNoise = false;
                _rememberedNoise = default;
                noise = default;
                return false;
            }

            noise = _rememberedNoise;
            return true;
        }

        public bool TryConsumeRememberedNoise(double observedAt, out NoiseEvent noise)
        {
            if (!TryPeekRememberedNoise(observedAt, out noise))
            {
                return false;
            }

            ClearRememberedNoise();
            return true;
        }

        public void ClearRememberedNoise()
        {
            _hasRememberedNoise = false;
            _rememberedNoise = default;
        }

        private bool IsNoiseRemembered(NoiseEvent noise, double observedAt)
        {
            return _archetype != null &&
                !double.IsNaN(observedAt) &&
                !double.IsInfinity(observedAt) &&
                observedAt >= noise.EmittedAt &&
                observedAt - noise.EmittedAt <= _archetype.NoiseMemoryDuration;
        }

        private void SubscribeToNoiseEvents()
        {
            if (_isSubscribed || !isActiveAndEnabled || _noiseEventSystem == null)
            {
                return;
            }

            _noiseEventSystem.NoiseReported += HandleNoiseReported;
            _isSubscribed = true;
        }

        private void UnsubscribeFromNoiseEvents()
        {
            if (!_isSubscribed || _noiseEventSystem == null)
            {
                _isSubscribed = false;
                return;
            }

            _noiseEventSystem.NoiseReported -= HandleNoiseReported;
            _isSubscribed = false;
        }

        private void HandleNoiseReported(NoiseEvent noise)
        {
            AcceptNoise(noise);
        }
    }
}
