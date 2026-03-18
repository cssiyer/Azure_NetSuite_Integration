using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Repository.Interfaces;
public interface ICustomerGroupsRepository
{
    Task<IEnumerable<Language>> GetAllLanguagesAsync();
    Task<IEnumerable<NumberFormat>> GetAllNumberFormats();
    Task<IEnumerable<Currency>> GetAllCurrencies();
}
