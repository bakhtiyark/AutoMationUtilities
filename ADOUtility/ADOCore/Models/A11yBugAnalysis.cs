using System;

namespace ADOCore.Models
{
    public class A11yBugAnalysis
    {
        public int BugId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string AreaPath { get; set; } = string.Empty;
        public string AssignedTo { get; set; } = string.Empty;
        public DateTime CreatedDate { get; set; }
        public string Description { get; set; } = string.Empty;
        public bool HasAxeData { get; set; }
        public string AxeDataSource { get; set; } = string.Empty;
        public string AxeJsonPath { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public int ViolationCount { get; set; }
        public string SeverityLevel { get; set; } = string.Empty;
        public string PageUrl { get; set; } = string.Empty;
        public string CommonSelector { get; set; } = string.Empty;
        public string RuleReference { get; set; } = string.Empty;
    }
}
