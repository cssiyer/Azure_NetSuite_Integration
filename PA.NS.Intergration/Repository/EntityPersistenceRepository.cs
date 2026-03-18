using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Repository
{
    /// <summary>  
    /// Repository for performing database operations related to entity persistence.  
    /// </summary>  
    public class EntityPersistenceRepository : BaseRepository, IEntityPersistenceRepository
    {
        private readonly ILogger<EntityPersistenceRepository> _logger;

        public EntityPersistenceRepository(string connectionString, ILogger<EntityPersistenceRepository> logger)
            : base(connectionString)
        {
            _logger = logger;
        }

        public async Task<string> GetEntityTableNameAsync(int entityTypeId)
        {
            try
            {
                using var connection = await CreateConnectionAsync();
                string query = "SELECT DBTableName FROM EntityType WHERE EntityTypeID = @EntityTypeID";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@EntityTypeID", entityTypeId);

                var result = await command.ExecuteScalarAsync() as string;
                if (string.IsNullOrEmpty(result))
                {
                    _logger.LogError("No table found for EntityTypeID: {EntityTypeID}", entityTypeId);
                    throw new KeyNotFoundException($"No table found for EntityTypeID: {entityTypeId}");
                }

                return result;
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "An SQL error occurred while retrieving the table name.");
                throw;
            }
        }

        public async Task<int> InsertRecordAsync(string tableName, Dictionary<string, string> recordData)
        {
            try
            {
                using var connection = await CreateConnectionAsync();
                var columnNames = string.Join(", ", recordData.Keys);
                var parameterNames = string.Join(", ", recordData.Keys.Select(k => $"@{k}"));
                var insertQuery = $@"  
                    INSERT INTO {tableName} ({columnNames})   
                    VALUES ({parameterNames});  
                    SELECT SCOPE_IDENTITY();";

                using var command = new SqlCommand(insertQuery, connection);
                foreach (var kvp in recordData)
                {
                    command.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value);
                }

                var result = await command.ExecuteScalarAsync();
                return Convert.ToInt32(result);
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "An SQL error occurred while inserting a new record.");
                throw;
            }
        }

        public async Task<int> InsertOrUpdateRecordAsync(string tableName, Dictionary<string, string> recordData, string primaryKeyColumn)
        {
            var datbaseColumnExternal = "externalid";
            try
            {
                using var connection = await CreateConnectionAsync();

                // Check if the recordData contains the externalId  
                if (recordData.TryGetValue(datbaseColumnExternal, out var externalid))
                {
                    // First, try to find the record with the given externalId and retrieve its primary key  
                    var checkQuery = $@"  
                SELECT {primaryKeyColumn}  
                FROM {tableName}   
                WHERE {datbaseColumnExternal} = @ExternalId";

                    using (var checkCommand = new SqlCommand(checkQuery, connection))
                    {
                        checkCommand.Parameters.AddWithValue("@ExternalId", externalid);

                        var existingId = await checkCommand.ExecuteScalarAsync();

                        if (existingId != null)
                        {
                            // Update the existing record  
                            var updatePairs = string.Join(", ", recordData.Keys.Where(k => k != datbaseColumnExternal).Select(k => $"{k} = @{k}"));
                            var updateQuery = $@"  
                        UPDATE {tableName}  
                        SET {updatePairs}  
                        WHERE {datbaseColumnExternal} = @ExternalId";

                            using var updateCommand = new SqlCommand(updateQuery, connection);
                            foreach (var kvp in recordData.Where(kvp => kvp.Key != datbaseColumnExternal))
                            {
                                updateCommand.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value);
                            }
                            updateCommand.Parameters.AddWithValue("@ExternalId", externalid);

                            await updateCommand.ExecuteNonQueryAsync();
                            return Convert.ToInt32(existingId); // Return the existing record's ID  
                        }
                    }
                }

                // Insert a new record  
                var columnNames = string.Join(", ", recordData.Keys);
                var parameterNames = string.Join(", ", recordData.Keys.Select(k => $"@{k}"));
                var insertQuery = $@"  
            INSERT INTO {tableName} ({columnNames})     
            VALUES ({parameterNames});    
            SELECT SCOPE_IDENTITY();";

                using var insertCommand = new SqlCommand(insertQuery, connection);
                foreach (var kvp in recordData)
                {
                    insertCommand.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value);
                }

                var result = await insertCommand.ExecuteScalarAsync();
                return Convert.ToInt32(result); // Return the new record's ID  
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "An SQL error occurred while inserting or updating the record.");
                throw;
            }
        }

    }
}
