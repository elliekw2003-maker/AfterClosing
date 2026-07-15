using System;
using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Classification
{
    public readonly struct ClassificationScanContext
    {
        public ClassificationScanContext(
            StorePhase storePhase,
            ClassificationType appliedClassificationType,
            StoreMerchandiseCategory appliedCategory,
            bool hasActiveLabel,
            bool isInsideDisplayZone,
            StoreMerchandiseCategory displayZoneCategory,
            float movementSpeed,
            float maximumDisplayMovementSpeed,
            bool isGrounded,
            bool isJumping,
            bool isInteracting,
            bool isCarrying,
            bool isInsideReturnRoute,
            bool returnRouteAcceptsClassification,
            float invalidSuspicionAmount)
        {
            ValidateFiniteNonNegative(movementSpeed, nameof(movementSpeed));
            ValidateFiniteNonNegative(
                maximumDisplayMovementSpeed,
                nameof(maximumDisplayMovementSpeed));
            ValidateFiniteNonNegative(
                invalidSuspicionAmount,
                nameof(invalidSuspicionAmount));

            StorePhase = storePhase;
            AppliedClassificationType = appliedClassificationType;
            AppliedCategory = appliedCategory;
            HasActiveLabel = hasActiveLabel;
            IsInsideDisplayZone = isInsideDisplayZone;
            DisplayZoneCategory = displayZoneCategory;
            MovementSpeed = movementSpeed;
            MaximumDisplayMovementSpeed = maximumDisplayMovementSpeed;
            IsGrounded = isGrounded;
            IsJumping = isJumping;
            IsInteracting = isInteracting;
            IsCarrying = isCarrying;
            IsInsideReturnRoute = isInsideReturnRoute;
            ReturnRouteAcceptsClassification = returnRouteAcceptsClassification;
            InvalidSuspicionAmount = invalidSuspicionAmount;
        }

        public StorePhase StorePhase { get; }

        public ClassificationType AppliedClassificationType { get; }

        public StoreMerchandiseCategory AppliedCategory { get; }

        public bool HasActiveLabel { get; }

        public bool IsInsideDisplayZone { get; }

        public StoreMerchandiseCategory DisplayZoneCategory { get; }

        public float MovementSpeed { get; }

        public float MaximumDisplayMovementSpeed { get; }

        public bool IsGrounded { get; }

        public bool IsJumping { get; }

        public bool IsInteracting { get; }

        public bool IsCarrying { get; }

        public bool IsInsideReturnRoute { get; }

        public bool ReturnRouteAcceptsClassification { get; }

        public float InvalidSuspicionAmount { get; }

        private static void ValidateFiniteNonNegative(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Classification scan values must be finite and non-negative.");
            }
        }
    }
}
