using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Models
{
    public class DynamicLookup
    {
        public int DynamicLookupID { get; set; }
        public string LookupIdentifier { get; set; }
        public string EntityTable { get; set; }
        public string SourceColumn { get; set; }
        public string TargetColumn { get; set; }
    }
}
