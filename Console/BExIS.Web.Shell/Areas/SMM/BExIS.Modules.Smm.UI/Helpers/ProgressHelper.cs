using BExIS.Dim.Entities.Mappings;
using BExIS.Modules.Smm.UI.Helpers.MatchingAPIs;
using BExIS.Modules.Smm.UI.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web;
using Vaiona.Utils.Cfg;

namespace BExIS.Modules.Smm.UI.Helpers
{
    public class ProgressHelper
    {
        public const string HeaderMappingsFilename = "header_mappings.json";
        public const string MatchingProgressFilename = "matching_progress.json";
        public const string ResultFilePrefix = "species_matched";
        public const string InputFilePrefix = "species_unmatched";
        public const string MatchingFolderName = "Matching";

        public static MatchingProgressModel LoadMatchingProgress(long datasetId, long versionId)
        {
            string directory = RequireMatchingDir(datasetId, versionId);
            string filepath = Path.Combine(directory, MatchingProgressFilename);

            if (!File.Exists(filepath))
            {
                throw new FileNotFoundException($"Matching progress file not found for datasetId {datasetId} and versionId {versionId}.");
            }

            try
            {
                string content = File.ReadAllText(filepath);
                if (string.IsNullOrWhiteSpace(content))
                {
                    throw new InvalidOperationException($"Matching progress file is empty for datasetId {datasetId} and versionId {versionId}.");
                }

                return JsonConvert.DeserializeObject<MatchingProgressModel>(content);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Failed to deserialize matching progress file for datasetId {datasetId} and versionId {versionId}.", ex);
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException($"Failed to read matching progress file for datasetId {datasetId} and versionId {versionId}.", ex);
            }
        }

        // Loads the header mappings JSON file for the given dataset id.
        public static HeaderMappingsModel LoadHeaderMappings(long datasetId, long versionId)
        {
            string directory = RequireMatchingDir(datasetId, versionId);
            string filepath = Path.Combine(directory, HeaderMappingsFilename);

            if (!File.Exists(filepath))
            {
                throw new FileNotFoundException($"Header Mappings file not found for datasetId {datasetId} and versionId {versionId}.");
            }

            try
            {
                string content = File.ReadAllText(filepath);
                if (string.IsNullOrWhiteSpace(content))
                {
                    throw new InvalidOperationException($"Header mappings file is empty for datasetId {datasetId} and versionId {versionId}.");
                }

                return JsonConvert.DeserializeObject<HeaderMappingsModel>(content);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Failed to deserialize header mappings file for datasetId {datasetId} and versionId {versionId}.", ex);
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException($"Failed to read header mappings file for datasetId {datasetId} and versionId {versionId}.", ex);
            }
        }

        // Creates the matching folder structure for a given dataset and version. /Datasets/{datasetId}/Matching/{versionId}/
        public static void EnsureMatchingFolderExists(long datasetId, long versionId)
        {
            string targetPath = Path.Combine(AppConfiguration.DataPath, "Datasets", datasetId.ToString(), MatchingFolderName, versionId.ToString());
            string parentPath = Path.Combine(AppConfiguration.DataPath, "Datasets", datasetId.ToString());

            if (!Directory.Exists(parentPath))
            {
                throw new DirectoryNotFoundException($"CreateMatchingFolder: dataset directory does not exist for datasetId {datasetId} and versionId {versionId}.");
            }

            if (Directory.Exists(targetPath))
            {
                return;
            }

            try
            {
                Directory.CreateDirectory(targetPath);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new InvalidOperationException($"Failed to create folder structure at path '{targetPath}'. Check permissions or disk access.", ex);
            }
        }

        // Creates a Matching progress json file with an empty Steps list.
        public static void CreateMatchingProgressFile(long datasetId, long versionId, int numRowsGlobal)
        {
            EnsureMatchingFolderExists(datasetId, versionId);
            string directory = RequireMatchingDir(datasetId, versionId);
            string filepath = Path.Combine(directory, MatchingProgressFilename);
            var model = new MatchingProgressModel
            {
                DatasetId = datasetId,
                NumRowsGlobal = numRowsGlobal,
                Steps = new List<StepEntry>()
            };

            try
            {
                string json = JsonConvert.SerializeObject(model, Formatting.Indented);
                File.WriteAllText(filepath, json);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Failed to serialize matching progress data for Dataset {datasetId}.", ex);
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException($"I/O error while writing matching progress file at '{filepath}'.", ex);
            }
        }

