using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Repository.Interfaces
{
    public interface IFieldMappingRepository
    {
        Task<IEnumerable<FieldMapping>> GetFieldMappingsByEntityTypeIdAsync(int entityTypeId, bool isJson = false);
    }
}
