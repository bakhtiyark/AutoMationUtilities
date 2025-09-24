using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace TestRuns.Tests
{
    public class AxeReportSettings
    {
        public string TeamName { get; set; } = "Fixiki";
        public SearchSettings Search { get; set; } = new();
        public PerformanceSettings Performance { get; set; } = new();
        public DirectSearchSettings DirectSearch { get; set; } = new();
        public BuildConfigSettings BuildConfig { get; set; } = new();

        public static AxeReportSettings LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return new AxeReportSettings();
            }

            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<AxeReportSettings>(json) ?? new AxeReportSettings();
        }
    }

    public class SearchSettings
    {
        public int MaxTestCasesToSearch { get; set; } = 5;
        public int MaxBuildsToSearch { get; set; } = 15;
        public int MaxRunsPerBuild { get; set; } = 10;
        public int MaxLegacyRunsPerBuild { get; set; } = 5;
    }

    public class PerformanceSettings
    {
        public int ProgressReportInterval { get; set; } = 25;
        public int ApiThrottleInterval { get; set; } = 5;
        public int ApiThrottleDelayMs { get; set; } = 100;
        public int MaxRulesInSummary { get; set; } = 3;
    }

    public class DirectSearchSettings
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

    public class BuildConfigSettings
    {
        public int DefaultEstimatedBuildId { get; set; } = 150000;
        public int BuildIdMultiplier { get; set; } = 2;
    }
}
