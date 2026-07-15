using System;
using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Classification
{
    public readonly struct ClassificationScanResult
    {
        public ClassificationScanResult(
            bool isValid,
            ClassificationType detectedClassification,
            float suspicionAmount,
            ClassificationDestinationType destination,
            ClassificationFailureReason failureReasons)
        {
            if (float.IsNaN(suspicionAmount) ||
                float.IsInfinity(suspicionAmount) ||
                suspicionAmount < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(suspicionAmount),
                    suspicionAmount,
                    "Suspicion must be finite and non-negative.");
            }

            IsValid = isValid;
            DetectedClassification = detectedClassification;
            SuspicionAmount = suspicionAmount;
            Destination = destination;
            FailureReasons = failureReasons;
        }

        public bool IsValid { get; }

        public ClassificationType DetectedClassification { get; }

        public float SuspicionAmount { get; }

        public ClassificationDestinationType Destination { get; }

        public ClassificationFailureReason FailureReasons { get; }

        public bool HasFailures => FailureReasons != ClassificationFailureReason.None;

        public bool HasFailure(ClassificationFailureReason reason)
        {
            return (FailureReasons & reason) == reason;
        }
    }
}
