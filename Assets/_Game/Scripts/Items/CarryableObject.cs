using System;
using System.Collections.Generic;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Player;
using UnityEngine;

namespace AfterClosing.Gameplay.Items
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class CarryableObject : MonoBehaviour
    {
        [SerializeField] private WorldItem _worldItem;
        [SerializeField] private Rigidbody _body;
        [SerializeField] private CarryHandle[] _handles = Array.Empty<CarryHandle>();
        [SerializeField, Range(0.1f, 1f)] private float _singleCarrierSpeedMultiplier = 0.35f;
        [SerializeField, Range(0.1f, 1f)] private float _fullCarrierSpeedMultiplier = 0.9f;
        [SerializeField, Min(0.1f)] private float _positionSharpness = 16f;
        [SerializeField, Min(0.1f)] private float _rotationSharpness = 12f;
        [SerializeField, Min(0f)] private float _collisionClearance = 0.045f;
        [SerializeField, Range(0.5f, 15f)]
        private float _maximumRotationValidationStepDegrees = 4f;

        private CarryPoseSample[] _poseSamples = Array.Empty<CarryPoseSample>();
        private Collider[] _bodyColliders = Array.Empty<Collider>();
        private readonly RaycastHit[] _sweepHits = new RaycastHit[16];
        private Transform _attachmentAnchor;
        private Transform _parentBeforeAttachment;
        private float _additionalVisualMass;
        private readonly Collider[] _overlapHits = new Collider[32];
        private bool _freeBodyStateCaptured;
        private bool _freeUseGravity;
        private bool _freeIsKinematic;
        private RigidbodyInterpolation _freeInterpolation;
        private CollisionDetectionMode _freeCollisionDetectionMode;
        private RigidbodyConstraints _freeConstraints;

        public event Action<int> CarrierCountChanged;
        public event Action<Transform> AttachmentChanged;

        public WorldItem WorldItem => _worldItem;
        public Rigidbody Body => _body;
        public IReadOnlyList<CarryHandle> Handles => _handles;
        public int ActiveCarrierCount { get; private set; }
        public bool IsAttached => _attachmentAnchor != null;
        public Transform AttachmentAnchor => _attachmentAnchor;
        public bool CanBeginCarry => isActiveAndEnabled &&
            _worldItem != null &&
            !_worldItem.IsInstalled &&
            !IsAttached;
        public string DisplayName => _worldItem == null || _worldItem.Definition == null
            ? name
            : _worldItem.Definition.DisplayName;
        public float TotalVisualMass =>
            (_worldItem == null || _worldItem.Definition == null
                ? 0f
                : _worldItem.Definition.VisualMass) + _additionalVisualMass;

        private void Reset()
        {
            _body = GetComponent<Rigidbody>();
            _worldItem = GetComponent<WorldItem>();
            _handles = GetComponentsInChildren<CarryHandle>(true);
        }

        private void Awake()
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody>();
            }
            if (_worldItem == null)
            {
                _worldItem = GetComponent<WorldItem>();
            }
            if (_handles == null || _handles.Length == 0)
            {
                _handles = GetComponentsInChildren<CarryHandle>(true);
            }

            CacheRuntimeData();
            CaptureFreeBodyState();
        }

        private void FixedUpdate()
        {
            SimulateFixedStep(Time.fixedDeltaTime);
        }

        private void OnDisable()
        {
            ReleaseAllCarriers();
        }

        private void OnDestroy()
        {
            ReleaseAllCarriers();
        }

        private void OnValidate()
        {
            _singleCarrierSpeedMultiplier = Mathf.Clamp(
                _singleCarrierSpeedMultiplier,
                0.1f,
                1f);
            _fullCarrierSpeedMultiplier = Mathf.Clamp(
                _fullCarrierSpeedMultiplier,
                0.1f,
                1f);
            _positionSharpness = Mathf.Max(0.1f, _positionSharpness);
            _rotationSharpness = Mathf.Max(0.1f, _rotationSharpness);
            _collisionClearance = Mathf.Max(0f, _collisionClearance);
            _maximumRotationValidationStepDegrees = Mathf.Clamp(
                _maximumRotationValidationStepDegrees,
                0.5f,
                15f);
        }

        private void OnDrawGizmosSelected()
        {
            if (_handles == null)
            {
                return;
            }

            for (int i = 0; i < _handles.Length; i++)
            {
                CarryHandle handle = _handles[i];
                if (handle == null)
                {
                    continue;
                }

                Gizmos.color = handle.IsOccupied ? Color.green : Color.yellow;
                Gizmos.DrawWireSphere(handle.transform.position, 0.18f);
                if (handle.Occupant != null)
                {
                    Gizmos.DrawLine(
                        handle.transform.position,
                        handle.Occupant.CarryAnchorPosition);
                }
            }
        }

        public void Configure(
            WorldItem worldItem,
            Rigidbody body,
            CarryHandle[] handles,
            float singleCarrierSpeedMultiplier = 0.35f,
            float fullCarrierSpeedMultiplier = 0.9f)
        {
            _worldItem = worldItem;
            _body = body;
            _handles = handles ?? Array.Empty<CarryHandle>();
            _singleCarrierSpeedMultiplier = Mathf.Clamp(
                singleCarrierSpeedMultiplier,
                0.1f,
                1f);
            _fullCarrierSpeedMultiplier = Mathf.Clamp(
                fullCarrierSpeedMultiplier,
                0.1f,
                1f);
            CacheRuntimeData();
            CaptureFreeBodyState(true);
        }

        public float GetMovementMultiplierForCurrentCarriers()
        {
            if (ActiveCarrierCount <= 0)
            {
                return 1f;
            }

            int requiredCarriers = Mathf.Max(1, _handles.Length);
            float completion = Mathf.Clamp01((ActiveCarrierCount - 1f) /
                Mathf.Max(1f, requiredCarriers - 1f));
            float multiplier = Mathf.Lerp(
                _singleCarrierSpeedMultiplier,
                _fullCarrierSpeedMultiplier,
                completion);
            float massPenalty = 1f / (1f + Mathf.Max(0f, _additionalVisualMass) * 0.015f);
            return Mathf.Clamp(multiplier * massPenalty, 0.1f, 1f);
        }

        public void SetAdditionalVisualMass(float visualMass)
        {
            _additionalVisualMass = Mathf.Max(0f, visualMass);
            NotifyCarrierCountChanged();
        }

        public bool TryClaimHandle(CarryHandle handle, PlayerCarryController controller)
        {
            if (!CanBeginCarry || handle == null || controller == null ||
                handle.Owner != this || handle.Occupant != null)
            {
                return false;
            }

            handle.AssignOccupant(controller);
            ActiveCarrierCount++;
            SetCarrierCollisionIgnored(controller, true);
            if (ActiveCarrierCount == 1)
            {
                EnterCarriedBodyState();
                _worldItem.TrySetLifecycleState(ItemLifecycleState.Carried);
            }

            NotifyCarrierCountChanged();
            return true;
        }

        public bool ReleaseHandle(CarryHandle handle, PlayerCarryController controller)
        {
            if (handle == null || controller == null || handle.Owner != this ||
                handle.Occupant != controller)
            {
                return false;
            }

            handle.ClearOccupant(controller);
            SetCarrierCollisionIgnored(controller, false);
            ActiveCarrierCount = Mathf.Max(0, ActiveCarrierCount - 1);
            if (ActiveCarrierCount == 0 && !IsAttached && !_worldItem.IsInstalled)
            {
                RestoreFreeBodyState();
                _worldItem.TrySetLifecycleState(ItemLifecycleState.Loose);
            }

            NotifyCarrierCountChanged();
            return true;
        }

        public void ReleaseAllCarriers()
        {
            if (_handles == null)
            {
                return;
            }

            for (int i = _handles.Length - 1; i >= 0; i--)
            {
                CarryHandle handle = _handles[i];
                PlayerCarryController controller = handle == null ? null : handle.Occupant;
                if (controller == null)
                {
                    continue;
                }

                SetCarrierCollisionIgnored(controller, false);
                handle.ClearOccupant(controller);
                controller.NotifyReleasedByCarryable(handle);
            }

            ActiveCarrierCount = 0;
            if (!IsAttached && _worldItem != null && !_worldItem.IsInstalled)
            {
                RestoreFreeBodyState();
                _worldItem.TrySetLifecycleState(ItemLifecycleState.Loose);
            }

            CarrierCountChanged?.Invoke(0);
        }

        public bool TryAttachTo(
            Transform anchor,
            ItemLifecycleState attachedState,
            string locationId = "")
        {
            if (anchor == null || _worldItem == null || _worldItem.IsInstalled ||
                IsAttached || attachedState == ItemLifecycleState.Installed)
            {
                return false;
            }

            ReleaseAllCarriers();
            _parentBeforeAttachment = transform.parent;
            _attachmentAnchor = anchor;
            EnterAttachedBodyState();
            transform.SetParent(anchor, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _worldItem.TrySetLifecycleState(attachedState, locationId);
            AttachmentChanged?.Invoke(anchor);
            return true;
        }

        public bool TryDetachFrom(Vector3 worldPosition, Quaternion worldRotation)
        {
            if (!IsAttached || _worldItem == null || _worldItem.IsInstalled)
            {
                return false;
            }

            transform.SetParent(_parentBeforeAttachment, true);
            transform.SetPositionAndRotation(worldPosition, worldRotation);
            _attachmentAnchor = null;
            _parentBeforeAttachment = null;
            RestoreFreeBodyState();
            _worldItem.TrySetLifecycleState(ItemLifecycleState.Loose, string.Empty);
            AttachmentChanged?.Invoke(null);
            return true;
        }

        public bool TryInstallAt(Transform anchor, string locationId)
        {
            if (anchor == null || _worldItem == null || _worldItem.IsInstalled ||
                IsAttached)
            {
                return false;
            }

            ReleaseAllCarriers();
            _parentBeforeAttachment = transform.parent;
            _attachmentAnchor = anchor;
            EnterAttachedBodyState();
            transform.SetParent(anchor, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _worldItem.TrySetLifecycleState(ItemLifecycleState.Installed, locationId);
            AttachmentChanged?.Invoke(anchor);
            return true;
        }

        public bool SimulateFixedStep(float deltaTime)
        {
            if (_body == null || ActiveCarrierCount <= 0 || IsAttached || deltaTime <= 0f)
            {
                return false;
            }

            int sampleCount = 0;
            for (int i = 0; i < _handles.Length; i++)
            {
                CarryHandle handle = _handles[i];
                PlayerCarryController controller = handle == null ? null : handle.Occupant;
                if (controller == null)
                {
                    continue;
                }

                _poseSamples[sampleCount++] = new CarryPoseSample(
                    handle.LocalHandlePosition,
                    controller.CarryAnchorPosition,
                    controller.CarryAnchorRotation);
            }

            if (!CarryPoseSolver.TrySolve(
                _poseSamples,
                sampleCount,
                _body.rotation,
                out Vector3 targetPosition,
                out Quaternion targetRotation))
            {
                return false;
            }

            float positionBlend = 1f - Mathf.Exp(-_positionSharpness * deltaTime);
            float rotationBlend = 1f - Mathf.Exp(-_rotationSharpness * deltaTime);
            Vector3 desiredPosition = Vector3.Lerp(_body.position, targetPosition, positionBlend);
            Vector3 movement = desiredPosition - _body.position;
            if (movement.sqrMagnitude > 0.000001f)
            {
                float allowedDistance = FindAllowedTravelDistance(movement);
                desiredPosition = _body.position + movement.normalized * allowedDistance;
            }

            Quaternion desiredRotation = Quaternion.Slerp(
                _body.rotation,
                targetRotation,
                rotationBlend);
            Quaternion allowedRotation = FindAllowedRotation(
                desiredPosition,
                _body.rotation,
                desiredRotation);

            _body.MovePosition(desiredPosition);
            _body.MoveRotation(allowedRotation);
            return true;
        }

        private float FindAllowedTravelDistance(Vector3 movement)
        {
            float distance = movement.magnitude;
            Vector3 direction = movement / distance;
            float allowedDistance = distance;
            for (int i = 0; i < _bodyColliders.Length; i++)
            {
                Collider bodyCollider = _bodyColliders[i];
                if (bodyCollider == null || bodyCollider.isTrigger || !bodyCollider.enabled)
                {
                    continue;
                }

                int hitCount = CastColliderNonAlloc(
                    bodyCollider,
                    direction,
                    distance + _collisionClearance);
                for (int j = 0; j < hitCount; j++)
                {
                    RaycastHit hit = _sweepHits[j];
                    if (hit.collider == null || hit.collider.isTrigger ||
                        IsSweepColliderIgnored(hit.collider))
                    {
                        continue;
                    }

                    bool supportingSurface = hit.normal.y > 0.65f && movement.y >= -0.01f;
                    if (supportingSurface)
                    {
                        continue;
                    }

                    allowedDistance = Mathf.Min(
                        allowedDistance,
                        Mathf.Max(0f, hit.distance - _collisionClearance));
                }
            }

            return allowedDistance;
        }

        private Quaternion FindAllowedRotation(
            Vector3 worldPosition,
            Quaternion from,
            Quaternion to)
        {
            float angle = Quaternion.Angle(from, to);
            if (angle <= 0.01f)
            {
                return to;
            }

            int stepCount = Mathf.Max(
                1,
                Mathf.CeilToInt(angle / _maximumRotationValidationStepDegrees));
            Quaternion lastAllowed = from;
            for (int step = 1; step <= stepCount; step++)
            {
                Quaternion candidate = Quaternion.Slerp(
                    from,
                    to,
                    step / (float)stepCount);
                if (WouldOverlapAtPose(worldPosition, candidate))
                {
                    return lastAllowed;
                }

                lastAllowed = candidate;
            }

            return lastAllowed;
        }

        private bool WouldOverlapAtPose(
            Vector3 rootPosition,
            Quaternion rootRotation)
        {
            for (int i = 0; i < _bodyColliders.Length; i++)
            {
                Collider bodyCollider = _bodyColliders[i];
                if (bodyCollider == null || bodyCollider.isTrigger ||
                    !bodyCollider.enabled)
                {
                    continue;
                }

                Vector3 currentWorldCenter;
                Vector3 halfExtents;
                Quaternion relativeRotation;
                if (bodyCollider is BoxCollider boxCollider)
                {
                    currentWorldCenter = boxCollider.transform.TransformPoint(
                        boxCollider.center);
                    Vector3 scale = Absolute(boxCollider.transform.lossyScale);
                    halfExtents = Vector3.Scale(
                        boxCollider.size * 0.5f,
                        scale);
                    halfExtents.y *= 0.98f;
                    relativeRotation = Quaternion.Inverse(transform.rotation) *
                        boxCollider.transform.rotation;
                }
                else
                {
                    Bounds bounds = bodyCollider.bounds;
                    currentWorldCenter = bounds.center;
                    halfExtents = bounds.extents;
                    halfExtents.y *= 0.98f;
                    relativeRotation = Quaternion.Inverse(transform.rotation);
                }

                Vector3 localCenter = transform.InverseTransformPoint(
                    currentWorldCenter);
                Vector3 candidateCenter = rootPosition + rootRotation *
                    Vector3.Scale(localCenter, Absolute(transform.lossyScale));
                Quaternion candidateRotation = rootRotation * relativeRotation;
                int hitCount = Physics.OverlapBoxNonAlloc(
                    candidateCenter,
                    halfExtents,
                    _overlapHits,
                    candidateRotation,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                if (hitCount >= _overlapHits.Length)
                {
                    return true;
                }

                for (int hitIndex = 0; hitIndex < hitCount; hitIndex++)
                {
                    if (!IsSweepColliderIgnored(_overlapHits[hitIndex]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool IsSweepColliderIgnored(Collider candidate)
        {
            return candidate == null || candidate.isTrigger ||
                candidate.transform.IsChildOf(transform) ||
                IsCurrentCarrierCollider(candidate);
        }

        private bool IsCurrentCarrierCollider(Collider candidate)
        {
            for (int i = 0; i < _handles.Length; i++)
            {
                PlayerCarryController controller = _handles[i] == null
                    ? null
                    : _handles[i].Occupant;
                if (controller == null)
                {
                    continue;
                }

                CharacterController characterController =
                    controller.GetComponent<CharacterController>();
                if (characterController == candidate)
                {
                    return true;
                }
            }

            return false;
        }

        private static Vector3 Absolute(Vector3 value)
        {
            return new Vector3(
                Mathf.Abs(value.x),
                Mathf.Abs(value.y),
                Mathf.Abs(value.z));
        }

        private int CastColliderNonAlloc(
            Collider bodyCollider,
            Vector3 direction,
            float distance)
        {
            if (bodyCollider is BoxCollider boxCollider)
            {
                Vector3 scale = boxCollider.transform.lossyScale;
                scale = new Vector3(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z));
                Vector3 halfExtents = Vector3.Scale(
                    boxCollider.size * 0.5f,
                    scale);
                halfExtents.y *= 0.96f;
                return Physics.BoxCastNonAlloc(
                    boxCollider.transform.TransformPoint(boxCollider.center),
                    halfExtents,
                    direction,
                    _sweepHits,
                    boxCollider.transform.rotation,
                    distance,
                    ~0,
                    QueryTriggerInteraction.Ignore);
            }

            Bounds bounds = bodyCollider.bounds;
            return Physics.BoxCastNonAlloc(
                bounds.center,
                new Vector3(
                    bounds.extents.x,
                    bounds.extents.y * 0.96f,
                    bounds.extents.z),
                direction,
                _sweepHits,
                Quaternion.identity,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);
        }

        private void CacheRuntimeData()
        {
            _poseSamples = new CarryPoseSample[Mathf.Max(1, _handles.Length)];
            _bodyColliders = GetComponentsInChildren<Collider>(true);
        }

        public void RefreshCollisionGeometry()
        {
            RebindCurrentCarrierCollisions(_bodyColliders, false);
            _bodyColliders = GetComponentsInChildren<Collider>(true);
            RebindCurrentCarrierCollisions(_bodyColliders, true);
        }

        private void RebindCurrentCarrierCollisions(
            Collider[] bodyColliders,
            bool ignored)
        {
            if (_handles == null)
            {
                return;
            }

            for (int i = 0; i < _handles.Length; i++)
            {
                PlayerCarryController controller = _handles[i] == null
                    ? null
                    : _handles[i].Occupant;
                SetCarrierCollisionIgnored(controller, ignored, bodyColliders);
            }
        }

        private void CaptureFreeBodyState(bool force = false)
        {
            if (_body == null || (_freeBodyStateCaptured && !force))
            {
                return;
            }

            _freeUseGravity = _body.useGravity;
            _freeIsKinematic = _body.isKinematic;
            _freeInterpolation = _body.interpolation;
            _freeCollisionDetectionMode = _body.collisionDetectionMode;
            _freeConstraints = _body.constraints;
            _freeBodyStateCaptured = true;
        }

        private void EnterCarriedBodyState()
        {
            if (_body == null)
            {
                return;
            }

            _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            ClearDynamicMotion();
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        private void EnterAttachedBodyState()
        {
            if (_body == null)
            {
                return;
            }

            _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            ClearDynamicMotion();
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.None;
            _body.constraints = RigidbodyConstraints.FreezeAll;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        private void ClearDynamicMotion()
        {
            if (_body == null || _body.isKinematic)
            {
                return;
            }

            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
        }

        private void RestoreFreeBodyState()
        {
            if (_body == null || !_freeBodyStateCaptured)
            {
                return;
            }

            _body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _body.isKinematic = _freeIsKinematic;
            _body.useGravity = _freeUseGravity;
            _body.interpolation = _freeInterpolation;
            _body.constraints = _freeConstraints;
            _body.collisionDetectionMode = _freeCollisionDetectionMode;
        }

        private void SetCarrierCollisionIgnored(
            PlayerCarryController controller,
            bool ignored)
        {
            SetCarrierCollisionIgnored(controller, ignored, _bodyColliders);
        }

        private static void SetCarrierCollisionIgnored(
            PlayerCarryController controller,
            bool ignored,
            Collider[] bodyColliders)
        {
            if (controller == null || bodyColliders == null)
            {
                return;
            }

            CharacterController characterController =
                controller.GetComponent<CharacterController>();
            if (characterController == null)
            {
                return;
            }

            for (int i = 0; i < bodyColliders.Length; i++)
            {
                Collider bodyCollider = bodyColliders[i];
                if (bodyCollider != null && !bodyCollider.isTrigger)
                {
                    Physics.IgnoreCollision(bodyCollider, characterController, ignored);
                }
            }
        }

        private void NotifyCarrierCountChanged()
        {
            CarrierCountChanged?.Invoke(ActiveCarrierCount);
            for (int i = 0; i < _handles.Length; i++)
            {
                CarryHandle handle = _handles[i];
                if (handle != null && handle.Occupant != null)
                {
                    handle.Occupant.NotifyCarrierCountChanged();
                }
            }
        }
    }
}
