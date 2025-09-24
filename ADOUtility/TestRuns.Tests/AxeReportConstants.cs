namespace TestRuns.Tests
{
    /// <summary>
    /// Constants for AXE report generation and testing
    /// </summary>
    public static class AxeReportConstants
    {
        // Direct Test Run Search Ranges
        public static class DirectSearch
        {
            // Priority 1 Range
            public const int Priority1Start = 3888300;
            public const int Priority1End = 3888400;
            public const int Priority1Step = 2;
            
            // Priority 2 Range
            public const int Priority2Start = 3888000;
            public const int Priority2End = 3888300;
            public const int Priority2Step = 3;
            
            // Priority 3 Range
            public const int Priority3Start = 3887500;
            public const int Priority3End = 3888000;
            public const int Priority3Step = 5;
            
            // Priority 4 Range
            public const int Priority4Start = 3887000;
            public const int Priority4End = 3887500;
            public const int Priority4Step = 10;
            
            // Priority 5 Range
            public const int Priority5Start = 3888400;
            public const int Priority5End = 3888600;
            public const int Priority5Step = 5;
        }

        // AXE JSON Validation
        public static class AxeJsonValidation
        {
            public const string ViolationsProperty = "violations";
            public const string AxeCoreProperty = "axe-core";
            public const string ImpactProperty = "impact";
            public const string NodesProperty = "nodes";
            public const string RuleIdProperty = "ruleId";
            public const string AccessibilityProperty = "accessibility";
            public const string UrlProperty = "url";
        }

        // File Extensions and Patterns
        public static class FilePatterns
        {
            public const string JsonExtension = ".json";
            public const string ExcelExtension = ".xlsx";
            public const string AxeKeyword = "axe";
            public const string AccessibilityKeyword = "accessibility";
        }

        // Timing and Performance
        public static class Performance
        {
            public const int SlowBugProcessingThresholdSeconds = 180;
            public const int ApiDelayAfterThrottleMs = 100;
            public const int DefaultTimeoutSeconds = 60;
        }

        // Report Generation
        public static class Report
        {
            public const string ReportFileNamePrefix = "A11yBugAnalysis";
            public const string TempFolderPrefix = "temp_a11y_json";
            public const string DateTimeFormat = "dd-MM-yy-HH-mm-ss";
        }

        // Relationship Types for Work Items
        public static class WorkItemRelations
        {
            public const string HierarchyReverse = "System.LinkTypes.Hierarchy-Reverse";
            public const string Related = "System.LinkTypes.Related";
            public const string TestedBy = "Microsoft.VSTS.Common.TestedBy";
        }

        // Bug Query Filters
        public static class BugQuery
        {
            public const string BugWorkItemType = "Bug";
            public const string A11yTitleFilter = "a11y";
            public static readonly string[] ActiveStates = { "New", "Approved", "Open" };
        }
    }
}