using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Repository.Interfaces;
using Microsoft.Data.SqlClient;
using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Repository
{
    /// <summary>  
    /// Repository for accessing transformation rules from the database.  
    /// </summary>  
    public class TransformationRuleRepository : BaseRepository, ITransformationRuleRepository
    {
        private readonly ILogger<TransformationRuleRepository> _logger;

        public TransformationRuleRepository(string connectionString, ILogger<TransformationRuleRepository> logger)
            : base(connectionString)
        {
            _logger = logger;
        }

        /// <summary>  
        /// Retrieves transformation rules for a specific field mapping ID.  
        /// </summary>  
        public async Task<IEnumerable<TransformationRule>> GetTransformationRulesByFieldMappingIdAsync(int fieldMappingId)
        {
            var transformationRules = new List<TransformationRule>();
            try
            {
                using var connection = await CreateConnectionAsync();
                string query = "SELECT TransformationRuleID, FieldMappingID, tr.RuleTypeID, rt.RuleName, Configuration FROM TransformationRule tr INNER JOIN RuleType rt on tr.RuleTypeID = rt.RuleTypeID WHERE tr.FieldMappingID = @FieldMappingID";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@FieldMappingID", fieldMappingId);
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    transformationRules.Add(new TransformationRule
                    {
                        TransformationRuleID = reader.GetInt32(0),
                        FieldMappingID = reader.GetInt32(1),
                        RuleTypeID = reader.GetInt32(2),
                        RuleName = reader.GetString(3),
                        Configuration = reader.GetString(4)
                    });
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "An SQL error occurred while retrieving transformation rules.");
                throw;
            }

            return transformationRules;
        }
    }
}
