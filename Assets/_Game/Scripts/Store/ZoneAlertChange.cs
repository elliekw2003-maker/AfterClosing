using AfterClosing.Core.State;

namespace AfterClosing.Gameplay.Store
{
    public readonly struct ZoneAlertChange
    {
        public ZoneAlertChange(
            string sourceId,
            float previousScore,
            float currentScore,
            AlertLevel previousLevel,
            AlertLevel currentLevel,
            bool incidentOpened,
            bool incidentClosed)
        {
            SourceId = sourceId ?? string.Empty;
            PreviousScore = previousScore;
            CurrentScore = currentScore;
            PreviousLevel = previousLevel;
            CurrentLevel = currentLevel;
            IncidentOpened = incidentOpened;
            IncidentClosed = incidentClosed;
        }

        public string SourceId { get; }

        public float PreviousScore { get; }

        public float CurrentScore { get; }

        public AlertLevel PreviousLevel { get; }

        public AlertLevel CurrentLevel { get; }

        public bool IncidentOpened { get; }

        public bool IncidentClosed { get; }

        public bool ScoreChanged => PreviousScore != CurrentScore;

        public bool LevelChanged => PreviousLevel != CurrentLevel;
    }
}
