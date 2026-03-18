using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Xml.Linq;
using Azure.Messaging.ServiceBus;
using log4net;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using PA.NS.Intergration.Authentication;
using PA.NS.Intergration.Infra;
using PA.NS.Intergration.Infra.Interfaces;
using PA.NS.Intergration.Models;
using PA.NS.Intergration.Repository.Parameters;
using PA.NS.Intergration.Service.Interfaces;
using static PA.NS.Intergration.Infra.RequestBodyChecker;

namespace PA.NS.Intergration
{
    public class NetSuiteTransformation
    {
        private readonly ILogger<NetSuiteTransformation> _logger;
        private readonly IMessageSender _messageSender;
        private readonly IEntityTypeService _entityTypeService;
        private readonly IJsonTransformationService _jsonTransformationService;
        private readonly ServiceBusClient _serviceBusClient;

        public NetSuiteTransformation(ILogger<NetSuiteTransformation> logger, IEntityTypeService entityTypeService, IJsonTransformationService jsonTransformationService, ServiceBusClient serviceBusClient, IMessageSender messageSender)
        {
            _logger = logger;
            _messageSender = messageSender;
            _entityTypeService = entityTypeService;
            _jsonTransformationService = jsonTransformationService;
            _serviceBusClient = serviceBusClient;
        }

        /// <summary>  
        /// Processes messages from the Service Bus Topic and identifies the entity type.  
        /// </summary>  
        /// <param name="message">The Service Bus message to process.</param>  
        [Function(nameof(NetSuiteTransformation))]
        public async Task RunAsync(
            [ServiceBusTrigger("%SERVICE_NS_TRANSFORM_BUS_TOPIC_NAME%",
            "%SERVICE_NS_TRANSFORM_BUS_SUBSCRIPTION_NAME%", Connection = "ServiceBusConnection")]
            ServiceBusReceivedMessage message)
        {
            try
            {
                 

                string messageBody = message.Body.ToString();
                _logger.LogInformation($"Received message with Body: {messageBody}");

                EntityDetails? entityDetails = null;
                var isJson = RequestBodyChecker.DetermineBodyFormat(messageBody).Equals(BodyFormat.Json);
                
                if (isJson)
                {
                    entityDetails = await GetJsonObjectAsync(messageBody);
                }
                else
                {
                    // Convert the message to JSON if it's XML and obtain entity details  
                    entityDetails = await ConvertToJsonIfXmlAsync(messageBody);
                }
                entityDetails.IsJson = isJson;

                var transformedJsons = await _jsonTransformationService.ValidateAndTransformJsonArrayAsync(entityDetails, entityDetails.EntityInfo.EntityTypeID);

                foreach (var transformedJson in transformedJsons)
                {
                    Console.WriteLine(transformedJson?.ToJsonString());

                    // Check if messageBody is null, empty, or '{}'  
                    if (string.IsNullOrWhiteSpace(messageBody) || IsEmptyJson(messageBody))
                    {
                        _logger.LogWarning("Message body is empty or contains no meaningful data. No message will be sent.");
                        return;
                    }

                    string topicName = Environment.GetEnvironmentVariable("SERVICE_NS_INTEGRATION_BUS_TOPIC_NAME");

                    if (string.IsNullOrEmpty(topicName))
                    {
                        _logger.LogError("Service Bus topic name is not configured.");
                        return;
                    }

                    transformedJson["entityType"] = entityDetails.EntityInfo.Name;
                    transformedJson["entityTypeId"] = entityDetails.EntityInfo.EntityTypeID;

                    await _messageSender.SendMessageAsync(topicName, transformedJson.ToJsonString());
                    _logger.LogInformation($"Sending to NetSuit with json: {transformedJson.ToJsonString()}");
                    _logger.LogInformation("Message successfully sent to Service Bus topic '{TopicName}'.", topicName);
                }
               
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error processing message: {ex.Message}");
                throw;
            }
        }

