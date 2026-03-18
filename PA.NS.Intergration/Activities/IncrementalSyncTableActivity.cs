using log4net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using NetSuite.SuiteAnalyticsConnect;
using PA.EDI.Log;
using PA.NS.Intergration.Constants;
using PA.NS.Intergration.Models;
using System.Text;

namespace PA.NS.Intergration.Activities;
public class IncrementalSyncTableActivity
{
    private readonly string _sqlServerConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString")
             ?? throw new InvalidOperationException("SQL Server connection string is not set.");
    private readonly string _oracleConnectionString = Environment.GetEnvironmentVariable("OracleConnectionString")
            ?? throw new InvalidOperationException("Oracle connection string is not set.");
    private readonly Dictionary<string, string> _upsertCommandCache = [];
    private readonly ILog _logger = LogManager.GetLogger(typeof(IncrementalSyncTableActivity));

    [Function("IncrementalSyncTableAsync")]
    public async Task<string> IncrementalSyncTableAsync([ActivityTrigger] IncrementalSyncTableRequest request, string instanceId, FunctionContext executionContext)
    {
        LogicalThreadContext.Properties["OrchestrationInstanceId"] = instanceId;

        using var sqlConnection = new SqlConnection(_sqlServerConnectionString);
        using var oracleConnection = new OpenAccessConnection(_oracleConnectionString);
        var tableName = request.TableName;
        try
        {
            var lastModifiedDateStr = request.LastModifiedDate.ToString("MM/dd/yyyy HH:mm:ss");

            await sqlConnection.OpenAsync();
            oracleConnection.Open();
            OpenAccessConnection.ClearPool(oracleConnection);

            int recordCount = 0;

            await foreach (var data in GetRecentDataAsync(oracleConnection, tableName, lastModifiedDateStr))
            {
                await UpsertDataAsync(sqlConnection, $"{tableName}_Staging", data);
                recordCount++;
            }

            var result = $"Table {tableName} incremental migration completed successfully. Total upserted: {recordCount}.";
            _logger.Info(new ActionLoggerInfo
            {
                GUID = request.CorrelationId,
                Type = LogType.Activity.ToString(),
                Message = result
            });

            if (tableName == "transaction")
            {
                var transactionLineTable = "transactionLine";
                int lineRecordCount = 0;
                await foreach (var data in GetRecentDataAsync(oracleConnection, transactionLineTable, lastModifiedDateStr))
                {
                    await UpsertDataAsync(sqlConnection, $"{transactionLineTable}_Staging", data);
                    lineRecordCount++;
                }

                var lineResult = $"Table {transactionLineTable} incremental migration completed successfully. Total upserted: {lineRecordCount}.";
                _logger.Info(new ActionLoggerInfo
                {
                    GUID = request.CorrelationId,
                    Type = LogType.Activity.ToString(),
                    Message = result
                });
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.Error(new ActionLoggerInfo
            {
                GUID = request.CorrelationId,
                Type = LogType.Activity.ToString(),
                Message = $"An error occurred during the incremental {tableName} migration."
            }, ex);
            throw;
        }
        finally
        {
            oracleConnection.Close();
            await sqlConnection.CloseAsync();
        }
    }

    private async IAsyncEnumerable<Dictionary<string, object>> GetRecentDataAsync(OpenAccessConnection connection, string tableName, string lastModifiedDateStr)
    {
        string query = tableName.ToLower() switch
        {
            "transaction" => string.Format(TransactionETLQueries.TransactionQuery, lastModifiedDateStr),
            "transactionline" => string.Format(TransactionETLQueries.TransactionLineQuery, lastModifiedDateStr),
            "customer" => string.Format(TransactionETLQueries.CustomerQuery, lastModifiedDateStr),
            "vendor" => string.Format(TransactionETLQueries.VendorQuery, lastModifiedDateStr),
            _ => throw new InvalidOperationException($"Unsupported table name: {tableName}")
        };

        using var command = new OpenAccessCommand(query, connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var RowDict = new Dictionary<string, object>();

            for (int i = 0; i < reader.FieldCount; i++)
            {
                RowDict[reader.GetName(i)] = await reader.IsDBNullAsync(i) ? DBNull.Value : reader.GetValue(i);
            }

            yield return RowDict;
        }
    }

    private static string GenerateUpsertCommand(string stagingTableName, Dictionary<string, object> row)
    {
        var andClause = stagingTableName == "transactionLine_Staging" ? " AND [transaction] = @transaction" : string.Empty;
        var sb = new StringBuilder();
        sb.AppendLine("BEGIN TRANSACTION");
        if (stagingTableName == "transaction_Staging")
        {
            sb.AppendLine("BEGIN");
            sb.AppendLine("DELETE FROM transactionLine_Staging WHERE [transaction] = @id;");
            sb.AppendLine("END");
        }

        if (stagingTableName == "transactionLine_Staging")
        {
            sb.AppendLine("BEGIN");
            sb.AppendLine($"INSERT INTO {stagingTableName} (");

            foreach (var column in row)
            {
                sb.Append($"[{column.Key}],");
            }

            sb.Length--; // Remove the last comma
            sb.AppendLine(") VALUES (");

            foreach (var column in row)
            {
                sb.Append($"@{column.Key},");
            }

            sb.Length--; // Remove the last comma
            sb.AppendLine(");");
            sb.AppendLine("END");
        }
        else
        {
            sb.AppendLine("BEGIN");
            sb.AppendLine($"IF EXISTS (SELECT 1 FROM {stagingTableName} WHERE id = @id {andClause})");
            sb.AppendLine("BEGIN");
            sb.AppendLine($"UPDATE {stagingTableName} SET");

            var excludeUpdateArray = new string[] { "id" };
            foreach (var column in row)
            {
                if (!excludeUpdateArray.Contains(column.Key))
                {
                    sb.Append($"[{column.Key}] = @{column.Key},");
                }
            }

            sb.Length--; // Remove the last comma
            sb.AppendLine($" WHERE id = @id {andClause}");
            sb.AppendLine("END");
            sb.AppendLine("ELSE");
            sb.AppendLine("BEGIN");
            sb.AppendLine($"INSERT INTO {stagingTableName} (");

            foreach (var column in row)
            {
                sb.Append($"[{column.Key}],");
            }

            sb.Length--; // Remove the last comma
            sb.AppendLine(") VALUES (");

            foreach (var column in row)
            {
                sb.Append($"@{column.Key},");
            }

            sb.Length--; // Remove the last comma
            sb.AppendLine(");");
            sb.AppendLine("END");
            sb.AppendLine("END");
        }
        sb.AppendLine("COMMIT TRANSACTION");

        return sb.ToString();
    }

    private async Task UpsertDataAsync(SqlConnection sqlConnection, string stagingTableName, Dictionary<string, object> data)
    {
        if (!_upsertCommandCache.TryGetValue(stagingTableName, out var upsertCommand))
        {
            upsertCommand = GenerateUpsertCommand(stagingTableName, data);
            _upsertCommandCache[stagingTableName] = upsertCommand;
        }
        using var command = new SqlCommand(upsertCommand, sqlConnection);

        foreach (var kvp in data)
        {
            command.Parameters.AddWithValue($"@{kvp.Key}", kvp.Value ?? DBNull.Value);
        }

        await command.ExecuteNonQueryAsync();
    }
}
