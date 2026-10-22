using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.ComponentModel.DataAnnotations;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
    // INameApiOptions is an interface used to describe options for each api
    // On a (name-based) api related request, we get the selected api and INameApiOptions
    // NameMatchingApiProvider.ResolveOptions resolves to the specific type of the inheritor (for example NameClbOptions)
    // If resolving fails, the apiOptions are treated as null
    // INameApiOptions will NOT be stored!
    public interface INameApiOptions { }

    public class NameClbOptions : INameApiOptions
    {
        [JsonProperty("sourceKey")]
        [Required]
        public string SourceKey { get; set; }
    }

    // TODO: - remove (just an example)
    public class NameGbifOptions : INameApiOptions
    {
        [JsonProperty("parameter1")]
        public string Parameter1 { get; set; }

        [JsonProperty("parameter2")]
        public string Parameter2 { get; set; }
    }

    public class NameGenericOptions : INameApiOptions
    {
        public JObject Raw { get; set; }
    }
}
