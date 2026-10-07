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

        // Safer saving API: load authoritative model from disk, apply a mutation action, validate transition rules
        // (only appending a step or modifying the latest step is allowed), then atomically persist the change.
        public static void SaveMatchingProgress(long datasetId, long versionId, Action<MatchingProgressModel> mutate)
        {
            if (mutate == null) throw new ArgumentNullException(nameof(mutate));

            string directory = RequireMatchingDir(datasetId, versionId);
            string filepath = Path.Combine(directory, MatchingProgressFilename);

            const int maxAttempts = 3;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                MatchingProgressModel before = null;
                MatchingProgressModel after = null;

                bool fileExists = File.Exists(filepath);

                if (fileExists)
                {
                    try
                    {
                        string content = File.ReadAllText(filepath, Encoding.UTF8);
                        before = string.IsNullOrWhiteSpace(content)
                            ? new MatchingProgressModel { DatasetId = datasetId, VersionId = versionId, Steps = new List<StepEntry>() }
                            : JsonConvert.DeserializeObject<MatchingProgressModel>(content);
                    }
                    catch (IOException ex)
                    {
                        throw new InvalidOperationException($"Failed to read matching progress file for datasetId {datasetId} and versionId {versionId}.", ex);
                    }
                }
                else
                {
                    before = new MatchingProgressModel { DatasetId = datasetId, VersionId = versionId, Steps = new List<StepEntry>() };
                }

                // deep clone 'before' to 'after' so mutate works on a copy
                var cloned = JsonConvert.DeserializeObject<MatchingProgressModel>(JsonConvert.SerializeObject(before));
                after = cloned ?? new MatchingProgressModel { DatasetId = datasetId, VersionId = versionId, Steps = new List<StepEntry>() };

                // apply caller mutation
                mutate(after);

                // basic sanity: dataset/version should not change
                after.DatasetId = before.DatasetId;
                after.VersionId = before.VersionId;

                // validate allowed transition
                if (!IsValidTransition(before, after))
                {
                    throw new InvalidOperationException("Illegal change detected in matching progress. Only appending a step or modifying the latest step is allowed.");
                }

                // serialize
                string json;
                try
                {
                    json = JsonConvert.SerializeObject(after, Formatting.Indented);
                }
                catch (JsonException ex)
                {
                    throw new InvalidOperationException($"Failed to serialize matching progress data for Dataset {datasetId}.", ex);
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
                catch (IOException)
                {
                    // maybe concurrent write, retry
                    System.Threading.Thread.Sleep(50);
                    continue;
                }
            }

            throw new IOException("Failed to save matching progress after multiple attempts due to concurrent modifications.");
        }

        // Validate that the only changes between before and after are either:
        // - appending one or more steps at the end (previous steps unchanged)
        // - or modifying fields of the last step only (previous steps unchanged and no count change)
        private static bool IsValidTransition(MatchingProgressModel before, MatchingProgressModel after)
        {
            if (before == null || after == null) return false;

            var bSteps = before.Steps ?? new List<StepEntry>();
            var aSteps = after.Steps ?? new List<StepEntry>();

            Debug.WriteLine("Debugging IsValidTransition:");
            Debug.WriteLine(bSteps);
            Debug.WriteLine(aSteps);

            // allow removal of exactly the latest step (one-step rollback) OR no removal
            if (aSteps.Count < bSteps.Count)
            {
                // permit removing exactly one step (the latest) when all previous steps are identical
                if (aSteps.Count == bSteps.Count - 1)
                {
                    for (int i = 0; i < aSteps.Count; i++)
                    {
                        if (!StepEquals(bSteps[i], aSteps[i])) return false;
                    }
                    // removal of the last step is allowed
                }
                else
                {
                    return false;
                }
            }

            // ensure all previous steps (except possibly the last) are identical by Id and stable fields
            int common = Math.Min(bSteps.Count, aSteps.Count);
            for (int i = 0; i < common; i++)
            {
                var bs = bSteps[i];
                var as_ = aSteps[i];
                if (i < bSteps.Count - 1)
                {
                    // for all but the last original step they must be identical
                    if (!StepEquals(bs, as_)) return false;
                }
                else
                {
                    // last original step: allow changes only if step count did not change (i.e., modification of latest)
                    if (aSteps.Count == bSteps.Count)
                    {
                        // allow modification of last step -> no further checks here
                    }
                    else
                    {
                        // if new steps appended, the previous steps must be identical
                        if (!StepEquals(bs, as_)) return false;
                    }
                }
            }

            // dataset-level fields should not change
            if (before.DatasetId != after.DatasetId) return false;
            if (before.VersionId != after.VersionId) return false;
            if (before.NumRowsGlobal != after.NumRowsGlobal) return false;

            return true;
        }

        private static bool StepEquals(StepEntry a, StepEntry b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            return a.Id == b.Id
                && a.NumRows == b.NumRows
                && string.Equals(a.InputFileName, b.InputFileName, StringComparison.Ordinal)
                && string.Equals(a.ResultFileName, b.ResultFileName, StringComparison.Ordinal)
                && string.Equals(a.ApiIdentifier, b.ApiIdentifier, StringComparison.Ordinal)
                && string.Equals(a.DownloadLink, b.DownloadLink, StringComparison.Ordinal)
                && string.Equals(a.MatchSource, b.MatchSource, StringComparison.Ordinal)
                && string.Equals(a.JobKey, b.JobKey, StringComparison.Ordinal)
                && a.TimeStamp == b.TimeStamp;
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

        // Persist the provided MatchingProgressModel to the dataset's matching_progress.json file.
        // This method will overwrite the file regardless of whether it already exists.
        public static void SaveMatchingProgress(MatchingProgressModel model, long datasetId, long versionId)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model), "MatchingProgressModel cannot be null.");
            }

            string directory = RequireMatchingDir(datasetId, versionId);
            string filepath = Path.Combine(directory, MatchingProgressFilename);

            try
            {
                string json = JsonConvert.SerializeObject(model, Formatting.Indented);

                // Overwrite the file (or create it if missing)
                File.WriteAllText(filepath, json, Encoding.UTF8);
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