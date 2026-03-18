using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service.Interfaces;

namespace PA.NS.Intergration.Service
{
    public class CustomerGroupsETLService : ICustomerGroupsETLService
    {
        private readonly ICustomerGroupsRepository _customerGroupsRepository;
        private readonly ILogger<CustomerGroupsETLService> _logger;
        private const string TargetTableName = "CustomerGroups";
        public CustomerGroupsETLService(
            ICustomerGroupsRepository customerGroupsRepository,
            ILogger<CustomerGroupsETLService> logger)
        {
            _customerGroupsRepository = customerGroupsRepository;
            _logger = logger;
        }

        public Task ExecuteETLAsync(SqlConnection sqlConnection, List<Dictionary<string, object>> dataTable)
        {
            return Task.CompletedTask;
        }

        public Task ExecuteETLAsync(SqlConnection connection, Dictionary<string, object> rowDict)
        {
            throw new NotImplementedException();
        }
    }
}