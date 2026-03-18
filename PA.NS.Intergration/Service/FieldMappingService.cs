
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service.Interfaces;

namespace PA.NS.Intergration.Service
{
    /// <summary>  
    /// Service to handle operations related to field mappings and transformation rules.  
    /// </summary>  
    public class FieldMappingService : IFieldMappingService
    {
        private readonly IFieldMappingRepository _fieldMappingRepository;
        private readonly ITransformationRuleRepository _transformationRuleRepository;
        private readonly ILogger<FieldMappingService> _logger;

        public FieldMappingService(
            IFieldMappingRepository fieldMappingRepository,
            ITransformationRuleRepository transformationRuleRepository,
            ILogger<FieldMappingService> logger)
        {
            _fieldMappingRepository = fieldMappingRepository;
            _transformationRuleRepository = transformationRuleRepository;
            _logger = logger;
        }

        /// <summary>  
        /// Retrieves field mappings and associated transformation rules for a given entity type.  
        /// </summary>  
        public async Task<IEnumerable<(FieldMapping FieldMapping, IEnumerable<TransformationRule> TransformationRules)>> GetFieldMappingsWithRulesAsync(int entityTypeId, bool isJson = false)
        {
            try
            {
                var fieldMappings = await _fieldMappingRepository.GetFieldMappingsByEntityTypeIdAsync(entityTypeId ,isJson);
                var result = new List<(FieldMapping, IEnumerable<TransformationRule>)>();

                foreach (var fieldMapping in fieldMappings)
                {
                    var transformationRules = await _transformationRuleRepository.GetTransformationRulesByFieldMappingIdAsync(fieldMapping.FieldMappingID);
                    result.Add((fieldMapping, transformationRules));
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving field mappings and transformation rules.");
                throw;
            }
        }
    }
}
