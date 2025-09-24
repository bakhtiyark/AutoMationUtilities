using ADOCore.Steps;
using ADOCore.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using ADOCore.Models.WiqlQuery;


namespace ADOCore.Services;

public interface IBugAnalysisService
{
    Task<List<A11yBugAnalysis>> ProcessBugsForAxeDataAsync(Workitem_Short[] bugs, string jsonTempFolder);
    Task<A11yBugAnalysis> ProcessSingleBugAsync(Workitem_Short bug, string jsonTempFolder);
    Task EnhanceWithAxeJsonAnalysisAsync(A11yBugAnalysis bugAnalysis, string jsonFilePath);
}

public class BugAnalysisService : IBugAnalysisService
{
    private readonly WorkItemApiSteps _workItemApiSteps;
    private readonly IA11yBugQueryService _bugQueryService;
    private readonly IAxeJsonRetrievalService _jsonRetrievalService;

    public BugAnalysisService(
        WorkItemApiSteps workItemApiSteps,
        IA11yBugQueryService bugQueryService,
        IAxeJsonRetrievalService jsonRetrievalService)
    {
        _workItemApiSteps = workItemApiSteps;
        _bugQueryService = bugQueryService;
        _jsonRetrievalService = jsonRetrievalService;
    }

    public async Task<List<A11yBugAnalysis>> ProcessBugsForAxeDataAsync(Workitem_Short[] bugs, string jsonTempFolder)
    {
        var bugAnalysisData = new List<A11yBugAnalysis>();

        if (!bugs.Any())
        {
            Console.WriteLine("No A11Y bugs found to process");
            return bugAnalysisData;
        }

        Console.WriteLine($"Processing {bugs.Length} bugs for comprehensive analysis");

        var bugCounter = 0;
        foreach (var bug in bugs)
        {
            bugCounter++;
            var bugAnalysis = await ProcessSingleBugAsync(bug, jsonTempFolder);
            bugAnalysisData.Add(bugAnalysis);

            if (bugCounter % 10 == 0)
            {
                Console.WriteLine($"Progress: {bugCounter}/{bugs.Length} bugs processed");
            }
        }

        return bugAnalysisData;
    }

    public async Task<A11yBugAnalysis> ProcessSingleBugAsync(Workitem_Short bug, string jsonTempFolder)
    {
        var bugStartTime = DateTime.Now;
        Console.WriteLine($"Processing bug {bug.id}");

        var bugDetails = _workItemApiSteps.GetWorkItem(bug.id);
        var bugAnalysis = CreateBugAnalysis(bug, bugDetails);

        await TryGetAxeDataFromMultipleSourcesAsync(bugAnalysis, jsonTempFolder);

        var processingTime = (DateTime.Now - bugStartTime).TotalSeconds;
        Console.WriteLine($"Bug {bug.id} processed in {processingTime:F1}s");

        return bugAnalysis;
    }

    public async Task EnhanceWithAxeJsonAnalysisAsync(A11yBugAnalysis bugAnalysis, string jsonFilePath)
    {
        try
        {
            if (!File.Exists(jsonFilePath))
            {
                Console.WriteLine($"JSON file not found: {jsonFilePath}");
                return;
            }

            var jsonContent = await File.ReadAllTextAsync(jsonFilePath);
            var axeResult = JsonDocument.Parse(jsonContent);

            // Extract URL from AXE result
            if (axeResult.RootElement.TryGetProperty("url", out var urlElement))
            {
                bugAnalysis.PageUrl = urlElement.GetString() ?? "";
            }

            // Extract violations and enhance analysis
            if (axeResult.RootElement.TryGetProperty("violations", out var violationsElement) &&
                violationsElement.ValueKind == JsonValueKind.Array)
            {
                var violations = violationsElement.EnumerateArray().ToList();
                bugAnalysis.ViolationCount = violations.Count;

                if (violations.Any())
                {
                    var firstViolation = violations.First();
                    ExtractViolationDetails(bugAnalysis, firstViolation);
                }
            }

            Console.WriteLine($"Enhanced bug {bugAnalysis.BugId} with AXE data: {bugAnalysis.ViolationCount} violations");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error enhancing bug {bugAnalysis.BugId} with AXE JSON analysis: {ex.Message}");
        }
    }

