using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using ADOCore.Models;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Consolidated AXE report generator that creates comprehensive Excel reports from AXE data
    /// </summary>
    public class AxeReportGenerator
    {
        #region Report Models

        /// <summary>
        /// Represents a consolidated violation for reporting
        /// </summary>
        public class ViolationSummary
        {
            public string RuleId { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string Help { get; set; } = string.Empty;
            public string HelpUrl { get; set; } = string.Empty;
            public string Impact { get; set; } = string.Empty;
            public string Priority { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public int TotalInstances { get; set; }
            public int AffectedPages { get; set; }
            public List<string> AffectedUrls { get; set; } = new();
            public List<string> CommonElements { get; set; } = new();
            public List<string> Tags { get; set; } = new();
        }

        /// <summary>
        /// Represents an individual violation instance
        /// </summary>
        public class ViolationInstance
        {
            public string RuleId { get; set; } = string.Empty;
            public string Url { get; set; } = string.Empty;
            public string Impact { get; set; } = string.Empty;
            public string Html { get; set; } = string.Empty;
            public string Selector { get; set; } = string.Empty;
            public string FailureSummary { get; set; } = string.Empty;
            public string SourceFile { get; set; } = string.Empty;
        }

        #endregion

        #region Main Report Generation Methods

        /// <summary>
        /// Generates a comprehensive AXE accessibility report from bug analysis data
        /// </summary>
        /// <param name="bugAnalysisData">List of A11Y bug analysis data</param>
        /// <param name="outputPath">Output file path</param>
        /// <returns>Path to the generated report</returns>
        public string GenerateReportFromBugAnalysis(List<A11yBugAnalysis> bugAnalysisData, string outputPath)
        {
            if (bugAnalysisData?.Any() != true)
            {
                Console.WriteLine("No bug analysis data provided for report generation");
                return string.Empty;
            }

            try
            {
                var bugsWithAxeData = bugAnalysisData.Where(b => b.HasAxeData).ToList();
                Console.WriteLine($"Generating report for {bugAnalysisData.Count} bugs ({bugsWithAxeData.Count} with AXE data)");

                var violations = ExtractViolationsFromBugs(bugsWithAxeData);
                var violationSummaries = ConsolidateViolations(violations);

                using var workbook = new XLWorkbook();
                CreateBugAnalysisSummarySheet(workbook, bugAnalysisData);
                CreateViolationSummarySheet(workbook, violationSummaries);
                CreateDetailedViolationsSheet(workbook, violations);
                CreateRawDataSheet(workbook, violations);

                workbook.SaveAs(outputPath);
                Console.WriteLine($"AXE accessibility report saved to: {outputPath}");
                return outputPath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating AXE report: {ex.Message}");
                return string.Empty;
            }
        }

        /// <summary>
        /// Generates a comprehensive AXE report from a folder of JSON files
        /// </summary>
        /// <param name="jsonFolderPath">Folder containing AXE JSON files</param>
        /// <param name="outputPath">Output file path</param>
        /// <returns>Path to the generated report</returns>
        public string GenerateReportFromJsonFolder(string jsonFolderPath, string outputPath)
        {
            if (!Directory.Exists(jsonFolderPath))
            {
                Console.WriteLine($"JSON folder not found: {jsonFolderPath}");
                return string.Empty;
            }

            try
            {
                var jsonFiles = AxeDataUtility.FindAxeJsonFiles(jsonFolderPath);
                if (!jsonFiles.Any())
                {
                    Console.WriteLine("No valid AXE JSON files found in the specified folder");
                    return string.Empty;
                }

                Console.WriteLine($"Processing {jsonFiles.Count} AXE JSON files");
                var violations = ExtractViolationsFromJsonFiles(jsonFiles);
                var violationSummaries = ConsolidateViolations(violations);

                using var workbook = new XLWorkbook();
                CreateOverviewSheet(workbook, jsonFiles.Count, violations.Count);
                CreateViolationSummarySheet(workbook, violationSummaries);
                CreateDetailedViolationsSheet(workbook, violations);
                CreateByPageSheet(workbook, violations);
                CreateRawDataSheet(workbook, violations);

                workbook.SaveAs(outputPath);
                Console.WriteLine($"AXE accessibility report saved to: {outputPath}");
                return outputPath;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating AXE report from JSON folder: {ex.Message}");
                return string.Empty;
            }
        }

        #endregion

        #region Data Extraction Methods

        /// <summary>
        /// Extracts violations from bug analysis data
        /// </summary>
        private List<ViolationInstance> ExtractViolationsFromBugs(List<A11yBugAnalysis> bugsWithAxeData)
        {
            var violations = new List<ViolationInstance>();

            foreach (var bug in bugsWithAxeData)
            {
                if (!string.IsNullOrEmpty(bug.AxeJsonPath) && File.Exists(bug.AxeJsonPath))
                {
                    var bugViolations = ExtractViolationsFromJsonFile(bug.AxeJsonPath);
                    violations.AddRange(bugViolations);
                }
            }

            return violations;
        }

        /// <summary>
        /// Extracts violations from multiple JSON files
        /// </summary>
        private List<ViolationInstance> ExtractViolationsFromJsonFiles(List<string> jsonFiles)
        {
            var allViolations = new List<ViolationInstance>();

            foreach (var jsonFile in jsonFiles)
            {
                try
                {
                    var violations = ExtractViolationsFromJsonFile(jsonFile);
                    allViolations.AddRange(violations);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing {jsonFile}: {ex.Message}");
                }
            }

            return allViolations;
        }

        /// <summary>
        /// Extracts violations from a single JSON file
        /// </summary>
        private List<ViolationInstance> ExtractViolationsFromJsonFile(string jsonFilePath)
        {
            var violations = new List<ViolationInstance>();

            try
            {
                var axeViolations = AxeDataUtility.ParseAxeViolationsFromFile(jsonFilePath);
                var sourceFileName = Path.GetFileName(jsonFilePath);
                var url = ExtractUrlFromJsonFile(jsonFilePath);

                foreach (var violation in axeViolations)
                {
                    foreach (var node in violation.nodes ?? new List<AxeNode>())
                    {
                        violations.Add(new ViolationInstance
                        {
                            RuleId = violation.id,
                            Url = url,
                            Impact = node.impact ?? violation.impact,
                            Html = node.html,
                            Selector = string.Join(", ", node.target ?? new List<string>()),
                            FailureSummary = node.failureSummary,
                            SourceFile = sourceFileName
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error extracting violations from {jsonFilePath}: {ex.Message}");
            }

            return violations;
        }

        /// <summary>
        /// Extracts URL from JSON file if available
        /// </summary>
        private string ExtractUrlFromJsonFile(string jsonFilePath)
        {
            try
            {
                var jsonContent = File.ReadAllText(jsonFilePath);
                var jsonDoc = JsonDocument.Parse(jsonContent);
                
                if (jsonDoc.RootElement.TryGetProperty("url", out var urlElement))
                {
                    return urlElement.GetString() ?? Path.GetFileNameWithoutExtension(jsonFilePath);
                }
            }
            catch
            {
                // Fallback to filename if URL extraction fails
            }

            return Path.GetFileNameWithoutExtension(jsonFilePath);
        }

        #endregion

        #region Data Consolidation Methods

        /// <summary>
        /// Consolidates violations by rule ID for summary reporting
        /// </summary>
        private List<ViolationSummary> ConsolidateViolations(List<ViolationInstance> violations)
        {
            return violations
                .GroupBy(v => v.RuleId)
                .Select(g => new ViolationSummary
                {
                    RuleId = g.Key,
                    Description = GetViolationDescription(g.Key),
                    Help = GetViolationHelp(g.Key),
                    HelpUrl = GetViolationHelpUrl(g.Key),
                    Impact = g.OrderBy(v => AxeDataUtility.GetImpactPriority(v.Impact)).First().Impact,
                    Priority = AxeDataUtility.GetPriorityFromImpact(g.First().Impact),
                    Category = "Accessibility", // Default category
                    TotalInstances = g.Count(),
                    AffectedPages = g.Select(v => v.Url).Distinct().Count(),
                    AffectedUrls = g.Select(v => v.Url).Distinct().ToList(),
                    CommonElements = ExtractCommonElements(g.ToList())
                })
                .OrderBy(v => AxeDataUtility.GetImpactPriority(v.Impact))
                .ThenByDescending(v => v.TotalInstances)
                .ToList();
        }

        /// <summary>
        /// Extracts common elements from violation instances
        /// </summary>
        private List<string> ExtractCommonElements(List<ViolationInstance> instances)
        {
            var elementCounts = new Dictionary<string, int>();

            foreach (var instance in instances)
            {
                if (!string.IsNullOrEmpty(instance.Html))
                {
                    var tag = ExtractHtmlTag(instance.Html);
                    if (!string.IsNullOrEmpty(tag))
                    {
                        elementCounts[tag] = elementCounts.GetValueOrDefault(tag, 0) + 1;
                    }
                }

                if (!string.IsNullOrEmpty(instance.Selector))
                {
                    elementCounts[instance.Selector] = elementCounts.GetValueOrDefault(instance.Selector, 0) + 1;
                }
            }

            return elementCounts
                .Where(e => e.Value > 1)
                .OrderByDescending(e => e.Value)
                .Take(3)
                .Select(e => $"{e.Key} ({e.Value}x)")
                .ToList();
        }

        /// <summary>
        /// Extracts HTML tag from HTML content
        /// </summary>
        private string ExtractHtmlTag(string html)
        {
            if (string.IsNullOrEmpty(html)) return string.Empty;
            
            var match = System.Text.RegularExpressions.Regex.Match(html, @"<(\w+)");
            return match.Success ? match.Groups[1].Value.ToLower() : string.Empty;
        }

        #endregion

        #region Excel Sheet Creation Methods

        /// <summary>
        /// Creates bug analysis summary sheet
        /// </summary>
        private void CreateBugAnalysisSummarySheet(XLWorkbook workbook, List<A11yBugAnalysis> bugAnalysisData)
        {
            var worksheet = workbook.Worksheets.Add("Bug Analysis Summary");
            
            // Title
            worksheet.Cell(1, 1).Value = "A11Y Bug Analysis Summary";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;
            worksheet.Range(1, 1, 1, 6).Merge();

            var bugsWithData = bugAnalysisData.Where(b => b.HasAxeData).Count();
            
            // Summary statistics
            int row = 3;
            var stats = new[]
            {
                ("Total Bugs Analyzed", bugAnalysisData.Count.ToString()),
                ("Bugs with AXE Data", bugsWithData.ToString()),
                ("Bugs without AXE Data", (bugAnalysisData.Count - bugsWithData).ToString()),
                ("Data Discovery Rate", $"{(bugAnalysisData.Count > 0 ? (double)bugsWithData / bugAnalysisData.Count * 100 : 0):F1}%"),
                ("Total Violations Found", bugAnalysisData.Sum(b => b.ViolationCount).ToString()),
                ("Report Generated On", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            };

            foreach (var (label, value) in stats)
            {
                worksheet.Cell(row, 1).Value = label;
                worksheet.Cell(row, 1).Style.Font.Bold = true;
                worksheet.Cell(row, 2).Value = value;
                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
        }

        /// <summary>
        /// Creates violation summary sheet
        /// </summary>
        private void CreateViolationSummarySheet(XLWorkbook workbook, List<ViolationSummary> violations)
        {
            var worksheet = workbook.Worksheets.Add("Violation Summary");
            
            var headers = new[]
            {
                "Priority", "Rule ID", "Description", "Impact", "Total Instances", 
                "Affected Pages", "Common Elements", "Help URL"
            };

            // Create headers
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.DarkBlue;
                cell.Style.Font.FontColor = XLColor.White;
            }

            // Data rows
            int row = 2;
            foreach (var violation in violations)
            {
                worksheet.Cell(row, 1).Value = violation.Priority;
                worksheet.Cell(row, 2).Value = violation.RuleId;
                worksheet.Cell(row, 3).Value = violation.Description;
                worksheet.Cell(row, 4).Value = violation.Impact;
                worksheet.Cell(row, 5).Value = violation.TotalInstances;
                worksheet.Cell(row, 6).Value = violation.AffectedPages;
                worksheet.Cell(row, 7).Value = string.Join("; ", violation.CommonElements);
                worksheet.Cell(row, 8).Value = violation.HelpUrl;

                // Color code by priority
                var priorityColor = GetPriorityColor(violation.Priority);
                worksheet.Cell(row, 1).Style.Fill.BackgroundColor = priorityColor;

                // Add hyperlink to help URL
                if (!string.IsNullOrEmpty(violation.HelpUrl))
                {
                    worksheet.Cell(row, 8).Hyperlink = new XLHyperlink(violation.HelpUrl);
                    worksheet.Cell(row, 8).Style.Font.FontColor = XLColor.Blue;
                }

                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        /// <summary>
        /// Creates detailed violations sheet
        /// </summary>
        private void CreateDetailedViolationsSheet(XLWorkbook workbook, List<ViolationInstance> violations)
        {
            var worksheet = workbook.Worksheets.Add("Detailed Violations");
            
            var headers = new[]
            {
                "Rule ID", "URL/Page", "Impact", "Element", "Selector", "HTML", "Failure Summary", "Source File"
            };

            // Create headers
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.Gray;
                cell.Style.Font.FontColor = XLColor.White;
            }

            // Data rows
            int row = 2;
            foreach (var violation in violations.Take(10000)) // Limit to prevent Excel issues
            {
                worksheet.Cell(row, 1).Value = violation.RuleId;
                worksheet.Cell(row, 2).Value = violation.Url;
                worksheet.Cell(row, 3).Value = violation.Impact;
                worksheet.Cell(row, 4).Value = ExtractHtmlTag(violation.Html).ToUpper();
                worksheet.Cell(row, 5).Value = violation.Selector;
                worksheet.Cell(row, 6).Value = violation.Html;
                worksheet.Cell(row, 7).Value = violation.FailureSummary;
                worksheet.Cell(row, 8).Value = violation.SourceFile;
                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        /// <summary>
        /// Creates overview sheet for JSON folder reports
        /// </summary>
        private void CreateOverviewSheet(XLWorkbook workbook, int fileCount, int violationCount)
        {
            var worksheet = workbook.Worksheets.Add("Overview");
            
            worksheet.Cell(1, 1).Value = "AXE Accessibility Analysis Overview";
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Cell(1, 1).Style.Font.FontSize = 16;

            int row = 3;
            worksheet.Cell(row, 1).Value = "Files Processed:";
            worksheet.Cell(row, 1).Style.Font.Bold = true;
            worksheet.Cell(row, 2).Value = fileCount;
            row++;

            worksheet.Cell(row, 1).Value = "Total Violations:";
            worksheet.Cell(row, 1).Style.Font.Bold = true;
            worksheet.Cell(row, 2).Value = violationCount;
            row++;

            worksheet.Cell(row, 1).Value = "Report Generated:";
            worksheet.Cell(row, 1).Style.Font.Bold = true;
            worksheet.Cell(row, 2).Value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            worksheet.ColumnsUsed().AdjustToContents();
        }

        /// <summary>
        /// Creates by-page analysis sheet
        /// </summary>
        private void CreateByPageSheet(XLWorkbook workbook, List<ViolationInstance> violations)
        {
            var worksheet = workbook.Worksheets.Add("By Page");
            
            var pageAnalysis = violations
                .GroupBy(v => v.Url)
                .Select(g => new
                {
                    Url = g.Key,
                    TotalViolations = g.Count(),
                    CriticalCount = g.Count(v => v.Impact == "critical"),
                    SeriousCount = g.Count(v => v.Impact == "serious"),
                    ModerateCount = g.Count(v => v.Impact == "moderate"),
                    MinorCount = g.Count(v => v.Impact == "minor"),
                    UniqueRules = g.Select(v => v.RuleId).Distinct().Count()
                })
                .OrderByDescending(p => p.TotalViolations)
                .ToList();

            var headers = new[] { "Page/URL", "Total Violations", "Critical", "Serious", "Moderate", "Minor", "Unique Rules" };
            
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGreen;
            }

            int row = 2;
            foreach (var page in pageAnalysis)
            {
                worksheet.Cell(row, 1).Value = page.Url;
                worksheet.Cell(row, 2).Value = page.TotalViolations;
                worksheet.Cell(row, 3).Value = page.CriticalCount;
                worksheet.Cell(row, 4).Value = page.SeriousCount;
                worksheet.Cell(row, 5).Value = page.ModerateCount;
                worksheet.Cell(row, 6).Value = page.MinorCount;
                worksheet.Cell(row, 7).Value = page.UniqueRules;
                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        /// <summary>
        /// Creates raw data sheet
        /// </summary>
        private void CreateRawDataSheet(XLWorkbook workbook, List<ViolationInstance> violations)
        {
            var worksheet = workbook.Worksheets.Add("Raw Data");
            
            var headers = new[]
            {
                "Rule ID", "URL", "Impact", "HTML", "Selector", "Failure Summary", "Source File"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            int row = 2;
            foreach (var violation in violations.Take(50000)) // Large limit for raw data
            {
                worksheet.Cell(row, 1).Value = violation.RuleId;
                worksheet.Cell(row, 2).Value = violation.Url;
                worksheet.Cell(row, 3).Value = violation.Impact;
                worksheet.Cell(row, 4).Value = violation.Html;
                worksheet.Cell(row, 5).Value = violation.Selector;
                worksheet.Cell(row, 6).Value = violation.FailureSummary;
                worksheet.Cell(row, 7).Value = violation.SourceFile;
                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Gets priority color for Excel formatting
        /// </summary>
        private XLColor GetPriorityColor(string priority)
        {
            return priority switch
            {
                "Critical" => XLColor.Red,
                "High" => XLColor.Orange,
                "Medium" => XLColor.Yellow,
                "Low" => XLColor.LightGreen,
                _ => XLColor.White
            };
        }

        /// <summary>
        /// Gets violation description (placeholder - would be populated from AXE rule database)
        /// </summary>
        private string GetViolationDescription(string ruleId)
        {
            return $"Accessibility violation: {ruleId}"; // Placeholder implementation
        }

        /// <summary>
        /// Gets violation help text (placeholder)
        /// </summary>
        private string GetViolationHelp(string ruleId)
        {
            return $"Fix accessibility issue for rule: {ruleId}"; // Placeholder implementation
        }

        /// <summary>
        /// Gets violation help URL (placeholder)
        /// </summary>
        private string GetViolationHelpUrl(string ruleId)
        {
            return $"https://dequeuniversity.com/rules/axe/4.4/{ruleId}"; // Standard AXE documentation URL
        }

        #endregion
    }
}