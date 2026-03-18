using Microsoft.Data.SqlClient;

namespace PA.NS.Intergration.Service.Interfaces
{
    /// <summary>
    /// Generic interface for ETL services.
    /// </summary>
    public interface IETLService
    {
        /// <summary>
        /// Executes the ETL process.
        /// </summary>
        Task ExecuteETLAsync(SqlConnection sqlConnection, Dictionary<string, object> rowDict);
    }

    public interface ICustomerGroupsETLService : IETLService
    {

    }

    public interface IPurchaseOrderETLService : IETLService
    {

    }

    public interface ISalesOrderETLService : IETLService
    {

    }

    public interface IInvoiceETLService : IETLService
    {

    }

    public interface IVendorBillETLService : IETLService
    {

    }

    public interface IVendorCreditETLService : IETLService
    {

    }
}