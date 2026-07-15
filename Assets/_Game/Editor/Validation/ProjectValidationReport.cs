using System.Collections.Generic;

namespace AfterClosing.Editor.Validation
{
    public sealed class ProjectValidationReport
    {
        private readonly List<ProjectValidationIssue> _issues =
            new List<ProjectValidationIssue>();

        public IReadOnlyList<ProjectValidationIssue> Issues => _issues;

        public int ErrorCount => Count(ProjectValidationSeverity.Error);

        public int WarningCount => Count(ProjectValidationSeverity.Warning);

        public bool HasErrors => ErrorCount > 0;

        public void Add(ProjectValidationIssue issue)
        {
            if (issue != null)
            {
                _issues.Add(issue);
            }
        }

        private int Count(ProjectValidationSeverity severity)
        {
            int count = 0;
            for (int i = 0; i < _issues.Count; i++)
            {
                if (_issues[i].Severity == severity)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
