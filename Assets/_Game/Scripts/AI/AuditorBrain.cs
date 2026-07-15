using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Player;
using AfterClosing.Gameplay.Store;
using UnityEngine;
using UnityEngine.AI;

namespace AfterClosing.AI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AuditorBrain : MonoBehaviour, IStoreAiAgent, IStoreAiDebugSource
    {
        [Header("Configuration")]
        [SerializeField] private AIArchetypeDefinition _archetype;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private AuditorPerception _perception;
        [SerializeField] private PatrolRoute _patrolRoute;
        [SerializeField] private ZoneAlertController _zoneAlert;
        [SerializeField] private StockSlot[] _stockSlots = Array.Empty<StockSlot>();

        [Header("Targets")]
        [SerializeField] private PlayerClassificationController[] _classificationTargets =
            Array.Empty<PlayerClassificationController>();

        [Header("Capture and Transport")]
        [SerializeField] private PlayerPackage _packagePrototype;
        [SerializeField] private Transform _transportAnchor;
        [SerializeField] private TransportDestination _returnDestination;
        [SerializeField] private RecoveryCartBrain _recoveryCart;

        [Header("Runtime")]
        [SerializeField, Min(0.05f)] private float _arrivalTolerance = 0.55f;
        [SerializeField, Min(0f)] private float _lostSightGraceDuration = 0.75f;
        [SerializeField] private bool _automaticTick = true;
        [SerializeField] private bool _allowFallbackMovement;

        private AuditorStateMachine _stateMachine;
        private PlayerCaptureController[] _captureTargets =
            Array.Empty<PlayerCaptureController>();
        private PlayerClassificationController _targetClassification;
        private PlayerCaptureController _targetCapture;
        private PlayerPackage _runtimePackage;
        private ClassificationScanResult _lastScanResult;
        private Vector3 _lastKnownTargetPosition;
        private Vector3 _attentionPosition;
        private int _patrolIndex = -1;
        private float _perceptionCountdown;
        private float _mismatchInspectionCooldown;
        private float _lostSightElapsed;
        private bool _isStoreAiActive;
        private bool _isPoliteReturn;
        private bool _transportDelegated;

        public event Action<AuditorStateTransition> StateChanged;
        public event Action<PlayerClassificationController> TargetAcquired;
        public event Action<PlayerClassificationController> TargetReleased;
        public event Action<PlayerCaptureController> CaptureWindupStarted;
        public event Action<ClassificationScanResult> ClassificationScanned;
        public event Action<PlayerPackage> PackageCreated;
        public event Action<PlayerPackage, TransportDestination> TransportCompleted;

        public AuditorState State => EnsureStateMachine().CurrentState;

        public double TimeInState => EnsureStateMachine().TimeInState;

        public bool IsStoreAiActive => _isStoreAiActive;

        public bool AutomaticTick => _automaticTick;

        public AIArchetypeDefinition Archetype => _archetype;

        public NavMeshAgent Agent => _agent;

        public AuditorPerception Perception => _perception;

        public PatrolRoute PatrolRoute => _patrolRoute;

        public PlayerPackage PackagePrototype => _packagePrototype;

        public TransportDestination ReturnDestination => _returnDestination;

        public RecoveryCartBrain RecoveryCart => _recoveryCart;

        public int TargetCount => _classificationTargets?.Length ?? 0;

        public PlayerClassificationController CurrentTarget => _targetClassification;

        public PlayerCaptureController CurrentCaptureTarget => _targetCapture;

        public PlayerPackage CurrentPackage => _runtimePackage;

        public ClassificationScanResult LastScanResult => _lastScanResult;

        public bool IsPoliteReturn => _isPoliteReturn;

        public string DebugDisplayName => name;

        public string DebugState
        {
            get
            {
                string target = _targetClassification == null
                    ? "No target"
                    : _targetClassification.name;
                string handling = _isPoliteReturn ? "Return handling" : "Mismatch handling";
                return $"{State} / {target} / {handling}";
            }
        }

        public Vector3 DebugPosition => transform.position;

        private Transform TransportAnchor => _transportAnchor == null
            ? transform
            : _transportAnchor;

        private float PatrolSpeed => _archetype == null ? 2.25f : _archetype.PatrolSpeed;

        private float ApproachSpeed => _archetype == null ? 3.5f : _archetype.ApproachSpeed;

        private float TransportSpeed => _archetype == null ? 1.75f : _archetype.TransportSpeed;

        private float PerceptionInterval => _archetype == null
            ? 0.1f
            : _archetype.PerceptionInterval;

        private float ScanDuration => _archetype == null ? 1.25f : _archetype.ScanDuration;

        private float CaptureDistance => _archetype == null
            ? 1.25f
            : _archetype.CaptureDistance;

        private float CaptureDuration => _archetype == null
            ? 0.8f
            : _archetype.CaptureDuration;

        private float NavigationTimeout => Mathf.Max(
            4f,
            (_archetype == null ? 8f : _archetype.ReturnToRouteTimeout) * 2f);

        private void Awake()
        {
            if (_agent == null)
            {
                _agent = GetComponent<NavMeshAgent>();
            }

            if (_perception == null)
            {
                _perception = GetComponent<AuditorPerception>();
            }

            EnsureStateMachine();
            RebuildTargetCache();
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
            _lostSightGraceDuration = Mathf.Max(0f, _lostSightGraceDuration);
            _stockSlots ??= Array.Empty<StockSlot>();
            _classificationTargets ??= Array.Empty<PlayerClassificationController>();
        }

        private void OnDrawGizmosSelected()
        {
            AIArchetypeDefinition archetype = _archetype;
            if (archetype != null)
            {
                Gizmos.color = new Color(1f, 0.8f, 0.1f, 0.75f);
                Gizmos.DrawWireSphere(transform.position, archetype.VisionDistance);
                Gizmos.color = new Color(1f, 0.25f, 0.15f, 0.8f);
                Gizmos.DrawWireSphere(transform.position, archetype.CaptureDistance);
            }

            if (Application.isPlaying && State != AuditorState.Dormant)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawLine(transform.position, _attentionPosition);
                Gizmos.DrawWireSphere(_attentionPosition, 0.2f);
            }
        }

        public void Configure(
            AIArchetypeDefinition archetype,
            NavMeshAgent agent,
            AuditorPerception perception,
            PatrolRoute patrolRoute,
            ZoneAlertController zoneAlert,
            StockSlot[] stockSlots,
            PlayerClassificationController[] classificationTargets,
            PlayerPackage packagePrototype,
            Transform transportAnchor,
            TransportDestination returnDestination,
            RecoveryCartBrain recoveryCart = null,
            bool automaticTick = true,
            bool allowFallbackMovement = false)
        {
            _archetype = archetype;
            _agent = agent == null ? GetComponent<NavMeshAgent>() : agent;
            _perception = perception;
            _patrolRoute = patrolRoute;
            _zoneAlert = zoneAlert;
            _stockSlots = stockSlots ?? Array.Empty<StockSlot>();
            _classificationTargets = classificationTargets ??
                Array.Empty<PlayerClassificationController>();
            _packagePrototype = packagePrototype;
            _transportAnchor = transportAnchor;
            _returnDestination = returnDestination;
            _recoveryCart = recoveryCart;
            _automaticTick = automaticTick;
            _allowFallbackMovement = allowFallbackMovement;
            _patrolIndex = _patrolRoute == null
                ? -1
                : _patrolRoute.GetClosestWaypointIndex(transform.position);
            _perceptionCountdown = 0f;
            RebuildTargetCache();
        }

        public void SetTargets(PlayerClassificationController[] classificationTargets)
        {
            _classificationTargets = classificationTargets ??
                Array.Empty<PlayerClassificationController>();
            RebuildTargetCache();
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
                ParkCapturedTargetForRescue();
                ReleaseTarget();
                AiNavigationUtility.Stop(_agent);
                Transition(AuditorState.Dormant);
                return;
            }

            _patrolIndex = _patrolRoute == null
                ? -1
                : _patrolRoute.GetClosestWaypointIndex(transform.position);
            Transition(AuditorState.Patrol);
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

            AuditorStateMachine stateMachine = EnsureStateMachine();
            stateMachine.Advance(deltaTime);
            _perceptionCountdown -= deltaTime;
            _mismatchInspectionCooldown = Mathf.Max(
                0f,
                _mismatchInspectionCooldown - deltaTime);

            if (CanAcquireNewTarget(State) && _perceptionCountdown <= 0f)
            {
                _perceptionCountdown = PerceptionInterval;
                if (TryAcquireVisibleTarget())
                {
                    return;
                }
            }

            if (CanInspectMismatch(State) && TryBeginMismatchInspection())
            {
                return;
            }

            if (CanInvestigateNoise(State) && TryBeginNoiseInvestigation())
            {
                return;
            }

            switch (State)
            {
                case AuditorState.Patrol:
                    TickPatrol(deltaTime);
                    break;
                case AuditorState.InvestigateNoise:
                    TickInvestigateNoise(deltaTime);
                    break;
                case AuditorState.InspectMismatch:
                    TickInspectMismatch(deltaTime);
                    break;
                case AuditorState.ScanTarget:
                    TickScanTarget(deltaTime);
                    break;
                case AuditorState.ApproachTarget:
                    TickApproachTarget(deltaTime);
                    break;
                case AuditorState.CaptureTarget:
                    TickCaptureTarget(deltaTime);
                    break;
                case AuditorState.TransportTarget:
                    TickTransportTarget(deltaTime);
                    break;
                case AuditorState.SearchArea:
                    TickSearchArea(deltaTime);
                    break;
                case AuditorState.ReturnToRoute:
                    TickReturnToRoute(deltaTime);
                    break;
            }
        }

        public bool TryAcquireTarget(PlayerClassificationController classificationTarget)
        {
            if (!_isStoreAiActive || classificationTarget == null ||
                !CanAcquireNewTarget(State))
            {
                return false;
            }

            PlayerCaptureController capture =
                classificationTarget.GetComponent<PlayerCaptureController>();
            if (capture == null || capture.State != PlayerCaptureState.Free)
            {
                return false;
            }

            SetTarget(classificationTarget, capture);
            return Transition(AuditorState.ScanTarget);
        }

        public bool BeginMismatchInspection(Vector3 worldPosition)
        {
            if (!_isStoreAiActive || !CanInspectMismatch(State))
            {
                return false;
            }

            _attentionPosition = worldPosition;
            return Transition(AuditorState.InspectMismatch);
        }

        public bool BeginNoiseInvestigation(Vector3 worldPosition)
        {
            if (!_isStoreAiActive || !CanInvestigateNoise(State))
            {
                return false;
            }

            _attentionPosition = worldPosition;
            return Transition(AuditorState.InvestigateNoise);
        }

        private void TickPatrol(float deltaTime)
        {
            if (!TryGetCurrentPatrolPoint(out Vector3 point))
            {
                AiNavigationUtility.Stop(_agent);
                return;
            }

            MoveTo(point, PatrolSpeed, deltaTime);
            if (HasReached(point))
            {
                AdvancePatrolIndex();
            }
        }

        private void TickInvestigateNoise(float deltaTime)
        {
            MoveTo(_attentionPosition, ApproachSpeed, deltaTime);
            double duration = _archetype == null ? 4d : _archetype.InvestigateDuration;
            if (EnsureStateMachine().HasElapsed(duration) ||
                HasNavigationFailed())
            {
                Transition(AuditorState.SearchArea);
            }
        }

        private void TickInspectMismatch(float deltaTime)
        {
            MoveTo(_attentionPosition, ApproachSpeed, deltaTime);
            double duration = _archetype == null ? 3d : _archetype.InspectMismatchDuration;
            if (EnsureStateMachine().HasElapsed(duration) ||
                HasNavigationFailed())
            {
                Transition(AuditorState.SearchArea);
            }
        }

        private void TickScanTarget(float deltaTime)
        {
            AiNavigationUtility.Stop(_agent);
            if (!IsCurrentTargetAvailable())
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            if (!RefreshTargetAwareness(deltaTime))
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            if (!EnsureStateMachine().HasElapsed(ScanDuration))
            {
                return;
            }

            _lastScanResult = _targetClassification.PerformScan(false);
            ClassificationScanned?.Invoke(_lastScanResult);
            ClassificationType detected = _lastScanResult.DetectedClassification;
            _isPoliteReturn = _lastScanResult.IsValid &&
                detected == ClassificationType.ReturnItem;

            if (_lastScanResult.IsValid && detected == ClassificationType.DisplayItem)
            {
                ReleaseTarget();
                Transition(AuditorState.ReturnToRoute);
                return;
            }

            if (_lastScanResult.IsValid && detected != ClassificationType.ReturnItem)
            {
                ReleaseTarget();
                Transition(AuditorState.ReturnToRoute);
                return;
            }

            Transition(AuditorState.ApproachTarget);
        }

        private void TickApproachTarget(float deltaTime)
        {
            if (!IsCurrentTargetAvailable())
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            if (!RefreshTargetAwareness(deltaTime))
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            Vector3 destination = _targetClassification.transform.position;
            float speed = _isPoliteReturn ? PatrolSpeed : ApproachSpeed;
            MoveTo(destination, speed, deltaTime);
            if (HasNavigationFailed())
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            if (PlanarDistance(transform.position, destination) <= CaptureDistance)
            {
                AiNavigationUtility.Stop(_agent);
                if (Transition(AuditorState.CaptureTarget))
                {
                    CaptureWindupStarted?.Invoke(_targetCapture);
                }
            }
        }

        private void TickCaptureTarget(float deltaTime)
        {
            if (!IsCurrentTargetAvailable())
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            if (!RefreshTargetAwareness(deltaTime))
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            Vector3 targetPosition = _targetClassification.transform.position;
            if (PlanarDistance(transform.position, targetPosition) >
                CaptureDistance * 1.5f)
            {
                BeginSearchFromLastKnownPosition();
                return;
            }

            if (!EnsureStateMachine().HasElapsed(CaptureDuration))
            {
                return;
            }

            _lastScanResult = _targetClassification.PerformScan(false);
            ClassificationScanned?.Invoke(_lastScanResult);
            ClassificationType detected = _lastScanResult.DetectedClassification;
            _isPoliteReturn = _lastScanResult.IsValid &&
                detected == ClassificationType.ReturnItem;
            if (_lastScanResult.IsValid && !_isPoliteReturn)
            {
                ReleaseTarget();
                Transition(AuditorState.ReturnToRoute);
                return;
            }

            PlayerPackage package = AcquirePackage(targetPosition);
            if (package == null || !_targetCapture.TryBeginCapture(gameObject) ||
                !_targetCapture.TryPackage(package))
            {
                _targetCapture?.ResetCapture();
                BeginSearchFromLastKnownPosition();
                return;
            }

            _runtimePackage = package;
            if (_recoveryCart != null && _returnDestination != null &&
                _recoveryCart.TryRequestPickup(package, _returnDestination))
            {
                _transportDelegated = true;
                Transition(AuditorState.TransportTarget);
                return;
            }

            _transportDelegated = false;
            if (_targetCapture.TryBeginTransit(TransportAnchor))
            {
                Transition(AuditorState.TransportTarget);
                return;
            }

            _targetCapture.TryAwaitRescue();
            ReleaseTarget();
            Transition(AuditorState.ReturnToRoute);
        }

        private void TickTransportTarget(float deltaTime)
        {
            if (_targetCapture == null)
            {
                Transition(AuditorState.ReturnToRoute);
                return;
            }

            if (_transportDelegated)
            {
                if (_targetCapture.State == PlayerCaptureState.AwaitingRescue ||
                    _targetCapture.State == PlayerCaptureState.Free)
                {
                    CompleteTransportAndReturn();
                }
                else if ((_recoveryCart == null || !_recoveryCart.HasTransportJob) &&
                    _targetCapture.State == PlayerCaptureState.Packaged)
                {
                    _transportDelegated = false;
                    if (!_targetCapture.TryBeginTransit(TransportAnchor))
                    {
                        _targetCapture.TryAwaitRescue();
                        CompleteTransportAndReturn();
                    }
                }
                return;
            }

            if (_targetCapture.State == PlayerCaptureState.Free ||
                _targetCapture.State == PlayerCaptureState.AwaitingRescue)
            {
                CompleteTransportAndReturn();
                return;
            }

            if (_targetCapture.State != PlayerCaptureState.InTransit)
            {
                _targetCapture.TryAwaitRescue();
                CompleteTransportAndReturn();
                return;
            }

            if (_returnDestination == null)
            {
                _targetCapture.TryAwaitRescue();
                CompleteTransportAndReturn();
                return;
            }

            Vector3 destination = _returnDestination.ArrivalAnchor.position;
            MoveTo(destination, TransportSpeed, deltaTime);
            if (HasNavigationFailed())
            {
                _targetCapture.TryAwaitRescue();
                CompleteTransportAndReturn();
                return;
            }

            if (!HasReached(destination))
            {
                return;
            }

            _targetCapture.TryDeliver(_returnDestination);
            CompleteTransportAndReturn();
        }

        private void TickSearchArea(float deltaTime)
        {
            MoveTo(_lastKnownTargetPosition, PatrolSpeed, deltaTime);
            double duration = _archetype == null ? 6d : _archetype.SearchDuration;
            if (EnsureStateMachine().HasElapsed(duration))
            {
                ReleaseTarget();
                Transition(AuditorState.ReturnToRoute);
            }
        }

        private void TickReturnToRoute(float deltaTime)
        {
            if (!TryGetCurrentPatrolPoint(out Vector3 point))
            {
                Transition(AuditorState.Patrol);
                return;
            }

            MoveTo(point, PatrolSpeed, deltaTime);
            double timeout = _archetype == null ? 8d : _archetype.ReturnToRouteTimeout;
            if (HasReached(point) || EnsureStateMachine().HasElapsed(timeout))
            {
                Transition(AuditorState.Patrol);
            }
        }

        private bool TryAcquireVisibleTarget()
        {
            int count = Mathf.Min(_classificationTargets.Length, _captureTargets.Length);
            PlayerClassificationController bestClassification = null;
            PlayerCaptureController bestCapture = null;
            int bestPriority = int.MinValue;
            float bestDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                PlayerClassificationController classification = _classificationTargets[i];
                PlayerCaptureController capture = _captureTargets[i];
                if (classification == null || capture == null ||
                    capture.State != PlayerCaptureState.Free)
                {
                    continue;
                }

                Vector3 scanPoint = classification.transform.position + Vector3.up * 0.8f;
                if (_perception != null && !_perception.CanSeePoint(scanPoint))
                {
                    continue;
                }

                ClassificationScanResult scan = classification.PerformScan(false);
                ClassificationType detected = scan.DetectedClassification;
                if (scan.IsValid && detected != ClassificationType.ReturnItem)
                {
                    continue;
                }

                int priority = scan.IsValid ? 1 : 2;
                float distanceSquared = (classification.transform.position -
                    transform.position).sqrMagnitude;
                if (priority < bestPriority ||
                    (priority == bestPriority && distanceSquared >= bestDistanceSquared))
                {
                    continue;
                }

                bestPriority = priority;
                bestDistanceSquared = distanceSquared;
                bestClassification = classification;
                bestCapture = capture;
            }

            if (bestClassification == null)
            {
                return false;
            }

            SetTarget(bestClassification, bestCapture);
            return Transition(AuditorState.ScanTarget);
        }

        private bool TryBeginMismatchInspection()
        {
            if (_mismatchInspectionCooldown > 0f || _zoneAlert == null ||
                _zoneAlert.Level < AlertLevel.InventoryMismatch)
            {
                return false;
            }

            _mismatchInspectionCooldown = (_archetype == null
                ? 9f
                : _archetype.InspectMismatchDuration + _archetype.SearchDuration);

            for (int i = 0; i < _stockSlots.Length; i++)
            {
                StockSlot slot = _stockSlots[i];
                if (slot != null &&
                    slot.LastEvaluation.CurrentState == StockEntryState.Mismatched)
                {
                    _attentionPosition = slot.transform.position;
                    return Transition(AuditorState.InspectMismatch);
                }
            }

            _attentionPosition = _zoneAlert.transform.position;
            return Transition(AuditorState.InspectMismatch);
        }

        private bool TryBeginNoiseInvestigation()
        {
            if (_perception == null ||
                !_perception.TryConsumeRememberedNoise(
                    Time.timeAsDouble,
                    out NoiseEvent noise))
            {
                return false;
            }

            _attentionPosition = noise.Position;
            return Transition(AuditorState.InvestigateNoise);
        }

        private void SetTarget(
            PlayerClassificationController classification,
            PlayerCaptureController capture)
        {
            if (_targetClassification != null && _targetClassification != classification)
            {
                TargetReleased?.Invoke(_targetClassification);
            }

            _targetClassification = classification;
            _targetCapture = capture;
            _lastKnownTargetPosition = classification.transform.position;
            _attentionPosition = _lastKnownTargetPosition;
            _isPoliteReturn = false;
            _transportDelegated = false;
            _lostSightElapsed = 0f;
            TargetAcquired?.Invoke(classification);
        }

        private void ReleaseTarget()
        {
            PlayerClassificationController released = _targetClassification;
            _targetClassification = null;
            _targetCapture = null;
            _isPoliteReturn = false;
            _transportDelegated = false;
            _lostSightElapsed = 0f;
            if (released != null)
            {
                TargetReleased?.Invoke(released);
            }
        }

        private void BeginSearchFromLastKnownPosition()
        {
            if (State == AuditorState.CaptureTarget && _targetCapture != null &&
                _targetCapture.State == PlayerCaptureState.BeingCaptured)
            {
                _targetCapture.ResetCapture();
            }

            if (!Transition(AuditorState.SearchArea))
            {
                ReleaseTarget();
                Transition(AuditorState.ReturnToRoute);
            }
        }

        private void CompleteTransportAndReturn()
        {
            PlayerPackage package = _runtimePackage;
            TransportDestination destination = _targetCapture == null
                ? _returnDestination
                : _targetCapture.CurrentDestination;
            TransportCompleted?.Invoke(package, destination);
            ReleaseTarget();
            Transition(AuditorState.ReturnToRoute);
        }

        private PlayerPackage AcquirePackage(Vector3 targetPosition)
        {
            if (_runtimePackage != null && !_runtimePackage.IsOccupied)
            {
                PreparePackage(_runtimePackage, targetPosition);
                return _runtimePackage;
            }

            if (_packagePrototype == null || _packagePrototype.IsOccupied)
            {
                return null;
            }

            bool isSceneInstance = _packagePrototype.gameObject.scene.IsValid();
            _runtimePackage = isSceneInstance
                ? _packagePrototype
                : Instantiate(_packagePrototype, targetPosition, Quaternion.identity);
            PreparePackage(_runtimePackage, targetPosition);
            PackageCreated?.Invoke(_runtimePackage);
            return _runtimePackage;
        }

        private static void PreparePackage(PlayerPackage package, Vector3 position)
        {
            package.gameObject.SetActive(true);
            package.transform.SetParent(null, true);
            package.transform.SetPositionAndRotation(position, Quaternion.identity);
        }

        private void ParkCapturedTargetForRescue()
        {
            if (_targetCapture == null)
            {
                return;
            }

            switch (_targetCapture.State)
            {
                case PlayerCaptureState.BeingCaptured:
                    _targetCapture.ResetCapture();
                    break;
                case PlayerCaptureState.Packaged:
                    _targetCapture.TryAwaitRescue();
                    break;
                case PlayerCaptureState.InTransit:
                    _targetCapture.TryAwaitRescue();
                    break;
            }
        }

        private bool IsCurrentTargetAvailable()
        {
            return _targetClassification != null && _targetCapture != null &&
                _targetClassification.isActiveAndEnabled &&
                _targetCapture.State == PlayerCaptureState.Free;
        }

        private void RebuildTargetCache()
        {
            if (_classificationTargets == null || _classificationTargets.Length == 0)
            {
                _classificationTargets = Array.Empty<PlayerClassificationController>();
                _captureTargets = Array.Empty<PlayerCaptureController>();
                return;
            }

            _captureTargets = new PlayerCaptureController[_classificationTargets.Length];
            for (int i = 0; i < _classificationTargets.Length; i++)
            {
                PlayerClassificationController target = _classificationTargets[i];
                _captureTargets[i] = target == null
                    ? null
                    : target.GetComponent<PlayerCaptureController>();
            }
        }

        private AuditorStateMachine EnsureStateMachine()
        {
            if (_stateMachine != null)
            {
                return _stateMachine;
            }

            _stateMachine = new AuditorStateMachine(AuditorState.Dormant);
            _stateMachine.StateChanged += change => StateChanged?.Invoke(change);
            return _stateMachine;
        }

        private bool Transition(AuditorState next)
        {
            AuditorStateMachine stateMachine = EnsureStateMachine();
            if (stateMachine.CurrentState == next)
            {
                return true;
            }

            bool changed = stateMachine.TryTransition(next);
            if (changed && next == AuditorState.Dormant)
            {
                AiNavigationUtility.Stop(_agent);
            }
            return changed;
        }

        private void MoveTo(Vector3 destination, float speed, float deltaTime)
        {
            _attentionPosition = destination;
            AiNavigationUtility.MoveTowards(
                transform,
                _agent,
                destination,
                speed,
                deltaTime,
                _allowFallbackMovement);
        }

        private bool HasReached(Vector3 destination)
        {
            return AiNavigationUtility.HasReached(
                transform,
                _agent,
                destination,
                _arrivalTolerance);
        }

        private bool HasNavigationFailed()
        {
            return (EnsureStateMachine().TimeInState > 0.25d &&
                    AiNavigationUtility.HasInvalidPath(_agent)) ||
                EnsureStateMachine().HasElapsed(NavigationTimeout);
        }

        private bool RefreshTargetAwareness(float deltaTime)
        {
            if (_targetClassification == null)
            {
                return false;
            }

            Vector3 targetPosition = _targetClassification.transform.position;
            Vector3 scanPoint = targetPosition + Vector3.up * 0.8f;
            bool canSee = _perception == null || _perception.CanSeePoint(scanPoint);
            if (canSee)
            {
                _lastKnownTargetPosition = targetPosition;
                _attentionPosition = targetPosition;
                _lostSightElapsed = 0f;
                return true;
            }

            _lostSightElapsed += Mathf.Max(0f, deltaTime);
            return _lostSightElapsed <= _lostSightGraceDuration;
        }

        private bool TryGetCurrentPatrolPoint(out Vector3 point)
        {
            if (_patrolRoute == null || _patrolRoute.Count == 0)
            {
                point = default;
                return false;
            }

            if (_patrolIndex < 0 ||
                !_patrolRoute.TryGetWaypoint(_patrolIndex, out Transform waypoint))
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

        private static bool CanAcquireNewTarget(AuditorState state)
        {
            return state == AuditorState.Patrol ||
                state == AuditorState.InvestigateNoise ||
                state == AuditorState.InspectMismatch ||
                state == AuditorState.SearchArea ||
                state == AuditorState.ReturnToRoute;
        }

        private static bool CanInspectMismatch(AuditorState state)
        {
            return state == AuditorState.Patrol ||
                state == AuditorState.InvestigateNoise ||
                state == AuditorState.SearchArea ||
                state == AuditorState.ReturnToRoute;
        }

        private static bool CanInvestigateNoise(AuditorState state)
        {
            return state == AuditorState.Patrol || state == AuditorState.ReturnToRoute;
        }

        private static float PlanarDistance(Vector3 left, Vector3 right)
        {
            Vector3 delta = right - left;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
