using PA.NS.Intergration.Models;
using System.Data;

namespace PA.NS.Intergration.Repository.Interfaces
{
    public interface IProcessMessageRepository
    {
        Task<EntityType> GetEntityTypeAsync(int entityTypeId);

        Task<DataRow> GetRecordAsync(string tableName, string externalId,string dbTableKey);
        Task UpdateRecordAsync(string tableName, string tableKey, string externalId, int status, int retryCount);


    }
}