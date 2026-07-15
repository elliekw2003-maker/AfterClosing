namespace AfterClosing.Core.State
{
    public enum StorePhase
    {
        Open = 0,
        ClosingWarning = 1,
        Closed = 2,
        Settlement = 3,
        MissionComplete = 4,
        MissionFailed = 5
    }
}
