using System;
using System.Collections.Generic;

namespace AfterClosing.Gameplay.Store
{
    public sealed class StockLedgerModel
    {
        private sealed class Entry
        {
            public Entry(string sourceId, double graceDuration)
            {
                SourceId = sourceId;
                GraceDuration = graceDuration;
                State = StockEntryState.InSlot;
            }

            public string SourceId { get; }
            public double GraceDuration { get; }
            public StockEntryState State { get; set; }
            public bool HasObservation { get; set; }
            public double LastObservedAt { get; set; }
            public double UnauthorizedSince { get; set; }
        }

        private readonly Dictionary<string, Entry> _entries =
            new Dictionary<string, Entry>(StringComparer.Ordinal);

        public int Count => _entries.Count;

        public bool Register(string sourceId, double graceDuration)
        {
            string normalizedId = NormalizeRequiredId(sourceId, nameof(sourceId));
            ValidateFiniteNonNegative(graceDuration, nameof(graceDuration));
            if (_entries.ContainsKey(normalizedId))
            {
                return false;
            }

            _entries.Add(normalizedId, new Entry(normalizedId, graceDuration));
            return true;
        }

        public bool Contains(string sourceId)
        {
            string normalizedId = NormalizeOptionalId(sourceId);
            return normalizedId.Length > 0 && _entries.ContainsKey(normalizedId);
        }

        public bool TryGetState(string sourceId, out StockEntryState state)
        {
            string normalizedId = NormalizeOptionalId(sourceId);
            if (normalizedId.Length > 0 &&
                _entries.TryGetValue(normalizedId, out Entry entry))
            {
                state = entry.State;
                return true;
            }

            state = default;
            return false;
        }

        public StockEntryState GetState(string sourceId)
        {
            return GetRequiredEntry(sourceId).State;
        }

        public bool Unregister(string sourceId, out bool mismatchWasActive)
        {
            string normalizedId = NormalizeOptionalId(sourceId);
            if (normalizedId.Length == 0 ||
                !_entries.TryGetValue(normalizedId, out Entry entry))
            {
                mismatchWasActive = false;
                return false;
            }

            mismatchWasActive = entry.State == StockEntryState.Mismatched;
            return _entries.Remove(normalizedId);
        }

        public StockSlotEvaluation Evaluate(
            string sourceId,
            StockObservation observation,
            double elapsedTime)
        {
            ValidateFiniteNonNegative(elapsedTime, nameof(elapsedTime));
            Entry entry = GetRequiredEntry(sourceId);
            if (entry.HasObservation && elapsedTime < entry.LastObservedAt)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(elapsedTime),
                    elapsedTime,
                    "Stock observations must use monotonically increasing elapsed time.");
            }

            StockEntryState previous = entry.State;
            bool mismatchOpened = false;
            bool mismatchClosed = false;

            if (previous != StockEntryState.ExemptInstalled)
            {
                if (observation.IsInstalled)
                {
                    mismatchClosed = previous == StockEntryState.Mismatched;
                    entry.State = StockEntryState.ExemptInstalled;
                    entry.UnauthorizedSince = 0d;
                }
                else if (observation.IsInsideExpectedSlot)
                {
                    mismatchClosed = previous == StockEntryState.Mismatched;
                    entry.State = StockEntryState.InSlot;
                    entry.UnauthorizedSince = 0d;
                }
                else if (observation.IsAuthorizedReturn)
                {
                    mismatchClosed = previous == StockEntryState.Mismatched;
                    entry.State = StockEntryState.AuthorizedReturn;
                    entry.UnauthorizedSince = 0d;
                }
                else
                {
                    if (previous != StockEntryState.GracePeriod &&
                        previous != StockEntryState.Mismatched)
                    {
                        entry.State = StockEntryState.GracePeriod;
                        entry.UnauthorizedSince = elapsedTime;
                    }

                    if (entry.State == StockEntryState.GracePeriod &&
                        elapsedTime - entry.UnauthorizedSince >= entry.GraceDuration)
                    {
                        entry.State = StockEntryState.Mismatched;
                        mismatchOpened = true;
                    }
                }
            }

            entry.HasObservation = true;
            entry.LastObservedAt = elapsedTime;
            double remainingGrace = entry.State == StockEntryState.GracePeriod
                ? Math.Max(
                    0d,
                    entry.GraceDuration - (elapsedTime - entry.UnauthorizedSince))
                : 0d;
            return new StockSlotEvaluation(
                entry.SourceId,
                previous,
                entry.State,
                mismatchOpened,
                mismatchClosed,
                remainingGrace);
        }

        public void Clear()
        {
            _entries.Clear();
        }

        private Entry GetRequiredEntry(string sourceId)
        {
            string normalizedId = NormalizeRequiredId(sourceId, nameof(sourceId));
            if (_entries.TryGetValue(normalizedId, out Entry entry))
            {
                return entry;
            }

            throw new KeyNotFoundException(
                "No stock entry is registered for source ID '" + normalizedId + "'.");
        }

        private static string NormalizeRequiredId(string value, string parameterName)
        {
            string normalized = NormalizeOptionalId(value);
            if (normalized.Length == 0)
            {
                throw new ArgumentException(
                    "A non-empty source ID is required.",
                    parameterName);
            }

            return normalized;
        }

        private static string NormalizeOptionalId(string value)
        {
            return (value ?? string.Empty).Trim();
        }

        private static void ValidateFiniteNonNegative(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                throw new ArgumentOutOfRangeException(
                    parameterName,
                    value,
                    "Time values must be finite and non-negative.");
            }
        }
    }
}
