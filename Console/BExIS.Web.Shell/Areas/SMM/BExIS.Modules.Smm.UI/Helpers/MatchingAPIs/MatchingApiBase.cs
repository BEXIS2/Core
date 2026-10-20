using BExIS.Modules.Smm.UI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    // Abstract base class for matching APIs (file based matching), defining the common interface and properties
    // NOTE: each new implemented (file based) API should inherit from this
    // NOTE: CLBApi.cs is the standard implementation (read it for further insight)
    public abstract class MatchingApiBase
    {
        protected readonly HttpClient _http;

        protected MatchingApiBase(HttpClient http)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
        }

        // unique identifier for api (LOWERCASE)
        // NOTE IMPORTANT: afer api implemented into production DO NOT CHANGE
        public abstract string Identifier { get; }

        // base url of the api the file is matched against
        public abstract string BaseUrl { get; }

        // matchtypes a user can accept
        public abstract HashSet<string> AcceptableMatchTypes { get; }

        // POST request to file based matching api
        // 1. Evaluate apiOptions and Generate matching url
        // 2. Load credentials (if needed)
        // 3. Read Match Input file
        // 4. Send post request to matching api
        // 5. Evaluate matching api response
        // 6. Update step accordingly with ProgressHelper.UpdateStep method
        public abstract Task<MatchingApiResponse> MatchAsync(long datasetId, long versionId, string filepath, MatchingProgressModel matchingProgress, IApiOptions apiOptions);

        // Generates the input file for matching
        // NOTE: different APIs need different file structure and input format
        // 1. Query for unconfirmed SpeciesMatchingResults
        // 2. Generate result file content
        // 3. Write result file content with outputManager.GenerateAsciiFile
        public abstract (string FilePath, int RowCount) GenerateInputFile(long datasetId, long dataStructureId, long versionId, int stepId);

        // Downloads matching result from external API
        // NOTE: if matching is direct/synchronous (not asynchronous), do this step in MatchAsync, else:
        // 1. Generate the download url
        // 2. Request the file and follow the marker logic in CLBApi.cs
        // 3. Write result file
        public abstract Task<string> DownloadResultFile(long datasetId, long versionId, int stepId, MatchingProgressModel matchingProgress);

        // Reads the result file and return a list of matching results
        // NOTE: different APIs have different result file structure and output format
        // 1. Read the file with StreamReader and Encoding UTF-8
        // 2. Parse into List of MatchingResultRow
        public abstract List<MatchingResultRow> ReadResultFile(string filepath);

        // Iterates result file and accepts results (sets confirmedByUser to true and write other data into SpeciesMatchingResult)
        // 1. Read and parse result file with StreamReader
        // 2. Validate and assign each field
        // 3. Update SpeciesMatchingResults in database
        public abstract bool AcceptMatches(long datasetId, long versionId, StepEntry step, HashSet<long> acceptedIds);

        // Returns the complete url based on BaseUrl and apiOptions
        public abstract string GenMatchingUrl(IApiOptions apiOptions);

        // Request the job status from the api
        // NOTE: if not feasible or matching is synchronous, write custom solution or just return MatchingJobStatus.Finished
        public abstract Task<MatchingJobStatus> GetMatchingJobStatus(StepEntry step);

        public HashSet<string> GetAcceptableMatchTypes()
        {
            return AcceptableMatchTypes;
        }

        // options type for the API, used for deserialization of options from JSON
        public virtual Type OptionsType => null;
    }
}