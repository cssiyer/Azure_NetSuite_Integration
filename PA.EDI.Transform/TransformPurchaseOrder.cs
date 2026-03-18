using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using Azure.Storage.Blobs;
using Microsoft.Azure.ServiceBus;
using Microsoft.AspNetCore.Http.Extensions;
using log4net;
using System.Globalization;
using PA.EDI.Model;
using PA.EDI.Repository;
using PA.EDI.Log;
using static PA.EDI.Model.PurchaseOrder850;
using Address = PA.EDI.Model.PurchaseOrder850.Address;
using System.Threading;
using Extrinsic = PA.EDI.Model.PurchaseOrder850.Extrinsic;
using Contact = PA.EDI.Model.PurchaseOrder850.Contact;

namespace PA.EDI.Transform
{
    public class TransformPurchaseOrder
    {
        [FunctionName("PurchaseOrder850")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)] HttpRequest req)
        {
            LogHelper.Logger = LogManager.GetLogger(typeof(TransformPurchaseOrder));
            string storageConnectionString = Environment.GetEnvironmentVariable("StorageConnectionString");
            string containerName = Environment.GetEnvironmentVariable("ContainerName");
            string serviceBusConnectionString = Environment.GetEnvironmentVariable("ServiceBusConnectionString");
            string topicName = Environment.GetEnvironmentVariable("TopicName");
            List<string> msgs = new List<string>();
            string responseMessage = string.Empty;
            string ediXML = string.Empty;
            var grammar = EdiGrammar.NewX12();
            var interchange = new PurchaseOrder850();
            var blobFileName = string.Empty;
            var guid = Guid.NewGuid().ToString();

            try
            {
                //initial storage client for blob
                BlobServiceClient blobServiceClient = new BlobServiceClient(storageConnectionString);
                BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
                var blobs = containerClient.GetBlobs();
                foreach (var blob in blobs) 
                {
                    blobFileName = blob.Name;
                    BlobClient blobClient = containerClient.GetBlobClient(blobFileName);
                    guid = blobFileName;
                    //add log
                    LogHelper.Info($"Request Infomation# Method: {req.Method}; URL: {req.GetDisplayUrl()}", LogType.Request, guid, req.Body.ToString());

                    if (blobFileName.EndsWith("edi"))
                    {
                        //get EDI file from blob
                        if (await blobClient.ExistsAsync())
                        {
                            var response = await blobClient.DownloadAsync();
                            string sourceContent = string.Empty;
                            using (StreamReader reader = new StreamReader(response.Value.Content, Encoding.UTF8))
                            {
                                sourceContent = reader.ReadToEnd();
                                LogHelper.Info($"Load source edi file {blobFileName} from container: {containerName} successfully.", LogType.Request, guid, sourceContent);
                            }

                            //convert to xml
                            XmlSerializer xmlSerializer = new XmlSerializer(typeof(PurchaseOrder850));
                            using (StringWriter textWriter = new StringWriter())
                            {
                                using (TextReader textReader = new StringReader(sourceContent))
                                {
                                    interchange = new EdiSerializer().Deserialize<PurchaseOrder850>(textReader, grammar);
                                }
                                xmlSerializer.Serialize(textWriter, interchange);
                                ediXML = textWriter.ToString();
                            }
                        }
                    }
                    else if (blobFileName.EndsWith("xml"))
                    {
                        //get xml file from blob
                        if (await blobClient.ExistsAsync())
                        {
                            var response = await blobClient.DownloadAsync();
                            string sourceContent = string.Empty;
                            using (StreamReader reader = new StreamReader(response.Value.Content, Encoding.UTF8))
                            {
                                sourceContent = reader.ReadToEnd();
                                LogHelper.Info($"Load source XML file {blobFileName} from container: {containerName} successfully.", LogType.Request, guid, sourceContent);
                            }

                            // serializer order request xml to entity
                            XmlSerializer serializer = new XmlSerializer(typeof(OrderRequestXML));
                            using (TextReader textReader = new StringReader(sourceContent))
                            {
                                OrderRequestXML orderRequestXML = (OrderRequestXML)serializer.Deserialize(textReader);
                                // mapping OrderRequestXML to PurchaseOrder850
                                interchange = convertOrderRequestXMLToPurchaseOrder850(orderRequestXML);
                            }

                            // convert to eid xml
                            XmlSerializer xmlSerializer = new XmlSerializer(typeof(PurchaseOrder850));
                            using (StringWriter textWriter = new StringWriter())
                            {
                                xmlSerializer.Serialize(textWriter, interchange);
                                ediXML = textWriter.ToString();
                            }
                        }
                    }
                    else if (blobFileName.EndsWith("txt"))
                    {
                        // get flat file
                        if (await blobClient.ExistsAsync())
                        {
                            var response = await blobClient.DownloadAsync();
                            string sourceContent = string.Empty;
                            using (StreamReader reader = new StreamReader(response.Value.Content, Encoding.UTF8))
                            {
                                sourceContent = reader.ReadToEnd();
                                LogHelper.Info($"Load source flat file {blobFileName} from container: {containerName} successfully.", LogType.Request, guid, sourceContent);
                            }

                            // mapping OrderRequestXML to PurchaseOrder850
                            interchange = convertOrderRequestFlatToPurchaseOrder850(sourceContent);

                            // convert to edi xml
                            XmlSerializer xmlSerializer = new XmlSerializer(typeof(PurchaseOrder850));
                            using (StringWriter textWriter = new StringWriter())
                            {
                                xmlSerializer.Serialize(textWriter, interchange);
                                ediXML = textWriter.ToString();
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(ediXML))
                    {
                        //add log
                        LogHelper.Info($"Converted to XML successfully. (XML length: {ediXML.Length})", LogType.Response, guid, ediXML);
                        //initial service bus client
                        var topicClient = new TopicClient(serviceBusConnectionString, topicName);
                        var message = new Message(Encoding.UTF8.GetBytes(ediXML));
                        topicClient.SendAsync(message).GetAwaiter().GetResult();
                        await topicClient.CloseAsync();

                        //add log
                        LogHelper.Info($"Sent the message (Message size: {message.Size}) to service bus topic: {topicName}", LogType.Response, guid);
                    }
                    else
                    {
                        //add log
                        LogHelper.Info($"Converted to EDI XML fail.", LogType.Response, guid, ediXML);
                        msgs.Add($"{blobFileName} converted to EDI XML fail.");
                    }
                }

                responseMessage = msgs.Count > 0
                    ? $"The source file transforms result: {string.Join(";", msgs)}."
                    : "All messages sent to the queue successfully.";
            }
            catch (Exception ex)
            {
                //add log
                LogHelper.Error($"Error: {ex.Message}", LogType.Exception, guid, ex);
            }
            return new OkObjectResult(responseMessage);
        }

        private PurchaseOrder850 convertOrderRequestXMLToPurchaseOrder850(OrderRequestXML orderRequestXML) 
        {
            PurchaseOrder850 purchaseOrder850 = new PurchaseOrder850();

            //ISA and IEA
            List<FunctionalGroup> groups = new List<FunctionalGroup>();
            FunctionalGroup group = new FunctionalGroup();
            List<Order> orders = new List<Order>();
            Order order = new Order();
            List<OrderDetail> orderDetails = new List<OrderDetail>();
            List<Address> addresses = new List<Address>();
            foreach (ItemOut itemOut in orderRequestXML.Request.OrderRequest.ItemOut) 
            {
                OrderDetail orderDetail = new OrderDetail();
                orderDetail.OrderLineNumber = itemOut.LineNumber;
                orderDetail.QuantityOrdered = Convert.ToDecimal(itemOut.Quantity);
                orderDetail.UnitOfMeasurement = itemOut.ItemDetail.UnitOfMeasure;
                orderDetail.UnitPrice = Convert.ToDecimal(itemOut.ItemDetail.UnitPrice.Money.Value);
                orderDetail.BuyersPartNoQualifier = "BP";
                orderDetail.BuyersPartNo = itemOut.ItemID.SupplierPartID;
                orderDetail.VendorsPartNoQualifier = "VP";
                orderDetail.VendorsPartNo = itemOut.ItemDetail.ManufacturerPartID;
                orderDetail.ProductDescriptionCode = "F";// Free-text
                orderDetail.ProductDescription = itemOut.ItemDetail.Description;
                orderDetail.DeliveryRequestedDate = new DTM()
                {
                    DateTimeQualifier = "002", //Delivery Requested
                    Date = DateTime.ParseExact(itemOut.RequestedDeliveryDate, "yyyyMMdd", CultureInfo.InvariantCulture)
                };
                orderDetail.ManufacturerPartID = itemOut.ItemDetail.ManufacturerPartID;
                orderDetail.UnitPriceCurrency = itemOut.ItemDetail.UnitPrice.Money.Currency;
                List<Extrinsic> extrinsicProducts = new List<Extrinsic>();
                foreach (var extrinsic in itemOut.Extrinsics) 
                {
                    extrinsicProducts.Add(new Extrinsic() {
                        ExtrinsicName = extrinsic.Name,
                        ExtrinsicValue = extrinsic.Value,
                    });
                }
                orderDetail.ExtrinsicProducts = extrinsicProducts;

                orderDetail.TaxCurrency = orderRequestXML.Request.OrderRequest.ItemOut[0].Tax.Money.Currency;
                orderDetail.TaxValue = orderRequestXML.Request.OrderRequest.ItemOut[0].Tax.Money.Value;
                orderDetail.TaxDescription = orderRequestXML.Request.OrderRequest.ItemOut[0].Tax.Description;
                orderDetail.SupplierIDDomain = orderRequestXML.Request.OrderRequest.ItemOut[0].SupplierID.Domain;
                orderDetail.SupplierIDValue = orderRequestXML.Request.OrderRequest.ItemOut[0].SupplierID.Value;
                orderDetail.ItemIDSupplierPartID = orderRequestXML.Request.OrderRequest.ItemOut[0].ItemID.SupplierPartID;
                List<Extrinsic> extrinsicPrices = new List<Extrinsic>();
                foreach (var extrinsic in orderRequestXML.Request.OrderRequest.ItemOut[0].Extrinsics)
                {
                    extrinsicPrices.Add(new Extrinsic()
                    {
                        ExtrinsicName = extrinsic.Name,
                        ExtrinsicValue = extrinsic.Value,
                    });
                }
                orderDetail.ExtrinsicPrices = extrinsicPrices;
                orderDetails.Add(orderDetail);
            }

            // for bill to
            Address addressBT = new Address();
            addressBT.AddressCode = "BT"; //Bill To
            addressBT.AddressName = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.Name;
            addressBT.CountryCode = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.Country.Value;
            addressBT.StateOrProvinceCode = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.Country.Value;
            addressBT.CityName = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.City;
            addressBT.PostalCode = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.PostalCode;

            addressBT.Name = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.Name;
            addressBT.Street = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.Street;
            addressBT.IdentificationCode = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.Country.IsoCountryCode;
            addressBT.ExtrinsicName = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.Extrinsic.Name;
            addressBT.ExtrinsicValue = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.PostalAddress.Extrinsic.Value;
            addressBT.EmailName = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.Email.Name;
            addressBT.EmailValue = orderRequestXML.Request.OrderRequest.OrderRequestHeader.BillTo.Address.Email.Value;
            addresses.Add(addressBT);

            // for ship to
            if (orderRequestXML.Request.OrderRequest.ItemOut.Count > 0)
            {
                Address addressST = new Address();
                addressST.AddressCode = "ST"; //Ship To
                addressST.AddressName = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.Name;
                addressST.CountryCode = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.Country.Value;
                addressST.StateOrProvinceCode = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.State;
                addressST.CityName = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.City;
                addressST.PostalCode = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.PostalCode;

                addressST.Name = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.Name;
                addressST.Street = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.Street;
                addressST.IsoCountryCode = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.Country.IsoCountryCode;
                addressST.ExtrinsicName = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.Extrinsic.Name;
                addressST.ExtrinsicValue = orderRequestXML.Request.OrderRequest.ItemOut[0].ShipTo.Address.PostalAddress.Extrinsic.Value;
                addresses.Add(addressST);
            }

            order.Addresses = addresses;
            order.Items = orderDetails;

            order.TransactionSetCode = "850";
            order.PurchaseOrderTypeCode = orderRequestXML.Request.OrderRequest.OrderRequestHeader.OrderType;
            order.PurchaseOrderNumber = orderRequestXML.Request.OrderRequest.OrderRequestHeader.OrderID;
            order.PurchaseOrderDate = orderRequestXML.Request.OrderRequest.OrderRequestHeader.OrderDate;
            order.TermsTypeCode = orderRequestXML.Request.OrderRequest.OrderRequestHeader.TermsOfDelivery.TermsOfDeliveryCode.Text;
            order.TermsDiscountPercent = orderRequestXML.Request.OrderRequest.OrderRequestHeader.PaymentTerm.Discount.DiscountPercent.Percent;
            order.TermsNetDays = orderRequestXML.Request.OrderRequest.OrderRequestHeader.PaymentTerm.PayInNumberOfDays;
            order.TotalTransactionAmount = orderRequestXML.Request.OrderRequest.OrderRequestHeader.Total.Money.Value;
            order.TotalTransactionAmountCurrency = orderRequestXML.Request.OrderRequest.OrderRequestHeader.Total.Money.Currency;

            order.TermDiscountPercentValue = orderRequestXML.Request.OrderRequest.OrderRequestHeader.PaymentTerm.Discount.DiscountPercent.Value;
            List<Contact> contacts = new List<Contact>();
            foreach (var contact in orderRequestXML.Request.OrderRequest.OrderRequestHeader.Contacts) 
            {
                contacts.Add(new Contact() {
                    ContactRole = contact.Role,
                    ContactName = contact.Name,
                    ContactEmail = contact.Email,
                    ContactPhoneTelNumberIsoCountryCode = contact.Phone != null ? contact.Phone.TelephoneNumber.CountryCode.IsoCountryCode : string.Empty,
                });
            }
            order.Contacts = contacts;
            order.TermsDeliveryCodeValue = orderRequestXML.Request.OrderRequest.OrderRequestHeader.TermsOfDelivery.TermsOfDeliveryCode.Value;
            order.TermsDeliveryCodeText = orderRequestXML.Request.OrderRequest.OrderRequestHeader.TermsOfDelivery.TermsOfDeliveryCode.Text;
            order.CommentValue = orderRequestXML.Request.OrderRequest.OrderRequestHeader.TermsOfDelivery.Comments.Value;
            order.CommentType = orderRequestXML.Request.OrderRequest.OrderRequestHeader.TermsOfDelivery.Comments.Type;

            List<Extrinsic> extrinsics = new List<Extrinsic>();
            foreach (var extrinsic in orderRequestXML.Request.OrderRequest.OrderRequestHeader.Extrinsics)
            {
                extrinsics.Add(new Extrinsic()
                {
                    ExtrinsicName = extrinsic.Name,
                    ExtrinsicValue = extrinsic.Value,
                });
            }
            order.Extrinsics = extrinsics;

            orders.Add(order);
            group.Orders = orders;
            group.FunctionalIdentifierCode = "PO"; //Purchase Order
            group.ApplicationSenderCode = orderRequestXML.Header.From.Credential.Identity;
            group.ApplicationReceiverCode = orderRequestXML.Header.To.Credential.Identity;
            group.Date = DateTime.ParseExact(orderRequestXML.Request.OrderRequest.OrderRequestHeader.OrderDate, "yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);

            groups.Add(group);
            purchaseOrder850.Groups = groups;
            purchaseOrder850.GroupsCount = groups.Count;
            purchaseOrder850.SenderID = orderRequestXML.Header.From.Credential.Identity;
            purchaseOrder850.ReceiverID = orderRequestXML.Header.To.Credential.Identity;
            purchaseOrder850.Date = DateTime.ParseExact(orderRequestXML.Request.OrderRequest.OrderRequestHeader.OrderDate,"yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture);
            purchaseOrder850.ControlVersion = 401;

            purchaseOrder850.PayloadID = orderRequestXML.PayloadID;
            purchaseOrder850.Timestamp = orderRequestXML.Timestamp;
            purchaseOrder850.FromDomain = orderRequestXML.Header.From.Credential.Domain;
            purchaseOrder850.FromIdentity = orderRequestXML.Header.From.Credential.Identity;
            purchaseOrder850.ToDomain = orderRequestXML.Header.To.Credential.Domain;
            purchaseOrder850.ToIdentity = orderRequestXML.Header.To.Credential.Identity;
            purchaseOrder850.SenderDomain = orderRequestXML.Header.Sender.Credential.Domain;
            purchaseOrder850.SenderIdentity = orderRequestXML.Header.Sender.Credential.Identity;
            return purchaseOrder850;
        }

        private PurchaseOrder850 convertOrderRequestFlatToPurchaseOrder850(string flatData) 
        {
            PurchaseOrder850 purchaseOrder850 = new PurchaseOrder850();
            List<OrderRequestFlat> orderRequestFlats = new List<OrderRequestFlat>();
            string[] separatorRows = new string[] { "\r\n" };
            string[] separatorColumns = new string[] { "\t" };
            string[] dataRows = flatData.Split(separatorRows, StringSplitOptions.None);
            foreach (var row in dataRows)
            {
                string[] fields = row.Split(separatorColumns, StringSplitOptions.None);
                if (fields.Length < 32)
                {
                    continue;
                }
                OrderRequestFlat order = new OrderRequestFlat();
                order.CustomerPO = fields[0];
                order.BillToIdentifier = fields[1];
                order.ShipToLocation = fields[2];
                order.ShipToPlantName = fields[3];
                order.ShipToAddress1 = fields[4];
                order.ShipToAddress2 = fields[5];
                order.ShipToCity = fields[6];
                order.ShipToState = fields[7];
                order.ShipToCountry = fields[8];
                order.ShipToPostalCode = fields[9];
                order.PODate = fields[10];
                order.TaxExemptionCertificate = fields[11];
                order.RequisitionerEmail = fields[12];
                order.RequisitionerName = fields[13];
                order.RequisitionerPhone = fields[14];
                order.ShipContactName = fields[15];
                order.ShipContactPhone = fields[16];
                order.UrgentShipment = fields[17];
                order.PaymentTerms = fields[18];
                order.TotalOrderAmount = fields[19];
                order.EstimatedTotalTax = fields[20];
                order.TotalNumberOfLines = fields[21];
                order.LineItem = fields[22];
                order.DSSIItem = fields[23];
                order.ItemShortDescription = fields[24];
                order.OrderQuantity = fields[25];
                order.UnitOfMeasure = fields[26];
                order.UnitPrice = fields[27];
                order.EstimatedTaxItemLevel = fields[28];
                order.CurrencyCode = fields[29];
                order.CustomerPart = fields[30];
                order.RequestedDeliveryDate = fields[31];
                orderRequestFlats.Add(order);
            }
            //ISA and IEA
            List<FunctionalGroup> groups = new List<FunctionalGroup>();
            Dictionary<string, List<OrderRequestFlat>> orderFlatGroups = orderRequestFlats.GroupBy(o => o.CustomerPO).ToDictionary(g => g.Key, g => g.ToList());
            foreach (var orderFlatGroup in orderFlatGroups)
            {
                FunctionalGroup group = new FunctionalGroup();
                List<Order> orders = new List<Order>();
                Order order = new Order();
                List<OrderDetail> orderDetails = new List<OrderDetail>();
                List<Address> addresses = new List<Address>();
                var orderFlatList = orderFlatGroup.Value.OrderBy(o => o.LineItem).ToList();
                foreach (var orderFlat in orderFlatList) 
                {
                    OrderDetail orderDetail = new OrderDetail();
                    orderDetail.OrderLineNumber = orderFlat.LineItem;
                    orderDetail.QuantityOrdered = Convert.ToDecimal(orderFlat.OrderQuantity);
                    orderDetail.UnitOfMeasurement = orderFlat.UnitOfMeasure;
                    orderDetail.UnitPrice = Convert.ToDecimal(orderFlat.UnitPrice);
                    orderDetail.BuyersPartNoQualifier = "BP";
                    orderDetail.BuyersPartNo = orderFlat.RequisitionerName;
                    orderDetail.VendorsPartNoQualifier = "VP";
                    orderDetail.VendorsPartNo = orderFlat.DSSIItem;
                    orderDetail.ProductDescriptionCode = "F";// Free-text
                    orderDetail.ProductDescription = orderFlat.ItemShortDescription;
                    orderDetail.EstimatedTaxItemLevel = orderFlat.EstimatedTaxItemLevel;
                    orderDetail.CurrencyCode = orderFlat.CurrencyCode;
                    orderDetail.CustomerPart = orderFlat.CustomerPart;
                    orderDetail.DeliveryRequestedDate = new DTM()
                    {
                        DateTimeQualifier = "002", //Delivery Requested
                        Date = DateTime.ParseExact(orderFlat.RequestedDeliveryDate, "yyyyMMdd", CultureInfo.InvariantCulture)
                    };
                    orderDetails.Add(orderDetail);
                }
                order.PurchaseOrderNumber = orderFlatGroup.Key;
                if (orderFlatList.Count > 0)
                {
                    order.PurchaseOrderDate = orderFlatList[0].PODate;
                    order.TermsNetDays = orderFlatList[0].PaymentTerms;
                    order.TotalTransactionAmount = orderFlatList[0].TotalOrderAmount;
                    order.TaxExemptionCertificate = orderFlatList[0].TaxExemptionCertificate;
                    order.RequisitionerEmail = orderFlatList[0].RequisitionerEmail;
                    order.RequisitionerName = orderFlatList[0].RequisitionerName;
                    order.RequisitionerPhone = orderFlatList[0].RequisitionerPhone;
                    order.ShipContactName = orderFlatList[0].ShipContactName;
                    order.ShipContactPhone = orderFlatList[0].ShipContactPhone;
                    order.UrgentShipment = orderFlatList[0].UrgentShipment;
                    order.EstimatedTotalTax = orderFlatList[0].EstimatedTotalTax;
                    order.TotalNumberOfLines = Convert.ToInt32(orderFlatList[0].TotalNumberOfLines);

                    // for bill to
                    Address addressBT = new Address();
                    addressBT.AddressCode = "BT"; //Bill To
                    addressBT.IdentificationCode = orderFlatList[0].BillToIdentifier;
                    addresses.Add(addressBT);

                    // for ship to
                    Address addressST = new Address();
                    addressST.AddressCode = "ST"; //Ship To
                    addressST.IdentificationCode = orderFlatList[0].ShipToLocation;
                    addressST.AddressName = orderFlatList[0].ShipToAddress1;
                    addressST.AddressInformation = orderFlatList[0].ShipToAddress2;
                    addressST.CityName = orderFlatList[0].ShipToCity;
                    addressST.CountryCode = orderFlatList[0].ShipToCountry;
                    addressST.PostalCode = orderFlatList[0].ShipToPostalCode;
                    addressST.StateOrProvinceCode = orderFlatList[0].ShipToState;
                    addressST.PlantName = orderFlatList[0].ShipToPlantName;
                    addresses.Add(addressST);

                    //group
                    group.ApplicationSenderCode = orderFlatList[0].RequisitionerName;
                    group.ApplicationReceiverCode = orderFlatList[0].DSSIItem;
                    group.Date = DateTime.ParseExact(orderFlatList[0].PODate, "yyyyMMdd", CultureInfo.InvariantCulture);

                }

                order.Addresses = addresses;
                order.Items = orderDetails;
                order.TransactionSetCode = "850";
                orders.Add(order);
                group.Orders = orders;
                group.FunctionalIdentifierCode = "PO"; //Purchase Order
                groups.Add(group);
            }
            purchaseOrder850.Groups = groups;
            purchaseOrder850.GroupsCount = groups.Count;
            if (groups.Count > 0)
            {
                purchaseOrder850.Date = groups[0].Date;
            }
            purchaseOrder850.ControlVersion = 401;
            return purchaseOrder850;
        }
    }
}