        /// <summary>  
        /// Converts the provided XML string to a JSON object with logging and error handling.  
        /// </summary>  
        /// <param name="xmlContent">The XML content as a string.</param>  
        /// <returns>A ConversionResult containing the root element name and the JSON data, or null if conversion fails.</returns>
        private async Task<EntityDetails?> ConvertToJsonIfXmlAsync(string messageBody)
        {
            try
            {
                // Check if the XML content is null or empty  
                if (string.IsNullOrWhiteSpace(messageBody))
                {
                    _logger.LogError("XML content is null or empty.");
                    return null;
                }

                XDocument xDocument;
                try
                {
                    // Parse the XML content into an XDocument  
                    xDocument = XDocument.Parse(messageBody);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to parse XML.");
                    return null;
                }

                // Extract the root element name  
                string? rootElementName = xDocument.Root?.Name.LocalName;
                if (rootElementName == null)
                {
                    _logger.LogError("Root element is missing in the XML.");
                    return null;
                }
                _logger.LogInformation($"Root Element Name: {rootElementName}");

                var entityType = await IdentifyEntityTypeByIdentifyAsync(rootElementName);
                if (entityType == null)
                {
                    _logger.LogWarning("Entity type could not be identified.");
                    return null;
                }
                _logger.LogInformation($"Root Element Name: {rootElementName}");
                // Convert the XML document to a dictionary structure  
                var jsonObject = ConvertXmlToJson(messageBody, entityType.ArrayNodes);

                // Set JSON serialization options  
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true // Format JSON for readability  
                };

                // Serialize the dictionary to a JSON string  
                string jsonString = JsonSerializer.Serialize(jsonObject, options);

                var jsonDoc = JsonDocument.Parse(jsonString);
                _logger.LogInformation("XML successfully converted to JSON.");


                // Return the result as a ConversionResult object  
                return new EntityDetails
                {
                    EntityIdentifier = rootElementName,
                    JsonData = jsonDoc,
                    EntityInfo = entityType
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during XML to JSON conversion.");
                return null;
            }
        }

