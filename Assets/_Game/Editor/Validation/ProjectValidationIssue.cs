namespace AfterClosing.Editor.Validation
{
    public sealed class ProjectValidationIssue
    {
        public ProjectValidationIssue(
            string code,
            ProjectValidationSeverity severity,
            string message,
            string assetPath = null)
        {
            Code = code;
            Severity = severity;
            Message = message;
            AssetPath = assetPath;
        }

        public string Code { get; }

        public ProjectValidationSeverity Severity { get; }

        public string Message { get; }

        public string AssetPath { get; }

        public override string ToString()
        {
            string location = string.IsNullOrEmpty(AssetPath) ? string.Empty : " [" + AssetPath + "]";
            return Code + ": " + Message + location;
        }
    }
}
