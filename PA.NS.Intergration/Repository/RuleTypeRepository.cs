using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Repository.Interfaces;
using Microsoft.Data.SqlClient;

namespace PA.NS.Intergration.Repository
{
    /// <summary>  
    /// Repository for accessing rule type data from the database.  
    /// </summary>  
    public class RuleTypeRepository : BaseRepository, IRuleTypeRepository
    {
        private readonly ILogger<RuleTypeRepository> _logger;

        public RuleTypeRepository(string connectionString, ILogger<RuleTypeRepository> logger)
            : base(connectionString)
        {
            _logger = logger;
        }

        /// <summary>  
        /// Retrieves the RuleTypeID for a given RuleName.  
        /// </summary>  
        public async Task<int?> GetRuleTypeIdByNameAsync(string ruleName)
        {
            try
            {
                using var connection = await CreateConnectionAsync();
                string query = "SELECT RuleTypeID FROM RuleType WHERE RuleName = @RuleName";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@RuleName", ruleName);

                var result = await command.ExecuteScalarAsync();
                return result != null ? (int?)result : null;
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "An SQL error occurred while retrieving the RuleTypeID for RuleName: {RuleName}", ruleName);
                throw;
            }
        }
    }
}
