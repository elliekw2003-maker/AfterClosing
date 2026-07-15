namespace AfterClosing.Core.Time
{
    public interface ITimeSource
    {
        float DeltaTime { get; }

        double ElapsedTime { get; }

        bool IsPaused { get; }
    }
}
