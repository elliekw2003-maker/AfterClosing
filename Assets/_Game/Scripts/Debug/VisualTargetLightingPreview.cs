using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AfterClosing.Gameplay.Debugging
{
    public enum VisualTargetLightingMode
    {
        Open = 0,
        Closed = 1
    }

    [DisallowMultipleComponent]
    public sealed class VisualTargetLightingPreview : MonoBehaviour
    {
        [Header("Lighting Rigs")]
        [SerializeField] private GameObject _openLightingRig;
        [SerializeField] private GameObject _closedLightingRig;
        [SerializeField] private VisualTargetLightingMode _currentMode =
            VisualTargetLightingMode.Open;

        [Header("Open Ambient")]
        [SerializeField] private Color _openAmbientSky =
            new Color(0.34f, 0.31f, 0.25f);
        [SerializeField] private Color _openAmbientEquator =
            new Color(0.2f, 0.19f, 0.17f);
        [SerializeField] private Color _openAmbientGround =
            new Color(0.075f, 0.065f, 0.055f);
        [SerializeField, Min(0f)] private float _openAmbientIntensity = 1f;

        [Header("Closed Ambient")]
        [SerializeField] private Color _closedAmbientSky =
            new Color(0.025f, 0.08f, 0.09f);
        [SerializeField] private Color _closedAmbientEquator =
            new Color(0.015f, 0.04f, 0.05f);
        [SerializeField] private Color _closedAmbientGround =
            new Color(0.006f, 0.012f, 0.016f);
        [SerializeField, Min(0f)] private float _closedAmbientIntensity = 0.45f;

        public VisualTargetLightingMode CurrentMode => _currentMode;

        private void OnEnable()
        {
            ApplyCurrentMode();
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame ||
                keyboard.numpad1Key.wasPressedThisFrame)
            {
                ShowOpen();
            }
            else if (keyboard.digit2Key.wasPressedThisFrame ||
                     keyboard.numpad2Key.wasPressedThisFrame)
            {
                ShowClosed();
            }
#endif
        }

        private void OnValidate()
        {
            _openAmbientIntensity = Mathf.Max(0f, _openAmbientIntensity);
            _closedAmbientIntensity = Mathf.Max(0f, _closedAmbientIntensity);
        }

        public void Configure(
            GameObject openLightingRig,
            GameObject closedLightingRig,
            VisualTargetLightingMode initialMode = VisualTargetLightingMode.Open)
        {
            ValidateLightingRigs(openLightingRig, closedLightingRig);
            _openLightingRig = openLightingRig;
            _closedLightingRig = closedLightingRig;
            _currentMode = initialMode;
            ApplyCurrentMode();
        }

        public void Configure(
            GameObject openLightingRig,
            GameObject closedLightingRig,
            Color openAmbientSky,
            Color openAmbientEquator,
            Color openAmbientGround,
            float openAmbientIntensity,
            Color closedAmbientSky,
            Color closedAmbientEquator,
            Color closedAmbientGround,
            float closedAmbientIntensity,
            VisualTargetLightingMode initialMode = VisualTargetLightingMode.Open)
        {
            _openAmbientSky = openAmbientSky;
            _openAmbientEquator = openAmbientEquator;
            _openAmbientGround = openAmbientGround;
            _openAmbientIntensity = Mathf.Max(0f, openAmbientIntensity);
            _closedAmbientSky = closedAmbientSky;
            _closedAmbientEquator = closedAmbientEquator;
            _closedAmbientGround = closedAmbientGround;
            _closedAmbientIntensity = Mathf.Max(0f, closedAmbientIntensity);
            Configure(openLightingRig, closedLightingRig, initialMode);
        }

        public void ShowOpen()
        {
            SetMode(VisualTargetLightingMode.Open);
        }

        public void ShowClosed()
        {
            SetMode(VisualTargetLightingMode.Closed);
        }

        public void SetMode(VisualTargetLightingMode mode)
        {
            _currentMode = mode;
            ApplyCurrentMode();
        }

        private void ApplyCurrentMode()
        {
            bool showOpen = _currentMode == VisualTargetLightingMode.Open;
            if (_openLightingRig != null)
            {
                _openLightingRig.SetActive(showOpen);
            }

            if (_closedLightingRig != null && _closedLightingRig != _openLightingRig)
            {
                _closedLightingRig.SetActive(!showOpen);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (showOpen)
            {
                ApplyAmbient(
                    _openAmbientSky,
                    _openAmbientEquator,
                    _openAmbientGround,
                    _openAmbientIntensity);
            }
            else
            {
                ApplyAmbient(
                    _closedAmbientSky,
                    _closedAmbientEquator,
                    _closedAmbientGround,
                    _closedAmbientIntensity);
            }
        }

        private static void ApplyAmbient(
            Color sky,
            Color equator,
            Color ground,
            float intensity)
        {
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.ambientIntensity = intensity;
        }

        private static void ValidateLightingRigs(
            GameObject openLightingRig,
            GameObject closedLightingRig)
        {
            if (openLightingRig == null)
            {
                throw new ArgumentNullException(nameof(openLightingRig));
            }

            if (closedLightingRig == null)
            {
                throw new ArgumentNullException(nameof(closedLightingRig));
            }

            if (openLightingRig == closedLightingRig)
            {
                throw new ArgumentException(
                    "Open and Closed lighting rigs must be different GameObjects.",
                    nameof(closedLightingRig));
            }
        }
    }
}
