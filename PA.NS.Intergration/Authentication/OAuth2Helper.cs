using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using static Google.Protobuf.WellKnownTypes.Field.Types;

namespace PA.NS.Intergration.Authentication
{
    public class OAuth2Helper
    {
        private readonly string _scope = "rest_webservices";
        private readonly string _aud;
        private readonly string _tokenUrl;
        private readonly string _issuer;
        private readonly string _kid;
        private readonly string _privateKeyPem;

        public OAuth2Helper()
        {
            _aud = Environment.GetEnvironmentVariable("AUD");
            _tokenUrl = _aud;
            _issuer = Environment.GetEnvironmentVariable("ISSUER");
            _kid = Environment.GetEnvironmentVariable("KID");

            _privateKeyPem = Environment.GetEnvironmentVariable("AUTH_KEY")?.Trim()
                .Replace("-----BEGIN PRIVATE KEY-----", string.Empty)
                .Replace("-----END PRIVATE KEY-----", string.Empty)
                .Trim();

            if (_privateKeyPem == null)
            {
                throw new ArgumentNullException("AUTH_KEY environment variable is not set.");
            }
        }

        public string GetAccessToken()
        {
            var jwt = GetJwtToken();
            var accessToken = GetNetsuiteJwtAccessToken(signedJWTAssertion: jwt);
            return accessToken;
        }

        private string GetNetsuiteJwtAccessToken(string signedJWTAssertion)
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.Clear();

            var requestParams = new Dictionary<string, string>
        {
            {"grant_type", "client_credentials"},
            {"client_assertion_type", "urn:ietf:params:oauth:client-assertion-type:jwt-bearer"},
            {"client_assertion", signedJWTAssertion}
        };

            using var content = new FormUrlEncodedContent(requestParams);
            try
            {
                var response = httpClient.PostAsync(_tokenUrl, content).Result;
                var responseContent = response.Content.ReadAsStringAsync().Result;
                return responseContent;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error: {ex.Message}");
                throw;
            }
        }

        //private string GetJwtToken()
        //{
        //    const string scopeClaim = "rest_webservices";
        //    byte[] privateKeyRaw = Convert.FromBase64String(_privateKeyPem);

        //    using var rsa = RSA.Create();
        //    rsa.ImportPkcs8PrivateKey(new ReadOnlySpan<byte>(privateKeyRaw), out _);
        //    var rsaSecurityKey = new RsaSecurityKey(rsa);

        //    var signingCreds = new SigningCredentials(rsaSecurityKey, SecurityAlgorithms.RsaSha256)
        //    {
        //        Key = { KeyId = _kid },
        //        CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false }

        //    };

        //    var now = DateTime.UtcNow;
        //    var handler = new JsonWebTokenHandler();

        //    var token = handler.CreateToken(new SecurityTokenDescriptor
        //    {
        //        Issuer = _issuer,
        //        Audience = _aud,
        //        Expires = now.AddMinutes(5),
        //        IssuedAt = now,
        //        Claims = new Dictionary<string, object> { { "scope", new[] { scopeClaim } } },
        //        SigningCredentials = signingCreds
        //    });

        //    return token;
        //}



        private static string Base64UrlEncode(byte[] bytes)
        {
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private string GetJwtToken()
        {
            const string keyBeginMarker = "-----BEGIN PRIVATE KEY-----";
            const string keyEndMarker = "-----END PRIVATE KEY-----";
            const string scopeClaim = "rest_webservices";

            try
            {
                // Retrieve and clean up the private key
                string privateKeyPem = _privateKeyPem;

                if (privateKeyPem == null)
                {
                    throw new ArgumentNullException("AUTH_KEY environment variable is not set.");
                }

                byte[] privateKeyRaw = Convert.FromBase64String(privateKeyPem);

                // Create an RSA instance and import the private key
                using RSA rsa = RSA.Create();
                rsa.ImportPkcs8PrivateKey(new ReadOnlySpan<byte>(privateKeyRaw), out _);

                // Construct the JWT header
                var header = new Dictionary<string, object>
                {
            { "alg", "PS256" },
            { "typ", "JWT" },
            { "kid", _kid }
        };
                string headerJson = JsonConvert.SerializeObject(header);
                string headerBase64Url = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));

                // Construct the JWT payload
                var now = DateTimeOffset.UtcNow;
                var payload = new Dictionary<string, object>
        {
            { "iss", _issuer },
            { "aud", _aud },
            { "exp", now.AddMinutes(15).ToUnixTimeSeconds() },
            { "iat", now.ToUnixTimeSeconds() },
            { "scope", new[] { scopeClaim, "rest_webservices" } }
        };
                string payloadJson = JsonConvert.SerializeObject(payload);
                string payloadBase64Url = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));

                // Combine the header and payload
                string message = $"{headerBase64Url}.{payloadBase64Url}";

                // Hash the message
                byte[] messageBytes = Encoding.UTF8.GetBytes(message);
                byte[] hash = SHA256.HashData(messageBytes);

                // Sign the hash using RSA-PSS padding
                byte[] signature = rsa.SignHash(hash, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
                string signatureBase64Url = Base64UrlEncode(signature);

                // Assemble the JWT
                string jwt = $"{message}.{signatureBase64Url}";

                return jwt;
            }
            catch (FileNotFoundException fnfEx)
            {
                Console.WriteLine($"Private key file not found: {fnfEx.Message}");
                throw;
            }
            catch (CryptographicException cryptoEx)
            {
                Console.WriteLine($"Error in cryptographic operations: {cryptoEx.Message}");
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"An error occurred while generating the JWT: {ex.Message}");
                throw;
            }
        }
    }
}
