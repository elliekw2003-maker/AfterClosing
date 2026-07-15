using System;
using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.AI
{
    [DisallowMultipleComponent]
    public sealed class PlayerNoiseEmitter : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private NoiseEventSystem _noiseEventSystem;
        [Header("Movement")]
        [SerializeField, Min(0f)] private float _minimumMovementSpeed = 1.25f;
        [SerializeField, Min(0.05f)] private float _movementInterval = 0.4f;
        [SerializeField, Min(0f)] private float _movementBaseLoudness = 2.5f;
        [SerializeField, Min(0f)] private float _movementSpeedLoudness = 0.35f;
        [Header("Landing")]
        [SerializeField, Min(0f)] private float _minimumLandingSpeed = 2f;
        [SerializeField, Min(0f)] private float _landingBaseLoudness = 3.5f;
        [SerializeField, Min(0f)] private float _landingSpeedLoudness = 0.45f;
        [Header("Interaction")]
        [SerializeField, Min(0f)] private float _interactionLoudness = 5f;

        private PlayerInteractor _subscribedInteractor;
        private float _movementCooldown;
        private float _highestDownwardSpeed;
        private bool _hasGroundSample;
        private bool _wasGrounded;
        private int _sourceInstanceId;

        public NoiseEventSystem NoiseEventSystem => _noiseEventSystem;

        private void Reset()
        {
            _motor = GetComponent<PlayerMotor>();
            _interactor = GetComponent<PlayerInteractor>();
        }

        private void Awake()
        {
            CacheLocalReferences();
            _sourceInstanceId = gameObject.GetInstanceID();
        }

        private void OnEnable()
        {
            CacheLocalReferences();
            if (_sourceInstanceId == 0)
            {
                _sourceInstanceId = gameObject.GetInstanceID();
            }

            SubscribeToInteraction();
            ResetMotionSamples();
        }

        private void OnDisable()
        {
            UnsubscribeFromInteraction();
            ResetMotionSamples();
        }

        private void OnValidate()
        {
            _minimumMovementSpeed = SanitizeNonNegative(_minimumMovementSpeed);
            _movementInterval = Mathf.Max(0.05f, SanitizeNonNegative(_movementInterval));
            _movementBaseLoudness = SanitizeNonNegative(_movementBaseLoudness);
            _movementSpeedLoudness = SanitizeNonNegative(_movementSpeedLoudness);
            _minimumLandingSpeed = SanitizeNonNegative(_minimumLandingSpeed);
            _landingBaseLoudness = SanitizeNonNegative(_landingBaseLoudness);
            _landingSpeedLoudness = SanitizeNonNegative(_landingSpeedLoudness);
            _interactionLoudness = SanitizeNonNegative(_interactionLoudness);
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        public void Configure(
            PlayerMotor motor,
            PlayerInteractor interactor,
            NoiseEventSystem noiseEventSystem)
        {
            UnsubscribeFromInteraction();
            _motor = motor;
            _interactor = interactor;
            _noiseEventSystem = noiseEventSystem;
            SubscribeToInteraction();
            ResetMotionSamples();
        }

        public void Tick(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(deltaTime),
                    deltaTime,
                    "Delta time must be finite and non-negative.");
            }

            if (_motor == null || _noiseEventSystem == null)
            {
                return;
            }

            _movementCooldown = Mathf.Max(0f, _movementCooldown - deltaTime);
            if (_motor.IsSimulationSuspended)
            {
                ResetMotionSamples();
                return;
            }

            bool isGrounded = _motor.IsGrounded;
            if (!_hasGroundSample)
            {
                _hasGroundSample = true;
                _wasGrounded = isGrounded;
            }

            if (!isGrounded)
            {
                _highestDownwardSpeed = Mathf.Max(
                    _highestDownwardSpeed,
                    Mathf.Max(0f, -_motor.VerticalVelocity));
            }
            else if (!_wasGrounded)
            {
                EmitLandingNoise(_highestDownwardSpeed);
                _highestDownwardSpeed = 0f;
            }

            float speed = _motor.PlanarVelocity.magnitude;
            if (isGrounded && speed >= _minimumMovementSpeed && _movementCooldown <= 0f)
            {
                ReportNoise(_movementBaseLoudness + speed * _movementSpeedLoudness);
                _movementCooldown = _movementInterval;
            }

            _wasGrounded = isGrounded;
        }

        public void ReportNoise(float loudness)
        {
            if (_noiseEventSystem == null)
            {
                return;
            }

            float sanitizedLoudness = SanitizeNonNegative(loudness);
            if (sanitizedLoudness <= 0f)
            {
                return;
            }

            _noiseEventSystem.Report(transform.position, sanitizedLoudness, _sourceInstanceId);
        }

        private void EmitLandingNoise(float downwardSpeed)
        {
            if (downwardSpeed < _minimumLandingSpeed)
            {
                return;
            }

            ReportNoise(_landingBaseLoudness + downwardSpeed * _landingSpeedLoudness);
        }

        private void CacheLocalReferences()
        {
            if (_motor == null)
            {
                _motor = GetComponent<PlayerMotor>();
            }

            if (_interactor == null)
            {
                _interactor = GetComponent<PlayerInteractor>();
            }
        }

        private void SubscribeToInteraction()
        {
            if (!isActiveAndEnabled || _interactor == null ||
                _subscribedInteractor == _interactor)
            {
                return;
            }

            UnsubscribeFromInteraction();
            _interactor.InteractionPerformed += HandleInteractionPerformed;
            _subscribedInteractor = _interactor;
        }

        private void UnsubscribeFromInteraction()
        {
            if (_subscribedInteractor == null)
            {
                return;
            }

            _subscribedInteractor.InteractionPerformed -= HandleInteractionPerformed;
            _subscribedInteractor = null;
        }

        private void HandleInteractionPerformed(InteractableBehaviour _)
        {
            ReportNoise(_interactionLoudness);
        }

        private void ResetMotionSamples()
        {
            _movementCooldown = 0f;
            _highestDownwardSpeed = 0f;
            _hasGroundSample = false;
            _wasGrounded = false;
        }

        private static float SanitizeNonNegative(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value)
                ? 0f
                : Mathf.Max(0f, value);
        }
    }
}
