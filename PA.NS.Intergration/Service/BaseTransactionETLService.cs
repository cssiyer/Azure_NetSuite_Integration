using Microsoft.Data.SqlClient;
using PA.NS.Intergration.Constants;

namespace PA.NS.Intergration.Service;

public abstract class BaseTransactionETLService
{
    protected readonly Dictionary<string, string> TermsCodeMappingCache = [];
    protected readonly Dictionary<string, string> UpsertCommandCache = [];

    protected async Task<object> GetTermsCodeAsync(SqlConnection sqlConnection, object termsInNetSuite)
    {
        var termsInNetSuiteStr = termsInNetSuite?.ToString();
        if (string.IsNullOrEmpty(termsInNetSuiteStr))
        {
            return DBNull.Value;
        }

        if (TermsCodeMappingCache.Count == 0)
        {
            using var command = new SqlCommand(TransactionETLQueries.TermsCodeQuery, sqlConnection);
            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (!reader.IsDBNull(0) && !reader.IsDBNull(1))
                {
                    TermsCodeMappingCache.TryAdd(reader.GetString(0), reader.GetString(1));
                }
            }
        }

        return TermsCodeMappingCache.TryGetValue(termsInNetSuiteStr, out var result) && !string.IsNullOrEmpty(result)
            ? result
            : DBNull.Value;
    }

    protected async Task<object?> UpsertDataAsync(SqlConnection sqlConnection, string tableName, Dictionary<string, object> data)
    {
        data.Add("CreatedOn", DateTime.UtcNow);
        data.Add("UpdatedOn", DateTime.UtcNow);

        if (!UpsertCommandCache.TryGetValue(tableName, out var upsertCommand))
        {
            upsertCommand = GenerateUpsertCommand(tableName, data);
            UpsertCommandCache[tableName] = upsertCommand;
        }

        using var command = new SqlCommand(upsertCommand, sqlConnection);
        foreach (var kvp in data)
        {
            command.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value ?? DBNull.Value);
        }

        return await command.ExecuteScalarAsync();
    }

    protected abstract string GenerateUpsertCommand(string tableName, Dictionary<string, object> row);
}
