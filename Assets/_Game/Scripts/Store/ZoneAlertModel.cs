using System;
using System.Collections.Generic;
using AfterClosing.Core.State;
using UnityEngine;

namespace AfterClosing.Gameplay.Store
{
    public sealed class ZoneAlertModel
    {
        private readonly ZoneAlertThresholds _thresholds;
        private readonly float _maximumScore;
        private readonly float _decayPerSecond;
        private readonly Dictionary<string, float> _activeIncidentContributions =
            new Dictionary<string, float>(StringComparer.Ordinal);

        private double _lastElapsedTime;

        public ZoneAlertModel(
            ZoneAlertThresholds thresholds,
            float maximumScore,
            float decayPerSecond,
            double initialElapsedTime = 0d)
        {
            if (!thresholds.IsValid)
            {
                throw new ArgumentException(
                    "Alert thresholds must be initialized with the validated constructor.",
                    nameof(thresholds));
            }

            ValidateFiniteNonNegative(maximumScore, nameof(maximumScore));
            ValidateFiniteNonNegative(decayPerSecond, nameof(decayPerSecond));
            ValidateFiniteNonNegative(initialElapsedTime, nameof(initialElapsedTime));
            if (maximumScore < thresholds.FullSettlement)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumScore),
                    maximumScore,
                    "Maximum score must reach the Full Settlement threshold.");
            }

            _thresholds = thresholds;
            _maximumScore = maximumScore;
            _decayPerSecond = decayPerSecond;
            _lastElapsedTime = initialElapsedTime;
            Score = 0f;
            Level = AlertLevel.Clear;
        }

        public float Score { get; private set; }

        public AlertLevel Level { get; private set; }

        public float MaximumScore => _maximumScore;

        public float DecayPerSecond => _decayPerSecond;

        public double LastElapsedTime => _lastElapsedTime;

        public int ActiveIncidentCount => _activeIncidentContributions.Count;

        public bool IsIncidentOpen(string sourceId)
        {
            string normalizedId = NormalizeOptionalId(sourceId);
            return normalizedId.Length > 0 &&
                _activeIncidentContributions.ContainsKey(normalizedId);
        }

        public ZoneAlertChange AddScore(float amount)
        {
            ValidateFiniteNonNegative(amount, nameof(amount));
            return ApplyScore(Score + amount, string.Empty, false, false);
        }

        public ZoneAlertChange OpenIncident(string sourceId, float scoreAmount)
        {
            string normalizedId = NormalizeRequiredId(sourceId, nameof(sourceId));
            ValidateFiniteNonNegative(scoreAmount, nameof(scoreAmount));
            if (_activeIncidentContributions.ContainsKey(normalizedId))
            {
                return SnapshotChange(normalizedId, false, false);
            }

            _activeIncidentContributions.Add(normalizedId, scoreAmount);
            return ApplyScore(Score + scoreAmount, normalizedId, true, false);
        }

        public ZoneAlertChange CloseIncident(string sourceId)
        {
            string normalizedId = NormalizeRequiredId(sourceId, nameof(sourceId));
            if (!_activeIncidentContributions.Remove(normalizedId))
            {
                return SnapshotChange(normalizedId, false, false);
            }

            return SnapshotChange(normalizedId, false, true);
        }

        public ZoneAlertChange AdvanceTo(double elapsedTime)
        {
            ValidateFiniteNonNegative(elapsedTime, nameof(elapsedTime));
            if (elapsedTime < _lastElapsedTime)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(elapsedTime),
                    elapsedTime,
                    "Alert time must increase monotonically.");
            }

            double delta = elapsedTime - _lastElapsedTime;
            _lastElapsedTime = elapsedTime;
            if (delta <= 0d || Score <= 0f || _decayPerSecond <= 0f)
            {
                return SnapshotChange(string.Empty, false, false);
            }

            float decay = delta >= float.MaxValue / Math.Max(_decayPerSecond, 0.0001f)
                ? float.MaxValue
                : (float)(delta * _decayPerSecond);
            return ApplyScore(Score - decay, string.Empty, false, false);
        }

        public void Reset(double elapsedTime = 0d)
        {
            ValidateFiniteNonNegative(elapsedTime, nameof(elapsedTime));
            Score = 0f;
            Level = AlertLevel.Clear;
            _lastElapsedTime = elapsedTime;
            _activeIncidentContributions.Clear();
        }

        private ZoneAlertChange ApplyScore(
            float requestedScore,
            string sourceId,
            bool incidentOpened,
            bool incidentClosed)
        {
            float previousScore = Score;
            AlertLevel previousLevel = Level;
            float incidentFloor = CalculateIncidentFloor();
            Score = Mathf.Clamp(Mathf.Max(requestedScore, incidentFloor), 0f, _maximumScore);
            Level = _thresholds.Resolve(Score, Level);
            return new ZoneAlertChange(
                sourceId,
                previousScore,
                Score,
                previousLevel,
                Level,
                incidentOpened,
                incidentClosed);
        }

        private float CalculateIncidentFloor()
        {
            double total = 0d;
            foreach (float contribution in _activeIncidentContributions.Values)
            {
                total += contribution;
                if (total >= _maximumScore)
                {
                    return _maximumScore;
                }
            }

            return (float)total;
        }

        private ZoneAlertChange SnapshotChange(
            string sourceId,
            bool incidentOpened,
            bool incidentClosed)
        {
            return new ZoneAlertChange(
                sourceId,
                Score,
                Score,
                Level,
                Level,
                incidentOpened,
                incidentClosed);
        }

        private static string NormalizeRequiredId(string value, string parameterName)
        {
            string normalized = NormalizeOptionalId(value);
            if (normalized.Length == 0)
            {
                throw new ArgumentException(
                    "A non-empty incident source ID is required.",
                    parameterName);
            }

            return normalized;
        }

        private static string NormalizeOptionalId(string value)
        {
            return (value ?? string.Empty).Trim();
        }

        private static void ValidateFiniteNonNegative(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Alert values must be finite and non-negative.");
            }
        }

        private static void ValidateFiniteNonNegative(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Alert time must be finite and non-negative.");
            }
        }
    }
}
