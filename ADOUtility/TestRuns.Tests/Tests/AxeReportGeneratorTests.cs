using ADOCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SharedCore.Settings;
using System;
using System.IO;
using System.Linq;
using System.Text;
using TestRuns.Tests.Models;
using TestRuns.Tests.Utilities;

namespace TestRuns.Tests
{
    /// <summary>
    /// Unit tests for AXE accessibility report generation functionality
    /// </summary>
    [TestClass]
    public class AxeReportGeneratorTests
    {
        #region Fields

        private TestRunTestSettings testSettings;
        private AdoSettings adoSettings;
        private AxeReportSettings axeReportSettings;

        #endregion

        /// <summary>
        /// Initialize test dependencies and settings
        /// </summary>
        [TestInitialize]
        public void TestInit()
        {
            var testSettingsReader = new SettingsReader("TestRunTestConfig.json");
            testSettings = new TestRunTestSettings(testSettingsReader);

            var adoSettingsReader = new SettingsReader("ADOconfig.json");
            adoSettings = new AdoSettings(adoSettingsReader);
            
            axeReportSettings = AxeReportSettings.LoadFromFile("axereportsettings.json");
        }

        /// <summary>
        /// Generates AXE accessibility report from local JSON files
        /// </summary>
        [TestMethod]
        public void GenerateAxeReportFromLocalFiles()
        {
            var sourceFolder = testSettings.AxeSourceFolderPath;
            var outputFolder = testSettings.SaveFolder;

            ValidateSourceConfiguration(sourceFolder);

            try
            {
                var reportPath = AxeAccessibilityAnalyzer.ExportAccessibilityAnalysis(sourceFolder, outputFolder);
                
                Assert.IsTrue(File.Exists(reportPath), $"Report file was not created at: {reportPath}");
            }
            catch (Exception ex)
            {
                Assert.Fail($"Failed to generate axe report: {ex.Message}");
            }
        }

        /// <summary>
        /// Generates A11Y bug analysis report with enhanced JSON retrieval logic.
        /// This method searches for AXE JSON data from multiple sources:
        /// 1. PBI/Bug attachments - JSON files directly attached to the bug work item
        /// 2. Linked Test Cases - test cases linked via relationships, searching their execution history
        /// </summary>
        [TestMethod]
        public void GetA11yBugAnalysisReportWithAdoData()
        {
            var reportGenerator = new Utilities.A11yBugReportGenerator(adoSettings, testSettings, axeReportSettings);
            var analysisResult = reportGenerator.ExecuteAnalysisWorkflow();
            
            ValidateAnalysisResults(analysisResult);
        }

        #region Validation Methods

        /// <summary>
        /// Validates source folder configuration
        /// </summary>
        private void ValidateSourceConfiguration(string sourceFolder)
        {
            if (string.IsNullOrEmpty(sourceFolder))
            {
                Assert.Inconclusive("AxeSourceFolderPath not configured in TestRunTestConfig.json");
            }

            if (!Directory.Exists(sourceFolder))
            {
                Assert.Inconclusive($"Source folder does not exist: {sourceFolder}");
            }
        }

        /// <summary>
        /// Validates the results of the A11Y bug analysis
        /// </summary>
        private void ValidateAnalysisResults(A11yAnalysisResult analysisResult)
        {
            if (!analysisResult.Success)
            {
                Assert.Fail("A11Y bug analysis workflow did not complete successfully");
            }

            Assert.IsTrue(File.Exists(analysisResult.ReportPath), 
                $"Analysis report was not created at: {analysisResult.ReportPath}");

            // Log comprehensive summary
            var summary = GenerateAnalysisSummary(analysisResult);
            Console.WriteLine(summary);
            
            // Mark as inconclusive to show results without failing
            Assert.Inconclusive(summary);
        }

        /// <summary>
        /// Generates a comprehensive summary of analysis results
        /// </summary>
        private string GenerateAnalysisSummary(A11yAnalysisResult analysisResult)
        {
            var summary = new StringBuilder();
            
            summary.AppendLine("=== A11Y BUG ANALYSIS SUMMARY ===");
            summary.AppendLine($"Report Path: {analysisResult.ReportPath}");
            summary.AppendLine($"Total Execution Time: {analysisResult.Statistics.TotalExecutionTime:F1} seconds");
            summary.AppendLine($"Total Bugs Analyzed: {analysisResult.Statistics.TotalBugsAnalyzed}");
            summary.AppendLine($"Bugs with AXE Data: {analysisResult.Statistics.BugsWithAxeJson}");
            summary.AppendLine($"Bugs without AXE Data: {analysisResult.Statistics.BugsWithoutAxeJson}");
            summary.AppendLine($"JSON Discovery Rate: {analysisResult.Statistics.JsonDiscoveryRate:F1}%");
            summary.AppendLine($"Total AXE Violations: {analysisResult.Statistics.TotalAxeViolations}");
            summary.AppendLine($"Average Violations per Bug: {analysisResult.Statistics.AverageViolationsPerBug:F1}");
            summary.AppendLine($"Average Time per Bug: {analysisResult.Statistics.AverageTimePerBug:F1} seconds");

            if (analysisResult.BugAnalysisData.Any())
            {
                var bugsWithData = analysisResult.BugAnalysisData.Where(b => b.HasAxeData).Take(5).ToList();
                if (bugsWithData.Any())
                {
                    summary.AppendLine("\nSample Bugs with AXE Data:");
                    foreach (var bug in bugsWithData)
                    {
                        summary.AppendLine($"- Bug {bug.BugId}: {bug.Title} ({bug.ViolationCount} violations from {bug.AxeDataSource})");
                    }
                }
            }

            return summary.ToString();
        }

        #endregion
    }
}

