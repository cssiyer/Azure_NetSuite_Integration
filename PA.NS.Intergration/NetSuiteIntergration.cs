using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using PA.EDI.Log;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Service.Interfaces;
using System.Text;

namespace PA.NS.Intergration
{
    public class NetSuiteIntergration
    {
        private readonly ILogger<NetSuiteIntergration> _logger;
        private readonly ServiceBusClient _serviceBusClient;
        private readonly IProcessMessageService _processMessageService;

        public NetSuiteIntergration(ILogger<NetSuiteIntergration> logger, ServiceBusClient serviceBusClient, IProcessMessageService processMessageService)
        {
            _logger = logger;
            _serviceBusClient = serviceBusClient;
            _processMessageService = processMessageService;
        }

        [Function(nameof(NetSuiteIntergration))]
        public async Task RunAsync([ServiceBusTrigger("%SERVICE_NS_INTEGRATION_BUS_TOPIC_NAME%", "%SERVICE_NS_INTEGRATION_BUS_SUBSCRIPTION_NAME%", Connection = "ServiceBusConnection")] ServiceBusReceivedMessage message)
        {

            ProcessResult response = new ProcessResult() { Status = 0 };
            var guid = Guid.NewGuid().ToString();
            // Parse the incoming message body
            var messageBody = Encoding.UTF8.GetString(message.Body);
            try
            {
                LogHelper.Info($"Request Infomation# Method: ", LogType.Request, guid, message.Body.ToString());
                response = await _processMessageService.ProcessMessageAsync(messageBody, guid);

            }
            catch (Exception ex)
            {
              
                _logger.LogError($"Exception occurred: {ex.Message}");
                return;
            }
            if (response!=null)
            {
                await CheckAndResendMessageAsync(response, messageBody);
            }
            
        }

        public async Task CheckAndResendMessageAsync(ProcessResult response, string messageBody)
        {
           string maxCountStr = Environment.GetEnvironmentVariable("RETRY_COUNT");
           string waitTimeStr = Environment.GetEnvironmentVariable("RETRY_WAIT_TIME");

           if (!int.TryParse(waitTimeStr, out int waitTimeMinutes))
           {
               waitTimeMinutes = 1; // Default to 5 minutes if the configuration is missing or invalid  
           }
            if (int.TryParse(maxCountStr, out int maxCount))
            {
                if (response.Status == 0 && response.RetryCount < maxCount)
                {
                    try
                    {
                        _logger.LogInformation($"Waiting for {waitTimeMinutes} minutes before retrying...");
                        await Task.Delay(TimeSpan.FromMinutes(waitTimeMinutes));

                        string topicName = Environment.GetEnvironmentVariable("SERVICE_NS_INTEGRATION_BUS_TOPIC_NAME");
                        ServiceBusSender sender = _serviceBusClient.CreateSender(topicName);
                        ServiceBusMessage newMessage = new ServiceBusMessage(messageBody);
                        //check the status of record after delay
                        var resultItem = await _processMessageService.GetStatusForRecord(response);
                        if (resultItem.Value.Item1 == 0 && resultItem.Value.Item2 < maxCount)
                        {
                            await sender.SendMessageAsync(newMessage);
                            _logger.LogInformation($"Message resent to Service Bus topic. Retry attempt: {response.RetryCount}");
                        }
                        
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Exception occurred while resending message: {ex.Message}");
                    }
                }
            }
            else
            {
                _logger.LogError("Invalid RETRY_COUNT environment variable.");
            }
        }
    }
}
