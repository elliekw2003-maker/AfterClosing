using System;
using System.Collections.Generic;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;
using AfterClosing.Gameplay.Interaction;
using AfterClosing.Gameplay.Player;
using AfterClosing.Gameplay.Store;
using UnityEngine;

namespace AfterClosing.Gameplay.Classification
{
    [DisallowMultipleComponent]
    public sealed class PlayerClassificationController : MonoBehaviour, IClassificationTarget
    {
        [SerializeField] private ClassificationDefinition _unregisteredDefinition;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerCarryController _carryController;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private StorePhaseDirector _phaseDirector;
        [SerializeField, Min(0.05f)] private float _scanInterval = 0.2f;
        [SerializeField, Min(0f)] private float _interactionActivityDuration = 0.25f;
        [SerializeField] private bool _automaticScan = true;

        private readonly HashSet<DisplayZone> _displayZones = new HashSet<DisplayZone>();
        private readonly HashSet<ReturnRoute> _returnRoutes = new HashSet<ReturnRoute>();
        private readonly HashSet<StoreZone> _storeZones = new HashSet<StoreZone>();
        private ITimeSource _timeSource;
        private ClassificationState _state;
        private double _nextScanAt;
        private double _interactionActiveUntil;
        private StoreZone _incidentZone;
        private string _incidentSourceId;
        private bool _subscribed;

        public event Action<AppliedClassification, AppliedClassification> ClassificationChanged;
        public event Action<AppliedClassification> ClassificationExpired;
        public event Action<ClassificationScanResult> ScanResultChanged;
        public event Action ZonesChanged;

        public AppliedClassification CurrentClassification =>
            EnsureState().Current;
        public ClassificationScanResult CurrentScanResult { get; private set; }
        public DisplayZone ActiveDisplayZone => SelectHighestPriority(_displayZones);
        public ReturnRoute ActiveReturnRoute => SelectHighestPriority(_returnRoutes);
        public StoreZone ActiveStoreZone => SelectHighestPriority(_storeZones);
        public double RemainingDuration => EnsureState().RemainingDuration;
        public bool AutomaticScan => _automaticScan;

