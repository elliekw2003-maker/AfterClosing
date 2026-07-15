using UnityEngine;
using UnityEngine.InputSystem;

namespace AfterClosing.Gameplay.Input
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerInput))]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("PlayerInput that owns this player's private action set.")]
        private PlayerInput _playerInput;

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _jumpAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _interactAction;
        private InputAction _dropAction;
        private InputAction _cycleLabelAction;
        private InputAction _applyLabelAction;
        private bool _isReady;

        public bool IsReady => _isReady;

        private void Reset()
        {
            _playerInput = GetComponent<PlayerInput>();
        }

        private void Awake()
        {
            if (_playerInput == null)
            {
                _playerInput = GetComponent<PlayerInput>();
            }

            CacheActions();
        }

        public void Configure(PlayerInput playerInput)
        {
            _playerInput = playerInput;
            CacheActions();
        }

        public PlayerInputFrame ReadFrame()
        {
            if (!_isReady || !isActiveAndEnabled)
            {
                return default;
            }

            LookInputDeviceKind lookDeviceKind = LookInputDeviceKind.Unknown;
            if (_lookAction.activeControl != null)
            {
                lookDeviceKind = _lookAction.activeControl.device is Pointer
                    ? LookInputDeviceKind.PointerDelta
                    : LookInputDeviceKind.Stick;
            }

            return new PlayerInputFrame(
                _moveAction.ReadValue<Vector2>(),
                _lookAction.ReadValue<Vector2>(),
                _jumpAction.WasPressedThisFrame(),
                _sprintAction.IsPressed(),
                _crouchAction.WasPressedThisFrame(),
                _interactAction.WasPressedThisFrame(),
                _dropAction.WasPressedThisFrame(),
                _cycleLabelAction.WasPressedThisFrame(),
                _applyLabelAction.WasPressedThisFrame(),
                lookDeviceKind);
        }

        private void CacheActions()
        {
            _isReady = false;
            if (_playerInput == null || _playerInput.actions == null)
            {
                return;
            }

            InputActionMap map = _playerInput.actions.FindActionMap(
                AfterClosingInputNames.GameplayMap,
                false);
            if (map == null)
            {
                Debug.LogError(
                    "[After Closing] The Gameplay input action map is missing.",
                    this);
                return;
            }

            _moveAction = map.FindAction(AfterClosingInputNames.Move, false);
            _lookAction = map.FindAction(AfterClosingInputNames.Look, false);
            _jumpAction = map.FindAction(AfterClosingInputNames.Jump, false);
            _sprintAction = map.FindAction(AfterClosingInputNames.Sprint, false);
            _crouchAction = map.FindAction(AfterClosingInputNames.Crouch, false);
            _interactAction = map.FindAction(AfterClosingInputNames.Interact, false);
            _dropAction = map.FindAction(AfterClosingInputNames.Drop, false);
            _cycleLabelAction = map.FindAction(AfterClosingInputNames.CycleLabel, false);
            _applyLabelAction = map.FindAction(AfterClosingInputNames.ApplyLabel, false);

            _isReady = _moveAction != null &&
                _lookAction != null &&
                _jumpAction != null &&
                _sprintAction != null &&
                _crouchAction != null &&
                _interactAction != null &&
                _dropAction != null &&
                _cycleLabelAction != null &&
                _applyLabelAction != null;

            if (!_isReady)
            {
                Debug.LogError(
                    "[After Closing] One or more required Gameplay actions are missing.",
                    this);
            }
        }
    }
}
