using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace PA.EDI.Model
{
    [XmlRoot(ElementName = "cXML")]
    public class OrderRequestXML
    {
        [XmlAttribute(AttributeName = "payloadID")]
        public string PayloadID { get; set; }

        [XmlAttribute(AttributeName = "timestamp")]
        public string Timestamp { get; set; }

        [XmlElement(ElementName = "Header")]
        public Header Header { get; set; }

        [XmlElement(ElementName = "Request")]
        public Request Request { get; set; }
    }

    public class Header
    {
        [XmlElement(ElementName = "From")]
        public CredentialContainer From { get; set; }

        [XmlElement(ElementName = "To")]
        public CredentialContainer To { get; set; }

        [XmlElement(ElementName = "Sender")]
        public CredentialContainer Sender { get; set; }
    }
    public class CredentialContainer
    {
        [XmlElement(ElementName = "Credential")]
        public Credential Credential { get; set; }
    }

    public class Credential
    {
        [XmlAttribute(AttributeName = "domain")]
        public string Domain { get; set; }

        [XmlElement(ElementName = "Identity")]
        public string Identity { get; set; }
    }
    public class Request
    {
        [XmlElement(ElementName = "OrderRequest")]
        public OrderRequest OrderRequest { get; set; }
    }

    public class OrderRequest
    {
        [XmlElement(ElementName = "OrderRequestHeader")]
        public OrderRequestHeader OrderRequestHeader { get; set; }

        [XmlElement(ElementName = "ItemOut")]
        public List<ItemOut> ItemOut { get; set; }
    }

    public class OrderRequestHeader
    {
        [XmlAttribute(AttributeName = "orderID")]
        public string OrderID { get; set; }

        [XmlAttribute(AttributeName = "orderDate")]
        public string OrderDate { get; set; }

        [XmlAttribute(AttributeName = "orderType")]
        public string OrderType { get; set; }

        [XmlAttribute(AttributeName = "type")]
        public string Type { get; set; }

        [XmlElement(ElementName = "Total")]
        public Total Total { get; set; }

        [XmlElement(ElementName = "BillTo")]
        public BillTo BillTo { get; set; }

        [XmlElement(ElementName = "PaymentTerm")]
        public PaymentTerm PaymentTerm { get; set; }

        [XmlElement(ElementName = "Contact")]
        public List<Contact> Contacts { get; set; }

        [XmlElement(ElementName = "TermsOfDelivery")]
        public TermsOfDelivery TermsOfDelivery { get; set; }

        [XmlElement(ElementName = "Extrinsic")]
        public List<Extrinsic> Extrinsics { get; set; }
    }

    public class Total
    {
        [XmlElement(ElementName = "Money")]
        public Money Money { get; set; }
    }

    public class Money
    {
        [XmlAttribute(AttributeName = "currency")]
        public string Currency { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    public class BillTo
    {
        [XmlElement(ElementName = "Address")]
        public Address Address { get; set; }
    }

    public class Address
    {
        [XmlElement(ElementName = "Name")]
        public string Name { get; set; }

        [XmlElement(ElementName = "PostalAddress")]
        public PostalAddress PostalAddress { get; set; }

        [XmlElement(ElementName = "Email")]
        public Email Email { get; set; }
    }

    public class PostalAddress
    {
        [XmlAttribute(AttributeName = "name")]
        public string Name { get; set; }

        [XmlElement(ElementName = "Street")]
        public string Street { get; set; }

        [XmlElement(ElementName = "City")]
        public string City { get; set; }

        [XmlElement(ElementName = "State")]
        public string State { get; set; }

        [XmlElement(ElementName = "PostalCode")]
        public string PostalCode { get; set; }

        [XmlElement(ElementName = "Country")]
        public Country Country { get; set; }

        [XmlElement(ElementName = "Extrinsic")]
        public Extrinsic Extrinsic { get; set; }
    }

    public class Country
    {
        [XmlAttribute(AttributeName = "isoCountryCode")]
        public string IsoCountryCode { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    public class Email
    {
        [XmlAttribute(AttributeName = "name")]
        public string Name { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    public class PaymentTerm
    {
        [XmlAttribute(AttributeName = "payInNumberOfDays")]
        public string PayInNumberOfDays { get; set; }

        [XmlElement(ElementName = "Discount")]
        public Discount Discount { get; set; }
    }

    public class Discount
    {
        [XmlElement(ElementName = "DiscountPercent")]
        public DiscountPercent DiscountPercent { get; set; }
    }

    public class DiscountPercent
    {
        [XmlAttribute(AttributeName = "percent")]
        public string Percent { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    public class Contact
    {
        [XmlAttribute(AttributeName = "role")]
        public string Role { get; set; }

        [XmlElement(ElementName = "Name")]
        public string Name { get; set; }

        [XmlElement(ElementName = "Email")]
        public string Email { get; set; }

        [XmlElement(ElementName = "Phone")]
        public Phone Phone { get; set; }
    }

    public class Phone
    {
        [XmlElement(ElementName = "TelephoneNumber")]
        public TelephoneNumber TelephoneNumber { get; set; }
    }

    public class TelephoneNumber
    {
        [XmlElement(ElementName = "CountryCode")]
        public CountryCode CountryCode { get; set; }
    }

    public class CountryCode
    {
        [XmlAttribute(AttributeName = "isoCountryCode")]
        public string IsoCountryCode { get; set; }
    }

    public class TermsOfDelivery
    {
        [XmlElement(ElementName = "TermsOfDeliveryCode")]
        public TermsOfDeliveryCode TermsOfDeliveryCode { get; set; }

        [XmlElement(ElementName = "Comments")]
        public Comments Comments { get; set; }
    }

    public class TermsOfDeliveryCode
    {
        [XmlAttribute(AttributeName = "value")]
        public string Value { get; set; }

        [XmlText]
        public string Text { get; set; }
    }

    public class Comments
    {
        [XmlAttribute(AttributeName = "type")]
        public string Type { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    public class Extrinsic
    {
        [XmlAttribute(AttributeName = "name")]
        public string Name { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    public class ItemOut
    {
        [XmlAttribute(AttributeName = "quantity")]
        public string Quantity { get; set; }

        [XmlAttribute(AttributeName = "lineNumber")]
        public string LineNumber { get; set; }

        [XmlAttribute(AttributeName = "requestedDeliveryDate")]
        public string RequestedDeliveryDate { get; set; }

        [XmlElement(ElementName = "ItemID")]
        public ItemID ItemID { get; set; }

        [XmlElement(ElementName = "Extrinsic")]
        public List<Extrinsic> Extrinsics { get; set; }

        [XmlElement(ElementName = "ItemDetail")]
        public ItemDetail ItemDetail { get; set; }

        [XmlElement(ElementName = "SupplierID")]
        public SupplierID SupplierID { get; set; }

        [XmlElement(ElementName = "ShipTo")]
        public ShipTo ShipTo { get; set; }

        [XmlElement(ElementName = "Tax")]
        public Tax Tax { get; set; }
    }

    public class ItemID
    {
        [XmlElement(ElementName = "SupplierPartID")]
        public string SupplierPartID { get; set; }
    }

    public class ItemDetail
    {
        [XmlElement(ElementName = "UnitPrice")]
        public UnitPrice UnitPrice { get; set; }

        [XmlElement(ElementName = "Description")]
        public string Description { get; set; }

        [XmlElement(ElementName = "UnitOfMeasure")]
        public string UnitOfMeasure { get; set; }

        [XmlElement(ElementName = "ManufacturerPartID")]
        public string ManufacturerPartID { get; set; }

        [XmlElement(ElementName = "Extrinsic")]
        public List<Extrinsic> Extrinsics { get; set; }
    }

    public class UnitPrice
    {
        [XmlElement(ElementName = "Money")]
        public Money Money { get; set; }
    }

    public class SupplierID
    {
        [XmlAttribute(AttributeName = "domain")]
        public string Domain { get; set; }

        [XmlText]
        public string Value { get; set; }
    }

    public class ShipTo
    {
        [XmlElement(ElementName = "Address")]
        public Address Address { get; set; }
    }

    public class Tax
    {
        [XmlElement(ElementName = "Money")]
        public Money Money { get; set; }

        [XmlElement(ElementName = "Description")]
        public string Description { get; set; }
    }
}
