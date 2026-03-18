namespace PA.NS.Intergration.Constants;

public static class TransactionETLQueries
{
    public const string TransactionQuery = @"
    SELECT * FROM transaction
    WHERE COALESCE(transaction.custbody_pwc_historical_tran, 'F') = 'F'
    AND transaction.lastmodifieddate >= TO_DATE('{0}', 'MM/DD/YYYY HH24:MI:SS')";

    public const string TransactionLineQuery = @"
    SELECT transactionLine.* FROM transaction
    LEFT JOIN transactionLine on transaction.id = transactionLine.transaction
    WHERE COALESCE(transaction.custbody_pwc_historical_tran, 'F') = 'F'
    AND transaction.lastmodifieddate >= TO_DATE('{0}', 'MM/DD/YYYY HH24:MI:SS')";

    public const string CustomerQuery = @"
    SELECT * FROM customer
    WHERE customer.isinactive = 'F'
    AND customer.lastmodifieddate >= TO_DATE('{0}', 'MM/DD/YYYY HH24:MI:SS')";

    public const string VendorQuery = @"
    SELECT * FROM vendor
    WHERE vendor.isinactive = 'F'
    AND vendor.lastmodifieddate >= TO_DATE('{0}', 'MM/DD/YYYY HH24:MI:SS')";

    public const string SalesOrderQuery = @"
    SELECT
        t.id AS NetSuiteSOHeaderId,
        t.custbody_pwc_customer_po_number AS PurchaseOrderNumber,
        t.trandate AS PurchaseOrderDate,
        currency.name AS CurrencyCode,
        t.terms AS TermsBasisDateCode,
        transactionBillingAddress.addressee AS BTAddressName,
        transactionBillingAddress.addr1 AS BTAddressInformation,
        transactionBillingAddress.city AS BTCityName,
        transactionBillingAddress.zip AS BTPostalCode,
        transactionBillingAddress.country AS BTCountryCode,
        CUSTOMLIST_PWC_ORDER_TYPE_LIST.name AS OrderType,
        t.externalid AS GUID,
        t.tranid AS NetSuiteSONumber,

        tl.id AS tl_NetSuiteSOLineId,
        tl.[transaction] AS tl_NetSuiteSOHeaderId,
        t.custbody_pwc_customer_po_number AS tl_PurchaseOrderNumber,
        tl.linesequencenumber AS tl_OrderLineNumber,
        tl.quantity AS tl_QuantityOrdered,
        tl.custcol_ava_unitofmeasure AS tl_UnitOfMeasurement,
        tl.rate AS tl_UnitPrice,
        item.externalid AS tl_ProductServiceID,
        item.externalid AS tl_BuyersPartNo
    FROM transaction_Staging t
    LEFT JOIN transactionLine_Staging AS tl ON t.id = tl.[transaction]
    LEFT JOIN subsidiary_Staging AS s ON tl.subsidiary = s.id
    LEFT JOIN currency_Staging AS currency ON t.currency = currency.id
    LEFT JOIN transactionBillingAddress_Staging AS transactionBillingAddress ON t.billingaddress = transactionBillingAddress.nkey
    LEFT JOIN CUSTOMLIST_PWC_ORDER_TYPE_LIST_Staging AS CUSTOMLIST_PWC_ORDER_TYPE_LIST ON t.custbody_pwc_order_type = CUSTOMLIST_PWC_ORDER_TYPE_LIST.id
    LEFT JOIN item_Staging AS item ON tl.item = item.id
    WHERE t.recordtype = 'salesorder'
    AND ISNULL(t.custbody_pwc_historical_tran, 'F') = 'F'
    AND s.externalid IN ('ASML', 'DSSICAN', 'DSSIINT', 'DSSILLC', 'SDINTMEX')
    {0}
    ORDER BY NetSuiteSOHeaderId, tl_NetSuiteSOLineId";

