using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ADOCore.Models
{
    /// <summary>
    /// Work item attachments response model
    /// </summary>
    public class WorkItemAttachmentsInfo
    {
        public int count { get; set; }
        public WorkItemAttachment[] value { get; set; }
    }

    /// <summary>
    /// Individual work item attachment model
    /// </summary>
    public class WorkItemAttachment
    {
        public string id { get; set; }
        public string name { get; set; }
        public string url { get; set; }
        public DateTime createdDate { get; set; }
        public string comment { get; set; }
        public WorkItemAttachmentAttributes attributes { get; set; }
    }

    /// <summary>
    /// Work item attachment attributes
    /// </summary>
    public class WorkItemAttachmentAttributes
    {
        public string authorizedDate { get; set; }
        public int length { get; set; }
        public string attachedBy { get; set; }
        public string name { get; set; }
        public string resourceSize { get; set; }
    }

    /// <summary>
    /// Work item with relations expanded
    /// </summary>
    public class WorkItemWithRelations
    {
        public int id { get; set; }
        public int rev { get; set; }
        public WorkItemFields fields { get; set; }
        public WorkItemRelation[] relations { get; set; }
        public _Links5 _links { get; set; }
        public string url { get; set; }
    }

    /// <summary>
    /// Work item relation model
    /// </summary>
    public class WorkItemRelation
    {
        public string rel { get; set; }
        public string url { get; set; }
        public WorkItemRelationAttributes attributes { get; set; }
    }

    /// <summary>
    /// Work item relation attributes
    /// </summary>
    public class WorkItemRelationAttributes
    {
        public string comment { get; set; }
        public string name { get; set; }
        public DateTime authorizedDate { get; set; }
        public int id { get; set; }
        public string resourceCreatedDate { get; set; }
        public string resourceModifiedDate { get; set; }
        public int resourceSize { get; set; }
        public bool isOutput { get; set; }
    }
}
