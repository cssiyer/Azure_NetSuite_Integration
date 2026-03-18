using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using PA.EDI.Log;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service.Interfaces;
using System;
using System.Net;
using Newtonsoft.Json;

namespace PA.NS.Intergration
{
    public class ManualRetry
    {
        private readonly ILogger<ManualRetry> _logger;
        private readonly IProcessMessageService _processMessageService; 
        private readonly INetsuiteJSONRepository _netsuiteJSONRepository;
        public ManualRetry(ILogger<ManualRetry> logger, IProcessMessageService processMessageService , INetsuiteJSONRepository netsuiteJSONRepository)
        {
            _logger = logger;
            _processMessageService = processMessageService;
            _netsuiteJSONRepository = netsuiteJSONRepository;
        }

        [Function("ManualRetry")]
        public async Task<HttpResponseData> RunAsync([HttpTrigger(AuthorizationLevel.Anonymous,"put", Route = "Retry")] HttpRequestData req,
            FunctionContext executionContext)
        {

            string id = req.Query["id"];

            if (string.IsNullOrEmpty(id))
            {
                
            }

            // Read the JSON body  
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var guid = Guid.NewGuid().ToString();
            LogHelper.Info($"Request Infomation# Method: ", LogType.Request, guid, requestBody);
            var processResult = await _processMessageService.ProcessMessageAsync(requestBody, guid , true);


            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", "text/plain; charset=utf-8");
            response.WriteString("success");

            return response;
        }

        [Function("GetAllData")]
        public async Task<HttpResponseData> GetAllDataAsync([HttpTrigger(AuthorizationLevel.Function, "get", Route = "GetAllData")] HttpRequestData req)
        {

            try
            {
                // Call the external API to get all data  
                var allData = await _netsuiteJSONRepository.GetAllRecordsAsync();
                var settings = new JsonSerializerSettings
                {
                    StringEscapeHandling = StringEscapeHandling.Default,
                };
                string jsonResponse = JsonConvert.SerializeObject(allData, settings);
                var response = req.CreateResponse(HttpStatusCode.OK);
                response.Headers.Add("Content-Type", "application/json; charset=utf-8");
                response.WriteString(jsonResponse);

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error retrieving data: {ex.Message}");
                var errorResponse = req.CreateResponse(HttpStatusCode.InternalServerError);
                errorResponse.WriteString("An error occurred while retrieving data.");
                return errorResponse;
            }
        }

    }
}
