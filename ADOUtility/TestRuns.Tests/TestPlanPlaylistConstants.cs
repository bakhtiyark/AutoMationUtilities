namespace TestRuns.Tests
{
    /// <summary>
    /// Constants used for test plan playlist generation
    /// </summary>
    public static class TestPlanPlaylistConstants
    {
        /// <summary>
        /// Default Build ID for testing (should be overridden from configuration)
        /// </summary>
        public const int DefaultBuildId = 743418;

        /// <summary>
        /// Test outcome value for failed tests
        /// </summary>
        public const string FailedTestOutcome = "failed";

        /// <summary>
        /// XML version declaration for playlist files
        /// </summary>
        public const string PlaylistXmlVersion = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";

        /// <summary>
        /// Playlist XML root element opening tag
        /// </summary>
        public const string PlaylistXmlRootStart = "<Playlist Version=\"1.0\">";

        /// <summary>
        /// Playlist XML root element closing tag
        /// </summary>
        public const string PlaylistXmlRootEnd = "</Playlist>";

        /// <summary>
        /// Maximum number of test details to show in summary output
        /// </summary>
        public const int MaxTestsInSummary = 10;

        /// <summary>
        /// File extension for playlist files
        /// </summary>
        public const string PlaylistFileExtension = ".playlist";
    }
}