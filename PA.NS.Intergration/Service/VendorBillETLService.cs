using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Service.Interfaces;

namespace PA.NS.Intergration.Service
{
    public class VendorBillETLService : IVendorBillETLService
    {
        private readonly ILogger<VendorBillETLService> _logger;
        public VendorBillETLService(ILogger<VendorBillETLService> logger)
        {
            _logger = logger;
        }

        public Task ExecuteETLAsync(SqlConnection connection, Dictionary<string, object> rowDict)
        {
            return Task.CompletedTask;
        }
    }
}