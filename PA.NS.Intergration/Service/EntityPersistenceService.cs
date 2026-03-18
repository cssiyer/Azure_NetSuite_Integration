using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Service
{
    /// <summary>  
    /// Service for coordinating entity persistence operations.  
    /// </summary>  
    public class EntityPersistenceService : IEntityPersistenceService
    {
        private readonly IEntityPersistenceRepository _entityPersistenceRepository;
        private readonly ILogger<EntityPersistenceService> _logger;

        public EntityPersistenceService(IEntityPersistenceRepository entityPersistenceRepository, ILogger<EntityPersistenceService> logger)
        {
            _entityPersistenceRepository = entityPersistenceRepository;
            _logger = logger;
        }

        public async Task<int> InsertRecordAsync(int entityTypeId, Dictionary<string, string> recordData)
        {
            try
            {
                var tableName = await _entityPersistenceRepository.GetEntityTableNameAsync(entityTypeId);
                recordData["Status"] = "0";
                recordData["RetryCount"] = "0";
                return await _entityPersistenceRepository.InsertRecordAsync(tableName, recordData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while inserting the record for EntityTypeID: {EntityTypeID}", entityTypeId);
                throw;
            }
        }
        public async Task<int> InsertOrUpdateRecordAsync(int entityTypeId, Dictionary<string, string> recordData)
        {
            try
            {
                var tableName = await _entityPersistenceRepository.GetEntityTableNameAsync(entityTypeId);
                recordData["Status"] = "0";
                recordData["RetryCount"] = "0";
                return await _entityPersistenceRepository.InsertOrUpdateRecordAsync(tableName, recordData ,"ID");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while inserting the record for EntityTypeID: {EntityTypeID}", entityTypeId);
                throw;
            }
        }
    }
}
