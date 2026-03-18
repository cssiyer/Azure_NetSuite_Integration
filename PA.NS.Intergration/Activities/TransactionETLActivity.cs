using log4net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Data.SqlClient;
using PA.EDI.Log;
using PA.NS.Intergration.Constants;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Service;

namespace PA.NS.Intergration.Activities;
public class TransactionETLActivity
{
    private readonly string _sqlServerConnectionString;
    private readonly ETLServiceLocator _etlServiceLocator;
    private readonly ILog _logger;

    public TransactionETLActivity(ETLServiceLocator etlServiceLocator)
    {
        _logger = LogManager.GetLogger(typeof(IncrementalSyncTableActivity));
        _etlServiceLocator = etlServiceLocator;
        _sqlServerConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString")
            ?? throw new InvalidOperationException("SQL Server connection string is not set.");
    }

    [Function("IncrementalTransactionETLAsync")]
    public async Task<string> IncrementalTransactionETLAsync([ActivityTrigger] TransactionETLRequest parameters, string instanceId, FunctionContext executionContext)
    {
        LogicalThreadContext.Properties["OrchestrationInstanceId"] = instanceId;

        using var sourceConnection = new SqlConnection(_sqlServerConnectionString);
        using var targetConnection = new SqlConnection(_sqlServerConnectionString);
        var recordType = parameters.TransactionRecordType;

        try
        {
            var lastModifiedDateStr = parameters.LastModifiedDate.ToString("MM/dd/yyyy HH:mm:ss");
            await sourceConnection.OpenAsync();
            await targetConnection.OpenAsync();
            var etlService = _etlServiceLocator.GetETLService(recordType.ToString());

            int totalRecordsProcessed = 0;

            // Query data directly from SQL Server
            string query = GenerateDynamicQuery(recordType, lastModifiedDateStr);
            using var command = new SqlCommand(query, sourceConnection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var rowDict = new Dictionary<string, object>();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    rowDict[reader.GetName(i)] = await reader.IsDBNullAsync(i) ? DBNull.Value : reader.GetValue(i);
                }

                await etlService.ExecuteETLAsync(targetConnection, rowDict);
                totalRecordsProcessed++;
            }

            var result = $"Incremental {recordType} ETL completed successfully. Total records upsert: {totalRecordsProcessed}.";
            _logger.Info(new ActionLoggerInfo
            {
                GUID = parameters.CorrelationId,
                Type = LogType.Activity.ToString(),
                Message = result
            });

            return result;
        }
        catch (Exception ex)
        {
            _logger.Error(new ActionLoggerInfo
            {
                GUID = parameters.CorrelationId,
                Type = LogType.Activity.ToString(),
                Message = $"Error occurred during IncrementalETLAsync {recordType}."
            }, ex);
            throw;
        }
        finally
        {
            await sourceConnection.CloseAsync();
            await targetConnection.CloseAsync();
        }
    }

    private static string GenerateDynamicQuery(TransactionRecordType type, string? lastModifiedDateStr = null)
    {
        // Combine the WHERE clause for filtering by last modified date
        var lastModifiedDateFilter = string.IsNullOrWhiteSpace(lastModifiedDateStr) ? string.Empty
            : $"AND t.lastmodifieddate >= '{lastModifiedDateStr}'";

        return type switch
        {
            TransactionRecordType.SalesOrder => string.Format(TransactionETLQueries.SalesOrderQuery, lastModifiedDateFilter),
            TransactionRecordType.PurchaseOrder => string.Format(TransactionETLQueries.PurchaseOrderQuery, lastModifiedDateFilter),
            TransactionRecordType.Invoice => string.Format(TransactionETLQueries.InvoiceQuery, lastModifiedDateFilter),
            TransactionRecordType.VendorBill => string.Format(TransactionETLQueries.VendorBillQuery, lastModifiedDateFilter),
            TransactionRecordType.VendorCredit => string.Format(TransactionETLQueries.VendorCreditQuery, lastModifiedDateFilter),
            _ => string.Empty,
        };
    }
}
