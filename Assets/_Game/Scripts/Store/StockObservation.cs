namespace AfterClosing.Gameplay.Store
{
    public readonly struct StockObservation
    {
        public StockObservation(
            bool isInsideExpectedSlot,
            bool isAuthorizedReturn,
            bool isInstalled)
        {
            IsInsideExpectedSlot = isInsideExpectedSlot;
            IsAuthorizedReturn = isAuthorizedReturn;
            IsInstalled = isInstalled;
        }

        public bool IsInsideExpectedSlot { get; }

        public bool IsAuthorizedReturn { get; }

        public bool IsInstalled { get; }

        public static StockObservation InSlot => new StockObservation(true, false, false);

        public static StockObservation Unauthorized => new StockObservation(false, false, false);

        public static StockObservation AuthorizedReturn =>
            new StockObservation(false, true, false);

        public static StockObservation Installed => new StockObservation(false, false, true);
    }
}
