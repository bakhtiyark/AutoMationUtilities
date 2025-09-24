using System;
using System.Collections.Generic;

namespace ADOCore.Models
{
    public class TestResults
    {
        public List<TestResult> value { get; set; }
        public int count { get; set; }
    }

    public class TestResult
    {
        public int id { get; set; }
        public string outcome { get; set; }
        public string testCaseTitle { get; set; }
        public string automatedTestName { get; set; }
        public DateTime? startedDate { get; set; }
        public DateTime? completedDate { get; set; }
        public double durationInMs { get; set; }
        public string errorMessage { get; set; }
        public string state { get; set; }
        public int priority { get; set; }
        public string computerName { get; set; }
        public string owner { get; set; }
        public string runBy { get; set; }
        
        // Using object for complex types that may vary in structure
        public object project { get; set; }
        public object testRun { get; set; }
        public object testCaseReferenceId { get; set; }
        public object failureType { get; set; }
        public object lastUpdatedBy { get; set; }
        public object lastUpdatedDate { get; set; }
        public object resultGroupType { get; set; }
        public object resolutionState { get; set; }
        public object automatedTestStorage { get; set; }
    }
}
