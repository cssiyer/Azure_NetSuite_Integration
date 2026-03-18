using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;
using System.Data;

namespace PA.NS.Intergration.Repository
{
    public class DynamicLookupRepository : BaseRepository, IDynamicLookupRepository
    {
        private readonly ILogger<DynamicLookupRepository> _logger;

        public DynamicLookupRepository(string connectionString, ILogger<DynamicLookupRepository> logger) : base(connectionString)
        {
            _logger = logger;
        }



        public async Task<DynamicLookup?> GetDynamicLookupByIdAsync(int dynamicLookupId)
        {
            const string query = @"
                SELECT DynamicLookupID, LookupIdentifier, EntityTable, SourceColumn, TargetColumn
                FROM DynamicLookup
                WHERE DynamicLookupID = @DynamicLookupID";

            try
            {
                using var connection = await CreateConnectionAsync();
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@DynamicLookupID", dynamicLookupId);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return new DynamicLookup
                    {
                        DynamicLookupID = reader.GetInt32(reader.GetOrdinal("DynamicLookupID")),
                        LookupIdentifier = reader.GetString(reader.GetOrdinal("LookupIdentifier")),
                        EntityTable = reader.GetString(reader.GetOrdinal("EntityTable")),
                        SourceColumn = reader.GetString(reader.GetOrdinal("SourceColumn")),
                        TargetColumn = reader.GetString(reader.GetOrdinal("TargetColumn"))
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while getting DynamicLookup by ID.");
                throw;
            }

            return null;
        }

        public async Task<DynamicLookup?> GetDynamicLookupByIdentifier(string  identitfier)
        {
            const string query = @"
                SELECT DynamicLookupID, LookupIdentifier, EntityTable, SourceColumn, TargetColumn
                FROM DynamicLookup
                WHERE LookupIdentifier = @LookupIdentifier";

            try
            {
                using var connection = await CreateConnectionAsync();
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@LookupIdentifier", identitfier);

                using var reader = await command.ExecuteReaderAsync();
                if (await reader.ReadAsync())
                {
                    return new DynamicLookup
                    {
                        DynamicLookupID = reader.GetInt32(reader.GetOrdinal("DynamicLookupID")),
                        LookupIdentifier = reader.GetString(reader.GetOrdinal("LookupIdentifier")),
                        EntityTable = reader.GetString(reader.GetOrdinal("EntityTable")),
                        SourceColumn = reader.GetString(reader.GetOrdinal("SourceColumn")),
                        TargetColumn = reader.GetString(reader.GetOrdinal("TargetColumn"))
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while getting DynamicLookup by ID.");
                throw;
            }

            return null;
        }

        public async Task<string?> GetTargetColumnValueAsync(string entityTable, string sourceColumn, string targetColumn, string sourceValue)
        {
            string query = $"SELECT {targetColumn} FROM {entityTable} WHERE {sourceColumn} = @SourceValue";

            try
            {
                using var connection = await CreateConnectionAsync();
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@SourceValue", sourceValue);

                var result = await command.ExecuteScalarAsync();
                return result?.ToString();
            }
            catch (Exception ex)
            {

                 _logger.LogError(ex, "An error occurred while GetTargetColumnValueAsync");
                throw;
            }
        }
    }
}
