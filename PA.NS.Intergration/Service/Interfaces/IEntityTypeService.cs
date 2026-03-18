using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Service.Interfaces
{
    /// <summary>  
    /// Provides methods to interact with entity types.  
    /// </summary>  
    public interface IEntityTypeService
    {
        /// <summary>  
        /// Retrieves an entity type by its identifier.  
        /// </summary>  
        /// <param name="identifier">The identifier of the entity type.</param>  
        /// <returns>The entity type if found; otherwise, null.</returns>  
        Task<EntityType?> GetEntityTypeByIdentifierAsync(string identifier);
    }
}
