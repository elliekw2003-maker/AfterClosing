using System;
using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [Serializable]
    public sealed class PlayerMotorSettings
    {
        [SerializeField, Min(0f)] private float _walkSpeed = 4f;
        [SerializeField, Min(0f)] private float _sprintSpeed = 6.5f;
        [SerializeField, Min(0f)] private float _crouchSpeed = 2.2f;
        [SerializeField, Min(0f)] private float _groundAcceleration = 24f;
        [SerializeField, Min(0f)] private float _groundDeceleration = 30f;
        [SerializeField, Range(0f, 1f)] private float _airControl = 0.35f;
        [SerializeField, Min(0f)] private float _rotationSpeed = 720f;
        [SerializeField, Min(0f)] private float _jumpHeight = 1.15f;
        [SerializeField] private float _gravity = -25f;
        [SerializeField, Min(0.01f)] private float _maximumFallSpeed = 35f;
        [SerializeField] private float _groundingVelocity = -2f;
        [SerializeField, Min(0.1f)] private float _standingHeight = 1.6f;
        [SerializeField, Min(0.1f)] private float _crouchingHeight = 1f;
        [SerializeField, Min(0.05f)] private float _mantleSearchRadius = 1.1f;
        [SerializeField, Min(0.05f)] private float _mantleDuration = 0.35f;
        [SerializeField, Min(0f)] private float _mantleArcHeight = 0.25f;

        public float WalkSpeed => _walkSpeed;
        public float SprintSpeed => _sprintSpeed;
        public float CrouchSpeed => _crouchSpeed;
        public float GroundAcceleration => _groundAcceleration;
        public float GroundDeceleration => _groundDeceleration;
        public float AirControl => _airControl;
        public float RotationSpeed => _rotationSpeed;
        public float JumpHeight => _jumpHeight;
        public float Gravity => _gravity;
        public float MaximumFallSpeed => _maximumFallSpeed;
        public float GroundingVelocity => _groundingVelocity;
        public float StandingHeight => _standingHeight;
        public float CrouchingHeight => _crouchingHeight;
        public float MantleSearchRadius => _mantleSearchRadius;
        public float MantleDuration => _mantleDuration;
        public float MantleArcHeight => _mantleArcHeight;

        public void Sanitize()
        {
            _walkSpeed = Mathf.Max(0f, _walkSpeed);
            _sprintSpeed = Mathf.Max(_walkSpeed, _sprintSpeed);
            _crouchSpeed = Mathf.Clamp(_crouchSpeed, 0f, _walkSpeed);
            _groundAcceleration = Mathf.Max(0f, _groundAcceleration);
            _groundDeceleration = Mathf.Max(0f, _groundDeceleration);
            _airControl = Mathf.Clamp01(_airControl);
            _rotationSpeed = Mathf.Max(0f, _rotationSpeed);
            _jumpHeight = Mathf.Max(0f, _jumpHeight);
            _gravity = Mathf.Min(-0.01f, _gravity);
            _maximumFallSpeed = Mathf.Max(0.01f, _maximumFallSpeed);
            _groundingVelocity = Mathf.Min(-0.01f, _groundingVelocity);
            _standingHeight = Mathf.Max(0.2f, _standingHeight);
            _crouchingHeight = Mathf.Clamp(_crouchingHeight, 0.2f, _standingHeight);
            _mantleSearchRadius = Mathf.Max(0.05f, _mantleSearchRadius);
            _mantleDuration = Mathf.Max(0.05f, _mantleDuration);
            _mantleArcHeight = Mathf.Max(0f, _mantleArcHeight);
        }
    }
}
