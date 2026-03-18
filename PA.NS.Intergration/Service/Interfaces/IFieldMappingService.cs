using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Service.Interfaces
{
    /// <summary>  
    /// Provides methods for retrieving field mappings and their transformation rules.  
    /// </summary>  
    public interface IFieldMappingService
    {
        /// <summary>  
        /// Retrieves field mappings and associated transformation rules for a given entity type.  
        /// </summary>  
        /// <param name="entityTypeId">The ID of the entity type.</param>  
        /// <returns>A collection of field mappings with their transformation rules.</returns>  
        Task<IEnumerable<(FieldMapping FieldMapping, IEnumerable<TransformationRule> TransformationRules)>> GetFieldMappingsWithRulesAsync(int entityTypeId,bool isJson = false);
    }
}
