using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace BExIS.Utils.Config.Configurations
{
    public class CurationLabel
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("color")]
        public string Color { get; set; }

        public CurationLabel(string name, string color)
        {
            this.Name = name;
            this.Color = color;
        }
    }

    public class CurationTemplate
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("content")]
        public string Content { get; set; }

        public CurationTemplate() { }

        public CurationTemplate(string name, string content)
        {
            this.Name = name;
            this.Content = content;
        }
    }

    public class CurationConfiguration
    {
        [JsonProperty("curationLabels")]
        public List<CurationLabel> CurationLabels { get; set; }

        [JsonProperty("greetingTemplates")]
        public List<CurationTemplate> GreetingTemplates { get; set; }

        [JsonProperty("taskListTemplates")]
        public List<CurationTemplate> TaskListTemplates { get; set; }
    }
}
