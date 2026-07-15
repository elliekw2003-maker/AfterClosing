namespace AfterClosing.Gameplay.Store
{
    public enum StockEntryState
    {
        InSlot = 0,
        GracePeriod = 1,
        AuthorizedReturn = 2,
        Mismatched = 3,
        ExemptInstalled = 4
    }
}
