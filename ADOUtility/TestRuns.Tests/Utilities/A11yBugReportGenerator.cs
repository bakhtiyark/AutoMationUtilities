using ADOCore;
using ADOCore.Models;
using ADOCore.Steps;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TestRuns.Tests.Models;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Service for generating A11Y bug analysis reports with AXE data integration
    /// </summary>
    public class A11yBugReportGenerator
    {
        private readonly AdoSettings _adoSettings;
        private readonly TestRunTestSettings _testSettings;
        private readonly AxeReportSettings _axeSettings;
        private readonly WorkItemApiSteps _workItemApiSteps;
        private readonly TestRunApiSteps _testRunApiSteps;

        public A11yBugReportGenerator(AdoSettings adoSettings, TestRunTestSettings testSettings, AxeReportSettings axeSettings)
        {
            _adoSettings = adoSettings ?? throw new ArgumentNullException(nameof(adoSettings));
            _testSettings = testSettings ?? throw new ArgumentNullException(nameof(testSettings));
            _axeSettings = axeSettings ?? throw new ArgumentNullException(nameof(axeSettings));
            
            _workItemApiSteps = new WorkItemApiSteps(_adoSettings);
            _testRunApiSteps = new TestRunApiSteps(_adoSettings);
        }

        /// <summary>
        /// Executes the complete A11Y bug analysis workflow
        /// </summary>
        /// <returns>Analysis result with report path and statistics</returns>
        public A11yAnalysisResult ExecuteAnalysisWorkflow()
        {
            var overallStart = DateTime.Now;
            Console.WriteLine($"=== STARTING A11Y Bug Analysis at {overallStart:HH:mm:ss} ===");
            
            var currentDate = DateTime.Now.ToString("dd-MM-yy-HH-mm-ss");
            var fileName = $"A11yBugAnalysis_{_axeSettings.TeamName}_{currentDate}";
            var outputFilePath = Path.Combine(_testSettings.SaveFolder, fileName + ".xlsx");
            var jsonTempFolder = Path.Combine(_testSettings.SaveFolder, "temp_a11y_json", currentDate);

            try
            {
                var bugQueryService = new A11yBugQueryService(_adoSettings, _axeSettings);
                var axeDataService = new AxeDataRetrievalService(_adoSettings, _testSettings, _axeSettings);
                
                var a11yBugs = bugQueryService.QueryA11yBugs();
                var bugAnalysisData = ProcessBugsForAxeData(a11yBugs, jsonTempFolder, axeDataService);
                var reportPath = GenerateReport(bugAnalysisData, outputFilePath);
                var analysisStatistics = CalculateStatistics(bugAnalysisData, overallStart);
                
                return new A11yAnalysisResult
                {
                    BugAnalysisData = bugAnalysisData,
                    ReportPath = reportPath,
                    Statistics = analysisStatistics,
                    Success = File.Exists(reportPath)
                };
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Failed to generate A11Y bug analysis with real data: {ex.Message}", ex);
            }
            finally
            {
                CleanupTempFiles(jsonTempFolder);
            }
        }

        /// <summary>
        /// Processes bugs to extract AXE data
        /// </summary>
        private List<A11yBugAnalysis> ProcessBugsForAxeData(Workitem_Short[] a11yBugs, string jsonTempFolder, AxeDataRetrievalService axeDataService)
        {
            var bugAnalysisData = new List<A11yBugAnalysis>();

            if (!a11yBugs.Any())
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] No A11Y bugs found to process");
                return bugAnalysisData;
            }

            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Processing all {a11yBugs.Length} bugs found for comprehensive analysis");
            
            var bugCounter = 0;
            foreach (var bug in a11yBugs)
            {
                bugCounter++;
                var bugAnalysis = ProcessSingleBug(bug, bugCounter, a11yBugs.Length, jsonTempFolder, axeDataService);
                bugAnalysisData.Add(bugAnalysis);
            }

            return bugAnalysisData;
        }

        /// <summary>
        /// Processes a single bug for AXE data
        /// </summary>
        private A11yBugAnalysis ProcessSingleBug(Workitem_Short bug, int bugCounter, int totalBugs, string jsonTempFolder, AxeDataRetrievalService axeDataService)
        {
            var bugStartTime = DateTime.Now;
            Console.WriteLine($"\n=== BUG {bugCounter}/{totalBugs} - ID: {bug.id} - Started at {bugStartTime:HH:mm:ss} ===");

            var bugDetails = _workItemApiSteps.GetWorkItem(bug.id);
            var bugAnalysis = CreateBugAnalysisFromWorkItem(bug, bugDetails);
            
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Processing bug {bug.id}: {bugAnalysis.Title}");

            // Use the AXE data service to try multiple data sources
            axeDataService.TryGetAxeDataFromMultipleSources(bugAnalysis, jsonTempFolder);
            
            LogBugProcessingResults(bugAnalysis, bugStartTime, bugCounter, totalBugs);
            
            return bugAnalysis;
        }

        /// <summary>
        /// Creates bug analysis object from work item data
        /// </summary>
        private A11yBugAnalysis CreateBugAnalysisFromWorkItem(Workitem_Short bug, WorkItem bugDetails)
        {
            return new A11yBugAnalysis
            {
                BugId = bug.id,
                Title = bugDetails?.fields?.Title ?? "Unknown",
                State = bugDetails?.fields?.State ?? "Unknown",
                AreaPath = bugDetails?.fields?.AreaPath ?? "Unknown",
                AssignedTo = bugDetails?.fields?.AssignedTo?.displayName ?? "Unassigned",
                CreatedDate = bugDetails?.fields?.CreatedDate ?? DateTime.MinValue,
                Description = "Description field not available in this model"
            };
        }

        /// <summary>
        /// Generates the Excel report using the consolidated AXE report generator
        /// </summary>
        public string GenerateReport(List<A11yBugAnalysis> bugAnalysisData, string outputFilePath)
        {
            try
            {
                var reportGenerator = new AxeReportGenerator();
                var reportPath = reportGenerator.GenerateReportFromBugAnalysis(bugAnalysisData, outputFilePath);
                
                if (!string.IsNullOrEmpty(reportPath) && File.Exists(reportPath))
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Excel report generation completed at: {reportPath}");
                    return reportPath;
                }
                else
                {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Failed to generate Excel report");
                    return string.Empty;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error generating Excel report: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Calculates analysis statistics
        /// </summary>
        private Models.A11yAnalysisStatistics CalculateStatistics(List<A11yBugAnalysis> bugAnalysisData, DateTime overallStart)
        {
            var totalTime = (DateTime.Now - overallStart).TotalSeconds;
            var bugsWithAxeData = bugAnalysisData.Count(b => b.HasAxeData);
            
            return new Models.A11yAnalysisStatistics
            {
                TotalExecutionTime = totalTime,
                TotalBugsAnalyzed = bugAnalysisData.Count,
                BugsWithAxeJson = bugsWithAxeData,
                BugsWithoutAxeJson = bugAnalysisData.Count - bugsWithAxeData,
                JsonDiscoveryRate = bugAnalysisData.Count > 0 ? (double)bugsWithAxeData / bugAnalysisData.Count * 100 : 0,
                TotalAxeViolations = bugAnalysisData.Sum(b => b.ViolationCount),
                AverageViolationsPerBug = bugAnalysisData.Count > 0 ? (double)bugAnalysisData.Sum(b => b.ViolationCount) / bugAnalysisData.Count : 0,
                AverageTimePerBug = bugAnalysisData.Count > 0 ? totalTime / bugAnalysisData.Count : 0
            };
        }

        /// <summary>
        /// Logs processing results for a bug
        /// </summary>
        private void LogBugProcessingResults(A11yBugAnalysis bugAnalysis, DateTime bugStartTime, int bugCounter, int totalBugs)
        {
            var bugEndTime = DateTime.Now;
            var bugTotalTime = (bugEndTime - bugStartTime).TotalSeconds;
            var estimatedTimeRemaining = bugTotalTime * (totalBugs - bugCounter);
            
            Console.WriteLine($"=== BUG {bugCounter}/{totalBugs} COMPLETED in {bugTotalTime:F1}s at {bugEndTime:HH:mm:ss} ===");
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Progress: {bugCounter}/{totalBugs} ({100.0 * bugCounter / totalBugs:F1}%)");
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Estimated time remaining: {TimeSpan.FromSeconds(estimatedTimeRemaining):mm\\:ss}");
            
            if (bugTotalTime > 180)
            {
                Console.WriteLine($"WARNING: Bug {bugAnalysis.BugId} took {bugTotalTime:F1}s - slower than expected!");
            }
        }

        /// <summary>
        /// Cleans up temporary files using utility method
        /// </summary>
        private void CleanupTempFiles(string jsonTempFolder)
        {
            AxeDataUtility.SafeDeleteDirectory(jsonTempFolder);
        }
    }
}