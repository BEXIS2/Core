using BExIS.App.Bootstrap.Attributes;
using BExIS.App.Bootstrap.Helpers;
using BExIS.Dim.Entities.Export.GBIF;
using BExIS.Dim.Entities.Mappings;
using BExIS.Dlm.Entities.Data;
using BExIS.Dlm.Entities.DataStructure;
using BExIS.Dlm.Entities.SpeciesMatching;
using BExIS.Dlm.Services.Data;
using BExIS.Dlm.Services.SpeciesMatching;
using BExIS.IO.Transform.Output;
using BExIS.Modules.Dim.UI.Models.Api;
using BExIS.Modules.Smm.UI.Helpers;
using BExIS.Modules.Smm.UI.Helpers.MatchingAPIs;
using BExIS.Modules.Smm.UI.Models;
using BExIS.Security.Entities.Authorization;
using BExIS.Security.Entities.Requests;
using BExIS.Security.Entities.Subjects;
using BExIS.Security.Entities.Versions;
using BExIS.Security.Services.Authorization;
using BExIS.Security.Services.Objects;
using BExIS.Security.Services.Subjects;
using BExIS.UI.Helpers;
using BExIS.UI.Models;
using BExIS.Utils.Config;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using System.Web.Http.Results;
using System.Web.Mvc;
using System.Xml.Linq;
using Vaiona.Persistence.Api;
using Vaiona.Utils.Cfg;
using Vaiona.Web.Mvc.Modularity;


namespace BExIS.Modules.Smm.UI.Controllers
{
    public class SpeciesController : Controller
    {
        private readonly UserManager _userManager;

        // Provides access to file based matching Api functions (file creation, - reading, matching via request, ...)
        readonly MatchingApiProvider matchingApiProvider = new MatchingApiProvider();

        readonly NameMatchingApiProvider nameMatchingApiProvider = new NameMatchingApiProvider();

        // used only for accessing local DataStatistics api
        private static readonly HttpClient _httpClient = new HttpClient();

        public SpeciesController(UserManager userManager)
        {
            _userManager = userManager;
        }

        // GET: Species
        public ActionResult Index()
        {
            string module = "SMM";

            ViewData["app"] = SvelteHelper.GetApp(module);
            ViewData["start"] = SvelteHelper.GetStart(module);

            return View();
        }

