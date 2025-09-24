using ADOCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SharedCore.Settings;
using TestRuns.Tests.Models;
using TestRuns.Tests.Utilities;

namespace TestRuns.Tests
{
    /// <summary>
    /// Unit tests for Test Plan Playlist Generation functionality
    /// </summary>
    [TestClass]
    public class TestPlanPlaylistGenerationTests
    {
        #region Fields

        private AdoSettings adoSettings;
        private TestRunTestSettings testSettings;
        private TestPlanPlaylistService playlistService;

        #endregion

        /// <summary>
        /// Initialize test dependencies and services
        /// </summary>
        [TestInitialize]
        public void TestInit()
        {
            var adoSettingsReader = new SettingsReader("ADOconfig.json");
            var testSettingsReader = new SettingsReader("TestRunTestConfig.json");

            adoSettings = new AdoSettings(adoSettingsReader);
            testSettings = new TestRunTestSettings(testSettingsReader);
            playlistService = new TestPlanPlaylistService(adoSettings);
        }

        /// <summary>
        /// Generates Test Explorer playlist with custom parameters
        /// </summary>
        [TestMethod]
        public void GenerateTestExplorerPlaylist()
        {
            // Test configuration - modify these values as needed
            var request = new PlaylistGenerationRequest
            {
                PlanId = 199475,
                SuiteId = 328945,
                AreaPathFilter = null, // e.g., "Thomson Reuters\\Fixiki" or null
                TesterFilter = "Bakhtiyar", // e.g., "John" to match "John Doe" or null
                PlaylistName = "DjiSamSoe",
                SaveFolder = testSettings.SaveFolder
            };

            var result = playlistService.GeneratePlaylist(request);
            var summary = PlaylistSummaryGenerator.GenerateSummary(result, request);

            Assert.Inconclusive(summary);
        }       
    }
}