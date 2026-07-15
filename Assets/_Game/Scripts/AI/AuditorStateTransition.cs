namespace AfterClosing.AI
{
    public readonly struct AuditorStateTransition
    {
        public AuditorStateTransition(
            AuditorState previousState,
            AuditorState currentState,
            double previousStateDuration,
            double totalElapsedTime)
        {
            PreviousState = previousState;
            CurrentState = currentState;
            PreviousStateDuration = previousStateDuration;
            TotalElapsedTime = totalElapsedTime;
        }

        public AuditorState PreviousState { get; }

        public AuditorState CurrentState { get; }

        public double PreviousStateDuration { get; }

        public double TotalElapsedTime { get; }
    }
}
