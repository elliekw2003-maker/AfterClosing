using System;
using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class TransportDestination : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Stable data identifier. Do not derive gameplay identity from the GameObject name.")]
        private string _destinationId;

        [SerializeField]
        [Tooltip("Anchor used to place a delivered package.")]
        private Transform _arrivalAnchor;

        public event Action<PlayerPackage> PackageArrived;

        public string DestinationId => _destinationId;

        public Transform ArrivalAnchor => _arrivalAnchor == null
            ? transform
            : _arrivalAnchor;

        private void Awake()
        {
            EnsureStableId();
        }

        private void OnValidate()
        {
            _destinationId = string.IsNullOrWhiteSpace(_destinationId)
                ? string.Empty
                : _destinationId.Trim();
            EnsureStableId();
        }

        public void Configure(string destinationId, Transform arrivalAnchor)
        {
            _destinationId = string.IsNullOrWhiteSpace(destinationId)
                ? Guid.NewGuid().ToString("N")
                : destinationId.Trim();
            _arrivalAnchor = arrivalAnchor;
        }

        public bool TryAccept(PlayerPackage package)
        {
            if (package == null || !package.PlaceAt(ArrivalAnchor))
            {
                return false;
            }

            PackageArrived?.Invoke(package);
            return true;
        }

        public bool Contains(PlayerPackage package)
        {
            return package != null && package.transform.parent == ArrivalAnchor;
        }

        private void EnsureStableId()
        {
            if (string.IsNullOrWhiteSpace(_destinationId))
            {
                _destinationId = Guid.NewGuid().ToString("N");
            }
        }
    }
}
