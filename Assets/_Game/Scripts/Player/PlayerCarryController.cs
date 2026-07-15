using System;
using AfterClosing.Gameplay.Items;
using UnityEngine;

namespace AfterClosing.Gameplay.Player
{
    [DisallowMultipleComponent]
    public sealed class PlayerCarryController : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private Transform _carryAnchor;
        [SerializeField, Min(0.5f)] private float _maximumTetherDistance = 3.25f;

        public event Action<CarryHandle> CarryStateChanged;

        public CarryHandle CurrentHandle { get; private set; }
        public CarryableObject CurrentCarryable => CurrentHandle == null
            ? null
            : CurrentHandle.Owner;
        public bool IsCarrying => CurrentHandle != null;
        public Vector3 CarryAnchorPosition => _carryAnchor == null
            ? transform.position + transform.forward + Vector3.up
            : _carryAnchor.position;
        public Quaternion CarryAnchorRotation => _carryAnchor == null
            ? transform.rotation
            : _carryAnchor.rotation;
        public float MaximumTetherDistance => _maximumTetherDistance;

        private void FixedUpdate()
        {
            ValidateTether();
        }

        private void OnDisable()
        {
            ReleaseCurrent();
        }

        private void OnDestroy()
        {
            ReleaseCurrent();
        }

        private void OnValidate()
        {
            _maximumTetherDistance = Mathf.Max(0.5f, _maximumTetherDistance);
        }

        public void Configure(
            PlayerMotor motor,
            Transform carryAnchor,
            float maximumTetherDistance = 3.25f)
        {
            _motor = motor;
            _carryAnchor = carryAnchor;
            _maximumTetherDistance = Mathf.Max(0.5f, maximumTetherDistance);
            RefreshMovementSpeed();
        }

        public bool TryGrab(CarryHandle handle)
        {
            if (handle == null || CurrentHandle != null || handle.Owner == null)
            {
                return false;
            }

            if (!handle.Owner.TryClaimHandle(handle, this))
            {
                return false;
            }

            CurrentHandle = handle;
            RefreshMovementSpeed();
            CarryStateChanged?.Invoke(CurrentHandle);
            return true;
        }

        public bool ReleaseCurrent()
        {
            CarryHandle previous = CurrentHandle;
            if (previous == null)
            {
                RefreshMovementSpeed();
                return false;
            }

            CurrentHandle = null;
            if (previous.Owner != null)
            {
                previous.Owner.ReleaseHandle(previous, this);
            }
            else
            {
                previous.ClearOccupant(this);
            }

            RefreshMovementSpeed();
            CarryStateChanged?.Invoke(null);
            return true;
        }

        public bool ValidateTether()
        {
            if (CurrentHandle == null)
            {
                return true;
            }

            float maximumDistanceSqr = _maximumTetherDistance * _maximumTetherDistance;
            if ((CarryAnchorPosition - CurrentHandle.transform.position).sqrMagnitude <=
                maximumDistanceSqr)
            {
                return true;
            }

            ReleaseCurrent();
            return false;
        }

        internal void NotifyReleasedByCarryable(CarryHandle handle)
        {
            if (CurrentHandle != handle)
            {
                return;
            }

            CurrentHandle = null;
            RefreshMovementSpeed();
            CarryStateChanged?.Invoke(null);
        }

        internal void NotifyCarrierCountChanged()
        {
            RefreshMovementSpeed();
            CarryStateChanged?.Invoke(CurrentHandle);
        }

        private void RefreshMovementSpeed()
        {
            if (_motor == null)
            {
                return;
            }

            float multiplier = CurrentCarryable == null
                ? 1f
                : CurrentCarryable.GetMovementMultiplierForCurrentCarriers();
            _motor.SetExternalSpeedMultiplier(multiplier);
        }
    }
}
