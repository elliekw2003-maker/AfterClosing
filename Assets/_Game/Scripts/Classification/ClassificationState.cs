using System;
using AfterClosing.Core.State;
using AfterClosing.Core.Time;

namespace AfterClosing.Gameplay.Classification
{
    public sealed class ClassificationState
    {
        private readonly ITimeSource _timeSource;
        private readonly ClassificationDefinition _unregisteredDefinition;
        private AppliedClassification _current;

        public ClassificationState(
            ITimeSource timeSource,
            ClassificationDefinition unregisteredDefinition = null)
        {
            _timeSource = timeSource ?? throw new ArgumentNullException(nameof(timeSource));
            if (unregisteredDefinition != null &&
                unregisteredDefinition.Type != ClassificationType.Unregistered)
            {
                throw new ArgumentException(
                    "The fallback definition must be Unregistered.",
                    nameof(unregisteredDefinition));
            }

            _unregisteredDefinition = unregisteredDefinition;
            _current = CreateAppliedClassification(
                _unregisteredDefinition,
                GetElapsedTime(),
                0d);
        }

        public event Action<AppliedClassification, AppliedClassification> ClassificationChanged;

        public event Action<AppliedClassification> ClassificationExpired;

        public AppliedClassification Current => _current;

        public ClassificationType Type => _current.Type;

        public bool IsUnregistered => _current.IsUnregistered;

        /// <summary>
        /// Returns whether the current classification is still authoritative at the
        /// time of the read. This intentionally does not mutate state or emit events,
        /// so systems such as the stock ledger can reject an expired label even when
        /// this component's Update has not run yet.
        /// </summary>
        public bool IsCurrentActive => !_current.IsExpiredAt(GetElapsedTime());

        public double RemainingDuration => _current.GetRemainingDuration(GetElapsedTime());

        public bool TryApply(ClassificationDefinition definition)
        {
            if (definition == null)
            {
                return false;
            }

            if (definition.Type == ClassificationType.Unregistered)
            {
                return Clear();
            }

            return TryApply(definition, definition.DefaultDuration);
        }

        public bool TryApply(
            ClassificationDefinition definition,
            double durationSeconds)
        {
            if (definition == null || definition.Type == ClassificationType.Unregistered)
            {
                return false;
            }
            ValidateDuration(durationSeconds, nameof(durationSeconds));

            double now = GetElapsedTime();
            AppliedClassification next = CreateAppliedClassification(
                definition,
                now,
                durationSeconds);
            return TransitionTo(next);
        }

        public bool Clear()
        {
            if (_current.IsUnregistered &&
                ReferenceEquals(_current.Definition, _unregisteredDefinition))
            {
                return false;
            }

            AppliedClassification next = CreateAppliedClassification(
                _unregisteredDefinition,
                GetElapsedTime(),
                0d);
            return TransitionTo(next);
        }

        public bool RefreshExpiry()
        {
            if (_timeSource.IsPaused)
            {
                return false;
            }

            double now = GetElapsedTime();
            if (!_current.IsExpiredAt(now))
            {
                return false;
            }

            AppliedClassification expired = _current;
            AppliedClassification fallback = CreateAppliedClassification(
                _unregisteredDefinition,
                now,
                0d);
            TransitionTo(fallback);
            ClassificationExpired?.Invoke(expired);
            return true;
        }

        private bool TransitionTo(AppliedClassification next)
        {
            if (_current == next)
            {
                return false;
            }

            AppliedClassification previous = _current;
            _current = next;
            ClassificationChanged?.Invoke(previous, next);
            return true;
        }

        private double GetElapsedTime()
        {
            double elapsed = _timeSource.ElapsedTime;
            if (double.IsNaN(elapsed) || double.IsInfinity(elapsed) || elapsed < 0d)
            {
                throw new InvalidOperationException(
                    "The classification time source returned invalid elapsed time.");
            }

            return elapsed;
        }

        private static AppliedClassification CreateAppliedClassification(
            ClassificationDefinition definition,
            double appliedAt,
            double durationSeconds)
        {
            bool permanent = definition == null ||
                definition.Type == ClassificationType.Unregistered ||
                durationSeconds <= 0d;
            double expiresAt = permanent
                ? double.PositiveInfinity
                : appliedAt + durationSeconds;
            if (!permanent && double.IsInfinity(expiresAt))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(durationSeconds),
                    durationSeconds,
                    "Classification expiry must remain finite.");
            }

            return new AppliedClassification(definition, appliedAt, expiresAt);
        }

        private static void ValidateDuration(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Duration must be finite and non-negative.");
            }
        }
    }
}
