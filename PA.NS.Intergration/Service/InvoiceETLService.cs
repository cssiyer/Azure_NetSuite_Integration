using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Constants;
using PA.NS.Intergration.Service.Interfaces;
using System.Text;

namespace PA.NS.Intergration.Service;

public class InvoiceETLService : BaseTransactionETLService, IInvoiceETLService
{
    private const string InvoiceTableName = "MasterInvoice";
    private readonly HashSet<long> _transactionIdsCache = [];

    public async Task ExecuteETLAsync(SqlConnection sqlConnection, Dictionary<string, object> rowDict)
    {
        var invoiceRow = new Dictionary<string, object>();
        invoiceRow["GUID"] = Guid.NewGuid().ToString();
        invoiceRow["InvoiceNumber"] = rowDict["InvoiceNumber"].ToString();
        invoiceRow["SupplierNumber"] = rowDict["SupplierNumber"].ToString();
        invoiceRow["DSSIPurchaseOrderID"] = rowDict["DSSIPurchaseOrderID"].ToString();
        invoiceRow["RecordType"] = "EDI";
        invoiceRow["TransactionType"] = "";
        invoiceRow["CustomerOrderID"] = rowDict["CustomerOrderID"].ToString();
        invoiceRow["InvoiceAmount"] = rowDict["InvoiceAmount"].ToString();
        invoiceRow["ShippedQuantity"] = rowDict["ShippedQuantity"].ToString();
        invoiceRow["TransactionCost"] = "";
        invoiceRow["DSSIItemNumber"] = rowDict["DSSIItemNumber"].ToString();
        invoiceRow["CurrencyCode"] = rowDict["CurrencyCode"].ToString();
        invoiceRow["InvoiceDate"] = rowDict["InvoiceDate"].ToString();
        invoiceRow["ShippingDate"] = rowDict["ShippingDate"].ToString();
        invoiceRow["VATTaxAmount"] = "";
        invoiceRow["VATRegistrationNumber"] = "";
        invoiceRow["CoverageAmount"] = "";
        invoiceRow["OriginalInvoiceNumber"] = rowDict["OriginalInvoiceNumber"].ToString();
        invoiceRow["ExternalPurchaseOrderID"] = rowDict["ExternalPurchaseOrderID"].ToString();
        invoiceRow["Status"] = 1;
        invoiceRow["RetryCount"] = 0;
        invoiceRow["CompanyNumber"] = rowDict["CompanyNumber"];
        invoiceRow["NetSuiteInvoiceHeaderId"] = rowDict["NetSuiteInvoiceHeaderId"];
        invoiceRow["NetSuiteInvoiceLineId"] = rowDict["NetSuiteInvoiceLineId"];
        invoiceRow["IsActive"] = true;

        if (rowDict.TryGetValue("NetSuiteInvoiceHeaderId", out var transactionId) && transactionId is long id && _transactionIdsCache.Add(id))
        {
            using var command = new SqlCommand(TransactionETLQueries.InactiveInvoiceItems, sqlConnection);
            command.Parameters.AddWithValue($"@NetSuiteInvoiceHeaderId", id);
            await command.ExecuteNonQueryAsync();
        }

        await UpsertDataAsync(sqlConnection, InvoiceTableName, invoiceRow);
    }

    protected override string GenerateUpsertCommand(string tableName, Dictionary<string, object> row)
    {
        var sb = new StringBuilder();
        var andClause = "NetSuiteInvoiceHeaderId = @NetSuiteInvoiceHeaderId AND NetSuiteInvoiceLineId = @NetSuiteInvoiceLineId";
        sb.AppendLine("BEGIN TRANSACTION");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"IF EXISTS (SELECT 1 FROM {tableName} WHERE {andClause})");
        sb.AppendLine("BEGIN");
        sb.AppendLine($"UPDATE {tableName} SET");
        var excludeUpdateArray = new string[] { "GUID", "InvoiceNumber", "NetSuiteInvoiceHeaderId", "NetSuiteInvoiceLineId", "CreatedOn" };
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
