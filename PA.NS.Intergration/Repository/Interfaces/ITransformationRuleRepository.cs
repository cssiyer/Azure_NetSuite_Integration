
using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Repository.Interfaces
{
    /// <summary>  
    /// Provides methods for accessing transformation rules.  
    /// </summary>  
    public interface ITransformationRuleRepository
    {
        /// <summary>  
        /// Retrieves transformation rules for a specific field mapping ID.  
        /// </summary>  
        /// <param name="fieldMappingId">The field mapping ID.</param>  
        /// <returns>A collection of transformation rules.</returns>  
        Task<IEnumerable<TransformationRule>> GetTransformationRulesByFieldMappingIdAsync(int fieldMappingId);
    }
}
