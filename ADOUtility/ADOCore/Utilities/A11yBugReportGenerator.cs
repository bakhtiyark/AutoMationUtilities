using OfficeOpenXml;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using ADOCore.Models;

namespace ADOCore.Utilities
{
    /// <summary>
    /// Generates comprehensive A11Y bug analysis reports matching the example Excel format
    /// </summary>
    public class A11yBugReportGenerator
    {
        public void GenerateReport(List<A11yBugAnalysis> bugData, string outputFilePath)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var package = new ExcelPackage();
            
            var bugsWithJson = bugData.Where(b => b.HasAxeData).ToList();
            var allElements = ExtractAllElementsFromBugs(bugsWithJson);
            var commonSelectors = ExtractCommonSelectors(allElements);
            var ruleViolations = ExtractRuleViolations(bugsWithJson);
            
            // Sheet 1: Summary Statistics (matching Summary subsheet.csv)
            CreateSummarySheet(package, bugData, bugsWithJson, allElements);
            
            // Sheet 2: All Accessibility Elements (matching Elements.csv)
            CreateElementsSheet(package, allElements);
            
            // Sheet 3: Common Selectors (matching Common Selectors.csv)
            CreateCommonSelectorsSheet(package, commonSelectors);
            
            // Sheet 4: Rule References (matching Rule References.csv)
            CreateRuleReferencesSheet(package, ruleViolations, allElements);
            
            var fileInfo = new FileInfo(outputFilePath);
            package.SaveAs(fileInfo);
        }

