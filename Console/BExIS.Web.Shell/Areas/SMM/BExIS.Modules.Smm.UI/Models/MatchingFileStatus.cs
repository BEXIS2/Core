using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace BExIS.Modules.Smm.UI.Models
{
    public class MatchingFileStatus
    {
        public bool FileExists { get; set; }
        public bool MarkerExists { get; set; }
        public bool MarkerStale { get; set; }
        public DateTime? MarkerStart { get; set; }
        public bool StepCompleted { get; set; }
        public StepEntry Step { get; set; }
        public string JobStatus { get; set; }
    }
}