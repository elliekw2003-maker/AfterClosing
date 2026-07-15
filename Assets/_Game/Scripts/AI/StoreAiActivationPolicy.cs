using AfterClosing.Core.State;

namespace AfterClosing.AI
{
    public static class StoreAiActivationPolicy
    {
        public static bool IsActiveByDefault(StorePhase phase)
        {
            return phase == StorePhase.Closed || phase == StorePhase.Settlement;
        }
    }
}
