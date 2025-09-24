using ADOCore.Models;
using RestSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ADOCore.ApiClients
{
    public class WorkItemApiClient : CoreAdoApiClient
    {
        public WorkItemApiClient(AdoSettings adoSettings) : base(adoSettings)
        {
        }

        public WorkItem GetWorkItem(int workItemId)
        {
            var response = SendAdoRequest($"wit/workitems/{workItemId}", Method.Get);

            return JsonSerializer.Deserialize<WorkItem>(response.Content);
        }

        public RestResponse UpdateAutomationAssociation(int workItemId, string fullTestName, int rev)
        {
            var updateRoot = new RootUpdateWorkItem()
            {
                op = "test",
                path = "/rev",
                value = rev
            };
            var updateTestId = new UpdateWorkItem()
            {
                op = "add",
                path = "/fields/Microsoft.VSTS.TCM.AutomatedTestId",
                value = "32"//Guid.NewGuid().ToString()
            };
            var updateTestName = new UpdateWorkItem()
            {
                op = "add",
                path = "/fields/Microsoft.VSTS.TCM.AutomatedTestName",
                value = fullTestName
            };
            var updateStorage = new UpdateWorkItem()
            {
                op = "add",
                path = "/fields/Microsoft.VSTS.TCM.AutomatedTestStorage",
                value = "Tracker.Testing.Automation.Tests.dll"
            };
            var updateTestStatus = new UpdateWorkItem()
            {
                op = "add",
                path = "/fields/Microsoft.VSTS.TCM.AutomationStatus",
                value = "Automated"
            };

            var body = new object[]
                { updateRoot ,
                updateTestName,
                updateStorage,
                updateTestId,
                updateTestStatus};

            return SendAdoPatchRequest($"wit/workitems/{workItemId}", body, "application/json-patch+json");
        }

        public RestResponse AddRelatedLinksToWorkItem(int workItemId, IEnumerable<int> linkIds, int rev)
        {
            var body = new List<object>();
            var updateRoot = new RootUpdateWorkItem()
            {
                op = "test",
                path = "/rev",
                value = rev
            };
            body.Add(updateRoot);
            foreach (var linkId in linkIds)
            {
                var update = new UpdateWorkItem()
                {
                    op = "add",
                    path = "/relations/-",
                    value = new
                    {
                        rel = "System.LinkTypes.Related",
                        url = $"{baseUrl}/wit/workItems/{linkId}",
                        attributes = new { comment = "Related" }
                    }
                };
                body.Add(update);
            }

            return SendAdoPatchRequest($"wit/workitems/{workItemId}", body.ToArray(), "application/json-patch+json");
        }

        /// <summary>
        /// Gets all attachments for a work item
        /// </summary>
        public WorkItemAttachmentsInfo GetWorkItemAttachments(int workItemId)
        {
            try
            {
                var response = SendAdoRequest($"wit/workitems/{workItemId}/attachments", Method.Get);
                if (response.IsSuccessful)
                {
                    return JsonSerializer.Deserialize<WorkItemAttachmentsInfo>(response.Content);
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting attachments for work item {workItemId}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Downloads a specific work item attachment
        /// </summary>
        public string DownloadWorkItemAttachment(int workItemId, string attachmentId, string fileName, string outputFolder)
        {
            try
            {
                var response = SendAdoRequest($"wit/workitems/{workItemId}/attachments/{attachmentId}", Method.Get);
                if (response.IsSuccessful && response.RawBytes != null)
                {
                    Directory.CreateDirectory(outputFolder);
                    var filePath = Path.Combine(outputFolder, $"WorkItem_{workItemId}_{fileName}");
                    File.WriteAllBytes(filePath, response.RawBytes);
                    return filePath;
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error downloading attachment {attachmentId} for work item {workItemId}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Gets work item with expanded relations to see linked items
        /// </summary>
        public WorkItemWithRelations GetWorkItemWithRelations(int workItemId)
        {
            try
            {
                var response = SendAdoRequest($"wit/workitems/{workItemId}?$expand=relations", Method.Get);
                if (response.IsSuccessful)
                {
                    return JsonSerializer.Deserialize<WorkItemWithRelations>(response.Content);
                }
                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting work item {workItemId} with relations: {ex.Message}");
                return null;
            }
        }
    }
}
