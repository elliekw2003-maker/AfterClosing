using AfterClosing.Gameplay.Cameras;
using AfterClosing.Gameplay.Classification;
using AfterClosing.Gameplay.Input;
using AfterClosing.Gameplay.Interaction;
using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _inputReader;
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerCameraController _cameraController;
        [SerializeField] private PlayerInteractor _interactor;
        [SerializeField] private PlayerCarryController _carryController;
        [SerializeField] private LabelApplicator _labelApplicator;

        private bool _inputEnabled = true;

        public PlayerMotor Motor => _motor;

        public PlayerInteractor Interactor => _interactor;

        public bool IsInputEnabled => _inputEnabled;

        private void Update()
        {
            if (UnityEngine.Time.timeScale <= 0f)
            {
                return;
            }

            PlayerInputFrame frame = _inputEnabled && _inputReader != null
                ? _inputReader.ReadFrame()
                : default;
            Tick(frame, UnityEngine.Time.deltaTime);
        }

        public void Configure(
            PlayerInputReader inputReader,
            PlayerMotor motor,
            PlayerCameraController cameraController,
            PlayerInteractor interactor,
            PlayerCarryController carryController = null,
            LabelApplicator labelApplicator = null)
        {
            _inputReader = inputReader;
            _motor = motor;
            _cameraController = cameraController;
            _interactor = interactor;
            _carryController = carryController;
            _labelApplicator = labelApplicator;
        }

        public void Tick(PlayerInputFrame frame, float deltaTime)
        {
            if (_motor != null)
            {
                _motor.Tick(
                    frame.Move,
                    frame.SprintHeld,
                    frame.CrouchPressed,
                    frame.JumpPressed,
                    _cameraController == null ? null : _cameraController.MovementReference,
                    deltaTime);
            }

            if (_cameraController != null)
            {
                _cameraController.AddLookInput(frame.Look, frame.LookDeviceKind, deltaTime);
            }

            if (_interactor != null)
            {
                _interactor.Tick(frame.InteractPressed);
            }

            if (frame.CycleLabelPressed && _labelApplicator != null)
            {
                _labelApplicator.CycleSelection();
            }

            if (frame.ApplyLabelPressed && _labelApplicator != null)
            {
                _labelApplicator.TryApplySelected();
            }

            if (frame.DropPressed && _carryController != null)
            {
                _carryController.ReleaseCurrent();
            }
        }

        public void SetInputEnabled(bool isEnabled)
        {
            _inputEnabled = isEnabled;
        }

        public void SetMovementLocked(bool isLocked)
        {
            if (_motor != null)
            {
                _motor.SetMovementLocked(isLocked);
            }
        }

        public void SetLabelApplicator(LabelApplicator labelApplicator)
        {
            _labelApplicator = labelApplicator;
        }
    }
}
