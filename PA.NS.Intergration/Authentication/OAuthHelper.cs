using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web;

namespace PA.NS.Intergration.Authentication
{
    public static class OAuthHelper
    {
        //private static readonly string consumerKey = "b54d841439aba2d3e1ac33c1289928e3bffd4502783f83cacc07cdc826b14b11";
        //private static readonly string consumerSecret = "19591c0456784e3a9912626a57227a746658d885ef235f4f4197080354a305a8";
        //private static readonly string accessToken = "9d8ce36f1ebd94af345699dba739f2e218371d5565c9986fea7b6e67b5b1a21f";
        //private static readonly string tokenSecret = "cfadc3ab4cd0037f0fcf0d4ecb9cb898ec713ec108423c713ac9c3e31a7ab705";
        //private static readonly string realm = "5077574_SB2";
        //public static readonly string baseUrl = "https://5077574-sb2.suitetalk.api.netsuite.com";

        private static readonly string consumerKey = "704e1cf7ed9d092d092c9aa107103a42cb0e433784615a40c8ac893cb3099fee";
        private static readonly string consumerSecret = "656454aa71a873d8af1d4522db27ff31451d48a621e7bcea076a893fc4cb4f42";
        private static readonly string accessToken = "f275aed270a8c2310c37a6047a502c656b693a8bc26f1069febdf96fb09d3195";
        private static readonly string tokenSecret = "710a8d3aa97c9a5c3479924efc1188f0c9244e5c2acba7c0049b58d0ba355aee";
        private static readonly string realm = "11325644_SB2";
        public static readonly string baseUrl = "https://11325644-sb2.suitetalk.api.netsuite.com";

        public static string GenerateOAuthHeader(string endpoint, string method)
        {
            var oauthNonce = new Random().Next(123400, 9999999).ToString();
            var oauthTimestamp = ((int)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds).ToString();

            var parameters = new SortedDictionary<string, string>
        {
            { "oauth_consumer_key", consumerKey },
            { "oauth_nonce", oauthNonce },
            { "oauth_signature_method", "HMAC-SHA256" },
            { "oauth_timestamp", oauthTimestamp },
            { "oauth_token", accessToken },
            { "oauth_version", "1.0" }
        };

            var url = baseUrl + endpoint;
            var baseString = $"{method.ToUpper()}&{Uri.EscapeDataString(url)}&{Uri.EscapeDataString(string.Join("&", parameters.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}")))}";

            var signingKey = $"{Uri.EscapeDataString(consumerSecret)}&{Uri.EscapeDataString(tokenSecret)}";
            var hasher = new HMACSHA256(Encoding.ASCII.GetBytes(signingKey));
            var oauthSignature = Convert.ToBase64String(hasher.ComputeHash(Encoding.ASCII.GetBytes(baseString)));

            parameters.Add("oauth_signature", oauthSignature);

            var header = $"OAuth realm=\"{realm}\", " + string.Join(", ", parameters.Select(kvp => $"{kvp.Key}=\"{Uri.EscapeDataString(kvp.Value)}\""));

            return header;
        }

        public static string GenerateOAuthHeader(string endpoint, string method, IDictionary<string, string> additionalParams = null)
        {
            var oauthNonce = new Random().Next(123400, 9999999).ToString();
            var oauthTimestamp = ((int)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds).ToString();

            var parameters = new SortedDictionary<string, string>
    {
        { "oauth_consumer_key", consumerKey },
        { "oauth_nonce", oauthNonce },
        { "oauth_signature_method", "HMAC-SHA256" },
        { "oauth_timestamp", oauthTimestamp },
        { "oauth_token", accessToken },
        { "oauth_version", "1.0" }
    };

            // Add any additional parameters (e.g., query parameters for GET requests)  
            if (additionalParams != null)
            {
                foreach (var param in additionalParams)
                {
                    parameters[param.Key] = param.Value;
                }
            }

            var uri = new Uri(baseUrl + endpoint);
            var queryParams = HttpUtility.ParseQueryString(uri.Query);

            // Add query parameters from the URL to the parameters dictionary  
            foreach (string key in queryParams)
            {
                if (!string.IsNullOrEmpty(key))
                {
                    parameters[key] = queryParams[key];
                }
            }

            var baseString = $"{method.ToUpper()}&{Uri.EscapeDataString(uri.GetLeftPart(UriPartial.Path))}&{Uri.EscapeDataString(string.Join("&", parameters.Select(kvp => $"{Uri.EscapeDataString(kvp.Key)}={Uri.EscapeDataString(kvp.Value)}")))}";

            var signingKey = $"{Uri.EscapeDataString(consumerSecret)}&{Uri.EscapeDataString(tokenSecret)}";
            var hasher = new HMACSHA256(Encoding.ASCII.GetBytes(signingKey));
            var oauthSignature = Convert.ToBase64String(hasher.ComputeHash(Encoding.ASCII.GetBytes(baseString)));

            parameters.Add("oauth_signature", oauthSignature);

            var header = "OAuth " + string.Join(", ", parameters.Select(kvp => $"{kvp.Key}=\"{Uri.EscapeDataString(kvp.Value)}\""));

            return header;
        }
    }
}
