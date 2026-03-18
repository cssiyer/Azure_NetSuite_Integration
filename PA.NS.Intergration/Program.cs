using Azure.Messaging.ServiceBus;
using log4net;
using log4net.Appender;
using log4net.Config;
using Microsoft.ApplicationInsights.Log4NetAppender;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Infra;
using PA.NS.Intergration.Infra.Interfaces;
using PA.NS.Intergration.Repository;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service;
using PA.NS.Intergration.Service.Interfaces;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        string sqlConnectionString = Environment.GetEnvironmentVariable("SqlConnectionString");
        string serviceBusConnectionString = Environment.GetEnvironmentVariable("ServiceBusConnection");


        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();
        services.Configure<LoggerFilterOptions>(options =>
        {
            // The Application Insights SDK adds a default logging filter that instructs ILogger to capture only Warning and more severe logs. Application Insights requires an explicit override.
            // Log levels can also be configured using appsettings.json. For more information, see https://learn.microsoft.com/en-us/azure/azure-monitor/app/worker-service#ilogger-logs
            LoggerFilterRule? toRemove = options.Rules.FirstOrDefault(rule => rule.ProviderName
                == "Microsoft.Extensions.Logging.ApplicationInsights.ApplicationInsightsLoggerProvider");

            if (toRemove is not null)
            {
                options.Rules.Remove(toRemove);
            }
        });
        services.AddSingleton<IProcessMessageRepository>(sp => new ProcessMessageRepository(sqlConnectionString));
        services.AddSingleton<IEntityTypeRepository>(provider =>
        new EntityTypeRepository(
            sqlConnectionString,
            provider.GetRequiredService<ILogger<EntityTypeRepository>>()
        )
    );
        services.AddSingleton<IFieldMappingRepository>(provider =>
                new FieldMappingRepository(
                    sqlConnectionString,
                    provider.GetRequiredService<ILogger<FieldMappingRepository>>()
                )
            );
        services.AddSingleton<IStaticLookupRepository>(provider =>
                new StaticLookupRepository(
                    sqlConnectionString,
                    provider.GetRequiredService<ILogger<StaticLookupRepository>>()
                )
            );
        services.AddSingleton<ITransformationRuleRepository>(provider =>
                new TransformationRuleRepository(
                    sqlConnectionString,
                    provider.GetRequiredService<ILogger<TransformationRuleRepository>>()
                )
            );
        services.AddSingleton<IEntityPersistenceRepository>(provider =>
                new EntityPersistenceRepository(
                    sqlConnectionString,
                    provider.GetRequiredService<ILogger<EntityPersistenceRepository>>()));
        services.AddSingleton<IDynamicLookupRepository>(provider =>
        new DynamicLookupRepository(
            sqlConnectionString,
            provider.GetRequiredService<ILogger<DynamicLookupRepository>>()));
        services.AddSingleton<INetsuiteJSONRepository>(provider =>
        new NetsuiteJSONRepository(
            sqlConnectionString,
            provider.GetRequiredService<ILogger<NetsuiteJSONRepository>>()));
        services.AddSingleton<ICustomerGroupsRepository>(provider =>
            new CustomerGroupsRepository(
                sqlConnectionString,
                provider.GetRequiredService<ILogger<CustomerGroupsRepository>>()));

        services.AddSingleton<IMessageSender, ServiceBusMessageSender>();

        // Register the services  
        services.AddSingleton<IEntityPersistenceService, EntityPersistenceService>();
        services.AddSingleton<IEntityTypeService, EntityTypeService>();
        services.AddSingleton<IJsonTransformationService, JsonTransformationService>();
        services.AddSingleton<IFieldMappingService, FieldMappingService>();
        services.AddSingleton<IProcessMessageService, ProcessMessageService>();
        services.AddSingleton<IHttpHelper, HttpHelper>();
        services.AddSingleton(new ServiceBusClient(serviceBusConnectionString));
        services.AddTransient<ICustomerGroupsETLService, CustomerGroupsETLService>();
        services.AddTransient<IPurchaseOrderETLService, PurchaseOrderETLService>();
        services.AddTransient<ISalesOrderETLService, SalesOrderETLService>();
        services.AddTransient<IInvoiceETLService, InvoiceETLService>();
        services.AddTransient<IVendorBillETLService, VendorBillETLService>();
        services.AddTransient<IVendorCreditETLService, VendorCreditETLService>();
        services.AddSingleton<IConfiguration>(context.Configuration);

        // Register the Service Locator
        services.AddSingleton<ETLServiceLocator>();

        // log4net config

        var currentDirectory = Directory.GetCurrentDirectory();
        var logRepository = LogManager.GetRepository(System.Reflection.Assembly.GetEntryAssembly());
        XmlConfigurator.Configure(logRepository, new FileInfo(Path.Combine(currentDirectory, "log4net.config")));
        if (logRepository != null)
        {
            // application insights
            var instrumentationKey = Environment.GetEnvironmentVariable("AppInsightsInstrumentationKey");
            var appInsightsAppenders = logRepository.GetAppenders().OfType<ApplicationInsightsAppender>();
            foreach (var appInsightsAppender in appInsightsAppenders)
            {
                appInsightsAppender.InstrumentationKey = instrumentationKey;
            }

            // ado net
            var adoNetAppenders = logRepository.GetAppenders().OfType<AdoNetAppender>();
            foreach (var adoNetAppender in adoNetAppenders)
            {
                adoNetAppender.ConnectionString = sqlConnectionString;
                adoNetAppender.ActivateOptions();
            }
        }

    })
    .Build();

host.Run();
