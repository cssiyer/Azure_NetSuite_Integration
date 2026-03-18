using PA.NS.Intergration.Models;
using PA.NS.Intergration.Service.Interfaces;

namespace PA.NS.Intergration.Service
{
    public class ETLServiceLocator
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly Dictionary<string, Type> _serviceMappings;

        public ETLServiceLocator(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;

            // Map source table names to their corresponding ETL service types
            _serviceMappings = new Dictionary<string, Type>
            {
                { "Customer", typeof(ICustomerGroupsETLService) },
                { TransactionRecordType.PurchaseOrder.ToString(), typeof(IPurchaseOrderETLService) },
                { TransactionRecordType.SalesOrder.ToString(), typeof(ISalesOrderETLService) },
                { TransactionRecordType.Invoice.ToString(), typeof(IInvoiceETLService) },
                { TransactionRecordType.VendorBill.ToString(), typeof(IInvoiceETLService) },
                { TransactionRecordType.VendorCredit.ToString(), typeof(IVendorCreditETLService) },
                // Add more mappings as needed
            };
        }

        public IETLService GetETLService(string sourceTableName)
        {
            if (_serviceMappings.TryGetValue(sourceTableName, out var serviceType))
            {
                return (IETLService)(_serviceProvider.GetService(serviceType)
                    ?? throw new InvalidOperationException($"No service registered for table {sourceTableName}."));
            }

            throw new ArgumentException($"No ETL service mapping found for table {sourceTableName}.");
        }
    }
}