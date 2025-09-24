using ADOCore.Steps;
using ADOCore.Configuration;
using ADOCore.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ADOCore.Models.WiqlQuery;

namespace ADOCore.Services
{

public interface IAxeJsonRetrievalService
{
    Task<string> TryGetAxeJsonFromPbiAttachmentsAsync(int bugId, string tempFolder);
    Task<string> GetAxeJsonFromTestCaseHistoryAsync(List<int> testCaseIds, string tempFolder);
    Task<bool> IsValidAxeJsonAsync(string jsonPath);
}

public class AxeJsonRetrievalService : IAxeJsonRetrievalService
{
    private readonly WorkItemApiSteps _workItemApiSteps;
    private readonly TestRunApiSteps _testRunApiSteps;
    private readonly A11yAnalysisConfiguration _config;

    public AxeJsonRetrievalService(
        WorkItemApiSteps workItemApiSteps,
        TestRunApiSteps testRunApiSteps,
        A11yAnalysisConfiguration config)
    {
        _workItemApiSteps = workItemApiSteps;
        _testRunApiSteps = testRunApiSteps;
        _config = config;
    }

    public async Task<string> TryGetAxeJsonFromPbiAttachmentsAsync(int bugId, string tempFolder)
    {
        try
        {
            Directory.CreateDirectory(tempFolder);
            Console.WriteLine($"Checking PBI {bugId} for JSON attachments");

            var attachments = _workItemApiSteps.GetWorkItemAttachments(bugId);
            if (attachments?.value == null || !attachments.value.Any())
            {
                Console.WriteLine($"No attachments found for PBI {bugId}");
                return string.Empty;
            }

            var jsonAttachments = attachments.value.Where(att =>
                att.name.ToLower().EndsWith(".json") ||
                att.attributes?.name?.ToLower().EndsWith(".json") == true)
                .ToList();

            if (!jsonAttachments.Any())
            {
                Console.WriteLine($"No JSON attachments found for PBI {bugId}");
                return string.Empty;
            }

            foreach (var attachment in jsonAttachments)
            {
                try
                {
                    var fileName = attachment.attributes?.name ?? attachment.name ?? $"attachment_{attachment.id}.json";
                    var downloadPath = _workItemApiSteps.DownloadWorkItemAttachment(
                        bugId, attachment.id, fileName, tempFolder);

                    if (!string.IsNullOrEmpty(downloadPath) && await IsValidAxeJsonAsync(downloadPath))
                    {
                        Console.WriteLine($"Found valid AXE JSON attachment: {fileName}");
                        return downloadPath;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error processing attachment {attachment.id}: {ex.Message}");
                }
            }

            return string.Empty;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting JSON from PBI {bugId} attachments: {ex.Message}");
            return string.Empty;
        }
    }

    public async Task<string> GetAxeJsonFromTestCaseHistoryAsync(List<int> testCaseIds, string tempFolder)
    {
        if (!testCaseIds.Any())
        {
            Console.WriteLine("No test case IDs provided");
            return string.Empty;
        }

        var limitedTestCases = testCaseIds.Take(_config.Search.MaxTestCasesToSearch).ToList();
        Console.WriteLine($"Searching test execution history for {limitedTestCases.Count} test cases");

        foreach (var testCaseId in limitedTestCases)
        {
            try
            {
                var jsonPath = await SearchTestCaseForJsonAsync(testCaseId, tempFolder);
                if (!string.IsNullOrEmpty(jsonPath))
                {
                    Console.WriteLine($"Found JSON for test case {testCaseId}");
                    return jsonPath;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error searching test case {testCaseId}: {ex.Message}");
            }
        }

        return string.Empty;
    }

    public async Task<bool> IsValidAxeJsonAsync(string jsonPath)
    {
        try
        {
            if (!File.Exists(jsonPath))
                return false;

            var content = await File.ReadAllTextAsync(jsonPath);

            return content.Contains("violations") &&
                   (content.Contains("axe-core") ||
                    content.Contains("impact") && content.Contains("nodes") ||
                    content.Contains("ruleId") ||
                    content.Contains("accessibility"));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error validating AXE JSON file {jsonPath}: {ex.Message}");
            return false;
        }
    }

    private async Task<string> SearchTestCaseForJsonAsync(int testCaseId, string tempFolder)
    {
        // Implementation for searching test case history
        // This would contain the logic from TryGetRecentAxeJsonForTestCase
        // but broken down into smaller, focused methods
        return await Task.FromResult(string.Empty); // Placeholder with proper async
    }
}
}