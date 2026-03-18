using Microsoft.Data.SqlClient;
using PA.NS.Intergration.Service.Interfaces;
using System.Data;
using System.Text;

namespace PA.NS.Intergration.Service;

public class VendorCreditETLService : BaseTransactionETLService, IVendorCreditETLService
{
    private const string VCTableName = "MasterVendorCreditHeader";
    private const string VCLineTableName = "MasterVendorCreditLine";
    private readonly HashSet<long> _transactionIdsCache = [];

    public async Task ExecuteETLAsync(SqlConnection sqlConnection, Dictionary<string, object> rowDict)
    {
        var lineRowDict = rowDict.Where(x => x.Key.StartsWith("tl_")).ToDictionary();
        var targetLineRow = new Dictionary<string, object>();
        var headerRowDict = rowDict.Where(x => !x.Key.StartsWith("tl_")).ToDictionary();
        if (headerRowDict.TryGetValue("NetSuiteVCHeaderId", out var transactionId) && transactionId is long id && _transactionIdsCache.Add(id))
        {
            headerRowDict["Terms"] = await GetTermsCodeAsync(sqlConnection, headerRowDict["Terms"]);
            await UpsertDataAsync(sqlConnection, VCTableName, headerRowDict);
        }

        foreach (var (key, value) in lineRowDict)
        {
            targetLineRow[key[3..]] = value;
        }

        targetLineRow["IsActive"] = true;
        await UpsertDataAsync(sqlConnection, VCLineTableName, targetLineRow);
    }

    protected override string GenerateUpsertCommand(string tableName, Dictionary<string, object> row)
    {
        var sb = new StringBuilder();
        var andClause = tableName == VCLineTableName
            ? " NetSuiteVCHeaderId = @NetSuiteVCHeaderId AND NetSuiteVCLineId = @NetSuiteVCLineId"
            : "NetSuiteVCHeaderId = @NetSuiteVCHeaderId";
        sb.AppendLine("BEGIN TRANSACTION");
        if (tableName == VCTableName)
        {
            sb.AppendLine("BEGIN");
            sb.AppendLine($"UPDATE {VCLineTableName} SET IsActive = 0 WHERE NetSuiteVCHeaderId = @NetSuiteVCHeaderId");
            sb.AppendLine("END");
        }
        sb.AppendLine("BEGIN");
        sb.AppendLine($"IF EXISTS (SELECT 1 FROM {tableName} WHERE {andClause})");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"UPDATE {tableName} SET");

        var excludeUpdateArray = new string[] { "NetSuiteVCHeaderId", "NetSuiteVCLineId", "CreatedOn" };
        foreach (var column in row)
        {
            if (!excludeUpdateArray.Contains(column.Key))
            {
                sb.Append($"[{column.Key}] = @{column.Key},");
            }
        }

        sb.Length--; // Remove the last comma
        sb.AppendLine($"    WHERE {andClause};");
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
        sb.AppendLine("    ) VALUES (");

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
