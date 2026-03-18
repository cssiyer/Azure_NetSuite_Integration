using Microsoft.Data.SqlClient;
using PA.NS.Intergration.Service.Interfaces;
using System.Data;
using System.Text;

namespace PA.NS.Intergration.Service;

public class SalesOrderETLService : BaseTransactionETLService, ISalesOrderETLService
{
    private const string SOTableName = "MasterSalesOrder";
    private const string SOLineTableName = "MasterSalesOrderItem";
    private readonly Dictionary<long, string> _transactionIdsCache = [];

    public async Task ExecuteETLAsync(SqlConnection sqlConnection, Dictionary<string, object> rowDict)
    {
        if (rowDict["PurchaseOrderNumber"] is DBNull)
        {
            rowDict["PurchaseOrderNumber"] = "";
        }
        if (rowDict["tl_PurchaseOrderNumber"] is DBNull)
        {
            rowDict["tl_PurchaseOrderNumber"] = "";
        }

        var lineRowDict = rowDict.Where(x => x.Key.StartsWith("tl_")).ToDictionary();
        var targetLineRow = new Dictionary<string, object>();
        var headerRowDict = rowDict.Where(x => !x.Key.StartsWith("tl_")).ToDictionary();

        if (headerRowDict.TryGetValue("NetSuiteSOHeaderId", out var transactionId) && transactionId is long id)
        {
            var guid = headerRowDict["GUID"].ToString();
            string guidStr;
            if (Guid.TryParse(guid, out Guid result))
            {
                guidStr = result.ToString();
            }
            else
            {
                guidStr = Guid.NewGuid().ToString();
            }

            if (_transactionIdsCache.TryAdd(id, guidStr))
            {
                headerRowDict["GUID"] = _transactionIdsCache[id];
                headerRowDict["TermsBasisDateCode"] = await GetTermsCodeAsync(sqlConnection, headerRowDict["TermsBasisDateCode"]);
                var upsertReturn = await UpsertDataAsync(sqlConnection, SOTableName, headerRowDict) as string;
                if (Guid.TryParse(upsertReturn, out result))
                {
                    _transactionIdsCache[id] = result.ToString();
                }
            }

            foreach (var (key, value) in lineRowDict)
            {
                targetLineRow[key[3..]] = value;
            }
            targetLineRow["GUID"] = _transactionIdsCache[id];
            targetLineRow["IsActive"] = true;
            await UpsertDataAsync(sqlConnection, SOLineTableName, targetLineRow);
        }
    }

    protected override string GenerateUpsertCommand(string tableName, Dictionary<string, object> row)
    {
        var sb = new StringBuilder();
        var andClause = tableName == SOLineTableName
            ? " (GUID = @GUID AND OrderLineNumber = @OrderLineNumber) OR (NetSuiteSOHeaderId = @NetSuiteSOHeaderId AND NetSuiteSOLineId = @NetSuiteSOLineId) "
            : " (GUID = @GUID OR NetSuiteSOHeaderId = @NetSuiteSOHeaderId)";
        sb.AppendLine("BEGIN TRANSACTION");

        if (tableName == SOTableName)
        {
            sb.AppendLine("BEGIN");
            sb.AppendLine($"UPDATE MasterSalesOrderItem SET IsActive = 0 WHERE NetSuiteSOHeaderId = @NetSuiteSOHeaderId OR GUID = @GUID");
            sb.AppendLine("END");
        }
        sb.AppendLine("BEGIN");
        sb.AppendLine($"IF EXISTS (SELECT 1 FROM {tableName} WHERE {andClause})");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"UPDATE {tableName} SET");

        var excludeUpdateArray = new string[] { "GUID", "PurchaseOrderNumber", "OrderLineNumber", "CreatedOn" };
        foreach (var column in row)
        {
            if (!excludeUpdateArray.Contains(column.Key))
            {
                sb.Append($"[{column.Key}] = @{column.Key},");
            }
        }

        sb.Length--; // Remove the last comma
        sb.AppendLine($" OUTPUT INSERTED.GUID WHERE {andClause}");
        sb.AppendLine("END");
        sb.AppendLine("ELSE");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"INSERT INTO {tableName} (");

        foreach (var column in row)
        {
            if (column.Key != "UpdatedOn")
            {
                sb.Append($" [{column.Key}],");
            }
        }

        sb.Length--; // Remove the last comma
        sb.AppendLine("    ) OUTPUT INSERTED.GUID VALUES (");

        foreach (var column in row)
        {
            if (column.Key != "UpdatedOn")
            {
                sb.Append($"@{column.Key},");
            }
        }

        sb.Length--; // Remove the last comma
        sb.AppendLine("    );");
        sb.AppendLine("END");
        sb.AppendLine("END");
        sb.AppendLine("COMMIT TRANSACTION");
        return sb.ToString();
    }
}
