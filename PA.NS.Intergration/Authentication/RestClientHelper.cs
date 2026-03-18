using Grpc.Core;
using Newtonsoft.Json.Linq;
using PA.EDI.Log;
using PA.NS.Intergration.Models;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Authentication
{
    public class RestClientHelper
    {
        private readonly RestClient _client;

        public RestClientHelper(string baseUrl)
        {
            _client = new RestClient(baseUrl);
        }

        public async Task<RestResponse?> ExecuteRequestAsync(string endpoint, Method method)
        {
            var request = new RestRequest(endpoint, method);
            var oauthHeader = OAuthHelper.GenerateOAuthHeader(endpoint, method.ToString());
            request.AddHeader("Authorization", oauthHeader);

            return await _client.ExecuteAsync(request);
        }

        public async Task<RestResponse?> ExecutePostRequestAsync(string endpoint, Method method, string jsonBody)
        {
            var request = new RestRequest(endpoint, method);
            var oauth2Helper = new OAuth2Helper();
            var tokenResponse = oauth2Helper.GetAccessToken();

            // Parse the JSON response to extract the access_token
            var tokenJson = JObject.Parse(tokenResponse);
            var accessToken = tokenJson["access_token"]?.ToString();
 
            if (string.IsNullOrEmpty(accessToken))
            {
                throw new Exception("Access token is missing in the response.");
            }
            request.AddHeader("Authorization", $"Bearer {accessToken}");
            request.AddHeader("Content-Type", "application/json");
            request.AddParameter("application/json", jsonBody, ParameterType.RequestBody);

            return await _client.ExecuteAsync(request);
        }
        public async Task<RestResponse?> ExecuteQueryRequestAsync(string endpoint)
        {
            var request = new RestRequest(endpoint, Method.Get);
            var oauth2Helper = new OAuth2Helper();
            var tokenResponse = oauth2Helper.GetAccessToken();

            // Parse the JSON response to extract the access_token
            var tokenJson = JObject.Parse(tokenResponse);
            var accessToken = tokenJson["access_token"]?.ToString();


            if (string.IsNullOrEmpty(accessToken))
            {
                throw new Exception("Access token is missing in the response.");
            }
            request.AddHeader("Authorization", $"Bearer {accessToken}");


            return await _client.ExecuteAsync(request);
        }
        public async Task<RestResponse?> ExecuteRequestWithOAUTH1Async(string endpoint, Method method, string jsonBody)
        {
            var request = new RestRequest(endpoint, method);
            var oauthHeader = OAuthHelper.GenerateOAuthHeader(endpoint, method.ToString());
            //var tokenResponse = OAuth2Helper.GetAccessToken();

            // Parse the JSON response to extract the access_token
            //var tokenJson = JObject.Parse(tokenResponse);
 
            request.AddHeader("Authorization", oauthHeader);
            request.AddHeader("Content-Type", "application/json");
            request.AddParameter("application/json", jsonBody, ParameterType.RequestBody);

            return await _client.ExecuteAsync(request);
        }

        
    }
}
