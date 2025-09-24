using System.IO;
using System.Linq;
using System.Text;
using TestRuns.Tests.Models;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Utility class for generating summary reports for playlist generation
    /// </summary>
    public static class PlaylistSummaryGenerator
    {
        /// <summary>
        /// Generates a detailed summary of the playlist generation results
        /// </summary>
        /// <param name="result">The playlist generation result</param>
        /// <param name="request">The original request parameters</param>
        /// <returns>Formatted summary string</returns>
        public static string GenerateSummary(PlaylistGenerationResult result, PlaylistGenerationRequest request)
        {
            var summary = new StringBuilder();
            
            summary.AppendLine($"Generated Test Explorer playlist (Failed tests only): {Path.GetFileName(result.FilePath)}");
            summary.AppendLine($"Total failed tests included: {result.TotalTestsProcessed}");
            summary.AppendLine($"Plan ID: {result.PlanId}, Suite ID: {result.SuiteId}");
            summary.AppendLine($"Area Path Filter: {request.AreaPathFilter ?? "None"}");
            summary.AppendLine($"Tester Filter: {request.TesterFilter ?? "None"}");
            summary.AppendLine($"Outcome Filter: Failed tests only");
            summary.AppendLine($"Playlist saved to: {result.FilePath}");

            if (result.TestCases.Any())
            {
                summary.AppendLine("\nIncluded Tests:");
                var testsToShow = result.TestCases.Take(TestPlanPlaylistConstants.MaxTestsInSummary);
                
                foreach (var test in testsToShow)
                {
                    summary.AppendLine($"- {test.AutomatedTestName} (ID: {test.TestCaseId})");
                }
                
                if (result.TestCases.Count > TestPlanPlaylistConstants.MaxTestsInSummary)
                {
                    summary.AppendLine($"... and {result.TestCases.Count - TestPlanPlaylistConstants.MaxTestsInSummary} more tests");
                }
            }

            return summary.ToString();
        }
    }
}