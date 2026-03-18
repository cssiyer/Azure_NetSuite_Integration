using Azure;
using Google.Protobuf.WellKnownTypes;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using NetSuiteIntergration;
using Newtonsoft.Json.Linq;
using PA.EDI.Log;
using PA.NS.Intergration.Infra;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository;
using PA.NS.Intergration.Repository.Interfaces;
using PA.NS.Intergration.Service.Interfaces;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static Grpc.Core.Metadata;

namespace PA.NS.Intergration.Service
{
 
    public class ProcessMessageService: IProcessMessageService
    {
        private readonly IProcessMessageRepository _repository;
        private readonly INetsuiteJSONRepository _netsuiteJSONRepository;
        private readonly ILogger<ProcessMessageService> _logger;
        private readonly IHttpHelper _httpHelper;

        public ProcessMessageService(IProcessMessageRepository repository, ILogger<ProcessMessageService> logger, IHttpHelper httpClient,INetsuiteJSONRepository netsuiteJSONRepository)
        {
            _repository = repository;
            _logger = logger;
            _httpHelper = httpClient;
            _netsuiteJSONRepository = netsuiteJSONRepository;
        }

        public async Task<ProcessResult> ProcessMessageAsync(string messageBody, string guid, bool isManualRetry=false)
        {
            bool passUpdate = false;
            var jsonMessage = JObject.Parse(messageBody);

            int entityTypeId = JsonHelper.GetPropertyValue<int>(jsonMessage, "entityTypeId");  
            string externalId = JsonHelper.GetPropertyValue<string>(jsonMessage, "externalid");
            string identifyKey = JsonHelper.GetPropertyValue<string>(jsonMessage, "identifyKey");

            var errorMessage = string.Empty;
            // Get EntityType info
            var entityType = await _repository.GetEntityTypeAsync(entityTypeId);
            if (entityType == null)
            {
                LogHelper.Error($"EntityType with ID {entityTypeId} not found.", LogType.Exception, guid, null);
                _logger.LogError($"EntityType with ID {entityTypeId} not found.");
                return null;
            }

            // Get record from business table
            var record = await _repository.GetRecordAsync(entityType.DBTableName, identifyKey,entityType.DBTableKey);
            if (record == null)
            {
                LogHelper.Error($"Record with key {identifyKey} not found in table {entityType.DBTableName}.", LogType.Exception, guid, null);
                _logger.LogError($"Record with key {identifyKey} not found in table {entityType.DBTableName}.");
                return null;
            }
            int status = record["Status"] ==null? 0:Convert.ToInt32(record["Status"]);
            int retryCount = record["RetryCount"]==null ? 0:Convert.ToInt32(record["RetryCount"]);
            if (status == 0 && retryCount >= 3 && !isManualRetry)
            {
                LogHelper.Error($"Record has reached maximum retry count. No further action will be taken.", LogType.Exception, guid, null);
                _logger.LogError($"Record has reached maximum retry count. No further action will be taken.");
                return new ProcessResult { Status = status, RetryCount = retryCount };
            }
            try
            {
                //Invoice flow 
                if (entityType.EntityTypeID == 8)
                {
                    passUpdate = true;
                    int id = JsonHelper.GetNestedPropertyValue<int>(jsonMessage, "custbody_pwc_po_number", "id");
                    if (id==0)
                    {
                        LogHelper.Error($"id is not found in invoice flow.", LogType.Exception, guid, null);
                        _logger.LogError($"id is not found in invoice flow.");
                        return null;
                    }
                    else
                    {
                        entityType.NetSuiteURL = string.Format(entityType.NetSuiteURL, id);
                    }
                }
                var response = await CallNetSuiteApiAsync(entityType.NetSuiteURL, messageBody,externalId , passUpdate);
                if (response == null) {

                    errorMessage = "ERROR in sending the request to NetSuite";
                    LogHelper.Error(errorMessage, LogType.Exception, guid, new Exception());
                    _logger.LogError(errorMessage);
                    status = 0;
                    retryCount += 1;
                }
                else
                {
                    LogHelper.Info($"call netsuit api response status:{response.StatusCode} message :{response.Content?.ToString()} ", LogType.Request, guid, response?.ToString());
                    _logger.LogInformation($"call netsuit api response status:{response.StatusCode} message :{response.Content?.ToString()} ");
                    // Update record in business table
                    if (response.IsSuccessStatusCode)
                    {
                        status = 1;
                    }
                    else
                    {
                        LogHelper.Error($"ERROR in sending the request to NetSuite{response.Content?.ToString()}", LogType.Exception, guid, new Exception());
                        _logger.LogError($"ERROR in sending the request to NetSuite{response.Content?.ToString()}");

                        status = 0;
                        retryCount += 1;
                        errorMessage = response.Content?.ToString();
                    }
                }
               
            }
            catch (Exception ex)
            {
                LogHelper.Error($"ERROR in sending the request to NetSuite:{ex.Message.ToString()}", LogType.Exception, guid, ex);
                _logger.LogError($"ERROR in sending the request to NetSuite{ex.Message?.ToString()}");

                status = 0;
                retryCount += 1;
                errorMessage = ex.Message.ToString();
            }           

            await _repository.UpdateRecordAsync(entityType.DBTableName, entityType.DBTableKey, identifyKey, status, retryCount);
            LogHelper.Info($"update database , table name : {entityType.DBTableName} , id : {identifyKey} , status:{status} , retryCount:{retryCount}", LogType.Request, guid, "");
            _logger.LogInformation($"update database , table name : {entityType.DBTableName} , id : {identifyKey} , status:{status} , retryCount:{retryCount}");

            //update the netsuitjson table
            await _netsuiteJSONRepository.UpsertRecordAsync(new NetsuiteJsonRecord() { EntityID = identifyKey,
                EntityType= entityType.DBTableName, IsSuccess= status==0?false:true, Payload= messageBody,
             ExceptionDetails = errorMessage});

            return new ProcessResult { Status = status, RetryCount = retryCount , IdentifyKey = identifyKey , DBTable= entityType.DBTableName ,LogGuid =guid, DBTableKey = entityType.DBTableKey};
        }

      

        private async Task<RestResponse?> CallNetSuiteApiAsync(string url, string messageBody,string externalId ,bool passUpdate)
        {
            return   await _httpHelper.SendHttpRequestAsync(url, messageBody, externalId, passUpdate);
        }

        public async Task<(int?,int?)?> GetStatusForRecord(ProcessResult processResult)
        {
            if (string.IsNullOrEmpty(processResult.DBTable) || string.IsNullOrEmpty(processResult.IdentifyKey)|| string.IsNullOrEmpty(processResult.DBTableKey)) return null;
            var record = await _repository.GetRecordAsync(processResult.DBTable, processResult.IdentifyKey,processResult.DBTableKey);
            if (record == null)
            {
                LogHelper.Error($"Record with key {processResult.IdentifyKey} not found in table {processResult.DBTable}.", LogType.Exception, processResult.LogGuid, null);
                _logger.LogError($"Record with key {processResult.IdentifyKey} not found in table {processResult.DBTable}.");
                return null;
            }
            var status = Convert.ToInt32(record["Status"]);
            var retryCount = Convert.ToInt32(record["RetryCount"]);
            return (status,retryCount);
        }
    }
}
