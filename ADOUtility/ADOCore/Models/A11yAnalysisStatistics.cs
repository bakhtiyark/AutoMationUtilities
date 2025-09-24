using System;
using System.Collections.Generic;

namespace ADOCore.Models
{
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