    public const string PurchaseOrderQuery = @"
    SELECT
        t.billingaddress AS BillTo,
        t.custbody_pwc_blanket_order AS BlanketPOFlag,
        t.tranid AS BlanketPONumber,
        t.custbody_pwc_release_no AS BlanketReleaseNumber,
        t.custbody_pwc_buyer_code AS Buyer,
        t.custbody_pwc_company_number AS CompanyNumber,
        t.custbody_pwc_rejection_reason AS ConfirmedWithErrors,
        t.custbodypwc_co_reason_header AS ConfirmReasonCode,
        t.exchangerate AS ConversionField,
        t.custbody_pwc_crd_card_no AS CreditCardNumber,
        t.custbody_pwc_customer_po_number AS CustomerPONumber,
        t.custbody_pwc_cust_po_verbiage AS CustomerPOVerbiage,
        t.custbody_pwc_freight_dollars AS EstimatedFreightAmount,
        t.custbody_pwc_freight_dollars_local AS EstimatedFreightAmountLocal,
        t.externalid AS ExternalPOFormatted,
        t.externalid AS ExternalPONumber,
        t.fob AS FOBCode,
        t.incoterm AS Incoterm,
        t.custbody_pwc_lease_number AS LeaseNumber,
        t.trandate AS OfficalPODate,
        t.duedate AS OriginalPOPromisedDate,
        t.otherrefnum AS POCheckNumber,
        t.custbody_pwc_approved_by AS POConfirmedBy,
        t.trandate AS POEnteredDate,
        t.tranid AS PONumber,
        t.tobeprinted AS POPrintCode,
        t.custbody_pa_purchasing_type AS PurchasingType,
        t.custbody_pwc_remit_to_no AS RemitToNumber,
        t.custbody_pwc_repl_flag AS ReplacementFlag,
        t.shipmethod AS ReqShipVia,
        t.duedate AS RequestedShippingDate,
        t.shipdate AS ShippingDate,
        t.shippingaddress AS ShipTo,
        t.memo AS SupplierOrderNumber,
        t.terms AS TermsCode,
        t.id AS NetSuitePOHeaderId,
        tl.createdfrom AS SalesOrderNumber,
        t.status AS Status,

        ShipItem.itemid AS ReqShipVia,
        Customer.altname AS SalesOrderSpec,
        currency.name AS CurrencyCode,
        ApprovalStatus.name AS POConfirmedCode,
        ApprovalStatus.name AS ConfirmReasonRole,
        soTransaction.id AS SO_Transaction_InternalID,
        soTransaction.externalid AS SO_Transaction_ExternalID,
        Vendor.altname AS SupplierNumber,

