using BExIS.Dlm.Entities.SpeciesMatching;
using BExIS.Modules.Smm.UI.Models;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Web.Mvc;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    public class NameCLBApi : NameMatchingApiBase
    {
        public NameCLBApi(HttpClient http) : base(http) { }

        public override string Identifier => "name_clb";

        public override string BaseUrl => "https://api.checklistbank.org/dataset/";

        public static string DefaultSourceKey => "316441";

        public static string BaseUrlSuffix => "/match/nameusage";

        public override async Task<JsonResult> RequestMatchesAsync(SpeciesMatchingResult matchingRow, INameApiOptions apiOptions)
        {
            string url = GenMatchingUrl(matchingRow, apiOptions);

            using (HttpResponseMessage response = await _http.GetAsync(url))
            {
                response.EnsureSuccessStatusCode();

                string content = await response.Content.ReadAsStringAsync();
                return new JsonResult
                {
                    Data = JsonConvert.DeserializeObject(content),
                    JsonRequestBehavior = JsonRequestBehavior.DenyGet
                };
            }
        }

        public override bool AcceptMatch(SpeciesMatchingResult inputRow, MatchingResultRow resultRow)
        {
            throw new NotImplementedException();
        }

        public override string GenMatchingUrl(SpeciesMatchingResult inputRow, INameApiOptions apiOptions)
        {
            string inputName = inputRow.OriginalName;
            if (inputRow.EditedName != null && inputRow.EditedName != "")
            {
                inputName = inputRow.EditedName;
            }

            string encodedName = Uri.EscapeDataString(inputName);

            if (apiOptions is NameClbOptions clb)
            {
                return $"{BaseUrl}{clb.SourceKey}{BaseUrlSuffix}?q={encodedName}&verbose=true";
            }
            else
            {
                return $"{BaseUrl}{DefaultSourceKey}{BaseUrlSuffix}?q={encodedName}&verbose=true";
            }
        }

        public override Type OptionsType => typeof(NameClbOptions);
    }
}