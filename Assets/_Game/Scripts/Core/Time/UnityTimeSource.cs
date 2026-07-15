namespace AfterClosing.Core.Time
{
    public sealed class UnityTimeSource : ITimeSource
    {
        public float DeltaTime => UnityEngine.Time.deltaTime;

        public double ElapsedTime => UnityEngine.Time.timeAsDouble;

        public bool IsPaused => UnityEngine.Time.timeScale == 0f;
    }
}
