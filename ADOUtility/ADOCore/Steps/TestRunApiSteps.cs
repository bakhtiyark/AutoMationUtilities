using ADOCore;
using ADOCore.ApiClients;
using ADOCore.ApiClietns;
using ADOCore.Models;
using SharedCore.StringUtilities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ADOCore.Steps
{
    public class TestRunApiSteps
    {
        public TestRunApiSteps(AdoSettings adoSettings)
        {
            testRunApiClient = new TestRunApiClient(adoSettings);
            testResultDetailApiClient = new ResultDetailsByBuildApiClient(adoSettings);
            buildApiSteps = new BuildApiSteps(adoSettings);
        }

        private readonly TestRunApiClient testRunApiClient;
        private readonly ResultDetailsByBuildApiClient testResultDetailApiClient;
        private readonly BuildApiSteps buildApiSteps;

        #region Trx

        public List<TestRunUnitTestResult> GetTrxAttachments(int buildId, string runNameFilter = null)
        {

            var buildName = buildApiSteps.GetBuildEnv(buildId);
            var runInfos = GetRunInfosPrivate(buildId);

            if (!string.IsNullOrEmpty(runNameFilter))
                runInfos = runInfos.Where(info => info.name.ToLower().Contains(runNameFilter.ToLower())).ToList();

            return GetTrxAttachments(runInfos);
        }

        public List<TestRunUnitTestResult> GetTrxAttachmentsByRunId(int runId)
        {
            var runInfo = GetRunInfo(runId);

            return GetTrxAttachments(new List<RunInfo> { runInfo });
        }

        public List<TestRunUnitTestResult> GetTrxAttachments(List<RunInfo> runInfos)
        {
            var runAttchmentsInfos = GetRunAttchmentsInfo(runInfos);
            var runAttchmentsIds = GetAttchsIdsByType(runAttchmentsInfos, ".trx");
            var testRunTrxAttachments = GetTestRunTrxAttachments(runAttchmentsIds);
            var testRunResults = testRunTrxAttachments
                .Where(trx => trx.testRunAttach != null && trx.testRunAttach.Results != null)
                .SelectMany(trx => {
                    var results = trx.testRunAttach.Results;
                    foreach (var result in results)
                    {
                        result.RunName = trx.runName;
                        var testNum_Str = result.testName.GetTestCaseNumber();
                        result.TestNumber = Int32.TryParse(testNum_Str, out int testnum) ? testnum : 0;
                    }

                    return results;
                });

            return testRunResults?.ToList();
        }

        private List<(string runName,TestRun testRunAttach)> GetTestRunTrxAttachments(IEnumerable<(RunInfo runInfo, int attchId)> ids)
            => ids.Select(rId => (rId.runInfo.name, testRunApiClient.GetTrxResults(rId.runInfo.id, rId.attchId))).ToList();

        private List<(RunInfo runInfo, AttachmentsInfo attchInfos)> GetRunAttchmentsInfo(List<RunInfo> runInfos)
            => runInfos.Select(runInfo => (runInfo, testRunApiClient.GetAttachmentsInfo(runInfo.id))).ToList();

        private RunInfo GetRunInfo(int runId)
            => testRunApiClient.GetRunInfo(runId);

        private List<RunInfo> GetRunInfosPrivate(int buildId)
        {
            var runIds = testResultDetailApiClient.GetRunIds(buildId);
            var runInfos = testRunApiClient.GetRunInfo(runIds);

            return runInfos;

        }

        #endregion Trx

        #region RunInfo

        /// <summary>
        /// Gets run information for all test runs in a build
        /// </summary>
        public List<RunInfo> GetRunInfos(int buildId)
        {
            var runIds = testResultDetailApiClient.GetRunIds(buildId);
            var runInfos = testRunApiClient.GetRunInfo(runIds);

            return runInfos;
        }

        /// <summary>
        /// Gets test results for a specific run
        /// </summary>
        public TestResults GetTestResults(int runId)
        {
            return testRunApiClient.GetTestResults(runId);
        }

        #endregion RunInfo

        #region Json

        public List<string> GetJsonAttachments(int buildId, string outputFolder, string runNameFilter = null)
        {
            var runInfos = GetRunInfosPrivate(buildId);

            if (!string.IsNullOrEmpty(runNameFilter))
                runInfos = runInfos.Where(info => info.name.ToLower().Contains(runNameFilter.ToLower())).ToList();

            return GetJsonAttachments(runInfos, outputFolder);
        }

        public List<string> GetJsonAttachmentsByRunId(int runId, string outputFolder)
        {
            var runInfo = GetRunInfo(runId);
            return GetJsonAttachments(new List<RunInfo> { runInfo }, outputFolder);
        }

        public List<string> GetAxeJsonAttachmentsFromFailedTests(int buildId, string outputFolder)
        {
            // Get all AXE test results first
            var axeTestResults = GetTrxAttachments(buildId, "Axe");
            var failedAxeTests = axeTestResults.GetAxeNotPassedResults();
            
            var downloadedFiles = new List<string>();
            var processedRuns = new HashSet<string>(); // To avoid processing the same run multiple times
            
            Console.WriteLine($"Found {failedAxeTests.Count} failed AXE tests, looking for JSON attachments...");
            
            foreach (var failedTest in failedAxeTests)
            {
                var runName = failedTest.RunName;
                if (processedRuns.Contains(runName))
                    continue;
                    
                processedRuns.Add(runName);
                
                try
                {
                    // Find the run info for this test's run
                    var allRunInfos = GetRunInfosPrivate(buildId);
                    var targetRun = allRunInfos.FirstOrDefault(r => r.name.Equals(runName, StringComparison.OrdinalIgnoreCase));
                    
                    if (targetRun != null)
                    {
                        var runJsonFiles = GetJsonAttachmentsFromTestResults(targetRun.id, outputFolder);
                        downloadedFiles.AddRange(runJsonFiles);
                        
                        if (runJsonFiles.Any())
                        {
                            Console.WriteLine($"Found {runJsonFiles.Count} JSON files in run: {runName}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing run {runName}: {ex.Message}");
                }
            }
            
            return downloadedFiles;
        }

        /// <summary>
        /// Gets JSON attachments from individual test results within a test run
        /// This method targets test sub-result attachments as per ADO API
        /// </summary>
        public List<string> GetJsonAttachmentsFromTestResults(int runId, string outputFolder)
        {
            var downloadedFiles = new List<string>();
            
            try
            {
                // Get all test results for this run
                var testResults = testRunApiClient.GetTestResults(runId);
                if (testResults?.value == null || !testResults.value.Any())
                {
                    Console.WriteLine($"No test results found for run {runId}");
                    return downloadedFiles;
                }

                Console.WriteLine($"Found {testResults.value.Count} test results in run {runId}");

                // Process each test result to look for JSON attachments
                foreach (var testResult in testResults.value)
                {
                    try
                    {
                        // Get attachments for this specific test result
                        var attachmentsInfo = testRunApiClient.GetTestResultAttachmentsInfo(runId, testResult.id);
                        
                        if (attachmentsInfo?.value != null)
                        {
                            var jsonAttachments = attachmentsInfo.value.Where(att => 
                                att.fileName.ToLower().Contains(".json"));

                            foreach (var attachment in jsonAttachments)
                            {
                                var filePath = DownloadTestResultJsonAttachment(runId, testResult.id, 
                                    attachment.id, attachment.fileName, testResult.automatedTestName ?? testResult.testCaseTitle, outputFolder);
                                    
                                if (!string.IsNullOrEmpty(filePath))
                                {
                                    downloadedFiles.Add(filePath);
                                    Console.WriteLine($"Downloaded: {attachment.fileName} from test result {testResult.id} ({testResult.automatedTestName ?? testResult.testCaseTitle})");
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error processing test result {testResult.id}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting test results for run {runId}: {ex.Message}");
            }

            return downloadedFiles;
        }

        private string DownloadTestResultJsonAttachment(int runId, int testResultId, int attachmentId, 
            string originalFileName, string testName, string outputFolder)
        {
            var content = testRunApiClient.GetTestResultAttachment(runId, testResultId, attachmentId);
            if (string.IsNullOrEmpty(content))
                return null;

            // Create output directory if it doesn't exist
            if (!System.IO.Directory.Exists(outputFolder))
                System.IO.Directory.CreateDirectory(outputFolder);

            // Generate filename that includes test info and original filename
            var safeTestName = string.Join("_", (testName ?? "unknown").Split(System.IO.Path.GetInvalidFileNameChars()));
            var fileName = $"TestResult_{testResultId}_{safeTestName}_{attachmentId}_{originalFileName}";
            var filePath = System.IO.Path.Combine(outputFolder, fileName);

            // Write content to file
            System.IO.File.WriteAllText(filePath, content);

            return filePath;
        }

        public List<string> GetJsonAttachments(List<RunInfo> runInfos, string outputFolder)
        {
            var downloadedFiles = new List<string>();
            
            foreach (var runInfo in runInfos)
            {
                try
                {
                    var runAttachmentsInfo = testRunApiClient.GetAttachmentsInfo(runInfo.id);
                    if (runAttachmentsInfo?.value != null)
                    {
                        var jsonAttachments = runAttachmentsInfo.value.Where(att => att.fileName.ToLower().Contains(".json"));
                        
                        foreach (var attachment in jsonAttachments)
                        {
                            var filePath = DownloadJsonAttachment(runInfo, attachment.id, attachment.fileName, outputFolder);
                            if (!string.IsNullOrEmpty(filePath))
                            {
                                downloadedFiles.Add(filePath);
                                Console.WriteLine($"Downloaded: {attachment.fileName} from run {runInfo.name}");
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Log error but continue with other runs
                    Console.WriteLine($"Error processing attachments from run {runInfo.id} ({runInfo.name}): {ex.Message}");
                }
            }

            return downloadedFiles;
        }

        private string DownloadJsonAttachment(RunInfo runInfo, int attachmentId, string originalFileName, string outputFolder)
        {
            var content = testRunApiClient.GetRawAttachment(runInfo.id, attachmentId);
            if (string.IsNullOrEmpty(content))
                return null;

            // Create output directory if it doesn't exist
            if (!System.IO.Directory.Exists(outputFolder))
                System.IO.Directory.CreateDirectory(outputFolder);

            // Generate filename that includes run info and original filename
            var safeRunName = string.Join("_", runInfo.name.Split(System.IO.Path.GetInvalidFileNameChars()));
            var fileName = $"{safeRunName}_{attachmentId}_{originalFileName}";
            var filePath = System.IO.Path.Combine(outputFolder, fileName);

            // Write content to file
            System.IO.File.WriteAllText(filePath, content);

            return filePath;
        }

        #endregion Json

        private static List<(RunInfo runInfo, int attchId)> GetAttchsIdsByType(IEnumerable<(RunInfo runInfo, AttachmentsInfo attchInfos)> runAttchInfos, string type)
        {
            var ids = new List<(RunInfo, int)>();
            foreach (var (runInfo, attchInfos) in runAttchInfos)
            {
                if (attchInfos == null)
                    continue;
                foreach (var attchInfo in attchInfos.value)
                {
                    if (attchInfo.fileName.Contains(type))
                        ids.Add((runInfo, attchInfo.id));
                }
            }

            return ids;
        }
    }
}
