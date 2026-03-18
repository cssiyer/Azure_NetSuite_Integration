using System;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Xml;
using Newtonsoft.Json;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;

namespace pa
{
    public class PA_XMLTransformer
    {
        private readonly ILogger<PA_XMLTransformer> _logger;

        public PA_XMLTransformer(ILogger<PA_XMLTransformer> logger)
        {
            _logger = logger;
        }

        [Function(nameof(PA_XMLTransformer))]
        public async Task Run(
            [ServiceBusTrigger("%ServiceBusTopicName%", "%ServiceBusSubscriptionName%", Connection = "ServiceBusConnectionString")]
            ServiceBusReceivedMessage message,
            ServiceBusMessageActions messageActions)
        {
            _logger.LogInformation("Message Body: {body}", message.Body);
            
            try
            {
 
                string messageGuid = Guid.NewGuid().ToString();
                _logger.LogInformation("Generated GUID: {guid}", messageGuid);
                
                string xmlString = message.Body.ToString();

                string intermediateJson = ConvertXmlToJson(xmlString);
                _logger.LogInformation("Intermediate JSON: {json}", intermediateJson);

                string mappedJson = MapToTargetJsonFormat(intermediateJson, messageGuid);
                _logger.LogInformation("Mapped JSON: {json}", mappedJson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message");
            }
        }
        
        private string ConvertXmlToJson(string xml)
        {

            if (xml.StartsWith("<?xml"))
            {
                int endPos = xml.IndexOf("?>");
                if (endPos > 0)
                {
                    xml = xml.Substring(endPos + 2);
                }
            }

            XmlDocument doc = new XmlDocument();
            doc.LoadXml(xml);
            
            string jsonText = JsonConvert.SerializeXmlNode(doc, Newtonsoft.Json.Formatting.Indented, true);

            if (jsonText.StartsWith("{\"?xml\":"))
            {
                int firstBraceIndex = jsonText.IndexOf('{', 1);
                if (firstBraceIndex > 0)
                {
                    jsonText = jsonText.Substring(firstBraceIndex);
                }
            }
            
            return jsonText;
        }
        
        private string MapToTargetJsonFormat(string intermediateJson, string guid)
{
    try
    {

        JObject sourceObj = JObject.Parse(intermediateJson);
        JObject targetObj = new JObject();
        JObject x12code = new JObject();
        x12code["GUID"] = guid;
        x12code["AuthorizationInformationQualifier"] = sourceObj.Value<string>("AuthorizationInformationQualifier") ?? "";
        x12code["AuthorizationInformation"] = sourceObj.Value<string>("AuthorizationInformation") ?? "";
        x12code["SecurityInformationQualifier"] = sourceObj.Value<string>("SecurityInformationQualifier") ?? "";
        x12code["SecurityInformation"] = sourceObj.Value<string>("SecurityInformation") ?? "";
        x12code["IDQualifier"] = sourceObj.Value<string>("IDQualifier") ?? "";
        x12code["ReceiverID"] = sourceObj.Value<string>("ReceiverID") ?? "";
        x12code["Date"] = sourceObj.Value<string>("Date") ?? "";
        x12code["ControlStandardsID"] = sourceObj.Value<string>("ControlStandardsID") ?? "";
        x12code["ControlVersion"] = sourceObj.Value<string>("ControlVersion") ?? "";
        x12code["ControlNumber"] = sourceObj.Value<string>("ControlNumber") ?? "";
        x12code["AcknowledgementRequested"] = sourceObj.Value<string>("AcknowledgementRequested") ?? "";
        x12code["UsageIndicator"] = sourceObj.Value<string>("UsageIndicator") ?? "";
        x12code["GroupsCount"] = null;
        x12code["TrailerControlNumber"] = "";
        JObject functionalGroup = (JObject)sourceObj["Groups"]["FunctionalGroup"];
        x12code["FunctionalIdentifierCode"] = functionalGroup.Value<string>("FunctionalIdentifierCode") ?? "";
        x12code["ApplicationSenderCode"] = functionalGroup.Value<string>("ApplicationSenderCode") ?? "";
        x12code["ApplicationReceiverCode"] = functionalGroup.Value<string>("ApplicationReceiverCode") ?? "";
        x12code["GroupControlNumber"] = functionalGroup.Value<string>("GroupControlNumber") ?? "";
        x12code["AgencyCode"] = functionalGroup.Value<string>("AgencyCode") ?? "";
        x12code["Version"] = functionalGroup.Value<string>("Version") ?? "";
        x12code["TransactionsCount"] = null;
        x12code["GroupTrailerControlNumber"] = "";
        targetObj["x12code"] = x12code;
        JArray addressArray = new JArray();
        
            var addresses = sourceObj["Groups"]["FunctionalGroup"]["Orders"]["Order"]["Addresses"]["Address"];

            foreach (var address in addresses)
                {
                    JObject addressObj = new JObject();
                    addressObj["GUID"] = guid;
                    
                    foreach (var property in ((JObject)address).Properties())
                    {
                        addressObj[property.Name] = property.Value;
                    }
                    
                    addressArray.Add(addressObj);
                }
            
        targetObj["Address"] = addressArray;
        JArray OrderDetailArray = new JArray();
        var orderdetails = sourceObj["Groups"]["FunctionalGroup"]["Orders"]["Order"]["Items"]["OrderDetail"];
            foreach (var orderdetail in orderdetails)
                {
                    JObject orderdetailObj = new JObject();
                    orderdetailObj["GUID"] = guid; 
                    
                    foreach (var property in ((JObject)orderdetail).Properties())
                    {
                        orderdetailObj[property.Name] = property.Value;
                    }
                    
                    OrderDetailArray.Add(orderdetailObj);
                }  
        targetObj["OrderDetail"] = OrderDetailArray;
        JObject Order = new JObject();
        Order = sourceObj["Groups"]["FunctionalGroup"]["Orders"]["Order"] as JObject;
        Order["GUID"]= guid;
        Order.Remove("Addresses");
        Order.Remove("Items");
        targetObj["Order"] = Order;
        return targetObj.ToString(Newtonsoft.Json.Formatting.Indented);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error mapping to target JSON format");
        JObject defaultObj = new JObject();
        defaultObj["GUID"] = guid;
        return defaultObj.ToString(Newtonsoft.Json.Formatting.Indented);
    }
}
}
}
