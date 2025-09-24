using System.Collections.Generic;

namespace TestRuns.Tests.Models
{
    /// <summary>
    /// Request parameters for generating a test playlist
    /// </summary>
    public class PlaylistGenerationRequest
    {
        /// <summary>
        /// Azure DevOps Test Plan ID
        /// </summary>
        public int PlanId { get; set; }

        /// <summary>
        /// Azure DevOps Test Suite ID
        /// </summary>
        public int SuiteId { get; set; }

        /// <summary>
        /// Filter tests by area path (partial match, case-insensitive)
        /// </summary>
        public string AreaPathFilter { get; set; } = string.Empty;

        /// <summary>
        /// Filter tests by tester name (partial match, case-insensitive)
        /// </summary>
        public string TesterFilter { get; set; } = string.Empty;

        /// <summary>
        /// Name of the generated playlist
        /// </summary>
        public string PlaylistName { get; set; } = string.Empty;

        /// <summary>
        /// Folder where the playlist file will be saved
        /// </summary>
        public string SaveFolder { get; set; } = string.Empty;
    }

    /// <summary>
    /// Result of playlist generation operation
    /// </summary>
    public class PlaylistGenerationResult
    {
        /// <summary>
        /// Full path to the generated playlist file
        /// </summary>
        public string FilePath { get; set; } = string.Empty;

        /// <summary>
        /// Total number of tests included in the playlist
        /// </summary>
        public int TotalTestsProcessed { get; set; }

        /// <summary>
        /// Name of the generated playlist
        /// </summary>
        public string PlaylistName { get; set; } = string.Empty;

        /// <summary>
        /// Test Plan ID used for generation
        /// </summary>
        public int PlanId { get; set; }

        /// <summary>
        /// Test Suite ID used for generation
        /// </summary>
        public int SuiteId { get; set; }

        /// <summary>
        /// Collection of test cases included in the playlist
        /// </summary>
        public List<TestCasePlaylistData> TestCases { get; set; } = new List<TestCasePlaylistData>();
    }
}