using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Repository.Interfaces
{
    public interface INetsuiteJSONRepository
    {
        Task UpsertRecordAsync(NetsuiteJsonRecord record);

        Task<List<NetsuiteJsonRecord>> GetAllRecordsAsync();
    }
}