        [JsonNetFilter]
        [HttpGet]
        public async Task<JsonResult> StartDownloadResultFile(long datasetId, long versionId, int stepId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (stepId < 0) throw new ArgumentException("stepId must be a positive value");

            ResolveUserAndRights(datasetId);
            var matchingProgressLocal = ProgressHelper.LoadMatchingProgress(datasetId, versionId);
            var stepLocal = matchingProgressLocal.GetStepById(stepId) ?? throw new InvalidOperationException($"Could not find step {stepId}");
            var apiIdentifier = stepLocal.ApiIdentifier;
            MatchingApiBase apiBase = matchingApiProvider.GetApi(apiIdentifier);

            try
            {
                Debug.WriteLine("Starting DownloadResultFile function with apiIdentifier: ", apiIdentifier);
                var downloadedFilepath = await apiBase.DownloadResultFile(datasetId, versionId, stepId, matchingProgressLocal);

                if (string.IsNullOrWhiteSpace(downloadedFilepath))
                {
                    throw new InvalidOperationException("Failed to download requested result file");
                }

                // update matching progress entry
                if (stepLocal != null)
                {
                    ProgressHelper.AddResultFile(datasetId, versionId, stepLocal.Id, Path.GetFileName(downloadedFilepath));
                }

                // return filepath for client to use (or filename)
                return Json(new { success = true, id = datasetId }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        [JsonNetFilter]
        [HttpGet]
        // Returns status information about a matching result file (exists, downloading, matching progress coherence)
        public async Task<JsonResult> GetMatchingFileStatus(long datasetId, long versionId, int stepId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (stepId < 0) throw new ArgumentException("stepId must be a positive value");

            ResolveUserAndRights(datasetId);

            // check for matching directory
            var directory = ProgressHelper.GetMatchingDir(datasetId, versionId) ?? throw new InvalidOperationException($"The data you requested does not exist for datasetId {datasetId}, versionId {versionId}");
            MatchingProgressModel matchingProgress = ProgressHelper.LoadMatchingProgress(datasetId, versionId);
            var step = matchingProgress?.GetStepById(stepId) ?? throw new InvalidOperationException($"The step you requested does not exist for datasetId {datasetId}, versionId {versionId}, stepId {stepId}");

            var jobStatus = await EnsureMatchingJobStatus(datasetId, versionId, step);

            if (jobStatus == MatchingJobStatus.Failed || jobStatus == MatchingJobStatus.Running)
            {
                return Json(new
                {
                    success = true,
                    data = new MatchingFileStatus
                    {
                        FileExists = false,
                        MarkerExists = false,
                        MarkerStale = false,
                        MarkerStart = null,
                        Step = step,
                        JobStatus = jobStatus.ToString()
                    }
                }, JsonRequestBehavior.AllowGet);
            }

            step.JobStatus = jobStatus.ToString();

            // result file
            var filename = ProgressHelper.GenMatchingFileName(true, datasetId, stepId);
            string filepath = Path.Combine(directory, filename);
            bool fileExists = System.IO.File.Exists(filepath);
            if (fileExists)
            {
                return Json(new
                {
                    success = true,
                    data = new MatchingFileStatus
                    {
                        FileExists = fileExists,
                        MarkerExists = false,
                        MarkerStale = false,
                        MarkerStart = null,
                        Step = step,
                        JobStatus = step.JobStatus
                    }
                }, JsonRequestBehavior.AllowGet);
            }

            // file does not exist, check for marker file to see if download is in progress
            try
            {
                // marker file indicates active download
                var markerPath = filepath + ".downloading";
                bool markerExists = System.IO.File.Exists(markerPath);

                // inspect marker for potential staleness
                bool markerStale = false;
                DateTime? markerStart = null;
                if (markerExists)
                {
                    try
                    {
                        var content = System.IO.File.ReadAllText(markerPath);
                        // look for a line starting with download_start=
                        foreach (var line in content.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            var trimmed = line.Trim();
                            if (trimmed.StartsWith("download_start=", StringComparison.OrdinalIgnoreCase))
                            {
                                var ts = trimmed.Substring("download_start=".Length);
                                if (DateTime.TryParse(ts, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime dt))
                                {
                                    markerStart = dt.ToUniversalTime();
                                }
                                break;
                            }
                        }

                        if (markerStart.HasValue)
                        {
                            markerStale = (DateTime.UtcNow - markerStart.Value) > TimeSpan.FromHours(24);
                        }
                    }
                    catch { /* ignore parsing errors */ }
                }

                return Json(new
                {
                    success = true,
                    data = new MatchingFileStatus
                    {
                        FileExists = fileExists,
                        MarkerExists = markerExists,
                        MarkerStale = markerStale,
                        MarkerStart = markerStart,
                        Step = step,
                        JobStatus = step.JobStatus
                    }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error while checking marker status: " + ex.Message);
                throw new Exception(ex.Message);
            }
        }

        [JsonNetFilter]
        [HttpGet]
        public JsonResult GetMyDatasetsJson()
        {
            var result = new List<SpeciesDatasetsInfo>();
            const string EntityName = "Dataset";
            const RightType RightTypeCondition = RightType.Write;

            var user = ResolveRouteUser(out string userError);

            string username = user.Name;

            using (var datasetManager = new DatasetManager())
            using (var entityManager = new EntityManager())
            using (var speciesMatchingResultManager = new SpeciesMatchingResultManager())
            {
                var entityPermissionManager = new EntityPermissionManager();

                // Find entity (defensive)
                var entity = entityManager.FindByName(EntityName) ?? throw new InvalidOperationException("EntityManager unable to find Dataset entity"); ;

                // collect dataset ids the current user has the requested right for
                List<long> datasetIds = entityPermissionManager.GetKeys(username, EntityName, typeof(Dataset), RightTypeCondition).Result ?? new List<long>();

                var smrmRepo = speciesMatchingResultManager.GetBulkUnitOfWork().GetReadOnlyRepository<SpeciesMatchingResult>();

                // For each dataset id retrieve all versions (and working copy if present) and include version id and version number
                foreach (var dsId in datasetIds)
                {
                    try
                    {
                        var versions = datasetManager.GetDatasetVersions(dsId) ?? new List<DatasetVersion>();

                        if (versions == null || versions.Count == 0) continue;

                        // choose a representative version for dataset-level info (prefer latest by timestamp)
                        var representative = versions.OrderByDescending(v => v.Timestamp).First();

                        bool isTabular = representative.Dataset.DataStructure?.Self is StructuredDataStructure;

                        // we only consider tabular datasets
                        if (!isTabular) continue;

                        bool metadataComplete = false;
                        if (representative.StateInfo != null)
                        {
                            metadataComplete = string.Equals(representative.StateInfo.State, DatasetStateInfo.Valid.ToString(), StringComparison.OrdinalIgnoreCase);
                        }

                        bool hasSpeciesMatches = smrmRepo.Query().Any(r => r.DatasetId == dsId);

                        // build versions info list
                        var orderedVersions = versions.OrderBy(v => v.Timestamp).ToList();

                        List<SpeciesDatasetsVersionInfo> versionsInfo;

                        if (!hasSpeciesMatches)
                        {   
                            // If there are no species matches for this dataset at all, only include the latest version info
                            var v = orderedVersions.Last();
                            bool hasHeaderMappings = ProgressHelper.HasHeaderMappings(dsId, v.Id);
                            versionsInfo = new List<SpeciesDatasetsVersionInfo>
                            {
                                new SpeciesDatasetsVersionInfo
                                {
                                    DatasetId = dsId,
                                    VersionId = v.Id,
                                    VersionNr = datasetManager.GetDatasetVersionNr(v),
                                    Timestamp = v.Timestamp,
                                    Status = v.Status.ToString(),
                                    VersionName = v.VersionName ?? string.Empty,
                                    HasMatchingProgress = false,
                                    HasHeaderMappings = hasHeaderMappings,
                                }
                            };
                        }
                        else
                        {
                            // Iterate from latest to oldest and apply header-mapping rules
                            var descVersions = orderedVersions.OrderByDescending(v => v.Timestamp).ToList();
                            var filtered = new List<SpeciesDatasetsVersionInfo>();

                            for (int i = 0; i < descVersions.Count; i++)
                            {
                                var v = descVersions[i];
                                bool isLatest = (i == 0);

                                bool hasHeaderMappings = ProgressHelper.HasHeaderMappings(dsId, v.Id);

                                if (!hasHeaderMappings)
                                {
                                    if (isLatest)
                                    {
                                        // keep latest but mark matching progress as false
                                        filtered.Add(new SpeciesDatasetsVersionInfo
                                        {
                                            DatasetId = dsId,
                                            VersionId = v.Id,
                                            VersionNr = datasetManager.GetDatasetVersionNr(v),
                                            Timestamp = v.Timestamp,
                                            Status = v.Status.ToString(),
                                            VersionName = v.VersionName ?? string.Empty,
                                            HasMatchingProgress = false,
                                            HasHeaderMappings = hasHeaderMappings
                                        });
                                    }
                                    else
                                    {
                                        // drop this older version without header mappings
                                        continue;
                                    }
                                }
                                else
                                {
                                    // keep version and mark that header mappings exist
                                    filtered.Add(new SpeciesDatasetsVersionInfo
                                    {
                                        DatasetId = dsId,
                                        VersionId = v.Id,
                                        VersionNr = datasetManager.GetDatasetVersionNr(v),
                                        Timestamp = v.Timestamp,
                                        Status = v.Status.ToString(),
                                        VersionName = v.VersionName ?? string.Empty,
                                        HasMatchingProgress = true,
                                        HasHeaderMappings = hasHeaderMappings,
                                    });
                                }
                            }

                            // filtered currently in descending order (latest first). Return ascending to keep previous ordering.
                            versionsInfo = filtered.OrderBy(v => ((DateTime)((dynamic)v).Timestamp)).ToList<SpeciesDatasetsVersionInfo>();
                        }

                        result.Add(new SpeciesDatasetsInfo
                        {
                            Id = representative.Dataset.Id,
                            Title = representative.Title ?? string.Empty,
                            Abstract = representative.Description ?? string.Empty,
                            IsTabular = isTabular,
                            MetadataComplete = metadataComplete,
                            HasMatchingProgress = hasSpeciesMatches,
                            DataStructureId = representative.Dataset.DataStructure?.Id,
                            Versions = versionsInfo
                        });
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("Error while retrieving versions for dataset " + dsId + ": " + ex.Message);
                        // ignore dataset on error and continue with others
                        continue;
                    }
                }
            }

            return Json(result, JsonRequestBehavior.AllowGet);
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult SubmitHeaderMappings(SubmitHeaderMappingsRequest request)
        {
            // basic model binding validation: ensure payload present and DatasetId provided (>0)
            if (request.Data == null)
            {
                throw new ArgumentException("Request body missing");
            }

            var data = request.Data;
            var datasetId = data.DatasetId;
            var versionId = request.VersionId;
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");

            if (!ModelState.IsValid)
            {
                throw new ArgumentException("Failed to validate input data");
            }

            ResolveUserAndRights(datasetId);

            if (ProgressHelper.HasHeaderMappings(datasetId, versionId))
            {
                throw new InvalidOperationException("Header Mappings already exist and cannot be directly overwritten");
            }

            ProgressHelper.CreateHeaderMappingsFile(data, datasetId, versionId);

            return Json(new { success = true, id = datasetId });
        }

        [JsonNetFilter]
        [HttpPost]
        // Calls Datastatistic API with the given dataset id and variable id, creates a SpeciesMatchingResult for each unique name and saves to database.
        public async Task<ActionResult> Tailor(long datasetId, long versionId)
        {
            /* 
             This method is supposed to be called after the user has set up the header mappings and wants to start the matching process. 
            It should then call the DataStatistic API with the given dataset id and variable id and create a SpeciesMatchingResult for each
            individual name. The API call needs to be authenticated with a JWT token, which we can generate here with a custom method. 
             */
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");

            var user = ResolveUserAndRights(datasetId);
            
            if (ProgressHelper.HasMatchingProgress(datasetId, versionId))
            {
                throw new InvalidOperationException("Matching progress file already exists for this dataset. Please complete or reset existing matching progress before starting a new tailoring process.");
            }

            var headerMappings = ProgressHelper.LoadHeaderMappings(datasetId, versionId);
            var targetMappings = headerMappings.GetMappingsOfInterest();
            long[] targetVariables = targetMappings.Select(mapping => mapping.VariableId).ToArray();

            // generate token for local api call
            string jwtToken = GenerateCustomJwtToken(out string tokenError) ?? throw new InvalidOperationException("Failed to generate local API token");

            var result = await TailorDataset(datasetId, targetVariables, jwtToken);

            if (!result.IsSuccess)
            {
                throw new InvalidOperationException("Failed to tailor dataset: " + result.Content);
            }

            ApiMultiColumnStatisticModel json_result = JsonConvert.DeserializeObject<ApiMultiColumnStatisticModel>(result.Content);

            // check if rows present in API result
            if (json_result == null || json_result.uniqueValues == null || json_result.uniqueValues.Rows.Count <= 0)
            {
                throw new InvalidOperationException("DataStatisticApi returned no meaningful result");
            }

            var mappedColumns = targetMappings
                .Where(mapping => json_result.uniqueValues.Columns.Contains("var" + mapping.VariableId))
                .ToDictionary(
                    mapping => mapping.HeaderMapping,
                    mapping => json_result.uniqueValues.Columns["var" + mapping.VariableId],
                    StringComparer.OrdinalIgnoreCase);

            DataColumn scientificNameColumn;
            if (!mappedColumns.TryGetValue("scientificName", out scientificNameColumn))
            {
                throw new InvalidOperationException("DataStatisticApi returned no column for the scientific name variable");
            }

            DataColumn authorshipColumn;
            mappedColumns.TryGetValue("authorship", out authorshipColumn);
            DataColumn rankColumn;
            mappedColumns.TryGetValue("rank", out rankColumn);
            DataColumn kingdomColumn;
            mappedColumns.TryGetValue("kingdom", out kingdomColumn);
            DataColumn phylumColumn;
            mappedColumns.TryGetValue("phylum", out phylumColumn);
            DataColumn classColumn;
            mappedColumns.TryGetValue("class", out classColumn);
            DataColumn orderColumn;
            mappedColumns.TryGetValue("order", out orderColumn);
            DataColumn familyColumn;
            mappedColumns.TryGetValue("family", out familyColumn);
            DataColumn genusColumn;
            mappedColumns.TryGetValue("genus", out genusColumn);

            Func<DataRow, DataColumn, string> getValue = (row, column) =>
                column == null || row[column] == DBNull.Value ? null : Convert.ToString(row[column]);

            using (var speciesMatchingResultManager = new SpeciesMatchingResultManager())
            using (var uow = speciesMatchingResultManager.GetBulkUnitOfWork())
            {
                try
                {
                    var repo = uow.GetRepository<SpeciesMatchingResult>();
                    var placeHolderTimeStamp = DateTime.Now;

                    // load existing species matching results for this dataset (if any)
                    var existingMatchesQuery = repo.Query().Where(r => r.DatasetId == datasetId);
                    bool hasMatchesForThisVersion = existingMatchesQuery.Any(r => r.DatasetVersionId == versionId);

                    // If there are already matches for the same dataset version, do not allow re-tailoring the same version
                    if (hasMatchesForThisVersion)
                    {
                        throw new InvalidOperationException("Species matching results already exist for this dataset version. Please complete or reset existing matching progress before starting a new tailoring process.");
                    }

                    // Build a set of already processed original names for the dataset (across all versions)
                    var existingOriginalNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var em in existingMatchesQuery.Select(r => r.OriginalName))
                    {
                        if (!string.IsNullOrWhiteSpace(em)) existingOriginalNames.Add(em);
                    }

                    int rowCount = 0;

                    // create one row in SpeciesMatchingResult per unique row from DataStatistic Api
                    foreach (DataRow row in json_result.uniqueValues.Rows)
                    {
                        string varValue = getValue(row, scientificNameColumn);

                        // skip names that were already processed for this dataset (from previous tailoring runs)
                        if (existingOriginalNames.Contains(varValue)) continue;

                        // create row for newly encountered original name
                        var matchingResult = new SpeciesMatchingResult
                        {
                            OriginalName = varValue,
                            EditedName = "",
                            MatchedName = "",
                            Status = "",
                            MatchType = "",
                            TimestampMatch = placeHolderTimeStamp,
                            MatchSource = "",
                            MatchSourceVersion = "",
                            ConfirmedByUser = false,
                            DatasetId = datasetId,
                            DatasetVersionId = versionId,
                            OriginalAuthorship = getValue(row, authorshipColumn),
                            OriginalRank = getValue(row, rankColumn),
                            OriginalKingdom = getValue(row, kingdomColumn),
                            OriginalPhylum = getValue(row, phylumColumn),
                            OriginalClass = getValue(row, classColumn),
                            OriginalOrder = getValue(row, orderColumn),
                            OriginalFamily = getValue(row, familyColumn),
                            OriginalGenus = getValue(row, genusColumn)
                        };

                        repo.Put(matchingResult);
                        rowCount++;
                        existingOriginalNames.Add(varValue);
                    }

                    ProgressHelper.CreateMatchingProgressFile(datasetId, versionId, rowCount);

                    // batch commit
                    uow.Commit();
                }
                catch (Exception ex)
                {
                    // ignore on failure to avoid partial commits and inconsistent state; the user can then try again after fixing the underlying issue
                    uow.Ignore();
                    throw new Exception("An unexpected Error occured while processing the Datastatistics Api result: " + ex.Message);
                }
            }

            return Json(new { success = true, id = datasetId, message = json_result });
        }

        [JsonNetFilter]
        [HttpGet]
        // Get ALL SpeciesMatchingResults for a given dataset.
        // Used to display the overall state of the matching results in the frontend, and to allow users to filter and edit.
        public JsonResult ViewTailored(long datasetId, long versionId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");

            ResolveUserAndRights(datasetId);

            var result = MatchingResultHelper.GetAll(datasetId, versionId);

            if (result == null)
            {
                throw new InvalidOperationException("No matching results found for this dataset");
            }

            return Json(new
            {
                succes = true,
                id = datasetId,
                message = result
            }, JsonRequestBehavior.AllowGet
            );
        }

        [JsonNetFilter]
        [HttpGet]
        // Same as ViewTailored but only for unconfirmed entries (used to load data for name based matching page)
        public JsonResult ViewUnmatched(long datasetId, long versionId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");

            ResolveUserAndRights(datasetId);

            var result = MatchingResultHelper.GetAllUnmatched(datasetId, versionId);

            if (result == null)
            {
                throw new InvalidOperationException("No matching results found for this dataset");
            }

            return Json(new
            {
                succes = true,
                id = datasetId,
                message = result
            }, JsonRequestBehavior.AllowGet
            );
        }

        [JsonNetFilter]
        [HttpGet]
        public JsonResult ViewProgress(long datasetId, long versionId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");

            ResolveUserAndRights(datasetId);

            // header mappings
            bool hasHeaderMappings = ProgressHelper.HasHeaderMappings(datasetId, versionId);
            HeaderMappingsModel headerMappings = null;
            if (hasHeaderMappings)
            {
                headerMappings = ProgressHelper.LoadHeaderMappings(datasetId, versionId);
            }

            // matching progress
            bool hasMatchingProgress = ProgressHelper.HasMatchingProgress(datasetId, versionId);
            MatchingProgressModel matchingProgress = null;
            if (hasMatchingProgress)
            {
                matchingProgress = ProgressHelper.LoadMatchingProgress(datasetId, versionId);
            }

            ExternalApiMetadata externalApiMetadata = ModuleManager.GetModuleSettings("Smm").GetValueByKey<ExternalApiMetadata>("externalApiMetadata");

            // tailored check: any SpeciesMatchingResult entries for this dataset and version?
            bool isTailored = false;
            using (var smrm = new SpeciesMatchingResultManager())
            {
                var repo = smrm.GetBulkUnitOfWork().GetReadOnlyRepository<SpeciesMatchingResult>();
                isTailored = repo.Query().Any(r => r.DatasetId == datasetId && r.DatasetVersionId == versionId);
            }

            return Json(new
            {
                success = true,
                hasHeaderMappings,
                headerMappings,
                isTailored,
                hasMatchingProgress,
                matchingProgress,
                externalApiMetadata
            }, JsonRequestBehavior.AllowGet);
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult GenNewMatchInputFile(long datasetId, long versionId, string apiIdentifier)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (apiIdentifier == "" || apiIdentifier == null) throw new ArgumentException("apiIdentifier is invalid");

            ResolveUserAndRights(datasetId);

            var matchingProgress = ProgressHelper.LoadMatchingProgress(datasetId, versionId);
            var latestStep = matchingProgress.GetLatestStep();
            if (latestStep != null)
            {
                if (latestStep.FinishedReview == false)
                {
                    throw new InvalidOperationException("Please review the latest step first before you continue with matching");
                }
            }

            var newStepId = matchingProgress.GetNewId();
            var datastructureId = GetDatastructureIdFromDatasetId(datasetId);
            if (datastructureId == null)
            {
                throw new InvalidOperationException("Dataset or datastructure not found");
            }

            MatchingApiBase apiBase = matchingApiProvider.GetApi(apiIdentifier);
            try
            {
                var (FilePath, RowCount) = apiBase.GenerateInputFile(datasetId, datastructureId.Value, versionId, newStepId);
                string filepath = FilePath;
                int rows = RowCount;
                if (filepath == null)
                {
                    throw new InvalidOperationException("Could not generate MatchingInput file");
                }

                // this is double generated, but simpler
                var filename = ProgressHelper.GenMatchingFileName(false, datasetId, newStepId);

                // Append step using safe mutation API to avoid accidental overwrite of existing data
                ProgressHelper.AddStep(datasetId, versionId, newStepId, rows, filename, apiIdentifier);
            } catch (Exception ex)
            {
                throw new Exception("Unexpected error while generating matching input file: " + ex.Message);
            }

            return Json(new { success = true, data = new { id = datasetId, stepId = newStepId }, message = "Matching input file generated." });
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult DeleteStep(long datasetId, long versionId, int stepId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (stepId < 0) throw new ArgumentException("stepId must be a positive value");

            ResolveUserAndRights(datasetId);

            ProgressHelper.RemoveLastStep(datasetId, versionId, stepId);

            try
            {
                // delete input file if present
                string directory = ProgressHelper.GetMatchingDir(datasetId, versionId);
                string inputFileName = ProgressHelper.GenMatchingFileName(false, datasetId, stepId);
                string inputFilePath = Path.Combine(directory, inputFileName);

                if (System.IO.File.Exists(inputFilePath))
                {
                    System.IO.File.Delete(inputFilePath);
                }
            }
            catch
            {
                // if for some reason, the input file can not be removed, ignore it
            }

            return Json(new { success = true, id = datasetId });
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult MarkStepFinished(long datasetId, long versionId, int stepId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (stepId < 0) throw new ArgumentException("stepId must be a positive value");

            ResolveUserAndRights(datasetId);
            ProgressHelper.MarkStepFinished(datasetId, versionId, stepId);

            return Json(new { success = true, id = datasetId });
        }

        [JsonNetFilter]
        [HttpPost]
        public async Task<JsonResult> MatchName(string apiIdentifier, SpeciesMatchingResult inputRow, INameApiOptions apiOptions)
        {
            if (string.IsNullOrWhiteSpace(apiIdentifier)) throw new ArgumentException("apiIdentifier is invalid");
            if (inputRow == null) throw new ArgumentException("inputRow is null");
            
            NameMatchingApiBase apiBase = nameMatchingApiProvider.GetApi(apiIdentifier);
            JsonResult response = await apiBase.RequestMatchesAsync(inputRow, apiOptions);

            return Json(new { success = true, data = response });
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult AcceptNameMatch(long datasetId, long versionId, AcceptNameSpeciesMatchingResult acceptedRow)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (acceptedRow == null) throw new ArgumentException("acceptedRow is null");
            ResolveUserAndRights(datasetId);

            var targetId = acceptedRow.Postgres_id;
            if (targetId < 0) throw new ArgumentException("targetId must be a positive value");

            // TODO: TEST THIS

            using (var smrm = new SpeciesMatchingResultManager())
            using (var uow = smrm.GetUnitOfWork())
            {
                try
                {
                    var repo = uow.GetRepository<SpeciesMatchingResult>();

                    var targetRow = repo.Query().FirstOrDefault(r => r.Id == targetId && r.DatasetId == datasetId && r.DatasetVersionId == versionId && !r.ConfirmedByUser) ?? throw new InvalidOperationException($"The selected ID: {targetId} does not exist or is already confirmed");

                    targetRow.EditedName = acceptedRow.EditedName;
                    targetRow.MatchedName = acceptedRow.MatchedName;
                    targetRow.Status = acceptedRow.Status;
                    targetRow.MatchType = acceptedRow.MatchType;
                    targetRow.MatchRank = acceptedRow.MatchRank;
                    targetRow.MatchId = acceptedRow.MatchId;
                    targetRow.MatchAuthorship = acceptedRow.MatchAuthorship;
                    targetRow.AcceptedScientificName = acceptedRow.AcceptedScientificName;
                    targetRow.AcceptedId = acceptedRow.AcceptedId;
                    targetRow.AcceptedAuthorship = acceptedRow.AcceptedAuthorship;
                    targetRow.TaxonKingdom = acceptedRow.TaxonKingdom;
                    targetRow.TaxonPhylum = acceptedRow.TaxonPhylum;
                    targetRow.TaxonClass = acceptedRow.TaxonClass;
                    targetRow.TaxonOrder = acceptedRow.TaxonOrder;
                    targetRow.TaxonFamily = acceptedRow.TaxonFamily;
                    targetRow.TaxonGenus = acceptedRow.TaxonGenus;
                    targetRow.TimestampMatch = acceptedRow.TimestampMatch;
                    targetRow.MatchSource = acceptedRow.MatchSource;
                    targetRow.MatchSourceVersion = acceptedRow.MatchSourceVersion;
                    // Confirm match
                    targetRow.ConfirmedByUser = true;
                    // Name based = -1
                    targetRow.StepId = -1;

                    uow.Commit();

                    return Json(new { success = true, id = datasetId });
                }
                catch
                {
                    uow.Ignore();
                    throw;
                }
            }
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult MatchNameInternal(SpeciesMatchingResult inputRow)
        {
            if (inputRow == null) throw new ArgumentException("inputRow is null");

            string name = inputRow.OriginalName;
            if (inputRow.EditedName != "") name = inputRow.EditedName;

            using (var smrm = new SpeciesMatchingResultManager())
            {
                var repo = smrm.GetBulkUnitOfWork().GetReadOnlyRepository<SpeciesMatchingResult>();

                var dbResults = repo.Query()
                    .Where(r => r.ConfirmedByUser == true && (r.OriginalName == name || r.EditedName == name))
                    .Take(10)
                    .ToList();

                return Json(new { success = true, data = dbResults });
            }
        }

        [JsonNetFilter]
        [HttpPost]
        public async Task<JsonResult> MatchFileByStepId(long datasetId, long versionId, int stepId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (stepId < 0) throw new ArgumentException("stepId must be a positive value");

            ResolveUserAndRights(datasetId);

            string directory = ProgressHelper.GetMatchingDir(datasetId, versionId) ?? throw new InvalidOperationException($"The data you requested does not exist for datasetId {datasetId}, versionId {versionId}");
            var matchingProgress = ProgressHelper.LoadMatchingProgress(datasetId, versionId);

            StepEntry step = matchingProgress.GetStepById(stepId) ?? throw new InvalidOperationException($"Step {stepId} not found.");

            if (!step.IsReadyToMatch())
            {
                throw new InvalidOperationException("Step is not ready to match. Either no input file available or step is already completed.");
            }

            string nextFileName = step.InputFileName;
            string apiIdentifier = step.ApiIdentifier;
            string filepath = Path.Combine(directory, nextFileName);

            try
            {
                // Read raw request body and try to parse options as JSON object
                JObject options = null;
                try
                {
                    Request.InputStream.Position = 0;
                    using (var sr = new StreamReader(Request.InputStream, Encoding.UTF8))
                    {
                        var body = sr.ReadToEnd();
                        if (!string.IsNullOrWhiteSpace(body))
                        {
                            try
                            {
                                options = JObject.Parse(body);
                            }
                            catch (JsonException)
                            {
                                // try to extract nested property named "options"
                                try
                                {
                                    var parsed = JObject.Parse(body);
                                    if (parsed["options"] != null && parsed["options"].Type == JTokenType.Object)
                                    {
                                        options = (JObject)parsed["options"];
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                }
                catch { /* ignore read errors and keep options null */ }

                IApiOptions apiOptions = matchingApiProvider.ResolveOptions(apiIdentifier, options);

                Debug.WriteLine(apiOptions);

                MatchingApiBase apiBase = matchingApiProvider.GetApi(apiIdentifier);
                MatchingApiResponse response = await apiBase.MatchAsync(datasetId, versionId, filepath, matchingProgress, apiOptions);
                response.StepId = step.Id;

                return Json(new { success = response.Success, data = response });
            }
            catch (Exception ex)
            {
                throw new Exception("Unexpected error while generating matching input file: " + ex.Message);
            }
        }

        [JsonNetFilter]
        [HttpGet]
        public JsonResult ViewMatchingResult(long datasetId, long versionId, int stepId)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (stepId < 0) throw new ArgumentException("stepId must be a positive value");

            ResolveUserAndRights(datasetId);

            var matchingProgress = ProgressHelper.LoadMatchingProgress(datasetId, versionId);
            var step = matchingProgress.GetStepById(stepId) ?? throw new InvalidOperationException($"No valid matching job found in the matching progress data for the given stepId {stepId}");
            if (step.ResultFileName == "") throw new InvalidOperationException("The selected step has no result file");

            var filepath = ProgressHelper.GetMatchingResultFilepath(datasetId, versionId, stepId) ?? throw new InvalidOperationException("No result file found");

            var apiIdentifier = matchingProgress.GetApiIdentifierById(stepId);
            MatchingApiBase apiBase = matchingApiProvider.GetApi(apiIdentifier);

            try
            {
                var matchingResults = apiBase.ReadResultFile(filepath);
                var acceptableMatchTypes = apiBase.GetAcceptableMatchTypes();

                // If matching results were read, build a set of IDs from the file and then
                // query the SpeciesMatchingResult table for the subset of rows that belong
                // to this dataset/version and whose IDs are present in the matching result file.
                List<SpeciesMatchingResult> dbResults = null;

                if (matchingResults != null && matchingResults.Count > 0)
                {
                    try
                    {
                        // collect ids from matching result rows
                        var idsFromFile = new HashSet<long>();
                        foreach (var m in matchingResults)
                        {
                            if (string.IsNullOrWhiteSpace(m.Original_ID)) continue;
                            if (long.TryParse(m.Original_ID, out long mid)) idsFromFile.Add(mid);
                        }

                        Debug.WriteLine("Creating HashSet<long> from file MatchingResultRows:");
                        Debug.WriteLine(idsFromFile.Count);

                        using (var smrm = new SpeciesMatchingResultManager())
                        {
                            var repo = smrm.GetBulkUnitOfWork().GetReadOnlyRepository<SpeciesMatchingResult>();

                            // query only the subset matching dataset/version and the ids from file
                            dbResults = repo.Query()
                                .Where(r => r.DatasetId == datasetId && r.DatasetVersionId == versionId && idsFromFile.Contains(r.Id))
                                .ToList();
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("Error while querying SpeciesMatchingResult subset: " + ex.Message);
                        dbResults = null; // fall back to null on error
                    }
                }

                return Json(new { success = true, matchingResults, acceptableMatchTypes, speciesMatchingResults = dbResults }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                throw new Exception("Unexpected error while generating matching input file: " + ex.Message);
            }
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult AcceptMatches(AcceptMatchesRequestModel request)
        {
            if (request == null) throw new ArgumentException("Request body missing");
            if (!ModelState.IsValid) throw new ArgumentException("Failed to validate input data");
            
            var datasetId = request.DatasetId;
            var versionId = request.VersionId;
            var stepId = request.StepId;
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");
            if (stepId < 0) throw new ArgumentException("stepId must be a positive value");

            ResolveUserAndRights(datasetId);

            var matchingProgress = ProgressHelper.LoadMatchingProgress(datasetId, versionId);
            var step = matchingProgress.GetStepById(stepId) ?? throw new InvalidOperationException($"No valid matching job found in the matching progress data for the given stepId {stepId}");
            if (step.ResultFileName == "") throw new InvalidOperationException("The selected step has no result file");
            if (step.FinishedReview == true) throw new InvalidOperationException("Can not accept matches from a step where use review is finished");

            // TODO DECIDE (either 1. or 2.)
            // 1. Once a step has FinishedReview set to true, no further results can be accepted (this is the case right now) OR
            // 2. Implement logic to handle accepting matches from steps in the past (this includes e.g. overwriting already matched results
            //    and enabling the user to understand when this happens which is not trivial)

            try
            {
                var apiIdentifier = step.ApiIdentifier;
                MatchingApiBase apiBase = matchingApiProvider.GetApi(apiIdentifier);

                // Convert incoming List<string> MatchIds into a HashSet<long> for fast lookups
                var matchIdsSet = ConversionHelper.ConvertStringListToLongHashSet(request.MatchIds);

                apiBase.AcceptMatches(datasetId, versionId, step, matchIdsSet);
            } catch (Exception ex)
            {
                throw new Exception("Unexpected error while generating matching input file: " + ex.Message);
            }

            // matchIdsSet is now available for efficient contains checks further down the method
            return Json(new { success = true, id = request.DatasetId });
        }

        [JsonNetFilter]
        [HttpPost]
        public JsonResult ApplyTailorEdits(long datasetId, long versionId, TailorEdit[] edits)
        {
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");

            if (edits == null) throw new ArgumentException("Edits are missing");
            if (!ModelState.IsValid) throw new ArgumentException("Failed to validate input data");

            ResolveUserAndRights(datasetId);

            // Debug.WriteLine("Received request to apply tailor edits for dataset " + datasetId + " version " + versionId);

            try
            {
                var result = MatchingResultHelper.ApplyTailorEdits(datasetId, versionId, edits.ToList());
                if (result == false)
                {
                    throw new InvalidOperationException("Failed to apply edits");
                }

                // Debug.WriteLine("Successfully applied tailor edits for dataset " + datasetId + " version " + versionId);

                return Json(new { success = true, id = datasetId });
            }
            catch (Exception ex)
            {
                throw new Exception("Unexpected error while generating matching input file: " + ex.Message);
            }
        }

        public async Task<(bool IsSuccess, string Content)> TailorDataset(long datasetId, long[] variableIds, string jwtToken)
        {
            //string url = new Uri(
            //    new Uri(Request.Url.GetLeftPart(UriPartial.Authority)),
            //    Url.Content("~/api/DataStatistic/" + datasetId + "/" + variableId)).ToString();

            // new url
            string url = new Uri(
                new Uri(Request.Url.GetLeftPart(UriPartial.Authority)),
                Url.Content("~/api/DataStatistic/" + datasetId + "/unique")).ToString();

            var requestBody = JsonConvert.SerializeObject(new
            {
                VariableIds = variableIds
            });

            using (var request = new HttpRequestMessage(HttpMethod.Post, url))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);
                request.Content = new StringContent(requestBody, Encoding.UTF8, "application/json");

                using (HttpResponseMessage response = await _httpClient.SendAsync(request))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string apiResponseContent = await response.Content.ReadAsStringAsync();

                        // since response codes are ambiguous, we need to check with this workaround
                        if (apiResponseContent.TrimStart().StartsWith("{"))
                        {
                            // SUCCESS
                            return (true, apiResponseContent);
                        }
                        else
                        {
                            // API SOFT FAILURE
                            return (false, apiResponseContent);
                        }

                    }
                    else
                    {
                        // API HARD FAILURE
                        Debug.WriteLine("Error: " + response.StatusCode.ToString());
                        return (false, "Response status code was not ok." + response.StatusCode.ToString());
                    }
                }
            }
        }

        public async Task<MatchingJobStatus> EnsureMatchingJobStatus(long datasetId, long versionId, StepEntry step)
        {
            if (step == null) throw new ArgumentException("Step is null");
            if (datasetId <= 0) throw new ArgumentException("datasetId must be greater than 0");
            if (versionId <= 0) throw new ArgumentException("versionId must be greater than 0");

            if (step.JobStatus == "Finished")
            {
                return MatchingJobStatus.Finished;
            }
            else if (step.JobStatus == "Failed")
            {
                return MatchingJobStatus.Failed;
            }

            // else: step.JobStatus is unknown, so we need to check with the API
            var apiIdentifier = step.ApiIdentifier;
            MatchingApiBase apiBase = matchingApiProvider.GetApi(apiIdentifier);
            var status = await apiBase.GetMatchingJobStatus(step);

            ProgressHelper.UpdateStepJobStatus(datasetId, versionId, step.Id, status);

            return status;
        }

        // Returns the datastructure id for the given dataset id, or null if not found or on error
        private static long? GetDatastructureIdFromDatasetId(long datasetId)
        {
            try
            {
                using (var datasetManager = new DatasetManager())
                {
                    var datastructureId = datasetManager.DatasetRepo.Query()
                                 .Where(d => d.Id == datasetId)
                                 .Select(d => d.DataStructure != null ? (long?)d.DataStructure.Id : null)
                                 .FirstOrDefault();

                    return datastructureId;


                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error getting datastructure id: " + ex);
                return null;
            }
        }

        // Returns a custom JWT token for authenticating internal API calls
        private string GenerateCustomJwtToken(out string errorResult)
        {
            errorResult = null;
            var user = ResolveRouteUser(out string userError);
            if (user == null)
            {
                errorResult = userError;
                return null;
            }

            try
            {
                var jwtConfiguration = GeneralSettings.JwtConfiguration;

                var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtConfiguration.IssuerSigningKey));
                var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);


                //Create a List of Claims, Keep claims name short
                var permClaims = new List<Claim>
                {
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.UserName)
                };

                //Create Security Token object by giving required parameters
                var token = new JwtSecurityToken(jwtConfiguration.ValidIssuer,
                    jwtConfiguration.ValidAudience,
                    permClaims,
                    notBefore: DateTime.Now,
                    expires: jwtConfiguration.ValidLifetime > 0 ? DateTime.Now.AddHours(jwtConfiguration.ValidLifetime) : DateTime.MaxValue,
                    signingCredentials: credentials);

                var jwtToken = new JwtSecurityTokenHandler().WriteToken(token);
                return jwtToken;
            
            }
            catch
            {
                errorResult = "Found User but failed to generate token";
                return null;
            }
        }

        // Resolves user from route and checks write rights for the given datasetId. Returns the user if successful, otherwise null
        private User ResolveUserAndRights(long datasetId)
        {
            var user = ResolveRouteUser(out string userError) ?? throw new UnauthorizedAccessException(userError);

            if (!EnsureUserHasWriteRights(user.UserName, datasetId, out string rightsError))
            {
                throw new UnauthorizedAccessException(rightsError);
            }

            return user;
        }

        // Resolves and returns user from the current HttpContext, or null if not possible
        private User ResolveRouteUser(out string errorResult)
        {
            errorResult = null;
            // try token-based resolution first
            var user = BExISAuthorizeHelper.GetUserFromAuthorizationAsync(HttpContext).Result;
            if (user == null)
            {
                errorResult = "User not found";
            }

            return user;
        }

        // Returns TRUE IF the given username has Write rights on the specified datasetId, ELSE FALSE
        private static bool EnsureUserHasWriteRights(string username, long datasetId, out string errorResult)
        {
            errorResult = null;

            if (string.IsNullOrWhiteSpace(username))
            {
                errorResult = "Username is missing";
                return false;
            }

            var entityPermissionManager = new EntityPermissionManager();
            try
            {
                bool hasRights = entityPermissionManager.HasEffectiveRightsAsync(username, typeof(Dataset), datasetId, RightType.Read).Result;
                if (!hasRights)
                {
                    errorResult = "User has no rights to read the given dataset.";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Error while checking permissions: " + ex.ToString());
                errorResult = "Error while checking permissions.";
                return false;
            }
        }

    }
}