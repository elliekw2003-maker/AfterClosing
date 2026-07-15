using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Items;
using AfterClosing.Gameplay.Player;
using UnityEngine;
using UnityEngine.AI;

namespace AfterClosing.AI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class RecoveryCartBrain : MonoBehaviour, IStoreAiAgent, IStoreAiDebugSource
    {
        [SerializeField] private AIArchetypeDefinition _archetype;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private PatrolRoute _patrolRoute;
        [SerializeField] private Transform _cargoAnchor;
        [SerializeField] private TransportDestination _defaultDestination;
        [SerializeField] private WorldItemClassificationController[] _returnItemTargets =
            Array.Empty<WorldItemClassificationController>();
        [SerializeField, Min(0.05f)] private float _arrivalTolerance = 0.45f;
        [SerializeField, Min(0f)] private float _itemDeliveryHeight = 0.75f;
        [SerializeField] private bool _automaticTick = true;
        [SerializeField] private bool _allowFallbackMovement;

        private PlayerPackage _assignedPackage;
        private PlayerCaptureController _assignedOccupant;
        private TransportDestination _assignedDestination;
        private WorldItemClassificationController _assignedItemClassification;
        private CarryableObject _assignedCarryable;
        private int _patrolIndex = -1;
        private bool _isStoreAiActive;
        private float _stateElapsed;

        public event Action<RecoveryCartState, RecoveryCartState> StateChanged;
        public event Action<PlayerPackage> PickupRequested;
        public event Action<PlayerPackage> PackageLoaded;
        public event Action<PlayerPackage, TransportDestination> PackageDelivered;
        public event Action<PlayerPackage> JobCancelled;
        public event Action<WorldItem> ItemPickupRequested;
        public event Action<WorldItem> ItemLoaded;
        public event Action<WorldItem, TransportDestination> ItemDelivered;
        public event Action<WorldItem> ItemJobCancelled;

        public RecoveryCartState State { get; private set; } = RecoveryCartState.Dormant;

        public bool IsStoreAiActive => _isStoreAiActive;

        public bool HasTransportJob => _assignedPackage != null || _assignedCarryable != null;

        public PlayerPackage AssignedPackage => _assignedPackage;

        public TransportDestination AssignedDestination => _assignedDestination;

        public WorldItem AssignedWorldItem => _assignedCarryable == null
            ? null
            : _assignedCarryable.WorldItem;

        public bool AutomaticTick => _automaticTick;

        public AIArchetypeDefinition Archetype => _archetype;

        public NavMeshAgent Agent => _agent;

        public PatrolRoute PatrolRoute => _patrolRoute;

        public TransportDestination DefaultDestination => _defaultDestination;

        public int ReturnItemTargetCount => _returnItemTargets?.Length ?? 0;

        public string DebugDisplayName => name;

        public string DebugState => HasTransportJob
            ? $"{State} / {DescribeAssignedCargo()}"
            : State.ToString();

        public Vector3 DebugPosition => transform.position;

        private Transform CargoAnchor => _cargoAnchor == null ? transform : _cargoAnchor;

        private float PatrolSpeed => _archetype == null ? 2.25f : _archetype.PatrolSpeed;

        private float TransportSpeed => _archetype == null ? 1.75f : _archetype.TransportSpeed;

        private float NavigationTimeout => Mathf.Max(
            4f,
            (_archetype == null ? 8f : _archetype.ReturnToRouteTimeout) * 2f);

        private void Awake()
        {
            if (_agent == null)
            {
                _agent = GetComponent<NavMeshAgent>();
            }
        }

        private void Update()
        {
            if (_automaticTick)
            {
                Tick(Time.deltaTime);
            }
        }

        private void OnDisable()
        {
            SetStoreAiActive(false);
        }

        private void OnValidate()
        {
            _arrivalTolerance = Mathf.Max(0.05f, _arrivalTolerance);
            _itemDeliveryHeight = Mathf.Max(0f, _itemDeliveryHeight);
            _returnItemTargets ??= Array.Empty<WorldItemClassificationController>();
        }

        public void Configure(
            AIArchetypeDefinition archetype,
            NavMeshAgent agent,
            PatrolRoute patrolRoute,
            Transform cargoAnchor,
            TransportDestination defaultDestination,
            bool automaticTick = true,
            bool allowFallbackMovement = false,
            WorldItemClassificationController[] returnItemTargets = null)
        {
            _archetype = archetype;
            _agent = agent == null ? GetComponent<NavMeshAgent>() : agent;
            _patrolRoute = patrolRoute;
            _cargoAnchor = cargoAnchor;
            _defaultDestination = defaultDestination;
            _automaticTick = automaticTick;
            _allowFallbackMovement = allowFallbackMovement;
            _returnItemTargets = returnItemTargets ??
                Array.Empty<WorldItemClassificationController>();
            _patrolIndex = _patrolRoute == null
                ? -1
                : _patrolRoute.GetClosestWaypointIndex(transform.position);
        }

        public void SetStoreAiActive(bool isActive)
        {
            if (_isStoreAiActive == isActive)
            {
                return;
            }

            _isStoreAiActive = isActive;
            if (!isActive)
            {
                ParkAssignedPackageForRescue();
                AiNavigationUtility.Stop(_agent);
                ChangeState(RecoveryCartState.Dormant);
                return;
            }

            ChangeState(HasTransportJob
                ? RecoveryCartState.MovingToPickup
                : RecoveryCartState.Patrol);
        }

        public bool TryRequestPickup(
            PlayerPackage package,
            TransportDestination destination = null)
        {
            if (!_isStoreAiActive || package == null || !package.IsOccupied ||
                HasTransportJob)
            {
                return false;
            }

            PlayerCaptureController occupant = package.Occupant;
            if (occupant == null || occupant.State != PlayerCaptureState.Packaged)
            {
                return false;
            }

            TransportDestination resolvedDestination = destination == null
                ? _defaultDestination
                : destination;
            if (resolvedDestination == null)
            {
                return false;
            }

            _assignedPackage = package;
            _assignedOccupant = occupant;
            _assignedDestination = resolvedDestination;
            PickupRequested?.Invoke(package);
            ChangeState(RecoveryCartState.MovingToPickup);
            return true;
        }

        public bool TryRequestPickup(
            WorldItemClassificationController itemClassification,
            TransportDestination destination = null)
        {
            if (!_isStoreAiActive || itemClassification == null ||
                !itemClassification.IsAuthorizedReturn || HasTransportJob)
            {
                return false;
            }

            WorldItem worldItem = itemClassification.WorldItem;
            CarryableObject carryable = worldItem == null
                ? null
                : worldItem.GetComponent<CarryableObject>();
            TransportDestination resolvedDestination = destination == null
                ? _defaultDestination
                : destination;
            if (carryable == null || !carryable.CanBeginCarry ||
                resolvedDestination == null)
            {
                return false;
            }

            _assignedItemClassification = itemClassification;
            _assignedCarryable = carryable;
            _assignedDestination = resolvedDestination;
            ItemPickupRequested?.Invoke(worldItem);
            ChangeState(RecoveryCartState.MovingToPickup);
            return true;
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

            if (!_isStoreAiActive)
            {
                return;
            }

            _stateElapsed += deltaTime;

            if (!HasTransportJob && State == RecoveryCartState.Patrol)
            {
                TryAcquireAuthorizedReturnItem();
            }

            if (HasTransportJob && !IsAssignedPackageUsable())
            {
                CancelTransportJob();
            }

            switch (State)
            {
                case RecoveryCartState.Patrol:
                    TickPatrol(deltaTime);
                    break;
                case RecoveryCartState.MovingToPickup:
                    TickMovingToPickup(deltaTime);
                    break;
                case RecoveryCartState.Loading:
                    TickLoading();
                    break;
                case RecoveryCartState.Transporting:
                    TickTransporting(deltaTime);
                    break;
                case RecoveryCartState.Delivering:
                    TickDelivering();
                    break;
                case RecoveryCartState.ReturnToRoute:
                    TickReturnToRoute(deltaTime);
                    break;
            }
        }

        public void CancelTransportJob()
        {
            PlayerPackage cancelled = _assignedPackage;
            WorldItem cancelledItem = AssignedWorldItem;
            ParkAssignedPackageForRescue();
            if (cancelled != null)
            {
                JobCancelled?.Invoke(cancelled);
            }
            if (cancelledItem != null)
            {
                ItemJobCancelled?.Invoke(cancelledItem);
            }

            if (_isStoreAiActive)
            {
                ChangeState(RecoveryCartState.ReturnToRoute);
            }
        }

        private void TickPatrol(float deltaTime)
        {
            if (!TryGetCurrentPatrolPoint(out Vector3 point))
            {
                AiNavigationUtility.Stop(_agent);
                return;
            }

            AiNavigationUtility.MoveTowards(
                transform,
                _agent,
                point,
                PatrolSpeed,
                deltaTime,
                _allowFallbackMovement);
            if (HasNavigationFailed())
            {
                AdvancePatrolIndex();
                _stateElapsed = 0f;
                return;
            }

            if (AiNavigationUtility.HasReached(
                transform,
                _agent,
                point,
                _arrivalTolerance))
            {
                AdvancePatrolIndex();
            }
        }

        private void TickMovingToPickup(float deltaTime)
        {
            if (!IsAssignedPackageUsable())
            {
                CancelTransportJob();
                return;
            }

            Vector3 pickupPosition = _assignedPackage != null
                ? _assignedPackage.transform.position
                : _assignedCarryable.transform.position;
            AiNavigationUtility.MoveTowards(
                transform,
                _agent,
                pickupPosition,
                PatrolSpeed,
                deltaTime,
                _allowFallbackMovement);
            if (HasNavigationFailed())
            {
                CancelTransportJob();
                return;
            }

            if (AiNavigationUtility.HasReached(
                transform,
                _agent,
                pickupPosition,
                _arrivalTolerance))
            {
                ChangeState(RecoveryCartState.Loading);
            }
        }

        private void TickLoading()
        {
            if (!IsAssignedPackageUsable())
            {
                CancelTransportJob();
                return;
            }

            if (_assignedPackage != null)
            {
                if (!_assignedOccupant.TryBeginTransit(CargoAnchor))
                {
                    CancelTransportJob();
                    return;
                }
                PackageLoaded?.Invoke(_assignedPackage);
            }
            else
            {
                if (!_assignedCarryable.TryAttachTo(
                        CargoAnchor,
                        ItemLifecycleState.InTransit,
                        _assignedDestination.DestinationId))
                {
                    CancelTransportJob();
                    return;
                }
                ItemLoaded?.Invoke(_assignedCarryable.WorldItem);
            }
            ChangeState(RecoveryCartState.Transporting);
        }

        private void TickTransporting(float deltaTime)
        {
            if (!IsAssignedPackageUsable() || _assignedDestination == null)
            {
                CancelTransportJob();
                return;
            }

            Vector3 destination = _assignedDestination.ArrivalAnchor.position;
            AiNavigationUtility.MoveTowards(
                transform,
                _agent,
                destination,
                TransportSpeed,
                deltaTime,
                _allowFallbackMovement);
            if (HasNavigationFailed())
            {
                CancelTransportJob();
                return;
            }

            if (AiNavigationUtility.HasReached(
                transform,
                _agent,
                destination,
                _arrivalTolerance))
            {
                ChangeState(RecoveryCartState.Delivering);
            }
        }

        private void TickDelivering()
        {
            if (!IsAssignedPackageUsable() || _assignedDestination == null)
            {
                CancelTransportJob();
                return;
            }

            TransportDestination deliveredDestination = _assignedDestination;
            if (_assignedPackage != null)
            {
                if (!_assignedOccupant.TryDeliver(deliveredDestination))
                {
                    CancelTransportJob();
                    return;
                }

                PlayerPackage deliveredPackage = _assignedPackage;
                ClearJobReferences();
                PackageDelivered?.Invoke(deliveredPackage, deliveredDestination);
                ChangeState(RecoveryCartState.ReturnToRoute);
                return;
            }

            WorldItem deliveredItem = _assignedCarryable.WorldItem;
            Vector3 deliveryPosition = deliveredDestination.ArrivalAnchor.position +
                Vector3.up * _itemDeliveryHeight;
            if (!_assignedCarryable.TryDetachFrom(
                    deliveryPosition,
                    deliveredDestination.ArrivalAnchor.rotation))
            {
                CancelTransportJob();
                return;
            }
            deliveredItem.TrySetLifecycleState(
                ItemLifecycleState.Loose,
                deliveredDestination.DestinationId);
            ClearJobReferences();
            ItemDelivered?.Invoke(deliveredItem, deliveredDestination);
            ChangeState(RecoveryCartState.ReturnToRoute);
        }

        private void TickReturnToRoute(float deltaTime)
        {
            if (!TryGetCurrentPatrolPoint(out Vector3 point))
            {
                ChangeState(RecoveryCartState.Patrol);
                return;
            }

            AiNavigationUtility.MoveTowards(
                transform,
                _agent,
                point,
                PatrolSpeed,
                deltaTime,
                _allowFallbackMovement);
            if (HasNavigationFailed())
            {
                AiNavigationUtility.Stop(_agent);
                ChangeState(RecoveryCartState.Patrol);
                return;
            }

            if (AiNavigationUtility.HasReached(
                transform,
                _agent,
                point,
                _arrivalTolerance))
            {
                ChangeState(RecoveryCartState.Patrol);
            }
        }

        private bool IsAssignedPackageUsable()
        {
            if (_assignedPackage != null)
            {
                if (!_assignedPackage.IsOccupied || _assignedOccupant == null ||
                    _assignedPackage.Occupant != _assignedOccupant)
                {
                    return false;
                }

                PlayerCaptureState state = _assignedOccupant.State;
                return state == PlayerCaptureState.Packaged ||
                    state == PlayerCaptureState.InTransit;
            }

            if (_assignedCarryable == null || _assignedCarryable.WorldItem == null ||
                _assignedCarryable.WorldItem.IsInstalled)
            {
                return false;
            }

            return _assignedCarryable.IsAttached
                ? _assignedCarryable.AttachmentAnchor == CargoAnchor
                : _assignedItemClassification != null &&
                    _assignedItemClassification.IsAuthorizedReturn &&
                    _assignedCarryable.CanBeginCarry;
        }

        private void ParkAssignedPackageForRescue()
        {
            if (_assignedOccupant != null)
            {
                if (_assignedOccupant.State == PlayerCaptureState.InTransit ||
                    _assignedOccupant.State == PlayerCaptureState.Packaged)
                {
                    _assignedOccupant.TryAwaitRescue();
                }
            }
            if (_assignedCarryable != null && _assignedCarryable.IsAttached &&
                _assignedCarryable.AttachmentAnchor == CargoAnchor)
            {
                _assignedCarryable.TryDetachFrom(
                    transform.position + Vector3.up * _itemDeliveryHeight,
                    transform.rotation);
            }

            ClearJobReferences();
        }

        private void ClearJobReferences()
        {
            _assignedPackage = null;
            _assignedOccupant = null;
            _assignedDestination = null;
            _assignedItemClassification = null;
            _assignedCarryable = null;
        }

        private bool TryAcquireAuthorizedReturnItem()
        {
            if (_returnItemTargets == null)
            {
                return false;
            }

            for (int i = 0; i < _returnItemTargets.Length; i++)
            {
                if (TryRequestPickup(_returnItemTargets[i], _defaultDestination))
                {
                    return true;
                }
            }

            return false;
        }

        private string DescribeAssignedCargo()
        {
            if (_assignedOccupant != null)
            {
                return _assignedOccupant.State.ToString();
            }

            return AssignedWorldItem == null
                ? "No cargo"
                : AssignedWorldItem.Definition == null
                    ? AssignedWorldItem.name
                    : AssignedWorldItem.Definition.DisplayName;
        }

        private bool TryGetCurrentPatrolPoint(out Vector3 point)
        {
            if (_patrolRoute == null || _patrolRoute.Count == 0)
            {
                point = default;
                return false;
            }

            if (_patrolIndex < 0 || !_patrolRoute.TryGetWaypoint(_patrolIndex, out Transform waypoint))
            {
                _patrolIndex = _patrolRoute.GetClosestWaypointIndex(transform.position);
                if (_patrolIndex < 0 ||
                    !_patrolRoute.TryGetWaypoint(_patrolIndex, out waypoint))
                {
                    point = default;
                    return false;
                }
            }

            point = waypoint.position;
            return true;
        }

        private void AdvancePatrolIndex()
        {
            if (_patrolRoute != null)
            {
                _patrolIndex = _patrolRoute.GetNextIndex(_patrolIndex);
            }
        }

        private void ChangeState(RecoveryCartState next)
        {
            if (State == next)
            {
                return;
            }

            RecoveryCartState previous = State;
            State = next;
            _stateElapsed = 0f;
            if (next == RecoveryCartState.Dormant)
            {
                AiNavigationUtility.Stop(_agent);
            }
            StateChanged?.Invoke(previous, next);
        }

        private bool HasNavigationFailed()
        {
            return (_stateElapsed > 0.25f &&
                    AiNavigationUtility.HasInvalidPath(_agent)) ||
                _stateElapsed >= NavigationTimeout;
        }
    }
}
