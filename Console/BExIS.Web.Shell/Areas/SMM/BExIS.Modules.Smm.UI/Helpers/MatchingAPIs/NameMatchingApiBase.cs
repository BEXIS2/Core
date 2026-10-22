using BExIS.Dlm.Entities.SpeciesMatching;
using BExIS.Modules.Smm.UI.Models;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    public abstract class NameMatchingApiBase
    {
        protected readonly HttpClient _http;

        protected NameMatchingApiBase(HttpClient http)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
        }

        // unique identifier for api (LOWERCASE)
        // NOTE IMPORTANT: afer api implemented into production DO NOT CHANGE
        public abstract string Identifier { get; }

        // base url of the api the file is matched against
        public abstract string BaseUrl { get; }

        // 1. Generate Url for matching api
        // 2. send request and check response
        // 3. return response content as parsed JsonResult
        public abstract Task<JsonResult> RequestMatchesAsync(SpeciesMatchingResult matchingRow, INameApiOptions apiOptions);

        public abstract bool AcceptMatch(SpeciesMatchingResult inputRow, MatchingResultRow resultRow);

        // 1. generate and return complete matching url against api endpoint
        public abstract string GenMatchingUrl(SpeciesMatchingResult inputRow, INameApiOptions apiOptions);

        // options type for the API, used for deserialization of options from JSON
        public virtual Type OptionsType => null;
    }
}