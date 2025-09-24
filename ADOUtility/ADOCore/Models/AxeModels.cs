using System;
using System.Collections.Generic;

namespace ADOCore.Models
{
    /// <summary>
    /// Represents the result of an Axe accessibility scan
    /// </summary>
    public class AxeResult
    {
        public List<AxeViolation> violations { get; set; } = new List<AxeViolation>();
        public List<AxeViolation> passes { get; set; } = new List<AxeViolation>();
        public List<AxeViolation> incomplete { get; set; } = new List<AxeViolation>();
        public List<AxeViolation> inapplicable { get; set; } = new List<AxeViolation>();
        public string url { get; set; }
        public DateTime timestamp { get; set; }
    }

    /// <summary>
    /// Represents an individual accessibility violation found by Axe
    /// </summary>
    public class AxeViolation
    {
        public string id { get; set; }
        public string impact { get; set; }
        public string description { get; set; }
        public string help { get; set; }
        public string helpUrl { get; set; }
        public List<AxeNode> nodes { get; set; } = new List<AxeNode>();
        public List<string> tags { get; set; } = new List<string>();
    }

    /// <summary>
    /// Represents a specific HTML element where an accessibility violation was found
    /// </summary>
    public class AxeNode
    {
        public string html { get; set; }
        public string impact { get; set; }
        public List<string> target { get; set; } = new List<string>();
        public string any { get; set; }
        public string all { get; set; }
        public string none { get; set; }
        public string failureSummary { get; set; }
    }
}
