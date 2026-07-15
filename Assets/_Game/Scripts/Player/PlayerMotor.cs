using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        private const int MantleBufferSize = 12;

        [SerializeField] private CharacterController _characterController;
        [SerializeField] private Transform _visualRoot;
        [SerializeField] private PlayerMotorSettings _settings = new PlayerMotorSettings();
        [SerializeField] private LayerMask _environmentMask = ~0;
        [SerializeField] private LayerMask _mantleMask = ~0;

        private readonly Collider[] _mantleBuffer = new Collider[MantleBufferSize];
        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private bool _isCrouching;
        private bool _isMovementLocked;
        private bool _isSimulationSuspended;
        private bool _isMantling;
        private float _mantleElapsed;
        private Vector3 _mantleStart;
        private Vector3 _mantleDestination;
        private Vector3 _standingCenter;
        private Vector3 _standingVisualScale;
        private float _externalSpeedMultiplier = 1f;

        public Vector3 PlanarVelocity => _planarVelocity;
        public float VerticalVelocity => _verticalVelocity;
        public bool IsCrouching => _isCrouching;
        public bool IsMovementLocked => _isMovementLocked;
        public bool IsSimulationSuspended => _isSimulationSuspended;
        public bool IsMantling => _isMantling;
        public bool IsGrounded => _characterController != null && _characterController.isGrounded;
        public PlayerMotorSettings Settings => _settings;
        public float ExternalSpeedMultiplier => _externalSpeedMultiplier;

        private void Reset()
        {
            _characterController = GetComponent<CharacterController>();
            ApplyControllerDefaults();
        }

        private void Awake()
        {
            if (_characterController == null)
            {
                _characterController = GetComponent<CharacterController>();
            }

            ValidateSettings();
            CaptureStandingShape();
        }

        private void OnValidate()
        {
            if (_characterController == null)
            {
                _characterController = GetComponent<CharacterController>();
            }

            ValidateSettings();
        }

        public void Configure(
            CharacterController characterController,
            Transform visualRoot,
            LayerMask environmentMask,
            LayerMask mantleMask)
        {
            _characterController = characterController;
            _visualRoot = visualRoot;
            _environmentMask = environmentMask;
            _mantleMask = mantleMask;
            ValidateSettings();
            ApplyControllerDefaults();
            CaptureStandingShape();
        }

        public void Tick(
            Vector2 moveInput,
            bool sprintHeld,
            bool crouchPressed,
            bool jumpPressed,
            Transform movementReference,
            float deltaTime)
        {
            if (_characterController == null || deltaTime < 0f)
            {
                return;
            }

            if (_isSimulationSuspended)
            {
                _planarVelocity = Vector3.zero;
                _verticalVelocity = 0f;
                return;
            }

            if (_isMantling)
            {
                TickMantle(deltaTime);
                return;
            }

            if (crouchPressed && !_isMovementLocked)
            {
                TrySetCrouching(!_isCrouching);
            }

            if (_isMovementLocked)
            {
                _planarVelocity = Vector3.zero;
                _verticalVelocity = PlayerMovementMath.IntegrateVerticalVelocity(
                    _verticalVelocity,
                    _characterController.isGrounded,
                    false,
                    deltaTime,
                    _settings);
                _characterController.Move(Vector3.up * (_verticalVelocity * deltaTime));
                return;
            }

            if (jumpPressed && TryBeginMantle())
            {
                return;
            }

            Vector3 cameraForward = movementReference == null
                ? transform.forward
                : movementReference.forward;
            Vector3 cameraRight = movementReference == null
                ? transform.right
                : movementReference.right;
            Vector3 desiredDirection = PlayerMovementMath.CalculateCameraRelativeDirection(
                moveInput,
                cameraForward,
                cameraRight,
                Vector3.up);
            float targetSpeed = PlayerMovementMath.CalculateTargetSpeed(
                moveInput.magnitude,
                sprintHeld,
                _isCrouching,
                _settings) * _externalSpeedMultiplier;
            Vector3 desiredVelocity = desiredDirection * targetSpeed;
            _planarVelocity = PlayerMovementMath.MovePlanarVelocity(
                _planarVelocity,
                desiredVelocity,
                _characterController.isGrounded,
                desiredDirection.sqrMagnitude > 0.0001f,
                deltaTime,
                _settings);

            _verticalVelocity = PlayerMovementMath.IntegrateVerticalVelocity(
                _verticalVelocity,
                _characterController.isGrounded,
                jumpPressed,
                deltaTime,
                _settings);

            if (desiredDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(desiredDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    _settings.RotationSpeed * deltaTime);
            }

            _characterController.Move(
                (_planarVelocity + Vector3.up * _verticalVelocity) * deltaTime);
        }

        public void SetMovementLocked(bool isLocked)
        {
            _isMovementLocked = isLocked;
            if (!isLocked)
            {
                return;
            }

            _planarVelocity = Vector3.zero;
            if (_isMantling)
            {
                FinishMantle(false);
            }
        }

        public void SetSimulationSuspended(bool isSuspended)
        {
            if (_isSimulationSuspended == isSuspended)
            {
                return;
            }

            if (isSuspended && _isMantling)
            {
                FinishMantle(false);
            }

            _isSimulationSuspended = isSuspended;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            if (_characterController != null)
            {
                _characterController.enabled = !isSuspended;
            }
        }

        public void SetExternalSpeedMultiplier(float multiplier)
        {
            _externalSpeedMultiplier = Mathf.Clamp(multiplier, 0.1f, 1f);
        }

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            bool shouldEnableAfterTeleport = _characterController != null
                && (_characterController.enabled || _isMantling);
            if (_characterController != null && _characterController.enabled)
            {
                _characterController.enabled = false;
            }

            transform.SetPositionAndRotation(position, rotation);
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _isMantling = false;

            if (shouldEnableAfterTeleport)
            {
                _characterController.enabled = true;
            }
        }

        public bool TrySetCrouching(bool crouching)
        {
            if (_characterController == null || crouching == _isCrouching)
            {
                return crouching == _isCrouching;
            }

            if (!crouching && !CanOccupyHeight(_settings.StandingHeight))
            {
                return false;
            }

            _isCrouching = crouching;
            float targetHeight = crouching
                ? _settings.CrouchingHeight
                : _settings.StandingHeight;
            _characterController.height = targetHeight;
            Vector3 center = _standingCenter;
            center.y -= (_settings.StandingHeight - targetHeight) * 0.5f;
            _characterController.center = center;

            if (_visualRoot != null)
            {
                Vector3 scale = _standingVisualScale;
                scale.y *= targetHeight / _settings.StandingHeight;
                _visualRoot.localScale = scale;
            }

            return true;
        }

        private void ApplyControllerDefaults()
        {
            if (_characterController == null)
            {
                return;
            }

            _characterController.height = _settings.StandingHeight;
            _characterController.radius = Mathf.Min(0.3f, _settings.StandingHeight * 0.45f);
            _characterController.center = new Vector3(0f, _settings.StandingHeight * 0.5f, 0f);
            _characterController.slopeLimit = 45f;
            _characterController.stepOffset = Mathf.Min(0.3f, _settings.StandingHeight * 0.25f);
            _characterController.skinWidth = 0.03f;
            _characterController.minMoveDistance = 0f;
        }

        private void CaptureStandingShape()
        {
            if (_characterController != null)
            {
                _standingCenter = _characterController.center;
            }

            if (_visualRoot != null)
            {
                _standingVisualScale = _visualRoot.localScale;
            }
        }

        private void ValidateSettings()
        {
            if (_settings == null)
            {
                _settings = new PlayerMotorSettings();
            }

            _settings.Sanitize();
        }

        private bool CanOccupyHeight(float height)
        {
            float radius = Mathf.Min(_characterController.radius, height * 0.49f);
            Vector3 feet = transform.position;
            Vector3 bottom = feet + Vector3.up * (radius + _characterController.skinWidth);
            Vector3 top = feet + Vector3.up * (height - radius);
            return !Physics.CheckCapsule(
                bottom,
                top,
                radius,
                _environmentMask,
                QueryTriggerInteraction.Ignore);
        }

        private bool TryBeginMantle()
        {
            int count = Physics.OverlapSphereNonAlloc(
                transform.position + Vector3.up * (_settings.StandingHeight * 0.5f),
                _settings.MantleSearchRadius,
                _mantleBuffer,
                _mantleMask,
                QueryTriggerInteraction.Collide);

            MantleAnchor bestAnchor = null;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Collider candidateCollider = _mantleBuffer[i];
                MantleAnchor anchor = candidateCollider == null
                    ? null
                    : candidateCollider.GetComponentInParent<MantleAnchor>();
                if (anchor == null || !anchor.IsFacingAnchor(transform))
                {
                    continue;
                }

                float distance = (anchor.transform.position - transform.position).sqrMagnitude;
                if (distance < bestDistance && CanOccupyPosition(anchor.Destination))
                {
                    bestAnchor = anchor;
                    bestDistance = distance;
                }
            }

            if (bestAnchor == null)
            {
                return false;
            }

            _isMantling = true;
            _mantleElapsed = 0f;
            _mantleStart = transform.position;
            _mantleDestination = bestAnchor.Destination;
            _planarVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _characterController.enabled = false;
            return true;
        }

        private bool CanOccupyPosition(Vector3 feetPosition)
        {
            float height = _isCrouching
                ? _settings.CrouchingHeight
                : _settings.StandingHeight;
            float radius = Mathf.Min(_characterController.radius, height * 0.49f);
            Vector3 bottom = feetPosition + Vector3.up * (radius + _characterController.skinWidth);
            Vector3 top = feetPosition + Vector3.up * (height - radius);
            return !Physics.CheckCapsule(
                bottom,
                top,
                radius,
                _environmentMask,
                QueryTriggerInteraction.Ignore);
        }

        private void TickMantle(float deltaTime)
        {
            _mantleElapsed += Mathf.Max(0f, deltaTime);
            float normalized = Mathf.Clamp01(_mantleElapsed / _settings.MantleDuration);
            float eased = normalized * normalized * (3f - 2f * normalized);
            Vector3 position = Vector3.Lerp(_mantleStart, _mantleDestination, eased);
            position.y += Mathf.Sin(normalized * Mathf.PI) * _settings.MantleArcHeight;
            transform.position = position;

            if (normalized >= 1f)
            {
                FinishMantle(true);
            }
        }

        private void FinishMantle(bool reachedDestination)
        {
            if (reachedDestination)
            {
                transform.position = _mantleDestination;
            }

            _isMantling = false;
            _mantleElapsed = 0f;
            _verticalVelocity = _settings.GroundingVelocity;
            if (_characterController != null)
            {
                _characterController.enabled = true;
            }
        }
    }
}
