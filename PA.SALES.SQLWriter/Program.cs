using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Azure.Messaging.ServiceBus;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();


// builder.Services.AddSingleton(serviceProvider =>
// {
//     var connectionString = builder.Configuration["ServiceBusConnectionString"];
//     return new ServiceBusClient(connectionString);
// });


var app = builder.Build();
app.Run();
