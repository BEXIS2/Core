using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.ComponentModel.DataAnnotations;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    // IApiOptions is an interface used to describe options for each api
    // On a (file-based) api related request, we get the selected api and IApiOptions
    // MatchingApiProvider.ResolveOptions resolves to the specific type of the inheritor (for example ClbOptions)
    // If resolving fails, the apiOptions are treated as null
    // For each matching step, apiOptions are stored in the matching_progress.json file
    public interface IApiOptions { }

    public class ClbOptions : IApiOptions
    {
        [JsonProperty("sourceKey")]
        [Required]
        public string SourceKey { get; set; }
    }

    // TODO: - remove (just an example)
    public class GbifOptions : IApiOptions
    {
        [JsonProperty("parameter1")]
        public string Parameter1 { get; set; }

        [JsonProperty("parameter2")]
        public string Parameter2 { get; set; }
    }

    public class GenericOptions : IApiOptions
    {
        public JObject Raw { get; set; }
    }
}