        tl.id AS tl_NetSuitePOLineId,
        tl.[transaction] AS tl_NetSuitePOHeaderId,
        tl.custcol_pwc_buyer_id_line_level AS tl_BuyerId,
        tl.custcol_pwc_co_number AS tl_CONumber,
        tl.linecreateddate AS tl_DateEntered,
        tl.dropship AS tl_DropShipItem,
        tl.expectedreceiptdate AS tl_ExpectedReceiptDate,
        tl.item AS tl_ItemNumber,
        tl.custcol_atlas_rc_po AS tl_LatePOReasonCode,
        tl.transactiondiscount AS tl_LocalCurDiscTradeIn,
        tl.custcol_pwc_est_cost_local AS tl_LocalCurSTDCSTrice,
        tl.custcol_pwc_local_currency_unit_price AS tl_LocalCurSupplPrice,
        tl.location AS tl_Location,
        tl.memo AS tl_Memo,
        tl.custcol_pwc_order_no AS tl_OrderNumber,
        tl.custcol_atlas_promise_date AS tl_OriginalPrmDte,
        tl.custcol_pwc_cus_req_date AS tl_OriginalReqDte,
        t.tranid AS tl_PONumber,
        tl.custcol_atlas_promise_date AS tl_PromiseDate,
        tl.quantitycommitted AS tl_QtyBasedOnStock,
        tl.quantity AS tl_Quantity,
        tl.custcol_pwc_quantity_shipped AS tl_QuantityShipped,
        tl.quantityshiprecv AS tl_ReceivedQty,
        tl.custcol_pwc_repl_flag AS tl_ReplFlag,
        tl.custcol_pwc_cus_req_date AS tl_ReqShipDate,
        tl.createdfrom AS tl_SalesOrderNumber,
        tl.custcol_pwc_line_unique_id AS tl_SalesOrderSeq,
        tl.specialorder AS tl_SpecialFlag,
        tl.custcol_pwc_line_item_status AS tl_Status,
        tl.custcol_pwc_std_price_local AS tl_STDCost,
        tl.rate AS tl_SupplPrice,
        tl.custcol_pwc_whse AS tl_Warehouse,
        tl.linesequencenumber AS tl_LineSequenceNumber,
        tl.custcol5 AS tl_HistoricalDMExternalPONumber,
        tl.custcol6 AS tl_HistoricalDMInternalPONumber
    FROM transaction_Staging t
    LEFT JOIN transactionLine_Staging AS tl ON t.id = tl.[transaction]
    LEFT JOIN subsidiary_Staging AS s ON tl.subsidiary = s.id
    LEFT JOIN ShipItem_Staging AS ShipItem ON t.shipmethod = ShipItem.id
    LEFT JOIN Customer_Staging AS Customer ON t.custbody_pwc_cus_name_on_vb = Customer.id
    LEFT JOIN currency_Staging AS currency ON t.currency = currency.id
    LEFT JOIN ApprovalStatus_Staging AS ApprovalStatus ON t.approvalstatus = ApprovalStatus.id
    LEFT JOIN Vendor_Staging AS Vendor ON t.entity = Vendor.id
    LEFT JOIN transaction_Staging AS soTransaction ON tl.createdfrom = soTransaction.id
    WHERE t.recordtype = 'purchaseorder'
    AND ISNULL(t.custbody_pwc_historical_tran, 'F') = 'F'
    AND s.externalid IN ('ASML', 'DSSICAN', 'DSSIINT', 'DSSILLC', 'SDINTMEX')
    {0}
    ORDER BY NetSuitePOHeaderId, tl_NetSuitePOLineId";

    public const string InvoiceQuery = @"
    SELECT
        t.id AS NetSuiteInvoiceHeaderId,
        tl.id AS NetSuiteInvoiceLineId,
        t.tranid AS InvoiceNumber,
        Vendor.altname AS SupplierNumber,
        po.tranid AS DSSIPurchaseOrderID,
        t.custbody_pwc_customer_po_number AS CustomerOrderID,
        tl.foreignAmount AS InvoiceAmount,
        tl.custcol_pwc_quantity_shipped AS ShippedQuantity,
        tl.item AS DSSIItemNumber,
        currency.name AS CurrencyCode,
        t.custbody_pwc_tran_date AS InvoiceDate,
        t.shipdate AS ShippingDate,
        t.tranid AS OriginalInvoiceNumber,
        t.custbody_pwc_customer_po_number AS ExternalPurchaseOrderID,
        t.custbody_pwc_company_number AS CompanyNumber,
        AccountingPeriod.Period AS PeriodAccountingDate
    FROM transaction_Staging t
    LEFT JOIN transactionLine_Staging AS tl ON t.id = tl.[transaction]
    LEFT JOIN subsidiary_Staging AS s ON tl.subsidiary = s.id
    LEFT JOIN Vendor_Staging AS Vendor ON t.entity = Vendor.id
    LEFT JOIN currency_Staging AS currency ON t.currency = currency.id
    LEFT JOIN transaction_Staging AS po ON t.custbody_pwc_po_number = po.id
    LEFT JOIN AccountingPeriod AS AccountingPeriod ON t.postingperiod = AccountingPeriod.InternalID
    WHERE t.recordtype = 'invoice'
    AND ISNULL(t.custbody_pwc_historical_tran, 'F') = 'F'
    AND ISNULL(t.custbody_pa_gpv_trans_flag, 'F') = 'F'
    AND s.externalid IN ('ASML', 'DSSICAN', 'DSSIINT', 'DSSILLC', 'SDINTMEX')
    {0}
    ORDER BY NetSuiteInvoiceHeaderId, NetSuiteInvoiceLineId";

