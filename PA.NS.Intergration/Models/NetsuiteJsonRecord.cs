using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Models
{
    public class NetsuiteJsonRecord
    {
        public int ID { get; set; }
        public string? Payload { get; set; }
        public string? EntityType { get; set; }
        public string? EntityID { get; set; }
        public bool IsActive { get; set; }
        public string? ExceptionDetails { get; set; }
        public bool IsSuccess { get; set; } = false;
    }

}
