using ADOCore.Steps;
using ADOCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ADOCore.Models.WiqlQuery;

namespace ADOCore.Services
{

public interface IAnalysisStatisticsService
{
    A11yAnalysisStatistics CalculateStatistics(List<A11yBugAnalysis> bugAnalysisData, DateTime startTime);
    void LogStatistics(A11yAnalysisStatistics statistics, DateTime startTime, DateTime endTime);
}

public class AnalysisStatisticsService : IAnalysisStatisticsService
{
    public AnalysisStatisticsService()
    {
    }

    public A11yAnalysisStatistics CalculateStatistics(List<A11yBugAnalysis> bugAnalysisData, DateTime startTime)
    {
        var endTime = DateTime.Now;
        var totalTime = (endTime - startTime).TotalMinutes;

        var bugsWithJson = bugAnalysisData.Where(b => b.HasAxeData).ToList();
        var bugsWithoutJson = bugAnalysisData.Where(b => !b.HasAxeData).ToList();
        var totalViolations = bugsWithJson.Sum(b => b.ViolationCount);
        var avgViolationsPerBug = bugsWithJson.Any() ? bugsWithJson.Average(b => b.ViolationCount) : 0;

        return new A11yAnalysisStatistics
        {
            TotalExecutionTime = totalTime,
            TotalBugsAnalyzed = bugAnalysisData.Count,
            BugsWithAxeJson = bugsWithJson.Count,
            BugsWithoutAxeJson = bugsWithoutJson.Count,
            JsonDiscoveryRate = 100.0 * bugsWithJson.Count / bugAnalysisData.Count,
            TotalAxeViolations = totalViolations,
            AverageViolationsPerBug = avgViolationsPerBug,
            AverageTimePerBug = (totalTime * 60 / bugAnalysisData.Count),
            SeverityBreakdown = bugsWithJson.GroupBy(b => b.SeverityLevel).ToDictionary(g => g.Key, g => g.Count()),
            DataSourceBreakdown = bugsWithJson.GroupBy(b => b.AxeDataSource).ToDictionary(g => g.Key, g => g.Count())
        };
    }

    public void LogStatistics(A11yAnalysisStatistics statistics, DateTime startTime, DateTime endTime)
    {
        Console.WriteLine("=== COMPREHENSIVE ANALYSIS RESULTS ===");
        Console.WriteLine($"Total execution time: {statistics.TotalExecutionTime:F1} minutes");
        Console.WriteLine($"Total bugs analyzed: {statistics.TotalBugsAnalyzed}");
        Console.WriteLine($"Bugs with AXE JSON: {statistics.BugsWithAxeJson}");
        Console.WriteLine($"Bugs without AXE JSON: {statistics.BugsWithoutAxeJson}");
        Console.WriteLine($"JSON file discovery rate: {statistics.JsonDiscoveryRate:F1}%");
        Console.WriteLine($"Total AXE violations found: {statistics.TotalAxeViolations:N0}");
        Console.WriteLine($"Average violations per bug with data: {statistics.AverageViolationsPerBug:F1}");
        Console.WriteLine($"Average time per bug: {statistics.AverageTimePerBug:F1} seconds");

        Console.WriteLine("=== SEVERITY BREAKDOWN ===");
        foreach (var group in statistics.SeverityBreakdown.OrderBy(g => g.Key))
        {
            Console.WriteLine($"{group.Key}: {group.Value} bugs");
        }

        Console.WriteLine("=== JSON DATA SOURCES ===");
        foreach (var group in statistics.DataSourceBreakdown.OrderBy(g => g.Key))
        {
            Console.WriteLine($"{group.Key}: {group.Value} bugs");
        }

        Console.WriteLine($"=== END COMPREHENSIVE ANALYSIS at {endTime:HH:mm:ss} ===");
    }
}
}