    public const string VendorBillQuery = @"
    SELECT
        t.id AS NetSuiteInvoiceHeaderId,
        tl.id AS NetSuiteInvoiceLineId,
        t.tranid AS InvoiceNumber,
        Vendor.altname AS SupplierNumber,
        po.tranid AS DSSIPurchaseOrderID,
        t.custbody_pwc_customer_po_number AS CustomerOrderID,
        tl.foreignAmount AS InvoiceAmount,
        tl.custcol_pwc_quantity_shipped AS ShippedQuantity,
        tl.item AS DSSIItemNumber,
        currency.name AS CurrencyCode,
        t.custbody_pwc_tran_date AS InvoiceDate,
        t.shipdate AS ShippingDate,
        t.tranid AS OriginalInvoiceNumber,
        t.custbody_pwc_customer_po_number AS ExternalPurchaseOrderID,
        t.custbody_pwc_company_number AS CompanyNumber,
        AccountingPeriod.Period AS PeriodAccountingDate
    FROM transaction_Staging t
    LEFT JOIN transactionLine_Staging AS tl ON t.id = tl.[transaction]
    LEFT JOIN subsidiary_Staging AS s ON tl.subsidiary = s.id
    LEFT JOIN Vendor_Staging AS Vendor ON t.entity = Vendor.id
    LEFT JOIN currency_Staging AS currency ON t.currency = currency.id
    LEFT JOIN transaction_Staging AS po ON t.custbody_pwc_po_number = po.id
    LEFT JOIN AccountingPeriod AS AccountingPeriod ON t.postingperiod = AccountingPeriod.InternalID
    WHERE t.recordtype = 'vendorbill'
    AND ISNULL(t.custbody_pwc_historical_tran, 'F') = 'F'
    AND ISNULL(t.custbody_pa_gpv_trans_flag, 'F') = 'F'
    AND s.externalid IN ('ASML', 'DSSICAN', 'DSSIINT', 'DSSILLC', 'SDINTMEX')
    {0}
    ORDER BY NetSuiteInvoiceHeaderId, NetSuiteInvoiceLineId";

    public const string VendorCreditQuery = @"
    SELECT
        t.id AS NetSuiteVCHeaderId,
        vb.id AS VBTransactionInternalID,
        vb.externalid AS VBTransactionExternalID,
        t.externalid AS ExternalID,
        t.tranid AS ReferenceNo,
        t.custbody_mx_bank_acct_num AS Account,
        currency.name AS CurrencyCode,
        t.exchangerate AS ExchangeRate,
        t.custbody_pwc_tran_date AS TransactionDate,
        a.periodname AS PostingPeriod,
        t.discountdate AS DiscDate,
        t.memo AS Memo,
        vb.tranid AS PONumber,
        t.trandate AS Date,
        t.duedate AS DueDate,
        t.terms AS Terms,
        t.custbody_ava_discountamount AS DiscAmount,
        t.custbody_pwc_customer_po_number AS CustomerPONumber,
        t.custbody_pwc_rec_rpt_number AS RecRptNumber,
        t.custbody_pwc_exc_rate_inv_vatc AS ExcgRateInvToVatc,
        t.custbody_pwc_remit_to_no AS RemitToNumber,
        t.custbody_pwc_bank_no AS BankNo,
        t.custbody_pwc_receipt_type AS ReceiptType,
        Vendor.altname AS VendorName,

