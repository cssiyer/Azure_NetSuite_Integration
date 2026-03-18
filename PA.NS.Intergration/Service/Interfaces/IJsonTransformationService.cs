
using PA.NS.Intergration.Models;
using System.Text.Json.Nodes;

namespace PA.NS.Intergration.Service.Interfaces
{
    /// <summary>  
    /// Provides methods to validate and transform JSON data based on field mappings and transformation rules.  
    /// </summary>  
    public interface IJsonTransformationService
    {
        /// <summary>  
        /// Validates and transforms JSON data according to the field mappings and transformation rules.  
        /// </summary>  
        /// <param name="entityDetails">The entity details containing JSON data.</param>  
        /// <param name="entityTypeId">The ID of the entity type.</param>  
        /// <returns>The transformed JSON data.</returns>  
        //Task<JsonObject?> ValidateAndTransformJsonAsync(EntityDetails entityDetails, int entityTypeId);

        Task<List<JsonObject>?> ValidateAndTransformJsonArrayAsync(EntityDetails entityDetails, int entityTypeId);
    }
}
