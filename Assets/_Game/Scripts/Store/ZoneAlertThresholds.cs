using System;
using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Store
{
    public readonly struct ZoneAlertThresholds
    {
        public ZoneAlertThresholds(
            float verification,
            float aisleLockdown,
            float inventoryMismatch,
            float fullSettlement,
            float hysteresis)
        {
            ValidateFinite(verification, nameof(verification));
            ValidateFinite(aisleLockdown, nameof(aisleLockdown));
            ValidateFinite(inventoryMismatch, nameof(inventoryMismatch));
            ValidateFinite(fullSettlement, nameof(fullSettlement));
            ValidateFinite(hysteresis, nameof(hysteresis));
            if (verification <= 0f ||
                aisleLockdown <= verification ||
                inventoryMismatch <= aisleLockdown ||
                fullSettlement <= inventoryMismatch)
            {
                throw new ArgumentException(
                    "Alert thresholds must be positive and strictly increasing.");
            }

            float smallestGap = Math.Min(
                verification,
                Math.Min(
                    aisleLockdown - verification,
                    Math.Min(
                        inventoryMismatch - aisleLockdown,
                        fullSettlement - inventoryMismatch)));
            if (hysteresis < 0f || hysteresis >= smallestGap)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(hysteresis),
                    hysteresis,
                    "Hysteresis must be non-negative and smaller than every threshold gap.");
            }

            Verification = verification;
            AisleLockdown = aisleLockdown;
            InventoryMismatch = inventoryMismatch;
            FullSettlement = fullSettlement;
            Hysteresis = hysteresis;
        }

        public float Verification { get; }

        public float AisleLockdown { get; }

        public float InventoryMismatch { get; }

        public float FullSettlement { get; }

        public float Hysteresis { get; }

        public bool IsValid => Verification > 0f &&
            AisleLockdown > Verification &&
            InventoryMismatch > AisleLockdown &&
            FullSettlement > InventoryMismatch &&
            Hysteresis >= 0f &&
            Hysteresis < Verification &&
            Hysteresis < AisleLockdown - Verification &&
            Hysteresis < InventoryMismatch - AisleLockdown &&
            Hysteresis < FullSettlement - InventoryMismatch;

        public AlertLevel Resolve(float score, AlertLevel currentLevel)
        {
            EnsureValid();
            ValidateFinite(score, nameof(score));
            if (score < 0f)
            {
                score = 0f;
            }
            if (!Enum.IsDefined(typeof(AlertLevel), currentLevel))
            {
                throw new ArgumentOutOfRangeException(nameof(currentLevel), currentLevel, null);
            }

            AlertLevel resolved = currentLevel;
            while (resolved < AlertLevel.FullSettlement &&
                score >= GetEntryThreshold((AlertLevel)((int)resolved + 1)))
            {
                resolved = (AlertLevel)((int)resolved + 1);
            }

            while (resolved > AlertLevel.Clear &&
                score < GetEntryThreshold(resolved) - Hysteresis)
            {
                resolved = (AlertLevel)((int)resolved - 1);
            }

            return resolved;
        }

        public float GetEntryThreshold(AlertLevel level)
        {
            EnsureValid();
            switch (level)
            {
                case AlertLevel.Clear:
                    return 0f;
                case AlertLevel.Verification:
                    return Verification;
                case AlertLevel.AisleLockdown:
                    return AisleLockdown;
                case AlertLevel.InventoryMismatch:
                    return InventoryMismatch;
                case AlertLevel.FullSettlement:
                    return FullSettlement;
                default:
                    throw new ArgumentOutOfRangeException(nameof(level), level, null);
            }
        }

        private void EnsureValid()
        {
            if (!IsValid)
            {
                throw new InvalidOperationException(
                    "Alert thresholds must be initialized with the validated constructor.");
            }
        }

        private static void ValidateFinite(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Alert values must be finite.");
            }
        }
    }
}
