using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BExIS.Modules.Smm.UI.Helpers.MatchingAPIs
{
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