        public static void AddStep(long datasetId, long versionId, int id, int numRows, string inputFileName, string apiIdentifier)
        {
            var matchingProgress = LoadMatchingProgress(datasetId, versionId);

            matchingProgress.AddStep(id, numRows, inputFileName, apiIdentifier);
            SaveMatchingProgress(datasetId, versionId, matchingProgress);
        }

        public static void AddResultFile(long datasetId, long versionId, int stepId, string resultFileName)
        {
            var matchingProgress = LoadMatchingProgress(datasetId, versionId);

            var s = matchingProgress.GetStepById(stepId);
            if (s != null)
            {
                s.ResultFileName = resultFileName;
                matchingProgress.UpdateStep(s);
            }

            SaveMatchingProgress(datasetId, versionId, matchingProgress);
        }

        public static void RemoveLastStep(long datasetId, long versionId, int stepId)
        {
            var matchingProgress = LoadMatchingProgress(datasetId, versionId);

            if (matchingProgress == null || matchingProgress.Steps == null || matchingProgress.Steps.Count == 0)
            {
                throw new InvalidOperationException($"The step {stepId} you were trying to delete does not exist.");
            }

            var latestInModel = matchingProgress.GetLatestStep();
            if (latestInModel == null || latestInModel.Id != stepId)
            {
                // throw to abort the save and signal to caller
                throw new InvalidOperationException("Only the latest step can be deleted.");
            }

            if (latestInModel.IsCompleted() || !string.IsNullOrEmpty(latestInModel.ResultFileName) || !string.IsNullOrEmpty(latestInModel.JobKey) || !string.IsNullOrEmpty(latestInModel.DownloadLink))
            {
                throw new InvalidOperationException($"The selected step {stepId} has associated results and thus can not be deleted.");
            }

            // find index and remove exactly one element
            int idx = matchingProgress.Steps.FindIndex(s => s.Id == stepId);
            if (idx < 0)
            {
                throw new KeyNotFoundException("Step not found in matching progress.");
            }

            matchingProgress.Steps.RemoveAt(idx);

            SaveMatchingProgress(datasetId, versionId, matchingProgress);
        }

        public static void UpdateStep(long datasetId, long versionId, int stepId, string downloadLink, string jobKey, string matchSource, string matchSourceVersion, string apiIdentifier, IApiOptions apiOptions, DateTime timeStamp)
        {
            var matchingProgress = LoadMatchingProgress(datasetId, versionId);

            var s = matchingProgress.GetStepById(stepId);
            if (s != null)
            {
                if (!string.IsNullOrEmpty(downloadLink)) s.DownloadLink = downloadLink;
                if (!string.IsNullOrEmpty(jobKey)) s.JobKey = jobKey;
                if (!string.IsNullOrEmpty(matchSource)) s.MatchSource = matchSource;
                if (!string.IsNullOrEmpty(matchSourceVersion)) s.MatchSourceVersion = matchSourceVersion;
                if (apiOptions != null) s.SetTypedApiOptions(apiOptions);
                s.ApiIdentifier = apiIdentifier;
                s.TimeStamp = timeStamp;
                matchingProgress.UpdateStep(s);
            }

            SaveMatchingProgress(datasetId, versionId, matchingProgress);
        }

        public static void UpdateStepJobStatus(long datasetId, long versionId, int stepId, MatchingJobStatus jobStatus)
        {
            var matchingProgress = LoadMatchingProgress(datasetId, versionId);
            var s = matchingProgress.GetStepById(stepId);
            if (s != null)
            {
                s.JobStatus = jobStatus.ToString();
                matchingProgress.UpdateStep(s);
                SaveMatchingProgress(datasetId, versionId, matchingProgress);
            }
        }

        public static void MarkStepFinished(long datasetId, long versionId, int stepId)
        {
            var matchingProgress = LoadMatchingProgress(datasetId, versionId);
            var s = matchingProgress.GetStepById(stepId);
            if (s != null)
            {
                s.FinishedReview = true;
                matchingProgress.UpdateStep(s);
                SaveMatchingProgress(datasetId, versionId, matchingProgress);
            }
        }