        tl.[transaction] AS tl_NetSuiteVCHeaderId,
        tl.id AS tl_NetSuiteVCLineId,
        tl.subsidiary AS tl_Subsidiary,
        tl.memo AS tl_Memo,
        tl.duedate AS tl_DueDate,
        tl.foreignAmount AS tl_Amount,
        tl.custcol_pwc_inv_no AS tl_InvoiceNumber,
        tl.custcol_pwc_po_no AS tl_PONumber,
        tl.custcol_pwc_po_seq_no AS tl_POSeqNumber,
        tl.custcol_pwc_rec_rpt_number AS tl_RecRptNumber,
        item.itemid AS tl_Item,
        tl.quantity AS tl_Quantity,
        tl.rate AS tl_Rate,
        tl.custcol_pwc_misc_account AS tl_MiscAccount,
        tl.custcol_pwc_ship_from AS tl_ShipFrom,
        tl.custcol_pwc_ship_to AS tl_ShipTo,
        tl.custcol_pwc_commodity_code AS tl_CommodityCode,
        tl.custcol_pwc_misc_type AS tl_MiscType,
        dep.name AS tl_Department
    FROM transaction_Staging t
    LEFT JOIN transactionLine_Staging AS tl ON t.id = tl.[transaction]
    LEFT JOIN accountingPeriod_Staging AS a ON t.postingperiod = a.id
    LEFT JOIN subsidiary_Staging AS s ON tl.subsidiary = s.id
    LEFT JOIN Vendor_Staging AS Vendor ON t.entity = Vendor.id
    LEFT JOIN currency_Staging AS currency ON t.currency = currency.id
    LEFT JOIN transaction_Staging AS po ON t.custbody_pwc_po_number = po.id
    LEFT JOIN transaction_Staging AS vb ON tl.createdfrom = vb.id
    LEFT JOIN department_Staging AS dep ON tl.department = dep.id
    LEFT JOIN item_Staging AS item ON tl.item = item.id
    WHERE t.recordtype = 'vendorcredit'
    AND ISNULL(t.custbody_pwc_historical_tran, 'F') = 'F'
    AND s.externalid IN ('ASML', 'DSSICAN', 'DSSIINT', 'DSSILLC', 'SDINTMEX')
    {0}
    ORDER BY NetSuiteVCHeaderId, tl_NetSuiteVCLineId";

    public const string CurrencyRateQuery = @"
    SELECT
        baseCurrencyJoin.Symbol AS BaseCurrencySymbol,
        transactionCurrencyJoin.Symbol AS TransactionCurrencySymbol,
        t.effectiveDate AS EffectiveDate,
        t.exchangeRate AS ExchangeRate
    FROM (
        SELECT
            baseCurrency,
            transactionCurrency,
            exchangeRate,
            effectiveDate,
            ROW_NUMBER() OVER (
                PARTITION BY baseCurrency, transactionCurrency
                ORDER BY effectiveDate DESC
            ) AS rn
        FROM
            currencyRate
        WHERE
            effectiveDate >= TO_DATE('{0}', 'MM/DD/YYYY')
    ) t
    LEFT JOIN currency baseCurrencyJoin ON t.baseCurrency = baseCurrencyJoin.id
    LEFT JOIN currency transactionCurrencyJoin ON t.transactionCurrency = transactionCurrencyJoin.id
    WHERE
        t.rn = 1
    ORDER BY
        EffectiveDate;";

    public const string TermsCodeQuery = "SELECT TargetValue, SourceValue FROM StaticLookup WHERE LookupIdentifier = 'Terms'";

    public const string InactiveInvoiceItems = "UPDATE MasterInvoice SET IsActive = 0 WHERE NetSuiteInvoiceHeaderId = @NetSuiteInvoiceHeaderId";
}
