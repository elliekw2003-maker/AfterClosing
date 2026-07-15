namespace AfterClosing.Gameplay.Store
{
    public readonly struct StockSlotEvaluation
    {
        public StockSlotEvaluation(
            string sourceId,
            StockEntryState previousState,
            StockEntryState currentState,
            bool mismatchOpened,
            bool mismatchClosed,
            double remainingGrace)
        {
            SourceId = sourceId ?? string.Empty;
            PreviousState = previousState;
            CurrentState = currentState;
            MismatchOpened = mismatchOpened;
            MismatchClosed = mismatchClosed;
            RemainingGrace = remainingGrace < 0d ? 0d : remainingGrace;
        }

        public string SourceId { get; }

        public StockEntryState PreviousState { get; }

        public StockEntryState CurrentState { get; }

        public bool MismatchOpened { get; }

        public bool MismatchClosed { get; }

        public double RemainingGrace { get; }

        public bool StateChanged => PreviousState != CurrentState;
    }
}
