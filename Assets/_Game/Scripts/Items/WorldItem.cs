using System;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Items
{
    [DisallowMultipleComponent]
    public sealed class WorldItem : MonoBehaviour
    {
        [SerializeField] private string _instanceId = string.Empty;
        [SerializeField] private ItemDefinition _definition;
        [SerializeField] private ItemLifecycleState _lifecycleState = ItemLifecycleState.Loose;
        [SerializeField] private string _locationId = string.Empty;

        public event Action<ItemLifecycleState, ItemLifecycleState> LifecycleStateChanged;

        public string InstanceId
        {
            get
            {
                EnsureInstanceId();
                return _instanceId;
            }
        }

        public ItemDefinition Definition => _definition;
        public ItemLifecycleState LifecycleState => _lifecycleState;
        public string LocationId => _locationId;
        public bool IsInstalled => _lifecycleState == ItemLifecycleState.Installed;

        private void Awake()
        {
            EnsureInstanceId();
        }

        private void OnValidate()
        {
            _instanceId = SanitizeId(_instanceId);
            _locationId = SanitizeId(_locationId);
        }

        public void Configure(
            ItemDefinition definition,
            ItemLifecycleState lifecycleState,
            string locationId = "",
            string instanceId = null)
        {
            _definition = definition;
            _lifecycleState = lifecycleState;
            _locationId = SanitizeId(locationId);
            if (instanceId != null)
            {
                AssignInstanceId(instanceId);
            }
        }

        public void AssignInstanceId(string instanceId)
        {
            string sanitizedId = SanitizeId(instanceId);
            if (!string.IsNullOrEmpty(sanitizedId))
            {
                _instanceId = sanitizedId;
                return;
            }

            EnsureInstanceId();
        }

        public bool TrySetLifecycleState(ItemLifecycleState nextState, string locationId = null)
        {
            if (_lifecycleState == ItemLifecycleState.Installed &&
                nextState != ItemLifecycleState.Installed)
            {
                return false;
            }

            if (locationId != null)
            {
                _locationId = locationId.Trim();
            }

            if (_lifecycleState == nextState)
            {
                return true;
            }

            ItemLifecycleState previous = _lifecycleState;
            _lifecycleState = nextState;
            LifecycleStateChanged?.Invoke(previous, nextState);
            return true;
        }

        private void EnsureInstanceId()
        {
            _instanceId = SanitizeId(_instanceId);
            if (string.IsNullOrEmpty(_instanceId))
            {
                _instanceId = Guid.NewGuid().ToString("N");
            }
        }

        private static string SanitizeId(string value)
        {
            return (value ?? string.Empty).Trim();
        }
    }
}
