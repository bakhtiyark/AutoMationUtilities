using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using ADOCore;
using ADOCore.Models;
using ADOCore.Models.WiqlQuery;
using ADOCore.Steps;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Comprehensive Axe accessibility analysis utility
    /// </summary>
    public class AxeAccessibilityAnalyzer
    {
        #region Analysis Models

        public class ViolationAnalysis
        {
            public string RuleId { get; set; }
            public string Description { get; set; }
            public string Help { get; set; }
            public string HelpUrl { get; set; }
            public string Impact { get; set; }
            public int TotalInstances { get; set; }
            public int AffectedPages { get; set; }
            public List<string> CommonElements { get; set; } = new List<string>();
            public List<string> AffectedUrls { get; set; } = new List<string>();
            public List<string> Tags { get; set; } = new List<string>();
            public string Priority { get; set; }
            public string Category { get; set; }
            public string Status { get; set; } = "To Do";
            public string AssignedTo { get; set; } = "";
            public string Notes { get; set; } = "";
            public List<ViolationInstance> Instances { get; set; } = new List<ViolationInstance>();
        }

        public class ViolationInstance
        {
            public string SourceFile { get; set; }
            public string Url { get; set; }
            public string Html { get; set; }
            public List<string> Selectors { get; set; } = new List<string>();
            public string Impact { get; set; }
            public string FailureSummary { get; set; }
        }

        public class AnalysisSummary
        {
            public int TotalViolations { get; set; }
            public int TotalRules { get; set; }
            public int TotalPages { get; set; }
            public int CriticalCount { get; set; }
            public int SeriousCount { get; set; }
            public int ModerateCount { get; set; }
            public int MinorCount { get; set; }
            public Dictionary<string, int> CategoryBreakdown { get; set; } = new Dictionary<string, int>();
            public List<ViolationAnalysis> TopViolations { get; set; } = new List<ViolationAnalysis>();
        }

        #endregion

        #region Core Analysis Methods

        /// <summary>
        /// Parse AXE violations from a JSON file
        /// </summary>
        public static List<AxeViolation> ParseAxeViolations(string axeJsonPath)
        {
            return AxeDataUtility.ParseAxeViolationsFromFile(axeJsonPath);
        }

        /// <summary>
        /// Generates a comprehensive axe analysis report from JSON files
        /// </summary>
        public static string ExportAccessibilityAnalysis(string sourceFolder, string outputPath)
        {
            if (string.IsNullOrEmpty(sourceFolder) || !Directory.Exists(sourceFolder))
                throw new DirectoryNotFoundException($"Source folder not found: {sourceFolder}");

            var reportGenerator = new AxeReportGenerator();
            var fileName = $"Axe_Action_Items_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            var fullPath = Path.Combine(outputPath, fileName);

            return reportGenerator.GenerateReportFromJsonFolder(sourceFolder, fullPath);
        }

        /// <summary>
        /// Analyzes all axe JSON files in a folder and returns comprehensive analysis
        /// </summary>
        public static AnalysisSummary AnalyzeAxeJsonFiles(string folderPath)
        {
            var allViolations = new List<ViolationAnalysis>();
            var jsonFiles = Directory.GetFiles(folderPath, "*.json", SearchOption.AllDirectories);
            var processedUrls = new HashSet<string>();

            foreach (var jsonFile in jsonFiles)
            {
                try
                {
                    var axeResults = ParseAxeJsonFile(jsonFile);
                    foreach (var result in axeResults)
                    {
                        processedUrls.Add(result.url ?? Path.GetFileNameWithoutExtension(jsonFile));
                        ProcessAxeResult(result, jsonFile, allViolations);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing {jsonFile}: {ex.Message}");
                }
            }

            return CreateAnalysisSummary(allViolations, processedUrls.Count);
        }

        private static List<AxeResult> ParseAxeJsonFile(string filePath)
        {
            var jsonContent = File.ReadAllText(filePath);
            var results = new List<AxeResult>();

            try
            {
                // Try parsing as single result first
                var singleResult = JsonSerializer.Deserialize<AxeResult>(jsonContent);
                if (singleResult?.violations != null)
                {
                    results.Add(singleResult);
                    return results;
                }
            }
            catch
            {
                // If single result fails, try as array or violations-only format
            }

            try
            {
                // Try parsing as array of results
                var arrayResults = JsonSerializer.Deserialize<List<AxeResult>>(jsonContent);
                if (arrayResults != null)
                {
                    results.AddRange(arrayResults);
                    return results;
                }
            }
            catch
            {
                // Continue to violations-only format
            }

            try
            {
                // Try parsing as violations-only format
                var violationsOnly = JsonSerializer.Deserialize<Dictionary<string, List<AxeViolation>>>(jsonContent);
                if (violationsOnly?.ContainsKey("violations") == true)
                {
                    results.Add(new AxeResult
                    {
                        url = Path.GetFileNameWithoutExtension(filePath),
                        timestamp = DateTime.Now,
                        violations = violationsOnly["violations"]
                    });
                }
            }
            catch (Exception ex)
            {
                throw new InvalidDataException($"Unable to parse axe JSON file {filePath}: {ex.Message}");
            }

            return results;
        }

        private static void ProcessAxeResult(AxeResult result, string sourceFile, List<ViolationAnalysis> allViolations)
        {
            foreach (var violation in result.violations)
            {
                var existing = allViolations.FirstOrDefault(v => v.RuleId == violation.id);
                if (existing == null)
                {
                    existing = new ViolationAnalysis
                    {
                        RuleId = violation.id,
                        Description = violation.description,
                        Help = violation.help,
                        HelpUrl = violation.helpUrl,
                        Impact = violation.impact,
                        Tags = violation.tags,
                        Priority = GetPriorityFromImpact(violation.impact),
                        Category = GetCategoryFromTags(violation.tags)
                    };
                    allViolations.Add(existing);
                }

                existing.TotalInstances += violation.nodes?.Count ?? 0;
                if (!existing.AffectedUrls.Contains(result.url))
                    existing.AffectedUrls.Add(result.url);

                // Process nodes for common elements
                foreach (var node in violation.nodes ?? new List<AxeNode>())
                {
                    existing.Instances.Add(new ViolationInstance
                    {
                        SourceFile = Path.GetFileName(sourceFile),
                        Url = result.url,
                        Html = node.html,
                        Selectors = node.target,
                        Impact = node.impact ?? violation.impact,
                        FailureSummary = node.failureSummary
                    });
                }

                existing.CommonElements = ExtractCommonElements(existing.Instances);
                existing.AffectedPages = existing.AffectedUrls.Count;
            }
        }

        private static List<string> ExtractCommonElements(List<ViolationInstance> instances)
        {
            var elements = new Dictionary<string, int>();

            foreach (var instance in instances)
            {
                // Extract HTML tags
                if (!string.IsNullOrEmpty(instance.Html))
                {
                    var tagMatch = Regex.Match(instance.Html, @"<(\w+)");
                    if (tagMatch.Success)
                    {
                        var tag = tagMatch.Groups[1].Value.ToLower();
                        elements[tag] = elements.GetValueOrDefault(tag, 0) + 1;
                    }
                }

                // Count selectors
                foreach (var selector in instance.Selectors)
                {
                    elements[selector] = elements.GetValueOrDefault(selector, 0) + 1;
                }
            }

            return elements.Where(e => e.Value > 1)
                          .OrderByDescending(e => e.Value)
                          .Take(5)
                          .Select(e => $"{e.Key} ({e.Value}x)")
                          .ToList();
        }

        private static string GetPriorityFromImpact(string impact)
        {
            return AxeDataUtility.GetPriorityFromImpact(impact);
        }

        private static string GetCategoryFromTags(List<string> tags)
        {
            return AxeDataUtility.GetCategoryFromTags(tags);
        }

        private static AnalysisSummary CreateAnalysisSummary(List<ViolationAnalysis> violations, int totalPages)
        {
            return new AnalysisSummary
            {
                TotalViolations = violations.Sum(v => v.TotalInstances),
                TotalRules = violations.Count,
                TotalPages = totalPages,
                CriticalCount = violations.Where(v => v.Impact == "critical").Sum(v => v.TotalInstances),
                SeriousCount = violations.Where(v => v.Impact == "serious").Sum(v => v.TotalInstances),
                ModerateCount = violations.Where(v => v.Impact == "moderate").Sum(v => v.TotalInstances),
                MinorCount = violations.Where(v => v.Impact == "minor").Sum(v => v.TotalInstances),
                CategoryBreakdown = violations.GroupBy(v => v.Category)
                                           .ToDictionary(g => g.Key, g => g.Sum(v => v.TotalInstances)),
                TopViolations = violations.OrderBy(v => GetImpactPriority(v.Impact))
                                        .ThenByDescending(v => v.TotalInstances)
                                        .ToList()
            };
        }

        private static int GetImpactPriority(string impact)
        {
            return AxeDataUtility.GetImpactPriority(impact);
        }

        #endregion

        #region Excel Report Generation

        private static void CreateExcelReport(AnalysisSummary summary, string outputPath)
        {
            using var workbook = new XLWorkbook();

            CreateActionItemsWorksheet(workbook, summary);
            CreateSummaryWorksheet(workbook, summary);
            CreateByRuleWorksheet(workbook, summary);
            CreateByPageWorksheet(workbook, summary);
            CreateRawDataWorksheet(workbook, summary);

            workbook.SaveAs(outputPath);
        }

        /// <summary>
        /// Main Action Items worksheet
        /// </summary>
        private static void CreateActionItemsWorksheet(XLWorkbook workbook, AnalysisSummary summary)
        {
            var worksheet = workbook.Worksheets.Add("Action Items");
            
            var headers = new[]
            {
                "Priority", "Rule ID", "Category", "Issue Description", "How to Fix",
                "Instances", "Pages", "Common Elements", "Status", "Assigned To", "Notes"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.DarkBlue;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            // Data rows
            int row = 2;
            foreach (var violation in summary.TopViolations)
            {
                worksheet.Cell(row, 1).Value = violation.Priority;
                worksheet.Cell(row, 2).Value = violation.RuleId;
                worksheet.Cell(row, 3).Value = violation.Category;
                worksheet.Cell(row, 4).Value = violation.Description;
                worksheet.Cell(row, 5).Value = violation.Help;
                worksheet.Cell(row, 6).Value = violation.TotalInstances;
                worksheet.Cell(row, 7).Value = violation.AffectedPages;
                worksheet.Cell(row, 8).Value = string.Join("; ", violation.CommonElements.Take(3));
                worksheet.Cell(row, 9).Value = violation.Status;
                worksheet.Cell(row, 10).Value = violation.AssignedTo;
                worksheet.Cell(row, 11).Value = violation.Notes;

                // Color code by priority
                var priorityColor = GetPriorityColor(violation.Priority);
                worksheet.Cell(row, 1).Style.Fill.BackgroundColor = priorityColor;

                // Add hyperlink to help URL
                if (!string.IsNullOrEmpty(violation.HelpUrl))
                {
                    worksheet.Cell(row, 5).Hyperlink = new XLHyperlink(violation.HelpUrl);
                    worksheet.Cell(row, 5).Style.Font.FontColor = XLColor.Blue;
                    worksheet.Cell(row, 5).Style.Font.Underline = XLFontUnderlineValues.Single;
                }

                row++;
            }

            // Auto-fit columns
            worksheet.ColumnsUsed().AdjustToContents();
            
            // Freeze header row
            worksheet.SheetView.FreezeRows(1);
        }

        /// <summary>
        /// Summary Dashboard - overview statistics
        /// </summary>
        private static void CreateSummaryWorksheet(XLWorkbook workbook, AnalysisSummary summary)
        {
            var worksheet = workbook.Worksheets.Add("Summary");
            
            // Title
            worksheet.Cell(1, 1).Value = "Axe Accessibility Analysis Summary";
            worksheet.Cell(1, 1).Style.Font.FontSize = 18;
            worksheet.Cell(1, 1).Style.Font.Bold = true;
            worksheet.Range(1, 1, 1, 6).Merge();

            // Key metrics
            int row = 3;
            var metrics = new[]
            {
                ("Generated On:", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")),
                ("Total Violations:", summary.TotalViolations.ToString()),
                ("Total Rules with Issues:", summary.TotalRules.ToString()),
                ("Total Pages Affected:", summary.TotalPages.ToString()),
                ("Critical Issues:", summary.CriticalCount.ToString()),
                ("Serious Issues:", summary.SeriousCount.ToString()),
                ("Moderate Issues:", summary.ModerateCount.ToString()),
                ("Minor Issues:", summary.MinorCount.ToString())
            };

            foreach (var (label, value) in metrics)
            {
                worksheet.Cell(row, 1).Value = label;
                worksheet.Cell(row, 1).Style.Font.Bold = true;
                worksheet.Cell(row, 2).Value = value;
                row++;
            }

            // Category breakdown
            row += 2;
            worksheet.Cell(row, 1).Value = "Issues by Category";
            worksheet.Cell(row, 1).Style.Font.Bold = true;
            worksheet.Cell(row, 1).Style.Font.FontSize = 14;
            row++;

            foreach (var category in summary.CategoryBreakdown)
            {
                worksheet.Cell(row, 1).Value = category.Key;
                worksheet.Cell(row, 2).Value = category.Value;
                row++;
            }

            // Top 10 issues
            row += 2;
            worksheet.Cell(row, 1).Value = "Top 10 Issues by Frequency";
            worksheet.Cell(row, 1).Style.Font.Bold = true;
            worksheet.Cell(row, 1).Style.Font.FontSize = 14;
            row++;

            // Headers for top issues table
            var topHeaders = new[] { "Rule ID", "Description", "Priority", "Instances", "Pages" };
            for (int i = 0; i < topHeaders.Length; i++)
            {
                worksheet.Cell(row, i + 1).Value = topHeaders[i];
                worksheet.Cell(row, i + 1).Style.Font.Bold = true;
                worksheet.Cell(row, i + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
            }
            row++;

            var topIssues = summary.TopViolations.Take(10);
            foreach (var issue in topIssues)
            {
                worksheet.Cell(row, 1).Value = issue.RuleId;
                worksheet.Cell(row, 2).Value = issue.Description;
                worksheet.Cell(row, 3).Value = issue.Priority;
                worksheet.Cell(row, 4).Value = issue.TotalInstances;
                worksheet.Cell(row, 5).Value = issue.AffectedPages;
                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
        }

        /// <summary>
        /// Detailed analysis by rule
        /// </summary>
        private static void CreateByRuleWorksheet(XLWorkbook workbook, AnalysisSummary summary)
        {
            var worksheet = workbook.Worksheets.Add("By Rule");
            
            var headers = new[]
            {
                "Rule ID", "Description", "Help", "Help URL", "Priority", "Category",
                "Total Instances", "Pages Affected", "Common Elements", "Tags"
            };

            // Header row
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightBlue;
            }

            // Data rows
            int row = 2;
            foreach (var violation in summary.TopViolations)
            {
                worksheet.Cell(row, 1).Value = violation.RuleId;
                worksheet.Cell(row, 2).Value = violation.Description;
                worksheet.Cell(row, 3).Value = violation.Help;
                worksheet.Cell(row, 4).Value = violation.HelpUrl;
                worksheet.Cell(row, 5).Value = violation.Priority;
                worksheet.Cell(row, 6).Value = violation.Category;
                worksheet.Cell(row, 7).Value = violation.TotalInstances;
                worksheet.Cell(row, 8).Value = violation.AffectedPages;
                worksheet.Cell(row, 9).Value = string.Join("; ", violation.CommonElements);
                worksheet.Cell(row, 10).Value = string.Join(", ", violation.Tags);

                // Add hyperlink
                if (!string.IsNullOrEmpty(violation.HelpUrl))
                {
                    worksheet.Cell(row, 4).Hyperlink = new XLHyperlink(violation.HelpUrl);
                    worksheet.Cell(row, 4).Style.Font.FontColor = XLColor.Blue;
                    worksheet.Cell(row, 4).Style.Font.Underline = XLFontUnderlineValues.Single;
                }

                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        /// <summary>
        /// Analysis by page/URL
        /// </summary>
        private static void CreateByPageWorksheet(XLWorkbook workbook, AnalysisSummary summary)
        {
            var worksheet = workbook.Worksheets.Add("By Page");
            
            // Group violations by page
            var pageAnalysis = summary.TopViolations
                .SelectMany(v => v.AffectedUrls.Select(url => new { Url = url, Violation = v }))
                .GroupBy(x => x.Url)
                .Select(g => new
                {
                    Url = g.Key,
                    TotalViolations = g.Sum(x => x.Violation.TotalInstances),
                    CriticalCount = g.Where(x => x.Violation.Priority == "Critical").Sum(x => x.Violation.TotalInstances),
                    HighCount = g.Where(x => x.Violation.Priority == "High").Sum(x => x.Violation.TotalInstances),
                    MediumCount = g.Where(x => x.Violation.Priority == "Medium").Sum(x => x.Violation.TotalInstances),
                    LowCount = g.Where(x => x.Violation.Priority == "Low").Sum(x => x.Violation.TotalInstances),
                    RuleCount = g.Count()
                })
                .OrderByDescending(x => x.TotalViolations)
                .ToList();

            // Headers
            var headers = new[] { "Page/URL", "Total Violations", "Critical", "High", "Medium", "Low", "Rules" };
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGreen;
            }

            // Data
            int row = 2;
            foreach (var page in pageAnalysis)
            {
                worksheet.Cell(row, 1).Value = page.Url;
                worksheet.Cell(row, 2).Value = page.TotalViolations;
                worksheet.Cell(row, 3).Value = page.CriticalCount;
                worksheet.Cell(row, 4).Value = page.HighCount;
                worksheet.Cell(row, 5).Value = page.MediumCount;
                worksheet.Cell(row, 6).Value = page.LowCount;
                worksheet.Cell(row, 7).Value = page.RuleCount;
                row++;
            }

            worksheet.ColumnsUsed().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        /// <summary>
        /// Raw data with all violation instances
        /// </summary>
        private static void CreateRawDataWorksheet(XLWorkbook workbook, AnalysisSummary summary)
        {
            var worksheet = workbook.Worksheets.Add("Raw Data");
            
            var headers = new[]
            {
                "Rule ID", "Page/URL", "Priority", "Element", "Selector", "HTML", "Description", "Source File"
            };

            // Headers
            for (int i = 0; i < headers.Length; i++)
            {
                var cell = worksheet.Cell(1, i + 1);
                cell.Value = headers[i];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.Gray;
            }

            // Data
            int row = 2;
            foreach (var violation in summary.TopViolations)
            {
                foreach (var instance in violation.Instances)
                {
                    worksheet.Cell(row, 1).Value = violation.RuleId;
                    worksheet.Cell(row, 2).Value = instance.Url;
                    worksheet.Cell(row, 3).Value = violation.Priority;
                    worksheet.Cell(row, 4).Value = ExtractTagName(instance.Html);
                    worksheet.Cell(row, 5).Value = string.Join(", ", instance.Selectors);
                    worksheet.Cell(row, 6).Value = instance.Html;
                    worksheet.Cell(row, 7).Value = violation.Description;
                    worksheet.Cell(row, 8).Value = instance.SourceFile;
                    row++;
                }
            }

            worksheet.ColumnsUsed().AdjustToContents();
            worksheet.SheetView.FreezeRows(1);
        }

        #endregion

        #region Helper Methods

        private static XLColor GetPriorityColor(string priority)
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

        private static string ExtractTagName(string html)
        {
            if (string.IsNullOrEmpty(html)) return "";
            var match = Regex.Match(html, @"<(\w+)");
            return match.Success ? match.Groups[1].Value.ToUpper() : "";
        }

        #endregion
    }
}
