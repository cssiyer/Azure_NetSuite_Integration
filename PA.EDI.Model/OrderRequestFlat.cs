using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Threading.Tasks;
using static PA.EDI.Model.PurchaseOrder850;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace PA.EDI.Model
{
    public class OrderRequestFlat
    {
        /// <summary>
        /// Customer PO#          [A][22]
        /// </summary>
        public string CustomerPO { get; set; }
        /// <summary>
        /// Bill-To-Identifier	  [A][35] (Optional)
        /// </summary>
        public string BillToIdentifier { get; set; }
        /// <summary>
        /// Ship-To Location      [A][50]
        /// </summary>
        public string ShipToLocation { get; set; }
        /// <summary>
        /// Ship-To Plant Name    [A][35]
        /// </summary>
        public string ShipToPlantName { get; set; }
        /// <summary>
        /// Ship-To Address 1     [A][35]
        /// </summary>
        public string ShipToAddress1  { get; set; }
        /// <summary>
        /// Ship-To Address 2     [A][35]
        /// </summary>
        public string ShipToAddress2 { get; set; }
        /// <summary>
        /// Ship-To City          [A][19]
        /// </summary>
        public string ShipToCity { get; set; }
        /// <summary>
        /// Ship-To State         [A][2]
        /// </summary>
        public string ShipToState { get; set; }
        /// <summary>
        /// Ship-To Country       [A][2]
        /// </summary>
        public string ShipToCountry { get; set; }
        /// <summary>
        /// Ship-To Postal Code   [A][9]
        /// </summary>
        public string ShipToPostalCode { get; set; }
        /// <summary>
        /// PO Date               [N][8,0] (format YYYYMMDD)
        /// </summary>
        public string PODate { get; set; }
        /// <summary>
        /// Tax Exemption/Certificate  [A][20] (Optional)
        /// </summary>
        public string TaxExemptionCertificate { get; set; }
        /// <summary>
        /// Requisitioner Email        [A][50]
        /// </summary>
        public string RequisitionerEmail  { get; set; }
        /// <summary>
        /// Requisitioner Name         [A][40]
        /// </summary>
        public string RequisitionerName { get; set; }
        /// <summary>
        /// Requisitioner Phone        [A][21] (Optional)
        /// </summary>
        public string RequisitionerPhone { get; set; }
        /// <summary>
        /// Ship Contact Name          [A][40] (Optional but will use default requisitioner)
        /// </summary>
        public string ShipContactName { get; set; }
        /// <summary>
        /// Ship Contact Phone#        [A][21] (Optional)
        /// </summary>
        public string ShipContactPhone { get; set; }
        /// <summary>
        /// Urgent Shipment            [A][1]  (Optional Y/N. Defaults to N)
        /// </summary>
        public string UrgentShipment { get; set; } = "N";
        /// <summary>
        /// Payment Terms              [A][30] (Optional)
        /// </summary>
        public string PaymentTerms  { get; set; }
        /// <summary>
        /// Total Order Amount         [N][15,2] (Optional)
        /// </summary>
        public string TotalOrderAmount { get; set; }
        /// <summary>
        /// Estimated Total Tax        [N][15,2] (Optional)
        /// </summary>
        public string EstimatedTotalTax { get; set; }
        /// <summary>
        /// Total Number of Lines      [N][3]    
        /// </summary>
        public string TotalNumberOfLines { get; set; }
        /// <summary>
        /// Line Item#                 [N][6,0]
        /// </summary>
        public string LineItem { get; set; }
        /// <summary>
        /// DSSI Item#                 [N][8,0]
        /// </summary>
        public string DSSIItem { get; set; }
        /// <summary>
        /// Item Short Description     [A][60] (Optional)
        /// </summary>
        public string ItemShortDescription { get; set; }
        /// <summary>
        /// Order Quantity             [N][10,3]
        /// </summary>
        public string OrderQuantity  { get; set; }
        /// <summary>
        /// Unit of Measure            [A][5]
        /// </summary>
        public string UnitOfMeasure { get; set; }
        /// <summary>
        /// Unit Price                [N][15,4] (In Customer s Currency)
        /// </summary>
        public string UnitPrice { get; set; }
        /// <summary>
        /// Estimated Tax (item level) [N][15,2] (Optional)
        /// </summary>
        public string EstimatedTaxItemLevel { get; set; }
        /// <summary>
        /// Currency Code              [A][3]
        /// </summary>
        public string CurrencyCode { get; set; }
        /// <summary>
        /// Customer's Part#           [A][30] (Optional)
        /// </summary>
        public string CustomerPart { get; set; }
        /// <summary>
        /// Requested Delivery Date    [N][8,0] (format YYYYMMDD)
        /// </summary>
        public string RequestedDeliveryDate { get; set; }
    }
}