        /// <summary>
        /// Extract all accessibility elements from bugs with JSON data
        /// </summary>
        private List<AccessibilityElement> ExtractAllElementsFromBugs(List<A11yBugAnalysis> bugsWithJson)
        {
            var elements = new List<AccessibilityElement>();
            
            foreach (var bug in bugsWithJson)
            {
                try
                {
                    if (!string.IsNullOrEmpty(bug.AxeJsonPath) && File.Exists(bug.AxeJsonPath))
                    {
                        var jsonContent = File.ReadAllText(bug.AxeJsonPath);
                        var axeData = JsonSerializer.Deserialize<JsonElement>(jsonContent);
                        
                        if (axeData.TryGetProperty("violations", out var violations))
                        {
                            foreach (var violation in violations.EnumerateArray())
                            {
                                var impact = violation.TryGetProperty("impact", out var impactProp) 
                                    ? impactProp.GetString() ?? "unknown" 
                                    : "unknown";
                                    
                                var ruleId = violation.TryGetProperty("id", out var idProp) 
                                    ? idProp.GetString() ?? "unknown-rule" 
                                    : "unknown-rule";
                                    
                                var description = violation.TryGetProperty("description", out var descProp) 
                                    ? descProp.GetString() ?? "" 
                                    : "";
                                    
                                var helpUrl = violation.TryGetProperty("helpUrl", out var helpProp) 
                                    ? helpProp.GetString() ?? "" 
                                    : "";
                                
                                if (violation.TryGetProperty("nodes", out var nodes))
                                {
                                    foreach (var node in nodes.EnumerateArray())
                                    {
                                        var selector = "unknown-selector";
                                        
                                        if (node.TryGetProperty("target", out var targets) && targets.GetArrayLength() > 0)
                                        {
                                            selector = targets[0].GetString() ?? "unknown-selector";
                                        }
                                        
                                        var element = new AccessibilityElement
                                        {
                                            BugId = bug.BugId.ToString(),
                                            BugTitle = bug.Title,
                                            Complexity = CalculateComplexity(selector, impact),
                                            Severity = impact,
                                            Category = CategorizeSelector(selector),
                                            Selector = selector,
                                            Tags = "AXE; axe-eoy-priority; F282914",
                                            Notes = CalculateComplexity(selector, impact) > 3 ? "Use Autotest or consult QA" : "",
                                            RuleId = ruleId,
                                            Description = description,
                                            HelpUrl = helpUrl
                                        };
                                        
                                        elements.Add(element);
                                    }
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // Add a placeholder element if we can't parse the JSON
                    elements.Add(new AccessibilityElement
                    {
                        BugId = bug.BugId.ToString(),
                        BugTitle = bug.Title,
                        Complexity = 1,
                        Severity = bug.SeverityLevel ?? "unknown",
                        Category = "Other",
                        Selector = bug.CommonSelector ?? "unknown-selector",
                        Tags = "AXE; axe-eoy-priority; F282914",
                        Notes = $"JSON parsing error: {ex.Message}",
                        RuleId = bug.RuleReference ?? "unknown-rule",
                        Description = "Could not parse AXE JSON data",
                        HelpUrl = ""
                    });
                }
            }
            
            return elements;
        }

        /// <summary>
        /// Extract common selectors that appear multiple times
        /// </summary>
        private List<CommonSelector> ExtractCommonSelectors(List<AccessibilityElement> elements)
        {
            var selectorGroups = elements
                .GroupBy(e => e.Selector)
                .Where(g => g.Count() > 1)
                .OrderByDescending(g => g.Count())
                .Take(20);
                
            var commonSelectors = new List<CommonSelector>();
            
            foreach (var group in selectorGroups)
            {
                commonSelectors.Add(new CommonSelector
                {
                    Selector = group.Key,
                    Occurrences = group.Count(),
                    BugIds = group.Select(e => e.BugId).Distinct().ToList(),
                    Category = group.First().Category
                });
            }
            
            return commonSelectors;
        }

        /// <summary>
        /// Extract rule violations summary
        /// </summary>
        private List<RuleViolation> ExtractRuleViolations(List<A11yBugAnalysis> bugsWithJson)
        {
            var ruleViolations = new List<RuleViolation>();
            var ruleCounts = new Dictionary<string, RuleViolation>();
            
            foreach (var bug in bugsWithJson)
            {
                try
                {
                    if (!string.IsNullOrEmpty(bug.AxeJsonPath) && File.Exists(bug.AxeJsonPath))
                    {
                        var jsonContent = File.ReadAllText(bug.AxeJsonPath);
                        var axeData = JsonSerializer.Deserialize<JsonElement>(jsonContent);
                        
                        if (axeData.TryGetProperty("violations", out var violations))
                        {
                            foreach (var violation in violations.EnumerateArray())
                            {
                                var ruleId = violation.TryGetProperty("id", out var idProp) 
                                    ? idProp.GetString() ?? "unknown-rule" 
                                    : "unknown-rule";
                                    
                                var description = violation.TryGetProperty("description", out var descProp) 
                                    ? descProp.GetString() ?? "" 
                                    : "";
                                    
                                var help = violation.TryGetProperty("help", out var helpProp) 
                                    ? helpProp.GetString() ?? "" 
                                    : "";
                                    
                                var impact = violation.TryGetProperty("impact", out var impactProp) 
                                    ? impactProp.GetString() ?? "unknown" 
                                    : "unknown";
                                    
                                var helpUrl = violation.TryGetProperty("helpUrl", out var urlProp) 
                                    ? urlProp.GetString() ?? "" 
                                    : "";
                                
                                if (!ruleCounts.ContainsKey(ruleId))
                                {
                                    ruleCounts[ruleId] = new RuleViolation
                                    {
                                        RuleId = ruleId,
                                        Count = 0,
                                        Description = description,
                                        Help = help,
                                        Impact = impact,
                                        HelpUrl = helpUrl
                                    };
                                }
                                
                                ruleCounts[ruleId].Count++;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Skip parsing errors
                }
            }
            
            return ruleCounts.Values.OrderByDescending(r => r.Count).ToList();
        }

        /// <summary>
        /// Calculate complexity score based on selector and impact
        /// </summary>
        private int CalculateComplexity(string selector, string impact)
        {
            var complexity = 1;
            
            // Base complexity on impact
            complexity += impact.ToLower() switch
            {
                "critical" => 3,
                "serious" => 2,
                "moderate" => 1,
                _ => 0
            };
            
            // Add complexity based on selector type
            if (selector.Contains("nth-child") || selector.Contains("complex"))
                complexity += 2;
            else if (selector.StartsWith("#"))
                complexity += 1;
            else if (selector.StartsWith("."))
                complexity += 1;
            
            return Math.Min(complexity, 5); // Cap at 5
        }

        /// <summary>
        /// Categorize selector based on its pattern
        /// </summary>
        private string CategorizeSelector(string selector)
        {
            if (string.IsNullOrEmpty(selector))
                return "Other";
                
            if (selector.StartsWith("#"))
            {
                if (selector.Contains("chk") || selector.Contains("checkbox"))
                    return "ID: Checkbox";
                else if (selector.Contains("txt") || selector.Contains("input"))
                    return "ID: Text Input";
                else if (selector.Contains("ddl") || selector.Contains("combo") || selector.Contains("dropdown"))
                    return "ID: Dropdown/Combobox";
                else
                    return "ID: Other";
            }
            else if (selector.StartsWith("."))
            {
                if (selector.Contains("button") || selector.Contains("btn"))
                    return "Class: Button";
                else
                    return "Class: Other";
            }
            else if (selector == "iframe")
            {
                return "HTML Element: iframe";
            }
            else if (selector == "img")
            {
                return "HTML Element: img";
            }
            else if (selector.Contains("nth-child") || selector.Contains("complex"))
            {
                return "Complex Selector";
            }
            else if (selector.Contains("aria-") || selector.Contains("=\""))
            {
                return "Attribute";
            }
            else
            {
                return "Other";
            }
        }

        /// <summary>
        /// Truncate text to specified length
        /// </summary>
        private string TruncateText(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
                return text;
            return text.Substring(0, maxLength);
        }

        /// <summary>
        /// Convert string to title case
        /// </summary>
        private string ToTitleCase(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;
            return char.ToUpper(text[0]) + text.Substring(1).ToLower();
        }

        /// <summary>
        /// Create Summary sheet matching the example format
        /// </summary>
        private void CreateSummarySheet(ExcelPackage package, List<A11yBugAnalysis> bugs, List<A11yBugAnalysis> bugsWithJson, List<AccessibilityElement> allElements)
        {
            var sheet = package.Workbook.Worksheets.Add("Summary");
            
            // Title
            sheet.Cells["A1"].Value = "Summary Statistics";
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;
            
            int row = 3;
            
            // Basic metrics
            sheet.Cells[$"A{row}"].Value = "Metric";
            sheet.Cells[$"B{row}"].Value = "Value";
            sheet.Cells[$"A{row}:B{row}"].Style.Font.Bold = true;
            row++;
            
            sheet.Cells[$"A{row}"].Value = "Total Bugs";
            sheet.Cells[$"B{row}"].Value = bugs.Count;
            row++;
            
            sheet.Cells[$"A{row}"].Value = "Total Elements";
            sheet.Cells[$"B{row}"].Value = allElements.Count;
            row++;
            
            sheet.Cells[$"A{row}"].Value = "Average Complexity";
            sheet.Cells[$"B{row}"].Value = allElements.Count > 0 ? Math.Round((double)allElements.Sum(e => e.Complexity) / allElements.Count, 1) : 0;
            row += 2;
            
            // Top Element Categories
            sheet.Cells[$"A{row}"].Value = "Top Element Categories";
            sheet.Cells[$"B{row}"].Value = "Count";
            sheet.Cells[$"A{row}:B{row}"].Style.Font.Bold = true;
            row++;
            
            var categoryGroups = allElements.GroupBy(e => e.Category)
                .OrderByDescending(g => g.Count())
                .Take(10);
                
            foreach (var group in categoryGroups)
            {
                sheet.Cells[$"A{row}"].Value = group.Key;
                sheet.Cells[$"B{row}"].Value = group.Count();
                row++;
            }
            
            row += 2;
            
            // Severity Distribution
            sheet.Cells[$"A{row}"].Value = "[A11Y] Severity Distribution";
            sheet.Cells[$"B{row}"].Value = "Count";
            sheet.Cells[$"A{row}:B{row}"].Style.Font.Bold = true;
            row++;
            
            var severityGroups = allElements.GroupBy(e => e.Severity)
                .OrderByDescending(g => g.Count());
                
            foreach (var group in severityGroups)
            {
                sheet.Cells[$"A{row}"].Value = ToTitleCase(group.Key);
                sheet.Cells[$"B{row}"].Value = group.Count();
                row++;
            }
            
            row += 3;
            
            // Standard Used
            sheet.Cells[$"A{row}"].Value = "Standard Used";
            sheet.Cells[$"B{row}"].Value = "WCAG 2.1 AA";
            sheet.Cells[$"A{row}:B{row}"].Style.Font.Bold = true;
            
            // Auto-fit columns
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }
        
        /// <summary>
        /// Create Elements sheet matching the example format
        /// </summary>
        private void CreateElementsSheet(ExcelPackage package, List<AccessibilityElement> allElements)
        {
            var sheet = package.Workbook.Worksheets.Add("Elements");
            
            // Title
            sheet.Cells["A1"].Value = "All Accessibility Elements";
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;
            
            // Headers
            var headers = new[] { "Bug ID", "Title", "Complexity", "Severity", "Category", "Selector", "Tags", "Notes" };
            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cells[3, i + 1].Value = headers[i];
                sheet.Cells[3, i + 1].Style.Font.Bold = true;
            }
            
            // Data
            for (int i = 0; i < allElements.Count; i++)
            {
                var element = allElements[i];
                var dataRow = i + 4;
                
                sheet.Cells[dataRow, 1].Value = element.BugId;
                sheet.Cells[dataRow, 2].Value = TruncateText(element.BugTitle, 80) + "...";
                sheet.Cells[dataRow, 3].Value = element.Complexity;
                sheet.Cells[dataRow, 4].Value = element.Severity.ToLower();
                sheet.Cells[dataRow, 5].Value = element.Category;
                sheet.Cells[dataRow, 6].Value = element.Selector;
                sheet.Cells[dataRow, 7].Value = element.Tags;
                sheet.Cells[dataRow, 8].Value = element.Notes;
            }
            
            // Auto-fit columns
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }
        
        /// <summary>
        /// Create Common Selectors sheet matching the example format
        /// </summary>
        private void CreateCommonSelectorsSheet(ExcelPackage package, List<CommonSelector> commonSelectors)
        {
            var sheet = package.Workbook.Worksheets.Add("Common Selectors");
            
            // Title
            sheet.Cells["A1"].Value = "Common Selectors for Reusable Fixes";
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;
            
            // Headers
            var headers = new[] { "Selector", "Occurrences", "Bug IDs", "Category" };
            for (int i = 0; i < headers.Length; i++)
            {
                sheet.Cells[3, i + 1].Value = headers[i];
                sheet.Cells[3, i + 1].Style.Font.Bold = true;
            }
            
            // Data
            for (int i = 0; i < commonSelectors.Count; i++)
            {
                var selector = commonSelectors[i];
                var dataRow = i + 4;
                
                sheet.Cells[dataRow, 1].Value = selector.Selector;
                sheet.Cells[dataRow, 2].Value = selector.Occurrences;
                sheet.Cells[dataRow, 3].Value = string.Join(", ", selector.BugIds);
                sheet.Cells[dataRow, 4].Value = selector.Category;
            }
            
            // Auto-fit columns
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }
        
        /// <summary>
        /// Create Rule References sheet matching the example format
        /// </summary>
        private void CreateRuleReferencesSheet(ExcelPackage package, List<RuleViolation> ruleViolations, List<AccessibilityElement> allElements)
        {
            var sheet = package.Workbook.Worksheets.Add("Rule References");
            
            // Title
            sheet.Cells["A1"].Value = "Developer Recommendations for Accessibility Fixes";
            sheet.Cells["A1"].Style.Font.Bold = true;
            sheet.Cells["A1"].Style.Font.Size = 14;
            
            int row = 3;
            
            // High-Impact Elements section
            sheet.Cells[$"A{row}"].Value = "High-Impact Elements (CSV)";
            sheet.Cells[$"A{row}"].Style.Font.Bold = true;
            row++;
            sheet.Cells[$"A{row}"].Value = "Elements appearing in multiple violations - fixing these will resolve many issues";
            row += 2;
            
            sheet.Cells[$"A{row}"].Value = "Element";
            sheet.Cells[$"B{row}"].Value = "Count";
            sheet.Cells[$"C{row}"].Value = "Impact";
            sheet.Cells[$"A{row}:C{row}"].Style.Font.Bold = true;
            row++;
            
            // Get high-impact elements (selectors appearing multiple times)
            var highImpactElements = allElements
                .GroupBy(e => e.Selector)
                .Where(g => g.Count() > 1)
                .OrderByDescending(g => g.Count())
                .Take(10);
                
            foreach (var group in highImpactElements)
            {
                sheet.Cells[$"A{row}"].Value = group.Key;
                sheet.Cells[$"B{row}"].Value = group.Count();
                sheet.Cells[$"C{row}"].Value = group.Count() > 5 ? "High" : "Medium";
                row++;
            }
            
            row += 3;
            
            // Most Common Rule Violations section
            sheet.Cells[$"A{row}"].Value = "Most Common Rule Violations (AXE)";
            sheet.Cells[$"A{row}"].Style.Font.Bold = true;
            row++;
            sheet.Cells[$"A{row}"].Value = "AXE rules with the highest number of violations across all pages";
            row += 2;
            
            var ruleHeaders = new[] { "Rule Id", "Count", "Description", "Help", "Impact", "Help Url" };
            for (int i = 0; i < ruleHeaders.Length; i++)
            {
                sheet.Cells[row, i + 1].Value = ruleHeaders[i];
                sheet.Cells[row, i + 1].Style.Font.Bold = true;
            }
            row++;
            
            // Rule violations data
            foreach (var rule in ruleViolations.Take(10))
            {
                sheet.Cells[row, 1].Value = rule.RuleId;
                sheet.Cells[row, 2].Value = rule.Count;
                sheet.Cells[row, 3].Value = rule.Description;
                sheet.Cells[row, 4].Value = rule.Help;
                sheet.Cells[row, 5].Value = rule.Impact;
                sheet.Cells[row, 6].Value = rule.HelpUrl;
                row++;
            }
            
            // Auto-fit columns
            sheet.Cells[sheet.Dimension.Address].AutoFitColumns();
        }
    }
}
