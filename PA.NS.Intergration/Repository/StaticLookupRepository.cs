using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Repository.Interfaces;
using Microsoft.Data.SqlClient;

namespace PA.NS.Intergration.Repository
{
    /// <summary>  
    /// Repository for accessing static lookup data from the database.  
    /// </summary>  
    public class StaticLookupRepository : BaseRepository, IStaticLookupRepository
    {
        private readonly ILogger<StaticLookupRepository> _logger;

        public StaticLookupRepository(string connectionString, ILogger<StaticLookupRepository> logger)
            : base(connectionString)
        {
            _logger = logger;
        }

        /// <summary>  
        /// Retrieves the target value for a given lookup identifier and source value.  
        /// </summary>  
        public async Task<string> GetTargetValueAsync(string lookupIdentifier, string sourceValue)
        {
            try
            {
                using var connection = await CreateConnectionAsync();
                string query = "SELECT TargetValue FROM StaticLookup WHERE LookupIdentifier = @LookupIdentifier AND SourceValue = @SourceValue";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@LookupIdentifier", lookupIdentifier);
                command.Parameters.AddWithValue("@SourceValue", sourceValue);

                var result = await command.ExecuteScalarAsync();
                return result?.ToString();
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "An SQL error occurred during static lookup.");
                throw;
            }
        }
    }
}
