using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Models
{
    public class ProcessResult
    {
        public int Status { get; set; }
        public int RetryCount { get; set; }

        public string? IdentifyKey { get; set; }

        public string? DBTable { get; set; }
        public string? LogGuid { get; set; }
        public string? DBTableKey { get; set; }
    }
}