        private void Awake()
        {
            EnsureState();
            Subscribe();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Update()
        {
            ClassificationState state = EnsureState();
            state.RefreshExpiry();
            if (!_automaticScan || _timeSource.IsPaused || _timeSource.ElapsedTime < _nextScanAt)
            {
                return;
            }

            _nextScanAt = _timeSource.ElapsedTime + _scanInterval;
            PerformScan(true);
        }

        private void OnDisable()
        {
            CloseClassificationIncident();
            Unsubscribe();
        }

        private void OnDestroy()
        {
            CloseClassificationIncident();
            Unsubscribe();
        }

        private void OnValidate()
        {
            _scanInterval = Mathf.Max(0.05f, _scanInterval);
            _interactionActivityDuration = Mathf.Max(0f, _interactionActivityDuration);
        }

        public void Configure(
            ClassificationDefinition unregisteredDefinition,
            PlayerMotor motor,
            PlayerCarryController carryController,
            PlayerInteractor interactor,
            StorePhaseDirector phaseDirector,
            ITimeSource timeSource = null,
            bool automaticScan = true)
        {
            CloseClassificationIncident();
            Unsubscribe();
            _unregisteredDefinition = unregisteredDefinition;
            _motor = motor;
            _carryController = carryController;
            _interactor = interactor;
            _phaseDirector = phaseDirector;
            _timeSource = timeSource ?? new UnityTimeSource();
            _automaticScan = automaticScan;
            _state = null;
            EnsureState();
            Subscribe();
            PerformScan(false);
        }

        public bool CanApplyClassification(ClassificationDefinition definition)
        {
            return definition != null &&
                (definition.Type == ClassificationType.Unregistered ||
                 definition.Type == ClassificationType.DisplayItem ||
                 definition.Type == ClassificationType.ReturnItem);
        }

        public bool TryApplyClassification(ClassificationDefinition definition)
        {
            if (!CanApplyClassification(definition))
            {
                return false;
            }

            bool changed = definition.Type == ClassificationType.Unregistered
                ? EnsureState().Clear()
                : EnsureState().TryApply(definition);
            PerformScan(true);
            return changed;
        }

        public bool ClearClassification()
        {
            bool changed = EnsureState().Clear();
            PerformScan(true);
            return changed;
        }

        public ClassificationScanResult PerformScan(bool publishAlert = true)
        {
            ClassificationState state = EnsureState();
            state.RefreshExpiry();
            AppliedClassification applied = state.Current;
            DisplayZone displayZone = ActiveDisplayZone;
            ReturnRoute returnRoute = ActiveReturnRoute;
            StorePhase phase = _phaseDirector == null
                ? StorePhase.Open
                : _phaseDirector.CurrentPhase;
            float speed = _motor == null ? 0f : _motor.PlanarVelocity.magnitude;
            bool grounded = _motor == null || _motor.IsGrounded;
            bool jumping = _motor != null &&
                (_motor.IsMantling || _motor.VerticalVelocity > 0.05f);
            bool interacting = _timeSource.ElapsedTime < _interactionActiveUntil;
            bool carrying = _carryController != null && _carryController.IsCarrying;
            bool hasActiveLabel = applied.IsUnregistered || !applied.IsExpiredAt(_timeSource.ElapsedTime);
            float suspicion = applied.Definition == null
                ? 12f
                : applied.Definition.InvalidSuspicionAmount;

            var context = new ClassificationScanContext(
                phase,
                applied.Type,
                applied.Category,
                hasActiveLabel,
                displayZone != null,
                displayZone == null
                    ? StoreMerchandiseCategory.None
                    : displayZone.AcceptedCategory,
                speed,
                displayZone == null ? 0f : displayZone.MaximumMovementSpeed,
                grounded,
                jumping,
                interacting,
                carrying,
                returnRoute != null,
                returnRoute != null && returnRoute.Accepts(applied.Type, applied.Category),
                suspicion);
            ClassificationScanResult result = ClassificationResolver.Resolve(context);
            bool changed = !ScanResultsEqual(CurrentScanResult, result);
            CurrentScanResult = result;
            if (publishAlert)
            {
                RouteAlert(result, phase);
            }
            if (changed)
            {
                ScanResultChanged?.Invoke(result);
            }

            return result;
        }

        public void EnterDisplayZone(DisplayZone zone)
        {
            if (zone != null && _displayZones.Add(zone))
            {
                ZonesChanged?.Invoke();
                PerformScan(true);
            }
        }

        public void ExitDisplayZone(DisplayZone zone)
        {
            if (zone != null && _displayZones.Remove(zone))
            {
                ZonesChanged?.Invoke();
                PerformScan(true);
            }
        }

        public void EnterReturnRoute(ReturnRoute route)
        {
            if (route != null && _returnRoutes.Add(route))
            {
                ZonesChanged?.Invoke();
                PerformScan(true);
            }
        }

        public void ExitReturnRoute(ReturnRoute route)
        {
            if (route != null && _returnRoutes.Remove(route))
            {
                ZonesChanged?.Invoke();
                PerformScan(true);
            }
        }

        public void EnterStoreZone(StoreZone zone)
        {
            StoreZone previous = ActiveStoreZone;
            if (zone != null && _storeZones.Add(zone))
            {
                HandleStoreZoneChanged(previous, ActiveStoreZone);
            }
        }

        public void ExitStoreZone(StoreZone zone)
        {
            StoreZone previous = ActiveStoreZone;
            if (zone != null && _storeZones.Remove(zone))
            {
                HandleStoreZoneChanged(previous, ActiveStoreZone);
            }
        }

        private ClassificationState EnsureState()
        {
            if (_state != null)
            {
                return _state;
            }

            _timeSource ??= new UnityTimeSource();
            _state = new ClassificationState(_timeSource, _unregisteredDefinition);
            _state.ClassificationChanged += HandleClassificationChanged;
            _state.ClassificationExpired += HandleClassificationExpired;
            _incidentSourceId = "classification_player_" + GetInstanceID();
            return _state;
        }

        private void Subscribe()
        {
            if (_subscribed)
            {
                return;
            }

            if (_interactor != null)
            {
                _interactor.InteractionPerformed += HandleInteractionPerformed;
            }
            if (_phaseDirector != null)
            {
                _phaseDirector.PhaseChanged += HandlePhaseChanged;
                _phaseDirector.PhaseReapplied += HandlePhaseReapplied;
            }
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            if (_interactor != null)
            {
                _interactor.InteractionPerformed -= HandleInteractionPerformed;
            }
            if (_phaseDirector != null)
            {
                _phaseDirector.PhaseChanged -= HandlePhaseChanged;
                _phaseDirector.PhaseReapplied -= HandlePhaseReapplied;
            }
            _subscribed = false;
        }

        private void HandleClassificationChanged(
            AppliedClassification previous,
            AppliedClassification current)
        {
            ClassificationChanged?.Invoke(previous, current);
        }

        private void HandleClassificationExpired(AppliedClassification expired)
        {
            ClassificationExpired?.Invoke(expired);
            PerformScan(true);
        }

        private void HandleInteractionPerformed(InteractableBehaviour target)
        {
            _interactionActiveUntil = _timeSource.ElapsedTime + _interactionActivityDuration;
            PerformScan(true);
        }

        private void HandlePhaseChanged(StorePhaseChange change)
        {
            PerformScan(true);
        }

        private void HandlePhaseReapplied(StoreClockSnapshot snapshot)
        {
            PerformScan(true);
        }

        private void HandleStoreZoneChanged(StoreZone previous, StoreZone current)
        {
            if (previous != current)
            {
                CloseClassificationIncident();
            }
            ZonesChanged?.Invoke();
            PerformScan(true);
        }

        private void RouteAlert(ClassificationScanResult result, StorePhase phase)
        {
            StoreZone zone = ActiveStoreZone;
            bool settlementActive = phase == StorePhase.Closed || phase == StorePhase.Settlement;
            if (zone == null || zone.AlertController == null || result.IsValid || !settlementActive)
            {
                CloseClassificationIncident();
                return;
            }

            if (_incidentZone != null && _incidentZone != zone)
            {
                CloseClassificationIncident();
            }

            _incidentZone = zone;
            zone.AlertController.OpenIncident(_incidentSourceId, result.SuspicionAmount);
        }

        private void CloseClassificationIncident()
        {
            if (_incidentZone != null && _incidentZone.AlertController != null &&
                _incidentZone.AlertController.IsIncidentOpen(_incidentSourceId))
            {
                _incidentZone.AlertController.CloseIncident(_incidentSourceId);
            }
            _incidentZone = null;
        }

        private static bool ScanResultsEqual(
            ClassificationScanResult left,
            ClassificationScanResult right)
        {
            return left.IsValid == right.IsValid &&
                left.DetectedClassification == right.DetectedClassification &&
                Mathf.Approximately(left.SuspicionAmount, right.SuspicionAmount) &&
                left.Destination == right.Destination &&
                left.FailureReasons == right.FailureReasons;
        }

        private static TZone SelectHighestPriority<TZone>(HashSet<TZone> zones)
            where TZone : UnityEngine.Object
        {
            TZone selected = null;
            int selectedPriority = int.MinValue;
            foreach (TZone zone in zones)
            {
                if (zone == null)
                {
                    continue;
                }

                int priority = zone switch
                {
                    DisplayZone display => display.Priority,
                    ReturnRoute route => route.Priority,
                    StoreZone store => store.Priority,
                    _ => 0
                };
                if (selected == null || priority > selectedPriority ||
                    (priority == selectedPriority && zone.GetInstanceID() < selected.GetInstanceID()))
                {
                    selected = zone;
                    selectedPriority = priority;
                }
            }
            return selected;
        }
    }
}
