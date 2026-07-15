using System;
using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Classification
{
    public readonly struct AppliedClassification : IEquatable<AppliedClassification>
    {
        public AppliedClassification(
            ClassificationDefinition definition,
            double appliedAt,
            double expiresAt)
        {
            ValidateElapsedTime(appliedAt, nameof(appliedAt));
            if (!double.IsPositiveInfinity(expiresAt))
            {
                ValidateElapsedTime(expiresAt, nameof(expiresAt));
                if (expiresAt < appliedAt)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(expiresAt),
                        expiresAt,
                        "Expiry cannot precede the application time.");
                }
            }

            Definition = definition;
            AppliedAt = appliedAt;
            ExpiresAt = definition == null ||
                definition.Type == ClassificationType.Unregistered
                ? double.PositiveInfinity
                : expiresAt;
        }

        public ClassificationDefinition Definition { get; }

        public ClassificationType Type => Definition == null
            ? ClassificationType.Unregistered
            : Definition.Type;

        public StoreMerchandiseCategory Category => Definition == null
            ? StoreMerchandiseCategory.Any
            : Definition.Category;

        public double AppliedAt { get; }

        public double ExpiresAt { get; }

        public bool HasDefinition => Definition != null;

        public bool IsUnregistered => Type == ClassificationType.Unregistered;

        public bool IsTimed => !IsUnregistered && !double.IsPositiveInfinity(ExpiresAt);

        public bool IsExpiredAt(double elapsedTime)
        {
            ValidateElapsedTime(elapsedTime, nameof(elapsedTime));
            return IsTimed && elapsedTime >= ExpiresAt;
        }

        public double GetRemainingDuration(double elapsedTime)
        {
            ValidateElapsedTime(elapsedTime, nameof(elapsedTime));
            return IsTimed
                ? System.Math.Max(0d, ExpiresAt - elapsedTime)
                : double.PositiveInfinity;
        }

        public bool Equals(AppliedClassification other)
        {
            return ReferenceEquals(Definition, other.Definition) &&
                AppliedAt.Equals(other.AppliedAt) &&
                ExpiresAt.Equals(other.ExpiresAt);
        }

        public override bool Equals(object obj)
        {
            return obj is AppliedClassification other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Definition == null ? 0 : Definition.GetInstanceID();
                hash = (hash * 397) ^ AppliedAt.GetHashCode();
                hash = (hash * 397) ^ ExpiresAt.GetHashCode();
                return hash;
            }
        }

        public static bool operator ==(
            AppliedClassification left,
            AppliedClassification right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(
            AppliedClassification left,
            AppliedClassification right)
        {
            return !left.Equals(right);
        }

        private static void ValidateElapsedTime(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Elapsed time must be finite and non-negative.");
            }
        }
    }
}
