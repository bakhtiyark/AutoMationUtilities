using ADOCore.Steps;
using ADOCore.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ADOCore.Models.WiqlQuery;

namespace ADOCore.Services
{

public interface IA11yBugQueryService
{
    Task<Workitem_Short[]> QueryA11yBugsAsync(string teamName);
    Task<List<int>> GetLinkedTestCasesAsync(int bugId);
}

public class A11yBugQueryService : IA11yBugQueryService
{
    private readonly WiqlQueryApiSteps _wiqlSteps;

    public A11yBugQueryService(WiqlQueryApiSteps wiqlSteps)
    {
        _wiqlSteps = wiqlSteps;
    }

    public async Task<Workitem_Short[]> QueryA11yBugsAsync(string teamName)
    {
        var queryStart = DateTime.Now;
        Console.WriteLine($"Starting WIQL query for A11Y bugs at {queryStart}");

        var a11yBugsQuery = new WiqlFlatQueryBuilder()
            .AddAttributesToGet("[System.Id]")
            .AddAttributesToGet("[System.Title]")
            .AddAttributesToGet("[System.State]")
            .AddAttributesToGet("[System.AreaPath]")
            .AddAttributesToGet("[System.AssignedTo]")
            .AddTypeCondition("Bug", WiqlConsnt.Operator.Equal, null)
            .AddCondition(WiqlConsnt.Conjunction.And, "[System.Title]", WiqlConsnt.Operator.Contains, "a11y")
            .AddCondition(WiqlConsnt.Conjunction.And, "[System.AreaPath]", WiqlConsnt.Operator.Equal, $@"Tracker\{teamName}")
            .AddCondition(WiqlConsnt.Conjunction.And, "[System.State]", WiqlConsnt.Operator.In, new[] { "New", "Approved", "Open" })
            .AddTitleCondition("a11y", WiqlConsnt.Operator.Contains, WiqlConsnt.Conjunction.And)
            .Build();

        var bugs = _wiqlSteps.GetItems(a11yBugsQuery);
        var queryEnd = DateTime.Now;

        Console.WriteLine($"Found {bugs.Length} A11Y bugs in {(queryEnd - queryStart).TotalSeconds:F1}s");

        return bugs;
    }

    public async Task<List<int>> GetLinkedTestCasesAsync(int bugId)
    {
        try
        {
            var testCaseIds = new List<int>();

            // Query for "Tested By" relationships
            var testedByQuery = new WiqlDirectLinksQueryBuilder()
                .AddAttributesToGet("[System.Id]")
                .AddSourceCondition(null, "[System.Id]", WiqlConsnt.Operator.Equal, bugId)
                .AddTargetCondition(null, "[System.WorkItemType]", WiqlConsnt.Operator.Equal, "Test Case")
                .Build();

            var testedByLinks = _wiqlSteps.GetLinkedItems(testedByQuery);
            if (testedByLinks != null)
            {
                testCaseIds.AddRange(testedByLinks
                    .Where(link => link.rel?.Contains("TestedBy") == true || link.rel?.Contains("Related") == true)
                    .Select(link => link.target.id)
                    .Distinct());
            }

            Console.WriteLine($"Found {testCaseIds.Count} linked test cases for bug {bugId}");

            return testCaseIds.Distinct().ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting linked test cases for bug {bugId}: {ex.Message}");
            return new List<int>();
        }
    }
}
}