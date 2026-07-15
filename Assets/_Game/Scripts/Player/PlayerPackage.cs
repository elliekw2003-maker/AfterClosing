using System;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerPackage : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Anchor that keeps the packaged player's active representation camera-safe.")]
        private Transform _occupantAnchor;

        [SerializeField]
        [Tooltip("Safe world-space exit used before captured controls are restored.")]
        private Transform _releaseAnchor;

        public event Action<PlayerCaptureController> OccupantSealed;
        public event Action<PlayerCaptureController> OccupantReleased;

        public PlayerCaptureController Occupant { get; private set; }

        public Transform OccupantAnchor => _occupantAnchor == null
            ? transform
            : _occupantAnchor;

        public Transform ReleaseAnchor => _releaseAnchor == null
            ? OccupantAnchor
            : _releaseAnchor;

        public Transform CarrierAnchor { get; private set; }

        public bool HasConfiguredOccupantAnchor => _occupantAnchor != null;

        public bool HasConfiguredReleaseAnchor => _releaseAnchor != null;

        public bool IsOccupied => Occupant != null;

        public bool IsSealed => IsOccupied;

        private void OnDisable()
        {
            ReleaseForCleanup();
        }

        private void OnDestroy()
        {
            ReleaseForCleanup();
        }

        private void LateUpdate()
        {
            SyncOccupantToAnchor();
        }

        public void Configure(Transform occupantAnchor, Transform releaseAnchor = null)
        {
            _occupantAnchor = occupantAnchor;
            _releaseAnchor = releaseAnchor;
        }

        public bool CanAccept(PlayerCaptureController occupant)
        {
            return occupant != null &&
                (Occupant == occupant ||
                    (Occupant == null &&
                        occupant.State == PlayerCaptureState.BeingCaptured));
        }

        public bool TrySeal(PlayerCaptureController occupant)
        {
            if (!CanAccept(occupant))
            {
                return false;
            }

            if (Occupant == occupant)
            {
                return true;
            }

            Occupant = occupant;
            occupant.NotifyAttachedToPackage(this, OccupantAnchor);
            SyncOccupantToAnchor();
            OccupantSealed?.Invoke(occupant);
            return true;
        }

        public bool TryRelease(PlayerCaptureController occupant)
        {
            if (occupant == null || Occupant != occupant)
            {
                return false;
            }

            Occupant = null;
            occupant.NotifyDetachedFromPackage(this, ReleaseAnchor);
            OccupantReleased?.Invoke(occupant);
            return true;
        }

        public bool AttachToCarrier(Transform carrierAnchor)
        {
            if (!IsOccupied || carrierAnchor == null)
            {
                return false;
            }

            if (CarrierAnchor == carrierAnchor && transform.parent == carrierAnchor)
            {
                return true;
            }

            CarrierAnchor = carrierAnchor;
            transform.SetParent(carrierAnchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            SyncOccupantToAnchor();
            return true;
        }

        public bool PlaceAt(Transform arrivalAnchor)
        {
            if (!IsOccupied || arrivalAnchor == null)
            {
                return false;
            }

            CarrierAnchor = null;
            transform.SetParent(arrivalAnchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            SyncOccupantToAnchor();
            return true;
        }

        public bool DetachFromCarrier(Vector3 worldPosition, Quaternion worldRotation)
        {
            if (!IsOccupied)
            {
                return false;
            }

            CarrierAnchor = null;
            transform.SetParent(null, true);
            transform.SetPositionAndRotation(worldPosition, worldRotation);
            SyncOccupantToAnchor();
            return true;
        }

        private void SyncOccupantToAnchor()
        {
            Occupant?.SyncToPackageAnchor(OccupantAnchor);
        }

        private void ReleaseForCleanup()
        {
            PlayerCaptureController occupant = Occupant;
            if (occupant == null)
            {
                return;
            }

            Occupant = null;
            occupant.NotifyPackageUnavailable(this);
            OccupantReleased?.Invoke(occupant);
        }
    }
}
