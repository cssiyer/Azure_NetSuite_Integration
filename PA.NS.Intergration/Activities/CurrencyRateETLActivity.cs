using log4net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using NetSuite.SuiteAnalyticsConnect;
using PA.EDI.Log;
using PA.NS.Intergration.Constants;
using PA.NS.Intergration.Models;
using System.Text;

namespace PA.NS.Intergration.Activities;
public class CurrencyRateETLActivity
{
    private readonly string _sqlServerConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString")
            ?? throw new InvalidOperationException("SQL Server connection string is not set.");
    private readonly string _oracleConnectionString = Environment.GetEnvironmentVariable("OracleConnectionString")
            ?? throw new InvalidOperationException("Oracle connection string is not set.");
    private const string CurrencyRateTableName = "CurrencyRate";
    private readonly ILog _logger = LogManager.GetLogger(typeof(CurrencyRateETLActivity));

    [Function("CurrencyRateETLAsync")]
    public async Task<string> CurrencyRateETLAsync([ActivityTrigger] ETLRequest request, string instanceId, FunctionContext executionContext)
    {
        LogicalThreadContext.Properties["OrchestrationInstanceId"] = instanceId;

        using var oracleConnection = new OpenAccessConnection(_oracleConnectionString);
        using var sqlConnection = new SqlConnection(_sqlServerConnectionString);
        try
        {
            var lastEffectiveDateStr = request.LastModifiedDate.ToString("MM/dd/yyyy");

            await sqlConnection.OpenAsync();
            oracleConnection.Open();
            OpenAccessConnection.ClearPool(oracleConnection);
            int totalRowsProcessed = 0;
            await foreach (var currencyRate in GetCurrencyRateAsync(oracleConnection, lastEffectiveDateStr))
            {
                await ProcessCurrencyRateAsync(sqlConnection, currencyRate);
                totalRowsProcessed++;
            }

            var result = $"Successfully processed {totalRowsProcessed} currency rate(s).";
            _logger.Info(new ActionLoggerInfo
            {
                GUID = request.CorrelationId,
                Type = LogType.Activity.ToString(),
                Message = result
            });

            return result;
        }
        catch (Exception ex)
        {
            _logger.Error(new ActionLoggerInfo
            {
                GUID = request.CorrelationId,
                Type = LogType.Activity.ToString(),
                Message = "Error occurred during CurrencyRateETLAsync."
            }, ex);
            throw;
        }
        finally
        {
            sqlConnection.Close();
            oracleConnection.Close();
        }
    }

    private async Task ProcessCurrencyRateAsync(SqlConnection sqlConnection, Dictionary<string, object> currencyRate)
    {
        var upsertCommand = GenerateUpsertCommand(currencyRate);
        using var command = new SqlCommand(upsertCommand, sqlConnection);

        // Add parameters to the command
        foreach (var kvp in currencyRate)
        {
            command.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync();
    }

    private async IAsyncEnumerable<Dictionary<string, object>> GetCurrencyRateAsync(OpenAccessConnection oracleConnection, string lastEffectiveDateStr)
    {
        var query = string.Format(TransactionETLQueries.CurrencyRateQuery, lastEffectiveDateStr);
        using var command = new OpenAccessCommand(query, oracleConnection);
        using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var currencyRate = new Dictionary<string, object>
            {
                ["Status"] = 1
            };
            for (int i = 0; i < reader.FieldCount; i++)
            {
                currencyRate[reader.GetName(i)] = await reader.IsDBNullAsync(i) ? DBNull.Value : reader.GetValue(i);
            }
            yield return currencyRate;
        }
    }

    private string GenerateUpsertCommand(Dictionary<string, object> row)
    {
        var sb = new StringBuilder();
        var whereClause = " WHERE BaseCurrencySymbol = @BaseCurrencySymbol AND TransactionCurrencySymbol = @TransactionCurrencySymbol";
        sb.AppendLine("BEGIN TRANSACTION");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"UPDATE {CurrencyRateTableName} SET [Status] = 0 {whereClause} AND EffectiveDate <> @EffectiveDate;");
        sb.AppendLine($"IF EXISTS (SELECT 1 FROM {CurrencyRateTableName} {whereClause} AND EffectiveDate = @EffectiveDate)");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"UPDATE {CurrencyRateTableName} SET [Status] = 1 {whereClause} AND EffectiveDate = @EffectiveDate");
        sb.AppendLine("END");
        sb.AppendLine("ELSE");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"INSERT INTO {CurrencyRateTableName} (");

        foreach (var column in row)
        {
            sb.Append($" [{column.Key}],");
        }

        sb.Length--; // Remove the last comma
        sb.AppendLine("    ) VALUES (");

        foreach (var column in row)
        {
            sb.Append($"@{column.Key},");
        }

        sb.Length--; // Remove the last comma
        sb.AppendLine("    );");
        sb.AppendLine("END");
        sb.AppendLine("END");
        sb.AppendLine("COMMIT TRANSACTION");

        return sb.ToString();
    }
}
