using Microsoft.EntityFrameworkCore;
using PA.EDI.Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace PA.EDI.Repository
{
    public class PADbContext : DbContext
    {
        public PADbContext(DbContextOptions<PADbContext> options) : base(options)
        {
        }
        public DbSet<TrailLog> TrailLogSet { get; set; }
    }
}
