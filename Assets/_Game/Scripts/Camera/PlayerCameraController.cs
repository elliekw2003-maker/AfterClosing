using AfterClosing.Gameplay.Input;
using UnityEngine;

namespace AfterClosing.Gameplay.Cameras
{
    [DisallowMultipleComponent]
    public sealed class PlayerCameraController : MonoBehaviour
    {
        [SerializeField] private Transform _followRoot;
        [SerializeField] private Transform _cameraTarget;
        [SerializeField] private Transform _movementReference;
        [SerializeField, Min(0f)] private float _targetHeight = 1.3f;
        [SerializeField, Min(0f)] private float _mouseSensitivity = 0.08f;
        [SerializeField, Min(0f)] private float _stickDegreesPerSecond = 160f;
        [SerializeField] private float _minimumPitch = -55f;
        [SerializeField] private float _maximumPitch = 70f;
        [SerializeField] private bool _lockCursor = true;

        private float _yaw;
        private float _pitch = 12f;

        public Transform MovementReference => _movementReference == null
            ? _cameraTarget
            : _movementReference;

        private void Awake()
        {
            if (_cameraTarget != null)
            {
                Vector3 angles = _cameraTarget.rotation.eulerAngles;
                _yaw = angles.y;
                _pitch = NormalizeAngle(angles.x);
            }
        }

        private void OnEnable()
        {
            if (Application.isPlaying && _lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void OnDisable()
        {
            if (Application.isPlaying && _lockCursor)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnValidate()
        {
            _targetHeight = Mathf.Max(0f, _targetHeight);
            _mouseSensitivity = Mathf.Max(0f, _mouseSensitivity);
            _stickDegreesPerSecond = Mathf.Max(0f, _stickDegreesPerSecond);
            if (_minimumPitch > _maximumPitch)
            {
                float swap = _minimumPitch;
                _minimumPitch = _maximumPitch;
                _maximumPitch = swap;
            }
        }

        private void LateUpdate()
        {
            ApplyTargetPose();
        }

        public void Configure(
            Transform followRoot,
            Transform cameraTarget,
            Transform movementReference,
            bool lockCursor = true)
        {
            _followRoot = followRoot;
            _cameraTarget = cameraTarget;
            _movementReference = movementReference;
            _lockCursor = lockCursor;
            if (_cameraTarget != null)
            {
                _yaw = _cameraTarget.rotation.eulerAngles.y;
            }

            ApplyTargetPose();
        }

        public void AddLookInput(
            Vector2 rawInput,
            LookInputDeviceKind deviceKind,
            float deltaTime)
        {
            Vector2 delta = CameraOrbitMath.CalculateLookDelta(
                rawInput,
                deviceKind == LookInputDeviceKind.PointerDelta,
                _mouseSensitivity,
                _stickDegreesPerSecond,
                deltaTime);
            _yaw += delta.x;
            _pitch = CameraOrbitMath.ClampPitch(
                _pitch + delta.y,
                _minimumPitch,
                _maximumPitch);
        }

        public void SetAngles(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = CameraOrbitMath.ClampPitch(pitch, _minimumPitch, _maximumPitch);
            ApplyTargetPose();
        }

        private void ApplyTargetPose()
        {
            if (_followRoot == null || _cameraTarget == null)
            {
                return;
            }

            _cameraTarget.position = _followRoot.position + Vector3.up * _targetHeight;
            _cameraTarget.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private static float NormalizeAngle(float angle)
        {
            return angle > 180f ? angle - 360f : angle;
        }
    }
}
