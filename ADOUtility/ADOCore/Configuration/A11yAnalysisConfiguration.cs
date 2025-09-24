using System.Collections.Generic;

namespace ADOCore.Configuration
{
    public class A11yAnalysisConfiguration
{
    public string TeamName { get; set; } = "Fixiki";
    public SearchConfiguration Search { get; set; } = new();
    public PerformanceConfiguration Performance { get; set; } = new();
    public DirectSearchConfiguration DirectSearch { get; set; } = new();
}

public class SearchConfiguration
{
    public int MaxTestCasesToSearch { get; set; } = 5;
    public int MaxBuildsToSearch { get; set; } = 15;
    public int MaxRunsPerBuild { get; set; } = 10;
    public int MaxLegacyRunsPerBuild { get; set; } = 5;
}

public class PerformanceConfiguration
{
    public int ProgressReportInterval { get; set; } = 25;
    public int ApiThrottleInterval { get; set; } = 5;
    public int ApiThrottleDelayMs { get; set; } = 100;
    public int MaxRulesInSummary { get; set; } = 3;
}

public class DirectSearchConfiguration
{
    public List<SearchRange> SearchRanges { get; set; } = new();
}

public class SearchRange
{
    public int Start { get; set; }
    public int End { get; set; }
    public int Step { get; set; }
    public int Priority { get; set; }
}
}