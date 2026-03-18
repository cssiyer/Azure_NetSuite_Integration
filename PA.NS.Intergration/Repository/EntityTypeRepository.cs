using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;

namespace PA.NS.Intergration.Repository
{
    public class EntityTypeRepository : BaseRepository, IEntityTypeRepository
    {
        private readonly ILogger<EntityTypeRepository> _logger;

        public EntityTypeRepository(string connectionString, ILogger<EntityTypeRepository> logger) : base(connectionString)
        {
            _logger = logger;
        }

        public async Task<EntityType?> GetByIdentifierAsync(string identifier)
        {
            const string query = "SELECT EntityTypeID, Name, Identifier,ArrayNodes,NetSuiteNode FROM EntityType WHERE Identifier = @Identifier";

            try
            {
                return await ExecuteQueryAsync(query, async command =>
                {
                    command.Parameters.AddWithValue("@Identifier", identifier);
                    using var reader = await command.ExecuteReaderAsync();
                    if (await reader.ReadAsync())
                    {
                        return new EntityType
                        {
                            EntityTypeID = reader.GetInt32(0),
                            Name = reader.GetString(1),
                            Identifier = reader.GetString(2),
                            ArrayNodes = reader.IsDBNull(3) ? null : reader.GetString(3),
                            NetSuiteNode = reader.IsDBNull(4) ? null : reader.GetString(4)
                        };
                    }
                    return null;
                });
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, $"An SQL error occurred while getting EntityType with Identifier {identifier}.");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An unexpected error occurred while getting EntityType with Identifier {identifier}.");
                throw;
            }
        }
        private async Task<T?> ExecuteQueryAsync<T>(string query, Func<SqlCommand, Task<T?>> execute)
        {
            using var connection = await CreateConnectionAsync();
            using var command = new SqlCommand(query, connection);
            return await execute(command);
        }
    }
}
