using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Repository.Interfaces
{
    public interface IEntityTypeRepository
    {
        Task<EntityType?> GetByIdentifierAsync(string identifier);
    }
}
