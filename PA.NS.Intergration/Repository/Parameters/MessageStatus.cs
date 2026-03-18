using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Repository.Parameters
{
    public class MessageStatus
    {
        public bool Status { get; set; }
        public int RetryCount { get; set; }
        public bool IsSystemError { get; set; }

        public int Id { get; set; }
    }
}
