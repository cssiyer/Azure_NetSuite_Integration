namespace PA.NS.Intergration.Models
{
    public record IncrementalMigrationRequest(DateTime? LastModifiedDate);
    public record IncrementalSyncTablesRequest(IEnumerable<string> Tables, DateTime? LastModifiedDate);

    public record ETLRequest(string CorrelationId, DateTime LastModifiedDate);
    public record TransactionETLRequest(TransactionRecordType TransactionRecordType, string CorrelationId, DateTime LastModifiedDate)
        : ETLRequest(CorrelationId, LastModifiedDate);

    public record FullSyncTableRequest(string TableName, string CorrelationId);
    public record IncrementalSyncTableRequest(string TableName, string CorrelationId, DateTime LastModifiedDate)
        : FullSyncTableRequest(TableName, CorrelationId);
}
