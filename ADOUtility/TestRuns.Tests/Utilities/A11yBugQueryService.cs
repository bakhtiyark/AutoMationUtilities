using System;
using ADOCore;
using ADOCore.Models;
using ADOCore.Models.WiqlQuery;
using ADOCore.Steps;

namespace TestRuns.Tests.Utilities
{
    /// <summary>
    /// Service for querying A11Y bugs from Azure DevOps
    /// </summary>
    public class A11yBugQueryService
    {
        private readonly AdoSettings adoSettings;
        private readonly AxeReportSettings axeSettings;
        private readonly WiqlQueryApiSteps wiqlSteps;

        public A11yBugQueryService(AdoSettings adoSettings, AxeReportSettings axeSettings)
        {
            this.adoSettings = adoSettings ?? throw new ArgumentNullException(nameof(adoSettings));
            this.axeSettings = axeSettings ?? throw new ArgumentNullException(nameof(axeSettings));
            this.wiqlSteps = new WiqlQueryApiSteps(adoSettings);
        }

        /// <summary>
        /// Queries A11Y bugs using WIQL
        /// </summary>
        /// <returns>Array of A11Y bugs matching the criteria</returns>
        public Workitem_Short[] QueryA11yBugs()
        {
            var queryStart = DateTime.Now;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Starting WIQL query for A11Y bugs...");
            
            var a11yBugsQuery = new WiqlFlatQueryBuilder()
                .AddAttributesToGet("[System.Id]")
                .AddAttributesToGet("[System.Title]")
                .AddAttributesToGet("[System.State]")
                .AddAttributesToGet("[System.AreaPath]")
                .AddAttributesToGet("[System.AssignedTo]")
                .AddTypeCondition("Bug", WiqlConsnt.Operator.Equal, null)
                .AddCondition(WiqlConsnt.Conjunction.And, "[System.Title]", WiqlConsnt.Operator.Contains, "a11y")
                .AddCondition(WiqlConsnt.Conjunction.And, "[System.AreaPath]", WiqlConsnt.Operator.Equal, $@"Tracker\{axeSettings.TeamName}")
                .AddCondition(WiqlConsnt.Conjunction.And, "[System.State]", WiqlConsnt.Operator.In, new[] { "New", "Approved", "Open" })
                .AddTitleCondition("a11y", WiqlConsnt.Operator.Contains, WiqlConsnt.Conjunction.And)
                .Build();

            var a11yBugs = wiqlSteps.GetItems(a11yBugsQuery);
            var queryEnd = DateTime.Now;
            Console.WriteLine($"[{queryEnd:HH:mm:ss}] Found {a11yBugs.Length} A11Y bugs matching criteria (took {(queryEnd - queryStart).TotalSeconds:F1}s)");
            
            return a11yBugs;
        }
    }
}