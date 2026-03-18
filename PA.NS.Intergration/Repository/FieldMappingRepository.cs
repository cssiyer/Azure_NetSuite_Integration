using PA.NS.Intergration.Repository.Interfaces;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Repository
{
    /// <summary>  
    /// Repository for accessing field mappings from the database.  
    /// </summary>  
    public class FieldMappingRepository : BaseRepository, IFieldMappingRepository
    {
        private readonly ILogger<FieldMappingRepository> _logger;
        public FieldMappingRepository(string connectionString, ILogger<FieldMappingRepository> logger) : base(connectionString) 
        {
            _logger = logger;
        }

        /// <summary>  
        /// Retrieves all field mappings for the specified entity type ID.  
        /// </summary>  
        /// <param name="entityTypeId">The ID of the entity type.</param>  
        /// <returns>A collection of field mappings.</returns>  
        public async Task<IEnumerable<FieldMapping>> GetFieldMappingsByEntityTypeIdAsync(int entityTypeId,bool isJson = false)
        {
            var fieldMappings = new List<FieldMapping>();
            try
            {
                using var connection = await CreateConnectionAsync();
                string query = "SELECT FieldMappingID, EntityTypeID, SourcePath, DestinationPath, DefaultValue, IsRequired, DestinationDataType, DBColumnName,ConditionAttribute FROM FieldMapping WHERE IsActive = 1 AND EntityTypeID = @EntityTypeID AND PathType = @PathType";
                using var command = new SqlCommand(query, connection);
                command.Parameters.AddWithValue("@EntityTypeID", entityTypeId);
                command.Parameters.AddWithValue("@PathType", isJson? "JSONPath":"XMLPath");
                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    fieldMappings.Add(new FieldMapping
                    {
                        FieldMappingID = reader.GetInt32(0),
                        EntityTypeID = reader.GetInt32(1),
                        SourcePath = reader.IsDBNull(2) ? null : reader.GetString(2),
                        DestinationPath = reader.IsDBNull(3) ? null : reader.GetString(3),
                        DefaultValue = reader.IsDBNull(4) ? null : reader.GetString(4),
                        IsRequired = reader.GetBoolean(5),
                        DestinationDataType = reader.IsDBNull(6) ? null : reader.GetString(6),
                        DBColumnName = reader.IsDBNull(7) ? null : reader.GetString(7),
                        ConditionAttribute = reader.IsDBNull(8) ? null : reader.GetString(8)
                    });
                }
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "An SQL error occurred while retrieving field mappings.");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while retrieving field mappings.");
                throw;
            }

            return fieldMappings;
        }
    }
}