        private async Task<EntityDetails?> GetJsonObjectAsync(string messageBody)
        {
            try
            {
                // Check if the XML content is null or empty  
                if (string.IsNullOrWhiteSpace(messageBody))
                {
                    _logger.LogError("XML content is null or empty.");
                    return null;
                }

                string identifyValue = string.Empty;
                string masterKeyValue = string.Empty;
                var jsonDoc = JsonDocument.Parse(messageBody);
                JsonElement root = jsonDoc.RootElement;
                // Check if the key "identify" exists in the JSON  
                if (root.TryGetProperty("entityidentifier", out JsonElement identifyElement))
                {
                    // Extract the value of the "identify" key  
                    identifyValue = identifyElement.GetString();
                    Console.WriteLine($"Identify: {identifyValue}");
                }
                else
                {
                    Console.WriteLine("Key 'identify' not found in the JSON.");
                    return null;
                }
                if (root.TryGetProperty("masterkey", out JsonElement masterKey))
                {
                    // Extract the value of the "identify" key  
                    masterKeyValue = masterKey.GetString();
                    Console.WriteLine($"masterKeyValue: {masterKeyValue}");
                }
                else
                {
                    Console.WriteLine("Key 'identify' not found in the JSON.");
                    return null;
                }
                var entityType = await IdentifyEntityTypeByIdentifyAsync(identifyValue);
                if (entityType == null)
                {
                    _logger.LogWarning("Entity type could not be identified.");
                    return null;
                }

                // Return the result as a ConversionResult object  
                return new EntityDetails
                {
                    EntityIdentifier = identifyValue,
                    JsonData = jsonDoc,
                    EntityInfo = entityType,
                    MasterKey = masterKeyValue,
                    NeedUpdate = false
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during XML to JSON conversion.");
                return null;
            }
        }

        public string ConvertXmlToJson(string xmlContent,string arraynodes)
        {
             if (string.IsNullOrWhiteSpace(xmlContent))
            {
                throw new ArgumentException("XML content is null or empty.");
            }

            XDocument xDocument;
            try
            {
                xDocument = XDocument.Parse(xmlContent);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to parse XML.", ex);
            }

            var jsonObject = ConvertXmlElementToDictionaryNEW(xDocument.Root,arraynodes);

            var options = new JsonSerializerOptions
            {
                WriteIndented = true // Format JSON for readability
            };

            return JsonSerializer.Serialize(jsonObject, options);
        }
        private object ConvertXmlElementToDictionaryNEW(XElement element,string arraynodes)
        {
            //var arrynodes = "FunctionalGroup,Order,Address,OrderDetail";
            var children = element.Elements().ToList();

            if (!children.Any())
            {
                return element.Value;
            }
            
            var dict = new Dictionary<string, object>();
            foreach (var child in children)
            {
                var childObject = ConvertXmlElementToDictionaryNEW(child, arraynodes);

                if (dict.ContainsKey(child.Name.LocalName))
                {
                    if (dict[child.Name.LocalName] is List<object> list)
                    {
                        list.Add(childObject);
                    }
                    else
                    {
                        dict[child.Name.LocalName] = new List<object> { dict[child.Name.LocalName], childObject };
                    }
                }
                else
                {

                    if (arraynodes != null && arraynodes.Contains(child.Name.LocalName))
                    {
                        dict[child.Name.LocalName] = new List<object> { childObject };
                    }
                    else
                    {
                        dict[child.Name.LocalName] = childObject;
                    }
                }
            }
            return dict;
        }
        /// <summary>  
        /// Identifies the entity type based on the entity details.  
        /// </summary>  
        /// <param name="entityDetails">The entity details containing identifier and JSON data.</param>  
        /// <returns>The EntityType object if found, otherwise null.</returns>  
        private async Task<EntityType?> IdentifyEntityTypeAsync(EntityDetails entityDetails)
        {
            try
            {
                return await _entityTypeService.GetEntityTypeByIdentifierAsync(entityDetails.EntityIdentifier);
            }
            catch (Exception ex)
            {
                _logger.LogError($"An error occurred while identifying the entity type: {ex.Message}");
                throw;
            }
        }
        private async Task<EntityType?> IdentifyEntityTypeByIdentifyAsync(string EntityIdentifier)
        {
            try
            {
                return await _entityTypeService.GetEntityTypeByIdentifierAsync(EntityIdentifier);
            }
            catch (Exception ex)
            {
                _logger.LogError($"An error occurred while identifying the entity type: {ex.Message}");
                throw;
            }
        }
        /// <summary>  
        /// Recursively converts an XML element and its children to a dictionary.  
        /// </summary>  
        /// <param name="element">The XML element to convert.</param>  
        /// <returns>A dictionary representation of the XML element.</returns>  
        private object ConvertXmlElementToDictionary(XElement element)
        {
            var children = element.Elements().ToList();

            // If the element has no children, return its value  
            if (!children.Any())
            {
                return element.Value;
            }

            var dict = new Dictionary<string, object>();
            foreach (var child in children)
            {
                var childObject = ConvertXmlElementToDictionary(child);

                // Handle multiple elements with the same name by creating a list  
                if (dict.ContainsKey(child.Name.LocalName))
                {
                    if (dict[child.Name.LocalName] is List<object> list)
                    {
                        list.Add(childObject);
                    }
                    else
                    {
                        dict[child.Name.LocalName] = new List<object> { dict[child.Name.LocalName], childObject };
                    }
                }
                else
                {
                    dict[child.Name.LocalName] = childObject;
                }
            }
            return dict;
        }

        /// <summary>  
        /// Checks if the provided JSON string represents an empty JSON object.  
        /// </summary>  
        /// <param name="json">The JSON string to check.</param>  
        /// <returns>True if the JSON is an empty object, otherwise false.</returns> 
        private bool IsEmptyJson(string json)
        {
            try
            {
                using (JsonDocument document = JsonDocument.Parse(json))
                {
                    // Check if the root element is an empty JSON object  
                    return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.GetRawText() == "{}";
                }
            }
            catch (JsonException ex)
            {
                // Log and handle JSON parsing errors  
                _logger.LogError($"JSON parsing error: {ex.Message}");
                // If parsing fails, it's not a valid JSON, so treat it as not empty for this specific check  
                return false;
            }
        }
    }
}
