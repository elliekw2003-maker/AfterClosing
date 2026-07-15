using System;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    public sealed class StoreLightingController : MonoBehaviour
    {
        [SerializeField] private StoreScheduleEventDispatcher _dispatcher;
        [SerializeField] private Light _keyLight;
        [SerializeField] private Light[] _aisleLightsFarToNear = Array.Empty<Light>();
        [SerializeField] private Light[] _emergencyLights = Array.Empty<Light>();
        [SerializeField, Range(0f, 0.8f)] private float _aisleStaggerFraction = 0.45f;

        private StoreScheduleEventDispatcher _subscribedDispatcher;
        private float _keyBaseline;
        private float[] _aisleBaselines = Array.Empty<float>();
        private float[] _emergencyBaselines = Array.Empty<float>();
        private float _keyStart;
        private float _keyTarget;
        private float[] _aisleStarts = Array.Empty<float>();
        private float[] _aisleTargets = Array.Empty<float>();
        private float[] _emergencyStarts = Array.Empty<float>();
        private float[] _emergencyTargets = Array.Empty<float>();
        private Color _ambientSkyStart;
        private Color _ambientEquatorStart;
        private Color _ambientGroundStart;
        private Color _ambientSkyTarget;
        private Color _ambientEquatorTarget;
        private Color _ambientGroundTarget;
        private float _transitionElapsed;
        private float _transitionDuration;
        private bool _isTransitioning;

        public bool IsTransitioning => _isTransitioning;
        public float TransitionProgress => !_isTransitioning || _transitionDuration <= 0f
            ? 1f
            : Mathf.Clamp01(_transitionElapsed / _transitionDuration);

        private void Awake()
        {
            CaptureBaselines();
        }

        private void OnEnable()
        {
            Subscribe();
            if (Application.isPlaying)
            {
                StoreLightingCueDefinition cue;
                if (_dispatcher != null && _dispatcher.TryGetLatestLightingCue(out cue))
                {
                    ApplyImmediate(cue);
                }
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(
            StoreScheduleEventDispatcher dispatcher,
            Light keyLight,
            Light[] aisleLightsFarToNear,
            Light[] emergencyLights,
            float aisleStaggerFraction = 0.45f)
        {
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            Unsubscribe();
            _dispatcher = dispatcher;
            _keyLight = keyLight;
            _aisleLightsFarToNear = aisleLightsFarToNear ?? Array.Empty<Light>();
            _emergencyLights = emergencyLights ?? Array.Empty<Light>();
            _aisleStaggerFraction = Mathf.Clamp(aisleStaggerFraction, 0f, 0.8f);
            CaptureBaselines();
            Subscribe();
        }

        public void Tick(float deltaTime)
        {
            if (!_isTransitioning || deltaTime <= 0f)
            {
                return;
            }

            _transitionElapsed += deltaTime;
            float overall = _transitionDuration <= 0f
                ? 1f
                : Mathf.Clamp01(_transitionElapsed / _transitionDuration);
            float eased = Smooth(overall);

            if (_keyLight != null)
            {
                _keyLight.intensity = Mathf.Lerp(_keyStart, _keyTarget, eased);
            }

            int aisleCount = _aisleLightsFarToNear.Length;
            for (int i = 0; i < aisleCount; i++)
            {
                Light light = _aisleLightsFarToNear[i];
                if (light == null)
                {
                    continue;
                }

                float delay = aisleCount <= 1
                    ? 0f
                    : (i / (float)(aisleCount - 1)) * _aisleStaggerFraction;
                float local = Mathf.Clamp01((overall - delay) / Mathf.Max(0.01f, 1f - delay));
                light.intensity = Mathf.Lerp(_aisleStarts[i], _aisleTargets[i], Smooth(local));
            }

            for (int i = 0; i < _emergencyLights.Length; i++)
            {
                Light light = _emergencyLights[i];
                if (light != null)
                {
                    light.intensity = Mathf.Lerp(
                        _emergencyStarts[i],
                        _emergencyTargets[i],
                        eased);
                }
            }

            RenderSettings.ambientSkyColor = Color.Lerp(
                _ambientSkyStart,
                _ambientSkyTarget,
                eased);
            RenderSettings.ambientEquatorColor = Color.Lerp(
                _ambientEquatorStart,
                _ambientEquatorTarget,
                eased);
            RenderSettings.ambientGroundColor = Color.Lerp(
                _ambientGroundStart,
                _ambientGroundTarget,
                eased);

            if (overall >= 1f)
            {
                CompleteTransition();
            }
        }

        public void ApplyImmediate(StoreLightingCueDefinition cue)
        {
            if (cue == null)
            {
                return;
            }

            SetTargets(cue);
            _transitionElapsed = _transitionDuration;
            _isTransitioning = false;
            ApplyTargetsDirectly();
        }

        public void CompleteTransition()
        {
            _transitionElapsed = _transitionDuration;
            _isTransitioning = false;
            ApplyTargetsDirectly();
        }

        private void BeginTransition(StoreLightingCueDefinition cue)
        {
            if (cue == null)
            {
                return;
            }

            CaptureStarts();
            SetTargets(cue);
            _transitionElapsed = 0f;
            _isTransitioning = _transitionDuration > 0f;
            if (!_isTransitioning)
            {
                ApplyTargetsDirectly();
            }
        }

        private void CaptureBaselines()
        {
            _keyBaseline = _keyLight == null ? 0f : _keyLight.intensity;
            _aisleBaselines = CaptureIntensities(_aisleLightsFarToNear);
            _emergencyBaselines = CaptureIntensities(_emergencyLights);
            _aisleStarts = new float[_aisleLightsFarToNear.Length];
            _aisleTargets = new float[_aisleLightsFarToNear.Length];
            _emergencyStarts = new float[_emergencyLights.Length];
            _emergencyTargets = new float[_emergencyLights.Length];
        }

        private void CaptureStarts()
        {
            _keyStart = _keyLight == null ? 0f : _keyLight.intensity;
            CopyCurrentIntensities(_aisleLightsFarToNear, _aisleStarts);
            CopyCurrentIntensities(_emergencyLights, _emergencyStarts);
            _ambientSkyStart = RenderSettings.ambientSkyColor;
            _ambientEquatorStart = RenderSettings.ambientEquatorColor;
            _ambientGroundStart = RenderSettings.ambientGroundColor;
        }

        private void SetTargets(StoreLightingCueDefinition cue)
        {
            EnsureArraySizes();
            _keyTarget = _keyBaseline * cue.KeyLightMultiplier;
            for (int i = 0; i < _aisleTargets.Length; i++)
            {
                _aisleTargets[i] = _aisleBaselines[i] * cue.AisleLightMultiplier;
            }

            for (int i = 0; i < _emergencyTargets.Length; i++)
            {
                _emergencyTargets[i] = cue.EmergencyLightsActive
                    ? _emergencyBaselines[i]
                    : 0f;
            }

            _ambientSkyTarget = cue.AmbientSky;
            _ambientEquatorTarget = cue.AmbientEquator;
            _ambientGroundTarget = cue.AmbientGround;
            _transitionDuration = Mathf.Max(0f, cue.TransitionDuration);
        }

        private void ApplyTargetsDirectly()
        {
            if (_keyLight != null)
            {
                _keyLight.intensity = _keyTarget;
            }

            ApplyIntensities(_aisleLightsFarToNear, _aisleTargets);
            ApplyIntensities(_emergencyLights, _emergencyTargets);
            RenderSettings.ambientSkyColor = _ambientSkyTarget;
            RenderSettings.ambientEquatorColor = _ambientEquatorTarget;
            RenderSettings.ambientGroundColor = _ambientGroundTarget;
        }

        private void EnsureArraySizes()
        {
            if (_aisleBaselines.Length != _aisleLightsFarToNear.Length ||
                _emergencyBaselines.Length != _emergencyLights.Length)
            {
                CaptureBaselines();
            }
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _dispatcher == null ||
                _subscribedDispatcher == _dispatcher)
            {
                return;
            }

            Unsubscribe();
            _dispatcher.LightingCueTriggered += BeginTransition;
            _subscribedDispatcher = _dispatcher;
        }

        private void Unsubscribe()
        {
            if (_subscribedDispatcher == null)
            {
                return;
            }

            _subscribedDispatcher.LightingCueTriggered -= BeginTransition;
            _subscribedDispatcher = null;
        }

        private static float[] CaptureIntensities(Light[] lights)
        {
            var result = new float[lights == null ? 0 : lights.Length];
            CopyCurrentIntensities(lights, result);
            return result;
        }

        private static void CopyCurrentIntensities(Light[] lights, float[] destination)
        {
            if (lights == null || destination == null)
            {
                return;
            }

            int count = Mathf.Min(lights.Length, destination.Length);
            for (int i = 0; i < count; i++)
            {
                destination[i] = lights[i] == null ? 0f : lights[i].intensity;
            }
        }

        private static void ApplyIntensities(Light[] lights, float[] intensities)
        {
            if (lights == null || intensities == null)
            {
                return;
            }

            int count = Mathf.Min(lights.Length, intensities.Length);
            for (int i = 0; i < count; i++)
            {
                if (lights[i] != null)
                {
                    lights[i].intensity = intensities[i];
                }
            }
        }

        private static float Smooth(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
