namespace TestRuns.Tests.Models
{
    /// <summary>
    /// Data structure for holding test case information for playlist generation
    /// </summary>
    public class TestCasePlaylistData
    {
        public int TestCaseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string AreaPath { get; set; } = string.Empty;
        public string AutomatedTestName { get; set; } = string.Empty;
        public string AutomatedTestStorage { get; set; } = string.Empty;
    }
}