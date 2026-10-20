using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using BExIS.Modules.Smm.UI.Helpers.MatchingAPIs;

namespace BExIS.Modules.Smm.UI.Models
{
    public class MatchingProgressModel
    {

        public List<StepEntry> Steps { get; set; } = new List<StepEntry>();

        // total number of rows in the original data, should be set at the beginning of the matching process
        public int NumRowsGlobal { get; set; }

        // identifier for the dataset being matched, should be set at the beginning of the matching process
        public long DatasetId { get; set; }

        // identifier for the specific version of the dataset being matched, should be set at the beginning of the matching process
        public long VersionId { get; set; }

        public int GetNewId()
        {
            return Steps.Count;
        }

        public StepEntry GetLatestStep()
        {
            // Return the last step in the list or null when there are no steps
            if (Steps == null || Steps.Count == 0) return null;

            return Steps.Last();
        }

        public void AddStep(int id, int numRows, string inputFileName, string apiIdentifier)
        {
            var entry = new StepEntry
            {
                Id = id,
                NumRows = numRows,
                InputFileName = inputFileName,
                ResultFileName = string.Empty,
                ApiIdentifier = apiIdentifier,
                ApiOptionsRaw = null,
                DownloadLink = string.Empty,
                JobKey = string.Empty,
                MatchSource = string.Empty,
                MatchSourceVersion = string.Empty,
                TimeStamp = DateTime.MinValue,
                FinishedReview = false,
            };

            Steps.Add(entry);
        }

        public bool AllStepsCompleted()
        {
            // Return true when there are no unfinished steps (i.e. no step with Done == false)
            return Steps == null || Steps.All(s => s.IsCompleted());
        }

        public bool IsCompletedById(int stepId)
        {
            // Return false when there are no steps
            if (Steps == null || Steps.Count == 0) return false;

            var entry = Steps.FirstOrDefault(s => s.Id == stepId);

            if (entry == null) return false;

            return entry.IsCompleted();
        }

        public string GetApiIdentifierById(int stepId)
        {
            // Return null when there are no steps
            if (Steps == null || Steps.Count == 0) return null;

            var entry = Steps.FirstOrDefault(s => s.Id == stepId);

            return entry?.ApiIdentifier;
        }

        public StepEntry GetStepById(int stepId)
        {
            if (Steps == null || Steps.Count == 0) return null;

            return Steps.FirstOrDefault(s => s.Id == stepId);
        }

        public bool UpdateStep(StepEntry updatedStep)
        {
            // Validate input and existing steps
            if (updatedStep == null) return false;
            if (Steps == null || Steps.Count == 0) return false;

            var existing = Steps.FirstOrDefault(s => s.Id == updatedStep.Id);
            if (existing == null) return false;

            // Update fields of the existing entry
            existing.NumRows = updatedStep.NumRows;
            existing.InputFileName = updatedStep.InputFileName;
            existing.ResultFileName = updatedStep.ResultFileName;
            existing.ApiIdentifier = updatedStep.ApiIdentifier;
            existing.ApiOptionsRaw = updatedStep.ApiOptionsRaw;
            existing.DownloadLink = updatedStep.DownloadLink;
            existing.MatchSource = updatedStep.MatchSource;
            existing.MatchSourceVersion = updatedStep.MatchSourceVersion;
            existing.JobKey = updatedStep.JobKey;

            return true;
        }
    }

    // Represents a single step in the matching process
    // Each step corresponds to a matching operation, which involves an input file, result file and an API call
    // to a file based matching service (e.g. CheckListBank). The step is considered completed when the result file is available and the API call is done.
    public class StepEntry
    {
        // identifier for this step, should be unique within the context of a MatchingProgressModel
        public int Id { get; set; }
        
        // number of rows in the input file
        public int NumRows { get; set; }

        // name of the input file for this step
        public string InputFileName { get; set; }

        // name of the result file for this step, should be non-empty when the step is completed
        public string ResultFileName { get; set; }

        // identifier for the API call associated with this step, should be non-empty when the step is completed
        public string ApiIdentifier { get; set; }

        // download link for the result file
        public string DownloadLink { get; set; }

        // title of the match source, most likely an external dataset (only for display purposes)
        public string MatchSource { get; set; }

        // title of the version of the match source (only for display purposes)
        public string MatchSourceVersion { get; set; }

        // timestamp when the match request is sent
        public DateTime TimeStamp { get; set; }

        public string JobStatus { get; set; }

        // job key for tracking the matching job (if asynchronous)
        public string JobKey { get; set; }

        public bool FinishedReview { get; set; }

        // raw JSON payload for the API options. We persist this to the progress file.
        [JsonProperty("apiOptions")]
        public JObject ApiOptionsRaw { get; set; }

        // Helper to obtain a typed IApiOptions using a MatchingApiProvider.
        // The provider resolves the concrete options type based on ApiIdentifier.
        public IApiOptions GetTypedApiOptions(MatchingApiProvider provider)
        {
            if (ApiOptionsRaw == null) return null;
            if (provider == null) provider = new MatchingApiProvider();
            return provider.ResolveOptions(ApiIdentifier, ApiOptionsRaw);
        }

        // Helper to set the ApiOptionsRaw from a typed IApiOptions instance.
        // GenericOptions.Raw is preserved as-is; other types are serialized to JObject.
        public void SetTypedApiOptions(IApiOptions options)
        {
            if (options == null)
            {
                ApiOptionsRaw = null;
                return;
            }

            if (options is GenericOptions g)
            {
                ApiOptionsRaw = g.Raw;
            }
            else
            {
                ApiOptionsRaw = JObject.FromObject(options);
            }
        }

        public bool IsReadyToMatch()
        {
            // input file exists
            // matching process has not started for this step
            return !string.IsNullOrEmpty(InputFileName) && string.IsNullOrEmpty(JobKey) && string.IsNullOrEmpty(ResultFileName) && string.IsNullOrEmpty(DownloadLink);
        }

        public bool IsCompleted()
        {
            // step is completed when the result file is available and the API call is done
            return !string.IsNullOrEmpty(ResultFileName);
        }
    }
}