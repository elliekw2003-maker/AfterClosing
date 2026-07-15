using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Store
{
    public readonly struct StorePhaseChange
    {
        public StorePhaseChange(
            StorePhase previousPhase,
            StorePhase currentPhase,
            bool wasForced)
        {
            PreviousPhase = previousPhase;
            CurrentPhase = currentPhase;
            WasForced = wasForced;
        }

        public StorePhase PreviousPhase { get; }

        public StorePhase CurrentPhase { get; }

        public bool WasForced { get; }
    }
}
