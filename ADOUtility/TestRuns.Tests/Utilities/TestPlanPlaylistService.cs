using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Text;
using ADOCore;
using ADOCore.Steps;
using TestRuns.Tests.Models;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Service class for generating Visual Studio Test Explorer playlists from Azure DevOps test plans
    /// </summary>
    public class TestPlanPlaylistService
    {
        private readonly AdoSettings _adoSettings;
        private readonly TestPlanApiSteps _testPlanApiSteps;
        private readonly WorkItemApiSteps _workItemApiSteps;

        public TestPlanPlaylistService(AdoSettings adoSettings)
        {
            _adoSettings = adoSettings ?? throw new ArgumentNullException(nameof(adoSettings));
            _testPlanApiSteps = new TestPlanApiSteps(_adoSettings);
            _workItemApiSteps = new WorkItemApiSteps(_adoSettings);
        }

        /// <summary>
        /// Generates a Visual Studio Test Explorer playlist from Azure DevOps test plan
        /// </summary>
        /// <param name="request">The playlist generation request parameters</param>
        /// <returns>Playlist generation result with file path and statistics</returns>
        public PlaylistGenerationResult GeneratePlaylist(PlaylistGenerationRequest request)
        {
            if (request == null)
                throw new ArgumentNullException(nameof(request));

            var testCaseData = ExtractTestCaseData(request);
            var playlistContent = GeneratePlaylistXml(testCaseData, request.PlaylistName);
            var filePath = SavePlaylistToFile(playlistContent, request.PlaylistName, request.SaveFolder);

            return new PlaylistGenerationResult
            {
                FilePath = filePath,
                TotalTestsProcessed = testCaseData.Count,
                PlaylistName = request.PlaylistName,
                PlanId = request.PlanId,
                SuiteId = request.SuiteId,
                TestCases = testCaseData
            };
        }

        /// <summary>
        /// Extracts test case data from Azure DevOps test suite based on filters
        /// </summary>
        private List<TestCasePlaylistData> ExtractTestCaseData(PlaylistGenerationRequest request)
        {
            var testPoints = _testPlanApiSteps.client.GetSuiteTestPoints(request.PlanId, request.SuiteId);

            Console.WriteLine($"Found {testPoints?.Count() ?? 0} total test points in suite {request.SuiteId}");

            if (testPoints == null || !testPoints.Any())
            {
                Console.WriteLine("No test points found in the test suite");
                return new List<TestCasePlaylistData>();
            }

            var testCaseData = new List<TestCasePlaylistData>();

            foreach (var testPoint in testPoints)
            {
                var testCaseInfo = ProcessTestPoint(testPoint, request);
                if (testCaseInfo != null)
                {
                    testCaseData.Add(testCaseInfo);
                }
            }

            return testCaseData;
        }

        /// <summary>
        /// Processes a single test point and applies filters
        /// </summary>
        private TestCasePlaylistData ProcessTestPoint(dynamic testPoint, PlaylistGenerationRequest request)
        {
            Console.WriteLine($"Processing test: TestCase {testPoint.testCaseReference.id}, " +
                            $"Tester: {testPoint.tester?.displayName ?? "None"}, " +
                            $"Outcome: {testPoint.results?.outcome ?? "None"}");

            var testCaseId = testPoint.testCaseReference.id;
            var workItem = _workItemApiSteps.GetWorkItem(testCaseId);

            if (workItem?.fields == null)
                return null;

            var testCaseData = CreateTestCaseData(workItem, testCaseId);
            
            Console.WriteLine($"Test details - Title: {testCaseData.Title}, " +
                            $"Area: {testCaseData.AreaPath}, " +
                            $"AutomatedTest: {testCaseData.AutomatedTestName}");

            return ShouldIncludeTest(testPoint, testCaseData, request) ? testCaseData : null;
        }

        /// <summary>
        /// Creates TestCasePlaylistData from work item
        /// </summary>
        private TestCasePlaylistData CreateTestCaseData(dynamic workItem, int testCaseId)
        {
            return new TestCasePlaylistData
            {
                TestCaseId = testCaseId,
                Title = workItem.fields.Title ?? string.Empty,
                AreaPath = workItem.fields.AreaPath ?? string.Empty,
                AutomatedTestName = workItem.fields.AutomatedTestName ?? string.Empty,
                AutomatedTestStorage = workItem.fields.AutomatedTestStorage ?? string.Empty
            };
        }

        /// <summary>
        /// Determines if a test should be included based on filters
        /// </summary>
        private bool ShouldIncludeTest(dynamic testPoint, TestCasePlaylistData testCaseData, PlaylistGenerationRequest request)
        {
            // Apply area path filter
            if (!string.IsNullOrEmpty(request.AreaPathFilter) &&
                (string.IsNullOrEmpty(testCaseData.AreaPath) || 
                 !testCaseData.AreaPath.Contains(request.AreaPathFilter, StringComparison.OrdinalIgnoreCase)))
            {
                Console.WriteLine($"Test excluded by area path filter: {testCaseData.AreaPath} doesn't contain '{request.AreaPathFilter}'");
                return false;
            }

            // Apply tester filter
            if (!string.IsNullOrEmpty(request.TesterFilter))
            {
                if (string.IsNullOrEmpty(testPoint.tester?.displayName) ||
                    !testPoint.tester.displayName.Contains(request.TesterFilter, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"Test excluded by tester filter: '{testPoint.tester?.displayName ?? "None"}' doesn't contain '{request.TesterFilter}'");
                    return false;
                }
                Console.WriteLine($"Test matches tester filter: '{testPoint.tester.displayName}' contains '{request.TesterFilter}'");
            }

            // Apply outcome filter (only failed tests)
            if (testPoint.results?.outcome != TestPlanPlaylistConstants.FailedTestOutcome)
            {
                Console.WriteLine($"Test excluded by outcome filter: outcome '{testPoint.results?.outcome ?? "None"}' is not 'failed'");
                return false;
            }

            Console.WriteLine($"Test matches outcome filter: outcome is 'failed'");

            // Must have automated test name
            if (string.IsNullOrEmpty(testCaseData.AutomatedTestName))
            {
                Console.WriteLine($"Test excluded: no automated test name");
                return false;
            }

            return true;
        }

        /// <summary>
        /// Generates Visual Studio Test Explorer playlist XML content
        /// </summary>
        private string GeneratePlaylistXml(List<TestCasePlaylistData> testCases, string playlistName)
        {
            var xml = new StringBuilder();
            xml.AppendLine(TestPlanPlaylistConstants.PlaylistXmlVersion);
            xml.AppendLine(TestPlanPlaylistConstants.PlaylistXmlRootStart);

            foreach (var testCase in testCases)
            {
                if (!string.IsNullOrEmpty(testCase.AutomatedTestName))
                {
                    xml.AppendLine($"  <Add Test=\"{SecurityElement.Escape(testCase.AutomatedTestName)}\" />");
                }
            }

            xml.AppendLine(TestPlanPlaylistConstants.PlaylistXmlRootEnd);

            return xml.ToString();
        }

        /// <summary>
        /// Saves playlist content to file with proper directory creation
        /// </summary>
        private string SavePlaylistToFile(string playlistContent, string playlistName, string saveFolder)
        {
            var fileName = $"{playlistName}_{DateTime.Now:yyyyMMdd_HHmmss}{TestPlanPlaylistConstants.PlaylistFileExtension}";
            var filePath = Path.Combine(saveFolder, fileName);

            // Ensure directory exists using utility method
            AxeDataUtility.EnsureDirectoryExists(saveFolder);

            File.WriteAllText(filePath, playlistContent);
            return filePath;
        }
    }
}