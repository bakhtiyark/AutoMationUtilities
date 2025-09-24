using ADOCore;
using ADOCore.ApiClients;
using ADOCore.Models;
using RestSharp;
using System;
using System.Collections.Generic;

namespace ADOCore.Steps
{
    public class WorkItemApiSteps
    {
        public WorkItemApiClient client { get; private set; }

        public WorkItemApiSteps(AdoSettings adoSettings)
        {
            client = new WorkItemApiClient(adoSettings);
        }

        public WorkItem? GetWorkItem(int? workItemId)
        => workItemId == 0
            ? null
            : client.GetWorkItem(workItemId.Value);

        public RestResponse UpdateAutomationAssociation(int workItemId, string fullTestName)
            => client.UpdateAutomationAssociation(workItemId, fullTestName, GetRev(workItemId));

        public RestResponse AddRelatedLinksToWorkItem(int workItemId, IEnumerable<int> linkIds)
            => client.AddRelatedLinksToWorkItem(workItemId, linkIds, GetRev(workItemId));

        /// <summary>
        /// Gets all attachments for a work item
        /// </summary>
        public WorkItemAttachmentsInfo GetWorkItemAttachments(int workItemId)
            => client.GetWorkItemAttachments(workItemId);

        /// <summary>
        /// Downloads a specific work item attachment
        /// </summary>
        public string DownloadWorkItemAttachment(int workItemId, string attachmentId, string fileName, string outputFolder)
            => client.DownloadWorkItemAttachment(workItemId, attachmentId, fileName, outputFolder);

        /// <summary>
        /// Gets work item with expanded relations
        /// </summary>
        public WorkItemWithRelations GetWorkItemWithRelations(int workItemId)
            => client.GetWorkItemWithRelations(workItemId);

        private int GetRev(int workItemId)
        {
            var item = GetWorkItem(workItemId);
            if (item == null)
                throw new NullReferenceException($"Could not get work item {workItemId}");

            return item.rev;
        }
    }
}
