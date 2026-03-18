using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Infra.Interfaces;
using PA.NS.Intergration.Repository.Parameters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Infra
{
    public class ServiceBusMessageSender : IMessageSender
    {
        private readonly ServiceBusClient _serviceBusClient;
        private readonly ILogger<ServiceBusMessageSender> _logger;

        public ServiceBusMessageSender(ServiceBusClient serviceBusClient, ILogger<ServiceBusMessageSender> logger)
        {
            _serviceBusClient = serviceBusClient;
            _logger = logger;
        }

        public async Task SendMessageAsync(string topicName, string messageBody)
        {
            try
            {
                ServiceBusSender sender = _serviceBusClient.CreateSender(topicName);
                ServiceBusMessage newMessage = new(messageBody);
                await sender.SendMessageAsync(newMessage);
                _logger.LogInformation("Message sent to Service Bus topic '{TopicName}'.", topicName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception occurred while sending message to topic '{TopicName}': {Message}", topicName, ex.Message);
            }
        }
    }
}
