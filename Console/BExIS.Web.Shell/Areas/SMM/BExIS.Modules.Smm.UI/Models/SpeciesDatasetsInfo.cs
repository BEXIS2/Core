using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace BExIS.Modules.Smm.UI.Models
{
    public class SpeciesDatasetsVersionInfo
    {
        public long DatasetId { get; set; }
        public long VersionId { get; set; }
        public int VersionNr { get; set; }
        public string VersionName { get; set; }
        public string Status { get; set; }
        public DateTime? Timestamp { get; set; }
        public bool HasMatchingProgress { get; set; }
        public bool HasHeaderMappings { get; set; }
    }

    public class SpeciesDatasetsInfo
    {
        public long Id { get; set; }
        public string Title { get; set; }
        public string Abstract { get; set; }
        public bool IsTabular { get; set; }
        public bool MetadataComplete { get; set; }
        public bool HasMatchingProgress { get; set; }
        public long? DataStructureId { get; set; }
        public List<SpeciesDatasetsVersionInfo> Versions { get; set; }
    }
}