    private A11yBugAnalysis CreateBugAnalysis(Workitem_Short bug, WorkItem bugDetails)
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

    private async Task TryGetAxeDataFromMultipleSourcesAsync(A11yBugAnalysis bugAnalysis, string jsonTempFolder)
    {
        // Try PBI attachments first
        var axeJsonPath = await _jsonRetrievalService.TryGetAxeJsonFromPbiAttachmentsAsync(bugAnalysis.BugId, jsonTempFolder);

        if (!string.IsNullOrEmpty(axeJsonPath))
        {
            await SetAxeDataFromPbiAttachmentAsync(bugAnalysis, axeJsonPath);
            return;
        }

        // Try test case history
        var linkedTestCases = await _bugQueryService.GetLinkedTestCasesAsync(bugAnalysis.BugId);
        var testAxeJson = await _jsonRetrievalService.GetAxeJsonFromTestCaseHistoryAsync(linkedTestCases, jsonTempFolder);

        if (!string.IsNullOrEmpty(testAxeJson))
        {
            await SetAxeDataFromTestCaseHistoryAsync(bugAnalysis, testAxeJson);
            return;
        }

        SetNoAxeDataFound(bugAnalysis);
    }

    private async Task SetAxeDataFromPbiAttachmentAsync(A11yBugAnalysis bugAnalysis, string axeJsonPath)
    {
        bugAnalysis.HasAxeData = true;
        bugAnalysis.AxeDataSource = "PBI Attachment";
        bugAnalysis.AxeJsonPath = axeJsonPath;

        try
        {
            await EnhanceWithAxeJsonAnalysisAsync(bugAnalysis, axeJsonPath);
            Console.WriteLine($"Found JSON in PBI attachments with {bugAnalysis.ViolationCount} violations");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Found JSON but failed to analyze AXE data for bug {bugAnalysis.BugId}: {ex.Message}");
        }
    }

    private async Task SetAxeDataFromTestCaseHistoryAsync(A11yBugAnalysis bugAnalysis, string testAxeJson)
    {
        bugAnalysis.HasAxeData = true;
        bugAnalysis.AxeDataSource = "Test Case History";
        bugAnalysis.AxeJsonPath = testAxeJson;

        try
        {
            await EnhanceWithAxeJsonAnalysisAsync(bugAnalysis, testAxeJson);
            Console.WriteLine($"Found JSON in test case history with {bugAnalysis.ViolationCount} violations");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Found JSON but failed to analyze AXE data for bug {bugAnalysis.BugId}: {ex.Message}");
        }
    }

    private void SetNoAxeDataFound(A11yBugAnalysis bugAnalysis)
    {
        bugAnalysis.HasAxeData = false;
        bugAnalysis.AxeDataSource = "None";
        bugAnalysis.Notes = "No AXE JSON found - data might be old, outdated, or inaccurate";
        Console.WriteLine($"No JSON found for bug {bugAnalysis.BugId}");
    }

    private void ExtractViolationDetails(A11yBugAnalysis bugAnalysis, JsonElement violation)
    {
        // Extract rule ID
        if (violation.TryGetProperty("id", out var ruleIdElement))
        {
            bugAnalysis.RuleReference = ruleIdElement.GetString() ?? "";
        }

        // Extract impact level (severity)
        if (violation.TryGetProperty("impact", out var impactElement))
        {
            bugAnalysis.SeverityLevel = impactElement.GetString() ?? "";
        }

        // Extract common selector from nodes
        if (violation.TryGetProperty("nodes", out var nodesElement) &&
            nodesElement.ValueKind == JsonValueKind.Array)
        {
            var nodes = nodesElement.EnumerateArray().ToList();
            if (nodes.Any())
            {
                var firstNode = nodes.First();
                if (firstNode.TryGetProperty("target", out var targetElement) &&
                    targetElement.ValueKind == JsonValueKind.Array)
                {
                    var targets = targetElement.EnumerateArray().ToList();
                    if (targets.Any())
                    {
                        bugAnalysis.CommonSelector = targets.First().GetString() ?? "";
                    }
                }
            }
        }
    }
}