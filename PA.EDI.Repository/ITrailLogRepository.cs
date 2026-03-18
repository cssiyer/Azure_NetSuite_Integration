using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.EDI.Repository
{
    public interface ITrailLogRepository
    {
        public void AddTrailLog(string displayURL, string method, string trailDescription);
    }
}
