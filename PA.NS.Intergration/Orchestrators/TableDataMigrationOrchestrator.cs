using log4net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;
using PA.EDI.Log;
using PA.NS.Intergration.Activities;
using PA.NS.Intergration.Models;

namespace PA.NS.Intergration.Orchestrators;

public class TableDataMigrationOrchestrator
{
    private readonly ILog _logger = LogManager.GetLogger(typeof(TableDataMigrationOrchestrator));

    [Function(nameof(FullTableDataMigrationOrchestration))]
    public async Task FullTableDataMigrationOrchestration([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var correlationId = context.NewGuid().ToString();
        if (!context.IsReplaying)
        {
            LogicalThreadContext.Properties["OrchestrationInstanceId"] = context.InstanceId;
            _logger.Info(new ActionLoggerInfo
            {
                GUID = correlationId,
                Type = LogType.Orchestrator.ToString(),
                Message = $"Starting {context.InstanceId}..."
            });
        }
        var tables = context.GetInput<string[]>() ?? throw new InvalidOperationException();
        var overallStatus = InitializeCustomStatus(tables);
        context.SetCustomStatus(overallStatus);

        var parallelTasks = new List<Task<string>>();
        foreach (var tableName in tables)
        {
            parallelTasks.Add(context.CallActivityAsync<string>(nameof(FullTableDataMigrationActivity.MigrateTableAsync),
                new FullSyncTableRequest(tableName, correlationId)));
        }

        await ManageParallelTasks(context, overallStatus, parallelTasks, tables);

        if (!context.IsReplaying)
        {
            _logger.Info(new ActionLoggerInfo
            {
                GUID = correlationId,
                Type = LogType.Orchestrator.ToString(),
                Message = $"Finished {context.InstanceId}."
            });
        }
    }

    [Function(nameof(IncrementalMigrateTransactionOrchestration))]
    public async Task IncrementalMigrateTransactionOrchestration([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var correlationId = context.NewGuid().ToString();

        if (!context.IsReplaying)
        {
            LogicalThreadContext.Properties["OrchestrationInstanceId"] = context.InstanceId;
            _logger.Info(new ActionLoggerInfo
            {
                GUID = correlationId,
                Type = LogType.Orchestrator.ToString(),
                Message = $"Starting {context.InstanceId}..."
            });
        }
        // Retrieve configuration and input
        int interval = GetEnvironmentVariableOrDefault("IncrementalMigrationInterval", 30);
        var orchestratorStartTime = context.CurrentUtcDateTime;
        var request = context.GetInput<IncrementalSyncTablesRequest>() ?? throw new InvalidDataException("Invalid input for IncrementalSyncTablesRequest.");
        var lastModifiedDate = request.LastModifiedDate ?? orchestratorStartTime;
        var tables = request.Tables ?? throw new InvalidDataException("The table to be incrementally migrated is empty.");
        DateTime nextRun = orchestratorStartTime.AddMinutes(interval);

        // Initialize statuses
        var incrementalSyncStatus = InitializeCustomStatus(tables);
        var transactionETLStatus = InitializeCustomStatus(GetTransactionRecordTypes());
        var overallStatus = new Dictionary<string, MigrationCustomStatus>
            {
                { "IncrementalSyncTables", incrementalSyncStatus },
                { "TransactionETLProcess", transactionETLStatus },
            };
        context.SetCustomStatus(overallStatus);

        // Process incremental sync for tables
        await ProcessIncrementalSync(context, incrementalSyncStatus, tables, lastModifiedDate, correlationId);

        // Process ETL for transactions
        await ProcessTransactionETL(context, transactionETLStatus, lastModifiedDate, correlationId);

        // Schedule next run if applicable
        if (nextRun > context.CurrentUtcDateTime)
        {
            if (!context.IsReplaying)
            {
                _logger.Info(new ActionLoggerInfo
                {
                    GUID = correlationId,
                    Type = LogType.Orchestrator.ToString(),
                    Message = $"Finished {context.InstanceId}, Scheduling next run at {nextRun}."
                });
            }

            await context.CreateTimer(nextRun, CancellationToken.None);
        }

        // Continue orchestration with updated input
        context.ContinueAsNew(new IncrementalSyncTablesRequest(tables, orchestratorStartTime));
    }

    [Function(nameof(CurrencyRateETLOrchestration))]
    public async Task CurrencyRateETLOrchestration([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var correlationId = context.NewGuid().ToString();

        if (!context.IsReplaying)
        {
            LogicalThreadContext.Properties["OrchestrationInstanceId"] = context.InstanceId;
            _logger.Info(new ActionLoggerInfo
            {
                GUID = correlationId,
                Type = LogType.Orchestrator.ToString(),
                Message = $"Starting {context.InstanceId}..."
            });
        }
        int interval = GetEnvironmentVariableOrDefault("CurrencyRateETLIntervalHour", 12);

        var orchestratorStartTime = context.CurrentUtcDateTime;
        var lastModifiedDate = context.GetInput<IncrementalMigrationRequest>()?.LastModifiedDate ?? orchestratorStartTime;
        DateTime nextRun = orchestratorStartTime.AddHours(interval);

        var activityNames = new string[] { "CurrencyRate ETL" };
        var overallStatus = InitializeCustomStatus(activityNames);
        context.SetCustomStatus(overallStatus);
        var parallelTasks = new List<Task<string>>
            {
                context.CallActivityAsync<string>(nameof(CurrencyRateETLActivity.CurrencyRateETLAsync),
                    new ETLRequest(correlationId, lastModifiedDate)),
            };

        await ManageParallelTasks(context, overallStatus, parallelTasks, activityNames);

        if (nextRun > context.CurrentUtcDateTime)
        {
            if (!context.IsReplaying)
            {
                _logger.Info(new ActionLoggerInfo
                {
                    GUID = correlationId,
                    Type = LogType.Orchestrator.ToString(),
                    Message = $"Finished {context.InstanceId}, Scheduling next run at {nextRun}."
                });
            }
            await context.CreateTimer(nextRun, CancellationToken.None);
        }

        context.ContinueAsNew(new IncrementalMigrationRequest(orchestratorStartTime));
    }

    [Function(nameof(FullETLOrchestration))]
    public async Task FullETLOrchestration([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var correlationId = context.NewGuid().ToString();

        if (!context.IsReplaying)
        {
            LogicalThreadContext.Properties["OrchestrationInstanceId"] = context.InstanceId;

            _logger.Info(new ActionLoggerInfo
            {
                GUID = correlationId,
                Type = LogType.Orchestrator.ToString(),
                Message = $"Starting {context.InstanceId}..."
            });
        }

        var orchestratorStartTime = context.CurrentUtcDateTime;
        var lastModifiedDate = context.GetInput<IncrementalMigrationRequest>()?.LastModifiedDate ?? orchestratorStartTime;
        var transactionETLStatus = InitializeCustomStatus(GetTransactionRecordTypes());
        context.SetCustomStatus(transactionETLStatus);

        await ProcessTransactionETL(context, transactionETLStatus, lastModifiedDate, correlationId);

        if (!context.IsReplaying)
        {
            _logger.Info(new ActionLoggerInfo
            {
                GUID = correlationId,
                Type = LogType.Orchestrator.ToString(),
                Message = $"Finished {context.InstanceId}."
            });
        }
    }

    private int GetEnvironmentVariableOrDefault(string variableName, int defaultValue)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(variableName), out int result) ? result : defaultValue;
    }

    private string[] GetTransactionRecordTypes()
    {
        return Enum.GetNames(typeof(TransactionRecordType));
    }

    private async Task ProcessIncrementalSync(
        TaskOrchestrationContext context,
        MigrationCustomStatus status,
        IEnumerable<string> tables,
        DateTime lastModifiedDate,
        string correlationId)
    {
        var parallelTasks = tables.Select(tableName =>
            context.CallActivityAsync<string>(
                nameof(IncrementalSyncTableActivity.IncrementalSyncTableAsync),
                new IncrementalSyncTableRequest(tableName, correlationId, lastModifiedDate))
        ).ToList();

        await ManageParallelTasks(context, status, parallelTasks, tables.ToArray());
    }

    private async Task ProcessTransactionETL(
        TaskOrchestrationContext context,
        MigrationCustomStatus status,
        DateTime lastModifiedDate,
        string correlationId)
    {
        var transactionTasks = Enum.GetValues<TransactionRecordType>().Select(recordType =>
            context.CallActivityAsync<string>(
                nameof(TransactionETLActivity.IncrementalTransactionETLAsync),
                new TransactionETLRequest(recordType, correlationId, lastModifiedDate))
        ).ToList();

        await ManageParallelTasks(context, status, transactionTasks, GetTransactionRecordTypes());
    }

    private MigrationCustomStatus InitializeCustomStatus(IEnumerable<string> activities) =>
        new()
        {
            Status = OrchestrationStatus.Queued.ToString(),
            SubStatus = activities.ToDictionary(activity => activity, _ => ActivityStatus.Queued.ToString())
        };

    private void UpdateActivityStatus(MigrationCustomStatus status, string activity, ActivityStatus activityStatus, string result) =>
        status.SubStatus[activity] = $"Status: {activityStatus}. Result: {result}";

    private async Task ManageParallelTasks(
        TaskOrchestrationContext context,
        MigrationCustomStatus status,
        List<Task<string>> tasks,
        string[] activityNames)
    {
        status.Status = OrchestrationStatus.Started.ToString();
        foreach (var (key, value) in status.SubStatus)
        {
            status.SubStatus[key] = ActivityStatus.Started.ToString();
        }

        var completedTaskCount = 0;
        var failedTaskExceptions = new List<Exception>();

        while (completedTaskCount < tasks.Count)
        {
            Task<string> completedTask = await Task.WhenAny(tasks.Where(x => !x.IsCompleted));
            var completedTaskIndex = tasks.FindIndex(t => ReferenceEquals(t, completedTask));
            var completedTaskName = activityNames[completedTaskIndex];

            try
            {
                var result = await completedTask;
                UpdateActivityStatus(status, completedTaskName, ActivityStatus.Completed, result);
            }
            catch (Exception ex)
            {
                failedTaskExceptions.Add(ex);
                UpdateActivityStatus(status, completedTaskName, ActivityStatus.Failed, ex.Message);
            }

            completedTaskCount++;
        }

        HandleTaskCompletion(context, status, failedTaskExceptions);
    }

    private void HandleTaskCompletion(TaskOrchestrationContext context, MigrationCustomStatus status, List<Exception> exceptions)
    {
        if (exceptions.Count > 0)
        {
            status.Status = OrchestrationStatus.Failed.ToString();

            throw new AggregateException(exceptions);
        }

        status.Status = OrchestrationStatus.Completed.ToString();
    }
}
