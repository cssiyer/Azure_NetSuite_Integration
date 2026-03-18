using log4net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using NetSuite.SuiteAnalyticsConnect;
using PA.EDI.Log;
using PA.NS.Intergration.Models;
using System.Data;
using System.Data.Common;
using System.Text;

namespace PA.NS.Intergration.Activities;
public class FullTableDataMigrationActivity
{
    private readonly string _sqlServerConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString")
            ?? throw new InvalidOperationException("SQL Server connection string is not set.");
    private readonly string _oracleConnectionString = Environment.GetEnvironmentVariable("OracleConnectionString")
            ?? throw new InvalidOperationException("Oracle connection string is not set.");
    private const int BatchSize = 1000; // Configurable batch size
    private readonly ILog _logger = LogManager.GetLogger(typeof(FullTableDataMigrationActivity));

    [Function("MigrateTableAsync")]
    public async Task<string> MigrateTableAsync([ActivityTrigger] FullSyncTableRequest request, string instanceId, FunctionContext executionContext)
    {
        LogicalThreadContext.Properties["OrchestrationInstanceId"] = instanceId;
        var sourceTableName = request.TableName;
        var targetTableName = $"{sourceTableName}_Staging";
        using var connection = new OpenAccessConnection(_oracleConnectionString);
        using var sqlConnection = new SqlConnection(_sqlServerConnectionString);
        try
        {
            connection.Open();
            OpenAccessConnection.ClearPool(connection);
            await sqlConnection.OpenAsync();

            var command = new OpenAccessCommand($"SELECT * FROM {sourceTableName} WHERE ROWNUM = 1", connection);
            using var reader = await command.ExecuteReaderAsync(CommandBehavior.SchemaOnly);
            var schemaTable = reader.GetSchemaTable() ?? throw new InvalidDataException("Failed to retrieve schema table.");
            var createTableScript = GenerateSqlServerCreateTableScript(schemaTable, targetTableName);
            var sqlCommand = new SqlCommand(createTableScript, sqlConnection);
            await sqlCommand.ExecuteNonQueryAsync();

            using var bulkCopy = new SqlBulkCopy(sqlConnection, SqlBulkCopyOptions.TableLock | SqlBulkCopyOptions.KeepIdentity, null)
            {
                DestinationTableName = targetTableName,
            };

            int totalRowsMigrated = 0;

            await foreach (var dataTable in ReadDataFromOracleTable(connection, sourceTableName))
            {
                int rowsInBatch = dataTable.Rows.Count;
                await bulkCopy.WriteToServerAsync(dataTable);

                totalRowsMigrated += rowsInBatch;
            }

            var result = $"Full migration completed successfully for table {sourceTableName} to {targetTableName}. Total rows migrated: {totalRowsMigrated}.";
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
                Message = $"Failed to full migrate table {sourceTableName}."
            }, ex);
            throw;
        }
        finally
        {
            connection.Close();
            await sqlConnection.CloseAsync();
        }
    }

    private async IAsyncEnumerable<DataTable> ReadDataFromOracleTable(OpenAccessConnection connection, string sourceTableName)
    {
        using var command = new OpenAccessCommand($"SELECT * FROM {sourceTableName}", connection);
        using var reader = await command.ExecuteReaderAsync();

        var dataTable = CreateDataTableWithHeader(reader);

        while (await reader.ReadAsync())
        {
            if (dataTable.Rows.Count >= BatchSize)
            {
                yield return dataTable;
                dataTable.Clear();
            }
            await ReadIntoDataTable(reader, dataTable);
        }
        // Yield the remaining rows if any
        if (dataTable.Rows.Count > 0)
        {
            yield return dataTable;
        }
    }

    private static DataTable CreateDataTableWithHeader(DbDataReader reader)
    {
        var table = new DataTable();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            table.Columns.Add(reader.GetName(i), reader.GetFieldType(i));
        }

        return table;
    }

    private static async Task ReadIntoDataTable(DbDataReader reader, DataTable dataTable)
    {
        var row = dataTable.NewRow();
        for (int i = 0; i < reader.FieldCount; i++)
        {
            row[i] = await reader.IsDBNullAsync(i) ? DBNull.Value : reader.GetValue(i);
        }
        dataTable.Rows.Add(row);
    }

    private static string GenerateSqlServerCreateTableScript(DataTable schemaTable, string targetTableName)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"IF OBJECT_ID('{targetTableName}', 'U') IS NOT NULL DROP TABLE {targetTableName};");
        sb.AppendLine($"CREATE TABLE {targetTableName} (");

        foreach (DataRow row in schemaTable.Rows)
        {
            var columnName = row["ColumnName"].ToString();
            var dataType = row["DataType"];
            var isNullable = (bool)row["AllowDBNull"] && columnName != "id";
            var columnSize = (int)row["ColumnSize"];
            var providerType = (int)row["ProviderType"];
            // Enclose column name in square brackets to handle reserved keywords  
            sb.AppendLine($"    [{columnName}] {GetSqlServerDataType(providerType, columnSize)} {(isNullable ? "NULL" : "NOT NULL")},");
        }

        sb.Length--; // Remove the last comma  
        sb.AppendLine(");");

        return sb.ToString();
    }

    private static string GetSqlServerDataType(int dbTypeValue, int columnSize)
    {
        if (!Enum.IsDefined(typeof(OpenAccessDbType), dbTypeValue))
        {
            throw new ArgumentOutOfRangeException(nameof(dbTypeValue), $"Invalid OpenAccessDbType value: {dbTypeValue}");
        }
        var dbType = (OpenAccessDbType)dbTypeValue;
        return dbType switch
        {
            OpenAccessDbType.Char => $"CHAR({columnSize})",
            OpenAccessDbType.VarChar => columnSize > 0 ? $"VARCHAR({columnSize})" : "VARCHAR(MAX)",
            OpenAccessDbType.NChar => $"NCHAR({columnSize})",
            OpenAccessDbType.NVarChar => columnSize > 0 ? $"NVARCHAR({columnSize})" : "NVARCHAR(MAX)",
            OpenAccessDbType.NLVarChar => "NVARCHAR(MAX)",
            OpenAccessDbType.Numeric => "NUMERIC",
            OpenAccessDbType.Decimal => "DECIMAL",
            OpenAccessDbType.Int => "INT",
            OpenAccessDbType.SmallInt => "SMALLINT",
            OpenAccessDbType.BigInt => "BIGINT",
            OpenAccessDbType.Single => "REAL",
            OpenAccessDbType.Float => "FLOAT",
            OpenAccessDbType.Double => "FLOAT",
            OpenAccessDbType.Date => "DATE",
            OpenAccessDbType.Time => "TIME",
            OpenAccessDbType.TimeStamp => "DATETIME",
            OpenAccessDbType.Binary => $"BINARY({columnSize})",
            OpenAccessDbType.VarBinary => columnSize > 0 ? $"VARBINARY({columnSize})" : "VARBINARY(MAX)",
            OpenAccessDbType.LVarBinary => "VARBINARY(MAX)",
            OpenAccessDbType.Blob => "VARBINARY(MAX)",
            OpenAccessDbType.Clob => "NVARCHAR(MAX)",
            OpenAccessDbType.UniqueIdentifier => "UNIQUEIDENTIFIER",
            OpenAccessDbType.Bit => "BIT",
            OpenAccessDbType.Byte => "TINYINT",
            _ => throw new NotSupportedException($"Unsupported data type: {dbType}")
        };
    }
}
