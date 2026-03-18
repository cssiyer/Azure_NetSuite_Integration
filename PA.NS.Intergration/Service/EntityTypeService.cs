
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service.Interfaces;

namespace PA.NS.Intergration.Service
{
    public class EntityTypeService : IEntityTypeService
    {
        private readonly IEntityTypeRepository _entityTypeRepository;

        public EntityTypeService(IEntityTypeRepository entityTypeRepository)
        {
            _entityTypeRepository = entityTypeRepository;
        }

        public async Task<EntityType?> GetEntityTypeByIdentifierAsync(string identifier)
        {
            return await _entityTypeRepository.GetByIdentifierAsync(identifier);
        }
    }
}
