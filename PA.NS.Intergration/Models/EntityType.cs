using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Models
{
    public class EntityType
    {
        public int EntityTypeID { get; set; }
        public required string Name { get; set; }
        public string? Identifier { get; set; }
        public string NetSuiteURL { get; set; }
        public string DBTableName { get; set; }
        public string ArrayNodes { get; set; }
        public string NetSuiteNode { get; set; }
        public string DBTableKey { get; set; }
    }
}
