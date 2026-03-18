using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.EDI.Log
{
    public class ActionLoggerInfo
    {
        public string Type { get; set; }
        public string GUID { get; set; }
        public string Payload { get; set; }
        public string Message { get; set; }

        public override string ToString()
        {
            return Message;
        }
    }
}
