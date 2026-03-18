using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Interfaces;
using System.Data;

namespace PA.NS.Intergration.Repository;

public class CustomerGroupsRepository : BaseRepository, ICustomerGroupsRepository
{
    private readonly ILogger<CustomerGroupsRepository> _logger;

    private static List<Currency>? _currenciesCache;
    private static List<Language>? _languagesCache;
    private static List<NumberFormat>? _numberFormatsCache;

    public CustomerGroupsRepository(string connectionString, ILogger<CustomerGroupsRepository> logger) : base(connectionString)
    {
        _logger = logger;
    }

    public async Task<IEnumerable<Currency>> GetAllCurrencies()
    {
        if (_currenciesCache == null)
        {
            _logger.LogInformation("Fetching currencies from the database.");
            _currenciesCache = await FetchCurrenciesFromDatabase();
        }
        return _currenciesCache;
    }

    public async Task<IEnumerable<Language>> GetAllLanguagesAsync()
    {
        if (_languagesCache == null)
        {
            _logger.LogInformation("Fetching languages from the database.");
            _languagesCache = await FetchLanguagesFromDatabase();
        }
        return _languagesCache;
    }

    public async Task<IEnumerable<NumberFormat>> GetAllNumberFormats()
    {
        if (_numberFormatsCache == null)
        {
            _logger.LogInformation("Fetching number formats from the database.");
            _numberFormatsCache = await FetchNumberFormatsFromDatabase();
        }
        return _numberFormatsCache;
    }

    // Private methods to simulate database calls
    private async Task<List<Currency>> FetchCurrenciesFromDatabase()
    {
        var query = "SELECT * FROM Currency";
        DataTable dataTable = await ExecuteQueryAsync(query, null);
        var currencies = new List<Currency>();
        foreach (DataRow row in dataTable.Rows)
        {
            currencies.Add(new Currency(row["CurrencyCode"].ToString()!, row["CurrencyName"].ToString()!));
        }

        return currencies;
    }

    private async Task<List<Language>> FetchLanguagesFromDatabase()
    {
        var query = "SELECT * FROM Language"; // Adjusted query to match the Language class
        DataTable dataTable = await ExecuteQueryAsync(query, null);
        var languages = new List<Language>();
        foreach (DataRow row in dataTable.Rows)
        {
            languages.Add(new Language(
                row["ID"].ToString()!,
                row["Name"].ToString()!,
                row["Epic"].ToString()!
            ));
        }

        return languages;
    }

    private async Task<List<NumberFormat>> FetchNumberFormatsFromDatabase()
    {
        var query = "SELECT * FROM NumberFormat";
        DataTable dataTable = await ExecuteQueryAsync(query, null);
        var numberFormats = new List<NumberFormat>();
        foreach (DataRow row in dataTable.Rows)
        {
            numberFormats.Add(new NumberFormat((int)row["ID"], row["Name"].ToString()!));
        }

        return numberFormats;
    }
}