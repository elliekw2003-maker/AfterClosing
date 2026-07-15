using System;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    public sealed class ScriptedStoreTrafficEvent : MonoBehaviour
    {
        [SerializeField] private StoreScheduleEventDispatcher _dispatcher;
        [SerializeField] private StorePhaseDirector _director;
        [SerializeField] private string _deviceChannel = string.Empty;
        [SerializeField] private Transform _payload;
        [SerializeField] private Vector3 _startPosition;
        [SerializeField] private Vector3 _endPosition;
        [SerializeField, Min(0f)] private float _initialDelay = 3f;
        [SerializeField, Min(0.05f)] private float _travelDuration = 2f;
        [SerializeField, Min(0.05f)] private float _openRepeatDelay = 7f;
        [SerializeField, Min(0.05f)] private float _warningRepeatDelay = 12f;

        private StoreScheduleEventDispatcher _subscribedDispatcher;
        private float _countdown;
        private float _travelElapsed;
        private bool _trafficEnabled;
        private bool _isPassing;

        public event Action PassWarning;
        public event Action PassStarted;
        public event Action PassCompleted;

        public bool IsTrafficEnabled => _trafficEnabled;
        public bool IsPassing => _isPassing;
        public string DeviceChannel => _deviceChannel;
        public Transform Payload => _payload;

        private void OnEnable()
        {
            Subscribe();
            if (Application.isPlaying)
            {
                bool active;
                SetTrafficEnabled(
                    _dispatcher != null &&
                    _dispatcher.TryGetDeviceState(_deviceChannel, out active) && active,
                    true);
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
            _initialDelay = Mathf.Max(0f, _initialDelay);
            _travelDuration = Mathf.Max(0.05f, _travelDuration);
            _openRepeatDelay = Mathf.Max(0.05f, _openRepeatDelay);
            _warningRepeatDelay = Mathf.Max(0.05f, _warningRepeatDelay);
        }

        public void Configure(
            StoreScheduleEventDispatcher dispatcher,
            StorePhaseDirector director,
            string deviceChannel,
            Transform payload,
            Vector3 startPosition,
            Vector3 endPosition,
            float initialDelay,
            float travelDuration,
            float openRepeatDelay,
            float warningRepeatDelay)
        {
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            if (director == null)
            {
                throw new ArgumentNullException(nameof(director));
            }

            if (payload == null)
            {
                throw new ArgumentNullException(nameof(payload));
            }

            Unsubscribe();
            _dispatcher = dispatcher;
            _director = director;
            _deviceChannel = deviceChannel == null ? string.Empty : deviceChannel.Trim();
            _payload = payload;
            _startPosition = startPosition;
            _endPosition = endPosition;
            _initialDelay = Mathf.Max(0f, initialDelay);
            _travelDuration = Mathf.Max(0.05f, travelDuration);
            _openRepeatDelay = Mathf.Max(0.05f, openRepeatDelay);
            _warningRepeatDelay = Mathf.Max(0.05f, warningRepeatDelay);
            ResetPass(true);
            Subscribe();
        }

        public void Tick(float deltaTime)
        {
            if (!_trafficEnabled || _payload == null || deltaTime <= 0f)
            {
                return;
            }

            if (_isPassing)
            {
                _travelElapsed += deltaTime;
                float normalized = Mathf.Clamp01(_travelElapsed / _travelDuration);
                float eased = normalized * normalized * (3f - 2f * normalized);
                _payload.position = Vector3.Lerp(_startPosition, _endPosition, eased);
                if (normalized >= 1f)
                {
                    CompletePass();
                }

                return;
            }

            float previousCountdown = _countdown;
            _countdown -= deltaTime;
            if (previousCountdown > 0.75f && _countdown <= 0.75f)
            {
                PassWarning?.Invoke();
            }

            if (_countdown <= 0f)
            {
                BeginPass();
            }
        }

        public void ResetPass(bool hidePayload)
        {
            _isPassing = false;
            _travelElapsed = 0f;
            _countdown = _initialDelay;
            if (_payload != null)
            {
                _payload.position = _startPosition;
                if (hidePayload)
                {
                    _payload.gameObject.SetActive(false);
                }
            }
        }

        public void SetTrafficEnabled(bool active, bool resetTimer)
        {
            _trafficEnabled = active;
            if (!active)
            {
                ResetPass(true);
                return;
            }

            if (resetTimer)
            {
                ResetPass(true);
            }
        }

        private void BeginPass()
        {
            _isPassing = true;
            _travelElapsed = 0f;
            _payload.position = _startPosition;
            _payload.gameObject.SetActive(true);
            PassStarted?.Invoke();
        }

        private void CompletePass()
        {
            _isPassing = false;
            _travelElapsed = 0f;
            _payload.position = _endPosition;
            _payload.gameObject.SetActive(false);
            _countdown = _director != null &&
                         _director.CurrentPhase == StorePhase.ClosingWarning
                ? _warningRepeatDelay
                : _openRepeatDelay;
            PassCompleted?.Invoke();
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
                SetTrafficEnabled(cue.Active, true);
            }
        }
    }
}
