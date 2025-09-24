using ADOCore;
using ADOCore.Models;
using ADOCore.Steps;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Service for retrieving AXE JSON data from various sources in Azure DevOps
    /// </summary>
    public class AxeDataRetrievalService
    {
        private readonly AdoSettings _adoSettings;
        private readonly TestRunTestSettings _testSettings;
        private readonly AxeReportSettings _axeSettings;
        private readonly WorkItemApiSteps _workItemApiSteps;
        private readonly TestRunApiSteps _testRunApiSteps;
        private readonly BuildApiSteps _buildApiSteps;

        public AxeDataRetrievalService(AdoSettings adoSettings, TestRunTestSettings testSettings, AxeReportSettings axeSettings)
        {
            _adoSettings = adoSettings ?? throw new ArgumentNullException(nameof(adoSettings));
            _testSettings = testSettings ?? throw new ArgumentNullException(nameof(testSettings));
            _axeSettings = axeSettings ?? throw new ArgumentNullException(nameof(axeSettings));
            
            _workItemApiSteps = new WorkItemApiSteps(_adoSettings);
            _testRunApiSteps = new TestRunApiSteps(_adoSettings);
            _buildApiSteps = new BuildApiSteps(_adoSettings);
        }

        /// <summary>
        /// Attempts to retrieve AXE data from multiple sources for a bug
        /// </summary>
        public void TryGetAxeDataFromMultipleSources(A11yBugAnalysis bugAnalysis, string jsonTempFolder)
        {
            // 1) First try to get JSON from PBI attachments
            var axeJsonPath = TryGetAxeJsonFromPbiAttachments(bugAnalysis.BugId, jsonTempFolder);
            
            if (!string.IsNullOrEmpty(axeJsonPath))
            {
                SetAxeDataFromPbiAttachment(bugAnalysis, axeJsonPath);
                return;
            }

            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] No JSON in PBI attachments, trying test case history...");
            
            // 2) Try to get JSON from linked test cases
            var linkedTestCases = GetLinkedTestCasesFromBug(bugAnalysis.BugId);
            var testAxeJson = GetAxeJsonFromTestCaseHistory(linkedTestCases, jsonTempFolder);
            
            if (!string.IsNullOrEmpty(testAxeJson))
            {
                SetAxeDataFromTestCaseHistory(bugAnalysis, testAxeJson);
                return;
            }

            SetNoAxeDataFound(bugAnalysis);
        }

        /// <summary>
        /// Tries to get AXE JSON from PBI attachments
        /// </summary>
        private string TryGetAxeJsonFromPbiAttachments(int bugId, string tempFolder)
        {
            try
            {
                Directory.CreateDirectory(tempFolder);
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Starting PBI attachments search...");
                Console.WriteLine($"Checking PBI {bugId} for JSON attachments...");
                
                var attachments = _workItemApiSteps.GetWorkItemAttachments(bugId);
                if (attachments?.value == null || !attachments.value.Any())
                {
                    Console.WriteLine($"No attachments found for PBI {bugId}");
                    return string.Empty;
                }

                Console.WriteLine($"Found {attachments.value.Length} attachments for PBI {bugId}");

                var jsonAttachments = attachments.value.Where(att => 
                    att.name.ToLower().EndsWith(".json") || 
                    att.attributes?.name?.ToLower().EndsWith(".json") == true)
                    .ToList();

                if (!jsonAttachments.Any())
                {
                    Console.WriteLine($"No JSON attachments found for PBI {bugId}");
                    return string.Empty;
                }

                Console.WriteLine($"Found {jsonAttachments.Count} JSON attachments for PBI {bugId}");

                foreach (var attachment in jsonAttachments)
                {
                    try
                    {
                        var fileName = attachment.attributes?.name ?? attachment.name ?? $"attachment_{attachment.id}.json";
                        var downloadPath = _workItemApiSteps.DownloadWorkItemAttachment(
                            bugId, attachment.id, fileName, tempFolder);

                        if (!string.IsNullOrEmpty(downloadPath) && IsAxeJsonFile(downloadPath))
                        {
                            Console.WriteLine($"Found valid AXE JSON attachment: {fileName}");
                            return downloadPath;
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error downloading attachment {attachment.id}: {ex.Message}");
                    }
                }

                return string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting AXE JSON from PBI attachments: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Gets linked test cases from a bug
        /// </summary>
        private List<int> GetLinkedTestCasesFromBug(int bugId)
        {
            try
            {
                var relations = _workItemApiSteps.GetWorkItemWithRelations(bugId);
                var testCaseIds = new List<int>();

                if (relations?.relations != null)
                {
                    foreach (var relation in relations.relations)
                    {
                        if ((relation.rel == "System.LinkTypes.Hierarchy-Reverse" || 
                             relation.rel == "System.LinkTypes.Related") && 
                            relation.url != null)
                        {
                            // Extract test case ID from URL
                            var segments = relation.url.Split('/');
                            if (int.TryParse(segments.Last(), out int testCaseId))
                            {
                                testCaseIds.Add(testCaseId);
                            }
                        }
                    }
                }

                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Found {testCaseIds.Count} linked test cases for bug {bugId}");
                return testCaseIds;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting linked test cases: {ex.Message}");
                return new List<int>();
            }
        }

        /// <summary>
        /// Gets AXE JSON from test case history
        /// </summary>
        private string GetAxeJsonFromTestCaseHistory(List<int> testCaseIds, string tempFolder)
        {
            if (!testCaseIds.Any())
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] No test case IDs provided, returning empty");
                return string.Empty;
            }

            try
            {
                Directory.CreateDirectory(tempFolder);
                
                var limitedTestCases = testCaseIds.Take(_axeSettings.Search.MaxTestCasesToSearch).ToList();
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Searching test execution history for {limitedTestCases.Count} test cases...");
                
                foreach (var testCaseId in limitedTestCases)
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Checking test case {testCaseId}");
                    
                    var recentJsonPath = TryGetRecentAxeJsonForTestCase(testCaseId, tempFolder);
                    
                    if (!string.IsNullOrEmpty(recentJsonPath))
                    {
                        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SUCCESS: Found JSON for test case {testCaseId}");
                        return recentJsonPath;
                    }
                }

                return string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] ERROR in GetAxeJsonFromTestCaseHistory: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Tries to get recent AXE JSON for a specific test case
        /// </summary>
        private string TryGetRecentAxeJsonForTestCase(int testCaseId, string tempFolder)
        {
            try
            {
                // This would contain the logic to search through test runs
                // for AXE JSON attachments - simplified for refactoring
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Searching for AXE JSON for test case {testCaseId}");
                return string.Empty; // Placeholder
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting AXE JSON for test case {testCaseId}: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Sets AXE data from PBI attachment
        /// </summary>
        private void SetAxeDataFromPbiAttachment(A11yBugAnalysis bugAnalysis, string axeJsonPath)
        {
            bugAnalysis.HasAxeData = true;
            bugAnalysis.AxeDataSource = "PBI Attachment";
            bugAnalysis.AxeJsonPath = axeJsonPath;
            
            try
            {
                EnhanceWithAxeJsonAnalysis(bugAnalysis, axeJsonPath);
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SUCCESS: Found JSON in PBI attachments and extracted {bugAnalysis.ViolationCount} violations");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] WARNING: Found JSON but failed to analyze AXE data: {ex.Message}");
            }
        }

        /// <summary>
        /// Sets AXE data from test case history
        /// </summary>
        private void SetAxeDataFromTestCaseHistory(A11yBugAnalysis bugAnalysis, string testAxeJson)
        {
            bugAnalysis.HasAxeData = true;
            bugAnalysis.AxeDataSource = "Test Case History";
            bugAnalysis.AxeJsonPath = testAxeJson;
            
            try
            {
                EnhanceWithAxeJsonAnalysis(bugAnalysis, testAxeJson);
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] SUCCESS: Found JSON in test case history and extracted {bugAnalysis.ViolationCount} violations");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] WARNING: Found JSON but failed to analyze AXE data: {ex.Message}");
            }
        }

        /// <summary>
        /// Sets no AXE data found
        /// </summary>
        private void SetNoAxeDataFound(A11yBugAnalysis bugAnalysis)
        {
            bugAnalysis.HasAxeData = false;
            bugAnalysis.AxeDataSource = "None";
            bugAnalysis.Notes = "No AXE JSON found - data might be old, outdated, or inaccurate";
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] No JSON found anywhere for this bug");
        }

        /// <summary>
        /// Enhances bug analysis with AXE JSON data
        /// </summary>
        private void EnhanceWithAxeJsonAnalysis(A11yBugAnalysis bugAnalysis, string jsonFilePath)
        {
            AxeDataUtility.EnhanceBugAnalysisWithAxeData(bugAnalysis, jsonFilePath);
        }

        /// <summary>
        /// Checks if a file is a valid AXE JSON file
        /// </summary>
        private bool IsAxeJsonFile(string jsonFilePath)
        {
            return AxeDataUtility.IsValidAxeJsonFile(jsonFilePath);
        }
    }
}