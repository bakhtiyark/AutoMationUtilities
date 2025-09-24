using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using ADOCore.Models;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Consolidated utility for AXE data processing and validation operations
    /// </summary>
    public static class AxeDataUtility
    {
        #region AXE JSON Validation

        /// <summary>
        /// Validates if a JSON file contains valid AXE accessibility data
        /// </summary>
        /// <param name="jsonFilePath">Path to the JSON file</param>
        /// <returns>True if the file contains valid AXE data</returns>
        public static bool IsValidAxeJsonFile(string jsonFilePath)
        {
            try
            {
                if (string.IsNullOrEmpty(jsonFilePath) || !File.Exists(jsonFilePath))
                    return false;
                    
                var content = File.ReadAllText(jsonFilePath);
                return IsValidAxeJsonContent(content);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error validating AXE JSON file {jsonFilePath}: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Validates if JSON content contains valid AXE data structure
        /// </summary>
        /// <param name="jsonContent">JSON content string</param>
        /// <returns>True if content contains valid AXE structure</returns>
        public static bool IsValidAxeJsonContent(string jsonContent)
        {
            if (string.IsNullOrWhiteSpace(jsonContent))
                return false;

            return jsonContent.Contains("violations") && 
                   (jsonContent.Contains("axe-core") || 
                    (jsonContent.Contains("impact") && jsonContent.Contains("nodes")) ||
                    jsonContent.Contains("ruleId") ||
                    jsonContent.Contains("accessibility"));
        }

        #endregion

        #region AXE Data Parsing

        /// <summary>
        /// Parses AXE violations from a JSON file with error handling
        /// </summary>
        /// <param name="axeJsonPath">Path to the AXE JSON file</param>
        /// <returns>List of AXE violations or empty list if parsing fails</returns>
        public static List<AxeViolation> ParseAxeViolationsFromFile(string axeJsonPath)
        {
            if (!IsValidAxeJsonFile(axeJsonPath))
                return new List<AxeViolation>();

            try
            {
                var jsonContent = File.ReadAllText(axeJsonPath);
                return ParseAxeViolationsFromContent(jsonContent);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing AXE JSON file {axeJsonPath}: {ex.Message}");
                return new List<AxeViolation>();
            }
        }

        /// <summary>
        /// Parses AXE violations from JSON content
        /// </summary>
        /// <param name="jsonContent">JSON content string</param>
        /// <returns>List of AXE violations</returns>
        public static List<AxeViolation> ParseAxeViolationsFromContent(string jsonContent)
        {
            try
            {
                // Try parsing as complete AxeResult first
                var axeResult = JsonSerializer.Deserialize<AxeResult>(jsonContent);
                if (axeResult?.violations != null)
                    return axeResult.violations;

                // Try parsing as violations-only format
                var violationsDict = JsonSerializer.Deserialize<Dictionary<string, List<AxeViolation>>>(jsonContent);
                if (violationsDict?.ContainsKey("violations") == true)
                    return violationsDict["violations"];

                return new List<AxeViolation>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing AXE violations from content: {ex.Message}");
                return new List<AxeViolation>();
            }
        }

        #endregion

        #region AXE Data Enhancement

        /// <summary>
        /// Enhances bug analysis with AXE JSON data by extracting key metrics
        /// </summary>
        /// <param name="bugAnalysis">Bug analysis object to enhance</param>
        /// <param name="jsonFilePath">Path to the AXE JSON file</param>
        public static void EnhanceBugAnalysisWithAxeData(A11yBugAnalysis bugAnalysis, string jsonFilePath)
        {
            try
            {
                if (!IsValidAxeJsonFile(jsonFilePath))
                {
                    Console.WriteLine($"Invalid or missing AXE JSON file: {jsonFilePath}");
                    return;
                }

                var jsonContent = File.ReadAllText(jsonFilePath);
                var jsonDoc = JsonDocument.Parse(jsonContent);
                var root = jsonDoc.RootElement;

                // Extract violations count and details
                if (root.TryGetProperty("violations", out var violationsArray) && 
                    violationsArray.ValueKind == JsonValueKind.Array)
                {
                    bugAnalysis.ViolationCount = violationsArray.GetArrayLength();
                    
                    if (violationsArray.GetArrayLength() > 0)
                    {
                        var firstViolation = violationsArray[0];
                        
                        if (firstViolation.TryGetProperty("impact", out var impact))
                        {
                            bugAnalysis.SeverityLevel = impact.GetString() ?? "Unknown";
                        }
                        
                        if (firstViolation.TryGetProperty("id", out var ruleId))
                        {
                            bugAnalysis.RuleReference = ruleId.GetString() ?? "Unknown";
                        }

                        // Extract common selector if available
                        if (firstViolation.TryGetProperty("nodes", out var nodes) &&
                            nodes.ValueKind == JsonValueKind.Array && nodes.GetArrayLength() > 0)
                        {
                            var firstNode = nodes[0];
                            if (firstNode.TryGetProperty("target", out var target) &&
                                target.ValueKind == JsonValueKind.Array && target.GetArrayLength() > 0)
                            {
                                bugAnalysis.CommonSelector = target[0].GetString() ?? "";
                            }
                        }
                    }
                }

                // Extract page URL if available
                if (root.TryGetProperty("url", out var url))
                {
                    bugAnalysis.PageUrl = url.GetString() ?? "Unknown";
                }

                Console.WriteLine($"Enhanced bug analysis with {bugAnalysis.ViolationCount} violations from AXE JSON");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error enhancing bug analysis with AXE JSON: {ex.Message}");
            }
        }

        #endregion

        #region File Utility Methods

        /// <summary>
        /// Finds all JSON files in a directory that contain AXE data
        /// </summary>
        /// <param name="directoryPath">Directory to search</param>
        /// <param name="searchSubdirectories">Whether to search subdirectories</param>
        /// <returns>List of AXE JSON file paths</returns>
        public static List<string> FindAxeJsonFiles(string directoryPath, bool searchSubdirectories = true)
        {
            if (!Directory.Exists(directoryPath))
                return new List<string>();

            try
            {
                var searchOption = searchSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var jsonFiles = Directory.GetFiles(directoryPath, "*.json", searchOption);
                
                return jsonFiles.Where(IsValidAxeJsonFile).ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error finding AXE JSON files in {directoryPath}: {ex.Message}");
                return new List<string>();
            }
        }

        /// <summary>
        /// Safely creates a directory if it doesn't exist
        /// </summary>
        /// <param name="directoryPath">Path to create</param>
        /// <returns>True if directory exists or was created successfully</returns>
        public static bool EnsureDirectoryExists(string directoryPath)
        {
            try
            {
                if (string.IsNullOrEmpty(directoryPath))
                    return false;

                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath);
                }
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error creating directory {directoryPath}: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Safely deletes a directory and all its contents
        /// </summary>
        /// <param name="directoryPath">Path to delete</param>
        /// <returns>True if directory was deleted or didn't exist</returns>
        public static bool SafeDeleteDirectory(string directoryPath)
        {
            try
            {
                if (string.IsNullOrEmpty(directoryPath) || !Directory.Exists(directoryPath))
                    return true;

                Directory.Delete(directoryPath, true);
                Console.WriteLine($"Cleaned up directory: {directoryPath}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not delete directory {directoryPath}: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Priority and Category Mapping

        /// <summary>
        /// Maps AXE impact level to priority level
        /// </summary>
        /// <param name="impact">AXE impact level (critical, serious, moderate, minor)</param>
        /// <returns>Priority level (Critical, High, Medium, Low)</returns>
        public static string GetPriorityFromImpact(string impact)
        {
            return impact?.ToLower() switch
            {
                "critical" => "Critical",
                "serious" => "High", 
                "moderate" => "Medium",
                "minor" => "Low",
                _ => "Medium"
            };
        }

        /// <summary>
        /// Determines category from AXE tags
        /// </summary>
        /// <param name="tags">List of AXE tags</param>
        /// <returns>Category string</returns>
        public static string GetCategoryFromTags(List<string> tags)
        {
            if (tags?.Any(t => t.Contains("wcag2aa")) == true) return "WCAG 2.1 AA";
            if (tags?.Any(t => t.Contains("wcag2a")) == true) return "WCAG 2.1 A";
            if (tags?.Any(t => t.Contains("best-practice")) == true) return "Best Practice";
            return "Accessibility";
        }

        /// <summary>
        /// Gets numeric priority for sorting (lower numbers = higher priority)
        /// </summary>
        /// <param name="impact">AXE impact level</param>
        /// <returns>Numeric priority value</returns>
        public static int GetImpactPriority(string impact)
        {
            return impact?.ToLower() switch
            {
                "critical" => 1,
                "serious" => 2,
                "moderate" => 3,
                "minor" => 4,
                _ => 5
            };
        }

        #endregion
    }
}