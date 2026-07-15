using System;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    public sealed class StaffDoorController : MonoBehaviour
    {
        [SerializeField] private StoreScheduleEventDispatcher _dispatcher;
        [SerializeField] private string _deviceChannel = StoreScheduleChannels.StaffDoor;
        [SerializeField] private Transform _doorPanel;
        [SerializeField] private Vector3 _closedLocalPosition;
        [SerializeField] private Vector3 _openLocalPosition = new Vector3(0f, 3.4f, 0f);
        [SerializeField, Min(0.01f)] private float _transitionDuration = 1.25f;

        private StoreScheduleEventDispatcher _subscribedDispatcher;
        private Vector3 _transitionStart;
        private Vector3 _transitionTarget;
        private float _transitionElapsed;
        private bool _isTransitioning;
        private bool _targetOpen;

        public bool IsOpen => _targetOpen && !_isTransitioning;
        public bool TargetOpen => _targetOpen;
        public Transform DoorPanel => _doorPanel;

        private void OnEnable()
        {
            Subscribe();
            if (Application.isPlaying)
            {
                bool open;
                ApplyImmediate(_dispatcher != null &&
                               _dispatcher.TryGetDeviceState(_deviceChannel, out open) && open);
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnValidate()
        {
            _transitionDuration = Mathf.Max(0.01f, _transitionDuration);
        }

        public void Configure(
            StoreScheduleEventDispatcher dispatcher,
            Transform doorPanel,
            Vector3 closedLocalPosition,
            Vector3 openLocalPosition,
            float transitionDuration,
            string deviceChannel = StoreScheduleChannels.StaffDoor)
        {
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            if (doorPanel == null)
            {
                throw new ArgumentNullException(nameof(doorPanel));
            }

            Unsubscribe();
            _dispatcher = dispatcher;
            _doorPanel = doorPanel;
            _closedLocalPosition = closedLocalPosition;
            _openLocalPosition = openLocalPosition;
            _transitionDuration = Mathf.Max(0.01f, transitionDuration);
            _deviceChannel = deviceChannel == null ? string.Empty : deviceChannel.Trim();
            Subscribe();
        }

        public void Tick(float deltaTime)
        {
            if (!_isTransitioning || _doorPanel == null || deltaTime <= 0f)
            {
                return;
            }

            _transitionElapsed += deltaTime;
            float normalized = Mathf.Clamp01(_transitionElapsed / _transitionDuration);
            float eased = normalized * normalized * (3f - 2f * normalized);
            _doorPanel.localPosition = Vector3.Lerp(_transitionStart, _transitionTarget, eased);
            if (normalized >= 1f)
            {
                _doorPanel.localPosition = _transitionTarget;
                _isTransitioning = false;
            }
        }

        public void CompleteTransition()
        {
            if (_doorPanel == null)
            {
                return;
            }

            _doorPanel.localPosition = _targetOpen ? _openLocalPosition : _closedLocalPosition;
            _transitionElapsed = _transitionDuration;
            _isTransitioning = false;
        }

        public void ApplyImmediate(bool open)
        {
            _targetOpen = open;
            _isTransitioning = false;
            _transitionElapsed = 0f;
            if (_doorPanel != null)
            {
                _doorPanel.localPosition = open ? _openLocalPosition : _closedLocalPosition;
            }
        }

        private void BeginTransition(bool open)
        {
            _targetOpen = open;
            if (_doorPanel == null)
            {
                _isTransitioning = false;
                return;
            }

            _transitionStart = _doorPanel.localPosition;
            _transitionTarget = open ? _openLocalPosition : _closedLocalPosition;
            _transitionElapsed = 0f;
            _isTransitioning = true;
        }

        private void Subscribe()
        {
            if (!isActiveAndEnabled || _dispatcher == null ||
                _subscribedDispatcher == _dispatcher)
            {
                return;
            }

            Unsubscribe();
            _dispatcher.DeviceCueTriggered += HandleDeviceCue;
            _subscribedDispatcher = _dispatcher;
        }

        private void Unsubscribe()
        {
            if (_subscribedDispatcher == null)
            {
                return;
            }

            _subscribedDispatcher.DeviceCueTriggered -= HandleDeviceCue;
            _subscribedDispatcher = null;
        }

        private void HandleDeviceCue(StoreDeviceCueDefinition cue)
        {
            if (cue != null &&
                string.Equals(cue.Channel, _deviceChannel, StringComparison.Ordinal))
            {
                BeginTransition(cue.Active);
            }
        }
    }
}
