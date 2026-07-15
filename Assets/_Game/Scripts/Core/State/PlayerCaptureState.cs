namespace AfterClosing.Core.State
{
    public enum PlayerCaptureState
    {
        Free = 0,
        BeingCaptured = 1,
        Packaged = 2,
        InTransit = 3,
        AwaitingRescue = 4,
        Escaping = 5,
        Rescued = 6
    }
}