        public static void SaveMatchingProgress(long datasetId, long versionId, MatchingProgressModel model)
        {
            string directory = RequireMatchingDir(datasetId, versionId);
            string filepath = Path.Combine(directory, MatchingProgressFilename);

            // serialize
            string json;
            try
            {
                json = JsonConvert.SerializeObject(model, Formatting.Indented);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Failed to serialize matching progress data for Dataset {model.DatasetId}.", ex);
            }

            // write atomically
            try
            {
                // write to temp file in same directory
                string temp = filepath + ".tmp";
                File.WriteAllText(temp, json, Encoding.UTF8);

                if (File.Exists(filepath))
                {
                    // create a timestamped backup
                    string backup = filepath + ".bak";
                    File.Replace(temp, filepath, backup);
                }
                else
                {
                    // move into place
                    File.Move(temp, filepath);
                }

                // success
                return;
            }
            catch (IOException ex)
            {
                throw new IOException(ex.Message);
            }
        }

        public static void CreateHeaderMappingsFile(HeaderMappingsModel data, long datasetId, long versionId)
        {
            foreach (var entry in data.Mappings)
            {
                if (!MappingValidator.IsValid(entry.HeaderMapping))
                {
                    throw new InvalidDataException("Given HeaderMapping is invalid: " + entry.HeaderMapping);
                }
            }

            EnsureMatchingFolderExists(datasetId, versionId);
            string directory = RequireMatchingDir(datasetId, versionId);
            string filepath = Path.Combine(directory, HeaderMappingsFilename);

            try
            {
                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                File.WriteAllText(filepath, json);
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Failed to serialize header mappings data for Dataset {datasetId}.", ex);
            }
            catch (IOException ex)
            {
                throw new InvalidOperationException($"I/O error while writing header mappings file at '{filepath}'.", ex);
            }
        }

        public static string GenMatchingFileName(bool matched, long datasetId, int suffixId, bool withFileEnding = true)
        {
            string prefix = matched ? ResultFilePrefix : InputFilePrefix;
            if (withFileEnding)
            {
                return $"{prefix}_{datasetId}_{suffixId}.csv";
            }
            else
            {
                return $"{prefix}_{datasetId}_{suffixId}";
            }
        }

        public static string GetMatchingResultFilepath(long datasetId, long versionId, int stepId, bool mustExist = true)
        {
            string directory = GetMatchingDir(datasetId, versionId);
            if (directory == null)
            {
                    return null;
            }

            string filename = GenMatchingFileName(true, datasetId, stepId);
            string filepath = Path.Combine(directory, filename);

            if (mustExist && !File.Exists(filepath))
            {
                return null;
            }
            else
            {
                return filepath;
            }
        }

        // Returns ../Datasets/{datasetId}/Matching/{versionId}/ or null if the folder does not exist
        public static string GetMatchingDir(long datasetId, long versionId)
        {
            string directory = Path.Combine(AppConfiguration.DataPath, "Datasets", datasetId.ToString(), MatchingFolderName, versionId.ToString());
            return Directory.Exists(directory) ? directory : null;
        }

        // Returns ../Datasets/{datasetId}/Matching/{versionId}/ or throws DirectoryNotFoundException if the folder does not exist
        private static string RequireMatchingDir(long datasetId, long versionId)
        {
            string directory = GetMatchingDir(datasetId, versionId);
            if (directory == null)
            {
                throw new DirectoryNotFoundException($"Matching directory does not exist for datasetId {datasetId} and versionId {versionId}.");
            }
            return directory;
        }

        public static bool HasMatchingProgress(long datasetId, long versionId)
        {
            string directory = Path.Combine(AppConfiguration.DataPath, "Datasets", datasetId.ToString(), MatchingFolderName, versionId.ToString());
            string filepath = Path.Combine(directory, MatchingProgressFilename);
            return File.Exists(filepath);
        }

        public static bool HasHeaderMappings(long datasetId, long versionId)
        {
            string directory = Path.Combine(AppConfiguration.DataPath, "Datasets", datasetId.ToString(), MatchingFolderName, versionId.ToString());
            string filepath = Path.Combine(directory, HeaderMappingsFilename);
            return File.Exists(filepath);
        }
    }
}