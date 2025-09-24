using System.Collections.Generic;
using ADOCore.Models;

namespace TestRuns.Tests.Models
{
    /// <summary>
    /// Result of A11Y bug analysis operation
    /// </summary>
    public class A11yAnalysisResult
    {
        public List<A11yBugAnalysis> BugAnalysisData { get; set; } = new List<A11yBugAnalysis>();
        public string ReportPath { get; set; } = string.Empty;
        public A11yAnalysisStatistics Statistics { get; set; } = new A11yAnalysisStatistics();
        public bool Success { get; set; }
    }

    /// <summary>
    /// Statistical data about A11Y bug analysis
    /// </summary>
    public class A11yAnalysisStatistics
    {
        public double TotalExecutionTime { get; set; }
        public int TotalBugsAnalyzed { get; set; }
        public int BugsWithAxeJson { get; set; }
        public int BugsWithoutAxeJson { get; set; }
        public double JsonDiscoveryRate { get; set; }
        public int TotalAxeViolations { get; set; }
        public double AverageViolationsPerBug { get; set; }
        public double AverageTimePerBug { get; set; }
        public Dictionary<string, int> SeverityBreakdown { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> DataSourceBreakdown { get; set; } = new Dictionary<string, int>();
    }
}