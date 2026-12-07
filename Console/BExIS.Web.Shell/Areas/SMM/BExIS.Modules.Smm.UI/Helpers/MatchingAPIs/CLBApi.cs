using BExIS.Dim.Entities.Export.GBIF;
using BExIS.Dlm.Entities.SpeciesMatching;
using BExIS.Dlm.Services.SpeciesMatching;
using BExIS.IO.Transform.Output;
using BExIS.Modules.Smm.UI.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Vaiona.Persistence.Api;
using Vaiona.Web.Mvc.Modularity;


namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    public class CLBApi : MatchingApiBase
    {
        public CLBApi(HttpClient http) : base(http) { }

        public override string Identifier => "CLB";

        public override Type OptionsType => typeof(ClbOptions);
        
        public override string BaseUrl => "https://api.checklistbank.org/dataset/";

        public string DefaultSourceKey => "316441";

        public string BaseUrlSuffix => "/match/nameusage/job";

        public string BaseStatusUrl => "https://api.checklistbank.org/job/";

        public override HashSet<string> AcceptableMatchTypes => new HashSet<string>
        {
            "ambiguous",
            "exact",
            "variant",
            "canonical"
        };

        public override string GenMatchingUrl(IApiOptions apiOptions)
        {
            if (apiOptions is ClbOptions clb)
            {
                return $"{BaseUrl}{clb.SourceKey}{BaseUrlSuffix}?format=csv";
            } else
            {
                return $"{BaseUrl}{DefaultSourceKey}{BaseUrlSuffix}?format=csv";
            }
        }

        public override (string FilePath, int RowCount) GenerateInputFile(long datasetId, long dataStructureId, long versionId, int stepId)
        {
            // create DataTable
            DataTable dt = new DataTable("SpeciesUnmatched");

            // ID and scientificName are always present
            dt.Columns.Add("ID", typeof(long));
            dt.Columns.Add("scientificName", typeof(string));

            int writtenCount = 0;

            using (var smrm = new SpeciesMatchingResultManager())
            {
                var smrmRepo = smrm.GetBulkUnitOfWork().GetReadOnlyRepository<SpeciesMatchingResult>();
                List<SpeciesMatchingResult> result = smrmRepo.Query().Where(r => r.DatasetId == datasetId && r.DatasetVersionId == versionId && r.ConfirmedByUser == false).ToList();

                var optionalColumns = new[]
                {
                    new { Name = "authorship", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalAuthorship) },
                    new { Name = "rank", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalRank) },
                    new { Name = "kingdom", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalKingdom) },
                    new { Name = "phylum", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalPhylum) },
                    new { Name = "class", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalClass) },
                    new { Name = "order", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalOrder) },
                    new { Name = "family", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalFamily) },
                    new { Name = "genus", Value = new Func<SpeciesMatchingResult, string>(r => r.OriginalGenus) }
                };

                var columnsToWrite = optionalColumns
                    .Where(column => result.Any(item => !string.IsNullOrWhiteSpace(column.Value(item))))
                    .ToList();

                foreach (var column in columnsToWrite)
                {
                    dt.Columns.Add(column.Name, typeof(string));
                }

                foreach (var item in result)
                {
                    string scientificName = !string.IsNullOrEmpty(item.EditedName)
                        ? item.EditedName
                        : item.OriginalName;

                    if (!string.IsNullOrEmpty(scientificName))
                    {
                        var rowValues = new List<object> { item.Id, scientificName };
                        rowValues.AddRange(columnsToWrite.Select(column => (object)column.Value(item)));
                        dt.Rows.Add(rowValues.ToArray());
                        writtenCount++;
                    }
                }
            }

            var outputManager = new OutputDataManager();
            // put matching files under Datasets/<datasetId>/Matching/<versionId>/
            string ns = Path.Combine(datasetId.ToString(), "Matching", versionId.ToString());
            string title = ProgressHelper.GenMatchingFileName(false, datasetId, stepId, false);

            string filepath = outputManager.GenerateAsciiFile(ns, dt, title, "text/csv", dataStructureId);

            if (!System.IO.File.Exists(filepath)) return (null, 0);
            return (filepath, writtenCount);
        }

        public override List<MatchingResultRow> ReadResultFile(string filepath)
        {
            var result = new List<MatchingResultRow>();

            try
            {
                if (string.IsNullOrWhiteSpace(filepath) || !System.IO.File.Exists(filepath)) return result;

                using (var sr = new StreamReader(filepath, Encoding.UTF8))
                {
                    string headerLine = sr.ReadLine();
                    if (headerLine == null) return result;

                    // parse header columns
                    var headers = TabularFileHelper.ParseCsvLine(headerLine).Select(h => h?.Trim()).ToList();
                    // map header name (case-insensitive) to index
                    var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < headers.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(headers[i]) && !headerIndex.ContainsKey(headers[i]))
                        {
                            headerIndex[headers[i]] = i;
                        }
                    }

                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var fields = TabularFileHelper.ParseCsvLine(line);

                        string GetField(string name)
                        {
                            if (!headerIndex.TryGetValue(name, out int idx)) return string.Empty;
                            if (idx < 0 || idx >= fields.Count) return string.Empty;
                            var v = fields[idx];
                            return string.IsNullOrEmpty(v) ? string.Empty : v;
                        }

                        var entry = new MatchingResultRow
                        {
                            Original_ID = GetField("Original_ID"),
                            Original_scientificName = GetField("Original_scientificName"),
                            Original_rank = GetField("Original_rank"),
                            Original_kingdom = GetField("Original_kingdom"),
                            Original_authorship = GetField("Original_authorship"),
                            MatchType = GetField("MatchType"),
                            MatchIssues = GetField("MatchIssues"),
                            ID = GetField("ID"),
                            Rank = GetField("Rank"),
                            ScientificName = GetField("ScientificName"),
                            Authorship = GetField("Authorship"),
                            Status = GetField("Status"),
                            AcceptedID = GetField("AcceptedID"),
                            AcceptedScientificName = GetField("AcceptedScientificName"),
                            AcceptedAuthorship = GetField("AcceptedAuthorship"),
                            Kingdom = GetField("Kingdom"),
                            Phylum = GetField("Phylum"),
                            Class = GetField("Class"),
                            Order = GetField("Order"),
                            Family = GetField("Family"),
                            Genus = GetField("Genus"),
                            Classification = GetField("Classification")
                        };

                        result.Add(entry);
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                return result;
            }
        }

        public override bool AcceptMatches(long datasetId, long versionId, StepEntry step, HashSet<long> acceptedIds)
        {
            var filepath = ProgressHelper.GetMatchingResultFilepath(datasetId, versionId, step.Id);
            if (filepath == null) return false;

            using (var speciesMatchingResultManager = new SpeciesMatchingResultManager())
            // Use a regular (stateful) unit of work here so that modified entities are tracked by NHibernate.
            // The bulk unit of work uses a stateless session which does not track changes to entities,
            // therefore modifications made to retrieved objects would not be persisted on Commit.
            using (var uow = speciesMatchingResultManager.GetUnitOfWork())
            using (var sr = new StreamReader(filepath, Encoding.UTF8))
            {
                try
                {
                    string headerLine = sr.ReadLine();
                    if (headerLine == null) return false;

                    // parse header columns
                    var headers = TabularFileHelper.ParseCsvLine(headerLine).Select(h => h?.Trim()).ToList();
                    // map header name (case-insensitive) to index
                    var headerIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < headers.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(headers[i]) && !headerIndex.ContainsKey(headers[i]))
                        {
                            headerIndex[headers[i]] = i;
                        }
                    }

                    // pre-filter the species matching results for this dataset/version so we only operate on this subset
                    var repo = uow.GetRepository<SpeciesMatchingResult>();
                    var subsetIds = repo.Query().Where(r => r.DatasetId == datasetId && r.DatasetVersionId == versionId);

                    Debug.WriteLine("Read file header and mapped columns. Now processing lines...");

                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        var fields = TabularFileHelper.ParseCsvLine(line);

                        string GetField(string name)
                        {
                            if (!headerIndex.TryGetValue(name, out int idx)) return string.Empty;
                            if (idx < 0 || idx >= fields.Count) return string.Empty;
                            var v = fields[idx];
                            return string.IsNullOrEmpty(v) ? string.Empty : v;
                        }

                        var original_id = GetField("Original_ID");

                        var entry = new CLBMatchingResultFile
                        {
                            Original_ID = GetField("Original_ID"),
                            //Original_scientificName = GetField("Original_scientificName"),
                            //Original_rank = GetField("Original_rank"),
                            //Original_kingdom = GetField("Original_kingdom"),
                            //Original_authorship = GetField("Original_authorship"),
                            MatchType = GetField("MatchType"),
                            //MatchIssues = GetField("MatchIssues"),
                            ID = GetField("ID"),
                            Rank = GetField("Rank"),
                            ScientificName = GetField("ScientificName"),
                            Authorship = GetField("Authorship"),
                            Status = GetField("Status"),
                            AcceptedID = GetField("AcceptedID"),
                            AcceptedScientificName = GetField("AcceptedScientificName"),
                            AcceptedAuthorship = GetField("AcceptedAuthorship"),
                            Kingdom = GetField("Kingdom"),
                            Phylum = GetField("Phylum"),
                            Class = GetField("Class"),
                            Order = GetField("Order"),
                            Family = GetField("Family"),
                            Genus = GetField("Genus"),
                            //Classification = GetField("Classification")
                        };

                        if (acceptedIds.Contains(long.Parse(original_id)))
                        {
                            // query for the SpeciesMatchingResult with this Original_ID and mark it as confirmed
                            var result = subsetIds.FirstOrDefault(r => r.Id == long.Parse(original_id));
                            if (result != null)
                            {
                                result.ConfirmedByUser = true;
                                result.MatchedName = entry.ScientificName;
                                result.MatchType = entry.MatchType;
                                result.Status = entry.Status;
                                result.StepId = step.Id;
                                result.MatchId = entry.ID;
                                result.MatchRank = entry.Rank;
                                result.MatchAuthorship = entry.Authorship;
                                result.AcceptedId = entry.AcceptedID;
                                result.AcceptedScientificName = entry.AcceptedScientificName;
                                result.AcceptedAuthorship = entry.AcceptedAuthorship;
                                result.TaxonKingdom = entry.Kingdom;
                                result.TaxonPhylum = entry.Phylum;
                                result.TaxonClass = entry.Class;
                                result.TaxonOrder = entry.Order;
                                result.TaxonFamily = entry.Family;
                                result.TaxonGenus = entry.Genus;
                                result.MatchSource = step.MatchSource;
                                result.MatchSourceVersion = step.MatchSourceVersion;
                                result.TimestampMatch = step.TimeStamp;
                            }
                        }

                        Debug.WriteLine("Processed line with Original_ID=" + original_id);
                    }

                    Debug.WriteLine("Commiting  results to database...");
                    uow.Commit();
                    Debug.WriteLine("Finished commiting results.");
                    return true;
                }
                catch (Exception ex)
                {
                    uow.Ignore();
                    return false;
                }
            }
        }

        public override async Task<MatchingApiResponse> MatchAsync(long datasetId, long versionId, string filepath, MatchingProgressModel matchingProgress, IApiOptions apiOptions)
        {
            if (string.IsNullOrWhiteSpace(filepath) || !System.IO.File.Exists(filepath))
            {
                return await Task.FromResult(new MatchingApiResponse
                {
                    Success = false,
                    StatusCode = null,
                    Message = "Export file not generated.",
                    Payload = null
                });
            }

            var step = matchingProgress.GetLatestStep();

            Debug.WriteLine("{====================FILEPATH:====================}");
            Debug.WriteLine(filepath);
            byte[] fileBytes = System.IO.File.ReadAllBytes(filepath);

            // Debug: inspect apiOptions concrete type and values
            try
            {
                if (apiOptions == null)
                {
                    Debug.WriteLine("apiOptions == null");
                }
                else if (apiOptions is ClbOptions clb)
                {
                    Debug.WriteLine($"ClbOptions: SourceKey={clb.SourceKey}");
                }
                else if (apiOptions is GenericOptions gen)
                {
                    Debug.WriteLine("GenericOptions.Raw: " + (gen.Raw != null ? gen.Raw.ToString(Formatting.Indented) : "<null>"));
                }
                else
                {
                    try
                    {
                        Debug.WriteLine("apiOptions: " + JsonConvert.SerializeObject(apiOptions));
                    }
                    catch
                    {
                        Debug.WriteLine("apiOptions type: " + apiOptions.GetType().FullName);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Failed to debug-print apiOptions: " + ex.Message);
            }


            GBFICrendentials credentials = ModuleManager.GetModuleSettings("DIM").GetValueByKey<GBFICrendentials>("gbifapicredentials");
            var username = credentials.Username;
            var password = credentials.Password;

            var authValue = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
            var url = this.GenMatchingUrl(apiOptions);

            using (var content = new ByteArrayContent(fileBytes))
            {
                //content.Headers.ContentType = new MediaTypeHeaderValue("text/tab-separated-values");
                content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                
                using (var request = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    request.Content = content;
                    request.Headers.Authorization = new AuthenticationHeaderValue("Basic", authValue);

                    try
                    {
                        // HttpResponseMessage response = await _http.PostAsync(url, content);
                        var response = await _http.SendAsync(request);

                        // API is down or returns non-success status code, return error response
                        if (!response.IsSuccessStatusCode)
                        {
                            string errorContent = await response.Content.ReadAsStringAsync();
                            return new MatchingApiResponse
                            {
                                Success = false,
                                StatusCode = (int?)response.StatusCode,
                                Message = $"API returned non-success status: {response.StatusCode}. Content: {errorContent}",
                                Payload = errorContent
                            };
                        }

                        string responseString = await response.Content.ReadAsStringAsync();

                        // Try to parse response as JSON object
                        var responseJson = JObject.Parse(responseString);

                        // try to parse the response string as JSON. If parsing fails treat the whole call as a failure
                        // because we cannot interpret the API response reliably.
                        try
                        {

                            // If we have a matching progress step available, update it with download and key
                            if (step != null)
                            {
                                if (responseJson != null)
                                {
                                    var download = responseJson["result"]?["download"]?.ToString();
                                    var key = responseJson["result"]?["key"]?.ToString();
                                    var matchSource = responseJson["dataset"]?["alias"]?.ToString();
                                    var matchSourceVersion = responseJson["dataset"]?["key"]?.ToString();

                                    ProgressHelper.UpdateStep(datasetId, versionId, step.Id, download, key, matchSource, matchSourceVersion, this.Identifier, apiOptions, DateTime.UtcNow);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine("Failed to deserialize ChecklistBank response as JSON: " + ex.Message);
                            Debug.WriteLine("RESPONSE STRING: ");
                            Debug.WriteLine(responseString);
                            return new MatchingApiResponse
                            {
                                Success = false,
                                StatusCode = (int?)response.StatusCode,
                                Message = "Failed to parse API response as JSON.",
                                Payload = responseString
                            };
                        }

                        if (response.IsSuccessStatusCode)
                        {
                            return new MatchingApiResponse
                            {
                                Success = true,
                                StatusCode = (int?)response.StatusCode,
                                Message = null,
                                Payload = responseJson
                            };
                        }
                        else
                        {
                            return new MatchingApiResponse
                            {
                                Success = false,
                                StatusCode = (int?)response.StatusCode,
                                Message = "API returned non-success status.",
                                Payload = responseJson
                            };
                        }
                    }
                    catch (Exception ex)
                    {
                        // failure before request sent or other network error: no HTTP status code available
                        return new MatchingApiResponse
                        {
                            Success = false,
                            StatusCode = null,
                            Message = ex.Message,
                            Payload = null
                        };
                    }
                }
            }
        }

        public override async Task<string> DownloadResultFile(long datasetId, long versionId, int stepId, MatchingProgressModel matchingProgress)
        {
            var step = matchingProgress.GetStepById(stepId);
            if (step == null) return null;
            Debug.WriteLine("Succesfully loaded step from matchingProgress...");

            var downloadLink = step.DownloadLink;
            Debug.WriteLine(downloadLink, "DownloadLink: ");
            Debug.WriteLine(datasetId.ToString(), versionId.ToString(), stepId.ToString(), "Getting Matched Filepath...");
            var filepath = ProgressHelper.GetMatchingResultFilepath(datasetId, versionId, stepId, false);
            Debug.WriteLine(filepath, "Retrieved filepath...");

            if (filepath == null) return null;

            if (string.IsNullOrWhiteSpace(downloadLink)) return null;

            Debug.WriteLine("Starting download attempt on filepath: ", filepath);

            try
            {
                // create a download marker file to indicate active download
                var markerPath = filepath + ".downloading";
                if (File.Exists(markerPath))
                {
                    // if marker is recent assume another process is downloading
                    var lastWrite = File.GetLastWriteTimeUtc(markerPath);
                    if (DateTime.UtcNow - lastWrite < TimeSpan.FromHours(24))
                    {
                        Debug.WriteLine("Download already in progress for " + filepath);
                        return null;
                    }
                    else
                    {
                        // stale marker, try to remove
                        try { File.Delete(markerPath); } catch { }
                    }
                }

                try
                {
                    // write basic metadata to marker so other processes can inspect
                    var markerContent = "download_start=" + DateTime.UtcNow.ToString("o") +
                                        "\njobKey=" + (step?.JobKey ?? string.Empty) +
                                        "\ndownloadLink=" + (step?.DownloadLink ?? string.Empty);
                    File.WriteAllText(markerPath, markerContent, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine("Could not create marker file: " + ex.Message);
                }
                // ensure target directory exists
                var targetDir = Path.GetDirectoryName(filepath);
                if (!string.IsNullOrEmpty(targetDir) && !Directory.Exists(targetDir))
                {
                    Directory.CreateDirectory(targetDir);
                }

                // download the zip to a temporary file
                var tempZip = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".zip");
                using (var response = await _http.GetAsync(downloadLink))
                {
                    if (!response.IsSuccessStatusCode) return null;

                    using (var fs = new FileStream(tempZip, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        await response.Content.CopyToAsync(fs);
                    }
                }

                // open the zip and find the first .csv entry
                using (var archive = ZipFile.OpenRead(tempZip))
                {
                    ZipArchiveEntry csvEntry = null;
                    foreach (var entry in archive.Entries)
                    {
                        if (entry == null) continue;
                        if (entry.FullName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                        {
                            csvEntry = entry;
                            break;
                        }
                    }

                    if (csvEntry == null)
                    {
                        // no csv found
                        try { File.Delete(markerPath); } catch { }
                        return null;
                    }

                    // extract the csv entry to the desired filepath (overwrite if exists)
                    // ZipArchiveEntry.ExtractToFile throws if file exists and overwrite not specified in older frameworks,
                    // so delete target if exists first.
                    if (File.Exists(filepath)) File.Delete(filepath);
                    csvEntry.ExtractToFile(filepath);
                }

                // cleanup temp file
                try { File.Delete(tempZip); } catch { }

                try { File.Delete(markerPath); } catch { }

                return filepath;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Failed to download or extract CLB result file: " + ex.Message);
                // ensure marker cleanup on failure
                try { var markerPath = filepath + ".downloading"; if (File.Exists(markerPath)) File.Delete(markerPath); } catch { }
                return null;
            }
        }

        public override async Task<MatchingJobStatus> GetMatchingJobStatus(StepEntry step)
        {
            if (step == null || string.IsNullOrWhiteSpace(step.JobKey))
            {
                return MatchingJobStatus.Failed;
            }

            var url = $"{BaseStatusUrl}{step.JobKey}";

            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Get, url))
                using (var response = await _http.SendAsync(request))
                {
                    Debug.WriteLine(response);

                    string responseString = await response.Content.ReadAsStringAsync();
                    Debug.WriteLine(responseString);

                    if (!response.IsSuccessStatusCode)
                    {
                        return MatchingJobStatus.Failed;
                    }

                    JObject responseJson;
                    try
                    {
                        responseJson = JObject.Parse(responseString);
                    }
                    catch (JsonException ex)
                    {
                        Debug.WriteLine("Failed to deserialize ChecklistBank status response: " + ex.Message);
                        return MatchingJobStatus.Failed;
                    }

                    var statusToken = responseJson["status"] ?? responseJson["result"]?["status"];
                    if (statusToken == null || statusToken.Type == JTokenType.Null)
                    {
                        return MatchingJobStatus.Failed;
                    }

                    var status = statusToken.ToString();
                    if (string.Equals(status, "finished", StringComparison.OrdinalIgnoreCase))
                    {
                        return MatchingJobStatus.Finished;
                    }

                    if (string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase))
                    {
                        return MatchingJobStatus.Failed;
                    }

                    return MatchingJobStatus.Running;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Failed to retrieve ChecklistBank job status: " + ex.Message);
                return MatchingJobStatus.Failed;
            }
        }
    }
}