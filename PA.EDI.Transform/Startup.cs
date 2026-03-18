using Microsoft.EntityFrameworkCore;
using PA.EDI.Repository;
using System;
using Microsoft.Azure.Functions.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using log4net.Config;
using log4net;
using System.IO;
using log4net.Appender;
using System.Linq;
using Microsoft.Azure.WebJobs.Host.Bindings;
using Microsoft.Extensions.Options;
using Microsoft.ApplicationInsights.Log4NetAppender;

[assembly: FunctionsStartup(typeof(PA.EDI.Transform.Startup))]
namespace PA.EDI.Transform
{
    public class Startup : FunctionsStartup
    {
        public override void Configure(IFunctionsHostBuilder builder)
        {
            // get sql database connection
            string connectionString = Environment.GetEnvironmentVariable("ConnectionStrings:SqlDatabaseConnectionString");
            if (string.IsNullOrEmpty(connectionString))
            {
                connectionString = Environment.GetEnvironmentVariable("SqlDatabaseConnectionString");
            }
            builder.Services.AddDbContext<PADbContext>(options => options.UseSqlServer(connectionString));

            // log4net config
            var executionContextOptions = builder.Services.BuildServiceProvider().GetService<IOptions<ExecutionContextOptions>>().Value;
            var currentDirectory = executionContextOptions.AppDirectory;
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
                    adoNetAppender.ConnectionString = connectionString;
                    adoNetAppender.ActivateOptions();
                }
            }

            // injection service
            //builder.Services.AddScoped<ITrailLogRepository, TrailLogRepository>();
        }
    }
}
