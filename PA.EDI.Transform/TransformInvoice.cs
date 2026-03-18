using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Azure.Storage.Blobs;
using PA.EDI.Model;
using Microsoft.Azure.ServiceBus;
using System.Text;
using System.Xml.Serialization;

namespace PA.EDI.Transform
{
    public static class TransformInvoice
    {
        [FunctionName("Invoice810")]
        public static async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)] HttpRequest req,
            ILogger log)
        {
            string ediXML = string.Empty;
            var grammar = EdiGrammar.NewX12();
            var interchange = default(Invoice810);

            //initial storage client
            BlobServiceClient blobServiceClient = new BlobServiceClient(Environment.GetEnvironmentVariable("StorageConnectionString"));
            BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(Environment.GetEnvironmentVariable("ContainerName"));
            BlobClient blobClient = containerClient.GetBlobClient("810_IN.edi");

            //get EDI file from blob
            if (await blobClient.ExistsAsync())
            {
                var response = await blobClient.DownloadAsync();
                interchange = new EdiSerializer().Deserialize<Invoice810>(new StreamReader(response.Value.Content), grammar);

                //convert to xml
                XmlSerializer xmlSerializer = new XmlSerializer(typeof(Invoice810));
                using (StringWriter textWriter = new StringWriter())
                {
                    xmlSerializer.Serialize(textWriter, interchange);
                    ediXML = textWriter.ToString();
                }
            }

            //initial service bus client
            var queueClient = new QueueClient(Environment.GetEnvironmentVariable("ServiceBusConnectionString"), Environment.GetEnvironmentVariable("QueueName"));
            var message = new Message(Encoding.UTF8.GetBytes(ediXML));
            queueClient.SendAsync(message).GetAwaiter().GetResult();
            await queueClient.CloseAsync();

            string responseMessage = string.IsNullOrEmpty(ediXML)
                ? "The EDI file can't be converted to XML successfully."
                : "Message sent to the queue successfully";

            return new OkObjectResult(responseMessage);
        }
    }
}
