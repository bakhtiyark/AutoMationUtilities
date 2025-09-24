using System;
using System.Collections.Generic;

namespace ADOCore.Models
{
    /// <summary>
    /// Represents an individual accessibility element/violation
    /// </summary>
    public class AccessibilityElement
    {
        public string BugId { get; set; } = string.Empty;
        public string BugTitle { get; set; } = string.Empty;
        public int Complexity { get; set; }
        public string Severity { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Selector { get; set; } = string.Empty;
        public string Tags { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public string RuleId { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string HelpUrl { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents a common selector that appears multiple times
    /// </summary>
    public class CommonSelector
    {
        public string Selector { get; set; } = string.Empty;
        public int Occurrences { get; set; }
        public List<string> BugIds { get; set; } = new List<string>();
        public string Category { get; set; } = string.Empty;
    }

    /// <summary>
    /// Represents a rule violation summary
    /// </summary>
    public class RuleViolation
    {
        public string RuleId { get; set; } = string.Empty;
        public int Count { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Help { get; set; } = string.Empty;
        public string Impact { get; set; } = string.Empty;
        public string HelpUrl { get; set; } = string.Empty;
    }
}
