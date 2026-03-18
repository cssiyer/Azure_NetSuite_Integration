using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.DurableTask;
using Microsoft.DurableTask.Client;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Orchestrators;
using System.Net;

namespace PA.NS.Intergration.Triggers;

public class TableDataMigrationHttpTrigger
{
    [Function(nameof(TriggerFullTableMigration))]
    public Task<HttpResponseData> TriggerFullTableMigration(
    [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
    [DurableClient] DurableTaskClient client,
    FunctionContext executionContext) =>
    HandleMigrationWithRequestBodyAsync<string[]>(req, client, executionContext, nameof(TriggerFullTableMigration),
        nameof(TableDataMigrationOrchestrator.FullTableDataMigrationOrchestration));

    [Function(nameof(TriggerIncrementalTableMigration))]
    public Task<HttpResponseData> TriggerIncrementalTableMigration(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        FunctionContext executionContext) =>
        HandleMigrationWithRequestBodyAsync<IncrementalSyncTablesRequest>(req, client, executionContext, nameof(TriggerIncrementalTableMigration),
            nameof(TableDataMigrationOrchestrator.IncrementalMigrateTransactionOrchestration));

    [Function(nameof(TriggerCurrencyRateETL))]
    public Task<HttpResponseData> TriggerCurrencyRateETL(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        FunctionContext executionContext) =>
        HandleMigrationWithRequestBodyAsync<IncrementalMigrationRequest>(req, client, executionContext, nameof(TriggerCurrencyRateETL),
            nameof(TableDataMigrationOrchestrator.CurrencyRateETLOrchestration));

    [Function(nameof(TriggerFullETL))]
    public Task<HttpResponseData> TriggerFullETL(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post")] HttpRequestData req,
        [DurableClient] DurableTaskClient client,
        FunctionContext executionContext) =>
        HandleMigrationWithRequestBodyAsync<IncrementalMigrationRequest>(req, client, executionContext, nameof(TriggerFullETL),
            nameof(TableDataMigrationOrchestrator.FullETLOrchestration));

    private async Task<HttpResponseData> HandleMigrationAsync(
        HttpRequestData req,
        DurableTaskClient client,
        FunctionContext executionContext,
        string instanceId,
        string orchestrationName,
        object? input = null)
    {
        var instance = await client.GetInstanceAsync(instanceId, true);

        if (instance == null
            || instance.RuntimeStatus == OrchestrationRuntimeStatus.Completed
            || instance.RuntimeStatus == OrchestrationRuntimeStatus.Failed
            || instance.RuntimeStatus == OrchestrationRuntimeStatus.Terminated)
        {
            await client.PurgeInstanceAsync(instanceId);

            var options = new StartOrchestrationOptions { InstanceId = instanceId };
            await client.ScheduleNewOrchestrationInstanceAsync(orchestrationName, input, options);
            return await client.CreateCheckStatusResponseAsync(req, instanceId);
        }

        return await client.CreateCheckStatusResponseAsync(req, instanceId);
    }

    private async Task<HttpResponseData> HandleMigrationWithRequestBodyAsync<T>(
        HttpRequestData req,
        DurableTaskClient client,
        FunctionContext executionContext,
        string instanceId,
        string orchestrationName)
    {
        T requestBody;
        try
        {
            requestBody = await req.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Invalid request payload.");
        }
        catch (Exception ex)
        {
            var badRequestResponse = req.CreateResponse(HttpStatusCode.BadRequest);
            await badRequestResponse.WriteStringAsync("Invalid request payload.");
            return badRequestResponse;
        }

        return await HandleMigrationAsync(req, client, executionContext, instanceId, orchestrationName, requestBody);
    }
}
