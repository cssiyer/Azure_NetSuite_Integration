using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PA.NS.Intergration.Infra
{
    public static class JsonHelper
    {
        public static T GetPropertyValue<T>(JObject jsonMessage, string propertyName)
        {
            if (jsonMessage.TryGetValue(propertyName, out JToken propertyValueToken))
            {
                try
                {
                    return propertyValueToken.Value<T>();
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error converting '{propertyName}' to type {typeof(T)}.", ex);
                }
            }
            else
            {
                throw new KeyNotFoundException($"The key '{propertyName}' was not found in the JSON message.");
            }
        }

        public static T GetNestedPropertyValue<T>(JObject jsonMessage, params string[] propertyPath)
        {
            JToken currentToken = jsonMessage;

            foreach (var property in propertyPath)
            {
                if (currentToken is JObject currentObject && currentObject.TryGetValue(property, out currentToken))
                {
                    continue;
                }
                else
                {
                    throw new KeyNotFoundException($"The key '{property}' was not found in the JSON message.");
                }
            }

            try
            {
                return currentToken.Value<T>();
            }
            catch (Exception ex)
            {
                throw new Exception($"Error converting '{propertyPath[^1]}' to type {typeof(T)}.", ex);
            }
        }
    }
}
