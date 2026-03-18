using System.Text.Json.Serialization;

namespace PA.NS.Intergration.Models;
public class MigrationCustomStatus
{
    [JsonPropertyName("Status")]
    public string? Status { get; set; }

    [JsonPropertyName("SubStatus")]
    public IDictionary<string, string> SubStatus { get; set; } = new Dictionary<string, string>();
}

public enum ActivityStatus
{
    Queued,
    Started,
    Completed,
    Failed
}

public enum OrchestrationStatus
{
    Queued,
    Started,
    Migrating,
    Completed,
    Failed
}
public enum TransactionRecordType
{
    Invoice,
    PurchaseOrder,
    SalesOrder,
    VendorBill,
    VendorCredit,
}