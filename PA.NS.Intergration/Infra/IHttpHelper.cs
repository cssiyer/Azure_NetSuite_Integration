using RestSharp;

namespace PA.NS.Intergration.Infra
{
    public interface IHttpHelper
    {
        Task<RestResponse?> SendHttpRequestAsync(Method method, string endpoint, string content);

        Task<RestResponse?> SendHttpRequestAsync(string endpoint, string content, string externalID,bool passUpdate = false);

    }
}