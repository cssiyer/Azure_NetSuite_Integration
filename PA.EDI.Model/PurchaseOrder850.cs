using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace PA.EDI.Model
{
	public class PurchaseOrder850
	{

        #region ISA and IEA
        [EdiValue("9(2)", Path = "ISA/0", Description = "ISA01 - Authorization Information Qualifier")]
        public int AuthorizationInformationQualifier { get; set; }

        [EdiValue("X(10)", Path = "ISA/1", Description = "ISA02 - Authorization Information")]
        public string AuthorizationInformation { get; set; }

        [EdiValue("9(2)", Path = "ISA/2", Description = "ISA03 - Security Information Qualifier")]
        public string SecurityInformationQualifier { get; set; }

        [EdiValue("X(10)", Path = "ISA/3", Description = "ISA04 - Security Information")]
        public string SecurityInformation { get; set; }

        [EdiValue("9(2)", Path = "ISA/4", Description = "ISA05 - Interchange ID Qualifier")]
        public string IDQualifier { get; set; }

        [EdiValue("X(15)", Path = "ISA/5", Description = "ISA06 - Interchange Sender ID")]
		public string SenderID { get; set; }

        [EdiValue("9(2)", Path = "ISA/6", Description = "ISA07 - Interchange ID Qualifier")]
        public string IDQualifier2 { get; set; }

        [EdiValue("X(15)", Path = "ISA/7", Description = "ISA08 - Interchange Receiver ID")]
		public string ReceiverID { get; set; }

		[EdiValue("9(6)", Path = "ISA/8", Format = "yyMMdd", Description = "I09 - Interchange Date")]
		[EdiValue("9(4)", Path = "ISA/9", Format = "HHmm", Description = "I10 - Interchange Time")]
		public DateTime Date { get; set; }

        [EdiValue("X(1)", Path = "ISA/10", Description = "ISA11 - Interchange Control Standards ID")]
        public string ControlStandardsID { get; set; }

        [EdiValue("9(5)", Path = "ISA/11", Description = "ISA12 - Interchange Control Version Num")]
		public int ControlVersion { get; set; }

        [EdiValue("9(9)", Path = "ISA/12", Description = "ISA13 - Interchange Control Number")]
        public int ControlNumber { get; set; }

        [EdiValue("9(1)", Path = "ISA/13", Description = "ISA14 - Acknowledgement Requested")]
        public bool? AcknowledgementRequested { get; set; }

        [EdiValue("X(1)", Path = "ISA/14", Description = "ISA15 - Usage Indicator")]
        public string UsageIndicator { get; set; }

        [EdiValue("9(1)", Path = "IEA/0", Description = "IEA01 - Num of Included Functional Grps")]
        [EdiCount(EdiCountScope.Groups)]
        public int GroupsCount { get; set; }

        [EdiValue("9(9)", Path = "IEA/1", Description = "IEA02 - Interchange Control Number")]
        public int TrailerControlNumber { get; set; }

        #endregion
        public string PayloadID { get; set; }
        public string Timestamp { get; set; }

        public string FromDomain { get; set; }
        public string FromIdentity { get; set; }
        public string ToDomain { get; set; }
        public string ToIdentity { get; set; }
        public string SenderDomain { get; set; }
        public string SenderIdentity { get; set; }

        public List<FunctionalGroup> Groups { get; set; }

        [EdiGroup]
        public class FunctionalGroup
        {

            [EdiValue("X(2)", Path = "GS/0", Description = "GS01 - Functional Identifier Code")]
            public string FunctionalIdentifierCode { get; set; }

            [EdiValue("X(15)", Path = "GS/1", Description = "GS02 - Application Sender's Code")]
            public string ApplicationSenderCode { get; set; }

            [EdiValue("X(15)", Path = "GS/2", Description = "GS03 - Application Receiver's Code")]
            public string ApplicationReceiverCode { get; set; }

            [EdiValue("9(8)", Path = "GS/3", Format = "yyyyMMdd", Description = "GS04 - Date")]
            [EdiValue("9(4)", Path = "GS/4", Format = "HHmm", Description = "GS05 - Time")]
            public DateTime Date { get; set; }

            [EdiValue("9(9)", Path = "GS/5", Format = "HHmm", Description = "GS06 - Group Control Number")]
            public int GroupControlNumber { get; set; }

            [EdiValue("X(2)", Path = "GS/6", Format = "HHmm", Description = "GS07 Responsible Agency Code")]
            public string AgencyCode { get; set; }

            [EdiValue("X(2)", Path = "GS/7", Format = "HHmm", Description = "GS08 Version / Release / Industry Identifier Code")]
            public string Version { get; set; }

            [EdiValue("9(1)", Path = "GE/0", Description = "97 Number of Transaction Sets Included")]
            [EdiCount(EdiCountScope.Messages)]
            public int TransactionsCount { get; set; }

            [EdiValue("9(9)", Path = "GE/1", Description = "28 Group Control Number")]
            public int GroupTrailerControlNumber { get; set; }

            public List<Order> Orders { get; set; }
        }

        [EdiMessage]
        public class Order
        {
            #region Header Trailer

            [EdiValue("X(3)", Path = "ST/0", Description = "ST01 - Transaction set ID code")]
            public string TransactionSetCode { get; set; }

            [EdiValue("X(9)", Path = "ST/1", Description = "ST02 - Transaction set control number")]
            public string TransactionSetControlNumber { get; set; }

            [EdiValue(Path = "SE/0", Description = "SE01 - Number of included segments")]
            [EdiCount(EdiCountScope.Segments)]
            public int SegmentsCounts { get; set; }

            [EdiValue("X(9)", Path = "SE/1", Description = "SE02 - Transaction set control number (same as ST02)")]
            public string TrailerTransactionSetControlNumber { get; set; }
            #endregion

            [EdiValue("X(2)", Path = "BEG/0", Description = "BEG01 - Trans. Set Purpose Code")]
            public string TransSetPurposeCode { get; set; }

            [EdiValue("X(2)", Path = "BEG/1", Description = "BEG02 - Purchase Order Type Code")]
            public string PurchaseOrderTypeCode { get; set; }

            [EdiValue(Path = "BEG/2", Description = "BEG03 - Purchase Order Number")]
            public string PurchaseOrderNumber { get; set; }

            [EdiValue(Path = "BEG/3", Description = "BEG04 - Release Number")]
            public string ReleaseNumber { get; set; }

            [EdiValue("9(8)", Path = "BEG/4", Format = "yyyyMMdd", Description = "BEG05 - Purchase Order Date")]
            public string PurchaseOrderDate { get; set; }

            [EdiValue(Path = "BEG/5", Description = "BEG06 - Contract Number")]
            public string ContractNumber { get; set; }

            [EdiValue(Path = "CUR/0", Description = "CUR01 - Entity Identifier Code")]
            public string EntityIdentifierCode { get; set; }

            [EdiValue("X(3)", Path = "CUR/1", Description = "CUR02 - Currency Code")]
            public string CurrencyCode { get; set; }

            [EdiValue(Path = "REF/0", Description = "REF01 - Reference Identification Qualifier IA – Vendor Number assigned by Carhartt")]
            public string ReferenceIdentificationQualifier { get; set; }

            [EdiValue(Path = "REF/1", Description = "REF02 - Reference Identification")]
            public string ReferenceIdentification { get; set; }

            [EdiValue(Path = "FOB/0", Description = "FOB01 - Shipment Method of Payment")]
            public string ShipmentMethodOfPayment { get; set; }

            [EdiValue(Path = "FOB/1", Description = "FOB02 - Code identifying type of location KE – Port of embarkation")]
            public string LocationQualifierKE { get; set; }

            [EdiValue(Path = "FOB/2", Description = "FOB03 - Description")]
            public string LocationDescription { get; set; }

            [EdiValue(Path = "FOB/3", Description = "FOB04 - Transportation Terms Qualifier Code")]
            public string TransportationTermsQualifierCode { get; set; }

            [EdiValue(Path = "FOB/4", Description = "FOB05 - Transportation Terms Code")]
            public string TransportationTermscode { get; set; }

            [EdiValue(Path = "FOB/5", Description = "FOB06 - Code identifying type of location KL – Port of loading")]
            public string LocationQualifierKL { get; set; }

            [EdiValue("X(2)", Path = "ITD/0", Description = "ITD01 - Terms Type Code")]
            public string TermsTypeCode { get; set; }

            [EdiValue(Path = "ITD/1", Description = "ITD02 - Terms Basis Date Code")]
            public string TermsBasisDateCode { get; set; }

            [EdiValue(Path = "ITD/2", Description = "ITD03 - Terms Discount Percent")]
            public string TermsDiscountPercent { get; set; }

            [EdiValue("9(8)", Path = "ITD/3", Format = "yyyyMMdd", Description = "ITD04 - Terms Discount Due Date")]
            public string TermsDiscountDueDate { get; set; }

            [EdiValue(Path = "ITD/4", Description = "ITD05 - Terms Discount Days Due")]
            public string TermsDiscountDaysDue { get; set; }

            [EdiValue("9(8)", Path = "ITD/5", Format = "yyyyMMdd", Description = "ITD06 - Terms Net Due Date")]
            public string TermsNetDueDate { get; set; }

            [EdiValue(Path = "ITD/6", Description = "ITD07 - Terms Net Days")]
            public string TermsNetDays { get; set; }

            [EdiValue(Path = "MSG/0", Description = "MSG01 - Message Text")]
            public string OrderHeaderMessageText { get; set; }

            [EdiValue(Path = "AMT/0", Description = "AMT01 - Amount Qualifier Code")]
            public string AmountQualifierCode { get; set; }

            [EdiValue(Path = "AMT/1", Description = "AMT02 - Total amount of the Purchase Order")]
            public string TotalTransactionAmount { get; set; }

            public string TotalTransactionAmountCurrency { get; set; }

            public string OrderRequestType { get; set; }

            public string TaxExemptionCertificate { get; set; }

            public string RequisitionerEmail { get; set; }

            public string RequisitionerName { get; set; }

            public string RequisitionerPhone { get; set; }

            public string ShipContactName { get; set; }

            public string ShipContactPhone { get; set; }

            public string UrgentShipment { get; set; }


            public string EstimatedTotalTax { get; set; }

            public int TotalNumberOfLines { get; set; }

            public string TermDiscountPercentValue { get; set; }

            public string TermsDeliveryCodeValue { get; set; }
            public string TermsDeliveryCodeText { get; set; }

            public List<Contact> Contacts { get; set; }

            public string CommentValue { get; set; }
            public string CommentType { get; set; }

            public List<Extrinsic> Extrinsics { get; set; }

            public List<Address> Addresses { get; set; }

            public List<OrderDetail> Items { get; set; }
        }

        [EdiSegment, EdiSegmentGroup("PO1", SequenceEnd = "CTT")]
        public class OrderDetail
        {
            [EdiValue(Path = "PO1/0", Description = "PO101 - Order Line Number")]
            public string OrderLineNumber { get; set; }

            [EdiValue(Path = "PO1/1", Description = "PO102 - Quantity Ordered")]
            public decimal QuantityOrdered { get; set; }

            [EdiValue(Path = "PO1/2", Description = "PO103 - Unit Of Measurement")]
            public string UnitOfMeasurement { get; set; }

            [EdiValue(Path = "PO1/3", Description = "PO104 - Unit Price")]
            public decimal UnitPrice { get; set; }

            [EdiValue(Path = "PO1/4", Description = "Basis Of Unit Price Code")]
            public string BasisOfUnitPriceCode { get; set; }

            [EdiValue(Path = "PO1/5", Description = "PO106 - Product Service ID Qualifier")]
            public string ProductServiceIDQualifier { get; set; }

            [EdiValue(Path = "PO1/6", Description = "PO107 - Product Service ID")]
            public string ProductServiceID { get; set; }

            [EdiValue(Path = "PO1/7", Description = "PO108 - Buyer’s Part #. Qualifier")]
            public string BuyersPartNoQualifier { get; set; }

            [EdiValue(Path = "PO1/8", Description = "PO109 - Buyer’s Part #.")]
            public string BuyersPartNo { get; set; }

            [EdiValue(Path = "PO1/9", Description = "PO110 - Vendor’s Part #. Qualifier")]
            public string VendorsPartNoQualifier { get; set; }

            [EdiValue(Path = "PO1/10", Description = "PO111 - Vendor’s Part #.")]
            public string VendorsPartNo { get; set; }

            [EdiValue(Path = "PID/0", Description = "PID01 - Item Description Type")]
            public string ItemDescriptionType { get; set; }

            [EdiValue(Path = "PID/1", Description = "PID02 - Product Process Characteristic Code")]
            public string ProductProcessCharacteristicCode { get; set; }

            [EdiValue(Path = "PID/2", Description = "PID03 - Agency Qualifier Code")]
            public string AgencyQualifierCode { get; set; }

            [EdiValue(Path = "PID/3", Description = "PID04 - Product Description Code")]
            public string ProductDescriptionCode { get; set; }

            [EdiValue(Path = "PID/4", Description = "PID05 - Product Description")]
            public string ProductDescription { get; set; }

            [EdiCondition("002", Path = "DTM/0/0")]
            public DTM DeliveryRequestedDate { get; set; }

            //[EdiCondition("018", Path = "DTM/0/0")]
            //public DTM AvailableFromDate { get; set; }

            //[EdiCondition("067", Path = "DTM/0/0")]
            //public DTM ArrivalDate { get; set; }

            //[EdiCondition("038", Path = "DTM/0/0")]
            //public DTM ShipNoLaterDate { get; set; }

            public List<MSG> MSG { get; set; }

            public string EstimatedTaxItemLevel { get; set; }
            public string CurrencyCode { get; set; }
            public string CustomerPart { get; set; }

            public string ManufacturerPartID { get; set; }
            public string UnitPriceCurrency { get; set; }
            public string TaxCurrency { get; set; }
            public string TaxValue { get; set; }
            public string TaxDescription { get; set; }

            public string SupplierIDDomain { get; set; }
            public string SupplierIDValue { get; set; }

            public string ItemIDSupplierPartID { get; set; }
            public List<Extrinsic> ExtrinsicProducts { get; set; }
            public List<Extrinsic> ExtrinsicPrices { get; set; }
        }

        [EdiSegment, EdiSegmentGroup("N1", SequenceEnd = "PO1")]
        public class Address
        {

            [EdiValue(Path = "N1/0", Description = "N101 - Address Code")]
            public string AddressCode { get; set; }

            [EdiValue(Path = "N1/1", Description = "N102 - Address Name")]
            public string AddressName { get; set; }

            [EdiValue(Path = "N1/2", Description = "N103 - Identification Code Qualifier")]
            public string IdentificationCodeQualifier { get; set; }

            [EdiValue(Path = "N1/3", Description = "N104 - Identification Code")]
            public string IdentificationCode { get; set; }

            [EdiValue(Path = "N3/0", Description = "N301 - Address Information")]
            public string AddressInformation { get; set; }

            [EdiValue(Path = "N4/0", Description = "N401 - City Name")]
            public string CityName { get; set; }

            [EdiValue(Path = "N4/1", Description = "N402 - State or Province Code")]
            public string StateOrProvinceCode { get; set; }

            [EdiValue(Path = "N4/2", Description = "N403 - Postal Code")]
            public string PostalCode { get; set; }

            [EdiValue(Path = "N4/3", Description = "N404 - Country Code")]
            public string CountryCode { get; set; }

            public string PlantName { get; set; }

            public string Name { get; set; }

            public string Street { get; set; }

            public string IsoCountryCode { get; set; }

            public string ExtrinsicName { get; set; }

            public string ExtrinsicValue { get; set; }

            public string EmailName { get; set; }

            public string EmailValue { get; set; }
        }

        [EdiSegment, EdiPath("DTM")]
        public class DTM
        {

            [EdiValue(Path = "DTM/0", Description = "DTM01 - Date/Time Qualifier")]
            public string DateTimeQualifier { get; set; }

            [EdiValue("9(8)", Path = "DTM/1", Format = "yyyyMMdd", Description = "DTM02 - Date format =CCYYMMDD")]
            public DateTime Date { get; set; }
        }

        [EdiSegment, EdiPath("MSG")]
        public class MSG
        {

            [EdiValue(Path = "MSG/0", Description = "MSG01 - Message Text")]
            public string MessageText { get; set; }
        }

        public class Extrinsic
        {
            public string ExtrinsicName { get; set; }
            public string ExtrinsicValue { get; set; }
        }
        public class Contact
        {
            public string ContactRole { get; set; }
            public string ContactName { get; set; }
            public string ContactEmail { get; set; }
            public string ContactPhoneTelNumberIsoCountryCode { get; set; }
        }
    }
}
