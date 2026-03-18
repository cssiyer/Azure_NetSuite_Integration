using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace PA.NS.Intergration.Models
{
        [XmlRoot(ElementName = "Address")]
        public class Address
        {

            [XmlElement(ElementName = "AddressCode")]
            public string AddressCode { get; set; }

            [XmlElement(ElementName = "AddressName")]
            public string AddressName { get; set; }

            [XmlElement(ElementName = "IdentificationCodeQualifier")]
            public int IdentificationCodeQualifier { get; set; }

            [XmlElement(ElementName = "IdentificationCode")]
            public int IdentificationCode { get; set; }

            [XmlElement(ElementName = "AddressInformation")]
            public string AddressInformation { get; set; }

            [XmlElement(ElementName = "CityName")]
            public string CityName { get; set; }

            [XmlElement(ElementName = "PostalCode")]
            public int PostalCode { get; set; }

            [XmlElement(ElementName = "CountryCode")]
            public string CountryCode { get; set; }
        }

        [XmlRoot(ElementName = "Addresses")]
        public class Addresses
        {

            [XmlElement(ElementName = "Address")]
            public List<Address> Address { get; set; }
        }

        [XmlRoot(ElementName = "DeliveryRequestedDate")]
        public class DeliveryRequestedDate
        {

            [XmlElement(ElementName = "DateTimeQualifier")]
            public int DateTimeQualifier { get; set; }

            [XmlElement(ElementName = "Date")]
            public DateTime Date { get; set; }
        }

        [XmlRoot(ElementName = "OrderDetail")]
        public class OrderDetail
        {

            [XmlElement(ElementName = "OrderLineNumber")]
            public int OrderLineNumber { get; set; }

            [XmlElement(ElementName = "QuantityOrdered")]
            public int QuantityOrdered { get; set; }

            [XmlElement(ElementName = "UnitOfMeasurement")]
            public string UnitOfMeasurement { get; set; }

            [XmlElement(ElementName = "UnitPrice")]
            public double UnitPrice { get; set; }

            [XmlElement(ElementName = "ProductServiceIDQualifier")]
            public string ProductServiceIDQualifier { get; set; }

            [XmlElement(ElementName = "ProductServiceID")]
            public string ProductServiceID { get; set; }

            [XmlElement(ElementName = "BuyersPartNoQualifier")]
            public string BuyersPartNoQualifier { get; set; }

            [XmlElement(ElementName = "BuyersPartNo")]
            public int BuyersPartNo { get; set; }

            [XmlElement(ElementName = "VendorsPartNoQualifier")]
            public string VendorsPartNoQualifier { get; set; }

            [XmlElement(ElementName = "VendorsPartNo")]
            public int VendorsPartNo { get; set; }

            [XmlElement(ElementName = "ItemDescriptionType")]
            public string ItemDescriptionType { get; set; }

            [XmlElement(ElementName = "ProductDescription")]
            public string ProductDescription { get; set; }

            [XmlElement(ElementName = "DeliveryRequestedDate")]
            public DeliveryRequestedDate DeliveryRequestedDate { get; set; }
        }

        [XmlRoot(ElementName = "Items")]
        public class Items
        {

            [XmlElement(ElementName = "OrderDetail")]
            public List<OrderDetail> OrderDetail { get; set; }
        }

        [XmlRoot(ElementName = "Order")]
        public class Order
        {

            [XmlElement(ElementName = "TransactionSetCode")]
            public int TransactionSetCode { get; set; }

            [XmlElement(ElementName = "TransactionSetControlNumber")]
            public int TransactionSetControlNumber { get; set; }

            [XmlElement(ElementName = "SegmentsCounts")]
            public int SegmentsCounts { get; set; }

            [XmlElement(ElementName = "TrailerTransactionSetControlNumber")]
            public int TrailerTransactionSetControlNumber { get; set; }

            [XmlElement(ElementName = "TransSetPurposeCode")]
            public int TransSetPurposeCode { get; set; }

            [XmlElement(ElementName = "PurchaseOrderTypeCode")]
            public string PurchaseOrderTypeCode { get; set; }

            [XmlElement(ElementName = "PurchaseOrderNumber")]
            public int PurchaseOrderNumber { get; set; }

            [XmlElement(ElementName = "PurchaseOrderDate")]
            public int PurchaseOrderDate { get; set; }

            [XmlElement(ElementName = "ContractNumber")]
            public int ContractNumber { get; set; }

            [XmlElement(ElementName = "EntityIdentifierCode")]
            public string EntityIdentifierCode { get; set; }

            [XmlElement(ElementName = "CurrencyCode")]
            public string CurrencyCode { get; set; }

            [XmlElement(ElementName = "ReferenceIdentificationQualifier")]
            public string ReferenceIdentificationQualifier { get; set; }

            [XmlElement(ElementName = "ReferenceIdentification")]
            public string ReferenceIdentification { get; set; }

            [XmlElement(ElementName = "ShipmentMethodOfPayment")]
            public string ShipmentMethodOfPayment { get; set; }

            [XmlElement(ElementName = "LocationQualifierKL")]
            public string LocationQualifierKL { get; set; }

            [XmlElement(ElementName = "TermsTypeCode")]
            public int TermsTypeCode { get; set; }

            [XmlElement(ElementName = "TermsBasisDateCode")]
            public int TermsBasisDateCode { get; set; }

            [XmlElement(ElementName = "TermsNetDays")]
            public int TermsNetDays { get; set; }

            [XmlElement(ElementName = "TotalNumberOfLines")]
            public int TotalNumberOfLines { get; set; }

            [XmlElement(ElementName = "Addresses")]
            public Addresses Addresses { get; set; }

            [XmlElement(ElementName = "Items")]
            public Items Items { get; set; }
        }

        [XmlRoot(ElementName = "Orders")]
        public class Orders
        {

            [XmlElement(ElementName = "Order")]
            public List<Order> Order { get; set; }
        }

        [XmlRoot(ElementName = "FunctionalGroup")]
        public class FunctionalGroup
        {

            [XmlElement(ElementName = "FunctionalIdentifierCode")]
            public string FunctionalIdentifierCode { get; set; }

            [XmlElement(ElementName = "ApplicationSenderCode")]
            public string ApplicationSenderCode { get; set; }

            [XmlElement(ElementName = "ApplicationReceiverCode")]
            public int ApplicationReceiverCode { get; set; }

            [XmlElement(ElementName = "Date")]
            public DateTime Date { get; set; }

            [XmlElement(ElementName = "GroupControlNumber")]
            public int GroupControlNumber { get; set; }

            [XmlElement(ElementName = "AgencyCode")]
            public string AgencyCode { get; set; }

            [XmlElement(ElementName = "Version")]
            public int Version { get; set; }

            [XmlElement(ElementName = "TransactionsCount")]
            public int TransactionsCount { get; set; }

            [XmlElement(ElementName = "GroupTrailerControlNumber")]
            public int GroupTrailerControlNumber { get; set; }

            [XmlElement(ElementName = "Orders")]
            public Orders Orders { get; set; }
        }

        [XmlRoot(ElementName = "Groups")]
        public class Groups
        {

            [XmlElement(ElementName = "FunctionalGroup")]
            public List<FunctionalGroup> FunctionalGroup { get; set; }
        }

        [XmlRoot(ElementName = "PurchaseOrder850")]
        public class PurchaseOrder850
        {

            [XmlElement(ElementName = "AuthorizationInformationQualifier")]
            public int AuthorizationInformationQualifier { get; set; }

            [XmlElement(ElementName = "AuthorizationInformation")]
            public object AuthorizationInformation { get; set; }

            [XmlElement(ElementName = "SecurityInformationQualifier")]
            public int SecurityInformationQualifier { get; set; }

            [XmlElement(ElementName = "SecurityInformation")]
            public object SecurityInformation { get; set; }

            [XmlElement(ElementName = "IDQualifier")]
            public int IDQualifier { get; set; }

            [XmlElement(ElementName = "SenderID")]
            public double SenderID { get; set; }

            [XmlElement(ElementName = "IDQualifier2")]
            public int IDQualifier2 { get; set; }

            [XmlElement(ElementName = "ReceiverID")]
            public int ReceiverID { get; set; }

            [XmlElement(ElementName = "Date")]
            public DateTime Date { get; set; }

            [XmlElement(ElementName = "ControlStandardsID")]
            public string ControlStandardsID { get; set; }

            [XmlElement(ElementName = "ControlVersion")]
            public int ControlVersion { get; set; }

            [XmlElement(ElementName = "ControlNumber")]
            public int ControlNumber { get; set; }

            [XmlElement(ElementName = "AcknowledgementRequested")]
            public bool AcknowledgementRequested { get; set; }

            [XmlElement(ElementName = "UsageIndicator")]
            public string UsageIndicator { get; set; }

            [XmlElement(ElementName = "GroupsCount")]
            public int GroupsCount { get; set; }

            [XmlElement(ElementName = "TrailerControlNumber")]
            public int TrailerControlNumber { get; set; }

            [XmlElement(ElementName = "Groups")]
            public Groups Groups { get; set; }

            [XmlAttribute(AttributeName = "xsi")]
            public string Xsi { get; set; }

            [XmlAttribute(AttributeName = "xsd")]
            public string Xsd { get; set; }

            [XmlText]
            public string Text { get; set; }
        }
    }
 
