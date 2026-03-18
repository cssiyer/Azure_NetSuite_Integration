using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace PA.NS.Intergration.Infra
{
    public class RequestBodyChecker
    {
        public enum BodyFormat
        {
            Xml,
            Json,
            Unknown
        }

        public static BodyFormat DetermineBodyFormat(string requestBody)
        {
            // Try to parse as JSON  
            if (IsJson(requestBody))
            {
                return BodyFormat.Json;
            }

            // Try to parse as XML  
            if (IsXml(requestBody))
            {
                return BodyFormat.Xml;
            }

            // If neither parsing succeeded, return Unknown  
            return BodyFormat.Unknown;
        }

        private static bool IsJson(string input)
        {
            input = input.Trim();
            if ((input.StartsWith("{") && input.EndsWith("}")) || // Object  
                (input.StartsWith("[") && input.EndsWith("]")))   // Array  
            {
                try
                {
                    JToken.Parse(input);
                    return true;
                }
                catch (JsonReaderException)
                {
                    return false;
                }
            }
            return false;
        }

        private static bool IsXml(string input)
        {
            try
            {
                var xmlDocument = new XmlDocument();
                xmlDocument.LoadXml(input);
                return true;
            }
            catch (XmlException)
            {
                return false;
            }
        }
    }
}
