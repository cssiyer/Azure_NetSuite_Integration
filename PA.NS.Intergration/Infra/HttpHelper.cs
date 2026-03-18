using Microsoft.Extensions.Logging;
using RestSharp.Authenticators.OAuth;
using RestSharp.Authenticators;
using RestSharp;
using PA.NS.Intergration.Authentication;
using System.Text.Json.Nodes;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;


namespace PA.NS.Intergration.Infra
{
    public class HttpHelper:IHttpHelper
    {
        private readonly ILogger<HttpHelper> _logger;

        public HttpHelper(ILogger<HttpHelper> logger)
        {
            _logger = logger;
        }

        public async Task<RestResponse?> SendHttpRequestAsync(Method method, string endpoint, string content)
        {
            RestResponse? response = null;
            var clientHelper = new RestClientHelper(OAuthHelper.baseUrl);
            try
            {
                switch (method)
                {
                    case Method.Post:
                        response = await clientHelper.ExecutePostRequestAsync(endpoint, Method.Post, content);
                        return response;
                    case Method.Get:
                        response = await clientHelper.ExecuteRequestAsync(endpoint, method);
                        return response;
                    default:
                        return response;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception occurred while sending {method} request: {ex.Message} ,{ex.StackTrace}");
                return response;
            }
 

        }
        public async Task<RestResponse?> SendHttpRequestAsync(string endpoint, string content, string externalID,bool passUpdate =false)
        {
            RestResponse? response = null;
            var clientHelper = new RestClientHelper(OAuthHelper.baseUrl);
            var jsonMessage = JObject.Parse(content);
            int entityTypeId = jsonMessage["entityTypeId"].Value<int>();
            try
            {
                if (passUpdate)
                {
                    response = await clientHelper.ExecutePostRequestAsync(endpoint, Method.Post, content);
                    return response;
                }
                // Construct the endpoint to query by external ID  
                string queryEndpoint = $"{endpoint}?q=externalid IS  \"{externalID}\"";
                response = await clientHelper.ExecuteQueryRequestAsync(queryEndpoint);

                // Check if we got a record with an ID  
                if (response.IsSuccessful && response.Content != null)
                {
                    var responseData = JsonConvert.DeserializeObject<dynamic>(response.Content);

                    if (responseData != null && responseData.count > 0 && responseData.items != null)
                    {
                        var id = responseData.items[0]?.id;

                        if (id != null)
                        {
                            
                            //if customers and suppliers , need to remove the address
                            if (entityTypeId ==5 || entityTypeId==6)
                            {
                                // Check if the 'addressBook' property exists
                                if (jsonMessage.ContainsKey("addressBook"))
                                {
                                    // Remove the 'addressBook' property
                                    jsonMessage.Remove("addressBook");
                                    content =  jsonMessage.ToString(Newtonsoft.Json.Formatting.Indented);
                                }
                            }
                            // Record found, perform an update  
                            string updateEndpoint = $"{endpoint}/{id}";

                            response = await clientHelper.ExecutePostRequestAsync(updateEndpoint, Method.Patch, content);
                        }
                        else
                        {
                            //customer is always patch request
                            if (entityTypeId ==5)
                            {
                                return CreateErrorResponse();
                            }
                            // No ID found, create a new record  
                            response = await clientHelper.ExecutePostRequestAsync(endpoint, Method.Post, content);
                        }
                    }
                    else
                    {
                        //customer is always patch request
                        if (entityTypeId == 5)
                        {
                            return CreateErrorResponse();
                        }
                        // No record found, create a new one  
                        response = await clientHelper.ExecutePostRequestAsync(endpoint, Method.Post, content);
                    }
                }
                _logger.LogInformation($"send to netsuite with JSON : {content}");
                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Exception occurred while sending request: {ex.Message}, {ex.StackTrace}");
                return response;
            }
        }

        public RestResponse CreateErrorResponse()
        {
            // Instantiate a new RestResponse object
            var response = new RestResponse
            {
                StatusCode = HttpStatusCode.BadRequest,
                Content = "Can't find customer on Netsuite",
                ErrorMessage = "Can't find customer on Netsuite"
            };

            return response;
        }
    }
}
