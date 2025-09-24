using ADOCore.ApiClients;
using ADOCore.Models;
using RestSharp;
using SharedCore.FileUtilities;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace ADOCore.ApiClietns
{
    public class TestRunApiClient : CoreAdoApiClient
    {
        public TestRunApiClient(AdoSettings adoSettings) : base(adoSettings)
        {
        }

        public List<RunInfo> GetRunInfo(IEnumerable<int> runIds)
            => runIds.Select(runId => GetRunInfo(runId)).ToList();

        public RunInfo GetRunInfo(int runId)
        {
            var response = SendAdoRequest($"test/Runs/{runId}", Method.Get);
            var runsInfo = JsonSerializer.Deserialize<RunInfo>(response.Content);

            return runsInfo;
        }

        public RunStat GetRunStatistic(int runId)
        {
            var response = SendAdoRequest($"test/Runs/{runId}/Statistics", Method.Get);

            if (response.Content.Contains("<!DOCTYPE html>"))
                return null;

            var runStat = JsonSerializer.Deserialize<RunStat>(response.Content);

            return runStat;
        }

        public List<RunStat> GetRunStatistic(IEnumerable<int> runIds)
            => runIds.Select(runId => GetRunStatistic(runId)).ToList();

        public AttachmentsInfo GetAttachmentsInfo(int runId)
        {
            if (runId == 0)
                return null;

            var response = SendAdoRequest($"test/Runs/{runId}/attachments", Method.Get);

            return JsonSerializer.Deserialize<AttachmentsInfo>(response.Content);
        }

        public TestRun GetTrxResults(int runId, int attachmentId)
        {
            var response = GetAttachement(runId, attachmentId);

            return XmlWorker.DeserializeXmlFromMemoryStream<TestRun>(response.Content);
        }

        public testsuites GetJUnitReport(int runId, int attachmentId)
        {
            var response = GetAttachement(runId, attachmentId);

            return XmlWorker.DeserializeXmlFromMemoryStream<testsuites>(response.Content);
        }

        public string GetRawAttachment(int runId, int attachmentId)
        {
            var response = GetAttachement(runId, attachmentId);
            return response?.Content;
        }

        // New methods for test result attachments
        public TestResults GetTestResults(int runId)
        {
            var response = SendAdoRequest($"test/Runs/{runId}/results", Method.Get);
            if (string.IsNullOrEmpty(response.Content))
                return null;
                
            return JsonSerializer.Deserialize<TestResults>(response.Content);
        }

        public AttachmentsInfo GetTestResultAttachmentsInfo(int runId, int testResultId)
        {
            var response = SendAdoRequest($"test/Runs/{runId}/results/{testResultId}/attachments", Method.Get);
            if (string.IsNullOrEmpty(response.Content))
                return null;
                
            return JsonSerializer.Deserialize<AttachmentsInfo>(response.Content);
        }

        public string GetTestResultAttachment(int runId, int testResultId, int attachmentId)
        {
            var response = SendAdoRequest($"test/Runs/{runId}/results/{testResultId}/attachments/{attachmentId}", Method.Get);
            return response?.Content;
        }

        private RestResponse GetAttachement(int runId, int attachmentId)
            => attachmentId == 0 
            ? null 
            : SendAdoRequest($"test/Runs/{runId}/attachments/{attachmentId}", Method.Get);
    }
}
