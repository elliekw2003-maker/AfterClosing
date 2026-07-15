using System;
using AfterClosing.Core.State;
using AfterClosing.Gameplay.Interaction;
using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerCaptureController : MonoBehaviour
    {
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private PlayerCarryController _carryController;

        private PlayerCaptureStateMachine _stateMachine;
        private PlayerPackage _package;
        private TransportDestination _destination;
        private GameObject _captor;
        private Transform _originalParent;
        private bool _hasOriginalParentSnapshot;
        private ControlSnapshot _controlSnapshot;
        private bool _hasControlSnapshot;

        public event Action<PlayerCaptureStateChange> CaptureStateChanged;
        public event Action<GameObject> CaptureBegan;
        public event Action<PlayerPackage> PackageAttached;
        public event Action<Transform> TransitBegan;
        public event Action<TransportDestination> Delivered;
        public event Action<GameObject> RescueCompleted;

        public PlayerCaptureState State => EnsureStateMachine().CurrentState;

        public PlayerPackage CurrentPackage => _package;

        public TransportDestination CurrentDestination => _destination;

        public GameObject CurrentCaptor => _captor;

        public bool IsCaptured => State != PlayerCaptureState.Free;

        public bool CanBeRescued =>
            State == PlayerCaptureState.Packaged ||
            State == PlayerCaptureState.InTransit ||
            State == PlayerCaptureState.AwaitingRescue;

        public bool CanSignalTeam => IsCaptured;

        public Vector3 TeamSignalPosition => _package == null
            ? transform.position
            : _package.transform.position;

        private void Awake()
        {
            ResolveReferences();
            EnsureStateMachine();
        }

        private void OnDisable()
        {
            ResetCapture();
        }

        private void OnDestroy()
        {
            ResetCapture();
        }

        public void Configure(
            PlayerController playerController,
            PlayerMotor motor,
            PlayerInteractor interactor,
            PlayerCarryController carryController = null)
        {
            if (IsCaptured)
            {
                ResetCapture();
            }

            _playerController = playerController;
            _motor = motor;
            _interactor = interactor;
            _carryController = carryController;
            ResolveReferences();
            EnsureStateMachine();
        }

        public bool TryBeginCapture(GameObject captor)
        {
            if (captor == null)
            {
                return false;
            }

            if (State == PlayerCaptureState.BeingCaptured && _captor == captor)
            {
                return true;
            }

            if (State != PlayerCaptureState.Free ||
                !EnsureStateMachine().TryTransition(PlayerCaptureState.BeingCaptured))
            {
                return false;
            }

            ResolveReferences();
            _captor = captor;
            _originalParent = transform.parent;
            _hasOriginalParentSnapshot = true;
            CaptureAndLockControls();
            CaptureBegan?.Invoke(captor);
            return true;
        }

        public bool TryPackage(PlayerPackage package)
        {
            if (package == null)
            {
                return false;
            }

            if (State == PlayerCaptureState.Packaged && _package == package)
            {
                return true;
            }

            if (State != PlayerCaptureState.BeingCaptured || !package.CanAccept(this) ||
                !package.TrySeal(this))
            {
                return false;
            }

            if (!EnsureStateMachine().TryTransition(PlayerCaptureState.Packaged))
            {
                package.TryRelease(this);
                return false;
            }

            PackageAttached?.Invoke(package);
            return true;
        }

        public bool TryBeginTransit(Transform carrierAnchor)
        {
            if (State == PlayerCaptureState.InTransit)
            {
                return _package != null && _package.CarrierAnchor == carrierAnchor;
            }

            if (State != PlayerCaptureState.Packaged || _package == null ||
                !_package.AttachToCarrier(carrierAnchor))
            {
                return false;
            }

            if (!EnsureStateMachine().TryTransition(PlayerCaptureState.InTransit))
            {
                return false;
            }

            TransitBegan?.Invoke(carrierAnchor);
            return true;
        }

        public bool TryAwaitRescue(TransportDestination destination = null)
        {
            if (State == PlayerCaptureState.AwaitingRescue)
            {
                return _destination == destination;
            }

            if ((State != PlayerCaptureState.Packaged &&
                    State != PlayerCaptureState.InTransit) ||
                _package == null)
            {
                return false;
            }

            bool placedSafely = destination != null
                ? destination.TryAccept(_package)
                : State != PlayerCaptureState.InTransit ||
                    _package.DetachFromCarrier(
                        _package.transform.position,
                        _package.transform.rotation);
            if (!placedSafely)
            {
                return false;
            }

            if (!EnsureStateMachine().TryTransition(PlayerCaptureState.AwaitingRescue))
            {
                return false;
            }

            _destination = destination;
            if (destination != null)
            {
                Delivered?.Invoke(destination);
            }
            return true;
        }

        public bool TryDeliver(TransportDestination destination)
        {
            if (destination == null)
            {
                return false;
            }

            if (State == PlayerCaptureState.AwaitingRescue)
            {
                return _destination == destination &&
                    destination.Contains(_package);
            }

            if (State != PlayerCaptureState.InTransit || _package == null ||
                !destination.TryAccept(_package))
            {
                return false;
            }

            if (!EnsureStateMachine().TryTransition(PlayerCaptureState.AwaitingRescue))
            {
                return false;
            }

            _destination = destination;
            Delivered?.Invoke(destination);
            return true;
        }

        public bool TryRescue(GameObject rescuer)
        {
            if (rescuer == null || rescuer == gameObject || !CanBeRescued ||
                !EnsureStateMachine().TryTransition(PlayerCaptureState.Escaping))
            {
                return false;
            }

            PlayerPackage package = _package;
            if (package != null)
            {
                package.TryRelease(this);
            }
            else
            {
                DetachFromContainment();
            }

            if (!EnsureStateMachine().TryTransition(PlayerCaptureState.Rescued))
            {
                ResetCapture();
                return false;
            }

            RestoreControls();
            _captor = null;
            _destination = null;
            RescueCompleted?.Invoke(rescuer);
            return EnsureStateMachine().TryTransition(PlayerCaptureState.Free);
        }

        public void ResetCapture()
        {
            PlayerPackage package = _package;
            if (package != null)
            {
                package.TryRelease(this);
            }
            else
            {
                DetachFromContainment();
            }

            RestoreControls();
            _captor = null;
            _destination = null;
            EnsureStateMachine().ResetToFree();
        }

        internal void NotifyAttachedToPackage(PlayerPackage package, Transform anchor)
        {
            if (package == null || anchor == null)
            {
                return;
            }

            _package = package;
            if (_motor != null)
            {
                _motor.SetSimulationSuspended(true);
            }

            SyncToPackageAnchor(anchor);
        }

        internal void SyncToPackageAnchor(Transform anchor)
        {
            if (_package == null || anchor == null)
            {
                return;
            }

            transform.SetPositionAndRotation(anchor.position, anchor.rotation);
        }

        internal void NotifyDetachedFromPackage(PlayerPackage package, Transform releaseAnchor)
        {
            if (_package != package)
            {
                return;
            }

            _package = null;
            DetachFromContainment();
            if (releaseAnchor != null)
            {
                if (_motor != null)
                {
                    _motor.Teleport(releaseAnchor.position, releaseAnchor.rotation);
                }
                else
                {
                    transform.SetPositionAndRotation(
                        releaseAnchor.position,
                        releaseAnchor.rotation);
                }
            }
        }

        internal void NotifyPackageUnavailable(PlayerPackage package)
        {
            if (_package != package)
            {
                return;
            }

            _package = null;
            DetachFromContainment();
            RestoreControls();
            _captor = null;
            _destination = null;
            EnsureStateMachine().ResetToFree();
        }

        private PlayerCaptureStateMachine EnsureStateMachine()
        {
            if (_stateMachine != null)
            {
                return _stateMachine;
            }

            _stateMachine = new PlayerCaptureStateMachine();
            _stateMachine.StateChanged += change => CaptureStateChanged?.Invoke(change);
            return _stateMachine;
        }

        private void ResolveReferences()
        {
            if (_playerController == null)
            {
                _playerController = GetComponent<PlayerController>();
            }
            if (_motor == null)
            {
                _motor = _playerController == null
                    ? GetComponent<PlayerMotor>()
                    : _playerController.Motor;
            }
            if (_interactor == null)
            {
                _interactor = _playerController == null
                    ? GetComponent<PlayerInteractor>()
                    : _playerController.Interactor;
            }
            if (_carryController == null)
            {
                _carryController = GetComponent<PlayerCarryController>();
            }
        }

        private void CaptureAndLockControls()
        {
            if (!_hasControlSnapshot)
            {
                _controlSnapshot = new ControlSnapshot(
                    _playerController == null || _playerController.IsInputEnabled,
                    _motor != null && _motor.IsMovementLocked,
                    _motor != null && _motor.IsSimulationSuspended,
                    _interactor == null || _interactor.IsInteractionEnabled);
                _hasControlSnapshot = true;
            }

            _carryController?.ReleaseCurrent();
            _playerController?.SetInputEnabled(false);
            _motor?.SetMovementLocked(true);
            _interactor?.SetInteractionEnabled(false);
        }

        private void RestoreControls()
        {
            if (!_hasControlSnapshot)
            {
                return;
            }

            _motor?.SetSimulationSuspended(_controlSnapshot.SimulationSuspended);
            _motor?.SetMovementLocked(_controlSnapshot.MovementLocked);
            _interactor?.SetInteractionEnabled(_controlSnapshot.InteractionEnabled);
            _playerController?.SetInputEnabled(_controlSnapshot.InputEnabled);
            _hasControlSnapshot = false;
        }

        private void DetachFromContainment()
        {
            if (!_hasOriginalParentSnapshot)
            {
                return;
            }

            if (transform.parent != _originalParent)
            {
                transform.SetParent(_originalParent, true);
            }
            _originalParent = null;
            _hasOriginalParentSnapshot = false;
        }

        private readonly struct ControlSnapshot
        {
            public ControlSnapshot(
                bool inputEnabled,
                bool movementLocked,
                bool simulationSuspended,
                bool interactionEnabled)
            {
                InputEnabled = inputEnabled;
                MovementLocked = movementLocked;
                SimulationSuspended = simulationSuspended;
                InteractionEnabled = interactionEnabled;
            }

            public bool InputEnabled { get; }
            public bool MovementLocked { get; }
            public bool SimulationSuspended { get; }
            public bool InteractionEnabled { get; }
        }
    }
}
