using Azure;
using PA.EDI.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.EDI.Repository
{
    public class TrailLogRepository : ITrailLogRepository
    {
        private readonly PADbContext context;
        public TrailLogRepository(PADbContext _context) 
        {
            context = _context;
        }
        public void AddTrailLog(string displayURL, string method, string trailDescription)
        {
            var trailLog = new TrailLog
            {
                TrailAPIUrl = displayURL,
                TrailAPIMethod = method,
                TrailDescription = trailDescription,
                CreatedBy = "",
                CreatedDt = DateTime.Now,
                IsActive = true
            };

            context.TrailLogSet.Add(trailLog);
            context.SaveChanges();
        }
    }
}
