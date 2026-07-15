using System;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    [DisallowMultipleComponent]
    public sealed class StoreDevicePhaseBinding : MonoBehaviour
    {
        [SerializeField] private StoreScheduleEventDispatcher _dispatcher;
        [SerializeField] private string _channel = string.Empty;
        [SerializeField] private GameObject[] _targets = Array.Empty<GameObject>();

        private StoreScheduleEventDispatcher _subscribedDispatcher;

        public event Action<bool> StateChanged;

        public bool IsActive { get; private set; }
        public string Channel => _channel;

        private void OnEnable()
        {
            Subscribe();
            if (Application.isPlaying)
            {
                ApplyCurrentState();
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        public void Configure(
            StoreScheduleEventDispatcher dispatcher,
            string channel,
            params GameObject[] targets)
        {
            if (dispatcher == null)
            {
                throw new ArgumentNullException(nameof(dispatcher));
            }

            Unsubscribe();
            _dispatcher = dispatcher;
            _channel = channel == null ? string.Empty : channel.Trim();
            _targets = targets ?? Array.Empty<GameObject>();
            ValidateTargets();
            Subscribe();

            if (Application.isPlaying)
            {
                ApplyCurrentState();
            }
        }

        public void ApplyCurrentState()
        {
            bool active;
            ApplyState(_dispatcher != null && _dispatcher.TryGetDeviceState(_channel, out active)
                ? active
                : false);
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
            if (cue != null && string.Equals(cue.Channel, _channel, StringComparison.Ordinal))
            {
                ApplyState(cue.Active);
            }
        }

        private void ApplyState(bool active)
        {
            IsActive = active;
            for (int i = 0; i < _targets.Length; i++)
            {
                GameObject target = _targets[i];
                if (target != null && target.activeSelf != active)
                {
                    target.SetActive(active);
                }
            }

            StateChanged?.Invoke(active);
        }

        private void ValidateTargets()
        {
            for (int i = 0; i < _targets.Length; i++)
            {
                GameObject target = _targets[i];
                if (target != null &&
                    (target == gameObject || transform.IsChildOf(target.transform)))
                {
                    throw new InvalidOperationException(
                        "A StoreDevicePhaseBinding cannot disable itself or one of its ancestors.");
                }
            }
        }
    }
}
